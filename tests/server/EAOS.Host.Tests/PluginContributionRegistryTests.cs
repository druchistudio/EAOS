using System.Collections;
using System.Reflection;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.Tests;

public sealed class PluginContributionRegistryTests
{
    [Fact]
    public void Re_registering_the_same_catalogue_source_type_is_idempotent()
    {
        var pluginId = "registry-test-" + Guid.NewGuid().ToString("N");
        try
        {
            PluginContributionRegistry.Register(new CatalogueSource(pluginId));
            PluginContributionRegistry.Register(new CatalogueSource(pluginId));
            var registered = Assert.Single(PluginContributionRegistry.CatalogueContributions(), item => item.Descriptor.Id == pluginId);
            Assert.Equal(pluginId + "-use", registered.Descriptor.EntitlementId);
        }
        finally
        {
            RemoveCatalogueContribution(pluginId);
        }
    }

    [Fact]
    public void A_different_catalogue_source_cannot_replace_an_existing_plugin_identity()
    {
        var pluginId = "registry-test-" + Guid.NewGuid().ToString("N");
        try
        {
            PluginContributionRegistry.Register(new CatalogueSource(pluginId));
            var exception = Assert.Throws<InvalidOperationException>(() => PluginContributionRegistry.Register(new ConflictingCatalogueSource(pluginId)));
            Assert.Contains(pluginId, exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            RemoveCatalogueContribution(pluginId);
        }
    }

    [Fact]
    public void Missing_entitlement_id_is_rejected_before_catalogue_registration()
    {
        var pluginId = "registry-test-" + Guid.NewGuid().ToString("N");
        var exception = Assert.Throws<ArgumentException>(() => PluginContributionRegistry.Register(new MissingEntitlementCatalogueSource(pluginId)));
        Assert.Contains("entitlement id", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(PluginContributionRegistry.CatalogueContributions(), item => item.Descriptor.Id == pluginId);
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
    public void Versioned_runtime_contribution_enumeration_exposes_each_exact_registered_version()
    {
        var pluginId = "registry-enumeration-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new VersionedRuntimeSource(pluginId, "1.0.0"));
        PluginContributionRegistry.Register(new AlternateVersionedRuntimeSource(pluginId, "1.1.0"));

        var versions = PluginContributionRegistry.VersionedRuntimeContributions()
            .Where(source => source.PluginId == pluginId)
            .Select(source => source.PluginVersion)
            .OrderBy(version => version, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(new[] { "1.0.0", "1.1.0" }, versions);
    }

    [Fact]
    public void Migration_provider_resolution_requires_exact_plugin_version_and_schema_compatibility()
    {
        var pluginId = "registry-version-test-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new VersionedMigrationSource(pluginId, "2.0.0"));
        PluginContributionRegistry.Register(new AlternateVersionedMigrationSource(pluginId, "2.1.0"));
        PluginContributionRegistry.Register(new VersionedRuntimeSource(pluginId, "2.0.0"));
        PluginContributionRegistry.Register(new AlternateVersionedRuntimeSource(pluginId, "2.1.0"));

        Assert.True(PluginContributionRegistry.TryGetMigrationSource(pluginId, "2.0.0", out var oldProvider));
        Assert.True(PluginContributionRegistry.TryGetMigrationSource(pluginId, "2.1.0", out var newProvider));
        Assert.Equal("2.0.0", oldProvider!.PluginVersion);
        Assert.Equal("2.1.0", newProvider!.PluginVersion);
        Assert.False(PluginContributionRegistry.TryGetMigrationSource(pluginId, "2.2.0", out _));
        Assert.True(PluginContributionRegistry.CanUpgradeTenantSchema(pluginId, "2.1.0", "2.0.0"));
        Assert.False(PluginContributionRegistry.CanUpgradeTenantSchema(pluginId, "2.1.0", "2.1.0"));
        Assert.True(PluginContributionRegistry.CanRunAgainstTenantSchema(pluginId, "2.0.0", "2.0.0"));
        Assert.False(PluginContributionRegistry.CanRunAgainstTenantSchema(pluginId, "2.0.0", "2.1.0"));
        Assert.True(PluginContributionRegistry.CanRunAgainstTenantSchema(pluginId, "2.1.0", "2.1.0"));
    }

    [Fact]
    public void Tenant_schema_compatibility_uses_semantic_version_ranges()
    {
        var contract = new PluginTenantSchemaCompatibility("1.1.0", ">=1.0.0 <2.0.0", ">=1.0.0 <1.1.0");
        Assert.True(contract.RuntimeSupports("1.0.0"));
        Assert.True(contract.RuntimeSupports("1.1.0"));
        Assert.False(contract.RuntimeSupports("2.0.0"));
        Assert.True(contract.MigrationCanStartFrom("1.0.0"));
        Assert.False(contract.MigrationCanStartFrom("1.1.0"));
    }

    [Fact]
    public void Plugin_release_version_can_advance_without_advancing_tenant_schema_version()
    {
        var pluginId = "registry-schema-stable-" + Guid.NewGuid().ToString("N");
        PluginContributionRegistry.Register(new SchemaStableRuntimeSource(pluginId));
        Assert.True(PluginContributionRegistry.TryGetRuntimeSource(pluginId, "1.1.0", out var provider));
        Assert.Equal("1.1.0", provider!.PluginVersion);
        Assert.Equal("1.0.0", provider.TenantSchemaCompatibility.SchemaVersion);
        Assert.True(provider.TenantSchemaCompatibility.RuntimeSupports("1.0.0"));
    }

    [Fact]
    public void Invalid_tenant_schema_ranges_are_rejected_and_inverted_ranges_match_nothing()
    {
        Assert.Throws<ArgumentException>(() => new PluginTenantSchemaCompatibility("1.0.0", "not-a-range", "=1.0.0"));
        var inverted = new PluginTenantSchemaCompatibility("1.0.0", "=1.0.0", ">=2.0.0 <1.0.0");
        Assert.False(inverted.MigrationCanStartFrom("1.0.0"));
    }

    private sealed class SchemaStableRuntimeSource(string pluginId) : IVersionedPluginRuntimeContributionSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion => "1.1.0";
        public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new("1.0.0", "=1.0.0", "=1.0.0");
        public PluginRuntimeContribution Contribution { get; } = new() { PluginId = pluginId };
    }

    private sealed class CatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new() { Id = pluginId, Name = pluginId, MigrationId = "initial", Applications = ["commerce"], EntitlementId = pluginId + "-use" };
    }
    private sealed class ConflictingCatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new() { Id = pluginId, Name = pluginId + "-conflict", MigrationId = "initial", Applications = ["commerce"], EntitlementId = pluginId + "-use" };
    }
    private sealed class MissingEntitlementCatalogueSource(string pluginId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new() { Id = pluginId, Name = pluginId, MigrationId = "initial", Applications = ["commerce"] };
    }

    private static void RemoveCatalogueContribution(string pluginId)
    {
        var gate = typeof(PluginContributionRegistry).GetField("Gate", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        lock (gate)
        {
            var sources = (IDictionary)typeof(PluginContributionRegistry).GetField("CatalogueSources", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            sources.Remove(pluginId);
        }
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
        public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new(version,
            version switch { "2.0.0" => "=2.0.0", "2.1.0" => ">=2.0.0 <3.0.0", _ => "=" + version }, 
            version is "2.0.0" or "2.1.0" ? "=2.0.0" : "=" + version);
        public PluginRuntimeContribution Contribution { get; } = new() { PluginId = pluginId };
    }
    private sealed class AlternateVersionedRuntimeSource(string pluginId, string version) : IVersionedPluginRuntimeContributionSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new(version,
            version == "2.1.0" ? ">=2.0.0 <3.0.0" : "=" + version, "=2.0.0");
        public PluginRuntimeContribution Contribution { get; } = new() { PluginId = pluginId };
    }
    private sealed class VersionedMigrationSource(string pluginId, string version) : IVersionedPluginTenantMigrationSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new(version, "=2.0.0", "=2.0.0");
        public IReadOnlyList<PluginTenantMigrationScript> Scripts { get; } = [new("migration-" + version, version, _ => "")];
    }
    private sealed class AlternateVersionedMigrationSource(string pluginId, string version) : IVersionedPluginTenantMigrationSource
    {
        public string PluginId { get; } = pluginId;
        public string PluginVersion { get; } = version;
        public PluginTenantSchemaCompatibility TenantSchemaCompatibility { get; } = new(version, ">=2.0.0 <3.0.0", "=2.0.0");
        public IReadOnlyList<PluginTenantMigrationScript> Scripts { get; } = [new("migration-" + version, version, _ => "")];
    }
}
