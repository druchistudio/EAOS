using System.Text.Json.Serialization;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// One error diagnostic for an authoring command.
/// Metadata failures use the accepted <c>MetadataDiagnosticCode</c> names.
/// </summary>
public sealed record AuthoringDiagnostic(string Code, string ScopeIdentity, string Path, string Message)
{
    public string Severity => "Error";
}

public enum AuthoringOutcomeKind
{
    Saved,
    Opened,
    Rejected,
    NotFound,
    Deleted
}

public sealed class AuthoringOutcome
{
    private AuthoringOutcome(AuthoringOutcomeKind kind, AuthoringDraftDocument? draft, IReadOnlyList<AuthoringDiagnostic> diagnostics)
    {
        Kind = kind;
        Draft = draft;
        Diagnostics = diagnostics;
    }

    public AuthoringOutcomeKind Kind { get; }
    public AuthoringDraftDocument? Draft { get; }
    public IReadOnlyList<AuthoringDiagnostic> Diagnostics { get; }

    public static AuthoringOutcome Saved(AuthoringDraftDocument draft) => new(AuthoringOutcomeKind.Saved, draft, []);
    public static AuthoringOutcome Opened(AuthoringDraftDocument draft) => new(AuthoringOutcomeKind.Opened, draft, []);
    public static AuthoringOutcome NotFound() => new(AuthoringOutcomeKind.NotFound, null, []);
    public static AuthoringOutcome Deleted() => new(AuthoringOutcomeKind.Deleted, null, []);

    public static AuthoringOutcome Rejected(IReadOnlyList<AuthoringDiagnostic> diagnostics) =>
        new(AuthoringOutcomeKind.Rejected, null, OrderDiagnostics(diagnostics));

    internal static IReadOnlyList<AuthoringDiagnostic> OrderDiagnostics(IReadOnlyList<AuthoringDiagnostic> diagnostics) =>
        diagnostics
            .OrderBy(static item => item.Code, StringComparer.Ordinal)
            .ThenBy(static item => item.ScopeIdentity, StringComparer.Ordinal)
            .ThenBy(static item => item.Path, StringComparer.Ordinal)
            .ThenBy(static item => item.Message, StringComparer.Ordinal)
            .ToArray();
}

/// <summary>Result of a plugin-owned entity command. The application draft is not the record.</summary>
public sealed class PluginEntityOutcome
{
    private PluginEntityOutcome(AuthoringOutcomeKind kind, string problemCode, IReadOnlyList<AuthoringEntityDocument> entities, IReadOnlyList<AuthoringDiagnostic> diagnostics)
    {
        Kind = kind;
        ProblemCode = problemCode;
        Entities = entities;
        Diagnostics = diagnostics;
    }

    public AuthoringOutcomeKind Kind { get; }
    public string ProblemCode { get; }
    public IReadOnlyList<AuthoringEntityDocument> Entities { get; }
    public IReadOnlyList<AuthoringDiagnostic> Diagnostics { get; }

    public static PluginEntityOutcome Saved(IReadOnlyList<AuthoringEntityDocument> entities) =>
        new(AuthoringOutcomeKind.Saved, "", entities, []);

    public static PluginEntityOutcome Opened(IReadOnlyList<AuthoringEntityDocument> entities) =>
        new(AuthoringOutcomeKind.Opened, "", entities, []);

    public static PluginEntityOutcome Deleted() => new(AuthoringOutcomeKind.Deleted, "", [], []);

    public static PluginEntityOutcome NotFound(string problemCode) => new(AuthoringOutcomeKind.NotFound, problemCode, [], []);

    public static PluginEntityOutcome Rejected(IReadOnlyList<AuthoringDiagnostic> diagnostics) =>
        new(AuthoringOutcomeKind.Rejected, "AUTHORING_REJECTED", [], AuthoringOutcome.OrderDiagnostics(diagnostics));
}

/// <summary>
/// Mutable authoring draft. This is not a published package and not an application instance.
/// </summary>
public sealed class AuthoringDraftDocument
{
    public string DocumentKind { get; set; } = "eaos.platform.authoring.draft";
    public int DocumentSchema { get; set; } = 1;
    public string Lifecycle { get; set; } = "Draft";
    public int Revision { get; set; }
    public DateTimeOffset SavedAtUtc { get; set; }
    public string ApplicationId { get; set; } = "";
    public string ApplicationCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Version { get; set; } = "";
    public string Status { get; set; } = "Active";
    public string MetadataNamespace { get; set; } = "";
    public List<AuthoringPluginDocument> Plugins { get; set; } = [];
    public List<AuthoringEntityDocument> Entities { get; set; } = [];

    /// <summary>Definition copies found in a schema-1 draft. They are imported once and are not written back.</summary>
    [JsonIgnore]
    public List<LegacyPluginCapture> LegacyPlugins { get; set; } = [];
}

/// <summary>Application composition reference. The plugin definition lives in the catalogue.</summary>
public sealed class AuthoringPluginDocument
{
    public string PluginId { get; set; } = "";
    public string Requirement { get; set; } = "";
    public string VersionRange { get; set; } = "";
}

/// <summary>Schema-1 plugin definition embedded in an application draft. Read only during import.</summary>
public sealed class LegacyPluginCapture
{
    public string PluginId { get; set; } = "";
    public string PluginCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string PublisherId { get; set; } = "";
    public string Version { get; set; } = "";
    public string Requirement { get; set; } = "";
    public string VersionRange { get; set; } = "";
    public string SupportedApplicationVersionRange { get; set; } = "";
    public string ContractCompatibility { get; set; } = "";
    public string SchemaCompatibility { get; set; } = "";
}

public sealed class AuthoringEntityDocument
{
    public string DefinitionId { get; set; } = "";
    public string EntityId { get; set; } = "";

    /// <summary>Human-readable name. Null means a legacy document has no saved name. It is not filled from <see cref="EntityId"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; set; }

    public string PluginId { get; set; } = "";
    public string Namespace { get; set; } = "";
    public string SchemaVersion { get; set; } = "";
    public string DefinitionVersion { get; set; } = "";
    public List<AuthoringFieldDocument> Fields { get; set; } = [];
}

public sealed class AuthoringFieldDocument
{
    public string DeclarationId { get; set; } = "";
    public string FieldId { get; set; } = "";
    public string DisplayLabel { get; set; } = "";
    public string DataType { get; set; } = "";
    public bool Required { get; set; }
    public bool Nullable { get; set; }
    public string? DefaultDeclaration { get; set; }
    public bool Calculated { get; set; }
    public bool ReadOnly { get; set; }
    public bool Financial { get; set; }
    public int? Precision { get; set; }
    public int? Scale { get; set; }
    public string? RoundingPolicy { get; set; }
}

public sealed class AuthoringPreviewDocument
{
    public string Label { get; set; } = "Design-time preview";
    public bool MetadataExecution { get; set; }
    public string Notice { get; set; } = "This preview shows the saved application, plugin, entity, and field structure. It does not execute calculations or business transactions.";
    public AuthoringDraftDocument? Definition { get; set; }
}

public sealed class CreateApplicationRequest
{
    public string? ApplicationId { get; set; }
    public string? ApplicationCode { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Version { get; set; }
    public string? MetadataNamespace { get; set; }
}

/// <summary>Definition fields for an existing draft. Application id stays the route key and is not renamed.</summary>
public sealed class UpdateApplicationRequest
{
    public string? ApplicationId { get; set; }
    public string? ApplicationCode { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Version { get; set; }
    public string? MetadataNamespace { get; set; }
}

public sealed class RegisterPluginRequest
{
    public string? PluginId { get; set; }
    public string? PluginCode { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? PublisherId { get; set; }
    public string? Version { get; set; }
    public string? Requirement { get; set; }
    public string? VersionRange { get; set; }
    public string? SupportedApplicationVersionRange { get; set; }
    public string? ContractCompatibility { get; set; }
    public string? SchemaCompatibility { get; set; }
}

public sealed class DefineEntityRequest
{
    public string? DefinitionId { get; set; }
    public string? EntityId { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? PluginId { get; set; }
    public string? Namespace { get; set; }
    public string? SchemaVersion { get; set; }
    public string? DefinitionVersion { get; set; }
    public string? OwningPluginId { get; set; }
    public string? BrowserSuppliedPluginId { get; set; }
    public List<AuthoringFieldRequest>? Fields { get; set; }
}

public sealed class AuthoringFieldRequest
{
    public string? DeclarationId { get; set; }
    public string? FieldId { get; set; }
    public string? DisplayLabel { get; set; }
    public string? DataType { get; set; }
    public bool Required { get; set; }
    public bool Nullable { get; set; }
    public string? DefaultDeclaration { get; set; }
    public bool Calculated { get; set; }
    public bool ReadOnly { get; set; }
    public bool Financial { get; set; }
    public int? Precision { get; set; }
    public int? Scale { get; set; }
    public string? RoundingPolicy { get; set; }
}

/// <summary>Independent plugin definition. This is not an application draft and not a composition entry.</summary>
public sealed class PluginCatalogueDocument
{
    public string DocumentKind { get; set; } = "eaos.platform.plugin.catalogue";
    public int DocumentSchema { get; set; } = 1;
    public int Revision { get; set; }
    public DateTimeOffset SavedAtUtc { get; set; }
    public string Status { get; set; } = "Active";
    public string PluginId { get; set; } = "";
    public string PluginCode { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string PublisherId { get; set; } = "";
    public string Version { get; set; } = "";
    public string ContractCompatibility { get; set; } = "";
    public string SchemaCompatibility { get; set; } = "";
    public List<SupportedApplicationRecord> SupportedApplications { get; set; } = [];
    public List<PluginDependencyRecord> Dependencies { get; set; } = [];
    public List<string> DeclaredCapabilities { get; set; } = [];
    public List<string> RequiredCapabilities { get; set; } = [];
    public List<string> DatabaseRequirements { get; set; } = [];
}

public sealed class SupportedApplicationRecord
{
    public string ApplicationId { get; set; } = "";
    public string VersionRange { get; set; } = "";
}

public sealed class PluginDependencyRecord
{
    public string PluginId { get; set; } = "";
    public string VersionRange { get; set; } = "";
}

public sealed class CatalogueOutcome
{
    private CatalogueOutcome(AuthoringOutcomeKind kind, string problemCode, PluginCatalogueDocument? plugin, IReadOnlyList<AuthoringDiagnostic> diagnostics)
    {
        Kind = kind;
        ProblemCode = problemCode;
        Plugin = plugin;
        Diagnostics = diagnostics;
    }

    public AuthoringOutcomeKind Kind { get; }
    public string ProblemCode { get; }
    public PluginCatalogueDocument? Plugin { get; }
    public IReadOnlyList<AuthoringDiagnostic> Diagnostics { get; }

    public static CatalogueOutcome Saved(PluginCatalogueDocument plugin) => new(AuthoringOutcomeKind.Saved, "", plugin, []);
    public static CatalogueOutcome Opened(PluginCatalogueDocument plugin) => new(AuthoringOutcomeKind.Opened, "", plugin, []);
    public static CatalogueOutcome Deleted() => new(AuthoringOutcomeKind.Deleted, "", null, []);
    public static CatalogueOutcome NotFound() => new(AuthoringOutcomeKind.NotFound, "PLUGIN_NOT_FOUND", null, []);
    public static CatalogueOutcome Rejected(string problemCode, IReadOnlyList<AuthoringDiagnostic> diagnostics) =>
        new(AuthoringOutcomeKind.Rejected, problemCode, null, Order(diagnostics));

    private static AuthoringDiagnostic[] Order(IReadOnlyList<AuthoringDiagnostic> diagnostics) =>
        diagnostics
            .OrderBy(static item => item.Code, StringComparer.Ordinal)
            .ThenBy(static item => item.ScopeIdentity, StringComparer.Ordinal)
            .ThenBy(static item => item.Path, StringComparer.Ordinal)
            .ThenBy(static item => item.Message, StringComparer.Ordinal)
            .ToArray();
}

public sealed class UpsertPluginRequest
{
    public string? PluginId { get; set; }
    public string? PluginCode { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? PublisherId { get; set; }
    public string? Version { get; set; }
    public string? ContractCompatibility { get; set; }
    public string? SchemaCompatibility { get; set; }
    public List<SupportedApplicationRequest>? SupportedApplications { get; set; }
    public List<PluginDependencyRequest>? Dependencies { get; set; }
    public List<string>? DeclaredCapabilities { get; set; }
    public List<string>? RequiredCapabilities { get; set; }
    public List<string>? DatabaseRequirements { get; set; }
}

public sealed class SupportedApplicationRequest
{
    public string? ApplicationId { get; set; }
    public string? VersionRange { get; set; }
}

public sealed class PluginDependencyRequest
{
    public string? PluginId { get; set; }
    public string? VersionRange { get; set; }
}

public sealed class SaveCompositionRequest
{
    public List<CompositionEntryRequest>? Items { get; set; }
}

public sealed class CompositionEntryRequest
{
    public string? PluginId { get; set; }
    public string? Requirement { get; set; }
    public string? VersionRange { get; set; }
}

public sealed class CompositionDocument
{
    public string ApplicationId { get; set; } = "";
    public List<AuthoringPluginDocument> Items { get; set; } = [];
}
