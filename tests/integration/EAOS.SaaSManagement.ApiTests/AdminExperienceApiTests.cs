extern alias SaaSHost;

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace EAOS.SaaSManagement.ApiTests;

/// <summary>Runs the Admin Experience catalogue against the isolated SQL Server Express fixture database. It never touches SaaSManagementDB.</summary>
[Collection("SaaSApi")]
public sealed class AdminExperienceApiTests : IDisposable
{
    private const string Base = "/api/v1/admin-experience";
    private readonly ApiSqlFixture _fixture;
    private readonly List<IDisposable> _disposables = [];

    public AdminExperienceApiTests(ApiSqlFixture fixture) => _fixture = fixture;

    public void Dispose()
    {
        foreach (var disposable in _disposables) disposable.Dispose();
    }

    [Fact]
    public async Task Catalogue_requires_a_trusted_identity_and_a_role()
    {
        // With no trusted identity source at all the catalogue is closed. It does not fall back to any default actor.
        using var anonymous = CreateClient(identityEnabled: false);
        var closed = await anonymous.GetAsync($"{Base}/assets");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, closed.StatusCode);
        Assert.Contains("IDENTITY_NOT_CONFIGURED", await closed.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        using var noRole = CreateClient(actorId: "plain-user");
        var denied = await noRole.GetAsync($"{Base}/assets");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Contains("FORBIDDEN", await denied.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        var create = await noRole.PostAsync($"{Base}/assets", Json(TemplateBody(NewKey())));
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Registered_layout_templates_are_seeded_into_the_catalogue()
    {
        using var client = CreateClient();
        var listed = await client.GetAsync($"{Base}/assets?type=admin-templates");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var keys = JsonDocument.Parse(await listed.Content.ReadAsStringAsync()).RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("assetKey").GetString()).ToArray();
        Assert.Contains("classic-sidebar", keys);
        Assert.Contains("compact-sidebar", keys);
        Assert.Contains("horizontal-navigation", keys);
        Assert.Contains("workspace-layout", keys);
    }

    [Fact]
    public async Task Full_lifecycle_runs_over_http_with_etags_and_audit()
    {
        using var client = CreateClient();
        var key = NewKey();
        var created = await client.PostAsync($"{Base}/assets", Json(TemplateBody(key)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        var versionId = draft.GetProperty("versionId").GetGuid();
        var etag = created.Headers.ETag!.Tag;
        var path = $"{Base}/assets/admin-templates/{key}/versions/{versionId}";

        Assert.Equal((HttpStatusCode)428, (await client.PostAsync($"{path}/submit", null)).StatusCode);
        var submitted = await Send(client, HttpMethod.Post, $"{path}/submit", null, etag);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        Assert.Equal((HttpStatusCode)412, (await Send(client, HttpMethod.Post, $"{path}/validate", null, etag)).StatusCode);

        var validated = await Send(client, HttpMethod.Post, $"{path}/validate", null, submitted.Headers.ETag!.Tag);
        var validation = JsonDocument.Parse(await validated.Content.ReadAsStringAsync()).RootElement;
        Assert.True(validation.GetProperty("ok").GetBoolean());

        var noScope = await Send(client, HttpMethod.Post, $"{path}/publish", "{}", validated.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.BadRequest, noScope.StatusCode);
        var published = await Send(client, HttpMethod.Post, $"{path}/publish", "{\"scopeKind\":\"Applications\",\"scopeValues\":[\"commerce\"]}", validated.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);

        var edit = await Send(client, HttpMethod.Put, path, "{\"name\":\"Changed\"}", published.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);

        var audit = await client.GetAsync($"{Base}/audit?type=admin-templates&key={key}");
        var actions = JsonDocument.Parse(await audit.Content.ReadAsStringAsync()).RootElement.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString()).ToArray();
        Assert.Contains("version.published", actions);
        Assert.Contains("draft.created", actions);
    }

    [Fact]
    public async Task Published_document_is_served_as_immutable_and_unchanged_documents_revalidate()
    {
        using var client = CreateClient();
        var (key, versionId) = await PublishTemplateAsync(client, "Platform");
        var document = await client.GetAsync($"{Base}/documents/{versionId}");
        Assert.Equal(HttpStatusCode.OK, document.StatusCode);
        Assert.Contains("immutable", document.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
        Assert.Contains("max-age=31536000", document.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
        var etag = document.Headers.ETag!.Tag;

        var request = new HttpRequestMessage(HttpMethod.Get, $"{Base}/documents/{versionId}");
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(etag));
        Assert.Equal(HttpStatusCode.NotModified, (await client.SendAsync(request)).StatusCode);
        Assert.NotNull(key);
    }

    [Fact]
    public async Task Application_policy_drives_the_catalogue_and_supports_etag_revalidation()
    {
        using var client = CreateClient();
        var (key, versionId) = await PublishTemplateAsync(client, "Platform");
        var application = "app" + Guid.NewGuid().ToString("N")[..8];

        var policy = await client.PutAsync($"{Base}/applications/{application}/policy", Json($$"""
            {"defaultTemplate":{"assetKey":"{{key}}","versionId":"{{versionId}}"},"allowedTemplates":[],"allowedThemes":[],"allowedTreatments":[],"allowTenantTemplateSelection":false,"allowTenantThemeCustomization":false,"allowTenantTreatmentCustomization":false,"allowUserOverride":false}
            """));
        Assert.Equal(HttpStatusCode.Created, policy.StatusCode);
        var policyEtag = policy.Headers.ETag!.Tag;

        var stale = await Send(client, HttpMethod.Put, $"{Base}/applications/{application}/policy", "{\"allowTenantTemplateSelection\":true,\"allowedTemplates\":[{\"assetKey\":\"" + key + "\"}]}", "\"AAAAAAAAAAA=\"");
        Assert.Equal((HttpStatusCode)412, stale.StatusCode);
        Assert.Equal((HttpStatusCode)428, (await client.PutAsync($"{Base}/applications/{application}/policy", Json("{}"))).StatusCode);

        var catalogue = await client.GetAsync($"{Base}/applications/{application}/catalogue");
        Assert.Equal(HttpStatusCode.OK, catalogue.StatusCode);
        var body = JsonDocument.Parse(await catalogue.Content.ReadAsStringAsync()).RootElement;
        Assert.Contains(body.GetProperty("items").EnumerateArray(), item => item.GetProperty("versionId").GetGuid() == versionId);
        var etag = catalogue.Headers.ETag!.Tag;

        var revalidate = new HttpRequestMessage(HttpMethod.Get, $"{Base}/applications/{application}/catalogue");
        revalidate.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(etag));
        Assert.Equal(HttpStatusCode.NotModified, (await client.SendAsync(revalidate)).StatusCode);
        Assert.NotNull(policyEtag);
    }

    [Fact]
    public async Task Concurrent_publication_of_one_version_has_a_single_winner()
    {
        using var client = CreateClient();
        var key = NewKey();
        var created = await client.PostAsync($"{Base}/assets", Json(TemplateBody(key)));
        var versionId = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("versionId").GetGuid();
        var path = $"{Base}/assets/admin-templates/{key}/versions/{versionId}";
        var submitted = await Send(client, HttpMethod.Post, $"{path}/submit", null, created.Headers.ETag!.Tag);
        var validated = await Send(client, HttpMethod.Post, $"{path}/validate", null, submitted.Headers.ETag!.Tag);
        var etag = validated.Headers.ETag!.Tag;

        var first = Send(client, HttpMethod.Post, $"{path}/publish", "{\"scopeKind\":\"Platform\"}", etag);
        var second = Send(client, HttpMethod.Post, $"{path}/publish", "{\"scopeKind\":\"Platform\"}", etag);
        var responses = await Task.WhenAll(first, second);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, response => (int)response.StatusCode is 409 or 412);
    }

    [Fact]
    public async Task Database_blocks_changes_to_a_published_version_and_to_audit_rows()
    {
        using var client = CreateClient();
        var (key, versionId) = await PublishTemplateAsync(client, "Platform");

        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();

        var tamper = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE [saas].[AdminExperienceVersion] SET [Document] = N'{\"tampered\":true}' WHERE [Id] = @id";
            command.Parameters.AddWithValue("@id", versionId);
            await command.ExecuteNonQueryAsync();
        });
        Assert.Equal(50003, tamper.Number);

        var delete = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM [saas].[AdminExperienceVersion] WHERE [Id] = @id";
            command.Parameters.AddWithValue("@id", versionId);
            await command.ExecuteNonQueryAsync();
        });
        Assert.Equal(50003, delete.Number);

        var audit = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE [saas].[AdminExperienceAudit] SET [Detail] = N'x' WHERE [AssetKey] = @key";
            command.Parameters.AddWithValue("@key", key);
            await command.ExecuteNonQueryAsync();
        });
        Assert.Equal(50002, audit.Number);

        // Lifecycle changes that keep the content intact are allowed.
        await using var allowed = connection.CreateCommand();
        allowed.CommandText = "UPDATE [saas].[AdminExperienceVersion] SET [Status] = N'Deprecated' WHERE [Id] = @id";
        allowed.Parameters.AddWithValue("@id", versionId);
        Assert.Equal(1, await allowed.ExecuteNonQueryAsync());
        await using var reopen = connection.CreateCommand();
        reopen.CommandText = "UPDATE [saas].[AdminExperienceVersion] SET [Status] = N'Published' WHERE [Id] = @id";
        reopen.Parameters.AddWithValue("@id", versionId);
        var reopened = await Assert.ThrowsAsync<SqlException>(() => reopen.ExecuteNonQueryAsync());
        Assert.Equal(50003, reopened.Number);
    }

    [Fact]
    public async Task Entity_framework_guard_rejects_changes_to_a_published_version()
    {
        using var client = CreateClient();
        var (_, versionId) = await PublishTemplateAsync(client, "Platform");
        await using var db = _fixture.CreateDb();
        var row = await db.AdminExperienceVersions.SingleAsync(item => item.Id == versionId);
        row.Document = "{\"tampered\":true}";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Database_rejects_invalid_status_scope_and_json()
    {
        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        var assetId = Guid.NewGuid();
        await Execute(connection, "INSERT INTO [saas].[AdminExperienceAsset] ([Id],[OwnerId],[AssetType],[AssetKey],[Name],[Description],[CreatedBy],[CreatedAtUtc],[UpdatedBy],[UpdatedAtUtc]) VALUES (@id,N'platform',N'AdminTemplate',@key,N'n',N'd',N'a',SYSDATETIMEOFFSET(),N'a',SYSDATETIMEOFFSET())",
            ("@id", assetId), ("@key", NewKey()));
        const string Columns = "([Id],[AssetId],[Major],[Minor],[Patch],[SchemaVersion],[RuntimeMin],[RuntimeMaxMajor],[Name],[Description],[Document],[ReferencesJson],[Checksum],[Status],[CreatedBy],[CreatedAtUtc],[UpdatedAtUtc],[ScopeKind])";
        await Assert.ThrowsAsync<SqlException>(() => Execute(connection, $"INSERT INTO [saas].[AdminExperienceVersion] {Columns} VALUES (@id,@asset,1,0,0,1,N'1.0.1',1,N'n',N'd',N'{{}}',N'[]',N'x',N'Live',N'a',SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),NULL)", ("@id", Guid.NewGuid()), ("@asset", assetId)));
        await Assert.ThrowsAsync<SqlException>(() => Execute(connection, $"INSERT INTO [saas].[AdminExperienceVersion] {Columns} VALUES (@id,@asset,1,0,0,1,N'1.0.1',1,N'n',N'd',N'{{}}',N'[]',N'x',N'Published',N'a',SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),NULL)", ("@id", Guid.NewGuid()), ("@asset", assetId)));
        await Assert.ThrowsAsync<SqlException>(() => Execute(connection, $"INSERT INTO [saas].[AdminExperienceVersion] {Columns} VALUES (@id,@asset,1,0,0,1,N'1.0.1',1,N'n',N'd',N'not json',N'[]',N'x',N'Draft',N'a',SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),NULL)", ("@id", Guid.NewGuid()), ("@asset", assetId)));
        await Assert.ThrowsAsync<SqlException>(() => Execute(connection, $"INSERT INTO [saas].[AdminExperienceVersion] {Columns} VALUES (@id,@asset,1,0,0,1,N'1.0.1',1,N'n',N'd',N'{{}}',N'[]',N'x',N'Draft',N'a',SYSDATETIMEOFFSET(),SYSDATETIMEOFFSET(),N'Galaxy')", ("@id", Guid.NewGuid()), ("@asset", assetId)));
    }

    [Fact]
    public async Task Typography_and_executable_content_are_rejected_by_the_api()
    {
        using var client = CreateClient();
        var key = NewKey();
        var created = await client.PostAsync($"{Base}/assets", Json($$$$"""
            {"assetType":"AdminTemplate","assetKey":"{{{{key}}}}","name":"Typo","description":"Bad template","document":{"schemaVersion":1,"layoutTemplateId":"classic-sidebar","fontSize":20,"preview":{"summary":"@font-face{src:url(x)}"}}}
            """));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var versionId = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("versionId").GetGuid();
        var path = $"{Base}/assets/admin-templates/{key}/versions/{versionId}";
        var check = await Send(client, HttpMethod.Post, $"{path}/validate", null, created.Headers.ETag!.Tag);
        var issues = JsonDocument.Parse(await check.Content.ReadAsStringAsync()).RootElement;
        Assert.False(issues.GetProperty("ok").GetBoolean());
        var codes = issues.GetProperty("issues").EnumerateArray().Select(item => item.GetProperty("code").GetString()).ToArray();
        Assert.Contains("TYPOGRAPHY_PROPERTY_FORBIDDEN", codes);
        Assert.Contains("EXECUTABLE_CONTENT", codes);
    }

    [Fact]
    public async Task Permissions_endpoint_reports_the_server_side_permissions()
    {
        using var client = CreateClient();
        var response = await client.GetAsync($"{Base}/permissions");
        var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        Assert.Contains(body.GetProperty("permissions").EnumerateArray(), item => item.GetString() == "admin-experience.publish");
    }

    // -- Helpers ------------------------------------------------------------------------------------------------------

    private static async Task<(string Key, Guid VersionId)> PublishTemplateAsync(HttpClient client, string scopeKind)
    {
        var key = NewKey();
        var created = await client.PostAsync($"{Base}/assets", Json(TemplateBody(key)));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var versionId = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("versionId").GetGuid();
        var path = $"{Base}/assets/admin-templates/{key}/versions/{versionId}";
        var submitted = await Send(client, HttpMethod.Post, $"{path}/submit", null, created.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        var validated = await Send(client, HttpMethod.Post, $"{path}/validate", null, submitted.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.OK, validated.StatusCode);
        var published = await Send(client, HttpMethod.Post, $"{path}/publish", $"{{\"scopeKind\":\"{scopeKind}\"}}", validated.Headers.ETag!.Tag);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);
        return (key, versionId);
    }

    private static string TemplateBody(string key)
        => $$$"""{"assetType":"AdminTemplate","assetKey":"{{{key}}}","name":"Test template","description":"Integration test template","document":{"schemaVersion":1,"layoutTemplateId":"classic-sidebar"}}""";

    private static string NewKey() => "ax-" + Guid.NewGuid().ToString("N")[..16];

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string? json, string? ifMatch)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null) request.Content = Json(json);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return await client.SendAsync(request);
    }

    private static async Task Execute(SqlConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private HttpClient CreateClient(bool identityEnabled = true, string actorId = "dev-platform-administrator")
    {
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", identityEnabled ? "true" : "false");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__ActorId", actorId);
        Environment.SetEnvironmentVariable("DevelopmentIdentity__PlatformOwnerId", "platform");
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, _fixture.ConnectionString);
        var factory = new WebApplicationFactory<SaaSHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseContentRoot(ContentRoot("EAOS.SaaSManagement.Host"));
        });
        _disposables.Add(factory);
        return factory.CreateClient();
    }

    private static string ContentRoot(string project)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "server", project, project + ".csproj");
            if (File.Exists(candidate)) return Path.GetDirectoryName(candidate)!;
            directory = directory.Parent;
        }
        throw new InvalidOperationException($"Could not locate {project}.");
    }
}
