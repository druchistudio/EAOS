using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EAOS.SaaSManagement.Themes;

namespace EAOS.SaaSManagement.AdminExperience;

public sealed record AdminExperienceIssue(string Path, string Code, string Message, string Severity)
{
    public bool IsError => Severity == "error";
}

public sealed record AdminExperienceValidationResult(bool Ok, IReadOnlyList<AdminExperienceIssue> Issues)
{
    public int ErrorCount => Issues.Count(issue => issue.IsError);
    public int WarningCount => Issues.Count - ErrorCount;
}

public static class AdminExperienceJson
{
    public const int MaxDocumentBytes = 262_144;

    public static bool TryParseObject(string? json, out JsonElement root, out string? error)
    {
        root = default;
        error = null;
        if (string.IsNullOrWhiteSpace(json)) { error = "Document is empty."; return false; }
        if (Encoding.UTF8.GetByteCount(json) > MaxDocumentBytes) { error = $"Document is larger than {MaxDocumentBytes / 1024} KB."; return false; }
        try
        {
            using var parsed = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 48, AllowTrailingCommas = false });
            if (parsed.RootElement.ValueKind != JsonValueKind.Object) { error = "Document must be a JSON object."; return false; }
            root = parsed.RootElement.Clone();
            return true;
        }
        catch (JsonException exception)
        {
            error = $"Document is not valid JSON: {exception.Message}";
            return false;
        }
    }

    /// <summary>Compact JSON with object keys sorted by ordinal comparison. Equal documents hash equally.</summary>
    public static string Canonical(JsonElement element)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
            Write(writer, element);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void Write(Utf8JsonWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject().OrderBy(item => item.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    Write(writer, property.Value);
                }
                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray()) Write(writer, item);
                writer.WriteEndArray();
                break;
            default:
                element.WriteTo(writer);
                break;
        }
    }

    public static string Sha256Hex(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static string? String(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;

    public static JsonElement? Nested(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var name in path)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(name, out var next)) return null;
            current = next;
        }
        return current;
    }
}

/// <summary>
/// Server-side validation of Admin Experience assets. It is additive to <see cref="ThemeDefinitionValidator"/> and does not replace it.
/// Assets are data only. No asset may carry CSS, HTML, scripts, remote resources, font files, or typography values that fall outside the
/// canonical EAOS typography system.
/// </summary>
public static class AdminExperienceDocumentValidator
{
    private static readonly Regex AssetKey = new("^[a-z0-9][a-z0-9-]{2,63}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex Executable = new(
        @"(<\s*/?\s*(script|style|iframe|object|embed|link|img|svg|meta|base|form)\b)|javascript\s*:|vbscript\s*:|data\s*:\s*(text|application|image)|url\s*\(|@import|@font-face|expression\s*\(|\bon[a-z]{3,}\s*=|\beval\s*\(|\bfunction\s*\(|\bhttps?://",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] TypographyKeys =
    [
        "fontfamily", "fontsize", "fontweight", "lineheight", "letterspacing", "typographyscale", "fontface", "fonts", "font", "typography",
        "headingscale", "textscale", "fonturl", "fontsrc", "texttransform", "fontstretch", "fontstyle", "fontvariation", "fontdisplay"
    ];

    private static readonly string[] RoleProperties = ["id", "fontFamily", "size", "fontWeight", "lineHeight", "letterSpacing", "textTransform", "italic", "inheritsFrom"];
    private static readonly string[] TemplateKeys = ["schemaVersion", "layoutTemplateId", "displayName", "description", "navigation", "sidebar", "topbar", "footer", "rightPanel", "preview"];
    private static readonly string[] TemplateRegionKeys = ["visible", "defaultCollapsed"];
    private static readonly string[] TemplatePreviewKeys = ["summary", "tags"];

    private static readonly string[] AdminPresets = ["enterprise-minimal", "soft-light", "minimal-elevation", "frosted-glass", "midnight-glow", "gradient-pro"];
    private static readonly string[] AdminSurfaceKinds = ["solid", "translucent", "frosted", "gradient", "raised"];
    private static readonly string[] AdminBorderStyles = ["solid", "dashed", "dotted", "transparent", "gradient"];
    private static readonly string[] AdminHoverPresets = ["none", "brighten"];
    private static readonly string[] OverrideKinds = ["card", "panel", "button", "table", "form"];

    public static bool IsValidAssetKey(string? key) => key is not null && AssetKey.IsMatch(key);

    public static AdminExperienceValidationResult Validate(string assetType, string assetKey, JsonElement document, string? displayName, string? description)
    {
        var issues = new List<AdminExperienceIssue>();
        if (!AdminExperienceAssetTypes.IsValid(assetType))
            issues.Add(Error("assetType", "ASSET_TYPE", "Asset type must be Template, Theme, or VisualTreatment."));
        if (!IsValidAssetKey(assetKey))
            issues.Add(Error("assetKey", "ASSET_KEY", "Asset key must be 3 to 64 lowercase letters, digits, or hyphens."));
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 80)
            issues.Add(Error("name", "PREVIEW_NAME", "A display name of 1 to 80 characters is required."));
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 280)
            issues.Add(Error("description", "PREVIEW_DESCRIPTION", "A description of 1 to 280 characters is required for the catalogue preview."));

        ScanExecutable(document, "$", 0, issues);
        switch (assetType)
        {
            case AdminExperienceAssetTypes.Template:
                ValidateTemplate(document, issues);
                break;
            case AdminExperienceAssetTypes.Theme:
                ValidateTheme(assetKey, document, issues);
                break;
            case AdminExperienceAssetTypes.VisualTreatment:
                ValidateTreatment(document, issues);
                break;
        }
        return Finish(issues);
    }

    // -- Common safety ------------------------------------------------------------------------------------------------

    private static void ScanExecutable(JsonElement element, string path, int depth, List<AdminExperienceIssue> issues)
    {
        if (depth > 40 || issues.Count > 200) return;
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (Executable.IsMatch(property.Name))
                        issues.Add(Error($"{path}.{property.Name}", "EXECUTABLE_CONTENT", "Executable, remote, or font-loading content is not allowed in an asset."));
                    ScanExecutable(property.Value, $"{path}.{property.Name}", depth + 1, issues);
                }
                break;
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                    ScanExecutable(item, $"{path}[{index++}]", depth + 1, issues);
                break;
            case JsonValueKind.String:
                var text = element.GetString() ?? "";
                if (Executable.IsMatch(text))
                    issues.Add(Error(path, "EXECUTABLE_CONTENT", "Executable, remote, or font-loading content is not allowed in an asset."));
                break;
        }
    }

    private static void RejectTypographyKeys(JsonElement element, string path, int depth, List<AdminExperienceIssue> issues)
    {
        if (depth > 40 || issues.Count > 200) return;
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (TypographyKeys.Contains(property.Name.ToLowerInvariant(), StringComparer.Ordinal))
                    issues.Add(Error($"{path}.{property.Name}", "TYPOGRAPHY_PROPERTY_FORBIDDEN", "Typography is owned by the canonical EAOS typography system. This asset type cannot define font family, size, weight, line height, letter spacing, or scale."));
                else
                    RejectTypographyKeys(property.Value, $"{path}.{property.Name}", depth + 1, issues);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray()) RejectTypographyKeys(item, $"{path}[{index++}]", depth + 1, issues);
        }
    }

    // -- Template -----------------------------------------------------------------------------------------------------

    private static void ValidateTemplate(JsonElement document, List<AdminExperienceIssue> issues)
    {
        RejectTypographyKeys(document, "$", 0, issues);
        if (!document.TryGetProperty("schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version != AdminRuntimeContract.AssetSchemaVersion)
            issues.Add(Error("schemaVersion", "SCHEMA_VERSION", "Template schemaVersion must be 1."));

        foreach (var property in document.EnumerateObject())
        {
            if (TemplateKeys.Contains(property.Name, StringComparer.Ordinal)) continue;
            var geometry = property.Name.Contains("width", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("height", StringComparison.OrdinalIgnoreCase) || property.Name == "geometry";
            issues.Add(Error(property.Name, geometry ? "GEOMETRY_LOCKED" : "UNSUPPORTED_PROPERTY", geometry
                ? "Shell geometry is locked by the Admin shell. A template cannot change it."
                : "This property is not part of the Admin template schema."));
        }

        var layoutId = AdminExperienceJson.String(document, "layoutTemplateId");
        var layout = AdminRuntimeContract.Layout(layoutId);
        if (layout is null)
        {
            issues.Add(Error("layoutTemplateId", "LAYOUT_UNREGISTERED", "A template must name one registered layout template: " + string.Join(", ", AdminRuntimeContract.Layouts.Select(item => item.Id)) + ". Templates cannot introduce a new layout."));
            return;
        }

        var navigation = AdminExperienceJson.String(document, "navigation");
        if (navigation is not null && navigation != layout.Navigation)
            issues.Add(Error("navigation", "LAYOUT_MISMATCH", $"Navigation placement must be {layout.Navigation} for layout {layout.Id}."));

        foreach (var (region, expectedVisible) in new[] { ("sidebar", true), ("topbar", true), ("footer", true), ("rightPanel", layout.RightPanelVisible) })
        {
            if (!document.TryGetProperty(region, out var node)) continue;
            if (node.ValueKind != JsonValueKind.Object)
            {
                issues.Add(Error(region, "UNSUPPORTED_PROPERTY", $"{region} must be an object."));
                continue;
            }
            foreach (var property in node.EnumerateObject())
            {
                if (!TemplateRegionKeys.Contains(property.Name, StringComparer.Ordinal))
                    issues.Add(Error($"{region}.{property.Name}", "GEOMETRY_LOCKED", "Shell geometry is locked by the Admin shell. A template can only describe visibility and the default collapsed state."));
            }
            if (node.TryGetProperty("visible", out var visible) && visible.ValueKind is JsonValueKind.True or JsonValueKind.False && visible.GetBoolean() != expectedVisible)
                issues.Add(Error($"{region}.visible", "LAYOUT_MISMATCH", $"{region} visibility is fixed by the registered layout {layout.Id}."));
            if (region == "sidebar" && node.TryGetProperty("defaultCollapsed", out var collapsed) && collapsed.ValueKind is JsonValueKind.True or JsonValueKind.False && collapsed.GetBoolean() != layout.SidebarDefaultCollapsed)
                issues.Add(Error("sidebar.defaultCollapsed", "LAYOUT_MISMATCH", $"The sidebar default state is fixed by the registered layout {layout.Id}."));
        }

        if (document.TryGetProperty("preview", out var preview))
        {
            if (preview.ValueKind != JsonValueKind.Object)
                issues.Add(Error("preview", "UNSUPPORTED_PROPERTY", "preview must be an object."));
            else
                foreach (var property in preview.EnumerateObject().Where(item => !TemplatePreviewKeys.Contains(item.Name, StringComparer.Ordinal)))
                    issues.Add(Error($"preview.{property.Name}", "UNSUPPORTED_PROPERTY", "Preview metadata allows summary and tags only."));
        }
    }

    // -- Theme --------------------------------------------------------------------------------------------------------

    private static void ValidateTheme(string assetKey, JsonElement document, List<AdminExperienceIssue> issues)
    {
        var json = document.GetRawText();
        var result = ThemeDefinitionValidator.Validate(json, adminPresetAllowlist: true);
        foreach (var issue in result.Issues)
            issues.Add(new AdminExperienceIssue(issue.Path, issue.Code, issue.Message, issue.Severity));

        if (document.TryGetProperty("themeId", out _) && AdminExperienceJson.String(document, "themeId") != assetKey)
            issues.Add(Error("themeId", "IDENTITY", "themeId must equal the asset key."));

        // Typography: one canonical system. Themes use the existing role contract and nothing else.
        if (!document.TryGetProperty("appearances", out var appearances) || appearances.ValueKind != JsonValueKind.Object) return;
        double? firstScale = null;
        foreach (var mode in new[] { "light", "dark" })
        {
            if (!appearances.TryGetProperty(mode, out var appearance) || appearance.ValueKind != JsonValueKind.Object) continue;
            var path = $"appearances.{mode}";

            foreach (var property in appearance.EnumerateObject())
            {
                var lower = property.Name.ToLowerInvariant();
                if (lower is "fontfamily" or "fontsize" or "fontface" or "fonts" or "font" or "typography" or "headingscale" or "textscale" or "fonturl" or "lineheight" or "letterspacing" or "fontweight")
                    issues.Add(Error($"{path}.{property.Name}", "TYPOGRAPHY_PROPERTY_FORBIDDEN", "Typography is defined by the canonical roles and the single typographyScale. This property is not supported."));
            }

            if (appearance.TryGetProperty("typographyScale", out var scaleElement) && scaleElement.ValueKind == JsonValueKind.Number && scaleElement.TryGetDouble(out var scale))
            {
                if (!AdminRuntimeContract.IsTypographyScale(scale))
                    issues.Add(Error($"{path}.typographyScale", "TYPOGRAPHY_SCALE_RANGE", "Typography scale must be from 0.6 to 3.0 in steps of 0.1."));
                if (firstScale is null) firstScale = scale;
                else if (Math.Abs(firstScale.Value - scale) > 0.000001)
                    issues.Add(Error($"{path}.typographyScale", "TYPOGRAPHY_SCALE_MISMATCH", "Typography scale is one global multiplier. Light and Dark must use the same value."));
            }

            if (appearance.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Object)
            {
                foreach (var role in roles.EnumerateObject())
                {
                    var rolePath = $"{path}.roles.{role.Name}";
                    if (role.Value.ValueKind != JsonValueKind.Object) continue;
                    foreach (var property in role.Value.EnumerateObject())
                    {
                        if (!RoleProperties.Contains(property.Name, StringComparer.Ordinal))
                            issues.Add(Error($"{rolePath}.{property.Name}", "TYPOGRAPHY_PROPERTY_UNSUPPORTED", "This typography property is not part of the canonical role contract."));
                    }
                    var family = AdminExperienceJson.String(role.Value, "fontFamily");
                    if (family is not null && !string.Equals(family, AdminRuntimeContract.ApprovedFontStack, StringComparison.Ordinal))
                        issues.Add(Error($"{rolePath}.fontFamily", "FONT_FAMILY_UNSUPPORTED", "Only the approved EAOS font stack is supported. Remote or custom fonts are not allowed."));
                    if (role.Value.TryGetProperty("fontWeight", out var weight))
                    {
                        if (weight.ValueKind != JsonValueKind.Number || !weight.TryGetInt32(out var w) || w < 100 || w > 900 || w % 100 != 0)
                            issues.Add(Error($"{rolePath}.fontWeight", "TYPOGRAPHY_VALUE", "Font weight must be 100 to 900 in steps of 100."));
                    }
                    if (role.Value.TryGetProperty("lineHeight", out var lineHeight))
                    {
                        if (lineHeight.ValueKind != JsonValueKind.Number || !lineHeight.TryGetDouble(out var lh) || lh < 1 || lh > 2.5)
                            issues.Add(Error($"{rolePath}.lineHeight", "TYPOGRAPHY_VALUE", "Line height must be a unitless number from 1 to 2.5."));
                    }
                    var spacing = AdminExperienceJson.String(role.Value, "letterSpacing");
                    if (spacing is not null && !Regex.IsMatch(spacing, @"^-?(0|0?\.\d{1,3}|[01](\.\d{1,3})?)em$", RegexOptions.CultureInvariant))
                        issues.Add(Error($"{rolePath}.letterSpacing", "TYPOGRAPHY_VALUE", "Letter spacing must be an em value from -1em to 1em."));
                }
            }
        }

        // The Admin Theme Designer exposes a locked pair of Visual Treatment references. Keep them inside the approved list.
        foreach (var mode in new[] { "light", "dark" })
        {
            var treatment = AdminExperienceJson.Nested(appearances, mode, "visualTreatment");
            var presetId = treatment is null ? null : AdminExperienceJson.String(treatment.Value, "presetId");
            if (presetId is not null && !AdminPresets.Contains(presetId, StringComparer.Ordinal))
                issues.Add(Error($"appearances.{mode}.visualTreatment.presetId", "TREATMENT_PRESET_UNAVAILABLE", "This preset is not approved for Admin themes."));
        }
    }

    // -- Visual treatment ---------------------------------------------------------------------------------------------

    private static void ValidateTreatment(JsonElement document, List<AdminExperienceIssue> issues)
    {
        RejectTypographyKeys(document, "$", 0, issues);
        if (!document.TryGetProperty("schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version != 1)
            issues.Add(Error("schemaVersion", "SCHEMA_VERSION", "Visual treatment schemaVersion must be 1."));
        if (AdminExperienceJson.String(document, "context") != "admin")
            issues.Add(Error("context", "CONTEXT", "A catalogue treatment must use the admin context."));
        if (!document.TryGetProperty("admin", out var admin) || admin.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error("admin", "TREATMENT_INVALID", "The admin treatment settings are required."));
            return;
        }
        if (AdminExperienceJson.String(admin, "mode") is not ("light" or "dark"))
            issues.Add(Error("admin.mode", "TREATMENT_INVALID", "mode must be light or dark."));
        if (AdminExperienceJson.String(admin, "activeSlot") is not ("a" or "b"))
            issues.Add(Error("admin.activeSlot", "TREATMENT_INVALID", "activeSlot must be a or b."));
        if (!admin.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error("admin.slots", "TREATMENT_INVALID", "Slots a and b are required."));
            return;
        }
        foreach (var slotId in new[] { "a", "b" })
        {
            if (!slots.TryGetProperty(slotId, out var slot) || slot.ValueKind != JsonValueKind.Object)
            {
                issues.Add(Error($"admin.slots.{slotId}", "TREATMENT_INVALID", "Slot is missing."));
                continue;
            }
            var path = $"admin.slots.{slotId}";
            var presetId = AdminExperienceJson.String(slot, "presetId");
            if (presetId is null || !AdminPresets.Contains(presetId, StringComparer.Ordinal))
                issues.Add(Error($"{path}.presetId", "TREATMENT_PRESET_UNAVAILABLE", "This preset is not approved for the Admin Theme Designer."));
            if (!slot.TryGetProperty("treatment", out var treatment) || treatment.ValueKind != JsonValueKind.Object)
            {
                issues.Add(Error($"{path}.treatment", "TREATMENT_INVALID", "Slot treatment is missing."));
                continue;
            }
            ValidateAdminTreatment(treatment, $"{path}.treatment", issues);
            if (slot.TryGetProperty("overrides", out var overrides) && overrides.ValueKind == JsonValueKind.Object)
            {
                foreach (var item in overrides.EnumerateObject())
                {
                    if (!OverrideKinds.Contains(item.Name, StringComparer.Ordinal))
                        issues.Add(Error($"{path}.overrides.{item.Name}", "TREATMENT_INVALID", "Override kind is not available for Admin."));
                    else if (item.Value.ValueKind == JsonValueKind.Object)
                        ValidateAdminTreatment(item.Value, $"{path}.overrides.{item.Name}", issues);
                }
            }
        }
    }

    /// <summary>Mirrors the Admin restrictions of the Visual Treatment renderer: `adminRestrictionIssues` in `@eaos/ui/treatment`.</summary>
    private static void ValidateAdminTreatment(JsonElement treatment, string path, List<AdminExperienceIssue> issues)
    {
        if (!treatment.TryGetProperty("schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var version) || version != 1)
            issues.Add(Error($"{path}.schemaVersion", "SCHEMA_VERSION", "Treatment schemaVersion must be 1."));
        var surface = AdminExperienceJson.Nested(treatment, "surface");
        if (surface is null)
        {
            issues.Add(Error($"{path}.surface", "TREATMENT_INVALID", "Surface treatment is missing."));
            return;
        }
        var kind = AdminExperienceJson.String(surface.Value, "kind");
        if (kind is null || !AdminSurfaceKinds.Contains(kind, StringComparer.Ordinal))
            issues.Add(Error($"{path}.surface.kind", "ADMIN_RESTRICTION", "This surface kind is not available for Admin."));
        if (Number(surface.Value, "backdropBlurPx") is > 16)
            issues.Add(Error($"{path}.surface.backdropBlurPx", "ADMIN_RESTRICTION", "Admin backdrop blur is limited to 16px."));
        if (Number(surface.Value, "elevation") is > 3)
            issues.Add(Error($"{path}.surface.elevation", "ADMIN_RESTRICTION", "Admin elevation is limited to level 3."));
        if (AdminExperienceJson.Nested(surface.Value, "gradient", "type") is { ValueKind: JsonValueKind.String } gradientType && gradientType.GetString() == "mesh"
            || AdminExperienceJson.Nested(surface.Value, "overlay", "type") is { ValueKind: JsonValueKind.String } overlayType && overlayType.GetString() == "mesh")
            issues.Add(Error($"{path}.surface", "ADMIN_RESTRICTION", "Mesh gradients are not available for Admin."));

        var border = AdminExperienceJson.Nested(treatment, "border");
        if (border is not null)
        {
            var style = AdminExperienceJson.String(border.Value, "style");
            if (style is null || !AdminBorderStyles.Contains(style, StringComparer.Ordinal))
                issues.Add(Error($"{path}.border.style", "ADMIN_RESTRICTION", "This border style is not available for Admin."));
            if (border.Value.TryGetProperty("sides", out var sides) && sides.ValueKind == JsonValueKind.Object)
                issues.Add(Error($"{path}.border.sides", "ADMIN_RESTRICTION", "Per-side borders are not available for Admin."));
        }
        var shadow = AdminExperienceJson.Nested(treatment, "shadow");
        if (shadow is not null && shadow.Value.TryGetProperty("neumorphic", out var neumorphic) && neumorphic.ValueKind == JsonValueKind.Object)
            issues.Add(Error($"{path}.shadow.neumorphic", "ADMIN_RESTRICTION", "Neumorphism is not available for Admin."));
        var decoration = AdminExperienceJson.Nested(treatment, "decoration");
        if (decoration is not null)
        {
            if (decoration.Value.TryGetProperty("noise", out var noise) && noise.ValueKind == JsonValueKind.True)
                issues.Add(Error($"{path}.decoration.noise", "ADMIN_RESTRICTION", "Noise overlays are not available for Admin."));
            var shape = AdminExperienceJson.String(decoration.Value, "shape");
            if (shape is not null && shape != "none")
                issues.Add(Error($"{path}.decoration.shape", "ADMIN_RESTRICTION", "Decorative shapes are not available for Admin."));
        }
        var interaction = AdminExperienceJson.Nested(treatment, "interaction");
        if (interaction is not null)
        {
            var hover = AdminExperienceJson.String(interaction.Value, "hoverPreset");
            if (hover is not null && !AdminHoverPresets.Contains(hover, StringComparer.Ordinal))
                issues.Add(Error($"{path}.interaction.hoverPreset", "ADMIN_RESTRICTION", "Admin hover is limited to none or brighten."));
            foreach (var state in new[] { "hover", "focus", "active", "selected" })
            {
                var node = AdminExperienceJson.Nested(interaction.Value, state);
                if (node is not null && node.Value.ValueKind == JsonValueKind.Object && (Number(node.Value, "translateY") is not (null or 0) || Number(node.Value, "scale") is not (null or 0)))
                    issues.Add(Error($"{path}.interaction.{state}", "ADMIN_RESTRICTION", "Transform effects are not available for Admin."));
            }
        }
    }

    private static double? Number(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.Number && property.TryGetDouble(out var value) ? value : null;

    private static AdminExperienceIssue Error(string path, string code, string message) => new(path, code, message, "error");

    private static AdminExperienceValidationResult Finish(List<AdminExperienceIssue> issues)
    {
        // The same problem can be reported by both the shared theme validator and the additive checks. Keep the first.
        var distinct = issues.DistinctBy(issue => (issue.Path, issue.Code, issue.Severity)).ToList();
        return new AdminExperienceValidationResult(distinct.All(issue => !issue.IsError), distinct);
    }
}
