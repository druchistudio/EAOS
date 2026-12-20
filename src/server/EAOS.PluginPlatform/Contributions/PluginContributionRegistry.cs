using System.Diagnostics.CodeAnalysis;

namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Explicit in-memory registration of plugin contributions.
/// Callers register sources in code. This type does not scan assemblies.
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
        if (string.IsNullOrWhiteSpace(source.Descriptor.Id))
            throw new ArgumentException("Plugin id is required.", nameof(source));
        if (string.IsNullOrWhiteSpace(source.Descriptor.MigrationId))
            throw new ArgumentException("Plugin migration id is required.", nameof(source));
        lock (Gate)
            CatalogueSources[source.Descriptor.Id] = source;
    }

    public static void Register(IPluginTenantMigrationSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source.PluginId))
            throw new ArgumentException("Plugin id is required.", nameof(source));
        lock (Gate)
            Migrations[source.PluginId] = source;
    }

    public static void Register(IPluginRuntimeContributionSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source.PluginId))
            throw new ArgumentException("Plugin id is required.", nameof(source));
        if (!string.Equals(source.PluginId, source.Contribution.PluginId, StringComparison.Ordinal))
            throw new ArgumentException("Runtime contribution plugin id does not match the source.", nameof(source));
        lock (Gate)
            RuntimeSources[source.PluginId] = source;
    }

    public static void Register(IPluginPermissionContribution source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source.PluginId))
            throw new ArgumentException("Plugin id is required.", nameof(source));
        lock (Gate)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var other in PermissionSources.Values)
            {
                if (string.Equals(other.PluginId, source.PluginId, StringComparison.Ordinal))
                    continue;
                foreach (var permission in other.Permissions)
                    ids.Add(permission.Id);
            }

            foreach (var permission in source.Permissions)
            {
                if (string.IsNullOrWhiteSpace(permission.Id) || !ids.Add(permission.Id))
                    throw new ArgumentException($"Permission '{permission.Id}' is already contributed.", nameof(source));
            }

            PermissionSources[source.PluginId] = source;
        }
    }

    public static void Register(IPluginEntityHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (string.IsNullOrWhiteSpace(handler.EntityId))
            throw new ArgumentException("Entity id is required.", nameof(handler));
        lock (Gate)
            Handlers[handler.EntityId] = handler;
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
}
