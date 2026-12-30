using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EAOS.SaaSManagement.ApiTests;

public sealed class ApiSqlFixture : IAsyncLifetime
{
    public const string DatabaseName = "SaaSManagementDB_DEV002_ApiTests";
    private static readonly HashSet<string> AllowedTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "AppConfiguration",
        "AppConfigurationHistory",
        "ThemeDefinition",
        "ThemeVersion",
        "ThemeAssignment",
        "ThemeAudit",
        "AdminExperienceAsset",
        "AdminExperienceVersion",
        "AdminExperienceApplicationPolicy",
        "AdminExperienceAudit",
        "__SaaSManagementMigrations"
    };

    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        var master = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve("master"));
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        var isCiSqlServer = string.Equals(Environment.GetEnvironmentVariable("EAOS_CI_SQLSERVER"), "true", StringComparison.OrdinalIgnoreCase)
            && string.Equals(connection.DataSource, "127.0.0.1,1433", StringComparison.OrdinalIgnoreCase);
        if (!connection.DataSource.Contains("SQLEXPRESS2019", StringComparison.OrdinalIgnoreCase) && !isCiSqlServer)
            throw new InvalidOperationException($"Refusing to use unexpected SQL Server target '{connection.DataSource}'.");
        var edition = await Scalar(connection, "SELECT CAST(SERVERPROPERTY('Edition') AS nvarchar(128))");
        var approvedEdition = edition is not null
            && (edition.Contains("Express", StringComparison.OrdinalIgnoreCase)
                || (isCiSqlServer && edition.Contains("Developer", StringComparison.OrdinalIgnoreCase)));
        if (!approvedEdition)
            throw new InvalidOperationException($"SQL Server Express was not confirmed. Edition: '{edition}'.");

        ConnectionString = SaaSManagementConnection.Resolve(DatabaseName);
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, ConnectionString);
        await using (var create = connection.CreateCommand())
        {
            create.CommandTimeout = 60;
            create.CommandText = """
                IF DB_ID(@name) IS NULL
                BEGIN
                    DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                    EXEC(@sql);
                END
                """;
            create.Parameters.AddWithValue("@name", DatabaseName);
            await create.ExecuteNonQueryAsync();
        }
        var exists = await Scalar(connection, "SELECT CASE WHEN DB_ID(@name) IS NULL THEN N'0' ELSE N'1' END", ("@name", DatabaseName));
        if (exists == "1")
            await EnsureOnlyAppConfigurationTablesAsync();

        await using var db = new SaaSManagementDbContext(SaaSManagementDbContext.CreateOptions(ConnectionString));
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await DropFixtureDatabaseAsync();
        var current = Environment.GetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable);
        if (!string.IsNullOrEmpty(current) && current.Contains(DatabaseName, StringComparison.Ordinal))
            Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, null);
    }

    private async Task DropFixtureDatabaseAsync()
    {
        if (DatabaseName is not "SaaSManagementDB_DEV002_ApiTests")
            throw new InvalidOperationException("Refusing to drop a database outside the DEV002 API fixture.");
        SqlConnection.ClearAllPools();
        var master = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve("master"));
        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        var sessions = await Scalar(connection, "SELECT CONVERT(nvarchar(20), COUNT(*)) FROM sys.dm_exec_sessions WHERE database_id = DB_ID(@name) AND session_id <> @@SPID", ("@name", DatabaseName));
        if (sessions != "0")
        {
            Console.WriteLine($"EAOS test database preserved: {DatabaseName} reason=active-connection");
            return;
        }

        await using var drop = connection.CreateCommand();
        drop.CommandTimeout = 60;
        drop.CommandText = "IF DB_ID(@name) IS NOT NULL DROP DATABASE [SaaSManagementDB_DEV002_ApiTests]";
        drop.Parameters.AddWithValue("@name", DatabaseName);
        await drop.ExecuteNonQueryAsync();
        Console.WriteLine($"EAOS test database dropped: {DatabaseName}");
    }

    public SaaSManagementDbContext CreateDb() => new(SaaSManagementDbContext.CreateOptions(ConnectionString));

    private async Task EnsureOnlyAppConfigurationTablesAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        var names = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT t.name FROM sys.tables t WHERE t.is_ms_shipped = 0";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            names.Add(reader.GetString(0));
        var unexpected = names.Where(name => !AllowedTables.Contains(name)).ToArray();
        if (unexpected.Length > 0)
            throw new InvalidOperationException("API test database contains unexpected tables: " + string.Join(", ", unexpected));
    }

    private static async Task<string?> Scalar(SqlConnection connection, string sql, params (string Name, string Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? null : Convert.ToString(result);
    }
}

[CollectionDefinition("SaaSApi")]
public sealed class SaaSApiCollection : ICollectionFixture<ApiSqlFixture>;
