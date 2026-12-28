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

    public PlatformHostIdentityContract ToContract() =>
        new(PlatformId, PlatformName, ProductId, ProductName);
}

/// <summary>
/// Creates the additive structured platform information while preserving legacy endpoint fields.
/// Capability state is intentionally explicit and machine-readable.
/// </summary>
internal static class PlatformInfoContractFactory
{
    public static PlatformInfoContract Create(PlatformHostOptions options) =>
        new(
            options.ToContract(),
            [
                new PlatformCapabilityContract(
                    "tenant-configuration-persistence",
                    "disabled",
                    "Tenant and product configuration requires trusted tenant context and tenant database routing, which are not implemented.")
            ]);
}
