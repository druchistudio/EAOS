using EAOS.Contracts.Modules;

namespace EAOS.ModulePlatform.Resolution;

/// <summary>
/// Outcome of a read-only resolution.
/// <see cref="PendingApproval"/> means a valid graph contains an additional priced dependency
/// that the caller did not select. That dependency is not authorized.
/// </summary>
public enum ModuleResolutionStatus
{
    Resolved = 1,
    PendingApproval = 2,
    Failed = 3
}

/// <summary>Why a module is in the resolved set. Mandatory baseline outranks an already-selected module.</summary>
public enum ModuleMembership
{
    MandatoryBaseline = 1,
    AlreadySelected = 2,
    OptionalDependency = 3
}

/// <summary>
/// Whether resolution authorizes the module.
/// Pending and blocked modules are reported and are not installation instructions.
/// </summary>
public enum ModuleAuthorization
{
    Authorized = 1,
    PendingCustomerApproval = 2,
    BlockedByPendingApproval = 3
}

/// <summary>Machine-readable resolution failure.</summary>
public enum ModuleResolutionDiagnosticCode
{
    Missing = 1,
    Incompatible = 2,
    Conflict = 3,
    Cycle = 4
}

/// <summary>One selected module version. Authorization is not activation.</summary>
public sealed class ResolvedModule
{
    internal ResolvedModule(
        ModuleId id,
        ModuleVersion version,
        ModuleMembership membership,
        ModuleAuthorization authorization,
        bool requiresCustomerApproval,
        decimal? priceAmount,
        string? currencyCode,
        IReadOnlyList<string> requiredEntitlementIds,
        IReadOnlyList<ModuleId> dependencyPath)
    {
        Id = id;
        Version = version;
        Membership = membership;
        Authorization = authorization;
        RequiresCustomerApproval = requiresCustomerApproval;
        PriceAmount = priceAmount;
        CurrencyCode = currencyCode;
        RequiredEntitlementIds = requiredEntitlementIds;
        DependencyPath = dependencyPath;
    }

    public ModuleId Id { get; }
    public ModuleVersion Version { get; }
    public ModuleMembership Membership { get; }
    public ModuleAuthorization Authorization { get; }
    public bool IsAuthorized => Authorization == ModuleAuthorization.Authorized;
    public bool RequiresCustomerApproval { get; }
    public decimal? PriceAmount { get; }
    public string? CurrencyCode { get; }
    public IReadOnlyList<string> RequiredEntitlementIds { get; }
    public IReadOnlyList<ModuleId> DependencyPath { get; }
}

/// <summary>A dependency edge in the resolved graph. The selected version is the dependency's version.</summary>
public sealed class ModuleDependencyEdge
{
    internal ModuleDependencyEdge(ModuleId consumerId, ModuleId dependencyId, string versionRange, ModuleVersion selectedVersion)
    {
        ConsumerId = consumerId;
        DependencyId = dependencyId;
        VersionRange = versionRange;
        SelectedVersion = selectedVersion;
    }

    public ModuleId ConsumerId { get; }
    public ModuleId DependencyId { get; }
    public string VersionRange { get; }
    public ModuleVersion SelectedVersion { get; }
}

/// <summary>
/// An additional dependency whose manifest requires explicit customer approval.
/// Presence in this list does not authorize, install, or charge the module.
/// </summary>
public sealed class ModulePendingApproval
{
    internal ModulePendingApproval(
        ModuleId moduleId,
        ModuleVersion version,
        decimal priceAmount,
        string currencyCode,
        IReadOnlyList<string> requiredEntitlementIds,
        IReadOnlyList<ModuleId> dependencyPath)
    {
        ModuleId = moduleId;
        Version = version;
        PriceAmount = priceAmount;
        CurrencyCode = currencyCode;
        RequiredEntitlementIds = requiredEntitlementIds;
        DependencyPath = dependencyPath;
    }

    public ModuleId ModuleId { get; }
    public ModuleVersion Version { get; }
    public decimal PriceAmount { get; }
    public string CurrencyCode { get; }
    public IReadOnlyList<string> RequiredEntitlementIds { get; }
    public IReadOnlyList<ModuleId> DependencyPath { get; }
}

/// <summary>One actionable resolution failure.</summary>
public sealed class ModuleResolutionDiagnostic
{
    internal ModuleResolutionDiagnostic(
        ModuleResolutionDiagnosticCode code,
        ModuleId moduleId,
        IReadOnlyList<ModuleId> path,
        IReadOnlyList<string> ranges,
        string message)
    {
        Code = code;
        ModuleId = moduleId;
        Path = path;
        Ranges = ranges;
        Message = message;
    }

    public ModuleResolutionDiagnosticCode Code { get; }
    public ModuleId ModuleId { get; }
    public IReadOnlyList<ModuleId> Path { get; }
    public IReadOnlyList<string> Ranges { get; }
    public string Message { get; }
}

/// <summary>
/// Read-only resolution output.
/// <see cref="InstallationOrder"/> lists authorized modules with prerequisites first.
/// It is empty when resolution fails. A pending-approval result does not authorize priced dependencies.
/// </summary>
public sealed class ModuleResolutionResult
{
    internal ModuleResolutionResult(
        ModuleResolutionStatus status,
        IReadOnlyList<ResolvedModule> modules,
        IReadOnlyList<ModuleId> installationOrder,
        IReadOnlyList<ModuleDependencyEdge> edges,
        IReadOnlyList<ModulePendingApproval> pendingApprovals,
        IReadOnlyList<ModuleResolutionDiagnostic> diagnostics)
    {
        Status = status;
        Modules = modules;
        InstallationOrder = installationOrder;
        Edges = edges;
        PendingApprovals = pendingApprovals;
        Diagnostics = diagnostics;
    }

    public ModuleResolutionStatus Status { get; }
    public IReadOnlyList<ResolvedModule> Modules { get; }
    public IReadOnlyList<ModuleId> InstallationOrder { get; }
    public IReadOnlyList<ModuleDependencyEdge> Edges { get; }
    public IReadOnlyList<ModulePendingApproval> PendingApprovals { get; }
    public IReadOnlyList<ModuleResolutionDiagnostic> Diagnostics { get; }

    internal static ModuleResolutionResult Failed(ModuleResolutionDiagnostic diagnostic) =>
        new(ModuleResolutionStatus.Failed, [], [], [], [], [diagnostic]);
}
