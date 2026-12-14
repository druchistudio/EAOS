using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Instances;

/// <summary>
/// Commerce baseline from the approved module architecture.
/// These are module ids. They are not plugin ids and they are not branch licences.
/// </summary>
public static class CommerceModuleBaseline
{
    public static ApplicationId ApplicationId { get; } = ApplicationId.Parse("commerce");

    public static IReadOnlyList<ModuleId> Modules { get; } =
    [
        ModuleId.Parse("product-catalogue"),
        ModuleId.Parse("inventory"),
        ModuleId.Parse("purchase"),
        ModuleId.Parse("sales")
    ];

    public static bool AppliesTo(ApplicationInstanceIdentity instance) =>
        instance.ApplicationId == ApplicationId;

    public static bool Contains(ModuleId moduleId)
    {
        foreach (var module in Modules)
        {
            if (module == moduleId)
                return true;
        }

        return false;
    }
}

/// <summary>A branch or store that inherits one application instance. It has no module licence.</summary>
public enum ApplicationLocationKind
{
    Branch = 1,
    Store = 2
}

/// <summary>Location identity under an application instance. The id is not a module selection.</summary>
public sealed class ApplicationLocation
{
    private ApplicationLocation(ApplicationLocationKind kind, string id)
    {
        Kind = kind;
        Id = id;
    }

    public ApplicationLocationKind Kind { get; }
    public string Id { get; }

    public static ApplicationLocation Create(ApplicationLocationKind kind, string? id)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentException("Location kind is not valid.", nameof(kind));
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(id))
            throw new ArgumentException("Location id must be a stable identifier.", nameof(id));
        return new ApplicationLocation(kind, id!.Trim());
    }
}

/// <summary>
/// Trusted server authorization for one application instance.
/// Entitlements and permissions are the grants the server already resolved.
/// A browser token and a mismatched tenant, application, or instance are not grants.
/// </summary>
public sealed class ModuleAuthorizationScope
{
    private ModuleAuthorizationScope(
        ApplicationInstanceIdentity instance,
        TrustedServerContext trusted,
        IReadOnlyList<string> subscriptionEntitlements,
        IReadOnlyList<ModulePermission> grantedPermissions,
        string? denial)
    {
        Instance = instance;
        Trusted = trusted;
        SubscriptionEntitlements = subscriptionEntitlements;
        GrantedPermissions = grantedPermissions;
        Denial = denial;
    }

    public ApplicationInstanceIdentity Instance { get; }
    public TrustedServerContext Trusted { get; }
    public IReadOnlyList<string> SubscriptionEntitlements { get; }
    public IReadOnlyList<ModulePermission> GrantedPermissions { get; }
    public string? Denial { get; }
    public bool IsAuthorized => Denial is null;

    public static ModuleAuthorizationScope Create(
        ApplicationInstanceIdentity instance,
        TrustedServerContext trusted,
        ClientSuppliedContext? client,
        IReadOnlyList<string>? subscriptionEntitlements,
        IReadOnlyList<ModulePermission>? grantedPermissions)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(trusted);
        ArgumentNullException.ThrowIfNull(subscriptionEntitlements);
        ArgumentNullException.ThrowIfNull(grantedPermissions);
        if (string.IsNullOrWhiteSpace(trusted.TenantId)
            || string.IsNullOrWhiteSpace(trusted.ApplicationId)
            || string.IsNullOrWhiteSpace(trusted.ApplicationInstanceId)
            || string.IsNullOrWhiteSpace(trusted.UserId))
            throw new ArgumentException("Trusted server context is incomplete.", nameof(trusted));

        var entitlements = new List<string>();
        var seenEntitlements = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entitlementId in subscriptionEntitlements)
        {
            if (string.IsNullOrWhiteSpace(entitlementId))
                throw new ArgumentException("Entitlement id is required.", nameof(subscriptionEntitlements));
            if (!seenEntitlements.Add(entitlementId))
                throw new ArgumentException($"Entitlement '{entitlementId}' is supplied more than once.", nameof(subscriptionEntitlements));
            entitlements.Add(entitlementId);
        }

        var permissions = new List<ModulePermission>();
        var seenPermissions = new HashSet<ModulePermission>();
        foreach (var permission in grantedPermissions)
        {
            if (!Enum.IsDefined(permission))
                throw new ArgumentException("Permission is not in the approved catalogue.", nameof(grantedPermissions));
            if (!seenPermissions.Add(permission))
                throw new ArgumentException($"Permission '{permission}' is supplied more than once.", nameof(grantedPermissions));
            permissions.Add(permission);
        }

        string? denial = null;
        if (!string.IsNullOrEmpty(client?.AccessToken))
            denial = "A browser-supplied access token is not authorization.";
        else if (client?.TenantId is { } tenant && !string.Equals(tenant, trusted.TenantId, StringComparison.Ordinal))
            denial = "Browser-supplied tenant does not match the trusted context.";
        else if (client?.ApplicationId is { } application && !string.Equals(application, trusted.ApplicationId, StringComparison.Ordinal))
            denial = "Browser-supplied application does not match the trusted context.";
        else if (!string.Equals(trusted.TenantId, instance.TenantId.Value, StringComparison.Ordinal))
            denial = "Trusted tenant does not match the application instance.";
        else if (!string.Equals(trusted.ApplicationId, instance.ApplicationId.Value, StringComparison.Ordinal))
            denial = "Trusted application does not match the application instance.";
        else if (!string.Equals(trusted.ApplicationInstanceId, instance.Id.Value, StringComparison.Ordinal))
            denial = "Trusted application instance does not match the requested instance.";

        return new ModuleAuthorizationScope(instance, trusted, entitlements, permissions, denial);
    }
}

/// <summary>Outcome of an application-instance module operation.</summary>
public enum ModuleSelectionStatus
{
    Applied = 1,
    PendingApproval = 2,
    Rejected = 3
}

/// <summary>Why an application-instance module operation was rejected or left pending.</summary>
public enum ModuleSelectionErrorCode
{
    AuthorizationDenied = 1,
    NotCommerce = 2,
    InvalidSelection = 3,
    BaselineProtected = 4,
    ResolutionFailed = 5,
    ApprovalRequired = 6,
    EntitlementRequired = 7,
    ConfigurationRequired = 8,
    ConfigurationUndeclared = 9,
    DependencyFailed = 10,
    Incompatible = 11,
    Migration = 12
}

/// <summary>Result of selecting, approving, configuring, activating, upgrading, or deactivating modules.</summary>
public sealed class ModuleSelectionResult
{
    internal ModuleSelectionResult(
        ModuleSelectionStatus status,
        ModuleSelectionErrorCode? error,
        string message,
        IReadOnlyList<ModuleId> affectedModules,
        IReadOnlyList<ModuleId> pendingModules)
    {
        Status = status;
        Error = error;
        Message = message;
        AffectedModules = affectedModules;
        PendingModules = pendingModules;
    }

    public ModuleSelectionStatus Status { get; }
    public bool Succeeded => Status == ModuleSelectionStatus.Applied;
    public ModuleSelectionErrorCode? Error { get; }
    public string Message { get; }
    public IReadOnlyList<ModuleId> AffectedModules { get; }
    public IReadOnlyList<ModuleId> PendingModules { get; }
}

/// <summary>One module as seen for an application instance or an inheriting location.</summary>
public sealed class InstanceModuleStatus
{
    internal InstanceModuleStatus(
        ModuleId moduleId,
        string? version,
        ModuleLifecycleState? state,
        ModuleMembership? membership,
        bool selected,
        bool operational,
        bool dataRetained,
        string? schemaBoundaryId,
        IReadOnlyList<string> recordedMigrations,
        IReadOnlyList<string> instanceConfigurationIds,
        IReadOnlyList<string> locationConfigurationIds)
    {
        ModuleId = moduleId;
        Version = version;
        State = state;
        Membership = membership;
        Selected = selected;
        Operational = operational;
        DataRetained = dataRetained;
        SchemaBoundaryId = schemaBoundaryId;
        RecordedMigrations = recordedMigrations;
        InstanceConfigurationIds = instanceConfigurationIds;
        LocationConfigurationIds = locationConfigurationIds;
    }

    public ModuleId ModuleId { get; }
    public string? Version { get; }
    public ModuleLifecycleState? State { get; }
    public ModuleMembership? Membership { get; }
    public bool Selected { get; }
    public bool Operational { get; }
    public bool DataRetained { get; }
    public string? SchemaBoundaryId { get; }
    public IReadOnlyList<string> RecordedMigrations { get; }
    public IReadOnlyList<string> InstanceConfigurationIds { get; }
    public IReadOnlyList<string> LocationConfigurationIds { get; }
}

/// <summary>Module status for one application instance, or for a branch or store that inherits it.</summary>
public sealed class ApplicationInstanceModuleStatus
{
    internal ApplicationInstanceModuleStatus(
        ApplicationInstanceId instanceId,
        string applicationId,
        string? locationId,
        ApplicationLocationKind? locationKind,
        bool inherited,
        IReadOnlyList<InstanceModuleStatus> modules,
        IReadOnlyList<ModuleId> pendingApproval,
        ModuleSelectionErrorCode? error,
        string? message)
    {
        InstanceId = instanceId;
        ApplicationId = applicationId;
        LocationId = locationId;
        LocationKind = locationKind;
        Inherited = inherited;
        Modules = modules;
        PendingApproval = pendingApproval;
        Error = error;
        Message = message;
    }

    public ApplicationInstanceId InstanceId { get; }
    public string ApplicationId { get; }
    public string? LocationId { get; }
    public ApplicationLocationKind? LocationKind { get; }
    public bool Inherited { get; }
    public IReadOnlyList<InstanceModuleStatus> Modules { get; }
    public IReadOnlyList<ModuleId> PendingApproval { get; }
    public ModuleSelectionErrorCode? Error { get; }
    public string? Message { get; }
}
