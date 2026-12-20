namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Plugin-owned tenant schema scripts. The host applies these for an installed plugin.
/// It does not interpret the script's tables.
/// </summary>
public interface IPluginTenantMigrationSource
{
    string PluginId { get; }

    IReadOnlyList<PluginTenantMigrationScript> Scripts { get; }
}

/// <summary>
/// One idempotent tenant migration. <paramref name="Script"/> receives the plugin schema name.
/// </summary>
public sealed record PluginTenantMigrationScript(string MigrationId, string PluginVersion, Func<string, string> Script);
