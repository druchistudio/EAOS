using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public sealed class GstCatalogueContribution : IPluginCatalogueContribution
{
    public PluginCatalogueDescriptor Descriptor { get; } = new()
    {
        Id = GstPlugin.Id,
        Name = GstPlugin.DisplayName,
        Description = "GST registrations and configuration for Commerce. Each application instance keeps its own GST records.",
        FeatureLabels = ["GST registration"],
        Applications = ["commerce"],
        Dependencies = [],
        EntitlementId = "gst-use",
        MigrationId = GstSchemaMigration.Id,
        Version = GstPlugin.Version,
        Publisher = "druchi",
        RecordKinds = ["gst-registration"],
        Features = []
    };
}
