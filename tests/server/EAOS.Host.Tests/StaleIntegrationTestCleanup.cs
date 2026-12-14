using System.Diagnostics;
using System.Text.RegularExpressions;
using EAOS.Host.PlatformFoundation;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

internal sealed record StaleCleanupDecision(string DatabaseName, string Outcome, string Reason);

/// <summary>
/// Explicit cleanup for integration-test databases left by a dead test process.
/// Dry-run is the default. Application host startup does not call this type.
/// </summary>
internal static class StaleIntegrationTestCleanup
{
    internal static readonly TimeSpan DefaultLease = TimeSpan.FromHours(2);

    private static readonly Regex Convention = new(
        "^EAOSIT[0-9a-f]{14}(Control|Catalogue|Models|_[A-Za-z0-9_]+)$",
        RegexOptions.CultureInvariant);

    internal static IReadOnlyList<StaleCleanupDecision> Execute(bool dryRun, TimeSpan? lease = null, Action<string>? log = null)
    {
        var write = log ?? IntegrationTestOwnership.WriteLine;
        var minimumAge = lease ?? DefaultLease;
        var decisions = new List<StaleCleanupDecision>();
        foreach (var candidate in ListCandidates())
        {
            var decision = Decide(candidate.Name, candidate.CreatedUtc, minimumAge);
            if (decision.Outcome == "drop" && !dryRun)
                decision = Drop(candidate.Name, decision.Reason, write);
            else if (decision.Outcome == "drop")
                decision = decision with { Outcome = "would-drop" };
            write($"EAOS stale test database {decision.Outcome}: {decision.DatabaseName} reason={decision.Reason}");
            decisions.Add(decision);
        }

        return decisions;
    }

    private static StaleCleanupDecision Decide(string name, DateTimeOffset createdUtc, TimeSpan minimumAge)
    {
        if (IntegrationTestOwnership.IsProtected(name) || name.Equals("SaaSManagementDB", StringComparison.OrdinalIgnoreCase))
            return new StaleCleanupDecision(name, "preserved", "protected");
        if (!Convention.IsMatch(name))
            return new StaleCleanupDecision(name, "preserved", "naming");
        if (!IntegrationTestOwnership.TryRead(ConnectionString(name), out var runId, out var pid, out var started))
            return new StaleCleanupDecision(name, "preserved", "ownership");
        if (string.IsNullOrEmpty(runId))
            return new StaleCleanupDecision(name, "preserved", "ownership");
        if (ForeignSessions(name) > 0)
            return new StaleCleanupDecision(name, "preserved", "active-connection");
        var process = ProcessState(pid, createdUtc);
        if (process == "unknown")
            return new StaleCleanupDecision(name, "preserved", "process-status-unknown");
        if (process == "active")
            return new StaleCleanupDecision(name, "preserved", "active-process");
        var age = DateTimeOffset.UtcNow - (started < createdUtc ? createdUtc : started);
        if (age < minimumAge)
            return new StaleCleanupDecision(name, "preserved", "within-lease");
        return new StaleCleanupDecision(name, "drop", "abandoned");
    }

    private static string ProcessState(int pid, DateTimeOffset createdUtc)
    {
        if (pid == Environment.ProcessId)
            return "active";
        try
        {
            using var process = Process.GetProcessById(pid);
            var started = process.StartTime.ToUniversalTime();
            var name = process.ProcessName;
            if (started <= createdUtc.UtcDateTime.AddMinutes(2)
                && name is "dotnet" or "testhost" or "vstest.console")
                return "active";
            return "reused";
        }
        catch (ArgumentException)
        {
            return "dead";
        }
        catch (Exception)
        {
            return "unknown";
        }
    }

    private static StaleCleanupDecision Drop(string name, string reason, Action<string> write)
    {
        if (IntegrationTestOwnership.IsProtected(name) || !Convention.IsMatch(name))
            return new StaleCleanupDecision(name, "preserved", "protected");
        if (ForeignSessions(name) > 0)
            return new StaleCleanupDecision(name, "preserved", "active-connection");
        try
        {
            SqlConnection.ClearAllPools();
            using var connection = Master();
            using var command = connection.CreateCommand();
            command.CommandTimeout = 60;
            var quoted = Bracket(name);
            command.CommandText = "IF DB_ID(@name) IS NOT NULL BEGIN ALTER DATABASE " + quoted + " SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE " + quoted + "; END";
            command.Parameters.Add(new SqlParameter("@name", name));
            command.ExecuteNonQuery();
            write($"EAOS stale test database dropped: {name} reason={reason}");
            return new StaleCleanupDecision(name, "dropped", reason);
        }
        catch (Exception error)
        {
            write($"EAOS stale test database preserved: {name} reason=drop-failed {error.Message}");
            return new StaleCleanupDecision(name, "preserved", "drop-failed");
        }
    }

    private static IReadOnlyList<(string Name, DateTimeOffset CreatedUtc)> ListCandidates()
    {
        var names = new List<(string, DateTimeOffset)>();
        using var connection = Master();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT name, create_date
            FROM sys.databases
            WHERE name LIKE N'EAOSIT%'
              AND name NOT LIKE N'EAOS[_]%'
              AND name <> N'SaaSManagementDB'
            ORDER BY name
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var name = reader.GetString(0);
            if (IntegrationTestOwnership.IsProtected(name))
                continue;
            var created = new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Local));
            names.Add((name, created));
        }

        return names;
    }

    private static int ForeignSessions(string name)
    {
        using var connection = Master();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM sys.dm_exec_sessions
            WHERE database_id = DB_ID(@name)
              AND session_id <> @@SPID
              AND host_process_id <> @pid
            """;
        command.Parameters.Add(new SqlParameter("@name", name));
        command.Parameters.Add(new SqlParameter("@pid", Environment.ProcessId));
        return (int)command.ExecuteScalar()!;
    }

    private static SqlConnection Master()
    {
        var connection = new SqlConnection(SaaSManagementConnection.Resolve("master"));
        connection.Open();
        return connection;
    }

    private static string ConnectionString(string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve("master"))
        {
            InitialCatalog = databaseName
        };
        return builder.ConnectionString;
    }

    private static string Bracket(string identifier)
    {
        if (!Convention.IsMatch(identifier))
            throw new InvalidOperationException("Refusing to quote a database outside the integration-test convention.");
        return "[" + identifier + "]";
    }
}
