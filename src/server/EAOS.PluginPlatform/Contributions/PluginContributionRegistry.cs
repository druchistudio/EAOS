using System.Diagnostics.CodeAnalysis;

namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Explicit in-memory registration of plugin contributions.
/// Callers register sources in code. This type does not scan assemblies.
/// Re-registering the same contribution implementation for an identity is idempotent;
/// a different implementation attempting to claim that identity is rejected.
/// </summary>
public static class PluginContributionRegistry
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, IPluginTenantMigrationSource> Migrations = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginRuntimeContributionSource> RuntimeSources = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginPermissionContribution> PermissionSources = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginCatalogueContribution> CatalogueSources = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, IPluginEntityHandler> Handlers = new(StringComparer.Ordinal);

    public static void Register(IPluginCatalogueContribution source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.Descriptor.Id, "Plugin id");
        if (string.IsNullOrWhiteSpace(source.Descriptor.MigrationId))
            throw new ArgumentException("Plugin migration id is required.", nameof(source));
        lock (Gate)
            RegisterUnique(CatalogueSources, id, source, "catalogue contribution");
    }

    public static void Register(IPluginTenantMigrationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.PluginId, "Plugin id");
        lock (Gate)
            RegisterUnique(Migrations, id, source, "tenant migration source");
    }

    public static void Register(IPluginRuntimeContributionSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var id = Required(source.PluginId, "Plugin id");
        if (!string.Equals(source.PluginId, source.Contribution.PluginId, StringComparison.Ordinal))
            throw new ArgumentException("Runtime contribution plugin id does not match the source.", nameof(source));
        lock (Gate)
            RegisterUnique(RuntimeSources, id, source, "runtime contribution source");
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
            {
                foreach (var permission in other.Permissions)
                    ids.Add(permission.Id);
            }

            foreach (var permission in source.Permissions)
            {
                if (string.IsNullOrWhiteSpace(permission.Id) || !ids.Add(permission.Id))
                    throw new ArgumentException($"Permission '{permission.Id}' is already contributed.", nameof(source));
            }

            PermissionSources.Add(id, source);
        }
    }

    public static void Register(IPluginEntityHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var id = Required(handler.EntityId, "Entity id");
        lock (Gate)
            RegisterUnique(Handlers, id, handler, "entity handler");
    }

    public static IReadOnlyList<PluginTenantMigrationScript> MigrationsFor(string pluginId)
    {
        lock (Gate)
            return Migrations.TryGetValue(pluginId, out var source) ? source.Scripts.ToArray() : [];
    }

    public static IReadOnlyList<IPluginCatalogueContribution> CatalogueContributions()
    {
        lock (Gate)
            return CatalogueSources.Values.OrderBy(item => item.Descriptor.Id, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<IPluginRuntimeContributionSource> RuntimeContributions()
    {
        lock (Gate)
            return RuntimeSources.Values.OrderBy(item => item.PluginId, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<string> RecordKindsFor(string pluginId)
    {
        lock (Gate)
            return CatalogueSources.TryGetValue(pluginId, out var source) ? source.Descriptor.RecordKinds.ToArray() : [];
    }

    public static IReadOnlyList<IPluginPermissionContribution> PermissionContributions()
    {
        lock (Gate)
            return PermissionSources.Values.OrderBy(item => item.PluginId, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<PluginPermissionDescriptor> PermissionsFor(string pluginId)
    {
        lock (Gate)
            return PermissionSources.TryGetValue(pluginId, out var source) ? source.Permissions.ToArray() : [];
    }

    public static bool TryGetHandler(string entityId, [NotNullWhen(true)] out IPluginEntityHandler? handler)
    {
        lock (Gate)
            return Handlers.TryGetValue(entityId, out handler);
    }

    private static string Required(string value, string label) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException($"{label} is required.") : value.Trim();

    private static void RegisterUnique<TSource>(
        IDictionary<string, TSource> registry,
        string identity,
        TSource source,
        string contributionKind)
        where TSource : class
    {
        if (registry.TryGetValue(identity, out var existing))
        {
            EnsureSameImplementation(existing, source, identity, contributionKind);
            return;
        }

        registry.Add(identity, source);
    }

    private static void EnsureSameImplementation<TSource>(
        TSource existing,
        TSource incoming,
        string identity,
        string contributionKind)
        where TSource : class
    {
        if (existing.GetType() != incoming.GetType())
        {
            throw new InvalidOperationException(
                $"Plugin contribution identity '{identity}' is already registered by '{existing.GetType().FullName}'. " +
                $"The conflicting {contributionKind} '{incoming.GetType().FullName}' cannot replace it.");
        }
    }
}
