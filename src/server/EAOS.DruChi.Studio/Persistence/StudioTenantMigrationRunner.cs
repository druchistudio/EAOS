using System.Data;
using System.Data.Common;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace EAOS.DruChi.Studio.Persistence;

/// <summary>
/// Applies immutable, checksum-verified Studio schema migrations to one tenant
/// application database. The caller is responsible for resolving the tenant DB.
/// </summary>
public static class StudioTenantMigrationRunner
{
    private const string HistoryTable = "[studio].[SchemaMigration]";
    private static readonly Migration[] Migrations =
    [
        new("202612220001_InitialStudioTenantSchema", "EAOS.DruChi.Studio.Migrations.202612220001_InitialStudioTenantSchema.sql")
    ];

    public static int ApplyPending(DbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        if (connection.State != ConnectionState.Open)
            throw new InvalidOperationException("The tenant database connection must be open.");

        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        try
        {
            using (var lockCommand = connection.CreateCommand())
            {
                lockCommand.Transaction = transaction;
                lockCommand.CommandText = """
                    DECLARE @result int;
                    EXEC @result = sys.sp_getapplock
                        @Resource = N'EAOS:DruChiStudio:TenantSchemaMigrations',
                        @LockMode = N'Exclusive',
                        @LockOwner = N'Transaction',
                        @LockTimeout = 60000;
                    IF @result < 0
                        THROW 51400, 'Could not acquire the DruChi Studio tenant migration lock.', 1;
                    """;
                lockCommand.CommandTimeout = 70;
                lockCommand.ExecuteNonQuery();
            }

            using (var history = connection.CreateCommand())
            {
                history.Transaction = transaction;
                history.CommandText = """
                    IF SCHEMA_ID(N'studio') IS NULL EXEC(N'CREATE SCHEMA [studio]');
                    IF OBJECT_ID(N'[studio].[SchemaMigration]', N'U') IS NULL
                    BEGIN
                        CREATE TABLE [studio].[SchemaMigration] (
                            [MigrationId] nvarchar(200) NOT NULL CONSTRAINT [PK_studio_SchemaMigration] PRIMARY KEY,
                            [Checksum] char(64) NOT NULL,
                            [AppliedAtUtc] datetimeoffset NOT NULL CONSTRAINT [DF_studio_SchemaMigration_AppliedAtUtc] DEFAULT SYSUTCDATETIME()
                        );
                    END;
                    """;
                history.ExecuteNonQuery();
            }

            var applied = 0;
            foreach (var migration in Migrations)
            {
                var sql = ReadEmbeddedSql(migration.ResourceName);
                var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql))).ToLowerInvariant();
                var existingChecksum = ReadChecksum(connection, transaction, migration.Id);
                if (existingChecksum is not null)
                {
                    if (!string.Equals(existingChecksum, checksum, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Applied Studio tenant migration '{migration.Id}' has a checksum mismatch. Refusing to continue.");
                    continue;
                }

                using (var command = connection.CreateCommand())
                {
                    command.Transaction = transaction;
                    command.CommandTimeout = 180;
                    command.CommandText = sql;
                    command.ExecuteNonQuery();
                }

                using (var record = connection.CreateCommand())
                {
                    record.Transaction = transaction;
                    record.CommandText = $"INSERT INTO {HistoryTable} ([MigrationId], [Checksum]) VALUES (@id, @checksum);";
                    Add(record, "@id", migration.Id);
                    Add(record, "@checksum", checksum);
                    record.ExecuteNonQuery();
                }
                applied++;
            }

            transaction.Commit();
            return applied;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public static bool IsCurrent(DbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        if (connection.State != ConnectionState.Open)
            throw new InvalidOperationException("The tenant database connection must be open.");
        using (var exists = connection.CreateCommand())
        {
            exists.CommandText = "SELECT OBJECT_ID(N'[studio].[SchemaMigration]', N'U');";
            if (exists.ExecuteScalar() is null or DBNull) return false;
        }
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT CASE WHEN EXISTS (SELECT 1 FROM [studio].[SchemaMigration] WHERE [MigrationId] = @id) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END;";
        Add(command, "@id", Migrations[^1].Id);
        return Convert.ToBoolean(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string? ReadChecksum(DbConnection connection, DbTransaction transaction, string migrationId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT [Checksum] FROM {HistoryTable} WHERE [MigrationId] = @id;";
        Add(command, "@id", migrationId);
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string ReadEmbeddedSql(string resourceName)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Required Studio tenant migration resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private sealed record Migration(string Id, string ResourceName);
}
