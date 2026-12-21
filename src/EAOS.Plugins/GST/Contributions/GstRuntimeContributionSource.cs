using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public sealed class GstRuntimeContributionSource : IVersionedPluginRuntimeContributionSource
{
    public string PluginId => GstPlugin.Id;
    public string PluginVersion => GstPlugin.Version;
    public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new(GstPlugin.Version, "=1.0.0", "=1.0.0");
    public PluginRuntimeContribution Contribution { get; } = GstRuntimeMetadata.Create();
}
