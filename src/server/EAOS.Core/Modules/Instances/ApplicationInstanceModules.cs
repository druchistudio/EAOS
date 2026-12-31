using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Instances;

/// <summary>
/// Application-instance module selection for Commerce.
/// Selection, installation, configuration, activation, upgrade, and deactivation
/// go through <see cref="ModuleRegistry"/>, <see cref="ModuleDependencyResolver"/>, and <see cref="ModuleLifecycle"/>.
/// A branch or store inherits the instance module set and may store location configuration ids.
/// It does not receive a module licence. State is in memory because no module-selection store is approved.
/// Subscription grants and permissions are taken from the trusted server scope for the call.
/// </summary>
public sealed class ApplicationInstanceModules
{
    private readonly ModuleRegistry _registry;
    private readonly Dictionary<string, InstanceSelection> _instances = new(StringComparer.Ordinal);

    public ApplicationInstanceModules(ModuleRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        _registry = registry;
        Lifecycle = new ModuleLifecycle(registry);
    }

    public ModuleRegistry Registry => _registry;
    public ModuleLifecycle Lifecycle { get; }

    public ModuleSelectionResult Select(
        ModuleAuthorizationScope scope,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        IReadOnlyList<ModuleId>? optionalModules)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        var requested = NormalizeOptional(optionalModules, out var invalid);
        if (requested is null)
            return invalid!;

        var current = Peek(scope);
        var trial = new HashSet<string>(current, StringComparer.Ordinal);
        foreach (var module in requested)
        {
            if (!RequiresApproval(module))
                trial.Add(module.Value);
        }

        var resolution = Resolve(trial);
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return ResolutionRejected(resolution);
        if (resolution.InstallationOrder.Count == 0 && resolution.PendingApprovals.Count == 0)
            return Applied("No modules are selected.", []);

        var installed = Lifecycle.InstallChanges(scope.Instance, applicationVersion, contractVersion, resolution);
        if (!installed.Succeeded)
            return FromLifecycle(installed);

        var state = StateFor(scope);
        foreach (var module in requested)
        {
            if (RequiresApproval(module))
                state.PendingRequested.Add(module.Value);
            else
            {
                state.Selected.Add(module.Value);
                state.Retained.Remove(module.Value);
            }
        }

        RememberPending(state, resolution);
        var pending = PendingIds(state);
        if (pending.Count > 0)
            return Pending(installed.Message, installed.AffectedModules, pending);
        return Applied(installed.Message, installed.AffectedModules);
    }

    public ModuleSelectionResult ApprovePaidDependency(
        ModuleAuthorizationScope scope,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        ModuleId moduleId)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        RequireModule(moduleId);
        if (!_instances.TryGetValue(scope.Instance.Id.Value, out var state) || !state.PendingRequested.Contains(moduleId.Value))
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{moduleId.Value}' is not waiting for customer approval.");
        if (!RequiresApproval(moduleId))
            return Rejected(ModuleSelectionErrorCode.ApprovalRequired, $"Module '{moduleId.Value}' does not require customer approval.");

        var trial = new HashSet<string>(state.Selected, StringComparer.Ordinal) { moduleId.Value };
        var resolution = Resolve(trial);
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return ResolutionRejected(resolution);

        var installed = Lifecycle.InstallChanges(scope.Instance, applicationVersion, contractVersion, resolution);
        if (!installed.Succeeded)
            return FromLifecycle(installed);

        state.Selected.Add(moduleId.Value);
        state.PendingRequested.Remove(moduleId.Value);
        state.Retained.Remove(moduleId.Value);
        RememberPending(state, resolution);
        var pending = PendingIds(state);
        if (pending.Count > 0)
            return Pending($"Approved module '{moduleId.Value}'. " + installed.Message, installed.AffectedModules, pending);
        return Applied($"Approved module '{moduleId.Value}'. " + installed.Message, installed.AffectedModules);
    }

    public ModuleSelectionResult Configure(
        ModuleAuthorizationScope scope,
        ModuleId moduleId,
        IReadOnlyList<string>? configurationIds)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        RequireModule(moduleId);
        if (!KnownToInstance(scope, moduleId))
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{moduleId.Value}' is not selected for this application instance.");
        return FromLifecycle(Lifecycle.Configure(scope.Instance, moduleId, configurationIds));
    }

    public ModuleSelectionResult Activate(
        ModuleAuthorizationScope scope,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        if (!BaselineInstalled(scope))
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, "Select the Commerce modules before activation.");

        var resolution = Resolve(Peek(scope));
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return ResolutionRejected(resolution);

        var affected = new List<ModuleId>();
        foreach (var moduleId in resolution.InstallationOrder)
        {
            if (Lifecycle.DependsOnPendingApproval(resolution, moduleId))
                continue;
            if (Lifecycle.TryGet(scope.Instance, moduleId, out var installation) && installation!.State == ModuleLifecycleState.Active)
                continue;
            var selected = Find(resolution, moduleId);
            if (selected is null || !Registry.TryGet(moduleId, selected.Version, out var manifest))
                return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{moduleId.Value}' is not registered at the resolved version.");
            if (!Lifecycle.Supports(manifest, scope.Instance.ApplicationId, applicationVersion, contractVersion))
                return Rejected(ModuleSelectionErrorCode.Incompatible, $"Module '{moduleId.Value}' {selected.Version} is not compatible with application '{scope.Instance.ApplicationId.Value}' {applicationVersion}.");
            var activated = Lifecycle.Activate(scope.Instance, moduleId, resolution, scope.SubscriptionEntitlements);
            if (!activated.Succeeded)
                return FromLifecycle(activated);
            affected.Add(moduleId);
        }

        var state = StateFor(scope);

        RememberPending(state, resolution);
        var pending = PendingIds(state);
        if (pending.Count > 0)
            return Pending("Activated modules that do not depend on an unapproved paid module.", affected, pending);
        return Applied("Activated the selected modules.", affected);
    }

    public ModuleSelectionResult Upgrade(
        ModuleAuthorizationScope scope,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        if (!BaselineInstalled(scope))
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, "Select the Commerce modules before upgrade.");

        var state = StateFor(scope);
        var resolution = Resolve(state.Selected);
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return ResolutionRejected(resolution);
        RememberPending(state, resolution);
        var pending = PendingIds(state);
        if (pending.Count > 0)
            return Pending("Upgrade waits until every paid dependency has explicit customer approval.", [], pending);

        var affected = new List<ModuleId>();
        foreach (var moduleId in resolution.InstallationOrder)
        {
            if (!Lifecycle.TryGet(scope.Instance, moduleId, out var installation) || installation!.State == ModuleLifecycleState.Uninstalled)
                continue;
            var selected = Find(resolution, moduleId);
            if (selected is null || !Registry.TryGet(moduleId, selected.Version, out var manifest))
                return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{moduleId.Value}' is not registered at the resolved version.");
            if (!Lifecycle.Supports(manifest, scope.Instance.ApplicationId, applicationVersion, contractVersion))
                return Rejected(ModuleSelectionErrorCode.Incompatible, $"Module '{moduleId.Value}' {selected.Version} is not compatible with application '{scope.Instance.ApplicationId.Value}' {applicationVersion}.");
            if (SemanticVersion.Compare(selected.Version.Value, installation.Version.Value) <= 0)
                continue;
            var upgraded = Lifecycle.Upgrade(scope.Instance, moduleId, applicationVersion, contractVersion, resolution);
            if (!upgraded.Succeeded)
                return FromLifecycle(upgraded);
            affected.Add(moduleId);
        }

        return Applied(affected.Count == 0 ? "Selected modules are already at the resolved versions." : "Upgraded selected modules.", affected);
    }

    public ModuleSelectionResult Deactivate(ModuleAuthorizationScope scope, ModuleId moduleId)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        RequireModule(moduleId);
        if (CommerceModuleBaseline.Contains(moduleId))
            return Rejected(ModuleSelectionErrorCode.BaselineProtected, $"Module '{moduleId.Value}' is a mandatory Commerce baseline module and cannot be deactivated.");
        if (!_instances.TryGetValue(scope.Instance.Id.Value, out var state)
            || (!state.Selected.Contains(moduleId.Value) && !state.PendingRequested.Contains(moduleId.Value)))
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{moduleId.Value}' is not selected for this application instance.");

        if (Lifecycle.TryGet(scope.Instance, moduleId, out var installation) && installation!.State == ModuleLifecycleState.Active)
        {
            var deactivated = Lifecycle.Deactivate(scope.Instance, moduleId);
            if (!deactivated.Succeeded)
                return FromLifecycle(deactivated);
        }

        state.Selected.Remove(moduleId.Value);
        state.PendingRequested.Remove(moduleId.Value);
        if (Lifecycle.TryGet(scope.Instance, moduleId, out installation))
            state.Retained.Add(moduleId.Value);
        return Applied($"Deactivated module '{moduleId.Value}'. Module data is retained.", [moduleId]);
    }

    public ModuleSelectionResult ConfigureLocation(
        ModuleAuthorizationScope scope,
        ApplicationLocation location,
        ModuleId moduleId,
        IReadOnlyList<string>? configurationIds)
    {
        var denied = Guard(scope);
        if (denied is not null)
            return denied;
        ArgumentNullException.ThrowIfNull(location);
        RequireModule(moduleId);
        ArgumentNullException.ThrowIfNull(configurationIds);
        if (!Lifecycle.TryGet(scope.Instance, moduleId, out var installation) || installation!.State == ModuleLifecycleState.Uninstalled)
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Install module '{moduleId.Value}' on the application instance before storing location configuration.");
        if (!Registry.TryGet(moduleId, installation.Version, out var manifest))
            return Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{moduleId.Value}' {installation.Version} is not registered.");

        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (var declaration in manifest.Configuration)
            declared.Add(declaration.ConfigurationId);
        var accepted = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var configurationId in configurationIds)
        {
            if (string.IsNullOrWhiteSpace(configurationId) || !declared.Contains(configurationId))
                return Rejected(ModuleSelectionErrorCode.ConfigurationUndeclared, $"Configuration '{configurationId}' is not declared by module '{moduleId.Value}'.");
            if (!seen.Add(configurationId))
                return Rejected(ModuleSelectionErrorCode.ConfigurationUndeclared, $"Configuration '{configurationId}' is declared more than once.");
            accepted.Add(configurationId);
        }

        var state = StateFor(scope);
        var locationKey = LocationKey(location);
        if (!state.Locations.TryGetValue(locationKey, out var modules))
        {
            modules = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            state.Locations[locationKey] = modules;
        }

        modules[moduleId.Value] = accepted;
        return Applied($"Stored location configuration for module '{moduleId.Value}'. The application-instance module set is unchanged.", [moduleId]);
    }

    public ApplicationInstanceModuleStatus GetStatus(ModuleAuthorizationScope scope, ApplicationLocation? location = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!scope.IsAuthorized)
            return EmptyStatus(scope, location, ModuleSelectionErrorCode.AuthorizationDenied, scope.Denial!);
        if (!CommerceModuleBaseline.AppliesTo(scope.Instance))
            return EmptyStatus(scope, location, ModuleSelectionErrorCode.NotCommerce, $"Module selection applies to the commerce application. Instance '{scope.Instance.Id.Value}' belongs to '{scope.Instance.ApplicationId.Value}'.");

        var state = _instances.TryGetValue(scope.Instance.Id.Value, out var found) ? found : null;
        var selected = state?.Selected ?? new HashSet<string>(StringComparer.Ordinal);
        var resolution = Resolve(selected);
        var ids = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in CommerceModuleBaseline.Modules)
            Add(ids, seen, module.Value);
        foreach (var module in selected.OrderBy(static value => value, StringComparer.Ordinal))
            Add(ids, seen, module);
        if (resolution.Status != ModuleResolutionStatus.Failed)
        {
            foreach (var module in resolution.Modules)
            {
                if (module.IsAuthorized)
                    Add(ids, seen, module.Id.Value);
            }
        }

        if (state is not null)
        {
            foreach (var module in state.Retained.OrderBy(static value => value, StringComparer.Ordinal))
                Add(ids, seen, module);
        }

        var locationModules = location is null || state is null
            ? null
            : state.Locations.TryGetValue(LocationKey(location), out var configured) ? configured : null;
        var modules = new List<InstanceModuleStatus>(ids.Count);
        foreach (var id in ids)
            modules.Add(Describe(scope, id, selected, resolution, locationModules));

        return new ApplicationInstanceModuleStatus(
            scope.Instance.Id,
            scope.Instance.ApplicationId.Value,
            location?.Id,
            location?.Kind,
            location is not null,
            modules,
            DisplayPending(state, resolution),
            null,
            null);
    }

    public ModuleAccessResult Authorize(ModuleAuthorizationScope scope, ModuleId moduleId, ModulePermission permission)
    {
        ArgumentNullException.ThrowIfNull(scope);
        RequireModule(moduleId);
        if (!Enum.IsDefined(permission))
            throw new ArgumentException("Permission is not in the approved catalogue.", nameof(permission));
        if (!scope.IsAuthorized)
            return new ModuleAccessResult(false, scope.Denial!, false);
        if (!CommerceModuleBaseline.AppliesTo(scope.Instance))
            return new ModuleAccessResult(false, "Module access applies to the commerce application.", false);
        if (permission == ModulePermission.VisibleInMenu)
            return new ModuleAccessResult(false, "menu-visibility-only", DataRetained(scope, moduleId));
        if (!scope.GrantedPermissions.Contains(permission))
            return new ModuleAccessResult(false, "permission-not-granted", DataRetained(scope, moduleId));
        return Lifecycle.Evaluate(scope.Instance, moduleId, permission, scope.SubscriptionEntitlements);
    }

    private InstanceModuleStatus Describe(
        ModuleAuthorizationScope scope,
        string moduleId,
        HashSet<string> selected,
        ModuleResolutionResult resolution,
        Dictionary<string, List<string>>? locationModules)
    {
        var id = ModuleId.Parse(moduleId);
        Lifecycle.TryGet(scope.Instance, id, out var installation);
        var resolved = Find(resolution, id);
        var locationConfiguration = locationModules is not null && locationModules.TryGetValue(moduleId, out var values)
            ? (IReadOnlyList<string>)values
            : [];
        return new InstanceModuleStatus(
            id,
            installation?.Version.ToString() ?? resolved?.Version.ToString(),
            installation?.State,
            installation?.Membership ?? (CommerceModuleBaseline.Contains(id) ? ModuleMembership.MandatoryBaseline : resolved?.Membership),
            CommerceModuleBaseline.Contains(id) || selected.Contains(moduleId),
            installation?.Operational ?? false,
            installation?.DataRetained ?? false,
            installation?.SchemaBoundaryId,
            installation?.RecordedMigrations ?? [],
            installation?.ConfiguredIds ?? [],
            locationConfiguration);
    }

    private bool BaselineInstalled(ModuleAuthorizationScope scope)
    {
        if (CommerceModuleBaseline.Modules.Count == 0)
            return true;
        foreach (var module in CommerceModuleBaseline.Modules)
        {
            if (Lifecycle.TryGet(scope.Instance, module, out var installation) && installation!.State != ModuleLifecycleState.Uninstalled)
                return true;
        }

        return false;
    }

    private bool KnownToInstance(ModuleAuthorizationScope scope, ModuleId moduleId)
    {
        if (CommerceModuleBaseline.Contains(moduleId))
            return true;
        if (_instances.TryGetValue(scope.Instance.Id.Value, out var state)
            && (state.Selected.Contains(moduleId.Value) || state.Retained.Contains(moduleId.Value)))
            return true;
        return Lifecycle.TryGet(scope.Instance, moduleId, out var installation) && installation!.State != ModuleLifecycleState.Uninstalled;
    }

    private bool DataRetained(ModuleAuthorizationScope scope, ModuleId moduleId) =>
        Lifecycle.TryGet(scope.Instance, moduleId, out var installation)
        && installation!.DataRetained
        && installation.State != ModuleLifecycleState.Uninstalled;

    private HashSet<string> Peek(ModuleAuthorizationScope scope) =>
        _instances.TryGetValue(scope.Instance.Id.Value, out var state)
            ? state.Selected
            : new HashSet<string>(StringComparer.Ordinal);

    private InstanceSelection StateFor(ModuleAuthorizationScope scope)
    {
        if (!_instances.TryGetValue(scope.Instance.Id.Value, out var state))
        {
            state = new InstanceSelection();
            _instances[scope.Instance.Id.Value] = state;
        }

        return state;
    }

    private ModuleResolutionResult Resolve(IEnumerable<string> selected) =>
        ModuleDependencyResolver.Resolve(
            _registry,
            CommerceModuleBaseline.Modules,
            selected.Select(ModuleId.Parse).ToArray());

    private bool RequiresApproval(ModuleId moduleId)
    {
        foreach (var manifest in _registry.Find(moduleId))
        {
            if (manifest.License.RequiresCustomerApproval)
                return true;
        }

        return false;
    }

    private static void RememberPending(InstanceSelection state, ModuleResolutionResult resolution)
    {
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return;
        foreach (var pending in resolution.PendingApprovals)
            state.PendingRequested.Add(pending.ModuleId.Value);
        state.PendingRequested.ExceptWith(state.Selected);
    }

    private static List<ModuleId> PendingIds(InstanceSelection state)
    {
        var ids = state.PendingRequested.ToList();
        ids.Sort(StringComparer.Ordinal);
        return ids.Select(ModuleId.Parse).ToList();
    }

    private static List<ModuleId> DisplayPending(InstanceSelection? state, ModuleResolutionResult resolution)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (state is not null)
        {
            foreach (var id in state.PendingRequested)
                ids.Add(id);
        }

        if (resolution.Status != ModuleResolutionStatus.Failed)
        {
            foreach (var pending in resolution.PendingApprovals)
                ids.Add(pending.ModuleId.Value);
        }

        if (state is not null)
            ids.ExceptWith(state.Selected);
        var ordered = ids.ToList();
        ordered.Sort(StringComparer.Ordinal);
        return ordered.Select(ModuleId.Parse).ToList();
    }

    private static List<ModuleId>? NormalizeOptional(IReadOnlyList<ModuleId>? optionalModules, out ModuleSelectionResult? error)
    {
        ArgumentNullException.ThrowIfNull(optionalModules);
        var requested = new List<ModuleId>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in optionalModules)
        {
            if (!module.IsAssigned)
            {
                error = Rejected(ModuleSelectionErrorCode.InvalidSelection, "Module id is required.");
                return null;
            }

            if (CommerceModuleBaseline.Contains(module))
            {
                error = Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{module.Value}' is already a mandatory Commerce baseline module.");
                return null;
            }

            if (!seen.Add(module.Value))
            {
                error = Rejected(ModuleSelectionErrorCode.InvalidSelection, $"Module '{module.Value}' is selected more than once.");
                return null;
            }

            requested.Add(module);
        }

        error = null;
        return requested;
    }

    private static ModuleSelectionResult? Guard(ModuleAuthorizationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!scope.IsAuthorized)
            return Rejected(ModuleSelectionErrorCode.AuthorizationDenied, scope.Denial!);
        if (!CommerceModuleBaseline.AppliesTo(scope.Instance))
            return Rejected(ModuleSelectionErrorCode.NotCommerce, $"Module selection applies to the commerce application. Instance '{scope.Instance.Id.Value}' belongs to '{scope.Instance.ApplicationId.Value}'.");
        return null;
    }

    private static ResolvedModule? Find(ModuleResolutionResult resolution, ModuleId moduleId)
    {
        foreach (var module in resolution.Modules)
        {
            if (module.Id == moduleId)
                return module;
        }

        return null;
    }

    private static void Add(List<string> ids, HashSet<string> seen, string id)
    {
        if (seen.Add(id))
            ids.Add(id);
    }

    private static string LocationKey(ApplicationLocation location) => location.Kind + ":" + location.Id;

    private static void RequireModule(ModuleId moduleId)
    {
        if (!moduleId.IsAssigned)
            throw new ArgumentException("Module id is required.", nameof(moduleId));
    }

    private static ModuleSelectionResult FromLifecycle(ModuleLifecycleResult result)
    {
        if (result.Succeeded)
            return Applied(result.Message, result.AffectedModules);
        return Rejected(Map(result.Error), result.Message);
    }

    private static ModuleSelectionErrorCode Map(ModuleLifecycleErrorCode? error) => error switch
    {
        ModuleLifecycleErrorCode.ResolutionFailed => ModuleSelectionErrorCode.ResolutionFailed,
        ModuleLifecycleErrorCode.ApprovalRequired => ModuleSelectionErrorCode.ApprovalRequired,
        ModuleLifecycleErrorCode.EntitlementRequired => ModuleSelectionErrorCode.EntitlementRequired,
        ModuleLifecycleErrorCode.ConfigurationRequired => ModuleSelectionErrorCode.ConfigurationRequired,
        ModuleLifecycleErrorCode.ConfigurationUndeclared => ModuleSelectionErrorCode.ConfigurationUndeclared,
        ModuleLifecycleErrorCode.BaselineProtected => ModuleSelectionErrorCode.BaselineProtected,
        ModuleLifecycleErrorCode.DependencyActive => ModuleSelectionErrorCode.DependencyFailed,
        ModuleLifecycleErrorCode.Incompatible => ModuleSelectionErrorCode.Incompatible,
        ModuleLifecycleErrorCode.Migration => ModuleSelectionErrorCode.Migration,
        _ => ModuleSelectionErrorCode.InvalidSelection
    };

    private static ModuleSelectionResult ResolutionRejected(ModuleResolutionResult resolution) =>
        Rejected(
            ModuleSelectionErrorCode.ResolutionFailed,
            resolution.Diagnostics.Count == 0
                ? "Module selection requires a successful dependency resolution."
                : resolution.Diagnostics[0].Message);

    private static ModuleSelectionResult Applied(string message, IReadOnlyList<ModuleId> affected) =>
        new(ModuleSelectionStatus.Applied, null, message, affected, []);

    private static ModuleSelectionResult Pending(string message, IReadOnlyList<ModuleId> affected, IReadOnlyList<ModuleId> pending) =>
        new(ModuleSelectionStatus.PendingApproval, ModuleSelectionErrorCode.ApprovalRequired, message, affected, pending);

    private static ModuleSelectionResult Rejected(ModuleSelectionErrorCode code, string message) =>
        new(ModuleSelectionStatus.Rejected, code, message, [], []);

    private static ApplicationInstanceModuleStatus EmptyStatus(
        ModuleAuthorizationScope scope,
        ApplicationLocation? location,
        ModuleSelectionErrorCode error,
        string message) =>
        new(
            scope.Instance.Id,
            scope.Instance.ApplicationId.Value,
            location?.Id,
            location?.Kind,
            false,
            [],
            [],
            error,
            message);

    private sealed class InstanceSelection
    {
        public HashSet<string> Selected { get; } = new(StringComparer.Ordinal);
        public HashSet<string> PendingRequested { get; } = new(StringComparer.Ordinal);
        public HashSet<string> Retained { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, Dictionary<string, List<string>>> Locations { get; } = new(StringComparer.Ordinal);
    }
}
