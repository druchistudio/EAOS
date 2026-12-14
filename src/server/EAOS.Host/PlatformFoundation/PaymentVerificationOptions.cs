using Microsoft.Extensions.Configuration;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Manual payment verification settings. No bank account, UPI identifier, or other payment secret belongs here.
/// PaymentVerification:Administrators — stable actor ids allowed to verify payments.
/// PaymentVerification:MaxProofBytes — maximum payment-proof size.
/// </summary>
public sealed class PaymentVerificationOptions
{
    public const string Permission = "payment-verification";

    public IReadOnlyList<string> Administrators { get; init; } = ["eaos-admin"];

    public int MaxProofBytes { get; init; } = 2_097_152;

    public static PaymentVerificationOptions From(IConfiguration configuration)
    {
        var administrators = configuration.GetSection("PaymentVerification:Administrators").Get<string[]>()?
            .Where(actor => !string.IsNullOrWhiteSpace(actor))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var maxBytes = configuration.GetValue("PaymentVerification:MaxProofBytes", 2_097_152);
        return new PaymentVerificationOptions
        {
            Administrators = administrators is { Length: > 0 } ? administrators : ["eaos-admin"],
            MaxProofBytes = maxBytes is >= 1024 and <= 10_485_760 ? maxBytes : 2_097_152
        };
    }
}
