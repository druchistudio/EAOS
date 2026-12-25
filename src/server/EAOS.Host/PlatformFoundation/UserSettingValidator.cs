using System.Text;
using System.Text.Json;
using EAOS.Contracts.UserSettings;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Validates known user-setting payloads. Unknown future keys remain allowed when they satisfy
/// authentication, category/key shape, JSON, and size limits.
/// </summary>
internal static class UserSettingValidator
{
    private static readonly HashSet<string> ThemeModes = new(StringComparer.OrdinalIgnoreCase)
    {
        "light", "dark", "system"
    };

    private static readonly HashSet<string> AdminLayouts = new(StringComparer.OrdinalIgnoreCase)
    {
        "classic-sidebar",
        "compact-sidebar",
        "horizontal-navigation",
        "workspace-layout"
    };

    public static string NormalizeAndValidate(string category, string settingKey, JsonElement value, int schemaVersion)
    {
        if (!UserSettingKeys.IsValidCategory(category))
            throw new OnboardingException(400, "invalid-user-setting", "The setting category is not valid.");
        if (!UserSettingKeys.IsValidKey(settingKey))
            throw new OnboardingException(400, "invalid-user-setting", "The setting key is not valid.");
        if (schemaVersion is < 1 or > UserSettingLimits.SchemaVersionMax)
            throw new OnboardingException(400, "invalid-user-setting", "The setting schema version is not valid.");

        string json;
        try
        {
            json = JsonSerializer.Serialize(value);
        }
        catch (Exception)
        {
            throw new OnboardingException(400, "invalid-user-setting", "The setting value must be valid JSON.");
        }

        var bytes = Encoding.UTF8.GetByteCount(json);
        if (bytes > UserSettingLimits.JsonMaxBytes)
            throw new OnboardingException(400, "invalid-user-setting", $"The setting value exceeds the {UserSettingLimits.JsonMaxBytes} byte limit.");

        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = UserSettingLimits.JsonMaxDepth });
        ValidateKnown(category, settingKey, document.RootElement, schemaVersion);
        return json;
    }

    public static void ValidateCategory(string? category)
    {
        if (!UserSettingKeys.IsValidCategory(category))
            throw new OnboardingException(400, "invalid-user-setting", "The setting category is not valid.");
    }

    public static void ValidateKey(string? key)
    {
        if (!UserSettingKeys.IsValidKey(key))
            throw new OnboardingException(400, "invalid-user-setting", "The setting key is not valid.");
    }

    private static void ValidateKnown(string category, string settingKey, JsonElement value, int schemaVersion)
    {
        if (string.Equals(category, UserSettingCategories.Appearance, StringComparison.OrdinalIgnoreCase))
        {
            ValidateAppearance(settingKey, value, schemaVersion);
            return;
        }

        if (string.Equals(category, UserSettingCategories.Favourites, StringComparison.OrdinalIgnoreCase))
        {
            ValidateFavourites(value);
            return;
        }

        if (string.Equals(category, UserSettingCategories.List, StringComparison.OrdinalIgnoreCase))
        {
            ValidateList(value);
            return;
        }

        if (string.Equals(category, UserSettingCategories.Import, StringComparison.OrdinalIgnoreCase))
        {
            // Future import mapping profiles. Storage and shape are reserved; engine is deferred.
            if (value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                throw new OnboardingException(400, "invalid-user-setting", "Import settings require a JSON object or array.");
        }
    }

    private static void ValidateAppearance(string settingKey, JsonElement value, int schemaVersion)
    {
        if (string.Equals(settingKey, AppearanceSettingKeys.InterfaceZoom, StringComparison.OrdinalIgnoreCase))
        {
            var zoom = ReadInt(value, "Interface zoom");
            if (!InterfaceZoomContract.IsValid(zoom))
                throw new OnboardingException(400, "invalid-user-setting", "Interface zoom must be an integer from 50 to 200 in increments of 5.");
            return;
        }

        if (string.Equals(settingKey, AppearanceSettingKeys.ThemeMode, StringComparison.OrdinalIgnoreCase))
        {
            var mode = ReadString(value, "Theme mode");
            if (!ThemeModes.Contains(mode))
                throw new OnboardingException(400, "invalid-user-setting", "Theme mode must be light, dark, or system.");
            return;
        }

        if (string.Equals(settingKey, AppearanceSettingKeys.AdminLayout, StringComparison.OrdinalIgnoreCase))
        {
            var layout = ReadString(value, "Admin layout");
            if (!AdminLayouts.Contains(layout))
                throw new OnboardingException(400, "invalid-user-setting", "The admin layout is not available.");
            return;
        }

        if (string.Equals(settingKey, AppearanceSettingKeys.Theme, StringComparison.OrdinalIgnoreCase))
        {
            var theme = ReadString(value, "Theme");
            if (theme.Length is < 1 or > 128)
                throw new OnboardingException(400, "invalid-user-setting", "The theme reference is not valid.");
            return;
        }

        if (string.Equals(settingKey, AppearanceSettingKeys.TypographyRoles, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                TypographyRoleContract.ValidateOverrides(value, schemaVersion);
            }
            catch (ArgumentException exception)
            {
                throw new OnboardingException(400, "invalid-user-setting", exception.Message);
            }
            return;
        }

        if (string.Equals(settingKey, AppearanceSettingKeys.Typography, StringComparison.OrdinalIgnoreCase))
        {
            var scale = ReadNumber(value, "Typography");
            if (scale is < 0.6 or > 3.0)
                throw new OnboardingException(400, "invalid-user-setting", "Typography scale must be between 0.6 and 3.0.");
            var stepped = Math.Round(scale * 10) / 10;
            if (Math.Abs(scale - stepped) > 1e-6)
                throw new OnboardingException(400, "invalid-user-setting", "Typography scale must use 0.1 increments.");
        }
    }

    private static void ValidateFavourites(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw new OnboardingException(400, "invalid-user-setting", "Favourites must be a JSON object.");
        if (!value.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array)
            throw new OnboardingException(400, "invalid-user-setting", "Favourites require an items array.");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                throw new OnboardingException(400, "invalid-user-setting", "Each favourite must be an object.");
            if (!item.TryGetProperty("type", out var typeElement) || typeElement.ValueKind != JsonValueKind.String)
                throw new OnboardingException(400, "invalid-user-setting", "Each favourite requires a type.");
            if (!item.TryGetProperty("reference", out var referenceElement) || referenceElement.ValueKind != JsonValueKind.String)
                throw new OnboardingException(400, "invalid-user-setting", "Each favourite requires a reference.");
            var type = typeElement.GetString() ?? "";
            var reference = referenceElement.GetString() ?? "";
            if (type is not ("task" or "report" or "navigation" or "shortcut"))
                throw new OnboardingException(400, "invalid-user-setting", "Favourite type must be task, report, navigation, or shortcut.");
            if (string.IsNullOrWhiteSpace(reference) || reference.Length > 400)
                throw new OnboardingException(400, "invalid-user-setting", "Favourite reference is not valid.");
            var key = type + ":" + reference;
            if (!seen.Add(key))
                throw new OnboardingException(400, "invalid-user-setting", "Favourite references must be unique.");
        }
    }

    private static void ValidateList(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw new OnboardingException(400, "invalid-user-setting", "List preferences must be a JSON object.");
        if (value.TryGetProperty("schemaVersion", out var version) && version.ValueKind == JsonValueKind.Number)
        {
            if (!version.TryGetInt32(out var schema) || schema != 1)
                throw new OnboardingException(400, "invalid-user-setting", "List preference schema version 1 is the supported version.");
        }

        if (value.TryGetProperty("pageSize", out var pageSize) && pageSize.ValueKind == JsonValueKind.Number)
        {
            if (!pageSize.TryGetInt32(out var size) || size is < 1 or > 100)
                throw new OnboardingException(400, "invalid-user-setting", "Page size must be from 1 to 100.");
        }

        if (value.TryGetProperty("density", out var density) && density.ValueKind == JsonValueKind.String)
        {
            var text = density.GetString();
            if (text is not ("comfortable" or "compact" or "standard"))
                throw new OnboardingException(400, "invalid-user-setting", "List density must be comfortable, compact, or standard.");
        }

        ValidateStringArray(value, "visibleColumns");
        ValidateStringArray(value, "columnOrder");
        ValidateStringArray(value, "grouping");
        if (value.TryGetProperty("columnWidths", out var widths) && widths.ValueKind == JsonValueKind.Object)
        {
            foreach (var width in widths.EnumerateObject())
            {
                if (width.Value.ValueKind != JsonValueKind.Number || !width.Value.TryGetInt32(out var pixels) || pixels is < 48 or > 800)
                    throw new OnboardingException(400, "invalid-user-setting", "Column width is outside the supported range.");
            }
        }
    }

    private static void ValidateStringArray(JsonElement value, string name)
    {
        if (!value.TryGetProperty(name, out var array))
            return;
        if (array.ValueKind != JsonValueKind.Array)
            throw new OnboardingException(400, "invalid-user-setting", $"{name} must be an array of strings.");
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
                throw new OnboardingException(400, "invalid-user-setting", $"{name} must contain non-empty strings.");
        }
    }

    private static int ReadInt(JsonElement value, string label)
    {
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            return number;
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("value", out var nested))
            return ReadInt(nested, label);
        throw new OnboardingException(400, "invalid-user-setting", $"{label} must be an integer.");
    }

    private static double ReadNumber(JsonElement value, string label)
    {
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number))
            return number;
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("value", out var nested))
            return ReadNumber(nested, label);
        throw new OnboardingException(400, "invalid-user-setting", $"{label} must be a number.");
    }

    private static string ReadString(JsonElement value, string label)
    {
        if (value.ValueKind == JsonValueKind.String)
            return value.GetString()?.Trim() ?? "";
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("value", out var nested))
            return ReadString(nested, label);
        throw new OnboardingException(400, "invalid-user-setting", $"{label} must be a string.");
    }
}
