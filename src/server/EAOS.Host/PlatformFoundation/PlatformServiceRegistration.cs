using EAOS.DruChi.Studio.Domain;
using EAOS.Host.PlatformAuthoring;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.Metadata;
using EAOS.PluginRegistry;
using EAOS.PluginInstallation;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Composes the platform's trusted host services. Registration remains explicit and
/// package contents are never discovered or loaded as executable providers.
/// </summary>
internal static class PlatformServiceRegistration
{
    public static IServiceCollection AddEaosPlatformServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var authoringDirectory = configuration["PlatformAuthoring:Directory"];
        if (string.IsNullOrWhiteSpace(authoringDirectory))
            authoringDirectory = Path.Combine(environment.ContentRootPath, "data", "platform-authoring");

        services.AddSingleton(new AuthoringDraftStore(authoringDirectory));
        services.AddSingleton(new PluginCatalogueStore(Path.Combine(authoringDirectory, "plugins")));
        var metadataRepository = new SqlPluginMetadataRepository(
            () => new SqlConnection(SaaSManagementConnection.Resolve()),
            Path.Combine(authoringDirectory, "metadata-definitions"));
        services.AddSingleton<IPluginMetadataRepository>(metadataRepository);
        services.AddSingleton(serviceProvider => new PlatformAuthoringService(
            serviceProvider.GetRequiredService<AuthoringDraftStore>(),
            serviceProvider.GetRequiredService<PluginCatalogueStore>(),
            metadataRepository));

        var platformHostOptions = configuration.GetSection(PlatformHostOptions.SectionName).Get<PlatformHostOptions>() ?? new PlatformHostOptions();
        platformHostOptions.Validate();
        services.AddSingleton(platformHostOptions);

        services.AddProblemDetails();
        services.AddSingleton<IPluginRegistryStore>(_ => new SqlPluginRegistryStore(SaaSManagementConnection.Resolve()));
        services.AddSingleton<PluginRegistryService>();

        var installationDirectory = configuration["PlatformInstallation:PackageDirectory"];
        if (string.IsNullOrWhiteSpace(installationDirectory))
            installationDirectory = Path.Combine(environment.ContentRootPath, "data", "plugin-packages");
        installationDirectory = Path.GetFullPath(installationDirectory);
        var webRoot = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"));
        var webRootPrefix = webRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (installationDirectory.Equals(webRoot, StringComparison.OrdinalIgnoreCase)
            || installationDirectory.StartsWith(webRootPrefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("PlatformInstallation:PackageDirectory must be outside the web root.");

        services.AddSingleton<IPluginInstallationStore>(_ => new SqlPluginInstallationStore(SaaSManagementConnection.Resolve()));
        services.AddSingleton<IPluginVersionManagementStore>(_ => new SqlPluginVersionManagementStore(SaaSManagementConnection.Resolve()));
        services.AddSingleton<IPluginActiveSchemaWatermarkReader>(_ => new SqlPluginVersionManagementStore(SaaSManagementConnection.Resolve()));
        services.AddSingleton<IPluginActiveVersionBindingReader>(_ => new SqlPluginActiveVersionBindingStore(SaaSManagementConnection.Resolve()));
        services.AddSingleton<PluginInstanceRuntimeResolver>();
        services.AddSingleton<IPluginInstallationArtifactStore>(_ => new FilePluginInstallationArtifactStore(installationDirectory));
        services.AddSingleton<IPluginReleaseArtifactStore>(_ => new SqlPluginReleaseArtifactStore(SaaSManagementConnection.Resolve()));
        services.AddSingleton<PluginReleaseArtifactStagingService>();
        services.AddSingleton<PluginStagedTargetVersionRecordService>();
        services.AddSingleton<OnboardingPluginCompositionReader>();
        services.AddSingleton<IPluginApplicationCompositionReader>(sp => sp.GetRequiredService<OnboardingPluginCompositionReader>());
        services.AddSingleton<OnboardingPluginRuntimeActivationGate>();
        services.AddSingleton<IPluginRuntimeActivationGate>(sp => sp.GetRequiredService<OnboardingPluginRuntimeActivationGate>());
        services.AddSingleton<PluginInstallationService>();
        services.AddSingleton<IPluginTenantSchemaStateSource>(sp => sp.GetRequiredService<OnboardingService>());
        services.AddSingleton<IPluginTenantSchemaStateReader, HostPluginTenantSchemaStateReader>();
        services.AddSingleton<IPluginTenantSchemaCompatibilityResolver, RegisteredPluginTenantSchemaCompatibilityResolver>();
        services.AddSingleton<PluginVersionCompatibilityPreflight>();
        services.AddSingleton<PluginVersionOperationPreflightService>();
        services.AddSingleton<PluginVersionOperationOrchestrationService>();
        services.AddSingleton<IPluginVersionExecutionAdapter, HostPluginVersionExecutionAdapter>();
        services.AddSingleton<IPluginVersionRollbackExecutionAdapter>(sp =>
            (IPluginVersionRollbackExecutionAdapter)sp.GetRequiredService<IPluginVersionExecutionAdapter>());
        services.AddSingleton<PluginVersionUpgradeExecutionService>();
        services.AddSingleton<PluginVersionRollbackExecutionService>();

        var foundationDirectory = configuration["PlatformFoundation:Directory"];
        if (string.IsNullOrWhiteSpace(foundationDirectory))
            foundationDirectory = Path.Combine(environment.ContentRootPath, "data", "platform-foundation");

        var identity = configuration.GetSection(IdentityProviderOptions.SectionName).Get<IdentityProviderOptions>()
            ?? new IdentityProviderOptions();
        services.AddSingleton(identity);
        services.AddSingleton<IIdentityProvider>(new OidcIdentityProvider(identity));
        var trustedProxies = configuration.GetSection("PlatformFoundation:TrustedProxies").Get<string[]>() ?? [];
        var tenantDatabases = TenantDatabaseOptions.From(configuration);
        services.AddSingleton(tenantDatabases);
        services.AddSingleton(IdentityTokenOptions.From(configuration));
        services.AddSingleton(IdentityLockoutOptions.From(configuration));
        IdentityProductionConfiguration.Require(environment.IsDevelopment(), configuration);
        services.AddSingleton<IPasswordRecoveryDelivery, UnconfiguredPasswordRecovery>();
        services.AddScoped(_ => new IdentityApplicationService(tenantDatabases));
        services.AddScoped(serviceProvider => new IdentityAuthenticationService(
            tenantDatabases,
            serviceProvider.GetRequiredService<IdentityTokenOptions>(),
            serviceProvider.GetRequiredService<IPasswordRecoveryDelivery>(),
            serviceProvider.GetRequiredService<IdentityLockoutOptions>()));
        services.AddScoped(_ => new IdentityBoundaryResolver(tenantDatabases));

        // Only explicitly trusted, in-process first-party providers contribute executable services.
        HostPluginRegistration.RegisterContributions();

        services.AddSingleton(serviceProvider => new OnboardingService(
            foundationDirectory,
            TenantDatabaseOptions.From(configuration),
            PaymentVerificationOptions.From(configuration),
            new AuthorizationOptions
            {
                DevelopmentIdentity = environment.IsDevelopment(),
                AllowDevelopmentSigningKey = environment.IsDevelopment()
            },
            identity,
            trustedProxies,
            configuration.GetValue("PlatformFoundation:AuditEnabled", false),
            metadataRepository,
            serviceProvider.GetRequiredService<IPluginActiveVersionBindingReader>()));
        services.AddSingleton<IStudioCatalogueVersionSource, SqlStudioCatalogueVersionSource>();
        services.AddSingleton<StudioCompositionResolver>();
        services.AddSingleton<StudioTenantDatabaseAccess>();
        return services;
    }
}
