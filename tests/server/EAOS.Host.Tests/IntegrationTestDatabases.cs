using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

internal static class IntegrationTestDatabases
{
    internal static readonly string RunId = Guid.NewGuid().ToString("N")[..6];

    static IntegrationTestDatabases()
    {
        Environment.SetEnvironmentVariable(IntegrationTestOwnership.RunVariable, RunId);
    }

    internal static string NewPrefix() => "EAOSIT" + RunId + Guid.NewGuid().ToString("N")[..8];

    internal static void DropRegisteredOnProcessExit()
    {
        try
        {
            var prefix = "EAOSIT" + RunId + "00000000";
            var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = prefix });
            sql.DropRegisteredIntegrationDatabases();
            IntegrationTestOwnership.WriteLine($"EAOS test database process-exit cleanup finished run={RunId} pid={Environment.ProcessId}");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"EAOS test database process-exit cleanup failed run={RunId}: {error.Message}");
        }
    }
}
