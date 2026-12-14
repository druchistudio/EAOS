using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Lifecycle;

/// <summary>
/// Installation state of one module for one application instance.
/// Available and entitled are checks against the registry and caller-supplied grants.
/// They are not collapsed into this state.
/// </summary>
public enum ModuleLifecycleState
{
    Installed = 1,
    Active = 2,
    Deactivated = 3,
    Uninstalled = 4
}

/// <summary>Why a lifecycle operation was rejected.</summary>
public enum ModuleLifecycleErrorCode
{
    InvalidTransition = 1,
    ResolutionFailed = 2,
    ApprovalRequired = 3,
    EntitlementRequired = 4,
    ConfigurationRequired = 5,
    ConfigurationUndeclared = 6,
    BaselineProtected = 7,
    DependencyActive = 8,
    Incompatible = 9,
    Migration = 10,
    NotInstalled = 11,
    Ownership = 12
}

/// <summary>
/// Snapshot of one module installation.
/// Deactivation and uninstall keep <see cref="DataRetained"/> and the recorded migration declarations.
/// </summary>
public sealed class ModuleInstallation
{
    internal ModuleInstallation(
        ApplicationInstanceId instanceId,
        ModuleId moduleId,
        ModuleVersion version,
        ModuleLifecycleState state,
        ModuleMembership membership,
        bool dataRetained,
        string schemaBoundaryId,
        IReadOnlyList<string> recordedMigrations,
        IReadOnlyList<string> configuredIds,
        IReadOnlyList<string> grantedEntitlementIds,
        IReadOnlyList<ModuleId> dependencyIds)
    {
        InstanceId = instanceId;
        ModuleId = moduleId;
        Version = version;
        State = state;
        Membership = membership;
        DataRetained = dataRetained;
        Operational = state == ModuleLifecycleState.Active;
        SchemaBoundaryId = schemaBoundaryId;
        RecordedMigrations = recordedMigrations;
        ConfiguredIds = configuredIds;
        GrantedEntitlementIds = grantedEntitlementIds;
        DependencyIds = dependencyIds;
    }

    public ApplicationInstanceId InstanceId { get; }
    public ModuleId ModuleId { get; }
    public ModuleVersion Version { get; }
    public ModuleLifecycleState State { get; }
    public ModuleMembership Membership { get; }
    public bool DataRetained { get; }
    public bool Operational { get; }
    public string SchemaBoundaryId { get; }
    public IReadOnlyList<string> RecordedMigrations { get; }
    public IReadOnlyList<string> ConfiguredIds { get; }
    public IReadOnlyList<string> GrantedEntitlementIds { get; }
    public IReadOnlyList<ModuleId> DependencyIds { get; }
}

/// <summary>Result of one lifecycle operation. A failure leaves the previous instance state in place.</summary>
public sealed class ModuleLifecycleResult
{
    internal ModuleLifecycleResult(
        bool succeeded,
        ModuleLifecycleErrorCode? error,
        string message,
        IReadOnlyList<ModuleId> affectedModules)
    {
        Succeeded = succeeded;
        Error = error;
        Message = message;
        AffectedModules = affectedModules;
    }

    public bool Succeeded { get; }
    public ModuleLifecycleErrorCode? Error { get; }
    public string Message { get; }
    public IReadOnlyList<ModuleId> AffectedModules { get; }
}

/// <summary>
/// Whether a declared permission may be used.
/// A deactivated module keeps its data and allows historical read only.
/// </summary>
public sealed class ModuleAccessResult
{
    internal ModuleAccessResult(bool allowed, string reason, bool dataRetained)
    {
        Allowed = allowed;
        Reason = reason;
        DataRetained = dataRetained;
    }

    public bool Allowed { get; }
    public string Reason { get; }
    public bool DataRetained { get; }
}
