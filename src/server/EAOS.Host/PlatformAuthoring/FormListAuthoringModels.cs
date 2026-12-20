using EAOS.Contracts.Metadata;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>Form authoring request. Field references are supplied as field ids, never trusted metadata references.</summary>
public sealed class SaveFormMetadataRequest
{
    public string? DefinitionId { get; set; }
    public string? EntityId { get; set; }
    public string? SchemaVersion { get; set; }
    public string? DefinitionVersion { get; set; }
    public List<FormSectionRequest>? Sections { get; set; }
}

public sealed class FormSectionRequest
{
    public string? Id { get; set; }
    public string? Label { get; set; }
    public string? Tab { get; set; }
    public int Order { get; set; }
    public List<string>? FieldIds { get; set; }
    public List<string>? ActionIds { get; set; }
}

/// <summary>List authoring request. All field references are resolved by the server against the owning entity.</summary>
public sealed class SaveListTableMetadataRequest
{
    public string? DefinitionId { get; set; }
    public string? EntityId { get; set; }
    public string? SchemaVersion { get; set; }
    public string? DefinitionVersion { get; set; }
    public List<ListColumnRequest>? Columns { get; set; }
    public List<string>? AvailableColumnFieldIds { get; set; }
    public string? DefaultSortFieldId { get; set; }
    public string DefaultDirection { get; set; } = "asc";
    public string? PrimaryFieldId { get; set; }
    public List<string>? MobileSecondaryFieldIds { get; set; }
    public List<string>? MobileStatusFieldIds { get; set; }
    public string? MobileValueFieldId { get; set; }
    public List<string>? GroupableFieldIds { get; set; }
    public bool Search { get; set; } = true;
    public bool Filter { get; set; }
    public int PageSize { get; set; } = 25;
    public List<string>? RowActions { get; set; }
    public List<string>? BulkActions { get; set; }
    public bool AllowCreate { get; set; } = true;
    public bool AllowView { get; set; } = true;
    public bool AllowEdit { get; set; } = true;
    public bool AllowDelete { get; set; }
    public bool AllowClone { get; set; }
    public string? DeletePermission { get; set; }
}

public sealed class ListColumnRequest
{
    public string? FieldId { get; set; }
    public int Order { get; set; }
    public bool Searchable { get; set; }
    public bool Sortable { get; set; }
    public bool Filterable { get; set; }
}

/// <summary>Relationship authoring request. Entity and field identifiers are resolved by the server.</summary>
public sealed class SaveRelationshipMetadataRequest
{
    public string? DefinitionId { get; set; }
    public string? RelationshipId { get; set; }
    public string? SourceEntityId { get; set; }
    public string? SourceFieldId { get; set; }
    public string? TargetEntityId { get; set; }
    public string? TargetFieldId { get; set; }
    public string? SchemaVersion { get; set; }
    public string? DefinitionVersion { get; set; }
    public string? Cardinality { get; set; }
    public string? Ownership { get; set; }
    public bool ParentChild { get; set; }
    public string? OnDelete { get; set; }
    public string? OnUpdate { get; set; }
    public bool LookupEligible { get; set; }
    public bool ProjectionEligible { get; set; }
}

/// <summary>Canonical metadata save result; the owning plugin is resolved from the route and catalogue.</summary>
public sealed class PluginMetadataOutcome
{
    private PluginMetadataOutcome(AuthoringOutcomeKind kind, string problemCode, IReadOnlyList<MetadataDefinitionRecord> definitions, IReadOnlyList<AuthoringDiagnostic> diagnostics)
    {
        Kind = kind;
        ProblemCode = problemCode;
        Definitions = definitions;
        Diagnostics = diagnostics;
    }

    public AuthoringOutcomeKind Kind { get; }
    public string ProblemCode { get; }
    public IReadOnlyList<MetadataDefinitionRecord> Definitions { get; }
    public IReadOnlyList<AuthoringDiagnostic> Diagnostics { get; }

    public static PluginMetadataOutcome Saved(IReadOnlyList<MetadataDefinitionRecord> definitions) => new(AuthoringOutcomeKind.Saved, "", definitions, []);
    public static PluginMetadataOutcome Opened(IReadOnlyList<MetadataDefinitionRecord> definitions) => new(AuthoringOutcomeKind.Opened, "", definitions, []);
    public static PluginMetadataOutcome NotFound(string code) => new(AuthoringOutcomeKind.NotFound, code, [], []);
    public static PluginMetadataOutcome Rejected(IReadOnlyList<AuthoringDiagnostic> diagnostics) => new(AuthoringOutcomeKind.Rejected, "AUTHORING_REJECTED", [], AuthoringOutcome.OrderDiagnostics(diagnostics));
}
