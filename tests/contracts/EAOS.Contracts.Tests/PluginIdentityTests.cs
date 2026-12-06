using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Tests;

public class PluginIdentityTests
{
    [Fact]
    public void Accepts_a_valid_plugin_identity()
    {
        var plugin = Catalogue();
        Assert.Equal("product-catalogue", plugin.Id.Value);
        Assert.Equal("product-catalogue", plugin.PluginCode.Value);
        Assert.Equal("Product Catalogue", plugin.Name);
        Assert.Equal("druchi", plugin.Publisher.Value);
        Assert.Equal("1.3.0", plugin.Version.ToString());
        Assert.Equal(typeof(PluginVersion), plugin.Version.GetType());
        Assert.Equal(typeof(EaosContractCompatibility), plugin.ContractCompatibility.GetType());
        Assert.Equal(typeof(MetadataSchemaCompatibility), plugin.MetadataSchemaCompatibility.GetType());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Catalogue")]
    [InlineData("ab")]
    [InlineData("product_catalogue")]
    public void Rejects_invalid_plugin_identity(string value)
    {
        Assert.Throws<ArgumentException>(() => PluginId.Parse(value));
        Assert.Throws<ArgumentException>(() => PluginCode.Parse(value));
        Assert.Throws<ArgumentException>(() => PluginVersion.Parse("1.3"));
        Assert.Throws<ArgumentException>(() => PluginVersion.Parse("01.0.0"));
    }

    [Fact]
    public void Display_name_does_not_change_plugin_identity_or_version()
    {
        var plugin = Catalogue();
        var renamed = plugin.WithName("Catalogue");
        Assert.Equal(plugin.Id, renamed.Id);
        Assert.Equal(plugin.Version, renamed.Version);
        Assert.NotEqual(plugin.Name, renamed.Name);
    }

    [Fact]
    public void Compatibility_uses_version_precedence()
    {
        var plugin = Catalogue();
        Assert.True(string.CompareOrdinal("1.10.0", "1.9.0") < 0);
        Assert.True(plugin.IsCompatibleWith(
            ApplicationId.Parse("commerce"),
            ApplicationDefinitionVersion.Parse("1.10.0"),
            EaosContractVersion.Parse("1.4.2"),
            MetadataSchemaVersion.Parse("1.0.1")));
        Assert.False(plugin.IsCompatibleWith(
            ApplicationId.Parse("commerce"),
            ApplicationDefinitionVersion.Parse("2.0.0"),
            EaosContractVersion.Parse("1.4.2"),
            MetadataSchemaVersion.Parse("1.0.1")));
        Assert.False(plugin.IsCompatibleWith(
            ApplicationId.Parse("academy"),
            ApplicationDefinitionVersion.Parse("1.0.0"),
            EaosContractVersion.Parse("1.0.0"),
            MetadataSchemaVersion.Parse("1.0.0")));
        Assert.False(plugin.IsCompatibleWith(
            ApplicationId.Parse("commerce"),
            ApplicationDefinitionVersion.Parse("1.0.0-rc.1"),
            EaosContractVersion.Parse("1.0.0"),
            MetadataSchemaVersion.Parse("1.0.0")));

        var schema = MetadataSchemaVersion.Parse("1.2.0");
        var definition = MetadataDefinitionVersion.Parse("9.0.0");
        Assert.NotEqual(schema.GetType(), definition.GetType());
        Assert.True(plugin.MetadataSchemaCompatibility.IsSatisfiedBy(schema));
        Assert.Equal("1.3.0", plugin.Version.ToString());
        Assert.NotEqual(plugin.Version.ToString(), schema.ToString());
    }

    [Fact]
    public void Rejects_a_malformed_compatibility_declaration()
    {
        Assert.Throws<ArgumentException>(() => SemanticVersionRange.Parse("1.x"));
        Assert.Throws<ArgumentException>(() => PluginIdentity.Create(
            PluginId.Parse("product-catalogue"),
            PluginCode.Parse("product-catalogue"),
            "Product Catalogue",
            null,
            PublisherId.Parse("druchi"),
            PluginVersion.Parse("1.3.0"),
            [],
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            new MetadataSchemaCompatibility(SemanticVersionRange.Parse("^1.0.0"))));
    }

    [Fact]
    public void Same_plugin_id_can_have_another_version()
    {
        var current = Catalogue();
        var next = PluginIdentity.Create(
            current.Id,
            current.PluginCode,
            "Product Catalogue",
            null,
            current.Publisher,
            PluginVersion.Parse("1.4.0"),
            current.SupportedApplications,
            current.ContractCompatibility,
            current.MetadataSchemaCompatibility);
        PluginIdentityRules.EnsureDistinctDeclarations([current, next]);
        Assert.Equal(current.Id, next.Id);
        Assert.NotEqual(current.Version.ToString(), next.Version.ToString());

        Assert.Throws<ArgumentException>(() => PluginIdentityRules.EnsureDistinctDeclarations([current, current]));
    }

    [Fact]
    public void Duplicate_plugin_versions_ignore_build_metadata()
    {
        var release = Catalogue("1.3.0");
        var samePrecedence = Catalogue("1.3.0+build.9");
        Assert.NotEqual(release.Version.Value, samePrecedence.Version.Value);
        Assert.Equal(0, SemanticVersion.Compare(release.Version.Value, samePrecedence.Version.Value));
        Assert.Throws<ArgumentException>(() => PluginIdentityRules.EnsureDistinctDeclarations([release, samePrecedence]));
        PluginIdentityRules.EnsureDistinctDeclarations([release, Catalogue("1.3.1")]);
    }

    [Fact]
    public void Compatibility_rejects_contract_schema_prerelease_and_duplicate_applications()
    {
        var plugin = Catalogue();
        Assert.False(plugin.IsCompatibleWith(
            ApplicationId.Parse("commerce"),
            ApplicationDefinitionVersion.Parse("1.2.0"),
            EaosContractVersion.Parse("2.0.0"),
            MetadataSchemaVersion.Parse("1.0.0")));
        Assert.False(plugin.IsCompatibleWith(
            ApplicationId.Parse("commerce"),
            ApplicationDefinitionVersion.Parse("1.2.0"),
            EaosContractVersion.Parse("1.4.0"),
            MetadataSchemaVersion.Parse("2.0.0")));
        Assert.True(plugin.IsCompatibleWith(
            ApplicationId.Parse("commerce"),
            ApplicationDefinitionVersion.Parse("1.2.0"),
            EaosContractVersion.Parse("1.4.0"),
            MetadataSchemaVersion.Parse("1.0.0")));
        Assert.False(plugin.ContractCompatibility.IsSatisfiedBy(EaosContractVersion.Parse("1.0.0-rc.1")));
        Assert.False(plugin.MetadataSchemaCompatibility.IsSatisfiedBy(MetadataSchemaVersion.Parse("1.0.0-alpha")));
        Assert.True(plugin.ContractCompatibility.IsSatisfiedBy(EaosContractVersion.Parse("1.0.0")));

        var prereleaseContract = new EaosContractCompatibility(SemanticVersionRange.Parse(">=1.0.0-rc.1 <1.0.0"));
        Assert.True(prereleaseContract.IsSatisfiedBy(EaosContractVersion.Parse("1.0.0-rc.1")));
        Assert.True(prereleaseContract.IsSatisfiedBy(EaosContractVersion.Parse("1.0.0-rc.2")));
        Assert.False(prereleaseContract.IsSatisfiedBy(EaosContractVersion.Parse("1.0.0")));

        Assert.Throws<ArgumentException>(() => PluginIdentity.Create(
            plugin.Id,
            plugin.PluginCode,
            plugin.Name,
            null,
            plugin.Publisher,
            plugin.Version,
            [
                new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0")),
                new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^2.0.0"))
            ],
            plugin.ContractCompatibility,
            plugin.MetadataSchemaCompatibility));

        var large = SemanticVersionRange.Parse("^2147483648.0.0");
        Assert.True(large.IsSatisfiedBy(SemanticVersion.Parse("2147483648.5.0")));
        Assert.False(large.IsSatisfiedBy(SemanticVersion.Parse("2147483649.0.0")));
        var tilde = SemanticVersionRange.Parse("~0.0.2147483648");
        Assert.Equal(SemanticVersion.Parse("0.1.0"), tilde.Constraints[1].Version);
        Assert.True(tilde.IsSatisfiedBy(SemanticVersion.Parse("0.0.2147483648")));
        Assert.True(tilde.IsSatisfiedBy(SemanticVersion.Parse("0.0.2147483649")));
        Assert.False(tilde.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));
    }

    [Fact]
    public void Plugin_version_is_independent_of_the_application_version()
    {
        var plugin = Catalogue();
        var applicationVersion = ApplicationDefinitionVersion.Parse("8.0.0");
        Assert.NotEqual(plugin.Version.GetType(), applicationVersion.GetType());
        Assert.Equal("1.3.0", plugin.Version.ToString());
        Assert.Equal("8.0.0", applicationVersion.ToString());
    }

    private static PluginIdentity Catalogue(string version = "1.3.0") => PluginIdentity.Create(
        PluginId.Parse("product-catalogue"),
        PluginCode.Parse("product-catalogue"),
        "Product Catalogue",
        "Identity reference only",
        PublisherId.Parse("druchi"),
        PluginVersion.Parse(version),
        [
            new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"))
        ],
        new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
        new MetadataSchemaCompatibility(SemanticVersionRange.Parse("^1.0.0")));
}
