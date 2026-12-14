using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Records which integration-test run created an EAOSIT database.
/// Production startup does not set the run variable, so customer databases are never marked or selected.
/// </summary>
internal static class IntegrationTestOwnership
{
    internal const string RunVariable = "EAOS_INTEGRATION_TEST_RUN";
    internal const string RunProperty = "EAOS_TestRunId";
    internal const string PidProperty = "EAOS_TestPid";
    internal const string StartedProperty = "EAOS_TestStartedUtc";

    private static readonly Regex RunPattern = new("^[0-9a-f]{6}$", RegexOptions.CultureInvariant);
    private static readonly Regex ClassPrefixPattern = new("^EAOSIT[0-9a-f]{14}$", RegexOptions.CultureInvariant);
    private static readonly Regex ControlPattern = new("^EAOSIT[0-9a-f]{14}Control$", RegexOptions.CultureInvariant);
    private static readonly Regex DedicatedPattern = new("^EAOSIT[0-9a-f]{14}(Control|Catalogue|Models)$", RegexOptions.CultureInvariant);
    private static readonly ConcurrentDictionary<string, byte> Registered = new(StringComparer.Ordinal);

    internal static Action<string> WriteLine { get; set; } = static message => Console.WriteLine(message);

    internal static string? CurrentRunId()
    {
        var runId = Environment.GetEnvironmentVariable(RunVariable);
        return runId is not null && RunPattern.IsMatch(runId) ? runId : null;
    }

    internal static bool IsProtected(string databaseName) =>
        databaseName.Equals("SaaSManagementDB", StringComparison.OrdinalIgnoreCase)
        || databaseName.StartsWith("EAOS_commerce_", StringComparison.OrdinalIgnoreCase)
        || databaseName.StartsWith("EAOS_academy_", StringComparison.OrdinalIgnoreCase);

    internal static bool IsClassPrefix(string namePrefix) => ClassPrefixPattern.IsMatch(namePrefix);

    internal static bool IsCurrentRunPrefix(string namePrefix)
    {
        var runId = CurrentRunId();
        return runId is not null && IsClassPrefix(namePrefix) && namePrefix.StartsWith("EAOSIT" + runId, StringComparison.Ordinal);
    }

    internal static bool IsDedicatedCatalog(string databaseName) => DedicatedPattern.IsMatch(databaseName);

    internal static bool IsControlCatalog(string databaseName) => ControlPattern.IsMatch(databaseName);

    internal static bool IsCurrentRunName(string databaseName)
    {
        var runId = CurrentRunId();
        return runId is not null
            && databaseName.StartsWith("EAOSIT" + runId, StringComparison.Ordinal)
            && !IsProtected(databaseName);
    }

    internal static void RequireControlCatalog(string databaseName)
    {
        if (IsProtected(databaseName) || !IsControlCatalog(databaseName))
            throw new ArgumentException("Refusing to isolate a database that is not an integration-test control plane.", nameof(databaseName));
    }

    internal static void RequireDedicatedCatalog(string databaseName)
    {
        if (IsProtected(databaseName) || !IsDedicatedCatalog(databaseName))
            throw new ArgumentException("Refusing to create a database that is not an isolated integration-test catalog.", nameof(databaseName));
    }

    internal static IReadOnlyCollection<string> RegisteredNames() => Registered.Keys.ToArray();

    internal static void Forget(string databaseName) => Registered.TryRemove(databaseName, out _);

    internal static void Note(string connectionString, string databaseName)
    {
        var runId = CurrentRunId();
        if (runId is null || !databaseName.StartsWith("EAOSIT" + runId, StringComparison.Ordinal))
            return;
        if (IsProtected(databaseName))
            throw new InvalidOperationException("Refusing to mark a protected database as an integration-test database.");
        TenantDatabaseNames.ValidateDatabase(databaseName);
        var pid = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var started = DateTimeOffset.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        WriteProperty(connection, RunProperty, runId);
        WriteProperty(connection, PidProperty, pid);
        WriteProperty(connection, StartedProperty, started);
        Registered[databaseName] = 1;
        WriteLine($"EAOS test database created: {databaseName} run={runId} pid={pid}");
    }

    internal static bool TryRead(string connectionString, out string runId, out int pid, out DateTimeOffset started)
    {
        runId = "";
        pid = 0;
        started = default;
        SqlConnection connection;
        try
        {
            connection = new SqlConnection(connectionString);
            connection.Open();
        }
        catch (SqlException)
        {
            return false;
        }

        using (connection)
        {
            try
            {
                var run = ReadProperty(connection, RunProperty);
                var process = ReadProperty(connection, PidProperty);
                var when = ReadProperty(connection, StartedProperty);
                if (run is null || !RunPattern.IsMatch(run) || process is null || when is null)
                    return false;
                if (!int.TryParse(process, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out pid))
                    return false;
                if (!DateTimeOffset.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out started))
                    return false;
                runId = run;
                return true;
            }
            catch (SqlException)
            {
                return false;
            }
        }
    }

    private static void WriteProperty(SqlConnection connection, string name, string value)
    {
        using var command = connection.CreateCommand();
        command.CommandTimeout = 30;
        command.CommandText = """
            IF EXISTS (SELECT 1 FROM sys.extended_properties WHERE class = 0 AND name = @name)
                EXEC sys.sp_updateextendedproperty @name = @name, @value = @value;
            ELSE
                EXEC sys.sp_addextendedproperty @name = @name, @value = @value;
            """;
        command.Parameters.Add(new SqlParameter("@name", name));
        command.Parameters.Add(new SqlParameter("@value", value));
        command.ExecuteNonQuery();
    }

    private static string? ReadProperty(SqlConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandTimeout = 30;
        command.CommandText = "SELECT CONVERT(nvarchar(128), value) FROM sys.extended_properties WHERE class = 0 AND name = @name";
        command.Parameters.Add(new SqlParameter("@name", name));
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : Convert.ToString(value);
    }
}
