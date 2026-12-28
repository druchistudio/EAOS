extern alias SmpHost;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using AppConfigurationApi = SmpHost::EAOS.SaaSManagement.Host.AppConfiguration.AppConfigurationApi;
using AppConfigurationCapabilityRegistration = SmpHost::EAOS.SaaSManagement.Host.AppConfiguration.AppConfigurationCapabilityRegistration;
using ThemeCatalogueApi = SmpHost::EAOS.SaaSManagement.Host.Themes.ThemeCatalogueApi;
using ThemeCatalogueCapabilityRegistration = SmpHost::EAOS.SaaSManagement.Host.Themes.ThemeCatalogueCapabilityRegistration;
using AdminExperienceApi = SmpHost::EAOS.SaaSManagement.Host.AdminExperience.AdminExperienceApi;
using AppConfigurationStore = EAOS.SaaSManagement.AppConfiguration.IAppConfigurationStore;
using EfAppConfigurationStore = EAOS.Infrastructure.AppConfiguration.EfAppConfigurationStore;
using UnconfiguredAppConfigurationStore = EAOS.Infrastructure.AppConfiguration.UnconfiguredAppConfigurationStore;
using ThemeCatalogueStore = EAOS.SaaSManagement.Themes.IThemeCatalogueStore;
using EfThemeCatalogueStore = EAOS.Infrastructure.Themes.EfThemeCatalogueStore;
using UnconfiguredThemeCatalogueStore = EAOS.Infrastructure.Themes.UnconfiguredThemeCatalogueStore;
using AppConfigurationService = EAOS.SaaSManagement.AppConfiguration.AppConfigurationService;
using ThemeCatalogueService = EAOS.SaaSManagement.Themes.ThemeCatalogueService;

namespace EAOS.Host.Tests;

public sealed class SmpCapabilityRegistrationTests
{
    [Fact]
    public void App_configuration_registration_uses_unconfigured_store_and_scoped_services_without_database()
    {
        var services = new ServiceCollection();

        var returned = AppConfigurationCapabilityRegistration.AddAppConfigurationCapability(
            services,
            databaseConfigured: false);

        Assert.Same(services, returned);
        AssertScoped<UnconfiguredAppConfigurationStore>(services, typeof(AppConfigurationStore));
        AssertScoped<AppConfigurationService>(services, typeof(AppConfigurationService));
        Assert.Single(services.Where(descriptor => descriptor.ServiceType == typeof(AppConfigurationStore)));
    }

    [Fact]
    public void App_configuration_registration_uses_EF_store_when_database_is_configured()
    {
        var services = new ServiceCollection();

        AppConfigurationCapabilityRegistration.AddAppConfigurationCapability(
            services,
            databaseConfigured: true);

        AssertScoped<EfAppConfigurationStore>(services, typeof(AppConfigurationStore));
        AssertScoped<AppConfigurationService>(services, typeof(AppConfigurationService));
        Assert.Single(services.Where(descriptor => descriptor.ServiceType == typeof(AppConfigurationStore)));
    }

    [Fact]
    public void Admin_theme_registration_uses_unconfigured_store_and_scoped_services_without_database()
    {
        var services = new ServiceCollection();

        var returned = ThemeCatalogueCapabilityRegistration.AddThemeCatalogueCapability(
            services,
            databaseConfigured: false);

        Assert.Same(services, returned);
        AssertScoped<UnconfiguredThemeCatalogueStore>(services, typeof(ThemeCatalogueStore));
        AssertScoped<ThemeCatalogueService>(services, typeof(ThemeCatalogueService));
        Assert.Single(services.Where(descriptor => descriptor.ServiceType == typeof(ThemeCatalogueStore)));
    }

    [Fact]
    public void Admin_theme_registration_uses_EF_store_when_database_is_configured()
    {
        var services = new ServiceCollection();

        ThemeCatalogueCapabilityRegistration.AddThemeCatalogueCapability(
            services,
            databaseConfigured: true);

        AssertScoped<EfThemeCatalogueStore>(services, typeof(ThemeCatalogueStore));
        AssertScoped<ThemeCatalogueService>(services, typeof(ThemeCatalogueService));
        Assert.Single(services.Where(descriptor => descriptor.ServiceType == typeof(ThemeCatalogueStore)));
    }

    [Fact]
    public async Task Capability_endpoint_mappers_register_only_their_owned_route_groups()
    {
        var builder = WebApplication.CreateBuilder();
        await using var app = builder.Build();

        AppConfigurationApi.MapAppConfigurationApi(app);
        ThemeCatalogueApi.MapThemeCatalogueApi(app);
        AdminExperienceApi.MapAdminExperienceApi(app);

        var routes = app.DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .Where(route => route is not null)
            .ToArray();

        Assert.NotEmpty(routes);
        Assert.Contains(routes, route => route!.StartsWith("/api/v1/app-configurations", StringComparison.Ordinal));
        Assert.Contains(routes, route => route!.StartsWith("/api/v1/admin-themes", StringComparison.Ordinal));
        Assert.Contains(routes, route => route!.StartsWith("/api/v1/admin-experience", StringComparison.Ordinal));
        Assert.All(routes, route => Assert.True(
            route!.StartsWith("/api/v1/app-configurations", StringComparison.Ordinal)
            || route.StartsWith("/api/v1/admin-themes", StringComparison.Ordinal)
            || route.StartsWith("/api/v1/admin-experience", StringComparison.Ordinal),
            $"Unexpected route was mapped by a capability API: {route}"));
        Assert.Equal(routes.Length, routes.Distinct(StringComparer.Ordinal).Count());
    }

    private static void AssertScoped<TImplementation>(
        IServiceCollection services,
        Type serviceType)
    {
        var descriptor = Assert.Single(services.Where(item => item.ServiceType == serviceType));
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(typeof(TImplementation), descriptor.ImplementationType);
    }
}
