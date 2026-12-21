using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Resolution;
using EAOS.ModulePlatform.Registration;
using EAOS.PluginInstallation;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    /// <summary>
    /// Applies scripts from the exact Host-registered target migration provider to the
    /// existing tenant database. No package code is loaded and no other plugin's scripts run.
    /// </summary>
    internal IReadOnlyList<TenantMigrationStatus> ApplyPluginVersionMigrationsForUpgrade(
        string applicationInstanceId, string pluginId, string targetVersion,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, applicationInstanceId);
            if (instance.Status != "ready" || !instance.PluginIds.Contains(pluginId, StringComparer.Ordinal))
                throw new OnboardingException(409, "plugin-not-selected", "The target plugin must remain selected in the ready application instance.");
            if (!HasTrustedPluginRuntimeProvider(pluginId, targetVersion)
                || !PluginContributionRegistry.TryGetMigrationSource(pluginId, targetVersion, out var source))
                throw new OnboardingException(409, "trusted-provider-unavailable", "The exact target migration provider is not registered by this Host.");
            var schemaName = TenantDatabaseNames.SchemaForPlugin(pluginId);
            var migrations = source.Scripts.Select(script =>
            {
                if (!string.Equals(script.PluginVersion, targetVersion, StringComparison.Ordinal))
                    throw new OnboardingException(409, "migration-provider-version-mismatch", "Target migration source contains a script for a different plugin release.");
                return new TenantMigration(script.MigrationId, pluginId, script.PluginVersion,
                    schemaName, source.TenantSchemaCompatibility.SchemaVersion, script.Script(schemaName));
            }).ToArray();

            cancellationToken.ThrowIfCancellationRequested();
            var databaseName = DatabaseName(instance);
            if (!_sql.Exists(databaseName))
                throw new OnboardingException(409, "tenant-database-unavailable", "The registered tenant database is unavailable; target migration was not started.");
            _sql.EnsurePlatform(databaseName);
            _sql.Apply(databaseName, migrations);
            return _sql.History(databaseName);
        }
    }

    internal IReadOnlyList<TenantMigrationStatus> ReadPluginMigrationHistory(string applicationInstanceId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, applicationInstanceId);
            return _sql.History(DatabaseName(instance));
        }
    }

    /// <summary>
    /// Validates that the target release can participate in the application's explicitly
    /// selected dependency composition. It does not mutate lifecycle or active bindings.
    /// </summary>
    internal void ValidatePluginVersionForUpgrade(string applicationInstanceId, string pluginId, string targetVersion)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = state.Instances.SingleOrDefault(item => item.Id == applicationInstanceId);
            if (instance is null)
                throw new OnboardingException(404, "instance-not-found", "Application instance for the plugin installation was not found.");
            if (instance.Status != "ready" || !instance.PluginIds.Contains(pluginId, StringComparer.Ordinal))
                throw new OnboardingException(409, "plugin-not-selected", "Target plugin must remain selected in the ready application instance.");
            if (!_registry.TryGet(ModuleId.Parse(pluginId), ModuleVersion.Parse(targetVersion), out _)
                || !HasTrustedPluginRuntimeProvider(pluginId, targetVersion))
                throw new OnboardingException(409, "target-provider-unavailable", "The exact target plugin version is not registered with trusted Host providers.");

            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            var checkout = FindCheckout(state, instance.CheckoutId);
            var requested = Resolve(plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds).Result;
            if (requested.Status != ModuleResolutionStatus.Resolved)
                throw new OnboardingException(409, "composition-unresolved", "Current Application Plugin Setup does not resolve.");
            requested = BindResolutionToInstance(instance.Id, requested);
            var bindings = _activeVersionBindings?.List(instance.Id)
                .ToDictionary(item => item.PluginId, StringComparer.Ordinal) ?? new Dictionary<string, PluginActiveVersionBinding>(StringComparer.Ordinal);
            var constrained = new ModuleRegistry();
            foreach (var manifest in _registry.Manifests)
            {
                var requiredVersion = string.Equals(manifest.Id.Value, pluginId, StringComparison.Ordinal)
                    ? targetVersion
                    : bindings.TryGetValue(manifest.Id.Value, out var binding) ? binding.PluginVersion : null;
                if (requiredVersion is null || string.Equals(manifest.Version.Value.ToString(), requiredVersion, StringComparison.Ordinal))
                    constrained.Register(manifest);
            }
            var mandatory = requested.Modules.Where(item => item.Membership == ModuleMembership.MandatoryBaseline).Select(item => item.Id).Distinct().ToArray();
            var selected = requested.Modules.Where(item => item.Membership == ModuleMembership.AlreadySelected).Select(item => item.Id).Distinct().ToArray();
            var resolved = ModuleDependencyResolver.Resolve(constrained, mandatory, selected);
            var target = resolved.Modules.SingleOrDefault(item => item.Id.Value == pluginId && item.IsAuthorized);
            if (resolved.Status != ModuleResolutionStatus.Resolved || target is null
                || !string.Equals(target.Version.Value.ToString(), targetVersion, StringComparison.Ordinal))
                throw new OnboardingException(409, "target-composition-unresolved", "Dependency resolution cannot honor the exact target plugin version in this application instance.");
        }
    }
}
