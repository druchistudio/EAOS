using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.Platform;
using EAOS.Host.ApplicationContext;
using EAOS.Host.PlatformAuthoring;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.Infrastructure.Database;
using Microsoft.AspNetCore.Cors.Infrastructure;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Owns host-level CORS policy composition and request-pipeline behavior.
/// Endpoint handlers continue to own their route groups and authorization rules.
/// </summary>
internal sealed record HostCorsConfiguration(
    string[] DevelopmentOrigins,
    string[] StudioOrigins,
    string[] IdentityOrigins)
{
    public const string TenantPolicy = "TenantApplicationDevelopment";
    public const string StudioPolicy = "StudioAuthoringDevelopment";
    public const string OnboardingPolicy = "TenantOnboardingDevelopment";
    public const string IdentityPolicy = "PlatformIdentityDevelopment";

    public bool IsEnabled => DevelopmentOrigins.Length > 0 || StudioOrigins.Length > 0;

    public static HostCorsConfiguration Register(
        IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var developmentOrigins = environment.IsDevelopment()
            ? configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?
                .Where(origin => !string.IsNullOrWhiteSpace(origin))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
            : [];
        var studioOrigins = environment.IsDevelopment()
            ? configuration.GetSection("Cors:StudioOrigins").Get<string[]>()?
                .Where(origin => !string.IsNullOrWhiteSpace(origin))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
            : [];
        var identityOrigins = developmentOrigins.Concat(studioOrigins)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        var result = new HostCorsConfiguration(developmentOrigins, studioOrigins, identityOrigins);
        if (!result.IsEnabled)
            return result;

        services.AddCors(options =>
        {
            if (developmentOrigins.Length > 0)
            {
                options.AddPolicy(TenantPolicy, policy => policy
                    .WithOrigins(developmentOrigins)
                    .WithMethods("GET", "OPTIONS")
                    .WithHeaders("Accept", "Content-Type", "Authorization", "X-EAOS-Development-User", "X-Correlation-Id")
                    .WithExposedHeaders("X-Correlation-Id"));
                options.AddPolicy(OnboardingPolicy, policy => policy
                    .WithOrigins(developmentOrigins)
                    .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                    .WithHeaders("Accept", "Content-Type", "Authorization", "X-EAOS-Development-User", "X-Correlation-Id")
                    .WithExposedHeaders("X-Correlation-Id"));
            }

            if (studioOrigins.Length > 0)
            {
                options.AddPolicy(StudioPolicy, policy => policy
                    .WithOrigins(studioOrigins)
                    .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                    .WithHeaders("Accept", "Content-Type", "Authorization", "X-Correlation-Id", "X-EAOS-Platform-Actor", "X-EAOS-Platform-Permission")
                    .WithExposedHeaders("X-Correlation-Id"));
            }

            if (identityOrigins.Length > 0)
            {
                options.AddPolicy(IdentityPolicy, policy => policy
                    .WithOrigins(identityOrigins)
                    .WithMethods("GET", "POST", "OPTIONS")
                    .WithHeaders("Accept", "Content-Type", "Authorization", "X-Correlation-Id")
                    .WithExposedHeaders("X-Correlation-Id"));
            }
        });

        return result;
    }

    public void Use(WebApplication app)
    {
        if (!IsEnabled)
            return;

        app.UseRouting();
        app.Use(async (context, next) =>
        {
            var origin = context.Request.Headers.Origin.ToString();
            var requestedMethod = context.Request.Headers.AccessControlRequestMethod.ToString();
            var preflight = HttpMethods.IsOptions(context.Request.Method)
                && origin.Length > 0 && requestedMethod.Length > 0;
            if (!preflight)
            {
                await next();
                if (origin.Length > 0
                    && StudioOrigins.Length > 0
                    && IsStudioPath(context.Request.Path)
                    && !context.Response.HasStarted
                    && !context.Response.Headers.ContainsKey("Access-Control-Allow-Origin"))
                    await ApplyCors(context, StudioPolicy);
                return;
            }

            var policyName = ResolvePreflightPolicy(context.Request.Path);
            if (policyName == null)
            {
                await next();
                return;
            }

            if (!await ApplyCors(context, policyName))
            {
                await next();
                return;
            }

            context.Response.StatusCode = StatusCodes.Status204NoContent;
        });
        app.UseCors();
    }

    public string? TenantPolicyIfEnabled => DevelopmentOrigins.Length > 0 ? TenantPolicy : null;
    public string? OnboardingPolicyIfEnabled => DevelopmentOrigins.Length > 0 ? OnboardingPolicy : null;
    public string? StudioPolicyIfEnabled => StudioOrigins.Length > 0 ? StudioPolicy : null;
    public string? IdentityPolicyIfEnabled => IdentityOrigins.Length > 0 ? IdentityPolicy : null;

    private string? ResolvePreflightPolicy(PathString path)
    {
        var onboarding = path.StartsWithSegments("/api/v1/platform/onboarding");
        var commerce = path.StartsWithSegments("/api/v1/platform/commerce");
        var runtime = path.StartsWithSegments("/api/v1/platform/runtime");
        var access = path.StartsWithSegments("/api/v1/platform/access");
        var entitlements = path.StartsWithSegments("/api/v1/platform/entitlements");
        var identity = path.StartsWithSegments("/api/v1/platform/identity");
        var authoring = path.StartsWithSegments("/api/v1/platform/authoring");
        var catalogue = path.StartsWithSegments("/api/v1/platform/catalogue");
        var payments = path.StartsWithSegments("/api/v1/platform/payments");
        var management = path.StartsWithSegments("/api/v1/platform/management");
        var registry = path.StartsWithSegments("/api/v1/platform/registry");
        var installation = path.StartsWithSegments("/api/v1/platform/installation");
        var studio = path.StartsWithSegments("/api/v1/studio");

        return identity
            ? IdentityPolicyIfEnabled
            : onboarding || commerce || runtime || access || entitlements
                ? OnboardingPolicyIfEnabled
                : authoring || catalogue || payments || management || registry || installation || studio
                    ? StudioPolicyIfEnabled
                    : TenantPolicyIfEnabled;
    }

    private static bool IsStudioPath(PathString path) =>
        path.StartsWithSegments("/api/v1/platform/authoring")
        || path.StartsWithSegments("/api/v1/platform/catalogue")
        || path.StartsWithSegments("/api/v1/platform/payments")
        || path.StartsWithSegments("/api/v1/platform/management")
        || path.StartsWithSegments("/api/v1/platform/registry")
        || path.StartsWithSegments("/api/v1/platform/installation")
        || path.StartsWithSegments("/api/v1/studio");

    private static async Task<bool> ApplyCors(HttpContext context, string policyName)
    {
        var cors = context.RequestServices.GetRequiredService<ICorsService>();
        var provider = context.RequestServices.GetRequiredService<ICorsPolicyProvider>();
        var policy = await provider.GetPolicyAsync(context, policyName);
        if (policy == null)
            return false;
        cors.ApplyResult(cors.EvaluatePolicy(context, policy), context.Response);
        return true;
    }
}

/// <summary>
/// Central host route composition. Domain endpoint modules retain route definitions,
/// request validation, authorization and response behavior.
/// </summary>
internal static class HostEndpointRegistration
{
    internal static RouteHandlerBuilder MapPlatformInfo(this WebApplication app)
    {
        var hostIdentity = app.Services.GetRequiredService<PlatformHostOptions>();
        var platformInfoContract = PlatformInfoContractFactory.Create(hostIdentity);
        return app.MapGet("/api/v1/platform/info", () => Results.Ok(new
        {
            // Legacy fields remain unchanged for existing clients.
            platform = "EAOS",
            product = "DruChi Studio",
            apiVersion = "v1",
            configurationPersistence = "tenant-scope-not-enabled",
            // Structured, additive contract for new clients.
            identity = platformInfoContract.Identity,
            capabilities = platformInfoContract.Capabilities
        }));
    }

    public static void MapEaosHostEndpoints(this WebApplication app, HostCorsConfiguration cors)
    {
        var health = app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "EAOS.Host" }));
        var platformInfo = app.MapPlatformInfo();
        var disabledConfiguration = app.Map("/api/v1/app-configurations", TenantConfigurationDisabled);
        var disabledConfigurationPath = app.Map("/api/v1/app-configurations/{**path}", TenantConfigurationDisabled);
        if (cors.DevelopmentOrigins.Length > 0)
        {
            health.RequireCors(HostCorsConfiguration.TenantPolicy);
            platformInfo.RequireCors(HostCorsConfiguration.TenantPolicy);
            disabledConfiguration.RequireCors(HostCorsConfiguration.TenantPolicy);
            disabledConfigurationPath.RequireCors(HostCorsConfiguration.TenantPolicy);
        }

        app.MapDevelopmentApplicationContext(cors.TenantPolicyIfEnabled);
        app.MapPlatformAuthoring(cors.StudioPolicyIfEnabled);
        app.MapCatalogueModels(cors.StudioPolicyIfEnabled);
        app.MapPlatformOnboarding(cors.OnboardingPolicyIfEnabled);
        app.MapPlatformIdentity(cors.IdentityPolicyIfEnabled);
        app.MapPlatformRuntime(cors.OnboardingPolicyIfEnabled);
        app.MapPlatformUserSettings(cors.OnboardingPolicyIfEnabled);
        app.MapPlatformAdminExperience(cors.OnboardingPolicyIfEnabled);
        app.MapPlatformAccess(cors.OnboardingPolicyIfEnabled);
        app.MapEntitlementCatalogue(cors.OnboardingPolicyIfEnabled);
        app.MapPlatformPayments(cors.StudioPolicyIfEnabled);
        app.MapPlatformManagement(cors.StudioPolicyIfEnabled);
        app.MapPlatformPluginRegistry(cors.StudioPolicyIfEnabled);
        app.MapPlatformPluginInstallation(cors.StudioPolicyIfEnabled);
        app.MapDruChiStudio(cors.StudioPolicyIfEnabled);
    }

    private static IResult TenantConfigurationDisabled(HttpContext http)
    {
        var body = ProblemDetailsDocument.Create(
            StatusCodes.Status501NotImplemented,
            AppConfigurationErrorCodes.FeatureNotEnabled,
            "Feature not enabled",
            "Tenant and product configuration requires trusted tenant context and tenant database routing, which are not implemented.",
            http.Request.Path.Value ?? "",
            Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
            http.Items["eaos.correlationId"] as string);
        return Results.Json(body, statusCode: StatusCodes.Status501NotImplemented, contentType: "application/problem+json");
    }
}

/// <summary>
/// Runs platform and Studio tenant startup migrations before the host accepts requests.
/// </summary>
internal static class HostStartupMigrationOrchestration
{
    public static async Task ApplyAsync(this WebApplication app)
    {
        var startupMigrations = new SaaSManagementStartupMigrationRunner(
            SaaSManagementConnection.Resolve(),
            app.Services.GetRequiredService<ILogger<SaaSManagementStartupMigrationRunner>>(),
            createDatabaseIfMissing: app.Environment.IsDevelopment());
        await startupMigrations.ApplyPendingAsync();

        // Initialize SMP Identity storage on every Development startup. The Admin account
        // is created only when an explicit password is configured; no default password is used.
        if (app.Environment.IsDevelopment())
        {
            var tenantDatabaseOptions = TenantDatabaseOptions.From(app.Configuration);
            var smpIdentityDatabase = tenantDatabaseOptions.SmpIdentityDatabase ?? "SaaSManagementDB";
            var identitySql = new TenantSqlDatabase(tenantDatabaseOptions);
            identitySql.EnsureSmpIdentity(smpIdentityDatabase);
            var adminPasswordConfigured = !string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable));
            var adminCreated = DevelopmentIdentityProvisioner.EnsureSmpAdministratorAtStartup(
                true, identitySql, smpIdentityDatabase);
            if (!adminPasswordConfigured)
                app.Logger.LogWarning(
                    "SMP Identity schema is ready, but the default Admin user was not created because {PasswordVariable} is not configured.",
                    DevelopmentIdentityProvisioner.SmpPasswordVariable);
            else
                app.Logger.LogInformation(
                    adminCreated
                        ? "The SMP Admin account was created and requires a password change at first login."
                        : "The SMP Admin account already exists; its password was not changed.");
        }

        var studioStartupMigrations = app.Services.GetRequiredService<OnboardingService>()
            .ApplyStudioTenantMigrationsAtStartup();
        app.Logger.LogInformation(
            "Studio tenant startup migrations checked {DatabaseCount} database(s), applied {MigrationCount} migration(s), and skipped {MissingDatabaseCount} missing database(s).",
            studioStartupMigrations.DatabasesChecked,
            studioStartupMigrations.MigrationsApplied,
            studioStartupMigrations.MissingDatabases);
        if (studioStartupMigrations.MissingDatabases > 0)
            app.Logger.LogWarning("One or more ready tenant instances reference a missing database; Studio migrations were not applied to those instances.");

        var tenantIdentityStartup = app.Services.GetRequiredService<OnboardingService>()
            .ApplyTenantIdentityMigrationsAtStartup();
        app.Logger.LogInformation(
            "Tenant Identity startup migrations checked {DatabaseCount} Commerce/Academy database(s) and skipped {MissingDatabaseCount} missing database(s).",
            tenantIdentityStartup.DatabasesChecked,
            tenantIdentityStartup.MissingDatabases);
        if (tenantIdentityStartup.MissingDatabases > 0)
            app.Logger.LogWarning("One or more ready Commerce/Academy instances reference a missing database; tenant Identity migrations were not applied to those instances.");
    }
}
