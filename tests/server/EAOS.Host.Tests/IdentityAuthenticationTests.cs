using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class IdentityAuthenticationTests : IDisposable
{
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;
    private readonly IdentityAuthenticationService _auth;
    private readonly CapturingDelivery _delivery = new();

    public IdentityAuthenticationTests()
    {
        _options = new TenantDatabaseOptions { NamePrefix = _prefix, SmpIdentityDatabase = _prefix + "_SmpIdentity" };
        _sql = new TenantSqlDatabase(_options);
        _auth = new IdentityAuthenticationService(_options, _sql, TestTokens(), _delivery);
    }

    [Fact]
    public void Credentials_and_sessions_stay_inside_one_identity_boundary()
    {
        var commerceA = Open("commerce", "tenant-autha0001", "commerce-autha0001");
        var commerceB = Open("commerce", "tenant-authb0001", "commerce-authb0001");
        var academic = Open("academy", "tenant-authc0001", "academy-authc00001");
        var smp = OpenSmp();
        const string userId = "user-sharedauth0001";
        _auth.Users.CreateTenantUser(commerceA, Admin(), "same.person", "Alpha1!", "a@example.com", null, userId);
        _auth.Users.CreateTenantUser(commerceB, Admin(), "same.person", "Beta1!", "b@example.com", null, userId);
        _auth.Users.CreateTenantUser(academic, Admin(), "same.person", "Campus1!", "c@example.com", null, userId);
        _auth.Users.CreateSmpUser(smp, Admin(), "same.person", "Smp1!x", "s@example.com", null, userId);

        var commerceSession = _auth.SignIn(commerceA, "same.person", "Alpha1!");
        Assert.Equal("authenticated", commerceSession.Status);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => _auth.SignIn(commerceB, "same.person", "Alpha1!")).Code);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => _auth.SignIn(academic, "same.person", "Alpha1!")).Code);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => _auth.SignIn(smp, "same.person", "Alpha1!")).Code);
        Assert.Equal(userId, _auth.RequireAccess(commerceA, commerceSession.AccessToken).UserId);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerceB, commerceSession.AccessToken)).Code);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(academic, commerceSession.AccessToken)).Code);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(smp, commerceSession.AccessToken)).Code);

        var smpSession = _auth.SignIn(smp, "same.person", "Smp1!x");
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerceA, smpSession.AccessToken)).Code);
        Assert.Equal("instance-required", Assert.Throws<OnboardingException>(() => _auth.SignInForHost(new HostResolution("product-root", "commerce", null, null, null, "localhost"), "same.person", "Alpha1!")).Code);
        Assert.False(_sql.IdentityMaterialStored(commerceA, "Alpha1!"));
        Assert.False(_sql.IdentityMaterialStored(commerceA, commerceSession.AccessToken!));
        Assert.Equal(new[] { "Admin", "User" }, _sql.IdentityRoleNames(commerceA.DatabaseName, commerceA.Schema));
        Assert.DoesNotContain("SuperAdmin", _sql.IdentityRoleNames(commerceA.DatabaseName, commerceA.Schema));
        Assert.Equal("a@example.com", _auth.Users.ListTenantUsers(commerceA, Admin()).Single().Email);
        Assert.Equal("permission", Assert.Throws<OnboardingException>(() => _auth.Users.ListTenantUsers(commerceA, new IdentityAdministrator(true, []))).Code);
    }

    [Fact]
    public void Forced_password_change_blocks_access_until_the_flag_clears_atomically()
    {
        var commerce = Open("commerce", "tenant-authforce1", "commerce-authforce");
        var account = _auth.Users.CreateTenantUser(commerce, Admin(), "forced.person", "Alpha1!", null, null);
        _auth.Users.SetTenantPasswordChangeRequired(commerce, Admin(), account.UserId, true);
        var restricted = _auth.SignIn(commerce, "forced.person", "Alpha1!");
        Assert.Equal("password-change-required", restricted.Status);
        Assert.Null(restricted.AccessToken);
        Assert.Equal("password-change-required", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, restricted.RestrictedToken)).Code);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => _auth.ChangePassword(commerce, restricted.RestrictedToken, "wrong-secret", "Next1!")).Code);
        Assert.True(_auth.Users.TenantPasswordChangeRequired(commerce, account.UserId));
        Assert.True(_auth.Users.VerifyTenantPassword(commerce, "forced.person", "Alpha1!"));
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _auth.ChangePassword(commerce, restricted.RestrictedToken, "Alpha1!", "short")).Code);
        Assert.True(_auth.Users.TenantPasswordChangeRequired(commerce, account.UserId));

        var changed = _auth.ChangePassword(commerce, restricted.RestrictedToken, "Alpha1!", "Next1!");
        Assert.Equal("authenticated", changed.Status);
        Assert.False(_auth.Users.TenantPasswordChangeRequired(commerce, account.UserId));
        Assert.False(_auth.Users.VerifyTenantPassword(commerce, "forced.person", "Alpha1!"));
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, restricted.RestrictedToken)).Code);
        Assert.Equal(account.UserId, _auth.RequireAccess(commerce, changed.AccessToken).UserId);
        _auth.RequireAuthorized(commerce, changed.AccessToken, new AuthorizationInput { Permission = "sales.read", Permissions = ["sales.read"], PluginRequired = true, PluginActive = true });
        Assert.Equal("plugin-inactive", Assert.Throws<OnboardingException>(() => _auth.RequireAuthorized(commerce, changed.AccessToken, new AuthorizationInput { Permission = "sales.read", Permissions = ["sales.read"], PluginRequired = true, PluginActive = false })).Code);
        Assert.Equal("permission", Assert.Throws<OnboardingException>(() => _auth.RequireAuthorized(commerce, changed.AccessToken, new AuthorizationInput { Permission = "sales.read", Permissions = [] })).Code);
    }

    [Fact]
    public void Inactive_accounts_reset_and_refresh_cannot_reuse_authentication_state()
    {
        var commerce = Open("commerce", "tenant-authlife01", "commerce-authlife1");
        var account = _auth.Users.CreateTenantUser(commerce, Admin(), "active.person", "Alpha1!", null, null);
        var issued = _auth.SignIn(commerce, "active.person", "Alpha1!");
        var refreshed = _auth.Refresh(commerce, issued.RefreshToken);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.Refresh(commerce, issued.RefreshToken)).Code);
        Assert.Equal(account.UserId, _auth.RequireAccess(commerce, refreshed.AccessToken).UserId);

        _auth.Users.ResetTenantPassword(commerce, Admin(), account.UserId, "Reset1!", false);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, refreshed.AccessToken)).Code);
        Assert.False(_auth.Users.VerifyTenantPassword(commerce, "active.person", "Alpha1!"));
        Assert.True(_auth.Users.VerifyTenantPassword(commerce, "active.person", "Reset1!"));
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _auth.Users.ResetTenantPassword(commerce, Admin(), account.UserId, "Ab1!", true)).Code);
        Assert.True(_auth.Users.VerifyTenantPassword(commerce, "active.person", "Reset1!"));

        var current = _auth.SignIn(commerce, "active.person", "Reset1!");
        _auth.Users.SetTenantActive(commerce, Admin(), account.UserId, false);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, current.AccessToken)).Code);
        Assert.Equal("account-inactive", Assert.Throws<OnboardingException>(() => _auth.SignIn(commerce, "active.person", "Reset1!")).Code);

        _auth.RequestRecovery(commerce, "active.person");
        Assert.Null(_delivery.Token);
        _auth.Users.SetTenantActive(commerce, Admin(), account.UserId, true);
        _auth.RequestRecovery(commerce, "active.person");
        Assert.False(string.IsNullOrWhiteSpace(_delivery.Token));
        var before = _auth.SignIn(commerce, "active.person", "Reset1!");
        _auth.CompleteRecovery(commerce, "active.person", _delivery.Token!, "Recover1!");
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, before.AccessToken)).Code);
        Assert.Equal("invalid-recovery", Assert.Throws<OnboardingException>(() => _auth.CompleteRecovery(commerce, "active.person", _delivery.Token!, "Recover2!")).Code);
        Assert.True(_auth.Users.VerifyTenantPassword(commerce, "active.person", "Recover1!"));
        _auth.SignOut(commerce, _auth.SignIn(commerce, "active.person", "Recover1!").AccessToken);
        var unconfigured = new IdentityAuthenticationService(_options, _sql, new IdentityTokenOptions(), new UnconfiguredPasswordRecovery());
        Assert.Equal("token-configuration-required", Assert.Throws<OnboardingException>(() => unconfigured.SignIn(commerce, "active.person", "Recover1!")).Code);
        Assert.True(_auth.Users.VerifyTenantPassword(commerce, "active.person", "Recover1!"));
    }

    [Fact]
    public void Smp_management_accepts_only_a_live_smp_session()
    {
        var commerce = Open("commerce", "tenant-smpgate01", "commerce-smpgate1");
        var smp = OpenSmp();
        _auth.Users.CreateTenantUser(commerce, Admin(), "tenant.person", "Alpha1!", null, null);
        var manager = _auth.Users.CreateSmpUser(smp, Admin(), "smp.person", "Smp1!x", null, null);
        var tenantSession = _auth.SignIn(commerce, "tenant.person", "Alpha1!");
        var smpSession = _auth.SignIn(smp, "smp.person", "Smp1!x");

        Assert.Equal(manager.UserId, _auth.RequireSmpManagement(smpSession.AccessToken).UserId);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpManagement(tenantSession.AccessToken)).Code);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireAccess(commerce, smpSession.AccessToken)).Code);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpManagement(null)).Code);

        _auth.SignOut(smp, smpSession.AccessToken);
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpManagement(smpSession.AccessToken)).Code);
        Assert.Equal("tenant.person", _auth.Users.ListTenantUsers(commerce, Admin()).Single().UserName);
        _auth.RequireAccess(commerce, tenantSession.AccessToken);

        var expired = IdentityTokenProtector.NewSecret();
        Assert.True(_sql.InsertIdentitySession(smp, "ses-expired000001", manager.UserId, IdentityTokenProtector.Hash(expired), "access", DateTimeOffset.UtcNow.AddMinutes(-5)));
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpManagement(expired)).Code);

        var replacement = _auth.SignIn(smp, "smp.person", "Smp1!x");
        _sql.RevokeIdentitySession(smp, IdentityTokenProtector.Hash(replacement.AccessToken!));
        Assert.Equal("invalid-session", Assert.Throws<OnboardingException>(() => _auth.RequireSmpManagement(replacement.AccessToken)).Code);
        _auth.RequireAccess(commerce, tenantSession.AccessToken);
    }

    [Fact]
    public void Configured_lockout_stops_repeated_failures_without_a_default_threshold()
    {
        var commerce = Open("commerce", "tenant-lock0001", "commerce-lock0001");
        var locked = new IdentityAuthenticationService(_options, _sql, TestTokens(), _delivery, new IdentityLockoutOptions(2, TimeSpan.FromMinutes(15)));
        locked.Users.CreateTenantUser(commerce, Admin(), "locked.person", "Alpha1!", null, null);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => locked.SignIn(commerce, "locked.person", "Wrong1!")).Code);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => locked.SignIn(commerce, "missing.person", "Wrong1!")).Code);
        Assert.Equal("invalid-credentials", Assert.Throws<OnboardingException>(() => locked.SignIn(commerce, "locked.person", "Wrong1!")).Code);
        Assert.Equal("account-locked", Assert.Throws<OnboardingException>(() => locked.SignIn(commerce, "locked.person", "Alpha1!")).Code);
        Assert.True(_auth.Users.VerifyTenantPassword(commerce, "locked.person", "Alpha1!"));
    }

    public void Dispose() => _sql.DropIntegrationDatabases(_prefix);

    private IdentityBoundaryScope Open(string application, string tenantId, string instanceId)
    {
        var database = TenantDatabaseNames.Create(_prefix, application, tenantId, instanceId);
        _sql.CreateIfMissing(database);
        _sql.EnsurePlatform(database);
        _sql.EnsureTenantIdentity(database, tenantId, instanceId);
        return _auth.OpenTenant(application, tenantId, instanceId);
    }

    private IdentityBoundaryScope OpenSmp()
    {
        var database = _prefix + "_SmpIdentity";
        _sql.CreateIfMissing(database);
        _sql.EnsureSmpIdentity(database);
        return _auth.OpenSmp();
    }

    private static IdentityTokenOptions TestTokens() => new()
    {
        AccessLifetime = TimeSpan.FromMinutes(15),
        RefreshLifetime = TimeSpan.FromHours(1),
        RecoveryLifetime = TimeSpan.FromMinutes(10)
    };

    private static IdentityAdministrator Admin() => new(true, [IdentityApplicationService.MembershipAdministration]);

    private sealed class CapturingDelivery : IPasswordRecoveryDelivery
    {
        public string? Token { get; private set; }
        public bool IsConfigured => true;
        public void Send(string boundary, string userName, string token) => Token = token;
    }
}
