using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;

namespace EAOS.Contracts.Tests;

public class ModuleManifestTests
{
    private const string Signature = "sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void Accepts_a_valid_manifest_and_copies_declaration_lists()
    {
        var dependencies = new List<ModuleDependencyDeclaration>
        {
            new(ModuleId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("~0.0.3"))
        };
        var migrations = new List<DatabaseMigrationVersion> { Migration() };
        var apis = new List<PublicApiDeclaration> { new("catalogue-products", "1.2.0") };
        var events = new List<DomainEventDeclaration>
        {
            new("product-changed", "1.0.0", DomainEventParticipation.Published, false),
            new("stock-posted", "1.0.0", DomainEventParticipation.Consumed, true)
        };
        var permissions = new List<PermissionDeclaration>
        {
            new("product", ModulePermission.Read),
            new("product", ModulePermission.Create)
        };
        var entitlements = new List<EntitlementDeclaration>
        {
            new("catalogue-use", "Catalogue use", EntitlementRole.Provides)
        };
        var configuration = new List<ConfigurationDeclaration> { new("catalogue-options", true) };
        var ui = new List<UiDeclaration> { new("catalogue-workspace") };
        var database = DatabaseOwnershipDeclaration.Create("sample-plugin-alpha-data", migrations);

        var manifest = ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.3.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            "Owns catalogue products.",
            Compatibility(),
            dependencies,
            database,
            apis,
            events,
            permissions,
            entitlements,
            configuration,
            ui,
            new OfflineCapabilityDeclaration(true, OfflineSyncRequirement.OnReconnect),
            Included());

        dependencies.Clear();
        migrations.Clear();
        apis.Clear();
        events.Clear();
        permissions.Clear();
        entitlements.Clear();
        configuration.Clear();
        ui.Clear();

        Assert.Equal("EAOS-COM-002", ModuleManifest.SpecificationId);
        Assert.Equal("0.1", ModuleManifest.SpecificationVersion);
        Assert.Equal("sample-plugin-alpha", manifest.Id.Value);
        Assert.IsType<ModuleVersion>(manifest.Version);
        Assert.NotEqual(typeof(PluginVersion), manifest.Version.GetType());
        Assert.NotEqual(typeof(DatabaseMigrationVersion), manifest.Version.GetType());
        Assert.Equal("Sample Plugin Alpha", manifest.Name);
        Assert.Equal("Owns catalogue products.", manifest.Description);
        Assert.Equal(ModuleCategory.Foundational, manifest.Category);
        Assert.Equal("druchi", manifest.Publisher.Publisher.Value);
        Assert.Equal(ModulePublisherClassification.FirstParty, manifest.Publisher.Classification);
        Assert.Null(manifest.Publisher.SignatureReference);
        Assert.Equal("commerce", manifest.Compatibility.Applications[0].ApplicationId.Value);
        Assert.Single(manifest.Dependencies);
        Assert.Equal("sample-plugin-beta", manifest.Dependencies[0].ModuleId.Value);
        Assert.True(manifest.Dependencies[0].VersionRange.IsSatisfiedBy(SemanticVersion.Parse("0.0.9")));
        Assert.False(manifest.Dependencies[0].VersionRange.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));
        Assert.Equal("sample-plugin-alpha-data", manifest.Database.SchemaBoundaryId);
        Assert.Equal("20261206120000_ProductCatalogueOwnership", manifest.Database.Migrations[0].Value);
        Assert.Equal("catalogue-products", manifest.PublicApis[0].ApiId);
        Assert.Equal(SemanticVersion.Parse("1.2.0"), manifest.PublicApis[0].Version);
        Assert.Equal(2, manifest.DomainEvents.Count);
        Assert.False(manifest.DomainEvents[0].IdempotentConsumption);
        Assert.True(manifest.DomainEvents[1].IdempotentConsumption);
        Assert.Equal(ModulePermission.Create, manifest.Permissions[1].Permission);
        Assert.Equal(EntitlementRole.Provides, manifest.Entitlements[0].Role);
        Assert.True(manifest.Configuration[0].Required);
        Assert.Equal("catalogue-workspace", manifest.UiContributions[0].ContributionId);
        Assert.True(manifest.Offline.OperatesOffline);
        Assert.Equal(OfflineSyncRequirement.OnReconnect, manifest.Offline.Synchronization);
        Assert.Equal(ModuleLicenseModel.Included, manifest.License.License);
        Assert.Null(manifest.License.PriceAmount);
        Assert.False(manifest.License.RequiresCustomerApproval);
    }

    [Fact]
    public void Empty_optional_declarations_and_an_empty_description_are_valid()
    {
        var manifest = Manifest(description: null);
        Assert.Equal("", manifest.Description);
        Assert.Empty(manifest.Dependencies);
        Assert.Empty(manifest.PublicApis);
        Assert.Empty(manifest.DomainEvents);
        Assert.Empty(manifest.Permissions);
        Assert.Empty(manifest.Entitlements);
        Assert.Empty(manifest.Configuration);
        Assert.Empty(manifest.UiContributions);
        Assert.False(manifest.Offline.OperatesOffline);
    }

    [Fact]
    public void Accepts_a_certified_priced_subscription_without_activating_it()
    {
        var manifest = Manifest(
            publisher: new ModulePublisherDeclaration(
                PublisherId.Parse("northwind"),
                ModulePublisherClassification.CertifiedThirdParty,
                "eaos-cert-northwind",
                Signature),
            license: new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 25.50m, "USD", true));

        Assert.Equal(Signature, manifest.Publisher.SignatureReference);
        Assert.Equal("eaos-cert-northwind", manifest.Publisher.CertificationId);
        Assert.Equal(25.50m, manifest.License.PriceAmount);
        Assert.Equal("USD", manifest.License.CurrencyCode);
        Assert.True(manifest.License.RequiresCustomerApproval);
        Assert.Null(typeof(ModuleManifest).GetMethod("Activate", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static));
        Assert.Null(typeof(ModuleManifest).GetMethod("Resolve", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static));
        Assert.Null(typeof(ModuleManifest).GetMethod("Install", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static));
    }

    [Fact]
    public void Accepts_a_private_organization_module_without_a_catalogue_price()
    {
        var manifest = Manifest(
            id: "acme-jobwork",
            name: "Acme Jobwork",
            schema: "acme-jobwork-data",
            publisher: new ModulePublisherDeclaration(
                PublisherId.Parse("acme-retail"),
                ModulePublisherClassification.PrivateOrganization,
                null,
                null),
            license: new ModuleLicenseDeclaration(ModuleLicenseModel.PrivateOrganization, null, null, false));

        Assert.Equal(ModulePublisherClassification.PrivateOrganization, manifest.Publisher.Classification);
        Assert.Equal(ModuleLicenseModel.PrivateOrganization, manifest.License.License);
        Assert.Null(manifest.License.PriceAmount);
    }

    [Fact]
    public void Rejects_missing_required_properties_and_null_lists()
    {
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            default,
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            null,
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            default,
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            default,
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            default,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentNullException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            null!,
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentNullException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            null!,
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            default,
            Included()));
        Assert.Throws<ArgumentException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            [],
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            default));
        Assert.Throws<ArgumentNullException>(() => ModuleManifest.Create(
            ModuleId.Parse("sample-plugin-alpha"),
            "Sample Plugin Alpha",
            ModuleVersion.Parse("1.0.0"),
            FirstParty(),
            ModuleCategory.Foundational,
            null,
            Compatibility(),
            null,
            Database(),
            [],
            [],
            [],
            [],
            [],
            [],
            Offline(),
            Included()));
        Assert.Throws<ArgumentNullException>(() => DatabaseOwnershipDeclaration.Create("sample-plugin-alpha-data", null));
        Assert.Throws<ArgumentException>(() => ModuleCompatibility.Create(default, [SupportedApplication()]));
        Assert.Throws<ArgumentException>(() => ModuleCompatibility.Create(
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            []));
    }

    [Fact]
    public void Rejects_malformed_versions_and_accepts_a_prerelease_module_version()
    {
        Assert.Throws<ArgumentException>(() => ModuleVersion.Parse("1.3"));
        Assert.Throws<ArgumentException>(() => ModuleVersion.Parse("01.0.0"));
        Assert.Throws<ArgumentException>(() => ModuleVersion.Parse("v1.0.0"));
        Assert.Throws<ArgumentException>(() => ModuleVersion.Parse(""));
        Assert.Throws<ArgumentException>(() => ModuleVersion.Parse("20261206120000_ProductCatalogueOwnership"));
        Assert.Throws<ArgumentException>(() => new PublicApiDeclaration("catalogue-products", "1.2"));
        Assert.Throws<ArgumentException>(() => new DomainEventDeclaration(
            "product-changed",
            "one",
            DomainEventParticipation.Published,
            false));
        Assert.Throws<ArgumentException>(() => SemanticVersionRange.Parse("1.x"));

        var manifest = Manifest(version: "1.0.0-rc.1");
        Assert.True(manifest.Version.Value.IsPrerelease);
        Assert.Equal(ModuleVersion.Parse("1.0.0-rc.1"), manifest.Version);
    }

    [Fact]
    public void Rejects_duplicate_module_identifiers_and_conflicting_ownership()
    {
        var release = Manifest(version: "1.0.0");
        var samePrecedence = Manifest(version: "1.0.0+build.1");
        var next = Manifest(version: "1.0.1");
        Assert.NotEqual(release.Version.Value, samePrecedence.Version.Value);
        Assert.Equal(0, SemanticVersion.Compare(release.Version.Value, samePrecedence.Version.Value));
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, samePrecedence]));
        ModuleManifestRules.EnsureDistinctDeclarations([release, next]);

        var otherPublisher = Manifest(version: "1.1.0", publisher: new ModulePublisherDeclaration(
            PublisherId.Parse("other-house"),
            ModulePublisherClassification.FirstParty,
            null,
            null));
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, otherPublisher]));

        var otherCategory = Manifest(version: "1.2.0", category: ModuleCategory.Operational);
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, otherCategory]));

        var otherSchema = Manifest(version: "1.3.0", schema: "other-boundary");
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, otherSchema]));

        var sample-plugin-beta = Manifest(
            id: "sample-plugin-beta",
            name: "Sample Plugin Beta",
            schema: "sample-plugin-alpha-data",
            migrations: [Migration("20261206120100_Sample Plugin BetaOwnership")]);
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, sample-plugin-beta]));

        var sharedMigration = Manifest(
            id: "sample-plugin-delta",
            name: "Sample Plugin Delta",
            schema: "sample-plugin-delta-data",
            migrations: [Migration()]);
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, sharedMigration]));

        var separate = Manifest(
            id: "sample-plugin-gamma",
            name: "Sample Plugin Gamma",
            schema: "sample-plugin-gamma-data",
            migrations: [Migration("20261206120200_Sample Plugin GammaOwnership")],
            dependencies: [new ModuleDependencyDeclaration(ModuleId.Parse("missing-module"), SemanticVersionRange.Parse("^1.0.0"))]);
        ModuleManifestRules.EnsureDistinctDeclarations([release, separate]);
        Assert.Throws<ArgumentNullException>(() => ModuleManifestRules.EnsureDistinctDeclarations(null));
        Assert.Throws<ArgumentException>(() => ModuleManifestRules.EnsureDistinctDeclarations([release, null!]));
    }

    [Fact]
    public void Rejects_invalid_dependency_database_api_and_event_declarations()
    {
        Assert.Throws<ArgumentException>(() => ModuleId.Parse("Catalogue"));
        Assert.Throws<ArgumentException>(() => ModuleId.Parse("ab"));
        Assert.Throws<ArgumentException>(() => new ModuleDependencyDeclaration(default, SemanticVersionRange.Parse("^1.0.0")));
        Assert.Throws<ArgumentException>(() => Manifest(dependencies:
        [
            new ModuleDependencyDeclaration(ModuleId.Parse("sample-plugin-alpha"), SemanticVersionRange.Parse("^1.0.0"))
        ]));
        var sample-plugin-beta = new ModuleDependencyDeclaration(ModuleId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^1.0.0"));
        Assert.Throws<ArgumentException>(() => Manifest(dependencies: [sample-plugin-beta, sample-plugin-beta]));
        Assert.Throws<ArgumentException>(() => Manifest(dependencies: [default]));

        Assert.Throws<ArgumentException>(() => DatabaseOwnershipDeclaration.Create("No", []));
        Assert.Throws<ArgumentException>(() => DatabaseOwnershipDeclaration.Create("Server=tcp", []));
        Assert.Throws<ArgumentException>(() => Migration("1.0.0"));
        var migration = Migration();
        Assert.Throws<ArgumentException>(() => DatabaseOwnershipDeclaration.Create("sample-plugin-alpha-data", [migration, migration]));
        Assert.Throws<ArgumentException>(() => DatabaseOwnershipDeclaration.Create("sample-plugin-alpha-data", [default]));

        Assert.Throws<ArgumentException>(() => Manifest(apis: [new PublicApiDeclaration("catalogue-products", "1.0.0"), new PublicApiDeclaration("catalogue-products", "2.0.0")]));
        Assert.Throws<ArgumentException>(() => Manifest(apis: [default]));
        var application = SupportedApplication();
        Assert.Throws<ArgumentException>(() => ModuleCompatibility.Create(
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            [application, application]));

        Assert.Throws<ArgumentException>(() => new DomainEventDeclaration(
            "product-changed",
            "1.0.0",
            DomainEventParticipation.Published,
            true));
        Assert.Throws<ArgumentException>(() => new DomainEventDeclaration(
            "product-changed",
            "1.0.0",
            (DomainEventParticipation)0,
            false));
        var published = new DomainEventDeclaration("product-changed", "1.0.0", DomainEventParticipation.Published, false);
        Assert.Throws<ArgumentException>(() => Manifest(events: [published, published]));
        var consumed = new DomainEventDeclaration("product-changed", "1.0.0", DomainEventParticipation.Consumed, false);
        var manifest = Manifest(events: [published, consumed]);
        Assert.Equal(2, manifest.DomainEvents.Count);
        Assert.Throws<ArgumentException>(() => Manifest(events: [default]));
    }

    [Fact]
    public void Rejects_invalid_permission_entitlement_configuration_and_ui_declarations()
    {
        Assert.False(Enum.IsDefined(typeof(ModulePermission), "View"));
        Assert.False(Enum.IsDefined(typeof(ModulePermission), "CreateSubviews"));
        Assert.False(Enum.IsDefined(typeof(ModulePermission), "GlobalAccess"));
        Assert.Throws<ArgumentException>(() => new PermissionDeclaration("product", (ModulePermission)0));
        Assert.Throws<ArgumentException>(() => new PermissionDeclaration("No", ModulePermission.Read));
        var read = new PermissionDeclaration("product", ModulePermission.Read);
        Assert.Throws<ArgumentException>(() => Manifest(permissions: [read, read]));
        var created = Manifest(permissions: [read, new PermissionDeclaration("product", ModulePermission.Update)]);
        Assert.Equal(2, created.Permissions.Count);
        Assert.Throws<ArgumentException>(() => Manifest(permissions: [default]));

        Assert.Throws<ArgumentException>(() => new EntitlementDeclaration("catalogue-use", "Server=tcp:prod;Password=secret", EntitlementRole.Provides));
        Assert.Throws<ArgumentException>(() => new EntitlementDeclaration("catalogue-use", "Catalogue use", (EntitlementRole)0));
        var provided = new EntitlementDeclaration("catalogue-use", "Catalogue use", EntitlementRole.Provides);
        Assert.Throws<ArgumentException>(() => Manifest(entitlements: [provided, provided]));
        var bothRoles = Manifest(entitlements:
        [
            provided,
            new EntitlementDeclaration("catalogue-use", "Catalogue use", EntitlementRole.Requires)
        ]);
        Assert.Equal(2, bothRoles.Entitlements.Count);

        var option = new ConfigurationDeclaration("catalogue-options", false);
        Assert.Throws<ArgumentException>(() => Manifest(configuration: [option, option]));
        Assert.Throws<ArgumentException>(() => new ConfigurationDeclaration("Password=secret", true));

        var screen = new UiDeclaration("catalogue-workspace");
        Assert.Throws<ArgumentException>(() => Manifest(ui: [screen, screen]));
        Assert.Throws<ArgumentException>(() => Manifest(ui: [default]));
    }

    [Fact]
    public void Rejects_invalid_offline_license_and_publisher_declarations()
    {
        Assert.Throws<ArgumentException>(() => new OfflineCapabilityDeclaration(true, OfflineSyncRequirement.None));
        Assert.Throws<ArgumentException>(() => new OfflineCapabilityDeclaration(false, OfflineSyncRequirement.Continuous));
        Assert.Throws<ArgumentException>(() => new OfflineCapabilityDeclaration(false, (OfflineSyncRequirement)0));
        Assert.Throws<ArgumentException>(() => Manifest(name: "Server=tcp:prod;Password=secret"));
        Assert.Throws<ArgumentException>(() => Manifest(description: "Data Source=prod;Initial Catalog=app"));

        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Included, 10m, "USD", true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 0m, "USD", true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, -1m, "USD", true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 10.555m, "USD", true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 10m, null, true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 10m, "usd", true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 10m, "US", true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, 10m, "USD", false));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, null, "USD", false));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.Included, null, null, true));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration((ModuleLicenseModel)0, null, null, false));
        Assert.Throws<ArgumentException>(() => new ModuleLicenseDeclaration(ModuleLicenseModel.PrivateOrganization, 10m, "USD", true));

        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(default, ModulePublisherClassification.FirstParty, null, null));
        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(PublisherId.Parse("druchi"), (ModulePublisherClassification)0, null, null));
        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(
            PublisherId.Parse("northwind"),
            ModulePublisherClassification.CertifiedThirdParty,
            null,
            Signature));
        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(
            PublisherId.Parse("northwind"),
            ModulePublisherClassification.CertifiedThirdParty,
            "eaos-cert-northwind",
            null));
        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(
            PublisherId.Parse("northwind"),
            ModulePublisherClassification.CertifiedThirdParty,
            "eaos-cert-northwind",
            "sha256:ABCDEF"));
        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(
            PublisherId.Parse("northwind"),
            ModulePublisherClassification.CertifiedThirdParty,
            "eaos-cert-northwind",
            "-----BEGIN PRIVATE KEY-----"));
        Assert.Throws<ArgumentException>(() => new ModulePublisherDeclaration(
            PublisherId.Parse("druchi"),
            ModulePublisherClassification.FirstParty,
            null,
            Signature));
        Assert.Throws<ArgumentException>(() => Manifest(
            publisher: new ModulePublisherDeclaration(
                PublisherId.Parse("acme-retail"),
                ModulePublisherClassification.PrivateOrganization,
                null,
                null),
            license: Included()));
        Assert.Throws<ArgumentException>(() => Manifest(
            license: new ModuleLicenseDeclaration(ModuleLicenseModel.PrivateOrganization, null, null, false)));
    }

    [Fact]
    public void Manifest_does_not_register_resolve_or_expose_authority_material()
    {
        var names = typeof(ModuleManifest).Assembly.GetTypes()
            .Where(type => type.Namespace == "EAOS.Contracts.Modules")
            .Select(type => type.Name)
            .ToHashSet(StringComparer.Ordinal);
        Assert.DoesNotContain("ModuleRegistry", names);
        Assert.DoesNotContain("ModuleDependencyResolver", names);
        Assert.DoesNotContain("ModuleLifecycle", names);

        foreach (var type in new[]
        {
            typeof(ModuleManifest),
            typeof(ModuleDependencyDeclaration),
            typeof(DatabaseOwnershipDeclaration),
            typeof(ModulePublisherDeclaration),
            typeof(ModuleLicenseDeclaration),
            typeof(PublicApiDeclaration),
            typeof(DomainEventDeclaration),
            typeof(PermissionDeclaration),
            typeof(EntitlementDeclaration),
            typeof(OfflineCapabilityDeclaration)
        })
        {
            foreach (var property in type.GetProperties())
                AssertSafeName(property.Name);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                AssertSafeName(method.Name);
        }

        Assert.Null(typeof(ModuleManifest).GetProperty("ConnectionString"));
        Assert.Null(typeof(ModuleManifest).GetProperty("PluginId"));
        Assert.Null(typeof(ModulePublisherDeclaration).GetMethod("Verify", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static));
    }

    private static void AssertSafeName(string name)
    {
        Assert.DoesNotContain("connection", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("credential", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("catalog", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("datasource", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("browser", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("request", name, StringComparison.OrdinalIgnoreCase);
    }

    private static ModuleManifest Manifest(
        string id = "sample-plugin-alpha",
        string version = "1.0.0",
        string name = "Sample Plugin Alpha",
        string? description = "Owns the sample plugin alpha.",
        ModuleCategory category = ModuleCategory.Foundational,
        ModulePublisherDeclaration? publisher = null,
        ModuleLicenseDeclaration? license = null,
        string schema = "sample-plugin-alpha-data",
        IReadOnlyList<DatabaseMigrationVersion>? migrations = null,
        IReadOnlyList<ModuleDependencyDeclaration>? dependencies = null,
        IReadOnlyList<PublicApiDeclaration>? apis = null,
        IReadOnlyList<DomainEventDeclaration>? events = null,
        IReadOnlyList<PermissionDeclaration>? permissions = null,
        IReadOnlyList<EntitlementDeclaration>? entitlements = null,
        IReadOnlyList<ConfigurationDeclaration>? configuration = null,
        IReadOnlyList<UiDeclaration>? ui = null,
        OfflineCapabilityDeclaration? offline = null) =>
        ModuleManifest.Create(
            ModuleId.Parse(id),
            name,
            ModuleVersion.Parse(version),
            publisher ?? FirstParty(),
            category,
            description,
            Compatibility(),
            dependencies ?? [],
            DatabaseOwnershipDeclaration.Create(schema, migrations ?? [Migration()]),
            apis ?? [],
            events ?? [],
            permissions ?? [],
            entitlements ?? [],
            configuration ?? [],
            ui ?? [],
            offline ?? Offline(),
            license ?? Included());

    private static ModulePublisherDeclaration FirstParty() =>
        new(PublisherId.Parse("druchi"), ModulePublisherClassification.FirstParty, null, null);

    private static ModuleLicenseDeclaration Included() =>
        new(ModuleLicenseModel.Included, null, null, false);

    private static DatabaseOwnershipDeclaration Database() =>
        DatabaseOwnershipDeclaration.Create("sample-plugin-alpha-data", [Migration()]);

    private static DatabaseMigrationVersion Migration(string value = "20261206120000_ProductCatalogueOwnership") =>
        DatabaseMigrationVersion.Parse(value);

    private static OfflineCapabilityDeclaration Offline() =>
        new(false, OfflineSyncRequirement.None);

    private static ModuleCompatibility Compatibility() =>
        ModuleCompatibility.Create(
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            [SupportedApplication()]);

    private static SupportedApplicationDeclaration SupportedApplication() =>
        new(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"));
}
