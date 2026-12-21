namespace EAOS.PluginInstallation;

/// <summary>
/// Durable active-version selection for one plugin in one application instance.
/// The binding is updated in the same SQL transaction that promotes a version record to Current.
/// </summary>
public sealed record PluginActiveVersionBinding(
    string ApplicationInstanceId,
    string PluginId,
    Guid InstallationId,
    Guid VersionRecordId,
    string PluginVersion,
    DateTimeOffset UpdatedAt);

public interface IPluginActiveVersionBindingReader
{
    PluginActiveVersionBinding? Get(string applicationInstanceId, string pluginId);
    IReadOnlyList<PluginActiveVersionBinding> List(string applicationInstanceId);
    PluginInstallationVersion? ResolveCurrentVersion(string applicationInstanceId, string pluginId);
}
