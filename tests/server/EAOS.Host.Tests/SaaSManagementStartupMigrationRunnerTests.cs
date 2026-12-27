using EAOS.Host.PlatformFoundation;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace EAOS.Host.Tests;

[Trait("Category", "SqlIntegration")]
public sealed class SaaSManagementStartupMigrationRunnerTests
{
    [Fact]
    public async Task Development_startup_runner_creates_a_missing_database_before_migrating()
    {
        if (string.Equals(
                Environment.GetEnvironmentVariable("EAOS_SKIP_SQL_INTEGRATION_TEST_BOOTSTRAP"),
                "true",
                StringComparison.OrdinalIgnoreCase))
            return;

        var prefix = IntegrationTestDatabases.NewPrefix();
        var database = prefix + "Control";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions
        {
            NamePrefix = prefix,
            SmpIdentityDatabase = database
        });

        try
        {
            var connectionBuilder = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve("master"))
            {
                InitialCatalog = database
            };
            using var loggerFactory = LoggerFactory.Create(_ => { });
            var runner = new SaaSManagementStartupMigrationRunner(
                connectionBuilder.ConnectionString,
                loggerFactory.CreateLogger<SaaSManagementStartupMigrationRunner>(),
                createDatabaseIfMissing: true);

            await runner.ApplyPendingAsync();

            await using var connection = new SqlConnection(SaaSManagementConnection.Resolve("master"));
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_ID(@databaseName);";
            command.Parameters.AddWithValue("@databaseName", database);
            Assert.NotNull(await command.ExecuteScalarAsync());

            // Repeated startup must remain safe after the database and schema exist.
            await runner.ApplyPendingAsync();
        }
        finally
        {
            sql.DropIntegrationDatabases(prefix);
        }
    }

    [Fact]
    public async Task Startup_runner_records_checksums_skips_matching_migrations_and_rejects_mismatch()
    {
        if (string.Equals(
                Environment.GetEnvironmentVariable("EAOS_SKIP_SQL_INTEGRATION_TEST_BOOTSTRAP"),
                "true",
                StringComparison.OrdinalIgnoreCase))
            return;

        var prefix = IntegrationTestDatabases.NewPrefix();
        var database = prefix + "Control";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions
        {
            NamePrefix = prefix,
            SmpIdentityDatabase = database
        });

        sql.CreateIfMissing(database);

        try
        {
            var connectionBuilder = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve("master"))
            {
                InitialCatalog = database
            };
            var connectionString = connectionBuilder.ConnectionString;

            using var loggerFactory = LoggerFactory.Create(_ => { });
            var runner = new SaaSManagementStartupMigrationRunner(
                connectionString,
                loggerFactory.CreateLogger<SaaSManagementStartupMigrationRunner>());

            // First startup applies EF Core migrations, then the embedded SQL migrations.
            await runner.ApplyPendingAsync();

            await using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    SELECT COUNT(*)
                    FROM [eaos].[SchemaMigration]
                    WHERE [MigrationId] = N'202612240001_StudioElementsCatalogueTypes'
                      AND LEN([Checksum]) = 64
                      AND [Checksum] NOT LIKE '%[^0-9a-f]%'
                    """;
                Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
            }

            // A subsequent startup must accept the recorded checksum and skip the script.
            await runner.ApplyPendingAsync();

            // Corrupt the recorded checksum to prove that startup fails closed.
            await using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    UPDATE [eaos].[SchemaMigration]
                    SET [Checksum] = REPLICATE('0', 64)
                    WHERE [MigrationId] = N'202612240001_StudioElementsCatalogueTypes'
                    """;
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }

            // Remove the currently applied EF migration row. The custom-migration
            // checksum preflight must fail before EF is allowed to reapply it.
            string efMigrationId;
            await using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
<<<<<<< HEAD
                command.CommandText = "SELECT TOP (1) [MigrationId] FROM [saas].[__SaaSManagementMigrations] ORDER BY [MigrationId];";
                efMigrationId = (string?)await command.ExecuteScalarAsync()
                    ?? throw new InvalidOperationException("The startup runner did not record an EF Core migration.");
            }

            await using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM [saas].[__SaaSManagementMigrations] WHERE [MigrationId] = @migrationId;";
                command.Parameters.AddWithValue("@migrationId", efMigrationId);
=======
                command.CommandText = """
                    DELETE FROM [saas].[__SaaSManagementMigrations]
                    WHERE [MigrationId] LIKE N'%[_]InitialSaaSManagement'
                    """;
>>>>>>> 45def71 (EAOS-DruChi-Studio-Elements-Library-Stage-2)
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }

            var mismatch = await Assert.ThrowsAsync<InvalidOperationException>(
                () => runner.ApplyPendingAsync());
            Assert.Contains("checksum mismatch", mismatch.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("202612240001_StudioElementsCatalogueTypes", mismatch.Message, StringComparison.Ordinal);

            await using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
<<<<<<< HEAD
                command.CommandText = "SELECT COUNT(*) FROM [saas].[__SaaSManagementMigrations] WHERE [MigrationId] = @migrationId;";
                command.Parameters.AddWithValue("@migrationId", efMigrationId);
=======
                command.CommandText = """
                    SELECT COUNT(*)
                    FROM [saas].[__SaaSManagementMigrations]
                    WHERE [MigrationId] LIKE N'%[_]InitialSaaSManagement'
                    """;
>>>>>>> 45def71 (EAOS-DruChi-Studio-Elements-Library-Stage-2)
                Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        finally
        {
            sql.DropIntegrationDatabases(prefix);
        }
    }
}
