using EAOS.Infrastructure.Themes;
using EAOS.SaaSManagement.Themes;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.SaaSManagement.Host.Themes;

/// <summary>
/// Explicit Admin Theme capability composition. Shared database infrastructure
/// remains owned by the SMP host; the theme capability owns its store and service.
/// </summary>
public static class ThemeCatalogueCapabilityRegistration
{
    public static IServiceCollection AddThemeCatalogueCapability(
        this IServiceCollection services,
        bool databaseConfigured)
    {
        if (databaseConfigured)
            services.AddScoped<IThemeCatalogueStore, EfThemeCatalogueStore>();
        else
            services.AddScoped<IThemeCatalogueStore, UnconfiguredThemeCatalogueStore>();

        services.AddScoped<ThemeCatalogueService>();
        return services;
    }
}
