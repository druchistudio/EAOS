using EAOS.Contracts.Platform;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Host-owned configuration for the identity and capability projection returned by
/// the platform information endpoint. Defaults preserve the existing DruChi Studio identity.
/// </summary>
internal sealed class PlatformHostOptions
{
    public const string SectionName = "PlatformHost";

    public string PlatformId { get; init; } = "eaos";
    public string PlatformName { get; init; } = "EAOS";
    public string ProductId { get; init; } = "druchi-studio";
    public string ProductName { get; init; } = "DruChi Studio";

    public PlatformHostIdentityContract ToContract()
    {
        Validate();
        return new(PlatformId, PlatformName, ProductId, ProductName);
    }

    /// <summary>
    /// Rejects incomplete or non-canonical host identity values before they are exposed.
    /// IDs are stable lowercase ASCII identifiers; names are non-empty display labels.
    /// </summary>
    public void Validate()
    {
        ValidateIdentifier(nameof(PlatformId), PlatformId);
        ValidateDisplayName(nameof(PlatformName), PlatformName);
        ValidateIdentifier(nameof(ProductId), ProductId);
        ValidateDisplayName(nameof(ProductName), ProductName);
    }

    private static void ValidateIdentifier(string propertyName, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value[0] == '-'
            || value[^1] == '-'
            || value.Any(character =>
                !(character is >= 'a' and <= 'z')
                && !(character is >= '0' and <= '9')
                && character != '-')
            || value.Contains("--", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Configuration '{SectionName}:{propertyName}' must be a non-empty lowercase ASCII identifier containing only letters, digits, and single hyphens.");
        }
    }

    private static void ValidateDisplayName(string propertyName, string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Configuration '{SectionName}:{propertyName}' must be a non-empty display name without leading or trailing whitespace.");
        }
    }
}

/// <summary>
/// Creates the additive structured platform information while preserving legacy endpoint fields.
/// Capability state is intentionally explicit and machine-readable.
/// </summary>
internal static class PlatformInfoContractFactory
{
    public static PlatformInfoContract Create(PlatformHostOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        return new(
            options.ToContract(),
            [
                new PlatformCapabilityContract(
                    "tenant-configuration-persistence",
                    "disabled",
                    "Tenant and product configuration requires trusted tenant context and tenant database routing, which are not implemented.")
            ]);
    }
}
