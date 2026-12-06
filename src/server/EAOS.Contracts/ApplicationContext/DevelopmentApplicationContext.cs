using EAOS.Contracts.AppConfiguration;

namespace EAOS.Contracts.ApplicationContext;

/// <summary>
/// Development-only tenant application context.
/// Production authentication and tenant resolution are not implemented.
/// This contract has no database connection string, catalog, or credential fields.
/// Browser-supplied identifiers are never an input to <see cref="DevelopmentApplicationContextPolicy.CreateDocument"/>.
/// </summary>
public sealed class DevelopmentApplicationContextOptions
{
    public const string SectionName = "DevelopmentApplicationContext";

    public bool Enabled { get; set; }
    public string TenantId { get; set; } = "";
    public string TenantDisplayName { get; set; } = "";
    public List<DevelopmentApplicationOptions> Applications { get; set; } = [];
}

public sealed class DevelopmentApplicationOptions
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool BusinessFunctionalityImplemented { get; set; }
    public List<DevelopmentInstanceOptions> Instances { get; set; } = [];
}

public sealed class DevelopmentInstanceOptions
{
    public string InstanceId { get; set; } = "";
    public string FirmId { get; set; } = "";
    public string FirmName { get; set; } = "";
    public string Label { get; set; } = "";
}

public sealed record DevelopmentApplicationContextDocument
{
    public required string Resolution { get; init; }
    public required string AuthoritativeSource { get; init; }
    public required string ProductionAuthentication { get; init; }
    public required DevelopmentTenantDocument Tenant { get; init; }
    public required IReadOnlyList<DevelopmentApplicationDocument> Applications { get; init; }
}

public sealed record DevelopmentTenantDocument(string Id, string DisplayName);

public sealed record DevelopmentApplicationDocument(
    string Code,
    string Name,
    bool BusinessFunctionalityImplemented,
    IReadOnlyList<DevelopmentInstanceDocument> Instances);

public sealed record DevelopmentInstanceDocument(
    string InstanceId,
    string FirmId,
    string FirmName,
    string Label,
    string Source,
    string DatabaseIsolation);

public static class DevelopmentApplicationContextPolicy
{
    public const string SectionName = DevelopmentApplicationContextOptions.SectionName;
    public const string UntrustedContextCode = "UNTRUSTED_CONTEXT_IDENTIFIER";
    public const string UnavailableCode = "DEVELOPMENT_CONTEXT_UNAVAILABLE";
    public const string Resolution = "development-only";
    public const string AuthoritativeSource = "server-configuration";
    public const string ProductionAuthentication = "not-implemented";
    public const string FixtureSource = "development-fixture";
    public const string DatabaseIsolation = "isolated-instance-database-not-provisioned";

    private static readonly HashSet<string> AllowedApplicationCodes = new(StringComparer.Ordinal) { "commerce", "academy" };
    private static readonly HashSet<string> ForbiddenKeyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "connectionstring",
        "connectionstrings",
        "database",
        "catalog",
        "password",
        "datasource",
        "userid"
    };

    public static readonly string[] UntrustedRequestNames =
    [
        "tenantid",
        "instanceid",
        "applicationinstanceid",
        "firmid",
        "connectionstring",
        "database",
        "catalog",
        "datasource"
    ];

    public static void EnsureEnabledOnlyInDevelopment(bool isDevelopmentEnvironment, bool enabled)
    {
        if (enabled && !isDevelopmentEnvironment)
        {
            throw new InvalidOperationException(
                "Development application context cannot be enabled outside the Development environment.");
        }
    }

    public static void RejectForbiddenKeys(IEnumerable<string> relativeKeyPaths)
    {
        foreach (var path in relativeKeyPaths)
        {
            foreach (var segment in path.Split(':', StringSplitOptions.RemoveEmptyEntries))
            {
                if (ForbiddenKeyNames.Contains(NormalizeKey(segment)))
                {
                    throw new InvalidOperationException(
                        "Development application context configuration must not include database connection material.");
                }
            }
        }
    }

    public static DevelopmentApplicationContextDocument? CreateIfEnabled(
        bool isDevelopmentEnvironment,
        bool enabled,
        DevelopmentApplicationContextOptions options)
    {
        EnsureEnabledOnlyInDevelopment(isDevelopmentEnvironment, enabled);
        if (!isDevelopmentEnvironment || !enabled)
            return null;
        return CreateDocument(options);
    }

    public static DevelopmentApplicationContextDocument CreateDocument(DevelopmentApplicationContextOptions options)
    {
        var tenantId = options.TenantId?.Trim() ?? "";
        var tenantName = options.TenantDisplayName?.Trim() ?? "";
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(tenantId) || !IsDisplayName(tenantName))
        {
            throw new InvalidOperationException(
                "Development application context requires a stable server-configured tenant id and display name.");
        }

        var applications = options.Applications ?? [];
        if (applications.Count > 10)
            throw new InvalidOperationException("Development application context contains too many applications.");

        var seenCodes = new HashSet<string>(StringComparer.Ordinal);
        var seenInstances = new HashSet<string>(StringComparer.Ordinal);
        var seenFirms = new HashSet<string>(StringComparer.Ordinal);
        var documents = new List<DevelopmentApplicationDocument>(applications.Count);

        foreach (var application in applications)
        {
            var code = application.Code?.Trim() ?? "";
            var name = application.Name?.Trim() ?? "";
            if (!AllowedApplicationCodes.Contains(code) || !seenCodes.Add(code) || !IsDisplayName(name))
            {
                throw new InvalidOperationException(
                    "Development application context applications must be commerce or academy, each configured once, with a display name.");
            }

            if (application.BusinessFunctionalityImplemented)
            {
                throw new InvalidOperationException(
                    "Development application context cannot claim business functionality is implemented.");
            }

            var instances = application.Instances ?? [];
            if (instances.Count > 20)
                throw new InvalidOperationException("Development application context contains too many instances.");

            var instanceDocuments = new List<DevelopmentInstanceDocument>(instances.Count);
            foreach (var instance in instances)
            {
                var instanceId = instance.InstanceId?.Trim() ?? "";
                var firmId = instance.FirmId?.Trim() ?? "";
                var firmName = instance.FirmName?.Trim() ?? "";
                var label = instance.Label?.Trim() ?? "";
                if (!DevelopmentIdentityPolicy.IsStableIdentifier(instanceId)
                    || !DevelopmentIdentityPolicy.IsStableIdentifier(firmId)
                    || !IsDisplayName(firmName)
                    || !IsDisplayName(label)
                    || !seenInstances.Add(instanceId)
                    || !seenFirms.Add(firmId))
                {
                    throw new InvalidOperationException(
                        "Each development instance and firm must be a unique stable identifier. One firm belongs to one application instance.");
                }

                instanceDocuments.Add(new DevelopmentInstanceDocument(
                    instanceId,
                    firmId,
                    firmName,
                    label,
                    FixtureSource,
                    DatabaseIsolation));
            }

            documents.Add(new DevelopmentApplicationDocument(code, name, false, instanceDocuments));
        }

        return new DevelopmentApplicationContextDocument
        {
            Resolution = Resolution,
            AuthoritativeSource = AuthoritativeSource,
            ProductionAuthentication = ProductionAuthentication,
            Tenant = new DevelopmentTenantDocument(tenantId, tenantName),
            Applications = documents
        };
    }

    public static bool IsUntrustedRequestName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;
        var normalized = NormalizeKey(name);
        if (normalized.StartsWith("x", StringComparison.OrdinalIgnoreCase) && name.Contains('-', StringComparison.Ordinal))
            normalized = NormalizeKey(name.StartsWith("X-", StringComparison.OrdinalIgnoreCase) ? name[2..] : name);
        return UntrustedRequestNames.Contains(normalized, StringComparer.Ordinal);
    }

    public static string NormalizeKey(string value)
    {
        var buffer = new char[value.Length];
        var length = 0;
        foreach (var character in value)
        {
            if (character is '-' or '_' or ' ')
                continue;
            buffer[length++] = char.ToLowerInvariant(character);
        }
        return new string(buffer, 0, length);
    }

    private static bool IsDisplayName(string value)
    {
        if (value.Length is < 1 or > 80 || ContainsConnectionMaterial(value))
            return false;
        foreach (var character in value)
        {
            if (char.IsControl(character))
                return false;
        }
        return true;
    }

    private static bool ContainsConnectionMaterial(string value)
    {
        return value.Contains("Server=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Password=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Initial Catalog=", StringComparison.OrdinalIgnoreCase);
    }
}
