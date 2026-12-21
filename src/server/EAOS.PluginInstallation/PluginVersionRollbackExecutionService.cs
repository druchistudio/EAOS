namespace EAOS.PluginInstallation;

/// <summary>Host-owned final validation for a retained runtime rollback. Implementations must not execute migrations.</summary>
public interface IPluginVersionRollbackExecutionAdapter
{
    Task ValidateRollbackAsync(PluginVersionOperation operation, PluginInstallationVersion source,
        PluginInstallationVersion target, CancellationToken cancellationToken);
}

/// <summary>
/// Resumable runtime-only rollback. It never executes down-migrations: rollback is allowed only
/// when the retained target runtime explicitly supports the authoritative current tenant schema.
/// Version state, active runtime binding and active schema watermark are promoted atomically.
/// </summary>
public sealed class PluginVersionRollbackExecutionService(
    IPluginVersionManagementStore store,
    IPluginTenantSchemaStateReader schemaReader,
    IPluginTenantSchemaCompatibilityResolver compatibility,
    IPluginRuntimeActivationGate runtime,
    IPluginVersionRollbackExecutionAdapter adapter,
    IPluginActiveSchemaWatermarkReader activeWatermarks)
{
    public async Task<PluginVersionOperation> ExecuteAsync(Guid operationId, string actor,
        CancellationToken cancellationToken = default)
    {
        var operation = store.GetOperation(operationId)
            ?? throw new PluginInstallationException("operation-not-found", "Plugin version operation was not found.");
        if (operation.Kind != PluginVersionOperationKind.Rollback)
            throw new PluginInstallationException("unsupported-operation-kind", "This execution path accepts Rollback operations only.");
        if (operation.Status is not (PluginVersionOperationStatus.PreflightPassed or PluginVersionOperationStatus.Compensating))
            throw new PluginInstallationException("operation-not-executable", "Rollback operation is not in a resumable execution state.");

        var source = store.GetVersion(operation.SourceVersionRecordId)
            ?? throw new PluginInstallationException("source-version-not-found", "Source plugin version record was not found.");
        var target = store.GetVersion(operation.TargetVersionRecordId)
            ?? throw new PluginInstallationException("target-version-not-found", "Target plugin version record was not found.");
        if (source.InstallationId != operation.InstallationId || target.InstallationId != operation.InstallationId
            || source.PluginId != target.PluginId || source.State is not (PluginInstallationVersionState.Current or PluginInstallationVersionState.Previous)
            || target.State is not (PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained))
            throw new PluginInstallationException("version-record-mismatch", "Rollback requires the current source and a retained target for the same plugin installation.");

        var state = await schemaReader.ReadAsync(operation.InstallationId, source.PluginId, cancellationToken)
            ?? throw new PluginInstallationException("tenant-schema-state-unavailable", "Rollback requires authoritative tenant schema state.");
        var active = activeWatermarks.Get(operation.InstallationId, source.PluginId);
        var alreadyPromoted = source.State == PluginInstallationVersionState.Previous
            && target.State == PluginInstallationVersionState.Current;
        if (!state.IsAuthoritative || state.HasFailedMigrations
            || !string.Equals(state.PluginId, source.PluginId, StringComparison.Ordinal)
            || !compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, state.SchemaVersion))
            throw new PluginInstallationException("rollback-runtime-incompatible", "Retained target runtime does not support the authoritative tenant schema. No down-migration was attempted.");
        if (active is null || active.InstallationId != operation.InstallationId
            || !string.Equals(active.PluginId, source.PluginId, StringComparison.Ordinal)
            || active.CurrentVersionRecordId != (alreadyPromoted ? target.VersionRecordId : source.VersionRecordId)
            || active.MigrationWatermark != state.MigrationWatermark
            || !string.Equals(active.SchemaVersion, state.SchemaVersion, StringComparison.Ordinal))
            throw new PluginInstallationException("active-schema-watermark-mismatch", "Active schema watermark does not match the authoritative tenant schema and expected current version.");

        if (!string.Equals(runtime.GetTrustedProviderId(source.PluginId, source.Version), source.TrustedProviderId, StringComparison.Ordinal)
            || !string.Equals(runtime.GetTrustedProviderId(target.PluginId, target.Version), target.TrustedProviderId, StringComparison.Ordinal))
            throw new PluginInstallationException("trusted-provider-identity-changed", "Exact Host-registered runtime provider identity changed after preflight.");

        try
        {
            if (operation.Status == PluginVersionOperationStatus.PreflightPassed)
            {
                await adapter.ValidateRollbackAsync(operation, source, target, cancellationToken);
                operation = store.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
                    PluginVersionOperationStatus.Compensating, actor,
                    "Retained target runtime and unchanged tenant schema validated; runtime-only rollback promotion started.");
            }

            store.PromoteCurrentVersion(operation.InstallationId, source.VersionRecordId,
                target.VersionRecordId, state.SchemaVersion, state.MigrationWatermark);

            var verifiedSource = store.GetVersion(source.VersionRecordId);
            var verifiedTarget = store.GetVersion(target.VersionRecordId);
            var verifiedActive = activeWatermarks.Get(operation.InstallationId, target.PluginId);
            if (verifiedSource?.State != PluginInstallationVersionState.Previous
                || verifiedTarget?.State != PluginInstallationVersionState.Current
                || verifiedActive is null
                || verifiedActive.CurrentVersionRecordId != target.VersionRecordId
                || verifiedActive.MigrationWatermark != state.MigrationWatermark
                || !string.Equals(verifiedActive.SchemaVersion, state.SchemaVersion, StringComparison.Ordinal))
                throw new PluginInstallationException("rollback-promotion-not-confirmed", "Atomic rollback promotion could not be verified against the active binding and schema watermark.");

            return store.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
                PluginVersionOperationStatus.RolledBack, actor,
                "Rollback completed; retained runtime is Current and tenant schema was left unchanged.");
        }
        catch (OperationCanceledException) { MarkIntervention(operation, actor, "rollback-cancelled", "Rollback was cancelled; verify the active version binding before retrying."); throw; }
        catch (Exception ex)
        {
            MarkIntervention(operation, actor,
                ex is PluginInstallationException pie ? pie.Code : "rollback-execution-failed",
                ex.Message.Length > 1800 ? ex.Message[..1800] : ex.Message);
            throw;
        }
    }

    private void MarkIntervention(PluginVersionOperation operation, string actor, string code, string detail)
    {
        var current = store.GetOperation(operation.OperationId);
        if (current?.Status != PluginVersionOperationStatus.Compensating) return;
        var source = store.GetVersion(current.SourceVersionRecordId);
        var target = store.GetVersion(current.TargetVersionRecordId);
        if (source?.State == PluginInstallationVersionState.Previous && target?.State == PluginInstallationVersionState.Current)
            return;
        store.TransitionOperation(current.OperationId, current.ConcurrencyToken,
            PluginVersionOperationStatus.NeedsIntervention, actor,
            "Rollback failed before promotion was confirmed; no schema migration or automatic compensation was attempted.",
            code, detail);
    }
}
