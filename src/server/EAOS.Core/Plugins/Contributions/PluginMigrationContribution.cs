namespace EAOS.PluginPlatform.Contributions;

/// <summary>Plugin-owned tenant schema scripts. The Host applies these for an installed plugin.</summary>
public interface IPluginTenantMigrationSource
{
    string PluginId { get; }
    IReadOnlyList<PluginTenantMigrationScript> Scripts { get; }
}

/// <summary>Host-registered migration source bound to one immutable plugin version and schema contract.</summary>
public interface IVersionedPluginTenantMigrationSource : IPluginTenantMigrationSource
{
    string PluginVersion { get; }
    PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; }
}

/// <summary>One idempotent tenant migration. Script receives the plugin schema name.</summary>
public sealed record PluginTenantMigrationScript(string MigrationId, string PluginVersion, Func<string, string> Script);
