using EAOS.DruChi.Studio.Domain;
using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.ApplicationContext;
using EAOS.Host.ApplicationContext;
using EAOS.Host.PlatformAuthoring;
using EAOS.Host.PlatformFoundation;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using EAOS.Metadata;
using EAOS.PluginRegistry;
using EAOS.PluginInstallation;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);
var developmentIdentityEnabled = builder.Configuration.GetValue<bool>($"{DevelopmentIdentityPolicy.SectionName}:Enabled");
DevelopmentIdentityPolicy.EnsureSafe(builder.Environment.IsDevelopment(), developmentIdentityEnabled);

var applicationContextSection = builder.Configuration.GetSection(DevelopmentApplicationContextPolicy.SectionName);
DevelopmentApplicationContextPolicy.RejectForbiddenKeys(RelativeKeys(applicationContextSection));
var applicationContextOptions = applicationContextSection.Get<DevelopmentApplicationContextOptions>() ?? new DevelopmentApplicationContextOptions();
var applicationContextDocument = DevelopmentApplicationContextPolicy.CreateIfEnabled(
    builder.Environment.IsDevelopment(),
    applicationContextOptions.Enabled,
    applicationContextOptions);
builder.Services.AddSingleton(new DevelopmentApplicationContextState(builder.Environment.IsDevelopment(), applicationContextDocument));

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});
var authoringDirectory = builder.Configuration["PlatformAuthoring:Directory"];
if (string.IsNullOrWhiteSpace(authoringDirectory))
    authoringDirectory = Path.Combine(builder.Environment.ContentRootPath, "data", "platform-authoring");
builder.Services.AddSingleton(new AuthoringDraftStore(authoringDirectory));
builder.Services.AddSingleton(new PluginCatalogueStore(Path.Combine(authoringDirectory, "plugins")));
var metadataRepository = new SqlPluginMetadataRepository(() => new SqlConnection(SaaSManagementConnection.Resolve()), Path.Combine(authoringDirectory, "metadata-definitions"));
builder.Services.AddSingleton<IPluginMetadataRepository>(metadataRepository);
builder.Services.AddSingleton(serviceProvider => new PlatformAuthoringService(
    serviceProvider.GetRequiredService<AuthoringDraftStore>(),
    serviceProvider.GetRequiredService<PluginCatalogueStore>(),
    metadataRepository));
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IPluginRegistryStore>(_ => new SqlPluginRegistryStore(SaaSManagementConnection.Resolve()));
builder.Services.AddSingleton<PluginRegistryService>();
var installationDirectory = builder.Configuration["PlatformInstallation:PackageDirectory"];
if (string.IsNullOrWhiteSpace(installationDirectory))
    installationDirectory = Path.Combine(builder.Environment.ContentRootPath, "data", "plugin-packages");
installationDirectory = Path.GetFullPath(installationDirectory);
var webRoot = Path.GetFullPath(builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot"));
var webRootPrefix = webRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
if (installationDirectory.Equals(webRoot, StringComparison.OrdinalIgnoreCase)
    || installationDirectory.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("PlatformInstallation:PackageDirectory must be outside the web root.");
builder.Services.AddSingleton<IPluginInstallationStore>(_ => new SqlPluginInstallationStore(SaaSManagementConnection.Resolve()));
builder.Services.AddSingleton<IPluginVersionManagementStore>(_ => new SqlPluginVersionManagementStore(SaaSManagementConnection.Resolve()));
builder.Services.AddSingleton<IPluginActiveSchemaWatermarkReader>(_ => new SqlPluginVersionManagementStore(SaaSManagementConnection.Resolve()));
builder.Services.AddSingleton<IPluginActiveVersionBindingReader>(_ => new SqlPluginActiveVersionBindingStore(SaaSManagementConnection.Resolve()));
builder.Services.AddSingleton<PluginInstanceRuntimeResolver>();
builder.Services.AddSingleton<IPluginInstallationArtifactStore>(_ => new FilePluginInstallationArtifactStore(installationDirectory));
builder.Services.AddSingleton<IPluginReleaseArtifactStore>(_ => new SqlPluginReleaseArtifactStore(SaaSManagementConnection.Resolve()));
builder.Services.AddSingleton<PluginReleaseArtifactStagingService>();
builder.Services.AddSingleton<PluginStagedTargetVersionRecordService>();
builder.Services.AddSingleton<OnboardingPluginInstallationBridge>();
builder.Services.AddSingleton<IPluginApplicationCompositionReader>(sp => sp.GetRequiredService<OnboardingPluginInstallationBridge>());
builder.Services.AddSingleton<IPluginRuntimeActivationGate>(sp => sp.GetRequiredService<OnboardingPluginInstallationBridge>());
builder.Services.AddSingleton<PluginInstallationService>();
builder.Services.AddSingleton<IPluginTenantSchemaStateSource>(sp => sp.GetRequiredService<OnboardingService>());
builder.Services.AddSingleton<IPluginTenantSchemaStateReader, HostPluginTenantSchemaStateReader>();
builder.Services.AddSingleton<IPluginTenantSchemaCompatibilityResolver, RegisteredPluginTenantSchemaCompatibilityResolver>();
builder.Services.AddSingleton<PluginVersionCompatibilityPreflight>();
builder.Services.AddSingleton<PluginVersionOperationPreflightService>();
builder.Services.AddSingleton<PluginVersionOperationOrchestrationService>();
builder.Services.AddSingleton<IPluginVersionExecutionAdapter, HostPluginVersionExecutionAdapter>();
builder.Services.AddSingleton<IPluginVersionRollbackExecutionAdapter>(sp => (IPluginVersionRollbackExecutionAdapter)sp.GetRequiredService<IPluginVersionExecutionAdapter>());
builder.Services.AddSingleton<PluginVersionUpgradeExecutionService>();
builder.Services.AddSingleton<PluginVersionRollbackExecutionService>();
var foundationDirectory = builder.Configuration["PlatformFoundation:Directory"];
if (string.IsNullOrWhiteSpace(foundationDirectory))
    foundationDirectory = Path.Combine(builder.Environment.ContentRootPath, "data", "platform-foundation");
var identity = builder.Configuration.GetSection(IdentityProviderOptions.SectionName).Get<IdentityProviderOptions>() ?? new IdentityProviderOptions();
builder.Services.AddSingleton(identity);
builder.Services.AddSingleton<IIdentityProvider>(new OidcIdentityProvider(identity));
var trustedProxies = builder.Configuration.GetSection("PlatformFoundation:TrustedProxies").Get<string[]>() ?? [];
var tenantDatabases = TenantDatabaseOptions.From(builder.Configuration);
builder.Services.AddSingleton(tenantDatabases);
builder.Services.AddSingleton(IdentityTokenOptions.From(builder.Configuration));
builder.Services.AddSingleton(IdentityLockoutOptions.From(builder.Configuration));
IdentityProductionConfiguration.Require(builder.Environment.IsDevelopment(), builder.Configuration);
builder.Services.AddSingleton<IPasswordRecoveryDelivery, UnconfiguredPasswordRecovery>();
builder.Services.AddScoped(_ => new IdentityApplicationService(tenantDatabases));
builder.Services.AddScoped(serviceProvider => new IdentityAuthenticationService(
    tenantDatabases,
    serviceProvider.GetRequiredService<IdentityTokenOptions>(),
    serviceProvider.GetRequiredService<IPasswordRecoveryDelivery>(),
    serviceProvider.GetRequiredService<IdentityLockoutOptions>()));
builder.Services.AddScoped(_ => new IdentityBoundaryResolver(tenantDatabases));
HostPluginRegistration.RegisterContributions();
builder.Services.AddSingleton(serviceProvider => new OnboardingService(
    foundationDirectory,
    TenantDatabaseOptions.From(builder.Configuration),
    PaymentVerificationOptions.From(builder.Configuration),
    new AuthorizationOptions { DevelopmentIdentity = builder.Environment.IsDevelopment(), AllowDevelopmentSigningKey = builder.Environment.IsDevelopment() },
    identity,
    trustedProxies,
    builder.Configuration.GetValue("PlatformFoundation:AuditEnabled", false),
    metadataRepository,
    serviceProvider.GetRequiredService<IPluginActiveVersionBindingReader>()));
builder.Services.AddSingleton<IStudioCatalogueVersionSource, SqlStudioCatalogueVersionSource>();
builder.Services.AddSingleton<StudioCompositionResolver>();
builder.Services.AddSingleton<StudioTenantDatabaseAccess>();
const string tenantCorsPolicy = "TenantApplicationDevelopment";
const string studioCorsPolicy = "StudioAuthoringDevelopment";
const string onboardingCorsPolicy = "TenantOnboardingDevelopment";
const string identityCorsPolicy = "PlatformIdentityDevelopment";
var developmentOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?.Where(origin => !string.IsNullOrWhiteSpace(origin)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
    : [];
var studioOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:StudioOrigins").Get<string[]>()?.Where(origin => !string.IsNullOrWhiteSpace(origin)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
    : [];
var identityOrigins = developmentOrigins.Concat(studioOrigins).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
if (developmentOrigins.Length > 0 || studioOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        if (developmentOrigins.Length > 0)
        {
            options.AddPolicy(tenantCorsPolicy, policy => policy
                .WithOrigins(developmentOrigins)
                .WithMethods("GET", "OPTIONS")
                .WithHeaders("Accept", "Content-Type", "Authorization", "X-EAOS-Development-User", "X-Correlation-Id")
                .WithExposedHeaders("X-Correlation-Id"));
            options.AddPolicy(onboardingCorsPolicy, policy => policy
                .WithOrigins(developmentOrigins)
                .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                .WithHeaders("Accept", "Content-Type", "Authorization", "X-EAOS-Development-User", "X-Correlation-Id")
                .WithExposedHeaders("X-Correlation-Id"));
        }

        if (studioOrigins.Length > 0)
        {
            options.AddPolicy(studioCorsPolicy, policy => policy
                .WithOrigins(studioOrigins)
                .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                .WithHeaders("Accept", "Content-Type", "Authorization", "X-Correlation-Id", "X-EAOS-Platform-Actor", "X-EAOS-Platform-Permission")
                .WithExposedHeaders("X-Correlation-Id"));
        }

        if (identityOrigins.Length > 0)
        {
            options.AddPolicy(identityCorsPolicy, policy => policy
                .WithOrigins(identityOrigins)
                .WithMethods("GET", "POST", "OPTIONS")
                .WithHeaders("Accept", "Content-Type", "Authorization", "X-Correlation-Id")
                .WithExposedHeaders("X-Correlation-Id"));
        }
    });
}

var app = builder.Build();
var startupMigrations = new SaaSManagementStartupMigrationRunner(
    SaaSManagementConnection.Resolve(),
    app.Services.GetRequiredService<ILogger<SaaSManagementStartupMigrationRunner>>(),
    createDatabaseIfMissing: app.Environment.IsDevelopment());
await startupMigrations.ApplyPendingAsync();
var studioStartupMigrations = app.Services.GetRequiredService<OnboardingService>()
    .ApplyStudioTenantMigrationsAtStartup();
app.Logger.LogInformation(
    "Studio tenant startup migrations checked {DatabaseCount} database(s), applied {MigrationCount} migration(s), and skipped {MissingDatabaseCount} missing database(s).",
    studioStartupMigrations.DatabasesChecked,
    studioStartupMigrations.MigrationsApplied,
    studioStartupMigrations.MissingDatabases);
if (studioStartupMigrations.MissingDatabases > 0)
    app.Logger.LogWarning("One or more ready tenant instances reference a missing database; Studio migrations were not applied to those instances.");
app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    var correlation = CorrelationIds.Resolve(context.Request.Headers["X-Correlation-Id"].ToString());
    context.Items["eaos.correlationId"] = correlation;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Correlation-Id"] = correlation;
        return Task.CompletedTask;
    });
    await next();
});
if (developmentOrigins.Length > 0 || studioOrigins.Length > 0)
{
    app.UseRouting();
    app.Use(async (context, next) =>
    {
        var origin = context.Request.Headers.Origin.ToString();
        var requestedMethod = context.Request.Headers.AccessControlRequestMethod.ToString();
        var preflight = HttpMethods.IsOptions(context.Request.Method) && origin.Length > 0 && requestedMethod.Length > 0;
        if (!preflight)
        {
            await next();
            if (origin.Length > 0
                && studioOrigins.Length > 0
                && (context.Request.Path.StartsWithSegments("/api/v1/platform/authoring")
                    || context.Request.Path.StartsWithSegments("/api/v1/platform/catalogue")
                    || context.Request.Path.StartsWithSegments("/api/v1/platform/payments")
                    || context.Request.Path.StartsWithSegments("/api/v1/platform/management")
                    || context.Request.Path.StartsWithSegments("/api/v1/platform/registry")
                    || context.Request.Path.StartsWithSegments("/api/v1/platform/installation")
                    || context.Request.Path.StartsWithSegments("/api/v1/studio"))
                && !context.Response.HasStarted
                && !context.Response.Headers.ContainsKey("Access-Control-Allow-Origin"))
                await ApplyCors(context, studioCorsPolicy);
            return;
        }

        var onboarding = context.Request.Path.StartsWithSegments("/api/v1/platform/onboarding");
        var commerce = context.Request.Path.StartsWithSegments("/api/v1/platform/commerce");
        var runtime = context.Request.Path.StartsWithSegments("/api/v1/platform/runtime");
        var access = context.Request.Path.StartsWithSegments("/api/v1/platform/access");
        var entitlements = context.Request.Path.StartsWithSegments("/api/v1/platform/entitlements");
        var identity = context.Request.Path.StartsWithSegments("/api/v1/platform/identity");
        var authoring = context.Request.Path.StartsWithSegments("/api/v1/platform/authoring");
        var catalogue = context.Request.Path.StartsWithSegments("/api/v1/platform/catalogue");
        var payments = context.Request.Path.StartsWithSegments("/api/v1/platform/payments");
        var management = context.Request.Path.StartsWithSegments("/api/v1/platform/management");
        var registry = context.Request.Path.StartsWithSegments("/api/v1/platform/registry");
        var installation = context.Request.Path.StartsWithSegments("/api/v1/platform/installation");
        var studio = context.Request.Path.StartsWithSegments("/api/v1/studio");
        var policyName = identity
            ? (identityOrigins.Length > 0 ? identityCorsPolicy : null)
            : onboarding || commerce || runtime || access || entitlements
            ? (developmentOrigins.Length > 0 ? onboardingCorsPolicy : null)
            : authoring || catalogue || payments || management || registry || installation || studio
                ? (studioOrigins.Length > 0 ? studioCorsPolicy : null)
                : (developmentOrigins.Length > 0 ? tenantCorsPolicy : null);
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

var health = app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "EAOS.Host" }));
var platformInfo = app.MapGet("/api/v1/platform/info", () => Results.Ok(new
{
    platform = "EAOS",
    product = "DruChi Studio",
    apiVersion = "v1",
    configurationPersistence = "tenant-scope-not-enabled"
}));
var disabledConfiguration = app.Map("/api/v1/app-configurations", TenantConfigurationDisabled);
var disabledConfigurationPath = app.Map("/api/v1/app-configurations/{**path}", TenantConfigurationDisabled);
if (developmentOrigins.Length > 0)
{
    health.RequireCors(tenantCorsPolicy);
    platformInfo.RequireCors(tenantCorsPolicy);
    disabledConfiguration.RequireCors(tenantCorsPolicy);
    disabledConfigurationPath.RequireCors(tenantCorsPolicy);
}

app.MapDevelopmentApplicationContext(developmentOrigins.Length > 0 ? tenantCorsPolicy : null);
app.MapPlatformAuthoring(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.MapCatalogueModels(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.MapPlatformOnboarding(developmentOrigins.Length > 0 ? onboardingCorsPolicy : null);
app.MapPlatformIdentity(identityOrigins.Length > 0 ? identityCorsPolicy : null);
app.MapPlatformRuntime(developmentOrigins.Length > 0 ? onboardingCorsPolicy : null);
app.MapPlatformUserSettings(developmentOrigins.Length > 0 ? onboardingCorsPolicy : null);
app.Services.GetRequiredService<OnboardingService>().ConfigureAdminExperience(app.Configuration["AdminExperience:PlatformOwnerId"]);
app.MapPlatformAdminExperience(developmentOrigins.Length > 0 ? onboardingCorsPolicy : null);
app.MapPlatformAccess(developmentOrigins.Length > 0 ? onboardingCorsPolicy : null);
app.MapEntitlementCatalogue(developmentOrigins.Length > 0 ? onboardingCorsPolicy : null);
app.MapPlatformPayments(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.MapPlatformManagement(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.MapPlatformPluginRegistry(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.MapPlatformPluginInstallation(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.MapDruChiStudio(studioOrigins.Length > 0 ? studioCorsPolicy : null);
if (args.Contains("--seed-development-tenants"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Development tenant seed runs only in the Development environment.");
    DevelopmentTenantSeed.Run(app.Services.GetRequiredService<OnboardingService>());
    return;
}

if (args.Contains("--provision-development-identities"))
{
    var service = app.Services.GetRequiredService<OnboardingService>();
    var databases = app.Services.GetRequiredService<TenantDatabaseOptions>();
    foreach (var line in DevelopmentIdentityProvisioner.Run(app.Environment.IsDevelopment(), new TenantSqlDatabase(databases), databases.SmpIdentityDatabase, DevelopmentIdentityProvisioner.TargetsFrom(service), service))
        Console.WriteLine(line);
    return;
}

if (args.Contains("--remediate-application-administrators"))
{
    var service = app.Services.GetRequiredService<OnboardingService>();
    foreach (var target in DevelopmentIdentityProvisioner.TargetsFrom(service))
    {
        var result = service.EnsureInitialApplicationAdministrator(target.InstanceId);
        Console.WriteLine($"{result.InstanceId}: {result.Outcome}; user={result.UserName}; membership={result.MembershipId}; identityCreated={result.IdentityCreated}; membershipCreated={result.MembershipCreated}");
    }
    return;
}

app.Run();

static async Task<bool> ApplyCors(HttpContext context, string policyName)
{
    var cors = context.RequestServices.GetRequiredService<ICorsService>();
    var provider = context.RequestServices.GetRequiredService<ICorsPolicyProvider>();
    var policy = await provider.GetPolicyAsync(context, policyName);
    if (policy == null)
        return false;
    var result = cors.EvaluatePolicy(context, policy);
    cors.ApplyResult(result, context.Response);
    return true;
}

static IEnumerable<string> RelativeKeys(IConfiguration section, string prefix = "")
{
    foreach (var child in section.GetChildren())
    {
        var relative = prefix.Length == 0 ? child.Key : prefix + ":" + child.Key;
        yield return relative;
        foreach (var nested in RelativeKeys(child, relative))
            yield return nested;
    }
}

static IResult TenantConfigurationDisabled(HttpContext http)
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

public partial class Program;
