using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginInstanceRuntimeResolverTests
{
    [Fact]
    public void Resolve_UsesTheInstanceBindingAndExactTrustedProvider()
    {
        var versionId = Guid.NewGuid();
        var installationId = Guid.NewGuid();
        var binding = new PluginActiveVersionBinding("commerce-a", "gst", installationId, versionId, "1.1.0", DateTimeOffset.UtcNow);
        var version = new PluginInstallationVersion(versionId, installationId, "gst", "1.1.0",
            Guid.NewGuid(), new string('a', 64), "runtime-v1.1;migration-v1.1",
            PluginInstallationVersionState.Current, 12, DateTimeOffset.UtcNow, "test");
        var reader = new FakeBindingReader(binding, version);
        var providers = new FakeProviderGate(version.TrustedProviderId);

        var resolved = new PluginInstanceRuntimeResolver(reader, providers).Resolve("commerce-a", "gst");

        Assert.Equal("1.1.0", resolved.PluginVersion);
        Assert.Equal(versionId, resolved.VersionRecordId);
        Assert.Equal(version.TrustedProviderId, resolved.TrustedProviderId);
        Assert.Equal(("gst", "1.1.0"), providers.LastRequested);
    }

    [Fact]
    public void Resolve_RejectsMissingBinding()
    {
        var resolver = new PluginInstanceRuntimeResolver(new FakeBindingReader(null, null),
            new FakeProviderGate("runtime;migration"));
        var error = Assert.Throws<PluginInstallationException>(() => resolver.Resolve("commerce-a", "gst"));
        Assert.Equal("active-version-binding-not-found", error.Code);
    }

    [Fact]
    public void Resolve_RejectsProviderIdentityDrift()
    {
        var versionId = Guid.NewGuid();
        var installationId = Guid.NewGuid();
        var binding = new PluginActiveVersionBinding("commerce-a", "gst", installationId, versionId, "1.1.0", DateTimeOffset.UtcNow);
        var version = new PluginInstallationVersion(versionId, installationId, "gst", "1.1.0",
            Guid.NewGuid(), new string('b', 64), "expected-provider",
            PluginInstallationVersionState.Current, 12, DateTimeOffset.UtcNow, "test");

        var resolver = new PluginInstanceRuntimeResolver(new FakeBindingReader(binding, version),
            new FakeProviderGate("different-provider"));
        var error = Assert.Throws<PluginInstallationException>(() => resolver.Resolve("commerce-a", "gst"));
        Assert.Equal("trusted-provider-identity-changed", error.Code);
    }

    private sealed class FakeBindingReader(PluginActiveVersionBinding? binding, PluginInstallationVersion? version)
        : IPluginActiveVersionBindingReader
    {
        public PluginActiveVersionBinding? Get(string applicationInstanceId, string pluginId) => binding;
        public IReadOnlyList<PluginActiveVersionBinding> List(string applicationInstanceId) => binding is null ? [] : [binding];
        public PluginInstallationVersion? ResolveCurrentVersion(string applicationInstanceId, string pluginId) => version;
    }

    private sealed class FakeProviderGate(string? providerId) : IPluginRuntimeActivationGate
    {
        public (string PluginId, string Version)? LastRequested { get; private set; }
        public bool CanActivate(string pluginId, string version) => GetTrustedProviderId(pluginId, version) is not null;
        public string? GetTrustedProviderId(string pluginId, string version)
        {
            LastRequested = (pluginId, version);
            return providerId;
        }
        public Task ApplyTenantMigrationsAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task ActivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeactivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
