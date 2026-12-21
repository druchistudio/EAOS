using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginReleaseArtifactPolicyTests
{
    [Fact]
    public void Validate_AcceptsVerifiedImmutableReleaseIdentity()
    {
        var artifact = new PluginReleaseArtifact(
            Guid.NewGuid(), Guid.NewGuid(), "gst", "1.2.0",
            new string('a', 64), new string('b', 64),
            "runtime-gst-1.2.0;migration-gst-1.2.0",
            "sha256/" + new string('a', 64) + ".eaospkg",
            DateTimeOffset.UtcNow, "test-actor");

        PluginReleaseArtifactPolicy.Validate(artifact);
    }

    [Theory]
    [InlineData("gst", "1.2.0", "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", "invalid-release-artifact-digest")]
    [InlineData("gst", "not-semver", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "invalid-release-artifact-version")]
    public void Validate_RejectsInvalidArtifactIdentity(string pluginId, string version, string digest, string expectedCode)
    {
        var artifact = new PluginReleaseArtifact(
            Guid.NewGuid(), Guid.NewGuid(), pluginId, version,
            digest, new string('b', 64), "trusted-provider", "package-location",
            DateTimeOffset.UtcNow, "test");

        var error = Assert.Throws<PluginInstallationException>(() => PluginReleaseArtifactPolicy.Validate(artifact));

        Assert.Equal(expectedCode, error.Code);
    }
}
