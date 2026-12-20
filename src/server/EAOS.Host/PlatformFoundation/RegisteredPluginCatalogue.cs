using EAOS.Host.PlatformAuthoring;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Available plugins are the registered catalogue contributions.
/// Authoring JSON, stale SQL rows, and application drafts cannot make an unregistered plugin available.
/// Application compatibility comes from the contribution descriptor, not from Host application maps.
/// </summary>
internal static class RegisteredPluginCatalogue
{
    public static void EnsureRegistered() => HostPluginRegistration.RegisterContributions();

    public static IReadOnlyList<PluginCatalogueDescriptor> Descriptors()
    {
        EnsureRegistered();
        return PluginContributionRegistry.CatalogueContributions()
            .Select(contribution => contribution.Descriptor)
            .ToArray();
    }

    public static IReadOnlySet<string> Ids() =>
        Descriptors().Select(descriptor => descriptor.Id).ToHashSet(StringComparer.Ordinal);

    public static bool IsRegistered(string? pluginId)
    {
        var id = (pluginId ?? "").Trim();
        return id.Length > 0 && Ids().Contains(id);
    }

    public static PluginCatalogueDescriptor? Find(string? pluginId)
    {
        var id = (pluginId ?? "").Trim();
        if (id.Length == 0)
            return null;
        return Descriptors().FirstOrDefault(descriptor => string.Equals(descriptor.Id, id, StringComparison.Ordinal));
    }

    public static bool SupportsApplication(PluginCatalogueDescriptor descriptor, string? applicationId, string? applicationCode)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var id = (applicationId ?? "").Trim();
        var code = (applicationCode ?? "").Trim();
        foreach (var declared in descriptor.Applications)
        {
            var application = (declared ?? "").Trim();
            if (application.Length == 0)
                continue;
            if (string.Equals(application, "both", StringComparison.OrdinalIgnoreCase))
                return true;
            if (id.Length > 0 && string.Equals(application, id, StringComparison.OrdinalIgnoreCase))
                return true;
            if (code.Length > 0 && string.Equals(application, code, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static PluginCatalogueDocument Project(PluginCatalogueDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        return new PluginCatalogueDocument
        {
            Revision = 1,
            SavedAtUtc = DateTimeOffset.UnixEpoch,
            Status = "Active",
            PluginId = descriptor.Id,
            PluginCode = descriptor.Id,
            Name = descriptor.Name,
            Description = descriptor.Description,
            PublisherId = descriptor.Publisher,
            Version = descriptor.Version,
            ContractCompatibility = "^1.0.0",
            SchemaCompatibility = "^1.0.0",
            SupportedApplications = descriptor.Applications
                .Where(application => !string.IsNullOrWhiteSpace(application))
                .Select(application => application.Trim())
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .Select(application => new SupportedApplicationRecord { ApplicationId = application, VersionRange = "^1.0.0" })
                .ToList(),
            Dependencies = descriptor.Dependencies
                .Where(dependency => !string.IsNullOrWhiteSpace(dependency))
                .Select(dependency => new PluginDependencyRecord { PluginId = dependency.Trim(), VersionRange = "^1.0.0" })
                .ToList(),
            DeclaredCapabilities = [],
            RequiredCapabilities = [],
            DatabaseRequirements = string.IsNullOrWhiteSpace(descriptor.MigrationId) ? [] : [descriptor.MigrationId]
        };
    }
}
