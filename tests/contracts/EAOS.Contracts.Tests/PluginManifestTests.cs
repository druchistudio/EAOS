using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.Contracts.Tests;

public class PluginManifestTests
{
    [Fact]
    public void Accepts_a_valid_manifest()
    {
        var dependencies = new List<PluginDependencyDeclaration>
        {
            new(PluginId.Parse("inventory"), SemanticVersionRange.Parse("~0.0.3"))
        };
        var manifest = PluginManifest.Create(
            Catalogue(),
            dependencies,
            [CapabilityId.Parse("catalogue-read")],
            [CapabilityId.Parse("inventory-balance")],
            [DatabaseMigrationVersion.Parse("20261122054806_InitialAppConfiguration")]);

        dependencies.Clear();
        Assert.Equal("product-catalogue", manifest.Identity.Id.Value);
        Assert.IsType<PluginVersion>(manifest.Identity.Version);
        Assert.IsType<MetadataSchemaCompatibility>(manifest.Identity.MetadataSchemaCompatibility);
        Assert.NotEqual(typeof(MetadataSchemaVersion), manifest.Identity.Version.GetType());
        Assert.NotEqual(typeof(DatabaseMigrationVersion), manifest.Identity.Version.GetType());
        Assert.Single(manifest.Dependencies);
        Assert.Equal("inventory", manifest.Dependencies[0].PluginId.Value);
        Assert.Equal(SemanticVersion.Parse("0.1.0"), manifest.Dependencies[0].VersionRange.Constraints[1].Version);
        Assert.True(manifest.Dependencies[0].VersionRange.IsSatisfiedBy(SemanticVersion.Parse("0.0.9")));
        Assert.False(manifest.Dependencies[0].VersionRange.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));
        Assert.Equal("catalogue-read", manifest.DeclaredCapabilities[0].Value);
        Assert.Equal("inventory-balance", manifest.RequiredCapabilities[0].Value);
        Assert.Equal("20261122054806_InitialAppConfiguration", manifest.DatabaseRequirements[0].Value);
    }

    [Fact]
    public void Empty_declaration_lists_are_valid()
    {
        var manifest = PluginManifest.Create(Catalogue(), [], [], [], []);
        Assert.Empty(manifest.Dependencies);
        Assert.Empty(manifest.DeclaredCapabilities);
        Assert.Empty(manifest.RequiredCapabilities);
        Assert.Empty(manifest.DatabaseRequirements);
    }

    [Fact]
    public void Rejects_missing_identity_and_declaration_lists()
    {
        var identity = Catalogue();
        Assert.Throws<ArgumentNullException>(() => PluginManifest.Create(null!, [], [], [], []));
        Assert.Throws<ArgumentNullException>(() => PluginManifest.Create(identity, null, [], [], []));
        Assert.Throws<ArgumentNullException>(() => PluginManifest.Create(identity, [], null, [], []));
        Assert.Throws<ArgumentNullException>(() => PluginManifest.Create(identity, [], [], null, []));
        Assert.Throws<ArgumentNullException>(() => PluginManifest.Create(identity, [], [], [], null));
    }

    [Fact]
    public void Rejects_invalid_plugin_identity_and_version()
    {
        Assert.Throws<ArgumentException>(() => PluginId.Parse("Catalogue"));
        Assert.Throws<ArgumentException>(() => PluginVersion.Parse("1.3"));
        Assert.Throws<ArgumentException>(() => PluginVersion.Parse("20261122054806_InitialAppConfiguration"));
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(
            PluginIdentity.Create(
                PluginId.Parse("product-catalogue"),
                PluginCode.Parse("product-catalogue"),
                "Server=tcp:prod;Password=secret",
                null,
                PublisherId.Parse("druchi"),
                PluginVersion.Parse("1.3.0"),
                [Supported("commerce", "^1.0.0")],
                Contract(),
                Schema()),
            [],
            [],
            [],
            []));
    }

    [Fact]
    public void Rejects_an_invalid_metadata_schema_range()
    {
        Assert.Throws<ArgumentException>(() => MetadataSchemaVersion.Parse("1"));
        Assert.Throws<ArgumentException>(() => SemanticVersionRange.Parse("1.x"));
        Assert.NotEqual(typeof(PluginVersion), typeof(MetadataSchemaVersion));
        Assert.NotEqual(typeof(PluginVersion), typeof(MetadataDefinitionVersion));
        var manifest = PluginManifest.Create(Catalogue(), [], [], [], []);
        Assert.False(manifest.Identity.MetadataSchemaCompatibility.IsSatisfiedBy(MetadataSchemaVersion.Parse("2.0.0")));
        Assert.True(manifest.Identity.MetadataSchemaCompatibility.IsSatisfiedBy(MetadataSchemaVersion.Parse("1.4.0")));
    }

    [Fact]
    public void Rejects_invalid_supported_application_declarations()
    {
        Assert.Throws<ArgumentException>(() => ApplicationId.Parse("Commerce"));
        Assert.Throws<ArgumentException>(() => PluginIdentity.Create(
            PluginId.Parse("product-catalogue"),
            PluginCode.Parse("product-catalogue"),
            "Product Catalogue",
            null,
            PublisherId.Parse("druchi"),
            PluginVersion.Parse("1.3.0"),
            [],
            Contract(),
            Schema()));
        Assert.Throws<ArgumentException>(() => PluginIdentity.Create(
            PluginId.Parse("product-catalogue"),
            PluginCode.Parse("product-catalogue"),
            "Product Catalogue",
            null,
            PublisherId.Parse("druchi"),
            PluginVersion.Parse("1.3.0"),
            [Supported("commerce", "^1.0.0"), Supported("commerce", "^2.0.0")],
            Contract(),
            Schema()));
    }

    [Fact]
    public void Rejects_invalid_duplicate_and_self_dependencies()
    {
        var identity = Catalogue();
        Assert.Throws<ArgumentException>(() => new PluginDependencyDeclaration(default, SemanticVersionRange.Parse("^1.0.0")));
        Assert.Throws<ArgumentException>(() => SemanticVersionRange.Parse(">1 <"));
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(
            identity,
            [new PluginDependencyDeclaration(identity.Id, SemanticVersionRange.Parse("^1.0.0"))],
            [],
            [],
            []));
        var inventory = new PluginDependencyDeclaration(PluginId.Parse("inventory"), SemanticVersionRange.Parse("^1.0.0"));
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(identity, [inventory, inventory], [], [], []));
    }

    [Fact]
    public void Rejects_invalid_and_duplicate_capabilities()
    {
        var identity = Catalogue();
        Assert.Throws<ArgumentException>(() => CapabilityId.Parse("No"));
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(
            identity,
            [],
            [default],
            [],
            []));
        var capability = CapabilityId.Parse("catalogue-read");
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(identity, [], [capability, capability], [], []));
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(identity, [], [], [capability, capability], []));

        var manifest = PluginManifest.Create(identity, [], [capability], [capability], []);
        Assert.Equal(capability, manifest.DeclaredCapabilities[0]);
        Assert.Equal(capability, manifest.RequiredCapabilities[0]);
    }

    [Fact]
    public void Rejects_invalid_and_duplicate_database_requirements()
    {
        var identity = Catalogue();
        Assert.Throws<ArgumentException>(() => DatabaseMigrationVersion.Parse("1.0.0"));
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(identity, [], [], [], [default]));
        var migration = DatabaseMigrationVersion.Parse("20261122054806_InitialAppConfiguration");
        Assert.Throws<ArgumentException>(() => PluginManifest.Create(identity, [], [], [], [migration, migration]));
    }

    [Fact]
    public void Duplicate_manifest_identity_uses_semantic_precedence()
    {
        var release = PluginManifest.Create(Catalogue("1.0.0"), [], [], [], []);
        var samePrecedence = PluginManifest.Create(Catalogue("1.0.0+build.1"), [], [], [], []);
        var next = PluginManifest.Create(Catalogue("1.0.1"), [], [], [], []);
        Assert.NotEqual(release.Identity.Version.Value, samePrecedence.Identity.Version.Value);
        Assert.Throws<ArgumentException>(() => PluginManifestRules.EnsureDistinctDeclarations([release, samePrecedence]));
        PluginManifestRules.EnsureDistinctDeclarations([release, next]);
        Assert.Throws<ArgumentNullException>(() => PluginManifestRules.EnsureDistinctDeclarations(null));
        Assert.Throws<ArgumentException>(() => PluginManifestRules.EnsureDistinctDeclarations([release, null!]));
    }

    [Fact]
    public void Manifest_exposes_no_secret_connection_or_browser_authority()
    {
        foreach (var type in new[]
        {
            typeof(PluginManifest),
            typeof(PluginDependencyDeclaration),
            typeof(PluginIdentity)
        })
        {
            foreach (var property in type.GetProperties())
                AssertSafeName(property.Name);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                AssertSafeName(method.Name);
        }

        Assert.Null(typeof(PluginManifest).GetProperty("ConnectionString"));
        Assert.Null(typeof(PluginManifest).GetProperty("Secret"));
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

    private static PluginIdentity Catalogue(string version = "1.3.0") => PluginIdentity.Create(
        PluginId.Parse("product-catalogue"),
        PluginCode.Parse("product-catalogue"),
        "Product Catalogue",
        "Manifest reference only",
        PublisherId.Parse("druchi"),
        PluginVersion.Parse(version),
        [Supported("commerce", "^1.0.0")],
        Contract(),
        Schema());

    private static SupportedApplicationDeclaration Supported(string applicationId, string range) =>
        new(ApplicationId.Parse(applicationId), SemanticVersionRange.Parse(range));

    private static EaosContractCompatibility Contract() =>
        new(SemanticVersionRange.Parse("^1.0.0"));

    private static MetadataSchemaCompatibility Schema() =>
        new(SemanticVersionRange.Parse("^1.0.0"));
}
