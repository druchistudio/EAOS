using System.Net;
using System.Text.Json;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EAOS.Host.Tests;

public sealed class PlatformInfoEndpointTests
{
    [Fact]
    public async Task Platform_info_endpoint_preserves_legacy_fields_and_serializes_default_identity_and_capability()
    {
        using var response = await SendPlatformInfoAsync(new PlatformHostOptions());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await ReadJsonAsync(response);
        var root = document.RootElement;

        Assert.Equal("EAOS", root.GetProperty("platform").GetString());
        Assert.Equal("DruChi Studio", root.GetProperty("product").GetString());
        Assert.Equal("v1", root.GetProperty("apiVersion").GetString());
        Assert.Equal("tenant-scope-not-enabled", root.GetProperty("configurationPersistence").GetString());

        var identity = root.GetProperty("identity");
        Assert.Equal("eaos", identity.GetProperty("platformId").GetString());
        Assert.Equal("EAOS", identity.GetProperty("platformName").GetString());
        Assert.Equal("druchi-studio", identity.GetProperty("productId").GetString());
        Assert.Equal("DruChi Studio", identity.GetProperty("productName").GetString());

        var capability = Assert.Single(root.GetProperty("capabilities").EnumerateArray());
        Assert.Equal("tenant-configuration-persistence", capability.GetProperty("id").GetString());
        Assert.Equal("disabled", capability.GetProperty("status").GetString());
        Assert.Contains("trusted tenant context", capability.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Platform_info_endpoint_projects_configured_identity_without_changing_legacy_fields()
    {
        var options = new PlatformHostOptions
        {
            PlatformId = "eaos",
            PlatformName = "EAOS Platform",
            ProductId = "commerce",
            ProductName = "DruChi Commerce"
        };

        using var response = await SendPlatformInfoAsync(options);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await ReadJsonAsync(response);
        var root = document.RootElement;

        Assert.Equal("EAOS", root.GetProperty("platform").GetString());
        Assert.Equal("DruChi Studio", root.GetProperty("product").GetString());
        Assert.Equal("v1", root.GetProperty("apiVersion").GetString());
        Assert.Equal("tenant-scope-not-enabled", root.GetProperty("configurationPersistence").GetString());

        var identity = root.GetProperty("identity");
        Assert.Equal("eaos", identity.GetProperty("platformId").GetString());
        Assert.Equal("EAOS Platform", identity.GetProperty("platformName").GetString());
        Assert.Equal("commerce", identity.GetProperty("productId").GetString());
        Assert.Equal("DruChi Commerce", identity.GetProperty("productName").GetString());

        var capability = Assert.Single(root.GetProperty("capabilities").EnumerateArray());
        Assert.Equal("tenant-configuration-persistence", capability.GetProperty("id").GetString());
        Assert.Equal("disabled", capability.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Platform_info_mapping_fails_fast_for_invalid_configured_identity()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production,
            ApplicationName = typeof(PlatformInfoEndpointTests).Assembly.FullName
        });
        builder.Services.AddSingleton(new PlatformHostOptions { ProductId = "DruChi-Commerce" });

        await using var app = builder.Build();

        var exception = Assert.Throws<InvalidOperationException>(() => app.MapPlatformInfo());

        Assert.Contains("PlatformHost:ProductId", exception.Message);
    }


    [Theory]
    [InlineData("PlatformHost:PlatformId", "EAOS", "PlatformId")]
    [InlineData("PlatformHost:PlatformName", " ", "PlatformName")]
    [InlineData("PlatformHost:ProductId", "DruChi-Commerce", "ProductId")]
    [InlineData("PlatformHost:ProductName", "DruChi Studio ", "ProductName")]
    public void Platform_service_registration_fails_fast_for_invalid_identity_configuration(
        string configurationKey,
        string invalidValue,
        string expectedOptionName)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Development,
            ApplicationName = typeof(PlatformInfoEndpointTests).Assembly.FullName
        });
        builder.Configuration[configurationKey] = invalidValue;

        var exception = Assert.Throws<InvalidOperationException>(
            () => builder.Services.AddEaosPlatformServices(builder.Configuration, builder.Environment));

        Assert.Contains($"PlatformHost:{expectedOptionName}", exception.Message);
    }

    private static async Task<HttpResponseMessage> SendPlatformInfoAsync(PlatformHostOptions options)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production,
            ApplicationName = typeof(PlatformInfoEndpointTests).Assembly.FullName
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(options);

        var app = builder.Build();
        app.MapPlatformInfo();
        await app.StartAsync();

        try
        {
            return await app.GetTestClient().GetAsync("/api/v1/platform/info");
        }
        finally
        {
            await app.DisposeAsync();
        }
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body);
    }
}
