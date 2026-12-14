using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Metadata;

/// <summary>
/// Entity payload. Commerce business entities are not defined here.
/// The same local entity id under another owner or namespace is a different definition.
/// </summary>
public sealed class EntityPayload
{
    public EntityId Id { get; set; }

    /// <summary>Human-readable name. This is not the entity id.</summary>
    public string? Name { get; set; }

    /// <summary>Optional explanation. An empty value is not stored as the entity id.</summary>
    public string? Description { get; set; }

    public PluginId OwningPlugin { get; set; }

    public MetadataSchemaVersion SchemaVersion { get; set; }

    public MetadataDefinitionVersion DefinitionVersion { get; set; }

    public IReadOnlyList<FieldPayload>? Fields { get; set; }

    public IReadOnlyList<RelationshipPayload>? Relationships { get; set; }

    public IReadOnlyList<MetadataReference>? Lookups { get; set; }

    public IReadOnlyList<MetadataReference>? Validations { get; set; }

    public IReadOnlyList<MetadataReference>? Calculations { get; set; }

    public IReadOnlyList<MetadataReference>? Permissions { get; set; }

    public IReadOnlyList<string>? PresentationDeclarations { get; set; }

    /// <summary>
    /// Optional Create/Edit/View presentation. Omitted values keep popup behaviour.
    /// This is not an authorization grant.
    /// </summary>
    public EntityFormPresentationMetadata? FormPresentation { get; set; }

    public MetadataReference? Workflow { get; set; }
}
