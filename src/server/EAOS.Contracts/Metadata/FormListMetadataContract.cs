namespace EAOS.Contracts.Metadata;

/// <summary>Form section layout for one entity. Field references resolve to the entity's declared fields.</summary>
public sealed class FormPayload
{
    public const int SupportedSchemaVersion = 1;

    public int SchemaVersion { get; set; } = SupportedSchemaVersion;
    public MetadataReference? Entity { get; set; }
    public IReadOnlyList<FormSectionDeclaration>? Sections { get; set; }
}

public sealed class FormSectionDeclaration
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Tab { get; set; }
    public int Order { get; set; }
    public IReadOnlyList<MetadataReference>? Fields { get; set; }
    public IReadOnlyList<string>? ActionIds { get; set; }
}

/// <summary>List table layout and interaction policy for one entity.</summary>
public sealed class ListTablePayload
{
    public const int SupportedSchemaVersion = 1;

    public int SchemaVersion { get; set; } = SupportedSchemaVersion;
    public MetadataReference? Entity { get; set; }
    public IReadOnlyList<ListColumnDeclaration>? Columns { get; set; }
    public IReadOnlyList<MetadataReference>? AvailableColumns { get; set; }
    public MetadataReference? DefaultSortField { get; set; }
    public string DefaultDirection { get; set; } = "asc";
    public MetadataReference? PrimaryField { get; set; }
    public IReadOnlyList<MetadataReference>? MobileSecondary { get; set; }
    public IReadOnlyList<MetadataReference>? MobileStatus { get; set; }
    public MetadataReference? MobileValue { get; set; }
    public IReadOnlyList<MetadataReference>? Groupable { get; set; }
    public bool Search { get; set; } = true;
    public bool Filter { get; set; }
    public int PageSize { get; set; } = 25;
    public IReadOnlyList<string>? RowActions { get; set; }
    public IReadOnlyList<string>? BulkActions { get; set; }
    public bool AllowCreate { get; set; } = true;
    public bool AllowView { get; set; } = true;
    public bool AllowEdit { get; set; } = true;
    public bool AllowDelete { get; set; }
    public bool AllowClone { get; set; }
    public string? DeletePermission { get; set; }
}

public sealed class ListColumnDeclaration
{
    public MetadataReference? Field { get; set; }
    public int Order { get; set; }
    public bool Searchable { get; set; }
    public bool Sortable { get; set; }
    public bool Filterable { get; set; }
}
