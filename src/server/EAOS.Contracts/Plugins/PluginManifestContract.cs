using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Plugins;

/// <summary>
/// A required plugin dependency and the semantic version range it accepts.
/// This is a declaration. It does not resolve, install, or load the dependency.
/// </summary>
public readonly record struct PluginDependencyDeclaration
{
    public PluginDependencyDeclaration(PluginId pluginId, SemanticVersionRange versionRange)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Plugin dependency requires a plugin id.", nameof(pluginId));
        ArgumentNullException.ThrowIfNull(versionRange);
        PluginId = pluginId;
        VersionRange = versionRange;
    }

    public PluginId PluginId { get; }
    public SemanticVersionRange VersionRange { get; }
    public bool IsAssigned => PluginId.IsAssigned && VersionRange is not null;
}

/// <summary>
/// Declaration contract for one first-party plugin.
/// Identity, plugin version, supported applications, and compatibility ranges come from
/// <see cref="PluginIdentity"/>. This type does not copy those rules or execute the declaration.
/// Metadata schema compatibility stays on the identity as <see cref="MetadataSchemaCompatibility"/>.
/// It is not the plugin version. Specification 4.3 does not define a separate manifest-document schema version.
/// </summary>
public sealed class PluginManifest
{
    private PluginManifest(
        PluginIdentity identity,
        IReadOnlyList<PluginDependencyDeclaration> dependencies,
        IReadOnlyList<CapabilityId> declaredCapabilities,
        IReadOnlyList<CapabilityId> requiredCapabilities,
        IReadOnlyList<DatabaseMigrationVersion> databaseRequirements)
    {
        Identity = identity;
        Dependencies = dependencies;
        DeclaredCapabilities = declaredCapabilities;
        RequiredCapabilities = requiredCapabilities;
        DatabaseRequirements = databaseRequirements;
    }

    public PluginIdentity Identity { get; }
    public IReadOnlyList<PluginDependencyDeclaration> Dependencies { get; }
    public IReadOnlyList<CapabilityId> DeclaredCapabilities { get; }
    public IReadOnlyList<CapabilityId> RequiredCapabilities { get; }
    public IReadOnlyList<DatabaseMigrationVersion> DatabaseRequirements { get; }

    public static PluginManifest Create(
        PluginIdentity identity,
        IReadOnlyList<PluginDependencyDeclaration>? dependencies,
        IReadOnlyList<CapabilityId>? declaredCapabilities,
        IReadOnlyList<CapabilityId>? requiredCapabilities,
        IReadOnlyList<DatabaseMigrationVersion>? databaseRequirements)
    {
        ArgumentNullException.ThrowIfNull(identity);
        if (!identity.Id.IsAssigned)
            throw new ArgumentException("Plugin identity is required.", nameof(identity));

        return new PluginManifest(
            identity,
            Array.AsReadOnly(RequireDependencies(dependencies, identity.Id)),
            Array.AsReadOnly(RequireCapabilities(declaredCapabilities, nameof(declaredCapabilities))),
            Array.AsReadOnly(RequireCapabilities(requiredCapabilities, nameof(requiredCapabilities))),
            Array.AsReadOnly(RequireMigrations(databaseRequirements)));
    }

    private static PluginDependencyDeclaration[] RequireDependencies(
        IReadOnlyList<PluginDependencyDeclaration>? dependencies,
        PluginId ownerId)
    {
        var copy = IdentityCollections.Copy(dependencies, nameof(dependencies));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependency in copy)
        {
            if (!dependency.IsAssigned)
                throw new ArgumentException("Plugin dependency is incomplete.", nameof(dependencies));
            if (dependency.PluginId == ownerId)
                throw new ArgumentException("A plugin cannot declare a dependency on itself.", nameof(dependencies));
            if (!seen.Add(dependency.PluginId.Value))
                throw new ArgumentException("A plugin dependency can be declared only once.", nameof(dependencies));
        }

        return copy;
    }

    private static CapabilityId[] RequireCapabilities(IReadOnlyList<CapabilityId>? capabilities, string paramName)
    {
        var copy = IdentityCollections.Copy(capabilities, paramName);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var capability in copy)
        {
            if (!capability.IsAssigned)
                throw new ArgumentException("Capability id is required.", paramName);
            if (!seen.Add(capability.Value))
                throw new ArgumentException("A capability can be declared only once.", paramName);
        }

        return copy;
    }

    private static DatabaseMigrationVersion[] RequireMigrations(IReadOnlyList<DatabaseMigrationVersion>? migrations)
    {
        var copy = IdentityCollections.Copy(migrations, nameof(migrations));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var migration in copy)
        {
            if (!migration.IsAssigned)
                throw new ArgumentException("Database migration version is required.", nameof(migrations));
            if (!seen.Add(migration.Value))
                throw new ArgumentException("A database migration can be declared only once.", nameof(migrations));
        }

        return copy;
    }
}

/// <summary>
/// Checks manifest identity inside a supplied set.
/// Duplicate versions use <see cref="PluginIdentityRules"/>, so semantic precedence ignores build metadata.
/// This is not registration, persistence, or dependency resolution.
/// </summary>
public static class PluginManifestRules
{
    public static void EnsureDistinctDeclarations(IReadOnlyList<PluginManifest>? manifests)
    {
        if (manifests is null)
            throw new ArgumentNullException(nameof(manifests));

        var identities = new PluginIdentity[manifests.Count];
        for (var i = 0; i < manifests.Count; i++)
        {
            var manifest = manifests[i];
            if (manifest is null)
                throw new ArgumentException("Plugin manifest is required.", nameof(manifests));
            identities[i] = manifest.Identity;
        }

        PluginIdentityRules.EnsureDistinctDeclarations(identities);
    }
}
