namespace EAOS.Contracts.Platform;

/// <summary>
/// Stable, non-secret identity metadata describing the platform host and the product
/// currently composed by that host. Identifiers are machine-facing; names are display-facing.
/// </summary>
public sealed record PlatformHostIdentityContract(
    string PlatformId,
    string PlatformName,
    string ProductId,
    string ProductName);

/// <summary>
/// Describes a host capability without implying that a disabled capability is permanently
/// unsupported. Status values are: enabled, disabled, preview, and unavailable.
/// </summary>
public sealed record PlatformCapabilityContract(
    string Id,
    string Status,
    string? Reason = null);

/// <summary>
/// Additive platform information contract. Existing /api/v1/platform/info top-level
/// fields remain available while clients migrate to this structured representation.
/// </summary>
public sealed record PlatformInfoContract(
    PlatformHostIdentityContract Identity,
    IReadOnlyList<PlatformCapabilityContract> Capabilities);
