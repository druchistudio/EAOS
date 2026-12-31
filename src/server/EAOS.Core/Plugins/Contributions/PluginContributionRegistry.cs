using System.Diagnostics.CodeAnalysis;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Explicit in-memory registration of plugin contributions. No assembly scanning or package loading.
/// Versioned runtime and migration sources are indexed by the exact (plugin id, plugin version) pair.
/// </summary>
public static class PluginContributionRegistry
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, IPluginTenantMigrationSource> Migrations = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginRuntimeContributionSource> RuntimeSources = new(StringComparer.Ordinal);
    private static readonly Dictionary<(string PluginId, string Version), IVersionedPluginTenantMigrationSource> VersionedMigrations = new();
    private static readonly Dictionary<(string PluginId, string Version), IVersionedPluginRuntimeContributionSource> VersionedRuntimeSources = new();
    private static readonly Dictionary<string, IPluginPermissionContribution> PermissionSources = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginCatalogueContribution> CatalogueSources = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginEntityHandler> Handlers = new(StringComparer.Ordinal);

    public static void Register(IPluginCatalogueContribution source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.Descriptor.Id, "Plugin id");
        if (string.IsNullOrWhiteSpace(source.Descriptor.MigrationId))
            throw new ArgumentException("Plugin migration id is required.", nameof(source));
        RequireEntitlementId(source.Descriptor.EntitlementId);
        lock (Gate) RegisterUnique(CatalogueSources, id, source, "catalogue contribution");
    }

    public static void Register(IPluginTenantMigrationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.PluginId, "Plugin id");
        lock (Gate)
        {
            if (source is IVersionedPluginTenantMigrationSource versioned)
            {
                ValidateVersionedMigrationSource(versioned);
                RegisterVersioned(VersionedMigrations, (id, VersionKey(versioned.PluginVersion)), versioned, "tenant migration source");
                Migrations.TryAdd(id, source);
            }
            else
            {
                RegisterUnique(Migrations, id, source, "tenant migration source");
            }
        }
    }

    public static void Register(IPluginRuntimeContributionSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.PluginId, "Plugin id");
        if (!string.Equals(source.PluginId, source.Contribution.PluginId, StringComparison.Ordinal))
            throw new ArgumentException("Runtime contribution plugin id does not match the source.", nameof(source));
        lock (Gate)
        {
            if (source is IVersionedPluginRuntimeContributionSource versioned)
            {
                ValidateVersionedRuntimeSource(versioned);
                RegisterVersioned(VersionedRuntimeSources, (id, VersionKey(versioned.PluginVersion)), versioned, "runtime contribution source");
                RuntimeSources.TryAdd(id, source);
            }
            else
            {
                RegisterUnique(RuntimeSources, id, source, "runtime contribution source");
            }
        }
    }

    public static void Register(IPluginPermissionContribution source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.PluginId, "Plugin id");
        lock (Gate)
        {
            if (PermissionSources.TryGetValue(id, out var existing))
            {
                EnsureSameImplementation(existing, source, id, "permission contribution");
                return;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var other in PermissionSources.Values)
                foreach (var permission in other.Permissions)
                    ids.Add(permission.Id);

            foreach (var permission in source.Permissions)
                if (string.IsNullOrWhiteSpace(permission.Id) || !ids.Add(permission.Id))
                    throw new ArgumentException($"Permission '{permission.Id}' is already contributed.", nameof(source));

            PermissionSources.Add(id, source);
        }
    }

    public static void Register(IPluginEntityHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var id = Required(handler.EntityId, "Entity id");
        lock (Gate) RegisterUnique(Handlers, id, handler, "entity handler");
    }

    /// <summary>Returns only migrations declared for the exact trusted plugin version.</summary>
    public static IReadOnlyList<PluginTenantMigrationScript> MigrationsFor(string pluginId, string version)
    {
        var key = (Required(pluginId, "Plugin id"), VersionKey(version));
        lock (Gate)
        {
            if (VersionedMigrations.TryGetValue(key, out var source))
                return source.Scripts.ToArray();
            if (Migrations.TryGetValue(key.Item1, out var legacy))
                return legacy.Scripts.Where(script => string.Equals(script.PluginVersion, key.Item2, StringComparison.Ordinal)).ToArray();
            return [];
        }
    }

    public static IReadOnlyList<PluginTenantMigrationScript> MigrationsFor(string pluginId)
    {
        lock (Gate)
            return Migrations.TryGetValue(pluginId, out var source) ? source.Scripts.ToArray() : [];
    }

    /// <summary>Resolves a runtime source only when its exact version was explicitly registered by the Host.</summary>
    public static bool TryGetRuntimeSource(string pluginId, string version,
        [NotNullWhen(true)] out IVersionedPluginRuntimeContributionSource? source)
    {
        lock (Gate)
            return VersionedRuntimeSources.TryGetValue((Required(pluginId, "Plugin id"), VersionKey(version)), out source);
    }

    /// <summary>Resolves a migration source only when its exact version was explicitly registered by the Host.</summary>
    public static bool TryGetMigrationSource(string pluginId, string version,
        [NotNullWhen(true)] out IVersionedPluginTenantMigrationSource? source)
    {
        lock (Gate)
            return VersionedMigrations.TryGetValue((Required(pluginId, "Plugin id"), VersionKey(version)), out source);
    }

    /// <summary>Checks whether the target release declares a safe migration path from the current tenant schema.</summary>
    public static bool CanUpgradeTenantSchema(string pluginId, string targetVersion, string currentSchemaVersion)
    {
        if (!TryGetMigrationSource(pluginId, targetVersion, out var migration))
            return false;
        if (!TryGetRuntimeSource(pluginId, targetVersion, out var runtime))
            return false;
        return migration.TenantSchemaCompatibility.MigrationCanStartFrom(currentSchemaVersion)
            && runtime.TenantSchemaCompatibility.RuntimeSupports(migration.TenantSchemaCompatibility.SchemaVersion)
            && migration.TenantSchemaCompatibility.EqualsContract(runtime.TenantSchemaCompatibility);
    }

    /// <summary>Checks whether an exact historical runtime release supports the tenant's current schema.</summary>
    public static bool CanRunAgainstTenantSchema(string pluginId, string runtimeVersion, string tenantSchemaVersion)
    {
        if (!TryGetRuntimeSource(pluginId, runtimeVersion, out var runtime))
            return false;
        if (!TryGetMigrationSource(pluginId, runtimeVersion, out var migration))
            return false;
        return runtime.TenantSchemaCompatibility.EqualsContract(migration.TenantSchemaCompatibility)
            && runtime.TenantSchemaCompatibility.RuntimeSupports(tenantSchemaVersion);
    }

    public static IReadOnlyList<IPluginCatalogueContribution> CatalogueContributions()
    {
        lock (Gate) return CatalogueSources.Values.OrderBy(item => item.Descriptor.Id, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<IPluginRuntimeContributionSource> RuntimeContributions()
    {
        lock (Gate) return RuntimeSources.Values.OrderBy(item => item.PluginId, StringComparer.Ordinal).ToArray();
    }

    /// <summary>Returns all explicitly Host-registered exact-version runtime providers for catalogue registration.</summary>
    public static IReadOnlyList<IVersionedPluginRuntimeContributionSource> VersionedRuntimeContributions()
    {
        lock (Gate) return VersionedRuntimeSources.Values
            .OrderBy(item => item.PluginId, StringComparer.Ordinal)
            .ThenBy(item => VersionKey(item.PluginVersion), StringComparer.Ordinal)
            .ToArray();
    }

    public static IReadOnlyList<string> RecordKindsFor(string pluginId)
    {
        lock (Gate) return CatalogueSources.TryGetValue(pluginId, out var source) ? source.Descriptor.RecordKinds.ToArray() : [];
    }

    public static IReadOnlyList<IPluginPermissionContribution> PermissionContributions()
    {
        lock (Gate) return PermissionSources.Values.OrderBy(item => item.PluginId, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<PluginPermissionDescriptor> PermissionsFor(string pluginId)
    {
        lock (Gate) return PermissionSources.TryGetValue(pluginId, out var source) ? source.Permissions.ToArray() : [];
    }

    public static bool TryGetHandler(string entityId, [NotNullWhen(true)] out IPluginEntityHandler? handler)
    {
        lock (Gate) return Handlers.TryGetValue(entityId, out handler);
    }

    private static void ValidateVersionedRuntimeSource(IVersionedPluginRuntimeContributionSource source)
    {
        var version = EAOS.Contracts.Identity.SemanticVersion.Parse(Required(source.PluginVersion, "Plugin version")).ToString();
        ArgumentNullException.ThrowIfNull(source.TenantSchemaCompatibility);
        _ = EAOS.Contracts.Identity.SemanticVersion.Parse(source.TenantSchemaCompatibility.SchemaVersion);
        if (!source.TenantSchemaCompatibility.RuntimeSupports(source.TenantSchemaCompatibility.SchemaVersion))
            throw new ArgumentException("Runtime provider must support its own declared tenant schema version.", nameof(source));
    }

    private static void ValidateVersionedMigrationSource(IVersionedPluginTenantMigrationSource source)
    {
        var version = EAOS.Contracts.Identity.SemanticVersion.Parse(Required(source.PluginVersion, "Plugin version")).ToString();
        ArgumentNullException.ThrowIfNull(source.TenantSchemaCompatibility);
        _ = EAOS.Contracts.Identity.SemanticVersion.Parse(source.TenantSchemaCompatibility.SchemaVersion);
        var migrationIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var script in source.Scripts)
        {
            if (string.IsNullOrWhiteSpace(script.MigrationId) || !migrationIds.Add(script.MigrationId))
                throw new ArgumentException("Versioned migration source must declare unique, non-empty migration ids.", nameof(source));
            if (!string.Equals(script.PluginVersion, version, StringComparison.Ordinal))
                throw new ArgumentException($"Migration '{script.MigrationId}' version must match its provider version.", nameof(source));
            ArgumentNullException.ThrowIfNull(script.Script);
        }
    }

    private static string VersionKey(string value) =>
        EAOS.Contracts.Identity.SemanticVersion.Parse(Required(value, "Plugin version")).ToString();

    private static string Required(string value, string label) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException($"{label} is required.") : value.Trim();

    private static void RequireEntitlementId(string? entitlementId)
    {
        if (string.IsNullOrWhiteSpace(entitlementId))
            throw new ArgumentException("Plugin entitlement id is required.");
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(entitlementId))
            throw new ArgumentException("Plugin entitlement id must be a stable identifier.");
    }

    private static void RegisterVersioned<TKey, TSource>(
        IDictionary<TKey, TSource> registry, TKey identity, TSource source, string contributionKind)
        where TKey : notnull where TSource : class
    {
        if (registry.TryGetValue(identity, out var existing))
        {
            EnsureSameImplementation(existing, source, identity.ToString()!, contributionKind);
            if (existing is IVersionedPluginRuntimeContributionSource existingRuntime
                && source is IVersionedPluginRuntimeContributionSource incomingRuntime
                && !existingRuntime.TenantSchemaCompatibility.EqualsContract(incomingRuntime.TenantSchemaCompatibility))
                throw new InvalidOperationException($"Conflicting runtime schema compatibility for '{identity}'.");
            if (existing is IVersionedPluginTenantMigrationSource existingMigration
                && source is IVersionedPluginTenantMigrationSource incomingMigration
                && !existingMigration.TenantSchemaCompatibility.EqualsContract(incomingMigration.TenantSchemaCompatibility))
                throw new InvalidOperationException($"Conflicting migration schema compatibility for '{identity}'.");
            return;
        }
        registry.Add(identity, source);
    }

    private static void RegisterUnique<TSource>(
        IDictionary<string, TSource> registry, string identity, TSource source, string contributionKind)
        where TSource : class
    {
        if (registry.TryGetValue(identity, out var existing))
        {
            EnsureSameImplementation(existing, source, identity, contributionKind);
            return;
        }
        registry.Add(identity, source);
    }

    private static void EnsureSameImplementation<TSource>(TSource existing, TSource incoming, string identity, string contributionKind)
        where TSource : class
    {
        if (existing.GetType() != incoming.GetType())
            throw new InvalidOperationException(
                $"Plugin contribution identity '{identity}' is already registered by '{existing.GetType().FullName}'. " +
                $"The conflicting {contributionKind} '{incoming.GetType().FullName}' cannot replace it.");
    }
}