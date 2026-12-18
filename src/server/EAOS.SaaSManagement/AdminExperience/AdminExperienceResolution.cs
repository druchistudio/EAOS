using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EAOS.SaaSManagement.AdminExperience;

public readonly record struct AdminSemVer(int Major, int Minor, int Patch) : IComparable<AdminSemVer>
{
    private static readonly Regex Pattern = new(@"^(0|[1-9]\d{0,5})\.(0|[1-9]\d{0,5})\.(0|[1-9]\d{0,5})$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool TryParse(string? value, out AdminSemVer result)
    {
        result = default;
        if (value is null) return false;
        var match = Pattern.Match(value);
        if (!match.Success) return false;
        result = new AdminSemVer(int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture));
        return true;
    }

    public int CompareTo(AdminSemVer other)
    {
        var major = Major.CompareTo(other.Major);
        if (major != 0) return major;
        var minor = Minor.CompareTo(other.Minor);
        return minor != 0 ? minor : Patch.CompareTo(other.Patch);
    }

    public override string ToString() => $"{Major}.{Minor}.{Patch}";
    public static bool operator >(AdminSemVer left, AdminSemVer right) => left.CompareTo(right) > 0;
    public static bool operator <(AdminSemVer left, AdminSemVer right) => left.CompareTo(right) < 0;
    public static bool operator >=(AdminSemVer left, AdminSemVer right) => left.CompareTo(right) >= 0;
    public static bool operator <=(AdminSemVer left, AdminSemVer right) => left.CompareTo(right) <= 0;
}

/// <summary>An immutable read model of one catalogue version. It carries the document so that a client can render it without further calls.</summary>
public sealed record AdminAssetVersionView(
    string AssetType,
    string AssetKey,
    Guid VersionId,
    string Version,
    string Status,
    string Name,
    string Description,
    string Checksum,
    JsonElement Document,
    string RuntimeMin,
    int RuntimeMaxMajor,
    AdminPublicationScope Scope,
    IReadOnlyList<AdminAssetReference> References,
    DateTimeOffset? PublishedAtUtc,
    Guid? ReplacementVersionId);

public sealed record AdminApplicationPolicyView(
    string ApplicationCode,
    AdminAssetRef? DefaultTemplate,
    AdminAssetRef? DefaultTheme,
    IReadOnlyList<AdminAssetRef> AllowedTemplates,
    IReadOnlyList<AdminAssetRef> AllowedThemes,
    IReadOnlyList<AdminAssetRef> AllowedTreatments,
    bool AllowTenantTemplateSelection,
    bool AllowTenantThemeSelection,
    bool AllowTenantThemeCustomization,
    bool AllowTenantTreatmentCustomization,
    bool AllowUserOverride,
    string ETag);

/// <summary>An explicit choice made by a tenant or a user. Null members mean "follow the level above".</summary>
public sealed record AdminSelection(AdminAssetReference? Template, AdminAssetReference? Theme, AdminAssetReference? Treatment, JsonElement? ThemeOverrides, JsonElement? TreatmentOverrides);

public sealed record AdminDiagnostic(string Code, string Layer, string Message);

public sealed record AdminEffectiveAsset(string AssetType, string AssetKey, Guid? VersionId, string? Version, string Source, string? Checksum, string? Status);

public sealed record AdminResolution(
    AdminEffectiveAsset Template,
    string LayoutTemplateId,
    AdminEffectiveAsset Theme,
    AdminEffectiveAsset? Treatment,
    JsonElement? ThemeOverrides,
    JsonElement? TreatmentOverrides,
    IReadOnlyList<AdminDiagnostic> Diagnostics);

public sealed record AdminResolutionInput(
    string ApplicationCode,
    string? TenantId,
    AdminApplicationPolicyView? Policy,
    IReadOnlyDictionary<Guid, AdminAssetVersionView> Versions,
    AdminSelection? Tenant,
    AdminSelection? User);

/// <summary>
/// Pure server-side resolver. Precedence: platform fallback, application default, tenant (when permitted), user (when permitted).
/// Every layer is checked for compatibility. A layer that cannot be used is skipped with a diagnostic and the layer below stays in effect.
/// </summary>
public static class AdminExperienceResolver
{
    public static AdminResolution Resolve(AdminResolutionInput input)
    {
        var diagnostics = new List<AdminDiagnostic>();
        var policy = input.Policy;

        var template = new AdminEffectiveAsset(AdminExperienceAssetTypes.Template, AdminRuntimeContract.PlatformFallbackTemplateKey, null, null, "platform-fallback", null, null);
        var layoutId = AdminRuntimeContract.PlatformFallbackTemplateKey;
        var theme = new AdminEffectiveAsset(AdminExperienceAssetTypes.Theme, AdminRuntimeContract.PlatformFallbackThemeKey, null, null, "platform-fallback", null, null);
        AdminEffectiveAsset? treatment = null;

        if (policy?.DefaultTemplate is { VersionId: { } defaultTemplateVersion })
        {
            var view = Use(input, AdminExperienceAssetTypes.Template, policy.DefaultTemplate.AssetKey, defaultTemplateVersion, "application-default", diagnostics, requirePublished: false);
            if (view is not null) { template = Effective(view, "application-default"); layoutId = LayoutOf(view) ?? layoutId; }
        }
        if (policy?.DefaultTheme is { VersionId: { } defaultThemeVersion })
        {
            var view = Use(input, AdminExperienceAssetTypes.Theme, policy.DefaultTheme.AssetKey, defaultThemeVersion, "application-default", diagnostics, requirePublished: false);
            if (view is not null) { theme = Effective(view, "application-default"); treatment = TreatmentOfTheme(input, view, "application-default", diagnostics); }
        }

        JsonElement? themeOverrides = null;
        JsonElement? treatmentOverrides = null;

        void Apply(AdminSelection? selection, string layer, bool allowTemplate, bool allowThemeSelection, bool allowThemeCustomization, bool allowTreatment)
        {
            if (selection is null) return;
            if (selection.Template is not null)
            {
                if (!allowTemplate) diagnostics.Add(new AdminDiagnostic("TEMPLATE_SELECTION_NOT_PERMITTED", layer, "Template selection is not permitted for this application. The application default stays in effect."));
                else if (!Permitted(policy?.AllowedTemplates, policy?.DefaultTemplate, selection.Template.AssetKey))
                    diagnostics.Add(new AdminDiagnostic("TEMPLATE_NOT_AVAILABLE", layer, $"Template {selection.Template.AssetKey} is not available to this application. The application default stays in effect."));
                else
                {
                    var view = Use(input, AdminExperienceAssetTypes.Template, selection.Template.AssetKey, selection.Template.VersionId, layer, diagnostics, requirePublished: false);
                    if (view is not null) { template = Effective(view, layer); layoutId = LayoutOf(view) ?? layoutId; }
                }
            }
            if (selection.Theme is not null)
            {
                if (!allowThemeSelection) diagnostics.Add(new AdminDiagnostic("THEME_SELECTION_NOT_PERMITTED", layer, "Theme selection is not permitted for this application. The application default stays in effect."));
                else if (!Permitted(policy?.AllowedThemes, policy?.DefaultTheme, selection.Theme.AssetKey))
                    diagnostics.Add(new AdminDiagnostic("THEME_NOT_AVAILABLE", layer, $"Theme {selection.Theme.AssetKey} is not available to this application. The application default stays in effect."));
                else
                {
                    var view = Use(input, AdminExperienceAssetTypes.Theme, selection.Theme.AssetKey, selection.Theme.VersionId, layer, diagnostics, requirePublished: false);
                    if (view is not null) { theme = Effective(view, layer); treatment = TreatmentOfTheme(input, view, layer, diagnostics); }
                }
            }
            if (selection.Treatment is not null)
            {
                if (!allowTreatment) diagnostics.Add(new AdminDiagnostic("TREATMENT_SELECTION_NOT_PERMITTED", layer, "Visual treatment selection is not permitted for this application."));
                else if (!Permitted(policy?.AllowedTreatments, null, selection.Treatment.AssetKey))
                    diagnostics.Add(new AdminDiagnostic("TREATMENT_NOT_AVAILABLE", layer, $"Visual treatment {selection.Treatment.AssetKey} is not available to this application."));
                else
                {
                    var view = Use(input, AdminExperienceAssetTypes.VisualTreatment, selection.Treatment.AssetKey, selection.Treatment.VersionId, layer, diagnostics, requirePublished: false);
                    if (view is not null) treatment = Effective(view, layer);
                }
            }
            if (selection.ThemeOverrides is { ValueKind: JsonValueKind.Object })
            {
                if (!allowThemeCustomization) diagnostics.Add(new AdminDiagnostic("OVERRIDES_NOT_PERMITTED", layer, "Theme customization is not permitted for this application. Overrides are ignored."));
                else themeOverrides = selection.ThemeOverrides;
            }
            if (selection.TreatmentOverrides is { ValueKind: JsonValueKind.Object })
            {
                if (!allowTreatment) diagnostics.Add(new AdminDiagnostic("OVERRIDES_NOT_PERMITTED", layer, "Visual treatment customization is not permitted for this application. Overrides are ignored."));
                else treatmentOverrides = selection.TreatmentOverrides;
            }
        }

        // The policy gates tenant choices. Without a policy there is nothing a tenant can choose.
        Apply(input.Tenant, "tenant",
            policy?.AllowTenantTemplateSelection == true,
            policy?.AllowTenantThemeSelection == true,
            policy?.AllowTenantThemeCustomization == true,
            policy?.AllowTenantTreatmentCustomization == true);

        // User choices exist only when the application allows them and the tenant layer already allows the same capability.
        if (input.User is not null)
        {
            if (policy?.AllowUserOverride != true)
                diagnostics.Add(new AdminDiagnostic("USER_OVERRIDE_NOT_PERMITTED", "user", "Individual-user overrides are not permitted for this application."));
            else
                Apply(input.User, "user",
                    policy.AllowTenantTemplateSelection,
                    policy.AllowTenantThemeSelection,
                    policy.AllowTenantThemeCustomization,
                    policy.AllowTenantTreatmentCustomization);
        }

        // Final compatibility step. A theme override that no longer fits the effective theme is dropped and reported.
        if (themeOverrides is not null && theme.VersionId is { } themeVersionId && input.Versions.TryGetValue(themeVersionId, out var themeView))
        {
            var errors = AdminExperienceOverrideRules.ValidateAgainstTheme(themeOverrides.Value, themeView.Document);
            if (errors.Count > 0)
            {
                foreach (var error in errors)
                    diagnostics.Add(new AdminDiagnostic("OVERRIDE_INCOMPATIBLE", "compatibility", $"{error.Field}: {error.Message}"));
                themeOverrides = null;
            }
        }

        return new AdminResolution(template, layoutId, theme, treatment, themeOverrides, treatmentOverrides, diagnostics);
    }

    public static bool IsCompatible(AdminAssetVersionView view)
    {
        if (!AdminSemVer.TryParse(view.RuntimeMin, out var min)) return false;
        if (!AdminSemVer.TryParse(AdminRuntimeContract.ShellRuntimeVersion, out var current)) return false;
        return min <= current && view.RuntimeMaxMajor >= AdminRuntimeContract.ShellRuntimeMajor;
    }

    public static bool Permitted(IReadOnlyList<AdminAssetRef>? allowed, AdminAssetRef? defaultRef, string assetKey)
        => (allowed?.Any(item => item.AssetKey == assetKey) ?? false) || defaultRef?.AssetKey == assetKey;

    /// <summary>True when the exact version may be chosen for a new selection.</summary>
    public static bool PermittedForNewSelection(IReadOnlyList<AdminAssetRef>? allowed, AdminAssetRef? defaultRef, string assetKey, Guid versionId)
        => (allowed?.Any(item => item.AssetKey == assetKey && (item.VersionId is null || item.VersionId == versionId)) ?? false)
           || (defaultRef?.AssetKey == assetKey && defaultRef.VersionId == versionId);

    private static AdminAssetVersionView? Use(AdminResolutionInput input, string assetType, string assetKey, Guid versionId, string layer, List<AdminDiagnostic> diagnostics, bool requirePublished)
    {
        if (!input.Versions.TryGetValue(versionId, out var view) || view.AssetType != assetType || view.AssetKey != assetKey)
        {
            diagnostics.Add(new AdminDiagnostic("VERSION_UNRESOLVED", layer, $"{assetType} {assetKey} version could not be found. The level below stays in effect."));
            return null;
        }
        if (view.Status is AdminExperienceStatuses.Draft or AdminExperienceStatuses.Submitted or AdminExperienceStatuses.Validated or AdminExperienceStatuses.ValidationFailed
            || (requirePublished && view.Status != AdminExperienceStatuses.Published))
        {
            diagnostics.Add(new AdminDiagnostic("VERSION_NOT_PUBLISHED", layer, $"{assetType} {assetKey} {view.Version} is not published."));
            return null;
        }
        if (!IsCompatible(view))
        {
            diagnostics.Add(new AdminDiagnostic("RUNTIME_INCOMPATIBLE", layer, $"{assetType} {assetKey} {view.Version} does not support shell runtime {AdminRuntimeContract.ShellRuntimeVersion}."));
            return null;
        }
        if (!view.Scope.Allows(input.ApplicationCode, input.TenantId))
        {
            diagnostics.Add(new AdminDiagnostic("SCOPE_EXCLUDED", layer, $"{assetType} {assetKey} {view.Version} is not published to this application."));
            return null;
        }
        if (view.Status == AdminExperienceStatuses.Deprecated)
            diagnostics.Add(new AdminDiagnostic("VERSION_DEPRECATED", layer, $"{assetType} {assetKey} {view.Version} is deprecated. It still works. An upgrade is recommended."));
        if (view.Status == AdminExperienceStatuses.Retired)
            diagnostics.Add(new AdminDiagnostic("VERSION_RETIRED", layer, $"{assetType} {assetKey} {view.Version} is retired. It stays in effect until the owner selects another version."));
        return view;
    }

    private static AdminEffectiveAsset? TreatmentOfTheme(AdminResolutionInput input, AdminAssetVersionView theme, string layer, List<AdminDiagnostic> diagnostics)
    {
        var reference = theme.References.FirstOrDefault(item => item.AssetType == AdminExperienceAssetTypes.VisualTreatment);
        if (reference is null) return null;
        var view = Use(input, AdminExperienceAssetTypes.VisualTreatment, reference.AssetKey, reference.VersionId, layer, diagnostics, requirePublished: false);
        return view is null ? null : Effective(view, layer);
    }

    private static AdminEffectiveAsset Effective(AdminAssetVersionView view, string source)
        => new(view.AssetType, view.AssetKey, view.VersionId, view.Version, source, view.Checksum, view.Status);

    private static string? LayoutOf(AdminAssetVersionView view) => AdminExperienceJson.String(view.Document, "layoutTemplateId");
}

/// <summary>
/// The tenant override surface. This is the whole of it. There is no property for font family, font size, weight, line height,
/// letter spacing, per-template scale, per-component scale, or per-heading scale. Typography has one global multiplier.
/// </summary>
public static class AdminExperienceOverrideRules
{
    private static readonly Regex Hex = new("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly string[] ThemeKeys = ["typographyScale", "density", "colors"];
    private static readonly string[] ColorKeys = ["primary", "accent"];
    private static readonly string[] Densities = ["compact", "comfortable", "spacious"];
    private static readonly string[] TreatmentKeys = ["mode", "activeSlot"];

    public static IReadOnlyList<AdminExperienceFieldError> ValidateShape(JsonElement? themeOverrides, JsonElement? treatmentOverrides)
    {
        var errors = new List<AdminExperienceFieldError>();
        if (themeOverrides is { } theme)
        {
            if (theme.ValueKind != JsonValueKind.Object) errors.Add(new("themeOverrides", "INVALID", "themeOverrides must be an object."));
            else
            {
                foreach (var property in theme.EnumerateObject())
                {
                    if (!ThemeKeys.Contains(property.Name, StringComparer.Ordinal))
                    {
                        var typography = property.Name.Contains("font", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("typography", StringComparison.OrdinalIgnoreCase)
                            || property.Name.Contains("size", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("weight", StringComparison.OrdinalIgnoreCase)
                            || property.Name.Contains("lineheight", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("letterspacing", StringComparison.OrdinalIgnoreCase)
                            || property.Name.Contains("scale", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("heading", StringComparison.OrdinalIgnoreCase)
                            || property.Name.Equals("roles", StringComparison.OrdinalIgnoreCase);
                        errors.Add(new($"themeOverrides.{property.Name}", typography ? "TYPOGRAPHY_PROPERTY_FORBIDDEN" : "UNSUPPORTED_PROPERTY", typography
                            ? "Typography is owned by the canonical typography system. A tenant can set only the single global typographyScale."
                            : "This theme property cannot be customized."));
                    }
                }
                if (theme.TryGetProperty("typographyScale", out var scale))
                {
                    if (scale.ValueKind != JsonValueKind.Number || !scale.TryGetDouble(out var value) || !AdminRuntimeContract.IsTypographyScale(value))
                        errors.Add(new("themeOverrides.typographyScale", "TYPOGRAPHY_SCALE_RANGE", "Typography scale must be from 0.6 to 3.0 in steps of 0.1."));
                }
                if (theme.TryGetProperty("density", out var density) && (density.ValueKind != JsonValueKind.String || !Densities.Contains(density.GetString(), StringComparer.Ordinal)))
                    errors.Add(new("themeOverrides.density", "INVALID", "density must be compact, comfortable, or spacious."));
                if (theme.TryGetProperty("colors", out var colors))
                {
                    if (colors.ValueKind != JsonValueKind.Object) errors.Add(new("themeOverrides.colors", "INVALID", "colors must be an object."));
                    else
                        foreach (var color in colors.EnumerateObject())
                        {
                            if (!ColorKeys.Contains(color.Name, StringComparer.Ordinal))
                                errors.Add(new($"themeOverrides.colors.{color.Name}", "UNSUPPORTED_PROPERTY", "Only primary and accent colors can be customized."));
                            else if (color.Value.ValueKind != JsonValueKind.String || !Hex.IsMatch(color.Value.GetString() ?? ""))
                                errors.Add(new($"themeOverrides.colors.{color.Name}", "INVALID", "Colors must use the #RRGGBB format."));
                        }
                }
            }
        }
        if (treatmentOverrides is { } treatment)
        {
            if (treatment.ValueKind != JsonValueKind.Object) errors.Add(new("treatmentOverrides", "INVALID", "treatmentOverrides must be an object."));
            else
            {
                foreach (var property in treatment.EnumerateObject())
                    if (!TreatmentKeys.Contains(property.Name, StringComparer.Ordinal))
                        errors.Add(new($"treatmentOverrides.{property.Name}", "UNSUPPORTED_PROPERTY", "Only the light or dark mode and the active slot can be customized."));
                if (AdminExperienceJson.String(treatment, "mode") is { } mode && mode is not ("light" or "dark"))
                    errors.Add(new("treatmentOverrides.mode", "INVALID", "mode must be light or dark."));
                if (treatment.TryGetProperty("mode", out var modeNode) && modeNode.ValueKind != JsonValueKind.String)
                    errors.Add(new("treatmentOverrides.mode", "INVALID", "mode must be light or dark."));
                if (AdminExperienceJson.String(treatment, "activeSlot") is { } slot && slot is not ("a" or "b"))
                    errors.Add(new("treatmentOverrides.activeSlot", "INVALID", "activeSlot must be a or b."));
                if (treatment.TryGetProperty("activeSlot", out var slotNode) && slotNode.ValueKind != JsonValueKind.String)
                    errors.Add(new("treatmentOverrides.activeSlot", "INVALID", "activeSlot must be a or b."));
            }
        }
        return errors;
    }

    /// <summary>Checks overrides against one theme document. A color override must keep its foreground readable in Light and Dark.</summary>
    public static IReadOnlyList<AdminExperienceFieldError> ValidateAgainstTheme(JsonElement themeOverrides, JsonElement themeDocument)
    {
        var errors = new List<AdminExperienceFieldError>();
        if (themeOverrides.ValueKind != JsonValueKind.Object || !themeOverrides.TryGetProperty("colors", out var colors) || colors.ValueKind != JsonValueKind.Object) return errors;
        foreach (var (name, foregroundName) in new[] { ("primary", "primaryForeground"), ("accent", "accentForeground") })
        {
            if (!colors.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String || !Hex.IsMatch(value.GetString() ?? "")) continue;
            var hex = value.GetString()!.ToLowerInvariant();
            foreach (var mode in new[] { "light", "dark" })
            {
                var appearance = AdminExperienceJson.Nested(themeDocument, "appearances", mode);
                var foreground = appearance is null ? null : AdminExperienceJson.Nested(appearance.Value, "semantic", foregroundName);
                var foregroundHex = appearance is null || foreground is null ? null : ResolveHex(appearance.Value, foreground.Value, []);
                if (foregroundHex is null) continue; // Unresolvable foreground cannot be measured. It is not blocked.
                var ratio = Contrast(foregroundHex, hex);
                if (ratio is not null && ratio < 4.5)
                    errors.Add(new($"themeOverrides.colors.{name}", "OVERRIDE_CONTRAST", $"{name} {hex} with {foregroundName} {foregroundHex} is {ratio.Value.ToString("0.00", CultureInfo.InvariantCulture)}:1 in {mode} appearance. The minimum is 4.5:1."));
            }
        }
        return errors;
    }

    private static string? ResolveHex(JsonElement appearance, JsonElement color, HashSet<string> stack)
    {
        var source = AdminExperienceJson.String(color, "source");
        switch (source)
        {
            case "hex":
                return AdminExperienceJson.String(color, "value") is { } hex && Hex.IsMatch(hex) ? hex.ToLowerInvariant() : null;
            case "utility":
                var utility = AdminExperienceJson.String(color, "utility");
                var utilityValue = utility == "white" ? AdminExperienceJson.String(appearance, "white") : utility == "black" ? AdminExperienceJson.String(appearance, "black") : null;
                return utilityValue is not null && Hex.IsMatch(utilityValue) ? utilityValue.ToLowerInvariant() : null;
            case "palette":
                var palette = AdminExperienceJson.String(color, "palette");
                var shade = AdminExperienceJson.String(color, "shade");
                if (palette is null || shade is null) return null;
                var shades = AdminExperienceJson.Nested(appearance, "palettes", palette, "shades");
                var shadeValue = shades is null ? null : AdminExperienceJson.String(shades.Value, shade);
                return shadeValue is not null && Hex.IsMatch(shadeValue) ? shadeValue.ToLowerInvariant() : null;
            case "ref":
                var reference = AdminExperienceJson.String(color, "ref");
                if (reference is null || !reference.StartsWith("semantic.", StringComparison.Ordinal) || !stack.Add(reference)) return null;
                var target = AdminExperienceJson.Nested(appearance, "semantic", reference["semantic.".Length..]);
                return target is null ? null : ResolveHex(appearance, target.Value, stack);
            default:
                return null;
        }
    }

    private static double? Contrast(string foreground, string background)
    {
        var fg = Luminance(foreground);
        var bg = Luminance(background);
        if (fg is null || bg is null) return null;
        var lighter = Math.Max(fg.Value, bg.Value);
        var darker = Math.Min(fg.Value, bg.Value);
        return Math.Round((lighter + 0.05) / (darker + 0.05), 2);
    }

    private static double? Luminance(string hex)
    {
        if (!Hex.IsMatch(hex)) return null;
        static double Channel(string part)
        {
            var srgb = Convert.ToInt32(part, 16) / 255d;
            return srgb <= 0.04045 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(hex[1..3]) + 0.7152 * Channel(hex[3..5]) + 0.0722 * Channel(hex[5..7]);
    }
}
