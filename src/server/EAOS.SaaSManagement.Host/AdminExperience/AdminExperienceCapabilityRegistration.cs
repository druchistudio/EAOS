using EAOS.Infrastructure.AdminExperience;
using EAOS.SaaSManagement.AdminExperience;
using EAOS.SaaSManagement.AppConfiguration;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.SaaSManagement.Host.AdminExperience;

/// <summary>
/// Explicit Admin Experience capability composition. Identity, authorization,
/// capability options and optional seed lifecycle remain owned by Admin Experience.
/// </summary>
public static class AdminExperienceCapabilityRegistration
{
    public static IServiceCollection AddAdminExperienceCapability(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment,
        DevelopmentIdentityOptions identityOptions,
        bool databaseConfigured)
    {
        var options = configuration.GetSection(AdminExperienceHostOptions.SectionName)
            .Get<AdminExperienceHostOptions>() ?? new AdminExperienceHostOptions();
        var isDevelopment = environment.IsDevelopment();

        if (string.IsNullOrWhiteSpace(options.OwnerId) && isDevelopment && identityOptions.Enabled)
            options.OwnerId = identityOptions.PlatformOwnerId;

        var separationOfDuties = AdminExperienceHostOptions.ResolveSeparationOfDuties(
            isDevelopment,
            options.RequireSeparationOfDuties);
        options.SeedSystemTemplates = AdminExperienceHostOptions.ResolveSeeding(
            isDevelopment,
            options.SeedSystemTemplates);
        options.SeedStudioBlocks = AdminExperienceHostOptions.ResolveSeeding(
            isDevelopment,
            options.SeedStudioBlocks);

        services.AddSingleton(options);
        services.AddSingleton(new AdminExperienceOptions(separationOfDuties));
        services.AddSingleton<IAdminExperienceAuthorizer>(
            new ConfiguredAdminExperienceAuthorizer(options.Actors));
        services.AddSingleton(TimeProvider.System);
        services.AddHttpClient(SmpSessionAdminExperienceIdentity.ClientName, (provider, client) =>
        {
            var settings = provider.GetRequiredService<AdminExperienceHostOptions>().SmpIdentity;
            if (SmpIdentityOptions.IsAcceptableHostUrl(settings.HostUrl))
                client.BaseAddress = new Uri(settings.HostUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(settings.TimeoutSeconds, 1, 30));
        });
        services.AddSingleton<IAdminExperienceIdentity>(provider =>
        {
            var choice = AdminExperienceIdentityComposition.Choose(
                isDevelopment,
                identityOptions.Enabled,
                options,
                () => new DevelopmentAdminExperienceIdentity(
                    provider.GetRequiredService<IPlatformExecutionContextAccessor>(),
                    provider.GetRequiredService<IAdminExperienceAuthorizer>()),
                () => new SmpSessionAdminExperienceIdentity(
                    provider.GetRequiredService<IHttpClientFactory>(),
                    options.SmpIdentity,
                    new AdminExperienceOperatorRoleMap(options.OperatorRoleMap),
                    options.OwnerId,
                    provider.GetRequiredService<TimeProvider>()));
            var log = provider.GetRequiredService<ILoggerFactory>().CreateLogger("EAOS.AdminExperience");
            foreach (var warning in choice.Warnings)
                log.LogWarning("{Warning}", warning);
            if (choice.Identity is UnconfiguredAdminExperienceIdentity unconfigured)
                log.LogError(
                    "Admin Experience identity is not configured, so the catalogue denies every request. {Reason}",
                    unconfigured.Reason);
            else
                log.LogInformation(
                    "Admin Experience identity mode: {Mode}. Separation of duties: {SeparationOfDuties}.",
                    choice.Mode,
                    separationOfDuties);
            return choice.Identity;
        });

        if (databaseConfigured)
            services.AddScoped<IAdminExperienceStore, EfAdminExperienceStore>();
        else
            services.AddScoped<IAdminExperienceStore, UnconfiguredAdminExperienceStore>();

        services.AddScoped<AdminExperienceCatalogueService>();
        services.AddScoped<AdminExperienceRequest>();
        services.AddHostedService(provider => new AdminExperienceSeeder(
            provider.GetRequiredService<IServiceScopeFactory>(),
            options,
            databaseConfigured,
            provider.GetRequiredService<ILogger<AdminExperienceSeeder>>()));

        return services;
    }
}
