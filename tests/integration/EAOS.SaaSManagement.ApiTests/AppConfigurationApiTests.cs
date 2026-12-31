extern alias SaaSHost;
extern alias TenantHost;

using System.Net;
using System.Text;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EAOS.SaaSManagement.ApiTests;

[Collection("SaaSApi")]
public sealed class AppConfigurationApiTests : IDisposable
{
    private readonly ApiSqlFixture _fixture;
    private readonly List<IDisposable> _disposables = [];

    public AppConfigurationApiTests(ApiSqlFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Development_identity_is_rejected_until_explicitly_enabled()
    {
        using var disabled = CreateClient(development: true, identityEnabled: false);
        var anonymous = await disabled.GetAsync("/api/v1/app-configurations");
        var problem = await AssertProblem(anonymous, StatusCodes.Status401Unauthorized, AppConfigurationErrorCodes.AuthenticationRequired);
        Assert.Equal("AUTHENTICATION_REQUIRED", problem.GetProperty("code").GetString());

        var exception = Assert.ThrowsAny<Exception>(() =>
        {
            using var client = CreateClient(development: false, identityEnabled: true);
            _ = client.GetAsync("/health").GetAwaiter().GetResult();
        });
        Assert.Contains("Development identity", Flatten(exception), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Platform_configuration_supports_etag_conflicts_and_owner_boundary()
    {
        using var client = CreateClient(development: true, identityEnabled: true);
        var key = NewKey();
        var created = await client.PostAsync("/api/v1/app-configurations?ownerId=client-supplied-owner", JsonContent(Body(key)));
        var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        var id = createdJson.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal($"/api/v1/app-configurations/{id}", created.Headers.Location!.OriginalString);
        var etag = created.Headers.ETag!.Tag;
        Assert.Equal(etag, createdJson.GetProperty("eTag").GetString());
        Assert.Equal("Platform", createdJson.GetProperty("ownerType").GetString());
        Assert.False(createdJson.TryGetProperty("secretReference", out _));

        await using (var db = _fixture.CreateDb())
        {
            var row = await db.AppConfigurations.AsNoTracking().SingleAsync(x => x.Id == id);
            Assert.Equal(AppConfigurationOwnerType.Platform, row.OwnerType);
            Assert.Equal("platform", row.OwnerId);
            Assert.NotEqual("client-supplied-owner", row.OwnerId);
        }

        var duplicate = await client.PostAsync("/api/v1/app-configurations", JsonContent(Body(key)));
        await AssertProblem(duplicate, StatusCodes.Status409Conflict, AppConfigurationErrorCodes.ConfigurationKeyConflict);

        var missingPrecondition = await client.PutAsync($"/api/v1/app-configurations/{id}", JsonContent(Body(key, "light")));
        await AssertProblem(missingPrecondition, StatusCodes.Status428PreconditionRequired, AppConfigurationErrorCodes.PreconditionRequired);

        var updated = await Send(client, HttpMethod.Put, $"/api/v1/app-configurations/{id}", Body(key, "light"), etag, "corr-api-update");
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("corr-api-update", updated.Headers.GetValues("X-Correlation-Id").Single());
        var updatedJson = JsonDocument.Parse(await updated.Content.ReadAsStringAsync()).RootElement;
        var newEtag = updated.Headers.ETag!.Tag;
        Assert.NotEqual(etag, newEtag);
        Assert.Equal("light", updatedJson.GetProperty("value").GetString());
        Assert.Equal(newEtag, updatedJson.GetProperty("eTag").GetString());

        var stale = await Send(client, HttpMethod.Put, $"/api/v1/app-configurations/{id}", Body(key, "stale"), etag, null);
        var staleProblem = await AssertProblem(stale, StatusCodes.Status412PreconditionFailed, AppConfigurationErrorCodes.StaleRowVersion);
        Assert.DoesNotContain("SqlException", staleProblem.ToString(), StringComparison.Ordinal);

        var missing = await client.GetAsync($"/api/v1/app-configurations/{Guid.NewGuid()}");
        await AssertProblem(missing, StatusCodes.Status404NotFound, AppConfigurationErrorCodes.ConfigurationNotFound);

        using var otherOwner = CreateClient(development: true, identityEnabled: true, ownerId: "other-platform");
        var hidden = await otherOwner.GetAsync($"/api/v1/app-configurations/{id}");
        await AssertProblem(hidden, StatusCodes.Status404NotFound, AppConfigurationErrorCodes.ConfigurationNotFound);

        var deprecated = await Send(client, HttpMethod.Post, $"/api/v1/app-configurations/{id}/deprecate", null, newEtag, null);
        Assert.Equal(HttpStatusCode.OK, deprecated.StatusCode);
        var deprecatedJson = JsonDocument.Parse(await deprecated.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("Deprecated", deprecatedJson.GetProperty("status").GetString());

        await using (var db = _fixture.CreateDb())
        {
            var history = await db.AppConfigurationHistory.AsNoTracking().Where(x => x.ConfigurationId == id).OrderBy(x => x.OccurredAtUtc).ToListAsync();
            Assert.Equal(
                [AppConfigurationHistoryOperation.Created, AppConfigurationHistoryOperation.Updated, AppConfigurationHistoryOperation.Deprecated],
                history.Select(x => x.Operation));
            var tracked = await db.AppConfigurationHistory.SingleAsync(x => x.Id == history[0].Id);
            tracked.ActorId = "changed-actor";
            var revision = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("append-only", revision.Message, StringComparison.OrdinalIgnoreCase);
            var sql = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
                "UPDATE [saas].[AppConfigurationHistory] SET [ActorId] = N'changed-actor' WHERE [Id] = {0}", history[0].Id));
            Assert.Contains("append-only", sql.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Concurrent_update_keeps_one_history_row_and_rejects_the_loser()
    {
        using var client = CreateClient(development: true, identityEnabled: true);
        var key = NewKey();
        var created = await client.PostAsync("/api/v1/app-configurations", JsonContent(Body(key)));
        var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        var id = createdJson.GetProperty("id").GetGuid();
        var etag = created.Headers.ETag!.Tag;

        var first = Send(client, HttpMethod.Put, $"/api/v1/app-configurations/{id}", Body(key, "one"), etag, null);
        var second = Send(client, HttpMethod.Put, $"/api/v1/app-configurations/{id}", Body(key, "two"), etag, null);
        var responses = await Task.WhenAll(first, second);
        var codes = responses.Select(response => (int)response.StatusCode).Order().ToArray();
        Assert.Equal([StatusCodes.Status200OK, StatusCodes.Status412PreconditionFailed], codes);

        await using var db = _fixture.CreateDb();
        var history = await db.AppConfigurationHistory.AsNoTracking().Where(x => x.ConfigurationId == id).ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Contains(history, row => row.Operation == AppConfigurationHistoryOperation.Created);
        Assert.Contains(history, row => row.Operation == AppConfigurationHistoryOperation.Updated);
        var current = await db.AppConfigurations.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.NotEqual(etag, RowVersionCodec.ToETag(current.RowVersion));
    }

    [Fact]
    public async Task Secret_reference_is_not_returned_and_validation_uses_problem_details()
    {
        using var client = CreateClient(development: true, identityEnabled: true);
        var invalid = await client.PostAsync("/api/v1/app-configurations", JsonContent("""
            {"scopeType":"Application","key":"Bad Key","valueType":"String","value":"dark","schemaVersion":1,"label":"Theme"}
            """));
        var invalidProblem = await AssertProblem(invalid, StatusCodes.Status400BadRequest, AppConfigurationErrorCodes.RequestValidationFailed);
        Assert.Contains("key", invalidProblem.GetProperty("errors")[0].GetProperty("field").GetString());

        var secretKey = NewKey();
        const string token = "secretref:exampletoken1";
        var created = await client.PostAsync("/api/v1/app-configurations", JsonContent($$"""
            {"scopeType":"Application","key":"{{secretKey}}","valueType":"SecretReference","secretReference":"{{token}}","schemaVersion":1,"label":"Secret","ownerId":"client-supplied-owner"}
            """));
        var body = await created.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.DoesNotContain(token, body, StringComparison.Ordinal);
        Assert.DoesNotContain("exampletoken1", body, StringComparison.Ordinal);
        var json = JsonDocument.Parse(body).RootElement;
        Assert.True(json.GetProperty("secretReferenceConfigured").GetBoolean());
        Assert.False(json.TryGetProperty("value", out _));

        await using var db = _fixture.CreateDb();
        var row = await db.AppConfigurations.AsNoTracking().SingleAsync(x => x.Id == json.GetProperty("id").GetGuid());
        Assert.Equal(token, row.SecretReference);
        Assert.Null(row.ConfigurationValue);
        var history = await db.AppConfigurationHistory.AsNoTracking().SingleAsync(x => x.ConfigurationId == row.Id);
        Assert.Null(history.NewValue);
        Assert.True(history.NewSecretReferenceConfigured);
        Assert.DoesNotContain(token, history.CorrelationId, StringComparison.Ordinal);
    }

    [Fact]
    public async Task List_is_bounded_and_tenant_routes_are_not_enabled()
    {
        using var client = CreateClient(development: true, identityEnabled: true);
        var prefix = NewKey();
        await client.PostAsync("/api/v1/app-configurations", JsonContent(Body(prefix + ".b", "beta")));
        await client.PostAsync("/api/v1/app-configurations", JsonContent(Body(prefix + ".a", "alpha")));
        var listed = await client.GetAsync($"/api/v1/app-configurations?search={prefix}&page=1&pageSize=1&scopeType=Application&status=Active");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var page = JsonDocument.Parse(await listed.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(1, page.GetProperty("items").GetArrayLength());
        Assert.EndsWith(".a", page.GetProperty("items")[0].GetProperty("key").GetString());
        Assert.Contains(page.GetProperty("ownerScopes").EnumerateArray(), item => item.GetProperty("ownerType").GetString() == "Tenant" && item.GetProperty("enabled").GetBoolean() == false);

        var tenantQuery = await client.GetAsync("/api/v1/app-configurations?ownerType=Tenant&tenantId=browser-tenant");
        await AssertProblem(tenantQuery, StatusCodes.Status501NotImplemented, AppConfigurationErrorCodes.FeatureNotEnabled);

        var removed = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/app-configurations/" + Guid.NewGuid());
        var method = await client.SendAsync(removed);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, method.StatusCode);

        using var tenant = CreateTenantClient();
        var tenantRoute = await tenant.PostAsync("/api/v1/app-configurations", JsonContent(Body(NewKey())));
        var tenantProblem = await AssertProblem(tenantRoute, StatusCodes.Status501NotImplemented, AppConfigurationErrorCodes.FeatureNotEnabled);
        Assert.Contains("tenant database routing", tenantProblem.GetProperty("detail").GetString(), StringComparison.OrdinalIgnoreCase);
        var nested = await tenant.GetAsync("/api/v1/app-configurations/" + Guid.NewGuid());
        await AssertProblem(nested, StatusCodes.Status501NotImplemented, AppConfigurationErrorCodes.FeatureNotEnabled);
        var info = await tenant.GetAsync("/api/v1/platform/info");
        Assert.Equal(HttpStatusCode.OK, info.StatusCode);
        Assert.Contains("tenant-scope-not-enabled", await info.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
            disposable.Dispose();
    }

    private HttpClient CreateClient(bool development, bool identityEnabled, string ownerId = "platform")
    {
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", identityEnabled ? "true" : "false");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__ActorId", "dev-platform-administrator");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__PlatformOwnerId", ownerId);
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, _fixture.ConnectionString);
        var factory = new WebApplicationFactory<SaaSHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(development ? Environments.Development : Environments.Production);
            builder.UseContentRoot(ContentRoot("EAOS.SaaSManagement.Host"));
        });
        _disposables.Add(factory);
        return factory.CreateClient();
    }

    private HttpClient CreateTenantClient()
    {
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", "false");
        var factory = new WebApplicationFactory<TenantHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseContentRoot(ContentRoot("EAOS.Host"));
            builder.UseSetting("TenantDatabases:SmpIdentityDatabase", ApiSqlFixture.DatabaseName);
        });
        _disposables.Add(factory);
        return factory.CreateClient();
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string? json, string? ifMatch, string? correlation)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null)
            request.Content = JsonContent(json);
        if (ifMatch is not null)
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        if (correlation is not null)
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlation);
        return await client.SendAsync(request);
    }

    private static StringContent JsonContent(string json) => new(json, Encoding.UTF8, "application/json");

    private static string Body(string key, string value = "dark") => $$"""
        {"scopeType":"Application","key":"{{key}}","valueType":"String","value":"{{value}}","schemaVersion":1,"label":"Theme mode","ownerId":"client-supplied-owner","ownerType":"Tenant"}
        """;

    private static string NewKey() => "studio.api" + Guid.NewGuid().ToString("N");

    private static async Task<JsonElement> AssertProblem(HttpResponseMessage response, int status, string code)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = JsonDocument.Parse(text).RootElement.Clone();
        Assert.Equal(code, json.GetProperty("code").GetString());
        Assert.Equal(status, json.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.GetProperty("traceId").GetString()));
        Assert.StartsWith("urn:eaos:problem:", json.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.False(text.Contains("Server=", StringComparison.OrdinalIgnoreCase));
        return json;
    }

    private static string ContentRoot(string project)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "server", project, project + ".csproj");
            if (File.Exists(candidate))
                return Path.GetDirectoryName(candidate)!;
            directory = directory.Parent;
        }
        throw new InvalidOperationException($"Could not locate {project}.");
    }

    private static string Flatten(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
            messages.Add(current.ToString());
        return string.Join(Environment.NewLine, messages);
    }
}
