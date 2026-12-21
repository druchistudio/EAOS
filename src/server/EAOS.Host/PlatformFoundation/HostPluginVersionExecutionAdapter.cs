using System.Security.Cryptography;
using EAOS.Contracts.Modules;
using EAOS.Contracts.Identity;
using EAOS.PluginInstallation;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Host-owned execution adapter. Only exact providers registered in this Host process execute;
/// the staged package is verified and retained as immutable provenance, never loaded as code.
/// </summary>
public sealed class HostPluginVersionExecutionAdapter(
    PluginReleaseArtifactStagingService artifacts,
    OnboardingService onboarding,
    IPluginTenantSchemaStateReader schemaReader,
    IPluginTenantSchemaCompatibilityResolver compatibility,
    IPluginActiveSchemaWatermarkReader activeWatermarks,
    IPluginRuntimeActivationGate runtime,
    IPluginVersionManagementStore versions,
    IPluginInstallationStore installations) : IPluginVersionExecutionAdapter, IPluginVersionRollbackExecutionAdapter
{
    private const string SchemaCheckpointId = "__eaos_schema_checkpoint__";

    public async Task StageTargetAsync(PluginVersionOperation operation,
        PluginInstallationVersion source, PluginInstallationVersion target,
        CancellationToken cancellationToken)
    {
        ValidateOperationIdentity(operation, source, target);
        var artifact = artifacts.RevalidateForExecution(target);
        await using var package = await artifacts.OpenPackageForVersionAsync(target, cancellationToken);
        using var hash = SHA256.Create();
        var digest = Convert.ToHexString(await hash.ComputeHashAsync(package, cancellationToken)).ToLowerInvariant();
        if (!string.Equals(digest, artifact.PackageSha256, StringComparison.Ordinal))
            throw new PluginInstallationException("target-package-digest-mismatch", "Staged target package bytes no longer match their immutable SHA-256 identity.");
        EnsureTrustedProvider(target);
        var installation = installations.Get(operation.InstallationId)
            ?? throw new PluginInstallationException("installation-not-found", "Target plugin installation was not found.");
        onboarding.ValidatePluginVersionForUpgrade(installation.ApplicationInstanceId, target.PluginId, target.Version);
    }

    public async Task<PluginVersionMigrationCheckpoint> CaptureCheckpointAsync(
        PluginVersionOperation operation, PluginInstallationVersion source,
        PluginInstallationVersion target, CancellationToken cancellationToken)
    {
        ValidateOperationIdentity(operation, source, target);
        var state = await schemaReader.ReadAsync(operation.InstallationId, source.PluginId, cancellationToken)
            ?? throw new PluginInstallationException("tenant-schema-state-unavailable", "Cannot capture a checkpoint without authoritative tenant schema state.");
        var active = activeWatermarks.Get(operation.InstallationId, source.PluginId);
        var watermarkMatches = active is null
            ? state.MigrationWatermark == source.MigrationWatermark
            : active.InstallationId == operation.InstallationId
                && string.Equals(active.PluginId, source.PluginId, StringComparison.Ordinal)
                && active.CurrentVersionRecordId == source.VersionRecordId
                && active.MigrationWatermark == state.MigrationWatermark
                && string.Equals(active.SchemaVersion, state.SchemaVersion, StringComparison.Ordinal);
        if (!state.IsAuthoritative || state.HasFailedMigrations
            || !string.Equals(state.PluginId, source.PluginId, StringComparison.Ordinal)
            || !watermarkMatches)
            throw new PluginInstallationException("checkpoint-source-schema-mismatch", "Tenant schema state does not match the immutable Current source version and its promoted active watermark.");

        // This is a durable logical checkpoint of the authoritative schema ledger/watermark.
        // It is not a physical SQL backup and is not presented as a database restore point.
        return new PluginVersionMigrationCheckpoint(Guid.NewGuid(), operation.OperationId,
            SchemaCheckpointId, source.PluginId, source.Version, "Succeeded",
            state.MigrationWatermark, null, null, DateTimeOffset.UtcNow);
    }

    public async Task<PluginVersionMigrationExecutionResult> ApplyMigrationsAsync(
        PluginVersionOperation operation, PluginInstallationVersion source,
        PluginInstallationVersion target, CancellationToken cancellationToken)
    {
        ValidateOperationIdentity(operation, source, target);
        EnsureTrustedProvider(target);
        var before = await schemaReader.ReadAsync(operation.InstallationId, target.PluginId, cancellationToken)
            ?? throw new PluginInstallationException("tenant-schema-state-unavailable", "Target migration requires authoritative tenant schema state.");
        if (!before.IsAuthoritative || before.HasFailedMigrations || before.MigrationWatermark < source.MigrationWatermark)
            throw new PluginInstallationException("migration-source-schema-drift", "Tenant schema watermark regressed or failed after checkpoint capture.");

        if (!PluginContributionRegistry.TryGetMigrationSource(target.PluginId, target.Version, out var migrationSource))
            throw new PluginInstallationException("target-migration-provider-unavailable", "Exact target migration provider is not registered.");
        var targetSchemaVersion = migrationSource.TenantSchemaCompatibility.SchemaVersion;
        var captured = versions.GetCheckpoints(operation.OperationId)
            .SingleOrDefault(item => item.MigrationId == SchemaCheckpointId)
            ?? throw new PluginInstallationException("schema-checkpoint-missing", "Durable source schema checkpoint is missing from the operation journal.");
        var atCheckpoint = before.MigrationWatermark == captured.Watermark;
        var alreadyAtTarget = before.MigrationWatermark >= captured.Watermark
            && string.Equals(before.SchemaVersion, targetSchemaVersion, StringComparison.Ordinal);
        if (!atCheckpoint && !alreadyAtTarget)
            throw new PluginInstallationException("migration-source-schema-drift", "Tenant schema changed to an unexpected version after checkpoint capture.");

        var installation = installations.Get(operation.InstallationId)
            ?? throw new PluginInstallationException("installation-not-found", "Target plugin installation was not found.");
        onboarding.ValidatePluginVersionForUpgrade(installation.ApplicationInstanceId, target.PluginId, target.Version);
        IReadOnlyList<TenantMigrationStatus> history;
        try
        {
            history = onboarding.ApplyPluginVersionMigrationsForUpgrade(
                installation.ApplicationInstanceId, target.PluginId, target.Version, cancellationToken);
        }
        catch
        {
            foreach (var failed in onboarding.ReadPluginMigrationHistory(installation.ApplicationInstanceId)
                .Where(item => item.PluginId == target.PluginId && item.PluginVersion == target.Version && item.Status == "Failed"))
            {
                versions.AddCheckpoint(new PluginVersionMigrationCheckpoint(
                    Guid.NewGuid(), operation.OperationId, failed.MigrationId, failed.PluginId,
                    failed.PluginVersion, "Failed", Math.Max(0, failed.ExecutionOrder),
                    "target-migration-failed", failed.ErrorMessage, DateTimeOffset.UtcNow));
            }
            throw;
        }
        var after = await schemaReader.ReadAsync(operation.InstallationId, target.PluginId, cancellationToken)
            ?? throw new PluginInstallationException("target-schema-ledger-not-confirmed", "Tenant schema ledger is unavailable after migration.");
        if (!after.IsAuthoritative || after.HasFailedMigrations)
            throw new PluginInstallationException("target-schema-ledger-not-confirmed", "Tenant schema ledger reports an invalid or failed migration state.");
        if (!compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, after.SchemaVersion))
            throw new PluginInstallationException("target-runtime-incompatible", "Target runtime does not support the resulting tenant schema.");

        var checkpoints = history
            .Where(item => item.PluginId == target.PluginId
                && item.PluginVersion == target.Version
                && item.ExecutionOrder > captured.Watermark)
            .Select(item => new PluginVersionMigrationCheckpoint(
                Guid.NewGuid(), operation.OperationId, item.MigrationId, item.PluginId,
                item.PluginVersion, item.Status, item.ExecutionOrder,
                item.Status == "Failed" ? "tenant-migration-failed" : null,
                item.ErrorMessage, DateTimeOffset.UtcNow))
            .ToArray();

        return new PluginVersionMigrationExecutionResult(after.SchemaVersion, after.MigrationWatermark, checkpoints);
    }

    public async Task SwitchRuntimeAsync(PluginVersionOperation operation,
        PluginInstallationVersion source, PluginInstallationVersion target,
        CancellationToken cancellationToken)
    {
        ValidateOperationIdentity(operation, source, target);
        EnsureTrustedProvider(target);
        var state = await schemaReader.ReadAsync(operation.InstallationId, target.PluginId, cancellationToken)
            ?? throw new PluginInstallationException("target-schema-ledger-not-confirmed", "Cannot switch runtime without authoritative target schema state.");
        if (!state.IsAuthoritative || state.HasFailedMigrations
            || !compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, state.SchemaVersion))
            throw new PluginInstallationException("target-runtime-incompatible", "Target runtime cannot be selected for the authoritative tenant schema.");

        var installation = installations.Get(operation.InstallationId)
            ?? throw new PluginInstallationException("installation-not-found", "Target plugin installation was not found.");
        onboarding.ValidatePluginVersionForUpgrade(installation.ApplicationInstanceId, target.PluginId, target.Version);

        // This is the final pre-promotion validation. The execution state machine performs
        // the atomic version-ledger, active-binding and active-watermark transaction only after
        // it durably advances the operation to RuntimeSwitched. That ordering makes replay safe.
    }

    public async Task ValidateRollbackAsync(PluginVersionOperation operation,
        PluginInstallationVersion source, PluginInstallationVersion target,
        CancellationToken cancellationToken)
    {
        if (operation.Kind != PluginVersionOperationKind.Rollback
            || operation.InstallationId != source.InstallationId
            || operation.InstallationId != target.InstallationId
            || operation.SourceVersionRecordId != source.VersionRecordId
            || operation.TargetVersionRecordId != target.VersionRecordId
            || source.PluginId != target.PluginId)
            throw new PluginInstallationException("version-record-mismatch", "Rollback adapter received inconsistent operation and version identities.");

        EnsureTrustedProvider(target);
        var state = await schemaReader.ReadAsync(operation.InstallationId, target.PluginId, cancellationToken)
            ?? throw new PluginInstallationException("tenant-schema-state-unavailable", "Rollback requires authoritative tenant schema state.");
        if (!state.IsAuthoritative || state.HasFailedMigrations
            || !compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, state.SchemaVersion))
            throw new PluginInstallationException("rollback-runtime-incompatible", "Retained target runtime does not support the current tenant schema. No down-migration was attempted.");

        var installation = installations.Get(operation.InstallationId)
            ?? throw new PluginInstallationException("installation-not-found", "Plugin installation was not found.");
        onboarding.ValidatePluginVersionForUpgrade(installation.ApplicationInstanceId, target.PluginId, target.Version);
    }

    private void EnsureTrustedProvider(PluginInstallationVersion version)
    {
        var actual = runtime.GetTrustedProviderId(version.PluginId, version.Version);
        if (string.IsNullOrWhiteSpace(actual)
            || !string.Equals(actual, version.TrustedProviderId, StringComparison.Ordinal)
            || !runtime.CanActivate(version.PluginId, version.Version)
            || !PluginContributionRegistry.TryGetMigrationSource(version.PluginId, version.Version, out var migration)
            || !PluginContributionRegistry.TryGetRuntimeSource(version.PluginId, version.Version, out var runtimeSource)
            || !runtimeSource.TenantSchemaCompatibility.EqualsContract(migration.TenantSchemaCompatibility))
            throw new PluginInstallationException("trusted-provider-identity-changed", "The exact Host-registered runtime and migration provider identity does not match the immutable target version record.");
    }

    private static void ValidateOperationIdentity(PluginVersionOperation operation,
        PluginInstallationVersion source, PluginInstallationVersion target)
    {
        if (operation.Kind != PluginVersionOperationKind.Upgrade
            || operation.InstallationId != source.InstallationId
            || operation.InstallationId != target.InstallationId
            || operation.SourceVersionRecordId != source.VersionRecordId
            || operation.TargetVersionRecordId != target.VersionRecordId
            || source.PluginId != target.PluginId)
            throw new PluginInstallationException("version-record-mismatch", "Execution adapter received inconsistent operation, source and target identities.");
    }
}
