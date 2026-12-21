namespace EAOS.PluginInstallation;

/// <summary>
/// Captures immutable version provenance from the authoritative tenant schema ledger and
/// creates version operations only through the registered compatibility preflight gate.
/// This service deliberately does not execute package code, migrations, or runtime switches.
/// </summary>
public sealed class PluginVersionOperationOrchestrationService(
    IPluginInstallationStore installations,
    IPluginVersionManagementStore versions,
    IPluginTenantSchemaStateReader schemaReader,
    IPluginRuntimeActivationGate runtime,
    PluginVersionOperationPreflightService preflight,
    IPluginActiveSchemaWatermarkReader? activeWatermarks = null)
{
    public async Task<PluginInstallationVersion> RecordVersionAsync(
        Guid installationId, string actor,
        PluginInstallationVersionState state = PluginInstallationVersionState.Current,
        CancellationToken cancellationToken = default)
    {
        Require(actor, nameof(actor), 128);
        if (state is not (PluginInstallationVersionState.Current or PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained))
            throw new PluginInstallationException("invalid-version-state", "A newly recorded version must be Current, Previous, or Retained.");
        var installation = installations.Get(installationId)
            ?? throw new PluginInstallationException("installation-not-found", "Plugin installation was not found.");
        if (installation.Status is not (PluginInstallationStatus.Installed or PluginInstallationStatus.Active or PluginInstallationStatus.Deactivated))
            throw new PluginInstallationException("installation-not-ready-for-version-record", "Only an installed plugin can be recorded in the version ledger.");

        var trustedProviderId = runtime.GetTrustedProviderId(installation.PluginId, installation.PluginVersion);
        if (string.IsNullOrWhiteSpace(trustedProviderId))
            throw new PluginInstallationException("runtime-provider-unavailable", "No explicitly registered trusted runtime and migration provider pair matches this exact plugin version.");

        var schema = await schemaReader.ReadAsync(installationId, installation.PluginId, cancellationToken);
        if (schema is null || !schema.IsAuthoritative)
            throw new PluginInstallationException("tenant-schema-state-unknown", "A version record cannot be created without authoritative tenant schema state.");
        if (!string.Equals(schema.PluginId, installation.PluginId, StringComparison.Ordinal))
            throw new PluginInstallationException("tenant-schema-plugin-mismatch", "Tenant schema state belongs to a different plugin.");
        if (schema.MigrationWatermark < 0 || schema.HasFailedMigrations)
            throw new PluginInstallationException("tenant-schema-state-invalid", "Tenant schema watermark is invalid or failed migrations are present.");
        try { _ = EAOS.Contracts.Identity.SemanticVersion.Parse(schema.SchemaVersion); }
        catch (ArgumentException)
        {
            throw new PluginInstallationException("invalid-tenant-schema-version", "Tenant schema version is not valid semantic version data.");
        }

        var existing = versions.ListVersions(installationId).FirstOrDefault(x =>
            x.RegistryReleaseId == installation.RegistryReleaseId
            && string.Equals(x.PackageSha256, installation.PackageSha256, StringComparison.Ordinal));
        if (existing is not null)
        {
            if (existing.MigrationWatermark != schema.MigrationWatermark)
                throw new PluginInstallationException("version-record-watermark-conflict", "An immutable version record already exists with a different migration watermark.");
            return existing;
        }

        if (state == PluginInstallationVersionState.Current
            && versions.ListVersions(installationId).Any(x => x.State == PluginInstallationVersionState.Current))
            throw new PluginInstallationException("current-version-already-recorded", "A Current version already exists for this installation; transition it through an approved version operation before recording another Current version.");

        var record = new PluginInstallationVersion(Guid.NewGuid(), installationId, installation.PluginId,
            installation.PluginVersion, installation.RegistryReleaseId, installation.PackageSha256,
            trustedProviderId, state, schema.MigrationWatermark, DateTimeOffset.UtcNow, actor.Trim());
        return versions.CreateVersion(record);
    }

    public async Task<(PluginVersionOperation Operation, PluginVersionPreflightResult Preflight)> RequestAsync(
        Guid installationId, PluginVersionOperationKind kind, Guid sourceVersionRecordId,
        Guid targetVersionRecordId, string idempotencyKey, string actor,
        CancellationToken cancellationToken = default)
    {
        Require(idempotencyKey, nameof(idempotencyKey), 128);
        Require(actor, nameof(actor), 128);
        var source = versions.GetVersion(sourceVersionRecordId)
            ?? throw new PluginInstallationException("source-version-not-found", "Source plugin version record was not found.");
        var target = versions.GetVersion(targetVersionRecordId)
            ?? throw new PluginInstallationException("target-version-not-found", "Target plugin version record was not found.");
        if (source.InstallationId != installationId || target.InstallationId != installationId
            || source.PluginId != target.PluginId)
            throw new PluginInstallationException("version-record-mismatch", "Source and target versions must belong to the requested plugin installation.");

        if (!string.Equals(runtime.GetTrustedProviderId(source.PluginId, source.Version), source.TrustedProviderId, StringComparison.Ordinal)
            || !string.Equals(runtime.GetTrustedProviderId(target.PluginId, target.Version), target.TrustedProviderId, StringComparison.Ordinal))
            throw new PluginInstallationException("trusted-provider-identity-changed", "The Host-registered runtime or migration provider identity no longer matches the immutable version record.");

        var now = DateTimeOffset.UtcNow;
        var requested = new PluginVersionOperation(Guid.NewGuid(), installationId, kind,
            PluginVersionOperationStatus.Requested, sourceVersionRecordId, targetVersionRecordId,
            idempotencyKey.Trim(), 0, now, now, actor.Trim());
        var operation = versions.StartOperation(requested);
        if (operation.Status == PluginVersionOperationStatus.PreflightPassed)
        {
            var current = await schemaReader.ReadAsync(installationId, source.PluginId, cancellationToken);
            PluginActiveSchemaWatermark? active;
            try { active = activeWatermarks?.Get(installationId, source.PluginId); }
            catch
            {
                throw new PluginInstallationException("active-schema-watermark-unavailable", "The promoted active schema watermark could not be read; operation replay is blocked.");
            }
            var watermarkMatches = active is null
                ? current is not null && current.MigrationWatermark == source.MigrationWatermark
                : current is not null && active.InstallationId == installationId
                    && string.Equals(active.PluginId, source.PluginId, StringComparison.Ordinal)
                    && active.CurrentVersionRecordId == source.VersionRecordId
                    && active.MigrationWatermark == current.MigrationWatermark
                    && string.Equals(active.SchemaVersion, current.SchemaVersion, StringComparison.Ordinal);
            if (current is null || !current.IsAuthoritative
                || !string.Equals(current.PluginId, source.PluginId, StringComparison.Ordinal)
                || !watermarkMatches || current.HasFailedMigrations)
                throw new PluginInstallationException("operation-preflight-state-drift", "The authoritative tenant schema state does not match the immutable Current version and promoted active schema watermark.");
            return (operation, PluginVersionPreflightResult.Allow(current.SchemaVersion, current.MigrationWatermark));
        }
        if (operation.Status == PluginVersionOperationStatus.Failed)
            return (operation, PluginVersionPreflightResult.Reject(operation.FailureCode ?? "preflight-failed", operation.FailureDetail ?? "The operation failed preflight."));
        if (operation.Status != PluginVersionOperationStatus.Requested)
            throw new PluginInstallationException("operation-already-advanced", "The idempotent operation already advanced beyond Requested; it will not be replayed.");

        return await preflight.RunAsync(operation.OperationId, cancellationToken);
    }

    private static string Require(string value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
            throw new PluginInstallationException("invalid-request", $"{name} is required and must not exceed {max} characters.");
        return value.Trim();
    }
}

public sealed class PluginVersionRecordRequest
{
    public string? State { get; set; }
}

public sealed class PluginVersionOperationRequest
{
    public string? Kind { get; set; }
    public Guid SourceVersionRecordId { get; set; }
    public Guid TargetVersionRecordId { get; set; }
    public string? IdempotencyKey { get; set; }
}
