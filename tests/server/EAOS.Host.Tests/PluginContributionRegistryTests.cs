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

        Assert.Single(PluginContributionRegistry.CatalogueContributions()
            .Where(item => item.Descriptor.Id == pluginId));
    }

    [Fact]
    public void A_different_catalogue_source_cannot_replace_an_existing_plugin_identity()
    {
        var pluginId = "registry-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new CatalogueSource(pluginId));

        var exception = Assert.Throws<InvalidOperationException>(
            () => PluginContributionRegistry.Register(new ConflictingCatalogueSource(pluginId)));

        Assert.Contains(pluginId, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Permission_ids_are_unique_across_plugin_contributions()
    {
        var permissionId = "registry-test.permission." + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new PermissionSource(
            "registry-test-a-" + Guid.NewGuid().ToString("N"), permissionId));

        var exception = Assert.Throws<ArgumentException>(
            () => PluginContributionRegistry.Register(new PermissionSource(
                "registry-test-b-" + Guid.NewGuid().ToString("N"), permissionId)));

        Assert.Contains(permissionId, exception.Message, StringComparison.Ordinal);
    }

    private sealed class CatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new()
        {
            Id = pluginId,
            Name = pluginId,
            MigrationId = "initial"
        };
    }

    private sealed class ConflictingCatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new()
        {
            Id = pluginId,
            Name = pluginId + "-conflict",
            MigrationId = "initial"
        };
    }

    private sealed class PermissionSource(string pluginId, string permissionId) : IPluginPermissionContribution
    {
        public string PluginId { get; } = pluginId;

        public IReadOnlyList<PluginPermissionDescriptor> Permissions { get; } =
        [
            new(permissionId, "Registry test permission", "registry-test", "read")
        ];
    }
}
