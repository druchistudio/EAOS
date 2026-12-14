using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;

namespace EAOS.ModulePlatform.Lifecycle;

/// <summary>
/// In-memory module lifecycle for application instances.
/// Install, configure, activate, upgrade, deactivate, and uninstall validate the current state
/// and commit only after the operation is accepted.
/// The registry is read through <see cref="ModuleRegistry.TryGet"/>. Dependency decisions come from
/// <see cref="ModuleDependencyResolver"/> results. This type does not resolve ranges again,
/// execute migrations, charge a subscription, or write to a database.
/// </summary>
public sealed class ModuleLifecycle
{
    private readonly ModuleRegistry _registry;
    private readonly Dictionary<string, InstanceModules> _instances = new(StringComparer.Ordinal);

    public ModuleLifecycle(ModuleRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        _registry = registry;
    }

    public ModuleLifecycleResult Install(
        ApplicationInstanceIdentity instance,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        ModuleResolutionResult resolution)
    {
        RequireInstance(instance);
        RequireVersion(applicationVersion, contractVersion);
        ArgumentNullException.ThrowIfNull(resolution);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;

        if (resolution.Status == ModuleResolutionStatus.Failed)
            return Fail(ModuleLifecycleErrorCode.ResolutionFailed, resolution.Diagnostics.Count == 0
                ? "Install requires a successful dependency resolution."
                : resolution.Diagnostics[0].Message);

        return InstallCore(instance, applicationVersion, contractVersion, resolution, allowExisting: false);
    }

    /// <summary>
    /// Installs authorized modules from a resolution that are not already installed.
    /// An existing installation at the resolved version is left unchanged.
    /// A different installed version is rejected so the caller upgrades it explicitly.
    /// </summary>
    public ModuleLifecycleResult InstallChanges(
        ApplicationInstanceIdentity instance,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        ModuleResolutionResult resolution)
    {
        RequireInstance(instance);
        RequireVersion(applicationVersion, contractVersion);
        ArgumentNullException.ThrowIfNull(resolution);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;
        return InstallCore(instance, applicationVersion, contractVersion, resolution, allowExisting: true);
    }

    /// <summary>
    /// True when an authorized module reaches a dependency the resolution has not authorized.
    /// </summary>
    public bool DependsOnPendingApproval(ModuleResolutionResult resolution, ModuleId moduleId)
    {
        ArgumentNullException.ThrowIfNull(resolution);
        RequireModule(moduleId);
        return RequiresUnapprovedDependency(resolution, moduleId);
    }

    public bool Supports(
        ModuleManifest manifest,
        ApplicationId applicationId,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        RequireVersion(applicationVersion, contractVersion);
        if (!applicationId.IsAssigned)
            throw new ArgumentException("Application id is required.", nameof(applicationId));
        return IsCompatible(manifest, applicationId, applicationVersion, contractVersion);
    }

    private ModuleLifecycleResult InstallCore(
        ApplicationInstanceIdentity instance,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        ModuleResolutionResult resolution,
        bool allowExisting)
    {
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return Fail(ModuleLifecycleErrorCode.ResolutionFailed, resolution.Diagnostics.Count == 0
                ? "Install requires a successful dependency resolution."
                : resolution.Diagnostics[0].Message);

        if (resolution.InstallationOrder.Count == 0)
        {
            return Fail(
                resolution.PendingApprovals.Count > 0
                    ? ModuleLifecycleErrorCode.ApprovalRequired
                    : ModuleLifecycleErrorCode.ResolutionFailed,
                resolution.PendingApprovals.Count > 0
                    ? "The resolution has no authorized module to install. Pending approval excludes: " + Names(resolution.PendingApprovals.Select(item => item.ModuleId)) + "."
                    : "The resolution has no module to install.");
        }

        var existing = Snapshot(instance);
        var prepared = Copy(instance, existing);
        var affected = new List<ModuleId>();
        foreach (var moduleId in resolution.InstallationOrder)
        {
            var selected = Find(resolution, moduleId);
            if (selected is null || !selected.IsAuthorized)
                return Fail(ModuleLifecycleErrorCode.ApprovalRequired, $"Module '{moduleId.Value}' is not authorized for installation.");
            if (!_registry.TryGet(moduleId, selected.Version, out var manifest))
                return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' {selected.Version} is not registered.");
            if (!IsCompatible(manifest, instance.ApplicationId, applicationVersion, contractVersion))
                return Fail(ModuleLifecycleErrorCode.Incompatible, IncompatibleMessage(manifest, instance.ApplicationId, applicationVersion));

            prepared.Modules.TryGetValue(moduleId.Value, out var current);
            if (current is { State: not ModuleLifecycleState.Uninstalled })
            {
                if (!allowExisting)
                    return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' is already installed. Upgrade it instead of installing it again.");
                if (SemanticVersion.Compare(current.Version.Value, selected.Version.Value) != 0)
                    return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' is installed at {current.Version}. Upgrade it to {selected.Version} before installing additional modules.");
                continue;
            }

            if (current is not null && current.SchemaBoundaryId != manifest.Database.SchemaBoundaryId)
                return Fail(ModuleLifecycleErrorCode.Ownership, $"Module '{moduleId.Value}' cannot change database schema boundary '{current.SchemaBoundaryId}'.");
            if (current is not null && MissingMigrations(current, manifest) is { Count: > 0 } removed)
                return Fail(ModuleLifecycleErrorCode.Migration, MigrationRemovedMessage(moduleId, removed));

            prepared.Modules[moduleId.Value] = new ModuleRecord
            {
                Id = manifest.Id,
                Version = manifest.Version,
                State = ModuleLifecycleState.Installed,
                Membership = selected.Membership,
                DataRetained = true,
                SchemaBoundaryId = manifest.Database.SchemaBoundaryId,
                Migrations = MigrationNames(manifest),
                ConfigurationIds = current?.ConfigurationIds ?? [],
                GrantedEntitlementIds = [],
                DependencyIds = DependencyIds(manifest)
            };
            affected.Add(manifest.Id);
        }

        if (affected.Count > 0)
            Commit(instance, prepared);
        var message = "Installed authorized modules.";
        if (resolution.PendingApprovals.Count > 0)
            message += " Pending approval excludes: " + Names(resolution.PendingApprovals.Select(item => item.ModuleId)) + ".";
        return Ok(message, affected);
    }

    public ModuleLifecycleResult Configure(
        ApplicationInstanceIdentity instance,
        ModuleId moduleId,
        IReadOnlyList<string>? configurationIds)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        ArgumentNullException.ThrowIfNull(configurationIds);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;

        var existing = Snapshot(instance);
        if (!existing.TryGetValue(moduleId.Value, out var current) || current.State == ModuleLifecycleState.Uninstalled)
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' must be installed before configuration.");
        if (current.State is not (ModuleLifecycleState.Installed or ModuleLifecycleState.Active or ModuleLifecycleState.Deactivated))
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' cannot be configured while it is {current.State}.");
        if (!_registry.TryGet(moduleId, current.Version, out var manifest))
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' {current.Version} is not registered.");

        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (var declaration in manifest.Configuration)
            declared.Add(declaration.ConfigurationId);

        var accepted = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var configurationId in configurationIds)
        {
            if (string.IsNullOrWhiteSpace(configurationId) || !declared.Contains(configurationId))
                return Fail(ModuleLifecycleErrorCode.ConfigurationUndeclared, $"Configuration '{configurationId}' is not declared by module '{moduleId.Value}'.");
            if (!seen.Add(configurationId))
                return Fail(ModuleLifecycleErrorCode.ConfigurationUndeclared, $"Configuration '{configurationId}' is declared more than once.");
            accepted.Add(configurationId);
        }

        var prepared = Copy(instance, existing);
        prepared.Modules[moduleId.Value] = current.Copy(configurationIds: accepted);
        Commit(instance, prepared);
        return Ok($"Configured module '{moduleId.Value}'.", [moduleId]);
    }

    public ModuleLifecycleResult Activate(
        ApplicationInstanceIdentity instance,
        ModuleId moduleId,
        ModuleResolutionResult resolution,
        IReadOnlyList<string>? grantedEntitlementIds)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        ArgumentNullException.ThrowIfNull(resolution);
        ArgumentNullException.ThrowIfNull(grantedEntitlementIds);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;

        var existing = Snapshot(instance);
        if (!existing.TryGetValue(moduleId.Value, out var current) || current.State == ModuleLifecycleState.Uninstalled)
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' cannot be activated before it is installed.");
        if (current.State == ModuleLifecycleState.Active)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' is already active.");
        if (current.State is not (ModuleLifecycleState.Installed or ModuleLifecycleState.Deactivated))
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' cannot be activated from {current.State}.");
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return Fail(ModuleLifecycleErrorCode.ResolutionFailed, resolution.Diagnostics.Count == 0
                ? "Activation requires a successful dependency resolution."
                : resolution.Diagnostics[0].Message);

        var selected = Find(resolution, moduleId);
        if (selected is null || !selected.IsAuthorized)
            return Fail(ModuleLifecycleErrorCode.ApprovalRequired, $"The resolution does not authorize module '{moduleId.Value}'.");
        if (SemanticVersion.Compare(selected.Version.Value, current.Version.Value) != 0)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"The resolution selects version {selected.Version} but the installed version is {current.Version}. Upgrade before activation.");
        if (RequiresUnapprovedDependency(resolution, moduleId))
            return Fail(ModuleLifecycleErrorCode.ApprovalRequired, "Activation requires customer approval for a paid dependency: " + Names(resolution.PendingApprovals.Select(item => item.ModuleId)) + ".");
        if (!_registry.TryGet(moduleId, current.Version, out var manifest))
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' {current.Version} is not registered.");

        var missingConfiguration = MissingRequiredConfiguration(manifest, current.ConfigurationIds);
        if (missingConfiguration.Count > 0)
            return Fail(ModuleLifecycleErrorCode.ConfigurationRequired, $"Module '{moduleId.Value}' requires configuration {Names(missingConfiguration)}.");

        var grants = NormalizeGrants(grantedEntitlementIds, out var grantError);
        if (grants is null)
            return grantError!;
        var missingEntitlement = MissingEntitlements(manifest, grants);
        if (missingEntitlement.Count > 0)
            return Fail(ModuleLifecycleErrorCode.EntitlementRequired, $"Module '{moduleId.Value}' requires entitlement {Names(missingEntitlement)}.");

        foreach (var edge in resolution.Edges)
        {
            if (edge.ConsumerId != moduleId)
                continue;
            if (!existing.TryGetValue(edge.DependencyId.Value, out var dependency) || dependency.State != ModuleLifecycleState.Active)
                return Fail(ModuleLifecycleErrorCode.DependencyActive, $"Module '{edge.DependencyId.Value}' must be active before '{moduleId.Value}' can be activated.");
            if (SemanticVersion.Compare(dependency.Version.Value, edge.SelectedVersion.Value) != 0)
                return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{edge.DependencyId.Value}' is active at {dependency.Version}, while the resolution requires {edge.SelectedVersion}.");
        }

        var prepared = Copy(instance, existing);
        prepared.Modules[moduleId.Value] = current.Copy(
            state: ModuleLifecycleState.Active,
            grantedEntitlementIds: grants);
        Commit(instance, prepared);
        return Ok($"Activated module '{moduleId.Value}'.", [moduleId]);
    }

    public ModuleLifecycleResult Upgrade(
        ApplicationInstanceIdentity instance,
        ModuleId moduleId,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        ModuleResolutionResult resolution)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        RequireVersion(applicationVersion, contractVersion);
        ArgumentNullException.ThrowIfNull(resolution);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;

        var existing = Snapshot(instance);
        if (!existing.TryGetValue(moduleId.Value, out var current) || current.State == ModuleLifecycleState.Uninstalled)
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' must be installed before it can be upgraded.");
        if (current.State is not (ModuleLifecycleState.Installed or ModuleLifecycleState.Active or ModuleLifecycleState.Deactivated))
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' cannot be upgraded from {current.State}.");
        if (resolution.Status == ModuleResolutionStatus.Failed)
            return Fail(ModuleLifecycleErrorCode.ResolutionFailed, resolution.Diagnostics.Count == 0
                ? "Upgrade requires a successful dependency resolution."
                : resolution.Diagnostics[0].Message);

        var selected = Find(resolution, moduleId);
        if (selected is null || !selected.IsAuthorized)
            return Fail(ModuleLifecycleErrorCode.ApprovalRequired, $"The resolution does not authorize module '{moduleId.Value}'.");
        if (SemanticVersion.Compare(selected.Version.Value, current.Version.Value) <= 0)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' cannot be upgraded from {current.Version} to {selected.Version}.");
        if (!_registry.TryGet(moduleId, selected.Version, out var manifest))
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' {selected.Version} is not registered.");
        if (!IsCompatible(manifest, instance.ApplicationId, applicationVersion, contractVersion))
            return Fail(ModuleLifecycleErrorCode.Incompatible, IncompatibleMessage(manifest, instance.ApplicationId, applicationVersion));
        if (manifest.Database.SchemaBoundaryId != current.SchemaBoundaryId)
            return Fail(ModuleLifecycleErrorCode.Ownership, $"Module '{moduleId.Value}' cannot change database schema boundary '{current.SchemaBoundaryId}'.");

        var removed = MissingMigrations(current, manifest);
        if (removed.Count > 0)
            return Fail(ModuleLifecycleErrorCode.Migration, MigrationRemovedMessage(moduleId, removed));
        if (RequiresUnapprovedDependency(resolution, moduleId))
            return Fail(ModuleLifecycleErrorCode.ApprovalRequired, "Upgrade requires customer approval for a paid dependency: " + Names(resolution.PendingApprovals.Select(item => item.ModuleId)) + ".");

        foreach (var edge in resolution.Edges)
        {
            if (edge.ConsumerId != moduleId)
                continue;
            if (!existing.TryGetValue(edge.DependencyId.Value, out var dependency) || dependency.State == ModuleLifecycleState.Uninstalled)
                return Fail(ModuleLifecycleErrorCode.DependencyActive, $"Install module '{edge.DependencyId.Value}' before upgrading '{moduleId.Value}'.");
            if (current.State == ModuleLifecycleState.Active && dependency.State != ModuleLifecycleState.Active)
                return Fail(ModuleLifecycleErrorCode.DependencyActive, $"Module '{edge.DependencyId.Value}' must be active before '{moduleId.Value}' can be upgraded.");
            if (SemanticVersion.Compare(dependency.Version.Value, edge.SelectedVersion.Value) != 0)
                return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{edge.DependencyId.Value}' is {dependency.Version}, while the resolution requires {edge.SelectedVersion}.");
        }

        var prepared = Copy(instance, existing);
        prepared.Modules[moduleId.Value] = current.Copy(
            version: manifest.Version,
            membership: selected.Membership,
            migrations: MigrationNames(manifest),
            dependencyIds: DependencyIds(manifest));
        Commit(instance, prepared);
        return Ok($"Upgraded module '{moduleId.Value}' to {manifest.Version}.", [moduleId]);
    }

    public ModuleLifecycleResult Deactivate(ApplicationInstanceIdentity instance, ModuleId moduleId)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;

        var existing = Snapshot(instance);
        if (!existing.TryGetValue(moduleId.Value, out var current))
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' is not installed.");
        if (current.State != ModuleLifecycleState.Active)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' cannot be deactivated from {current.State}.");
        if (current.Membership == ModuleMembership.MandatoryBaseline)
            return Fail(ModuleLifecycleErrorCode.BaselineProtected, $"Module '{moduleId.Value}' is a mandatory baseline module and cannot be deactivated.");

        var dependent = ActiveDependent(existing, moduleId);
        if (dependent is not null)
            return Fail(ModuleLifecycleErrorCode.DependencyActive, $"Module '{moduleId.Value}' cannot be deactivated while '{dependent}' is active and depends on it.");

        var prepared = Copy(instance, existing);
        prepared.Modules[moduleId.Value] = current.Copy(state: ModuleLifecycleState.Deactivated);
        Commit(instance, prepared);
        return Ok($"Deactivated module '{moduleId.Value}'. Module data and migration declarations are retained.", [moduleId]);
    }

    public ModuleLifecycleResult Uninstall(ApplicationInstanceIdentity instance, ModuleId moduleId)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        if (BoundToAnotherApplication(instance, out var bound))
            return bound;

        var existing = Snapshot(instance);
        if (!existing.TryGetValue(moduleId.Value, out var current))
            return Fail(ModuleLifecycleErrorCode.NotInstalled, $"Module '{moduleId.Value}' is not installed.");
        if (current.Membership == ModuleMembership.MandatoryBaseline)
            return Fail(ModuleLifecycleErrorCode.BaselineProtected, $"Module '{moduleId.Value}' is a mandatory baseline module and cannot be uninstalled.");

        var dependent = ActiveDependent(existing, moduleId);
        if (dependent is not null)
            return Fail(ModuleLifecycleErrorCode.DependencyActive, $"Module '{moduleId.Value}' cannot be uninstalled while '{dependent}' is active and depends on it.");
        if (current.State == ModuleLifecycleState.Active)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Deactivate module '{moduleId.Value}' before uninstall.");
        if (current.State == ModuleLifecycleState.Uninstalled)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' is already uninstalled. Its data is retained.");
        if (current.State != ModuleLifecycleState.Installed && current.State != ModuleLifecycleState.Deactivated)
            return Fail(ModuleLifecycleErrorCode.InvalidTransition, $"Module '{moduleId.Value}' cannot be uninstalled from {current.State}.");

        var prepared = Copy(instance, existing);
        prepared.Modules[moduleId.Value] = current.Copy(state: ModuleLifecycleState.Uninstalled);
        Commit(instance, prepared);
        return Ok($"Uninstalled module '{moduleId.Value}'. Module data and migration declarations are retained.", [moduleId]);
    }

    public bool TryGet(ApplicationInstanceIdentity instance, ModuleId moduleId, out ModuleInstallation? installation)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        installation = null;
        if (!_instances.TryGetValue(instance.Id.Value, out var modules))
            return false;
        if (!modules.Modules.TryGetValue(moduleId.Value, out var record))
            return false;
        installation = record.Snapshot(instance.Id);
        return true;
    }

    public ModuleAccessResult Evaluate(
        ApplicationInstanceIdentity instance,
        ModuleId moduleId,
        ModulePermission permission,
        IReadOnlyList<string>? grantedEntitlementIds)
    {
        RequireInstance(instance);
        RequireModule(moduleId);
        ArgumentNullException.ThrowIfNull(grantedEntitlementIds);
        if (!Enum.IsDefined(permission))
            throw new ArgumentException("Permission is not in the approved catalogue.", nameof(permission));

        if (!_instances.TryGetValue(instance.Id.Value, out var modules)
            || !modules.Modules.TryGetValue(moduleId.Value, out var current))
            return new ModuleAccessResult(false, "not-installed", false);
        if (current.State == ModuleLifecycleState.Uninstalled)
            return new ModuleAccessResult(false, "not-installed", current.DataRetained);
        if (!_registry.TryGet(moduleId, current.Version, out var manifest))
            return new ModuleAccessResult(false, "not-installed", current.DataRetained);
        if (!Declares(manifest, permission))
            return new ModuleAccessResult(false, "permission-not-declared", current.DataRetained);

        var grants = new HashSet<string>(grantedEntitlementIds, StringComparer.Ordinal);
        if (MissingEntitlements(manifest, grants).Count > 0)
            return new ModuleAccessResult(false, "entitlement-required", current.DataRetained);
        if (current.State == ModuleLifecycleState.Active)
            return new ModuleAccessResult(true, "allowed", true);
        if (current.State == ModuleLifecycleState.Deactivated && permission == ModulePermission.Read)
            return new ModuleAccessResult(true, "historical-read", true);
        return new ModuleAccessResult(false, "disabled", current.DataRetained);
    }

    private bool BoundToAnotherApplication(ApplicationInstanceIdentity instance, out ModuleLifecycleResult result)
    {
        result = null!;
        if (!_instances.TryGetValue(instance.Id.Value, out var modules))
            return false;
        if (modules.ApplicationId == instance.ApplicationId.Value)
            return false;
        result = Fail(ModuleLifecycleErrorCode.Ownership, $"Application instance '{instance.Id.Value}' is bound to application '{modules.ApplicationId}'.");
        return true;
    }

    private Dictionary<string, ModuleRecord> Snapshot(ApplicationInstanceIdentity instance)
    {
        if (!_instances.TryGetValue(instance.Id.Value, out var modules))
            return new Dictionary<string, ModuleRecord>(StringComparer.Ordinal);
        return modules.Modules;
    }

    private static InstanceModules Copy(ApplicationInstanceIdentity instance, Dictionary<string, ModuleRecord> source)
    {
        var copy = new InstanceModules(instance.ApplicationId.Value);
        foreach (var pair in source)
            copy.Modules[pair.Key] = pair.Value.Copy();
        return copy;
    }

    private void Commit(ApplicationInstanceIdentity instance, InstanceModules prepared) =>
        _instances[instance.Id.Value] = prepared;

    private static bool RequiresUnapprovedDependency(ModuleResolutionResult resolution, ModuleId moduleId)
    {
        var pending = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in resolution.Modules)
        {
            if (!module.IsAuthorized)
                pending.Add(module.Id.Value);
        }

        foreach (var approval in resolution.PendingApprovals)
            pending.Add(approval.ModuleId.Value);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>();
        stack.Push(moduleId.Value);
        var root = true;
        while (stack.Count > 0)
        {
            var id = stack.Pop();
            if (!root && pending.Contains(id))
                return true;
            root = false;
            if (!seen.Add(id))
                continue;
            foreach (var edge in resolution.Edges)
            {
                if (edge.ConsumerId.Value == id)
                    stack.Push(edge.DependencyId.Value);
            }
        }

        return false;
    }

    private static List<string> MissingRequiredConfiguration(ModuleManifest manifest, IReadOnlyList<string> configured)
    {
        var present = new HashSet<string>(configured, StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (var declaration in manifest.Configuration)
        {
            if (declaration.Required && !present.Contains(declaration.ConfigurationId))
                missing.Add(declaration.ConfigurationId);
        }

        missing.Sort(StringComparer.Ordinal);
        return missing;
    }

    private static List<string>? NormalizeGrants(IReadOnlyList<string> grantedEntitlementIds, out ModuleLifecycleResult? error)
    {
        error = null;
        var grants = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entitlementId in grantedEntitlementIds)
        {
            if (string.IsNullOrWhiteSpace(entitlementId))
            {
                error = Fail(ModuleLifecycleErrorCode.EntitlementRequired, "Entitlement id is required.");
                return null;
            }

            if (!seen.Add(entitlementId))
            {
                error = Fail(ModuleLifecycleErrorCode.EntitlementRequired, $"Entitlement '{entitlementId}' is supplied more than once.");
                return null;
            }

            grants.Add(entitlementId);
        }

        return grants;
    }

    private static List<string> MissingEntitlements(ModuleManifest manifest, IEnumerable<string> grants)
    {
        var present = new HashSet<string>(grants, StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (var entitlement in manifest.Entitlements)
        {
            if (entitlement.Role == EntitlementRole.Requires && !present.Contains(entitlement.EntitlementId))
                missing.Add(entitlement.EntitlementId);
        }

        missing.Sort(StringComparer.Ordinal);
        return missing;
    }

    private static string? ActiveDependent(Dictionary<string, ModuleRecord> modules, ModuleId moduleId)
    {
        foreach (var record in modules.Values)
        {
            if (record.Id == moduleId || record.State != ModuleLifecycleState.Active)
                continue;
            if (record.DependencyIds.Contains(moduleId.Value))
                return record.Id.Value;
        }

        return null;
    }

    private static List<string> MissingMigrations(ModuleRecord current, ModuleManifest manifest)
    {
        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (var migration in manifest.Database.Migrations)
            declared.Add(migration.Value);

        var removed = new List<string>();
        foreach (var recorded in current.Migrations)
        {
            if (!declared.Contains(recorded))
                removed.Add(recorded);
        }

        return removed;
    }

    private static bool IsCompatible(
        ModuleManifest manifest,
        ApplicationId applicationId,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion)
    {
        var applicationMatch = false;
        foreach (var application in manifest.Compatibility.Applications)
        {
            if (application.IsSatisfiedBy(applicationId, applicationVersion))
            {
                applicationMatch = true;
                break;
            }
        }

        return applicationMatch && manifest.Compatibility.Contract.IsSatisfiedBy(contractVersion);
    }

    private static bool Declares(ModuleManifest manifest, ModulePermission permission)
    {
        foreach (var declaration in manifest.Permissions)
        {
            if (declaration.Permission == permission)
                return true;
        }

        return false;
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

    private static List<string> MigrationNames(ModuleManifest manifest)
    {
        var names = new List<string>(manifest.Database.Migrations.Count);
        foreach (var migration in manifest.Database.Migrations)
            names.Add(migration.Value);
        return names;
    }

    private static List<string> DependencyIds(ModuleManifest manifest)
    {
        var ids = new List<string>(manifest.Dependencies.Count);
        foreach (var dependency in manifest.Dependencies)
            ids.Add(dependency.ModuleId.Value);
        return ids;
    }

    private static string Names(IEnumerable<string> values) => string.Join(", ", values);

    private static string Names(IEnumerable<ModuleId> values) => string.Join(", ", values.Select(static value => value.Value));

    private static string IncompatibleMessage(ModuleManifest manifest, ApplicationId applicationId, ApplicationDefinitionVersion applicationVersion) =>
        $"Module '{manifest.Id.Value}' {manifest.Version} is not compatible with application '{applicationId.Value}' {applicationVersion}.";

    private static string MigrationRemovedMessage(ModuleId moduleId, IReadOnlyList<string> removed) =>
        $"Upgrade of '{moduleId.Value}' removes recorded migration {string.Join(", ", removed)}.";

    private static void RequireInstance(ApplicationInstanceIdentity instance) =>
        ArgumentNullException.ThrowIfNull(instance);

    private static void RequireModule(ModuleId moduleId)
    {
        if (!moduleId.IsAssigned)
            throw new ArgumentException("Module id is required.", nameof(moduleId));
    }

    private static void RequireVersion(ApplicationDefinitionVersion applicationVersion, EaosContractVersion contractVersion)
    {
        if (!applicationVersion.IsAssigned)
            throw new ArgumentException("Application definition version is required.", nameof(applicationVersion));
        if (!contractVersion.IsAssigned)
            throw new ArgumentException("EAOS contract version is required.", nameof(contractVersion));
    }

    private static ModuleLifecycleResult Fail(ModuleLifecycleErrorCode code, string message) =>
        new(false, code, message, []);

    private static ModuleLifecycleResult Ok(string message, IReadOnlyList<ModuleId> affected) =>
        new(true, null, message, affected);

    private sealed class InstanceModules
    {
        public InstanceModules(string applicationId) => ApplicationId = applicationId;

        public string ApplicationId { get; }
        public Dictionary<string, ModuleRecord> Modules { get; } = new(StringComparer.Ordinal);
    }

    private sealed class ModuleRecord
    {
        public required ModuleId Id { get; init; }
        public required ModuleVersion Version { get; init; }
        public required ModuleLifecycleState State { get; init; }
        public required ModuleMembership Membership { get; init; }
        public required bool DataRetained { get; init; }
        public required string SchemaBoundaryId { get; init; }
        public required List<string> Migrations { get; init; }
        public required List<string> ConfigurationIds { get; init; }
        public required List<string> GrantedEntitlementIds { get; init; }
        public required List<string> DependencyIds { get; init; }

        public ModuleRecord Copy(
            ModuleVersion? version = null,
            ModuleLifecycleState? state = null,
            ModuleMembership? membership = null,
            List<string>? migrations = null,
            IReadOnlyList<string>? configurationIds = null,
            IReadOnlyList<string>? grantedEntitlementIds = null,
            List<string>? dependencyIds = null) =>
            new()
            {
                Id = Id,
                Version = version ?? Version,
                State = state ?? State,
                Membership = membership ?? Membership,
                DataRetained = DataRetained,
                SchemaBoundaryId = SchemaBoundaryId,
                Migrations = migrations ?? [.. Migrations],
                ConfigurationIds = configurationIds is null ? [.. ConfigurationIds] : [.. configurationIds],
                GrantedEntitlementIds = grantedEntitlementIds is null ? [.. GrantedEntitlementIds] : [.. grantedEntitlementIds],
                DependencyIds = dependencyIds ?? [.. DependencyIds]
            };

        public ModuleInstallation Snapshot(ApplicationInstanceId instanceId) =>
            new(
                instanceId,
                Id,
                Version,
                State,
                Membership,
                DataRetained,
                SchemaBoundaryId,
                Migrations.ToArray(),
                ConfigurationIds.ToArray(),
                GrantedEntitlementIds.ToArray(),
                DependencyIds.Select(ModuleId.Parse).ToArray());
    }
}
