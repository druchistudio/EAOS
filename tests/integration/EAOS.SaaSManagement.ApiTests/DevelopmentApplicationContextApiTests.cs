extern alias TenantHost;

using System.Net;
using System.Text.Json;
using EAOS.Contracts.ApplicationContext;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;

namespace EAOS.SaaSManagement.ApiTests;

[Collection("ApplicationContext")]
public sealed class DevelopmentApplicationContextApiTests : IDisposable
{
    private readonly ApplicationContextSqlFixture _fixture;
    private readonly List<IDisposable> _disposables = [];

    public DevelopmentApplicationContextApiTests(ApplicationContextSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public void Development_context_is_refused_outside_development()
    {
        var previousIdentity = Environment.GetEnvironmentVariable("DevelopmentIdentity__Enabled");
        Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", "true");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", "false");
        try
        {
            var exception = Assert.ThrowsAny<Exception>(() =>
            {
                using var client = CreateClient(Environments.Production);
                _ = client.GetAsync("/health").GetAwaiter().GetResult();
            });
            Assert.Contains("Development application context cannot be enabled outside the Development environment.", Flatten(exception), StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", null);
            Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", previousIdentity);
        }
    }

    [Fact]
    public async Task Disabled_context_does_not_resolve_a_browser_tenant()
    {
        Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", "false");
        using var client = CreateClient(Environments.Development);
        var response = await client.GetAsync("/api/v1/development/application-context?tenantId=browser-tenant&connectionString=Server%3Dsecret");
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("browser-tenant", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Server=", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Unavailable_context_does_not_echo_a_browser_tenant()
    {
        Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", "false");
        using var client = CreateClient(Environments.Development);
        var response = await client.GetAsync("/api/v1/development/application-context");
        var body = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(body).RootElement;
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(DevelopmentApplicationContextPolicy.UnavailableCode, json.GetProperty("code").GetString());
        Assert.Contains("Production authentication and tenant resolution are not implemented.", body, StringComparison.Ordinal);
        Assert.DoesNotContain("dev-tenant", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Browser_supplied_identifiers_are_not_authoritative()
    {
        Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", null);
        using var client = CreateClient(Environments.Development);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/development/application-context?tenantId=browser-tenant&instanceId=browser-instance&firmId=browser-firm");
        request.Headers.TryAddWithoutValidation("X-Tenant-Id", "browser-tenant");
        request.Headers.TryAddWithoutValidation("X-Instance-Id", "browser-instance");
        request.Headers.TryAddWithoutValidation("X-Connection-String", "Server=secret");
        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(body).RootElement;
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(DevelopmentApplicationContextPolicy.UntrustedContextCode, json.GetProperty("code").GetString());
        Assert.DoesNotContain("browser-tenant", body, StringComparison.Ordinal);
        Assert.DoesNotContain("browser-instance", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Server=", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("dev-tenant", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Development_context_returns_only_the_server_catalogue()
    {
        Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", null);
        using var client = CreateClient(Environments.Development);
        var response = await client.GetAsync("/api/v1/development/application-context");
        var body = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(body).RootElement;
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("development-only", json.GetProperty("resolution").GetString());
        Assert.Equal("server-configuration", json.GetProperty("authoritativeSource").GetString());
        Assert.Equal("not-implemented", json.GetProperty("productionAuthentication").GetString());
        Assert.Equal("dev-tenant", json.GetProperty("tenant").GetProperty("id").GetString());
        Assert.Equal("Development Tenant", json.GetProperty("tenant").GetProperty("displayName").GetString());

        var commerce = json.GetProperty("applications").EnumerateArray().Single(item => item.GetProperty("code").GetString() == "commerce");
        var academy = json.GetProperty("applications").EnumerateArray().Single(item => item.GetProperty("code").GetString() == "academy");
        Assert.False(commerce.GetProperty("businessFunctionalityImplemented").GetBoolean());
        Assert.False(academy.GetProperty("businessFunctionalityImplemented").GetBoolean());
        Assert.Equal(2, commerce.GetProperty("instances").GetArrayLength());
        Assert.Equal("dev-firm-north", commerce.GetProperty("instances")[0].GetProperty("firmId").GetString());
        Assert.Equal("dev-firm-campus", academy.GetProperty("instances")[0].GetProperty("firmId").GetString());
        Assert.DoesNotContain("connectionString", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Server=", body, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("development-fixture", commerce.GetProperty("instances")[0].GetProperty("source").GetString());
        Assert.Equal("isolated-instance-database-not-provisioned", commerce.GetProperty("instances")[0].GetProperty("databaseIsolation").GetString());
    }

    [Fact]
    public void Forbidden_configuration_keys_and_crossed_firms_are_rejected()
    {
        var forbidden = Assert.Throws<InvalidOperationException>(() =>
            DevelopmentApplicationContextPolicy.RejectForbiddenKeys(["Applications:0:ConnectionString"]));
        Assert.Contains("connection material", forbidden.Message, StringComparison.OrdinalIgnoreCase);

        var options = ValidOptions();
        options.Applications.Add(new DevelopmentApplicationOptions
        {
            Code = "academy",
            Name = "DruChi Academy",
            Instances =
            [
                new DevelopmentInstanceOptions
                {
                    InstanceId = "dev-academy-campus",
                    FirmId = "dev-firm-campus",
                    FirmName = "Campus Academy",
                    Label = "Campus Academy instance"
                }
            ]
        });
        options.Applications[0].Instances.Add(new DevelopmentInstanceOptions
        {
            InstanceId = "dev-commerce-east",
            FirmId = "dev-firm-campus",
            FirmName = "Campus Academy",
            Label = "Crossed instance"
        });
        var crossed = Assert.Throws<InvalidOperationException>(() => DevelopmentApplicationContextPolicy.CreateDocument(options));
        Assert.Contains("One firm belongs to one application instance.", crossed.Message, StringComparison.Ordinal);

        var claimedOptions = ValidOptions();
        claimedOptions.Applications[0].BusinessFunctionalityImplemented = true;
        var claimed = Assert.Throws<InvalidOperationException>(() => DevelopmentApplicationContextPolicy.CreateDocument(claimedOptions));
        Assert.Contains("cannot claim business functionality", claimed.Message, StringComparison.Ordinal);

        Assert.True(DevelopmentApplicationContextPolicy.IsUntrustedRequestName("X-Tenant-Id"));
        Assert.True(DevelopmentApplicationContextPolicy.IsUntrustedRequestName("connectionString"));
        Assert.False(DevelopmentApplicationContextPolicy.IsUntrustedRequestName("X-Correlation-Id"));
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
            disposable.Dispose();
        Environment.SetEnvironmentVariable("DevelopmentApplicationContext__Enabled", null);
    }

    private HttpClient CreateClient(string environment)
    {
        var catalog = new SqlConnectionStringBuilder(_fixture.ConnectionString).InitialCatalog;
        Assert.Equal(ApplicationContextSqlFixture.DatabaseName, catalog);
        Assert.NotEqual("SaaSManagementDB", catalog);
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, _fixture.ConnectionString);
        var factory = new WebApplicationFactory<TenantHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseContentRoot(ContentRoot());
            builder.UseSetting("TenantDatabases:SmpIdentityDatabase", ApplicationContextSqlFixture.DatabaseName);
        });
        _disposables.Add(factory);
        return factory.CreateClient();
    }

    private static DevelopmentApplicationContextOptions ValidOptions() => new()
    {
        Enabled = true,
        TenantId = "dev-tenant",
        TenantDisplayName = "Development Tenant",
        Applications =
        [
            new DevelopmentApplicationOptions
            {
                Code = "commerce",
                Name = "DruChi Commerce",
                Instances =
                [
                    new DevelopmentInstanceOptions
                    {
                        InstanceId = "dev-commerce-north",
                        FirmId = "dev-firm-north",
                        FirmName = "North Trading",
                        Label = "North Trading instance"
                    }
                ]
            }
        ]
    };

    private static string ContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "server", "EAOS.Host", "EAOS.Host.csproj");
            if (File.Exists(candidate))
                return Path.GetDirectoryName(candidate)!;
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Could not locate EAOS.Host.");
    }

    private static string Flatten(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
            messages.Add(current.ToString());
        return string.Join(Environment.NewLine, messages);
    }
}
