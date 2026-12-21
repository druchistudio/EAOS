namespace EAOS.PluginInstallation;

/// <summary>
/// Immutable, application-instance-independent staging identity for a published plugin release.
/// This record describes a verified package artifact; it is not an installation and cannot
/// change an application's active version binding.
/// </summary>
public sealed record PluginReleaseArtifact(
    Guid ArtifactId,
    Guid RegistryReleaseId,
    string PluginId,
    string PluginVersion,
    string PackageSha256,
    string ManifestSha256,
    string TrustedProviderId,
    string PackageLocation,
    DateTimeOffset StagedAt,
    string Actor);

public interface IPluginReleaseArtifactStore
{
    PluginReleaseArtifact? Get(Guid artifactId);
    PluginReleaseArtifact? Find(Guid registryReleaseId, string packageSha256);
    PluginReleaseArtifact Create(PluginReleaseArtifact artifact);
    IReadOnlyList<PluginReleaseArtifact> List(string? pluginId = null);
}

public static class PluginReleaseArtifactPolicy
{
    public static void Validate(PluginReleaseArtifact artifact)
    {
        ArgumentNullException.ThrowIfNull(artifact);
        if (artifact.ArtifactId == Guid.Empty || artifact.RegistryReleaseId == Guid.Empty)
            throw new PluginInstallationException("invalid-release-artifact", "Artifact and registry release identifiers are required.");
        Require(artifact.PluginId, 64, "Plugin id");
        Require(artifact.PluginVersion, 32, "Plugin version");
        Require(artifact.TrustedProviderId, 128, "Trusted provider identity");
        Require(artifact.PackageLocation, 1024, "Package location");
        Require(artifact.Actor, 128, "Actor");
        if (!IsSha256(artifact.PackageSha256) || !IsSha256(artifact.ManifestSha256))
            throw new PluginInstallationException("invalid-release-artifact-digest", "Package and manifest digests must be lowercase SHA-256 hex values.");
        try { _ = EAOS.Contracts.Identity.SemanticVersion.Parse(artifact.PluginVersion); }
        catch (ArgumentException)
        {
            throw new PluginInstallationException("invalid-release-artifact-version", "Plugin release version must be valid semantic version data.");
        }
    }

    private static bool IsSha256(string value) =>
        value is { Length: 64 } && value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static void Require(string value, int max, string label)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
            throw new PluginInstallationException("invalid-release-artifact", $"{label} is required and must not exceed {max} characters.");
    }
}
