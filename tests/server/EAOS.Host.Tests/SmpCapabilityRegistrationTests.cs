extern alias SmpHost;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using EAOS.SaaSManagement.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;
using EAOS.Infrastructure.AdminExperience;
using AppConfigurationApi = SmpHost::EAOS.SaaSManagement.Host.AppConfiguration.AppConfigurationApi;
using AppConfigurationCapabilityRegistration = SmpHost::EAOS.SaaSManagement.Host.AppConfiguration.AppConfigurationCapabilityRegistration;
using ThemeCatalogueApi = SmpHost::EAOS.SaaSManagement.Host.Themes.ThemeCatalogueApi;
using ThemeCatalogueCapabilityRegistration = SmpHost::EAOS.SaaSManagement.Host.Themes.ThemeCatalogueCapabilityRegistration;
using AdminExperienceApi = SmpHost::EAOS.SaaSManagement.Host.AdminExperience.AdminExperienceApi;
using AdminExperienceCapabilityRegistration = SmpHost::EAOS.SaaSManagement.Host.AdminExperience.AdminExperienceCapabilityRegistration;
using AdminExperienceHostOptions = SmpHost::EAOS.SaaSManagement.Host.AdminExperience.AdminExperienceHostOptions;
using AdminExperienceRequest = SmpHost::EAOS.SaaSManagement.Host.AdminExperience.AdminExperienceRequest;
using IAdminExperienceIdentity = SmpHost::EAOS.SaaSManagement.Host.AdminExperience.IAdminExperienceIdentity;
using AppConfigurationStore = EAOS.SaaSManagement.AppConfiguration.IAppConfigurationStore;
using EfAppConfigurationStore = EAOS.Infrastructure.AppConfiguration.EfAppConfigurationStore;
using UnconfiguredAppConfigurationStore = EAOS.Infrastructure.AppConfiguration.UnconfiguredAppConfigurationStore;
using EfAdminExperienceStore = EAOS.Infrastructure.AdminExperience.EfAdminExperienceStore;
using ThemeCatalogueStore = EAOS.SaaSManagement.Themes.IThemeCatalogueStore;
using EfThemeCatalogueStore = EAOS.Infrastructure.Themes.EfThemeCatalogueStore;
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
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(AppConfigurationStore));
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
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(AppConfigurationStore));
    }

    [Fact]
    public void Admin_theme_registration_uses_unconfigured_store_and_scoped_services_without_database()
    {
        var services = new ServiceCollection();

        var returned = ThemeCatalogueCapabilityRegistration.AddThemeCatalogueCapability(
            services,
            databaseConfigured: false);

        Assert.Same(services, returned);
        var store = Assert.Single(services, descriptor => descriptor.ServiceType == typeof(ThemeCatalogueStore));
        Assert.Equal(ServiceLifetime.Scoped, store.Lifetime);
        Assert.NotEqual(typeof(EfThemeCatalogueStore), store.ImplementationType);
        AssertScoped<ThemeCatalogueService>(services, typeof(ThemeCatalogueService));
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
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(ThemeCatalogueStore));
    }

    [Fact]
    public void Admin_experience_registration_keeps_capability_services_and_seed_lifecycle_owned_when_database_is_unconfigured()
    {
        var builder = WebApplication.CreateBuilder();
        var services = new ServiceCollection();
        var identityOptions = new DevelopmentIdentityOptions();

        var returned = AdminExperienceCapabilityRegistration.AddAdminExperienceCapability(
            services,
            builder.Configuration,
            builder.Environment,
            identityOptions,
            databaseConfigured: false);

        Assert.Same(services, returned);
        var store = Assert.Single(services, item => item.ServiceType == typeof(IAdminExperienceStore));
        Assert.Equal(ServiceLifetime.Scoped, store.Lifetime);
        Assert.Equal(typeof(UnconfiguredAdminExperienceStore), store.ImplementationType);
        AssertScoped<AdminExperienceCatalogueService>(services, typeof(AdminExperienceCatalogueService));
        AssertScoped<AdminExperienceRequest>(services, typeof(AdminExperienceRequest));
        Assert.Single(services, item => item.ServiceType == typeof(AdminExperienceHostOptions));
        Assert.Single(services, item => item.ServiceType == typeof(IAdminExperienceIdentity));
        Assert.Single(services, item => item.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void Admin_experience_registration_selects_EF_store_when_database_is_configured()
    {
        var builder = WebApplication.CreateBuilder();
        var services = new ServiceCollection();

        AdminExperienceCapabilityRegistration.AddAdminExperienceCapability(
            services,
            builder.Configuration,
            builder.Environment,
            new DevelopmentIdentityOptions(),
            databaseConfigured: true);

        var store = Assert.Single(services, item => item.ServiceType == typeof(IAdminExperienceStore));
        Assert.Equal(ServiceLifetime.Scoped, store.Lifetime);
        Assert.Equal(typeof(EfAdminExperienceStore), store.ImplementationType);
        AssertScoped<AdminExperienceCatalogueService>(services, typeof(AdminExperienceCatalogueService));
        AssertScoped<AdminExperienceRequest>(services, typeof(AdminExperienceRequest));
    }

    [Fact]
    public async Task Capability_endpoint_mappers_register_only_their_owned_route_groups()
    {
        var builder = WebApplication.CreateBuilder();

        // This test inspects route ownership only. Register handler dependencies so
        // Minimal API parameter binding recognizes them as services without
        // constructing database-backed capability implementations.
        builder.Services.AddScoped<AppConfigurationService>(_ => throw new InvalidOperationException("Route metadata test."));
        builder.Services.AddScoped<IPlatformExecutionContextAccessor>(_ => throw new InvalidOperationException("Route metadata test."));
        builder.Services.AddScoped<ThemeCatalogueService>(_ => throw new InvalidOperationException("Route metadata test."));
        builder.Services.AddScoped<AdminExperienceRequest>(_ => throw new InvalidOperationException("Route metadata test."));
        builder.Services.AddScoped<IAdminExperienceIdentity>(_ => throw new InvalidOperationException("Route metadata test."));

        await using var app = builder.Build();

        AppConfigurationApi.MapAppConfigurationApi(app);
        ThemeCatalogueApi.MapThemeCatalogueApi(app);
        AdminExperienceApi.MapAdminExperienceApi(app);

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => new
            {
                Route = endpoint.RoutePattern.RawText,
                Methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods
                    .Order(StringComparer.Ordinal)
                    .ToArray() ?? []
            })
            .Where(endpoint => endpoint.Route is not null)
            .ToArray();

        Assert.NotEmpty(routes);
        Assert.Contains(routes, endpoint => endpoint.Route!.StartsWith("/api/v1/app-configurations", StringComparison.Ordinal));
        Assert.Contains(routes, endpoint => endpoint.Route!.StartsWith("/api/v1/admin-themes", StringComparison.Ordinal));
        Assert.Contains(routes, endpoint => endpoint.Route!.StartsWith("/api/v1/admin-experience", StringComparison.Ordinal));
        Assert.All(routes, endpoint => Assert.True(
            endpoint.Route!.StartsWith("/api/v1/app-configurations", StringComparison.Ordinal)
            || endpoint.Route.StartsWith("/api/v1/admin-themes", StringComparison.Ordinal)
            || endpoint.Route.StartsWith("/api/v1/admin-experience", StringComparison.Ordinal),
            $"Unexpected route was mapped by a capability API: {endpoint.Route}"));
        // A route template may legitimately have multiple endpoints for different HTTP methods.
        // Uniqueness is therefore the route-template + HTTP-method combination.
        var endpointKeys = routes.Select(endpoint =>
            $"{endpoint.Route}|{string.Join(",", endpoint.Methods)}");
        Assert.Equal(endpointKeys.Count(), endpointKeys.Distinct(StringComparer.Ordinal).Count());
    }

    private static void AssertScoped<TImplementation>(
        IServiceCollection services,
        Type serviceType)
    {
        var descriptor = Assert.Single(services, item => item.ServiceType == serviceType);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
        Assert.Equal(typeof(TImplementation), descriptor.ImplementationType);
    }
}
