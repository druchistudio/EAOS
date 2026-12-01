using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EAOS.Infrastructure.AppConfiguration;

public sealed class EfAppConfigurationStore : IAppConfigurationStore
{
    private readonly SaaSManagementDbContext _db;

    public EfAppConfigurationStore(SaaSManagementDbContext db) => _db = db;

    public async Task<AppConfigurationPage> ListAsync(string ownerId, AppConfigurationScopeType? scopeType, AppConfigurationStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        RequireOwner(ownerId);
        if (page < 1 || pageSize < 1 || pageSize > AppConfigurationLimits.MaxPageSize)
            throw new ArgumentException("Page is not valid.");
        var query = PlatformQuery(ownerId).AsNoTracking();
        if (scopeType is not null)
            query = query.Where(x => x.ScopeType == scopeType);
        if (status is not null)
            query = query.Where(x => x.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (term.Length > AppConfigurationLimits.SearchMaxLength)
                term = term[..AppConfigurationLimits.SearchMaxLength];
            query = query.Where(x =>
                x.ConfigurationKey.Contains(term)
                || x.Label.Contains(term)
                || (x.Description != null && x.Description.Contains(term))
                || (x.Category != null && x.Category.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(x => x.ConfigurationKey)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return new AppConfigurationPage { Items = rows.Select(Map).ToArray(), TotalCount = total };
    }

    public async Task<AppConfigurationRecord?> FindAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        RequireOwner(ownerId);
        var row = await PlatformQuery(ownerId).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return row is null ? null : Map(row);
    }

    public async Task<StoreResult> CreateAsync(AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken)
    {
        AppConfigurationValueRules.EnsurePersistable(write);
        RequireActor(actor);
        var now = DateTimeOffset.UtcNow;
        var entry = new AppConfigurationEntry
        {
            Id = Guid.NewGuid(),
            OwnerType = AppConfigurationOwnerType.Platform,
            OwnerId = actor.OwnerId,
            ScopeType = write.ScopeType,
            ScopeId = write.ScopeId,
            ScopeIdKey = write.ScopeId ?? AppConfigurationLimits.EnvironmentNotSpecific,
            EnvironmentKey = AppConfigurationLimits.EnvironmentNotSpecific,
            ConfigurationKey = write.Key,
            ValueType = write.ValueType,
            ConfigurationValue = write.CanonicalValue,
            SecretReference = write.SecretReference,
            SchemaVersion = write.SchemaVersion,
            Status = AppConfigurationStatus.Active,
            CreatedAtUtc = now,
            CreatedBy = actor.ActorId,
            UpdatedAtUtc = now,
            UpdatedBy = actor.ActorId,
            Label = write.Label,
            Description = write.Description,
            Category = write.Category
        };

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        _db.AppConfigurations.Add(entry);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            _db.Entry(entry).State = EntityState.Detached;
            return new StoreResult.DuplicateKey();
        }

        AddHistory(entry, operation: AppConfigurationHistoryOperation.Created, previous: null, actor, now);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new StoreResult.Saved(Map(entry));
    }

    public async Task<StoreResult> UpdateAsync(Guid id, byte[] expectedRowVersion, AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken)
    {
        AppConfigurationValueRules.EnsurePersistable(write);
        RequireActor(actor);
        if (expectedRowVersion.Length != 8)
            return new StoreResult.Stale();

        var entry = await PlatformQuery(actor.OwnerId).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entry is null)
            return new StoreResult.Missing();
        if (entry.Status != AppConfigurationStatus.Active)
            return new StoreResult.NotActive();
        if (!SameIdentity(entry, write))
            throw new ArgumentException("Configuration identity cannot be changed.");

        var previous = Snapshot(entry);
        _db.Entry(entry).Property(x => x.RowVersion).OriginalValue = expectedRowVersion.ToArray();
        entry.ValueType = write.ValueType;
        entry.ConfigurationValue = write.CanonicalValue;
        entry.SecretReference = write.SecretReference;
        entry.SchemaVersion = write.SchemaVersion;
        entry.Label = write.Label;
        entry.Description = write.Description;
        entry.Category = write.Category;
        entry.UpdatedAtUtc = DateTimeOffset.UtcNow;
        entry.UpdatedBy = actor.ActorId;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.Entry(entry).State = EntityState.Detached;
            return new StoreResult.Stale();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            _db.Entry(entry).State = EntityState.Detached;
            return new StoreResult.DuplicateKey();
        }

        AddHistory(entry, AppConfigurationHistoryOperation.Updated, previous, actor, entry.UpdatedAtUtc);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new StoreResult.Saved(Map(entry));
    }

    public async Task<StoreResult> DeprecateAsync(Guid id, byte[] expectedRowVersion, ActorMetadata actor, CancellationToken cancellationToken)
    {
        RequireActor(actor);
        if (expectedRowVersion.Length != 8)
            return new StoreResult.Stale();

        var entry = await PlatformQuery(actor.OwnerId).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entry is null)
            return new StoreResult.Missing();
        if (entry.Status != AppConfigurationStatus.Active)
            return new StoreResult.NotActive();

        var previous = Snapshot(entry);
        _db.Entry(entry).Property(x => x.RowVersion).OriginalValue = expectedRowVersion.ToArray();
        entry.Status = AppConfigurationStatus.Deprecated;
        entry.UpdatedAtUtc = DateTimeOffset.UtcNow;
        entry.UpdatedBy = actor.ActorId;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.Entry(entry).State = EntityState.Detached;
            return new StoreResult.Stale();
        }

        AddHistory(entry, AppConfigurationHistoryOperation.Deprecated, previous, actor, entry.UpdatedAtUtc);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new StoreResult.Saved(Map(entry));
    }

    private IQueryable<AppConfigurationEntry> PlatformQuery(string ownerId)
        => _db.AppConfigurations.Where(x => x.OwnerType == AppConfigurationOwnerType.Platform && x.OwnerId == ownerId);

    private void AddHistory(AppConfigurationEntry entry, AppConfigurationHistoryOperation operation, ConfigurationSnapshot? previous, ActorMetadata actor, DateTimeOffset occurredAt)
    {
        var secret = entry.ValueType == AppConfigurationValueType.SecretReference;
        _db.AppConfigurationHistory.Add(new AppConfigurationHistoryEntry
        {
            Id = Guid.NewGuid(),
            ConfigurationId = entry.Id,
            Operation = operation,
            PreviousValue = previous is null || previous.Secret ? null : previous.Value,
            NewValue = secret ? null : entry.ConfigurationValue,
            PreviousSecretReferenceConfigured = previous?.Secret ?? false,
            NewSecretReferenceConfigured = secret,
            PreviousSchemaVersion = previous?.SchemaVersion,
            NewSchemaVersion = entry.SchemaVersion,
            PreviousValueType = previous?.ValueType,
            NewValueType = entry.ValueType.ToString(),
            PreviousStatus = previous?.Status,
            NewStatus = entry.Status.ToString(),
            PreviousRowVersion = previous?.RowVersion,
            NewRowVersion = entry.RowVersion.ToArray(),
            ActorId = actor.ActorId,
            OccurredAtUtc = occurredAt,
            CorrelationId = NormalizeToken(actor.CorrelationId),
            TraceId = NormalizeToken(actor.TraceId)
        });
    }

    private static ConfigurationSnapshot Snapshot(AppConfigurationEntry entry) => new(
        entry.ValueType == AppConfigurationValueType.SecretReference ? null : entry.ConfigurationValue,
        entry.ValueType == AppConfigurationValueType.SecretReference,
        entry.SchemaVersion,
        entry.ValueType.ToString(),
        entry.Status.ToString(),
        entry.RowVersion.ToArray());

    private static bool SameIdentity(AppConfigurationEntry entry, AppConfigurationWrite write)
        => entry.ConfigurationKey == write.Key
           && entry.ScopeType == write.ScopeType
           && entry.ScopeIdKey == (write.ScopeId ?? AppConfigurationLimits.EnvironmentNotSpecific);

    private static void RequireOwner(string ownerId)
    {
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(ownerId))
            throw new ArgumentException("Owner id is not a trusted platform identifier.");
    }

    private static void RequireActor(ActorMetadata actor)
    {
        RequireOwner(actor.OwnerId);
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(actor.ActorId))
            throw new ArgumentException("Actor id is not a trusted platform identifier.");
    }

    private static string NormalizeToken(string value)
    {
        if (value.Length is >= 1 and <= AppConfigurationLimits.CorrelationMaxLength
            && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or ':' or '-'))
            return value;
        return "unspecified";
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
        => exception.InnerException is SqlException sql && sql.Number is 2601 or 2627;

    private static AppConfigurationRecord Map(AppConfigurationEntry entry) => new()
    {
        Id = entry.Id,
        OwnerType = entry.OwnerType,
        OwnerId = entry.OwnerId,
        ScopeType = entry.ScopeType,
        ScopeId = entry.ScopeId,
        Key = entry.ConfigurationKey,
        ValueType = entry.ValueType,
        CanonicalValue = entry.ConfigurationValue,
        SecretReference = entry.SecretReference,
        SchemaVersion = entry.SchemaVersion,
        Status = entry.Status,
        RowVersion = entry.RowVersion.ToArray(),
        Label = entry.Label,
        Description = entry.Description,
        Category = entry.Category,
        UpdatedAtUtc = entry.UpdatedAtUtc
    };

    private sealed record ConfigurationSnapshot(string? Value, bool Secret, int SchemaVersion, string ValueType, string Status, byte[] RowVersion);
}
