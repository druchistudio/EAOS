using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class IdentityBoundaryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-identity-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private TenantSqlDatabase Sql => new(Options);

    [Fact]
    public void CI_fixture_catalogues_are_smp_identity_only_under_the_explicit_ci_switch()
    {
        var original = Environment.GetEnvironmentVariable("EAOS_CI_SQLSERVER");
        try
        {
            Environment.SetEnvironmentVariable("EAOS_CI_SQLSERVER", null);
            Assert.False(TenantSqlDatabase.IsSmpIdentityDatabaseName("SaaSManagementDB_DEV002_ApiTests"));
            Assert.False(TenantSqlDatabase.IsSmpIdentityDatabaseName("SaaSManagementDB_DEV002_AppContextTests"));
            Assert.False(TenantSqlDatabase.IsSmpIdentityDatabaseName("SaaSManagementDB_DEV002_Unexpected"));

            Environment.SetEnvironmentVariable("EAOS_CI_SQLSERVER", "true");
            Assert.True(TenantSqlDatabase.IsSmpIdentityDatabaseName("SaaSManagementDB_DEV002_ApiTests"));
            Assert.True(TenantSqlDatabase.IsSmpIdentityDatabaseName("SaaSManagementDB_DEV002_AppContextTests"));
            Assert.False(TenantSqlDatabase.IsSmpIdentityDatabaseName("SaaSManagementDB_DEV002_Unexpected"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("EAOS_CI_SQLSERVER", original);
        }
    }

    [Fact]
    public void Provisioning_adds_an_empty_identity_schema_for_the_instance_database()
    {
        var service = new OnboardingService(_directory, Options);
        var tenant = service.RegisterTenant("North Retail", "identity-boundary@example.com", "+919800000001");
        var commerce = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        var database = service.RegisteredDatabaseName(commerce.InstanceId);
        var sql = Sql;
        Assert.True(sql.ObjectExists(database, TenantSqlDatabase.TenantIdentitySchema, "AspNetUsers"));
        Assert.True(sql.ObjectExists(database, TenantSqlDatabase.TenantIdentitySchema, "AspNetRoles"));
        Assert.False(sql.ObjectExists(database, TenantSqlDatabase.SmpIdentitySchema, "AspNetUsers"));
        var history = sql.History(database).Single(item => item.MigrationId == TenantSqlDatabase.TenantIdentityMigrationId);
        Assert.Equal("Succeeded", history.Status);
        Assert.Equal("identity", history.SchemaName);
        Assert.Equal(["Admin", "User"], sql.IdentityRoleNames(database, TenantSqlDatabase.TenantIdentitySchema).OrderBy(name => name).ToArray());
        var migrationIds = sql.History(database).Select(item => item.MigrationId).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(TenantSqlDatabase.AccountStateMigrationId, migrationIds);
        Assert.Contains(TenantSqlDatabase.IdentitySessionMigrationId, migrationIds);
        sql.EnsureTenantIdentity(database, tenant.Id, commerce.InstanceId);
        Assert.Equal(1, sql.History(database).Count(item => item.MigrationId == TenantSqlDatabase.TenantIdentityMigrationId));
    }

    [Fact]
    public void A_password_verified_in_one_instance_fails_in_every_other_boundary()
    {
        var sql = Sql;
        var commerceA = Database("commerce", "tenant-boundarya", "commerce-boundarya");
        var commerceB = Database("commerce", "tenant-boundaryb", "commerce-boundaryb");
        var academic = Database("academy", "tenant-boundaryc", "academy-boundaryc");
        var smp = _prefix + "_SmpIdentity";
        sql.CreateIfMissing(smp);
        sql.EnsureTenantIdentity(commerceA, "tenant-boundarya", "commerce-boundarya");
        sql.EnsureTenantIdentity(commerceB, "tenant-boundaryb", "commerce-boundaryb");
        sql.EnsureTenantIdentity(academic, "tenant-boundaryc", "academy-boundaryc");
        sql.EnsureSmpIdentity(smp);

        const string userId = "user-sameboundary01";
        const string userName = "same.person";
        sql.CreateIdentityUser(commerceA, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundarya", "commerce-boundarya", userName, "CommerceA1!", userId);
        sql.CreateIdentityUser(commerceB, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundaryb", "commerce-boundaryb", userName, "CommerceB1!", userId);
        sql.CreateIdentityUser(academic, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundaryc", "academy-boundaryc", userName, "Academic1!", userId);
        sql.CreateIdentityUser(smp, TenantSqlDatabase.SmpIdentitySchema, null, null, userName, "Smp1!x", userId);

        Assert.True(sql.VerifyIdentityPassword(commerceA, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundarya", "commerce-boundarya", userName, "CommerceA1!"));
        Assert.False(sql.VerifyIdentityPassword(commerceB, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundaryb", "commerce-boundaryb", userName, "CommerceA1!"));
        Assert.False(sql.VerifyIdentityPassword(academic, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundaryc", "academy-boundaryc", userName, "CommerceA1!"));
        Assert.False(sql.VerifyIdentityPassword(smp, TenantSqlDatabase.SmpIdentitySchema, null, null, userName, "CommerceA1!"));
        Assert.False(sql.VerifyIdentityPassword(commerceA, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundarya", "commerce-boundaryb", userName, "CommerceA1!"));
        Assert.True(sql.VerifyIdentityPassword(commerceB, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundaryb", "commerce-boundaryb", userName, "CommerceB1!"));
        Assert.True(sql.VerifyIdentityPassword(smp, TenantSqlDatabase.SmpIdentitySchema, null, null, userName, "Smp1!x"));
        Assert.False(sql.VerifyIdentityPassword(commerceA, TenantSqlDatabase.TenantIdentitySchema, "tenant-boundarya", "commerce-boundarya", userName, "Smp1!x"));

        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => sql.EnsureTenantIdentity(smp, "tenant-boundarya", "commerce-boundarya")).Code);
        Assert.Equal("identity-boundary", Assert.Throws<OnboardingException>(() => sql.EnsureSmpIdentity(commerceA)).Code);
    }

    public void Dispose()
    {
        new OnboardingStore(_directory).DeleteStore();
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private string Database(string application, string tenantId, string instanceId)
    {
        var name = TenantDatabaseNames.Create(_prefix, application, tenantId, instanceId);
        var sql = Sql;
        sql.CreateIfMissing(name);
        sql.EnsurePlatform(name);
        return name;
    }

    private static string Pay(OnboardingService service, string tenantId, string planId)
    {
        var quote = service.Quote(new QuoteRequest
        {
            TenantId = tenantId,
            ApplicationCode = "commerce",
            PlanId = planId,
            SelectedPluginIds = []
        });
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
