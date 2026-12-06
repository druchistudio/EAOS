namespace EAOS.Contracts.Identity;

/// <summary>
/// An application a plugin can support, with the application definition versions it accepts.
/// The version range is structured. It is not compared as text.
/// </summary>
public readonly record struct SupportedApplicationDeclaration
{
    public SupportedApplicationDeclaration(ApplicationId applicationId, SemanticVersionRange versions)
    {
        if (!applicationId.IsAssigned)
            throw new ArgumentException("Supported application requires an application id.", nameof(applicationId));
        ArgumentNullException.ThrowIfNull(versions);
        ApplicationId = applicationId;
        Versions = versions;
    }

    public ApplicationId ApplicationId { get; }
    public SemanticVersionRange Versions { get; }
    public bool IsAssigned => ApplicationId.IsAssigned && Versions is not null;

    public bool IsSatisfiedBy(ApplicationId applicationId, ApplicationDefinitionVersion version)
    {
        if (!IsAssigned)
            throw new ArgumentException("Supported application declaration is incomplete.");
        if (!applicationId.IsAssigned)
            throw new ArgumentException("Application id is required.", nameof(applicationId));
        if (!version.IsAssigned)
            throw new ArgumentException("Application definition version is required.", nameof(version));
        return ApplicationId == applicationId && Versions.IsSatisfiedBy(version.Value);
    }
}

/// <summary>
/// Plugin identity, version, and compatibility declarations.
/// <see cref="Id"/> stays stable when the display name changes.
/// <see cref="Version"/> is independent of the application definition version,
/// the metadata schema version, and the metadata definition version.
/// This contract does not register, load, install, or resolve plugin dependencies.
/// </summary>
public sealed class PluginIdentity
{
    private PluginIdentity(
        PluginId id,
        PluginCode code,
        string name,
        string description,
        PublisherId publisher,
        PluginVersion version,
        IReadOnlyList<SupportedApplicationDeclaration> supportedApplications,
        EaosContractCompatibility contractCompatibility,
        MetadataSchemaCompatibility metadataSchemaCompatibility)
    {
        Id = id;
        PluginCode = code;
        Name = name;
        Description = description;
        Publisher = publisher;
        Version = version;
        SupportedApplications = supportedApplications;
        ContractCompatibility = contractCompatibility;
        MetadataSchemaCompatibility = metadataSchemaCompatibility;
    }

    public PluginId Id { get; }
    public PluginCode PluginCode { get; }
    public string Name { get; }
    public string Description { get; }
    public PublisherId Publisher { get; }
    public PluginVersion Version { get; }
    public IReadOnlyList<SupportedApplicationDeclaration> SupportedApplications { get; }
    public EaosContractCompatibility ContractCompatibility { get; }
    public MetadataSchemaCompatibility MetadataSchemaCompatibility { get; }

    public static PluginIdentity Create(
        PluginId id,
        PluginCode code,
        string? name,
        string? description,
        PublisherId publisher,
        PluginVersion version,
        IReadOnlyList<SupportedApplicationDeclaration>? supportedApplications,
        EaosContractCompatibility contractCompatibility,
        MetadataSchemaCompatibility metadataSchemaCompatibility)
    {
        if (!id.IsAssigned)
            throw new ArgumentException("Plugin id is required.", nameof(id));
        if (!code.IsAssigned)
            throw new ArgumentException("Plugin code is required.", nameof(code));
        if (!publisher.IsAssigned)
            throw new ArgumentException("Publisher id is required.", nameof(publisher));
        if (!version.IsAssigned)
            throw new ArgumentException("Plugin version is required.", nameof(version));
        if (!contractCompatibility.IsAssigned)
            throw new ArgumentException("EAOS contract compatibility is required.", nameof(contractCompatibility));
        if (!metadataSchemaCompatibility.IsAssigned)
            throw new ArgumentException("Metadata schema compatibility is required.", nameof(metadataSchemaCompatibility));

        var applications = IdentityCollections.Copy(supportedApplications, nameof(supportedApplications));
        if (applications.Length == 0)
            throw new ArgumentException("A plugin must declare at least one supported application.", nameof(supportedApplications));

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var application in applications)
        {
            if (!application.IsAssigned)
                throw new ArgumentException("Supported application declaration is incomplete.", nameof(supportedApplications));
            if (!seen.Add(application.ApplicationId.Value))
                throw new ArgumentException("A plugin can declare an application only once.", nameof(supportedApplications));
        }

        return new PluginIdentity(
            id,
            code,
            IdentityText.RequireName(name),
            IdentityText.NormalizeDescription(description),
            publisher,
            version,
            Array.AsReadOnly(applications),
            contractCompatibility,
            metadataSchemaCompatibility);
    }

    /// <summary>Returns the same plugin id and version with a new display name.</summary>
    public PluginIdentity WithName(string? name) =>
        new(Id, PluginCode, IdentityText.RequireName(name), Description, Publisher, Version, SupportedApplications, ContractCompatibility, MetadataSchemaCompatibility);

    public bool IsCompatibleWith(
        ApplicationId applicationId,
        ApplicationDefinitionVersion applicationVersion,
        EaosContractVersion contractVersion,
        MetadataSchemaVersion schemaVersion)
    {
        foreach (var application in SupportedApplications)
        {
            if (!application.IsSatisfiedBy(applicationId, applicationVersion))
                continue;
            return ContractCompatibility.IsSatisfiedBy(contractVersion)
                && MetadataSchemaCompatibility.IsSatisfiedBy(schemaVersion);
        }

        return false;
    }
}

/// <summary>
/// Checks plugin identity inside a supplied set.
/// The same plugin id may appear at different versions and must keep the same code.
/// One code cannot belong to two plugin ids. This is not registration or persistence.
/// Duplicate versions use semantic precedence and ignore build metadata, matching
/// <see cref="ApplicationDefinitionRules"/>. The owner confirmed this on 3 December 2026.
/// Exact version equality still includes build metadata and is a separate comparison.
/// </summary>
public static class PluginIdentityRules
{
    public static void EnsureDistinctDeclarations(IReadOnlyList<PluginIdentity>? plugins)
    {
        if (plugins is null)
            throw new ArgumentNullException(nameof(plugins));

        var codeById = new Dictionary<string, string>(StringComparer.Ordinal);
        var idByCode = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new List<PluginIdentity>(plugins.Count);
        foreach (var plugin in plugins)
        {
            if (plugin is null)
                throw new ArgumentException("Plugin identity is required.", nameof(plugins));

            var id = plugin.Id.Value;
            var code = plugin.PluginCode.Value;
            if (codeById.TryGetValue(id, out var existingCode) && existingCode != code)
                throw new ArgumentException("A plugin id cannot be declared with a different code.");
            if (idByCode.TryGetValue(code, out var existingId) && existingId != id)
                throw new ArgumentException("A plugin code cannot be declared for a different plugin id.");

            foreach (var previous in seen)
            {
                if (previous.Id == plugin.Id && SemanticVersion.Compare(previous.Version.Value, plugin.Version.Value) == 0)
                    throw new ArgumentException("The same plugin id and version is declared more than once.");
            }

            codeById[id] = code;
            idByCode[code] = id;
            seen.Add(plugin);
        }
    }
}
