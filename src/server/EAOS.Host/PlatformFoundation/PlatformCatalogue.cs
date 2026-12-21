using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Registration;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Runtime view of the platform catalogue. Definitions are loaded from SaaSManagementDB.
/// This type does not scan assemblies and does not keep a second catalogue for requests.
/// </summary>
internal static class PlatformCatalogue
{
    public const string Commerce = "commerce";
    public const string Academy = "academy";
    public const string Studio = "studio";

    private static CatalogueSnapshot? _current;

    public static void Bind(CatalogueSnapshot snapshot) => _current = snapshot;

    private static CatalogueSnapshot Current => _current ?? throw new InvalidOperationException("The platform catalogue has not been loaded from the database.");

    public static IReadOnlyList<ApplicationSeed> Applications => Current.Applications.Where(application => application.Status == "active").ToArray();

    public static IReadOnlyList<ApplicationSeed> CustomerApplications => Applications.Where(application => application.CustomerOnboarding).ToArray();

    public static IReadOnlyList<PlanSeed> Plans => Current.Plans;

    public static IReadOnlyList<PluginSeed> Plugins => Current.Plugins;

    public static IReadOnlyList<FeatureSeed> Features => Current.Features;

    public static ModuleRegistry CreateRegistry()
    {
        var registry = new ModuleRegistry();
        foreach (var plugin in Plugins)
        {
            var exactVersions = PluginContributionRegistry.VersionedRuntimeContributions()
                .Where(source => string.Equals(source.PluginId, plugin.Id, StringComparison.Ordinal))
                .Where(source => PluginContributionRegistry.TryGetMigrationSource(plugin.Id, source.PluginVersion, out var migration)
                    && source.TenantSchemaCompatibility.EqualsContract(migration.TenantSchemaCompatibility))
                .Select(source => source.PluginVersion)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (exactVersions.Length == 0)
            {
                registry.Register(Manifest(plugin));
                continue;
            }

            foreach (var version in exactVersions)
                registry.Register(Manifest(plugin, version));
        }
        return registry;
    }

    public static bool IsApplication(string? code) =>
        CustomerApplications.Any(application => application.Code == (code ?? "").Trim());

    public static ApplicationSeed Application(string code) =>
        Applications.Single(item => item.Code == code);

    public static string DisplayName(string applicationCode)
    {
        var known = FindApplication(applicationCode);
        if (known is not null)
            return known.Name;
        foreach (var product in ProductDomains.Products)
        {
            if (string.Equals(product.Code, applicationCode, StringComparison.Ordinal))
                return product.Name;
        }

        return applicationCode;
    }

    public static ApplicationSeed? FindApplication(string? code) =>
        Applications.SingleOrDefault(item => item.Code == (code ?? "").Trim());

    public static string? ApplicationForPublicDomain(string? hostname)
    {
        var name = (hostname ?? "").Trim().TrimEnd('.').ToLowerInvariant();
        if (name.Length == 0)
            return null;
        foreach (var application in Applications)
        {
            var domain = application.PublicDomain?.Trim().TrimEnd('.').ToLowerInvariant();
            if (!string.IsNullOrEmpty(domain) && name == domain)
                return application.Code;
        }

        return null;
    }

    public static string? PublicDomain(string applicationCode) =>
        FindApplication(applicationCode)?.PublicDomain;

    public static PlanSeed? FindPlan(string? planId) =>
        Plans.SingleOrDefault(plan => plan.Id == planId);

    public static PluginSeed? FindPlugin(string? pluginId) =>
        Plugins.SingleOrDefault(plugin => plugin.Id == pluginId);

    public static bool Supports(PluginSeed plugin, string applicationCode) =>
        Current.PluginApplications.Any(item => item.PluginId == plugin.Id && item.ApplicationCode == applicationCode);

    public static IReadOnlyList<PluginSeed> ForApplication(string applicationCode) =>
        Plugins.Where(plugin => Supports(plugin, applicationCode)).ToArray();

    public static bool IsMandatory(string pluginId, string applicationCode) =>
        string.Equals(Requirement(pluginId, applicationCode), "Mandatory", StringComparison.Ordinal);

    public static string Requirement(string pluginId, string applicationCode) =>
        Current.PluginApplications.FirstOrDefault(item => item.PluginId == pluginId && item.ApplicationCode == applicationCode)?.Requirement ?? "Optional";

    public static IReadOnlyList<string> ApplicationCodes(string pluginId)
    {
        var codes = Current.PluginApplications
            .Where(item => item.PluginId == pluginId)
            .Select(item => item.ApplicationCode)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (codes.Length > 0)
            return codes;
        var plugin = FindPlugin(pluginId);
        if (plugin is null)
            return [];
        return plugin.Applications == "both"
            ? CustomerApplications.Select(item => item.Code).ToArray()
            : [plugin.Applications];
    }

    /// <summary>
    /// Plugins whose application plugin setup marks them Mandatory for this application.
    /// The plugin.Mandatory flag is not the composition source.
    /// </summary>
    public static IReadOnlyList<ModuleId> Mandatory(string applicationCode) =>
        ForApplication(applicationCode)
            .Where(plugin => IsMandatory(plugin.Id, applicationCode))
            .Select(plugin => ModuleId.Parse(plugin.Id))
            .ToArray();

    public static bool IsIncluded(PluginSeed plugin, string applicationCode, int numericLevel)
    {
        if (IsMandatory(plugin.Id, applicationCode))
            return true;
        var plan = Plans.FirstOrDefault(item => item.ApplicationCode == applicationCode && item.NumericLevel == numericLevel);
        if (plan is not null && Current.PlanPlugins.TryGetValue(plan.Id, out var included))
            return included.Contains(plugin.Id);
        return IncludedByLevel(plugin, applicationCode, numericLevel);
    }

    public static bool IncludedByLevel(PluginSeed plugin, string applicationCode, int numericLevel)
    {
        if (plugin.Applications != "both" && plugin.Applications != applicationCode)
        {
            if (_current is null || !Supports(plugin, applicationCode))
                return false;
        }

        if (_current is not null && IsMandatory(plugin.Id, applicationCode))
            return true;
        return plugin.IncludedFromLevel is int level && numericLevel >= level;
    }

    public static string UpgradePlanName(string applicationCode, int minimumLevel)
    {
        var plan = Plans.Where(item => item.ApplicationCode == applicationCode && item.NumericLevel >= minimumLevel && item.Price is not null)
            .OrderBy(item => item.NumericLevel)
            .First();
        return plan.DisplayName;
    }

    private static ModuleManifest Manifest(PluginSeed plugin, string? versionOverride = null)
    {
        var applications = Current.PluginApplications.Where(item => item.PluginId == plugin.Id).Select(item => item.ApplicationCode).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        if (applications.Length == 0)
            applications = plugin.Applications == "both"
                ? CustomerApplications.Select(item => item.Code).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray()
                : [plugin.Applications];
        var mandatory = applications.Any(code => IsMandatory(plugin.Id, code));
        var license = plugin.Price is decimal price
            ? new ModuleLicenseDeclaration(ModuleLicenseModel.Subscription, price, "USD", true)
            : new ModuleLicenseDeclaration(ModuleLicenseModel.Included, null, null, false);
        return ModuleManifest.Create(
            ModuleId.Parse(plugin.Id),
            plugin.Name,
            ModuleVersion.Parse(versionOverride ?? plugin.Version),
            new ModulePublisherDeclaration(PublisherId.Parse(plugin.Publisher), ModulePublisherClassification.FirstParty, null, null),
            mandatory ? ModuleCategory.Foundational : ModuleCategory.Operational,
            plugin.Description,
            ModuleCompatibility.Create(
                new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
                applications.Select(code => new SupportedApplicationDeclaration(ApplicationId.Parse(code), SemanticVersionRange.Parse("^1.0.0"))).ToArray()),
            plugin.Dependencies.Select(id => new ModuleDependencyDeclaration(ModuleId.Parse(id), SemanticVersionRange.Parse("^1.0.0"))).ToArray(),
            DatabaseOwnershipDeclaration.Create(plugin.Id + "-data", [DatabaseMigrationVersion.Parse(plugin.Migration)]),
            [],
            [],
            [new PermissionDeclaration(plugin.Id, ModulePermission.Read), new PermissionDeclaration(plugin.Id, ModulePermission.Create)],
            [new EntitlementDeclaration(plugin.EntitlementId, plugin.Name, EntitlementRole.Requires)],
            plugin.RequiredConfigurationId is null ? [] : [new ConfigurationDeclaration(plugin.RequiredConfigurationId, true)],
            [],
            new OfflineCapabilityDeclaration(false, OfflineSyncRequirement.None),
            license);
    }
}

internal sealed class CatalogueSnapshot
{
    public required IReadOnlyList<ApplicationSeed> Applications { get; init; }
    public required IReadOnlyList<PlanSeed> Plans { get; init; }
    public required IReadOnlyList<PluginSeed> Plugins { get; init; }
    public required IReadOnlyList<FeatureSeed> Features { get; init; }
    public required IReadOnlyList<PluginApplicationSeed> PluginApplications { get; init; }
    public required Dictionary<string, HashSet<string>> PlanPlugins { get; init; }
    public required IReadOnlyList<RuntimeContribution> Contributions { get; init; }
}

internal sealed record PluginApplicationSeed(string PluginId, string ApplicationCode, string Requirement);

internal sealed record ApplicationSeed(string Code, string Name, string Summary, string? PublicDomain, bool CustomerOnboarding, string Status);

internal sealed record PlanSeed(string Id, string ApplicationCode, string DisplayName, string Description, int NumericLevel, decimal? Price, string[] Benefits);

internal sealed record PluginSeed(
    string Id,
    string Name,
    string Description,
    string[] Features,
    string Applications,
    bool Mandatory,
    decimal? Price,
    int? IncludedFromLevel,
    string[] Dependencies,
    string? RequiredConfigurationId,
    string EntitlementId,
    string MigrationId,
    string Version,
    string Publisher)
{
    public string Migration => MigrationId;
}

internal sealed record FeatureSeed(string Id, string Name, string ApplicationCode, string PluginId, int? MinimumLevel, string Scope = "page");
