using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class DevelopmentIdentityProvisionerTests : IDisposable
{
    private static readonly object EnvironmentGate = new();
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;

    public DevelopmentIdentityProvisionerTests()
    {
        _options = new TenantDatabaseOptions { NamePrefix = _prefix, SmpIdentityDatabase = _prefix + "_SmpIdentity" };
        _sql = new TenantSqlDatabase(_options);
    }

    [Fact]
    public void Provisioning_creates_independent_administrators_and_does_not_reset_an_existing_password()
    {
        lock (EnvironmentGate)
        {
            var previousUser = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable);
            var previousSmp = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable);
            var previousTenant = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable);
            try
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable, "smp.admin@example.com");
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, "SmpInit1!");
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, "TenantInit1!");
                var commerceA = Open("commerce", "tenant-prova0001", "commerce-prova0001");
                var commerceB = Open("commerce", "tenant-provb0001", "commerce-provb0001");
                var academyA = Open("academy", "tenant-provc0001", "academy-provc0001");
                var academyB = Open("academy", "tenant-provd0001", "academy-provd0001");
                var targets = new[]
                {
                    Target(commerceA, "commerce", "tenant-prova0001", "commerce-prova0001", "dev.commerce.silver@example.com"),
                    Target(commerceB, "commerce", "tenant-provb0001", "commerce-provb0001", "dev.commerce.gold@example.com"),
                    Target(academyA, "academy", "tenant-provc0001", "academy-provc0001", "dev.academy.basic@example.com"),
                    Target(academyB, "academy", "tenant-provd0001", "academy-provd0001", "dev.academy.intermediate@example.com")
                };

                var first = DevelopmentIdentityProvisioner.Run(true, _sql, _options.SmpIdentityDatabase, targets);
                Assert.Equal(5, first.Count);
                Assert.All(first, line => Assert.Contains("created", line));

                var smp = IdentityBoundaryScope.Smp(_options.SmpIdentityDatabase!);
                Assert.True(_sql.VerifyIdentityPassword(smp.DatabaseName, smp.Schema, null, null, "smp.admin@example.com", "SmpInit1!"));
                Assert.False(_sql.VerifyIdentityPassword(commerceA, TenantSqlDatabase.TenantIdentitySchema, "tenant-prova0001", "commerce-prova0001", ApplicationAdministratorIdentity.UserName, "SmpInit1!"));
                Assert.False(_sql.VerifyIdentityPassword(smp.DatabaseName, smp.Schema, null, null, ApplicationAdministratorIdentity.UserName, "TenantInit1!"));
                Assert.Equal(["Admin", "User"], _sql.IdentityUserRoleNames(smp, "smp.admin@example.com"));
                foreach (var target in targets)
                {
                    var scope = IdentityBoundaryScope.Tenant(target.DatabaseName, target.ApplicationCode, target.TenantId, target.InstanceId);
                    var account = _sql.FindIdentityUser(scope, null, ApplicationAdministratorIdentity.UserName);
                    Assert.NotNull(account);
                    Assert.True(account.ChangePasswordAtFirstLogin);
                    Assert.Equal(ApplicationAdministratorIdentity.UserName, account.UserName);
                    Assert.Equal(target.Email, account.Email);
                    Assert.NotEqual(account.Email, account.UserName);
                    Assert.Equal(["Admin", "User"], _sql.IdentityUserRoleNames(scope, ApplicationAdministratorIdentity.UserName));
                    Assert.True(_sql.VerifyIdentityPassword(scope.DatabaseName, scope.Schema, scope.TenantId, scope.InstanceId, ApplicationAdministratorIdentity.UserName, "TenantInit1!"));
                    Assert.False(_sql.IdentityPasswordStoredAsPlaintext(scope, account.UserId, "TenantInit1!"));
                }

                var silver = IdentityBoundaryScope.Tenant(commerceA, "commerce", "tenant-prova0001", "commerce-prova0001");
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, "Changed1!");
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, "Changed1!");
                var second = DevelopmentIdentityProvisioner.Run(true, _sql, _options.SmpIdentityDatabase, targets);
                Assert.Equal(5, second.Count);
                Assert.All(second, line => Assert.Contains("already present", line));
                Assert.True(_sql.VerifyIdentityPassword(smp.DatabaseName, smp.Schema, null, null, "smp.admin@example.com", "SmpInit1!"));
                Assert.False(_sql.VerifyIdentityPassword(smp.DatabaseName, smp.Schema, null, null, "smp.admin@example.com", "Changed1!"));
                Assert.True(_sql.VerifyIdentityPassword(commerceA, TenantSqlDatabase.TenantIdentitySchema, "tenant-prova0001", "commerce-prova0001", ApplicationAdministratorIdentity.UserName, "TenantInit1!"));
                Assert.True(_sql.VerifyIdentityPassword(commerceB, TenantSqlDatabase.TenantIdentitySchema, "tenant-provb0001", "commerce-provb0001", ApplicationAdministratorIdentity.UserName, "TenantInit1!"));
                Assert.Single(_sql.ListIdentityUsers(silver));
                Assert.Single(_sql.ListIdentityUsers(smp));
            }
            finally
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable, previousUser);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, previousSmp);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, previousTenant);
            }
        }
    }

    [Fact]
    public void Development_startup_creates_default_smp_Admin_when_password_is_configured_and_preserves_existing_password()
    {
        lock (EnvironmentGate)
        {
            var previousUser = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable);
            var previousSmp = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable);
            try
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable, null);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, "SmpInit1!");
                Assert.True(DevelopmentIdentityProvisioner.EnsureSmpAdministratorAtStartup(true, _sql, _options.SmpIdentityDatabase));
                var scope = IdentityBoundaryScope.Smp(_options.SmpIdentityDatabase!);
                var account = _sql.FindIdentityUser(scope, null, ApplicationAdministratorIdentity.UserName);
                Assert.NotNull(account);
                Assert.Equal("Admin", account.UserName);
                Assert.True(account.ChangePasswordAtFirstLogin);
                Assert.True(_sql.VerifyIdentityPassword(scope.DatabaseName, scope.Schema, null, null, "Admin", "SmpInit1!"));

                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, "Changed1!");
                Assert.False(DevelopmentIdentityProvisioner.EnsureSmpAdministratorAtStartup(true, _sql, _options.SmpIdentityDatabase));
                Assert.True(_sql.VerifyIdentityPassword(scope.DatabaseName, scope.Schema, null, null, "Admin", "SmpInit1!"));
                Assert.False(_sql.VerifyIdentityPassword(scope.DatabaseName, scope.Schema, null, null, "Admin", "Changed1!"));
            }
            finally
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable, previousUser);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, previousSmp);
            }
        }
    }
    [Fact]
    public void Production_rejects_development_identity_provisioning()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => DevelopmentIdentityProvisioner.Run(false, _sql, _options.SmpIdentityDatabase, []));
        Assert.Contains("rejected", exception.Message);
        Assert.False(_sql.Exists(_options.SmpIdentityDatabase!));
    }

    [Fact]
    public void Missing_environment_credentials_do_not_create_an_administrator()
    {
        lock (EnvironmentGate)
        {
            var previousUser = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable);
            var previousSmp = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable);
            var previousTenant = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable);
            try
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable, null);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, null);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, null);
                var exception = Assert.Throws<InvalidOperationException>(() => DevelopmentIdentityProvisioner.Run(true, _sql, _options.SmpIdentityDatabase, []));
                Assert.Contains(DevelopmentIdentityProvisioner.SmpPasswordVariable, exception.Message);
                Assert.False(_sql.Exists(_options.SmpIdentityDatabase!));
            }
            finally
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpUserVariable, previousUser);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.SmpPasswordVariable, previousSmp);
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, previousTenant);
            }
        }
    }

    public void Dispose() => _sql.DropIntegrationDatabases(_prefix);

    private string Open(string application, string tenantId, string instanceId)
    {
        var name = TenantDatabaseNames.Create(_prefix, application, tenantId, instanceId);
        _sql.CreateIfMissing(name);
        _sql.EnsurePlatform(name);
        return name;
    }

    private static DevelopmentAdministratorTarget Target(string database, string application, string tenantId, string instanceId, string email) =>
        new(database, application, tenantId, instanceId, ApplicationAdministratorIdentity.UserName, email, "+919800000001");
}
