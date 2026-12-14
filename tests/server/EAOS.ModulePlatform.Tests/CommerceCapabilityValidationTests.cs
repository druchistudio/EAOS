using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Instances;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Tests;

/// <summary>
/// End-to-end validation of the module platform with the five representative Commerce modules.
/// Purchase and Sales are included because the Commerce baseline requires them.
/// </summary>
public class CommerceCapabilityValidationTests
{
    [Fact]
    public void Demonstrates_five_module_selection_approval_inheritance_and_isolation()
    {
        var registry = new ModuleRegistry();
        RegisterValidationModules(registry);
        Assert.Equal(7, registry.Count);
        Assert.Equal("1.0.0", registry.Find(ModuleId.Parse("product-catalogue")).Single().Version.ToString());
        Assert.Equal("1.0.0", registry.Find(ModuleId.Parse("inventory")).Single().Version.ToString());
        Assert.Equal("1.0.0", registry.Find(ModuleId.Parse("credit-collections")).Single().Version.ToString());
        Assert.Equal("1.0.0", registry.Find(ModuleId.Parse("jobwork")).Single().Version.ToString());
        Assert.Equal("1.0.0", registry.Find(ModuleId.Parse("online-ordering")).Single().Version.ToString());
        Assert.Equal(25.00m, registry.Find(ModuleId.Parse("credit-collections")).Single().License.PriceAmount);
        Assert.Equal("USD", registry.Find(ModuleId.Parse("credit-collections")).Single().License.CurrencyCode);

        var modules = new ApplicationInstanceModules(registry);
        var north = Instance("dev-commerce-north", "dev-firm-north");
        var south = Instance("dev-commerce-south", "dev-firm-south");
        var northBaseline = Scope(north, ["catalogue-use"]);
        var northCredit = Scope(north, ["catalogue-use", "credit-use"], [ModulePermission.Read, ModulePermission.Create]);
        var northRead = Scope(north, ["catalogue-use", "credit-use"], [ModulePermission.Read]);
        var southBaseline = Scope(south, ["catalogue-use"]);
        var southCredit = Scope(south, ["catalogue-use", "credit-use"], [ModulePermission.Read, ModulePermission.Create]);

        var northInstalled = modules.Select(northBaseline, Application(), Contract(), []);
        var southInstalled = modules.Select(southBaseline, Application(), Contract(), []);
        Assert.Equal(ModuleSelectionStatus.Applied, northInstalled.Status);
        Assert.Equal(ModuleSelectionStatus.Applied, southInstalled.Status);
        Assert.Equal(
            ["product-catalogue", "inventory", "purchase", "sales"],
            Ids(northInstalled.AffectedModules));
        Assert.Equal(Ids(northInstalled.AffectedModules), Ids(southInstalled.AffectedModules));

        var baseline = ModuleDependencyResolver.Resolve(registry, CommerceModuleBaseline.Modules, []);
        Assert.Equal(ModuleResolutionStatus.Resolved, baseline.Status);
        Assert.Equal(["product-catalogue", "inventory", "purchase", "sales"], Ids(baseline.InstallationOrder));
        Assert.Equal("1.0.0", VersionOf(baseline, "inventory"));
        Assert.Equal(ModuleMembership.MandatoryBaseline, ModuleOf(baseline, "sales").Membership);

        Assert.Equal(ModuleSelectionErrorCode.ConfigurationRequired, modules.Activate(northBaseline, Application(), Contract()).Error);
        Assert.False(Flag(modules, northBaseline, "product-catalogue").Operational);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Configure(northBaseline, ModuleId.Parse("product-catalogue"), ["catalogue-options"]).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Configure(southBaseline, ModuleId.Parse("product-catalogue"), ["catalogue-options"]).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(northBaseline, Application(), Contract()).Status);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(southBaseline, Application(), Contract()).Status);
        Assert.True(Flag(modules, northBaseline, "purchase").Operational);
        Assert.True(Flag(modules, southBaseline, "sales").Operational);

        var creditRequest = modules.Select(northBaseline, Application(), Contract(), [ModuleId.Parse("credit-collections")]);
        Assert.Equal(ModuleSelectionStatus.PendingApproval, creditRequest.Status);
        Assert.Equal(["credit-collections"], Ids(creditRequest.PendingModules));
        Assert.False(modules.Lifecycle.TryGet(north, ModuleId.Parse("credit-collections"), out _));
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("credit-collections"), out _));

        var creditApproved = modules.ApprovePaidDependency(northCredit, Application(), Contract(), ModuleId.Parse("credit-collections"));
        Assert.Equal(ModuleSelectionStatus.Applied, creditApproved.Status);
        Assert.Equal(["credit-collections"], Ids(creditApproved.AffectedModules));
        Assert.Equal(ModuleLifecycleState.Installed, Flag(modules, northCredit, "credit-collections").State);
        Assert.False(Flag(modules, northCredit, "credit-collections").Operational);
        Assert.Equal(ModuleSelectionErrorCode.EntitlementRequired, modules.Activate(northBaseline, Application(), Contract()).Error);
        Assert.False(Flag(modules, northCredit, "credit-collections").Operational);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(northCredit, Application(), Contract()).Status);
        Assert.True(Flag(modules, northCredit, "credit-collections").Operational);
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("credit-collections"), out _));

        var jobworkPlan = ModuleDependencyResolver.Resolve(registry, CommerceModuleBaseline.Modules, [ModuleId.Parse("jobwork"), ModuleId.Parse("credit-collections")]);
        Assert.Equal(ModuleResolutionStatus.Resolved, jobworkPlan.Status);
        Assert.Equal("1.0.0", Edge(jobworkPlan, "jobwork", "inventory").SelectedVersion.ToString());
        Assert.Equal("^1.0.0", Edge(jobworkPlan, "jobwork", "inventory").VersionRange);
        Assert.Equal(ModuleMembership.AlreadySelected, ModuleOf(jobworkPlan, "jobwork").Membership);
        Assert.Equal(ModuleMembership.MandatoryBaseline, ModuleOf(jobworkPlan, "inventory").Membership);
        Assert.Equal(
            ["product-catalogue", "inventory", "jobwork", "purchase", "sales", "credit-collections"],
            Ids(jobworkPlan.InstallationOrder));

        var jobworkSelected = modules.Select(northCredit, Application(), Contract(), [ModuleId.Parse("jobwork")]);
        Assert.Equal(ModuleSelectionStatus.Applied, jobworkSelected.Status);
        Assert.Equal(["jobwork"], Ids(jobworkSelected.AffectedModules));
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(northCredit, Application(), Contract()).Status);
        Assert.True(Flag(modules, northCredit, "jobwork").Operational);
        Assert.Equal("1.0.0", Flag(modules, northCredit, "jobwork").Version);
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("jobwork"), out _));
        var jobworkAllowed = modules.Authorize(northCredit, ModuleId.Parse("jobwork"), ModulePermission.Create);
        Assert.True(jobworkAllowed.Allowed);
        Assert.Equal("allowed", jobworkAllowed.Reason);
        var jobworkDenied = modules.Authorize(northRead, ModuleId.Parse("jobwork"), ModulePermission.Create);
        Assert.False(jobworkDenied.Allowed);
        Assert.Equal("permission-not-granted", jobworkDenied.Reason);

        var orderingPlan = ModuleDependencyResolver.Resolve(registry, CommerceModuleBaseline.Modules, [ModuleId.Parse("online-ordering")]);
        Assert.Equal(ModuleResolutionStatus.PendingApproval, orderingPlan.Status);
        Assert.Equal("online-ordering", ModuleOf(orderingPlan, "online-ordering").Id.Value);
        Assert.Equal(ModuleAuthorization.Authorized, ModuleOf(orderingPlan, "online-ordering").Authorization);
        Assert.Equal(ModuleAuthorization.PendingCustomerApproval, ModuleOf(orderingPlan, "credit-collections").Authorization);
        Assert.Equal(25.00m, orderingPlan.PendingApprovals.Single().PriceAmount);
        Assert.Equal("USD", orderingPlan.PendingApprovals.Single().CurrencyCode);
        Assert.DoesNotContain("credit-collections", Ids(orderingPlan.InstallationOrder));
        Assert.Contains("online-ordering", Ids(orderingPlan.InstallationOrder));

        var orderingSelected = modules.Select(southBaseline, Application(), Contract(), [ModuleId.Parse("online-ordering")]);
        Assert.Equal(ModuleSelectionStatus.PendingApproval, orderingSelected.Status);
        Assert.Equal(["credit-collections"], Ids(orderingSelected.PendingModules));
        Assert.Equal(["online-ordering"], Ids(orderingSelected.AffectedModules));
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("credit-collections"), out _));
        Assert.Equal(ModuleLifecycleState.Installed, Flag(modules, southBaseline, "online-ordering").State);
        var orderingBlocked = modules.Activate(southCredit, Application(), Contract());
        Assert.Equal(ModuleSelectionStatus.PendingApproval, orderingBlocked.Status);
        Assert.False(Flag(modules, southCredit, "online-ordering").Operational);
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("credit-collections"), out _));

        var orderingApproved = modules.ApprovePaidDependency(southCredit, Application(), Contract(), ModuleId.Parse("credit-collections"));
        Assert.Equal(ModuleSelectionStatus.Applied, orderingApproved.Status);
        Assert.Equal(["credit-collections"], Ids(orderingApproved.AffectedModules));
        Assert.False(Flag(modules, southCredit, "credit-collections").Operational);
        Assert.Equal(ModuleSelectionErrorCode.EntitlementRequired, modules.Activate(southBaseline, Application(), Contract()).Error);
        Assert.False(Flag(modules, southCredit, "online-ordering").Operational);
        Assert.Equal(ModuleSelectionStatus.Applied, modules.Activate(southCredit, Application(), Contract()).Status);
        Assert.True(Flag(modules, southCredit, "credit-collections").Operational);
        Assert.True(Flag(modules, southCredit, "online-ordering").Operational);

        Assert.Equal(
            ["product-catalogue", "inventory", "purchase", "sales", "credit-collections", "jobwork"],
            Ids(modules.GetStatus(northCredit).Modules.Select(module => module.ModuleId)));
        Assert.Equal(
            ["product-catalogue", "inventory", "purchase", "sales", "credit-collections", "online-ordering"],
            Ids(modules.GetStatus(southCredit).Modules.Select(module => module.ModuleId)));
        Assert.DoesNotContain("online-ordering", Ids(modules.GetStatus(northCredit).Modules.Select(module => module.ModuleId)));
        Assert.DoesNotContain("jobwork", Ids(modules.GetStatus(southCredit).Modules.Select(module => module.ModuleId)));

        var branch = ApplicationLocation.Create(ApplicationLocationKind.Branch, "north-counter");
        var store = ApplicationLocation.Create(ApplicationLocationKind.Store, "north-floor");
        Assert.Equal(ModuleSelectionStatus.Applied, modules.ConfigureLocation(northCredit, branch, ModuleId.Parse("jobwork"), ["jobwork-wip"]).Status);
        var instanceModules = Ids(modules.GetStatus(northCredit).Modules.Select(module => module.ModuleId));
        Assert.Equal(instanceModules, Ids(modules.GetStatus(northCredit, branch).Modules.Select(module => module.ModuleId)));
        Assert.Equal(instanceModules, Ids(modules.GetStatus(northCredit, store).Modules.Select(module => module.ModuleId)));
        Assert.True(modules.GetStatus(northCredit, branch).Inherited);
        Assert.True(modules.GetStatus(northCredit, store).Inherited);
        Assert.False(modules.GetStatus(northCredit).Inherited);
        Assert.Equal(["jobwork-wip"], LocationConfig(modules, northCredit, branch, "jobwork"));
        Assert.Empty(LocationConfig(modules, northCredit, store, "jobwork"));
        Assert.Empty(Flag(modules, northCredit, "jobwork").LocationConfigurationIds);
        Assert.True(modules.Lifecycle.TryGet(north, ModuleId.Parse("jobwork"), out var jobwork));
        Assert.Empty(jobwork!.ConfiguredIds);

        Assert.Equal(ModuleSelectionErrorCode.BaselineProtected, modules.Deactivate(northCredit, ModuleId.Parse("sales")).Error);
        Assert.True(Flag(modules, northCredit, "sales").Operational);
        Assert.True(modules.Deactivate(northCredit, ModuleId.Parse("jobwork")).Succeeded);
        var retained = Flag(modules, northCredit, "jobwork");
        Assert.False(retained.Selected);
        Assert.False(retained.Operational);
        Assert.True(retained.DataRetained);
        Assert.Equal(ModuleLifecycleState.Deactivated, retained.State);
        Assert.Equal("jobwork-data", retained.SchemaBoundaryId);
        Assert.Equal(["20261206120500_JobworkOwnership"], retained.RecordedMigrations);
        var branchAfter = modules.GetStatus(northCredit, branch).Modules.Single(module => module.ModuleId.Value == "jobwork");
        Assert.False(branchAfter.Operational);
        Assert.True(branchAfter.DataRetained);
        Assert.Equal(["jobwork-wip"], branchAfter.LocationConfigurationIds);
        Assert.True(Flag(modules, southCredit, "online-ordering").Operational);
        Assert.False(modules.Lifecycle.TryGet(south, ModuleId.Parse("jobwork"), out _));

        var allowed = modules.Authorize(northCredit, ModuleId.Parse("jobwork"), ModulePermission.Create);
        Assert.False(allowed.Allowed);
        Assert.Equal("disabled", allowed.Reason);
        var read = modules.Authorize(northRead, ModuleId.Parse("jobwork"), ModulePermission.Read);
        Assert.True(read.Allowed);
        Assert.Equal("historical-read", read.Reason);
        Assert.True(read.DataRetained);
        var catalogueDenied = modules.Authorize(northRead, ModuleId.Parse("product-catalogue"), ModulePermission.Create);
        Assert.False(catalogueDenied.Allowed);
        Assert.Equal("permission-not-granted", catalogueDenied.Reason);
        var catalogue = modules.Authorize(northCredit, ModuleId.Parse("product-catalogue"), ModulePermission.Create);
        Assert.True(catalogue.Allowed);
        Assert.Equal("allowed", catalogue.Reason);

        var token = Scope(north, ["catalogue-use", "credit-use"], [ModulePermission.Read], token: "browser-token");
        Assert.Equal(ModuleSelectionErrorCode.AuthorizationDenied, modules.Select(token, Application(), Contract(), [ModuleId.Parse("jobwork")]).Error);
        Assert.False(Flag(modules, northCredit, "jobwork").Operational);
        var mismatched = Scope(north, ["catalogue-use", "credit-use"], [ModulePermission.Read], trustedInstance: south.Id.Value);
        var isolated = modules.Authorize(mismatched, ModuleId.Parse("inventory"), ModulePermission.Read);
        Assert.False(isolated.Allowed);
        Assert.False(isolated.DataRetained);
        Assert.Equal(7, registry.Count);
    }

    private static InstanceModuleStatus Flag(ApplicationInstanceModules modules, ModuleAuthorizationScope scope, string id) =>
        modules.GetStatus(scope).Modules.Single(module => module.ModuleId.Value == id);

    private static IReadOnlyList<string> LocationConfig(
        ApplicationInstanceModules modules,
        ModuleAuthorizationScope scope,
        ApplicationLocation location,
        string id) =>
        modules.GetStatus(scope, location).Modules.Single(module => module.ModuleId.Value == id).LocationConfigurationIds;

    private static string[] Ids(IEnumerable<ModuleId> ids) => ids.Select(id => id.Value).ToArray();

    private static ResolvedModule ModuleOf(ModuleResolutionResult result, string id) =>
        result.Modules.Single(module => module.Id.Value == id);

    private static string VersionOf(ModuleResolutionResult result, string id) =>
        ModuleOf(result, id).Version.ToString();

    private static ModuleDependencyEdge Edge(ModuleResolutionResult result, string consumer, string dependency) =>
        result.Edges.Single(edge => edge.ConsumerId.Value == consumer && edge.DependencyId.Value == dependency);

    private static void RegisterValidationModules(ModuleRegistry registry)
    {
        registry.Register(Manifest(
            "product-catalogue",
            "Product Catalogue",
            "Mandatory Commerce baseline.",
            ModuleCategory.Foundational,
            [],
            [new ConfigurationDeclaration("catalogue-options", true)],
            [new EntitlementDeclaration("catalogue-use", "Catalogue use", EntitlementRole.Requires)],
            Permissions("product"),
            Included()));
        registry.Register(Manifest(
            "inventory",
            "Inventory",
            "Mandatory Commerce baseline.",
            ModuleCategory.Foundational,
            [Dependency("product-catalogue", "^1.0.0")],
            [],
            [],
            Permissions("stock"),
            Included()));
        registry.Register(Manifest(
            "purchase",
            "Purchase",
            "Mandatory Commerce baseline.",
            ModuleCategory.Foundational,
            [Dependency("inventory", "^1.0.0")],
            [],
            [],
            [],
            Included()));
        registry.Register(Manifest(
            "sales",
            "Sales",
            "Mandatory Commerce baseline.",
            ModuleCategory.Foundational,
            [Dependency("product-catalogue", "^1.0.0"), Dependency("inventory", "^1.0.0")],
            [],
            [],
            Permissions("sale"),
            Included()));
        registry.Register(Manifest(
            "credit-collections",
            "Credit & Collections",
            "Optional cross-industry capability.",
            ModuleCategory.Foundational,
            [Dependency("sales", "^1.0.0")],
            [],
            [new EntitlementDeclaration("credit-use", "Credit use", EntitlementRole.Requires)],
            Permissions("credit"),
            new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 25.00m, "USD", true)));
        registry.Register(Manifest(
            "jobwork",
            "Jobwork",
            "Optional operational capability with work-in-progress tracking.",
            ModuleCategory.Operational,
            [Dependency("inventory", "^1.0.0")],
            [new ConfigurationDeclaration("jobwork-wip", false)],
            [],
            Permissions("job"),
            Included()));
        registry.Register(Manifest(
            "online-ordering",
            "Online Ordering",
            "Optional customer-facing capability.",
            ModuleCategory.Operational,
            [Dependency("sales", "^1.0.0"), Dependency("credit-collections", "^1.0.0")],
            [],
            [],
            Permissions("order"),
            Included()));
    }

    private static IReadOnlyList<PermissionDeclaration> Permissions(string resource) =>
        [new PermissionDeclaration(resource, ModulePermission.Read), new PermissionDeclaration(resource, ModulePermission.Create)];

    private static ModuleAuthorizationScope Scope(
        ApplicationInstanceIdentity instance,
        string[] entitlements,
        ModulePermission[]? permissions = null,
        string? token = null,
        string? trustedInstance = null) =>
        ModuleAuthorizationScope.Create(
            instance,
            new TrustedServerContext(instance.TenantId.Value, instance.ApplicationId.Value, trustedInstance ?? instance.Id.Value, "commerce-user"),
            token is null ? null : new ClientSuppliedContext(null, null, token),
            entitlements,
            permissions ?? [ModulePermission.Read, ModulePermission.Create]);

    private static ApplicationInstanceIdentity Instance(string id, string firm) =>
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

    private static ApplicationDefinitionVersion Application() => ApplicationDefinitionVersion.Parse("1.0.0");

    private static EaosContractVersion Contract() => EaosContractVersion.Parse("1.0.0");

    private static ModuleDependencyDeclaration Dependency(string id, string range) =>
        new(ModuleId.Parse(id), SemanticVersionRange.Parse(range));

    private static ModuleLicenseDeclaration Included() =>
        new(ModuleLicenseModel.Included, null, null, false);

    private static ModuleManifest Manifest(
        string id,
        string name,
        string description,
        ModuleCategory category,
        IReadOnlyList<ModuleDependencyDeclaration> dependencies,
        IReadOnlyList<ConfigurationDeclaration> configuration,
        IReadOnlyList<EntitlementDeclaration> entitlements,
        IReadOnlyList<PermissionDeclaration> permissions,
        ModuleLicenseDeclaration license) =>
        ModuleManifest.Create(
            ModuleId.Parse(id),
            name,
            ModuleVersion.Parse("1.0.0"),
            new ModulePublisherDeclaration(PublisherId.Parse("druchi"), ModulePublisherClassification.FirstParty, null, null),
            category,
            description,
            ModuleCompatibility.Create(
                new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
                [new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"))]),
            dependencies,
            DatabaseOwnershipDeclaration.Create(id + "-data", [DatabaseMigrationVersion.Parse(Migration(id))]),
            [],
            [],
            permissions,
            entitlements,
            configuration,
            [],
            new OfflineCapabilityDeclaration(false, OfflineSyncRequirement.None),
            license);

    private static string Migration(string id) => id switch
    {
        "product-catalogue" => "20261206120000_ProductCatalogueOwnership",
        "inventory" => "20261206120100_InventoryOwnership",
        "purchase" => "20261206120200_PurchaseOwnership",
        "sales" => "20261206120300_SalesOwnership",
        "credit-collections" => "20261206120400_CreditCollectionsOwnership",
        "jobwork" => "20261206120500_JobworkOwnership",
        "online-ordering" => "20261206120600_OnlineOrderingOwnership",
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, "Validation module migration is not defined.")
    };
}
