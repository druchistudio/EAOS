namespace EAOS.PluginInstallation;

/// <summary>Immutable identity of one trusted plugin version retained for an application instance.</summary>
public sealed record PluginInstallationVersion(
    Guid VersionRecordId,
    Guid InstallationId,
    string PluginId,
    string Version,
    Guid RegistryReleaseId,
    string PackageSha256,
    string TrustedProviderId,
    PluginInstallationVersionState State,
    long MigrationWatermark,
    DateTimeOffset RecordedAt,
    string Actor);

public enum PluginInstallationVersionState
{
    Current,
    Previous,
    Retained,
    Retired
}

public enum PluginVersionOperationKind
{
    Upgrade,
    Rollback
}

public enum PluginVersionOperationStatus
{
    Requested,
    PreflightPassed,
    Staged,
    CheckpointCaptured,
    MigrationsApplied,
    RuntimeSwitched,
    Completed,
    Compensating,
    RolledBack,
    Failed,
    NeedsIntervention
}

public sealed record PluginVersionOperation(
    Guid OperationId,
    Guid InstallationId,
    PluginVersionOperationKind Kind,
    PluginVersionOperationStatus Status,
    Guid SourceVersionRecordId,
    Guid TargetVersionRecordId,
    string IdempotencyKey,
    long ConcurrencyToken,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Actor,
    string? FailureCode = null,
    string? FailureDetail = null);

public sealed record PluginVersionOperationEvent(
    Guid EventId,
    Guid OperationId,
    PluginVersionOperationStatus FromStatus,
    PluginVersionOperationStatus ToStatus,
    long Sequence,
    string Actor,
    string Reason,
    DateTimeOffset OccurredAt);

public sealed record PluginVersionMigrationCheckpoint(
    Guid CheckpointId,
    Guid OperationId,
    string MigrationId,
    string PluginId,
    string PluginVersion,
    string Status,
    long Watermark,
    string? FailureCode,
    string? FailureDetail,
    DateTimeOffset OccurredAt);

/// <summary>Pure transition policy shared by stores and orchestration tests.</summary>
public static class PluginVersionOperationPolicy
{
    public static bool IsTerminal(PluginVersionOperationStatus status) =>
        status is PluginVersionOperationStatus.Completed
            or PluginVersionOperationStatus.RolledBack
            or PluginVersionOperationStatus.Failed
            or PluginVersionOperationStatus.NeedsIntervention;

    public static bool CanTransition(PluginVersionOperationStatus from, PluginVersionOperationStatus to) =>
        (from, to) is
            (PluginVersionOperationStatus.Requested, PluginVersionOperationStatus.PreflightPassed) or
            (PluginVersionOperationStatus.Requested, PluginVersionOperationStatus.Failed) or
            (PluginVersionOperationStatus.PreflightPassed, PluginVersionOperationStatus.Staged) or
            (PluginVersionOperationStatus.PreflightPassed, PluginVersionOperationStatus.Compensating) or
            (PluginVersionOperationStatus.PreflightPassed, PluginVersionOperationStatus.Failed) or
            (PluginVersionOperationStatus.Staged, PluginVersionOperationStatus.CheckpointCaptured) or
            (PluginVersionOperationStatus.Staged, PluginVersionOperationStatus.Failed) or
            (PluginVersionOperationStatus.CheckpointCaptured, PluginVersionOperationStatus.MigrationsApplied) or
            (PluginVersionOperationStatus.CheckpointCaptured, PluginVersionOperationStatus.NeedsIntervention) or
            (PluginVersionOperationStatus.CheckpointCaptured, PluginVersionOperationStatus.Failed) or
            (PluginVersionOperationStatus.MigrationsApplied, PluginVersionOperationStatus.RuntimeSwitched) or
            (PluginVersionOperationStatus.MigrationsApplied, PluginVersionOperationStatus.NeedsIntervention) or
            (PluginVersionOperationStatus.RuntimeSwitched, PluginVersionOperationStatus.Completed) or
            (PluginVersionOperationStatus.RuntimeSwitched, PluginVersionOperationStatus.Compensating) or
            (PluginVersionOperationStatus.RuntimeSwitched, PluginVersionOperationStatus.NeedsIntervention) or
            (PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.RolledBack) or
            (PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.NeedsIntervention);
}

/// <summary>Host-owned final validation for a retained runtime rollback. Implementations must not execute migrations.</summary>
public interface IPluginVersionRollbackExecutionAdapter
{
    Task ValidateRollbackAsync(PluginVersionOperation operation, PluginInstallationVersion source,
        PluginInstallationVersion target, CancellationToken cancellationToken);
}
