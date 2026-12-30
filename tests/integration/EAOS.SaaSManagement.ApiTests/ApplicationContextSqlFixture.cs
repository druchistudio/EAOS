using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.SaaSManagement.ApiTests;

/// <summary>
/// Isolated catalogue for tenant-host application-context tests.
/// Creates and drops only SaaSManagementDB_DEV002_AppContextTests.
/// </summary>
public sealed class ApplicationContextSqlFixture : IAsyncLifetime
{
    public const string DatabaseName = "SaaSManagementDB_DEV002_AppContextTests";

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
        var catalog = new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;
        if (string.Equals(catalog, "SaaSManagementDB", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(catalog, DatabaseName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Application-context tests refuse the owner SaaSManagementDB catalogue.");
        }

        await using var create = connection.CreateCommand();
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

        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, ConnectionString);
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
        if (DatabaseName is not "SaaSManagementDB_DEV002_AppContextTests")
            throw new InvalidOperationException("Refusing to drop a database outside the application-context fixture.");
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
        drop.CommandText = "IF DB_ID(@name) IS NOT NULL DROP DATABASE [SaaSManagementDB_DEV002_AppContextTests]";
        drop.Parameters.AddWithValue("@name", DatabaseName);
        await drop.ExecuteNonQueryAsync();
        Console.WriteLine($"EAOS test database dropped: {DatabaseName}");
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

[CollectionDefinition("ApplicationContext")]
public sealed class ApplicationContextCollection : ICollectionFixture<ApplicationContextSqlFixture>;
