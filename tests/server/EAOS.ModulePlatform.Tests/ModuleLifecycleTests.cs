using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Tests;

public class ModuleLifecycleTests
{
    [Fact]
    public void Installs_configures_and_activates_from_a_resolved_plan()
    {
        var registry = new ModuleRegistry();
        registry.Register(Plain("inventory", "1.0.0"));
        registry.Register(Catalogue("1.0.0", Dependency("inventory", "^1.0.0")));
        var resolution = Resolve(registry, "product-catalogue");
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();
        var count = registry.Count;

        var installed = lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), resolution);

        Assert.True(installed.Succeeded);
        Assert.Equal(["inventory", "product-catalogue"], installed.AffectedModules.Select(module => module.Value));
        var inventory = Installation(lifecycle, instance, "inventory");
        var catalogue = Installation(lifecycle, instance, "product-catalogue");
        Assert.Equal(ModuleLifecycleState.Installed, inventory.State);
        Assert.Equal(ModuleMembership.OptionalDependency, inventory.Membership);
        Assert.Equal(ModuleMembership.MandatoryBaseline, catalogue.Membership);
        Assert.True(catalogue.DataRetained);
        Assert.False(catalogue.Operational);
        Assert.Equal("product-catalogue-data", catalogue.SchemaBoundaryId);
        Assert.Equal(["20261206120000_ProductCatalogueOwnership"], catalogue.RecordedMigrations);

        var missingConfiguration = lifecycle.Activate(instance, ModuleId.Parse("product-catalogue"), resolution, []);
        Assert.Equal(ModuleLifecycleErrorCode.ConfigurationRequired, missingConfiguration.Error);
        Assert.Contains("catalogue-options", missingConfiguration.Message, StringComparison.Ordinal);

        var undeclared = lifecycle.Configure(instance, ModuleId.Parse("product-catalogue"), ["catalogue-options", "not-declared"]);
        Assert.Equal(ModuleLifecycleErrorCode.ConfigurationUndeclared, undeclared.Error);
        Assert.Empty(Installation(lifecycle, instance, "product-catalogue").ConfiguredIds);

        Assert.True(lifecycle.Configure(instance, ModuleId.Parse("product-catalogue"), ["catalogue-options"]).Succeeded);
        var missingEntitlement = lifecycle.Activate(instance, ModuleId.Parse("product-catalogue"), resolution, []);
        Assert.Equal(ModuleLifecycleErrorCode.EntitlementRequired, missingEntitlement.Error);
        Assert.Contains("catalogue-use", missingEntitlement.Message, StringComparison.Ordinal);

        var dependency = lifecycle.Activate(instance, ModuleId.Parse("product-catalogue"), resolution, ["catalogue-use"]);
        Assert.Equal(ModuleLifecycleErrorCode.DependencyActive, dependency.Error);
        Assert.Contains("inventory", dependency.Message, StringComparison.Ordinal);

        Assert.True(lifecycle.Activate(instance, ModuleId.Parse("inventory"), resolution, []).Succeeded);
        Assert.True(lifecycle.Activate(instance, ModuleId.Parse("product-catalogue"), resolution, ["catalogue-use"]).Succeeded);
        var active = Installation(lifecycle, instance, "product-catalogue");
        Assert.Equal(ModuleLifecycleState.Active, active.State);
        Assert.True(active.Operational);
        Assert.True(active.DataRetained);
        Assert.Equal(["catalogue-use"], active.GrantedEntitlementIds);

        var allowed = lifecycle.Evaluate(instance, ModuleId.Parse("product-catalogue"), ModulePermission.Create, ["catalogue-use"]);
        Assert.True(allowed.Allowed);
        Assert.Equal("allowed", allowed.Reason);
        var revoked = lifecycle.Evaluate(instance, ModuleId.Parse("product-catalogue"), ModulePermission.Create, []);
        Assert.False(revoked.Allowed);
        Assert.Equal("entitlement-required", revoked.Reason);
        var undeclaredPermission = lifecycle.Evaluate(instance, ModuleId.Parse("product-catalogue"), ModulePermission.Print, ["catalogue-use"]);
        Assert.False(undeclaredPermission.Allowed);
        Assert.Equal("permission-not-declared", undeclaredPermission.Reason);

        var baseline = lifecycle.Deactivate(instance, ModuleId.Parse("product-catalogue"));
        Assert.Equal(ModuleLifecycleErrorCode.BaselineProtected, baseline.Error);
        var baselineRemoval = lifecycle.Uninstall(instance, ModuleId.Parse("product-catalogue"));
        Assert.Equal(ModuleLifecycleErrorCode.BaselineProtected, baselineRemoval.Error);
        Assert.Equal(ModuleLifecycleState.Active, Installation(lifecycle, instance, "product-catalogue").State);
        Assert.Equal(count, registry.Count);
    }

    [Fact]
    public void Rejects_a_failed_resolution_and_an_incompatible_plan()
    {
        var registry = new ModuleRegistry();
        registry.Register(Catalogue("1.0.0", Dependency("purchase", "^1.0.0")));
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();
        var failed = Resolve(registry, "product-catalogue");

        var rejected = lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), failed);

        Assert.Equal(ModuleLifecycleErrorCode.ResolutionFailed, rejected.Error);
        Assert.False(lifecycle.TryGet(instance, ModuleId.Parse("product-catalogue"), out _));

        registry.Register(Plain("purchase", "1.0.0"));
        var resolution = Resolve(registry, "product-catalogue");
        var incompatible = lifecycle.Install(instance, Application("1.0.0"), Contract("2.0.0"), resolution);
        Assert.Equal(ModuleLifecycleErrorCode.Incompatible, incompatible.Error);
        Assert.False(lifecycle.TryGet(instance, ModuleId.Parse("purchase"), out _));
    }

    [Fact]
    public void Does_not_install_or_activate_an_unapproved_paid_dependency()
    {
        var registry = new ModuleRegistry();
        registry.Register(Plain("product-catalogue", "1.0.0", Dependency("credit-collections", "^1.0.0")));
        registry.Register(Paid("credit-collections", "1.0.0"));
        var resolution = Resolve(registry, "product-catalogue");
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();

        var installed = lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), resolution);

        Assert.True(installed.Succeeded);
        Assert.Equal(["product-catalogue"], installed.AffectedModules.Select(module => module.Value));
        Assert.Contains("credit-collections", installed.Message, StringComparison.Ordinal);
        Assert.False(lifecycle.TryGet(instance, ModuleId.Parse("credit-collections"), out _));
        var activation = lifecycle.Activate(instance, ModuleId.Parse("product-catalogue"), resolution, []);
        Assert.Equal(ModuleLifecycleErrorCode.ApprovalRequired, activation.Error);
        Assert.Contains("credit-collections", activation.Message, StringComparison.Ordinal);
        Assert.False(Installation(lifecycle, instance, "product-catalogue").Operational);
        Assert.Equal(2, registry.Count);
    }

    [Fact]
    public void Rejects_invalid_transitions_without_changing_state()
    {
        var registry = new ModuleRegistry();
        registry.Register(Plain("inventory", "1.0.0"));
        var resolution = ModuleDependencyResolver.Resolve(registry, [], [ModuleId.Parse("inventory")]);
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();

        Assert.Equal(
            ModuleLifecycleErrorCode.NotInstalled,
            lifecycle.Activate(instance, ModuleId.Parse("inventory"), resolution, []).Error);
        Assert.True(lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), resolution).Succeeded);
        Assert.Equal(
            ModuleLifecycleErrorCode.InvalidTransition,
            lifecycle.Deactivate(instance, ModuleId.Parse("inventory")).Error);
        Assert.True(lifecycle.Activate(instance, ModuleId.Parse("inventory"), resolution, []).Succeeded);
        Assert.Equal(
            ModuleLifecycleErrorCode.InvalidTransition,
            lifecycle.Uninstall(instance, ModuleId.Parse("inventory")).Error);
        Assert.Equal(ModuleLifecycleState.Active, Installation(lifecycle, instance, "inventory").State);

        var again = lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), resolution);
        Assert.Equal(ModuleLifecycleErrorCode.InvalidTransition, again.Error);
        Assert.Equal(ModuleLifecycleState.Active, Installation(lifecycle, instance, "inventory").State);
    }

    [Fact]
    public void Keeps_a_failed_install_from_changing_modules_already_installed()
    {
        var registry = new ModuleRegistry();
        registry.Register(Plain("inventory", "1.0.0"));
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();
        var inventoryPlan = Resolve(registry, "inventory");
        Assert.True(lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), inventoryPlan).Succeeded);

        registry.Register(Plain("product-catalogue", "1.0.0", Dependency("inventory", "^1.0.0")));
        var combined = Resolve(registry, "product-catalogue");
        var rejected = lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), combined);

        Assert.Equal(ModuleLifecycleErrorCode.InvalidTransition, rejected.Error);
        Assert.False(lifecycle.TryGet(instance, ModuleId.Parse("product-catalogue"), out _));
        Assert.Equal(ModuleLifecycleState.Installed, Installation(lifecycle, instance, "inventory").State);
    }

    [Fact]
    public void Deactivation_preserves_data_and_uninstall_respects_active_dependents()
    {
        var registry = new ModuleRegistry();
        registry.Register(Plain("inventory", "1.0.0", permissions: true));
        registry.Register(Plain("sales", "1.0.0", Dependency("inventory", "^1.0.0"), permissions: true));
        var resolution = ModuleDependencyResolver.Resolve(registry, [], [ModuleId.Parse("sales")]);
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();
        Assert.True(lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), resolution).Succeeded);
        Assert.True(lifecycle.Activate(instance, ModuleId.Parse("inventory"), resolution, []).Succeeded);
        Assert.True(lifecycle.Activate(instance, ModuleId.Parse("sales"), resolution, []).Succeeded);

        var blocked = lifecycle.Deactivate(instance, ModuleId.Parse("inventory"));
        Assert.Equal(ModuleLifecycleErrorCode.DependencyActive, blocked.Error);
        Assert.Contains("sales", blocked.Message, StringComparison.Ordinal);
        Assert.Equal(
            ModuleLifecycleErrorCode.DependencyActive,
            lifecycle.Uninstall(instance, ModuleId.Parse("inventory")).Error);

        Assert.True(lifecycle.Deactivate(instance, ModuleId.Parse("sales")).Succeeded);
        var deactivated = lifecycle.Deactivate(instance, ModuleId.Parse("inventory"));
        Assert.True(deactivated.Succeeded);
        var retained = Installation(lifecycle, instance, "inventory");
        Assert.Equal(ModuleLifecycleState.Deactivated, retained.State);
        Assert.False(retained.Operational);
        Assert.True(retained.DataRetained);
        Assert.Equal(["20261206120100_InventoryOwnership"], retained.RecordedMigrations);
        Assert.Equal("inventory-data", retained.SchemaBoundaryId);

        var read = lifecycle.Evaluate(instance, ModuleId.Parse("inventory"), ModulePermission.Read, []);
        Assert.True(read.Allowed);
        Assert.Equal("historical-read", read.Reason);
        Assert.True(read.DataRetained);
        var create = lifecycle.Evaluate(instance, ModuleId.Parse("inventory"), ModulePermission.Create, []);
        Assert.False(create.Allowed);
        Assert.Equal("disabled", create.Reason);

        var removed = lifecycle.Uninstall(instance, ModuleId.Parse("inventory"));
        Assert.True(removed.Succeeded);
        var preserved = Installation(lifecycle, instance, "inventory");
        Assert.Equal(ModuleLifecycleState.Uninstalled, preserved.State);
        Assert.True(preserved.DataRetained);
        Assert.False(preserved.Operational);
        Assert.Equal(["20261206120100_InventoryOwnership"], preserved.RecordedMigrations);
        Assert.Equal("inventory-data", preserved.SchemaBoundaryId);
    }

    [Fact]
    public void Upgrades_a_compatible_version_and_rejects_unsafe_replacements()
    {
        var registry = new ModuleRegistry();
        registry.Register(Version("inventory", "1.0.0", "20261206120100_InventoryOwnership"));
        var lifecycle = new ModuleLifecycle(registry);
        var instance = Instance();
        var initial = Resolve(registry, "inventory");
        Assert.True(lifecycle.Install(instance, Application("1.0.0"), Contract("1.0.0"), initial).Succeeded);
        Assert.True(lifecycle.Activate(instance, ModuleId.Parse("inventory"), initial, []).Succeeded);

        var same = lifecycle.Upgrade(instance, ModuleId.Parse("inventory"), Application("1.0.0"), Contract("1.0.0"), initial);
        Assert.Equal(ModuleLifecycleErrorCode.InvalidTransition, same.Error);

        registry.Register(Version(
            "inventory",
            "1.1.0",
            "20261206120100_InventoryOwnership",
            "20261206120101_InventoryUpgrade"));
        var incompatible = lifecycle.Upgrade(
            instance,
            ModuleId.Parse("inventory"),
            Application("1.0.0"),
            Contract("2.0.0"),
            Resolve(registry, "inventory"));
        Assert.Equal(ModuleLifecycleErrorCode.Incompatible, incompatible.Error);
        Assert.Equal("1.0.0", Installation(lifecycle, instance, "inventory").Version.ToString());

        registry.Register(Version("inventory", "1.2.0", "20261206120102_InventoryReplacement"));
        var removed = lifecycle.Upgrade(
            instance,
            ModuleId.Parse("inventory"),
            Application("1.0.0"),
            Contract("1.0.0"),
            Resolve(registry, "inventory"));
        Assert.Equal(ModuleLifecycleErrorCode.Migration, removed.Error);
        Assert.Equal(["20261206120100_InventoryOwnership"], Installation(lifecycle, instance, "inventory").RecordedMigrations);

        registry.Register(Version(
            "inventory",
            "1.4.0",
            "20261206120100_InventoryOwnership",
            "20261206120101_InventoryUpgrade"));
        var current = Resolve(registry, "inventory");
        Assert.Equal("1.4.0", current.Modules.Single(module => module.Id.Value == "inventory").Version.ToString());
        var upgraded = lifecycle.Upgrade(instance, ModuleId.Parse("inventory"), Application("1.0.0"), Contract("1.0.0"), current);
        Assert.True(upgraded.Succeeded);
        var installation = Installation(lifecycle, instance, "inventory");
        Assert.Equal("1.4.0", installation.Version.ToString());
        Assert.Equal(ModuleLifecycleState.Active, installation.State);
        Assert.True(installation.DataRetained);
        Assert.Equal(
            ["20261206120100_InventoryOwnership", "20261206120101_InventoryUpgrade"],
            installation.RecordedMigrations);
    }

    [Fact]
    public void Isolates_lifecycle_state_by_application_instance()
    {
        var registry = new ModuleRegistry();
        registry.Register(Plain("inventory", "1.0.0"));
        var resolution = Resolve(registry, "inventory");
        var lifecycle = new ModuleLifecycle(registry);
        var north = Instance();
        var south = Instance("dev-commerce-south", "dev-firm-south");

        Assert.True(lifecycle.Install(north, Application("1.0.0"), Contract("1.0.0"), resolution).Succeeded);
        Assert.True(lifecycle.TryGet(north, ModuleId.Parse("inventory"), out _));
        Assert.False(lifecycle.TryGet(south, ModuleId.Parse("inventory"), out _));
        Assert.Equal(
            ModuleLifecycleErrorCode.NotInstalled,
            lifecycle.Activate(south, ModuleId.Parse("inventory"), resolution, []).Error);
    }

    [Fact]
    public void Lifecycle_does_not_charge_execute_migrations_or_depend_on_plugins()
    {
        var referenced = typeof(ModuleLifecycle).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name);
        Assert.Contains("EAOS.Contracts", referenced);
        Assert.DoesNotContain("EAOS.PluginPlatform", referenced);
        foreach (var method in typeof(ModuleLifecycle).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            Assert.DoesNotContain("Charge", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Apply", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Migrate", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Persist", method.Name, StringComparison.Ordinal);
        }
    }

    private static ModuleResolutionResult Resolve(ModuleRegistry registry, params string[] mandatory) =>
        ModuleDependencyResolver.Resolve(
            registry,
            mandatory.Select(ModuleId.Parse).ToArray(),
            []);

    private static ModuleInstallation Installation(ModuleLifecycle lifecycle, ApplicationInstanceIdentity instance, string id)
    {
        Assert.True(lifecycle.TryGet(instance, ModuleId.Parse(id), out var installation));
        return installation!;
    }

    private static ApplicationInstanceIdentity Instance(string id = "dev-commerce-north", string firm = "dev-firm-north") =>
        ApplicationInstanceIdentity.Create(
            ApplicationInstanceId.Parse(id),
            TenantId.Parse("dev-tenant"),
            ApplicationId.Parse("commerce"),
            FirmId.Parse(firm),
            InstanceCode.Parse(id),
            ApplicationInstanceStatus.Active,
            CompositionVersion.Parse("1.0.0"),
            InstanceMetadataVersion.Parse("1.0.0"),
            ConfigurationVersion.Parse("1.0.0"));

    private static ApplicationDefinitionVersion Application(string version) => ApplicationDefinitionVersion.Parse(version);

    private static EaosContractVersion Contract(string version) => EaosContractVersion.Parse(version);

    private static ModuleDependencyDeclaration Dependency(string id, string range) =>
        new(ModuleId.Parse(id), SemanticVersionRange.Parse(range));

    private static ModuleManifest Catalogue(string version, params ModuleDependencyDeclaration[] dependencies) =>
        Create(
            "product-catalogue",
            version,
            dependencies,
            [new ConfigurationDeclaration("catalogue-options", true)],
            [new EntitlementDeclaration("catalogue-use", "Catalogue use", EntitlementRole.Requires)],
            [new PermissionDeclaration("product", ModulePermission.Read), new PermissionDeclaration("product", ModulePermission.Create)],
            ["20261206120000_ProductCatalogueOwnership"],
            Included());

    private static ModuleManifest Plain(
        string id,
        string version,
        ModuleDependencyDeclaration? dependency = null,
        bool permissions = false) =>
        Create(
            id,
            version,
            dependency is null ? [] : [dependency.Value],
            [],
            [],
            permissions
                ? [new PermissionDeclaration("record", ModulePermission.Read), new PermissionDeclaration("record", ModulePermission.Create)]
                : [],
            [DefaultMigration(id)],
            Included());

    private static ModuleManifest Paid(string id, string version) =>
        Create(
            id,
            version,
            [],
            [],
            [],
            [],
            [DefaultMigration(id)],
            new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 15.00m, "USD", true));

    private static ModuleManifest Version(string id, string version, params string[] migrations) =>
        Create(id, version, [], [], [], [], migrations, Included());

    private static ModuleManifest Create(
        string id,
        string version,
        IReadOnlyList<ModuleDependencyDeclaration> dependencies,
        IReadOnlyList<ConfigurationDeclaration> configuration,
        IReadOnlyList<EntitlementDeclaration> entitlements,
        IReadOnlyList<PermissionDeclaration> permissions,
        IReadOnlyList<string> migrations,
        ModuleLicenseDeclaration license) =>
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
            DatabaseOwnershipDeclaration.Create(id + "-data", migrations.Select(DatabaseMigrationVersion.Parse).ToArray()),
            [],
            [],
            permissions,
            entitlements,
            configuration,
            [],
            new OfflineCapabilityDeclaration(false, OfflineSyncRequirement.None),
            license);

    private static ModuleLicenseDeclaration Included() =>
        new(ModuleLicenseModel.Included, null, null, false);

    private static string DefaultMigration(string id) => id switch
    {
        "product-catalogue" => "20261206120000_ProductCatalogueOwnership",
        "inventory" => "20261206120100_InventoryOwnership",
        "purchase" => "20261206120200_PurchaseOwnership",
        "sales" => "20261206120300_SalesOwnership",
        "credit-collections" => "20261206120400_CreditCollectionsOwnership",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Test module migration is not defined.")
    };
}
