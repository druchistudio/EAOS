using System.Text.Json;
using System.Text.Json.Nodes;

namespace EAOS.DruChi.Studio.Domain;

public sealed record StudioCatalogueVersion(
    Guid AssetId,
    Guid VersionId,
    string AssetType,
    string AssetKey,
    string Status,
    string Checksum,
    string DocumentJson,
    string RuntimeMin,
    int RuntimeMaxMajor,
    string ScopeKind,
    IReadOnlyList<string> ScopeValues);

public interface IStudioCatalogueVersionSource
{
    Task<StudioCatalogueVersion?> FindPublishedVersionAsync(
        Guid assetId, Guid versionId, string assetType, string applicationCode, string tenantId,
        CancellationToken cancellationToken);
}

public sealed record StudioResolvedDependency(
    Guid AssetId, Guid VersionId, string AssetType, string AssetKey, string Checksum);

/// <summary>Server-side deterministic expansion of tenant placements against exact platform catalogue pins.</summary>
public sealed class StudioCompositionResolver(IStudioCatalogueVersionSource catalogue, int maximumDepth = 8, int maximumExpandedNodes = 512)
{
    public async Task<string> BuildManifestAsync(
        IReadOnlyList<WebsiteSection> sections, string applicationCode, string tenantId,
        CancellationToken cancellationToken = default)
    {
        if (maximumDepth is < 1 or > 16 || maximumExpandedNodes is < 1 or > 512)
            throw new ArgumentOutOfRangeException(nameof(maximumDepth), "Composition bounds must be within the supported hard ceilings.");
        var dependencies = new Dictionary<Guid, StudioResolvedDependency>();
        var expanded = 0;
        var sectionNodes = new List<JsonObject>();

        foreach (var section in sections.OrderBy(item => item.SortOrder).ThenBy(item => item.Id))
        {
            var composition = StudioCompositionDocument.ParseSectionContent(section.ContentJson);
            if (composition is null)
            {
                sectionNodes.Add(new JsonObject
                {
                    ["sectionId"] = section.Id.ToString("D"),
                    ["sectionType"] = section.SectionType,
                    ["schemaId"] = section.SchemaId,
                    ["schemaVersion"] = section.SchemaVersion,
                    ["sortOrder"] = section.SortOrder,
                    ["legacyContentJson"] = section.ContentJson
                });
                continue;
            }

            var blocks = new JsonArray();
            foreach (var placement in composition.Blocks)
            {
                if (!placement.Enabled) continue;
                var path = $"{placement.InstanceId:D}";
                var block = await ExpandAsync(placement.AssetId, placement.VersionId, "Block", placement.Overrides,
                    path, 1, applicationCode, tenantId, dependencies, new HashSet<Guid>(), () => ++expanded, cancellationToken);
                block["instancePath"] = path;
                block["sortOrder"] = placement.SortOrder;
                blocks.Add(block);
            }

            sectionNodes.Add(new JsonObject
            {
                ["sectionId"] = section.Id.ToString("D"),
                ["sectionType"] = section.SectionType,
                ["schemaId"] = section.SchemaId,
                ["schemaVersion"] = section.SchemaVersion,
                ["sortOrder"] = section.SortOrder,
                ["blocks"] = blocks
            });
        }

        var dependencyNodes = new JsonArray(dependencies.Values
            .OrderBy(item => item.AssetType, StringComparer.Ordinal)
            .ThenBy(item => item.AssetKey, StringComparer.Ordinal)
            .ThenBy(item => item.VersionId)
            .Select(item => (JsonNode?)new JsonObject
            {
                ["assetId"] = item.AssetId.ToString("D"),
                ["versionId"] = item.VersionId.ToString("D"),
                ["assetType"] = item.AssetType,
                ["assetKey"] = item.AssetKey,
                ["checksum"] = item.Checksum
            }).ToArray());

        var manifest = new JsonObject
        {
            ["manifestSchemaVersion"] = 1,
            ["applicationCode"] = applicationCode,
            ["tenantId"] = tenantId,
            ["sections"] = new JsonArray(sectionNodes.Cast<JsonNode?>().ToArray()),
            ["dependencies"] = dependencyNodes,
            ["expandedNodeCount"] = expanded
        };
        var canonical = StudioManifestCanonicalizer.Canonicalize(manifest.ToJsonString());
        var checksum = StudioManifestCanonicalizer.ComputeSha256(canonical);
        manifest["manifestChecksum"] = checksum;
        return StudioManifestCanonicalizer.Canonicalize(manifest.ToJsonString());
    }

    private async Task<JsonObject> ExpandAsync(
        Guid assetId, Guid versionId, string expectedType, JsonElement? overrides, string path, int depth,
        string applicationCode, string tenantId, Dictionary<Guid, StudioResolvedDependency> dependencies, HashSet<Guid> ancestorVersions,
        Func<int> nextExpanded, CancellationToken cancellationToken)
    {
        if (depth > maximumDepth)
            throw new StudioDomainException("composition-depth-limit", $"Composition path {path} exceeds the configured depth limit.");
        if (ancestorVersions.Contains(versionId))
            throw new StudioDomainException("composition-cycle", $"The pinned Block graph contains a cycle at {path}.");
        var currentAncestors = new HashSet<Guid>(ancestorVersions) { versionId };
        if (nextExpanded() > maximumExpandedNodes)
            throw new StudioDomainException("composition-expansion-limit", "Expanded Block/Element count exceeds the 512-node limit.");

        var version = await catalogue.FindPublishedVersionAsync(assetId, versionId, expectedType,
            applicationCode, tenantId, cancellationToken)
            ?? throw new StudioDomainException("composition-pin-unresolved", $"The exact published {expectedType} pin at {path} is unavailable.");
        if (version.AssetId != assetId || version.VersionId != versionId || version.AssetType != expectedType
            || !string.Equals(version.Status, "Published", StringComparison.Ordinal))
            throw new StudioDomainException("composition-pin-invalid", $"The exact {expectedType} pin at {path} is not a matching Published version.");
        if (string.IsNullOrWhiteSpace(version.Checksum) || version.Checksum.Length != 64
            || !version.Checksum.All(Uri.IsHexDigit))
            throw new StudioDomainException("composition-checksum-invalid", $"The pinned {expectedType} at {path} has an invalid checksum.");
        if (!AdminRuntimeCompatible(version.RuntimeMin, version.RuntimeMaxMajor))
            throw new StudioDomainException("composition-runtime-incompatible", $"The pinned {expectedType} at {path} is incompatible with the current Studio runtime.");

        JsonDocument document;
        try { document = JsonDocument.Parse(version.DocumentJson, new JsonDocumentOptions { MaxDepth = 48 }); }
        catch (JsonException) { throw new StudioDomainException("composition-catalogue-json-invalid", $"The pinned {expectedType} at {path} contains invalid JSON."); }
        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new StudioDomainException("composition-catalogue-document-invalid", $"The pinned {expectedType} at {path} must be a JSON object.");

            if (expectedType == "Element")
            {
                var propertyValues = overrides is { ValueKind: JsonValueKind.Object } ? overrides.Value : EmptyObject();
                ValidateElementProperties(root, propertyValues, path);
                dependencies[versionId] = new StudioResolvedDependency(assetId, versionId, expectedType, version.AssetKey, version.Checksum);
                return new JsonObject
                {
                    ["nodeType"] = "Element",
                    ["assetId"] = assetId.ToString("D"),
                    ["versionId"] = versionId.ToString("D"),
                    ["checksum"] = version.Checksum,
                    ["exportId"] = root.TryGetProperty("exportId", out var exportId) ? exportId.GetString() : null,
                    ["properties"] = JsonNode.Parse(propertyValues.GetRawText())
                };
            }

            if (overrides is { ValueKind: JsonValueKind.Object } && overrides.Value.EnumerateObject().Any())
                throw new StudioDomainException("composition-block-overrides-not-supported", $"Block-level property overrides are not supported at {path}.");

            dependencies[versionId] = new StudioResolvedDependency(assetId, versionId, expectedType, version.AssetKey, version.Checksum);
            if (!root.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Array
                || !root.TryGetProperty("children", out var children) || children.ValueKind != JsonValueKind.Array)
                throw new StudioDomainException("composition-block-document-invalid", $"Block at {path} has no valid slots and children.");

            var slotMap = new Dictionary<string, (HashSet<string> Allowed, int Min, int Max)>(StringComparer.Ordinal);
            foreach (var slot in slots.EnumerateArray())
            {
                if (slot.ValueKind != JsonValueKind.Object || !slot.TryGetProperty("id", out var idNode)
                    || idNode.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(idNode.GetString())
                    || !slot.TryGetProperty("allowedChildTypes", out var allowedNode) || allowedNode.ValueKind != JsonValueKind.Array
                    || !slot.TryGetProperty("minItems", out var minNode) || !minNode.TryGetInt32(out var min)
                    || !slot.TryGetProperty("maxItems", out var maxNode) || !maxNode.TryGetInt32(out var max))
                    throw new StudioDomainException("composition-slot-invalid", $"Block at {path} has an invalid slot declaration.");
                var allowed = allowedNode.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String)
                    .Select(x => x.GetString()!).ToHashSet(StringComparer.Ordinal);
                if (min < 0 || max < min || !slotMap.TryAdd(idNode.GetString()!, (allowed, min, max)))
                    throw new StudioDomainException("composition-slot-invalid", $"Block at {path} has duplicate or invalid slot constraints.");
            }

            var childCounts = slotMap.Keys.ToDictionary(key => key, _ => 0, StringComparer.Ordinal);
            var resolvedChildren = new List<(string Slot, int Order, string ChildPath, JsonObject Node)>();
            var orderedChildren = children.EnumerateArray()
                .Select(child => new
                {
                    Child = child,
                    Slot = child.ValueKind == JsonValueKind.Object && child.TryGetProperty("slotId", out var slotValue)
                        && slotValue.ValueKind == JsonValueKind.String ? slotValue.GetString() ?? "" : "",
                    Order = child.ValueKind == JsonValueKind.Object && child.TryGetProperty("order", out var orderValue)
                        && orderValue.TryGetInt32(out var parsedOrder) ? parsedOrder : int.MaxValue
                })
                .OrderBy(item => item.Slot, StringComparer.Ordinal)
                .ThenBy(item => item.Order)
                .ToArray();
            foreach (var orderedChild in orderedChildren)
            {
                var child = orderedChild.Child;
                var childPath = $"{path}/{orderedChild.Slot}:{orderedChild.Order}";
                if (child.ValueKind != JsonValueKind.Object || !child.TryGetProperty("slotId", out var slotNode)
                    || slotNode.ValueKind != JsonValueKind.String || !slotMap.TryGetValue(slotNode.GetString()!, out var slot)
                    || !child.TryGetProperty("order", out var orderNode) || !orderNode.TryGetInt32(out var order) || order < 0)
                    throw new StudioDomainException("composition-child-invalid", $"Child at {childPath} has invalid slot or order.");
                var hasElement = child.TryGetProperty("element", out var elementRef);
                var hasBlock = child.TryGetProperty("block", out var blockRef);
                if (hasElement == hasBlock)
                    throw new StudioDomainException("composition-child-type-invalid", $"Child at {childPath} must reference exactly one Element or Block.");
                var childType = hasElement ? "Element" : "Block";
                if (!slot.Allowed.Contains(childType))
                    throw new StudioDomainException("composition-slot-child-type", $"Slot {slotNode.GetString()} does not permit {childType} at {childPath}.");
                if (++childCounts[slotNode.GetString()!] > slot.Max)
                    throw new StudioDomainException("composition-slot-cardinality", $"Slot {slotNode.GetString()} exceeds its maximum at {path}.");
                var reference = hasElement ? elementRef : blockRef;
                if (!reference.TryGetProperty("assetId", out var childAssetNode) || !Guid.TryParse(childAssetNode.GetString(), out var childAssetId)
                    || !reference.TryGetProperty("versionId", out var childVersionNode) || !Guid.TryParse(childVersionNode.GetString(), out var childVersionId))
                    throw new StudioDomainException("composition-child-pin-invalid", $"Child at {childPath} has an invalid exact version pin.");
                JsonElement? defaults = child.TryGetProperty("propertyDefaults", out var defaultsNode) ? defaultsNode.Clone() : null;
                if (childType == "Block" && defaults is { ValueKind: JsonValueKind.Object } && defaults.Value.EnumerateObject().Any())
                    throw new StudioDomainException("composition-block-overrides-not-supported", $"Nested Block at {childPath} cannot declare property defaults.");
                var expanded = await ExpandAsync(childAssetId, childVersionId, childType, defaults,
                    childPath, depth + 1, applicationCode, tenantId, dependencies, currentAncestors, nextExpanded, cancellationToken);
                expanded["slotId"] = slotNode.GetString();
                expanded["order"] = order;
                expanded["instancePath"] = childPath;
                resolvedChildren.Add((slotNode.GetString()!, order, childPath, expanded));
            }

            foreach (var (slotId, constraint) in slotMap)
                if (childCounts[slotId] < constraint.Min)
                    throw new StudioDomainException("composition-slot-cardinality", $"Slot {slotId} is below its minimum at {path}.");

            var childNodes = new JsonArray(resolvedChildren.OrderBy(item => item.Slot, StringComparer.Ordinal)
                .ThenBy(item => item.Order).ThenBy(item => item.ChildPath, StringComparer.Ordinal)
                .Select(item => (JsonNode?)item.Node).ToArray());
            return new JsonObject
            {
                ["nodeType"] = "Block",
                ["assetId"] = assetId.ToString("D"),
                ["versionId"] = versionId.ToString("D"),
                ["checksum"] = version.Checksum,
                ["children"] = childNodes
            };
        }
    }

    private static JsonElement EmptyObject()
    {
        using var document = JsonDocument.Parse("{}");
        return document.RootElement.Clone();
    }

    private static void ValidateElementProperties(JsonElement elementDocument, JsonElement values, string path)
    {
        if (!elementDocument.TryGetProperty("properties", out var schema) || schema.ValueKind != JsonValueKind.Object
            || !schema.TryGetProperty("properties", out var definitions) || definitions.ValueKind != JsonValueKind.Object)
            throw new StudioDomainException("composition-element-schema-invalid", $"Element at {path} has no valid property schema.");
        foreach (var property in values.EnumerateObject())
        {
            if (!definitions.TryGetProperty(property.Name, out var definition))
                throw new StudioDomainException("composition-element-property-unknown", $"Property {property.Name} is not declared by the pinned Element at {path}.");
            if (definition.TryGetProperty("type", out var typeNode) && typeNode.ValueKind == JsonValueKind.String)
            {
                var valid = typeNode.GetString() switch
                {
                    "string" => property.Value.ValueKind == JsonValueKind.String,
                    "boolean" => property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                    "number" => property.Value.ValueKind == JsonValueKind.Number,
                    "integer" => property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt64(out var integer) && property.Value.GetDouble() == integer,
                    "array" => property.Value.ValueKind == JsonValueKind.Array,
                    "object" => property.Value.ValueKind == JsonValueKind.Object,
                    _ => false
                };
                if (!valid) throw new StudioDomainException("composition-element-property-type", $"Property {property.Name} has an invalid value type at {path}.");
            }
            if (definition.TryGetProperty("enum", out var enumValues) && enumValues.ValueKind == JsonValueKind.Array
                && !enumValues.EnumerateArray().Any(candidate => candidate.GetRawText() == property.Value.GetRawText()))
                throw new StudioDomainException("composition-element-property-enum", $"Property {property.Name} is not an allowed enum value at {path}.");
            if (definition.TryGetProperty("const", out var constant) && constant.GetRawText() != property.Value.GetRawText())
                throw new StudioDomainException("composition-element-property-const", $"Property {property.Name} does not match its required constant at {path}.");
        }
    }

    private static bool AdminRuntimeCompatible(string runtimeMin, int runtimeMaxMajor)
    {
        if (!Version.TryParse(runtimeMin, out var minimum) || !Version.TryParse("1.0.1", out var current)) return false;
        return minimum <= current && runtimeMaxMajor >= 1;
    }
}
