using System.Text.Json;

namespace EAOS.SaaSManagement.AdminExperience;

/// <summary>
/// Resolves and validates the complete immutable dependency closure of a Block version.
/// Traversal is per placement (so repeated placements remain distinct) and cycle detection
/// uses only the active path (so valid reuse in separate branches is allowed).
/// </summary>
public static class AdminExperienceBlockGraphValidator
{
    public const int DefaultMaximumNestingDepth = 8;
    public const int HardMaximumNestingDepth = 16;
    public const int MaximumExpandedNodes = 512;

    public static async Task<IReadOnlyList<AdminExperienceIssue>> ValidateAsync(
        string ownerId,
        Guid rootVersionId,
        JsonElement rootDocument,
        IAdminExperienceStore store,
        CancellationToken cancellationToken,
        int maximumNestingDepth = DefaultMaximumNestingDepth)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentNullException.ThrowIfNull(store);
        if (maximumNestingDepth is < 1 or > HardMaximumNestingDepth)
            throw new ArgumentOutOfRangeException(nameof(maximumNestingDepth), $"Maximum nesting depth must be between 1 and {HardMaximumNestingDepth}.");

        var issues = new List<AdminExperienceIssue>();
        var activePath = new HashSet<Guid> { rootVersionId };
        var versionCache = new Dictionary<Guid, (AdminAssetVersionRow? Version, AdminAssetRow? Asset)>();
        var assetCache = new Dictionary<string, IReadOnlyList<AdminAssetRow>>(StringComparer.Ordinal);
        var expandedNodes = 0;
        var expansionLimitReached = false;

        await VisitBlockAsync(rootDocument, "children", 1);
        return issues;

        async Task VisitBlockAsync(JsonElement blockDocument, string path, int blockDepth)
        {
            if (!blockDocument.TryGetProperty("children", out var children) || children.ValueKind != JsonValueKind.Array)
                return;

            var index = 0;
            foreach (var child in children.EnumerateArray())
            {
                if (expansionLimitReached) return;
                cancellationToken.ThrowIfCancellationRequested();
                var childPath = $"{path}[{index++}]";
                if (child.ValueKind != JsonValueKind.Object) continue;

                var hasElement = child.TryGetProperty("element", out var elementReference);
                var hasBlock = child.TryGetProperty("block", out var blockReference);
                if (hasElement == hasBlock) continue;
                var isElement = hasElement;
                var reference = isElement ? elementReference : blockReference;

                var expectedType = isElement ? AdminExperienceAssetTypes.Element : AdminExperienceAssetTypes.Block;
                if (!TryReadGuid(reference, "assetId", out var assetId) ||
                    !TryReadGuid(reference, "versionId", out var versionId))
                    continue; // The structural validator already reports malformed pins.

                if (expandedNodes >= MaximumExpandedNodes)
                {
                    expansionLimitReached = true;
                    issues.Add(new(childPath, "BLOCK_EXPANSION_LIMIT", $"Block dependency expansion exceeds {MaximumExpandedNodes} child placements.", "error"));
                    return;
                }
                expandedNodes++;

                if (!versionCache.TryGetValue(versionId, out var cached))
                {
                    var version = await store.FindVersionAsync(ownerId, versionId, cancellationToken);
                    AdminAssetRow? asset = null;
                    if (version is not null)
                    {
                        if (!assetCache.TryGetValue(expectedType, out var assets))
                        {
                            assets = await store.ListAssetsAsync(ownerId, expectedType, cancellationToken);
                            assetCache[expectedType] = assets;
                        }
                        asset = assets.FirstOrDefault(item => item.Id == version.AssetId);
                    }
                    cached = (version, asset);
                    versionCache[versionId] = cached;
                }

                var target = cached.Version;
                var targetAsset = cached.Asset;
                if (target is null || targetAsset is null || target.AssetId != assetId ||
                    targetAsset.AssetType != expectedType)
                {
                    issues.Add(new(childPath, "BLOCK_REFERENCE_UNRESOLVED", "The pinned child version is unavailable for this catalogue owner or does not match the declared asset identity/type.", "error"));
                    continue;
                }
                if (target.Status != AdminExperienceStatuses.Published)
                {
                    issues.Add(new(childPath, "BLOCK_REFERENCE_NOT_PUBLISHED", "Every child dependency must reference an eligible Published immutable version.", "error"));
                    continue;
                }
                if (!string.Equals(target.Checksum, AdminExperienceJson.Sha256Hex(target.Document), StringComparison.OrdinalIgnoreCase))
                {
                    issues.Add(new(childPath, "BLOCK_REFERENCE_CHECKSUM", "The pinned dependency document does not match its immutable checksum.", "error"));
                    continue;
                }
                if (target.SchemaVersion != AdminRuntimeContract.AssetSchemaVersion ||
                    !AdminSemVer.TryParse(target.RuntimeMin, out var minimumRuntime) ||
                    !AdminSemVer.TryParse(AdminRuntimeContract.ShellRuntimeVersion, out var currentRuntime) ||
                    minimumRuntime > currentRuntime || target.RuntimeMaxMajor < AdminRuntimeContract.ShellRuntimeMajor)
                {
                    issues.Add(new(childPath, "BLOCK_REFERENCE_INCOMPATIBLE", "The pinned dependency does not support the current Admin Experience schema and shell runtime.", "error"));
                    continue;
                }

                JsonDocument dependencyDocument;
                try
                {
                    dependencyDocument = JsonDocument.Parse(target.Document, new JsonDocumentOptions { MaxDepth = 48 });
                }
                catch (JsonException)
                {
                    issues.Add(new(childPath, "BLOCK_DEPENDENCY_DOCUMENT_INVALID", "A published dependency contains an invalid immutable document.", "error"));
                    continue;
                }

                using (dependencyDocument)
                {
                    var dependencyRoot = dependencyDocument.RootElement;
                    var duplicateProperties = AdminExperienceDocumentValidator.ValidateDuplicateProperties(dependencyRoot, childPath + ".document");
                    if (duplicateProperties.Count > 0)
                    {
                        issues.AddRange(duplicateProperties);
                        continue;
                    }

                    if (isElement && child.TryGetProperty("propertyDefaults", out var defaults))
                        issues.AddRange(AdminExperienceDocumentValidator.ValidateElementPropertyDefaults(
                            dependencyRoot, defaults, childPath + ".propertyDefaults"));
                    else if (hasBlock && child.TryGetProperty("propertyDefaults", out var blockDefaults))
                    {
                        if (blockDefaults.ValueKind == JsonValueKind.Object && blockDefaults.EnumerateObject().Any())
                            issues.Add(new(childPath + ".propertyDefaults", "BLOCK_DEFAULTS_UNSUPPORTED", "Property defaults can be supplied only to Element children; nested Blocks expose typed slots, not an Element property schema.", "error"));
                    }

                    if (!hasBlock) continue;
                    if (blockDepth >= maximumNestingDepth)
                    {
                        issues.Add(new(childPath, "BLOCK_NESTING_DEPTH", $"Nested Block depth exceeds the configured maximum of {maximumNestingDepth}.", "error"));
                        continue;
                    }
                    if (!activePath.Add(versionId))
                    {
                        issues.Add(new(childPath, "BLOCK_DEPENDENCY_CYCLE", "A direct or indirect Block dependency cycle was detected in the pinned version graph.", "error"));
                        continue;
                    }

                    try
                    {
                        if (dependencyRoot.ValueKind == JsonValueKind.Object)
                            await VisitBlockAsync(dependencyRoot, childPath + ".block.children", blockDepth + 1);
                    }
                    finally
                    {
                        activePath.Remove(versionId);
                    }
                }
            }
        }
    }

    private static bool TryReadGuid(JsonElement element, string propertyName, out Guid value)
    {
        value = Guid.Empty;
        return element.ValueKind == JsonValueKind.Object &&
               element.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.String &&
               Guid.TryParse(property.GetString(), out value) &&
               value != Guid.Empty;
    }
}
