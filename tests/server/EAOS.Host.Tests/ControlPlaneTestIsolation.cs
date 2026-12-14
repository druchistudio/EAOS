using System.Runtime.CompilerServices;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

internal static class ControlPlaneTestIsolation
{
    internal static readonly string DatabaseName = IntegrationTestDatabases.NewPrefix() + "Control";

    [ModuleInitializer]
    internal static void Initialize()
    {
        AppDomain.CurrentDomain.ProcessExit += (_, _) => IntegrationTestDatabases.DropRegisteredOnProcessExit();
        CatalogueDatabase.IsolateControlDatabase(DatabaseName);
    }
}
