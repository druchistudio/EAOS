using System.Net;
using EAOS.AppConfiguration.UnitTests;
using EAOS.Host.PlatformFoundation;
using EAOS.SaaSManagement.AdminExperience;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.Host.Tests;

/// <summary>
/// N-06: RequestIdentity accepts existing EAOS tenant opaque access tokens from IdentityAuthenticationService.
/// Integration tests against real SQL identity sessions (not mocked token validation).
/// </summary>
public sealed class AdminExperienceOpaqueIdentityTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-ae-opaque-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;
    private readonly IdentityAuthenticationService _auth;
    private readonly OnboardingService _service;

    public AdminExperienceOpaqueIdentityTests()
    {
        _options = new TenantDatabaseOptions { NamePrefix = _prefix };
        _sql = new TenantSqlDatabase(_options);
        _auth = new IdentityAuthenticationService(_options, _sql, TestTokens(), new UnconfiguredPasswordRecovery());
        _service = new OnboardingService(_directory, _options, authorization: new AuthorizationOptions { DevelopmentIdentity = true, AllowDevelopmentSigningKey = true });
    }

    [Fact]
    public async Task Valid_opaque_token_with_customize_can_read_write_upgrade_and_restore()
    {
        var fixture = ProvisionCommerce();
        var customizer = CreateUser(fixture.Scope, "opaque.writer", "user-opaquewriter01");
        _service.AssignAccess(customizer.UserId, fixture.InstanceId, ["admin-experience.customize", "product.read"]);
        var token = _auth.SignIn(fixture.Scope, "opaque.writer", "Opaque1!").AccessToken!;

        var actor = ResolveBearer(fixture.HostName, token);
        Assert.True(actor.Authenticated);
        Assert.True(actor.TokenValidated);
        Assert.Equal(customizer.UserId, actor.UserId);
        Assert.Equal("eaos-identity", actor.Issuer);

        var catalogue = new AdminExperienceHarness();
        var classic = await catalogue.PublishNewAsync(AdminExperienceAssetTypes.Template, "opaque-classic", AdminExperienceFixtures.Template());
        var compact = await catalogue.PublishNewAsync(AdminExperienceAssetTypes.Template, "opaque-compact", AdminExperienceFixtures.Template("compact-sidebar"));
        var harbor = await catalogue.PublishNewAsync(AdminExperienceAssetTypes.Theme, "opaque-harbor", AdminExperienceFixtures.Theme());
        Assert.True((await catalogue.SetPolicyAsync("commerce", new PolicyRequest(
            new AdminAssetRef("opaque-classic", classic), new AdminAssetRef("opaque-harbor", harbor),
            [new AdminAssetRef("opaque-compact", null)], [], [], true, true, false, false))).Ok);
        _service.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));

        Assert.True((await _service.AdminExperienceState(fixture.InstanceId, "commerce", actor, CancellationToken.None)).Ok);

        var saved = await _service.SaveAdminExperience(fixture.InstanceId, "commerce", null,
            new TenantSelectionRequest(new AdminAssetRef("opaque-classic", classic), new AdminAssetRef("opaque-harbor", harbor), null, null, null),
            actor, CancellationToken.None);
        Assert.True(saved.Ok, saved.Detail);

        var next = await catalogue.AdvanceAsync(AdminExperienceAssetTypes.Template, "opaque-classic", await catalogue.NewVersionAsync(AdminExperienceAssetTypes.Template, "opaque-classic", "minor"));
        var preview = await _service.PreviewAdminExperienceUpgrade(fixture.InstanceId, "commerce", new TenantUpgradeRequest(AdminExperienceAssetTypes.Template, next, false), actor, CancellationToken.None);
        Assert.True(preview.Ok, preview.Detail);
        var applied = await _service.ApplyAdminExperienceUpgrade(fixture.InstanceId, "commerce", saved.ETag, new TenantUpgradeRequest(AdminExperienceAssetTypes.Template, next, false), actor, CancellationToken.None);
        Assert.True(applied.Ok, applied.Detail);

        var restored = await _service.RestoreAdminExperience(fixture.InstanceId, "commerce", applied.ETag, actor, CancellationToken.None);
        Assert.True(restored.Ok, restored.Detail);
    }

    [Fact]
    public async Task Opaque_token_enforces_membership_customize_and_role_manage_separation()
    {
        var fixture = ProvisionCommerce();
        var customizer = CreateUser(fixture.Scope, "opaque.customizer", "user-opaquecustom1");
        var viewer = CreateUser(fixture.Scope, "opaque.viewer", "user-opaqueviewer1");
        var roleManager = CreateUser(fixture.Scope, "opaque.rolemgr", "user-opaquerolemgr");
        var stranger = CreateUser(fixture.Scope, "opaque.stranger", "user-opaquestranger");

        _service.AssignAccess(customizer.UserId, fixture.InstanceId, ["admin-experience.customize", "product.read"]);
        _service.AssignAccess(viewer.UserId, fixture.InstanceId, ["product.read"]);
        _service.AssignAccess(roleManager.UserId, fixture.InstanceId, ["access.role.manage", "access.role.read", "product.read"]);

        var customizerTok = _auth.SignIn(fixture.Scope, "opaque.customizer", "Opaque1!").AccessToken!;
        var viewerTok = _auth.SignIn(fixture.Scope, "opaque.viewer", "Opaque1!").AccessToken!;
        var roleTok = _auth.SignIn(fixture.Scope, "opaque.rolemgr", "Opaque1!").AccessToken!;
        var strangerTok = _auth.SignIn(fixture.Scope, "opaque.stranger", "Opaque1!").AccessToken!;

        var catalogue = new AdminExperienceHarness();
        var classic = await catalogue.PublishNewAsync(AdminExperienceAssetTypes.Template, "matrix-classic", AdminExperienceFixtures.Template());
        var harbor = await catalogue.PublishNewAsync(AdminExperienceAssetTypes.Theme, "matrix-harbor", AdminExperienceFixtures.Theme());
        Assert.True((await catalogue.SetPolicyAsync("commerce", new PolicyRequest(
            new AdminAssetRef("matrix-classic", classic), new AdminAssetRef("matrix-harbor", harbor),
            [new AdminAssetRef("matrix-classic", null)], [], [], true, true, false, false))).Ok);
        _service.UseAdminExperienceCatalogue(new InProcessAdminExperienceCatalogueSource(catalogue.Service, catalogue.Consumer));

        Assert.True((await _service.AdminExperienceState(fixture.InstanceId, "commerce", ResolveBearer(fixture.HostName, viewerTok), CancellationToken.None)).Ok);

        var request = new TenantSelectionRequest(new AdminAssetRef("matrix-classic", classic), null, null, null, null);
        foreach (var token in new[] { viewerTok, roleTok })
        {
            var denied = Assert.Throws<OnboardingException>(() =>
                _service.SaveAdminExperience(fixture.InstanceId, "commerce", null, request, ResolveBearer(fixture.HostName, token), CancellationToken.None).GetAwaiter().GetResult());
            Assert.Equal(403, denied.Status);
        }

        var strangerDenied = Assert.Throws<OnboardingException>(() =>
            _service.AdminExperienceState(fixture.InstanceId, "commerce", ResolveBearer(fixture.HostName, strangerTok), CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(404, strangerDenied.Status);
        Assert.Equal("MembershipDenied", strangerDenied.Code);

        Assert.True((await _service.SaveAdminExperience(fixture.InstanceId, "commerce", null, request, ResolveBearer(fixture.HostName, customizerTok), CancellationToken.None)).Ok);
    }

    [Fact]
    public void Opaque_token_is_isolated_to_its_tenant_instance_host()
    {
        var first = ProvisionCommerce();
        var secondTenant = _service.RegisterTenant("OpaqueB " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000111");
        var secondInstance = Provision(_service, secondTenant.Id, "commerce", "commerce-silver");
        var secondHost = secondInstance + ".commerce.localhost";

        var user = CreateUser(first.Scope, "opaque.isolated", "user-opaqueisolat1");
        _service.AssignAccess(user.UserId, first.InstanceId, ["product.read"]);
        var token = _auth.SignIn(first.Scope, "opaque.isolated", "Opaque1!").AccessToken!;

        Assert.Equal(user.UserId, ResolveBearer(first.HostName, token).UserId);
        var cross = Assert.Throws<OnboardingException>(() => ResolveBearer(secondHost, token));
        Assert.Equal(401, cross.Status);
        Assert.Equal("Unauthenticated", cross.Code);
    }

    [Fact]
    public void Invalid_expired_revoked_and_unknown_opaque_tokens_are_rejected()
    {
        var fixture = ProvisionCommerce();
        var account = CreateUser(fixture.Scope, "opaque.reject", "user-opaquereject1");
        _service.AssignAccess(account.UserId, fixture.InstanceId, ["product.read"]);
        var issued = _auth.SignIn(fixture.Scope, "opaque.reject", "Opaque1!");

        Assert.Equal("Unauthenticated", Assert.Throws<OnboardingException>(() => ResolveBearer(fixture.HostName, "not-a-real-token")).Code);

        var expired = IdentityTokenProtector.NewSecret();
        Assert.True(_sql.InsertIdentitySession(fixture.Scope, "ses-expiredopaque01", account.UserId, IdentityTokenProtector.Hash(expired), "access", DateTimeOffset.UtcNow.AddMinutes(-5)));
        Assert.Equal("Unauthenticated", Assert.Throws<OnboardingException>(() => ResolveBearer(fixture.HostName, expired)).Code);

        _sql.RevokeIdentitySession(fixture.Scope, IdentityTokenProtector.Hash(issued.AccessToken!));
        Assert.Equal("Unauthenticated", Assert.Throws<OnboardingException>(() => ResolveBearer(fixture.HostName, issued.AccessToken!)).Code);

        Assert.False(RequestIdentity.Resolve(CreateHttp(fixture.HostName, null), _service).Authenticated);
    }

    [Fact]
    public void Development_header_spoofing_and_production_rejection_remain()
    {
        var production = new OnboardingService(_directory + "-prod", _options, authorization: new AuthorizationOptions { DevelopmentIdentity = false });
        var http = new DefaultHttpContext();
        http.Request.Headers[RequestIdentity.DevelopmentHeader] = "dev-operator";
        Assert.Equal("DevelopmentIdentityRejected", Assert.Throws<OnboardingException>(() => RequestIdentity.Resolve(http, production)).Code);

        http.Request.Headers.Remove(RequestIdentity.DevelopmentHeader);
        http.Request.Headers["X-EAOS-Roles"] = "admin";
        Assert.Equal("untrusted-authority", Assert.Throws<OnboardingException>(() => RequestIdentity.Resolve(http, production)).Code);

        http.Request.Headers.Remove("X-EAOS-Roles");
        http.Request.QueryString = new QueryString("?userId=forged");
        Assert.Equal("untrusted-authority", Assert.Throws<OnboardingException>(() => RequestIdentity.Resolve(http, _service)).Code);
    }

    [Fact]
    public void Bearer_opaque_token_takes_precedence_over_development_header()
    {
        var fixture = ProvisionCommerce();
        var account = CreateUser(fixture.Scope, "opaque.pref", "user-opaquepref0001");
        _service.AssignAccess(account.UserId, fixture.InstanceId, ["product.read"]);
        var token = _auth.SignIn(fixture.Scope, "opaque.pref", "Opaque1!").AccessToken!;

        var http = CreateHttp(fixture.HostName, token);
        http.Request.Headers[RequestIdentity.DevelopmentHeader] = "customizer";
        var actor = RequestIdentity.Resolve(http, _service);
        Assert.Equal(account.UserId, actor.UserId);
        Assert.Equal("eaos-identity", actor.Issuer);
    }

    [Fact]
    public void Without_identity_service_registration_opaque_path_is_skipped()
    {
        var http = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() };
        Assert.False(RequestIdentity.Resolve(http, _service).Authenticated);
        http.Request.Headers.Authorization = "Bearer totally-unknown";
        Assert.Equal("Unauthenticated", Assert.Throws<OnboardingException>(() => RequestIdentity.Resolve(http, _service)).Code);
    }

    public void Dispose()
    {
        _sql.DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
        var prod = _directory + "-prod";
        if (Directory.Exists(prod))
            Directory.Delete(prod, true);
    }

    private Fixture ProvisionCommerce()
    {
        var tenant = _service.RegisterTenant("Opaque " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000100");
        var instanceId = Provision(_service, tenant.Id, "commerce", "commerce-silver");
        var scope = OpenTenant("commerce", tenant.Id, instanceId);
        return new Fixture(instanceId, instanceId + ".commerce.localhost", scope);
    }

    private IdentityUserAccount CreateUser(IdentityBoundaryScope scope, string userName, string userId) =>
        _auth.Users.CreateTenantUser(scope, Admin(), userName, "Opaque1!", null, null, userId);

    private AccessActor ResolveBearer(string hostName, string? token) =>
        RequestIdentity.Resolve(CreateHttp(hostName, token), _service);

    private DefaultHttpContext CreateHttp(string hostName, string? token)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_auth);
        var http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        http.Request.Host = new HostString(hostName);
        http.Connection.RemoteIpAddress = IPAddress.Loopback;
        if (!string.IsNullOrWhiteSpace(token))
            http.Request.Headers.Authorization = "Bearer " + token;
        return http;
    }

    private IdentityBoundaryScope OpenTenant(string application, string tenantId, string instanceId)
    {
        var database = TenantDatabaseNames.Create(_prefix, application, tenantId, instanceId);
        _sql.EnsureTenantIdentity(database, tenantId, instanceId);
        return _auth.OpenTenant(application, tenantId, instanceId);
    }

    private static string Provision(OnboardingService service, string tenantId, string applicationCode, string planId)
    {
        var quote = service.Quote(new QuoteRequest { TenantId = tenantId, ApplicationCode = applicationCode, PlanId = planId, SelectedPluginIds = [] });
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenantId, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        return service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.").InstanceId
            ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }

    private static IdentityTokenOptions TestTokens() => new()
    {
        AccessLifetime = TimeSpan.FromMinutes(15),
        RefreshLifetime = TimeSpan.FromHours(1),
        RecoveryLifetime = TimeSpan.FromMinutes(10)
    };

    private static IdentityAdministrator Admin() => new(true, [IdentityApplicationService.MembershipAdministration]);

    private sealed record Fixture(string InstanceId, string HostName, IdentityBoundaryScope Scope);
}
