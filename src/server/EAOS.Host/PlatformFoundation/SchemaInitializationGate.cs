using System.Collections.Concurrent;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Serializes schema creation for one database inside this process.
/// Parallel tests share a process control-plane clone and must not run its DDL at the same time.
/// </summary>
internal static class SchemaInitializationGate
{
    private static readonly ConcurrentDictionary<string, object> Gates = new(StringComparer.OrdinalIgnoreCase);

    internal static object For(string databaseName) => Gates.GetOrAdd(databaseName, static _ => new object());
}
