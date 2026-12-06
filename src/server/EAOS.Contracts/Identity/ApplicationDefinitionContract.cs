namespace EAOS.Contracts.Identity;

/// <summary>Availability of an application definition. This is not a plugin lifecycle state.</summary>
public enum ApplicationDefinitionStatus
{
    Active,
    Deprecated
}

/// <summary>Whether an application declares a plugin as mandatory or optional.</summary>
public enum PluginRequirement
{
    Mandatory,
    Optional
}

/// <summary>A plugin declaration and the semantic version range the application accepts.</summary>
public readonly record struct PluginReference
{
    public PluginReference(PluginId pluginId, SemanticVersionRange versionRange)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Plugin reference requires a plugin id.", nameof(pluginId));
        ArgumentNullException.ThrowIfNull(versionRange);
        PluginId = pluginId;
        VersionRange = versionRange;
    }

    public PluginId PluginId { get; }
    public SemanticVersionRange VersionRange { get; }
    public bool IsAssigned => PluginId.IsAssigned && VersionRange is not null;
}

/// <summary>
/// Platform-level application product definition.
/// Identity is <see cref="Id"/>. Display name, plugin versions, metadata, composition,
/// and database migration versions are separate and do not change <see cref="Id"/>.
/// This contract does not store or catalogue applications.
/// </summary>
public sealed class ApplicationDefinition
{
    private ApplicationDefinition(
        ApplicationId id,
        ApplicationCode code,
        string name,
        string description,
        ApplicationDefinitionVersion version,
        ApplicationDefinitionStatus status,
        IReadOnlyList<PluginReference> mandatoryPlugins,
        IReadOnlyList<PluginReference> optionalPlugins,
        IReadOnlyList<CapabilityId> supportedCapabilities,
        MetadataNamespace metadataNamespace)
    {
        Id = id;
        ApplicationCode = code;
        Name = name;
        Description = description;
        Version = version;
        Status = status;
        MandatoryPlugins = mandatoryPlugins;
        OptionalPlugins = optionalPlugins;
        SupportedCapabilities = supportedCapabilities;
        MetadataNamespace = metadataNamespace;
    }

    public ApplicationId Id { get; }
    public ApplicationCode ApplicationCode { get; }
    public string Name { get; }
    public string Description { get; }
    public ApplicationDefinitionVersion Version { get; }
    public ApplicationDefinitionStatus Status { get; }
    public IReadOnlyList<PluginReference> MandatoryPlugins { get; }
    public IReadOnlyList<PluginReference> OptionalPlugins { get; }
    public IReadOnlyList<CapabilityId> SupportedCapabilities { get; }
    public MetadataNamespace MetadataNamespace { get; }

    public static ApplicationDefinition Create(
        ApplicationId id,
        ApplicationCode code,
        string? name,
        string? description,
        ApplicationDefinitionVersion version,
        ApplicationDefinitionStatus status,
        IReadOnlyList<PluginReference>? mandatoryPlugins,
        IReadOnlyList<PluginReference>? optionalPlugins,
        IReadOnlyList<CapabilityId>? supportedCapabilities,
        MetadataNamespace metadataNamespace)
    {
        if (!id.IsAssigned)
            throw new ArgumentException("Application id is required.", nameof(id));
        if (!code.IsAssigned)
            throw new ArgumentException("Application code is required.", nameof(code));
        if (!version.IsAssigned)
            throw new ArgumentException("Application definition version is required.", nameof(version));
        if (!metadataNamespace.IsAssigned)
            throw new ArgumentException("Metadata namespace is required.", nameof(metadataNamespace));
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Application status is not valid.", nameof(status));

        var mandatory = RequirePlugins(mandatoryPlugins, nameof(mandatoryPlugins));
        var optional = RequirePlugins(optionalPlugins, nameof(optionalPlugins));
        EnsureDisjoint(mandatory, optional);
        var capabilities = RequireCapabilities(supportedCapabilities, nameof(supportedCapabilities));

        return new ApplicationDefinition(
            id,
            code,
            IdentityText.RequireName(name),
            IdentityText.NormalizeDescription(description),
            version,
            status,
            Array.AsReadOnly(mandatory),
            Array.AsReadOnly(optional),
            Array.AsReadOnly(capabilities),
            metadataNamespace);
    }

    /// <summary>Returns a definition with a new display name and the same application id.</summary>
    public ApplicationDefinition WithName(string? name) =>
        new(Id, ApplicationCode, IdentityText.RequireName(name), Description, Version, Status, MandatoryPlugins, OptionalPlugins, SupportedCapabilities, MetadataNamespace);

    public bool TryGetPluginRequirement(PluginId pluginId, out PluginRequirement requirement)
    {
        if (Contains(MandatoryPlugins, pluginId))
        {
            requirement = PluginRequirement.Mandatory;
            return true;
        }

        if (Contains(OptionalPlugins, pluginId))
        {
            requirement = PluginRequirement.Optional;
            return true;
        }

        requirement = default;
        return false;
    }

    private static PluginReference[] RequirePlugins(IReadOnlyList<PluginReference>? plugins, string paramName)
    {
        var copy = IdentityCollections.Copy(plugins, paramName);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var plugin in copy)
        {
            if (!plugin.IsAssigned)
                throw new ArgumentException("Plugin reference is incomplete.", paramName);
            if (!seen.Add(plugin.PluginId.Value))
                throw new ArgumentException("A plugin can be declared only once in the same requirement list.", paramName);
        }

        return copy;
    }

    private static void EnsureDisjoint(PluginReference[] mandatory, PluginReference[] optional)
    {
        var required = new HashSet<string>(StringComparer.Ordinal);
        foreach (var plugin in mandatory)
            required.Add(plugin.PluginId.Value);
        foreach (var plugin in optional)
        {
            if (required.Contains(plugin.PluginId.Value))
                throw new ArgumentException("A plugin cannot be both mandatory and optional.", nameof(optional));
        }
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

    private static bool Contains(IReadOnlyList<PluginReference> plugins, PluginId pluginId)
    {
        foreach (var plugin in plugins)
        {
            if (plugin.PluginId == pluginId)
                return true;
        }

        return false;
    }
}

/// <summary>
/// Checks identity uniqueness inside a supplied set of definitions.
/// This is not a database constraint. Catalogue persistence belongs to a later increment.
/// The same application id may appear at different versions. It cannot change code,
/// and one code cannot belong to two application ids.
/// Duplicate versions are detected by semantic precedence, which ignores build metadata.
/// The owner confirmed this on 3 December 2026.
/// <c>1.0.0</c> and <c>1.0.0+build</c> are the same declaration even though
/// <see cref="SemanticVersion.Equals(SemanticVersion)"/> treats their build metadata as distinct.
/// </summary>
public static class ApplicationDefinitionRules
{
    public static void EnsureDistinctDeclarations(IReadOnlyList<ApplicationDefinition>? definitions)
    {
        if (definitions is null)
            throw new ArgumentNullException(nameof(definitions));

        var codeById = new Dictionary<string, string>(StringComparer.Ordinal);
        var idByCode = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new List<ApplicationDefinition>(definitions.Count);
        foreach (var definition in definitions)
        {
            if (definition is null)
                throw new ArgumentException("Application definition is required.", nameof(definitions));

            var id = definition.Id.Value;
            var code = definition.ApplicationCode.Value;
            if (codeById.TryGetValue(id, out var existingCode) && existingCode != code)
                throw new ArgumentException("An application id cannot be declared with a different code.");
            if (idByCode.TryGetValue(code, out var existingId) && existingId != id)
                throw new ArgumentException("An application code cannot be declared for a different application id.");

            foreach (var previous in seen)
            {
                if (previous.Id == definition.Id && SemanticVersion.Compare(previous.Version.Value, definition.Version.Value) == 0)
                    throw new ArgumentException("The same application id and version is declared more than once.");
            }

            codeById[id] = code;
            idByCode[code] = id;
            seen.Add(definition);
        }
    }
}
