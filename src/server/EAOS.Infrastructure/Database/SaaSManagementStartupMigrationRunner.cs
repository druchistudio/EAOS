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
    ILogger<SaaSManagementStartupMigrationRunner> logger)
{
    private const string HistoryTable = "[eaos].[SchemaMigration]";
    private static readonly Regex GoSeparator = new(@"^\s*GO\s*(?:--.*)?$", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private static readonly Migration[] Migrations =
    [
        new("202612200001_PluginRegistry", "EAOS.Infrastructure.Migrations.PluginRegistry.sql"),
        new("202612200002_PluginInstallation", "EAOS.Infrastructure.Migrations.PluginInstallation.sql"),
        new("202612200003_PluginVersionManagement", "EAOS.Infrastructure.Migrations.PluginVersionManagement.sql"),
        new("202612200004_PluginActiveVersionBinding", "EAOS.Infrastructure.Migrations.PluginActiveVersionBinding.sql"),
        new("202612210001_PluginReleaseArtifact", "EAOS.Infrastructure.Migrations.PluginReleaseArtifact.sql"),
        new("202612210002_PluginActiveSchemaWatermark", "EAOS.Infrastructure.Migrations.PluginActiveSchemaWatermark.sql"),
        new("202612240001_StudioElementsCatalogueTypes", "EAOS.Infrastructure.Migrations.StudioElementsCatalogueTypes.sql")
    ];

    public async Task ApplyPendingAsync(CancellationToken cancellationToken = default)
    {
        // The SQL patch migrations extend the SaaS Management schema. Ensure the
        // EF-owned base schema exists first; otherwise the first additive script
        // would run against a database that has never applied InitialEaosCore.
        await using (var dbContext = new SaaSManagementDbContext(SaaSManagementDbContext.CreateOptions(connectionString)))
        {
            logger.LogInformation("Applying pending EF Core SaaS Management migrations.");
            await dbContext.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("EF Core SaaS Management migrations are up to date.");
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            await using (var lockCommand = connection.CreateCommand())
            {
                lockCommand.Transaction = transaction;
                lockCommand.CommandText = """
                    DECLARE @result int;
                    EXEC @result = sys.sp_getapplock
                        @Resource = N'EAOS:SaaSManagementDB:SchemaMigrations',
                        @LockMode = N'Exclusive',
                        @LockOwner = N'Transaction',
                        @LockTimeout = 60000;
                    IF @result < 0 THROW 51300, 'Could not acquire the EAOS schema migration lock.', 1;
                    """;
                lockCommand.CommandTimeout = 70;
                await lockCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await ExecuteAsync(connection, transaction, """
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
                """, cancellationToken);

            foreach (var migration in Migrations)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sql = ReadEmbeddedSql(migration.ResourceName);
                var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))).ToLowerInvariant();
                var existingChecksum = await ReadChecksumAsync(connection, transaction, migration.Id, cancellationToken);
                if (existingChecksum is not null)
                {
                    if (!string.Equals(existingChecksum, checksum, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Applied EAOS migration '{migration.Id}' has a checksum mismatch. Refusing to continue.");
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
