using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Metadata;

/// <summary>Definition scope. The definition-set owner is a separate fact.</summary>
public enum MetadataScope
{
    PluginBase = 1,
    ApplicationContext = 2,
    InstanceCustomization = 3,
}

/// <summary>The sixteen approved categories. An undefined value is rejected.</summary>
public enum MetadataCategory
{
    Entity = 1,
    Field = 2,
    Relationship = 3,
    Lookup = 4,
    Form = 5,
    ListTable = 6,
    Detail = 7,
    Validation = 8,
    Calculation = 9,
    Action = 10,
    Permission = 11,
    Entitlement = 12,
    Report = 13,
    CustomFunction = 14,
    Workflow = 15,
    Projection = 16,
}

/// <summary>
/// Owner of one definition. A plugin owner and an application owner are distinct.
/// An application instance is never a definition owner.
/// </summary>
public readonly record struct DefinitionOwner
{
    private DefinitionOwner(PluginId plugin, EAOS.Contracts.Identity.ApplicationId application)
    {
        Plugin = plugin;
        Application = application;
    }

    public PluginId Plugin { get; }

    public EAOS.Contracts.Identity.ApplicationId Application { get; }

    public bool IsPlugin => Plugin.IsAssigned && !Application.IsAssigned;

    public bool IsApplication => Application.IsAssigned && !Plugin.IsAssigned;

    public bool IsAssigned => IsPlugin || IsApplication;

    public static DefinitionOwner ForPlugin(PluginId plugin)
    {
        if (!plugin.IsAssigned)
            throw new ArgumentException("A plugin definition owner requires an assigned plugin id.", nameof(plugin));
        return new DefinitionOwner(plugin, default);
    }

    public static DefinitionOwner ForApplication(EAOS.Contracts.Identity.ApplicationId application)
    {
        if (!application.IsAssigned)
            throw new ArgumentException("An application definition owner requires an assigned application id.", nameof(application));
        return new DefinitionOwner(default, application);
    }

    public string Identity => IsPlugin ? "plugin:" + Plugin.Value : IsApplication ? "application:" + Application.Value : "";
}

/// <summary>
/// Reference identity. It names the declaration, the expected category, the definition owner,
/// and the definition namespace. It is not a payload by itself.
/// </summary>
public sealed class MetadataReference
{
    public MetadataDefinitionId DeclarationId { get; set; }

    public MetadataCategory ExpectedCategory { get; set; }

    public DefinitionOwner Owner { get; set; }

    public MetadataNamespace Namespace { get; set; }

    public bool RequiresPayload { get; set; }
}

/// <summary>
/// Composite customization target. Identity is only the definition id, owner, and namespace.
/// Category and version claims are attributes and are not part of this identity.
/// </summary>
public readonly record struct CustomizationTargetIdentity(
    MetadataDefinitionId DefinitionId,
    DefinitionOwner Owner,
    MetadataNamespace Namespace)
{
    public bool IsAssigned => DefinitionId.IsAssigned && Owner.IsAssigned && Namespace.IsAssigned;

    public string Identity => DefinitionId.Value + "|" + Owner.Identity + "|" + Namespace.Value;
}

/// <summary>
/// Expected target versions recorded beside the target reference.
/// They are not the customization's own versions and not <see cref="InstanceMetadataVersion"/>.
/// </summary>
public readonly record struct TargetVersionClaims(
    MetadataSchemaVersion ExpectedSchemaVersion,
    MetadataDefinitionVersion ExpectedDefinitionVersion)
{
    public bool IsAssigned => ExpectedSchemaVersion.IsAssigned && ExpectedDefinitionVersion.IsAssigned;
}

/// <summary>
/// Trusted target-definition descriptor. It is supplied on the trusted-input parameter.
/// It does not carry an instance id, plugin version, composition version, migration version,
/// instance metadata version, or schema-compatibility range.
/// </summary>
public sealed class TrustedTargetDescriptor
{
    public MetadataDefinitionId DefinitionId { get; set; }

    public DefinitionOwner Owner { get; set; }

    public MetadataNamespace Namespace { get; set; }

    public MetadataCategory Category { get; set; }

    public MetadataSchemaVersion ActualSchemaVersion { get; set; }

    public MetadataDefinitionVersion ActualDefinitionVersion { get; set; }

    public CustomizationTargetIdentity TargetIdentity => new(DefinitionId, Owner, Namespace);
}

/// <summary>
/// One metadata definition. Payload members are present only for Entity, Field, Relationship, Form, and ListTable.
/// Deferred categories have no payload.
/// </summary>
public sealed class MetadataDefinitionRecord
{
    public MetadataDefinitionId Id { get; set; }

    public DefinitionOwner Owner { get; set; }

    public MetadataScope Scope { get; set; }

    public MetadataNamespace Namespace { get; set; }

    public PluginId OwningPlugin { get; set; }

    public EAOS.Contracts.Identity.ApplicationId ApplicationContext { get; set; }

    public ApplicationDefinitionVersion ApplicationVersion { get; set; }

    public ApplicationInstanceId InstanceContext { get; set; }

    public MetadataSchemaVersion SchemaVersion { get; set; }

    public MetadataDefinitionVersion DefinitionVersion { get; set; }

    public InstanceMetadataVersion InstanceMetadataVersion { get; set; }

    public MetadataCategory Category { get; set; }

    public MetadataCategory TargetCategory { get; set; }

    public EntityPayload? Entity { get; set; }

    public FieldPayload? Field { get; set; }

    public RelationshipPayload? Relationship { get; set; }

    public FormPayload? Form { get; set; }

    public ListTablePayload? ListTable { get; set; }

    public CustomizationTargetIdentity CustomizationTarget { get; set; }

    public TargetVersionClaims ExpectedTargetVersions { get; set; }

    public PluginId BrowserSuppliedPlugin { get; set; }

    public string? ConnectionString { get; set; }

    public string? TenantDatabaseName { get; set; }

    public IReadOnlyList<MetadataLayerRecord> LayerRecords { get; set; } = [];
}

/// <summary>
/// The collection supplied to one validation call. It is not a global registry.
/// </summary>
public sealed class MetadataDefinitionSet
{
    public MetadataScope Scope { get; set; }

    public PluginId PluginSetOwner { get; set; }

    public EAOS.Contracts.Identity.ApplicationId ApplicationSetOwner { get; set; }

    public ApplicationInstanceId InstanceSetOwner { get; set; }

    public IReadOnlyList<MetadataNamespace> DeclaredNamespaces { get; set; } = [];

    public IReadOnlyList<MetadataDefinitionRecord> Definitions { get; set; } = [];

    public InstanceMetadataVersion InstanceMetadataVersion { get; set; }

    public string? ConnectionString { get; set; }

    public string? TenantDatabaseName { get; set; }

    public MetadataSchemaCompatibility? PluginSchemaCompatibility { get; set; }
}

/// <summary>
/// D6 remains deferred. Exact definition-version equality is a consistency check,
/// not a compatibility policy. No other version type may satisfy a metadata schema check.
/// </summary>
public static class MetadataCompatibilityPolicy
{
    public static bool SchemaIsSatisfied(MetadataSchemaCompatibility compatibility, MetadataSchemaVersion version) =>
        compatibility.IsSatisfiedBy(version);

    public static bool DefinitionVersionsAreCompatible(MetadataDefinitionVersion left, MetadataDefinitionVersion right) =>
        false;

    public static bool ExactTargetDefinitionVersionMatches(
        MetadataDefinitionVersion expected,
        MetadataDefinitionVersion actual) =>
        expected.IsAssigned && expected.Equals(actual);

    public static bool PluginUpgradeMakesCustomizationCompatible(PluginVersion previous, PluginVersion upgraded) =>
        false;

    public static bool ApplicationVersionReplacesPluginVersion(
        ApplicationDefinitionVersion applicationVersion,
        PluginVersion pluginVersion) =>
        false;

    public static bool CompositionVersionReplacesInstanceMetadataVersion(
        CompositionVersion compositionVersion,
        InstanceMetadataVersion instanceMetadataVersion) =>
        false;

    public static bool MigrationEstablishesDefinitionCompatibility(DatabaseMigrationVersion migrationVersion) =>
        false;
}
