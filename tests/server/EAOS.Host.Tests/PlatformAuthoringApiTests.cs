using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace EAOS.Host.Tests;

public sealed class PlatformAuthoringApiTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-authoring-api-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Studio_preflight_is_allowed_for_authoring_only()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PlatformAuthoring:Directory", _directory);
            builder.UseSetting("Cors:StudioOrigins:0", "http://localhost:5173");
        });
        using var client = factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/authoring/applications");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "DELETE");
        request.Headers.Add("Access-Control-Request-Headers", "accept,content-type,x-correlation-id");
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(new[] { "http://localhost:5173" }, response.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        var allowedMethods = response.Headers.GetValues("Access-Control-Allow-Methods").Single();
        Assert.Contains("GET", allowedMethods, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("POST", allowedMethods, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PUT", allowedMethods, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DELETE", allowedMethods, StringComparison.OrdinalIgnoreCase);
        var allowedHeaders = response.Headers.GetValues("Access-Control-Allow-Headers").Single();
        Assert.Contains("Accept", allowedHeaders, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Content-Type", allowedHeaders, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("X-Correlation-Id", allowedHeaders, StringComparison.OrdinalIgnoreCase);

        var applications = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/authoring/applications");
        applications.Headers.Add("Origin", "http://localhost:5173");
        applications.Headers.Add("Accept", "application/json");
        applications.Headers.Add("X-Correlation-Id", "studio-connectivity");
        var applicationsResponse = await client.SendAsync(applications);
        Assert.Equal(HttpStatusCode.OK, applicationsResponse.StatusCode);
        Assert.Equal(new[] { "http://localhost:5173" }, applicationsResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());

        var health = new HttpRequestMessage(HttpMethod.Get, "/health");
        health.Headers.Add("Origin", "http://localhost:5173");
        var healthResponse = await client.SendAsync(health);
        Assert.Equal(HttpStatusCode.OK, healthResponse.StatusCode);
        Assert.False(healthResponse.Headers.Contains("Access-Control-Allow-Origin"));

        var management = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/management/tenants");
        management.Headers.Add("Origin", "http://localhost:5173");
        management.Headers.Add("Access-Control-Request-Method", "GET");
        management.Headers.Add("Access-Control-Request-Headers", "x-eaos-platform-actor,x-eaos-platform-permission");
        var managementResponse = await client.SendAsync(management);
        Assert.Equal(HttpStatusCode.NoContent, managementResponse.StatusCode);
        Assert.Equal(new[] { "http://localhost:5173" }, managementResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        Assert.Contains("X-EAOS-Platform-Actor", managementResponse.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Authorization", managementResponse.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Smp_identity_preflight_allows_the_studio_origin_and_bearer_requests()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("PlatformAuthoring:Directory", _directory));
        using var client = factory.CreateClient();

        var smp = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/identity/smp/login");
        smp.Headers.Add("Origin", "http://127.0.0.1:5178");
        smp.Headers.Add("Access-Control-Request-Method", "POST");
        smp.Headers.Add("Access-Control-Request-Headers", "content-type,authorization");
        var smpResponse = await client.SendAsync(smp);
        Assert.Equal(HttpStatusCode.NoContent, smpResponse.StatusCode);
        Assert.Equal(new[] { "http://127.0.0.1:5178" }, smpResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        var smpMethods = smpResponse.Headers.GetValues("Access-Control-Allow-Methods").Single();
        Assert.Contains("POST", smpMethods, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GET", smpMethods, StringComparison.OrdinalIgnoreCase);
        var smpHeaders = smpResponse.Headers.GetValues("Access-Control-Allow-Headers").Single();
        Assert.Contains("Content-Type", smpHeaders, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Authorization", smpHeaders, StringComparison.OrdinalIgnoreCase);

        var tenantLogin = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/identity/login");
        tenantLogin.Headers.Add("Origin", "http://127.0.0.1:5174");
        tenantLogin.Headers.Add("Access-Control-Request-Method", "POST");
        tenantLogin.Headers.Add("Access-Control-Request-Headers", "content-type");
        var tenantLoginResponse = await client.SendAsync(tenantLogin);
        Assert.Equal(HttpStatusCode.NoContent, tenantLoginResponse.StatusCode);
        Assert.Equal(new[] { "http://127.0.0.1:5174" }, tenantLoginResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        Assert.Contains("POST", tenantLoginResponse.Headers.GetValues("Access-Control-Allow-Methods").Single(), StringComparison.OrdinalIgnoreCase);

        var management = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/management/plugins");
        management.Headers.Add("Origin", "http://127.0.0.1:5178");
        management.Headers.Add("Access-Control-Request-Method", "GET");
        management.Headers.Add("Access-Control-Request-Headers", "authorization");
        var managementResponse = await client.SendAsync(management);
        Assert.Equal(HttpStatusCode.NoContent, managementResponse.StatusCode);
        Assert.Equal(new[] { "http://127.0.0.1:5178" }, managementResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        Assert.Contains("Authorization", managementResponse.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);

        var catalogue = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/catalogue/plugins");
        catalogue.Headers.Add("Origin", "http://127.0.0.1:5178");
        catalogue.Headers.Add("Access-Control-Request-Method", "GET");
        catalogue.Headers.Add("Access-Control-Request-Headers", "authorization");
        var catalogueResponse = await client.SendAsync(catalogue);
        Assert.Equal(HttpStatusCode.NoContent, catalogueResponse.StatusCode);
        Assert.Equal(new[] { "http://127.0.0.1:5178" }, catalogueResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        Assert.Contains("GET", catalogueResponse.Headers.GetValues("Access-Control-Allow-Methods").Single(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Authorization", catalogueResponse.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);

        var denied = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/identity/smp/session");
        denied.Headers.Add("Origin", "http://evil.example");
        denied.Headers.Add("Access-Control-Request-Method", "GET");
        var deniedResponse = await client.SendAsync(denied);
        Assert.False(deniedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Studio_authoring_uses_its_own_policy_and_leaves_the_tenant_policy_intact()
    {
        var messages = new ConcurrentQueue<string>();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PlatformAuthoring:Directory", _directory);
            builder.ConfigureLogging(logging => logging.AddProvider(new CollectingLoggerProvider(messages)));
        });
        using var client = factory.CreateClient();

        var studio = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/authoring/plugins");
        studio.Headers.Add("Origin", "http://localhost:5173");
        var studioResponse = await client.SendAsync(studio);
        Assert.Equal(HttpStatusCode.OK, studioResponse.StatusCode);
        Assert.Equal(new[] { "http://localhost:5173" }, studioResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        Assert.DoesNotContain(messages, message => message.Contains("CORS policy execution failed", StringComparison.Ordinal));

        var tenant = new HttpRequestMessage(HttpMethod.Get, "/api/v1/development/application-context");
        tenant.Headers.Add("Origin", "http://localhost:5174");
        var tenantResponse = await client.SendAsync(tenant);
        Assert.True(tenantResponse.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Equal(new[] { "http://localhost:5174" }, tenantResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());

        var denied = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/authoring/applications");
        denied.Headers.Add("Origin", "http://evil.example");
        denied.Headers.Add("Access-Control-Request-Method", "GET");
        var deniedResponse = await client.SendAsync(denied);
        Assert.False(deniedResponse.Headers.Contains("Access-Control-Allow-Origin"));

        var tenantOnAuthoring = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/authoring/applications");
        tenantOnAuthoring.Headers.Add("Origin", "http://localhost:5174");
        var tenantAuthoring = await client.SendAsync(tenantOnAuthoring);
        Assert.False(tenantAuthoring.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Missing_authoring_route_stays_readable_to_the_studio_origin()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PlatformAuthoring:Directory", _directory);
            builder.UseSetting("Cors:StudioOrigins:0", "http://localhost:5173");
        });
        using var client = factory.CreateClient();
        var missing = new HttpRequestMessage(HttpMethod.Put, "/api/v1/platform/authoring/missing-route");
        missing.Headers.Add("Origin", "http://localhost:5173");
        missing.Content = new StringContent("{\"probe\":true}", System.Text.Encoding.UTF8, "application/json");
        var response = await client.SendAsync(missing);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(new[] { "http://localhost:5173" }, response.Headers.GetValues("Access-Control-Allow-Origin").ToArray());

        var denied = new HttpRequestMessage(HttpMethod.Put, "/api/v1/platform/authoring/missing-route");
        denied.Headers.Add("Origin", "http://evil.example");
        denied.Content = new StringContent("{\"probe\":true}", System.Text.Encoding.UTF8, "application/json");
        var deniedResponse = await client.SendAsync(denied);
        Assert.Equal(HttpStatusCode.NotFound, deniedResponse.StatusCode);
        Assert.False(deniedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }
}

file sealed class CollectingLoggerProvider(ConcurrentQueue<string> messages) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new CollectingLogger(messages);

    public void Dispose()
    {
    }

    private sealed class CollectingLogger(ConcurrentQueue<string> messages) : ILogger
    {
        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            messages.Enqueue(formatter(state, exception));
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        public void Dispose()
        {
        }
    }
}
