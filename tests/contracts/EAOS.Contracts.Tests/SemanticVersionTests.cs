using System.Numerics;
using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Tests;

public class SemanticVersionTests
{
    [Theory]
    [InlineData("0.0.0")]
    [InlineData("1.2.3")]
    [InlineData("1.0.0-alpha")]
    [InlineData("1.0.0-alpha.1")]
    [InlineData("1.0.0-0.3.7")]
    [InlineData("1.0.0-alpha+001")]
    [InlineData("1.0.0+20130313144700")]
    public void Accepts_semantic_versions(string text)
    {
        var version = SemanticVersion.Parse(text);
        Assert.Equal(text, version.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1.0")]
    [InlineData("01.0.0")]
    [InlineData("1.01.0")]
    [InlineData("1.0.01")]
    [InlineData("1.0.0.0")]
    [InlineData("v1.0.0")]
    [InlineData("latest")]
    [InlineData("1.0.0-")]
    [InlineData("1.0.0+")]
    [InlineData("1.0.0-01")]
    [InlineData("1.0.0-alpha..1")]
    [InlineData("20261122054806_InitialAppConfiguration")]
    public void Rejects_invalid_semantic_versions(string text)
    {
        Assert.Throws<ArgumentException>(() => SemanticVersion.Parse(text));
    }

    [Fact]
    public void Precedence_is_numeric_and_not_lexical()
    {
        Assert.True(string.CompareOrdinal("1.10.0", "1.9.0") < 0);
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("1.10.0"), SemanticVersion.Parse("1.9.0")) > 0);

        Assert.True(string.CompareOrdinal("1.0.0-beta.11", "1.0.0-beta.2") < 0);
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("1.0.0-beta.11"), SemanticVersion.Parse("1.0.0-beta.2")) > 0);

        Assert.True(string.CompareOrdinal("1.0.0-alpha", "1.0.0") > 0);
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("1.0.0-alpha"), SemanticVersion.Parse("1.0.0")) < 0);
    }

    [Fact]
    public void Build_metadata_does_not_change_precedence()
    {
        var left = SemanticVersion.Parse("1.0.0+aaa");
        var right = SemanticVersion.Parse("1.0.0+bbb");
        Assert.Equal(0, SemanticVersion.Compare(left, right));
        Assert.NotEqual(left, right);
        Assert.True(SemanticVersionRange.Parse("=1.0.0").IsSatisfiedBy(SemanticVersion.Parse("1.0.0+build.1")));
    }

    [Fact]
    public void Caret_and_tilde_are_structured_bounds()
    {
        var caret = SemanticVersionRange.Parse("^1.2.3");
        Assert.Equal(2, caret.Constraints.Count);
        Assert.Equal(SemanticVersionOperator.GreaterThanOrEqual, caret.Constraints[0].Operator);
        Assert.Equal(SemanticVersionOperator.LessThan, caret.Constraints[1].Operator);
        Assert.Equal(SemanticVersion.Parse("2.0.0"), caret.Constraints[1].Version);
        Assert.True(caret.IsSatisfiedBy(SemanticVersion.Parse("1.10.0")));
        Assert.True(caret.IsSatisfiedBy(SemanticVersion.Parse("1.2.3")));
        Assert.False(caret.IsSatisfiedBy(SemanticVersion.Parse("2.0.0")));
        Assert.False(caret.IsSatisfiedBy(SemanticVersion.Parse("1.2.4-alpha")));
        Assert.False(caret.IsSatisfiedBy(SemanticVersion.Parse("2.0.0-alpha")));

        var zeroMinor = SemanticVersionRange.Parse("^0.2.3");
        Assert.True(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.2.9")));
        Assert.False(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.3.0")));

        var zeroPatch = SemanticVersionRange.Parse("^0.0.3");
        Assert.True(zeroPatch.IsSatisfiedBy(SemanticVersion.Parse("0.0.3")));
        Assert.False(zeroPatch.IsSatisfiedBy(SemanticVersion.Parse("0.0.4")));

        var tilde = SemanticVersionRange.Parse("~1.2.3");
        Assert.True(tilde.IsSatisfiedBy(SemanticVersion.Parse("1.2.9")));
        Assert.False(tilde.IsSatisfiedBy(SemanticVersion.Parse("1.3.0")));

        var tildeZero = SemanticVersionRange.Parse("~0.0.3");
        Assert.Equal(SemanticVersion.Parse("0.1.0"), tildeZero.Constraints[1].Version);
        Assert.True(tildeZero.IsSatisfiedBy(SemanticVersion.Parse("0.0.3")));
        Assert.True(tildeZero.IsSatisfiedBy(SemanticVersion.Parse("0.0.9")));
        Assert.False(tildeZero.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));
    }

    [Fact]
    public void Greater_or_equal_uses_precedence_for_one_point_ten()
    {
        var range = SemanticVersionRange.Parse(">=1.9.0");
        Assert.True(range.IsSatisfiedBy(SemanticVersion.Parse("1.10.0")));
        Assert.False(range.IsSatisfiedBy(SemanticVersion.Parse("1.8.9")));
        Assert.False(range.IsSatisfiedBy(SemanticVersion.Parse("1.9.0-rc.1")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("1.x")]
    [InlineData("^1.2")]
    [InlineData(">=1.0.0 || <2.0.0")]
    [InlineData(">=1.0.0,<2.0.0")]
    public void Rejects_malformed_ranges(string text)
    {
        Assert.Throws<ArgumentException>(() => SemanticVersionRange.Parse(text));
    }

    [Fact]
    public void Version_concepts_are_distinct_types()
    {
        Assert.False(typeof(PluginVersion).IsAssignableFrom(typeof(ApplicationDefinitionVersion)));
        Assert.False(typeof(ApplicationDefinitionVersion).IsAssignableFrom(typeof(PluginVersion)));
        Assert.False(typeof(MetadataSchemaVersion).IsAssignableFrom(typeof(MetadataDefinitionVersion)));
        Assert.False(typeof(InstanceMetadataVersion).IsAssignableFrom(typeof(MetadataSchemaVersion)));
        Assert.False(typeof(CompositionVersion).IsAssignableFrom(typeof(PluginVersion)));
        Assert.False(typeof(ConfigurationVersion).IsAssignableFrom(typeof(CompositionVersion)));
        Assert.False(typeof(EaosContractVersion).IsAssignableFrom(typeof(PluginVersion)));
        Assert.False(typeof(DatabaseMigrationVersion).IsAssignableFrom(typeof(SemanticVersion)));

        Assert.Equal("1.2.3", ApplicationDefinitionVersion.Parse("1.2.3").ToString());
        Assert.Equal("9.8.7", PluginVersion.Parse("9.8.7").ToString());
        Assert.Throws<ArgumentException>(() => ConfigurationVersion.Parse("1"));
        Assert.Throws<ArgumentException>(() => DatabaseMigrationVersion.Parse("1.0.0"));
        Assert.Equal(
            "20261122054806_InitialAppConfiguration",
            DatabaseMigrationVersion.Parse("20261122054806_InitialAppConfiguration").Value);
    }

    [Theory]
    [InlineData("2147483648.0.0")]
    [InlineData("1.2147483648.0")]
    [InlineData("1.0.2147483648")]
    [InlineData("999999999999999999999999.0.0")]
    public void Accepts_core_components_beyond_int32(string text)
    {
        var version = SemanticVersion.Parse(text);
        Assert.Equal(text, version.ToString());
        Assert.IsType<BigInteger>(version.Major);
    }

    [Fact]
    public void Compares_values_that_differ_beyond_int32()
    {
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("2147483648.0.0"), SemanticVersion.Parse("2147483647.0.0")) > 0);
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("1.2147483648.0"), SemanticVersion.Parse("1.2147483647.0")) > 0);
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("1.0.2147483648"), SemanticVersion.Parse("1.0.2147483647")) > 0);
        Assert.True(SemanticVersion.Compare(SemanticVersion.Parse("4294967297.0.0"), SemanticVersion.Parse("4294967296.0.0")) > 0);
        Assert.True(SemanticVersion.Compare(
            SemanticVersion.Parse("999999999999999999999999.0.0"),
            SemanticVersion.Parse("999999999999999999999998.0.0")) > 0);
        Assert.Equal(BigInteger.Parse("2147483648"), SemanticVersion.Parse("2147483648.0.0").Major);
        Assert.Equal(BigInteger.Parse("2147483648"), SemanticVersion.Parse("1.2147483648.0").Minor);
        Assert.Equal(BigInteger.Parse("2147483648"), SemanticVersion.Parse("1.0.2147483648").Patch);
    }

    [Fact]
    public void Prerelease_precedence_applies_to_large_core_components()
    {
        Assert.True(SemanticVersion.Compare(
            SemanticVersion.Parse("2147483648.0.0-alpha"),
            SemanticVersion.Parse("2147483648.0.0")) < 0);
        Assert.True(SemanticVersion.Compare(
            SemanticVersion.Parse("2147483648.0.0-beta.11"),
            SemanticVersion.Parse("2147483648.0.0-beta.2")) > 0);
        Assert.True(string.CompareOrdinal("2147483648.0.0-beta.11", "2147483648.0.0-beta.2") < 0);
    }

    [Fact]
    public void Caret_upper_bound_is_safe_for_large_components()
    {
        var caret = SemanticVersionRange.Parse("^2147483648.1.2");
        Assert.Equal(SemanticVersion.Parse("2147483649.0.0"), caret.Constraints[1].Version);
        Assert.True(caret.IsSatisfiedBy(SemanticVersion.Parse("2147483648.1.2")));
        Assert.True(caret.IsSatisfiedBy(SemanticVersion.Parse("2147483648.9.0")));
        Assert.False(caret.IsSatisfiedBy(SemanticVersion.Parse("2147483649.0.0")));
        Assert.False(caret.IsSatisfiedBy(SemanticVersion.Parse("2147483648.1.3-rc.1")));

        var zeroMinor = SemanticVersionRange.Parse("^0.2147483648.2");
        Assert.Equal(SemanticVersion.Parse("0.2147483649.0"), zeroMinor.Constraints[1].Version);
        Assert.True(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.2147483648.9")));
        Assert.False(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.2147483649.0")));

        var zeroPatch = SemanticVersionRange.Parse("^0.0.2147483648");
        Assert.Equal(SemanticVersion.Parse("0.0.2147483649"), zeroPatch.Constraints[1].Version);
        Assert.True(zeroPatch.IsSatisfiedBy(SemanticVersion.Parse("0.0.2147483648")));
        Assert.False(zeroPatch.IsSatisfiedBy(SemanticVersion.Parse("0.0.2147483649")));
    }

    [Fact]
    public void Tilde_bounds_follow_the_documented_contract()
    {
        var minor = SemanticVersionRange.Parse("~1.2.3");
        Assert.Equal(SemanticVersionOperator.GreaterThanOrEqual, minor.Constraints[0].Operator);
        Assert.Equal(SemanticVersion.Parse("1.2.3"), minor.Constraints[0].Version);
        Assert.Equal(SemanticVersionOperator.LessThan, minor.Constraints[1].Operator);
        Assert.Equal(SemanticVersion.Parse("1.3.0"), minor.Constraints[1].Version);
        Assert.True(minor.IsSatisfiedBy(SemanticVersion.Parse("1.2.3")));
        Assert.True(minor.IsSatisfiedBy(SemanticVersion.Parse("1.2.9")));
        Assert.True(minor.IsSatisfiedBy(SemanticVersion.Parse("1.2.2147483648")));
        Assert.False(minor.IsSatisfiedBy(SemanticVersion.Parse("1.2.2")));
        Assert.False(minor.IsSatisfiedBy(SemanticVersion.Parse("1.3.0")));
        Assert.False(minor.IsSatisfiedBy(SemanticVersion.Parse("1.2.3-rc.1")));

        var zeroMinor = SemanticVersionRange.Parse("~0.2.3");
        Assert.Equal(SemanticVersion.Parse("0.3.0"), zeroMinor.Constraints[1].Version);
        Assert.True(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.2.3")));
        Assert.True(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.2.9")));
        Assert.False(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.2.2")));
        Assert.False(zeroMinor.IsSatisfiedBy(SemanticVersion.Parse("0.3.0")));

        var patch = SemanticVersionRange.Parse("~0.0.3");
        Assert.Equal(SemanticVersionOperator.LessThan, patch.Constraints[1].Operator);
        Assert.Equal(SemanticVersion.Parse("0.1.0"), patch.Constraints[1].Version);
        Assert.True(patch.IsSatisfiedBy(SemanticVersion.Parse("0.0.3")));
        Assert.True(patch.IsSatisfiedBy(SemanticVersion.Parse("0.0.3+build.1")));
        Assert.True(patch.IsSatisfiedBy(SemanticVersion.Parse("0.0.9")));
        Assert.False(patch.IsSatisfiedBy(SemanticVersion.Parse("0.0.2")));
        Assert.False(patch.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));
        Assert.False(patch.IsSatisfiedBy(SemanticVersion.Parse("0.0.3-alpha")));
        Assert.False(patch.IsSatisfiedBy(SemanticVersion.Parse("0.0.9-alpha")));

        var prerelease = SemanticVersionRange.Parse("~0.0.3-alpha");
        Assert.Equal(SemanticVersion.Parse("0.1.0"), prerelease.Constraints[1].Version);
        Assert.True(prerelease.IsSatisfiedBy(SemanticVersion.Parse("0.0.3-alpha")));
        Assert.True(prerelease.IsSatisfiedBy(SemanticVersion.Parse("0.0.3-beta")));
        Assert.True(prerelease.IsSatisfiedBy(SemanticVersion.Parse("0.0.3")));
        Assert.True(prerelease.IsSatisfiedBy(SemanticVersion.Parse("0.0.9")));
        Assert.False(prerelease.IsSatisfiedBy(SemanticVersion.Parse("0.0.2")));
        Assert.False(prerelease.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));

        var large = SemanticVersionRange.Parse("~2147483648.1.2");
        Assert.Equal(SemanticVersion.Parse("2147483648.2.0"), large.Constraints[1].Version);
        Assert.True(large.IsSatisfiedBy(SemanticVersion.Parse("2147483648.1.2147483648")));
        Assert.False(large.IsSatisfiedBy(SemanticVersion.Parse("2147483648.2.0")));

        var largeMinor = SemanticVersionRange.Parse("~2147483648.2147483647.2");
        Assert.Equal(SemanticVersion.Parse("2147483648.2147483648.0"), largeMinor.Constraints[1].Version);
        Assert.True(largeMinor.IsSatisfiedBy(SemanticVersion.Parse("2147483648.2147483647.9")));
        Assert.False(largeMinor.IsSatisfiedBy(SemanticVersion.Parse("2147483648.2147483648.0")));

        var largePatch = SemanticVersionRange.Parse("~0.0.2147483648");
        Assert.Equal(SemanticVersion.Parse("0.1.0"), largePatch.Constraints[1].Version);
        Assert.True(largePatch.IsSatisfiedBy(SemanticVersion.Parse("0.0.2147483648")));
        Assert.True(largePatch.IsSatisfiedBy(SemanticVersion.Parse("0.0.2147483649")));
        Assert.False(largePatch.IsSatisfiedBy(SemanticVersion.Parse("0.1.0")));
    }

    [Theory]
    [InlineData("!=1.2.3")]
    [InlineData("=>1.2.3")]
    [InlineData("~>1.2.3")]
    public void Rejects_invalid_range_operators(string text)
    {
        Assert.Throws<ArgumentException>(() => SemanticVersionRange.Parse(text));
    }

    [Fact]
    public void Inverted_range_matches_no_version()
    {
        var range = SemanticVersionRange.Parse(">2.0.0 <1.0.0");
        Assert.False(range.IsSatisfiedBy(SemanticVersion.Parse("1.5.0")));
        Assert.False(range.IsSatisfiedBy(SemanticVersion.Parse("2.5.0")));
        Assert.False(range.IsSatisfiedBy(SemanticVersion.Parse("0.9.0")));
    }
}
