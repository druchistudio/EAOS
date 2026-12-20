using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformAuthoring;

public static class PlatformAuthoringEndpoints
{
    public static void MapPlatformAuthoring(this WebApplication app, string? corsPolicy = null)
    {
        var group = app.MapGroup("/api/v1/platform/authoring");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);
        group.MapGet("/applications", (HttpContext http, PlatformAuthoringService service) =>
            Execute(http, () => Results.Ok(new { items = service.List() })));
        group.MapPost("/applications", Create);
        group.MapPut("/applications/{applicationId}", Update);
        group.MapDelete("/applications/{applicationId}", Delete);
        group.MapGet("/applications/{applicationId}", Open);
        group.MapGet("/applications/{applicationId}/composition", ReadComposition);
        group.MapPut("/applications/{applicationId}/composition", SaveComposition);
        group.MapGet("/applications/{applicationId}/available-plugins", AvailablePlugins);
        group.MapPost("/applications/{applicationId}/plugins", PluginDefinitionMoved);
        group.MapPost("/applications/{applicationId}/entities", DefineEntity);
        group.MapGet("/applications/{applicationId}/preview", Preview);
        group.MapGet("/plugins", (HttpContext http, PlatformAuthoringService service) =>
            Execute(http, () => Results.Ok(new { items = service.ListPlugins() })));
        group.MapPost("/plugins", CreatePlugin);
        group.MapGet("/plugins/{pluginId}", OpenPlugin);
        group.MapPut("/plugins/{pluginId}", UpdatePlugin);
        group.MapDelete("/plugins/{pluginId}", DeletePlugin);
        group.MapGet("/plugins/{pluginId}/entities", ListPluginEntities);
        group.MapPut("/plugins/{pluginId}/entities", SavePluginEntity);
        group.MapDelete("/plugins/{pluginId}/entities/{entityId}", DeletePluginEntity);
        group.MapGet("/plugins/{pluginId}/relationships", ListPluginRelationships);
        group.MapPut("/plugins/{pluginId}/relationships", SavePluginRelationship);
        group.MapGet("/plugins/{pluginId}/forms", ListPluginForms);
        group.MapGet("/plugins/{pluginId}/lists", ListPluginLists);
        group.MapPut("/plugins/{pluginId}/forms", SavePluginForm);
        group.MapPut("/plugins/{pluginId}/lists", SavePluginListTable);
    }

    private static IResult PluginDefinitionMoved(HttpContext http) =>
        Problem(
            http,
            StatusCodes.Status400BadRequest,
            "PLUGIN_DEFINITION_MOVED",
            "Plugin definitions are catalogue records",
            "Create the plugin with POST /api/v1/platform/authoring/plugins. Compose it with PUT /api/v1/platform/authoring/applications/{applicationId}/composition. This route no longer stores a plugin definition.");

    private static IResult Create(HttpContext http, PlatformAuthoringService service, CreateApplicationRequest? request) =>
        Execute(http, () => Respond(http, service.CreateApplication(request ?? new CreateApplicationRequest()), StatusCodes.Status201Created));

    private static IResult Update(HttpContext http, PlatformAuthoringService service, string applicationId, UpdateApplicationRequest? request) =>
        Execute(http, () => Respond(http, service.UpdateApplication(applicationId, request ?? new UpdateApplicationRequest()), StatusCodes.Status200OK));

    private static IResult Delete(HttpContext http, PlatformAuthoringService service, string applicationId) =>
        Execute(http, () => Respond(http, service.DeleteApplication(applicationId), StatusCodes.Status204NoContent));

    private static IResult Open(HttpContext http, PlatformAuthoringService service, string applicationId) =>
        Execute(http, () => Respond(http, service.Open(applicationId), StatusCodes.Status200OK));

    private static IResult ReadComposition(HttpContext http, PlatformAuthoringService service, string applicationId) =>
        Execute(http, () =>
        {
            var composition = service.GetComposition(applicationId);
            return composition is null ? NotFound(http) : Results.Ok(composition);
        });

    private static IResult SaveComposition(HttpContext http, PlatformAuthoringService service, string applicationId, SaveCompositionRequest? request) =>
        Execute(http, () => Respond(http, service.SaveComposition(applicationId, request ?? new SaveCompositionRequest()), StatusCodes.Status200OK));

    private static IResult AvailablePlugins(HttpContext http, PlatformAuthoringService service, string applicationId) =>
        Execute(http, () =>
        {
            var plugins = service.ListAvailablePlugins(applicationId);
            return plugins is null ? NotFound(http) : Results.Ok(new { items = plugins });
        });

    private static IResult CreatePlugin(HttpContext http, PlatformAuthoringService service, UpsertPluginRequest? request) =>
        Execute(http, () => Catalogue(http, service.CreatePlugin(request ?? new UpsertPluginRequest()), StatusCodes.Status201Created));

    private static IResult OpenPlugin(HttpContext http, PlatformAuthoringService service, string pluginId) =>
        Execute(http, () => Catalogue(http, service.OpenPlugin(pluginId), StatusCodes.Status200OK));

    private static IResult UpdatePlugin(HttpContext http, PlatformAuthoringService service, string pluginId, UpsertPluginRequest? request) =>
        Execute(http, () => Catalogue(http, service.UpdatePlugin(pluginId, request ?? new UpsertPluginRequest()), StatusCodes.Status200OK));

    private static IResult DeletePlugin(HttpContext http, PlatformAuthoringService service, string pluginId) =>
        Execute(http, () => Catalogue(http, service.DeletePlugin(pluginId), StatusCodes.Status204NoContent));

    private static IResult DefineEntity(HttpContext http, PlatformAuthoringService service, string applicationId, DefineEntityRequest? request) =>
        Execute(http, () => Respond(http, service.DefineEntity(applicationId, request ?? new DefineEntityRequest()), StatusCodes.Status200OK));

    private static IResult ListPluginEntities(HttpContext http, PlatformAuthoringService service, string pluginId) =>
        Execute(http, () => Entities(http, service.ListPluginEntities(pluginId), StatusCodes.Status200OK));

    private static IResult SavePluginEntity(HttpContext http, PlatformAuthoringService service, string pluginId, DefineEntityRequest? request) =>
        Execute(http, () => Entities(http, service.SavePluginEntity(pluginId, request ?? new DefineEntityRequest()), StatusCodes.Status200OK));

    private static IResult DeletePluginEntity(HttpContext http, PlatformAuthoringService service, string pluginId, string entityId) =>
        Execute(http, () => Entities(http, service.DeletePluginEntity(pluginId, entityId), StatusCodes.Status204NoContent));

    private static IResult ListPluginRelationships(HttpContext http, PlatformAuthoringService service, string pluginId) =>
        Execute(http, () => Metadata(http, service.ListPluginRelationships(pluginId), StatusCodes.Status200OK));

    private static IResult SavePluginRelationship(HttpContext http, PlatformAuthoringService service, string pluginId, SaveRelationshipMetadataRequest? request) =>
        Execute(http, () => Metadata(http, service.SavePluginRelationship(pluginId, request ?? new SaveRelationshipMetadataRequest()), StatusCodes.Status200OK));

    private static IResult ListPluginForms(HttpContext http, PlatformAuthoringService service, string pluginId) =>
        Execute(http, () => Metadata(http, service.ListPluginForms(pluginId), StatusCodes.Status200OK));

    private static IResult ListPluginLists(HttpContext http, PlatformAuthoringService service, string pluginId) =>
        Execute(http, () => Metadata(http, service.ListPluginLists(pluginId), StatusCodes.Status200OK));

    private static IResult SavePluginForm(HttpContext http, PlatformAuthoringService service, string pluginId, SaveFormMetadataRequest? request) =>
        Execute(http, () => Metadata(http, service.SavePluginForm(pluginId, request ?? new SaveFormMetadataRequest()), StatusCodes.Status200OK));

    private static IResult SavePluginListTable(HttpContext http, PlatformAuthoringService service, string pluginId, SaveListTableMetadataRequest? request) =>
        Execute(http, () => Metadata(http, service.SavePluginListTable(pluginId, request ?? new SaveListTableMetadataRequest()), StatusCodes.Status200OK));

    private static IResult Metadata(HttpContext http, PluginMetadataOutcome outcome, int successStatus)
    {
        if (outcome.Kind is AuthoringOutcomeKind.Saved or AuthoringOutcomeKind.Opened)
            return Results.Json(new { items = outcome.Definitions }, statusCode: successStatus);
        if (outcome.Kind == AuthoringOutcomeKind.NotFound)
        {
            var entityMissing = outcome.ProblemCode == "ENTITY_NOT_FOUND";
            return Problem(http, StatusCodes.Status404NotFound,
                entityMissing ? "ENTITY_NOT_FOUND" : "PLUGIN_NOT_FOUND",
                entityMissing ? "Entity not found" : "Plugin not found",
                entityMissing ? "No entity with this id is saved for the plugin." : "No catalogue plugin is saved for this plugin id.");
        }
        return Problem(http, StatusCodes.Status400BadRequest, outcome.ProblemCode,
            "Metadata authoring rejected", "The metadata definition was not saved.",
            outcome.Diagnostics.Select(static item => new FieldError(item.Path, item.Code, item.Message)).ToArray(),
            outcome.Diagnostics);
    }

    private static IResult Entities(HttpContext http, PluginEntityOutcome outcome, int successStatus)
    {
        if (outcome.Kind == AuthoringOutcomeKind.Deleted)
            return Results.NoContent();
        if (outcome.Kind is AuthoringOutcomeKind.Saved or AuthoringOutcomeKind.Opened)
            return Results.Json(new { items = outcome.Entities }, statusCode: successStatus);
        if (outcome.Kind == AuthoringOutcomeKind.NotFound)
        {
            return outcome.ProblemCode == "ENTITY_NOT_FOUND"
                ? Problem(http, StatusCodes.Status404NotFound, "ENTITY_NOT_FOUND", "Entity not found", "No entity with this id is saved for the plugin.")
                : Problem(http, StatusCodes.Status404NotFound, "PLUGIN_NOT_FOUND", "Plugin not found", "No catalogue plugin is saved for this plugin id.");
        }

        return Problem(
            http,
            StatusCodes.Status400BadRequest,
            outcome.ProblemCode,
            "Authoring rejected",
            "The entity was not saved.",
            outcome.Diagnostics.Select(static item => new FieldError(item.Path, item.Code, item.Message)).ToArray(),
            outcome.Diagnostics);
    }

    private static IResult Preview(HttpContext http, PlatformAuthoringService service, string applicationId) =>
        Execute(http, () =>
        {
            var preview = service.Preview(applicationId);
            return preview is null ? NotFound(http) : Results.Ok(preview);
        });

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or JsonException or UnauthorizedAccessException)
        {
            return Problem(
                http,
                StatusCodes.Status500InternalServerError,
                "AUTHORING_STORE_FAILED",
                "Authoring store failed",
                "EAOS.Host could not read or write the authoring draft.");
        }
    }

    private static IResult Catalogue(HttpContext http, CatalogueOutcome outcome, int successStatus)
    {
        if (outcome.Kind == AuthoringOutcomeKind.Deleted)
            return Results.NoContent();
        if (outcome.Kind is AuthoringOutcomeKind.Saved or AuthoringOutcomeKind.Opened)
            return Results.Json(outcome.Plugin, statusCode: successStatus);
        if (outcome.Kind == AuthoringOutcomeKind.NotFound)
            return Problem(http, StatusCodes.Status404NotFound, "PLUGIN_NOT_FOUND", "Plugin not found", "No catalogue plugin is saved for this plugin id.");
        return Problem(
            http,
            StatusCodes.Status400BadRequest,
            outcome.ProblemCode,
            "Plugin catalogue rejected",
            "The catalogue was not changed.",
            outcome.Diagnostics.Select(static item => new FieldError(item.Path, item.Code, item.Message)).ToArray(),
            outcome.Diagnostics);
    }

    private static IResult Respond(HttpContext http, AuthoringOutcome outcome, int successStatus)
    {
        if (outcome.Kind == AuthoringOutcomeKind.Deleted)
            return Results.NoContent();
        if (outcome.Kind is AuthoringOutcomeKind.Saved or AuthoringOutcomeKind.Opened)
            return Results.Json(outcome.Draft, statusCode: successStatus);
        if (outcome.Kind == AuthoringOutcomeKind.NotFound)
            return NotFound(http);
        return Problem(
            http,
            StatusCodes.Status400BadRequest,
            "AUTHORING_REJECTED",
            "Authoring rejected",
            "The draft was not saved.",
            outcome.Diagnostics.Select(static item => new FieldError(item.Path, item.Code, item.Message)).ToArray(),
            outcome.Diagnostics);
    }

    private static IResult NotFound(HttpContext http) =>
        Problem(http, StatusCodes.Status404NotFound, "APPLICATION_NOT_FOUND", "Application draft not found", "No authoring draft is saved for this application id.");

    private static IResult Problem(
        HttpContext http,
        int status,
        string code,
        string title,
        string detail,
        IReadOnlyList<FieldError>? errors = null,
        IReadOnlyList<AuthoringDiagnostic>? diagnostics = null)
    {
        var body = ProblemDetailsDocument.Create(
            status,
            code,
            title,
            detail,
            http.Request.Path.Value ?? "",
            Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
            http.Items["eaos.correlationId"] as string,
            errors);
        if (diagnostics is { Count: > 0 })
            body["diagnostics"] = diagnostics;
        return Results.Json(body, statusCode: status, contentType: "application/problem+json");
    }
}
