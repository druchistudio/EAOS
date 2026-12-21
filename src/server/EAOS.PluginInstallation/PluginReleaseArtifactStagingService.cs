using EAOS.PluginPackaging;
using EAOS.PluginRegistry;

namespace EAOS.PluginInstallation;

/// <summary>
/// Verifies and stages a published target release independently of any tenant installation.
/// It stores package bytes by content digest and records immutable release provenance, but
/// deliberately performs no tenant migration, installation transition, activation or binding update.
/// </summary>
public sealed class PluginReleaseArtifactStagingService(
    IPluginRegistryStore registry,
    IPluginReleaseArtifactStore releaseArtifacts,
    IPluginInstallationArtifactStore packageArtifacts,
    IPluginRuntimeActivationGate runtime,
    IPluginInstallationClock? clock = null)
{
    private readonly IPluginInstallationClock _clock = clock ?? new SystemPluginInstallationClock();

    public async Task<PluginReleaseArtifact> StageAsync(
        Guid releaseId, string actor, CancellationToken cancellationToken = default)
    {
        if (releaseId == Guid.Empty)
            throw new PluginInstallationException("invalid-release-id", "A registry release id is required.");
        actor = Require(actor, nameof(actor), 128);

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

        var providerId = runtime.GetTrustedProviderId(release.PluginId, release.Version);
        if (string.IsNullOrWhiteSpace(providerId) || !runtime.CanActivate(release.PluginId, release.Version))
            throw new PluginInstallationException("runtime-provider-unavailable",
                "No explicitly registered trusted runtime and migration provider pair matches this exact release. Package assemblies are never loaded dynamically.");

        var temp = Path.Combine(Path.GetTempPath(), "eaos-release-" + Guid.NewGuid().ToString("N") + ".eaospkg");
        try
        {
            await File.WriteAllBytesAsync(temp, release.PackageBytes, cancellationToken);
            var validated = PluginPackageValidator.Validate(temp, new RegistryPublisherKeyResolver(registry, _clock));
            if (!string.Equals(validated.PackageSha256, release.PackageSha256, StringComparison.Ordinal)
                || !string.Equals(validated.ManifestSha256, release.ManifestSha256, StringComparison.Ordinal)
                || !string.Equals(validated.Manifest.Plugin.Id, release.PluginId, StringComparison.Ordinal)
                || !string.Equals(validated.Manifest.Plugin.Version, release.Version, StringComparison.Ordinal))
                throw new PluginInstallationException("registry-digest-mismatch",
                    "Package identity, signature or digest does not match the immutable registry release.");

            var location = await packageArtifacts.StorePackageAsync(validated.PackageSha256, release.PackageBytes, cancellationToken);
            var artifact = new PluginReleaseArtifact(Guid.NewGuid(), release.ReleaseId, release.PluginId,
                release.Version, validated.PackageSha256, validated.ManifestSha256, providerId,
                location, now, actor);
            return releaseArtifacts.Create(artifact);
        }
        catch (PluginPackageException ex)
        {
            throw new PluginInstallationException("package-validation-failed",
                "Package validation failed during release staging: " + ex.Message);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public PluginReleaseArtifact GetRequired(Guid artifactId) =>
        releaseArtifacts.Get(artifactId)
        ?? throw new PluginInstallationException("release-artifact-not-found", "Staged plugin release artifact was not found.");

    public PluginReleaseArtifact? Find(Guid registryReleaseId, string packageSha256) =>
        releaseArtifacts.Find(registryReleaseId, packageSha256);

    /// <summary>
    /// Resolves a target version record to its exact staged package artifact. Every immutable
    /// identity field is compared; a release/digest match alone is not sufficient.
    /// </summary>
    public PluginReleaseArtifact ResolveForVersion(PluginInstallationVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        var artifact = releaseArtifacts.Find(version.RegistryReleaseId, version.PackageSha256)
            ?? throw new PluginInstallationException("target-artifact-not-staged", "The exact target release package has not been staged.");
        if (artifact.PluginId != version.PluginId
            || artifact.PluginVersion != version.Version
            || artifact.RegistryReleaseId != version.RegistryReleaseId
            || !string.Equals(artifact.PackageSha256, version.PackageSha256, StringComparison.Ordinal)
            || !string.Equals(artifact.TrustedProviderId, version.TrustedProviderId, StringComparison.Ordinal))
            throw new PluginInstallationException("target-artifact-identity-mismatch",
                "Staged package artifact identity does not match the immutable target version record.");
        return artifact;
    }

    public Task<Stream> OpenPackageForVersionAsync(
        PluginInstallationVersion version, CancellationToken cancellationToken = default)
    {
        var artifact = ResolveForVersion(version);
        return packageArtifacts.OpenPackageAsync(artifact.PackageSha256, cancellationToken);
    }

    /// <summary>Revalidates registry publication and signing-key trust at execution time.</summary>
    public PluginReleaseArtifact RevalidateForExecution(PluginInstallationVersion version)
    {
        var artifact = ResolveForVersion(version);
        var release = registry.GetRelease(artifact.RegistryReleaseId)
            ?? throw new PluginInstallationException("target-release-not-found", "Staged target registry release no longer exists.");
        if (release.Status != PluginReleaseStatus.Published
            || release.PluginId != artifact.PluginId
            || release.Version != artifact.PluginVersion
            || !string.Equals(release.PackageSha256, artifact.PackageSha256, StringComparison.Ordinal)
            || !string.Equals(release.ManifestSha256, artifact.ManifestSha256, StringComparison.Ordinal))
            throw new PluginInstallationException("target-release-no-longer-authorized", "Staged target release is no longer Published or its immutable identity no longer matches.");
        if (registry.GetPublisher(release.PublisherId) is not { Status: PublisherStatus.Active })
            throw new PluginInstallationException("publisher-inactive", "Target release publisher is no longer active.");
        var key = registry.GetKey(release.PublisherId, release.KeyId, release.SignatureAlgorithm);
        var now = _clock.UtcNow;
        if (key is not { Status: PublisherKeyStatus.Active }
            || !key.AuthorizedPluginIds.Contains(release.PluginId)
            || (key.NotBefore is not null && now < key.NotBefore)
            || (key.ExpiresAt is not null && now >= key.ExpiresAt))
            throw new PluginInstallationException("publisher-key-not-trusted", "Target release signing key is no longer trusted.");
        var providerId = runtime.GetTrustedProviderId(version.PluginId, version.Version);
        if (!string.Equals(providerId, artifact.TrustedProviderId, StringComparison.Ordinal)
            || !runtime.CanActivate(version.PluginId, version.Version))
            throw new PluginInstallationException("trusted-provider-identity-changed", "Exact trusted provider identity changed after artifact staging.");
        return artifact;
    }

    private static string Require(string value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
            throw new PluginInstallationException("invalid-request", $"{name} is required and must not exceed {max} characters.");
        return value.Trim();
    }

    private sealed class RegistryPublisherKeyResolver(IPluginRegistryStore registry, IPluginInstallationClock clock)
        : IPluginPublisherKeyResolver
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
