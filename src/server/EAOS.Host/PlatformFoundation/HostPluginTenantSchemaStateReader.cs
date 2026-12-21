using EAOS.PluginInstallation;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Resolves the plugin installation record to its application instance, then reads the
/// plugin schema watermark from that instance's tenant database.
/// </summary>
public sealed class HostPluginTenantSchemaStateReader(
    IPluginInstallationStore installations,
    IPluginTenantSchemaStateSource tenantState) : IPluginTenantSchemaStateReader
{
    public Task<TenantPluginSchemaState?> ReadAsync(Guid installationId, string pluginId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var installation = installations.Get(installationId);
        if (installation is null || !string.Equals(installation.PluginId, pluginId, StringComparison.Ordinal))
            return Task.FromResult<TenantPluginSchemaState?>(null);

        return Task.FromResult(tenantState.ReadPluginTenantSchemaState(installation.ApplicationInstanceId, pluginId));
    }
}
