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
    public void Resolve_SelectsDifferentVersionsForDifferentApplicationInstances()
    {
        var first = CreateBinding("commerce-a", "1.0.0");
        var second = CreateBinding("commerce-b", "1.1.0");
        var reader = new MultiInstanceBindingReader([first.Binding, second.Binding], [first.Version, second.Version]);
        var providers = new VersionProviderGate();

        var resolver = new PluginInstanceRuntimeResolver(reader, providers);

        Assert.Equal("1.0.0", resolver.Resolve("commerce-a", "gst").PluginVersion);
        Assert.Equal("1.1.0", resolver.Resolve("commerce-b", "gst").PluginVersion);
    }

    private static (PluginActiveVersionBinding Binding, PluginInstallationVersion Version) CreateBinding(string instanceId, string version)
    {
        var versionId = Guid.NewGuid();
        var installationId = Guid.NewGuid();
        var provider = "runtime-" + version + ";migration-" + version;
        return (
            new PluginActiveVersionBinding(instanceId, "gst", installationId, versionId, version, DateTimeOffset.UtcNow),
            new PluginInstallationVersion(versionId, installationId, "gst", version, Guid.NewGuid(),
                new string('c', 64), provider, PluginInstallationVersionState.Current, 1, DateTimeOffset.UtcNow, "test"));
    }

    private sealed class MultiInstanceBindingReader(
        IReadOnlyList<PluginActiveVersionBinding> bindings,
        IReadOnlyList<PluginInstallationVersion> versions) : IPluginActiveVersionBindingReader
    {
        public PluginActiveVersionBinding? Get(string applicationInstanceId, string pluginId) =>
            bindings.SingleOrDefault(item => item.ApplicationInstanceId == applicationInstanceId && item.PluginId == pluginId);
        public IReadOnlyList<PluginActiveVersionBinding> List(string applicationInstanceId) =>
            bindings.Where(item => item.ApplicationInstanceId == applicationInstanceId).ToArray();
        public PluginInstallationVersion? ResolveCurrentVersion(string applicationInstanceId, string pluginId)
        {
            var binding = Get(applicationInstanceId, pluginId);
            return binding is null ? null : versions.Single(item => item.VersionRecordId == binding.VersionRecordId);
        }
    }

    private sealed class VersionProviderGate : IPluginRuntimeActivationGate
    {
        public bool CanActivate(string pluginId, string version) => true;
        public string? GetTrustedProviderId(string pluginId, string version) => "runtime-" + version + ";migration-" + version;
        public Task ApplyTenantMigrationsAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task ActivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeactivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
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
