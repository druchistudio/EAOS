using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Resolution;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    /// <summary>
    /// Confirms that the Host has explicitly registered both runtime and migration providers
    /// for the exact requested plugin version. The package artifact is never a provider.
    /// </summary>
    public bool HasTrustedPluginRuntimeProvider(string pluginId, string version)
    {
        if (string.IsNullOrWhiteSpace(pluginId) || string.IsNullOrWhiteSpace(version))
            return false;
        return _registry.TryGet(ModuleId.Parse(pluginId), ModuleVersion.Parse(version), out _)
            && PluginContributionRegistry.TryGetRuntimeSource(pluginId, version, out var runtime)
            && PluginContributionRegistry.TryGetMigrationSource(pluginId, version, out var migration)
            && runtime.TenantSchemaCompatibility.EqualsContract(migration.TenantSchemaCompatibility);
    }

    public bool IsPluginSelectedForInstallation(string? actor, string? permission, string instanceId,
        string applicationCode, string pluginId)
    {
        return WithManager(actor, permission, state =>
        {
            var instance = FindInstance(state, instanceId);
            if (!string.Equals(instance.ApplicationCode, applicationCode, StringComparison.Ordinal)
                || instance.Status != "ready"
                || !instance.PluginIds.Contains(pluginId, StringComparer.Ordinal))
                return false;
            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            var checkout = FindCheckout(state, instance.CheckoutId);
            var composition = Resolve(plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            return composition.Result.Status == ModuleResolutionStatus.Resolved
                && !composition.Pending.Contains(pluginId, StringComparer.Ordinal)
                && composition.Result.Modules.Any(item => item.Id.Value == pluginId && item.IsAuthorized);
        });
    }

    public bool IsDependencySelectedForInstallation(string? actor, string? permission, string instanceId,
        string dependencyPluginId)
    {
        return WithManager(actor, permission, state =>
        {
            var instance = FindInstance(state, instanceId);
            return instance.Status == "ready" && instance.PluginIds.Contains(dependencyPluginId, StringComparer.Ordinal);
        });
    }

    public int ApplySelectedPluginMigrationsFromSmp(string? actor, string? permission,
        string instanceId, string applicationCode, string pluginId)
    {
        RequireManager(actor, permission);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, instanceId);
            if (instance.Status != "ready" || instance.ApplicationCode != applicationCode)
                throw new OnboardingException(409, "instance-not-ready", "The target application instance is not ready or does not match the requested application.");
            if (!instance.PluginIds.Contains(pluginId, StringComparer.Ordinal))
                throw new OnboardingException(409, "plugin-not-selected", "The plugin must already be selected in Application Plugin Setup.");
            var plugin = PlatformCatalogue.FindPlugin(pluginId)
                ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the platform catalogue.");
            var runtimeVersion = ResolvePluginVersionForInstance(instanceId, pluginId);
            if (!HasTrustedPluginRuntimeProvider(pluginId, runtimeVersion))
                throw new OnboardingException(409, "trusted-provider-unavailable", "No trusted Host migration and runtime providers are registered for the active instance version.");
            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            var checkout = FindCheckout(state, instance.CheckoutId);
            var composition = Resolve(plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            var instanceResolution = BindResolutionToInstance(instanceId, composition.Result);
            var selectedVersion = instanceResolution.Modules.SingleOrDefault(item => item.Id.Value == pluginId && item.IsAuthorized);
            if (instanceResolution.Status != ModuleResolutionStatus.Resolved
                || composition.Pending.Contains(pluginId, StringComparer.Ordinal)
                || selectedVersion is null
                || !string.Equals(selectedVersion.Version.Value.ToString(), runtimeVersion, StringComparison.Ordinal))
                throw new OnboardingException(409, "plugin-not-authorized", "The plugin is not authorized at its active application-instance version.");
            PrepareDatabase(state, instance);
            AuditManagement(state, actor!.Trim(), "plugin-migrations-ensured", instance.Id,
                $"Trusted Host migration pipeline verified plugin '{pluginId}' version '{runtimeVersion}'.");
            _store.Save(state);
            return _sql.History(DatabaseName(instance)).Count(item => item.PluginId == pluginId && item.Status == "Succeeded");
        }
    }

    public void ActivateSelectedPluginFromSmp(string? actor, string? permission,
        string instanceId, string applicationCode, string pluginId)
    {
        RequireManager(actor, permission);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, instanceId);
            if (instance.Status != "ready" || instance.ApplicationCode != applicationCode)
                throw new OnboardingException(409, "instance-not-ready", "The target application instance is not ready or does not match the requested application.");
            if (!instance.PluginIds.Contains(pluginId, StringComparer.Ordinal))
                throw new OnboardingException(409, "plugin-not-selected", "The plugin must remain selected in Application Plugin Setup.");
            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            var checkout = FindCheckout(state, instance.CheckoutId);
            var composition = Resolve(plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            if (composition.Result.Status != ModuleResolutionStatus.Resolved)
                throw new OnboardingException(409, "composition-unresolved", "Application Plugin Setup no longer resolves to an authorized composition.");
            if (!composition.Result.Modules.Any(item => item.Id.Value == pluginId && item.IsAuthorized))
                throw new OnboardingException(409, "plugin-not-authorized", "The plugin is not authorized in the current application composition.");

            PrepareDatabase(state, instance);
            Activate(instance, composition.Result);
            AuditManagement(state, actor!.Trim(), "plugin-runtime-activated", instance.Id,
                $"Trusted Host ModuleLifecycle activated selected plugin '{pluginId}'.");
            _store.Save(state);
        }
    }

    public void DeactivateSelectedPluginFromSmp(string? actor, string? permission,
        string instanceId, string applicationCode, string pluginId)
    {
        RequireManager(actor, permission);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, instanceId);
            if (instance.Status != "ready" || instance.ApplicationCode != applicationCode)
                throw new OnboardingException(409, "instance-not-ready", "The target application instance is not ready or does not match the requested application.");
            var plugin = PlatformCatalogue.FindPlugin(pluginId)
                ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the platform catalogue.");
            if (PlatformCatalogue.IsMandatory(pluginId, applicationCode))
                throw new OnboardingException(409, "baseline-protected", "Mandatory application plugins cannot be deactivated.");
            var dependent = instance.PluginIds.Select(PlatformCatalogue.FindPlugin)
                .FirstOrDefault(item => item is not null && item.Dependencies.Contains(pluginId, StringComparer.Ordinal));
            if (dependent is not null)
                throw new OnboardingException(409, "dependency-active", $"Deactivate dependent plugin '{dependent.Id}' first.");
            if (!instance.PluginIds.Contains(pluginId, StringComparer.Ordinal))
                return;

            var identity = Identity(instance);
            if (_lifecycle.TryGet(identity, ModuleId.Parse(pluginId), out var current)
                && current!.State == ModuleLifecycleState.Active)
            {
                var result = _lifecycle.Deactivate(identity, ModuleId.Parse(pluginId));
                if (!result.Succeeded)
                    throw new OnboardingException(409, "lifecycle", result.Message);
            }
            instance.PluginIds.RemoveAll(id => id == pluginId);
            var checkout = state.Checkouts.SingleOrDefault(item => item.Id == instance.CheckoutId);
            checkout?.SelectedPluginIds.RemoveAll(id => id == pluginId);
            AuditManagement(state, actor!.Trim(), "plugin-runtime-deactivated", instance.Id,
                $"Trusted Host ModuleLifecycle deactivated plugin '{pluginId}' and removed it from optional Plugin Setup.");
            _store.Save(state);
        }
    }
}
