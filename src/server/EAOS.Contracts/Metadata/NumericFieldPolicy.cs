using System.Globalization;

namespace EAOS.Contracts.Metadata;

/// <summary>
/// Numeric field declaration. Omitted precision, scale, and rounding policy receive the
/// approved defaults. The stored declaration always has all four facts.
/// Display formatting is not part of this contract.
/// </summary>
public readonly record struct NumericFieldDeclaration
{
    public const int DefaultScale = 6;
    public const int DecimalDefaultPrecision = 38;
    public const int FloatDefaultPrecision = 7;
    public const int DoubleDefaultPrecision = 15;
    public const int MaximumScale = 38;
    public const MetadataRoundingPolicy DefaultRoundingPolicy = MetadataRoundingPolicy.AwayFromZero;

    private NumericFieldDeclaration(MetadataFieldType type, int precision, int scale, MetadataRoundingPolicy roundingPolicy)
    {
        Type = type;
        Precision = precision;
        Scale = scale;
        RoundingPolicy = roundingPolicy;
    }

    public MetadataFieldType Type { get; }

    public int Precision { get; }

    public int Scale { get; }

    public MetadataRoundingPolicy RoundingPolicy { get; }

    public static NumericFieldDeclaration Create(
        MetadataFieldType type,
        int? precision = null,
        int? scale = null,
        MetadataRoundingPolicy? roundingPolicy = null)
    {
        if (type is not (MetadataFieldType.Decimal or MetadataFieldType.Float or MetadataFieldType.Double))
        {
            throw new ArgumentException(
                "A numeric declaration must use Decimal, Float, or Double.",
                nameof(type));
        }

        var selectedPrecision = precision ?? DefaultPrecision(type);
        var selectedScale = scale ?? DefaultScale;
        var selectedPolicy = roundingPolicy ?? DefaultRoundingPolicy;
        if (!Enum.IsDefined(selectedPolicy))
            throw new ArgumentOutOfRangeException(nameof(roundingPolicy), "The rounding policy is not one of the five approved policies.");

        var maximumPrecision = DefaultPrecision(type);
        if (selectedPrecision < 1 || selectedPrecision > maximumPrecision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(precision),
                type == MetadataFieldType.Decimal
                    ? "Decimal precision must be from 1 through 38 total decimal digits."
                    : "Float and Double precision is the maximum number of significant decimal digits, not SQL decimal precision.");
        }

        if (selectedScale < 0 || selectedScale > MaximumScale || (type == MetadataFieldType.Decimal && selectedScale > selectedPrecision))
        {
            throw new ArgumentOutOfRangeException(
                nameof(scale),
                "Scale must be from 0 through 38, and a Decimal scale must not exceed its precision.");
        }

        return new NumericFieldDeclaration(type, selectedPrecision, selectedScale, selectedPolicy);
    }

    public PreparedNumericValue Prepare(MetadataDecimal value)
    {
        var rounded = Type == MetadataFieldType.Decimal
            ? value.RoundToScale(Scale, RoundingPolicy)
            : RoundBinary(value);
        return Type switch
        {
            MetadataFieldType.Decimal => PrepareDecimal(rounded),
            MetadataFieldType.Float => PrepareBinary(rounded, single: true),
            MetadataFieldType.Double => PrepareBinary(rounded, single: false),
            _ => throw new ArgumentException("A numeric declaration must use Decimal, Float, or Double."),
        };
    }

    public PreparedNumericValue Prepare(float value)
    {
        if (Type != MetadataFieldType.Float)
            throw new ArgumentException("A Float value requires a Float declaration.", nameof(value));
        RejectNonFinite(value);
        return Prepare(FromRoundTrip(value.ToString("R", CultureInfo.InvariantCulture)));
    }

    public PreparedNumericValue Prepare(double value)
    {
        if (Type != MetadataFieldType.Double)
            throw new ArgumentException("A Double value requires a Double declaration.", nameof(value));
        RejectNonFinite(value);
        return Prepare(FromRoundTrip(value.ToString("R", CultureInfo.InvariantCulture)));
    }

    public static int CountSignificantDigits(MetadataDecimal value)
    {
        if (value.Coefficient.IsZero)
            return 1;

        var text = value.ToString().TrimStart('-');
        var point = text.IndexOf('.');
        if (point >= 0)
            text = text.TrimEnd('0').TrimEnd('.');
        text = text.Replace(".", "", StringComparison.Ordinal).TrimStart('0');
        return text.Length == 0 ? 1 : text.Length;
    }

    private PreparedNumericValue PrepareDecimal(MetadataDecimal rounded)
    {
        if (rounded.Precision > Precision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rounded),
                "The rounded Decimal value exceeds the declared precision. It is not truncated.");
        }

        var sql = rounded.ToSqlDecimal(Precision, Scale);
        return new PreparedNumericValue(this, rounded, sql, null, null);
    }

    /// <summary>
    /// Float and Double use the same five rounding policies once. The declared scale is not reduced.
    /// Trailing zeros are not written into the precision-38 coefficient when that padding would overflow it.
    /// The resulting <see cref="MetadataDecimal"/> is the exact rounded value at its coefficient scale.
    /// It is not an exact binary encoding and it is not a SQL decimal.
    /// </summary>
    private MetadataDecimal RoundBinary(MetadataDecimal value)
    {
        if (value.Scale <= Scale)
            return value;

        try
        {
            return value.RoundToScale(Scale, RoundingPolicy);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "The rounded value exceeds the declared significant-digit precision. Float and Double are not exact decimal storage.");
        }
    }

    private PreparedNumericValue PrepareBinary(MetadataDecimal rounded, bool single)
    {
        var significantDigits = CountSignificantDigits(rounded);
        if (significantDigits > Precision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rounded),
                "The rounded value exceeds the declared significant-digit precision. Float and Double are not exact decimal storage.");
        }

        if (single)
        {
            if (!float.TryParse(rounded.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) || !float.IsFinite(parsed))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(rounded),
                    "The rounded value is outside the finite IEEE 754 single-precision range.");
            }

            return new PreparedNumericValue(this, rounded, null, parsed, null);
        }

        if (!double.TryParse(rounded.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedDouble) || !double.IsFinite(parsedDouble))
        {
            throw new ArgumentOutOfRangeException(
                nameof(rounded),
                "The rounded value is outside the finite IEEE 754 double-precision range.");
        }

        return new PreparedNumericValue(this, rounded, null, null, parsedDouble);
    }

    private static int DefaultPrecision(MetadataFieldType type) => type switch
    {
        MetadataFieldType.Decimal => DecimalDefaultPrecision,
        MetadataFieldType.Float => FloatDefaultPrecision,
        MetadataFieldType.Double => DoubleDefaultPrecision,
        _ => throw new ArgumentException("A numeric declaration must use Decimal, Float, or Double.", nameof(type)),
    };

    private static void RejectNonFinite(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            throw new ArgumentException("NaN and infinity are rejected for Float.", nameof(value));
    }

    private static void RejectNonFinite(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ArgumentException("NaN and infinity are rejected for Double.", nameof(value));
    }

    private static MetadataDecimal FromRoundTrip(string text)
    {
        var exponentIndex = text.IndexOfAny(['e', 'E']);
        if (exponentIndex < 0)
            return MetadataDecimal.Parse(text);

        var mantissa = MetadataDecimal.Parse(text[..exponentIndex]);
        if (!int.TryParse(text[(exponentIndex + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var exponent))
            throw new ArgumentException("The binary round-trip text is not a supported decimal literal.", nameof(text));

        if (exponent == 0)
            return mantissa;
        if (exponent > 0)
        {
            if (mantissa.Scale >= exponent)
                return MetadataDecimal.FromUnscaled(mantissa.Coefficient, mantissa.Scale - exponent);

            var extraZeros = exponent - mantissa.Scale;
            if (IntegerDigitCount(mantissa.Coefficient) + extraZeros > MetadataDecimal.MaxPrecision)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(text),
                    "The binary value exceeds 38 significant decimal digits and is rejected instead of being truncated. Float and Double are not exact decimal storage.");
            }

            return MetadataDecimal.FromUnscaled(mantissa.Coefficient * Pow10(extraZeros), 0);
        }

        var expandedScale = mantissa.Scale - exponent;
        if (expandedScale > MetadataDecimal.MaxPrecision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(text),
                "The binary value needs more than 38 decimal places and is rejected instead of being truncated.");
        }

        return MetadataDecimal.FromUnscaled(mantissa.Coefficient, expandedScale);
    }

    private static int IntegerDigitCount(System.Numerics.BigInteger coefficient)
    {
        var absolute = System.Numerics.BigInteger.Abs(coefficient);
        if (absolute.IsZero)
            return 1;

        var digits = 0;
        var value = absolute;
        while (value > 0)
        {
            value /= 10;
            digits++;
        }

        return digits;
    }

    private static System.Numerics.BigInteger Pow10(int exponent)
    {
        var result = System.Numerics.BigInteger.One;
        for (var i = 0; i < exponent; i++)
            result *= 10;
        return result;
    }
}

/// <summary>
/// Value prepared for persistence. Decimal SQL conversion is exact after the one declared rounding.
/// Float and Double carry one IEEE encoding of that rounded decimal and are not exact decimal storage.
/// </summary>
public readonly record struct PreparedNumericValue(
    NumericFieldDeclaration Declaration,
    MetadataDecimal Rounded,
    SqlDecimalRepresentation? SqlDecimal,
    float? Single,
    double? Binary64);
