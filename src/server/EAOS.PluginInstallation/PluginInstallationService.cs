using System.Security.Cryptography;
using EAOS.PluginPackaging;
using EAOS.PluginRegistry;

namespace EAOS.PluginInstallation;

public sealed class PluginInstallationService(
    IPluginRegistryStore registry,
    IPluginInstallationStore installations,
    IPluginInstallationArtifactStore artifacts,
    IPluginApplicationCompositionReader composition,
    IPluginRuntimeActivationGate runtime,
    IPluginInstallationClock? clock = null)
{
    private readonly IPluginInstallationClock _clock = clock ?? new SystemPluginInstallationClock();

    public async Task<PluginInstallationRecord> StageAsync(Guid releaseId, string applicationInstanceId,
        string applicationCode, string actor, CancellationToken cancellationToken = default)
    {
        Require(applicationInstanceId, nameof(applicationInstanceId), 128);
        Require(applicationCode, nameof(applicationCode), 64);
        Require(actor, nameof(actor), 128);

        var release = registry.GetRelease(releaseId)
            ?? throw new PluginInstallationException("release-not-found", "Registry release was not found.");
        if (release.Status != PluginReleaseStatus.Published)
            throw new PluginInstallationException("release-not-published", "Only a Published registry release can be staged.");
        if (registry.GetPublisher(release.PublisherId) is not { Status: PublisherStatus.Active })
            throw new PluginInstallationException("publisher-inactive", "The release publisher is not active.");

        var key = registry.GetKey(release.PublisherId, release.KeyId, release.SignatureAlgorithm);
        var now = _clock.UtcNow;
        if (key is not { Status: PublisherKeyStatus.Active }
            || !key.AuthorizedPluginIds.Contains(release.PluginId)
            || (key.NotBefore is not null && now < key.NotBefore)
            || (key.ExpiresAt is not null && now >= key.ExpiresAt))
            throw new PluginInstallationException("publisher-key-not-trusted", "The release signing key is no longer trusted for this plugin.");

        if (!await composition.IsPluginSelectedAsync(applicationInstanceId, applicationCode, release.PluginId, actor, cancellationToken))
            throw new PluginInstallationException("plugin-not-in-composition", "Plugin is not selected in this application instance's explicit Plugin Setup.");

        var existing = installations.Find(applicationInstanceId, release.PluginId);
        if (existing is not null)
        {
            if (existing.PackageSha256 != release.PackageSha256)
                throw new PluginInstallationException("installation-exists", "A different release is already recorded for this plugin and application instance. Upgrade/rollback orchestration is not part of this phase.");
            if (existing.Status == PluginInstallationStatus.Failed)
                return installations.Transition(existing.InstallationId, PluginInstallationStatus.Failed,
                    PluginInstallationStatus.Staged, actor, "Retrying the same immutable package after a recorded failure.");
            return existing;
        }

        var temp = Path.Combine(Path.GetTempPath(), "eaos-install-" + Guid.NewGuid().ToString("N") + ".eaospkg");
        try
        {
            await File.WriteAllBytesAsync(temp, release.PackageBytes, cancellationToken);
            var validated = PluginPackageValidator.Validate(temp, new RegistryPublisherKeyResolver(registry, _clock));
            if (!string.Equals(validated.PackageSha256, release.PackageSha256, StringComparison.Ordinal)
                || !string.Equals(validated.ManifestSha256, release.ManifestSha256, StringComparison.Ordinal)
                || !string.Equals(validated.Manifest.Plugin.Id, release.PluginId, StringComparison.Ordinal)
                || !string.Equals(validated.Manifest.Plugin.Version, release.Version, StringComparison.Ordinal))
                throw new PluginInstallationException("registry-digest-mismatch", "Package identity or digest does not match the immutable registry release.");

            var supported = validated.Manifest.Plugin.SupportedApplications.Any(app =>
                string.Equals(app.ApplicationId, applicationCode, StringComparison.OrdinalIgnoreCase));
            if (!supported)
                throw new PluginInstallationException("application-incompatible", "Plugin manifest does not declare support for this application.");

            foreach (var dependency in validated.Manifest.Dependencies)
            {
                if (!await composition.IsDependencySatisfiedAsync(applicationInstanceId, dependency.PluginId, dependency.VersionRange, actor, cancellationToken))
                    throw new PluginInstallationException("dependency-unsatisfied", $"Required plugin dependency '{dependency.PluginId}' ({dependency.VersionRange}) is not satisfied in the application instance.");
            }

            var location = await artifacts.StorePackageAsync(validated.PackageSha256, release.PackageBytes, cancellationToken);
            var record = new PluginInstallationRecord(Guid.NewGuid(), release.ReleaseId, release.PluginId,
                release.Version, applicationInstanceId, applicationCode, validated.PackageSha256, location,
                PluginInstallationStatus.Staged, now, now, actor);
            return installations.Create(record);
        }
        catch (PluginPackageException ex)
        {
            throw new PluginInstallationException("package-validation-failed", "Package validation failed during installation staging: " + ex.Message);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public async Task<PluginInstallationRecord> InstallAsync(Guid installationId, string actor,
        CancellationToken cancellationToken = default)
    {
        var record = GetRequired(installationId);
        if (record.Status != PluginInstallationStatus.Staged)
            throw new PluginInstallationException("invalid-installation-state", "Only a Staged installation can be installed.");
        EnsureReleaseTrust(record);
        if (!runtime.CanActivate(record.PluginId, record.PluginVersion))
            throw new PluginInstallationException("runtime-provider-unavailable",
                "No explicitly registered trusted runtime provider matches this plugin and version. Package assemblies are never loaded dynamically.");

        try
        {
            await runtime.ApplyTenantMigrationsAsync(record.ApplicationInstanceId, record.PluginId, record.PluginVersion,
                Require(actor, nameof(actor), 128), cancellationToken);
            return installations.Transition(installationId, PluginInstallationStatus.Staged, PluginInstallationStatus.Installed,
                Require(actor, nameof(actor), 128), "Tenant migrations completed using the explicitly registered runtime provider.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            installations.Transition(installationId, PluginInstallationStatus.Staged, PluginInstallationStatus.Failed,
                Require(actor, nameof(actor), 128), "Trusted tenant migration operation failed.",
                ex is PluginInstallationException pie ? pie.Code : "tenant-migration-failed",
                ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message);
            throw;
        }
    }

    public async Task<PluginInstallationRecord> ActivateAsync(Guid installationId, string actor,
        CancellationToken cancellationToken = default)
    {
        var record = GetRequired(installationId);
        if (record.Status is not (PluginInstallationStatus.Installed or PluginInstallationStatus.Deactivated))
            throw new PluginInstallationException("invalid-installation-state", "Only an Installed or Deactivated plugin can be activated.");
        EnsureReleaseTrust(record);
        if (!runtime.CanActivate(record.PluginId, record.PluginVersion))
            throw new PluginInstallationException("runtime-provider-unavailable", "The trusted runtime provider is not registered.");
        var expected = record.Status;
        try
        {
            await runtime.ActivateAsync(record.ApplicationInstanceId, record.PluginId, record.PluginVersion,
                Require(actor, nameof(actor), 128), cancellationToken);
            return installations.Transition(installationId, expected, PluginInstallationStatus.Active,
                Require(actor, nameof(actor), 128), "Trusted runtime provider activated the installed plugin.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (expected == PluginInstallationStatus.Installed)
                installations.Transition(installationId, expected, PluginInstallationStatus.Failed,
                    Require(actor, nameof(actor), 128), "Trusted runtime activation failed.",
                    ex is PluginInstallationException pie ? pie.Code : "runtime-activation-failed",
                    ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message);
            throw;
        }
    }

    public async Task<PluginInstallationRecord> DeactivateAsync(Guid installationId, string actor,
        CancellationToken cancellationToken = default)
    {
        var record = GetRequired(installationId);
        if (record.Status != PluginInstallationStatus.Active)
            throw new PluginInstallationException("invalid-installation-state", "Only an Active plugin can be deactivated.");
        await runtime.DeactivateAsync(record.ApplicationInstanceId, record.PluginId, record.PluginVersion, Require(actor, nameof(actor), 128), cancellationToken);
        return installations.Transition(installationId, PluginInstallationStatus.Active, PluginInstallationStatus.Deactivated,
            Require(actor, nameof(actor), 128), "Trusted runtime provider deactivated the plugin.");
    }

    public PluginInstallationRecord GetRequired(Guid installationId) =>
        installations.Get(installationId) ?? throw new PluginInstallationException("installation-not-found", "Plugin installation was not found.");

    private void EnsureReleaseTrust(PluginInstallationRecord installation)
    {
        var release = registry.GetRelease(installation.RegistryReleaseId)
            ?? throw new PluginInstallationException("release-not-found", "The source registry release no longer exists.");
        if (release.Status != PluginReleaseStatus.Published
            || release.PluginId != installation.PluginId
            || release.Version != installation.PluginVersion
            || !string.Equals(release.PackageSha256, installation.PackageSha256, StringComparison.Ordinal))
            throw new PluginInstallationException("release-no-longer-authorized", "The source release is no longer Published or no longer matches this installation.");
        if (registry.GetPublisher(release.PublisherId) is not { Status: PublisherStatus.Active })
            throw new PluginInstallationException("publisher-inactive", "The source release publisher is no longer active.");
        var key = registry.GetKey(release.PublisherId, release.KeyId, release.SignatureAlgorithm);
        var now = _clock.UtcNow;
        if (key is not { Status: PublisherKeyStatus.Active }
            || !key.AuthorizedPluginIds.Contains(release.PluginId)
            || (key.NotBefore is not null && now < key.NotBefore)
            || (key.ExpiresAt is not null && now >= key.ExpiresAt))
            throw new PluginInstallationException("publisher-key-not-trusted", "The source release signing key is no longer trusted for this plugin.");
    }

    private static string Require(string value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
            throw new PluginInstallationException("invalid-request", $"{name} is required and must not exceed {max} characters.");
        return value.Trim();
    }

    private sealed class RegistryPublisherKeyResolver(IPluginRegistryStore registry, IPluginInstallationClock clock) : IPluginPublisherKeyResolver
    {
        public bool TryResolve(string publisherId, string keyId, string algorithm, out string publicKeyPem)
        {
            publicKeyPem = "";
            if (registry.GetPublisher(publisherId) is not { Status: PublisherStatus.Active }) return false;
            var key = registry.GetKey(publisherId, keyId, algorithm);
            if (key is not { Status: PublisherKeyStatus.Active }) return false;
            var now = clock.UtcNow;
            if (key.NotBefore is not null && now < key.NotBefore || key.ExpiresAt is not null && now >= key.ExpiresAt)
                return false;
            publicKeyPem = key.PublicKeyPem;
            return true;
        }
    }
}
