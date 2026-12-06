using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Metadata;

/// <summary>
/// Stable metadata-definition identity. It is not a <see cref="PluginId"/>,
/// entity identity, field identity, or relationship identity.
/// </summary>
public readonly record struct MetadataDefinitionId
{
    private MetadataDefinitionId(string value) => Value = value;

    public string Value { get; }

    public bool IsAssigned => Value is not null;

    public static MetadataDefinitionId Parse(string? value) =>
        new(PlatformIdentifier.Require(value, "Metadata definition id"));

    public override string ToString() => Value ?? "";
}

/// <summary>Stable entity identity. Display text is not this identifier.</summary>
public readonly record struct EntityId
{
    private EntityId(string value) => Value = value;

    public string Value { get; }

    public bool IsAssigned => Value is not null;

    public static EntityId Parse(string? value) =>
        new(PlatformIdentifier.Require(value, "Entity id"));

    public override string ToString() => Value ?? "";
}

/// <summary>Stable field identity within an owning entity. A display label is not this identifier.</summary>
public readonly record struct FieldId
{
    private FieldId(string value) => Value = value;

    public string Value { get; }

    public bool IsAssigned => Value is not null;

    public static FieldId Parse(string? value) =>
        new(PlatformIdentifier.Require(value, "Field id"));

    public override string ToString() => Value ?? "";
}

/// <summary>Stable relationship identity. A display label is not this identifier.</summary>
public readonly record struct RelationshipId
{
    private RelationshipId(string value) => Value = value;

    public string Value { get; }

    public bool IsAssigned => Value is not null;

    public static RelationshipId Parse(string? value) =>
        new(PlatformIdentifier.Require(value, "Relationship id"));

    public override string ToString() => Value ?? "";
}

/// <summary>
/// Derives a plugin metadata namespace from a trusted <see cref="PluginId"/>.
/// The result reuses <see cref="MetadataNamespace"/>. No second namespace type is introduced.
/// </summary>
public static class PluginMetadataNamespace
{
    public static MetadataNamespace Derive(PluginId trustedPlugin)
    {
        if (!trustedPlugin.IsAssigned)
        {
            throw new ArgumentException(
                "A trusted plugin id is required. A browser-supplied or payload-supplied plugin id is not a namespace source.",
                nameof(trustedPlugin));
        }

        return MetadataNamespace.Parse(trustedPlugin.Value);
    }
}
