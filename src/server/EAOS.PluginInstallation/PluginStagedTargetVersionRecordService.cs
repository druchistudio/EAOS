namespace EAOS.PluginInstallation;

/// <summary>
/// Creates the immutable per-installation version-ledger entry for a separately staged release.
/// The artifact remains global; only this ledger record is scoped to the existing installation.
/// No second PluginInstallation row is created and no tenant migration or runtime switch occurs.
/// </summary>
public sealed class PluginStagedTargetVersionRecordService(
    IPluginInstallationStore installations,
    IPluginVersionManagementStore versions,
    PluginReleaseArtifactStagingService artifacts,
    IPluginTenantSchemaStateReader schemaReader,
    IPluginRuntimeActivationGate runtime)
{
    public async Task<PluginInstallationVersion> RecordAsync(
        Guid installationId, Guid artifactId, string actor,
        CancellationToken cancellationToken = default)
    {
        if (installationId == Guid.Empty || artifactId == Guid.Empty)
            throw new PluginInstallationException("invalid-request", "Installation and staged artifact identifiers are required.");
        if (string.IsNullOrWhiteSpace(actor) || actor.Length > 128)
            throw new PluginInstallationException("invalid-request", "Actor is required and must not exceed 128 characters.");
        actor = actor.Trim();

        var installation = installations.Get(installationId)
            ?? throw new PluginInstallationException("installation-not-found", "The existing plugin installation was not found.");
        if (installation.Status is not (PluginInstallationStatus.Installed or PluginInstallationStatus.Active or PluginInstallationStatus.Deactivated))
            throw new PluginInstallationException("installation-not-ready-for-version-record", "A staged target version can only be attached to an installed plugin.");

        var artifact = artifacts.GetRequired(artifactId);
        if (!string.Equals(artifact.PluginId, installation.PluginId, StringComparison.Ordinal))
            throw new PluginInstallationException("target-artifact-plugin-mismatch", "The staged target artifact belongs to a different plugin.");
        var trustedProviderId = runtime.GetTrustedProviderId(artifact.PluginId, artifact.PluginVersion);
        if (string.IsNullOrWhiteSpace(trustedProviderId)
            || !runtime.CanActivate(artifact.PluginId, artifact.PluginVersion)
            || !string.Equals(trustedProviderId, artifact.TrustedProviderId, StringComparison.Ordinal))
            throw new PluginInstallationException("trusted-provider-identity-changed", "The exact Host-registered provider identity no longer matches the staged target artifact.");

        var schema = await schemaReader.ReadAsync(installationId, installation.PluginId, cancellationToken);
        if (schema is null || !schema.IsAuthoritative
            || !string.Equals(schema.PluginId, installation.PluginId, StringComparison.Ordinal)
            || schema.MigrationWatermark < 0 || schema.HasFailedMigrations)
            throw new PluginInstallationException("tenant-schema-state-invalid", "An immutable target version record requires authoritative tenant schema state with no failed migrations.");
        try { _ = EAOS.Contracts.Identity.SemanticVersion.Parse(schema.SchemaVersion); }
        catch (ArgumentException)
        {
            throw new PluginInstallationException("invalid-tenant-schema-version", "Tenant schema version is not valid semantic version data.");
        }

        var existing = versions.ListVersions(installationId).FirstOrDefault(item =>
            item.RegistryReleaseId == artifact.RegistryReleaseId
            && string.Equals(item.PackageSha256, artifact.PackageSha256, StringComparison.Ordinal));
        if (existing is not null)
        {
            if (existing.PluginId != artifact.PluginId || existing.Version != artifact.PluginVersion
                || existing.TrustedProviderId != artifact.TrustedProviderId
                || existing.MigrationWatermark != schema.MigrationWatermark)
                throw new PluginInstallationException("version-record-identity-conflict", "An immutable target version record already exists with conflicting provenance or schema watermark.");
            if (existing.State == PluginInstallationVersionState.Current)
                throw new PluginInstallationException("target-version-already-current", "The staged target artifact is already the Current version for this installation.");
            return existing;
        }

        return versions.CreateVersion(new PluginInstallationVersion(
            Guid.NewGuid(), installationId, artifact.PluginId, artifact.PluginVersion,
            artifact.RegistryReleaseId, artifact.PackageSha256, artifact.TrustedProviderId,
            PluginInstallationVersionState.Retained, schema.MigrationWatermark,
            DateTimeOffset.UtcNow, actor));
    }
}
