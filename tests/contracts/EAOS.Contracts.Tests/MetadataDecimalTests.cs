using System.Globalization;
using System.Numerics;
using System.Reflection;
using EAOS.Contracts.Metadata;
using Xunit.Abstractions;

namespace EAOS.Contracts.Tests;

public class MetadataDecimalTests
{
    private readonly ITestOutputHelper _output;

    public MetadataDecimalTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Demonstrates_a_38_digit_value_and_sql_conversion()
    {
        const string literal = "12345678901234567890123456789012345678";
        var value = MetadataDecimal.Parse(literal);

        Assert.Equal(38, value.Precision);
        Assert.Equal(0, value.Scale);
        Assert.Equal(BigInteger.Parse(literal, CultureInfo.InvariantCulture), value.Coefficient);
        Assert.Throws<OverflowException>(() => decimal.Parse(literal, CultureInfo.InvariantCulture));

        var sql = value.ToSqlDecimal(38, 0);
        Assert.Equal(38, sql.Precision);
        Assert.Equal(0, sql.Scale);
        Assert.Equal(value.Coefficient, sql.Coefficient);
        Assert.Throws<ArgumentOutOfRangeException>(() => value.ToSqlDecimal(37, 0));

        _output.WriteLine(
            $"value={value}; coefficient={value.Coefficient}; scale={value.Scale}; sql(decimal({sql.Precision},{sql.Scale}))={sql.Coefficient}");
    }

    [Fact]
    public void Preserves_negative_zero_and_trailing_zero_scale()
    {
        var negative = MetadataDecimal.Parse("-1.50");
        var reduced = MetadataDecimal.Parse("-1.5");
        var zero = MetadataDecimal.Parse("0.00");

        Assert.Equal(-150, (int)negative.Coefficient);
        Assert.Equal(2, negative.Scale);
        Assert.Equal(negative, reduced);
        Assert.Equal(negative.GetHashCode(), reduced.GetHashCode());
        Assert.Equal("-1.50", negative.ToString());
        Assert.Equal(MetadataDecimal.Zero, zero);
        Assert.Equal(0, zero.Coefficient);
        Assert.Equal(2, zero.Scale);
        Assert.True(MetadataDecimal.Parse("-2") < negative);
        Assert.True(negative < MetadataDecimal.Zero);
        Assert.True(MetadataDecimal.Parse("1") > MetadataDecimal.Zero);
    }

    [Fact]
    public void Sql_conversion_rejects_rounding_and_accepts_exact_boundaries()
    {
        var value = MetadataDecimal.FromUnscaled(125, 2);
        var widened = value.ToSqlDecimal(5, 2);
        var exactScaleReduction = MetadataDecimal.Parse("15.00").ToSqlDecimal(2, 0);

        Assert.Equal(125, (int)widened.Coefficient);
        Assert.Equal(2, widened.Scale);
        Assert.Equal(15, (int)exactScaleReduction.Coefficient);
        Assert.Equal(0, exactScaleReduction.Scale);
        Assert.Throws<ArgumentOutOfRangeException>(() => value.ToSqlDecimal(3, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => value.ToSqlDecimal(2, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.FromSqlDecimal(2, 2, 125));
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.FromSqlDecimal(39, 0, BigInteger.One));
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.FromSqlDecimal(4, 5, BigInteger.One));
    }

    [Fact]
    public void Rejects_precision_above_38_and_does_not_convert_through_system_decimal()
    {
        var tooWide = BigInteger.Parse("1" + new string('0', 38), CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.FromUnscaled(tooWide, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.Parse("1." + new string('2', 38)));
        Assert.Throws<ArgumentException>(() => MetadataDecimal.Parse("1e2"));

        var casts = typeof(MetadataDecimal).GetMethods(BindingFlags.Public | BindingFlags.Static);
        Assert.DoesNotContain(casts, method => method.Name is "op_Implicit" or "op_Explicit");
    }

    [Theory]
    [InlineData(1, 0, MetadataRoundingPolicy.ToEven)]
    [InlineData(38, 38, MetadataRoundingPolicy.AwayFromZero)]
    [InlineData(10, 4, MetadataRoundingPolicy.TowardZero)]
    [InlineData(18, 0, MetadataRoundingPolicy.TowardPositiveInfinity)]
    [InlineData(12, 12, MetadataRoundingPolicy.TowardNegativeInfinity)]
    public void Accepts_explicit_decimal_declarations(int precision, int scale, MetadataRoundingPolicy policy)
    {
        var declaration = DecimalFieldDeclaration.Create(precision, scale, policy);
        Assert.Equal(precision, declaration.Precision);
        Assert.Equal(scale, declaration.Scale);
        Assert.Equal(policy, declaration.RoundingPolicy);
    }

    [Fact]
    public void Currency_scale_is_not_defaulted_and_invalid_declarations_are_rejected()
    {
        var currency = DecimalFieldDeclaration.Create(12, 4, MetadataRoundingPolicy.ToEven);
        var whole = DecimalFieldDeclaration.Create(12, 0, MetadataRoundingPolicy.ToEven);
        Assert.Equal(4, currency.Scale);
        Assert.NotEqual(currency.Scale, whole.Scale);
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalFieldDeclaration.Create(0, 0, MetadataRoundingPolicy.ToEven));
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalFieldDeclaration.Create(39, 2, MetadataRoundingPolicy.ToEven));
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalFieldDeclaration.Create(10, 11, MetadataRoundingPolicy.ToEven));
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalFieldDeclaration.Create(10, 2, (MetadataRoundingPolicy)99));
    }

    [Fact]
    public void Financial_values_require_decimal_and_reject_float_and_double()
    {
        FinancialValueRules.RequireDecimal(MetadataFieldType.Decimal);
        Assert.Throws<ArgumentException>(() => FinancialValueRules.RequireDecimal(MetadataFieldType.Float));
        Assert.Throws<ArgumentException>(() => FinancialValueRules.RequireDecimal(MetadataFieldType.Double));
        Assert.Throws<ArgumentException>(() => FinancialValueRules.RequireDecimal(MetadataFieldType.Text));
    }

    [Fact]
    public void Integer_bounds_and_geographic_ranges_are_enforced()
    {
        Assert.Equal(long.MinValue, MetadataInteger.Parse("-9223372036854775808").Value);
        Assert.Equal(long.MaxValue, MetadataInteger.Parse("9223372036854775807").Value);
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataInteger.Parse("9223372036854775808"));
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataInteger.Parse("-9223372036854775809"));

        var west = GeographicLongitude.Create(MetadataDecimal.Parse("-180"));
        var east = GeographicLongitude.Create(MetadataDecimal.Parse("180.0"));
        var south = GeographicLatitude.Create(MetadataDecimal.Parse("-90"));
        var north = GeographicLatitude.Create(MetadataDecimal.Parse("90"));
        Assert.Equal(MetadataDecimal.Parse("-180"), west.Degrees);
        Assert.Equal(MetadataDecimal.Parse("180"), east.Degrees);
        Assert.Equal(MetadataDecimal.Parse("-90"), south.Degrees);
        Assert.Equal(MetadataDecimal.Parse("90"), north.Degrees);
        Assert.Throws<ArgumentOutOfRangeException>(() => GeographicLongitude.Create(MetadataDecimal.Parse("180.0001")));
        Assert.Throws<ArgumentOutOfRangeException>(() => GeographicLatitude.Create(MetadataDecimal.Parse("-90.1")));
        Assert.NotEqual(MetadataFieldType.Longitude, MetadataFieldType.Spatial);
        Assert.NotEqual(MetadataFieldType.Latitude, MetadataFieldType.Spatial);
    }
}
