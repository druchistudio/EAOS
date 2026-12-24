using System.Text.Json;
using EAOS.DruChi.Studio.Domain;
using EAOS.Infrastructure.AdminExperience;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Trusted read-only bridge from tenant Studio composition to platform-owned immutable
/// Admin Experience versions in SaaSManagementDB. It never accepts owner or database
/// identifiers from the request.
/// </summary>
public sealed class SqlStudioCatalogueVersionSource : IStudioCatalogueVersionSource
{
    private const string PlatformOwnerId = "platform";

    public async Task<StudioCatalogueVersion?> FindPublishedVersionAsync(
        Guid assetId, Guid versionId, string assetType, string applicationCode, string tenantId,
        CancellationToken cancellationToken)
    {
        await using var database = new SaaSManagementDbContext(
            SaaSManagementDbContext.CreateOptions(SaaSManagementConnection.Resolve()));
        var store = new EfAdminExperienceStore(database);
        var row = await store.FindVersionAsync(PlatformOwnerId, versionId, cancellationToken);
        if (row is null || row.AssetId != assetId || row.Status != AdminExperienceStatuses.Published)
            return null;

        var assets = await store.ListAssetsAsync(PlatformOwnerId, assetType, cancellationToken);
        var asset = assets.FirstOrDefault(item => item.Id == assetId && item.AssetType == assetType);
        if (asset is null) return null;

        var scopeValues = Array.Empty<string>();
        if (!string.IsNullOrWhiteSpace(row.ScopeValuesJson))
        {
            try { scopeValues = JsonSerializer.Deserialize<string[]>(row.ScopeValuesJson) ?? []; }
            catch (JsonException) { return null; }
        }
        var scope = new AdminPublicationScope(row.ScopeKind ?? AdminExperienceScopeKinds.Platform, scopeValues);
        if (!scope.Allows(applicationCode, tenantId)) return null;

        // Recompute the canonical catalogue checksum at the trust boundary. Never
        // embed a dependency whose stored checksum does not match its immutable document.
        if (!string.Equals(row.Checksum, AdminExperienceJson.Sha256Hex(row.Document), StringComparison.OrdinalIgnoreCase))
            return null;
        if (assetType == AdminExperienceAssetTypes.Block)
        {
            using var document = JsonDocument.Parse(row.Document);
            var graphIssues = await AdminExperienceBlockGraphValidator.ValidateAsync(
                PlatformOwnerId, row.Id, document.RootElement, store, cancellationToken);
            if (graphIssues.Count > 0) return null;
        }

        return new StudioCatalogueVersion(row.AssetId, row.Id, asset.AssetType, asset.AssetKey,
            row.Status, row.Checksum, row.Document, row.RuntimeMin, row.RuntimeMaxMajor,
            scope.Kind, scope.Values);
    }
}
