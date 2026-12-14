using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Modules;

/// <summary>
/// EAOS-COM-002 v0.1 module manifest.
/// It declares identity, compatibility, dependencies, database ownership, public contracts,
/// permissions, entitlements, configuration, UI contributions, offline capability, and license metadata.
/// It does not register the module, resolve dependencies, change lifecycle, activate a dependency,
/// verify a signature, or apply a price.
/// Identity uses the accepted stable-identifier and semantic-version rules.
/// This contract does not replace <see cref="EAOS.Contracts.Plugins.PluginManifest"/>.
/// </summary>
public sealed class ModuleManifest
{
    public const string SpecificationId = "EAOS-COM-002";
    public const string SpecificationVersion = "0.1";

    private ModuleManifest(
        ModuleId id,
        string name,
        string description,
        ModuleVersion version,
        ModulePublisherDeclaration publisher,
        ModuleCategory category,
        ModuleCompatibility compatibility,
        IReadOnlyList<ModuleDependencyDeclaration> dependencies,
        DatabaseOwnershipDeclaration database,
        IReadOnlyList<PublicApiDeclaration> publicApis,
        IReadOnlyList<DomainEventDeclaration> domainEvents,
        IReadOnlyList<PermissionDeclaration> permissions,
        IReadOnlyList<EntitlementDeclaration> entitlements,
        IReadOnlyList<ConfigurationDeclaration> configuration,
        IReadOnlyList<UiDeclaration> uiContributions,
        OfflineCapabilityDeclaration offline,
        ModuleLicenseDeclaration license)
    {
        Id = id;
        Name = name;
        Description = description;
        Version = version;
        Publisher = publisher;
        Category = category;
        Compatibility = compatibility;
        Dependencies = dependencies;
        Database = database;
        PublicApis = publicApis;
        DomainEvents = domainEvents;
        Permissions = permissions;
        Entitlements = entitlements;
        Configuration = configuration;
        UiContributions = uiContributions;
        Offline = offline;
        License = license;
    }

    public ModuleId Id { get; }
    public string Name { get; }
    public string Description { get; }
    public ModuleVersion Version { get; }
    public ModulePublisherDeclaration Publisher { get; }
    public ModuleCategory Category { get; }
    public ModuleCompatibility Compatibility { get; }
    public IReadOnlyList<ModuleDependencyDeclaration> Dependencies { get; }
    public DatabaseOwnershipDeclaration Database { get; }
    public IReadOnlyList<PublicApiDeclaration> PublicApis { get; }
    public IReadOnlyList<DomainEventDeclaration> DomainEvents { get; }
    public IReadOnlyList<PermissionDeclaration> Permissions { get; }
    public IReadOnlyList<EntitlementDeclaration> Entitlements { get; }
    public IReadOnlyList<ConfigurationDeclaration> Configuration { get; }
    public IReadOnlyList<UiDeclaration> UiContributions { get; }
    public OfflineCapabilityDeclaration Offline { get; }
    public ModuleLicenseDeclaration License { get; }

    public static ModuleManifest Create(
        ModuleId id,
        string? name,
        ModuleVersion version,
        ModulePublisherDeclaration publisher,
        ModuleCategory category,
        string? description,
        ModuleCompatibility compatibility,
        IReadOnlyList<ModuleDependencyDeclaration>? dependencies,
        DatabaseOwnershipDeclaration database,
        IReadOnlyList<PublicApiDeclaration>? publicApis,
        IReadOnlyList<DomainEventDeclaration>? domainEvents,
        IReadOnlyList<PermissionDeclaration>? permissions,
        IReadOnlyList<EntitlementDeclaration>? entitlements,
        IReadOnlyList<ConfigurationDeclaration>? configuration,
        IReadOnlyList<UiDeclaration>? uiContributions,
        OfflineCapabilityDeclaration offline,
        ModuleLicenseDeclaration license)
    {
        if (!id.IsAssigned)
            throw new ArgumentException("Module id is required.", nameof(id));
        if (!version.IsAssigned)
            throw new ArgumentException("Module version is required.", nameof(version));
        if (!publisher.IsAssigned)
            throw new ArgumentException("Publisher identity is required.", nameof(publisher));
        if (!Enum.IsDefined(category))
            throw new ArgumentException("Module category is not valid.", nameof(category));
        ArgumentNullException.ThrowIfNull(compatibility);
        ArgumentNullException.ThrowIfNull(database);
        if (!offline.IsAssigned)
            throw new ArgumentException("Offline capability is required.", nameof(offline));
        if (!license.IsAssigned)
            throw new ArgumentException("License metadata is required.", nameof(license));
        RequirePublisherLicense(publisher, license);

        return new ModuleManifest(
            id,
            IdentityText.RequireName(name),
            IdentityText.NormalizeDescription(description),
            version,
            publisher,
            category,
            compatibility,
            Array.AsReadOnly(RequireDependencies(dependencies, id)),
            database,
            Array.AsReadOnly(RequireApis(publicApis)),
            Array.AsReadOnly(RequireEvents(domainEvents)),
            Array.AsReadOnly(RequirePermissions(permissions)),
            Array.AsReadOnly(RequireEntitlements(entitlements)),
            Array.AsReadOnly(RequireConfiguration(configuration)),
            Array.AsReadOnly(RequireUi(uiContributions)),
            offline,
            license);
    }

    private static void RequirePublisherLicense(ModulePublisherDeclaration publisher, ModuleLicenseDeclaration license)
    {
        var privatePublisher = publisher.Classification == ModulePublisherClassification.PrivateOrganization;
        var privateLicense = license.License == ModuleLicenseModel.PrivateOrganization;
        if (privatePublisher != privateLicense)
            throw new ArgumentException("A private-organization module must use the private-organization license, and that license is only for a private-organization publisher.");
    }

    private static ModuleDependencyDeclaration[] RequireDependencies(
        IReadOnlyList<ModuleDependencyDeclaration>? dependencies,
        ModuleId ownerId)
    {
        var copy = IdentityCollections.Copy(dependencies, nameof(dependencies));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependency in copy)
        {
            if (!dependency.IsAssigned)
                throw new ArgumentException("Module dependency is incomplete.", nameof(dependencies));
            if (dependency.ModuleId == ownerId)
                throw new ArgumentException("A module cannot declare a dependency on itself.", nameof(dependencies));
            if (!seen.Add(dependency.ModuleId.Value))
                throw new ArgumentException("A module dependency can be declared only once.", nameof(dependencies));
        }

        return copy;
    }

    private static PublicApiDeclaration[] RequireApis(IReadOnlyList<PublicApiDeclaration>? publicApis)
    {
        var copy = IdentityCollections.Copy(publicApis, nameof(publicApis));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var api in copy)
        {
            if (!api.IsAssigned)
                throw new ArgumentException("Public API declaration is incomplete.", nameof(publicApis));
            if (!seen.Add(api.ApiId))
                throw new ArgumentException("A public API can be declared only once.", nameof(publicApis));
        }

        return copy;
    }

    private static DomainEventDeclaration[] RequireEvents(IReadOnlyList<DomainEventDeclaration>? domainEvents)
    {
        var copy = IdentityCollections.Copy(domainEvents, nameof(domainEvents));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var domainEvent in copy)
        {
            if (!domainEvent.IsAssigned)
                throw new ArgumentException("Domain event declaration is incomplete.", nameof(domainEvents));
            if (!seen.Add(domainEvent.EventId + "|" + domainEvent.Participation))
                throw new ArgumentException("A domain event participation can be declared only once.", nameof(domainEvents));
        }

        return copy;
    }

    private static PermissionDeclaration[] RequirePermissions(IReadOnlyList<PermissionDeclaration>? permissions)
    {
        var copy = IdentityCollections.Copy(permissions, nameof(permissions));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var permission in copy)
        {
            if (!permission.IsAssigned)
                throw new ArgumentException("Permission declaration is incomplete.", nameof(permissions));
            if (!seen.Add(permission.ResourceId + "|" + permission.Permission))
                throw new ArgumentException("A permission can be declared only once for a resource.", nameof(permissions));
        }

        return copy;
    }

    private static EntitlementDeclaration[] RequireEntitlements(IReadOnlyList<EntitlementDeclaration>? entitlements)
    {
        var copy = IdentityCollections.Copy(entitlements, nameof(entitlements));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entitlement in copy)
        {
            if (!entitlement.IsAssigned)
                throw new ArgumentException("Entitlement declaration is incomplete.", nameof(entitlements));
            if (!seen.Add(entitlement.EntitlementId + "|" + entitlement.Role))
                throw new ArgumentException("An entitlement role can be declared only once.", nameof(entitlements));
        }

        return copy;
    }

    private static ConfigurationDeclaration[] RequireConfiguration(IReadOnlyList<ConfigurationDeclaration>? configuration)
    {
        var copy = IdentityCollections.Copy(configuration, nameof(configuration));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in copy)
        {
            if (!item.IsAssigned)
                throw new ArgumentException("Configuration declaration is incomplete.", nameof(configuration));
            if (!seen.Add(item.ConfigurationId))
                throw new ArgumentException("A configuration id can be declared only once.", nameof(configuration));
        }

        return copy;
    }

    private static UiDeclaration[] RequireUi(IReadOnlyList<UiDeclaration>? uiContributions)
    {
        var copy = IdentityCollections.Copy(uiContributions, nameof(uiContributions));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var contribution in copy)
        {
            if (!contribution.IsAssigned)
                throw new ArgumentException("UI contribution is incomplete.", nameof(uiContributions));
            if (!seen.Add(contribution.ContributionId))
                throw new ArgumentException("A UI contribution can be declared only once.", nameof(uiContributions));
        }

        return copy;
    }
}

/// <summary>
/// Checks module manifests inside a supplied set.
/// Duplicate versions use semantic precedence and ignore build metadata.
/// The same module id keeps one publisher, category, and database schema boundary.
/// A schema boundary and a migration version belong to one module id.
/// This is not registration, persistence, dependency resolution, or activation.
/// A dependency target does not need to appear in the set.
/// </summary>
public static class ModuleManifestRules
{
    public static void EnsureDistinctDeclarations(IReadOnlyList<ModuleManifest>? manifests)
    {
        if (manifests is null)
            throw new ArgumentNullException(nameof(manifests));

        var publisherById = new Dictionary<string, string>(StringComparer.Ordinal);
        var categoryById = new Dictionary<string, ModuleCategory>(StringComparer.Ordinal);
        var schemaByModule = new Dictionary<string, string>(StringComparer.Ordinal);
        var moduleBySchema = new Dictionary<string, string>(StringComparer.Ordinal);
        var moduleByMigration = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new List<ModuleManifest>(manifests.Count);
        foreach (var manifest in manifests)
        {
            if (manifest is null)
                throw new ArgumentException("Module manifest is required.", nameof(manifests));

            var id = manifest.Id.Value;
            if (publisherById.TryGetValue(id, out var publisher) && publisher != manifest.Publisher.Publisher.Value)
                throw new ArgumentException("A module id cannot be declared with a different publisher.");
            if (categoryById.TryGetValue(id, out var category) && category != manifest.Category)
                throw new ArgumentException("A module id cannot be declared with a different category.");
            if (schemaByModule.TryGetValue(id, out var schema) && schema != manifest.Database.SchemaBoundaryId)
                throw new ArgumentException("A module id cannot be declared with a different database schema boundary.");
            if (moduleBySchema.TryGetValue(manifest.Database.SchemaBoundaryId, out var schemaOwner) && schemaOwner != id)
                throw new ArgumentException("A database schema boundary cannot belong to two module ids.");

            foreach (var migration in manifest.Database.Migrations)
            {
                if (moduleByMigration.TryGetValue(migration.Value, out var migrationOwner) && migrationOwner != id)
                    throw new ArgumentException("A database migration cannot belong to two module ids.");
                moduleByMigration[migration.Value] = id;
            }

            foreach (var previous in seen)
            {
                if (previous.Id == manifest.Id && SemanticVersion.Compare(previous.Version.Value, manifest.Version.Value) == 0)
                    throw new ArgumentException("The same module id and version is declared more than once.");
            }

            publisherById[id] = manifest.Publisher.Publisher.Value;
            categoryById[id] = manifest.Category;
            schemaByModule[id] = manifest.Database.SchemaBoundaryId;
            moduleBySchema[manifest.Database.SchemaBoundaryId] = id;
            seen.Add(manifest);
        }
    }
}
