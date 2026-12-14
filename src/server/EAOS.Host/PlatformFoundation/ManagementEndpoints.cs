using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class ManagementEndpoints
{
    public static void MapPlatformManagement(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/management");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/plugins", (HttpContext http, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementPlugins(Actor(http), Permission(http)) })));
        group.MapGet("/plugins/{pluginId}", (HttpContext http, string pluginId, OnboardingService service) => Execute(http, () => Results.Ok(service.ManagementPlugin(Actor(http), Permission(http), pluginId))));
        group.MapGet("/applications", (HttpContext http, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementApplications(Actor(http), Permission(http)) })));
        group.MapGet("/applications/{applicationCode}", (HttpContext http, string applicationCode, OnboardingService service) => Execute(http, () => Results.Ok(service.ManagementApplication(Actor(http), Permission(http), applicationCode))));
        group.MapPost("/applications/{applicationCode}/composition/preview", (HttpContext http, string applicationCode, CompositionPreviewRequest request, OnboardingService service) => Execute(http, () => Results.Ok(service.PreviewComposition(Actor(http), Permission(http), applicationCode, request))));
        group.MapGet("/plans", (HttpContext http, string? applicationCode, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementPlans(Actor(http), Permission(http), applicationCode) })));
        group.MapPost("/plans", (HttpContext http, PlanDraftRequest request, OnboardingService service) => Execute(http, () => Results.Ok(service.SavePlan(Actor(http), Permission(http), request, true))));
        group.MapPut("/plans/{planId}", (HttpContext http, string planId, PlanDraftRequest request, OnboardingService service) => Execute(http, () =>
        {
            request.Id = planId;
            return Results.Ok(service.SavePlan(Actor(http), Permission(http), request, false));
        }));
        group.MapGet("/entitlements", (HttpContext http, string? applicationCode, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementPlans(Actor(http), Permission(http), applicationCode) })));
        group.MapGet("/tenants", (HttpContext http, string? search, string? status, string? sort, int? page, int? pageSize, OnboardingService service) => Execute(http, () => Results.Ok(service.ManagementTenants(Actor(http), Permission(http), search, status, sort, page, pageSize))));
        group.MapGet("/tenants/{tenantId}", (HttpContext http, string tenantId, OnboardingService service) => Execute(http, () => Results.Ok(service.ManagementTenant(Actor(http), Permission(http), tenantId))));
        group.MapPost("/tenants/{tenantId}/status", (HttpContext http, string tenantId, TenantStatusRequest request, OnboardingService service) => Execute(http, () => Results.Ok(service.SetTenantStatus(Actor(http), Permission(http), tenantId, request.Status))));
        group.MapGet("/instances", (HttpContext http, string? tenantId, string? applicationCode, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementInstances(Actor(http), Permission(http), tenantId, applicationCode) })));
        group.MapGet("/instances/{instanceId}", (HttpContext http, string instanceId, OnboardingService service) => Execute(http, () => Results.Ok(service.ManagementInstance(Actor(http), Permission(http), instanceId))));
        group.MapPost("/instances/{instanceId}/provisioning/retry", (HttpContext http, string instanceId, OnboardingService service) => Execute(http, () => Results.Ok(service.RetryProvisioning(Actor(http), Permission(http), instanceId))));
        group.MapGet("/databases", (HttpContext http, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementDatabases(Actor(http), Permission(http)) })));
        group.MapGet("/migrations", (HttpContext http, string? tenantId, string? applicationCode, string? instanceId, string? pluginId, string? status, OnboardingService service) => Execute(http, () => Results.Ok(new { items = service.ManagementMigrations(Actor(http), Permission(http), tenantId, applicationCode, instanceId, pluginId, status) })));
        group.MapGet("/lists/{listId}/preferences", (HttpContext http, string listId, OnboardingService service) => Execute(http, () => Results.Ok(new { preference = service.ReadManagementListPreference(Actor(http), Permission(http), listId) })));
        group.MapPut("/lists/{listId}/preferences", (HttpContext http, string listId, ListViewPreference preference, OnboardingService service) => Execute(http, () => Results.Ok(service.SaveManagementListPreference(Actor(http), Permission(http), listId, preference))));
        group.MapPost("/provisioning/mode", (HttpContext http, ProvisioningModeRequest request, OnboardingService service) => Execute(http, () => Results.Ok(new { mode = service.SetDefaultProvisioningMode(Actor(http), Permission(http), request.Mode) })));
        group.MapPost("/instances/{instanceId}/provisioning/mode", (HttpContext http, string instanceId, ProvisioningModeRequest request, OnboardingService service) => Execute(http, () => Results.Ok(new { mode = service.SetInstanceProvisioningMode(Actor(http), Permission(http), instanceId, request.Mode) })));
        group.MapPost("/instances/{instanceId}/domains", (HttpContext http, string instanceId, CustomDomainRequest request, OnboardingService service) => Execute(http, () => Results.Ok(new { hostname = request.Hostname, verificationToken = service.BeginCustomDomain(Actor(http), Permission(http), instanceId, request.Hostname) })));
        group.MapPost("/instances/{instanceId}/domains/verify", (HttpContext http, string instanceId, CustomDomainVerificationRequest request, OnboardingService service) => Execute(http, () => Results.Ok(service.ConfirmCustomDomain(Actor(http), Permission(http), instanceId, request.Hostname, request.ObservedTxt))));
        group.MapPost("/instances/{instanceId}/connection-profile", (HttpContext http, string instanceId, ConnectionProfileRequest request, OnboardingService service) => Execute(http, () => Results.Ok(new { profileId = service.RegisterConnectionProfile(Actor(http), Permission(http), instanceId, request.Name, request.SecretReference) })));
    }

    public sealed class ProvisioningModeRequest
    {
        public string? Mode { get; set; }
    }

    public sealed class CustomDomainRequest
    {
        public string? Hostname { get; set; }
    }

    public sealed class CustomDomainVerificationRequest
    {
        public string? Hostname { get; set; }
        public string? ObservedTxt { get; set; }
    }

    public sealed class ConnectionProfileRequest
    {
        public string? Name { get; set; }
        public string? SecretReference { get; set; }
    }

    private static void RequireSmpSession(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        var token = header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : "";
        var session = http.RequestServices.GetRequiredService<IdentityAuthenticationService>().RequireSmpAdministrator(token);
        http.Items["eaos.smp.administrator"] = session.UserId;
    }

    private static string? Actor(HttpContext http) => http.Items["eaos.smp.administrator"] as string;

    private static string Permission(HttpContext http) => ManagementAuthorization.Permission;

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RejectClientDatabase(http);
            RequireSmpSession(http);
            return action();
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(exception.Status, exception.Code, "Platform management rejected", exception.Message, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier, http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }

    private static void RejectClientDatabase(HttpContext http)
    {
        foreach (var key in http.Request.Query.Keys)
        {
            if (key.Equals("database", StringComparison.OrdinalIgnoreCase) || key.Equals("connectionString", StringComparison.OrdinalIgnoreCase))
                throw new OnboardingException(400, "untrusted-authority", "The application database is resolved by the server.");
        }
    }
}

public sealed class TenantStatusRequest
{
    public string? Status { get; set; }
}
