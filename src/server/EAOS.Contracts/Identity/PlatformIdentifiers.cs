using EAOS.Contracts.AppConfiguration;

namespace EAOS.Contracts.Identity;

/// <summary>
/// Length limits reused from the existing contract conventions.
/// Name and description follow the app-configuration label and description limits.
/// </summary>
public static class IdentityLimits
{
    public const int NameMaxLength = AppConfigurationLimits.LabelMaxLength;
    public const int DescriptionMaxLength = AppConfigurationLimits.DescriptionMaxLength;
    public const int SemanticVersionMaxLength = 256;
    public const int MigrationNameMaxLength = 80;
}

/// <summary>
/// Stable platform identifier. The character rules are the repository's existing
/// <see cref="DevelopmentIdentityPolicy.IsStableIdentifier"/> rules: 3–64 characters,
/// lowercase letters, digits, and hyphens, with no leading hyphen.
/// </summary>
internal static class PlatformIdentifier
{
    public static string Require(string? value, string concept)
    {
        var text = value?.Trim() ?? "";
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(text))
        {
            throw new ArgumentException(
                $"{concept} must be a stable identifier of 3 to {AppConfigurationLimits.ActorMaxLength} lowercase letters, digits, or hyphens, and it cannot start with a hyphen.",
                nameof(value));
        }

        return text;
    }
}

internal static class IdentityText
{
    public static string RequireName(string? value)
    {
        var text = value?.Trim() ?? "";
        if (text.Length is < 1 or > IdentityLimits.NameMaxLength || !IsSafeText(text))
            throw new ArgumentException("Name is required and must not contain control characters or connection material.", nameof(value));
        return text;
    }

    public static string NormalizeDescription(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";
        var text = value.Trim();
        if (text.Length > IdentityLimits.DescriptionMaxLength || !IsSafeText(text))
            throw new ArgumentException("Description must be 1000 characters or fewer and must not contain control characters or connection material.", nameof(value));
        return text;
    }

    private static bool IsSafeText(string value)
    {
        foreach (var character in value)
        {
            if (char.IsControl(character))
                return false;
        }

        return !value.Contains("Server=", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("Password=", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("Initial Catalog=", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("User ID=", StringComparison.OrdinalIgnoreCase)
            && !value.Contains("Pwd=", StringComparison.OrdinalIgnoreCase);
    }
}

internal static class IdentityCollections
{
    public static T[] Copy<T>(IReadOnlyList<T>? source, string paramName)
    {
        if (source is null)
            throw new ArgumentNullException(paramName);
        var copy = new T[source.Count];
        for (var i = 0; i < source.Count; i++)
            copy[i] = source[i];
        return copy;
    }
}

/// <summary>
/// Stable application identity. Independent of display name, code, and version.
/// This simple name is ambiguous with <c>System.ApplicationId</c> when both namespaces are imported.
/// Use <c>EAOS.Contracts.Identity.ApplicationId</c> or a using alias at those call sites.
/// </summary>
public readonly record struct ApplicationId
{
    private ApplicationId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static ApplicationId Parse(string? value) => new(PlatformIdentifier.Require(value, "Application id"));
    public override string ToString() => Value ?? "";
}

/// <summary>Unique application code. Uses the stable-identifier convention and is not the display name.</summary>
public readonly record struct ApplicationCode
{
    private ApplicationCode(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static ApplicationCode Parse(string? value) => new(PlatformIdentifier.Require(value, "Application code"));
    public override string ToString() => Value ?? "";
}

/// <summary>Stable plugin identity. Independent of display name and plugin version.</summary>
public readonly record struct PluginId
{
    private PluginId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static PluginId Parse(string? value) => new(PlatformIdentifier.Require(value, "Plugin id"));
    public override string ToString() => Value ?? "";
}

/// <summary>Unique plugin code. Uses the stable-identifier convention and is not the display name.</summary>
public readonly record struct PluginCode
{
    private PluginCode(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static PluginCode Parse(string? value) => new(PlatformIdentifier.Require(value, "Plugin code"));
    public override string ToString() => Value ?? "";
}

/// <summary>Server-resolved tenant identity. A browser-supplied value is not accepted by this type.</summary>
public readonly record struct TenantId
{
    private TenantId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static TenantId Parse(string? value) => new(PlatformIdentifier.Require(value, "Tenant id"));
    public override string ToString() => Value ?? "";
}

/// <summary>Server-resolved firm identity. One firm belongs to one application instance.</summary>
public readonly record struct FirmId
{
    private FirmId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static FirmId Parse(string? value) => new(PlatformIdentifier.Require(value, "Firm id"));
    public override string ToString() => Value ?? "";
}

/// <summary>Immutable application-instance identity.</summary>
public readonly record struct ApplicationInstanceId
{
    private ApplicationInstanceId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static ApplicationInstanceId Parse(string? value) => new(PlatformIdentifier.Require(value, "Application instance id"));
    public override string ToString() => Value ?? "";
}

/// <summary>Instance code. Uses the stable-identifier convention.</summary>
public readonly record struct InstanceCode
{
    private InstanceCode(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static InstanceCode Parse(string? value) => new(PlatformIdentifier.Require(value, "Instance code"));
    public override string ToString() => Value ?? "";
}

/// <summary>
/// Application metadata namespace. This is a stable identifier, not a CLR namespace,
/// database schema, or connection string.
/// </summary>
public readonly record struct MetadataNamespace
{
    private MetadataNamespace(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static MetadataNamespace Parse(string? value) => new(PlatformIdentifier.Require(value, "Metadata namespace"));
    public override string ToString() => Value ?? "";
}

/// <summary>Stable capability identifier. Capability resolution is outside this contract.</summary>
public readonly record struct CapabilityId
{
    private CapabilityId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static CapabilityId Parse(string? value) => new(PlatformIdentifier.Require(value, "Capability id"));
    public override string ToString() => Value ?? "";
}

/// <summary>
/// Plugin publisher identity. Uses the same stable-identifier convention as other owner ids.
/// </summary>
public readonly record struct PublisherId
{
    private PublisherId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static PublisherId Parse(string? value) => new(PlatformIdentifier.Require(value, "Publisher id"));
    public override string ToString() => Value ?? "";
}
