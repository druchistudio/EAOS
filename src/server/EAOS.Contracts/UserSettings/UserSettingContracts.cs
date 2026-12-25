using System.Text.Json;
using System.Text.RegularExpressions;

namespace EAOS.Contracts.UserSettings;

/// <summary>
/// Universal EAOS user preference categories.
/// Settings are stored per authenticated user inside the database that owns the application boundary
/// (SMP database or one application-instance database). No cross-database foreign keys.
/// </summary>
public static class UserSettingCategories
{
    public const string Appearance = "appearance";
    public const string List = "list";
    public const string Form = "form";
    public const string Favourites = "favourites";
    public const string Import = "import";

    public static readonly IReadOnlyList<string> Known =
    [
        Appearance,
        List,
        Form,
        Favourites,
        Import
    ];
}

/// <summary>
/// Stable appearance keys under category <see cref="UserSettingCategories.Appearance"/>.
/// </summary>
public static class AppearanceSettingKeys
{
    public const string AdminLayout = "admin.layout";
    public const string ThemeMode = "theme.mode";
    public const string Theme = "theme";
    public const string Typography = "typography";
    public const string TypographyRoles = "typography.roles";
    public const string InterfaceZoom = "interface.zoom";
}


/// <summary>
/// Per-user semantic typography role preferences. Tenant-owned role overrides remain governed by
/// the existing Admin Experience appearance contract and are not represented by this setting.
/// </summary>
public static class TypographyRoleContract
{
    public const int SchemaVersion = 1;
    public const double MinimumSizeRem = 0.6;
    public const double MaximumSizeRem = 3.0;
    public const double StepRem = 0.025;

    private static readonly HashSet<string> RoleIds = new(StringComparer.Ordinal)
    {
        "app-title", "app-subtitle", "page-title", "page-description",
        "section-title", "section-description", "subsection-title", "card-title",
        "dialog-title", "dialog-description", "body", "body-small", "body-strong",
        "lead", "caption", "helper-text", "muted-text", "eyebrow", "blockquote",
        "sidebar-label", "sidebar-description", "sidebar-group-title", "sidebar-submenu-label",
        "breadcrumb-label", "breadcrumb-current", "tab-label", "menu-item-label", "button-label",
        "form-label", "form-label-required", "form-description", "form-helper",
        "form-error", "form-success", "form-placeholder", "form-value", "form-section-title",
        "data-table-header", "data-table-cell", "data-table-secondary", "data-table-numeric",
        "data-table-total", "metric-value", "metric-label", "metric-trend", "currency-value",
        "status-label", "alert-title", "alert-description", "toast-title", "toast-description",
        "badge-label", "tooltip-text", "empty-state-title", "empty-state-description"
    };

    public static IReadOnlySet<string> KnownRoleIds => RoleIds;

    public static bool IsKnownRole(string? roleId) =>
        !string.IsNullOrWhiteSpace(roleId) && RoleIds.Contains(roleId);

    public static bool IsValidSize(double size)
    {
        if (!double.IsFinite(size) || size < MinimumSizeRem || size > MaximumSizeRem)
            return false;

        var stepped = Math.Round(size / StepRem, MidpointRounding.AwayFromZero) * StepRem;
        return Math.Abs(size - stepped) <= 1e-6;
    }

    public static void ValidateOverrides(JsonElement value, int schemaVersion)
    {
        if (schemaVersion != SchemaVersion)
            throw new ArgumentException($"Semantic typography preferences require schema version {SchemaVersion}.");

        if (value.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Semantic typography preferences must be a JSON object.");

        foreach (var property in value.EnumerateObject())
        {
            if (!IsKnownRole(property.Name))
                throw new ArgumentException($"'{property.Name}' is not a registered semantic typography role.");

            if (property.Value.ValueKind != JsonValueKind.Number
                || !property.Value.TryGetDouble(out var size)
                || !IsValidSize(size))
            {
                throw new ArgumentException($"Typography size for '{property.Name}' must be between {MinimumSizeRem}rem and {MaximumSizeRem}rem in {StepRem}rem increments.");
            }
        }
    }
}

/// <summary>
/// Interface zoom contract: 50%–200% in 5% steps, default 100%.
/// Applied by the shared admin shell; never browser zoom or devicePixelRatio.
/// </summary>
public static class InterfaceZoomContract
{
    public const int Minimum = 50;
    public const int Maximum = 200;
    public const int Increment = 5;
    public const int Default = 100;

    public static bool IsValid(int value) =>
        value is >= Minimum and <= Maximum && value % Increment == 0;
}

public static class UserSettingLimits
{
    public const int CategoryMaxLength = 100;
    public const int KeyMaxLength = 200;
    public const int UserIdMaxLength = 450;
    public const int JsonMaxBytes = 16 * 1024;
    public const int JsonMaxDepth = 16;
    public const int SchemaVersionMax = 1_000_000;
    public const int CurrentSchemaVersion = 1;
}

public sealed class UserSettingDto
{
    public long Id { get; init; }
    public string UserId { get; init; } = "";
    public string Category { get; init; } = "";
    public string SettingKey { get; init; } = "";
    public JsonElement SettingValue { get; init; }
    public int SchemaVersion { get; init; } = UserSettingLimits.CurrentSchemaVersion;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public string RowVersion { get; init; } = "";
}

public sealed class UserSettingUpdateRequest
{
    public JsonElement? SettingValue { get; set; }
    public int SchemaVersion { get; set; } = UserSettingLimits.CurrentSchemaVersion;
    public string? ExpectedRowVersion { get; set; }
}

public sealed class UserSettingCategoryDto
{
    public string Category { get; init; } = "";
    public IReadOnlyList<UserSettingDto> Settings { get; init; } = [];
}

public sealed class UserSettingCollectionDto
{
    public IReadOnlyList<UserSettingDto> Settings { get; init; } = [];
}

public static class UserSettingKeys
{
    private static readonly Regex CategoryPattern = new("^[a-z][a-z0-9._-]{0,98}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex KeyPattern = new("^[a-zA-Z0-9][a-zA-Z0-9._-]{0,198}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool IsValidCategory(string? category) =>
        !string.IsNullOrWhiteSpace(category)
        && category.Length <= UserSettingLimits.CategoryMaxLength
        && CategoryPattern.IsMatch(category);

    public static bool IsValidKey(string? key) =>
        !string.IsNullOrWhiteSpace(key)
        && key.Length <= UserSettingLimits.KeyMaxLength
        && KeyPattern.IsMatch(key);
}
