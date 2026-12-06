using System.Text.Json;

namespace EAOS.SaaSManagement.Themes;

public static class ThemeCatalogueRules
{
    public const string OwnerType = "EAOS";
    public const string PublishingScope = "Global";
    public const string DefaultThemeKey = "eaos-admin-default";
    public const string Kind = "admin-theme-catalogue";

    public static readonly string[] Lifecycles = ["Draft", "Published", "Archived"];
    public static readonly string[] VersionStatuses = ["Draft", "Validated", "Published", "Archived"];
}

public sealed class ThemeRow
{
    public Guid Id { get; set; }
    public string ThemeKey { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string OwnerType { get; set; } = ThemeCatalogueRules.OwnerType;
    public string OwnerId { get; set; } = "";
    public string PublishingScope { get; set; } = ThemeCatalogueRules.PublishingScope;
    public string Applicability { get; set; } = "admin";
    public string Lifecycle { get; set; } = "Draft";
    public Guid? CurrentDraftVersionId { get; set; }
    public Guid? PublishedVersionId { get; set; }
    public byte[] Token { get; set; } = [];
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class VersionRow
{
    public Guid Id { get; set; }
    public Guid ThemeDefinitionId { get; set; }
    public int VersionNumber { get; set; }
    public int SchemaVersion { get; set; } = 1;
    public int ProfileVersion { get; set; } = 1;
    public string Payload { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public string? ValidationSummary { get; set; }
    public string? ValidationPayloadHash { get; set; }
    public byte[] Token { get; set; } = [];
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public string? PublishedBy { get; set; }
}

public sealed class AssignmentRow
{
    public string OwnerId { get; set; } = "";
    public Guid ThemeDefinitionId { get; set; }
    public Guid ThemeVersionId { get; set; }
    public byte[] Token { get; set; } = [];
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = "";
}

public sealed class ThemeAuditRow
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string ActorId { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string Action { get; set; } = "";
    public string ThemeKey { get; set; } = "";
    public int? VersionNumber { get; set; }
    public string Detail { get; set; } = "";
}

public sealed class ThemeCatalogueRead
{
    public List<ThemeRow> Themes { get; init; } = [];
    public List<VersionRow> Versions { get; init; } = [];
    public AssignmentRow? Assignment { get; set; }
}

public interface IThemeCatalogueStore
{
    bool DatabaseConfigured { get; }
    Task<ThemeCatalogueRead> ReadAsync(string ownerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ThemeAuditRow>> ReadAuditsAsync(string ownerId, CancellationToken cancellationToken);
    Task<ThemeCatalogueRead?> TryWriteAsync(string ownerId, ThemeCatalogueRead before, ThemeCatalogueRead after, ThemeAuditRow audit, CancellationToken cancellationToken);
}

public sealed class ThemeCatalogueResult
{
    public required int Status { get; init; }
    public required string Code { get; init; }
    public required string Title { get; init; }
    public required string Detail { get; init; }
    public string? ETag { get; init; }
    public JsonElement? Body { get; init; }
    public IReadOnlyList<ThemeFieldError> Errors { get; init; } = [];
    public bool Created { get; init; }
}

public sealed record ThemeFieldError(string Field, string Code, string Message);
