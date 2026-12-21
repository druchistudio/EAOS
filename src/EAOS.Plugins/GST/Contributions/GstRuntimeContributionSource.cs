using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public sealed class GstRuntimeContributionSource : IVersionedPluginRuntimeContributionSource
{
    public string PluginId => GstPlugin.Id;
    public string PluginVersion => GstPlugin.Version;
    public PluginRuntimeContribution Contribution { get; } = GstRuntimeMetadata.Create();
}
