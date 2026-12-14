using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Registration;

namespace EAOS.ModulePlatform.Tests;

public class ModuleRegistryTests
{
    [Fact]
    public void Registers_a_valid_manifest_and_discovers_it_in_call_order()
    {
        var catalogue = Manifest("product-catalogue", "1.0.0", "Product Catalogue");
        var inventory = Manifest("inventory", "1.2.0", "Inventory");
        var first = new ModuleRegistry();
        var second = new ModuleRegistry();

        Assert.Same(catalogue, first.Register(catalogue));
        first.Register(inventory);
        second.Register(catalogue);
        second.Register(inventory);

        Assert.Equal(2, first.Count);
        Assert.Equal(
            first.Manifests.Select(manifest => manifest.Id.Value),
            second.Manifests.Select(manifest => manifest.Id.Value));
        Assert.Equal("product-catalogue", first.Manifests[0].Id.Value);
        Assert.Equal("inventory", first.Manifests[1].Id.Value);
        Assert.Equal("Product Catalogue", first.Find(catalogue.Id)[0].Name);
        Assert.Empty(new ModuleRegistry().Manifests);
    }

    [Fact]
    public void Reverse_registration_order_is_preserved()
    {
        var registry = new ModuleRegistry();
        registry.Register(Manifest("inventory", "1.0.0"));
        registry.Register(Manifest("product-catalogue", "1.0.0"));

        Assert.Equal("inventory", registry.Manifests[0].Id.Value);
        Assert.Equal("product-catalogue", registry.Manifests[1].Id.Value);
    }

    [Fact]
    public void Discovery_is_a_snapshot_of_accepted_registrations()
    {
        var registry = new ModuleRegistry();
        registry.Register(Manifest("product-catalogue", "1.0.0"));
        var discovered = registry.Manifests;

        registry.Register(Manifest("inventory", "1.0.0"));

        Assert.Single(discovered);
        Assert.Equal("product-catalogue", discovered[0].Id.Value);
        Assert.Equal(2, registry.Manifests.Count);
        Assert.Equal("inventory", registry.Manifests[1].Id.Value);
    }

    [Fact]
    public void Rejects_a_null_registration_without_changing_the_registry()
    {
        var registry = new ModuleRegistry();
        registry.Register(Manifest("inventory", "1.0.0"));
        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Rejects_an_invalid_manifest_before_it_enters_the_registry()
    {
        var registry = new ModuleRegistry();
        Assert.Throws<ArgumentException>(() => registry.Register(SelfDependency()));
        Assert.Empty(registry.Manifests);
    }

    [Fact]
    public void Rejects_a_duplicate_version_and_does_not_replace_the_existing_registration()
    {
        var registry = new ModuleRegistry();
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
        Assert.Equal("Original", registry.Manifests[0].Name);
        Assert.True(registry.TryGet(original.Id, ModuleVersion.Parse("1.0.0+build.9"), out var found));
        Assert.Same(original, found);
        Assert.Equal("1.0.0", found.Version.ToString());
        Assert.NotEqual(found.Version.Value, ModuleVersion.Parse("1.0.0+build.9").Value);
    }

    [Fact]
    public void Registers_multiple_versions_and_retrieves_each_one()
    {
        var registry = new ModuleRegistry();
        var current = Manifest("product-catalogue", "1.0.0", "Current");
        var next = Manifest("product-catalogue", "1.1.0", "Next");
        registry.Register(current);
        registry.Register(next);

        Assert.Equal(2, registry.Count);
        Assert.Same(current, registry.Find(current.Id)[0]);
        Assert.Same(next, registry.Find(current.Id)[1]);
        Assert.True(registry.TryGet(current.Id, current.Version, out var foundCurrent));
        Assert.Equal("Current", foundCurrent.Name);
        Assert.True(registry.TryGet(next.Id, next.Version, out var foundNext));
        Assert.Equal("Next", foundNext.Name);
        Assert.False(registry.TryGet(ModuleId.Parse("missing-module"), ModuleVersion.Parse("1.0.0"), out _));
        Assert.Empty(registry.Find(ModuleId.Parse("purchase")));
    }

    [Fact]
    public void Rejects_conflicting_publisher_category_and_database_ownership()
    {
        var registry = new ModuleRegistry();
        var original = Manifest("product-catalogue", "1.0.0", "Original");
        registry.Register(original);

        var publisher = Assert.Throws<ArgumentException>(() => registry.Register(
            Manifest("product-catalogue", "1.1.0", publisher: "other-house")));
        var category = Assert.Throws<ArgumentException>(() => registry.Register(
            Manifest("product-catalogue", "1.2.0", category: ModuleCategory.Operational)));
        var schema = Assert.Throws<ArgumentException>(() => registry.Register(
            Manifest("product-catalogue", "1.3.0", schema: "other-boundary")));
        var sharedSchema = Assert.Throws<ArgumentException>(() => registry.Register(
            Manifest("inventory", "1.0.0", schema: "product-catalogue-data")));
        Assert.Contains("publisher", publisher.Message, StringComparison.Ordinal);
        Assert.Contains("category", category.Message, StringComparison.Ordinal);
        Assert.Contains("schema", schema.Message, StringComparison.Ordinal);
        Assert.Contains("schema", sharedSchema.Message, StringComparison.Ordinal);

        Assert.Equal(1, registry.Count);
        Assert.Same(original, registry.Manifests[0]);
        Assert.True(registry.TryGet(original.Id, original.Version, out var found));
        Assert.Equal("Original", found.Name);
    }

    [Fact]
    public void Rejects_unassigned_lookup_values()
    {
        var registry = new ModuleRegistry();
        registry.Register(Manifest("inventory", "1.0.0"));
        Assert.Throws<ArgumentException>(() => registry.Find(default));
        Assert.Throws<ArgumentException>(() => registry.TryGet(default, ModuleVersion.Parse("1.0.0"), out _));
        Assert.Throws<ArgumentException>(() => registry.TryGet(ModuleId.Parse("inventory"), default, out _));
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Registry_does_not_activate_resolve_persist_or_depend_on_plugins()
    {
        var referenced = typeof(ModuleRegistry).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name);
        Assert.Contains("EAOS.Contracts", referenced);
        Assert.DoesNotContain("EAOS.PluginPlatform", referenced);

        foreach (var method in typeof(ModuleRegistry).GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            Assert.DoesNotContain("Scan", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Assembly", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Load", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Activate", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Resolve", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Install", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Charge", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Connection", method.Name, StringComparison.Ordinal);
        }
    }

    private static ModuleManifest SelfDependency()
    {
        var id = ModuleId.Parse("product-catalogue");
        return ModuleManifest.Create(
            id,
            "Product Catalogue",
            ModuleVersion.Parse("1.0.0"),
            Publisher("druchi"),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [new ModuleDependencyDeclaration(id, SemanticVersionRange.Parse("^1.0.0"))],
            Database("product-catalogue"),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            License());
    }

    private static ModuleManifest Manifest(
        string id,
        string version,
        string? name = null,
        ModuleCategory category = ModuleCategory.Foundational,
        string publisher = "druchi",
        string? schema = null) =>
        ModuleManifest.Create(
            ModuleId.Parse(id),
            name ?? id,
            ModuleVersion.Parse(version),
            Publisher(publisher),
            category,
            null,
            Compatibility(),
            [],
            Database(id, schema),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            License());

    private static ModulePublisherDeclaration Publisher(string publisher) =>
        new(PublisherId.Parse(publisher), ModulePublisherClassification.FirstParty, null, null);

    private static ModuleCompatibility Compatibility() =>
        ModuleCompatibility.Create(
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            [new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"))]);

    private static DatabaseOwnershipDeclaration Database(string id, string? schema = null) =>
        DatabaseOwnershipDeclaration.Create(schema ?? id + "-data", [Migration(id)]);

    private static DatabaseMigrationVersion Migration(string id) =>
        DatabaseMigrationVersion.Parse(id switch
        {
            "product-catalogue" => "20261206120000_ProductCatalogueOwnership",
            "inventory" => "20261206120100_InventoryOwnership",
            "purchase" => "20261206120200_PurchaseOwnership",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Test module migration is not defined.")
        });

    private static OfflineCapabilityDeclaration Offline() =>
        new(false, OfflineSyncRequirement.None);

    private static ModuleLicenseDeclaration License() =>
        new(ModuleLicenseModel.Included, null, null, false);
}
