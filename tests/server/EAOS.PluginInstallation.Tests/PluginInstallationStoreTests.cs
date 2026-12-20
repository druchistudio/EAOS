using System.Security.Cryptography;
using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginInstallationStoreTests
{
    [Fact]
    public void Installation_state_transitions_are_optimistic_and_audited()
    {
        var store = new InMemoryPluginInstallationStore();
        var now = DateTimeOffset.UtcNow;
        var record = new PluginInstallationRecord(Guid.NewGuid(), Guid.NewGuid(), "sample.plugin", "1.0.0",
            "instance-1", "commerce", new string('a', 64), "/packages/sample.eaospkg",
            PluginInstallationStatus.Staged, now, now, "admin");
        store.Create(record);

        var installed = store.Transition(record.InstallationId, PluginInstallationStatus.Staged,
            PluginInstallationStatus.Installed, "admin", "Migrations completed.");
        Assert.Equal(PluginInstallationStatus.Installed, installed.Status);

        var active = store.Transition(record.InstallationId, PluginInstallationStatus.Installed,
            PluginInstallationStatus.Active, "admin", "Runtime activated.");
        Assert.Equal(PluginInstallationStatus.Active, active.Status);
        Assert.Equal(2, store.GetEvents(record.InstallationId).Count);
    }

    [Fact]
    public void Invalid_or_stale_transition_is_rejected()
    {
        var store = new InMemoryPluginInstallationStore();
        var now = DateTimeOffset.UtcNow;
        var record = new PluginInstallationRecord(Guid.NewGuid(), Guid.NewGuid(), "sample.plugin", "1.0.0",
            "instance-1", "commerce", new string('a', 64), "/packages/sample.eaospkg",
            PluginInstallationStatus.Staged, now, now, "admin");
        store.Create(record);

        var error = Assert.Throws<PluginInstallationException>(() =>
            store.Transition(record.InstallationId, PluginInstallationStatus.Installed,
                PluginInstallationStatus.Active, "admin", "Out-of-order activation."));
        Assert.Equal("invalid-installation-transition", error.Code);
        Assert.Empty(store.GetEvents(record.InstallationId));
    }

    [Fact]
    public void One_plugin_installation_per_application_instance_is_enforced()
    {
        var store = new InMemoryPluginInstallationStore();
        var now = DateTimeOffset.UtcNow;
        PluginInstallationRecord Record() => new(Guid.NewGuid(), Guid.NewGuid(), "sample.plugin", "1.0.0",
            "instance-1", "commerce", new string('a', 64), "/packages/sample.eaospkg",
            PluginInstallationStatus.Staged, now, now, "admin");
        store.Create(Record());
        var error = Assert.Throws<PluginInstallationException>(() => store.Create(Record()));
        Assert.Equal("installation-conflict", error.Code);
    }

    [Fact]
    public async Task File_artifact_store_is_content_addressed_and_verifies_digest()
    {
        var root = Path.Combine(Path.GetTempPath(), "eaos-install-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var bytes = "immutable-package"u8.ToArray();
            var digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
            var store = new FilePluginInstallationArtifactStore(root);
            var location = await store.StorePackageAsync(digest, bytes, CancellationToken.None);
            Assert.EndsWith(digest + ".eaospkg", location);
            await using var stream = await store.OpenPackageAsync(digest, CancellationToken.None);
            using var output = new MemoryStream();
            await stream.CopyToAsync(output);
            Assert.Equal(bytes, output.ToArray());
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }

    [Fact]
    public async Task File_artifact_store_rejects_digest_mismatch()
    {
        var root = Path.Combine(Path.GetTempPath(), "eaos-install-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new FilePluginInstallationArtifactStore(root);
            var error = await Assert.ThrowsAsync<PluginInstallationException>(() =>
                store.StorePackageAsync(new string('a', 64), "not-the-digest"u8.ToArray(), CancellationToken.None));
            Assert.Equal("artifact-digest-mismatch", error.Code);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }
}
