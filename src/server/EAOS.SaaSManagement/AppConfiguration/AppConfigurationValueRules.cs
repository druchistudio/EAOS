using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.SaaSManagement.AppConfiguration;

public static class AppConfigurationValueRules
{
    private static readonly string[] DateTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mm:ssK",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"
    ];

    private static readonly JsonSerializerOptions CanonicalJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    public static bool TryValidateWrite(JsonElement body, bool creating, out AppConfigurationWrite? write, out IReadOnlyList<FieldError> errors)
    {
        var list = new List<FieldError>();
        if (body.ValueKind != JsonValueKind.Object)
        {
            errors = [new FieldError("body", "INVALID_JSON", "Request body must be a JSON object.")];
            write = null;
            return false;
        }

        var scopeType = ReadEnum<AppConfigurationScopeType>(body, "scopeType", required: true, list);
        var scopeId = ReadOptionalString(body, "scopeId");
        var key = ReadOptionalString(body, "key");
        var valueType = ReadEnum<AppConfigurationValueType>(body, "valueType", required: true, list);
        var schemaVersion = ReadSchemaVersion(body, list);
        var label = ReadOptionalString(body, "label");
        var description = ReadOptionalString(body, "description");
        var category = ReadOptionalString(body, "category");
        var environmentKey = ReadOptionalString(body, "environmentKey");

        if (!string.IsNullOrEmpty(environmentKey))
        {
            list.Add(new FieldError("environmentKey", "ENVIRONMENT_NOT_ENABLED", "Environment-specific configuration is deployment-owned and is not stored by this API."));
        }

        string? normalizedScopeId = null;
        if (scopeType is AppConfigurationScopeType.Application)
        {
            if (!string.IsNullOrEmpty(scopeId))
                list.Add(new FieldError("scopeId", "SCOPE_ID_FORBIDDEN", "Application scope does not accept a scope id."));
        }
        else if (scopeType is not null)
        {
            if (string.IsNullOrEmpty(scopeId) || !IsScopeId(scopeId))
                list.Add(new FieldError("scopeId", "SCOPE_ID_INVALID", "Module, feature and plugin scope require a lowercase scope id."));
            else
                normalizedScopeId = scopeId;
        }

        if (string.IsNullOrEmpty(key) || !IsConfigurationKey(key))
            list.Add(new FieldError("key", "KEY_INVALID", "Key must use lower-camel dot notation without whitespace or ambiguous separators."));

        if (string.IsNullOrWhiteSpace(label) || label.Trim().Length > AppConfigurationLimits.LabelMaxLength)
            list.Add(new FieldError("label", "LABEL_INVALID", "Label is required and must be 200 characters or fewer."));

        if (description is not null && description.Trim().Length > AppConfigurationLimits.DescriptionMaxLength)
            list.Add(new FieldError("description", "DESCRIPTION_TOO_LONG", "Description must be 1000 characters or fewer."));

        if (category is not null && category.Trim().Length > AppConfigurationLimits.CategoryMaxLength)
            list.Add(new FieldError("category", "CATEGORY_TOO_LONG", "Category must be 100 characters or fewer."));

        body.TryGetProperty("value", out var valueElement);
        var hasValue = body.TryGetProperty("value", out _) && valueElement.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined;
        var secretReference = ReadOptionalString(body, "secretReference");
        string? canonical = null;
        string? storedSecret = null;

        if (valueType is AppConfigurationValueType.SecretReference)
        {
            if (hasValue)
                list.Add(new FieldError("value", "SECRET_VALUE_FORBIDDEN", "Secret material cannot be stored. Send an opaque secret reference only."));
            if (string.IsNullOrEmpty(secretReference) || !IsSecretReference(secretReference))
                list.Add(new FieldError("secretReference", "SECRET_REFERENCE_INVALID", "Secret reference must be an opaque secretref token."));
            else
                storedSecret = secretReference;
        }
        else if (valueType is not null)
        {
            if (!string.IsNullOrEmpty(secretReference))
                list.Add(new FieldError("secretReference", "SECRET_REFERENCE_FORBIDDEN", "Secret reference is only valid for the SecretReference value type."));
            if (!hasValue)
                list.Add(new FieldError("value", "VALUE_REQUIRED", "A typed value is required."));
            else if (!TryCanonicalize(valueType.Value, valueElement, out canonical, out var valueError))
                list.Add(valueError);
        }

        if (key == AdminThemeConfigurationRules.ConfigurationKey && valueType is not null && valueType != AppConfigurationValueType.Json)
            list.Add(new FieldError("valueType", "THEME_VALUE_TYPE", "Application theme configuration must use the Json value type."));
        if (key == AdminThemeConfigurationRules.ConfigurationKey && canonical is not null && valueType == AppConfigurationValueType.Json)
        {
            using var themeDocument = JsonDocument.Parse(canonical);
            if (!AdminThemeConfigurationRules.TryValidate(themeDocument.RootElement, out var themeError))
                list.Add(themeError);
        }

        if (list.Count > 0 || scopeType is null || valueType is null || schemaVersion is null || key is null || label is null)
        {
            errors = list;
            write = null;
            return false;
        }

        write = new AppConfigurationWrite
        {
            ScopeType = scopeType.Value,
            ScopeId = normalizedScopeId,
            Key = key,
            ValueType = valueType.Value,
            CanonicalValue = canonical,
            SecretReference = storedSecret,
            SchemaVersion = schemaVersion.Value,
            Label = label.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim()
        };
        errors = list;
        return true;
    }

    public static void EnsurePersistable(AppConfigurationWrite write)
    {
        if (!Enum.IsDefined(write.ScopeType) || !Enum.IsDefined(write.ValueType))
            throw new ArgumentException("Configuration taxonomy is not valid.");
        if (!IsConfigurationKey(write.Key))
            throw new ArgumentException("Configuration key is not valid.");
        if (write.SchemaVersion < 1 || write.SchemaVersion > AppConfigurationLimits.SchemaVersionMax)
            throw new ArgumentException("Schema version is not valid.");
        if (string.IsNullOrWhiteSpace(write.Label) || write.Label.Length > AppConfigurationLimits.LabelMaxLength)
            throw new ArgumentException("Label is not valid.");
        if (write.Description is not null && write.Description.Length > AppConfigurationLimits.DescriptionMaxLength)
            throw new ArgumentException("Description is not valid.");
        if (write.Category is not null && write.Category.Length > AppConfigurationLimits.CategoryMaxLength)
            throw new ArgumentException("Category is not valid.");
        if (write.ScopeType == AppConfigurationScopeType.Application)
        {
            if (write.ScopeId is not null)
                throw new ArgumentException("Application scope does not accept a scope id.");
        }
        else if (string.IsNullOrEmpty(write.ScopeId) || !IsScopeId(write.ScopeId))
        {
            throw new ArgumentException("Scope id is not valid.");
        }

        if (write.ValueType == AppConfigurationValueType.SecretReference)
        {
            if (write.CanonicalValue is not null || string.IsNullOrEmpty(write.SecretReference) || !IsSecretReference(write.SecretReference))
                throw new ArgumentException("Secret reference is not valid.");
            return;
        }

        if (write.SecretReference is not null || write.CanonicalValue is null)
            throw new ArgumentException("Typed configuration value is not valid.");
        if (write.Key == AdminThemeConfigurationRules.ConfigurationKey)
        {
            if (write.ValueType != AppConfigurationValueType.Json)
                throw new ArgumentException("Application theme configuration must be JSON.");
            using var themeDocument = JsonDocument.Parse(write.CanonicalValue);
            if (!AdminThemeConfigurationRules.TryValidate(themeDocument.RootElement, out _))
                throw new ArgumentException("Admin theme document is not valid.");
        }

        using var document = JsonDocument.Parse(ToPersistedJson(write.ValueType, write.CanonicalValue));
        if (!TryCanonicalize(write.ValueType, document.RootElement, out var canonical, out _) || canonical != write.CanonicalValue)
            throw new ArgumentException("Typed configuration value is not valid.");
    }

    private static string ToPersistedJson(AppConfigurationValueType type, string canonical)
        => type is AppConfigurationValueType.Boolean or AppConfigurationValueType.Json
            ? canonical
            : JsonSerializer.Serialize(canonical);

    public static bool TryCanonicalize(AppConfigurationValueType valueType, JsonElement value, out string? canonical, out FieldError error)
    {
        canonical = null;
        error = new FieldError("value", "VALUE_INVALID", "Value does not match the declared type.");
        switch (valueType)
        {
            case AppConfigurationValueType.String:
                if (value.ValueKind != JsonValueKind.String)
                {
                    error = new FieldError("value", "TYPE_MISMATCH", "String values must be JSON strings.");
                    return false;
                }
                var text = value.GetString() ?? "";
                if (text.Contains('\0'))
                {
                    error = new FieldError("value", "STRING_NULL_BYTE", "String values cannot contain null bytes.");
                    return false;
                }
                if (text.Length > AppConfigurationLimits.StringValueMaxLength)
                {
                    error = new FieldError("value", "VALUE_TOO_LARGE", "String values must be 4000 characters or fewer.");
                    return false;
                }
                canonical = text;
                return true;
            case AppConfigurationValueType.Boolean:
                if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                {
                    error = new FieldError("value", "TYPE_MISMATCH", "Boolean values must be JSON true or false.");
                    return false;
                }
                canonical = value.ValueKind == JsonValueKind.True ? "true" : "false";
                return true;
            case AppConfigurationValueType.Integer:
                if (value.ValueKind != JsonValueKind.String)
                {
                    error = new FieldError("value", "TYPE_MISMATCH", "Integer values must be canonical integer strings so they are not rounded.");
                    return false;
                }
                var integer = value.GetString() ?? "";
                if (!IsCanonicalInteger(integer))
                {
                    error = new FieldError("value", "INTEGER_INVALID", "Integer values must be invariant signed integers without separators or leading zeros.");
                    return false;
                }
                canonical = integer;
                return true;
            case AppConfigurationValueType.Decimal:
                if (value.ValueKind != JsonValueKind.String)
                {
                    error = new FieldError("value", "TYPE_MISMATCH", "Decimal values must be invariant decimal strings so they are not rounded through floating-point.");
                    return false;
                }
                var decimalText = value.GetString() ?? "";
                if (!IsCanonicalDecimal(decimalText))
                {
                    error = new FieldError("value", "DECIMAL_INVALID", "Decimal values must use invariant digits and an optional fraction, without thousands separators or exponents.");
                    return false;
                }
                canonical = decimalText;
                return true;
            case AppConfigurationValueType.DateTime:
                if (value.ValueKind != JsonValueKind.String)
                {
                    error = new FieldError("value", "TYPE_MISMATCH", "Date-time values must be JSON strings.");
                    return false;
                }
                if (!TryNormalizeDateTime(value.GetString() ?? "", out var utc))
                {
                    error = new FieldError("value", "DATETIME_INVALID", "Date-time values must be ISO 8601 with an explicit offset or UTC marker.");
                    return false;
                }
                canonical = utc;
                return true;
            case AppConfigurationValueType.Json:
                if (value.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
                {
                    error = new FieldError("value", "JSON_SCALAR_REJECTED", "JSON values must be an object or an array.");
                    return false;
                }
                return TryCanonicalJson(value.GetRawText(), out canonical, out error);
            case AppConfigurationValueType.SecretReference:
                error = new FieldError("value", "SECRET_VALUE_FORBIDDEN", "Secret material cannot be stored.");
                return false;
            default:
                return false;
        }
    }

    public static bool IsConfigurationKey(string key)
    {
        if (key.Length is < 1 or > AppConfigurationLimits.KeyMaxLength)
            return false;
        var segmentStart = true;
        var segmentLength = 0;
        foreach (var c in key)
        {
            if (c is '.' )
            {
                if (segmentStart || segmentLength == 0)
                    return false;
                segmentStart = true;
                segmentLength = 0;
                continue;
            }
            if (char.IsWhiteSpace(c) || char.IsControl(c) || c is '_' or '/' or '\\' or ':' or ' ')
                return false;
            if (segmentStart)
            {
                if (c is < 'a' or > 'z')
                    return false;
                segmentStart = false;
            }
            else if (!char.IsAsciiLetterOrDigit(c))
            {
                return false;
            }
            segmentLength++;
        }
        return !segmentStart && segmentLength > 0;
    }

    public static bool IsSecretReference(string value)
    {
        if (value.Length is < 17 or > AppConfigurationLimits.SecretReferenceMaxLength)
            return false;
        const string prefix = "secretref:";
        if (!value.StartsWith(prefix, StringComparison.Ordinal))
            return false;
        var rest = value[prefix.Length..];
        if (rest.Length < 8 || !char.IsAsciiLetterOrDigit(rest[0]) || !char.IsLower(rest[0]) && !char.IsDigit(rest[0]))
            return false;
        for (var i = 0; i < rest.Length; i++)
        {
            var c = rest[i];
            var ok = (c is >= 'a' and <= 'z') || (c is >= '0' and <= '9') || c is '.' or '_' or ':' or '-';
            if (!ok)
                return false;
        }
        return true;
    }

    private static bool IsScopeId(string value)
    {
        if (value.Length is < 1 or > AppConfigurationLimits.ScopeIdMaxLength)
            return false;
        if (value[0] is < 'a' or > 'z')
            return false;
        foreach (var c in value)
        {
            if (!((c is >= 'a' and <= 'z') || (c is >= '0' and <= '9') || c == '-'))
                return false;
        }
        return true;
    }

    private static bool IsCanonicalInteger(string text)
    {
        if (text.Length is 0 or > 20)
            return false;
        var index = 0;
        if (text[0] == '-')
        {
            if (text.Length == 1)
                return false;
            index = 1;
        }
        if (text[index] == '0')
            return text.Length == index + 1 && text[0] != '-';
        for (var i = index; i < text.Length; i++)
        {
            if (text[i] is < '0' or > '9')
                return false;
        }
        if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            return false;
        return parsed.ToString(CultureInfo.InvariantCulture) == text;
    }

    private static bool IsCanonicalDecimal(string text)
    {
        if (text.Length is 0 or > 60)
            return false;
        var index = 0;
        if (text[0] == '-')
        {
            if (text.Length == 1)
                return false;
            index = 1;
        }
        var dot = text.IndexOf('.', index);
        var whole = dot < 0 ? text[index..] : text[index..dot];
        if (whole.Length == 0 || whole.Length > 1 && whole[0] == '0')
            return false;
        if (whole.Any(c => c is < '0' or > '9'))
            return false;
        if (dot >= 0)
        {
            var fraction = text[(dot + 1)..];
            if (fraction.Length == 0 || fraction.Length > 28 || fraction.Any(c => c is < '0' or > '9'))
                return false;
        }
        if (!decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
            return false;
        return parsed.ToString(CultureInfo.InvariantCulture) == text;
    }

    private static bool TryNormalizeDateTime(string text, out string utc)
    {
        utc = "";
        if (text.Contains(' ') || !text.EndsWith('Z') && text.IndexOf('+', 10) < 0 && text.IndexOf('-', 10) < 0)
            return false;
        if (!DateTimeOffset.TryParseExact(text, DateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return false;
        utc = parsed.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);
        return true;
    }

    private static bool TryCanonicalJson(string raw, out string? canonical, out FieldError error)
    {
        canonical = null;
        var bytes = Encoding.UTF8.GetBytes(raw);
        if (bytes.Length > AppConfigurationLimits.JsonMaxBytes)
        {
            error = new FieldError("value", "VALUE_TOO_LARGE", "JSON values must be 16384 bytes or fewer.");
            return false;
        }

        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions
        {
            CommentHandling = JsonCommentHandling.Disallow,
            MaxDepth = 64
        });
        var objectNames = new Stack<HashSet<string>>();
        var depth = 0;
        var started = false;
        var completed = false;
        try
        {
            while (reader.Read())
            {
                if (completed)
                {
                    error = new FieldError("value", "INVALID_JSON", "JSON value must be a single object or array.");
                    return false;
                }
                switch (reader.TokenType)
                {
                    case JsonTokenType.StartObject:
                    case JsonTokenType.StartArray:
                        if (!started && reader.TokenType == JsonTokenType.StartArray)
                        {
                            started = true;
                        }
                        else if (!started)
                        {
                            started = true;
                        }
                        depth++;
                        if (depth > AppConfigurationLimits.JsonMaxDepth)
                        {
                            error = new FieldError("value", "JSON_DEPTH_EXCEEDED", "JSON nesting exceeds the maximum depth of 16.");
                            return false;
                        }
                        if (reader.TokenType == JsonTokenType.StartObject)
                            objectNames.Push(new HashSet<string>(StringComparer.Ordinal));
                        break;
                    case JsonTokenType.EndObject:
                        depth--;
                        objectNames.Pop();
                        if (depth == 0)
                            completed = true;
                        break;
                    case JsonTokenType.EndArray:
                        depth--;
                        if (depth == 0)
                            completed = true;
                        break;
                    case JsonTokenType.PropertyName:
                        var name = reader.GetString() ?? "";
                        if (name == "$type")
                        {
                            error = new FieldError("value", "UNSAFE_POLYMORPHIC_JSON", "JSON type-discriminator properties are not allowed.");
                            return false;
                        }
                        if (objectNames.Count == 0 || !objectNames.Peek().Add(name))
                        {
                            error = new FieldError("value", "DUPLICATE_JSON_PROPERTY", "Duplicate JSON property names are not allowed.");
                            return false;
                        }
                        break;
                    default:
                        if (!started)
                        {
                            error = new FieldError("value", "JSON_SCALAR_REJECTED", "JSON values must be an object or an array.");
                            return false;
                        }
                        break;
                }
            }
        }
        catch (JsonException)
        {
            error = new FieldError("value", "INVALID_JSON", "JSON payload is not valid.");
            return false;
        }

        if (!completed)
        {
            error = new FieldError("value", "INVALID_JSON", "JSON payload is not valid.");
            return false;
        }

        var node = JsonNode.Parse(raw);
        canonical = node!.ToJsonString(CanonicalJson);
        if (Encoding.UTF8.GetByteCount(canonical) > AppConfigurationLimits.JsonMaxBytes)
        {
            error = new FieldError("value", "VALUE_TOO_LARGE", "JSON values must be 16384 bytes or fewer.");
            canonical = null;
            return false;
        }
        error = new FieldError("value", "VALUE_INVALID", "Value does not match the declared type.");
        return true;
    }

    private static TEnum? ReadEnum<TEnum>(JsonElement body, string name, bool required, List<FieldError> errors) where TEnum : struct, Enum
    {
        if (!body.TryGetProperty(name, out var property) || property.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            if (required)
                errors.Add(new FieldError(name, "REQUIRED", $"{name} is required."));
            return null;
        }
        if (property.ValueKind != JsonValueKind.String || !Enum.TryParse<TEnum>(property.GetString(), ignoreCase: false, out var parsed) || !Enum.IsDefined(parsed))
        {
            errors.Add(new FieldError(name, "UNSUPPORTED_VALUE", $"{name} is not a supported value."));
            return null;
        }
        return parsed;
    }

    private static int? ReadSchemaVersion(JsonElement body, List<FieldError> errors)
    {
        if (!body.TryGetProperty("schemaVersion", out var property) || property.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            errors.Add(new FieldError("schemaVersion", "REQUIRED", "schemaVersion is required."));
            return null;
        }
        if (property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out var version) || property.GetRawText().Contains('.') || version < 1 || version > AppConfigurationLimits.SchemaVersionMax)
        {
            errors.Add(new FieldError("schemaVersion", "SCHEMA_VERSION_INVALID", "schemaVersion must be a positive integer."));
            return null;
        }
        return version;
    }

    private static string? ReadOptionalString(JsonElement body, string name)
    {
        if (!body.TryGetProperty(name, out var property) || property.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;
        return property.ValueKind == JsonValueKind.String ? property.GetString() : property.GetRawText();
    }
}

public static class RowVersionCodec
{
    public static string ToETag(byte[] rowVersion) => $"\"{Convert.ToBase64String(rowVersion)}\"";

    public static bool TryParse(string? ifMatch, out byte[] rowVersion)
    {
        rowVersion = [];
        if (string.IsNullOrWhiteSpace(ifMatch))
            return false;
        var value = ifMatch.Trim();
        if (value.Contains(','))
            return false;
        if (value.StartsWith("W/", StringComparison.Ordinal) || value.Length < 2 || value[0] != '"' || value[^1] != '"')
            return false;
        try
        {
            rowVersion = Convert.FromBase64String(value[1..^1]);
            return rowVersion.Length == 8;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public static class AppConfigurationResponses
{
    public static AppConfigurationResponse ToResponse(AppConfigurationRecord record)
    {
        return new AppConfigurationResponse
        {
            Id = record.Id,
            OwnerType = record.OwnerType.ToString(),
            ScopeType = record.ScopeType.ToString(),
            ScopeId = record.ScopeId,
            Key = record.Key,
            ValueType = record.ValueType.ToString(),
            Value = ToJsonValue(record.ValueType, record.CanonicalValue),
            SecretReferenceConfigured = record.ValueType == AppConfigurationValueType.SecretReference,
            SchemaVersion = record.SchemaVersion,
            Status = record.Status.ToString(),
            ETag = RowVersionCodec.ToETag(record.RowVersion),
            Label = record.Label,
            Description = record.Description,
            Category = record.Category,
            UpdatedAtUtc = record.UpdatedAtUtc
        };
    }

    public static IReadOnlyList<OwnerScopeCapability> OwnerScopes { get; } =
    [
        new OwnerScopeCapability("Platform", true, null),
        new OwnerScopeCapability("Product", false, "Product configuration requires trusted product context and the tenant database boundary."),
        new OwnerScopeCapability("Tenant", false, "Tenant configuration requires trusted tenant context and tenant database routing.")
    ];

    private static JsonElement? ToJsonValue(AppConfigurationValueType type, string? canonical)
    {
        if (canonical is null || type == AppConfigurationValueType.SecretReference)
            return null;
        var json = type is AppConfigurationValueType.Boolean or AppConfigurationValueType.Json
            ? canonical
            : JsonSerializer.Serialize(canonical);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
