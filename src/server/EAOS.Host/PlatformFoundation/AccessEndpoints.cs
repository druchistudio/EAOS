using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class AccessEndpoints
{
    public static void MapPlatformAccess(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/access");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/me", (HttpContext http, OnboardingService service) => Execute(http, () => Results.Ok(service.Profile(Actor(http, service)))));
        group.MapPost("/session", (HttpContext http, OnboardingService service) => Execute(http, () =>
        {
            var actor = Actor(http, service);
            var expires = actor.ExpiresAt ?? DateTimeOffset.UtcNow.AddHours(8);
            return Results.Ok(service.Start(actor, actor.TokenId, expires));
        }));
        group.MapPost("/sessions/{sessionId}/end", (HttpContext http, string sessionId, OnboardingService service) => Execute(http, () =>
        {
            Actor(http, service);
            service.End(sessionId);
            return Results.NoContent();
        }));
        group.MapGet("/instances/{instanceId}/memberships", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Memberships(Actor(http, service), instanceId, applicationCode))));
        group.MapPost("/instances/{instanceId}/invitations", (HttpContext http, string instanceId, string? applicationCode, InvitationRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Invite(Actor(http, service), instanceId, applicationCode, request.Issuer, request.Subject, request.DisplayName, request.RoleIds))));
        group.MapPost("/instances/{instanceId}/memberships/{membershipId}/activate", (HttpContext http, string instanceId, string membershipId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.SetMembershipStatus(Actor(http, service), instanceId, applicationCode, membershipId, "Active"))));
        group.MapPost("/instances/{instanceId}/memberships/{membershipId}/suspend", (HttpContext http, string instanceId, string membershipId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.SetMembershipStatus(Actor(http, service), instanceId, applicationCode, membershipId, "Suspended"))));
        group.MapPost("/instances/{instanceId}/memberships/{membershipId}/revoke", (HttpContext http, string instanceId, string membershipId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.SetMembershipStatus(Actor(http, service), instanceId, applicationCode, membershipId, "Revoked"))));
        group.MapGet("/instances/{instanceId}/roles", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Roles(Actor(http, service), instanceId, applicationCode))));
        group.MapPost("/instances/{instanceId}/roles", (HttpContext http, string instanceId, string? applicationCode, RoleRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.SaveRole(Actor(http, service), instanceId, applicationCode, null, request.Name, request.Permissions ?? []))));
        group.MapPut("/instances/{instanceId}/roles/{roleId}", (HttpContext http, string instanceId, string roleId, string? applicationCode, RoleRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.SaveRole(Actor(http, service), instanceId, applicationCode, roleId, request.Name, request.Permissions ?? []))));
        group.MapPost("/instances/{instanceId}/roles/{roleId}/revoke", (HttpContext http, string instanceId, string roleId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.RevokeRole(Actor(http, service), instanceId, applicationCode, roleId); return Results.NoContent(); }));
        group.MapPost("/instances/{instanceId}/memberships/{membershipId}/roles/{roleId}", (HttpContext http, string instanceId, string membershipId, string roleId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.AssignRole(Actor(http, service), instanceId, applicationCode, membershipId, roleId, true); return Results.NoContent(); }));
        group.MapDelete("/instances/{instanceId}/memberships/{membershipId}/roles/{roleId}", (HttpContext http, string instanceId, string membershipId, string roleId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.AssignRole(Actor(http, service), instanceId, applicationCode, membershipId, roleId, false); return Results.NoContent(); }));
        group.MapPut("/instances/{instanceId}/memberships/{membershipId}/permissions", (HttpContext http, string instanceId, string membershipId, string? applicationCode, PermissionAssignmentRequest request, OnboardingService service) =>
            Execute(http, () => { service.SetUserPermissions(Actor(http, service), instanceId, applicationCode, membershipId, request.Grants ?? [], request.Denials ?? []); return Results.NoContent(); }));
        group.MapGet("/instances/{instanceId}/memberships/{membershipId}/effective", (HttpContext http, string instanceId, string membershipId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.EffectiveAccess(Actor(http, service), instanceId, applicationCode, membershipId))));
        group.MapGet("/instances/{instanceId}/audit", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.AuditHistory(Actor(http, service), instanceId, applicationCode))));
        group.MapPost("/instances/{instanceId}/development/fixtures", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.BootstrapDevelopmentFixtures(instanceId, applicationCode); return Results.NoContent(); }));
    }

    private static AccessActor Actor(HttpContext http, OnboardingService service) => RequestIdentity.Resolve(http, service);

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            return action();
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(
                exception.Status,
                exception.Code,
                "Access rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}

public sealed class InvitationRequest
{
    public string? Issuer { get; set; }
    public string? Subject { get; set; }
    public string? DisplayName { get; set; }
    public List<string>? RoleIds { get; set; }
}

public sealed class RoleRequest
{
    public string? Name { get; set; }
    public List<string>? Permissions { get; set; }
}

public sealed class PermissionAssignmentRequest
{
    public List<string>? Grants { get; set; }
    public List<string>? Denials { get; set; }
}

public sealed class SyncRequest
{
    public EntitlementSnapshot? Snapshot { get; set; }
}
