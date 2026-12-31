using EAOS.Contracts.Identity;

namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Explicit tenant-schema contract for one trusted plugin release.
/// SchemaVersion identifies the schema level after that release's migrations.
/// RuntimeCompatibleSchemaVersionRange states which tenant schemas the runtime can execute against.
/// MigrationSourceSchemaVersionRange states which starting schema levels this release can upgrade.
/// </summary>
public sealed class PluginTenantSchemaCompatibility
{
    private readonly SemanticVersionRange _runtimeRange;
    private readonly SemanticVersionRange _migrationSourceRange;

    public PluginTenantSchemaCompatibility(string schemaVersion, string runtimeCompatibleSchemaVersionRange, string migrationSourceSchemaVersionRange)
    {
        SchemaVersion = SemanticVersion.Parse(schemaVersion).ToString();
        _runtimeRange = SemanticVersionRange.Parse(runtimeCompatibleSchemaVersionRange);
        _migrationSourceRange = SemanticVersionRange.Parse(migrationSourceSchemaVersionRange);
        RuntimeCompatibleSchemaVersionRange = _runtimeRange.DeclaredText;
        MigrationSourceSchemaVersionRange = _migrationSourceRange.DeclaredText;
    }

    public string SchemaVersion { get; }
    public string RuntimeCompatibleSchemaVersionRange { get; }
    public string MigrationSourceSchemaVersionRange { get; }

    public bool RuntimeSupports(string tenantSchemaVersion) =>
        _runtimeRange.IsSatisfiedBy(SemanticVersion.Parse(tenantSchemaVersion));

    public bool MigrationCanStartFrom(string tenantSchemaVersion) =>
        _migrationSourceRange.IsSatisfiedBy(SemanticVersion.Parse(tenantSchemaVersion));

    public bool EqualsContract(PluginTenantSchemaCompatibility? other) =>
        other is not null
        && string.Equals(SchemaVersion, other.SchemaVersion, StringComparison.Ordinal)
        && string.Equals(RuntimeCompatibleSchemaVersionRange, other.RuntimeCompatibleSchemaVersionRange, StringComparison.Ordinal)
        && string.Equals(MigrationSourceSchemaVersionRange, other.MigrationSourceSchemaVersionRange, StringComparison.Ordinal);
}
