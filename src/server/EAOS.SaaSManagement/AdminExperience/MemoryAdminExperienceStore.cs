namespace EAOS.SaaSManagement.AdminExperience;

/// <summary>
/// In-memory store for unit tests. It follows the same contract as the SQL store: optimistic tokens, atomic commit, immutable published
/// versions, and append-only audit. It is never registered by the hosts.
/// </summary>
public sealed class MemoryAdminExperienceStore : IAdminExperienceStore
{
    private readonly object gate = new();
    private readonly List<AdminAssetRow> assets = [];
    private readonly List<AdminAssetVersionRow> versions = [];
    private readonly List<AdminApplicationPolicyRow> policies = [];
    private readonly List<AdminExperienceAuditRow> audits = [];
    private long counter;
    private long auditCounter;

    public bool DatabaseConfigured => true;

    public Task<AdminAssetRow?> FindAssetAsync(string ownerId, string assetType, string assetKey, CancellationToken cancellationToken)
    {
        lock (gate) return Task.FromResult(assets.FirstOrDefault(item => item.OwnerId == ownerId && item.AssetType == assetType && item.AssetKey == assetKey) is { } row ? Copy(row) : null);
    }

    public Task<IReadOnlyList<AdminAssetRow>> ListAssetsAsync(string ownerId, string? assetType, CancellationToken cancellationToken)
    {
        lock (gate)
            return Task.FromResult<IReadOnlyList<AdminAssetRow>>(assets.Where(item => item.OwnerId == ownerId && (assetType is null || item.AssetType == assetType)).Select(Copy).ToArray());
    }

    public Task<IReadOnlyList<AdminAssetVersionRow>> ListVersionsAsync(string ownerId, IReadOnlyCollection<Guid> assetIds, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var owned = assets.Where(item => item.OwnerId == ownerId && assetIds.Contains(item.Id)).Select(item => item.Id).ToHashSet();
            return Task.FromResult<IReadOnlyList<AdminAssetVersionRow>>(versions.Where(item => owned.Contains(item.AssetId)).Select(Copy).ToArray());
        }
    }

    public Task<AdminAssetVersionRow?> FindVersionAsync(string ownerId, Guid versionId, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var version = versions.FirstOrDefault(item => item.Id == versionId);
            if (version is null || !assets.Any(item => item.Id == version.AssetId && item.OwnerId == ownerId)) return Task.FromResult<AdminAssetVersionRow?>(null);
            return Task.FromResult<AdminAssetVersionRow?>(Copy(version));
        }
    }

    public Task<IReadOnlyList<AdminAssetVersionRow>> ListOpenDraftsAsync(string ownerId, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var owned = assets.Where(item => item.OwnerId == ownerId).Select(item => item.Id).ToHashSet();
            return Task.FromResult<IReadOnlyList<AdminAssetVersionRow>>(versions.Where(item => owned.Contains(item.AssetId) && AdminExperienceStatuses.IsOpen(item.Status)).Select(Copy).ToArray());
        }
    }

    public Task<AdminApplicationPolicyRow?> FindPolicyAsync(string ownerId, string applicationCode, CancellationToken cancellationToken)
    {
        lock (gate) return Task.FromResult(policies.FirstOrDefault(item => item.OwnerId == ownerId && item.ApplicationCode == applicationCode) is { } row ? Copy(row) : null);
    }

    public Task<IReadOnlyList<AdminApplicationPolicyRow>> ListPoliciesAsync(string ownerId, CancellationToken cancellationToken)
    {
        lock (gate) return Task.FromResult<IReadOnlyList<AdminApplicationPolicyRow>>(policies.Where(item => item.OwnerId == ownerId).Select(Copy).ToArray());
    }

    public Task<(IReadOnlyList<AdminExperienceAuditRow> Items, int Total)> ReadAuditsAsync(string ownerId, AdminExperienceAuditQuery query, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var filtered = audits.Where(item => item.OwnerId == ownerId
                && (query.AssetType is null || item.AssetType == query.AssetType)
                && (query.AssetKey is null || item.AssetKey == query.AssetKey)
                && (query.Action is null || item.Action == query.Action)
                && (query.ApplicationCode is null || item.ApplicationCode == query.ApplicationCode))
                .OrderByDescending(item => item.Id).ToArray();
            var page = filtered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();
            return Task.FromResult(((IReadOnlyList<AdminExperienceAuditRow>)page, filtered.Length));
        }
    }

    public Task<bool> CommitAsync(string ownerId, AdminExperienceChange change, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            foreach (var row in change.AssetsUpdated)
                if (assets.FirstOrDefault(item => item.Id == row.Id) is not { } current || !current.Token.SequenceEqual(row.Token)) return Task.FromResult(false);
            foreach (var row in change.VersionsUpdated.Concat(change.VersionsDeleted))
                if (versions.FirstOrDefault(item => item.Id == row.Id) is not { } current || !current.Token.SequenceEqual(row.Token)) return Task.FromResult(false);
            foreach (var row in change.PoliciesUpdated)
                if (policies.FirstOrDefault(item => item.OwnerId == row.OwnerId && item.ApplicationCode == row.ApplicationCode) is not { } current || !current.Token.SequenceEqual(row.Token)) return Task.FromResult(false);
            foreach (var row in change.AssetsAdded)
                if (assets.Any(item => item.OwnerId == row.OwnerId && item.AssetType == row.AssetType && item.AssetKey == row.AssetKey)) return Task.FromResult(false);
            foreach (var row in change.VersionsAdded)
                if (versions.Any(item => item.AssetId == row.AssetId && item.Major == row.Major && item.Minor == row.Minor && item.Patch == row.Patch)) return Task.FromResult(false);
            foreach (var row in change.PoliciesAdded)
                if (policies.Any(item => item.OwnerId == row.OwnerId && item.ApplicationCode == row.ApplicationCode)) return Task.FromResult(false);

            // Immutability. A published, deprecated, or retired version can change status fields only. Its document never changes.
            foreach (var row in change.VersionsUpdated)
            {
                var current = versions.First(item => item.Id == row.Id);
                if (AdminExperienceStatuses.IsImmutable(current.Status) && (current.Document != row.Document || current.Checksum != row.Checksum || current.Name != row.Name || current.Description != row.Description || current.ReferencesJson != row.ReferencesJson))
                    throw new InvalidOperationException("A published version is immutable.");
                if (current.Status == AdminExperienceStatuses.Retired && row.Status != AdminExperienceStatuses.Retired)
                    throw new InvalidOperationException("A retired version cannot be reopened.");
            }
            foreach (var row in change.VersionsDeleted)
                if (AdminExperienceStatuses.IsImmutable(versions.First(item => item.Id == row.Id).Status))
                    throw new InvalidOperationException("A published version cannot be deleted.");

            foreach (var row in change.AssetsAdded) assets.Add(Stamp(Copy(row)));
            foreach (var row in change.AssetsUpdated) Replace(assets, assets.First(item => item.Id == row.Id), Stamp(Copy(row)));
            foreach (var row in change.VersionsAdded) versions.Add(Stamp(Copy(row)));
            foreach (var row in change.VersionsUpdated) Replace(versions, versions.First(item => item.Id == row.Id), Stamp(Copy(row)));
            foreach (var row in change.VersionsDeleted) versions.RemoveAll(item => item.Id == row.Id);
            foreach (var row in change.AssetsDeleted) assets.RemoveAll(item => item.Id == row.Id);
            foreach (var row in change.PoliciesAdded) policies.Add(Stamp(Copy(row)));
            foreach (var row in change.PoliciesUpdated) Replace(policies, policies.First(item => item.OwnerId == row.OwnerId && item.ApplicationCode == row.ApplicationCode), Stamp(Copy(row)));
            foreach (var audit in change.Audits) AddAudit(audit);
            return Task.FromResult(true);
        }
    }

    public Task AppendAuditAsync(AdminExperienceAuditRow audit, CancellationToken cancellationToken)
    {
        lock (gate) AddAudit(audit);
        return Task.CompletedTask;
    }

    private void AddAudit(AdminExperienceAuditRow audit)
    {
        var copy = new AdminExperienceAuditRow
        {
            Id = ++auditCounter, OccurredAtUtc = audit.OccurredAtUtc, OwnerId = audit.OwnerId, ActorId = audit.ActorId, Action = audit.Action,
            AssetType = audit.AssetType, AssetKey = audit.AssetKey, VersionId = audit.VersionId, ApplicationCode = audit.ApplicationCode,
            Scope = audit.Scope, Outcome = audit.Outcome, Detail = audit.Detail
        };
        audits.Add(copy);
    }

    private byte[] NextToken() => BitConverter.GetBytes(++counter);

    private T Stamp<T>(T row) where T : class
    {
        switch (row)
        {
            case AdminAssetRow asset: asset.Token = NextToken(); break;
            case AdminAssetVersionRow version: version.Token = NextToken(); break;
            case AdminApplicationPolicyRow policy: policy.Token = NextToken(); break;
        }
        return row;
    }

    private static void Replace<T>(List<T> list, T current, T replacement) => list[list.IndexOf(current)] = replacement;

    private static AdminAssetRow Copy(AdminAssetRow row) => new()
    {
        Id = row.Id, OwnerId = row.OwnerId, AssetType = row.AssetType, AssetKey = row.AssetKey, Name = row.Name, Description = row.Description,
        CreatedBy = row.CreatedBy, CreatedAtUtc = row.CreatedAtUtc, UpdatedBy = row.UpdatedBy, UpdatedAtUtc = row.UpdatedAtUtc, Token = row.Token.ToArray()
    };

    private static AdminAssetVersionRow Copy(AdminAssetVersionRow row) => new()
    {
        Id = row.Id, AssetId = row.AssetId, Major = row.Major, Minor = row.Minor, Patch = row.Patch, SchemaVersion = row.SchemaVersion,
        RuntimeMin = row.RuntimeMin, RuntimeMaxMajor = row.RuntimeMaxMajor, Name = row.Name, Description = row.Description, Document = row.Document,
        ReferencesJson = row.ReferencesJson, Checksum = row.Checksum, Status = row.Status, BaseVersionId = row.BaseVersionId,
        ValidationSummary = row.ValidationSummary, ValidatedChecksum = row.ValidatedChecksum, CreatedBy = row.CreatedBy, CreatedAtUtc = row.CreatedAtUtc,
        UpdatedAtUtc = row.UpdatedAtUtc, SubmittedBy = row.SubmittedBy, SubmittedAtUtc = row.SubmittedAtUtc, PublishedBy = row.PublishedBy,
        PublishedAtUtc = row.PublishedAtUtc, ScopeKind = row.ScopeKind, ScopeValuesJson = row.ScopeValuesJson, DeprecatedBy = row.DeprecatedBy,
        DeprecatedAtUtc = row.DeprecatedAtUtc, RetiredBy = row.RetiredBy, RetiredAtUtc = row.RetiredAtUtc, ReplacementVersionId = row.ReplacementVersionId,
        Token = row.Token.ToArray()
    };

    private static AdminApplicationPolicyRow Copy(AdminApplicationPolicyRow row) => new()
    {
        OwnerId = row.OwnerId, ApplicationCode = row.ApplicationCode, DefaultTemplateKey = row.DefaultTemplateKey, DefaultTemplateVersionId = row.DefaultTemplateVersionId,
        DefaultThemeKey = row.DefaultThemeKey, DefaultThemeVersionId = row.DefaultThemeVersionId, AllowedTemplatesJson = row.AllowedTemplatesJson,
        AllowedThemesJson = row.AllowedThemesJson, AllowedTreatmentsJson = row.AllowedTreatmentsJson, AllowTenantTemplateSelection = row.AllowTenantTemplateSelection,
        AllowTenantThemeSelection = row.AllowTenantThemeSelection, AllowTenantThemeCustomization = row.AllowTenantThemeCustomization, AllowTenantTreatmentCustomization = row.AllowTenantTreatmentCustomization,
        AllowUserOverride = row.AllowUserOverride, UpdatedBy = row.UpdatedBy, UpdatedAtUtc = row.UpdatedAtUtc, Token = row.Token.ToArray()
    };
}
