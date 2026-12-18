using System.Globalization;
using System.Text.RegularExpressions;

namespace EAOS.Plugins.GST;

public sealed class GstValidationException : Exception
{
    public GstValidationException(string message) : base(message)
    {
    }
}

public sealed class GstTenantIsolationException : Exception
{
    public GstTenantIsolationException(string message) : base(message)
    {
    }
}

public sealed class GstProviderExecutionException : Exception
{
    public GstProviderExecutionException(string message) : base(message)
    {
    }
}

public sealed class GstProviderTimeoutException : Exception
{
    public GstProviderTimeoutException(string message) : base(message)
    {
    }
}

public static class GstIds
{
    public static string New() => "gst" + Guid.NewGuid().ToString("N");
}

public static class GstText
{
    public static string Required(string? value, string name)
    {
        var text = value?.Trim() ?? "";
        if (text.Length == 0)
            throw new GstValidationException(name + " is required.");
        return text;
    }
}

/// <summary>
/// Structural GSTIN check. The checksum follows the published 36-character modulus used for GSTIN.
/// This does not call a GSTN service and does not store a PAN separately.
/// </summary>
public sealed record GstinNumber
{
    public const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private static readonly Regex Pattern = new("^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$", RegexOptions.CultureInvariant);

    private GstinNumber(string value) => Value = value;

    public string Value { get; }

    public string StateCode => Value[..2];

    public static GstinNumber Parse(string? value)
    {
        var text = (value ?? "").Trim().ToUpperInvariant();
        if (!Pattern.IsMatch(text))
            throw new GstValidationException("GSTIN structure is not valid.");
        var expected = CheckCharacter(text[..14]);
        if (text[14] != expected)
            throw new GstValidationException("GSTIN checksum is not valid.");
        return new GstinNumber(text);
    }

    public static char CheckCharacter(string firstFourteen)
    {
        if (firstFourteen is null || firstFourteen.Length != 14)
            throw new GstValidationException("GSTIN checksum input must be 14 characters.");
        var factor = 2;
        var sum = 0;
        for (var index = firstFourteen.Length - 1; index >= 0; index--)
        {
            var code = Alphabet.IndexOf(firstFourteen[index]);
            if (code < 0)
                throw new GstValidationException("GSTIN checksum input is not valid.");
            var digit = factor * code;
            factor = factor == 2 ? 1 : 2;
            digit = (digit / 36) + (digit % 36);
            sum += digit;
        }

        return Alphabet[(36 - (sum % 36)) % 36];
    }
}

public static class GstPanToken
{
    private static readonly Regex RawPan = new("^[A-Z]{5}[0-9]{4}[A-Z]$", RegexOptions.CultureInvariant);

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var text = value.Trim();
        if (RawPan.IsMatch(text.ToUpperInvariant()))
            throw new GstValidationException("Store a PAN reference token, not the PAN.");
        return text;
    }
}

public static class GstMoney
{
    public static decimal Round(decimal value, int scale, GstRoundingPolicy policy)
    {
        if (scale is < 0 or > 6)
            throw new GstValidationException("Money scale must be from 0 through 6.");
        return Math.Round(value, scale, ToMidpoint(policy));
    }

    public static MidpointRounding ToMidpoint(GstRoundingPolicy policy) => policy switch
    {
        GstRoundingPolicy.ToEven => MidpointRounding.ToEven,
        GstRoundingPolicy.AwayFromZero => MidpointRounding.AwayFromZero,
        GstRoundingPolicy.TowardZero => MidpointRounding.ToZero,
        GstRoundingPolicy.TowardPositiveInfinity => MidpointRounding.ToPositiveInfinity,
        GstRoundingPolicy.TowardNegativeInfinity => MidpointRounding.ToNegativeInfinity,
        _ => throw new GstValidationException("Rounding policy is not configured.")
    };
}

public static class GstIdempotency
{
    public static string Create(string tenantId, string registrationId, string operation, string sourceType, string sourceId, long sourceVersion) =>
        string.Join("|",
            GstText.Required(tenantId, "Tenant id"),
            GstText.Required(registrationId, "GST registration id"),
            GstText.Required(operation, "Operation"),
            GstText.Required(sourceType, "Source document type"),
            GstText.Required(sourceId, "Source document id"),
            sourceVersion.ToString(CultureInfo.InvariantCulture));
}

public abstract record GstRecord
{
    public required string Id { get; init; }

    public required string TenantId { get; init; }

    public string? ApplicationInstanceId { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public string CreatedBy { get; init; } = "";

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public string UpdatedBy { get; init; } = "";

    public int Version { get; init; } = 1;
}

public static class GstAudit
{
    public static GstComplianceAudit Entry(string tenantId, string? registrationId, string action, string actor, string? sourceReference, string correlationId, string detail) =>
        new()
        {
            Id = GstIds.New(),
            TenantId = GstText.Required(tenantId, "Tenant id"),
            GstRegistrationId = registrationId,
            Action = GstText.Required(action, "Audit action"),
            Actor = GstText.Required(actor, "Actor"),
            SourceReference = sourceReference,
            CorrelationId = GstText.Required(correlationId, "Correlation id"),
            Detail = detail ?? "",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = actor,
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = actor,
            Version = 1
        };
}
