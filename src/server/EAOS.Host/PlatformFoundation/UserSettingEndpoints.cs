using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.UserSettings;

namespace EAOS.Host.PlatformFoundation;

public static class UserSettingEndpoints
{
    public static void MapPlatformUserSettings(this WebApplication app, string? corsPolicy)
    {
        var runtime = app.MapGroup("/api/v1/platform/runtime/instances/{instanceId}/user-settings");
        if (!string.IsNullOrEmpty(corsPolicy))
            runtime.RequireCors(corsPolicy);

        runtime.MapGet("/", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.GetUserSettings(instanceId, applicationCode, Actor(http, service)))));
        runtime.MapGet("/{category}", (HttpContext http, string instanceId, string category, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.GetUserSettingCategory(instanceId, applicationCode, category, Actor(http, service)))));
        runtime.MapGet("/{category}/{key}", (HttpContext http, string instanceId, string category, string key, string? applicationCode, OnboardingService service) =>
            Execute(http, () =>
            {
                var setting = service.GetUserSetting(instanceId, applicationCode, category, key, Actor(http, service));
                return setting is null ? Results.NotFound() : Results.Ok(setting);
            }));
        runtime.MapPut("/{category}/{key}", (HttpContext http, string instanceId, string category, string key, string? applicationCode, UserSettingUpdateRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.UpsertUserSetting(instanceId, applicationCode, category, key, request, Actor(http, service)))));
        runtime.MapDelete("/{category}/{key}", (HttpContext http, string instanceId, string category, string key, string? applicationCode, OnboardingService service) =>
            Execute(http, () =>
            {
                service.DeleteUserSetting(instanceId, applicationCode, category, key, Actor(http, service));
                return Results.NoContent();
            }));
        runtime.MapDelete("/{category}", (HttpContext http, string instanceId, string category, string? applicationCode, OnboardingService service) =>
            Execute(http, () =>
            {
                service.DeleteUserSettingCategory(instanceId, applicationCode, category, Actor(http, service));
                return Results.NoContent();
            }));

        var management = app.MapGroup("/api/v1/platform/management/user-settings");
        if (!string.IsNullOrEmpty(corsPolicy))
            management.RequireCors(corsPolicy);

        management.MapGet("/", (HttpContext http, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.GetSmpUserSettings(RequireSmp(http)))));
        management.MapGet("/{category}", (HttpContext http, string category, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.GetSmpUserSettingCategory(RequireSmp(http), category))));
        management.MapGet("/{category}/{key}", (HttpContext http, string category, string key, OnboardingService service) =>
            Execute(http, () =>
            {
                var setting = service.GetSmpUserSetting(RequireSmp(http), category, key);
                return setting is null ? Results.NotFound() : Results.Ok(setting);
            }));
        management.MapPut("/{category}/{key}", (HttpContext http, string category, string key, UserSettingUpdateRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.UpsertSmpUserSetting(RequireSmp(http), category, key, request))));
        management.MapDelete("/{category}/{key}", (HttpContext http, string category, string key, OnboardingService service) =>
            Execute(http, () =>
            {
                service.DeleteSmpUserSetting(RequireSmp(http), category, key);
                return Results.NoContent();
            }));
        management.MapDelete("/{category}", (HttpContext http, string category, OnboardingService service) =>
            Execute(http, () =>
            {
                service.DeleteSmpUserSettingCategory(RequireSmp(http), category);
                return Results.NoContent();
            }));
    }

    private static string RequireSmp(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        var token = header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : "";
        var session = http.RequestServices.GetRequiredService<IdentityAuthenticationService>().RequireSmpAdministrator(token);
        return session.UserId;
    }

    private static AccessActor Actor(HttpContext http, OnboardingService service) => RequestIdentity.Resolve(http, service);

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RequestIdentity.RejectUntrusted(http);
            return action();
        }
        catch (JsonException)
        {
            return Results.Json(new
            {
                code = "invalid-user-setting",
                title = "The user setting was rejected",
                detail = "The setting value must be valid JSON."
            }, statusCode: 400);
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(
                exception.Status,
                exception.Code,
                "User setting rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}
