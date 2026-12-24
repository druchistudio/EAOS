using System.Text.Json;

namespace EAOS.DruChi.Studio.Domain;

/// <summary>
/// Versioned tenant-owned Section composition. Canonical Block child definitions remain
/// platform-owned; this document stores only Block placements and permitted slot overrides.
/// </summary>
public sealed record StudioCompositionDocument
{
    public const int CurrentSchemaVersion = 1;
    public const int MaximumUtf8Bytes = 128 * 1024;
    public const int MaximumPlacementsPerSection = 64;

    private StudioCompositionDocument(IReadOnlyList<StudioBlockPlacement> blocks)
        => Blocks = blocks;

    public int CompositionSchemaVersion => CurrentSchemaVersion;
    public IReadOnlyList<StudioBlockPlacement> Blocks { get; }

    /// <summary>
    /// Returns null when the payload is legacy Section content (no composition marker).
    /// A present but unsupported marker is rejected and never falls back to legacy parsing.
    /// </summary>
    public static StudioCompositionDocument? ParseSectionContent(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw Invalid("composition-json-required", "Section content is required.");

        if (System.Text.Encoding.UTF8.GetByteCount(json) > MaximumUtf8Bytes)
            throw Invalid("composition-size-limit", "Section composition exceeds the 128 KB limit.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 24 });
        }
        catch (JsonException)
        {
            throw Invalid("composition-json-invalid", "Section content must be valid JSON.");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw Invalid("composition-object-required", "Section content must be a JSON object.");

            RejectDuplicateProperties(root, "$");
            if (!root.TryGetProperty("compositionSchemaVersion", out var version))
                return null;

            if (version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var schemaVersion)
                || schemaVersion != CurrentSchemaVersion)
                throw Invalid("composition-schema-unsupported", "The Section composition schema version is not supported.");

            EnsureOnly(root, ["compositionSchemaVersion", "blocks"], "$");
            if (!root.TryGetProperty("blocks", out var blocksElement) || blocksElement.ValueKind != JsonValueKind.Array)
                throw Invalid("composition-blocks-required", "A v1 composition must contain a blocks array.");
            if (blocksElement.GetArrayLength() > MaximumPlacementsPerSection)
                throw Invalid("composition-placement-limit", "A Section cannot contain more than 64 Block placements.");

            var blocks = new List<StudioBlockPlacement>();
            var ids = new HashSet<Guid>();
            var orders = new HashSet<int>();
            var index = 0;
            foreach (var item in blocksElement.EnumerateArray())
            {
                var path = $"blocks[{index}]";
                if (item.ValueKind != JsonValueKind.Object)
                    throw Invalid("composition-placement-invalid", $"{path} must be an object.");
                EnsureOnly(item, ["instanceId", "assetId", "versionId", "sortOrder", "overrides", "visibility"], path);

                var instanceId = ReadGuid(item, "instanceId", path);
                var assetId = ReadGuid(item, "assetId", path);
                var versionId = ReadGuid(item, "versionId", path);
                var sortOrder = ReadNonNegativeInt(item, "sortOrder", path);
                if (!ids.Add(instanceId))
                    throw Invalid("composition-instance-duplicate", $"{path}.instanceId is duplicated.");
                if (!orders.Add(sortOrder))
                    throw Invalid("composition-order-duplicate", $"{path}.sortOrder is duplicated.");

                JsonElement? overrides = null;
                if (item.TryGetProperty("overrides", out var overrideElement))
                {
                    if (overrideElement.ValueKind != JsonValueKind.Object)
                        throw Invalid("composition-overrides-invalid", $"{path}.overrides must be an object.");
                    overrides = overrideElement.Clone();
                }

                var enabled = true;
                if (item.TryGetProperty("visibility", out var visibility))
                {
                    if (visibility.ValueKind != JsonValueKind.Object)
                        throw Invalid("composition-visibility-invalid", $"{path}.visibility must be an object.");
                    EnsureOnly(visibility, ["enabled"], $"{path}.visibility");
                    if (visibility.TryGetProperty("enabled", out var enabledElement))
                    {
                        if (enabledElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                            throw Invalid("composition-visibility-invalid", $"{path}.visibility.enabled must be boolean.");
                        enabled = enabledElement.GetBoolean();
                    }
                }

                blocks.Add(new StudioBlockPlacement(instanceId, assetId, versionId, sortOrder, overrides, enabled));
                index++;
            }

            return new StudioCompositionDocument(blocks
                .OrderBy(block => block.SortOrder)
                .ThenBy(block => block.InstanceId)
                .ToArray());
        }
    }

    private static Guid ReadGuid(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String
            || !Guid.TryParse(value.GetString(), out var parsed) || parsed == Guid.Empty)
            throw Invalid("composition-guid-invalid", $"{path}.{name} must be a non-empty GUID.");
        return parsed;
    }

    private static int ReadNonNegativeInt(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number
            || !value.TryGetInt32(out var parsed) || parsed < 0)
            throw Invalid("composition-order-invalid", $"{path}.{name} must be a non-negative integer.");
        return parsed;
    }

    private static void EnsureOnly(JsonElement element, IReadOnlyCollection<string> allowed, string path)
    {
        foreach (var property in element.EnumerateObject())
            if (!allowed.Contains(property.Name, StringComparer.Ordinal))
                throw Invalid("composition-property-unknown", $"{path}.{property.Name} is not supported.");
    }

    private static void RejectDuplicateProperties(JsonElement element, string path)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw Invalid("composition-property-duplicate", $"{path}.{property.Name} is duplicated.");
                RejectDuplicateProperties(property.Value, $"{path}.{property.Name}");
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var child in element.EnumerateArray())
                RejectDuplicateProperties(child, $"{path}[{index++}]");
        }
    }

    private static StudioDomainException Invalid(string code, string message) => new(code, message);
}

public sealed record StudioBlockPlacement(
    Guid InstanceId,
    Guid AssetId,
    Guid VersionId,
    int SortOrder,
    JsonElement? Overrides,
    bool Enabled);
