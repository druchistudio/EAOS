using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;
using Microsoft.EntityFrameworkCore;

namespace EAOS.Infrastructure.AdminExperience;

public sealed class EfAdminExperienceStore(SaaSManagementDbContext database) : IAdminExperienceStore
{
    public bool DatabaseConfigured => true;

    public async Task<AdminAssetRow?> FindAssetAsync(string ownerId, string assetType, string assetKey, CancellationToken cancellationToken)
        => await database.AdminExperienceAssets.AsNoTracking().FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.AssetType == assetType && item.AssetKey == assetKey, cancellationToken);

    public async Task<IReadOnlyList<AdminAssetRow>> ListAssetsAsync(string ownerId, string? assetType, CancellationToken cancellationToken)
        => await database.AdminExperienceAssets.AsNoTracking().Where(item => item.OwnerId == ownerId && (assetType == null || item.AssetType == assetType)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminAssetVersionRow>> ListVersionsAsync(string ownerId, IReadOnlyCollection<Guid> assetIds, CancellationToken cancellationToken)
    {
        var ids = assetIds.ToArray();
        return await (from version in database.AdminExperienceVersions.AsNoTracking()
                      join asset in database.AdminExperienceAssets.AsNoTracking() on version.AssetId equals asset.Id
                      where asset.OwnerId == ownerId && ids.Contains(asset.Id)
                      select version).ToListAsync(cancellationToken);
    }

    public async Task<AdminAssetVersionRow?> FindVersionAsync(string ownerId, Guid versionId, CancellationToken cancellationToken)
        => await (from version in database.AdminExperienceVersions.AsNoTracking()
                  join asset in database.AdminExperienceAssets.AsNoTracking() on version.AssetId equals asset.Id
                  where asset.OwnerId == ownerId && version.Id == versionId
                  select version).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminAssetVersionRow>> ListOpenDraftsAsync(string ownerId, CancellationToken cancellationToken)
        => await (from version in database.AdminExperienceVersions.AsNoTracking()
                  join asset in database.AdminExperienceAssets.AsNoTracking() on version.AssetId equals asset.Id
                  where asset.OwnerId == ownerId && (version.Status == AdminExperienceStatuses.Draft || version.Status == AdminExperienceStatuses.Submitted
                      || version.Status == AdminExperienceStatuses.ValidationFailed || version.Status == AdminExperienceStatuses.Validated)
                  select version).ToListAsync(cancellationToken);

    public async Task<AdminApplicationPolicyRow?> FindPolicyAsync(string ownerId, string applicationCode, CancellationToken cancellationToken)
        => await database.AdminExperiencePolicies.AsNoTracking().FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.ApplicationCode == applicationCode, cancellationToken);

    public async Task<IReadOnlyList<AdminApplicationPolicyRow>> ListPoliciesAsync(string ownerId, CancellationToken cancellationToken)
        => await database.AdminExperiencePolicies.AsNoTracking().Where(item => item.OwnerId == ownerId).ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<AdminExperienceAuditRow> Items, int Total)> ReadAuditsAsync(string ownerId, AdminExperienceAuditQuery query, CancellationToken cancellationToken)
    {
        var rows = database.AdminExperienceAudits.AsNoTracking().Where(item => item.OwnerId == ownerId
            && (query.AssetType == null || item.AssetType == query.AssetType)
            && (query.AssetKey == null || item.AssetKey == query.AssetKey)
            && (query.Action == null || item.Action == query.Action)
            && (query.ApplicationCode == null || item.ApplicationCode == query.ApplicationCode));
        var total = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderByDescending(item => item.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(cancellationToken);
        return (page, total);
    }

    public async Task<bool> CommitAsync(string ownerId, AdminExperienceChange change, CancellationToken cancellationToken)
    {
        // The change set is atomic. Any stale RowVersion, duplicate key, or immutability violation rolls everything back.
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var row in change.AssetsUpdated)
            {
                var tracked = await database.AdminExperienceAssets.FirstOrDefaultAsync(item => item.Id == row.Id && item.OwnerId == ownerId, cancellationToken);
                if (tracked is null || !tracked.Token.SequenceEqual(row.Token)) return await Abort(transaction, cancellationToken);
                database.Entry(tracked).CurrentValues.SetValues(row);
            }
            foreach (var row in change.VersionsUpdated)
            {
                var tracked = await Owned(row.Id, ownerId, cancellationToken);
                if (tracked is null || !tracked.Token.SequenceEqual(row.Token)) return await Abort(transaction, cancellationToken);
                database.Entry(tracked).CurrentValues.SetValues(row);
            }
            foreach (var row in change.VersionsDeleted)
            {
                var tracked = await Owned(row.Id, ownerId, cancellationToken);
                if (tracked is null || !tracked.Token.SequenceEqual(row.Token)) return await Abort(transaction, cancellationToken);
                database.AdminExperienceVersions.Remove(tracked);
            }
            foreach (var row in change.AssetsDeleted)
            {
                var tracked = await database.AdminExperienceAssets.FirstOrDefaultAsync(item => item.Id == row.Id && item.OwnerId == ownerId, cancellationToken);
                if (tracked is null) return await Abort(transaction, cancellationToken);
                database.AdminExperienceAssets.Remove(tracked);
            }
            foreach (var row in change.PoliciesUpdated)
            {
                var tracked = await database.AdminExperiencePolicies.FirstOrDefaultAsync(item => item.OwnerId == ownerId && item.ApplicationCode == row.ApplicationCode, cancellationToken);
                if (tracked is null || !tracked.Token.SequenceEqual(row.Token)) return await Abort(transaction, cancellationToken);
                database.Entry(tracked).CurrentValues.SetValues(row);
            }
            foreach (var row in change.AssetsAdded) { row.Token = []; database.AdminExperienceAssets.Add(row); }
            foreach (var row in change.VersionsAdded) { row.Token = []; database.AdminExperienceVersions.Add(row); }
            foreach (var row in change.PoliciesAdded) { row.Token = []; database.AdminExperiencePolicies.Add(row); }
            foreach (var audit in change.Audits) database.AdminExperienceAudits.Add(new AdminExperienceAuditRow
            {
                OccurredAtUtc = audit.OccurredAtUtc, OwnerId = audit.OwnerId, ActorId = audit.ActorId, Action = audit.Action, AssetType = audit.AssetType, AssetKey = audit.AssetKey,
                VersionId = audit.VersionId, ApplicationCode = audit.ApplicationCode, Scope = audit.Scope, Outcome = audit.Outcome, Detail = audit.Detail
            });
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            database.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            database.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task AppendAuditAsync(AdminExperienceAuditRow audit, CancellationToken cancellationToken)
    {
        database.AdminExperienceAudits.Add(new AdminExperienceAuditRow
        {
            OccurredAtUtc = audit.OccurredAtUtc, OwnerId = audit.OwnerId, ActorId = audit.ActorId, Action = audit.Action, AssetType = audit.AssetType, AssetKey = audit.AssetKey,
            VersionId = audit.VersionId, ApplicationCode = audit.ApplicationCode, Scope = audit.Scope, Outcome = audit.Outcome, Detail = audit.Detail
        });
        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();
    }

    private async Task<AdminAssetVersionRow?> Owned(Guid versionId, string ownerId, CancellationToken cancellationToken)
        => await (from version in database.AdminExperienceVersions
                  join asset in database.AdminExperienceAssets on version.AssetId equals asset.Id
                  where asset.OwnerId == ownerId && version.Id == versionId
                  select version).FirstOrDefaultAsync(cancellationToken);

    private async Task<bool> Abort(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction, CancellationToken cancellationToken)
    {
        await transaction.RollbackAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return false;
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 };
}
