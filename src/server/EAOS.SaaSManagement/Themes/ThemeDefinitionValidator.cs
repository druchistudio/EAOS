using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EAOS.SaaSManagement.Themes;

public static class ThemeDefinitionValidator
{
    private static readonly Regex Hex = new("^#[0-9a-f]{6}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex ThemeKey = new("^[a-z0-9][a-z0-9-]{2,63}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex Length = new("^(?:0|[1-9]\\d*)(?:\\.\\d+)?(?:px|rem)$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly string[] Palettes = ["primary", "secondary", "accent", "neutral", "custom"];
    private static readonly string[] Shades = ["50", "100", "200", "300", "400", "500", "600", "700", "800", "900"];
    private static readonly string[] Sizes = ["xs", "sm", "md", "lg", "xl", "xxl"];
    private static readonly string[] Roles =
    [
        "application-name-text", "page-header-text", "page-description-text", "section-header-text", "section-description-text",
        "panel-title-text", "primary-content-text", "secondary-content-text", "card-title-text", "card-description-text",
        "navigation-text", "navigation-group-text", "breadcrumb-text", "tab-text", "button-text", "form-label-text",
        "input-text", "placeholder-text", "helper-text", "table-header-text", "table-cell-text", "badge-text",
        "caption-text", "footer-status-text", "tooltip-text"
    ];
    private static readonly string[] AdminPresets =
    [
        "enterprise-minimal", "soft-light", "minimal-elevation", "frosted-glass", "midnight-glow", "gradient-pro"
    ];
    private static readonly string[] SemanticKeys =
    [
        "primary", "primaryForeground", "secondary", "secondaryForeground", "accent", "accentForeground",
        "surface", "surfaceForeground", "background", "foreground", "successBackground", "successForeground", "successBorder",
        "warningBackground", "warningForeground", "warningBorder", "errorBackground", "errorForeground", "errorBorder",
        "infoBackground", "infoForeground", "infoBorder", "mutedBackground", "mutedForeground", "border", "subtleBorder",
        "ring", "disabledForeground", "placeholderForeground", "overlay", "selectionBackground", "selectionForeground"
    ];

    public static string Hash(string payload)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }

    public static ThemeValidationResult Validate(string payload, bool adminPresetAllowlist)
    {
        var issues = new List<ThemeIssue>();
        JsonElement theme;
        try
        {
            theme = JsonDocument.Parse(payload).RootElement;
        }
        catch (JsonException)
        {
            issues.Add(Error("(schema)", "SCHEMA_VERSION", "Theme definition must be a JSON object."));
            return Finish(issues);
        }
        if (theme.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error("(schema)", "SCHEMA_VERSION", "Theme definition must be a JSON object."));
            return Finish(issues);
        }
        if (theme.TryGetProperty("tenantId", out _))
            issues.Add(Error("tenantId", "TENANT_IDENTITY_REJECTED", "A browser-supplied tenant id is not accepted."));
        if (!theme.TryGetProperty("schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var schemaVersion) || schemaVersion != 1)
            issues.Add(Error("(schema)", "SCHEMA_VERSION", "Unsupported theme schema version."));
        var themeId = String(theme, "themeId");
        var themeName = String(theme, "themeName");
        if (themeId is null || !ThemeKey.IsMatch(themeId) || string.IsNullOrWhiteSpace(themeName) || themeName.Trim().Length > 80 || !theme.TryGetProperty("themeVersion", out var version) || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var themeVersion) || themeVersion < 1)
            issues.Add(Error("themeId", "IDENTITY", "Theme identity, name, or version is invalid."));
        var description = String(theme, "description") ?? "";
        if (description.Length > 280)
            issues.Add(Error("description", "IDENTITY", "Description is longer than 280 characters."));
        if (String(theme, "ownerType") != "eaos")
            issues.Add(Error("ownerType", "OWNER", "This catalogue accepts EAOS-owned themes only."));
        if (string.IsNullOrWhiteSpace(String(theme, "ownerId")))
            issues.Add(Error("ownerId", "IDENTITY", "Owner id is empty."));
        var applicability = String(theme, "applicability");
        if (applicability is not ("admin" or "cms"))
            issues.Add(Error("applicability", "CONTEXT", "Applicability must be admin or cms."));
        if (!theme.TryGetProperty("appearances", out var appearances) || appearances.ValueKind != JsonValueKind.Object
            || !appearances.TryGetProperty("light", out var light) || light.ValueKind != JsonValueKind.Object
            || !appearances.TryGetProperty("dark", out var dark) || dark.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error("appearances", "APPEARANCE_MISSING", "Light and Dark appearances are both required."));
            return Finish(issues);
        }
        ValidateAppearance(light, "appearances.light", adminPresetAllowlist || applicability == "admin", issues);
        ValidateAppearance(dark, "appearances.dark", adminPresetAllowlist || applicability == "admin", issues);
        ContrastAppearance(light, "appearances.light", issues);
        ContrastAppearance(dark, "appearances.dark", issues);
        issues.Add(Warning("contrast", "CONTRAST_UNCLAIMED", "Contrast figures are measurements of resolved pairs. They are not a WCAG conformance claim."));
        return Finish(issues);
    }

    private static void ValidateAppearance(JsonElement appearance, string path, bool adminAllowlist, List<ThemeIssue> issues)
    {
        if (!appearance.TryGetProperty("palettes", out var palettes) || palettes.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error($"{path}.palettes", "PALETTE_SHADE", "Palette is missing."));
        }
        else
        {
            foreach (var paletteId in Palettes)
            {
                if (!palettes.TryGetProperty(paletteId, out var palette) || palette.ValueKind != JsonValueKind.Object || string.IsNullOrWhiteSpace(String(palette, "displayName")))
                {
                    issues.Add(Error($"{path}.palettes.{paletteId}", "PALETTE_SHADE", "Palette is missing."));
                    continue;
                }
                if (!palette.TryGetProperty("shades", out var shades) || shades.ValueKind != JsonValueKind.Object)
                {
                    issues.Add(Error($"{path}.palettes.{paletteId}", "PALETTE_SHADE", "Palette is missing."));
                    continue;
                }
                foreach (var shade in Shades)
                {
                    var value = String(shades, shade);
                    if (value is null || !Hex.IsMatch(value))
                        issues.Add(Error($"{path}.palettes.{paletteId}.{shade}", "PALETTE_SHADE", "Shade must be a #RRGGBB color."));
                }
            }
        }
        if (!Hex.IsMatch(String(appearance, "white") ?? "") || !Hex.IsMatch(String(appearance, "black") ?? ""))
            issues.Add(Error($"{path}.utilities", "PALETTE_SHADE", "White and black utilities must be #RRGGBB colors."));
        if (!appearance.TryGetProperty("typographyScale", out var scaleElement) || scaleElement.ValueKind != JsonValueKind.Number || !scaleElement.TryGetDouble(out var scale))
            issues.Add(Error($"{path}.typographyScale", "TYPOGRAPHY_SCALE_RANGE", "Typography scale must be from 0.6 to 3.0."));
        else
            ValidateScale(scale, path, issues);
        ValidateRoles(appearance, path, issues);
        ValidateRadius(appearance, path, issues);
        ValidateLayout(appearance, path, issues);
        ValidateSemantic(appearance, path, issues);
        if (appearance.TryGetProperty("navigation", out var navigation))
            WalkColors(appearance, navigation, $"{path}.navigation", issues);
        if (appearance.TryGetProperty("components", out var components))
            WalkColors(appearance, components, $"{path}.components", issues);
        var footerActive = Nested(appearance, "navigation", "footer", "states", "active", "background");
        if (footerActive is not null && String(footerActive.Value, "source") == "ref")
            issues.Add(Warning($"{path}.navigation.footer.states.active.background", "ACTIVE_STEP_UNRESOLVED", "Active navigation color cannot move one palette step."));
        if (!appearance.TryGetProperty("visualTreatment", out var treatment) || treatment.ValueKind != JsonValueKind.Object || Number(treatment, "schemaVersion") != 1 || string.IsNullOrWhiteSpace(String(treatment, "presetId")))
            issues.Add(Error($"{path}.visualTreatment", "TREATMENT_INVALID", "Visual treatment reference is incomplete."));
        else if (adminAllowlist && !AdminPresets.Contains(String(treatment, "presetId"), StringComparer.Ordinal))
            issues.Add(Error($"{path}.visualTreatment.presetId", "TREATMENT_PRESET_UNAVAILABLE", "This preset is not approved for the Admin Theme Designer."));
    }

    private static void ValidateScale(double scale, string path, List<ThemeIssue> issues)
    {
        if (scale < 0.6 || scale > 3)
        {
            issues.Add(Error($"{path}.typographyScale", "TYPOGRAPHY_SCALE_RANGE", "Typography scale must be from 0.6 to 3.0."));
            return;
        }
        var tenths = Math.Round(scale * 10, MidpointRounding.AwayFromZero);
        if (Math.Abs(scale * 10 - tenths) > 0.000001)
            issues.Add(Error($"{path}.typographyScale", "TYPOGRAPHY_SCALE_STEP", "Typography scale must use a 0.1 step."));
    }

    private static void ValidateRoles(JsonElement appearance, string path, List<ThemeIssue> issues)
    {
        if (!appearance.TryGetProperty("roles", out var roles) || roles.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error($"{path}.roles", "TYPOGRAPHY_ROLE", "Typography role is missing or has an unknown size."));
            return;
        }
        foreach (var roleId in Roles)
        {
            if (!roles.TryGetProperty(roleId, out var role) || role.ValueKind != JsonValueKind.Object || !Sizes.Contains(String(role, "size"), StringComparer.Ordinal))
            {
                issues.Add(Error($"{path}.roles.{roleId}", "TYPOGRAPHY_ROLE", "Typography role is missing or has an unknown size."));
                continue;
            }
            var parent = String(role, "inheritsFrom");
            if (parent is not null && !roles.TryGetProperty(parent, out _))
                issues.Add(Error($"{path}.roles.{roleId}", "REFERENCE_UNKNOWN", "Typography role inheritance target is missing."));
            if (parent is not null && Cycle(roles, roleId))
                issues.Add(Error($"{path}.roles.{roleId}", "INHERITANCE_CYCLE", "Typography role inheritance cycles."));
        }
    }

    private static bool Cycle(JsonElement roles, string start)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var current = start;
        while (true)
        {
            if (!seen.Add(current)) return true;
            if (!roles.TryGetProperty(current, out var role)) return false;
            var parent = String(role, "inheritsFrom");
            if (parent is null) return false;
            current = parent;
        }
    }

    private static void ValidateRadius(JsonElement appearance, string path, List<ThemeIssue> issues)
    {
        var radius = Nested(appearance, "components", "radiusScale");
        if (radius is null || String(radius.Value, "md") != "6px" || String(radius.Value, "lg") != "12px" || String(radius.Value, "xl") != "16px"
            || String(radius.Value, "none") != "0px" || String(radius.Value, "xs") != "2px" || String(radius.Value, "sm") != "4px" || String(radius.Value, "full") != "9999px")
            issues.Add(Error($"{path}.components.radiusScale", "RADIUS_LOCKED", "Profile radii 6px, 12px, and 16px are locked."));
    }

    private static void ValidateLayout(JsonElement appearance, string path, List<ThemeIssue> issues)
    {
        if (!appearance.TryGetProperty("layout", out var layout) || layout.ValueKind != JsonValueKind.Object
            || !Length.IsMatch(String(layout, "topBarHeight") ?? "") || !Length.IsMatch(String(layout, "sidebarWidth") ?? ""))
            issues.Add(Error($"{path}.layout", "IDENTITY", "Layout dimensions must be px or rem lengths."));
        else
        {
            var density = String(layout, "density");
            var elevation = String(layout, "elevation");
            var motion = String(layout, "motion");
            if (density is not ("compact" or "comfortable" or "spacious") || elevation is not ("flat" or "soft" or "raised" or "floating") || motion is not ("reduced" or "snappy" or "smooth" or "dramatic"))
                issues.Add(Error($"{path}.layout", "IDENTITY", "Density, elevation, or motion is not an accepted value."));
        }
    }

    private static void ValidateSemantic(JsonElement appearance, string path, List<ThemeIssue> issues)
    {
        if (!appearance.TryGetProperty("semantic", out var semantic) || semantic.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error($"{path}.semantic", "REFERENCE_UNKNOWN", "Semantic color does not resolve."));
            return;
        }
        foreach (var key in SemanticKeys)
        {
            if (!semantic.TryGetProperty(key, out var color) || !Resolves(appearance, color, []))
                issues.Add(Error($"{path}.semantic.{key}", "REFERENCE_UNKNOWN", "Semantic color does not resolve."));
        }
    }

    private static void WalkColors(JsonElement appearance, JsonElement node, string path, List<ThemeIssue> issues)
    {
        if (node.ValueKind != JsonValueKind.Object) return;
        if (node.TryGetProperty("source", out _))
        {
            if (!Resolves(appearance, node, []))
                issues.Add(Error(path, "REFERENCE_UNKNOWN", "Theme color does not resolve."));
            return;
        }
        foreach (var property in node.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Object)
                WalkColors(appearance, property.Value, $"{path}.{property.Name}", issues);
        }
    }

    private static bool Resolves(JsonElement appearance, JsonElement color, HashSet<string> stack)
    {
        var source = String(color, "source");
        if (source == "hex") return Hex.IsMatch(String(color, "value") ?? "");
        if (source == "utility")
        {
            var utility = String(color, "utility");
            return utility == "white" ? Hex.IsMatch(String(appearance, "white") ?? "") : utility == "black" && Hex.IsMatch(String(appearance, "black") ?? "");
        }
        if (source == "palette")
        {
            var palette = String(color, "palette");
            var shade = String(color, "shade");
            if (palette is null || shade is null || !appearance.TryGetProperty("palettes", out var palettes) || !palettes.TryGetProperty(palette, out var paletteNode))
                return false;
            if (!paletteNode.TryGetProperty("shades", out var shades)) return false;
            return Hex.IsMatch(String(shades, shade) ?? "");
        }
        if (source == "ref")
        {
            var reference = String(color, "ref");
            if (reference is null || !reference.StartsWith("semantic.", StringComparison.Ordinal) || !stack.Add(reference)) return false;
            var key = reference["semantic.".Length..];
            if (!appearance.TryGetProperty("semantic", out var semantic) || !semantic.TryGetProperty(key, out var target)) return false;
            return Resolves(appearance, target, stack);
        }
        return false;
    }

    private static void ContrastAppearance(JsonElement appearance, string path, List<ThemeIssue> issues)
    {
        if (!appearance.TryGetProperty("semantic", out var semantic) || semantic.ValueKind != JsonValueKind.Object) return;
        ContrastSemantic(appearance, semantic, path, "primaryForeground", "primary", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "secondaryForeground", "secondary", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "accentForeground", "accent", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "surfaceForeground", "surface", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "foreground", "background", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "successForeground", "successBackground", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "warningForeground", "warningBackground", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "errorForeground", "errorBackground", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "infoForeground", "infoBackground", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "mutedForeground", "mutedBackground", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "placeholderForeground", "surface", 4.5, issues);
        ContrastSemantic(appearance, semantic, path, "ring", "surface", 3, issues);
        ContrastNode(appearance, path, ["navigation", "sidebar"], "foreground", "background", 4.5, issues);
        ContrastNode(appearance, path, ["navigation", "sidebar"], "selectedForeground", "selectedBackground", 4.5, issues);
        ContrastNode(appearance, path, ["navigation", "topBar"], "foreground", "background", 4.5, issues);
        ContrastNode(appearance, path, ["navigation", "rightPanel"], "foreground", "background", 4.5, issues);
        ContrastNode(appearance, path, ["navigation", "footer"], "foreground", "background", 4.5, issues);
        ContrastNode(appearance, path, ["components"], "inputForeground", "inputBackground", 4.5, issues);
    }

    private static void ContrastSemantic(JsonElement appearance, JsonElement semantic, string path, string foregroundName, string backgroundName, double minimum, List<ThemeIssue> issues)
    {
        if (!semantic.TryGetProperty(foregroundName, out var foreground) || !semantic.TryGetProperty(backgroundName, out var background)) return;
        JudgeContrast(appearance, $"{path}.semantic.{foregroundName}", foregroundName, backgroundName, foreground, background, minimum, issues);
    }

    private static void ContrastNode(JsonElement appearance, string path, string[] location, string foregroundName, string backgroundName, double minimum, List<ThemeIssue> issues)
    {
        var node = Nested(appearance, location);
        if (node is null || !node.Value.TryGetProperty(foregroundName, out var foreground) || !node.Value.TryGetProperty(backgroundName, out var background)) return;
        JudgeContrast(appearance, $"{path}.{string.Join('.', location)}.{foregroundName}", foregroundName, backgroundName, foreground, background, minimum, issues);
    }

    private static void JudgeContrast(JsonElement appearance, string path, string foregroundName, string backgroundName, JsonElement foreground, JsonElement background, double minimum, List<ThemeIssue> issues)
    {
        var foregroundHex = ResolveHex(appearance, foreground, []);
        var backgroundHex = ResolveHex(appearance, background, []);
        if (foregroundHex is null || backgroundHex is null)
        {
            issues.Add(Warning(path, "CONTRAST_UNRESOLVED", $"{foregroundName} on {backgroundName} could not be resolved to #RRGGBB. Alpha colors and unresolved references are not measured, and neither color is changed."));
            return;
        }
        var ratio = ContrastRatio(foregroundHex, backgroundHex);
        if (ratio is null || ratio >= minimum) return;
        var measured = ratio.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        var threshold = minimum.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        issues.Add(Warning(path, "CONTRAST_BELOW_THRESHOLD", $"{foregroundName} on {backgroundName} is {measured}:1. The checked minimum for this pair is {threshold}:1. Increase the lightness difference. Neither color is changed. This is not a WCAG conformance claim."));
    }

    private static string? ResolveHex(JsonElement appearance, JsonElement color, HashSet<string> stack)
    {
        var source = String(color, "source");
        if (source == "hex")
        {
            var value = String(color, "value");
            return value is not null && Hex.IsMatch(value) ? value : null;
        }
        if (source == "utility")
        {
            var utility = String(color, "utility");
            var value = utility == "white" ? String(appearance, "white") : utility == "black" ? String(appearance, "black") : null;
            return value is not null && Hex.IsMatch(value) ? value : null;
        }
        if (source == "palette")
        {
            var palette = String(color, "palette");
            var shade = String(color, "shade");
            if (palette is null || shade is null || !appearance.TryGetProperty("palettes", out var palettes) || !palettes.TryGetProperty(palette, out var paletteNode) || !paletteNode.TryGetProperty("shades", out var shades))
                return null;
            var value = String(shades, shade);
            return value is not null && Hex.IsMatch(value) ? value : null;
        }
        if (source == "ref")
        {
            var reference = String(color, "ref");
            if (reference is null || !reference.StartsWith("semantic.", StringComparison.Ordinal) || !stack.Add(reference)) return null;
            var key = reference["semantic.".Length..];
            if (!appearance.TryGetProperty("semantic", out var semantic) || !semantic.TryGetProperty(key, out var target)) return null;
            return ResolveHex(appearance, target, stack);
        }
        return null;
    }

    private static double? ContrastRatio(string foreground, string background)
    {
        var fg = Rgb(foreground);
        var bg = Rgb(background);
        if (fg is null || bg is null) return null;
        var lighter = Math.Max(Luminance(fg.Value), Luminance(bg.Value));
        var darker = Math.Min(Luminance(fg.Value), Luminance(bg.Value));
        return Math.Round((lighter + 0.05) / (darker + 0.05), 2);
    }

    private static (int R, int G, int B)? Rgb(string hex)
    {
        if (!Hex.IsMatch(hex)) return null;
        return (Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16));
    }

    private static double Luminance((int R, int G, int B) color)
    {
        double Channel(int value)
        {
            var srgb = value / 255d;
            return srgb <= 0.04045 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
    }

    private static ThemeValidationResult Finish(List<ThemeIssue> issues)
    {
        var blocking = issues.Where(issue => issue.Severity == "error").ToArray();
        return new ThemeValidationResult(blocking.Length == 0, issues);
    }

    private static ThemeIssue Error(string path, string code, string message) => new(path, code, message, "error");
    private static ThemeIssue Warning(string path, string code, string message) => new(path, code, message, "warning");

    private static string? String(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String) return null;
        return property.GetString();
    }

    private static int? Number(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out var value)) return null;
        return value;
    }

    private static JsonElement? Nested(JsonElement element, params string[] path)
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

public sealed record ThemeIssue(string Path, string Code, string Message, string Severity);

public sealed record ThemeValidationResult(bool Ok, IReadOnlyList<ThemeIssue> Issues)
{
    public string ToJson()
    {
        var payload = new
        {
            ok = Ok,
            issues = Issues.Select(issue => new { path = issue.Path, code = issue.Code, message = issue.Message, severity = issue.Severity })
        };
        return JsonSerializer.Serialize(payload);
    }
}

internal static class ThemePayload
{
    public static string Stamp(string payload, string themeKey, string ownerId, int version, string status)
    {
        var node = JsonNode(payload);
        node["schemaVersion"] = 1;
        node["themeId"] = themeKey;
        node["ownerType"] = "eaos";
        node["ownerId"] = ownerId;
        node["scope"] = "global";
        node["themeVersion"] = version;
        node["status"] = status;
        node.Remove("tenantId");
        return node.ToJsonString();
    }

    public static string? ThemeKey(string payload) => Text(JsonNode(payload), "themeId");
    public static string? Name(string payload) => Text(JsonNode(payload), "themeName")?.Trim();
    public static string Description(string payload) => Text(JsonNode(payload), "description") ?? "";
    public static string Applicability(string payload) => Text(JsonNode(payload), "applicability") ?? "";
    public static bool DeclaresTenant(JsonElement body)
        => body.TryGetProperty("tenantId", out _) || body.TryGetProperty("ownerType", out var owner) && owner.ValueKind == JsonValueKind.String && owner.GetString() == "tenant"
           || body.TryGetProperty("scope", out var scope) && scope.ValueKind == JsonValueKind.String && scope.GetString() == "tenant"
           || body.TryGetProperty("definition", out var definition) && definition.ValueKind == JsonValueKind.Object && (
                definition.TryGetProperty("tenantId", out _)
                || definition.TryGetProperty("ownerType", out var definedOwner) && definedOwner.GetString() == "tenant"
                || definition.TryGetProperty("scope", out var definedScope) && definedScope.GetString() == "tenant");

    private static System.Text.Json.Nodes.JsonObject JsonNode(string payload)
        => System.Text.Json.Nodes.JsonNode.Parse(payload) as System.Text.Json.Nodes.JsonObject ?? throw new JsonException("Theme definition must be an object.");

    private static string? Text(System.Text.Json.Nodes.JsonObject node, string name)
        => node[name] is System.Text.Json.Nodes.JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
}
