namespace EAOS.Contracts.Metadata;

/// <summary>
/// Field payload. Required and nullable are independent. A default is retained and is not applied.
/// Calculated fields stay editable. Calculated plus read-only is invalid.
/// </summary>
public sealed class FieldPayload
{
    public MetadataDefinitionId DeclarationId { get; set; }

    public FieldId Id { get; set; }

    public string? DisplayLabel { get; set; }

    public MetadataFieldType DataType { get; set; }

    public bool Required { get; set; }

    public bool Nullable { get; set; }

    public string? DefaultDeclaration { get; set; }

    public bool Calculated { get; set; }

    public bool ReadOnly { get; set; }

    public bool Financial { get; set; }

    public NumericFieldDeclaration? Numeric { get; set; }

    public SpatialFieldDeclaration? Spatial { get; set; }

    public MetadataReference? Lookup { get; set; }

    public MetadataReference? RelationshipAssociation { get; set; }

    public IReadOnlyList<MetadataReference> ValidationReferences { get; set; } = [];

    public IReadOnlyList<MetadataReference> CalculationReferences { get; set; } = [];

    public IReadOnlyList<MetadataReference> PermissionReferences { get; set; } = [];
}
