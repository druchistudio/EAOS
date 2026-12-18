namespace EAOS.SaaSManagement.AdminExperience;

/// <summary>Registered when no database is configured. The API reports the feature as unavailable. Nothing is stored in memory.</summary>
public sealed class UnconfiguredAdminExperienceStore : IAdminExperienceStore
{
    public bool DatabaseConfigured => false;

    private static InvalidOperationException Unavailable() => new("The Admin Experience catalogue database is not configured.");

    public Task<AdminAssetRow?> FindAssetAsync(string ownerId, string assetType, string assetKey, CancellationToken cancellationToken) => throw Unavailable();
    public Task<IReadOnlyList<AdminAssetRow>> ListAssetsAsync(string ownerId, string? assetType, CancellationToken cancellationToken) => throw Unavailable();
    public Task<IReadOnlyList<AdminAssetVersionRow>> ListVersionsAsync(string ownerId, IReadOnlyCollection<Guid> assetIds, CancellationToken cancellationToken) => throw Unavailable();
    public Task<AdminAssetVersionRow?> FindVersionAsync(string ownerId, Guid versionId, CancellationToken cancellationToken) => throw Unavailable();
    public Task<IReadOnlyList<AdminAssetVersionRow>> ListOpenDraftsAsync(string ownerId, CancellationToken cancellationToken) => throw Unavailable();
    public Task<AdminApplicationPolicyRow?> FindPolicyAsync(string ownerId, string applicationCode, CancellationToken cancellationToken) => throw Unavailable();
    public Task<IReadOnlyList<AdminApplicationPolicyRow>> ListPoliciesAsync(string ownerId, CancellationToken cancellationToken) => throw Unavailable();
    public Task<(IReadOnlyList<AdminExperienceAuditRow> Items, int Total)> ReadAuditsAsync(string ownerId, AdminExperienceAuditQuery query, CancellationToken cancellationToken) => throw Unavailable();
    public Task<bool> CommitAsync(string ownerId, AdminExperienceChange change, CancellationToken cancellationToken) => throw Unavailable();
    public Task AppendAuditAsync(AdminExperienceAuditRow audit, CancellationToken cancellationToken) => throw Unavailable();
}
