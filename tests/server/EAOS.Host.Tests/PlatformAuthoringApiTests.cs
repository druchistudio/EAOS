using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EAOS.Host.PlatformAuthoring;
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

        var commerce = new HttpRequestMessage(HttpMethod.Options, "/api/v1/platform/identity/login");
        commerce.Headers.Add("Origin", "http://127.0.0.1:5174");
        commerce.Headers.Add("Access-Control-Request-Method", "POST");
        commerce.Headers.Add("Access-Control-Request-Headers", "content-type");
        var commerceResponse = await client.SendAsync(commerce);
        Assert.Equal(HttpStatusCode.NoContent, commerceResponse.StatusCode);
        Assert.Equal(new[] { "http://127.0.0.1:5174" }, commerceResponse.Headers.GetValues("Access-Control-Allow-Origin").ToArray());
        Assert.Contains("POST", commerceResponse.Headers.GetValues("Access-Control-Allow-Methods").Single(), StringComparison.OrdinalIgnoreCase);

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
        missing.Content = JsonContent.Create(new { probe = true });
        var response = await client.SendAsync(missing);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(new[] { "http://localhost:5173" }, response.Headers.GetValues("Access-Control-Allow-Origin").ToArray());

        var denied = new HttpRequestMessage(HttpMethod.Put, "/api/v1/platform/authoring/missing-route");
        denied.Headers.Add("Origin", "http://evil.example");
        denied.Content = JsonContent.Create(new { probe = true });
        var deniedResponse = await client.SendAsync(denied);
        Assert.Equal(HttpStatusCode.NotFound, deniedResponse.StatusCode);
        Assert.False(deniedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Http_round_trip_reopens_from_a_new_host_and_previews_structure()
    {
        using var first = Factory();
        using var client = first.CreateClient();
        var created = await client.PostAsJsonAsync("/api/v1/platform/authoring/applications", Application());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var registered = await client.PostAsJsonAsync("/api/v1/platform/authoring/plugins", Plugin());
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var composed = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", Composition());
        Assert.Equal(HttpStatusCode.OK, composed.StatusCode);
        var defined = await client.PostAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/entities", Entity());
        Assert.Equal(HttpStatusCode.OK, defined.StatusCode);

        using var second = Factory();
        using var reopenedClient = second.CreateClient();
        var opened = await reopenedClient.GetFromJsonAsync<AuthoringDraftDocument>("/api/v1/platform/authoring/applications/druchi-commerce");
        Assert.NotNull(opened);
        Assert.Equal("druchi-commerce", opened.ApplicationId);
        Assert.Equal("product-catalogue", Assert.Single(opened.Plugins).PluginId);
        Assert.Equal("product", Assert.Single(opened.Entities).EntityId);
        Assert.Equal("product-catalogue", opened.Entities[0].Namespace);
        Assert.Equal(["name", "price"], opened.Entities[0].Fields.Select(field => field.FieldId).ToArray());

        var preview = await reopenedClient.GetFromJsonAsync<AuthoringPreviewDocument>("/api/v1/platform/authoring/applications/druchi-commerce/preview");
        Assert.NotNull(preview);
        Assert.False(preview.MetadataExecution);
        Assert.Equal("Design-time preview", preview.Label);
        Assert.Equal("Price", preview.Definition!.Entities[0].Fields[1].DisplayLabel);
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
    }

    [Fact]
    public async Task Invalid_ownership_returns_ordered_problem_details_and_keeps_the_draft()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/applications", Application())).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/plugins", Plugin())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", Composition())).StatusCode);

        var request = Entity();
        request.BrowserSuppliedPluginId = "product-catalogue";
        request.Namespace = "inventory";
        var response = await client.PostAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/entities", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("AUTHORING_REJECTED", document.RootElement.GetProperty("code").GetString());
        var diagnostics = document.RootElement.GetProperty("diagnostics").EnumerateArray().Select(item => $"{item.GetProperty("code").GetString()}:{item.GetProperty("path").GetString()}").ToArray();
        Assert.Equal("InvalidOwnership:browserPlugin|InvalidReference:namespace", string.Join("|", diagnostics));
        var errors = document.RootElement.GetProperty("errors").EnumerateArray().Select(item => item.GetProperty("code").GetString() ?? "").ToArray();
        Assert.Equal(["InvalidOwnership", "InvalidReference"], errors);

        var opened = await client.GetFromJsonAsync<AuthoringDraftDocument>("/api/v1/platform/authoring/applications/druchi-commerce");
        Assert.NotNull(opened);
        Assert.Empty(opened.Entities);
    }

    [Fact]
    public async Task Missing_draft_is_not_found_and_does_not_replace_another_application()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var academy = Application();
        academy.ApplicationId = "druchi-academy";
        academy.ApplicationCode = "academy";
        academy.Name = "DruChi Academy";
        academy.MetadataNamespace = "druchi-academy";
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/applications", academy)).StatusCode);

        var missing = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-commerce");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await missing.Content.ReadAsStringAsync());
        Assert.Equal("APPLICATION_NOT_FOUND", problem.RootElement.GetProperty("code").GetString());

        var opened = await client.GetFromJsonAsync<AuthoringDraftDocument>("/api/v1/platform/authoring/applications/druchi-academy");
        Assert.Equal("druchi-academy", opened!.ApplicationId);
        Assert.Equal("DruChi Academy", opened.Name);
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-academy.json")));
        Assert.False(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
    }

    [Fact]
    public async Task Unreadable_draft_file_is_a_store_failure_and_leaves_the_other_draft()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/applications", Application())).StatusCode);
        await File.WriteAllTextAsync(Path.Combine(_directory, "broken.json"), "{");

        var response = await client.GetAsync("/api/v1/platform/authoring/applications");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("AUTHORING_STORE_FAILED", problem.RootElement.GetProperty("code").GetString());
        Assert.NotEqual("APPLICATION_NOT_FOUND", problem.RootElement.GetProperty("code").GetString());
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
    }

    [Fact]
    public async Task Update_keeps_one_draft_file_and_delete_removes_only_that_draft()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/applications", Application())).StatusCode);
        var academy = Application();
        academy.ApplicationId = "druchi-academy";
        academy.ApplicationCode = "academy";
        academy.Name = "DruChi Academy";
        academy.MetadataNamespace = "druchi-academy";
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/applications", academy)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/platform/authoring/plugins", Plugin())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", Composition())).StatusCode);

        var moved = new UpdateApplicationRequest
        {
            ApplicationId = "other-commerce",
            ApplicationCode = "commerce",
            Name = "DruChi Commerce",
            Version = "1.0.0",
            MetadataNamespace = "druchi-commerce"
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce", moved)).StatusCode);
        Assert.False(File.Exists(Path.Combine(_directory, "other-commerce.json")));

        var collision = new UpdateApplicationRequest
        {
            ApplicationCode = "academy",
            Name = "DruChi Commerce",
            Version = "1.0.0",
            MetadataNamespace = "druchi-commerce"
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce", collision)).StatusCode);

        var update = new UpdateApplicationRequest
        {
            ApplicationId = "druchi-commerce",
            ApplicationCode = "commerce",
            Name = "Commerce Draft",
            Description = "Updated description",
            Version = "1.0.0",
            MetadataNamespace = "druchi-commerce"
        };
        var saved = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce", update);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var body = await saved.Content.ReadFromJsonAsync<AuthoringDraftDocument>();
        Assert.NotNull(body);
        Assert.Equal("druchi-commerce", body.ApplicationId);
        Assert.Equal("Commerce Draft", body.Name);
        Assert.Equal("Updated description", body.Description);
        Assert.Equal("product-catalogue", Assert.Single(body.Plugins).PluginId);

        var missing = await client.DeleteAsync("/api/v1/platform/authoring/applications/missing-application");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var deleted = await client.DeleteAsync("/api/v1/platform/authoring/applications/druchi-commerce");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-academy.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "plugins", "product-catalogue.json")));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseSetting("PlatformAuthoring:Directory", _directory);
    });

    private static CreateApplicationRequest Application() => new()
    {
        ApplicationId = "druchi-commerce",
        ApplicationCode = "commerce",
        Name = "DruChi Commerce",
        Description = "Authoring draft",
        Version = "1.0.0",
        MetadataNamespace = "druchi-commerce"
    };

    private static UpsertPluginRequest Plugin() => new()
    {
        PluginId = "product-catalogue",
        PluginCode = "catalogue",
        Name = "Product Catalogue",
        Description = "Owns the product entity",
        PublisherId = "druchi",
        Version = "1.0.0",
        ContractCompatibility = "^1.0.0",
        SchemaCompatibility = "^1.0.0",
        SupportedApplications = [new SupportedApplicationRequest { ApplicationId = "druchi-commerce", VersionRange = "^1.0.0" }]
    };

    private static SaveCompositionRequest Composition() => new()
    {
        Items = [new CompositionEntryRequest { PluginId = "product-catalogue", Requirement = "Mandatory", VersionRange = "^1.0.0" }]
    };

    private static DefineEntityRequest Entity() => new()
    {
        DefinitionId = "product-definition",
        EntityId = "product",
        Name = "Product",
        Description = "Product master data",
        PluginId = "product-catalogue",
        SchemaVersion = "1.0.0",
        DefinitionVersion = "1.0.0",
        Fields =
        [
            new AuthoringFieldRequest
            {
                DeclarationId = "product-name",
                FieldId = "name",
                DisplayLabel = "Name",
                DataType = "Text",
                Required = true
            },
            new AuthoringFieldRequest
            {
                DeclarationId = "product-price",
                FieldId = "price",
                DisplayLabel = "Price",
                DataType = "Decimal",
                Required = true,
                Financial = true
            }
        ]
    };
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
