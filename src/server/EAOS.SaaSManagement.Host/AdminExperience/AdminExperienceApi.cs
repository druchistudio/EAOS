using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.SaaSManagement.Host.AdminExperience;

/// <summary>Resolves the trusted caller of one request. The identity comes from the server and never from the request body.</summary>
public sealed class AdminExperienceRequest(AdminExperienceCatalogueService service, IHttpContextAccessor http)
{
    public const string ActorItem = "eaos.admin-experience.actor";
    public AdminExperienceCatalogueService Service { get; } = service;
    /// <summary>The caller, set by the identity filter of the route group before any handler runs. Null means no trusted caller.</summary>
    public AdminExperienceActor? Actor => http.HttpContext?.Items[ActorItem] as AdminExperienceActor;
}

/// <summary>
/// HTTP surface of the Admin Experience catalogue. It maps requests to <see cref="AdminExperienceCatalogueService"/> and nothing else.
/// Every route needs a trusted platform identity, and the service checks the permission for each action.
/// </summary>
public static class AdminExperienceApi
{
    private static readonly JsonSerializerOptions Json = AdminExperienceCatalogueService.Json;

    public static RouteGroupBuilder MapAdminExperienceApi(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/admin-experience");
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var identity = http.RequestServices.GetRequiredService<IAdminExperienceIdentity>();
            var resolved = await identity.ResolveAsync(http, http.RequestAborted);
            switch (resolved.Status)
            {
                case AdminIdentityStatus.Authenticated when resolved.Actor is not null:
                    http.Items[AdminExperienceRequest.ActorItem] = resolved.Actor;
                    return await next(context);
                case AdminIdentityStatus.NotConfigured:
                    http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("EAOS.AdminExperience").LogError("Admin Experience identity is not configured. {Reason}", resolved.Detail);
                    return Unavailable(http, "IDENTITY_NOT_CONFIGURED", "Identity is not configured", "The Admin Experience catalogue is closed until the platform identity is configured.");
                case AdminIdentityStatus.Unavailable:
                    return Unavailable(http, "IDENTITY_UNAVAILABLE", "Identity is unavailable", "The platform identity service could not be reached. Try again.");
                default:
                    return Unauthenticated(http);
            }
        });

        group.MapGet("/permissions", (HttpContext http, AdminExperienceRequest ctx) =>
        {
            var actor = ctx.Actor;
            if (actor is null) return Unauthenticated(http);
            http.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { actorId = actor.ActorId, permissions = actor.Permissions.Order(StringComparer.Ordinal).ToArray() });
        });

        group.MapGet("/assets", (HttpContext http, AdminExperienceRequest ctx, string? type, CancellationToken ct)
            => Run(http, ctx, actor => ctx.Service.ListAssetsAsync(actor, type is null ? null : AdminExperienceAssetTypes.FromSegment(type) ?? type, ct)));
        group.MapGet("/drafts", (HttpContext http, AdminExperienceRequest ctx, CancellationToken ct)
            => Run(http, ctx, actor => ctx.Service.ListDraftsAsync(actor, ct)));
        group.MapPost("/assets", async (HttpContext http, AdminExperienceRequest ctx, CancellationToken ct) =>
        {
            var request = await ReadAsync<CreateAssetRequest>(http);
            return request is null ? InvalidJson(http) : await Run(http, ctx, actor => ctx.Service.CreateAssetAsync(actor, request, ct));
        });
        group.MapGet("/assets/{segment}/{key}", (HttpContext http, AdminExperienceRequest ctx, string segment, string key, CancellationToken ct)
            => Typed(http, ctx, segment, (actor, type) => ctx.Service.GetAssetAsync(actor, type, key, ct)));
        group.MapPost("/assets/{segment}/{key}/versions", async (HttpContext http, AdminExperienceRequest ctx, string segment, string key, CancellationToken ct) =>
        {
            var request = await ReadAsync<CreateVersionRequest>(http);
            return request is null ? InvalidJson(http) : await Typed(http, ctx, segment, (actor, type) => ctx.Service.CreateVersionAsync(actor, type, key, request, ct));
        });
        group.MapGet("/assets/{segment}/{key}/versions/{versionId:guid}", (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, string? applicationCode, string? tenantId, CancellationToken ct)
            => Typed(http, ctx, segment, (actor, type) => ctx.Service.GetVersionAsync(actor, type, key, versionId, applicationCode, tenantId, ct)));
        group.MapPut("/assets/{segment}/{key}/versions/{versionId:guid}", async (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct) =>
        {
            var request = await ReadAsync<UpdateDraftRequest>(http);
            return request is null ? InvalidJson(http) : await Typed(http, ctx, segment, (actor, type) => ctx.Service.UpdateDraftAsync(actor, type, key, versionId, IfMatch(http), request, ct));
        });
        group.MapDelete("/assets/{segment}/{key}/versions/{versionId:guid}", (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct)
            => Typed(http, ctx, segment, (actor, type) => ctx.Service.DeleteDraftAsync(actor, type, key, versionId, IfMatch(http), ct)));
        group.MapPost("/assets/{segment}/{key}/versions/{versionId:guid}/submit", (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct)
            => Typed(http, ctx, segment, (actor, type) => ctx.Service.SubmitAsync(actor, type, key, versionId, IfMatch(http), ct)));
        group.MapPost("/assets/{segment}/{key}/versions/{versionId:guid}/return", (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct)
            => Typed(http, ctx, segment, (actor, type) => ctx.Service.ReturnToDraftAsync(actor, type, key, versionId, IfMatch(http), ct)));
        group.MapPost("/assets/{segment}/{key}/versions/{versionId:guid}/validate", (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct)
            => Typed(http, ctx, segment, (actor, type) => ctx.Service.ValidateAsync(actor, type, key, versionId, IfMatch(http), ct)));
        group.MapPost("/assets/{segment}/{key}/versions/{versionId:guid}/publish", async (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct) =>
        {
            var request = await ReadAsync<PublishRequest>(http);
            return request is null ? InvalidJson(http) : await Typed(http, ctx, segment, (actor, type) => ctx.Service.PublishAsync(actor, type, key, versionId, IfMatch(http), request, ct));
        });
        group.MapPost("/assets/{segment}/{key}/versions/{versionId:guid}/deprecate", async (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct) =>
        {
            var request = await ReadAsync<LifecycleRequest>(http, optional: true) ?? new LifecycleRequest(null, null);
            return await Typed(http, ctx, segment, (actor, type) => ctx.Service.DeprecateAsync(actor, type, key, versionId, IfMatch(http), request, ct));
        });
        group.MapPost("/assets/{segment}/{key}/versions/{versionId:guid}/retire", async (HttpContext http, AdminExperienceRequest ctx, string segment, string key, Guid versionId, CancellationToken ct) =>
        {
            var request = await ReadAsync<LifecycleRequest>(http, optional: true) ?? new LifecycleRequest(null, null);
            return await Typed(http, ctx, segment, (actor, type) => ctx.Service.RetireAsync(actor, type, key, versionId, IfMatch(http), request, ct));
        });

        // Published documents never change for one version id, so browsers and proxies can keep them.
        group.MapGet("/documents/{versionId:guid}", (HttpContext http, AdminExperienceRequest ctx, Guid versionId, string? applicationCode, string? tenantId, CancellationToken ct)
            => Run(http, ctx, actor => ctx.Service.GetImmutableDocumentAsync(actor, versionId, applicationCode, tenantId, ct)));

        group.MapGet("/applications", (HttpContext http, AdminExperienceRequest ctx, CancellationToken ct)
            => Run(http, ctx, actor => ctx.Service.ListPoliciesAsync(actor, ct)));
        group.MapGet("/applications/{applicationCode}/policy", (HttpContext http, AdminExperienceRequest ctx, string applicationCode, CancellationToken ct)
            => Run(http, ctx, actor => ctx.Service.GetPolicyAsync(actor, applicationCode, ct)));
        group.MapPut("/applications/{applicationCode}/policy", async (HttpContext http, AdminExperienceRequest ctx, string applicationCode, CancellationToken ct) =>
        {
            var request = await ReadAsync<PolicyRequest>(http);
            return request is null ? InvalidJson(http) : await Run(http, ctx, actor => ctx.Service.PutPolicyAsync(actor, applicationCode, IfMatch(http), request, ct));
        });
        group.MapGet("/applications/{applicationCode}/catalogue", async (HttpContext http, AdminExperienceRequest ctx, string applicationCode, string? tenantId, CancellationToken ct) =>
        {
            var actor = ctx.Actor;
            if (actor is null) return Unauthenticated(http);
            var (failure, catalogue) = await ctx.Service.GetApplicationCatalogueAsync(actor, applicationCode, tenantId, ct);
            if (failure is not null) return Send(http, failure);
            http.Response.Headers.ETag = catalogue!.ETag;
            // The list is revalidated on every use. Individual documents are fetched by version id and cached.
            http.Response.Headers.CacheControl = "private, no-cache";
            if (http.Request.Headers.IfNoneMatch.ToString() == catalogue.ETag) return Results.StatusCode(StatusCodes.Status304NotModified);
            return Results.Json(catalogue, Json);
        });

        group.MapGet("/audit", (HttpContext http, AdminExperienceRequest ctx, string? type, string? key, string? action, string? applicationCode, int? page, int? pageSize, CancellationToken ct)
            => Run(http, ctx, actor => ctx.Service.ReadAuditAsync(actor,
                new AdminExperienceAuditQuery(type is null ? null : AdminExperienceAssetTypes.FromSegment(type) ?? type, key, action, applicationCode, page ?? 1, pageSize ?? 50), ct)));
        return group;
    }

    private static async Task<IResult> Typed(HttpContext http, AdminExperienceRequest ctx, string segment, Func<AdminExperienceActor, string, Task<AdminExperienceResult>> action)
    {
        var type = AdminExperienceAssetTypes.FromSegment(segment);
        if (type is null)
            return Send(http, AdminExperienceCatalogueService.Fail(404, "NOT_FOUND", "Unknown asset type", "The asset type must be templates, themes, or treatments."));
        return await Run(http, ctx, actor => action(actor, type));
    }

    private static async Task<IResult> Run(HttpContext http, AdminExperienceRequest ctx, Func<AdminExperienceActor, Task<AdminExperienceResult>> action)
    {
        var actor = ctx.Actor;
        if (actor is null) return Unauthenticated(http);
        return Send(http, await action(actor));
    }

    private static IResult Send(HttpContext http, AdminExperienceResult result)
    {
        if (result.ETag is not null) http.Response.Headers.ETag = result.ETag;
        http.Response.Headers.CacheControl = result.Immutable ? "private, max-age=31536000, immutable" : "no-store";
        if (result.Ok)
        {
            if (result.Status == StatusCodes.Status204NoContent || result.Body is null) return Results.NoContent();
            if (result.Immutable && http.Request.Headers.IfNoneMatch.ToString() == result.ETag) return Results.StatusCode(StatusCodes.Status304NotModified);
            return result.Created ? Results.Json(result.Body, Json, statusCode: StatusCodes.Status201Created) : Results.Json(result.Body, Json);
        }
        var errors = result.Errors.Select(error => new FieldError(error.Field, error.Code, error.Message)).ToArray();
        var problem = ProblemDetailsDocument.Create(result.Status, result.Code, result.Title, result.Detail, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string, errors);
        return Results.Json(problem, statusCode: result.Status, contentType: "application/problem+json");
    }

    private static IResult Unauthenticated(HttpContext http)
    {
        var problem = ProblemDetailsDocument.Create(StatusCodes.Status401Unauthorized, "UNAUTHENTICATED", "Authentication required", "The Admin Experience catalogue needs a trusted platform identity.", http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
        return Results.Json(problem, statusCode: StatusCodes.Status401Unauthorized, contentType: "application/problem+json");
    }

    private static IResult Unavailable(HttpContext http, string code, string title, string detail)
    {
        http.Response.Headers.CacheControl = "no-store";
        var problem = ProblemDetailsDocument.Create(StatusCodes.Status503ServiceUnavailable, code, title, detail, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
        return Results.Json(problem, statusCode: StatusCodes.Status503ServiceUnavailable, contentType: "application/problem+json");
    }

    private static IResult InvalidJson(HttpContext http)
    {
        var problem = ProblemDetailsDocument.Create(StatusCodes.Status400BadRequest, "INVALID_JSON", "Invalid JSON", "Request body must be a valid JSON object.", http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
        return Results.Json(problem, statusCode: StatusCodes.Status400BadRequest, contentType: "application/problem+json");
    }

    private static async Task<T?> ReadAsync<T>(HttpContext http, bool optional = false) where T : class
    {
        try
        {
            if (optional && (http.Request.ContentLength ?? 0) == 0) return null;
            return await JsonSerializer.DeserializeAsync<T>(http.Request.Body, Json, http.RequestAborted);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static byte[]? IfMatch(HttpContext http)
        => RowVersionCodec.TryParse(http.Request.Headers.IfMatch.ToString(), out var token) ? token : null;
}
