using EAOS.DruChi.Studio.Persistence;
using EAOS.Host.PlatformFoundation;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

public sealed class IntegrationTestDatabaseLifecycleTests
{
    [Fact]
    public void Parallel_smp_identity_initialization_does_not_lose_the_recovery_token_index()
    {
        var prefix = IntegrationTestDatabases.NewPrefix();
        var database = prefix + "Control";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = prefix, SmpIdentityDatabase = database });
        sql.CreateIfMissing(database);
        try
        {
            Parallel.For(0, 8, _ => sql.EnsureSmpIdentity(database));
            Assert.True(sql.ObjectExists(database, TenantSqlDatabase.SmpIdentitySchema, "RecoveryToken"));
            Assert.True(sql.ObjectExists(database, TenantSqlDatabase.SmpIdentitySchema, "AuthenticationSession"));
        }
        finally
        {
            sql.DropIntegrationDatabases(prefix);
        }

        Assert.False(sql.Exists(database));
    }

    [Fact]
    public void Studio_tenant_schema_initialization_is_idempotent_and_stays_in_tenant_database()
    {
        var prefix = IntegrationTestDatabases.NewPrefix();
        var database = prefix + "_commerce_tenant" + Guid.NewGuid().ToString("N")[..8]
            + "_commerce" + Guid.NewGuid().ToString("N")[..8];
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = prefix });
        sql.CreateIfMissing(database);
        try
        {
            using (var connection = sql.OpenTenant(database))
                Assert.False(StudioTenantMigrationRunner.IsCurrent(connection));
            var applied = 0;
            Parallel.For(0, 6, _ =>
            {
                using var connection = sql.OpenTenant(database);
                Interlocked.Add(ref applied, StudioTenantMigrationRunner.ApplyPending(connection));
            });
            Assert.Equal(1, applied);
            using (var connection = sql.OpenTenant(database))
                Assert.True(StudioTenantMigrationRunner.IsCurrent(connection));
            using (var connection = sql.OpenTenant(database))
                Assert.Equal(0, StudioTenantMigrationRunner.ApplyPending(connection));

            Assert.True(sql.ObjectExists(database, "studio", "Website"));
            Assert.True(sql.ObjectExists(database, "studio", "WebsitePage"));
            Assert.True(sql.ObjectExists(database, "studio", "WebsiteSection"));
            Assert.True(sql.ObjectExists(database, "studio", "ContentRevision"));
            Assert.True(sql.ObjectExists(database, "studio", "PublishedWebsiteSnapshot"));
            Assert.True(sql.ObjectExists(database, "studio", "SchemaVersion"));
            Assert.False(sql.ObjectExists(database, "control", "Website"));
            using var verify = sql.OpenTenant(database);
            using var command = verify.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM [studio].[SchemaVersion] WHERE [Version] = 1";
            Assert.Equal(1, Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture));
            command.CommandText = "SELECT COUNT(*) FROM [studio].[SchemaMigration] WHERE [MigrationId] = N'202612220001_InitialStudioTenantSchema'";
            Assert.Equal(1, Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture));
            command.CommandText = "UPDATE [studio].[SchemaMigration] SET [Checksum] = REPLICATE('0', 64) WHERE [MigrationId] = N'202612220001_InitialStudioTenantSchema'";
            command.ExecuteNonQuery();
            using var mismatch = sql.OpenTenant(database);
            var checksumError = Assert.Throws<InvalidOperationException>(() => StudioTenantMigrationRunner.ApplyPending(mismatch));
            Assert.Contains("checksum mismatch", checksumError.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            sql.DropIntegrationDatabases(prefix);
        }
    }

    [Fact]
    public void Cleanup_still_drops_the_database_when_the_test_body_fails()
    {
        var prefix = IntegrationTestDatabases.NewPrefix();
        var database = prefix + "_commerce_tenantdeadbeef_commercecafebabe";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = prefix });
        try
        {
            try
            {
                sql.CreateIfMissing(database);
                Assert.True(sql.Exists(database));
                throw new InvalidOperationException("simulated failure");
            }
            finally
            {
                sql.DropIntegrationDatabases(prefix);
            }
        }
        catch (InvalidOperationException error) when (error.Message == "simulated failure")
        {
        }

        Assert.False(sql.Exists(database));
    }

    [Fact]
    public void A_run_cannot_drop_another_runs_prefix_or_a_protected_name()
    {
        var otherRun = IntegrationTestDatabases.RunId == "000000" ? "000001" : "000000";
        var foreign = "EAOSIT" + otherRun + "abcdef12";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() });
        var refused = Assert.Throws<InvalidOperationException>(() => sql.DropIntegrationDatabases(foreign));
        Assert.Contains("current integration-test run", refused.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => sql.DropIntegrationDatabases("EAOSIT"));
        Assert.Throws<InvalidOperationException>(() => sql.DropOwnedIntegrationDatabase("EAOS_commerce_tenant1de32389_commerce186bd46b"));
        Assert.Throws<InvalidOperationException>(() => sql.DropOwnedIntegrationDatabase("SaaSManagementDB"));
    }

    [Fact]
    public void Reset_refuses_a_customer_database_without_opening_it()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = "localhost",
            InitialCatalog = "EAOS_commerce_tenant1de32389_commerce186bd46b",
            IntegratedSecurity = true
        };
        var database = new ControlPlaneDatabase(builder.ConnectionString);
        var error = Assert.Throws<InvalidOperationException>(() => database.ResetDevelopmentStore("store", "RESET-DEVELOPMENT-CONTROL-PLANE", Path.Combine(Path.GetTempPath(), "eaos-reset-refused.json")));
        Assert.Contains("Refusing to reset", error.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => CatalogueDatabase.IsolateControlDatabase("SaaSManagementDB"));
        Assert.Throws<ArgumentException>(() => CatalogueDatabase.IsolateControlDatabase("EAOS_academy_tenant81c77fcd_academyf7b20fe0"));
    }

    [Fact]
    public void Stale_cleanup_drops_only_an_abandoned_owned_database()
    {
        var prefix = IntegrationTestDatabases.NewPrefix();
        var abandoned = prefix + "_commerce_tenantabandoned_commerceabandoned";
        var active = prefix + "_commerce_tenantstillhere_commercestillhere";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = prefix });
        sql.CreateIfMissing(abandoned);
        sql.CreateIfMissing(active);
        try
        {
            RewritePid(sql, abandoned, "2147483646");
            var withinLease = StaleIntegrationTestCleanup.Execute(dryRun: true, lease: TimeSpan.FromHours(2));
            Assert.Contains(withinLease, decision => decision.DatabaseName == abandoned && decision.Outcome == "preserved" && decision.Reason == "within-lease");
            Assert.DoesNotContain(withinLease, decision => decision.DatabaseName is "SaaSManagementDB" || decision.DatabaseName.StartsWith("EAOS_commerce_", StringComparison.Ordinal) || decision.DatabaseName.StartsWith("EAOS_academy_", StringComparison.Ordinal));

            var preview = StaleIntegrationTestCleanup.Execute(dryRun: true, lease: TimeSpan.Zero);
            Assert.Contains(preview, decision => decision.DatabaseName == abandoned && decision.Outcome == "would-drop");
            Assert.Contains(preview, decision => decision.DatabaseName == active && decision.Outcome == "preserved" && decision.Reason == "active-process");
            Assert.True(sql.Exists(abandoned));

            var executed = StaleIntegrationTestCleanup.Execute(dryRun: false, lease: TimeSpan.Zero);
            Assert.Contains(executed, decision => decision.DatabaseName == abandoned && decision.Outcome == "dropped");
            Assert.False(sql.Exists(abandoned));
            Assert.True(sql.Exists(active));

            var again = StaleIntegrationTestCleanup.Execute(dryRun: false, lease: TimeSpan.Zero);
            Assert.DoesNotContain(again, decision => decision.DatabaseName == abandoned);
            Assert.True(sql.Exists(active));
        }
        finally
        {
            if (sql.Exists(abandoned))
                RewritePid(sql, abandoned, Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            sql.DropIntegrationDatabases(prefix);
        }
    }

    private static void RewritePid(TenantSqlDatabase sql, string databaseName, string pid)
    {
        using var connection = new SqlConnection(SaaSManagementConnection(databaseName));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "EXEC sys.sp_updateextendedproperty @name = N'EAOS_TestPid', @value = @value";
        command.Parameters.Add(new SqlParameter("@value", pid));
        command.ExecuteNonQuery();
        Assert.True(sql.Exists(databaseName));
    }

    private static string SaaSManagementConnection(string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(EAOS.Infrastructure.AppConfiguration.SaaSManagementConnection.Resolve("master"))
        {
            InitialCatalog = databaseName
        };
        return builder.ConnectionString;
    }
}
