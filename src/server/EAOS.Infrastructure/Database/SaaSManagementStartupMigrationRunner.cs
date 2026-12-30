using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EAOS.Infrastructure.Database;

/// <summary>
/// Applies versioned SaaS Management database migrations before a host accepts requests.
/// The runner and migration resources are shared by EAOS.Host and EAOS.SaaSManagement.Host.
/// </summary>
public sealed class SaaSManagementStartupMigrationRunner(
    string connectionString,
    ILogger<SaaSManagementStartupMigrationRunner> logger,
    bool createDatabaseIfMissing = false)
{
    private const string HistoryTable = "[eaos].[SchemaMigration]";
    private const string MigrationLockResource = "EAOS:SaaSManagementDB:SchemaMigrations";
    private static readonly Regex GoSeparator = new(@"^\s*GO\s*(?:--.*)?$", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Migration[] Migrations =
    [
        new("202612200001_PluginRegistry", "EAOS.Infrastructure.Migrations.PluginRegistry.sql"),
        new("202612200002_PluginInstallation", "EAOS.Infrastructure.Migrations.PluginInstallation.sql"),
        new("202612200003_PluginVersionManagement", "EAOS.Infrastructure.Migrations.PluginVersionManagement.sql"),
        new("202612200004_PluginActiveVersionBinding", "EAOS.Infrastructure.Migrations.PluginActiveVersionBinding.sql"),
        new("202612210001_PluginReleaseArtifact", "EAOS.Infrastructure.Migrations.PluginReleaseArtifact.sql"),
        new("202612210002_PluginActiveSchemaWatermark", "EAOS.Infrastructure.Migrations.PluginActiveSchemaWatermark.sql"),
        new("202612300001_AdminExperienceAssetTypeRegistry", "EAOS.Infrastructure.Migrations.AdminExperienceAssetTypeRegistry.sql")
    ];

    public async Task ApplyPendingAsync(CancellationToken cancellationToken = default)
    {
        if (createDatabaseIfMissing)
            await EnsureDatabaseExistsAsync(connectionString, logger, cancellationToken);

        // Hold one session-owned application lock across checksum preflight, EF migrations,
        // and custom SQL migrations. This prevents two hosts from racing between preflight
        // and migration application while allowing EF Core to use its own connection.
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await AcquireMigrationLockAsync(connection, cancellationToken);

        try
        {
            await EnsureHistoryTableAsync(connection, cancellationToken);
            await VerifyAppliedChecksumsAsync(connection, cancellationToken);

            // Checksum verification must precede EF migration execution. If an already
            // applied custom migration was modified, fail before any pending EF migration
            // can change the database.
            await using (var dbContext = new SaaSManagementDbContext(SaaSManagementDbContext.CreateOptions(connectionString)))
            {
                logger.LogInformation("Applying pending EF Core SaaS Management migrations.");
                await dbContext.Database.MigrateAsync(cancellationToken);
                logger.LogInformation("EF Core SaaS Management migrations are up to date.");
            }

            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
            try
            {
                foreach (var migration in Migrations)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var sql = ReadEmbeddedSql(migration.ResourceName);
                    var checksum = ComputeChecksum(sql);
                    var existingChecksum = await ReadChecksumAsync(connection, transaction, migration.Id, cancellationToken);
                    if (existingChecksum is not null)
                    {
                        if (!string.Equals(existingChecksum, checksum, StringComparison.Ordinal))
                            throw CreateChecksumMismatch(migration.Id);
                        logger.LogInformation("EAOS database migration {MigrationId} is already applied.", migration.Id);
                        continue;
                    }

                    logger.LogInformation("Applying EAOS database migration {MigrationId}.", migration.Id);
                    foreach (var batch in SplitBatches(sql))
                        await ExecuteAsync(connection, transaction, batch, cancellationToken);

                    await using var record = connection.CreateCommand();
                    record.Transaction = transaction;
                    record.CommandText = $"INSERT INTO {HistoryTable}(MigrationId,Checksum) VALUES(@id,@checksum)";
                    record.Parameters.AddWithValue("@id", migration.Id);
                    record.Parameters.AddWithValue("@checksum", checksum);
                    await record.ExecuteNonQueryAsync(cancellationToken);
                    logger.LogInformation("Applied EAOS database migration {MigrationId}.", migration.Id);
                }

                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
        finally
        {
            await ReleaseMigrationLockAsync(connection);
        }
    }

    private static async Task EnsureDatabaseExistsAsync(
        string targetConnectionString,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var target = new SqlConnectionStringBuilder(targetConnectionString);
        var databaseName = target.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new InvalidOperationException("SaaS Management database creation requires a configured database name.");

        var serverConnection = new SqlConnectionStringBuilder(targetConnectionString)
        {
            InitialCatalog = "master"
        };
        await using var connection = new SqlConnection(serverConnection.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        // Database creation happens before the database-scoped migration lock can be
        // acquired. Serialize this master-database check/create step as both hosts may
        // start concurrently against the same missing Development database.
        var resource = $"EAOS:SaaSManagementDB:Create:{databaseName}";
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = N'Exclusive',
                @LockOwner = N'Session',
                @LockTimeout = 60000,
                @DbPrincipal = N'public';
            IF @lockResult < 0
                THROW 51301, 'Could not acquire the EAOS database creation lock.', 1;

            BEGIN TRY
                IF DB_ID(@databaseName) IS NULL
                BEGIN
                    DECLARE @statement nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@databaseName);
                    EXEC sys.sp_executesql @statement;
                END;
            END TRY
            BEGIN CATCH
                EXEC sys.sp_releaseapplock
                    @Resource = @resource,
                    @LockOwner = N'Session',
                    @DbPrincipal = N'public';
                THROW;
            END CATCH;

            EXEC sys.sp_releaseapplock
                @Resource = @resource,
                @LockOwner = N'Session',
                @DbPrincipal = N'public';
            """;
        command.Parameters.AddWithValue("@resource", resource);
        command.Parameters.AddWithValue("@databaseName", databaseName);
        command.CommandTimeout = 120;
        await command.ExecuteNonQueryAsync(cancellationToken);
        logger.LogInformation("SaaS Management database {DatabaseName} exists and is ready.", databaseName);
    }

    private static async Task AcquireMigrationLockAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = @resource,
                @LockMode = N'Exclusive',
                @LockOwner = N'Session',
                @LockTimeout = 60000;
            IF @result < 0 THROW 51300, 'Could not acquire the EAOS schema migration lock.', 1;
            """;
        command.Parameters.AddWithValue("@resource", MigrationLockResource);
        command.CommandTimeout = 70;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ReleaseMigrationLockAsync(SqlConnection connection)
    {
        if (connection.State != System.Data.ConnectionState.Open)
            return;

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                DECLARE @result int;
                EXEC @result = sys.sp_releaseapplock
                    @Resource = @resource,
                    @LockOwner = N'Session';
                """;
            command.Parameters.AddWithValue("@resource", MigrationLockResource);
            await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
        catch
        {
            // Closing the SQL connection releases any remaining session-owned application lock.
        }
    }

    private static async Task EnsureHistoryTableAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            IF SCHEMA_ID(N'eaos') IS NULL EXEC(N'CREATE SCHEMA eaos AUTHORIZATION dbo');
            IF OBJECT_ID(N'eaos.SchemaMigration', N'U') IS NULL
            BEGIN
                CREATE TABLE eaos.SchemaMigration
                (
                    MigrationId nvarchar(200) NOT NULL CONSTRAINT PK_eaos_SchemaMigration PRIMARY KEY,
                    Checksum char(64) NOT NULL,
                    AppliedAt datetime2(7) NOT NULL CONSTRAINT DF_eaos_SchemaMigration_AppliedAt DEFAULT SYSUTCDATETIME()
                );
            END;
            """;
        command.CommandTimeout = 180;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task VerifyAppliedChecksumsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        foreach (var migration in Migrations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var existingChecksum = await ReadChecksumAsync(connection, migration.Id, cancellationToken);
            if (existingChecksum is null)
                continue;

            var expectedChecksum = ComputeChecksum(ReadEmbeddedSql(migration.ResourceName));
            if (!string.Equals(existingChecksum, expectedChecksum, StringComparison.Ordinal))
                throw CreateChecksumMismatch(migration.Id);

            logger.LogInformation("EAOS database migration {MigrationId} checksum preflight passed.", migration.Id);
        }
    }

    private static InvalidOperationException CreateChecksumMismatch(string migrationId) =>
        new($"Applied EAOS migration '{migrationId}' has a checksum mismatch. Refusing to continue.");

    private static string ComputeChecksum(string sql) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))).ToLowerInvariant();

    private static async Task<string?> ReadChecksumAsync(SqlConnection connection, string migrationId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT Checksum FROM {HistoryTable} WHERE MigrationId=@id";
        command.Parameters.AddWithValue("@id", migrationId);
        return (string?)await command.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task<string?> ReadChecksumAsync(SqlConnection connection, SqlTransaction transaction,
        string migrationId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT Checksum FROM {HistoryTable} WHERE MigrationId=@id";
        command.Parameters.AddWithValue("@id", migrationId);
        return (string?)await command.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sql)) return;
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.CommandTimeout = 180;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static IEnumerable<string> SplitBatches(string sql) =>
        GoSeparator.Split(sql).Where(batch => !string.IsNullOrWhiteSpace(batch));

    private static string ReadEmbeddedSql(string resourceName)
    {
        using var stream = typeof(SaaSManagementStartupMigrationRunner).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Required embedded EAOS migration resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private sealed record Migration(string Id, string ResourceName);
}
