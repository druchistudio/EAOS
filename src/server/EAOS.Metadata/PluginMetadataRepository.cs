using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using EAOS.Contracts.Identity;
using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Metadata;

namespace EAOS.Metadata;

/// <summary>
/// Authoritative persistence boundary for plugin-base metadata definitions.
/// Application drafts and runtime projections must reference these definitions rather than own copies.
/// </summary>
public interface IPluginMetadataRepository
{
    event Action? Changed;
    bool Exists(string pluginId);
    IReadOnlyList<MetadataDefinitionRecord> List(string pluginId);
    void Save(string pluginId, IReadOnlyList<MetadataDefinitionRecord> definitions);
}

/// <summary>
/// File-backed repository used by the platform authoring host. Files are plugin-scoped and
/// contain canonical metadata contract records, not runtime UI models.
/// </summary>
public sealed class FilePluginMetadataRepository : IPluginMetadataRepository
{
    private const string DocumentKind = "eaos.metadata.plugin-definitions";
    private const int DocumentSchema = 1;
    private static readonly JsonSerializerOptions Json = CreateJsonOptions();
    private readonly object _gate = new();
    private readonly string _directory;

    public event Action? Changed;

    public static JsonSerializerOptions CreateSerializerOptions() => CreateJsonOptions();

    public static void ValidateDocument(string pluginId, IReadOnlyList<MetadataDefinitionRecord> definitions) =>
        Validate(pluginId, definitions);

    public FilePluginMetadataRepository(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Metadata repository directory is required.", nameof(directory));
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);
    }

    public bool Exists(string pluginId)
    {
        lock (_gate)
            return File.Exists(PathFor(pluginId));
    }

    public IReadOnlyList<MetadataDefinitionRecord> List(string pluginId)
    {
        lock (_gate)
        {
            var path = PathFor(pluginId);
            if (!File.Exists(path))
                return [];
            return Read(path, pluginId).Definitions;
        }
    }

    public void Save(string pluginId, IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        lock (_gate)
        {
            var path = PathFor(pluginId);
            Validate(pluginId, definitions);
            var document = new PluginMetadataDefinitionDocument
            {
                PluginId = pluginId,
                Definitions = definitions.ToList()
            };
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonSerializer.Serialize(document, Json));
                File.Move(temporary, path, overwrite: true);
                Changed?.Invoke();
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }
    }

    private string PathFor(string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId) ||
            pluginId is "." or ".." ||
            pluginId.IndexOfAny(['\\', '/', ':']) >= 0 ||
            pluginId.Any(char.IsControl))
            throw new ArgumentException("Plugin id must be a non-empty identity and cannot be a path.", nameof(pluginId));
        _ = PluginId.Parse(pluginId);
        return Path.Combine(_directory, pluginId + ".json");
    }

    private static PluginMetadataDefinitionDocument Read(string path, string expectedPluginId)
    {
        PluginMetadataDefinitionDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<PluginMetadataDefinitionDocument>(File.ReadAllText(path), Json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Plugin metadata document contains invalid JSON.", exception);
        }

        if (document is null || document.DocumentKind != DocumentKind || document.DocumentSchema != DocumentSchema)
            throw new InvalidDataException("Plugin metadata document kind or schema is not supported.");
        if (!string.Equals(document.PluginId, expectedPluginId, StringComparison.Ordinal))
            throw new InvalidDataException("Plugin metadata document identity does not match the requested plugin.");
        document.Definitions ??= [];
        Validate(expectedPluginId, document.Definitions);
        return document;
    }

    private static void Validate(string pluginId, IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        var trustedPlugin = PluginId.Parse(pluginId);
        var trustedNamespace = PluginMetadataNamespace.Derive(trustedPlugin);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var seenRelationships = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            if (definition is null)
                throw new InvalidDataException("Plugin metadata document contains a null definition.");
            if (!Enum.IsDefined(definition.Category))
                throw new InvalidDataException("Plugin metadata definition category is not supported.");
            if (!definition.Id.IsAssigned || !seen.Add(definition.Id.Value))
                throw new InvalidDataException("Plugin metadata definitions require unique assigned definition ids.");
            if (!definition.SchemaVersion.IsAssigned || !definition.DefinitionVersion.IsAssigned)
                throw new InvalidDataException("Plugin metadata definitions require assigned schema and definition versions.");
            if (definition.Scope != MetadataScope.PluginBase ||
                !definition.Owner.IsPlugin ||
                definition.Owner.Plugin != trustedPlugin)
                throw new InvalidDataException("Plugin metadata definition owner and scope must match the trusted plugin identity.");
            if (definition.Namespace != trustedNamespace)
                throw new InvalidDataException("Plugin metadata definition namespace must be derived from its trusted plugin identity.");
            if (definition.OwningPlugin.IsAssigned && definition.OwningPlugin != trustedPlugin)
                throw new InvalidDataException("Plugin metadata definition cannot claim another owning plugin.");
            var payloadCount = (definition.Entity is null ? 0 : 1)
                + (definition.Field is null ? 0 : 1)
                + (definition.Relationship is null ? 0 : 1)
                + (definition.Form is null ? 0 : 1)
                + (definition.ListTable is null ? 0 : 1);
            var payloadMatchesCategory = definition.Category switch
            {
                MetadataCategory.Entity => definition.Entity is not null && definition.Field is null && definition.Relationship is null && definition.Form is null && definition.ListTable is null,
                MetadataCategory.Field => definition.Field is not null && definition.Entity is null && definition.Relationship is null && definition.Form is null && definition.ListTable is null,
                MetadataCategory.Relationship => definition.Relationship is not null && definition.Entity is null && definition.Field is null && definition.Form is null && definition.ListTable is null,
                MetadataCategory.Form => definition.Form is not null && definition.Entity is null && definition.Field is null && definition.Relationship is null && definition.ListTable is null,
                MetadataCategory.ListTable => definition.ListTable is not null && definition.Entity is null && definition.Field is null && definition.Relationship is null && definition.Form is null,
                _ => payloadCount == 0
            };
            if (!payloadMatchesCategory)
                throw new InvalidDataException("Plugin metadata category and payload do not match.");
            if (definition.Category == MetadataCategory.Entity &&
                (!definition.Entity!.Id.IsAssigned || definition.Entity.OwningPlugin != trustedPlugin))
                throw new InvalidDataException("Plugin entity metadata payload must belong to its trusted plugin owner.");
            if (definition.Category == MetadataCategory.Relationship)
            {
                var relationship = definition.Relationship!;
                if (!relationship.Id.IsAssigned || relationship.DeclarationId != definition.Id ||
                    !seenRelationships.Add(relationship.Id.Value))
                    throw new InvalidDataException("Plugin relationship metadata requires a unique relationship id matching its definition declaration.");
            }
        }

        var entitiesByDefinition = definitions
            .Where(item => item.Category == MetadataCategory.Entity && item.Entity is not null)
            .ToDictionary(item => item.Id.Value, StringComparer.Ordinal);

        void ValidateFieldReference(MetadataReference? reference, EntityPayload target, string path, bool required = false)
        {
            if (reference is null)
            {
                if (required)
                    throw new InvalidDataException($"Plugin metadata reference '{path}' is required.");
                return;
            }
            if (!reference.DeclarationId.IsAssigned ||
                reference.ExpectedCategory != MetadataCategory.Field ||
                !reference.Owner.IsPlugin ||
                reference.Owner.Plugin != trustedPlugin ||
                reference.Namespace != trustedNamespace ||
                !(target.Fields ?? []).Any(field => field.DeclarationId == reference.DeclarationId))
                throw new InvalidDataException($"Plugin metadata reference '{path}' is not a field owned by the referenced entity.");
        }

        EntityPayload ValidateEntityReference(MetadataReference? reference, string path)
        {
            if (reference is null ||
                !reference.DeclarationId.IsAssigned ||
                reference.ExpectedCategory != MetadataCategory.Entity ||
                !reference.Owner.IsPlugin ||
                reference.Owner.Plugin != trustedPlugin ||
                reference.Namespace != trustedNamespace ||
                !entitiesByDefinition.TryGetValue(reference.DeclarationId.Value, out var target) ||
                target.Entity is null)
                throw new InvalidDataException($"Plugin metadata reference '{path}' is not a trusted entity definition.");
            return target.Entity;
        }

        foreach (var definition in definitions)
        {
            if (definition.Relationship is { } relationship)
            {
                var sourceEntity = ValidateEntityReference(relationship.SourceEntity, "relationship.sourceEntity");
                var targetEntity = ValidateEntityReference(relationship.TargetEntity, "relationship.targetEntity");
                ValidateFieldReference(relationship.SourceField, sourceEntity, "relationship.sourceField", required: true);
                ValidateFieldReference(relationship.TargetField, targetEntity, "relationship.targetField", required: true);
            }
            if (definition.Form is { } form)
            {
                var target = ValidateEntityReference(form.Entity, "form.entity");
                if (form.Sections is null)
                    throw new InvalidDataException("Plugin form metadata requires a sections collection.");
                foreach (var section in form.Sections)
                {
                    if (section.Fields is null)
                        throw new InvalidDataException($"Plugin form section '{section.Id}' requires a fields collection.");
                    foreach (var field in section.Fields)
                        ValidateFieldReference(field, target, "form.sections." + section.Id, required: true);
                }
            }
            if (definition.ListTable is { } list)
            {
                var target = ValidateEntityReference(list.Entity, "listTable.entity");
                if (list.Columns is null)
                    throw new InvalidDataException("Plugin list metadata requires a columns collection.");
                foreach (var column in list.Columns)
                    ValidateFieldReference(column.Field, target, "listTable.columns", required: true);
                foreach (var field in list.AvailableColumns ?? [])
                    ValidateFieldReference(field, target, "listTable.availableColumns");
                foreach (var field in list.MobileSecondary ?? [])
                    ValidateFieldReference(field, target, "listTable.mobileSecondary");
                foreach (var field in list.MobileStatus ?? [])
                    ValidateFieldReference(field, target, "listTable.mobileStatus");
                foreach (var field in list.Groupable ?? [])
                    ValidateFieldReference(field, target, "listTable.groupable");
                ValidateFieldReference(list.DefaultSortField, target, "listTable.defaultSortField");
                ValidateFieldReference(list.PrimaryField, target, "listTable.primaryField");
                ValidateFieldReference(list.MobileValue, target, "listTable.mobileValue");
            }
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        options.Converters.Add(new DefinitionOwnerJsonConverter());
        options.Converters.Add(new ParseableValueObjectJsonConverterFactory());
        return options;
    }

    private sealed class DefinitionOwnerJsonConverter : JsonConverter<DefinitionOwner>
    {
        public override DefinitionOwner Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException("Metadata definition owner identity must be a string.");
            var identity = reader.GetString() ?? "";
            if (identity.Length == 0)
                return default;
            if (identity.StartsWith("plugin:", StringComparison.Ordinal))
                return DefinitionOwner.ForPlugin(PluginId.Parse(identity["plugin:".Length..]));
            if (identity.StartsWith("application:", StringComparison.Ordinal))
                return DefinitionOwner.ForApplication(ApplicationId.Parse(identity["application:".Length..]));
            throw new JsonException("Metadata definition owner identity is invalid.");
        }

        public override void Write(Utf8JsonWriter writer, DefinitionOwner value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.Identity);
    }

    private sealed class ParseableValueObjectJsonConverterFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert)
        {
            if (!typeToConvert.IsValueType || typeToConvert.IsEnum ||
                typeToConvert.Namespace?.StartsWith("EAOS.Contracts.", StringComparison.Ordinal) != true)
                return false;
            return typeToConvert.GetMethod(
                "Parse",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: [typeof(string)],
                modifiers: null)?.ReturnType == typeToConvert;
        }

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            var converterType = typeof(ParseableValueObjectJsonConverter<>).MakeGenericType(typeToConvert);
            return (JsonConverter)Activator.CreateInstance(converterType, nonPublic: true)!;
        }
    }

    private sealed class ParseableValueObjectJsonConverter<T> : JsonConverter<T> where T : struct
    {
        private static readonly MethodInfo ParseMethod = typeof(T).GetMethod(
            "Parse",
            BindingFlags.Public | BindingFlags.Static,
            binder: null,
            types: [typeof(string)],
            modifiers: null)!;

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
                throw new JsonException("Metadata value object must be a string.");
            var value = reader.GetString();
            if (string.IsNullOrEmpty(value))
                return default;
            try
            {
                return (T)ParseMethod.Invoke(null, [value])!;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                throw new JsonException("Metadata value object is invalid.", exception.InnerException);
            }
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString());
    }
}

/// <summary>Versioned on-disk envelope for one plugin's canonical metadata definitions.</summary>
public sealed class PluginMetadataDefinitionDocument
{
    public string DocumentKind { get; set; } = "eaos.metadata.plugin-definitions";
    public int DocumentSchema { get; set; } = 1;
    public string PluginId { get; set; } = "";
    public List<MetadataDefinitionRecord> Definitions { get; set; } = [];
}
