namespace EAOS.PluginInstallation;

/// <summary>
/// Mutable operational watermark for the currently active immutable version record.
/// Version-record provenance remains immutable; this row records the live tenant schema
/// watermark reached after a successful migration and is advanced atomically with promotion.
/// </summary>
public sealed record PluginActiveSchemaWatermark(
    Guid InstallationId, string PluginId, Guid CurrentVersionRecordId,
    string SchemaVersion, long MigrationWatermark, DateTimeOffset UpdatedAt);

public interface IPluginActiveSchemaWatermarkReader
{
    PluginActiveSchemaWatermark? Get(Guid installationId, string pluginId);
}
