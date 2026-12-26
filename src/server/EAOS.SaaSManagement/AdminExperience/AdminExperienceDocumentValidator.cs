using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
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

    public static void NormalizeBlockChildren(JsonObject document)
    {
        if (document["children"] is not JsonArray children) return;
        var ordered = children
            .Select((child, index) => (child, index))
            .OrderBy(item => item.child is JsonObject childObject &&
                             childObject["order"] is JsonValue orderValue &&
                             orderValue.TryGetValue<int>(out var order)
                ? order
                : int.MaxValue)
            .ThenBy(item => item.index)
            .Select(item => item.child?.DeepClone())
            .ToArray();
        document["children"] = new JsonArray(ordered);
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
    private static readonly HashSet<string> ElementExportAllowlist = new(StringComparer.Ordinal)
    {
        "eaos.ui.Button"
    };
    private static readonly HashSet<string> PropertySchemaKeywords = new(StringComparer.Ordinal)
    {
        "type", "properties", "required", "items", "enum", "const", "minimum", "maximum",
        "minLength", "maxLength", "pattern", "minItems", "maxItems", "additionalProperties", "default"
    };

    private static readonly string[] AdminPresets = ["enterprise-minimal", "soft-light", "minimal-elevation", "frosted-glass", "midnight-glow", "gradient-pro"];
    private static readonly string[] AdminSurfaceKinds = ["solid", "translucent", "frosted", "gradient", "raised"];
    private static readonly string[] AdminBorderStyles = ["solid", "dashed", "dotted", "transparent", "gradient"];
    private static readonly string[] AdminHoverPresets = ["none", "brighten"];
    private static readonly string[] OverrideKinds = ["card", "panel", "button", "table", "form"];

    public static bool IsValidAssetKey(string? key) => key is not null && AssetKey.IsMatch(key);

    public static IReadOnlyList<AdminExperienceIssue> ValidateDuplicateProperties(JsonElement document, string path = "$")
    {
        var issues = new List<AdminExperienceIssue>();
        ScanDuplicateProperties(document, path, 0, issues);
        return issues;
    }

    private static void ScanDuplicateProperties(JsonElement element, string path, int depth, List<AdminExperienceIssue> issues)
    {
        if (depth > 48 || issues.Count > 200) return;
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                var propertyPath = $"{path}.{property.Name}";
                if (!names.Add(property.Name))
                    issues.Add(Error(propertyPath, "DUPLICATE_PROPERTY", "Duplicate JSON object property names are not allowed."));
                ScanDuplicateProperties(property.Value, propertyPath, depth + 1, issues);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var item in element.EnumerateArray())
                ScanDuplicateProperties(item, $"{path}[{index++}]", depth + 1, issues);
        }
    }

    public static AdminExperienceValidationResult Validate(string assetType, string assetKey, JsonElement document, string? displayName, string? description)
    {
        var issues = new List<AdminExperienceIssue>();
        if (!AdminExperienceAssetTypes.IsValid(assetType))
            issues.Add(Error("assetType", "ASSET_TYPE", "Asset type must be Template, Theme, VisualTreatment, Element, Block, Section, PageTemplate, or WebsiteTemplate."));
        if (!IsValidAssetKey(assetKey))
            issues.Add(Error("assetKey", "ASSET_KEY", "Asset key must be 3 to 64 lowercase letters, digits, or hyphens."));
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 80)
            issues.Add(Error("name", "PREVIEW_NAME", "A display name of 1 to 80 characters is required."));
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 280)
            issues.Add(Error("description", "PREVIEW_DESCRIPTION", "A description of 1 to 280 characters is required for the catalogue preview."));

        var duplicateProperties = ValidateDuplicateProperties(document);
        if (duplicateProperties.Count > 0)
        {
            issues.AddRange(duplicateProperties);
            return Finish(issues);
        }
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
            case AdminExperienceAssetTypes.Element:
                ValidateElement(document, issues);
                break;
            case AdminExperienceAssetTypes.Block:
                ValidateBlock(document, issues);
                break;
            case AdminExperienceAssetTypes.Section:
                ValidateCompositionAsset(document, "Section", "blocks", issues);
                break;
            case AdminExperienceAssetTypes.PageTemplate:
                ValidateCompositionAsset(document, "PageTemplate", "sections", issues);
                break;
            case AdminExperienceAssetTypes.WebsiteTemplate:
                ValidateCompositionAsset(document, "WebsiteTemplate", "pages", issues);
                break;
        }
        return Finish(issues);
    }

    // -- Studio Element -----------------------------------------------------------------------------------------------

    private static void ValidateElement(JsonElement document, List<AdminExperienceIssue> issues)
    {
        var allowed = new HashSet<string>(["schemaVersion", "exportId", "display", "compatibility", "properties", "slots"], StringComparer.Ordinal);
        foreach (var property in document.EnumerateObject())
            if (!allowed.Contains(property.Name))
                issues.Add(Error(property.Name, "UNSUPPORTED_PROPERTY", "Element contains a property outside the version 1 contract."));

        if (!IsSchemaVersionOne(document, "Element", issues)) return;
        var exportId = AdminExperienceJson.String(document, "exportId");
        if (exportId is null || !ElementExportAllowlist.Contains(exportId))
            issues.Add(Error("exportId", "ELEMENT_EXPORT_UNAVAILABLE", "Element exportId must identify a source-controlled @eaos/ui export with a registered adapter. The current server allowlist contains eaos.ui.Button only."));

        if (!document.TryGetProperty("display", out var display) || display.ValueKind != JsonValueKind.Object)
            issues.Add(Error("display", "ELEMENT_DISPLAY_REQUIRED", "Element display metadata is required."));
        else
        {
            foreach (var property in display.EnumerateObject())
                if (property.Name is not ("name" or "category" or "description"))
                    issues.Add(Error($"display.{property.Name}", "UNSUPPORTED_PROPERTY", "Element display allows name, category and description only."));
            RequireText(display, "name", 80, "display.name", issues);
            RequireText(display, "category", 64, "display.category", issues);
            if (display.TryGetProperty("description", out var description) &&
                (description.ValueKind != JsonValueKind.String || (description.GetString()?.Length ?? 0) > 280))
                issues.Add(Error("display.description", "ELEMENT_DISPLAY_INVALID", "Element description must be a string of at most 280 characters."));
        }

        if (!document.TryGetProperty("compatibility", out var compatibility) || compatibility.ValueKind != JsonValueKind.Object)
            issues.Add(Error("compatibility", "ELEMENT_COMPATIBILITY_REQUIRED", "Element runtime compatibility is required."));
        else
        {
            foreach (var property in compatibility.EnumerateObject())
                if (property.Name is not ("uiPackage" or "runtimeMin" or "runtimeMaxMajor"))
                    issues.Add(Error($"compatibility.{property.Name}", "UNSUPPORTED_PROPERTY", "Compatibility allows uiPackage, runtimeMin and runtimeMaxMajor only."));
            if (AdminExperienceJson.String(compatibility, "uiPackage") != "@eaos/ui")
                issues.Add(Error("compatibility.uiPackage", "ELEMENT_PACKAGE_UNSUPPORTED", "Elements must target the public @eaos/ui package."));
            var runtimeMin = AdminExperienceJson.String(compatibility, "runtimeMin");
            if (runtimeMin is null || !AdminSemVer.TryParse(runtimeMin, out _))
                issues.Add(Error("compatibility.runtimeMin", "RUNTIME_INCOMPATIBLE", "runtimeMin must be a semantic version."));
            if (!compatibility.TryGetProperty("runtimeMaxMajor", out var maxMajor) || maxMajor.ValueKind != JsonValueKind.Number ||
                !maxMajor.TryGetInt32(out var major) || major < AdminRuntimeContract.ShellRuntimeMajor)
                issues.Add(Error("compatibility.runtimeMaxMajor", "RUNTIME_INCOMPATIBLE", "runtimeMaxMajor must be an integer that includes the current shell major version."));
        }

        if (!document.TryGetProperty("properties", out var properties))
            issues.Add(Error("properties", "ELEMENT_PROPERTIES_REQUIRED", "An Element property schema is required."));
        else
        {
            ValidatePropertySchema(properties, "properties", 0, issues);
            if (exportId == "eaos.ui.Button")
                ValidateButtonPropertyContract(properties, issues);
        }

        if (!document.TryGetProperty("slots", out var slots))
            issues.Add(Error("slots", "ELEMENT_SLOTS_REQUIRED", "Element slots must be declared, even when the array is empty."));
        else if (slots.ValueKind != JsonValueKind.Array || slots.GetArrayLength() > 16)
            issues.Add(Error("slots", "ELEMENT_SLOTS_INVALID", "Element slots must be an array containing at most 16 entries."));
        else if (slots.GetArrayLength() != 0)
            issues.Add(Error("slots", "ELEMENT_SLOTS_UNSUPPORTED", "The registered Button adapter does not expose nested content slots."));
    }

    private static void ValidateButtonPropertyContract(JsonElement schema, List<AdminExperienceIssue> issues)
    {
        if (AdminExperienceJson.String(schema, "type") != "object" ||
            !schema.TryGetProperty("additionalProperties", out var additional) || additional.ValueKind != JsonValueKind.False ||
            !schema.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error("properties", "ELEMENT_ADAPTER_SCHEMA_MISMATCH", "The Button adapter requires a closed object property schema."));
            return;
        }
        var allowed = new HashSet<string>(["content", "variant", "size", "disabled", "type"], StringComparer.Ordinal);
        foreach (var property in properties.EnumerateObject())
            if (!allowed.Contains(property.Name))
                issues.Add(Error($"properties.properties.{property.Name}", "ELEMENT_ADAPTER_PROPERTY_UNSUPPORTED", "The registered Button adapter does not support this property."));
        if (!properties.TryGetProperty("content", out var content) || AdminExperienceJson.String(content, "type") != "string")
            issues.Add(Error("properties.properties.content", "ELEMENT_ADAPTER_PROPERTY_REQUIRED", "Button content must be declared as a string property."));
        else if (!content.TryGetProperty("minLength", out var minLength) || minLength.ValueKind != JsonValueKind.Number ||
                 !minLength.TryGetInt32(out var min) || min < 1 ||
                 !content.TryGetProperty("maxLength", out var maxLength) || maxLength.ValueKind != JsonValueKind.Number ||
                 !maxLength.TryGetInt32(out var max) || max > 120 || max < min)
            issues.Add(Error("properties.properties.content", "ELEMENT_ADAPTER_CONTENT_BOUNDS", "Button content must enforce minLength 1 and maxLength no greater than 120."));
        if (properties.TryGetProperty("variant", out var variant) && !HasExactEnum(variant, ["default", "secondary", "outline", "ghost", "success", "danger", "info"]))
            issues.Add(Error("properties.properties.variant", "ELEMENT_ADAPTER_ENUM_MISMATCH", "Button variant must use the exact public @eaos/ui variant allowlist."));
        if (properties.TryGetProperty("size", out var size) && !HasExactEnum(size, ["sm", "md", "lg"]))
            issues.Add(Error("properties.properties.size", "ELEMENT_ADAPTER_ENUM_MISMATCH", "Button size must use the exact public @eaos/ui size allowlist."));
        if (properties.TryGetProperty("disabled", out var disabled) && AdminExperienceJson.String(disabled, "type") != "boolean")
            issues.Add(Error("properties.properties.disabled", "ELEMENT_ADAPTER_PROPERTY_TYPE", "Button disabled must be boolean."));
        if (properties.TryGetProperty("type", out var buttonType) && !HasExactEnum(buttonType, ["button", "submit", "reset"]))
            issues.Add(Error("properties.properties.type", "ELEMENT_ADAPTER_ENUM_MISMATCH", "Button type must be button, submit or reset."));
        if (schema.TryGetProperty("required", out var required) &&
            (required.ValueKind != JsonValueKind.Array || !required.EnumerateArray().Any(item => item.ValueKind == JsonValueKind.String && item.GetString() == "content")))
            issues.Add(Error("properties.required", "ELEMENT_ADAPTER_REQUIRED_MISMATCH", "Button content must be a required property."));
    }

    private static bool HasExactEnum(JsonElement schema, string[] expected)
    {
        if (AdminExperienceJson.String(schema, "type") != "string" ||
            !schema.TryGetProperty("enum", out var values) || values.ValueKind != JsonValueKind.Array)
            return false;
        var actual = values.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => item.GetString()!).ToArray();
        return actual.Length == expected.Length && expected.All(item => actual.Contains(item, StringComparer.Ordinal));
    }

    private static void ValidatePropertySchema(JsonElement schema, string path, int depth, List<AdminExperienceIssue> issues)
    {
        if (depth > 12 || issues.Count > 200) return;
        if (schema.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error(path, "PROPERTY_SCHEMA_INVALID", "Property schema nodes must be JSON objects."));
            return;
        }
        foreach (var property in schema.EnumerateObject())
            if (!PropertySchemaKeywords.Contains(property.Name))
                issues.Add(Error($"{path}.{property.Name}", "PROPERTY_SCHEMA_KEYWORD_UNSUPPORTED", "This JSON Schema keyword is not supported by the restricted Element property-schema subset."));

        var type = AdminExperienceJson.String(schema, "type");
        if (type is not null && type is not ("object" or "array" or "string" or "number" or "integer" or "boolean" or "null"))
            issues.Add(Error($"{path}.type", "PROPERTY_SCHEMA_TYPE", "Property schema type is not supported."));
        if (type == "object")
        {
            if (!schema.TryGetProperty("additionalProperties", out var additional) || additional.ValueKind != JsonValueKind.False)
                issues.Add(Error($"{path}.additionalProperties", "PROPERTY_SCHEMA_OPEN_OBJECT", "Object schemas must set additionalProperties to false."));
            if (!schema.TryGetProperty("properties", out var members) || members.ValueKind != JsonValueKind.Object)
                issues.Add(Error($"{path}.properties", "PROPERTY_SCHEMA_PROPERTIES_REQUIRED", "Object schemas must declare a properties object."));
            else
                foreach (var member in members.EnumerateObject())
                    ValidatePropertySchema(member.Value, $"{path}.properties.{member.Name}", depth + 1, issues);
        }
        if (schema.TryGetProperty("items", out var items))
            ValidatePropertySchema(items, $"{path}.items", depth + 1, issues);
        if (schema.TryGetProperty("required", out var required))
        {
            if (required.ValueKind != JsonValueKind.Array || required.GetArrayLength() > 64 ||
                required.EnumerateArray().Any(item => item.ValueKind != JsonValueKind.String))
                issues.Add(Error($"{path}.required", "PROPERTY_SCHEMA_REQUIRED_INVALID", "required must be an array of at most 64 property names."));
            else
            {
                if (required.EnumerateArray().Select(item => item.GetString()).Distinct(StringComparer.Ordinal).Count() != required.GetArrayLength())
                    issues.Add(Error($"{path}.required", "PROPERTY_SCHEMA_REQUIRED_DUPLICATE", "required must not contain duplicate property names."));
                if (schema.TryGetProperty("properties", out var declaredProperties) && declaredProperties.ValueKind == JsonValueKind.Object)
                    foreach (var item in required.EnumerateArray())
                        if (item.ValueKind == JsonValueKind.String && !declaredProperties.TryGetProperty(item.GetString()!, out _))
                            issues.Add(Error($"{path}.required", "PROPERTY_SCHEMA_REQUIRED_UNKNOWN", "required must reference a declared property."));
            }
        }
        if (schema.TryGetProperty("enum", out var values))
        {
            if (values.ValueKind != JsonValueKind.Array || values.GetArrayLength() is 0 or > 64)
                issues.Add(Error($"{path}.enum", "PROPERTY_SCHEMA_ENUM_INVALID", "enum must contain between 1 and 64 values."));
            else if (values.EnumerateArray().Select(AdminExperienceJson.Canonical).Distinct(StringComparer.Ordinal).Count() != values.GetArrayLength())
                issues.Add(Error($"{path}.enum", "PROPERTY_SCHEMA_ENUM_DUPLICATE", "enum values must be unique."));
        }
        if (schema.TryGetProperty("pattern", out var pattern))
        {
            if (pattern.ValueKind != JsonValueKind.String || (pattern.GetString()?.Length ?? 0) > 128)
                issues.Add(Error($"{path}.pattern", "PROPERTY_SCHEMA_PATTERN_INVALID", "pattern must be a string no longer than 128 characters."));
            else
            {
                try
                {
                    _ = new Regex(pattern.GetString()!, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(50));
                }
                catch (ArgumentException)
                {
                    issues.Add(Error($"{path}.pattern", "PROPERTY_SCHEMA_PATTERN_UNSAFE", "pattern uses an unsupported or unsafe regular-expression construct."));
                }
            }
        }
        foreach (var bound in new[] { "minLength", "maxLength", "minItems", "maxItems" })
            if (schema.TryGetProperty(bound, out var value) && (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < 0 || number > 4096))
                issues.Add(Error($"{path}.{bound}", "PROPERTY_SCHEMA_BOUND_INVALID", $"{bound} must be an integer between 0 and 4096."));
        if (schema.TryGetProperty("minLength", out var minLength) && minLength.TryGetInt32(out var minString) &&
            schema.TryGetProperty("maxLength", out var maxLength) && maxLength.TryGetInt32(out var maxString) && minString > maxString)
            issues.Add(Error(path, "PROPERTY_SCHEMA_BOUNDS_INVERTED", "minLength cannot exceed maxLength."));
        if (schema.TryGetProperty("minItems", out var minItems) && minItems.TryGetInt32(out var minArray) &&
            schema.TryGetProperty("maxItems", out var maxItems) && maxItems.TryGetInt32(out var maxArray) && minArray > maxArray)
            issues.Add(Error(path, "PROPERTY_SCHEMA_BOUNDS_INVERTED", "minItems cannot exceed maxItems."));
        var hasMinimum = schema.TryGetProperty("minimum", out var minimum);
        var hasMaximum = schema.TryGetProperty("maximum", out var maximum);
        if (hasMinimum && (minimum.ValueKind != JsonValueKind.Number || !minimum.TryGetDouble(out _)) ||
            hasMaximum && (maximum.ValueKind != JsonValueKind.Number || !maximum.TryGetDouble(out _)))
            issues.Add(Error(path, "PROPERTY_SCHEMA_BOUND_INVALID", "minimum and maximum must be finite JSON numbers."));
        else if (hasMinimum && hasMaximum && minimum.GetDouble() > maximum.GetDouble())
            issues.Add(Error(path, "PROPERTY_SCHEMA_BOUNDS_INVERTED", "minimum cannot exceed maximum."));
        if (schema.TryGetProperty("default", out var defaultValue))
            ValidatePropertyValue(schema, defaultValue, $"{path}.default", 0, issues, enforceRequired: true);
    }

    // -- Studio Block -------------------------------------------------------------------------------------------------

    /// <summary>Validates partial default values against the exact immutable Element property schema.</summary>
    public static IReadOnlyList<AdminExperienceIssue> ValidateElementPropertyDefaults(
        JsonElement elementDocument, JsonElement defaults, string path)
    {
        var issues = new List<AdminExperienceIssue>();
        if (defaults.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error(path, "BLOCK_DEFAULTS_INVALID", "Element propertyDefaults must be a JSON object."));
            return issues;
        }
        if (elementDocument.ValueKind != JsonValueKind.Object ||
            !elementDocument.TryGetProperty("properties", out var rootSchema) ||
            rootSchema.ValueKind != JsonValueKind.Object ||
            AdminExperienceJson.String(rootSchema, "type") != "object" ||
            !rootSchema.TryGetProperty("properties", out var declared) ||
            declared.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error(path, "ELEMENT_SCHEMA_UNAVAILABLE", "The pinned Element does not expose a valid object property schema."));
            return issues;
        }

        foreach (var supplied in defaults.EnumerateObject())
        {
            if (IsRequired(rootSchema, supplied.Name) && supplied.Value.ValueKind == JsonValueKind.Null)
            {
                issues.Add(Error($"{path}.{supplied.Name}", "ELEMENT_DEFAULT_REQUIRED_NULL", "A required Element property cannot be overridden with null."));
                continue;
            }
            if (!declared.TryGetProperty(supplied.Name, out var propertySchema))
            {
                issues.Add(Error($"{path}.{supplied.Name}", "ELEMENT_DEFAULT_PROPERTY_UNKNOWN", "A default value references a property not declared by the pinned Element version."));
                continue;
            }
            ValidatePropertyValue(propertySchema, supplied.Value, $"{path}.{supplied.Name}", 0, issues, enforceRequired: true);
        }
        return issues;
    }

    private static bool IsRequired(JsonElement schema, string propertyName)
        => schema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array &&
           required.EnumerateArray().Any(item => item.ValueKind == JsonValueKind.String && item.GetString() == propertyName);

    private static void ValidatePropertyValue(
        JsonElement schema, JsonElement value, string path, int depth,
        List<AdminExperienceIssue> issues, bool enforceRequired)
    {
        if (depth > 12 || issues.Count > 200) return;
        var type = AdminExperienceJson.String(schema, "type");
        var typeMatches = type switch
        {
            "object" => value.ValueKind == JsonValueKind.Object,
            "array" => value.ValueKind == JsonValueKind.Array,
            "string" => value.ValueKind == JsonValueKind.String,
            "number" => value.ValueKind == JsonValueKind.Number,
            "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            "null" => value.ValueKind == JsonValueKind.Null,
            null => true,
            _ => false
        };
        if (!typeMatches)
        {
            issues.Add(Error(path, "ELEMENT_DEFAULT_TYPE", $"Default value does not match the pinned Element property type '{type}'."));
            return;
        }

        if (schema.TryGetProperty("const", out var constant) &&
            AdminExperienceJson.Canonical(constant) != AdminExperienceJson.Canonical(value))
            issues.Add(Error(path, "ELEMENT_DEFAULT_CONST", "Default value does not match the property's constant value."));
        if (schema.TryGetProperty("enum", out var enumValues) && enumValues.ValueKind == JsonValueKind.Array &&
            !enumValues.EnumerateArray().Any(item => AdminExperienceJson.Canonical(item) == AdminExperienceJson.Canonical(value)))
            issues.Add(Error(path, "ELEMENT_DEFAULT_ENUM", "Default value is not one of the property's allowed enum values."));

        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString() ?? string.Empty;
            if (schema.TryGetProperty("minLength", out var minLength) && minLength.TryGetInt32(out var min) && text.Length < min)
                issues.Add(Error(path, "ELEMENT_DEFAULT_MIN_LENGTH", $"Default string is shorter than the minimum length {min}."));
            if (schema.TryGetProperty("maxLength", out var maxLength) && maxLength.TryGetInt32(out var max) && text.Length > max)
                issues.Add(Error(path, "ELEMENT_DEFAULT_MAX_LENGTH", $"Default string exceeds the maximum length {max}."));
            if (schema.TryGetProperty("pattern", out var pattern) && pattern.ValueKind == JsonValueKind.String)
            {
                try
                {
                    if (!Regex.IsMatch(text, pattern.GetString()!, RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(50)))
                        issues.Add(Error(path, "ELEMENT_DEFAULT_PATTERN", "Default string does not match the property's required pattern."));
                }
                catch (ArgumentException)
                {
                    issues.Add(Error(path, "ELEMENT_SCHEMA_PATTERN_INVALID", "The pinned Element contains an invalid property pattern."));
                }
            }
        }
        if (value.ValueKind == JsonValueKind.Number)
        {
            if (schema.TryGetProperty("minimum", out var minimum) && minimum.TryGetDouble(out var min) && value.GetDouble() < min)
                issues.Add(Error(path, "ELEMENT_DEFAULT_MINIMUM", $"Default number is below the minimum {min}."));
            if (schema.TryGetProperty("maximum", out var maximum) && maximum.TryGetDouble(out var max) && value.GetDouble() > max)
                issues.Add(Error(path, "ELEMENT_DEFAULT_MAXIMUM", $"Default number exceeds the maximum {max}."));
        }
        if (value.ValueKind == JsonValueKind.Array)
        {
            var count = value.GetArrayLength();
            if (schema.TryGetProperty("minItems", out var minItems) && minItems.TryGetInt32(out var min) && count < min)
                issues.Add(Error(path, "ELEMENT_DEFAULT_MIN_ITEMS", $"Default array contains fewer than {min} items."));
            if (schema.TryGetProperty("maxItems", out var maxItems) && maxItems.TryGetInt32(out var max) && count > max)
                issues.Add(Error(path, "ELEMENT_DEFAULT_MAX_ITEMS", $"Default array contains more than {max} items."));
            if (schema.TryGetProperty("items", out var itemSchema))
            {
                var index = 0;
                foreach (var item in value.EnumerateArray())
                    ValidatePropertyValue(itemSchema, item, $"{path}[{index++}]", depth + 1, issues, enforceRequired: true);
            }
        }
        if (value.ValueKind == JsonValueKind.Object)
        {
            var declared = schema.TryGetProperty("properties", out var properties) && properties.ValueKind == JsonValueKind.Object
                ? properties : default;
            foreach (var supplied in value.EnumerateObject())
            {
                if (IsRequired(schema, supplied.Name) && supplied.Value.ValueKind == JsonValueKind.Null)
                {
                    issues.Add(Error($"{path}.{supplied.Name}", "ELEMENT_DEFAULT_REQUIRED_NULL", "A required Element property cannot be overridden with null."));
                    continue;
                }
                if (declared.ValueKind != JsonValueKind.Object || !declared.TryGetProperty(supplied.Name, out var childSchema))
                {
                    issues.Add(Error($"{path}.{supplied.Name}", "ELEMENT_DEFAULT_PROPERTY_UNKNOWN", "Default object contains a property not declared by the pinned Element schema."));
                    continue;
                }
                ValidatePropertyValue(childSchema, supplied.Value, $"{path}.{supplied.Name}", depth + 1, issues, enforceRequired: true);
            }
            if (enforceRequired && schema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
                foreach (var item in required.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String))
                    if (!value.TryGetProperty(item.GetString()!, out _))
                        issues.Add(Error(path, "ELEMENT_DEFAULT_REQUIRED", $"Default object is missing required property '{item.GetString()}'."));
        }
    }

    /// <summary>
    /// Validates a versioned website-composition definition. Dependencies are pinned separately
    /// through the catalogue References contract and are checked against published immutable versions.
    /// </summary>
    private static void ValidateCompositionAsset(JsonElement document, string assetType, string collectionName, List<AdminExperienceIssue> issues)
    {
        var allowed = new HashSet<string>(["schemaVersion", "display", collectionName, "contentSchemaId", "contentSchemaVersion"], StringComparer.Ordinal);
        foreach (var property in document.EnumerateObject())
            if (!allowed.Contains(property.Name))
                issues.Add(Error(property.Name, "UNSUPPORTED_PROPERTY", $"{assetType} contains a property outside the version 1 contract."));
        if (!IsSchemaVersionOne(document, assetType, issues)) return;

        if (!document.TryGetProperty("display", out var display) || display.ValueKind != JsonValueKind.Object)
            issues.Add(Error("display", $"{assetType.ToUpperInvariant()}_DISPLAY_REQUIRED", $"{assetType} display metadata is required."));
        else
        {
            foreach (var property in display.EnumerateObject())
                if (property.Name is not ("name" or "category" or "description" or "thumbnail"))
                    issues.Add(Error($"display.{property.Name}", "UNSUPPORTED_PROPERTY", "Display metadata allows name, category, description and thumbnail only."));
            RequireText(display, "name", 80, "display.name", issues);
            RequireText(display, "category", 64, "display.category", issues);
        }

        if (!document.TryGetProperty(collectionName, out var entries) || entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() is 0 or > 128)
        {
            issues.Add(Error(collectionName, "COMPOSITION_ENTRIES_REQUIRED", $"{assetType} must contain between 1 and 128 ordered {collectionName} references."));
            return;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        var orders = new HashSet<int>();
        var index = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            var path = $"{collectionName}[{index++}]";
            if (entry.ValueKind != JsonValueKind.Object)
            {
                issues.Add(Error(path, "COMPOSITION_ENTRY_INVALID", "Each composition entry must be an object."));
                continue;
            }
            foreach (var property in entry.EnumerateObject())
                if (property.Name is not ("assetKey" or "versionId" or "order" or "label"))
                    issues.Add(Error($"{path}.{property.Name}", "UNSUPPORTED_PROPERTY", "Composition entries allow assetKey, versionId, order and label only."));
            RequireText(entry, "assetKey", 64, $"{path}.assetKey", issues);
            var key = AdminExperienceJson.String(entry, "assetKey");
            if (key is not null && !keys.Add(key))
                issues.Add(Error($"{path}.assetKey", "COMPOSITION_DUPLICATE", "A composition cannot contain the same asset key more than once."));
            if (!entry.TryGetProperty("versionId", out var versionId) || versionId.ValueKind != JsonValueKind.String || !Guid.TryParse(versionId.GetString(), out _))
                issues.Add(Error($"{path}.versionId", "COMPOSITION_VERSION_REQUIRED", "Each composition entry must pin an immutable version id."));
            if (!entry.TryGetProperty("order", out var order) || order.ValueKind != JsonValueKind.Number || !order.TryGetInt32(out var orderValue) || orderValue < 0 || !orders.Add(orderValue))
                issues.Add(Error($"{path}.order", "COMPOSITION_ORDER_INVALID", "Each composition entry must have a unique non-negative integer order."));
            if (entry.TryGetProperty("label", out var label) && (label.ValueKind != JsonValueKind.String || (label.GetString()?.Length ?? 0) > 120))
                issues.Add(Error($"{path}.label", "COMPOSITION_LABEL_INVALID", "An optional label must be a string of at most 120 characters."));
        }

        if (document.TryGetProperty("contentSchemaId", out var schemaId) && (schemaId.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(schemaId.GetString())))
            issues.Add(Error("contentSchemaId", "CONTENT_SCHEMA_INVALID", "contentSchemaId must be a non-empty governed schema identifier."));
        if (document.TryGetProperty("contentSchemaVersion", out var schemaVersion) && (schemaVersion.ValueKind != JsonValueKind.Number || !schemaVersion.TryGetInt32(out var version) || version < 1))
            issues.Add(Error("contentSchemaVersion", "CONTENT_SCHEMA_INVALID", "contentSchemaVersion must be a positive integer."));
    }

    private static void ValidateBlock(JsonElement document, List<AdminExperienceIssue> issues)
    {
        var allowed = new HashSet<string>(["schemaVersion", "display", "layout", "slots", "children"], StringComparer.Ordinal);
        foreach (var property in document.EnumerateObject())
            if (!allowed.Contains(property.Name))
                issues.Add(Error(property.Name, "UNSUPPORTED_PROPERTY", "Block contains a property outside the version 1 contract."));
        if (!IsSchemaVersionOne(document, "Block", issues)) return;

        if (!document.TryGetProperty("display", out var display) || display.ValueKind != JsonValueKind.Object)
            issues.Add(Error("display", "BLOCK_DISPLAY_REQUIRED", "Block display metadata is required."));
        else
        {
            foreach (var property in display.EnumerateObject())
                if (property.Name is not ("name" or "category" or "description"))
                    issues.Add(Error($"display.{property.Name}", "UNSUPPORTED_PROPERTY", "Block display allows name, category and description only."));
            RequireText(display, "name", 80, "display.name", issues);
            RequireText(display, "category", 64, "display.category", issues);
        }

        if (!document.TryGetProperty("layout", out var layout) || layout.ValueKind != JsonValueKind.Object)
            issues.Add(Error("layout", "BLOCK_LAYOUT_REQUIRED", "Block layout is required."));
        else
        {
            foreach (var property in layout.EnumerateObject())
                if (property.Name is not ("kind" or "gapToken" or "responsive"))
                    issues.Add(Error($"layout.{property.Name}", "UNSUPPORTED_PROPERTY", "Block layout allows kind, gapToken and responsive only."));
            if (AdminExperienceJson.String(layout, "kind") is not ("stack" or "row" or "grid"))
                issues.Add(Error("layout.kind", "BLOCK_LAYOUT_INVALID", "Block layout kind must be stack, row or grid."));
            var gap = AdminExperienceJson.String(layout, "gapToken");
            if (gap is not null && !Regex.IsMatch(gap, "^space-[0-9]{1,2}$", RegexOptions.CultureInvariant))
                issues.Add(Error("layout.gapToken", "BLOCK_LAYOUT_TOKEN_INVALID", "gapToken must reference an approved space token."));
            if (layout.TryGetProperty("responsive", out var responsive))
            {
                if (responsive.ValueKind != JsonValueKind.Object)
                    issues.Add(Error("layout.responsive", "BLOCK_LAYOUT_INVALID", "responsive must be an object."));
                else
                    foreach (var point in responsive.EnumerateObject())
                        if (point.Name is not ("small" or "medium" or "large") || point.Value.ValueKind != JsonValueKind.String ||
                            point.Value.GetString() is not ("stack" or "row" or "grid"))
                            issues.Add(Error($"layout.responsive.{point.Name}", "BLOCK_LAYOUT_INVALID", "Responsive layout values must be stack, row or grid at small, medium or large breakpoints."));
            }
        }

        var slotRules = new Dictionary<string, (HashSet<string> Types, int Min, int Max)>(StringComparer.Ordinal);
        if (!document.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Array || slots.GetArrayLength() is 0 or > 32)
            issues.Add(Error("slots", "BLOCK_SLOTS_REQUIRED", "A Block must declare between 1 and 32 typed child slots."));
        else
        {
            var slotIndex = 0;
            foreach (var slot in slots.EnumerateArray())
            {
                var slotPath = $"slots[{slotIndex++}]";
                if (slot.ValueKind != JsonValueKind.Object)
                {
                    issues.Add(Error(slotPath, "BLOCK_SLOT_INVALID", "Each slot must be an object."));
                    continue;
                }
                foreach (var property in slot.EnumerateObject())
                    if (property.Name is not ("id" or "allowedChildTypes" or "minItems" or "maxItems"))
                        issues.Add(Error($"{slotPath}.{property.Name}", "UNSUPPORTED_PROPERTY", "Slot allows id, allowedChildTypes, minItems and maxItems only."));
                var id = AdminExperienceJson.String(slot, "id");
                if (string.IsNullOrWhiteSpace(id) || id.Length > 64 || !Regex.IsMatch(id, "^[a-z][a-z0-9-]*$", RegexOptions.CultureInvariant))
                {
                    issues.Add(Error($"{slotPath}.id", "BLOCK_SLOT_ID_INVALID", "Slot id must be a stable lower-case identifier of at most 64 characters."));
                    continue;
                }
                if (slotRules.ContainsKey(id))
                {
                    issues.Add(Error($"{slotPath}.id", "BLOCK_SLOT_DUPLICATE", "Slot ids must be unique within a Block."));
                    continue;
                }
                var types = new HashSet<string>(StringComparer.Ordinal);
                if (!slot.TryGetProperty("allowedChildTypes", out var allowedTypes) || allowedTypes.ValueKind != JsonValueKind.Array || allowedTypes.GetArrayLength() is 0 or > 2)
                    issues.Add(Error($"{slotPath}.allowedChildTypes", "BLOCK_SLOT_TYPES_INVALID", "allowedChildTypes must contain Element and/or Block."));
                else
                {
                    foreach (var allowedType in allowedTypes.EnumerateArray())
                    {
                        if (allowedType.ValueKind != JsonValueKind.String || allowedType.GetString() is not (AdminExperienceAssetTypes.Element or AdminExperienceAssetTypes.Block))
                            issues.Add(Error($"{slotPath}.allowedChildTypes", "BLOCK_SLOT_TYPES_INVALID", "Only Element and Block are supported child types."));
                        else types.Add(allowedType.GetString()!);
                    }
                }
                var min = ReadBound(slot, "minItems", 0, 64, slotPath, issues);
                var max = ReadBound(slot, "maxItems", 64, 64, slotPath, issues);
                if (min > max) issues.Add(Error(slotPath, "BLOCK_SLOT_BOUNDS_INVALID", "minItems cannot exceed maxItems."));
                slotRules[id] = (types, min, max);
            }
        }

        if (!document.TryGetProperty("children", out var children) || children.ValueKind != JsonValueKind.Array)
        {
            issues.Add(Error("children", "BLOCK_CHILDREN_REQUIRED", "Block children must be an array."));
            return;
        }
        if (children.GetArrayLength() > 64)
            issues.Add(Error("children", "BLOCK_CHILD_LIMIT", "A Block may contain at most 64 direct children."));
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var orders = new HashSet<int>();
        var index = 0;
        foreach (var child in children.EnumerateArray())
        {
            var path = $"children[{index++}]";
            if (child.ValueKind != JsonValueKind.Object)
            {
                issues.Add(Error(path, "BLOCK_CHILD_INVALID", "Each Block child must be an object."));
                continue;
            }
            foreach (var property in child.EnumerateObject())
                if (property.Name is not ("slotId" or "order" or "element" or "block" or "propertyDefaults"))
                    issues.Add(Error($"{path}.{property.Name}", "UNSUPPORTED_PROPERTY", "Block child contains an unsupported property."));
            RequireText(child, "slotId", 64, $"{path}.slotId", issues);
            var slotId = AdminExperienceJson.String(child, "slotId");
            if (!child.TryGetProperty("order", out var order) || order.ValueKind != JsonValueKind.Number ||
                !order.TryGetInt32(out var orderValue) || orderValue is < 0 or > 100_000)
                issues.Add(Error($"{path}.order", "BLOCK_CHILD_ORDER_INVALID", "Each child requires a unique integer order between 0 and 100000."));
            else if (!orders.Add(orderValue))
                issues.Add(Error($"{path}.order", "BLOCK_ORDER_DUPLICATE", "Child order values must be unique within a Block."));
            var hasElement = child.TryGetProperty("element", out var element);
            var hasBlock = child.TryGetProperty("block", out var block);
            if (hasElement == hasBlock)
                issues.Add(Error(path, "BLOCK_CHILD_TYPE_INVALID", "Each child must pin exactly one Element or nested Block version."));
            var childType = hasElement ? AdminExperienceAssetTypes.Element : AdminExperienceAssetTypes.Block;
            if (hasElement) ValidatePinnedReference(element, $"{path}.element", issues);
            if (hasBlock) ValidatePinnedReference(block, $"{path}.block", issues);
            if (slotId is not null)
            {
                if (!slotRules.TryGetValue(slotId, out var rule))
                    issues.Add(Error($"{path}.slotId", "BLOCK_SLOT_UNKNOWN", "Child references a slot not declared by this Block."));
                else
                {
                    counts[slotId] = counts.GetValueOrDefault(slotId) + 1;
                    if (!rule.Types.Contains(childType))
                        issues.Add(Error(path, "BLOCK_SLOT_CHILD_TYPE", $"Slot '{slotId}' does not allow child type {childType}."));
                }
            }
            if (child.TryGetProperty("propertyDefaults", out var defaults) && defaults.ValueKind != JsonValueKind.Object)
                issues.Add(Error($"{path}.propertyDefaults", "BLOCK_DEFAULTS_INVALID", "propertyDefaults must be an object."));
        }
        foreach (var (slotId, rule) in slotRules)
        {
            var count = counts.GetValueOrDefault(slotId);
            if (count < rule.Min || count > rule.Max)
                issues.Add(Error($"slots.{slotId}", "BLOCK_SLOT_CARDINALITY", $"Slot '{slotId}' requires between {rule.Min} and {rule.Max} child item(s); found {count}."));
        }
    }

    private static int ReadBound(JsonElement parent, string name, int fallback, int maximum, string path, List<AdminExperienceIssue> issues)
    {
        if (!parent.TryGetProperty(name, out var value)) return fallback;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) || number < 0 || number > maximum)
        {
            issues.Add(Error($"{path}.{name}", "BLOCK_SLOT_BOUNDS_INVALID", $"{name} must be an integer between 0 and {maximum}."));
            return fallback;
        }
        return number;
    }

    private static void ValidatePinnedReference(JsonElement reference, string path, List<AdminExperienceIssue> issues)
    {
        if (reference.ValueKind != JsonValueKind.Object)
        {
            issues.Add(Error(path, "BLOCK_REFERENCE_INVALID", "A pinned reference must be an object."));
            return;
        }
        foreach (var property in reference.EnumerateObject())
            if (property.Name is not ("assetId" or "versionId"))
                issues.Add(Error($"{path}.{property.Name}", "UNSUPPORTED_PROPERTY", "A pinned reference allows assetId and versionId only."));
        foreach (var key in new[] { "assetId", "versionId" })
            if (!reference.TryGetProperty(key, out var value) || value.ValueKind != JsonValueKind.String ||
                !Guid.TryParse(value.GetString(), out var id) || id == Guid.Empty)
                issues.Add(Error($"{path}.{key}", "BLOCK_REFERENCE_INVALID", $"{key} must be a non-empty GUID."));
    }

    private static bool IsSchemaVersionOne(JsonElement document, string type, List<AdminExperienceIssue> issues)
    {
        if (!document.TryGetProperty("schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number ||
            !schema.TryGetInt32(out var version) || version != 1)
        {
            issues.Add(Error("schemaVersion", "SCHEMA_VERSION", $"{type} schemaVersion must be 1."));
            return false;
        }
        return true;
    }

    private static void RequireText(JsonElement parent, string name, int maxLength, string path, List<AdminExperienceIssue> issues)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()) || (value.GetString()?.Length ?? 0) > maxLength)
            issues.Add(Error(path, "TEXT_VALUE_INVALID", $"A non-empty string of at most {maxLength} characters is required."));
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
