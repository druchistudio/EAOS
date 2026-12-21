using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public sealed class GstMigrationSource : IVersionedPluginTenantMigrationSource
{
    public string PluginId => GstPlugin.Id;
    public string PluginVersion => GstPlugin.Version;
    public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new(GstPlugin.Version, "=1.0.0", "=1.0.0");

    public IReadOnlyList<PluginTenantMigrationScript> Scripts { get; } =
    [
        new(GstSchemaMigration.Id, GstPlugin.Version, GstSchemaMigration.Script),
        new("20261214145801_GstRecordOwnership", GstPlugin.Version, PluginTenantSchema.OwnershipAndPayload),
        new(GstRegistrationCapabilityMigration.Id, GstPlugin.Version, GstRegistrationCapabilityMigration.Script)
    ];
}
