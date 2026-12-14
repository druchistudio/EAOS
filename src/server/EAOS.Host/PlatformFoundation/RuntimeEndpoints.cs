using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class RuntimeEndpoints
{
    public static void MapPlatformRuntime(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/runtime/instances/{instanceId}");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeMetadata(instanceId, applicationCode, Actor(http, service)))));
        group.MapGet("/dashboard", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeDashboard(instanceId, applicationCode, Actor(http, service)))));
        group.MapPost("/plugins/{pluginId}/activate", (HttpContext http, string instanceId, string pluginId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.ActivatePlugin(instanceId, applicationCode, pluginId, Actor(http, service)))));
        group.MapPost("/plugins/{pluginId}/deactivate", (HttpContext http, string instanceId, string pluginId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.DeactivatePlugin(instanceId, applicationCode, pluginId, Actor(http, service)))));
        group.MapGet("/entitlement", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.IssueFor(instanceId, applicationCode, Actor(http, service)))));
        group.MapPost("/authorization/sync", (HttpContext http, string instanceId, string? applicationCode, SyncRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Synchronize(Actor(http, service), instanceId, applicationCode, request.Snapshot))));
        group.MapPost("/commands/replay", (HttpContext http, string instanceId, string? applicationCode, QueuedCommand command, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.ReplayCommand(Actor(http, service), instanceId, applicationCode, command))));
        group.MapGet("/commands/rejected", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RejectedCommands(Actor(http, service), instanceId, applicationCode))));
        group.MapGet("/entities/{routeKey}/records", (HttpContext http, string instanceId, string routeKey, string? applicationCode, string? search, string? sort, string? direction, string? sorts, string? groupBy, int? page, int? pageSize, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeRecords(instanceId, applicationCode, routeKey, new RuntimeListRequest
            {
                Search = search,
                Sort = sort,
                Direction = direction,
                Sorts = ParseSorts(sorts),
                Group = groupBy ?? http.Request.Query["group"].ToString(),
                Page = page ?? 1,
                PageSize = pageSize ?? 25,
                Filters = Filters(http)
            }, Actor(http, service)))));
        group.MapGet("/entities/{routeKey}/list-preferences", (HttpContext http, string instanceId, string routeKey, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { preference = service.ReadListPreference(instanceId, applicationCode, routeKey, Actor(http, service)) })));
        group.MapPut("/entities/{routeKey}/list-preferences", (HttpContext http, string instanceId, string routeKey, string? applicationCode, ListViewPreference preference, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { preference = service.SaveListPreference(instanceId, applicationCode, routeKey, preference, Actor(http, service)) })));
        group.MapDelete("/entities/{routeKey}/records/{recordId}", (HttpContext http, string instanceId, string routeKey, string recordId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeDelete(instanceId, applicationCode, routeKey, recordId, Actor(http, service)))));
        group.MapGet("/entities/{routeKey}/records/{recordId}", (HttpContext http, string instanceId, string routeKey, string recordId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeRecord(instanceId, applicationCode, routeKey, recordId, Actor(http, service)))));
        group.MapPost("/entities/{routeKey}/records", (HttpContext http, string instanceId, string routeKey, string? applicationCode, RuntimeSaveRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeSave(instanceId, applicationCode, routeKey, null, request, Actor(http, service)))));
        group.MapPut("/entities/{routeKey}/records/{recordId}", (HttpContext http, string instanceId, string routeKey, string recordId, string? applicationCode, RuntimeSaveRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeSave(instanceId, applicationCode, routeKey, recordId, request, Actor(http, service)))));
        group.MapGet("/entities/{routeKey}/lookups/{fieldId}", (HttpContext http, string instanceId, string routeKey, string fieldId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { items = service.RuntimeLookups(instanceId, applicationCode, routeKey, fieldId, Actor(http, service)) })));
        group.MapPost("/entities/{routeKey}/commands/{commandId}", (HttpContext http, string instanceId, string routeKey, string commandId, string? applicationCode, RuntimeSaveRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RuntimeCommand(instanceId, applicationCode, routeKey, commandId, request, Actor(http, service)))));
    }

    public static void MapEntitlementCatalogue(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/entitlements");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);
        group.MapGet("/catalogue", (string? applicationCode, OnboardingService service) => Results.Ok(service.FeatureContracts(applicationCode)));
        group.MapGet("/verification-key", (OnboardingService service) => Results.Ok(new { keyId = service.EntitlementKeyId(), publicKey = service.EntitlementPublicKey(), keys = service.VerificationKeys() }));
    }

    private static IReadOnlyList<RuntimeSort> ParseSorts(string? sorts)
    {
        if (string.IsNullOrWhiteSpace(sorts))
            return [];
        var parsed = new List<RuntimeSort>();
        foreach (var part in sorts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bits = part.Split(':', 2, StringSplitOptions.TrimEntries);
            if (string.IsNullOrWhiteSpace(bits[0]))
                continue;
            var direction = bits.Length > 1 && bits[1].Equals("desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
            parsed.Add(new RuntimeSort(bits[0], direction));
        }

        return parsed;
    }

    private static Dictionary<string, string?> Filters(HttpContext http)
    {
        var filters = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var pair in http.Request.Query)
        {
            if (pair.Key.StartsWith("f.", StringComparison.Ordinal) && pair.Key.Length > 2)
                filters[pair.Key[2..]] = pair.Value.ToString();
        }

        return filters;
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RequestIdentity.RejectUntrusted(http);
            return action();
        }
        catch (RuntimeValidationException exception)
        {
            return Results.Json(new
            {
                code = exception.Code,
                title = "The record was not saved",
                detail = exception.Message,
                fields = exception.Fields.Select(field => new { fieldId = field.FieldId, message = field.Message })
            }, statusCode: 400);
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(
                exception.Status,
                exception.Code,
                "Runtime rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }

    private static AccessActor Actor(HttpContext http, OnboardingService service) => RequestIdentity.Resolve(http, service);
}
