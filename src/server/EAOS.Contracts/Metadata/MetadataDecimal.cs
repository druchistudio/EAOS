using System.Globalization;
using System.Numerics;

namespace EAOS.Contracts.Metadata;

/// <summary>
/// Approved rounding policies. A declaration selects one policy.
/// <see cref="MetadataDecimal.RoundToScale"/> applies that policy only when called.
/// </summary>
public enum MetadataRoundingPolicy
{
    ToEven = 1,
    AwayFromZero = 2,
    TowardZero = 3,
    TowardPositiveInfinity = 4,
    TowardNegativeInfinity = 5,
}

/// <summary>
/// Closed metadata field-type catalog. Longitude and latitude are scalar types,
/// not Spatial geometry.
/// </summary>
public enum MetadataFieldType
{
    Text = 1,
    Integer = 2,
    Decimal = 3,
    Float = 4,
    Double = 5,
    Boolean = 6,
    Date = 7,
    Time = 8,
    DateTime = 9,
    Identifier = 10,
    Longitude = 11,
    Latitude = 12,
    Spatial = 13,
}

/// <summary>
/// Immutable decimal value for the precision-38 contract.
/// The representation is a signed <see cref="BigInteger"/> coefficient and an explicit scale.
/// <see cref="decimal"/> is not used.
/// </summary>
public readonly struct MetadataDecimal : IEquatable<MetadataDecimal>, IComparable<MetadataDecimal>
{
    public const int MaxPrecision = 38;

    private MetadataDecimal(BigInteger coefficient, int scale)
    {
        Coefficient = coefficient;
        Scale = scale;
    }

    public BigInteger Coefficient { get; }

    public int Scale { get; }

    /// <summary>
    /// Digits required to store this coefficient at this scale.
    /// Trailing zeros in the coefficient count. The result is at least 1 and at most 38.
    /// </summary>
    public int Precision => MeasurePrecision(Coefficient, Scale);

    public static MetadataDecimal Zero { get; } = new(BigInteger.Zero, 0);

    public static MetadataDecimal FromUnscaled(BigInteger coefficient, int scale)
    {
        ValidateStored(coefficient, scale);
        return new MetadataDecimal(coefficient, scale);
    }

    public static MetadataDecimal Parse(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 80)
            throw new ArgumentException("A decimal value must be an explicit signed decimal literal of at most 38 significant digits.", nameof(text));

        var index = 0;
        var negative = false;
        if (text[0] == '-')
        {
            negative = true;
            index = 1;
        }

        var dot = text.IndexOf('.', index);
        if (dot >= 0 && text.IndexOf('.', dot + 1) >= 0)
            throw new ArgumentException("A decimal value contains one decimal point at most.", nameof(text));

        var integerPart = dot < 0 ? text[index..] : text[index..dot];
        var fractionPart = dot < 0 ? "" : text[(dot + 1)..];
        if (integerPart.Length == 0 || !AllDigits(integerPart) || (dot >= 0 && fractionPart.Length == 0) || !AllDigits(fractionPart))
            throw new ArgumentException("A decimal value must contain digits and an optional fraction. Exponents are not accepted.", nameof(text));

        var scale = fractionPart.Length;
        var digits = integerPart.TrimStart('0') + fractionPart;
        var coefficient = digits.TrimStart('0').Length == 0
            ? BigInteger.Zero
            : BigInteger.Parse(digits, CultureInfo.InvariantCulture);
        if (negative && !coefficient.IsZero)
            coefficient = -coefficient;

        ValidateStored(coefficient, scale);
        return new MetadataDecimal(coefficient, scale);
    }

    public static MetadataDecimal FromSqlDecimal(int precision, int scale, BigInteger coefficient)
    {
        RequireSqlShape(precision, scale);
        if (MeasurePrecision(coefficient, scale) > precision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(coefficient),
                "The coefficient cannot be represented by the requested SQL decimal precision and scale.");
        }

        return new MetadataDecimal(coefficient, scale);
    }

    /// <summary>
    /// Applies one approved rounding policy to a target scale.
    /// Extra fractional digits are rounded, not truncated, except by <see cref="MetadataRoundingPolicy.TowardZero"/>.
    /// This does not perform SQL conversion.
    /// </summary>
    public MetadataDecimal RoundToScale(int targetScale, MetadataRoundingPolicy policy)
    {
        if (targetScale is < 0 or > MaxPrecision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetScale),
                "Scale must be from 0 through 38.");
        }

        if (!Enum.IsDefined(policy))
            throw new ArgumentOutOfRangeException(nameof(policy), "The rounding policy is not one of the five approved policies.");

        if (targetScale >= Scale)
            return FromUnscaled(Coefficient * Pow10(targetScale - Scale), targetScale);

        var divisor = Pow10(Scale - targetScale);
        var negative = Coefficient.Sign < 0;
        var magnitude = BigInteger.Abs(Coefficient);
        var quotient = magnitude / divisor;
        var remainder = magnitude % divisor;
        if (!remainder.IsZero && ShouldIncrement(policy, negative, quotient, remainder, divisor))
            quotient += BigInteger.One;

        var signed = negative ? -quotient : quotient;
        return FromUnscaled(signed, targetScale);
    }

    public SqlDecimalRepresentation ToSqlDecimal(int precision, int scale)
    {
        RequireSqlShape(precision, scale);
        if (!TryRescale(Coefficient, Scale, scale, out var rescaled))
        {
            throw new ArgumentOutOfRangeException(
                nameof(scale),
                "The value cannot be represented at the requested scale without rounding or truncation.");
        }

        if (MeasurePrecision(rescaled, scale) > precision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(precision),
                "The value cannot be represented by the requested SQL decimal precision and scale.");
        }

        return new SqlDecimalRepresentation(precision, scale, rescaled);
    }

    public int CompareTo(MetadataDecimal other)
    {
        var scale = Math.Max(Scale, other.Scale);
        var left = RescaleExact(Coefficient, Scale, scale);
        var right = RescaleExact(other.Coefficient, other.Scale, scale);
        return left.CompareTo(right);
    }

    public bool Equals(MetadataDecimal other) => CompareTo(other) == 0;

    public override bool Equals(object? obj) => obj is MetadataDecimal other && Equals(other);

    public override int GetHashCode()
    {
        var normalized = Normalize(Coefficient, Scale);
        return HashCode.Combine(normalized.Coefficient, normalized.Scale);
    }

    public override string ToString()
    {
        var absolute = BigInteger.Abs(Coefficient);
        var digits = absolute.ToString(CultureInfo.InvariantCulture);
        string body;
        if (Scale == 0)
            body = digits;
        else if (absolute.IsZero)
            body = "0." + new string('0', Scale);
        else if (digits.Length > Scale)
            body = digits[..^Scale] + "." + digits[^Scale..];
        else
            body = "0." + new string('0', Scale - digits.Length) + digits;

        return Coefficient.Sign < 0 ? "-" + body : body;
    }

    public static bool operator ==(MetadataDecimal left, MetadataDecimal right) => left.Equals(right);

    public static bool operator !=(MetadataDecimal left, MetadataDecimal right) => !left.Equals(right);

    public static bool operator <(MetadataDecimal left, MetadataDecimal right) => left.CompareTo(right) < 0;

    public static bool operator >(MetadataDecimal left, MetadataDecimal right) => left.CompareTo(right) > 0;

    public static bool operator <=(MetadataDecimal left, MetadataDecimal right) => left.CompareTo(right) <= 0;

    public static bool operator >=(MetadataDecimal left, MetadataDecimal right) => left.CompareTo(right) >= 0;

    private static bool ShouldIncrement(
        MetadataRoundingPolicy policy,
        bool negative,
        BigInteger quotient,
        BigInteger remainder,
        BigInteger divisor)
    {
        var half = divisor / 2;
        var pastHalf = remainder.CompareTo(half);
        return policy switch
        {
            MetadataRoundingPolicy.TowardZero => false,
            MetadataRoundingPolicy.TowardPositiveInfinity => !negative,
            MetadataRoundingPolicy.TowardNegativeInfinity => negative,
            MetadataRoundingPolicy.AwayFromZero => pastHalf >= 0,
            MetadataRoundingPolicy.ToEven => pastHalf > 0 || (pastHalf == 0 && !quotient.IsEven),
            _ => throw new ArgumentOutOfRangeException(nameof(policy), "The rounding policy is not one of the five approved policies."),
        };
    }

    private static void ValidateStored(BigInteger coefficient, int scale)
    {
        if (scale is < 0 or > MaxPrecision || MeasurePrecision(coefficient, scale) > MaxPrecision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(scale),
                "Precision must be from 1 through 38 and scale must be from 0 through that precision.");
        }
    }

    private static void RequireSqlShape(int precision, int scale)
    {
        if (precision is < 1 or > MaxPrecision || scale < 0 || scale > precision)
        {
            throw new ArgumentOutOfRangeException(
                nameof(precision),
                "SQL decimal precision must be from 1 through 38 and scale must be from 0 through precision.");
        }
    }

    private static int MeasurePrecision(BigInteger coefficient, int scale)
    {
        var digits = DigitCount(BigInteger.Abs(coefficient));
        return Math.Max(digits, Math.Max(scale, 1));
    }

    private static int DigitCount(BigInteger absolute)
    {
        if (absolute.IsZero)
            return 1;

        var count = 0;
        var value = absolute;
        while (value > 0)
        {
            value /= 10;
            count++;
        }

        return count;
    }

    private static bool TryRescale(BigInteger coefficient, int fromScale, int toScale, out BigInteger rescaled)
    {
        if (toScale >= fromScale)
        {
            rescaled = coefficient * Pow10(toScale - fromScale);
            return true;
        }

        var divisor = Pow10(fromScale - toScale);
        if (coefficient % divisor != BigInteger.Zero)
        {
            rescaled = BigInteger.Zero;
            return false;
        }

        rescaled = coefficient / divisor;
        return true;
    }

    private static BigInteger RescaleExact(BigInteger coefficient, int fromScale, int toScale)
    {
        if (!TryRescale(coefficient, fromScale, toScale, out var rescaled))
            throw new InvalidOperationException("Equal-scale alignment cannot require rounding.");
        return rescaled;
    }

    private static (BigInteger Coefficient, int Scale) Normalize(BigInteger coefficient, int scale)
    {
        if (coefficient.IsZero)
            return (BigInteger.Zero, 0);

        while (scale > 0 && coefficient % 10 == 0)
        {
            coefficient /= 10;
            scale--;
        }

        return (coefficient, scale);
    }

    private static BigInteger Pow10(int exponent)
    {
        var result = BigInteger.One;
        for (var i = 0; i < exponent; i++)
            result *= 10;
        return result;
    }

    private static bool AllDigits(string value)
    {
        foreach (var character in value)
        {
            if (character is < '0' or > '9')
                return false;
        }

        return true;
    }
}

/// <summary>Exact SQL Server <c>decimal(p,s)</c> mapping. It is not a <see cref="decimal"/> value.</summary>
public readonly record struct SqlDecimalRepresentation(int Precision, int Scale, BigInteger Coefficient);

/// <summary>
/// Decimal compatibility adapter. <see cref="NumericFieldDeclaration"/> is the canonical
/// numeric declaration and the only source of defaults and validation.
/// Omitted precision, scale, and rounding policy receive the approved Decimal defaults.
/// This adapter does not keep a second precision, scale, or rounding rule.
/// </summary>
public readonly record struct DecimalFieldDeclaration
{
    private DecimalFieldDeclaration(int precision, int scale, MetadataRoundingPolicy roundingPolicy)
    {
        Precision = precision;
        Scale = scale;
        RoundingPolicy = roundingPolicy;
    }

    public int Precision { get; }

    public int Scale { get; }

    public MetadataRoundingPolicy RoundingPolicy { get; }

    public static DecimalFieldDeclaration Create(
        int? precision = null,
        int? scale = null,
        MetadataRoundingPolicy? roundingPolicy = null)
    {
        var canonical = NumericFieldDeclaration.Create(
            MetadataFieldType.Decimal,
            precision,
            scale,
            roundingPolicy);
        return new DecimalFieldDeclaration(canonical.Precision, canonical.Scale, canonical.RoundingPolicy);
    }
}

/// <summary>Currency and financial amounts require Decimal. Float and Double are prohibited.</summary>
public static class FinancialValueRules
{
    public static void RequireDecimal(MetadataFieldType fieldType)
    {
        if (fieldType is MetadataFieldType.Float or MetadataFieldType.Double)
        {
            throw new ArgumentException(
                "Float and Double are prohibited for currency and financial amounts.",
                nameof(fieldType));
        }

        if (fieldType != MetadataFieldType.Decimal)
        {
            throw new ArgumentException(
                "Currency and financial amounts must use Decimal.",
                nameof(fieldType));
        }
    }
}

/// <summary>Signed 64-bit metadata integer. Values outside that range are rejected.</summary>
public readonly record struct MetadataInteger
{
    public const long MinValue = long.MinValue;
    public const long MaxValue = long.MaxValue;

    private MetadataInteger(long value) => Value = value;

    public long Value { get; }

    public static MetadataInteger FromInt64(long value) => new(value);

    public static MetadataInteger Parse(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 20 || !BigInteger.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var parsed))
            throw new ArgumentException("An integer value must be a signed base-10 integer.", nameof(text));
        if (parsed < MinValue || parsed > MaxValue)
            throw new ArgumentOutOfRangeException(nameof(text), "An integer value must be inside the signed 64-bit range.");
        return new MetadataInteger((long)parsed);
    }
}

/// <summary>Scalar longitude in decimal degrees. This is not a Spatial geometry.</summary>
public readonly record struct GeographicLongitude
{
    private GeographicLongitude(MetadataDecimal degrees) => Degrees = degrees;

    public MetadataDecimal Degrees { get; }

    public static GeographicLongitude Create(MetadataDecimal degrees)
    {
        if (degrees < MetadataDecimal.FromUnscaled(-180, 0) || degrees > MetadataDecimal.FromUnscaled(180, 0))
            throw new ArgumentOutOfRangeException(nameof(degrees), "Longitude must be from -180 through +180 inclusive.");
        return new GeographicLongitude(degrees);
    }
}

/// <summary>Scalar latitude in decimal degrees. This is not a Spatial geometry.</summary>
public readonly record struct GeographicLatitude
{
    private GeographicLatitude(MetadataDecimal degrees) => Degrees = degrees;

    public MetadataDecimal Degrees { get; }

    public static GeographicLatitude Create(MetadataDecimal degrees)
    {
        if (degrees < MetadataDecimal.FromUnscaled(-90, 0) || degrees > MetadataDecimal.FromUnscaled(90, 0))
            throw new ArgumentOutOfRangeException(nameof(degrees), "Latitude must be from -90 through +90 inclusive.");
        return new GeographicLatitude(degrees);
    }
}
