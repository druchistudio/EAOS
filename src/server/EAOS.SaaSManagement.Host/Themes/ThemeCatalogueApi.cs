using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using EAOS.SaaSManagement.Themes;

namespace EAOS.SaaSManagement.Host.Themes;

public static class ThemeCatalogueApi
{
    public static RouteGroupBuilder MapThemeCatalogueApi(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/admin-themes");
        group.MapGet("", (HttpContext http, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.ListAsync(cancellationToken)));
        group.MapGet("/assignment", (HttpContext http, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.GetAssignmentAsync(cancellationToken)));
        group.MapGet("/audit", (HttpContext http, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.GetAuditsAsync(cancellationToken)));
        group.MapPut("/assignment", SetAssignment);
        group.MapGet("/{themeKey}", (HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.GetAsync(themeKey, cancellationToken)));
        group.MapPost("", Create);
        group.MapPut("/{themeKey}/draft", UpdateDraft);
        group.MapPost("/{themeKey}/clone", (HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.CloneAsync(themeKey, cancellationToken)));
        group.MapPost("/{themeKey}/delete-draft", DeleteDraft);
        group.MapPost("/{themeKey}/validate", Validate);
        group.MapPost("/{themeKey}/publish", Publish);
        group.MapPost("/{themeKey}/archive", (HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.ArchiveAsync(themeKey, cancellationToken)));
        group.MapPost("/{themeKey}/reactivate", (HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken) => Send(http, service.ReactivateAsync(themeKey, cancellationToken)));
        return group;
    }

    private static async Task<IResult> Create(HttpContext http, ThemeCatalogueService service, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(http);
        if (body is null) return InvalidJson(http);
        return await Send(http, service.CreateAsync(body.Value, cancellationToken));
    }

    private static async Task<IResult> UpdateDraft(HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(http);
        if (body is null) return InvalidJson(http);
        return await Send(http, service.UpdateDraftAsync(themeKey, body.Value, Header(http, "If-Match"), cancellationToken));
    }

    private static async Task<IResult> DeleteDraft(HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(http);
        if (body is null) return InvalidJson(http);
        return await Send(http, service.DeleteDraftAsync(themeKey, body.Value, cancellationToken));
    }

    private static async Task<IResult> Validate(HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken)
        => await Send(http, service.ValidateAsync(themeKey, Header(http, "If-Match"), cancellationToken));

    private static async Task<IResult> Publish(HttpContext http, string themeKey, ThemeCatalogueService service, CancellationToken cancellationToken)
        => await Send(http, service.PublishAsync(themeKey, Header(http, "If-Match"), cancellationToken));

    private static async Task<IResult> SetAssignment(HttpContext http, ThemeCatalogueService service, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(http);
        if (body is null) return InvalidJson(http);
        return await Send(http, service.SetAssignmentAsync(body.Value, cancellationToken));
    }

    private static async Task<IResult> Send(HttpContext http, Task<ThemeCatalogueResult> action)
    {
        if (http.Request.Query.ContainsKey("tenantId") || http.Request.Headers.ContainsKey("X-Tenant-Id"))
        {
            var rejected = ProblemDetailsDocument.Create(StatusCodes.Status501NotImplemented, "FEATURE_NOT_ENABLED", "Feature not enabled", "Tenant-owned themes are not enabled. No trusted tenant context is available.", http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
            return Results.Json(rejected, statusCode: StatusCodes.Status501NotImplemented, contentType: "application/problem+json");
        }
        var result = await action;
        if (result.ETag is not null) http.Response.Headers.ETag = result.ETag;
        http.Response.Headers.CacheControl = "no-store";
        if (result.Status is StatusCodes.Status200OK)
            return result.Created ? Results.Created(http.Request.Path, result.Body) : Results.Ok(result.Body);
        var errors = result.Errors.Select(error => new FieldError(error.Field, error.Code, error.Message)).ToArray();
        var body = ProblemDetailsDocument.Create(result.Status, result.Code, result.Title, result.Detail, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string, errors);
        return Results.Json(body, statusCode: result.Status, contentType: "application/problem+json");
    }

    private static IResult InvalidJson(HttpContext http)
    {
        var body = ProblemDetailsDocument.Create(StatusCodes.Status400BadRequest, "INVALID_JSON", "Invalid JSON", "Request body must be a JSON object.", http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
        return Results.Json(body, statusCode: StatusCodes.Status400BadRequest, contentType: "application/problem+json");
    }

    private static async Task<JsonElement?> ReadBodyAsync(HttpContext http)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(http.Request.Body, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Disallow, MaxDepth = 128 }, http.RequestAborted);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Header(HttpContext http, string name)
        => http.Request.Headers.TryGetValue(name, out var value) ? value.ToString() : null;
}
