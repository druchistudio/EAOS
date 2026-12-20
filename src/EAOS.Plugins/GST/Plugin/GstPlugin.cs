using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;
using EAOS.PluginPlatform.Registration;

namespace EAOS.Plugins.GST;

/// <summary>
/// First-party GST plugin manifest. Registration is an in-memory
/// <see cref="FirstPartyPluginRegistry"/> call. This type does not start the host,
/// open a database, or publish an HTTP endpoint.
/// </summary>
public static class GstPlugin
{
    public const string Id = "gst";
    public const string Code = "gst";
    public const string DisplayName = "GST";
    public const string Version = "1.0.0";

    public static readonly string[] SupportedApplicationIds = ["commerce", "academy", "hospital", "resort", "trading"];

    public static readonly string[] DeclaredCapabilityIds =
    [
        "gst-registration",
        "gst-tax-determination",
        "gst-tax-calculation",
        "gst-compliance",
        "gst-input-tax-credit"
    ];

    public static PluginManifest Manifest { get; } = CreateManifest();

    public static PluginManifest Register(FirstPartyPluginRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return registry.Register(Manifest);
    }

    public static void RegisterContributions()
    {
        EAOS.PluginPlatform.Contributions.PluginContributionRegistry.Register(new GstCatalogueContribution());
        EAOS.PluginPlatform.Contributions.PluginContributionRegistry.Register(new GstMigrationSource());
        EAOS.PluginPlatform.Contributions.PluginContributionRegistry.Register(new GstRuntimeContributionSource());
        EAOS.PluginPlatform.Contributions.PluginContributionRegistry.Register(new GstPermissions());
    }

    private static PluginManifest CreateManifest()
    {
        var applications = SupportedApplicationIds
            .Select(id => new SupportedApplicationDeclaration(ApplicationId.Parse(id), SemanticVersionRange.Parse("^1.0.0")))
            .ToArray();
        var identity = PluginIdentity.Create(
            PluginId.Parse(Id),
            PluginCode.Parse(Code),
            DisplayName,
            "Universal GST registrations, tax rules, calculation snapshots, and compliance records for EAOS applications.",
            PublisherId.Parse("druchi"),
            PluginVersion.Parse(Version),
            applications,
            new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
            new MetadataSchemaCompatibility(SemanticVersionRange.Parse("^1.0.0")));
        return PluginManifest.Create(
            identity,
            [],
            DeclaredCapabilityIds.Select(CapabilityId.Parse).ToArray(),
            [],
            [DatabaseMigrationVersion.Parse(GstSchemaMigration.Id)]);
    }
}
