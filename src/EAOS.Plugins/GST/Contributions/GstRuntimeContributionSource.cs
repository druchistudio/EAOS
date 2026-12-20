using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public sealed class GstRuntimeContributionSource : IPluginRuntimeContributionSource
{
    public string PluginId => GstPlugin.Id;

    public PluginRuntimeContribution Contribution { get; } = GstRuntimeMetadata.Create();
}
