using System.Globalization;

namespace EAOS.Contracts.Identity;

/// <summary>Version of an application product definition. Not a plugin, metadata, composition, or migration version.</summary>
public readonly record struct ApplicationDefinitionVersion
{
    private ApplicationDefinitionVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static ApplicationDefinitionVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Application definition version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>Version of one plugin. Independent of the application definition version.</summary>
public readonly record struct PluginVersion
{
    private PluginVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static PluginVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Plugin version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>Version of one application instance's plugin composition. Not any individual plugin version.</summary>
public readonly record struct CompositionVersion
{
    private CompositionVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static CompositionVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Composition version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>
/// Version of an application instance's metadata customization.
/// Not the metadata schema version and not a metadata definition version.
/// </summary>
public readonly record struct InstanceMetadataVersion
{
    private InstanceMetadataVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static InstanceMetadataVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Instance metadata version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>
/// Version of an application instance's configuration snapshot.
/// Not the integer schema version used by app configuration.
/// </summary>
public readonly record struct ConfigurationVersion
{
    private ConfigurationVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static ConfigurationVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Configuration version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>Version of the EAOS contract surface a plugin declares compatibility with.</summary>
public readonly record struct EaosContractVersion
{
    private EaosContractVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static EaosContractVersion Parse(string? text) => new(SemanticVersion.Parse(text, "EAOS contract version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>Version of the metadata schema contract. Independent of a metadata definition version.</summary>
public readonly record struct MetadataSchemaVersion
{
    private MetadataSchemaVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static MetadataSchemaVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Metadata schema version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>
/// Version of one metadata definition. Definition execution is outside this contract.
/// This type is not an instance metadata version and not a schema version.
/// </summary>
public readonly record struct MetadataDefinitionVersion
{
    private MetadataDefinitionVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static MetadataDefinitionVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Metadata definition version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>
/// Identity of an applied database migration. The accepted shape is the repository's existing
/// migration name: a 14-digit timestamp, an underscore, and a letter-led name,
/// for example 20261122054806_InitialAppConfiguration.
/// This is not a semantic version. Applying migrations is outside this contract.
/// </summary>
public readonly record struct DatabaseMigrationVersion
{
    private DatabaseMigrationVersion(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;

    public static DatabaseMigrationVersion Parse(string? text)
    {
        var value = text?.Trim() ?? "";
        var separator = value.IndexOf('_');
        if (separator != 14)
            throw new ArgumentException("Database migration version must be a 14-digit timestamp, an underscore, and a name.", nameof(text));
        if (!DateTime.TryParseExact(value[..14], "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ArgumentException("Database migration version timestamp is not valid.", nameof(text));
        var name = value[(separator + 1)..];
        if (name.Length is < 1 or > IdentityLimits.MigrationNameMaxLength || name[0] is < 'A' or > 'Z')
            throw new ArgumentException("Database migration version name is not valid.", nameof(text));
        foreach (var character in name)
        {
            if (!char.IsAsciiLetterOrDigit(character))
                throw new ArgumentException("Database migration version name is not valid.", nameof(text));
        }

        return new DatabaseMigrationVersion(value);
    }

    public override string ToString() => Value ?? "";
}

/// <summary>Structured EAOS contract compatibility range. Comparison does not use the version text.</summary>
public readonly record struct EaosContractCompatibility
{
    public EaosContractCompatibility(SemanticVersionRange versions)
    {
        ArgumentNullException.ThrowIfNull(versions);
        Versions = versions;
    }

    public SemanticVersionRange Versions { get; }
    public bool IsAssigned => Versions is not null;

    public bool IsSatisfiedBy(EaosContractVersion version)
    {
        if (!IsAssigned)
            throw new ArgumentException("EAOS contract compatibility is required.");
        if (!version.IsAssigned)
            throw new ArgumentException("EAOS contract version is required.", nameof(version));
        return Versions.IsSatisfiedBy(version.Value);
    }
}

/// <summary>Structured metadata schema compatibility range. Independent of plugin version.</summary>
public readonly record struct MetadataSchemaCompatibility
{
    public MetadataSchemaCompatibility(SemanticVersionRange versions)
    {
        ArgumentNullException.ThrowIfNull(versions);
        Versions = versions;
    }

    public SemanticVersionRange Versions { get; }
    public bool IsAssigned => Versions is not null;

    public bool IsSatisfiedBy(MetadataSchemaVersion version)
    {
        if (!IsAssigned)
            throw new ArgumentException("Metadata schema compatibility is required.");
        if (!version.IsAssigned)
            throw new ArgumentException("Metadata schema version is required.", nameof(version));
        return Versions.IsSatisfiedBy(version.Value);
    }
}
