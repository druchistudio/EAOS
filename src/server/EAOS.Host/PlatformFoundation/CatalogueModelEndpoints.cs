using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;
using EAOS.Infrastructure.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class CatalogueModelEndpoints
{
    public static void MapCatalogueModels(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/catalogue");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/plugins", (HttpContext http) => Execute(http, () =>
            Results.Ok(new { items = CatalogueModelStore.ListPlugins(SaaSManagementConnection.Resolve()) })));
        group.MapGet("/plugins/{pluginId}/models", (HttpContext http, string pluginId) => Execute(http, () =>
            Results.Ok(new { items = CatalogueModelStore.ListModels(SaaSManagementConnection.Resolve(), pluginId) })));
        group.MapGet("/plugins/{pluginId}/models/{entityId}", (HttpContext http, string pluginId, string entityId) => Execute(http, () =>
            Results.Ok(CatalogueModelStore.Open(SaaSManagementConnection.Resolve(), pluginId, entityId))));
        group.MapPut("/plugins/{pluginId}/models", (HttpContext http, string pluginId, CatalogueModelRequest? request) => Execute(http, () =>
        {
            var saved = CatalogueModelStore.Save(SaaSManagementConnection.Resolve(), pluginId, ToInput(pluginId, request));
            CatalogueDatabase.ReloadBound();
            return Results.Ok(new { items = saved });
        }));
        group.MapDelete("/plugins/{pluginId}/models/{entityId}", (HttpContext http, string pluginId, string entityId) => Execute(http, () =>
        {
            CatalogueModelStore.Delete(SaaSManagementConnection.Resolve(), pluginId, entityId);
            CatalogueDatabase.ReloadBound();
            return Results.NoContent();
        }));
    }

    private static CatalogueModelInput ToInput(string pluginId, CatalogueModelRequest? request)
    {
        if (request is null)
            throw new CatalogueModelException(400, "MODEL_REQUIRED", "A model is required.");
        if (!string.IsNullOrWhiteSpace(request.PluginId) && !string.Equals(request.PluginId.Trim(), pluginId, StringComparison.Ordinal))
            throw new CatalogueModelException(400, "MODEL_OWNERSHIP", "The model plugin does not match the catalogue plugin.");
        return new CatalogueModelInput(
            request.EntityId ?? "",
            request.Name ?? "",
            request.Description ?? "",
            (request.Fields ?? []).Select(field => new CatalogueFieldInput(
                field.FieldId ?? "",
                field.DisplayLabel ?? "",
                field.DataType ?? "",
                field.Required,
                field.Precision,
                field.Scale,
                field.ReadOnly)).ToArray());
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RejectClientDatabase(http);
            RequireSmpSession(http);
            return action();
        }
        catch (CatalogueModelException exception)
        {
            return Problem(http, exception.Status, exception.Code, exception.Message);
        }
        catch (OnboardingException exception)
        {
            return Problem(http, exception.Status, exception.Code, exception.Message);
        }
        catch (MetadataRegistrationException exception)
        {
            return Problem(http, StatusCodes.Status400BadRequest, "MODEL_INVALID", exception.Message);
        }
    }

    private static void RequireSmpSession(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        var token = header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : "";
        http.RequestServices.GetRequiredService<IdentityAuthenticationService>().RequireSmpAdministrator(token);
    }

    private static void RejectClientDatabase(HttpContext http)
    {
        foreach (var key in http.Request.Query.Keys)
        {
            if (key.Equals("database", StringComparison.OrdinalIgnoreCase) || key.Equals("connectionString", StringComparison.OrdinalIgnoreCase))
                throw new OnboardingException(400, "untrusted-authority", "The application database is resolved by the server.");
        }
    }

    private static IResult Problem(HttpContext http, int status, string code, string detail)
    {
        var body = ProblemDetailsDocument.Create(status, code, "Catalogue models rejected", detail, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
        return Results.Json(body, statusCode: status, contentType: "application/problem+json");
    }
}

public sealed class CatalogueModelRequest
{
    public string? DefinitionId { get; set; }
    public string? EntityId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? PluginId { get; set; }
    public List<CatalogueFieldRequest>? Fields { get; set; }
}

public sealed class CatalogueFieldRequest
{
    public string? DeclarationId { get; set; }
    public string? FieldId { get; set; }
    public string? DisplayLabel { get; set; }
    public string? DataType { get; set; }
    public bool Required { get; set; }
    public int? Precision { get; set; }
    public int? Scale { get; set; }
    public bool ReadOnly { get; set; }
}
