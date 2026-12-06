using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;
using EAOS.PluginPlatform.Registration;

namespace EAOS.PluginPlatform.Tests;

public class FirstPartyPluginRegistryTests
{
    [Fact]
    public void Registers_manifests_in_call_order()
    {
        var catalogue = Manifest("product-catalogue", "1.0.0");
        var inventory = Manifest("inventory", "1.2.0");
        var first = new FirstPartyPluginRegistry();
        var second = new FirstPartyPluginRegistry();

        Assert.Same(catalogue, first.Register(catalogue));
        first.Register(inventory);
        second.Register(catalogue);
        second.Register(inventory);

        Assert.Equal(2, first.Count);
        Assert.Equal(
            first.Manifests.Select(manifest => manifest.Identity.Id.Value),
            second.Manifests.Select(manifest => manifest.Identity.Id.Value));
        Assert.Equal("product-catalogue", first.Manifests[0].Identity.Id.Value);
        Assert.Equal("inventory", first.Manifests[1].Identity.Id.Value);
        Assert.Empty(new FirstPartyPluginRegistry().Manifests);
    }

    [Fact]
    public void Reverse_registration_order_is_preserved()
    {
        var registry = new FirstPartyPluginRegistry();
        registry.Register(Manifest("inventory", "1.0.0"));
        registry.Register(Manifest("product-catalogue", "1.0.0"));

        Assert.Equal("inventory", registry.Manifests[0].Identity.Id.Value);
        Assert.Equal("product-catalogue", registry.Manifests[1].Identity.Id.Value);
    }

    [Fact]
    public void Rejects_a_null_registration_without_changing_the_registry()
    {
        var registry = new FirstPartyPluginRegistry();
        registry.Register(Manifest("inventory", "1.0.0"));
        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Rejects_an_invalid_manifest_before_registration()
    {
        var registry = new FirstPartyPluginRegistry();
        var identity = Identity("product-catalogue", "1.0.0");
        Assert.Throws<ArgumentException>(() => registry.Register(PluginManifest.Create(
            identity,
            [new PluginDependencyDeclaration(identity.Id, SemanticVersionRange.Parse("^1.0.0"))],
            [],
            [],
            [])));
        Assert.Empty(registry.Manifests);
    }

    [Fact]
    public void Rejects_duplicate_identity_and_does_not_replace_the_existing_registration()
    {
        var registry = new FirstPartyPluginRegistry();
        var original = Manifest("product-catalogue", "1.0.0", "Original");
        registry.Register(original);

        var sameObject = Assert.Throws<ArgumentException>(() => registry.Register(original));
        var sameVersion = Assert.Throws<ArgumentException>(() => registry.Register(Manifest("product-catalogue", "1.0.0", "Replacement")));
        var buildMetadata = Assert.Throws<ArgumentException>(() => registry.Register(Manifest("product-catalogue", "1.0.0+build.4", "Build")));
        Assert.Contains("more than once", sameObject.Message, StringComparison.Ordinal);
        Assert.Contains("more than once", sameVersion.Message, StringComparison.Ordinal);
        Assert.Contains("more than once", buildMetadata.Message, StringComparison.Ordinal);

        Assert.Equal(1, registry.Count);
        Assert.Same(original, registry.Manifests[0]);
        Assert.Equal("Original", registry.Manifests[0].Identity.Name);
        Assert.True(registry.TryGet(original.Identity.Id, PluginVersion.Parse("1.0.0+build.9"), out var found));
        Assert.Same(original, found);
        Assert.Equal("1.0.0", found.Identity.Version.ToString());
        Assert.NotEqual(found.Identity.Version.Value, PluginVersion.Parse("1.0.0+build.9").Value);
    }

    [Fact]
    public void Keeps_a_different_precedence_version_without_replacing_the_earlier_one()
    {
        var registry = new FirstPartyPluginRegistry();
        var current = Manifest("product-catalogue", "1.0.0", "Current");
        var next = Manifest("product-catalogue", "1.1.0", "Next");
        registry.Register(current);
        registry.Register(next);

        Assert.Equal(2, registry.Count);
        Assert.Same(current, registry.Find(current.Identity.Id)[0]);
        Assert.Same(next, registry.Find(current.Identity.Id)[1]);
        Assert.True(registry.TryGet(current.Identity.Id, current.Identity.Version, out var foundCurrent));
        Assert.Equal("Current", foundCurrent.Identity.Name);
        Assert.False(registry.TryGet(PluginId.Parse("missing-plugin"), PluginVersion.Parse("1.0.0"), out _));
    }

    [Fact]
    public void Rejects_a_plugin_code_owned_by_another_plugin_id()
    {
        var registry = new FirstPartyPluginRegistry();
        registry.Register(Manifest("product-catalogue", "1.0.0"));
        Assert.Throws<ArgumentException>(() => registry.Register(IdentityManifest(
            "other-catalogue",
            "product-catalogue",
            "1.0.0")));
        Assert.Equal(1, registry.Count);
        Assert.Equal("product-catalogue", registry.Manifests[0].Identity.Id.Value);
    }

    [Fact]
    public void Rejects_unassigned_lookup_values()
    {
        var registry = new FirstPartyPluginRegistry();
        registry.Register(Manifest("inventory", "1.0.0"));
        Assert.Throws<ArgumentException>(() => registry.Find(default));
        Assert.Throws<ArgumentException>(() => registry.TryGet(default, PluginVersion.Parse("1.0.0"), out _));
        Assert.Throws<ArgumentException>(() => registry.TryGet(PluginId.Parse("inventory"), default, out _));
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Registration_boundary_does_not_scan_load_or_read_a_request()
    {
        foreach (var method in typeof(FirstPartyPluginRegistry).GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            Assert.DoesNotContain("Scan", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Assembly", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Load", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Browser", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Request", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Connection", method.Name, StringComparison.Ordinal);
        }

        foreach (var property in typeof(FirstPartyPluginRegistry).GetProperties())
            Assert.DoesNotContain("Assembly", property.PropertyType.Name, StringComparison.Ordinal);
    }

    private static PluginManifest Manifest(string id, string version, string? name = null) =>
        IdentityManifest(id, id, version, name);

    private static PluginManifest IdentityManifest(string id, string code, string version, string? name = null) =>
        PluginManifest.Create(
            Identity(id, version, code, name),
            [],
            [],
            [],
            []);

    private static PluginIdentity Identity(string id, string version, string? code = null, string? name = null) =>
        PluginIdentity.Create(
            PluginId.Parse(id),
            PluginCode.Parse(code ?? id),
            name ?? id,
            null,
            PublisherId.Parse("druchi"),
            PluginVersion.Parse(version),
            [new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"))],
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            new MetadataSchemaCompatibility(SemanticVersionRange.Parse("^1.0.0")));
}
