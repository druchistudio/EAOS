using EAOS.PluginInstallation;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    /// <summary>
    /// Reads only the persisted semantic schema ledger for this application instance.
    /// Legacy migration release versions are not a source of schema-version inference.
    /// </summary>
    public TenantPluginSchemaState? ReadPluginTenantSchemaState(string applicationInstanceId, string pluginId)
    {
        if (string.IsNullOrWhiteSpace(applicationInstanceId) || string.IsNullOrWhiteSpace(pluginId))
            return null;

        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var instance = _store.Load().Instances.SingleOrDefault(item => item.Id == applicationInstanceId);
            if (instance is null || string.IsNullOrWhiteSpace(instance.DatabaseName))
                return null;
            if (!_sql.Exists(instance.DatabaseName))
                return null;
            return _sql.ReadPluginSchemaState(instance.DatabaseName, pluginId);
        }
    }
}
