using System.Text.Json;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.SaaSManagement.AppConfiguration;

public static class AdminThemeConfigurationRules
{
    public const string ConfigurationKey = "theme.admin";

    private static readonly HashSet<string> ApprovedPresets = new(StringComparer.Ordinal)
    {
        "enterprise-minimal",
        "soft-light",
        "minimal-elevation",
        "frosted-glass",
        "midnight-glow",
        "gradient-pro"
    };

    public static bool TryValidate(JsonElement value, out FieldError error)
    {
        error = new FieldError("value", "THEME_INVALID", "Admin theme document is not a supported schema 1 application theme.");
        if (value.ValueKind != JsonValueKind.Object)
            return false;
        if (!TryNumber(value, "schemaVersion", out var schemaVersion) || schemaVersion != 1)
            return false;
        if (Text(value, "context") != "admin")
            return false;
        if (value.TryGetProperty("elements", out var elements) && (elements.ValueKind != JsonValueKind.Array || elements.GetArrayLength() != 0))
            return false;
        if (value.TryGetProperty("customPresets", out var presets) && (presets.ValueKind != JsonValueKind.Array || presets.GetArrayLength() != 0))
            return false;
        if (!value.TryGetProperty("admin", out var admin) || admin.ValueKind != JsonValueKind.Object)
            return false;
        if (Text(admin, "mode") is not ("light" or "dark"))
            return false;
        if (Text(admin, "activeSlot") is not ("a" or "b"))
            return false;
        if (!admin.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Object)
            return false;
        if (!ApprovedSlot(slots, "a") || !ApprovedSlot(slots, "b"))
            return false;
        if (ContainsUnsafeText(value))
            return false;
        error = new FieldError("value", "VALUE_INVALID", "Value does not match the declared type.");
        return true;
    }

    private static bool ApprovedSlot(JsonElement slots, string name)
    {
        if (!slots.TryGetProperty(name, out var slot) || slot.ValueKind != JsonValueKind.Object)
            return false;
        var presetId = Text(slot, "presetId");
        return presetId is not null && ApprovedPresets.Contains(presetId);
    }

    private static bool ContainsUnsafeText(JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in value.EnumerateObject())
                {
                    if (Unsafe(property.Name) || ContainsUnsafeText(property.Value))
                        return true;
                }
                return false;
            case JsonValueKind.Array:
                foreach (var item in value.EnumerateArray())
                {
                    if (ContainsUnsafeText(item))
                        return true;
                }
                return false;
            case JsonValueKind.String:
                return Unsafe(value.GetString());
            default:
                return false;
        }
    }

    private static bool Unsafe(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        return text.Contains("url(", StringComparison.OrdinalIgnoreCase)
            || text.Contains("expression(", StringComparison.OrdinalIgnoreCase)
            || text.Contains("javascript:", StringComparison.OrdinalIgnoreCase)
            || text.Contains("@import", StringComparison.OrdinalIgnoreCase)
            || text.Contains('<')
            || text.Contains('>')
            || text.Contains(';');
    }

    private static string? Text(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String)
            return null;
        return property.GetString();
    }

    private static bool TryNumber(JsonElement element, string name, out int number)
    {
        number = 0;
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.Number)
            return false;
        return property.TryGetInt32(out number);
    }
}
