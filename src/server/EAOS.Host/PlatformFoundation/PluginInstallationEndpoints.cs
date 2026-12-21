using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;
using Microsoft.Data.SqlClient;
using EAOS.PluginInstallation;

namespace EAOS.Host.PlatformFoundation;

public static class PluginInstallationEndpoints
{
    public static void MapPlatformPluginInstallation(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/installation");
        if (!string.IsNullOrEmpty(corsPolicy)) group.RequireCors(corsPolicy);

        group.MapGet("/records", (HttpContext http, string? instanceId, IPluginInstallationStore store) =>
            Execute(http, () => Results.Ok(new { items = store.List(instanceId).Select(Summary) })));

        // Release artifacts are global immutable package records, not tenant installations.
        group.MapGet("/release-artifacts", (HttpContext http, string? pluginId, IPluginReleaseArtifactStore store) =>
            Execute(http, () => Results.Ok(new { items = store.List(pluginId) })));

        group.MapGet("/release-artifacts/{artifactId:guid}", (HttpContext http, Guid artifactId,
            PluginReleaseArtifactStagingService service) =>
            Execute(http, () => Results.Ok(service.GetRequired(artifactId))));

        group.MapPost("/release-artifacts/{releaseId:guid}/stage", async (HttpContext http, Guid releaseId,
            PluginReleaseArtifactStagingService service) =>
            await ExecuteAsync(http, async () =>
            {
                var artifact = await service.StageAsync(releaseId, Actor(http), http.RequestAborted);
                return Results.Created($"/api/v1/platform/installation/release-artifacts/{artifact.ArtifactId:D}", artifact);
            }));

        group.MapGet("/records/{installationId:guid}", (HttpContext http, Guid installationId, PluginInstallationService service) =>
            Execute(http, () => Results.Ok(Summary(service.GetRequired(installationId)))));

        group.MapGet("/records/{installationId:guid}/events", (HttpContext http, Guid installationId, IPluginInstallationStore store) =>
            Execute(http, () =>
            {
                if (store.Get(installationId) is null)
                    throw new PluginInstallationException("installation-not-found", "Plugin installation was not found.");
                return Results.Ok(new { items = store.GetEvents(installationId) });
            }));

        group.MapPost("/releases/{releaseId:guid}/stage", async (HttpContext http, Guid releaseId,
            PluginStageRequest request, PluginInstallationService service) =>
            await ExecuteAsync(http, async () =>
            {
                var actor = Actor(http);
                var record = await service.StageAsync(releaseId, request.ApplicationInstanceId ?? "",
                    request.ApplicationCode ?? "", actor, http.RequestAborted);
                return Results.Created($"/api/v1/platform/installation/records/{record.InstallationId:D}", Summary(record));
            }));


        group.MapGet("/records/{installationId:guid}/versions", (HttpContext http, Guid installationId, IPluginVersionManagementStore store) =>
            Execute(http, () =>
            {
                return Results.Ok(new { items = store.ListVersions(installationId) });
            }));

        group.MapGet("/version-operations/{operationId:guid}", (HttpContext http, Guid operationId, IPluginVersionManagementStore store) =>
            Execute(http, () =>
            {
                var operation = store.GetOperation(operationId)
                    ?? throw new PluginInstallationException("operation-not-found", "Plugin version operation was not found.");
                return Results.Ok(new { operation, events = store.GetEvents(operationId), checkpoints = store.GetCheckpoints(operationId) });
            }));

        group.MapPost("/version-operations/{operationId:guid}/execute", async (HttpContext http, Guid operationId,
            PluginVersionUpgradeExecutionService execution) =>
            await ExecuteAsync(http, async () =>
            {
                var operation = await execution.ExecuteAsync(operationId, Actor(http), http.RequestAborted);
                return Results.Ok(new { operation, events = http.RequestServices.GetRequiredService<IPluginVersionManagementStore>().GetEvents(operationId),
                    checkpoints = http.RequestServices.GetRequiredService<IPluginVersionManagementStore>().GetCheckpoints(operationId) });
            }));

        group.MapPost("/version-operations/{operationId:guid}/rollback", async (HttpContext http, Guid operationId,
            PluginVersionRollbackExecutionService execution) =>
            await ExecuteAsync(http, async () =>
            {
                var operation = await execution.ExecuteAsync(operationId, Actor(http), http.RequestAborted);
                var store = http.RequestServices.GetRequiredService<IPluginVersionManagementStore>();
                return Results.Ok(new { operation, events = store.GetEvents(operationId), checkpoints = store.GetCheckpoints(operationId) });
            }));

        group.MapPost("/records/{installationId:guid}/versions", async (HttpContext http, Guid installationId,
            PluginVersionRecordRequest request, PluginVersionOperationOrchestrationService orchestration) =>
            await ExecuteAsync(http, async () =>
            {
                if (!Enum.TryParse<PluginInstallationVersionState>(request.State ?? "Current", true, out var state))
                    throw new PluginInstallationException("invalid-version-state", "Version state must be Current, Previous, or Retained.");
                var record = await orchestration.RecordVersionAsync(installationId, Actor(http),
                    state, http.RequestAborted);
                return Results.Created($"/api/v1/platform/installation/records/{installationId:D}/versions/{record.VersionRecordId:D}", record);
            }));

        group.MapPost("/records/{installationId:guid}/staged-target-versions", async (HttpContext http, Guid installationId,
            PluginStagedTargetVersionRecordRequest request, PluginStagedTargetVersionRecordService service) =>
            await ExecuteAsync(http, async () =>
            {
                var record = await service.RecordAsync(installationId, request.ArtifactId, Actor(http), http.RequestAborted);
                return Results.Created($"/api/v1/platform/installation/records/{installationId:D}/versions/{record.VersionRecordId:D}", record);
            }));

        group.MapPost("/records/{installationId:guid}/version-operations", async (HttpContext http, Guid installationId,
            PluginVersionOperationRequest request, PluginVersionOperationOrchestrationService orchestration) =>
            await ExecuteAsync(http, async () =>
            {
                if (!Enum.TryParse<PluginVersionOperationKind>(request.Kind, true, out var kind))
                    throw new PluginInstallationException("invalid-operation-kind", "Operation kind must be Upgrade or Rollback.");
                var result = await orchestration.RequestAsync(installationId, kind, request.SourceVersionRecordId,
                    request.TargetVersionRecordId, request.IdempotencyKey ?? "", Actor(http), http.RequestAborted);
                return Results.Ok(new { operation = result.Operation, preflight = result.Preflight });
            }));

        group.MapPost("/records/{installationId:guid}/install", async (HttpContext http, Guid installationId,
            PluginInstallationService service) =>
            await ExecuteAsync(http, async () =>
                Results.Ok(Summary(await service.InstallAsync(installationId, Actor(http), http.RequestAborted)))));

        group.MapPost("/records/{installationId:guid}/activate", async (HttpContext http, Guid installationId,
            PluginInstallationService service) =>
            await ExecuteAsync(http, async () =>
                Results.Ok(Summary(await service.ActivateAsync(installationId, Actor(http), http.RequestAborted)))));

        group.MapPost("/records/{installationId:guid}/deactivate", async (HttpContext http, Guid installationId,
            PluginInstallationService service) =>
            await ExecuteAsync(http, async () =>
                Results.Ok(Summary(await service.DeactivateAsync(installationId, Actor(http), http.RequestAborted)))));
    }

    private static object Summary(PluginInstallationRecord item) => new
    {
        item.InstallationId, item.RegistryReleaseId, item.PluginId, item.PluginVersion,
        item.ApplicationInstanceId, item.ApplicationCode, item.PackageSha256,
        status = item.Status.ToString(), item.CreatedAt, item.UpdatedAt,
        item.FailureCode
    };

    private static string Actor(HttpContext http) => http.Items["eaos.smp.administrator"] as string
        ?? throw new OnboardingException(401, "invalid-session", "An authenticated SMP administrator is required.");

    private static void RequireSmpAdministrator(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        var token = header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : "";
        var session = http.RequestServices.GetRequiredService<IdentityAuthenticationService>().RequireSmpAdministrator(token);
        http.Items["eaos.smp.administrator"] = session.UserId;
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RequireSmpAdministrator(http);
            return action();
        }
        catch (OnboardingException ex) { return Error(http, ex.Status, ex.Code, ex.Message); }
        catch (PluginInstallationException ex) { return Error(http, 409, ex.Code, ex.Message); }
        catch (SqlException) { return Error(http, 503, "installation-storage-unavailable", "Plugin installation storage is unavailable."); }
    }

    private static async Task<IResult> ExecuteAsync(HttpContext http, Func<Task<IResult>> action)
    {
        try
        {
            RequireSmpAdministrator(http);
            return await action();
        }
        catch (OnboardingException ex) { return Error(http, ex.Status, ex.Code, ex.Message); }
        catch (PluginInstallationException ex) { return Error(http, 409, ex.Code, ex.Message); }
        catch (SqlException ex) { return Error(http, 503, "installation-storage-unavailable", "Plugin installation storage is unavailable."); }
    }

    private static IResult Error(HttpContext http, int status, string code, string detail)
    {
        var body = ProblemDetailsDocument.Create(status, code, "Plugin installation rejected", detail,
            http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
            http.Items["eaos.correlationId"] as string);
        return Results.Json(body, statusCode: status, contentType: "application/problem+json");
    }
}

public sealed class PluginStageRequest
{
    public string? ApplicationInstanceId { get; set; }
    public string? ApplicationCode { get; set; }
}
