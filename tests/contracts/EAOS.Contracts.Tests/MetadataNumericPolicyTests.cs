using System.Globalization;
using System.Numerics;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataNumericPolicyTests
{
    [Fact]
    public void Defaults_are_deterministic_for_each_numeric_type()
    {
        var decimalField = NumericFieldDeclaration.Create(MetadataFieldType.Decimal);
        var again = NumericFieldDeclaration.Create(MetadataFieldType.Decimal);
        var single = NumericFieldDeclaration.Create(MetadataFieldType.Float);
        var binary64 = NumericFieldDeclaration.Create(MetadataFieldType.Double);

        Assert.Equal(decimalField, again);
        Assert.Equal(38, decimalField.Precision);
        Assert.Equal(7, single.Precision);
        Assert.Equal(15, binary64.Precision);
        Assert.Equal(6, decimalField.Scale);
        Assert.Equal(6, single.Scale);
        Assert.Equal(6, binary64.Scale);
        Assert.Equal(MetadataRoundingPolicy.AwayFromZero, decimalField.RoundingPolicy);
        Assert.Equal(MetadataRoundingPolicy.AwayFromZero, single.RoundingPolicy);
        Assert.Equal(MetadataRoundingPolicy.AwayFromZero, binary64.RoundingPolicy);
    }

    [Fact]
    public void Explicit_precision_scale_and_scale_zero_override_defaults()
    {
        var whole = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, precision: 12, scale: 0, roundingPolicy: MetadataRoundingPolicy.ToEven);
        var measurement = NumericFieldDeclaration.Create(MetadataFieldType.Float, precision: 5, scale: 2, roundingPolicy: MetadataRoundingPolicy.TowardZero);

        Assert.Equal(12, whole.Precision);
        Assert.Equal(0, whole.Scale);
        Assert.Equal(MetadataRoundingPolicy.ToEven, whole.RoundingPolicy);
        Assert.Equal(5, measurement.Precision);
        Assert.Equal(2, measurement.Scale);
        Assert.NotEqual(6, whole.Scale);
    }

    [Theory]
    [InlineData(MetadataFieldType.Decimal, 0, 0)]
    [InlineData(MetadataFieldType.Decimal, 39, 0)]
    [InlineData(MetadataFieldType.Decimal, 4, 5)]
    [InlineData(MetadataFieldType.Float, 8, 6)]
    [InlineData(MetadataFieldType.Double, 16, 6)]
    [InlineData(MetadataFieldType.Float, 7, -1)]
    public void Rejects_invalid_precision_and_scale(MetadataFieldType type, int precision, int scale)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(type, precision, scale));
    }

    [Fact]
    public void Rejects_an_unsupported_rounding_policy_and_non_numeric_type()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(
            MetadataFieldType.Decimal,
            roundingPolicy: (MetadataRoundingPolicy)99));
        Assert.Throws<ArgumentException>(() => NumericFieldDeclaration.Create(MetadataFieldType.Integer));
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.Parse("1").RoundToScale(0, (MetadataRoundingPolicy)99));
    }

    [Theory]
    [InlineData(MetadataRoundingPolicy.AwayFromZero, "12.5", "13")]
    [InlineData(MetadataRoundingPolicy.AwayFromZero, "-12.5", "-13")]
    [InlineData(MetadataRoundingPolicy.ToEven, "12.5", "12")]
    [InlineData(MetadataRoundingPolicy.ToEven, "13.5", "14")]
    [InlineData(MetadataRoundingPolicy.ToEven, "-12.5", "-12")]
    [InlineData(MetadataRoundingPolicy.ToEven, "-13.5", "-14")]
    [InlineData(MetadataRoundingPolicy.TowardZero, "12.5", "12")]
    [InlineData(MetadataRoundingPolicy.TowardZero, "-12.5", "-12")]
    [InlineData(MetadataRoundingPolicy.TowardPositiveInfinity, "12.5", "13")]
    [InlineData(MetadataRoundingPolicy.TowardPositiveInfinity, "-12.5", "-12")]
    [InlineData(MetadataRoundingPolicy.TowardNegativeInfinity, "12.5", "12")]
    [InlineData(MetadataRoundingPolicy.TowardNegativeInfinity, "-12.5", "-13")]
    public void Rounds_midpoints_for_every_approved_policy(MetadataRoundingPolicy policy, string input, string expected)
    {
        var declaration = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 38, 0, policy);
        var prepared = declaration.Prepare(MetadataDecimal.Parse(input));
        Assert.Equal(MetadataDecimal.Parse(expected), prepared.Rounded);
        Assert.Equal(prepared.Rounded.Coefficient, prepared.SqlDecimal!.Value.Coefficient);
        Assert.Equal(0, prepared.SqlDecimal.Value.Scale);
    }

    [Fact]
    public void Rounds_extra_fractional_digits_and_keeps_shorter_values_exact()
    {
        var away = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 38, 6, MetadataRoundingPolicy.AwayFromZero);
        var prepared = away.Prepare(MetadataDecimal.Parse("12.1234567"));
        Assert.Equal(MetadataDecimal.Parse("12.123457"), prepared.Rounded);
        Assert.Equal(prepared.Rounded.Coefficient, prepared.SqlDecimal!.Value.Coefficient);
        Assert.Equal(6, prepared.SqlDecimal.Value.Scale);

        var shorter = away.Prepare(MetadataDecimal.Parse("12.5"));
        Assert.Equal(MetadataDecimal.Parse("12.500000"), shorter.Rounded);
        Assert.Equal(6, shorter.Rounded.Scale);

        var exact = away.Prepare(MetadataDecimal.Parse("12.123456"));
        Assert.Equal(MetadataDecimal.Parse("12.123456"), exact.Rounded);
        Assert.Equal(12123456, (int)exact.Rounded.Coefficient);
    }

    [Fact]
    public void Rejects_precision_overflow_after_rounding_without_truncation()
    {
        var narrow = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 3, 0, MetadataRoundingPolicy.AwayFromZero);
        var overflow = Assert.Throws<ArgumentOutOfRangeException>(() => narrow.Prepare(MetadataDecimal.Parse("999.5")));
        Assert.Contains("not truncated", overflow.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.Parse("1.26").ToSqlDecimal(3, 1));

        var roundedOnce = MetadataDecimal.Parse("1.26").RoundToScale(1, MetadataRoundingPolicy.AwayFromZero);
        var sql = roundedOnce.ToSqlDecimal(3, 1);
        Assert.Equal(roundedOnce.Coefficient, sql.Coefficient);
        Assert.Equal(1, sql.Scale);
    }

    [Fact]
    public void Preserves_the_precision_38_contract_and_negative_coefficients()
    {
        const string literal = "-12345678901234567890123456789012345678";
        var value = MetadataDecimal.Parse(literal);
        var declaration = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 38, 0, MetadataRoundingPolicy.ToEven);
        var prepared = declaration.Prepare(value);

        Assert.Equal(38, prepared.Rounded.Precision);
        Assert.Equal(0, prepared.Rounded.Scale);
        Assert.Equal(BigInteger.Parse(literal, CultureInfo.InvariantCulture), prepared.Rounded.Coefficient);
        Assert.Equal(prepared.Rounded.Coefficient, prepared.SqlDecimal!.Value.Coefficient);
        Assert.Throws<OverflowException>(() => decimal.Parse(literal, CultureInfo.InvariantCulture));
        Assert.Equal(MetadataDecimal.Parse("1.230000"), MetadataDecimal.Parse("1.230000").RoundToScale(6, MetadataRoundingPolicy.AwayFromZero));
    }

    [Fact]
    public void Float_and_double_use_significant_digits_and_reject_non_finite_values()
    {
        var single = NumericFieldDeclaration.Create(MetadataFieldType.Float);
        var accepted = single.Prepare(MetadataDecimal.Parse("1.2345678"));
        Assert.Equal(MetadataDecimal.Parse("1.234568"), accepted.Rounded);
        Assert.Equal(7, NumericFieldDeclaration.CountSignificantDigits(accepted.Rounded));
        Assert.Null(accepted.SqlDecimal);
        Assert.NotNull(accepted.Single);
        Assert.NotEqual(0.1d, (double)single.Prepare(MetadataDecimal.Parse("0.1")).Single!.Value);

        Assert.Throws<ArgumentOutOfRangeException>(() => single.Prepare(MetadataDecimal.Parse("12.1234567")));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(MetadataFieldType.Float, 7, 0).Prepare(MetadataDecimal.Parse("9999999.5")));
        Assert.Throws<ArgumentException>(() => single.Prepare(float.NaN));
        Assert.Throws<ArgumentException>(() => single.Prepare(float.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => single.Prepare(float.NegativeInfinity));

        var binary64 = NumericFieldDeclaration.Create(MetadataFieldType.Double, 15, 6, MetadataRoundingPolicy.TowardZero);
        var large = binary64.Prepare(MetadataDecimal.Parse("123456789012345"));
        var small = binary64.Prepare(MetadataDecimal.Parse("0.000001"));
        Assert.True(double.IsFinite(large.Binary64!.Value));
        Assert.Equal(MetadataDecimal.Parse("0.000001"), small.Rounded);
        Assert.Throws<ArgumentException>(() => binary64.Prepare(double.NaN));
        Assert.Throws<ArgumentException>(() => binary64.Prepare(double.NegativeInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => single.Prepare(MetadataDecimal.Parse("1" + new string('0', 20))));
        Assert.Throws<ArgumentException>(() => FinancialValueRules.RequireDecimal(MetadataFieldType.Float));
        Assert.Throws<ArgumentException>(() => FinancialValueRules.RequireDecimal(MetadataFieldType.Double));
    }

    [Fact]
    public void Decimal_adapter_matches_the_canonical_declaration()
    {
        var canonical = NumericFieldDeclaration.Create(MetadataFieldType.Decimal);
        var adapted = DecimalFieldDeclaration.Create();
        Assert.Equal(canonical.Precision, adapted.Precision);
        Assert.Equal(canonical.Scale, adapted.Scale);
        Assert.Equal(canonical.RoundingPolicy, adapted.RoundingPolicy);
        Assert.Equal(38, adapted.Precision);
        Assert.Equal(6, adapted.Scale);
        Assert.Equal(MetadataRoundingPolicy.AwayFromZero, adapted.RoundingPolicy);

        var explicitCanonical = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 12, 0, MetadataRoundingPolicy.ToEven);
        var explicitAdapted = DecimalFieldDeclaration.Create(12, 0, MetadataRoundingPolicy.ToEven);
        Assert.Equal(explicitCanonical.Precision, explicitAdapted.Precision);
        Assert.Equal(explicitCanonical.Scale, explicitAdapted.Scale);
        Assert.Equal(explicitCanonical.RoundingPolicy, explicitAdapted.RoundingPolicy);

        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalFieldDeclaration.Create(4, 5, MetadataRoundingPolicy.ToEven));
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalFieldDeclaration.Create(10, 2, (MetadataRoundingPolicy)99));
    }

    [Theory]
    [InlineData(MetadataFieldType.Float, "1.1")]
    [InlineData(MetadataFieldType.Float, "-1.1")]
    [InlineData(MetadataFieldType.Float, "0.1")]
    [InlineData(MetadataFieldType.Float, "-0.1")]
    [InlineData(MetadataFieldType.Float, "0.0000001")]
    [InlineData(MetadataFieldType.Float, "-0.0000001")]
    [InlineData(MetadataFieldType.Double, "1.1")]
    [InlineData(MetadataFieldType.Double, "-1.1")]
    [InlineData(MetadataFieldType.Double, "0.1")]
    [InlineData(MetadataFieldType.Double, "-0.1")]
    [InlineData(MetadataFieldType.Double, "0.0000001")]
    [InlineData(MetadataFieldType.Double, "-0.0000001")]
    public void Binary_scale_38_does_not_pad_into_a_precision_overflow(MetadataFieldType type, string literal)
    {
        var precision = type == MetadataFieldType.Float ? 7 : 15;
        var declaration = NumericFieldDeclaration.Create(type, precision, 38, MetadataRoundingPolicy.AwayFromZero);
        var prepared = declaration.Prepare(MetadataDecimal.Parse(literal));

        Assert.Equal(38, prepared.Declaration.Scale);
        Assert.Equal(MetadataDecimal.Parse(literal), prepared.Rounded);
        Assert.True(prepared.Rounded.Scale < 38);
        Assert.Null(prepared.SqlDecimal);
        Assert.True(prepared.Single.HasValue ^ prepared.Binary64.HasValue);
    }

    [Fact]
    public void Binary_scale_38_preserves_an_exact_scale_38_value_and_rejects_finer_values()
    {
        var exact = MetadataDecimal.Parse("0." + new string('0', 37) + "1");
        var negative = MetadataDecimal.Parse("-0." + new string('0', 37) + "1");
        var declaration = NumericFieldDeclaration.Create(MetadataFieldType.Double, 15, 38, MetadataRoundingPolicy.ToEven);

        var prepared = declaration.Prepare(exact);
        var preparedNegative = declaration.Prepare(negative);
        Assert.Equal(38, prepared.Declaration.Scale);
        Assert.Equal(38, prepared.Rounded.Scale);
        Assert.Equal(exact, prepared.Rounded);
        Assert.Equal(negative, preparedNegative.Rounded);

        Assert.Throws<ArgumentOutOfRangeException>(() => MetadataDecimal.Parse("0." + new string('0', 38) + "1"));
        var tiny = Assert.Throws<ArgumentOutOfRangeException>(() => declaration.Prepare(1.25e-40d));
        Assert.Contains("rejected", tiny.Message, StringComparison.Ordinal);
        Assert.Contains("truncated", tiny.Message, StringComparison.Ordinal);

        var overflow = Assert.Throws<ArgumentOutOfRangeException>(() =>
            NumericFieldDeclaration.Create(MetadataFieldType.Float, 7, 38).Prepare(MetadataDecimal.Parse("1.23456789")));
        Assert.Contains("not exact decimal storage", overflow.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Decimal_scale_38_still_rejects_a_coefficient_above_38_digits()
    {
        var declaration = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 38, 38, MetadataRoundingPolicy.AwayFromZero);
        var fraction = declaration.Prepare(MetadataDecimal.Parse("0.1"));
        Assert.Equal(38, fraction.Rounded.Scale);
        Assert.Equal(fraction.Rounded.Coefficient, fraction.SqlDecimal!.Value.Coefficient);

        var overflow = Assert.Throws<ArgumentOutOfRangeException>(() => declaration.Prepare(MetadataDecimal.Parse("1.1")));
        Assert.DoesNotContain("significant", overflow.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Exponent_round_trip_is_rounded_once_and_is_not_exact_decimal()
    {
        var binary = NumericFieldDeclaration.Create(MetadataFieldType.Double, 15, 38, MetadataRoundingPolicy.TowardZero);
        var small = binary.Prepare(1.25e-20d);
        Assert.Equal(38, small.Declaration.Scale);
        Assert.Equal(MetadataDecimal.Parse("0." + new string('0', 19) + "125"), small.Rounded);
        Assert.True(small.Rounded.Scale < 38);
        Assert.Null(small.SqlDecimal);
        Assert.NotEqual(0.3d, 0.1d + 0.2d);

        var shifted = binary.Prepare(1.25e10d);
        Assert.Equal(MetadataDecimal.Parse("12500000000"), shifted.Rounded);
        Assert.InRange(NumericFieldDeclaration.CountSignificantDigits(shifted.Rounded), 1, 15);

        var tooLarge = Assert.Throws<ArgumentOutOfRangeException>(() => binary.Prepare(1.25e40d));
        Assert.Contains("rejected", tooLarge.Message, StringComparison.Ordinal);
        Assert.Contains("truncated", tooLarge.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => binary.Prepare(double.PositiveInfinity));
    }
}
