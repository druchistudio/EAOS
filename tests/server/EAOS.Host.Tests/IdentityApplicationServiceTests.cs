using System.Reflection;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class IdentityApplicationServiceTests : IDisposable
{
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;
    private readonly IdentityBoundaryResolver _resolver;
    private readonly IdentityApplicationService _users;

    public IdentityApplicationServiceTests()
    {
        _options = new TenantDatabaseOptions { NamePrefix = _prefix, SmpIdentityDatabase = _prefix + "_SmpIdentity" };
        _sql = new TenantSqlDatabase(_options);
        _resolver = new IdentityBoundaryResolver(_options, _sql);
        _users = new IdentityApplicationService(_sql);
    }

    [Fact]
    public void Users_passwords_and_forced_changes_stay_inside_one_boundary()
    {
        var commerceA = OpenCommerce("tenant-servicea01", "commerce-servicea01");
        var commerceB = OpenCommerce("tenant-serviceb01", "commerce-serviceb01");
        var smp = OpenSmp();
        const string userId = "user-sharedservice01";
        var createdA = _users.CreateTenantUser(commerceA, Admin(), "same.person", "Alpha1!", "a@example.com", "111", userId);
        var createdB = _users.CreateTenantUser(commerceB, Admin(), "same.person", "Beta1!", "b@example.com", "222", userId);
        _users.CreateSmpUser(smp, Admin(), "same.person", "Smp1!x", "s@example.com", "333", userId);

        Assert.False(createdA.ChangePasswordAtFirstLogin);
        Assert.True(createdA.Active);
        Assert.StartsWith("user-", createdA.UserId, StringComparison.Ordinal);
        Assert.Equal("a@example.com", _users.FindTenantUserById(commerceA, userId)!.Email);
        Assert.Equal("b@example.com", _users.FindTenantUserByName(commerceB, "same.person")!.Email);
        Assert.Null(_users.FindTenantUserById(commerceA, "user-missing00000001"));
        Assert.False(_users.TenantUsernameAvailable(commerceA, "same.person"));
        Assert.True(_users.TenantUsernameAvailable(commerceB, "other.person"));
        Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "same.person", "Another1!", null, null));

        Assert.True(_users.VerifyTenantPassword(commerceA, "same.person", "Alpha1!"));
        Assert.False(_users.VerifyTenantPassword(commerceB, "same.person", "Alpha1!"));
        Assert.False(_users.VerifySmpPassword(smp, "same.person", "Alpha1!"));
        Assert.False(_sql.IdentityPasswordStoredAsPlaintext(commerceA, userId, "Alpha1!"));
        Assert.Null(createdA.GetType().GetProperty("PasswordHash"));

        _users.UpdateTenantProfile(commerceA, Admin(), userId, "changed@example.com", "444");
        Assert.Equal("changed@example.com", _users.FindTenantUserById(commerceA, userId)!.Email);
        Assert.Equal("b@example.com", _users.FindTenantUserById(commerceB, userId)!.Email);

        var inactive = _users.SetTenantActive(commerceA, Admin(), userId, false);
        Assert.False(inactive.Active);
        Assert.True(_users.FindTenantUserById(commerceB, userId)!.Active);

        _users.SetTenantPasswordChangeRequired(commerceA, Admin(), userId, true);
        Assert.True(_users.TenantPasswordChangeRequired(commerceA, userId));
        Assert.False(_users.TenantPasswordChangeRequired(commerceB, userId));
        Assert.Equal("permission", Assert.Throws<OnboardingException>(() => _users.SetTenantPasswordChangeRequired(commerceA, new IdentityAdministrator(true, []), userId, false)).Code);
        Assert.False(_users.ChangeTenantPassword(commerceA, userId, "wrong-secret", "Next1!"));
        Assert.True(_users.TenantPasswordChangeRequired(commerceA, userId));
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.ChangeTenantPassword(commerceA, userId, "Alpha1!", "next")).Code);
        Assert.True(_users.TenantPasswordChangeRequired(commerceA, userId));
        Assert.True(_users.VerifyTenantPassword(commerceA, "same.person", "Alpha1!"));
        Assert.True(_users.ChangeTenantPassword(commerceA, userId, "Alpha1!", "Next1!"));
        Assert.False(_users.TenantPasswordChangeRequired(commerceA, userId));
        Assert.False(_users.VerifyTenantPassword(commerceA, "same.person", "Alpha1!"));
        Assert.True(_users.VerifyTenantPassword(commerceA, "same.person", "Next1!"));
        Assert.True(_users.VerifyTenantPassword(commerceB, "same.person", "Beta1!"));

        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(smp, Admin(), "tenant.only", "Secret1!", null, null)).Code);
        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => _users.CreateSmpUser(commerceA, Admin(), "smp.only", "Secret1!", null, null)).Code);
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "blocked.person", "secret", null, null)).Code);
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "blocked.person", "Abcdef", null, null)).Code);
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "blocked.person", "abcdef1!", null, null)).Code);
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "blocked.person", "ABCDEF1!", null, null)).Code);
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "blocked.person", "Abcdef!", null, null)).Code);
        Assert.Equal("invalid-password", Assert.Throws<OnboardingException>(() => _users.CreateTenantUser(commerceA, Admin(), "blocked.person", "Abcdef1", null, null)).Code);
        Assert.Equal(userId, createdB.UserId);
    }

    [Fact]
    public void Missing_context_fails_closed_and_parallel_boundaries_do_not_share_users()
    {
        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => _resolver.OpenTenant(null, null, null)).Code);
        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => _resolver.OpenTenant("smp", "tenant-servicea01", "commerce-servicea01")).Code);
        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => _resolver.OpenTenant("commerce", "tenant-absent001", "commerce-absent001")).Code);
        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => _resolver.OpenSmp()).Code);

        var first = OpenCommerce("tenant-parallela", "commerce-parallela");
        var second = OpenCommerce("tenant-parallelb", "commerce-parallelb");
        Parallel.Invoke(
            () => _users.CreateTenantUser(first, Admin(), "parallel.person", "First1!", "first@example.com", null, "user-parallel000001"),
            () => _users.CreateTenantUser(second, Admin(), "parallel.person", "Second1!", "second@example.com", null, "user-parallel000001"));
        Assert.Equal("first@example.com", _users.FindTenantUserByName(first, "parallel.person")!.Email);
        Assert.Equal("second@example.com", _users.FindTenantUserByName(second, "parallel.person")!.Email);
        Assert.False(_users.VerifyTenantPassword(second, "parallel.person", "First1!"));
    }

    public void Dispose() => _sql.DropIntegrationDatabases(_prefix);

    private IdentityBoundaryScope OpenCommerce(string tenantId, string instanceId)
    {
        var database = TenantDatabaseNames.Create(_prefix, "commerce", tenantId, instanceId);
        _sql.CreateIfMissing(database);
        _sql.EnsurePlatform(database);
        _sql.EnsureTenantIdentity(database, tenantId, instanceId);
        return _resolver.OpenTenant("commerce", tenantId, instanceId);
    }

    private IdentityBoundaryScope OpenSmp()
    {
        var database = _prefix + "_SmpIdentity";
        _sql.CreateIfMissing(database);
        _sql.EnsureSmpIdentity(database);
        return _resolver.OpenSmp();
    }

    private static IdentityAdministrator Admin() => new(true, [IdentityApplicationService.MembershipAdministration]);
}
