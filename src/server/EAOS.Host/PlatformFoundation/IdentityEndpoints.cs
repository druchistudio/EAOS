using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class IdentityEndpoints
{
    public static void MapPlatformIdentity(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/identity");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapPost("/login", (HttpContext http, IdentityLoginRequest request, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                var host = onboarding.ResolveRequest(http.Request.Host.Value, http.Request.Headers["X-Forwarded-Host"].ToString(), http.Connection.RemoteIpAddress?.ToString());
                return Credential(authentication.SignInForHost(host, request.Username ?? "", request.Password ?? ""));
            }));
        group.MapPost("/smp/login", (HttpContext http, IdentityLoginRequest request, IdentityAuthenticationService authentication) =>
            Execute(http, () => Credential(authentication.SignIn(authentication.OpenSmp(), request.Username ?? "", request.Password ?? ""))));
        group.MapPost("/refresh", (HttpContext http, IdentityRefreshRequest request, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () => Credential(authentication.Refresh(TenantScope(http, onboarding, authentication), request.RefreshToken))));
        group.MapPost("/logout", (HttpContext http, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                authentication.SignOut(TenantScope(http, onboarding, authentication), Bearer(http));
                return Results.NoContent();
            }));
        group.MapPost("/change-password", (HttpContext http, IdentityPasswordChangeRequest request, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () => Credential(authentication.ChangePassword(TenantScope(http, onboarding, authentication), Bearer(http), request.CurrentPassword ?? "", request.NextPassword ?? ""))));
        group.MapPost("/forgot-password", (HttpContext http, IdentityUsernameRequest request, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                authentication.RequestRecovery(TenantScope(http, onboarding, authentication), request.Username ?? "");
                return Results.Ok(new { status = "accepted", message = IdentityAuthenticationService.RecoveryMessage });
            }));
        group.MapPost("/reset-password", (HttpContext http, IdentityPasswordResetRequest request, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                authentication.CompleteRecovery(TenantScope(http, onboarding, authentication), request.Username ?? "", request.Token ?? "", request.Password ?? "");
                return Results.Ok(new { status = "accepted" });
            }));
        group.MapGet("/session", (HttpContext http, OnboardingService onboarding, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                var scope = TenantScope(http, onboarding, authentication);
                var session = authentication.RequireAccess(scope, Bearer(http));
                return Results.Ok(new { status = "authenticated", userId = session.UserId, applicationCode = scope.ApplicationCode, tenantId = scope.TenantId, instanceId = scope.InstanceId });
            }));
        group.MapPost("/smp/logout", (HttpContext http, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                authentication.SignOut(authentication.OpenSmp(), Bearer(http));
                return Results.NoContent();
            }));
        group.MapPost("/smp/change-password", (HttpContext http, IdentityPasswordChangeRequest request, IdentityAuthenticationService authentication) =>
            Execute(http, () => Credential(authentication.ChangePassword(authentication.OpenSmp(), Bearer(http), request.CurrentPassword ?? "", request.NextPassword ?? ""))));
        group.MapPost("/smp/forgot-password", (HttpContext http, IdentityUsernameRequest request, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                authentication.RequestRecovery(authentication.OpenSmp(), request.Username ?? "");
                return Results.Ok(new { status = "accepted", message = IdentityAuthenticationService.RecoveryMessage });
            }));
        group.MapPost("/smp/reset-password", (HttpContext http, IdentityPasswordResetRequest request, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                authentication.CompleteRecovery(authentication.OpenSmp(), request.Username ?? "", request.Token ?? "", request.Password ?? "");
                return Results.Ok(new { status = "accepted" });
            }));
        group.MapGet("/smp/session", (HttpContext http, IdentityAuthenticationService authentication) =>
            Execute(http, () =>
            {
                var scope = authentication.OpenSmp();
                var session = authentication.RequireAccess(scope, Bearer(http));
                return Results.Ok(new { status = "authenticated", userId = session.UserId, applicationCode = scope.ApplicationCode, roles = authentication.SmpOperatorRoles(session.UserId) });
            }));
    }

    private static IdentityBoundaryScope TenantScope(HttpContext http, OnboardingService onboarding, IdentityAuthenticationService authentication)
    {
        var host = onboarding.ResolveRequest(http.Request.Host.Value, http.Request.Headers["X-Forwarded-Host"].ToString(), http.Connection.RemoteIpAddress?.ToString());
        if (!string.Equals(host.Kind, "instance", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(host.TenantId) || string.IsNullOrWhiteSpace(host.InstanceId))
            throw new OnboardingException(409, "instance-required", "This address is not an application instance.");
        return authentication.OpenTenant(host.ApplicationCode, host.TenantId, host.InstanceId);
    }

    private static IResult Credential(IssuedCredential credential) => Results.Ok(new
    {
        status = credential.Status,
        accessToken = credential.AccessToken,
        refreshToken = credential.RefreshToken,
        restrictedToken = credential.RestrictedToken
    });

    private static string? Bearer(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        return header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : null;
    }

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
                "Authentication rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}

public sealed class IdentityLoginRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
}

public sealed class IdentityRefreshRequest
{
    public string? RefreshToken { get; set; }
}

public sealed class IdentityPasswordChangeRequest
{
    public string? CurrentPassword { get; set; }
    public string? NextPassword { get; set; }
}

public sealed class IdentityUsernameRequest
{
    public string? Username { get; set; }
}

public sealed class IdentityPasswordResetRequest
{
    public string? Username { get; set; }
    public string? Token { get; set; }
    public string? Password { get; set; }
}
