using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EAOS.Host.Tests;

public sealed class OnboardingApiTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-onboarding-api-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();

    [Fact]
    public async Task Onboarding_preflight_allows_post_without_opening_the_tenant_get_policy()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var onboarding = await Preflight(client, "/api/v1/platform/onboarding/quotes", "POST");
        Assert.Equal(HttpStatusCode.NoContent, onboarding.StatusCode);
        var onboardingMethods = onboarding.Headers.GetValues("Access-Control-Allow-Methods").Single();
        Assert.Contains("POST", onboardingMethods, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("GET", onboardingMethods, StringComparison.OrdinalIgnoreCase);

        var context = await Preflight(client, "/api/v1/development/application-context", "POST");
        Assert.Equal(HttpStatusCode.NoContent, context.StatusCode);
        var contextMethods = context.Headers.GetValues("Access-Control-Allow-Methods").Single();
        Assert.DoesNotContain("POST", contextMethods, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Api_hides_numeric_levels_and_verifies_payment_before_launch()
    {
        using var factory = Factory();
        using var client = factory.CreateClient();
        var plans = await client.GetStringAsync("/api/v1/platform/onboarding/applications/commerce/plans");
        AssertNoLevel(JsonDocument.Parse(plans).RootElement);
        Assert.Contains("Diamond", plans, StringComparison.Ordinal);

        var tenantResponse = await client.PostAsJsonAsync("/api/v1/platform/onboarding/tenants", new { organizationName = "South Trading", adminEmail = "south@example.com", mobileNumber = "+919800000001" });
        Assert.Equal(HttpStatusCode.OK, tenantResponse.StatusCode);
        var tenant = await tenantResponse.Content.ReadFromJsonAsync<JsonElement>();
        var tenantId = tenant.GetProperty("id").GetString();

        var quoteResponse = await client.PostAsJsonAsync("/api/v1/platform/onboarding/quotes", new
        {
            tenantId,
            applicationCode = "commerce",
            planId = "commerce-diamond",
            selectedPluginIds = new[] { "accounts" }
        });
        var quoteJson = await quoteResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, quoteResponse.StatusCode);
        AssertNoLevel(JsonDocument.Parse(quoteJson).RootElement);
        var quote = JsonDocument.Parse(quoteJson).RootElement;
        Assert.True(quote.GetProperty("payable").GetBoolean());
        Assert.Equal(179.00m, quote.GetProperty("amountDue").GetDecimal());
        var checkoutId = quote.GetProperty("checkoutId").GetString();

        var spoofed = await client.PostAsJsonAsync($"/api/v1/platform/onboarding/checkouts/{checkoutId}/pay", new { paymentSucceeded = true });
        Assert.Equal(HttpStatusCode.PaymentRequired, spoofed.StatusCode);
        var spoofedBody = await spoofed.Content.ReadAsStringAsync();
        Assert.Contains("payment-unverified", spoofedBody, StringComparison.Ordinal);

        var paid = await client.PostAsJsonAsync($"/api/v1/platform/onboarding/checkouts/{checkoutId}/pay", new
        {
            tenantId,
            methodId = "cash",
            paymentDate = "2026-12-01",
            paymentSucceeded = true,
            amount = 179.00m
        });
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        var payment = await paid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Verification in Progress", payment.GetProperty("status").GetString());
        var blocked = await client.PostAsJsonAsync($"/api/v1/platform/onboarding/checkouts/{checkoutId}/provision", new { databaseName = "master" });
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("payment-required", await blocked.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var verify = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/platform/payments/{payment.GetProperty("paymentId").GetString()}/verify")
        {
            Content = JsonContent.Create(new { note = "Receipt matches the server invoice." })
        };
        verify.Headers.Add("X-EAOS-Platform-Actor", "eaos-admin");
        verify.Headers.Add("X-EAOS-Platform-Permission", "payment-verification");
        var verified = await client.SendAsync(verify);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        Assert.Equal("Payment Verified", (await verified.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        var launched = await client.PostAsJsonAsync($"/api/v1/platform/onboarding/checkouts/{checkoutId}/provision", new { databaseName = "master" });
        var launchJson = await launched.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, launched.StatusCode);
        AssertNoLevel(JsonDocument.Parse(launchJson).RootElement);
        var launch = JsonDocument.Parse(launchJson).RootElement;
        Assert.Equal("ready", launch.GetProperty("status").GetString());
        Assert.Equal("Diamond", launch.GetProperty("planName").GetString());
        Assert.DoesNotContain("connectionString", launchJson, StringComparison.OrdinalIgnoreCase);
        var instanceId = launch.GetProperty("instanceId").GetString();
        var plugins = launch.GetProperty("plugins").EnumerateArray().Select(item => item.GetProperty("pluginId").GetString()).ToArray();
        Assert.Contains("accounts", plugins);
        Assert.Contains("jobwork", plugins);
        Assert.DoesNotContain("fees", plugins);

        var mismatch = await client.GetAsync($"/api/v1/platform/onboarding/instances/{instanceId}?applicationCode=academy");
        Assert.Equal(HttpStatusCode.Conflict, mismatch.StatusCode);
        var read = await client.GetAsync($"/api/v1/platform/onboarding/instances/{instanceId}?applicationCode=commerce");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var plane = new OnboardingStore(_directory).Load();
        var databaseName = plane.Instances.Single().DatabaseName;
        Assert.StartsWith(_prefix + "_", databaseName, StringComparison.Ordinal);
        Assert.NotEqual("master", databaseName);
        Assert.Equal("Completed", plane.Instances.Single().ProvisioningState);
        Assert.False(File.Exists(Path.Combine(_directory, "control-plane.json")));
    }

    public void Dispose()
    {
        new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = _prefix }).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private WebApplicationFactory<Program> Factory() => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
    {
        builder.UseSetting("PlatformFoundation:Directory", _directory);
        builder.UseSetting("TenantDatabases:NamePrefix", _prefix);
    });

    private static async Task<HttpResponseMessage> Preflight(HttpClient client, string path, string method)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", "http://localhost:5174");
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "accept,content-type,x-correlation-id");
        return await client.SendAsync(request);
    }

    private static void AssertNoLevel(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                Assert.False(property.Name is "numericLevel" or "minimumLevel" or "level");
                AssertNoLevel(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                AssertNoLevel(item);
        }
    }
}
