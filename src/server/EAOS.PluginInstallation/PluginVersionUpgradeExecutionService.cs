namespace EAOS.PluginInstallation;

public sealed record PluginVersionMigrationExecutionResult(string SchemaVersion, long MigrationWatermark, IReadOnlyList<PluginVersionMigrationCheckpoint> Checkpoints);

/// <summary>Host-owned boundary for safe, exact-version upgrade execution. Implementations must not load package assemblies.</summary>
public interface IPluginVersionExecutionAdapter
{
    Task StageTargetAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken);
    Task<PluginVersionMigrationCheckpoint> CaptureCheckpointAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken);
    Task<PluginVersionMigrationExecutionResult> ApplyMigrationsAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken);
    Task SwitchRuntimeAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken);
}

/// <summary>Resumable journaled upgrade state machine. Migration failures never trigger automatic down-migrations.</summary>
public sealed class PluginVersionUpgradeExecutionService(IPluginVersionManagementStore store, IPluginTenantSchemaStateReader schemaReader, IPluginTenantSchemaCompatibilityResolver compatibility, IPluginRuntimeActivationGate runtime, IPluginVersionExecutionAdapter adapter, IPluginActiveSchemaWatermarkReader? activeWatermarks = null)
{
    private const string SchemaCheckpointId = "__eaos_schema_checkpoint__";

    public async Task<PluginVersionOperation> ExecuteAsync(Guid operationId, string actor, CancellationToken cancellationToken = default)
    {
        var operation = store.GetOperation(operationId) ?? throw new PluginInstallationException("operation-not-found", "Plugin version operation was not found.");
        if (operation.Kind != PluginVersionOperationKind.Upgrade) throw new PluginInstallationException("unsupported-operation-kind", "This execution path accepts Upgrade operations only.");
        if (operation.Status is not (PluginVersionOperationStatus.PreflightPassed or PluginVersionOperationStatus.Staged or PluginVersionOperationStatus.CheckpointCaptured or PluginVersionOperationStatus.MigrationsApplied or PluginVersionOperationStatus.RuntimeSwitched))
            throw new PluginInstallationException("operation-not-executable", "Upgrade operation is not in a resumable execution state.");
        var source = store.GetVersion(operation.SourceVersionRecordId) ?? throw new PluginInstallationException("source-version-not-found", "Source plugin version record was not found.");
        var target = store.GetVersion(operation.TargetVersionRecordId) ?? throw new PluginInstallationException("target-version-not-found", "Target plugin version record was not found.");
        var statesReady = operation.Status == PluginVersionOperationStatus.RuntimeSwitched
            ? (source.State == PluginInstallationVersionState.Current && target.State is PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained)
                || (source.State == PluginInstallationVersionState.Previous && target.State == PluginInstallationVersionState.Current)
            : source.State == PluginInstallationVersionState.Current && target.State is PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained;
        if (source.InstallationId != operation.InstallationId || target.InstallationId != operation.InstallationId
            || source.PluginId != target.PluginId || !statesReady)
            throw new PluginInstallationException("version-record-mismatch", "Upgrade source and target version records are not in an executable state.");
        if (!string.Equals(runtime.GetTrustedProviderId(source.PluginId, source.Version), source.TrustedProviderId, StringComparison.Ordinal) || !string.Equals(runtime.GetTrustedProviderId(target.PluginId, target.Version), target.TrustedProviderId, StringComparison.Ordinal))
            throw new PluginInstallationException("trusted-provider-identity-changed", "Exact trusted runtime and migration provider identities changed after preflight.");

        try
        {
            if (operation.Status is PluginVersionOperationStatus.PreflightPassed or PluginVersionOperationStatus.Staged)
            {
                var before = await schemaReader.ReadAsync(operation.InstallationId, source.PluginId, cancellationToken);
                PluginActiveSchemaWatermark? active = null;
                try { active = activeWatermarks?.Get(operation.InstallationId, source.PluginId); }
                catch
                {
                    throw new PluginInstallationException("active-schema-watermark-unavailable", "The promoted active schema watermark cannot be verified; execution is blocked.");
                }
                var watermarkMatches = active is null
                    ? before is not null && before.MigrationWatermark == source.MigrationWatermark
                    : before is not null && active.InstallationId == operation.InstallationId
                        && string.Equals(active.PluginId, source.PluginId, StringComparison.Ordinal)
                        && active.CurrentVersionRecordId == source.VersionRecordId
                        && active.MigrationWatermark == before.MigrationWatermark
                        && string.Equals(active.SchemaVersion, before.SchemaVersion, StringComparison.Ordinal);
                if (before is null || !before.IsAuthoritative || before.HasFailedMigrations
                    || !string.Equals(before.PluginId, source.PluginId, StringComparison.Ordinal)
                    || !watermarkMatches
                    || !compatibility.CanRunAgainstTenantSchema(source.PluginId, source.Version, before.SchemaVersion)
                    || !compatibility.CanUpgradeTenantSchema(target.PluginId, target.Version, before.SchemaVersion))
                    throw new PluginInstallationException("preflight-state-drift", "Tenant schema or promoted active watermark changed after preflight; execution is blocked before migration.");
            }
            if (operation.Status == PluginVersionOperationStatus.PreflightPassed)
            {
                await adapter.StageTargetAsync(operation, source, target, cancellationToken);
                operation = Advance(operation, PluginVersionOperationStatus.Staged, actor, "Immutable target package staged without replacing the active installation.");
            }
            if (operation.Status == PluginVersionOperationStatus.Staged)
            {
                var checkpoints = store.GetCheckpoints(operation.OperationId);
                var checkpoint = checkpoints.SingleOrDefault(x => x.MigrationId == SchemaCheckpointId);
                if (checkpoint is null)
                {
                    checkpoint = await adapter.CaptureCheckpointAsync(operation, source, target, cancellationToken);
                    ValidateCheckpoint(checkpoint, operation, source);
                    if (checkpoint.Status != "Succeeded" || checkpoint.MigrationId != SchemaCheckpointId)
                        throw new PluginInstallationException("schema-checkpoint-incomplete", "The authoritative tenant schema checkpoint was not successfully captured.");
                    store.AddCheckpoint(checkpoint);
                }
                var checkpointState = await schemaReader.ReadAsync(operation.InstallationId, source.PluginId, cancellationToken);
                if (checkpointState is null || !checkpointState.IsAuthoritative || checkpointState.HasFailedMigrations
                    || checkpoint.Watermark != checkpointState.MigrationWatermark
                    || !string.Equals(checkpointState.PluginId, source.PluginId, StringComparison.Ordinal))
                    throw new PluginInstallationException("schema-checkpoint-ledger-mismatch", "Durable schema checkpoint does not match the authoritative tenant schema ledger.");
                operation = Advance(operation, PluginVersionOperationStatus.CheckpointCaptured, actor, "Authoritative tenant schema ledger checkpoint captured before migration.");
            }
            if (operation.Status == PluginVersionOperationStatus.CheckpointCaptured)
            {
                var migration = await adapter.ApplyMigrationsAsync(operation, source, target, cancellationToken);
                foreach (var item in migration.Checkpoints)
                {
                    ValidateCheckpoint(item, operation, target);
                    if (item.Status != "Succeeded")
                    {
                        store.AddCheckpoint(item);
                        throw new PluginInstallationException("target-migration-checkpoint-failed", "A target migration checkpoint did not complete successfully.");
                    }
                    var prior = store.GetCheckpoints(operation.OperationId).FirstOrDefault(x => x.MigrationId == item.MigrationId && x.PluginVersion == item.PluginVersion);
                    if (prior is null) store.AddCheckpoint(item);
                    else if (prior.Watermark != item.Watermark || prior.Status != item.Status)
                        throw new PluginInstallationException("migration-checkpoint-conflict", "A replayed migration returned a checkpoint that conflicts with the durable operation journal.");
                }
                var captured = store.GetCheckpoints(operation.OperationId).Single(x => x.MigrationId == SchemaCheckpointId);
                if (migration.MigrationWatermark < captured.Watermark) throw new PluginInstallationException("migration-watermark-regressed", "Target migration watermark cannot be lower than the captured source watermark.");
                _ = EAOS.Contracts.Identity.SemanticVersion.Parse(migration.SchemaVersion);
                var observed = await schemaReader.ReadAsync(operation.InstallationId, target.PluginId, cancellationToken);
                if (observed is null || !observed.IsAuthoritative || observed.HasFailedMigrations || !string.Equals(observed.PluginId, target.PluginId, StringComparison.Ordinal) || !string.Equals(observed.SchemaVersion, migration.SchemaVersion, StringComparison.Ordinal) || observed.MigrationWatermark != migration.MigrationWatermark)
                    throw new PluginInstallationException("target-schema-ledger-not-confirmed", "The authoritative tenant schema ledger does not confirm the completed target migration batch.");
                if (!compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, observed.SchemaVersion)) throw new PluginInstallationException("target-runtime-incompatible", "Target runtime does not support the resulting tenant schema.");
                operation = Advance(operation, PluginVersionOperationStatus.MigrationsApplied, actor, "Target migration batch completed and authoritative schema ledger was verified.");
            }
            if (operation.Status == PluginVersionOperationStatus.MigrationsApplied)
            {
                await adapter.SwitchRuntimeAsync(operation, source, target, cancellationToken);
                operation = Advance(operation, PluginVersionOperationStatus.RuntimeSwitched, actor, "Runtime composition switched to the exact target plugin version.");
            }
            if (operation.Status == PluginVersionOperationStatus.RuntimeSwitched)
            {
                var finalSchema = await schemaReader.ReadAsync(operation.InstallationId, target.PluginId, cancellationToken)
                    ?? throw new PluginInstallationException("target-schema-ledger-not-confirmed", "Cannot promote target version without authoritative tenant schema state.");
                if (!finalSchema.IsAuthoritative || finalSchema.HasFailedMigrations
                    || !compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, finalSchema.SchemaVersion))
                    throw new PluginInstallationException("target-schema-ledger-not-confirmed", "Final tenant schema state is not compatible with the target runtime.");
                store.PromoteCurrentVersion(operation.InstallationId, source.VersionRecordId,
                    target.VersionRecordId, finalSchema.SchemaVersion, finalSchema.MigrationWatermark);
                operation = Advance(operation, PluginVersionOperationStatus.Completed, actor, "Upgrade completed; target version, active runtime binding and active schema watermark were promoted atomically.");
            }
            return operation;
        }
        catch (OperationCanceledException)
        {
            MarkFailure(operation, actor, "operation-cancelled", "Upgrade execution was cancelled; inspect the journal and tenant schema ledger before retrying.");
            throw;
        }
        catch (Exception ex)
        {
            MarkFailure(operation, actor, ex is PluginInstallationException pie ? pie.Code : "upgrade-execution-failed", ex.Message.Length > 1800 ? ex.Message[..1800] : ex.Message);
            throw;
        }
    }

    private PluginVersionOperation Advance(PluginVersionOperation operation, PluginVersionOperationStatus next, string actor, string reason) => store.TransitionOperation(operation.OperationId, operation.ConcurrencyToken, next, actor, reason);
    private void MarkFailure(PluginVersionOperation operation, string actor, string code, string detail)
    {
        var current = store.GetOperation(operation.OperationId);
        if (current is null || PluginVersionOperationPolicy.IsTerminal(current.Status)) return;
        if (current.Status == PluginVersionOperationStatus.RuntimeSwitched)
        {
            var source = store.GetVersion(current.SourceVersionRecordId);
            var target = store.GetVersion(current.TargetVersionRecordId);
            // The atomic promotion may have committed before the Completed journal event.
            // Preserve RuntimeSwitched so a retry can verify the active watermark and finish.
            if (source?.State == PluginInstallationVersionState.Previous
                && target?.State == PluginInstallationVersionState.Current)
                return;
        }
        var next = current.Status switch
        {
            PluginVersionOperationStatus.PreflightPassed or PluginVersionOperationStatus.Staged => PluginVersionOperationStatus.Failed,
            PluginVersionOperationStatus.CheckpointCaptured or PluginVersionOperationStatus.MigrationsApplied or PluginVersionOperationStatus.RuntimeSwitched => PluginVersionOperationStatus.NeedsIntervention,
            _ => PluginVersionOperationStatus.NeedsIntervention
        };
        if (PluginVersionOperationPolicy.CanTransition(current.Status, next)) store.TransitionOperation(current.OperationId, current.ConcurrencyToken, next, actor, "Upgrade execution failed; automatic down-migration or runtime compensation was not attempted.", code, detail);
    }
    private static void ValidateCheckpoint(PluginVersionMigrationCheckpoint checkpoint, PluginVersionOperation operation, PluginInstallationVersion expected)
    {
        if (checkpoint.OperationId != operation.OperationId || checkpoint.PluginId != expected.PluginId || checkpoint.PluginVersion != expected.Version || checkpoint.Watermark < 0 || checkpoint.Status is not ("Started" or "Succeeded" or "Failed") || string.IsNullOrWhiteSpace(checkpoint.MigrationId))
            throw new PluginInstallationException("invalid-migration-checkpoint", "Migration checkpoint identity or state does not match the operation and exact plugin version.");
    }
}
