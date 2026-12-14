using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Instances;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Tests;

public class ApplicationInstanceModuleTests
{
    [Fact]
    public void Keeps_independent_selections_and_protects_the_commerce_baseline()
    {
        var registry = Registry();
        RegisterBaseline(registry);
        registry.Register(Module("jobwork", "1.0.0", permissions: true));
        registry.Register(Module("online-ordering", "1.0.0", permissions: true));
        var modules = new ApplicationInstanceModules(registry);
        var north = Instance();
        var south = Instance("dev-commerce-south", "dev-firm-south");
        var northScope = Scope(north, permissions: [ModulePermission.Read, ModulePermission.Create]);
        var southScope = Scope(south, permissions: [ModulePermission.Read, ModulePermission.Create]);
        var count = registry.Count;

        var duplicate = modules.Select(northScope, Application("1.0.0"), Contract("1.0.0"), [ModuleId.Parse("jobwork"), ModuleId.Parse("jobwork")]);
        Assert.Equal(ModuleSelectionErrorCode.InvalidSelection, duplicate.Error);
        Assert.False(modules.Lifecycle.TryGet(north, ModuleId.Parse("product-catalogue"), out _));

        var selected = modules.Select(northScope, Application("1.0.0"), Contract("1.0.0"), [ModuleId.Parse("jobwork")]);
        Assert.Equal(ModuleSelectionStatus.Applied, selected.Status);
        Assert.Equal(
            ["inventory", "jobwork", "product-catalogue", "purchase", "sales"],
            selected.AffectedModules.Select(module => module.Value).OrderBy(value => value, StringComparer.Ordinal));
        Assert.False(Status(modules, northScope, "jobwork").Operational);

        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(northScope, Application("1.0.0"), Contract("1.0.0")).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Select(southScope, Application("1.0.0"), Contract("1.0.0"), [ModuleId.Parse("online-ordering")]).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(southScope, Application("1.0.0"), Contract("1.0.0")).Status);

        var northStatus = modules.GetStatus(northScope);
        var southStatus = modules.GetStatus(southScope);
        Assert.Contains("jobwork", Ids(northStatus));
        Assert.DoesNotContain("online-ordering", Ids(northStatus));
        Assert.Contains("online-ordering", Ids(southStatus));
        Assert.DoesNotContain("jobwork", Ids(southStatus));
        Assert.Equal(ModuleMembership.MandatoryBaseline, Status(modules, northScope, "product-catalogue").Membership);
        Assert.True(Status(modules, northScope, "sales").Operational);
        Assert.True(Status(modules, southScope, "online-ordering").Operational);
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("jobwork"), out _));

        var baseline = modules.Deactivate(northScope, ModuleId.Parse("product-catalogue"));
        Assert.Equal(ModuleSelectionErrorCode.BaselineProtected, baseline.Error);
        Assert.True(Status(modules, northScope, "product-catalogue").Operational);

        var removed = modules.Deactivate(northScope, ModuleId.Parse("jobwork"));
        Assert.True(removed.Succeeded);
        var retained = Status(modules, northScope, "jobwork");
        Assert.False(retained.Selected);
        Assert.False(retained.Operational);
        Assert.True(retained.DataRetained);
        Assert.Equal(ModuleLifecycleState.Deactivated, retained.State);
        Assert.Equal("jobwork-data", retained.SchemaBoundaryId);
        Assert.Equal(["20261206120500_JobworkOwnership"], retained.RecordedMigrations);
        Assert.True(Status(modules, southScope, "online-ordering").Operational);

        var read = modules.Authorize(northScope, ModuleId.Parse("jobwork"), ModulePermission.Read);
        Assert.True(read.Allowed);
        Assert.Equal("historical-read", read.Reason);
        Assert.True(read.DataRetained);
        var create = modules.Authorize(northScope, ModuleId.Parse("jobwork"), ModulePermission.Create);
        Assert.False(create.Allowed);
        Assert.Equal("disabled", create.Reason);
        Assert.Equal(count, registry.Count);
    }

    [Fact]
    public void Rejects_missing_and_incompatible_dependencies_before_installation()
    {
        var registry = Registry();
        RegisterBaseline(registry);
        registry.Register(Module("online-ordering", "1.0.0", Dependency("payments", "^1.0.0")));
        registry.Register(Module("storefront", "1.0.0", Dependency("inventory", "^2.0.0")));
        var modules = new ApplicationInstanceModules(registry);
        var scope = Scope(Instance());

        var missing = modules.Select(scope, Application("1.0.0"), Contract("1.0.0"), [ModuleId.Parse("online-ordering")]);
        Assert.Equal(ModuleSelectionErrorCode.ResolutionFailed, missing.Error);
        Assert.False(modules.Lifecycle.TryGet(scope.Instance, ModuleId.Parse("product-catalogue"), out _));

        var incompatible = modules.Select(scope, Application("1.0.0"), Contract("1.0.0"), [ModuleId.Parse("storefront")]);
        Assert.Equal(ModuleSelectionErrorCode.ResolutionFailed, incompatible.Error);
        Assert.False(modules.Lifecycle.TryGet(scope.Instance, ModuleId.Parse("inventory"), out _));
        Assert.Equal(ModuleSelectionErrorCode.InvalidSelection, modules.Activate(scope, Application("1.0.0"), Contract("1.0.0")).Error);
    }

    [Fact]
    public void Keeps_a_paid_dependency_pending_until_explicit_approval()
    {
        var registry = Registry();
        RegisterBaseline(registry);
        registry.Register(Paid("credit-collections", "1.0.0"));
        registry.Register(Module("jobwork", "1.0.0", Dependency("credit-collections", "^1.0.0"), permissions: true));
        var modules = new ApplicationInstanceModules(registry);
        var scope = Scope(Instance(), permissions: [ModulePermission.Read, ModulePermission.Create]);

        var selected = modules.Select(scope, Application("1.0.0"), Contract("1.0.0"), [ModuleId.Parse("jobwork")]);
        Assert.Equal(ModuleSelectionStatus.PendingApproval, selected.Status);
        Assert.Contains("credit-collections", selected.PendingModules.Select(module => module.Value));
        Assert.False(modules.Lifecycle.TryGet(scope.Instance, ModuleId.Parse("credit-collections"), out _));
        Assert.Equal(ModuleLifecycleState.Installed, Status(modules, scope, "jobwork").State);
        Assert.False(Status(modules, scope, "jobwork").Operational);

        var blocked = modules.Activate(scope, Application("1.0.0"), Contract("1.0.0"));
        Assert.Equal(ModuleSelectionStatus.PendingApproval, blocked.Status);
        Assert.True(Status(modules, scope, "inventory").Operational);
        Assert.False(Status(modules, scope, "jobwork").Operational);
        Assert.False(modules.Lifecycle.TryGet(scope.Instance, ModuleId.Parse("credit-collections"), out _));
        Assert.Equal(ModuleSelectionErrorCode.InvalidSelection, modules.ApprovePaidDependency(scope, Application("1.0.0"), Contract("1.0.0"), ModuleId.Parse("product-catalogue")).Error);

        var approved = modules.ApprovePaidDependency(scope, Application("1.0.0"), Contract("1.0.0"), ModuleId.Parse("credit-collections"));
        Assert.Equal(ModuleSelectionStatus.Applied, approved.Status);
        Assert.Equal(ModuleLifecycleState.Installed, Status(modules, scope, "credit-collections").State);
        Assert.False(Status(modules, scope, "credit-collections").Operational);
        Assert.Empty(modules.GetStatus(scope).PendingApproval);

        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(scope, Application("1.0.0"), Contract("1.0.0")).Status);
        Assert.True(Status(modules, scope, "credit-collections").Operational);
        Assert.True(Status(modules, scope, "jobwork").Operational);

        var dependent = modules.Deactivate(scope, ModuleId.Parse("credit-collections"));
        Assert.Equal(ModuleSelectionErrorCode.DependencyFailed, dependent.Error);
        Assert.True(Status(modules, scope, "credit-collections").Operational);

        Assert.True(modules.Deactivate(scope, ModuleId.Parse("jobwork")).Succeeded);
        var retained = Status(modules, scope, "jobwork");
        Assert.False(retained.Operational);
        Assert.True(retained.DataRetained);
        Assert.Equal(["20261206120500_JobworkOwnership"], retained.RecordedMigrations);
        var read = modules.Authorize(scope, ModuleId.Parse("jobwork"), ModulePermission.Read);
        Assert.Equal("historical-read", read.Reason);
        Assert.True(read.DataRetained);

        Assert.True(modules.Deactivate(scope, ModuleId.Parse("credit-collections")).Succeeded);
        var credit = Status(modules, scope, "credit-collections");
        Assert.Equal(ModuleLifecycleState.Deactivated, credit.State);
        Assert.True(credit.DataRetained);
        Assert.False(credit.Operational);
        Assert.Equal(6, registry.Count);
    }

    [Fact]
    public void Enforces_trusted_entitlements_and_permissions()
    {
        var registry = Registry();
        RegisterBaseline(registry, inventoryRules: true);
        var modules = new ApplicationInstanceModules(registry);
        var instance = Instance();
        var scope = Scope(instance, ["inventory-use"], [ModulePermission.Read, ModulePermission.Create, ModulePermission.Print]);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Select(scope, Application("1.0.0"), Contract("1.0.0"), []).Status);

        var token = Scope(instance, ["inventory-use"], [ModulePermission.Read], token: "browser-token");
        Assert.Equal(ModuleSelectionErrorCode.AuthorizationDenied, modules.Activate(token, Application("1.0.0"), Contract("1.0.0")).Error);
        Assert.False(Status(modules, scope, "inventory").Operational);

        Assert.Equal(ModuleSelectionErrorCode.ConfigurationRequired, modules.Activate(scope, Application("1.0.0"), Contract("1.0.0")).Error);
        Assert.False(Status(modules, scope, "product-catalogue").Operational);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Configure(scope, ModuleId.Parse("inventory"), ["inventory-options"]).Status);

        var missingEntitlement = Scope(instance);
        Assert.Equal(ModuleSelectionErrorCode.EntitlementRequired, modules.Activate(missingEntitlement, Application("1.0.0"), Contract("1.0.0")).Error);
        Assert.False(Status(modules, scope, "inventory").Operational);

        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(scope, Application("1.0.0"), Contract("1.0.0")).Status);
        Assert.True(Status(modules, scope, "sales").Operational);

        var allowed = modules.Authorize(scope, ModuleId.Parse("product-catalogue"), ModulePermission.Create);
        Assert.True(allowed.Allowed);
        Assert.Equal("allowed", allowed.Reason);
        var withoutPermission = Scope(instance, ["inventory-use"], [ModulePermission.Read]);
        var denied = modules.Authorize(withoutPermission, ModuleId.Parse("product-catalogue"), ModulePermission.Create);
        Assert.False(denied.Allowed);
        Assert.Equal("permission-not-granted", denied.Reason);
        var undeclared = modules.Authorize(scope, ModuleId.Parse("product-catalogue"), ModulePermission.Print);
        Assert.Equal("permission-not-declared", undeclared.Reason);
        var menu = modules.Authorize(scope, ModuleId.Parse("product-catalogue"), ModulePermission.VisibleInMenu);
        Assert.Equal("menu-visibility-only", menu.Reason);

        var otherInstance = Scope(instance, ["inventory-use"], [ModulePermission.Read], trustedInstance: "dev-commerce-south");
        var isolated = modules.Authorize(otherInstance, ModuleId.Parse("inventory"), ModulePermission.Read);
        Assert.False(isolated.Allowed);
        Assert.False(isolated.DataRetained);
        Assert.Contains("does not match", isolated.Reason, StringComparison.Ordinal);
        var status = modules.GetStatus(otherInstance);
        Assert.Equal(ModuleSelectionErrorCode.AuthorizationDenied, status.Error);
        Assert.Empty(status.Modules);
    }

    [Fact]
    public void Branches_and_stores_inherit_the_instance_module_set()
    {
        var registry = Registry();
        RegisterBaseline(registry, inventoryRules: true);
        var modules = new ApplicationInstanceModules(registry);
        var scope = Scope(Instance(), ["inventory-use"]);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Select(scope, Application("1.0.0"), Contract("1.0.0"), []).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Configure(scope, ModuleId.Parse("inventory"), ["inventory-options"]).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(scope, Application("1.0.0"), Contract("1.0.0")).Status);

        var branch = ApplicationLocation.Create(ApplicationLocationKind.Branch, "north-counter");
        var store = ApplicationLocation.Create(ApplicationLocationKind.Store, "north-floor");
        Assert.Equal(ModuleSelectionStatus.Applied, modules.ConfigureLocation(scope, branch, ModuleId.Parse("inventory"), ["inventory-counter"]).Status);
        var rejected = modules.ConfigureLocation(scope, branch, ModuleId.Parse("inventory"), ["inventory-counter", "not-declared"]);
        Assert.Equal(ModuleSelectionErrorCode.ConfigurationUndeclared, rejected.Error);

        var instanceStatus = modules.GetStatus(scope);
        var branchStatus = modules.GetStatus(scope, branch);
        var storeStatus = modules.GetStatus(scope, store);
        Assert.False(instanceStatus.Inherited);
        Assert.True(branchStatus.Inherited);
        Assert.Equal(ApplicationLocationKind.Branch, branchStatus.LocationKind);
        Assert.True(storeStatus.Inherited);
        Assert.Equal(Ids(instanceStatus), Ids(branchStatus));
        Assert.Equal(Ids(instanceStatus), Ids(storeStatus));
        Assert.Equal(["inventory-options"], Status(modules, scope, "inventory").InstanceConfigurationIds);
        Assert.Empty(Status(modules, scope, "inventory").LocationConfigurationIds);
        Assert.Equal(["inventory-counter"], modules.GetStatus(scope, branch).Modules.Single(module => module.ModuleId.Value == "inventory").LocationConfigurationIds);
        Assert.Empty(modules.GetStatus(scope, store).Modules.Single(module => module.ModuleId.Value == "inventory").LocationConfigurationIds);
        Assert.True(modules.Lifecycle.TryGet(scope.Instance, ModuleId.Parse("inventory"), out var installation));
        Assert.Equal(["inventory-options"], installation!.ConfiguredIds);
        Assert.Equal(ModuleSelectionErrorCode.BaselineProtected, modules.Deactivate(scope, ModuleId.Parse("sales")).Error);
        Assert.True(Status(modules, scope, "sales").Operational);

        foreach (var method in new[] { "Select", "ApprovePaidDependency", "Activate", "Upgrade", "Deactivate" })
        {
            var parameters = typeof(ApplicationInstanceModules).GetMethod(method)!.GetParameters();
            Assert.DoesNotContain(parameters, parameter => parameter.ParameterType == typeof(ApplicationLocation));
        }
    }

    [Fact]
    public void Upgrades_a_compatible_module_and_rejects_an_unsafe_replacement()
    {
        var registry = Registry();
        RegisterBaseline(registry);
        var modules = new ApplicationInstanceModules(registry);
        var scope = Scope(Instance());
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Select(scope, Application("1.0.0"), Contract("1.0.0"), []).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(scope, Application("1.0.0"), Contract("1.0.0")).Status);

        var incompatible = modules.Upgrade(scope, Application("1.0.0"), Contract("2.0.0"));
        Assert.Equal(ModuleSelectionErrorCode.Incompatible, incompatible.Error);
        Assert.Equal("1.0.0", Status(modules, scope, "inventory").Version);

        registry.Register(Version("inventory", "1.2.0", "20261206120102_InventoryReplacement"));
        var removed = modules.Upgrade(scope, Application("1.0.0"), Contract("1.0.0"));
        Assert.Equal(ModuleSelectionErrorCode.Migration, removed.Error);
        Assert.Equal(["20261206120100_InventoryOwnership"], Status(modules, scope, "inventory").RecordedMigrations);

        registry.Register(Version("inventory", "1.4.0", "20261206120100_InventoryOwnership", "20261206120101_InventoryUpgrade"));
        var upgraded = modules.Upgrade(scope, Application("1.0.0"), Contract("1.0.0"));
        Assert.True(upgraded.Succeeded);
        var inventory = Status(modules, scope, "inventory");
        Assert.Equal("1.4.0", inventory.Version);
        Assert.True(inventory.Operational);
        Assert.True(inventory.DataRetained);
        Assert.Equal(["20261206120100_InventoryOwnership", "20261206120101_InventoryUpgrade"], inventory.RecordedMigrations);
        Assert.Equal("1.0.0", Status(modules, scope, "product-catalogue").Version);
        Assert.True(Status(modules, scope, "product-catalogue").Operational);
    }

    [Fact]
    public void Rejects_a_non_commerce_instance_and_does_not_expose_a_plugin_or_licence_api()
    {
        var registry = Registry();
        RegisterBaseline(registry);
        var modules = new ApplicationInstanceModules(registry);
        var academy = Instance("dev-academy-east", "dev-firm-east", "academy");
        var rejected = modules.Select(Scope(academy), Application("1.0.0"), Contract("1.0.0"), []);
        Assert.Equal(ModuleSelectionErrorCode.NotCommerce, rejected.Error);
        Assert.False(modules.Lifecycle.TryGet(academy, ModuleId.Parse("inventory"), out _));
        Assert.Equal(4, registry.Count);

        var referenced = typeof(ApplicationInstanceModules).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name);
        Assert.Contains("EAOS.Contracts", referenced);
        Assert.DoesNotContain("EAOS.PluginPlatform", referenced);
        foreach (var method in typeof(ApplicationInstanceModules).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            Assert.DoesNotContain("Charge", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Uninstall", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Licence", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("License", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Plugin", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain(method.GetParameters(), parameter => parameter.ParameterType == typeof(PluginId));
        }
    }

    private static InstanceModuleStatus Status(ApplicationInstanceModules modules, ModuleAuthorizationScope scope, string id) =>
        modules.GetStatus(scope).Modules.Single(module => module.ModuleId.Value == id);

    private static string[] Ids(ApplicationInstanceModuleStatus status) =>
        status.Modules.Select(module => module.ModuleId.Value).ToArray();

    private static ModuleRegistry Registry() => new();

    private static void RegisterBaseline(ModuleRegistry registry, bool inventoryRules = false)
    {
        registry.Register(Module("product-catalogue", "1.0.0", permissions: true));
        registry.Register(Module("inventory", "1.0.0", configuration: inventoryRules, entitlement: inventoryRules, permissions: true));
        registry.Register(Module("purchase", "1.0.0"));
        registry.Register(Module("sales", "1.0.0"));
    }

    private static ModuleAuthorizationScope Scope(
        ApplicationInstanceIdentity instance,
        string[]? entitlements = null,
        ModulePermission[]? permissions = null,
        string? token = null,
        string? trustedInstance = null) =>
        ModuleAuthorizationScope.Create(
            instance,
            new TrustedServerContext(instance.TenantId.Value, instance.ApplicationId.Value, trustedInstance ?? instance.Id.Value, "commerce-user"),
            token is null ? null : new ClientSuppliedContext(null, null, token),
            entitlements ?? [],
            permissions ?? []);

    private static ApplicationInstanceIdentity Instance(string id = "dev-commerce-north", string firm = "dev-firm-north", string application = "commerce") =>
        ApplicationInstanceIdentity.Create(
            ApplicationInstanceId.Parse(id),
            TenantId.Parse("dev-tenant"),
            ApplicationId.Parse(application),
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

    private static ModuleManifest Paid(string id, string version) =>
        Create(id, version, [], [], [], [], [DefaultMigration(id)], new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 15.00m, "USD", true));

    private static ModuleManifest Version(string id, string version, params string[] migrations) =>
        Create(id, version, [], [], [], [], migrations, Included());

    private static ModuleManifest Module(
        string id,
        string version,
        ModuleDependencyDeclaration? dependency = null,
        bool configuration = false,
        bool entitlement = false,
        bool permissions = false) =>
        Create(
            id,
            version,
            dependency is null ? [] : [dependency.Value],
            configuration
                ? [new ConfigurationDeclaration("inventory-options", true), new ConfigurationDeclaration("inventory-counter", false)]
                : [],
            entitlement ? [new EntitlementDeclaration("inventory-use", "Inventory use", EntitlementRole.Requires)] : [],
            permissions
                ? [new PermissionDeclaration("record", ModulePermission.Read), new PermissionDeclaration("record", ModulePermission.Create)]
                : [],
            [DefaultMigration(id)],
            Included());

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
        "jobwork" => "20261206120500_JobworkOwnership",
        "online-ordering" => "20261206120600_OnlineOrderingOwnership",
        "storefront" => "20261206120700_StorefrontOwnership",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Test module migration is not defined.")
    };
}
