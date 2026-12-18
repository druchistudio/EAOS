using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Tenant Admin Experience for one application instance. Identity, tenant and instance come from the server, never from the request body.
/// The catalogue is read-only here. These routes only keep the tenant's own selection.
/// </summary>
public static class AdminExperienceEndpoints
{
    private static readonly JsonSerializerOptions Json = AdminExperienceCatalogueService.Json;

    public static void MapPlatformAdminExperience(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/runtime/instances/{instanceId}/admin-experience");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service, CancellationToken ct) =>
            Run(http, () => service.AdminExperienceState(instanceId, applicationCode, Actor(http, service), ct)));
        group.MapPut("/", async (HttpContext http, string instanceId, string? applicationCode, OnboardingService service, CancellationToken ct) =>
        {
            var request = await Read<TenantSelectionRequest>(http);
            return request is null ? InvalidJson(http) : await Run(http, () => service.SaveAdminExperience(instanceId, applicationCode, IfMatch(http), request, Actor(http, service), ct));
        });
        group.MapDelete("/", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service, CancellationToken ct) =>
            Run(http, () => service.RestoreAdminExperience(instanceId, applicationCode, IfMatch(http), Actor(http, service), ct)));
        group.MapPost("/upgrade/preview", async (HttpContext http, string instanceId, string? applicationCode, OnboardingService service, CancellationToken ct) =>
        {
            var request = await Read<TenantUpgradeRequest>(http);
            return request is null ? InvalidJson(http) : await Run(http, () => service.PreviewAdminExperienceUpgrade(instanceId, applicationCode, request, Actor(http, service), ct));
        });
        group.MapPost("/upgrade", async (HttpContext http, string instanceId, string? applicationCode, OnboardingService service, CancellationToken ct) =>
        {
            var request = await Read<TenantUpgradeRequest>(http);
            return request is null ? InvalidJson(http) : await Run(http, () => service.ApplyAdminExperienceUpgrade(instanceId, applicationCode, IfMatch(http), request, Actor(http, service), ct));
        });
    }

    private static async Task<IResult> Run(HttpContext http, Func<Task<AdminExperienceResult>> action)
    {
        try
        {
            RequestIdentity.RejectUntrusted(http);
            return Send(http, await action());
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(exception.Status, exception.Code, "Admin Experience rejected", exception.Message,
                http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }

    private static IResult Send(HttpContext http, AdminExperienceResult result)
    {
        if (result.ETag is not null) http.Response.Headers.ETag = result.ETag;
        // Tenant state depends on the caller and on the live catalogue. It is always revalidated.
        http.Response.Headers.CacheControl = "private, no-store";
        if (result.Ok)
            return result.Body is null ? Results.NoContent() : Results.Json(result.Body, Json, statusCode: result.Status);
        var errors = result.Errors.Select(error => new FieldError(error.Field, error.Code, error.Message)).ToArray();
        var problem = ProblemDetailsDocument.Create(result.Status, result.Code, result.Title, result.Detail, http.Request.Path.Value ?? "",
            Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string, errors);
        return Results.Json(problem, statusCode: result.Status, contentType: "application/problem+json");
    }

    private static IResult InvalidJson(HttpContext http)
    {
        var problem = ProblemDetailsDocument.Create(StatusCodes.Status400BadRequest, "INVALID_JSON", "Invalid JSON", "Request body must be a valid JSON object.",
            http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
        return Results.Json(problem, statusCode: StatusCodes.Status400BadRequest, contentType: "application/problem+json");
    }

    private static async Task<T?> Read<T>(HttpContext http) where T : class
    {
        try
        {
            return await JsonSerializer.DeserializeAsync<T>(http.Request.Body, Json, http.RequestAborted);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? IfMatch(HttpContext http)
    {
        var value = http.Request.Headers.IfMatch.ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static AccessActor Actor(HttpContext http, OnboardingService service) => RequestIdentity.Resolve(http, service);
}
