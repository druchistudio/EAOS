using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.SaaSManagement.Host.AppConfiguration;

public static class AppConfigurationApi
{
    public static RouteGroupBuilder MapAppConfigurationApi(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/app-configurations");
        group.MapGet("", List);
        group.MapGet("/{id:guid}", Get);
        group.MapPost("", Create);
        group.MapPut("/{id:guid}", Update);
        group.MapPost("/{id:guid}/deprecate", Deprecate);
        return group;
    }

    private static async Task<IResult> List(HttpContext http, AppConfigurationService service, IPlatformExecutionContextAccessor identity, CancellationToken cancellationToken)
    {
        if (identity.Current is null)
            return Map(http, new AppConfigurationOutcome.Unauthenticated(), created: false);
        var query = http.Request.Query;
        var page = ParseOptionalInt(query["page"]);
        var pageSize = ParseOptionalInt(query["pageSize"]);
        if (query.ContainsKey("page") && page is null)
            return Problem(http, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.RequestValidationFailed, "Request validation failed", "One or more fields are invalid.", [new FieldError("page", "PAGE_INVALID", "page must be an integer.")]);
        if (query.ContainsKey("pageSize") && pageSize is null)
            return Problem(http, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.RequestValidationFailed, "Request validation failed", "One or more fields are invalid.", [new FieldError("pageSize", "PAGE_SIZE_INVALID", "pageSize must be an integer.")]);
        var outcome = await service.ListAsync(query["ownerType"], query["scopeType"], query["status"], query["search"], page, pageSize, cancellationToken);
        return Map(http, outcome, created: false);
    }

    private static async Task<IResult> Get(HttpContext http, Guid id, AppConfigurationService service, CancellationToken cancellationToken)
        => Map(http, await service.GetAsync(id, cancellationToken), created: false);

    private static async Task<IResult> Create(HttpContext http, AppConfigurationService service, IPlatformExecutionContextAccessor identity, CancellationToken cancellationToken)
    {
        if (identity.Current is null)
            return Map(http, new AppConfigurationOutcome.Unauthenticated(), created: false);
        var body = await ReadBodyAsync(http);
        if (body is null)
            return Problem(http, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.InvalidJson, "Invalid JSON", "Request body must be a JSON object.");
        return Map(http, await service.CreateAsync(body.Value, cancellationToken), created: true);
    }

    private static async Task<IResult> Update(HttpContext http, Guid id, AppConfigurationService service, IPlatformExecutionContextAccessor identity, CancellationToken cancellationToken)
    {
        if (identity.Current is null)
            return Map(http, new AppConfigurationOutcome.Unauthenticated(), created: false);
        var ifMatch = Header(http, "If-Match");
        if (string.IsNullOrWhiteSpace(ifMatch))
            return Map(http, new AppConfigurationOutcome.PreconditionRequired(), created: false);
        var body = await ReadBodyAsync(http);
        if (body is null)
            return Problem(http, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.InvalidJson, "Invalid JSON", "Request body must be a JSON object.");
        return Map(http, await service.UpdateAsync(id, body.Value, ifMatch, cancellationToken), created: false);
    }

    private static async Task<IResult> Deprecate(HttpContext http, Guid id, AppConfigurationService service, CancellationToken cancellationToken)
    {
        var ifMatch = Header(http, "If-Match");
        return Map(http, await service.DeprecateAsync(id, ifMatch, cancellationToken), created: false);
    }

    public static IResult Map(HttpContext http, AppConfigurationOutcome outcome, bool created)
    {
        switch (outcome)
        {
            case AppConfigurationOutcome.Success success:
                http.Response.Headers.ETag = success.Response.ETag;
                http.Response.Headers.CacheControl = "no-store";
                return created
                    ? Results.Created($"/api/v1/app-configurations/{success.Response.Id}", success.Response)
                    : Results.Ok(success.Response);
            case AppConfigurationOutcome.ListSuccess list:
                http.Response.Headers.CacheControl = "no-store";
                return Results.Ok(list.Response);
            case AppConfigurationOutcome.NotFound:
                return Problem(http, StatusCodes.Status404NotFound, AppConfigurationErrorCodes.ConfigurationNotFound, "Configuration not found", "The configuration does not exist in the trusted platform owner boundary.");
            case AppConfigurationOutcome.ValidationFailed invalid:
                return Problem(http, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.RequestValidationFailed, "Request validation failed", "One or more fields are invalid.", invalid.Errors);
            case AppConfigurationOutcome.KeyConflict:
                return Problem(http, StatusCodes.Status409Conflict, AppConfigurationErrorCodes.ConfigurationKeyConflict, "Configuration key conflict", "A configuration already exists for this owner, scope, and key.");
            case AppConfigurationOutcome.StaleVersion:
                return Problem(http, StatusCodes.Status412PreconditionFailed, AppConfigurationErrorCodes.StaleRowVersion, "Precondition failed", "The configuration changed. Reload it and retry with the current ETag.");
            case AppConfigurationOutcome.PreconditionRequired:
                return Problem(http, StatusCodes.Status428PreconditionRequired, AppConfigurationErrorCodes.PreconditionRequired, "Precondition required", "If-Match is required for this operation.");
            case AppConfigurationOutcome.InvalidPrecondition:
                return Problem(http, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.InvalidPrecondition, "Invalid precondition", "If-Match must be a quoted rowversion ETag.");
            case AppConfigurationOutcome.AlreadyDeprecated:
                return Problem(http, StatusCodes.Status409Conflict, AppConfigurationErrorCodes.AlreadyDeprecated, "Configuration already deprecated", "The configuration is already deprecated.");
            case AppConfigurationOutcome.Unauthenticated:
                return Problem(http, StatusCodes.Status401Unauthorized, AppConfigurationErrorCodes.AuthenticationRequired, "Authentication required", "A trusted platform administrator identity is not established.");
            case AppConfigurationOutcome.FeatureDisabled disabled:
                return Problem(http, StatusCodes.Status501NotImplemented, AppConfigurationErrorCodes.FeatureNotEnabled, "Feature not enabled", disabled.Detail);
            default:
                return Problem(http, StatusCodes.Status500InternalServerError, AppConfigurationErrorCodes.UnexpectedFailure, "Unexpected failure", "The request could not be completed.");
        }
    }

    public static IResult Problem(HttpContext http, int status, string code, string title, string detail, IReadOnlyList<FieldError>? errors = null)
    {
        var body = ProblemDetailsDocument.Create(status, code, title, detail, http.Request.Path.Value ?? "", Trace(http), Correlation(http), errors);
        return Results.Json(body, statusCode: status, contentType: "application/problem+json");
    }

    private static async Task<JsonElement?> ReadBodyAsync(HttpContext http)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(http.Request.Body, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 32
            }, http.RequestAborted);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int? ParseOptionalInt(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : int.TryParse(value, out var parsed) ? parsed : null;

    private static string? Header(HttpContext http, string name)
        => http.Request.Headers.TryGetValue(name, out var value) ? value.ToString() : null;

    private static string Correlation(HttpContext http)
        => http.Items["eaos.correlationId"] as string ?? "";

    private static string Trace(HttpContext http)
        => Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier;
}
