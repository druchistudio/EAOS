using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Tests;

public class ApplicationDefinitionTests
{
    [Fact]
    public void Accepts_a_valid_definition()
    {
        var definition = Commerce();
        Assert.Equal("commerce", definition.Id.Value);
        Assert.Equal("commerce", definition.ApplicationCode.Value);
        Assert.Equal("DruChi Commerce", definition.Name);
        Assert.Equal("1.4.0", definition.Version.ToString());
        Assert.Equal(ApplicationDefinitionStatus.Active, definition.Status);
        Assert.Equal("commerce", definition.MetadataNamespace.Value);
        Assert.Equal("catalogue", definition.SupportedCapabilities[0].Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ab")]
    [InlineData("Commerce")]
    [InlineData("-commerce")]
    [InlineData("commerce_app")]
    public void Rejects_invalid_identity(string value)
    {
        Assert.Throws<ArgumentException>(() => ApplicationId.Parse(value));
        Assert.Throws<ArgumentException>(() => ApplicationCode.Parse(value));
    }

    [Fact]
    public void Rejects_an_incomplete_definition()
    {
        Assert.Throws<ArgumentException>(() => ApplicationDefinition.Create(
            default,
            ApplicationCode.Parse("commerce"),
            "DruChi Commerce",
            null,
            ApplicationDefinitionVersion.Parse("1.0.0"),
            ApplicationDefinitionStatus.Active,
            [],
            [],
            [],
            MetadataNamespace.Parse("commerce")));
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionVersion.Parse("01.2.3"));
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionVersion.Parse("1.2"));
    }

    [Fact]
    public void Display_name_change_keeps_the_application_id()
    {
        var definition = Commerce();
        var renamed = definition.WithName("DruChi Commerce Retail");
        Assert.Equal(definition.Id, renamed.Id);
        Assert.Equal(definition.ApplicationCode, renamed.ApplicationCode);
        Assert.Equal(definition.Version, renamed.Version);
        Assert.Equal("DruChi Commerce Retail", renamed.Name);
        Assert.NotEqual(definition.Name, renamed.Name);
    }

    [Fact]
    public void Mandatory_and_optional_plugins_stay_distinct()
    {
        var definition = Commerce();
        Assert.True(definition.TryGetPluginRequirement(PluginId.Parse("sample-plugin-alpha"), out var mandatory));
        Assert.Equal(PluginRequirement.Mandatory, mandatory);
        Assert.True(definition.TryGetPluginRequirement(PluginId.Parse("payments"), out var optional));
        Assert.Equal(PluginRequirement.Optional, optional);
        Assert.False(definition.TryGetPluginRequirement(PluginId.Parse("manufacturing"), out _));

        Assert.Throws<ArgumentException>(() => ApplicationDefinition.Create(
            definition.Id,
            definition.ApplicationCode,
            definition.Name,
            definition.Description,
            definition.Version,
            definition.Status,
            definition.MandatoryPlugins,
            definition.MandatoryPlugins,
            definition.SupportedCapabilities,
            definition.MetadataNamespace));
    }

    [Fact]
    public void Same_identity_can_have_another_version_but_not_another_code()
    {
        var current = Commerce();
        var next = ApplicationDefinition.Create(
            current.Id,
            current.ApplicationCode,
            "DruChi Commerce",
            null,
            ApplicationDefinitionVersion.Parse("1.5.0"),
            ApplicationDefinitionStatus.Active,
            current.MandatoryPlugins,
            current.OptionalPlugins,
            current.SupportedCapabilities,
            current.MetadataNamespace);
        ApplicationDefinitionRules.EnsureDistinctDeclarations([current, next]);
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionRules.EnsureDistinctDeclarations([current, current]));

        var otherCode = ApplicationDefinition.Create(
            current.Id,
            ApplicationCode.Parse("commerce-pos"),
            current.Name,
            null,
            ApplicationDefinitionVersion.Parse("2.0.0"),
            current.Status,
            [],
            [],
            [],
            current.MetadataNamespace);
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionRules.EnsureDistinctDeclarations([current, otherCode]));

        var otherId = ApplicationDefinition.Create(
            ApplicationId.Parse("academy"),
            current.ApplicationCode,
            "DruChi Academy",
            null,
            ApplicationDefinitionVersion.Parse("1.0.0"),
            current.Status,
            [],
            [],
            [],
            MetadataNamespace.Parse("academy"));
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionRules.EnsureDistinctDeclarations([current, otherId]));
    }

    [Fact]
    public void Duplicate_versions_ignore_build_metadata()
    {
        var release = Commerce("1.4.0");
        var samePrecedence = Commerce("1.4.0+build.1");
        var otherBuild = Commerce("1.4.0+build.2");
        Assert.NotEqual(release.Version.Value, samePrecedence.Version.Value);
        Assert.Equal(0, SemanticVersion.Compare(release.Version.Value, samePrecedence.Version.Value));
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionRules.EnsureDistinctDeclarations([release, samePrecedence]));
        Assert.Throws<ArgumentException>(() => ApplicationDefinitionRules.EnsureDistinctDeclarations([samePrecedence, otherBuild]));
        ApplicationDefinitionRules.EnsureDistinctDeclarations([release, Commerce("1.4.1")]);
    }

    [Fact]
    public void Rejects_connection_material_in_the_name()
    {
        Assert.Throws<ArgumentException>(() => Commerce().WithName("Server=tcp:prod;Password=secret"));
    }

    private static ApplicationDefinition Commerce(string version = "1.4.0") => ApplicationDefinition.Create(
        ApplicationId.Parse("commerce"),
        ApplicationCode.Parse("commerce"),
        "DruChi Commerce",
        "Commerce application definition",
        ApplicationDefinitionVersion.Parse(version),
        ApplicationDefinitionStatus.Active,
        [
            new PluginReference(PluginId.Parse("sample-plugin-alpha"), SemanticVersionRange.Parse("^1.0.0"))
        ],
        [
            new PluginReference(PluginId.Parse("payments"), SemanticVersionRange.Parse(">=1.2.0 <2.0.0"))
        ],
        [CapabilityId.Parse("catalogue")],
        MetadataNamespace.Parse("commerce"));
}
