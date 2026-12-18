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
    public const string InterfaceZoom = "interface.zoom";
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
