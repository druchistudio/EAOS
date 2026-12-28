using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.SaaSManagement.Host.AppConfiguration;

/// <summary>
/// Explicit AppConfiguration capability composition. The SMP host supplies shared
/// database infrastructure; this capability owns its store adapter and service.
/// </summary>
public static class AppConfigurationCapabilityRegistration
{
    public static IServiceCollection AddAppConfigurationCapability(
        this IServiceCollection services,
        bool databaseConfigured)
    {
        if (databaseConfigured)
            services.AddScoped<IAppConfigurationStore, EfAppConfigurationStore>();
        else
            services.AddScoped<IAppConfigurationStore, UnconfiguredAppConfigurationStore>();

        services.AddScoped<AppConfigurationService>();
        return services;
    }
}
