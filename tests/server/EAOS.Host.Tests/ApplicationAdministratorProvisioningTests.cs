using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class ApplicationAdministratorProvisioningTests : IDisposable
{
    private static readonly object EnvironmentGate = new();
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-admin-provision-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options, authorization: new AuthorizationOptions { DevelopmentIdentity = true });

    [Fact]
    public void Provisioning_creates_Admin_username_membership_and_is_idempotent()
    {
        lock (EnvironmentGate)
        {
            var previous = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable);
            try
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, "TenantInit1!");
                var service = Create();
                var tenant = service.RegisterTenant("Admin Trading", "owner@example.com", "+919800000001");
                var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
                var sql = new TenantSqlDatabase(Options);
                var database = service.RegisteredDatabaseName(launch.InstanceId);
                var scope = IdentityBoundaryScope.Tenant(database, "commerce", launch.TenantId, launch.InstanceId);
                var account = sql.FindIdentityUser(scope, null, ApplicationAdministratorIdentity.UserName);
                Assert.NotNull(account);
                Assert.Equal(ApplicationAdministratorIdentity.UserName, account.UserName);
                Assert.Equal("owner@example.com", account.Email);
                Assert.NotEqual(account.Email, account.UserName);
                Assert.Equal(["Admin", "User"], sql.IdentityUserRoleNames(scope, ApplicationAdministratorIdentity.UserName));
                Assert.True(account.ChangePasswordAtFirstLogin);

                service.Authorize(launch.InstanceId, "commerce", Actor(account.UserId), "read", "product.read");

                var first = service.EnsureInitialApplicationAdministrator(launch.InstanceId, "TenantInit1!");
                var second = service.EnsureInitialApplicationAdministrator(launch.InstanceId, "Changed1!");
                Assert.False(first.IdentityCreated);
                Assert.False(second.IdentityCreated);
                Assert.False(second.MembershipCreated);
                Assert.Equal(account.UserId, second.UserId);
                Assert.True(sql.VerifyIdentityPassword(database, TenantSqlDatabase.TenantIdentitySchema, launch.TenantId, launch.InstanceId, ApplicationAdministratorIdentity.UserName, "TenantInit1!"));
                Assert.False(sql.VerifyIdentityPassword(database, TenantSqlDatabase.TenantIdentitySchema, launch.TenantId, launch.InstanceId, ApplicationAdministratorIdentity.UserName, "Changed1!"));
                Assert.Single(sql.ListIdentityUsers(scope));
            }
            finally
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, previous);
            }
        }
    }

    [Fact]
    public void Authorization_denies_missing_inactive_and_cross_instance_membership()
    {
        lock (EnvironmentGate)
        {
            var previous = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable);
            try
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, "TenantInit1!");
                var service = Create();
                var firstTenant = service.RegisterTenant("Commerce A", "a@example.com", "+919800000001");
                var secondTenant = service.RegisterTenant("Commerce B", "b@example.com", "+919800000002");
                var academyTenant = service.RegisterTenant("Academic A", "c@example.com", "+919800000003");
                var commerceA = service.Provision(Pay(service, firstTenant.Id, "commerce-silver"));
                var commerceB = service.Provision(Pay(service, secondTenant.Id, "commerce-silver"));
                var academyA = service.Provision(Pay(service, academyTenant.Id, "academy-basic"));
                var sql = new TenantSqlDatabase(Options);
                var adminA = sql.FindIdentityUser(
                    IdentityBoundaryScope.Tenant(service.RegisteredDatabaseName(commerceA.InstanceId), "commerce", commerceA.TenantId, commerceA.InstanceId),
                    null,
                    ApplicationAdministratorIdentity.UserName)!;
                var adminB = sql.FindIdentityUser(
                    IdentityBoundaryScope.Tenant(service.RegisteredDatabaseName(commerceB.InstanceId), "commerce", commerceB.TenantId, commerceB.InstanceId),
                    null,
                    ApplicationAdministratorIdentity.UserName)!;
                var adminAcademy = sql.FindIdentityUser(
                    IdentityBoundaryScope.Tenant(service.RegisteredDatabaseName(academyA.InstanceId), "academy", academyA.TenantId, academyA.InstanceId),
                    null,
                    ApplicationAdministratorIdentity.UserName)!;
                Assert.Equal(ApplicationAdministratorIdentity.UserName, adminA.UserName);
                Assert.Equal(ApplicationAdministratorIdentity.UserName, adminB.UserName);
                Assert.Equal(ApplicationAdministratorIdentity.UserName, adminAcademy.UserName);
                Assert.NotEqual(adminA.UserId, adminB.UserId);

                var actorA = Actor(adminA.UserId);
                service.Authorize(commerceA.InstanceId, "commerce", actorA, "read", "product.read");
                Assert.Equal("ApplicationInstanceMismatch", Assert.Throws<OnboardingException>(() =>
                    service.Authorize(commerceB.InstanceId, "commerce", actorA, "read", "product.read")).Code);
                Assert.Equal("ApplicationInstanceMismatch", Assert.Throws<OnboardingException>(() =>
                    service.Authorize(academyA.InstanceId, "academy", actorA, "read", "class.read")).Code);

                Assert.Equal("MembershipDenied", Assert.Throws<OnboardingException>(() =>
                    service.Authorize(commerceA.InstanceId, "commerce", Actor("user-missing0001"), "read", "product.read")).Code);

                service.SetMembershipStatus(actorA, commerceA.InstanceId, "commerce", ApplicationAdministratorIdentity.MembershipId(commerceA.InstanceId), "Suspended");
                Assert.Equal("MembershipSuspended", Assert.Throws<OnboardingException>(() =>
                    service.Authorize(commerceA.InstanceId, "commerce", actorA, "read", "product.read")).Code);

                Assert.Equal("MembershipDenied", Assert.Throws<OnboardingException>(() =>
                    service.Authorize(commerceA.InstanceId, "commerce", Actor("smp-admin-user0001"), "read", "product.read")).Code);
            }
            finally
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, previous);
            }
        }
    }

    [Fact]
    public void Existing_email_username_is_reused_without_rename_and_membership_is_created()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Legacy Trading", "legacy@example.com", "+919800000001");
        var checkout = Pay(service, tenant.Id, "commerce-silver");
        // Provision without an initial password so no Admin identity is created yet.
        var launch = service.Provision(checkout);
        var sql = new TenantSqlDatabase(Options);
        var database = service.RegisteredDatabaseName(launch.InstanceId);
        var scope = IdentityBoundaryScope.Tenant(database, "commerce", launch.TenantId, launch.InstanceId);
        Assert.Null(sql.FindIdentityUser(scope, null, ApplicationAdministratorIdentity.UserName));

        var legacy = sql.InsertIdentityUser(scope, "legacy@example.com", "TenantInit1!", "legacy@example.com", "+919800000001", null);
        sql.AssignIdentityRole(database, TenantSqlDatabase.TenantIdentitySchema, legacy.UserId, "ADMIN");
        Assert.Equal("legacy@example.com", legacy.UserName);

        var result = service.EnsureInitialApplicationAdministrator(launch.InstanceId, "TenantInit1!");
        Assert.False(result.IdentityCreated);
        Assert.True(result.MembershipCreated);
        Assert.Equal(legacy.UserId, result.UserId);
        Assert.Equal("legacy@example.com", result.UserName);
        Assert.Equal("legacy@example.com", sql.FindIdentityUser(scope, legacy.UserId, null)!.UserName);
        Assert.Null(sql.FindIdentityUser(scope, null, ApplicationAdministratorIdentity.UserName));
        Assert.True(sql.VerifyIdentityPassword(database, TenantSqlDatabase.TenantIdentitySchema, launch.TenantId, launch.InstanceId, "legacy@example.com", "TenantInit1!"));
        service.Authorize(launch.InstanceId, "commerce", Actor(legacy.UserId), "read", "product.read");
    }

    [Fact]
    public void Inactive_membership_is_not_silently_reactivated()
    {
        lock (EnvironmentGate)
        {
            var previous = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable);
            try
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, "TenantInit1!");
                var service = Create();
                var tenant = service.RegisterTenant("Frozen Trading", "frozen@example.com", "+919800000001");
                var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
                var sql = new TenantSqlDatabase(Options);
                var account = sql.FindIdentityUser(
                    IdentityBoundaryScope.Tenant(service.RegisteredDatabaseName(launch.InstanceId), "commerce", launch.TenantId, launch.InstanceId),
                    null,
                    ApplicationAdministratorIdentity.UserName)!;
                service.SetMembershipStatus(Actor(account.UserId), launch.InstanceId, "commerce", ApplicationAdministratorIdentity.MembershipId(launch.InstanceId), "Suspended");
                var result = service.EnsureInitialApplicationAdministrator(launch.InstanceId, "TenantInit1!");
                Assert.False(result.MembershipCreated);
                Assert.Equal("Suspended", result.MembershipStatus);
                Assert.Equal("MembershipSuspended", Assert.Throws<OnboardingException>(() =>
                    service.Authorize(launch.InstanceId, "commerce", Actor(account.UserId), "read", "product.read")).Code);
            }
            finally
            {
                Environment.SetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable, previous);
            }
        }
    }

    public void Dispose()
    {
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static AccessActor Actor(string userId) => new(userId, true)
    {
        Issuer = ApplicationAdministratorIdentity.Issuer,
        Subject = userId,
        TokenValidated = true
    };

    private static string Pay(OnboardingService service, string tenantId, string planId)
    {
        var application = planId.StartsWith("academy", StringComparison.Ordinal) ? "academy" : "commerce";
        var quote = service.Quote(new QuoteRequest
        {
            TenantId = tenantId,
            ApplicationCode = application,
            PlanId = planId,
            SelectedPluginIds = []
        });
        Assert.True(quote.Payable);
        var payment = service.Pay(quote.CheckoutId, new PayRequest
        {
            TenantId = tenantId,
            MethodId = "cash",
            PaymentDate = "2026-12-01",
            Amount = quote.AmountDue
        });
        service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.");
        return quote.CheckoutId;
    }
}
