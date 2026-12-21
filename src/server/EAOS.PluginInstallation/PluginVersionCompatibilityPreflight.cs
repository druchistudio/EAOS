using EAOS.PluginPlatform.Contributions;

namespace EAOS.PluginInstallation;

/// <summary>Host bridge for reading schema state from an application instance's tenant database.</summary>
public interface IPluginTenantSchemaStateSource
{
    TenantPluginSchemaState? ReadPluginTenantSchemaState(string applicationInstanceId, string pluginId);
}

public sealed record TenantPluginSchemaState(
    string PluginId, string SchemaVersion, long MigrationWatermark,
    bool IsAuthoritative, bool HasFailedMigrations);

public interface IPluginTenantSchemaStateReader
{
    Task<TenantPluginSchemaState?> ReadAsync(Guid installationId, string pluginId, CancellationToken cancellationToken);
}

public interface IPluginTenantSchemaCompatibilityResolver
{
    bool CanRunAgainstTenantSchema(string pluginId, string runtimeVersion, string schemaVersion);
    bool CanUpgradeTenantSchema(string pluginId, string targetVersion, string currentSchemaVersion);
}

public sealed class RegisteredPluginTenantSchemaCompatibilityResolver : IPluginTenantSchemaCompatibilityResolver
{
    public bool CanRunAgainstTenantSchema(string pluginId, string runtimeVersion, string schemaVersion) =>
        PluginContributionRegistry.CanRunAgainstTenantSchema(pluginId, runtimeVersion, schemaVersion);

    public bool CanUpgradeTenantSchema(string pluginId, string targetVersion, string currentSchemaVersion) =>
        PluginContributionRegistry.CanUpgradeTenantSchema(pluginId, targetVersion, currentSchemaVersion);
}

public sealed record PluginVersionPreflightResult(
    bool IsAllowed, string? FailureCode, string Reason,
    string? CurrentSchemaVersion, long? CurrentMigrationWatermark)
{
    public static PluginVersionPreflightResult Allow(string schemaVersion, long watermark) =>
        new(true, null, "Tenant schema and exact trusted plugin providers satisfy the requested operation.", schemaVersion, watermark);

    public static PluginVersionPreflightResult Reject(string code, string reason, string? schemaVersion = null, long? watermark = null) =>
        new(false, code, reason, schemaVersion, watermark);
}

/// <summary>Read-only compatibility gate that runs before any tenant or runtime mutation.</summary>
public sealed class PluginVersionCompatibilityPreflight(
    IPluginTenantSchemaStateReader schemaReader,
    IPluginTenantSchemaCompatibilityResolver compatibility,
    IPluginActiveSchemaWatermarkReader? activeWatermarks = null)
{
    public async Task<PluginVersionPreflightResult> EvaluateAsync(
        PluginVersionOperation operation, PluginInstallationVersion source,
        PluginInstallationVersion target, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (operation.Status != PluginVersionOperationStatus.Requested)
            return PluginVersionPreflightResult.Reject("invalid-preflight-state", "Compatibility preflight is only valid for a Requested operation.");
        if (operation.InstallationId != source.InstallationId || operation.InstallationId != target.InstallationId
            || operation.SourceVersionRecordId != source.VersionRecordId || operation.TargetVersionRecordId != target.VersionRecordId
            || source.PluginId != target.PluginId)
            return PluginVersionPreflightResult.Reject("version-record-mismatch", "Operation and source/target records do not describe the same plugin installation.");
        if (source.VersionRecordId == target.VersionRecordId)
            return PluginVersionPreflightResult.Reject("identical-version-records", "Source and target version records must be distinct.");

        TenantPluginSchemaState? state;
        try { state = await schemaReader.ReadAsync(operation.InstallationId, source.PluginId, cancellationToken); }
        catch (OperationCanceledException) { throw; }
        catch
        {
            return PluginVersionPreflightResult.Reject("tenant-schema-state-unavailable", "The authoritative tenant schema state could not be read.");
        }

        if (state is null || !state.IsAuthoritative)
            return PluginVersionPreflightResult.Reject("tenant-schema-state-unknown", "No authoritative tenant schema version is available; the operation is blocked.");
        if (!string.Equals(state.PluginId, source.PluginId, StringComparison.Ordinal))
            return PluginVersionPreflightResult.Reject("tenant-schema-plugin-mismatch", "The tenant schema state belongs to a different plugin.");
        if (state.MigrationWatermark < 0)
            return PluginVersionPreflightResult.Reject("tenant-migration-watermark-invalid", "The authoritative tenant migration watermark is invalid.", state.SchemaVersion, state.MigrationWatermark);

        PluginActiveSchemaWatermark? activeWatermark;
        try { activeWatermark = activeWatermarks?.Get(operation.InstallationId, source.PluginId); }
        catch
        {
            return PluginVersionPreflightResult.Reject("active-schema-watermark-unavailable", "The promoted active schema watermark could not be read; preflight is blocked.", state.SchemaVersion, state.MigrationWatermark);
        }
        if (activeWatermark is null)
        {
            if (source.MigrationWatermark != state.MigrationWatermark)
                return PluginVersionPreflightResult.Reject("tenant-migration-watermark-mismatch", "The tenant migration watermark does not match the immutable source version provenance and no promoted active watermark exists; operator reconciliation is required.", state.SchemaVersion, state.MigrationWatermark);
        }
        else if (activeWatermark.InstallationId != operation.InstallationId
            || !string.Equals(activeWatermark.PluginId, source.PluginId, StringComparison.Ordinal)
            || activeWatermark.CurrentVersionRecordId != source.VersionRecordId
            || activeWatermark.MigrationWatermark != state.MigrationWatermark
            || !string.Equals(activeWatermark.SchemaVersion, state.SchemaVersion, StringComparison.Ordinal))
            return PluginVersionPreflightResult.Reject("active-schema-watermark-mismatch", "The promoted active schema watermark does not match the current version record and authoritative tenant schema ledger.", state.SchemaVersion, state.MigrationWatermark);
        if (state.HasFailedMigrations)
            return PluginVersionPreflightResult.Reject("tenant-migration-failure-present", "The tenant migration ledger contains a failed migration; compatibility preflight is blocked.", state.SchemaVersion, state.MigrationWatermark);

        try
        {
            _ = EAOS.Contracts.Identity.SemanticVersion.Parse(state.SchemaVersion);
            _ = EAOS.Contracts.Identity.SemanticVersion.Parse(source.Version);
            _ = EAOS.Contracts.Identity.SemanticVersion.Parse(target.Version);
        }
        catch (ArgumentException)
        {
            return PluginVersionPreflightResult.Reject("invalid-version-data", "Tenant schema or plugin version data is not valid semantic version data.", state.SchemaVersion, state.MigrationWatermark);
        }

        if (!compatibility.CanRunAgainstTenantSchema(source.PluginId, source.Version, state.SchemaVersion))
            return PluginVersionPreflightResult.Reject("source-runtime-incompatible", "The current plugin runtime is not declared compatible with the observed tenant schema.", state.SchemaVersion, state.MigrationWatermark);

        if (operation.Kind == PluginVersionOperationKind.Upgrade)
        {
            if (source.State != PluginInstallationVersionState.Current || target.State == PluginInstallationVersionState.Retired)
                return PluginVersionPreflightResult.Reject("invalid-upgrade-version-state", "Upgrade requires a Current source and a non-retired target.", state.SchemaVersion, state.MigrationWatermark);
            if (!compatibility.CanUpgradeTenantSchema(source.PluginId, target.Version, state.SchemaVersion))
                return PluginVersionPreflightResult.Reject("target-migration-incompatible", "The exact target release has no trusted migration provider accepting the current tenant schema and declaring a compatible target runtime.", state.SchemaVersion, state.MigrationWatermark);
        }
        else
        {
            if (target.State is not (PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained))
                return PluginVersionPreflightResult.Reject("invalid-rollback-target-state", "Rollback target must be a retained Previous or Retained version.", state.SchemaVersion, state.MigrationWatermark);
            if (!compatibility.CanRunAgainstTenantSchema(target.PluginId, target.Version, state.SchemaVersion))
                return PluginVersionPreflightResult.Reject("rollback-runtime-incompatible", "The retained target runtime does not support the tenant current schema. Automatic down-migration is not permitted.", state.SchemaVersion, state.MigrationWatermark);
        }

        return PluginVersionPreflightResult.Allow(state.SchemaVersion, state.MigrationWatermark);
    }
}

public sealed class PluginVersionOperationPreflightService(
    IPluginVersionManagementStore store, PluginVersionCompatibilityPreflight preflight)
{
    public async Task<(PluginVersionOperation Operation, PluginVersionPreflightResult Result)> RunAsync(
        Guid operationId, CancellationToken cancellationToken = default)
    {
        var operation = store.GetOperation(operationId)
            ?? throw new PluginInstallationException("operation-not-found", "Plugin version operation was not found.");
        if (operation.Status != PluginVersionOperationStatus.Requested)
            throw new PluginInstallationException("invalid-preflight-state", "Only a Requested operation can enter compatibility preflight.");
        var source = store.GetVersion(operation.SourceVersionRecordId)
            ?? throw new PluginInstallationException("source-version-not-found", "Source plugin version record was not found.");
        var target = store.GetVersion(operation.TargetVersionRecordId)
            ?? throw new PluginInstallationException("target-version-not-found", "Target plugin version record was not found.");

        var result = await preflight.EvaluateAsync(operation, source, target, cancellationToken);
        var next = result.IsAllowed ? PluginVersionOperationStatus.PreflightPassed : PluginVersionOperationStatus.Failed;
        var updated = store.TransitionOperation(operation.OperationId, operation.ConcurrencyToken, next,
            operation.Actor, result.Reason, result.FailureCode, result.IsAllowed ? null : result.Reason);
        return (updated, result);
    }
}
