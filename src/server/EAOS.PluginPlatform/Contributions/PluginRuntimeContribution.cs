namespace EAOS.PluginPlatform.Contributions;

/// <summary>Runtime menu and entity metadata a plugin contributes.</summary>
public interface IPluginRuntimeContributionSource
{
    string PluginId { get; }
    PluginRuntimeContribution Contribution { get; }
}

/// <summary>
/// Host-registered runtime contribution bound to one immutable plugin version.
/// Implementations are compiled into and registered by the trusted Host; package contents are never loaded.
/// </summary>
public interface IVersionedPluginRuntimeContributionSource : IPluginRuntimeContributionSource
{
    string PluginVersion { get; }
    PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; }
}

public sealed class PluginRuntimeContribution
{
    public string PluginId { get; init; } = "";

    public IReadOnlyList<string> Applications { get; init; } = [];

    public string? OwnershipNote { get; init; }

    public IReadOnlyList<PluginRuntimeMenu> Menus { get; init; } = [];

    public IReadOnlyList<PluginRuntimeEntity> Entities { get; init; } = [];
}

public sealed class PluginRuntimeMenu
{
    public string Id { get; init; } = "";

    public string PluginId { get; init; } = "";

    public string Label { get; init; } = "";

    public string? ParentId { get; init; }

    public int Order { get; init; }

    public string? Icon { get; init; }

    public string? RouteKey { get; init; }

    public string? EntityId { get; init; }

    public string Open { get; init; } = "list";

    public string? Permission { get; init; }

    public string? Entitlement { get; init; }

    public string? AccessOutcome { get; init; }

    public string? AccessMessage { get; init; }
}

public sealed class PluginRuntimeOption
{
    public string Value { get; init; } = "";

    public string Label { get; init; } = "";
}

public sealed class PluginRuntimeField
{
    public string Id { get; init; } = "";

    public string Label { get; init; } = "";

    public string? Description { get; init; }

    public string Component { get; init; } = "text";

    public bool Required { get; init; }

    public bool ReadOnly { get; init; }

    public int? MaxLength { get; init; }

    public int? Precision { get; init; }

    public int? Scale { get; init; }

    public decimal? Minimum { get; init; }

    public decimal? Maximum { get; init; }

    public string? DefaultValue { get; init; }

    public string? LookupEntityId { get; init; }

    public IReadOnlyList<PluginRuntimeOption> Options { get; init; } = [];

    public bool Searchable { get; init; }

    public bool Sortable { get; init; }

    public bool Filterable { get; init; }

    public string Responsive { get; init; } = "always";

    public string? VisibleWhen { get; init; }

    public string? EnabledWhen { get; init; }

    public string CreateMode { get; init; } = "editable";

    public string EditMode { get; init; } = "editable";

    public string ViewMode { get; init; } = "readonly";

    public string? Permission { get; init; }
}

public sealed class PluginRuntimeSection
{
    public string Id { get; init; } = "";

    public string Label { get; init; } = "";

    public string? Tab { get; init; }

    public IReadOnlyList<string> FieldIds { get; init; } = [];

    public IReadOnlyList<string> ActionIds { get; init; } = [];
}

public sealed class PluginRuntimeDetail
{
    public string Id { get; init; } = "";

    public string Label { get; init; } = "";

    public string ChildEntityId { get; init; } = "";

    public string Presentation { get; init; } = "inline";

    public IReadOnlyList<string> Columns { get; init; } = [];

    public bool AllowAdd { get; init; } = true;

    public bool AllowEdit { get; init; } = true;

    public bool AllowDelete { get; init; }
}

public sealed class PluginRuntimeAction
{
    public string Id { get; init; } = "";

    public string Label { get; init; } = "";

    public string CommandId { get; init; } = "";

    public string Placement { get; init; } = "form";

    public IReadOnlyList<string> Modes { get; init; } = ["create", "edit"];

    public string? Permission { get; init; }

    public string? Entitlement { get; init; }

    public bool Confirm { get; init; }

    public string? VisibleWhen { get; init; }

    public string? OpensEntityId { get; init; }
}

public sealed class PluginRuntimeList
{
    public int SchemaVersion { get; init; } = 1;

    public IReadOnlyList<string> Columns { get; init; } = [];

    public string? DefaultSort { get; init; }

    public string DefaultDirection { get; init; } = "asc";

    public bool Search { get; init; } = true;

    public bool Filter { get; init; }

    public int PageSize { get; init; } = 25;

    public IReadOnlyList<string> RowActions { get; init; } = [];

    public IReadOnlyList<string> BulkActions { get; init; } = [];

    public bool AllowCreate { get; init; } = true;

    public bool AllowView { get; init; } = true;

    public bool AllowEdit { get; init; } = true;

    public string? PrimaryField { get; init; }

    public IReadOnlyList<string> AvailableColumns { get; init; } = [];

    public IReadOnlyList<string> MobileSecondary { get; init; } = [];

    public IReadOnlyList<string> MobileStatus { get; init; } = [];

    public string? MobileValue { get; init; }

    public IReadOnlyList<string> Groupable { get; init; } = [];

    public bool AllowClone { get; init; }

    public bool AllowDelete { get; init; }

    public IReadOnlyList<string> CloneOmit { get; init; } = [];

    public string? DeletePermission { get; init; }
}

public sealed class PluginRuntimeEntity
{
    public string Id { get; init; } = "";

    /// <summary>Explicit canonical MetadataCategory.Entity payload id. Null preserves legacy runtime-id matching.</summary>
    public string? MetadataEntityId { get; init; }

    public string PluginId { get; init; } = "";

    public string Name { get; init; } = "";

    public string Description { get; init; } = "";

    public string? Notice { get; init; }

    public IReadOnlyList<string> RouteKeys { get; init; } = [];

    public string Completeness { get; init; } = "operational";

    public string Persistence { get; init; } = "service";

    public string? RecordKind { get; init; }

    public string? SaveCommand { get; init; }

    public bool Offline { get; init; }

    public string? Permission { get; init; }

    public string? CreatePermission { get; init; }

    public string? UpdatePermission { get; init; }

    public string? Entitlement { get; init; }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> RouteDefaults { get; init; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();

    public IReadOnlyList<PluginRuntimeField> Fields { get; init; } = [];

    public PluginRuntimeList List { get; init; } = new();

    public IReadOnlyList<PluginRuntimeSection> Sections { get; init; } = [];

    public IReadOnlyList<PluginRuntimeDetail> Details { get; init; } = [];

    public IReadOnlyList<PluginRuntimeAction> Actions { get; init; } = [];
}
