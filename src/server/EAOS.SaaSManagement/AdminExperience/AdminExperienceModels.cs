using System.Text.Json;

namespace EAOS.SaaSManagement.AdminExperience;

public static class AdminExperienceAssetTypes
{
    public const string Template = "Template";
    public const string Theme = "Theme";
    public const string VisualTreatment = "VisualTreatment";
    public const string Element = "Element";
    public const string Block = "Block";
    public const string Section = "Section";
    public const string PageTemplate = "PageTemplate";
    public const string WebsiteTemplate = "WebsiteTemplate";

    public static readonly string[] All = [Template, Theme, VisualTreatment, Element, Block, Section, PageTemplate, WebsiteTemplate];

    public static bool IsValid(string? value) => value is not null && All.Contains(value, StringComparer.Ordinal);

    /// <summary>URL segment for an asset type: templates, themes, treatments, elements, blocks.</summary>
    public static string? FromSegment(string? segment) => segment?.ToLowerInvariant() switch
    {
        "templates" or "template" => Template,
        "themes" or "theme" => Theme,
        "treatments" or "treatment" or "visualtreatments" or "visualtreatment" => VisualTreatment,
        "elements" or "element" => Element,
        "blocks" or "block" => Block,
        "sections" or "section" => Section,
        "page-templates" or "pagetemplates" or "pagetemplate" => PageTemplate,
        "website-templates" or "websitetemplates" or "websitetemplate" => WebsiteTemplate,
        _ => null
    };

    public static string ToSegment(string assetType) => assetType switch
    {
        Template => "templates",
        Theme => "themes",
        VisualTreatment => "treatments",
        Element => "elements",
        Block => "blocks",
        Section => "sections",
        PageTemplate => "page-templates",
        WebsiteTemplate => "website-templates",
        _ => throw new ArgumentOutOfRangeException(nameof(assetType), assetType, "Unknown Admin Experience asset type.")
    };
}

public static class AdminExperienceStatuses
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string ValidationFailed = "ValidationFailed";
    public const string Validated = "Validated";
    public const string Published = "Published";
    public const string Deprecated = "Deprecated";
    public const string Retired = "Retired";

    public static readonly string[] All = [Draft, Submitted, ValidationFailed, Validated, Published, Deprecated, Retired];
    public static readonly string[] OpenDraft = [Draft, Submitted, ValidationFailed, Validated];
    public static readonly string[] Immutable = [Published, Deprecated, Retired];

    public static bool IsOpen(string status) => OpenDraft.Contains(status, StringComparer.Ordinal);
    public static bool IsImmutable(string status) => Immutable.Contains(status, StringComparer.Ordinal);
}

public static class AdminExperienceScopeKinds
{
    public const string Platform = "Platform";
    public const string Applications = "Applications";
    public const string Restricted = "Restricted";

    public static readonly string[] All = [Platform, Applications, Restricted];
}

/// <summary>
/// The shell runtime contract this server validates against.
/// It mirrors the registered Admin layout templates in `@eaos/ui/layout`. It does not define new layouts.
/// </summary>
public static class AdminRuntimeContract
{
    public const string ShellRuntimeVersion = "1.0.1";
    public const int ShellRuntimeMajor = 1;
    public const int AssetSchemaVersion = 1;
    public const string PlatformFallbackTemplateKey = "classic-sidebar";
    public const string PlatformFallbackThemeKey = "eaos-admin-default";

    /// <summary>
    /// Individual-user overrides need a per-user preference store with tenant and user scope and ETag concurrency. The Host has none (owner decision D-07),
    /// so the capability is deferred. The policy cannot enable it, and no capability reports it.
    /// </summary>
    public const bool UserOverrideSupported = false;

    public sealed record LayoutContract(string Id, string Navigation, bool SidebarDefaultCollapsed, bool RightPanelVisible, string Name, string Description);

    public static readonly IReadOnlyList<LayoutContract> Layouts =
    [
        new("classic-sidebar", "sidebar", false, true, "Classic Sidebar", "Left sidebar, top bar, optional right panel, and main workspace."),
        new("compact-sidebar", "sidebar", true, false, "Compact Sidebar", "Collapsed navigation and a wider workspace. The right panel stays closed."),
        new("horizontal-navigation", "horizontal", false, true, "Horizontal Navigation", "Application sections in a horizontal bar under the top bar."),
        new("workspace-layout", "minimal", true, false, "Workspace Layout", "Minimal navigation and the maximum content workspace.")
    ];

    public static LayoutContract? Layout(string? id) => Layouts.FirstOrDefault(item => item.Id == id);

    /// <summary>The only font stack in the canonical EAOS typography system.</summary>
    public const string ApprovedFontStack = "Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, \"Segoe UI\", sans-serif";

    public const double TypographyScaleMin = 0.6;
    public const double TypographyScaleMax = 3.0;
    public const double TypographyScaleStep = 0.1;
    public const double TypographyScaleDefault = 1.0;

    public static bool IsTypographyScale(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return false;
        var tenths = Math.Round(value * 10, MidpointRounding.AwayFromZero);
        if (Math.Abs(value * 10 - tenths) > 0.000001) return false;
        return tenths >= 6 && tenths <= 30;
    }
}

public sealed class AdminAssetRow
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = "";
    public string AssetType { get; set; } = "";
    public string AssetKey { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public byte[] Token { get; set; } = [];
}

public sealed class AdminAssetVersionRow
{
    public Guid Id { get; set; }
    public Guid AssetId { get; set; }
    public int Major { get; set; }
    public int Minor { get; set; }
    public int Patch { get; set; }
    public int SchemaVersion { get; set; } = AdminRuntimeContract.AssetSchemaVersion;
    public string RuntimeMin { get; set; } = AdminRuntimeContract.ShellRuntimeVersion;
    public int RuntimeMaxMajor { get; set; } = AdminRuntimeContract.ShellRuntimeMajor;
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Document { get; set; } = "{}";
    public string ReferencesJson { get; set; } = "[]";
    public string Checksum { get; set; } = "";
    public string Status { get; set; } = AdminExperienceStatuses.Draft;
    public Guid? BaseVersionId { get; set; }
    public string? ValidationSummary { get; set; }
    public string? ValidatedChecksum { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public string? SubmittedBy { get; set; }
    public DateTimeOffset? SubmittedAtUtc { get; set; }
    public string? PublishedBy { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public string? ScopeKind { get; set; }
    public string? ScopeValuesJson { get; set; }
    public string? DeprecatedBy { get; set; }
    public DateTimeOffset? DeprecatedAtUtc { get; set; }
    public string? RetiredBy { get; set; }
    public DateTimeOffset? RetiredAtUtc { get; set; }
    public Guid? ReplacementVersionId { get; set; }
    public byte[] Token { get; set; } = [];

    public string SemanticVersion => $"{Major}.{Minor}.{Patch}";
}

public sealed class AdminApplicationPolicyRow
{
    public string OwnerId { get; set; } = "";
    public string ApplicationCode { get; set; } = "";
    public string? DefaultTemplateKey { get; set; }
    public Guid? DefaultTemplateVersionId { get; set; }
    public string? DefaultThemeKey { get; set; }
    public Guid? DefaultThemeVersionId { get; set; }
    public string AllowedTemplatesJson { get; set; } = "[]";
    public string AllowedThemesJson { get; set; } = "[]";
    public string AllowedTreatmentsJson { get; set; } = "[]";
    public bool AllowTenantTemplateSelection { get; set; }
    /// <summary>A tenant may pick a theme from the available themes. Independent of <see cref="AllowTenantThemeCustomization"/>.</summary>
    public bool AllowTenantThemeSelection { get; set; }
    /// <summary>A tenant may change typography scale, density, and colors of the effective theme. Independent of <see cref="AllowTenantThemeSelection"/>.</summary>
    public bool AllowTenantThemeCustomization { get; set; }
    public bool AllowTenantTreatmentCustomization { get; set; }
    public bool AllowUserOverride { get; set; }
    public string UpdatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public byte[] Token { get; set; } = [];
}

public sealed class AdminExperienceAuditRow
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string OwnerId { get; set; } = "";
    public string ActorId { get; set; } = "";
    public string Action { get; set; } = "";
    public string? AssetType { get; set; }
    public string? AssetKey { get; set; }
    public Guid? VersionId { get; set; }
    public string? ApplicationCode { get; set; }
    public string? Scope { get; set; }
    public string Outcome { get; set; } = "Success";
    public string Detail { get; set; } = "";
}

/// <summary>One atomic unit of work. Updated rows carry the expected RowVersion in <c>Token</c>.</summary>
public sealed class AdminExperienceChange
{
    public List<AdminAssetRow> AssetsAdded { get; } = [];
    public List<AdminAssetRow> AssetsUpdated { get; } = [];
    public List<AdminAssetVersionRow> VersionsAdded { get; } = [];
    public List<AdminAssetVersionRow> VersionsUpdated { get; } = [];
    public List<AdminAssetVersionRow> VersionsDeleted { get; } = [];
    public List<AdminAssetRow> AssetsDeleted { get; } = [];
    public List<AdminApplicationPolicyRow> PoliciesAdded { get; } = [];
    public List<AdminApplicationPolicyRow> PoliciesUpdated { get; } = [];
    public List<AdminExperienceAuditRow> Audits { get; } = [];
}

public sealed record AdminExperienceAuditQuery(string? AssetType, string? AssetKey, string? Action, string? ApplicationCode, int Page, int PageSize);

public interface IAdminExperienceStore
{
    bool DatabaseConfigured { get; }
    Task<AdminAssetRow?> FindAssetAsync(string ownerId, string assetType, string assetKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminAssetRow>> ListAssetsAsync(string ownerId, string? assetType, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminAssetVersionRow>> ListVersionsAsync(string ownerId, IReadOnlyCollection<Guid> assetIds, CancellationToken cancellationToken);
    Task<AdminAssetVersionRow?> FindVersionAsync(string ownerId, Guid versionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminAssetVersionRow>> ListOpenDraftsAsync(string ownerId, CancellationToken cancellationToken);
    Task<AdminApplicationPolicyRow?> FindPolicyAsync(string ownerId, string applicationCode, CancellationToken cancellationToken);
    Task<IReadOnlyList<AdminApplicationPolicyRow>> ListPoliciesAsync(string ownerId, CancellationToken cancellationToken);
    Task<(IReadOnlyList<AdminExperienceAuditRow> Items, int Total)> ReadAuditsAsync(string ownerId, AdminExperienceAuditQuery query, CancellationToken cancellationToken);
    /// <summary>Returns false when any expected RowVersion no longer matches. Nothing is written in that case.</summary>
    Task<bool> CommitAsync(string ownerId, AdminExperienceChange change, CancellationToken cancellationToken);
    Task AppendAuditAsync(AdminExperienceAuditRow audit, CancellationToken cancellationToken);
}

public sealed record AdminExperienceFieldError(string Field, string Code, string Message);

public sealed class AdminExperienceResult
{
    public required int Status { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string Detail { get; init; }
    public string? ETag { get; init; }
    public JsonElement? Body { get; init; }
    public IReadOnlyList<AdminExperienceFieldError> Errors { get; init; } = [];
    public bool Created { get; init; }
    /// <summary>When set the response is immutable and may be cached by browsers and proxies.</summary>
    public bool Immutable { get; init; }

    public bool Ok => Status is >= 200 and < 300;
}

public sealed record AdminAssetReference(string AssetType, string AssetKey, Guid VersionId);

public sealed record AdminAssetRef(string AssetKey, Guid? VersionId);

public sealed record AdminPublicationScope(string Kind, IReadOnlyList<string> Values)
{
    public bool Allows(string? applicationCode, string? tenantId)
    {
        return Kind switch
        {
            AdminExperienceScopeKinds.Platform => true,
            AdminExperienceScopeKinds.Applications => applicationCode is not null && Values.Contains(applicationCode, StringComparer.Ordinal),
            AdminExperienceScopeKinds.Restricted => tenantId is not null && Values.Contains(tenantId, StringComparer.Ordinal),
            _ => false
        };
    }
}
