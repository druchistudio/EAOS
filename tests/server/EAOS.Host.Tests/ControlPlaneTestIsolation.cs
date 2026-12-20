using System.Runtime.CompilerServices;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

internal static class ControlPlaneTestIsolation
{
    internal static readonly string DatabaseName = IntegrationTestDatabases.NewPrefix() + "Control";

    [ModuleInitializer]
    internal static void Initialize()
    {
        if (string.Equals(
                Environment.GetEnvironmentVariable("EAOS_SKIP_SQL_INTEGRATION_TEST_BOOTSTRAP"),
                "true",
                StringComparison.OrdinalIgnoreCase))
            return;

        AppDomain.CurrentDomain.ProcessExit += (_, _) => IntegrationTestDatabases.DropRegisteredOnProcessExit();
        CatalogueDatabase.IsolateControlDatabase(DatabaseName);
    }
}
