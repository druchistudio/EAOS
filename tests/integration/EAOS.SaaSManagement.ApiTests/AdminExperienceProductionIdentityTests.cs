extern alias SaaSHost;

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SaaSAdmin = SaaSHost::EAOS.SaaSManagement.Host.AdminExperience;

namespace EAOS.SaaSManagement.ApiTests;

/// <summary>
/// Owner decisions D-01 and D-04. The host runs in the Production environment. Operators are verified by a fake of the existing
/// EAOS Host SMP session endpoint. Nothing here talks to a real identity service, and the database is the isolated fixture database.
/// </summary>
[Collection("SaaSApi")]
public sealed class AdminExperienceProductionIdentityTests : IDisposable
{
    private const string Base = "/api/v1/admin-experience";
    private static readonly string[] Variables =
    [
        "AdminExperience__OwnerId", "AdminExperience__SmpIdentity__HostUrl", "AdminExperience__SmpIdentity__CacheSeconds",
        "AdminExperience__RequireSeparationOfDuties", "AdminExperience__SeedSystemTemplates", "AdminExperience__Actors__dev-platform-administrator__0",
        "AdminExperience__OperatorRoleMap__ADMIN__0"
    ];

    private readonly ApiSqlFixture _fixture;
    private readonly List<IDisposable> _disposables = [];

    public AdminExperienceProductionIdentityTests(ApiSqlFixture fixture)
    {
        _fixture = fixture;
        foreach (var name in Variables) Environment.SetEnvironmentVariable(name, null);
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables) disposable.Dispose();
        foreach (var name in Variables) Environment.SetEnvironmentVariable(name, null);
    }

    [Fact]
    public async Task Production_without_identity_configuration_denies_everything_even_with_the_development_actor_map()
    {
        Environment.SetEnvironmentVariable("AdminExperience__Actors__dev-platform-administrator__0", "AdminExperienceAdministrator");
        using var client = CreateClient(new FakeSmp(), "dev-platform-administrator");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "anything");
        var response = await client.GetAsync($"{Base}/assets");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("IDENTITY_NOT_CONFIGURED", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.PostAsync($"{Base}/assets", Json("{}"))).StatusCode);
    }

    [Fact]
    public async Task Production_rejects_an_insecure_identity_address_and_an_unknown_mapped_role()
    {
        ConfigureProduction();
        Environment.SetEnvironmentVariable("AdminExperience__SmpIdentity__HostUrl", "http://identity.example.com");
        using (var insecure = CreateClient(new FakeSmp().Allow("t", "op", "ADMIN")))
        {
            insecure.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "t");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await insecure.GetAsync($"{Base}/assets")).StatusCode);
        }

        Environment.SetEnvironmentVariable("AdminExperience__SmpIdentity__HostUrl", "https://identity.example.com");
        Environment.SetEnvironmentVariable("AdminExperience__OperatorRoleMap__ADMIN__0", "NoSuchRole");
        using var unknownRole = CreateClient(new FakeSmp().Allow("t", "op", "ADMIN"));
        unknownRole.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "t");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await unknownRole.GetAsync($"{Base}/assets")).StatusCode);
    }

    [Fact]
    public async Task Missing_unknown_and_revoked_operator_sessions_are_unauthenticated()
    {
        ConfigureProduction(cacheSeconds: 0);
        var smp = new FakeSmp().Allow("good", "op-1", "ADMIN");
        using var client = CreateClient(smp);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Base}/assets")).StatusCode);
        Assert.Equal(0, smp.Calls);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "unknown");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Base}/assets")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "good");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{Base}/assets")).StatusCode);
        smp.Revoke("good");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Base}/assets")).StatusCode);
    }

    [Fact]
    public async Task Verified_sessions_are_reused_for_the_configured_time_only()
    {
        ConfigureProduction(cacheSeconds: 60);
        var smp = new FakeSmp().Allow("good", "op-1", "ADMIN");
        using var client = CreateClient(smp);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "good");
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{Base}/assets")).StatusCode);
        Assert.Equal(1, smp.Calls);
    }

    [Fact]
    public async Task An_unreachable_identity_service_denies_access_with_a_retryable_status()
    {
        ConfigureProduction(cacheSeconds: 0);
        using var client = CreateClient(new FakeSmp { Fail = true });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "good");
        var response = await client.GetAsync($"{Base}/assets");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("IDENTITY_UNAVAILABLE", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Operator_claims_map_to_admin_experience_roles_and_the_request_cannot_choose_them()
    {
        ConfigureProduction(cacheSeconds: 0);
        var smp = new FakeSmp().Allow("admin", "op-admin", "ADMIN").Allow("user", "op-user", "USER").Allow("norole", "op-none");
        using var client = CreateClient(smp);

        var admin = await As(client, "admin").GetAsync($"{Base}/permissions");
        var body = JsonDocument.Parse(await admin.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("op-admin", body.GetProperty("actorId").GetString());
        Assert.Contains(body.GetProperty("permissions").EnumerateArray(), item => item.GetString() == "admin-experience.publish");

        var user = JsonDocument.Parse(await (await As(client, "user").GetAsync($"{Base}/permissions")).Content.ReadAsStringAsync()).RootElement;
        var userPermissions = user.GetProperty("permissions").EnumerateArray().Select(item => item.GetString()).ToArray();
        Assert.Equal(["admin-experience.catalogue.read"], userPermissions);

        // A caller cannot name an actor or a role in the body, a query, or a header.
        var spoof = new HttpRequestMessage(HttpMethod.Post, $"{Base}/assets?actorId=op-admin&roles=AdminExperienceAdministrator")
        {
            Content = Json("""{"assetType":"AdminTemplate","assetKey":"spoof-key","name":"x","actorId":"op-admin","roles":["AdminExperienceAdministrator"],"document":{"schemaVersion":1,"layoutTemplateId":"classic-sidebar"}}""")
        };
        spoof.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "user");
        spoof.Headers.Add("X-Actor-Id", "op-admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(spoof)).StatusCode);

        // A valid operator with no mapped SMP role gets no permission at all.
        Assert.Equal(HttpStatusCode.Forbidden, (await As(client, "norole").GetAsync($"{Base}/assets")).StatusCode);
    }

    [Fact]
    public async Task Production_enforces_separation_of_duties_even_when_configuration_turns_it_off()
    {
        ConfigureProduction(cacheSeconds: 0);
        Environment.SetEnvironmentVariable("AdminExperience__RequireSeparationOfDuties", "false");
        var smp = new FakeSmp().Allow("a", "op-a", "ADMIN").Allow("b", "op-b", "ADMIN");
        using var client = CreateClient(smp);
        var (path, validatedEtag) = await ValidatedDraftAsync(client, "a");

        var same = await Publish(client, "a", path, validatedEtag);
        Assert.Equal(HttpStatusCode.Forbidden, same.StatusCode);
        Assert.Contains("SEPARATION_OF_DUTIES", await same.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var other = await Publish(client, "b", path, validatedEtag);
        Assert.Equal(HttpStatusCode.OK, other.StatusCode);
    }

    [Fact]
    public async Task Production_never_seeds_system_templates()
    {
        ConfigureProduction(cacheSeconds: 0);
        Environment.SetEnvironmentVariable("AdminExperience__SeedSystemTemplates", "true");
        using var client = CreateClient(new FakeSmp().Allow("a", "op-a", "ADMIN"));
        // The setting is ignored outside development, so seeding is decided by the pure rule.
        Assert.False(SaaSAdmin.AdminExperienceHostOptions.ResolveSeeding(false, true));
        Assert.True(SaaSAdmin.AdminExperienceHostOptions.ResolveSeeding(true, true));
        Assert.Equal(HttpStatusCode.OK, (await As(client, "a").GetAsync($"{Base}/assets")).StatusCode);
    }

    [Fact]
    public void Separation_of_duties_defaults_on_outside_development_and_follows_configuration_in_development()
    {
        Assert.True(SaaSAdmin.AdminExperienceHostOptions.ResolveSeparationOfDuties(false, null));
        Assert.True(SaaSAdmin.AdminExperienceHostOptions.ResolveSeparationOfDuties(false, false));
        Assert.True(SaaSAdmin.AdminExperienceHostOptions.ResolveSeparationOfDuties(false, true));
        Assert.False(SaaSAdmin.AdminExperienceHostOptions.ResolveSeparationOfDuties(true, null));
        Assert.False(SaaSAdmin.AdminExperienceHostOptions.ResolveSeparationOfDuties(true, false));
        Assert.True(SaaSAdmin.AdminExperienceHostOptions.ResolveSeparationOfDuties(true, true));
    }

    [Fact]
    public async Task Development_can_turn_separation_of_duties_on_and_the_same_operator_cannot_bypass_it()
    {
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", "true");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__ActorId", "dev-platform-administrator");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__PlatformOwnerId", "platform");
        Environment.SetEnvironmentVariable("AdminExperience__RequireSeparationOfDuties", "true");
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, _fixture.ConnectionString);
        var factory = new WebApplicationFactory<SaaSHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseContentRoot(ContentRoot());
        });
        _disposables.Add(factory);
        using var client = factory.CreateClient();
        var (path, etag) = await ValidatedDraftAsync(client, null);
        var response = await Publish(client, null, path, etag);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("SEPARATION_OF_DUTIES", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public void Operator_role_map_defaults_are_the_approved_smp_roles_only()
    {
        var map = new SaaSAdmin.AdminExperienceOperatorRoleMap(null);
        Assert.Null(map.FirstUnknownRole());
        Assert.Contains("admin-experience.publish", map.Permissions(["admin"]));
        Assert.Equal(["admin-experience.catalogue.read"], map.Permissions(["user"]).ToArray());
        Assert.Empty(map.Permissions(["SUPERUSER", ""]));
        Assert.Equal("Nope", new SaaSAdmin.AdminExperienceOperatorRoleMap(new Dictionary<string, string[]> { ["ADMIN"] = ["Nope"] }).FirstUnknownRole());
    }

    // -- Helpers ------------------------------------------------------------------------------------------------------

    private static HttpClient As(HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static void ConfigureProduction(int cacheSeconds = 0)
    {
        Environment.SetEnvironmentVariable("AdminExperience__OwnerId", "platform");
        Environment.SetEnvironmentVariable("AdminExperience__SmpIdentity__HostUrl", "https://identity.example.com");
        Environment.SetEnvironmentVariable("AdminExperience__SmpIdentity__CacheSeconds", cacheSeconds.ToString());
    }

    private static async Task<(string Path, string ValidatedEtag)> ValidatedDraftAsync(HttpClient client, string? token)
    {
        if (token is not null) As(client, token);
        var key = "sod-" + Guid.NewGuid().ToString("N")[..12];
        var created = await client.PostAsync($"{Base}/assets", Json($$$"""{"assetType":"AdminTemplate","assetKey":"{{{key}}}","name":"SoD","description":"d","document":{"schemaVersion":1,"layoutTemplateId":"classic-sidebar"}}"""));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var versionId = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("versionId").GetGuid();
        var path = $"{Base}/assets/admin-templates/{key}/versions/{versionId}";
        var submitted = await Send(client, HttpMethod.Post, $"{path}/submit", null, created.Headers.ETag!.Tag, null);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        var validated = await Send(client, HttpMethod.Post, $"{path}/validate", null, submitted.Headers.ETag!.Tag, null);
        Assert.Equal(HttpStatusCode.OK, validated.StatusCode);
        return (path, validated.Headers.ETag!.Tag);
    }

    private static Task<HttpResponseMessage> Publish(HttpClient client, string? token, string path, string etag)
        => Send(client, HttpMethod.Post, $"{path}/publish", "{\"scopeKind\":\"Platform\"}", etag, token);

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string path, string? json, string ifMatch, string? token)
    {
        var request = new HttpRequestMessage(method, path);
        if (json is not null) request.Content = Json(json);
        request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private HttpClient CreateClient(FakeSmp smp, string developmentActor = "")
    {
        Environment.SetEnvironmentVariable("DevelopmentIdentity__Enabled", "false");
        Environment.SetEnvironmentVariable("DevelopmentIdentity__ActorId", developmentActor);
        Environment.SetEnvironmentVariable("DevelopmentIdentity__PlatformOwnerId", "");
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, _fixture.ConnectionString);
        var factory = new WebApplicationFactory<SaaSHost::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            builder.UseContentRoot(ContentRoot());
            builder.ConfigureTestServices(services =>
                services.AddHttpClient(SaaSAdmin.SmpSessionAdminExperienceIdentity.ClientName).ConfigurePrimaryHttpMessageHandler(() => smp));
        });
        _disposables.Add(factory);
        return factory.CreateClient();
    }

    private static string ContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "server", "EAOS.SaaSManagement.Host", "EAOS.SaaSManagement.Host.csproj");
            if (File.Exists(candidate)) return Path.GetDirectoryName(candidate)!;
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Could not locate EAOS.SaaSManagement.Host.");
    }

    /// <summary>Stands in for GET /api/v1/platform/identity/smp/session of the EAOS Host.</summary>
    private sealed class FakeSmp : HttpMessageHandler
    {
        private readonly Dictionary<string, (string UserId, string[] Roles)> _sessions = new(StringComparer.Ordinal);
        public int Calls { get; private set; }
        public bool Fail { get; set; }

        public FakeSmp Allow(string token, string userId, params string[] roles)
        {
            _sessions[token] = (userId, roles);
            return this;
        }

        public void Revoke(string token) => _sessions.Remove(token);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            if (Fail) throw new HttpRequestException("identity unreachable");
            Assert.Equal("/api/v1/platform/identity/smp/session", request.RequestUri!.AbsolutePath);
            var token = request.Headers.Authorization?.Parameter ?? "";
            if (!_sessions.TryGetValue(token, out var session))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
            var json = JsonSerializer.Serialize(new { status = "authenticated", userId = session.UserId, applicationCode = "SMP", roles = session.Roles });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
