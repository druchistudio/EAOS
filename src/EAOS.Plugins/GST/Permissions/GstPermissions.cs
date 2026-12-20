using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public sealed class GstPermissions : IPluginPermissionContribution
{
    public string PluginId => GstPlugin.Id;

    public IReadOnlyList<PluginPermissionDescriptor> Permissions { get; } =
    [
        new("gst.read", "Read GST records", "gst", "read"),
        new("gst.create", "Create GST records", "gst", "create"),
        new("gst.update", "Update GST records", "gst", "update")
    ];
}
