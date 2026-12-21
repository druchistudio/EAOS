using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.Tests;

public sealed class PluginContributionRegistryTests
{
    [Fact]
    public void Re_registering_the_same_catalogue_source_type_is_idempotent()
    {
        var pluginId = "registry-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new CatalogueSource(pluginId));
        PluginContributionRegistry.Register(new CatalogueSource(pluginId));
        Assert.Single(PluginContributionRegistry.CatalogueContributions().Where(item => item.Descriptor.Id == pluginId));
    }

    [Fact]
    public void A_different_catalogue_source_cannot_replace_an_existing_plugin_identity()
    {
        var pluginId = "registry-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new CatalogueSource(pluginId));
        var exception = Assert.Throws<InvalidOperationException>(() => PluginContributionRegistry.Register(new ConflictingCatalogueSource(pluginId)));
        Assert.Contains(pluginId, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Permission_ids_are_unique_across_plugin_contributions()
    {
        var permissionId = "registry-test.permission." + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new PermissionSource("registry-test-a-" + Guid.NewGuid().ToString("N"), permissionId));
        var exception = Assert.Throws<ArgumentException>(() => PluginContributionRegistry.Register(new PermissionSource("registry-test-b-" + Guid.NewGuid().ToString("N"), permissionId)));
        Assert.Contains(permissionId, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Runtime_provider_resolution_requires_exact_plugin_version()
    {
        var pluginId = "registry-version-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new VersionedRuntimeSource(pluginId, "1.0.0"));
        PluginContributionRegistry.Register(new AlternateVersionedRuntimeSource(pluginId, "1.1.0"));

        Assert.True(PluginContributionRegistry.TryGetRuntimeSource(pluginId, "1.0.0", out var oldProvider));
        Assert.True(PluginContributionRegistry.TryGetRuntimeSource(pluginId, "1.1.0", out var newProvider));
        Assert.Equal("1.0.0", oldProvider!.PluginVersion);
        Assert.Equal("1.1.0", newProvider!.PluginVersion);
        Assert.False(PluginContributionRegistry.TryGetRuntimeSource(pluginId, "1.2.0", out _));
    }

    [Fact]
    public void Migration_provider_resolution_requires_exact_plugin_version()
    {
        var pluginId = "registry-version-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new VersionedMigrationSource(pluginId, "2.0.0"));
        PluginContributionRegistry.Register(new AlternateVersionedMigrationSource(pluginId, "2.1.0"));

        Assert.True(PluginContributionRegistry.TryGetMigrationSource(pluginId, "2.0.0", out var oldProvider));
        Assert.True(PluginContributionRegistry.TryGetMigrationSource(pluginId, "2.1.0", out var newProvider));
        Assert.Equal("2.0.0", oldProvider!.PluginVersion);
        Assert.Equal("2.1.0", newProvider!.PluginVersion);
        Assert.False(PluginContributionRegistry.TryGetMigrationSource(pluginId, "2.2.0", out _));
    }

    private sealed class CatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new() { Id = pluginId, Name = pluginId, MigrationId = "initial" };
    }
    private sealed class ConflictingCatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new() { Id = pluginId, Name = pluginId + "-conflict", MigrationId = "initial" };
    }
    private sealed class PermissionSource(string pluginId, string permissionId) : IPluginPermissionContribution
    {
        public string PluginId { get; } = pluginId;
        public IReadOnlyList<PluginPermissionDescriptor> Permissions { get; } = [new(permissionId, "Registry test permission", "registry-test", "read")];
    }
    private sealed class VersionedRuntimeSource(string pluginId, string version) : IVersionedPluginRuntimeContributionSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public PluginRuntimeContribution Contribution { get; } = new() { PluginId = pluginId };
    }
    private sealed class AlternateVersionedRuntimeSource(string pluginId, string version) : IVersionedPluginRuntimeContributionSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public PluginRuntimeContribution Contribution { get; } = new() { PluginId = pluginId };
    }
    private sealed class VersionedMigrationSource(string pluginId, string version) : IVersionedPluginTenantMigrationSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public IReadOnlyList<PluginTenantMigrationScript> Scripts { get; } = [new("migration-" + version, version, _ => "")];
    }
    private sealed class AlternateVersionedMigrationSource(string pluginId, string version) : IVersionedPluginTenantMigrationSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public IReadOnlyList<PluginTenantMigrationScript> Scripts { get; } = [new("migration-" + version, version, _ => "")];
    }
}
