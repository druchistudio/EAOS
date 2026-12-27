using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EAOS.Host.Tests;

public sealed class HostCorsConfigurationTests
{
    [Fact]
    public void Development_registers_distinct_policies_with_expected_origins_methods_and_headers()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173",
                ["Cors:AllowedOrigins:1"] = "http://localhost:5173",
                ["Cors:AllowedOrigins:2"] = "http://localhost:5174",
                ["Cors:StudioOrigins:0"] = "http://localhost:3000"
            })
            .Build();
        var environment = new TestHostEnvironment(Environments.Development);

        var cors = HostCorsConfiguration.Register(services, configuration, environment);
        using var provider = services.BuildServiceProvider();
        var policies = provider.GetRequiredService<IOptions<CorsOptions>>().Value;

        Assert.True(cors.IsEnabled);
        Assert.Equal(new[] { "http://localhost:5173", "http://localhost:5174" }, cors.DevelopmentOrigins);
        Assert.Equal(new[] { "http://localhost:3000" }, cors.StudioOrigins);
        Assert.Equal(
            new[] { "http://localhost:5173", "http://localhost:5174", "http://localhost:3000" },
            cors.IdentityOrigins);

        var tenant = Assert.IsType<CorsPolicy>(policies.GetPolicy(HostCorsConfiguration.TenantPolicy));
        Assert.Equal(new[] { "http://localhost:5173", "http://localhost:5174" }, tenant.Origins);
        Assert.Contains("GET", tenant.Methods);
        Assert.Contains("OPTIONS", tenant.Methods);
        Assert.DoesNotContain("POST", tenant.Methods);
        Assert.Contains("X-Correlation-Id", tenant.Headers);
        Assert.Contains("X-Correlation-Id", tenant.ExposedHeaders);

        var onboarding = Assert.IsType<CorsPolicy>(policies.GetPolicy(HostCorsConfiguration.OnboardingPolicy));
        Assert.Contains("POST", onboarding.Methods);
        Assert.Contains("PUT", onboarding.Methods);
        Assert.Contains("DELETE", onboarding.Methods);

        var studio = Assert.IsType<CorsPolicy>(policies.GetPolicy(HostCorsConfiguration.StudioPolicy));
        Assert.Equal(new[] { "http://localhost:3000" }, studio.Origins);
        Assert.Contains("X-EAOS-Platform-Actor", studio.Headers);
        Assert.Contains("X-EAOS-Platform-Permission", studio.Headers);

        var identity = Assert.IsType<CorsPolicy>(policies.GetPolicy(HostCorsConfiguration.IdentityPolicy));
        Assert.Equal(cors.IdentityOrigins, identity.Origins);
        Assert.DoesNotContain("DELETE", identity.Methods);
    }

    [Fact]
    public void Non_development_environment_does_not_register_development_cors_policies()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "https://untrusted.example",
                ["Cors:StudioOrigins:0"] = "https://studio.example"
            })
            .Build();
        var environment = new TestHostEnvironment(Environments.Production);

        var cors = HostCorsConfiguration.Register(services, configuration, environment);

        Assert.False(cors.IsEnabled);
        Assert.Empty(cors.DevelopmentOrigins);
        Assert.Empty(cors.StudioOrigins);
        Assert.Empty(cors.IdentityOrigins);
        Assert.Null(cors.TenantPolicyIfEnabled);
        Assert.Null(cors.OnboardingPolicyIfEnabled);
        Assert.Null(cors.StudioPolicyIfEnabled);
        Assert.Null(cors.IdentityPolicyIfEnabled);
    }

    private sealed class TestHostEnvironment(string environmentName) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EAOS.Host.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
            = new Microsoft.Extensions.FileProviders.NullFileProvider();
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider { get; set; }
            = new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
