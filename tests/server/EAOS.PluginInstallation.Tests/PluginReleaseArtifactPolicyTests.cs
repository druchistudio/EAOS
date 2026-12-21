using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginReleaseArtifactPolicyTests
{
    [Fact]
    public void Validate_AcceptsVerifiedImmutableReleaseIdentity()
    {
        var artifact = CreateArtifact();
        PluginReleaseArtifactPolicy.Validate(artifact);
    }

    [Theory]
    [InlineData("gst", "1.2.0", "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", "invalid-release-artifact-digest")]
    [InlineData("gst", "not-semver", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "invalid-release-artifact-version")]
    public void Validate_RejectsInvalidArtifactIdentity(string pluginId, string version, string digest, string expectedCode)
    {
        var artifact = CreateArtifact() with { PluginId = pluginId, PluginVersion = version, PackageSha256 = digest };
        var error = Assert.Throws<PluginInstallationException>(() => PluginReleaseArtifactPolicy.Validate(artifact));
        Assert.Equal(expectedCode, error.Code);
    }

    [Fact]
    public void ResolveForVersion_RequiresExactReleaseDigestAndProviderIdentity()
    {
        var artifact = CreateArtifact();
        var store = new FakeReleaseArtifactStore(artifact);
        var service = new PluginReleaseArtifactStagingService(null!, store, null!, null!);
        var target = new PluginInstallationVersion(Guid.NewGuid(), Guid.NewGuid(), artifact.PluginId,
            artifact.PluginVersion, artifact.RegistryReleaseId, artifact.PackageSha256,
            artifact.TrustedProviderId, PluginInstallationVersionState.Retained, 10,
            DateTimeOffset.UtcNow, "test");

        Assert.Equal(artifact, service.ResolveForVersion(target));
    }

    [Fact]
    public void ResolveForVersion_RejectsProviderIdentityDrift()
    {
        var artifact = CreateArtifact();
        var service = new PluginReleaseArtifactStagingService(null!, new FakeReleaseArtifactStore(artifact), null!, null!);
        var target = new PluginInstallationVersion(Guid.NewGuid(), Guid.NewGuid(), artifact.PluginId,
            artifact.PluginVersion, artifact.RegistryReleaseId, artifact.PackageSha256,
            "different-provider", PluginInstallationVersionState.Retained, 10,
            DateTimeOffset.UtcNow, "test");

        var error = Assert.Throws<PluginInstallationException>(() => service.ResolveForVersion(target));

        Assert.Equal("target-artifact-identity-mismatch", error.Code);
    }

    private static PluginReleaseArtifact CreateArtifact() => new(
        Guid.NewGuid(), Guid.NewGuid(), "gst", "1.2.0",
        new string('a', 64), new string('b', 64),
        "runtime-gst-1.2.0;migration-gst-1.2.0",
        "sha256/" + new string('a', 64) + ".eaospkg",
        DateTimeOffset.UtcNow, "test-actor");

    private sealed class FakeReleaseArtifactStore(PluginReleaseArtifact artifact) : IPluginReleaseArtifactStore
    {
        public PluginReleaseArtifact? Get(Guid artifactId) => artifact.ArtifactId == artifactId ? artifact : null;
        public PluginReleaseArtifact? Find(Guid registryReleaseId, string packageSha256) =>
            artifact.RegistryReleaseId == registryReleaseId && artifact.PackageSha256 == packageSha256 ? artifact : null;
        public PluginReleaseArtifact Create(PluginReleaseArtifact item) => item;
        public IReadOnlyList<PluginReleaseArtifact> List(string? pluginId = null) =>
            pluginId is null || pluginId == artifact.PluginId ? [artifact] : [];
    }
}
