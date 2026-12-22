using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

[Trait("Category", "SqlIntegration")]
public sealed class SmpAuthorizationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-smp-auth-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;
    private readonly IdentityAuthenticationService _auth;
    private readonly OnboardingService _service;

    public SmpAuthorizationTests()
    {
        _options = new TenantDatabaseOptions { NamePrefix = _prefix, SmpIdentityDatabase = _prefix + "_SmpIdentity" };
        _sql = new TenantSqlDatabase(_options);
        _sql.CreateIfMissing(_options.SmpIdentityDatabase!);
        _sql.EnsureSmpIdentity(_options.SmpIdentityDatabase!);
        _auth = new IdentityAuthenticationService(_options, _sql, new IdentityTokenOptions { AccessLifetime = TimeSpan.FromMinutes(15), RefreshLifetime = TimeSpan.FromMinutes(60) }, new UnconfiguredPasswordRecovery());
        _service = new OnboardingService(_directory, _options);
    }

    [Fact]
    public void Smp_admin_can_manage_the_platform_and_a_user_cannot()
    {
        var smp = _auth.OpenSmp();
        Assert.True(_sql.EnsureDevelopmentAdministrator(smp, "platform.admin", "SmpInit1!", null, null));
        var admin = _sql.FindIdentityUser(smp, null, "platform.admin")!;
        var restricted = _auth.SignIn(smp, "platform.admin", "SmpInit1!");
        Assert.Equal("password-change-required", restricted.Status);
        Assert.Equal("password-change-required", Assert.Throws<OnboardingException>(() => _auth.RequireSmpAdministrator(restricted.RestrictedToken)).Code);

        var signedIn = _auth.ChangePassword(smp, restricted.RestrictedToken, "SmpInit1!", "SmpNext1!");
        Assert.Equal(admin.UserId, _auth.RequireSmpAdministrator(signedIn.AccessToken).UserId);
        Assert.NotEmpty(_service.ManagementPlugins(admin.UserId, ManagementAuthorization.Permission));
        Assert.NotEmpty(_service.ManagementPlugins("eaos-admin", ManagementAuthorization.Permission));

        var user = _auth.Users.CreateSmpUser(smp, new IdentityAdministrator(true, [IdentityApplicationService.MembershipAdministration]), "platform.user", "UserInit1!", null, null);
        var userSession = _auth.SignIn(smp, "platform.user", "UserInit1!");
        Assert.Equal("management-forbidden", Assert.Throws<OnboardingException>(() => _auth.RequireSmpAdministrator(userSession.AccessToken)).Code);
        Assert.Equal("management-forbidden", Assert.Throws<OnboardingException>(() => _service.ManagementPlugins(user.UserId, ManagementAuthorization.Permission)).Code);
        Assert.False(_sql.IdentityUserHasRole(smp, user.UserId, "ADMIN"));
        // The SMP session reports the approved roles only. The Admin Experience catalogue maps these claims on its own side.
        Assert.Contains("ADMIN", _auth.SmpOperatorRoles(admin.UserId));
        Assert.Equal(["USER"], _auth.SmpOperatorRoles(user.UserId));

        var commerce = OpenCommerce();
        _auth.Users.CreateTenantUser(commerce, new IdentityAdministrator(true, [IdentityApplicationService.MembershipAdministration]), "platform.admin", "Tenant1!", null, null);
        var tenantSession = _auth.SignIn(commerce, "platform.admin", "Tenant1!");
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => _auth.SignIn(smp, "platform.admin", "Tenant1!")).Code);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpAdministrator(tenantSession.AccessToken)).Code);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, signedIn.AccessToken)).Code);

        _auth.SignOut(smp, signedIn.AccessToken);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpAdministrator(signedIn.AccessToken)).Code);

        _sql.SetIdentityActive(smp, admin.UserId, false);
        Assert.Equal("account-inactive", Assert.Throws<OnboardingException>(() => _auth.SignIn(smp, "platform.admin", "SmpNext1!")).Code);
        var unconfigured = new IdentityAuthenticationService(_options, _sql, new IdentityTokenOptions(), new UnconfiguredPasswordRecovery());
        Assert.Equal("token-configuration-required", Assert.Throws<OnboardingException>(() => unconfigured.SignIn(smp, "platform.user", "UserInit1!")).Code);
    }

    public void Dispose()
    {
        new OnboardingStore(_directory).DeleteStore();
        _sql.DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private IdentityBoundaryScope OpenCommerce()
    {
        const string tenantId = "tenant-smpiso001";
        const string instanceId = "commerce-smpiso01";
        var database = TenantDatabaseNames.Create(_prefix, "commerce", tenantId, instanceId);
        _sql.CreateIfMissing(database);
        _sql.EnsurePlatform(database);
        _sql.EnsureTenantIdentity(database, tenantId, instanceId);
        return _auth.OpenTenant("commerce", tenantId, instanceId);
    }
}
