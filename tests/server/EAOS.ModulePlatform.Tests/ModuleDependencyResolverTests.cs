using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Tests;

public class ModuleDependencyResolverTests
{
    [Fact]
    public void Resolves_a_direct_dependency_and_selects_the_highest_compatible_version()
    {
        var registry = Registry(
            Module("inventory", "1.0.0"),
            Module("inventory", "1.4.0"),
            Module("inventory", "2.0.0"),
            Module("product-catalogue", "1.0.0", Dependency("inventory", "^1.0.0")));
        var before = registry.Manifests;

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        Assert.Equal(ModuleResolutionStatus.Resolved, result.Status);
        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.PendingApprovals);
        Assert.Equal(["inventory", "product-catalogue"], Ids(result.InstallationOrder));
        Assert.Equal("1.4.0", VersionOf(result, "inventory"));
        Assert.Equal("1.0.0", VersionOf(result, "product-catalogue"));
        Assert.Equal(ModuleMembership.MandatoryBaseline, ModuleOf(result, "product-catalogue").Membership);
        Assert.Equal(ModuleMembership.OptionalDependency, ModuleOf(result, "inventory").Membership);
        Assert.Equal(["product-catalogue", "inventory"], Ids(ModuleOf(result, "inventory").DependencyPath));
        Assert.Equal("inventory", result.Edges[0].DependencyId.Value);
        Assert.Equal("^1.0.0", result.Edges.Single(edge => edge.DependencyId.Value == "inventory").VersionRange);
        Assert.Equal(before.Select(manifest => manifest.Version.ToString()), registry.Manifests.Select(manifest => manifest.Version.ToString()));
        Assert.Equal(4, registry.Count);
    }

    [Fact]
    public void Selects_an_older_compatible_version_when_the_newest_cannot_resolve()
    {
        var registry = Registry(
            Module("inventory", "1.0.0"),
            Module("product-catalogue", "2.0.0", Dependency("missing-module", "^1.0.0")),
            Module("product-catalogue", "1.0.0", Dependency("inventory", "^1.0.0")));

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        Assert.Equal(ModuleResolutionStatus.Resolved, result.Status);
        Assert.Equal("1.0.0", VersionOf(result, "product-catalogue"));
        Assert.Equal("1.0.0", VersionOf(result, "inventory"));
        Assert.Equal(["inventory", "product-catalogue"], Ids(result.InstallationOrder));
        Assert.DoesNotContain(result.Modules, module => module.Id.Value == "missing-module");
    }

    [Fact]
    public void Resolves_transitive_dependencies_in_prerequisite_order()
    {
        var registry = Registry(
            Module("inventory", "1.0.0"),
            Module("product-catalogue", "1.2.0", Dependency("inventory", "^1.0.0")),
            Module("sales", "1.0.0", Dependency("product-catalogue", "^1.0.0")));

        var result = ModuleDependencyResolver.Resolve(
            registry,
            [ModuleId.Parse("sales")],
            [ModuleId.Parse("inventory")]);

        Assert.Equal(ModuleResolutionStatus.Resolved, result.Status);
        Assert.Equal(["inventory", "product-catalogue", "sales"], Ids(result.InstallationOrder));
        Assert.Equal(ModuleMembership.MandatoryBaseline, ModuleOf(result, "sales").Membership);
        Assert.Equal(ModuleMembership.AlreadySelected, ModuleOf(result, "inventory").Membership);
        Assert.Equal(ModuleMembership.OptionalDependency, ModuleOf(result, "product-catalogue").Membership);
        Assert.Equal(["inventory"], Ids(ModuleOf(result, "inventory").DependencyPath));
        Assert.Equal(["sales", "product-catalogue"], Ids(ModuleOf(result, "product-catalogue").DependencyPath));
        Assert.Equal("1.2.0", VersionOf(result, "product-catalogue"));
    }

    [Fact]
    public void Orders_independent_modules_by_module_id()
    {
        var registry = Registry(Module("product-catalogue", "1.0.0"), Module("inventory", "1.0.0"));

        var result = ModuleDependencyResolver.Resolve(
            registry,
            [ModuleId.Parse("product-catalogue"), ModuleId.Parse("inventory")],
            []);

        Assert.Equal(["inventory", "product-catalogue"], Ids(result.InstallationOrder));
    }

    [Fact]
    public void Reports_a_missing_dependency_without_changing_the_registry()
    {
        var registry = Registry(Module("product-catalogue", "1.0.0", Dependency("purchase", "^1.0.0")));
        var count = registry.Count;

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        Assert.Equal(ModuleResolutionStatus.Failed, result.Status);
        Assert.Empty(result.InstallationOrder);
        Assert.Empty(result.Modules);
        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(ModuleResolutionDiagnosticCode.Missing, diagnostic.Code);
        Assert.Equal("purchase", diagnostic.ModuleId.Value);
        Assert.Contains("purchase", diagnostic.Message, StringComparison.Ordinal);
        Assert.Equal(count, registry.Count);
    }

    [Fact]
    public void Reports_an_incompatible_version_range()
    {
        var registry = Registry(
            Module("inventory", "2.0.0"),
            Module("product-catalogue", "1.0.0", Dependency("inventory", "^1.0.0")));

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(ModuleResolutionDiagnosticCode.Incompatible, diagnostic.Code);
        Assert.Equal("inventory", diagnostic.ModuleId.Value);
        Assert.Equal(["^1.0.0"], diagnostic.Ranges);
        Assert.Contains("^1.0.0", diagnostic.Message, StringComparison.Ordinal);
        Assert.Empty(result.InstallationOrder);
    }

    [Fact]
    public void Reports_a_conflict_when_no_version_satisfies_every_range()
    {
        var registry = Registry(
            Module("inventory", "1.5.0"),
            Module("inventory", "2.1.0"),
            Module("product-catalogue", "1.0.0", Dependency("inventory", "^1.0.0")),
            Module("sales", "1.0.0", Dependency("inventory", "^2.0.0")));

        var result = ModuleDependencyResolver.Resolve(
            registry,
            [ModuleId.Parse("product-catalogue"), ModuleId.Parse("sales")],
            []);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(ModuleResolutionDiagnosticCode.Conflict, diagnostic.Code);
        Assert.Equal("inventory", diagnostic.ModuleId.Value);
        Assert.Equal(["^1.0.0", "^2.0.0"], diagnostic.Ranges);
        Assert.Empty(result.InstallationOrder);
    }

    [Fact]
    public void Reports_a_circular_dependency_path()
    {
        var registry = Registry(
            Module("product-catalogue", "1.0.0", Dependency("inventory", "^1.0.0")),
            Module("inventory", "1.0.0", Dependency("product-catalogue", "^1.0.0")));

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        var diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(ModuleResolutionDiagnosticCode.Cycle, diagnostic.Code);
        Assert.Equal(["inventory", "product-catalogue", "inventory"], Ids(diagnostic.Path));
        Assert.Contains("inventory -> product-catalogue -> inventory", diagnostic.Message, StringComparison.Ordinal);
        Assert.Empty(result.InstallationOrder);
        Assert.Empty(result.PendingApprovals);
    }

    [Fact]
    public void Identifies_a_paid_dependency_as_pending_approval()
    {
        var registry = Registry(
            Module("product-catalogue", "1.0.0", Dependency("credit-collections", "^1.0.0")),
            Paid("credit-collections", "1.0.0", 15.00m, "credit-limit"));
        var snapshots = registry.Manifests.Select(manifest => manifest.Id.Value + "@" + manifest.Version).ToArray();

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        Assert.Equal(ModuleResolutionStatus.PendingApproval, result.Status);
        Assert.Equal(["product-catalogue"], Ids(result.InstallationOrder));
        Assert.True(ModuleOf(result, "product-catalogue").IsAuthorized);
        var pending = Assert.Single(result.PendingApprovals);
        Assert.Equal("credit-collections", pending.ModuleId.Value);
        Assert.Equal("1.0.0", pending.Version.ToString());
        Assert.Equal(15.00m, pending.PriceAmount);
        Assert.Equal("USD", pending.CurrencyCode);
        Assert.Equal(["credit-limit"], pending.RequiredEntitlementIds);
        Assert.Equal(["product-catalogue", "credit-collections"], Ids(pending.DependencyPath));
        Assert.Equal(ModuleAuthorization.PendingCustomerApproval, ModuleOf(result, "credit-collections").Authorization);
        Assert.Equal(snapshots, registry.Manifests.Select(manifest => manifest.Id.Value + "@" + manifest.Version).ToArray());
    }

    [Fact]
    public void Does_not_authorize_modules_reached_only_through_an_unapproved_paid_dependency()
    {
        var registry = Registry(
            Module("product-catalogue", "1.0.0", Dependency("credit-collections", "^1.0.0")),
            Paid("credit-collections", "1.0.0", 15.00m, null, Dependency("jobwork", "^1.0.0")),
            Module("jobwork", "1.0.0"));

        var result = ModuleDependencyResolver.Resolve(registry, [ModuleId.Parse("product-catalogue")], []);

        Assert.Equal(ModuleResolutionStatus.PendingApproval, result.Status);
        Assert.Equal(["product-catalogue"], Ids(result.InstallationOrder));
        Assert.Equal(ModuleAuthorization.BlockedByPendingApproval, ModuleOf(result, "jobwork").Authorization);
        Assert.DoesNotContain(result.PendingApprovals, pending => pending.ModuleId.Value == "jobwork");
        Assert.Equal(["product-catalogue", "credit-collections", "jobwork"], Ids(ModuleOf(result, "jobwork").DependencyPath));
    }

    [Fact]
    public void Keeps_an_explicitly_selected_priced_module_authorized()
    {
        var registry = Registry(Paid("credit-collections", "1.0.0", 15.00m, "credit-limit"));

        var result = ModuleDependencyResolver.Resolve(registry, [], [ModuleId.Parse("credit-collections")]);

        Assert.Equal(ModuleResolutionStatus.Resolved, result.Status);
        Assert.Empty(result.PendingApprovals);
        var selected = ModuleOf(result, "credit-collections");
        Assert.True(selected.IsAuthorized);
        Assert.True(selected.RequiresCustomerApproval);
        Assert.Equal(15.00m, selected.PriceAmount);
        Assert.Equal(ModuleMembership.AlreadySelected, selected.Membership);
        Assert.Equal(["credit-collections"], Ids(result.InstallationOrder));
    }

    [Fact]
    public void Rejects_invalid_resolution_input()
    {
        var registry = Registry(Module("inventory", "1.0.0"));
        Assert.Throws<ArgumentNullException>(() => ModuleDependencyResolver.Resolve(null!, [], []));
        Assert.Throws<ArgumentNullException>(() => ModuleDependencyResolver.Resolve(registry, null!, []));
        Assert.Throws<ArgumentNullException>(() => ModuleDependencyResolver.Resolve(registry, [], null!));
        Assert.Throws<ArgumentException>(() => ModuleDependencyResolver.Resolve(
            registry,
            [ModuleId.Parse("inventory"), ModuleId.Parse("inventory")],
            []));
        Assert.Throws<ArgumentException>(() => ModuleDependencyResolver.Resolve(registry, [default], []));
        Assert.Equal(1, registry.Count);
    }

    [Fact]
    public void Resolution_does_not_activate_register_or_depend_on_plugins()
    {
        var referenced = typeof(ModuleDependencyResolver).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name);
        Assert.Contains("EAOS.Contracts", referenced);
        Assert.DoesNotContain("EAOS.PluginPlatform", referenced);
        foreach (var method in typeof(ModuleDependencyResolver).GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            Assert.DoesNotContain("Activate", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Register", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Install", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Charge", method.Name, StringComparison.Ordinal);
        }
    }

    private static ModuleRegistry Registry(params ModuleManifest[] manifests)
    {
        var registry = new ModuleRegistry();
        foreach (var manifest in manifests)
            registry.Register(manifest);
        return registry;
    }

    private static ModuleManifest Module(string id, string version, params ModuleDependencyDeclaration[] dependencies) =>
        Create(id, version, Included(), dependencies);

    private static ModuleManifest Paid(
        string id,
        string version,
        decimal price,
        string? entitlementId,
        params ModuleDependencyDeclaration[] dependencies) =>
        Create(
            id,
            version,
            new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, price, "USD", true),
            dependencies,
            entitlementId is null
                ? []
                : [new EntitlementDeclaration(entitlementId, "Credit limit", EntitlementRole.Requires)]);

    private static ModuleManifest Create(
        string id,
        string version,
        ModuleLicenseDeclaration license,
        IReadOnlyList<ModuleDependencyDeclaration> dependencies,
        IReadOnlyList<EntitlementDeclaration>? entitlements = null) =>
        ModuleManifest.Create(
            ModuleId.Parse(id),
            id,
            ModuleVersion.Parse(version),
            new ModulePublisherDeclaration(PublisherId.Parse("druchi"), ModulePublisherClassification.FirstParty, null, null),
            ModuleCategory.Foundational,
            null,
            ModuleCompatibility.Create(
                new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
                [new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"))]),
            dependencies,
            DatabaseOwnershipDeclaration.Create(id + "-data", [Migration(id)]),
            [],
            [],
            [],
            entitlements ?? [],
            [],
            [],
            new OfflineCapabilityDeclaration(false, OfflineSyncRequirement.None),
            license);

    private static ModuleLicenseDeclaration Included() =>
        new(ModuleLicenseModel.Included, null, null, false);

    private static ModuleDependencyDeclaration Dependency(string id, string range) =>
        new(ModuleId.Parse(id), SemanticVersionRange.Parse(range));

    private static DatabaseMigrationVersion Migration(string id) =>
        DatabaseMigrationVersion.Parse(id switch
        {
            "product-catalogue" => "20261206120000_ProductCatalogueOwnership",
            "inventory" => "20261206120100_InventoryOwnership",
            "purchase" => "20261206120200_PurchaseOwnership",
            "sales" => "20261206120300_SalesOwnership",
            "credit-collections" => "20261206120400_CreditCollectionsOwnership",
            "jobwork" => "20261206120500_JobworkOwnership",
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Test module migration is not defined.")
        });

    private static ResolvedModule ModuleOf(ModuleResolutionResult result, string id) =>
        result.Modules.Single(module => module.Id.Value == id);

    private static string VersionOf(ModuleResolutionResult result, string id) =>
        ModuleOf(result, id).Version.ToString();

    private static IEnumerable<string> Ids(IEnumerable<ModuleId> moduleIds) =>
        moduleIds.Select(moduleId => moduleId.Value);
}
