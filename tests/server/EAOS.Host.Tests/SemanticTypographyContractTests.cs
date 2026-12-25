using System.Text.Json;
using EAOS.Contracts.UserSettings;

namespace EAOS.Host.Tests;

public sealed class SemanticTypographyContractTests
{
    [Fact]
    public void Registry_contains_the_complete_shared_semantic_role_catalogue()
    {
        Assert.Equal(55, TypographyRoleContract.KnownRoleIds.Count);
        Assert.Contains("page-title", TypographyRoleContract.KnownRoleIds);
        Assert.Contains("form-error", TypographyRoleContract.KnownRoleIds);
        Assert.Contains("data-table-cell", TypographyRoleContract.KnownRoleIds);
        Assert.Equal("typography.roles", AppearanceSettingKeys.TypographyRoles);
    }

    [Theory]
    [InlineData(0.6)]
    [InlineData(0.625)]
    [InlineData(1.0)]
    [InlineData(2.125)]
    [InlineData(3.0)]
    public void Accepts_sizes_in_the_supported_range_and_increment(double size)
    {
        Assert.True(TypographyRoleContract.IsValidSize(size));
    }

    [Theory]
    [InlineData(0.575)]
    [InlineData(0.61)]
    [InlineData(3.025)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Rejects_sizes_outside_the_supported_range_or_increment(double size)
    {
        Assert.False(TypographyRoleContract.IsValidSize(size));
    }

    [Theory]
    [InlineData("{\"page-title\":1.25}")]
    [InlineData("{\"page-title\":1.25,\"body\":1.0,\"button-label\":0.875}")]
    [InlineData("{}")]
    public void Accepts_registered_role_overrides(string json)
    {
        using var document = JsonDocument.Parse(json);
        TypographyRoleContract.ValidateOverrides(document.RootElement, TypographyRoleContract.SchemaVersion);
    }

    [Theory]
    [InlineData("{\"unknown-role\":1.0}")]
    [InlineData("{\"page-title\":1.01}")]
    [InlineData("{\"page-title\":3.1}")]
    [InlineData("{\"page-title\":\"large\"}")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Rejects_unknown_roles_invalid_sizes_and_non_object_payloads(string json)
    {
        using var document = JsonDocument.Parse(json);
        Assert.Throws<ArgumentException>(() =>
            TypographyRoleContract.ValidateOverrides(document.RootElement, TypographyRoleContract.SchemaVersion));
    }

    [Fact]
    public void Rejects_unsupported_schema_versions()
    {
        using var document = JsonDocument.Parse("{\"page-title\":1.25}");
        Assert.Throws<ArgumentException>(() => TypographyRoleContract.ValidateOverrides(document.RootElement, 2));
    }
}
