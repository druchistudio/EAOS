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
            var connectionString = connectionBuilder.ConnectionString;
            using var loggerFactory = LoggerFactory.Create(_ => { });
            var runner = new SaaSManagementStartupMigrationRunner(
                connectionString,
                loggerFactory.CreateLogger<SaaSManagementStartupMigrationRunner>(),
                createDatabaseIfMissing: true);

            // Simulate both hosts starting together against the same missing Development database.
            // Database creation and schema migration locks must serialize this without a CREATE DATABASE race.
            var secondRunner = new SaaSManagementStartupMigrationRunner(
                connectionString,
                loggerFactory.CreateLogger<SaaSManagementStartupMigrationRunner>(),
                createDatabaseIfMissing: true);
            await Task.WhenAll(runner.ApplyPendingAsync(), secondRunner.ApplyPendingAsync());

            await using (var masterConnection = new SqlConnection(SaaSManagementConnection.Resolve("master")))
            {
                await masterConnection.OpenAsync();
                await using var command = masterConnection.CreateCommand();
                command.CommandText = "SELECT DB_ID(@databaseName);";
                command.Parameters.AddWithValue("@databaseName", database);
                Assert.NotNull(await command.ExecuteScalarAsync());
            }

            await AssertDatabaseInitializedAsync(connectionString);

            // Repeated startup must not duplicate EF migrations, custom migrations, or triggers.
            await runner.ApplyPendingAsync();
            await AssertDatabaseInitializedAsync(connectionString);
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
                    WHERE [MigrationId] = N'202612300001_AdminExperienceAssetTypeRegistry'
                      AND LEN([Checksum]) = 64
                      AND [Checksum] NOT LIKE '%[^0-9a-f]%'
                    """;
                Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
                command.CommandText = """
                    SELECT COUNT(*)
                    FROM [saas].[AdminExperienceAssetTypeRegistry]
                    WHERE ([AssetTypeKey] = N'AdminTemplate' AND [DisplayName] = N'Admin Template' AND [Segment] = N'admin-templates')
                       OR ([AssetTypeKey] = N'Theme' AND [Segment] = N'themes')
                       OR ([AssetTypeKey] = N'VisualTreatment' AND [Segment] = N'treatments')
                       OR ([AssetTypeKey] = N'Element' AND [Segment] = N'elements')
                       OR ([AssetTypeKey] = N'Block' AND [Segment] = N'blocks')
                       OR ([AssetTypeKey] = N'Section' AND [Segment] = N'sections')
                       OR ([AssetTypeKey] = N'PageTemplate' AND [Segment] = N'page-templates')
                       OR ([AssetTypeKey] = N'WebsiteTemplate' AND [Segment] = N'website-templates');
                    """;
                Assert.Equal(8, Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
                command.CommandText = """
                    SELECT COUNT(*) FROM sys.foreign_keys
                    WHERE [name] = N'FK_AdminExperienceAsset_AssetTypeRegistry';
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
                    WHERE [MigrationId] = N'202612300001_AdminExperienceAssetTypeRegistry'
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
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }

            var mismatch = await Assert.ThrowsAsync<InvalidOperationException>(
                () => runner.ApplyPendingAsync());
            Assert.Contains("checksum mismatch", mismatch.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("202612300001_AdminExperienceAssetTypeRegistry", mismatch.Message, StringComparison.Ordinal);

            await using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM [saas].[__SaaSManagementMigrations] WHERE [MigrationId] = @migrationId;";
                command.Parameters.AddWithValue("@migrationId", efMigrationId);
                Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        finally
        {
            sql.DropIntegrationDatabases(prefix);
        }
    }

    private static async Task AssertDatabaseInitializedAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                (SELECT COUNT(*) FROM [saas].[__SaaSManagementMigrations]),
                (SELECT COUNT(*) FROM [eaos].[SchemaMigration]),
                (SELECT COUNT(*) FROM sys.triggers WHERE [name] IN
                    (N'TR_AppConfigurationHistory_AppendOnly',
                     N'TR_ThemeAudit_AppendOnly',
                     N'TR_ThemeVersion_ImmutablePublished',
                     N'TR_AdminExperienceAudit_AppendOnly',
                     N'TR_AdminExperienceVersion_Immutable'));
            """;
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal(7, reader.GetInt32(1));
        Assert.Equal(5, reader.GetInt32(2));
    }
}
