using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.Contracts.Tests;

internal static class PluginContractSamples
{
    public static PluginManifest Manifest(
        string id,
        string version,
        (string Id, string Range)[]? dependencies = null,
        string[]? declaredCapabilities = null,
        string[]? requiredCapabilities = null)
    {
        var dependencyList = new List<PluginDependencyDeclaration>();
        if (dependencies is not null)
        {
            foreach (var dependency in dependencies)
                dependencyList.Add(new PluginDependencyDeclaration(PluginId.Parse(dependency.Id), SemanticVersionRange.Parse(dependency.Range)));
        }

        return PluginManifest.Create(
            PluginIdentity.Create(
                PluginId.Parse(id),
                PluginCode.Parse(id),
                id,
                null,
                PublisherId.Parse("druchi"),
                PluginVersion.Parse(version),
                [new SupportedApplicationDeclaration(ApplicationId.Parse("commerce"), SemanticVersionRange.Parse("^1.0.0"))],
                new EaosContractCompatibility(SemanticVersionRange.Parse("^1.0.0")),
                new MetadataSchemaCompatibility(SemanticVersionRange.Parse("^1.0.0"))),
            dependencyList,
            Capabilities(declaredCapabilities),
            Capabilities(requiredCapabilities),
            []);
    }

    public static PluginReference Reference(string id, string range) =>
        new(PluginId.Parse(id), SemanticVersionRange.Parse(range));

    public static ApplicationDefinition Definition(PluginReference[] mandatory, PluginReference[]? optional = null) =>
        ApplicationDefinition.Create(
            ApplicationId.Parse("commerce"),
            ApplicationCode.Parse("commerce"),
            "Commerce",
            null,
            ApplicationDefinitionVersion.Parse("1.0.0"),
            ApplicationDefinitionStatus.Active,
            mandatory,
            optional ?? [],
            [],
            MetadataNamespace.Parse("commerce"));

    public static ApplicationInstanceIdentity Instance(
        string compositionVersion = "1.0.0",
        ApplicationInstanceStatus status = ApplicationInstanceStatus.Active,
        string instanceId = "dev-commerce-north") =>
        ApplicationInstanceIdentity.Create(
            ApplicationInstanceId.Parse(instanceId),
            TenantId.Parse("dev-tenant"),
            ApplicationId.Parse("commerce"),
            FirmId.Parse(instanceId == "dev-commerce-north" ? "dev-firm-north" : "dev-firm-south"),
            InstanceCode.Parse(instanceId == "dev-commerce-north" ? "north-trading" : "south-trading"),
            status,
            CompositionVersion.Parse(compositionVersion),
            InstanceMetadataVersion.Parse("1.0.0"),
            ConfigurationVersion.Parse("1.0.0"));

    public static CompositionMembership Member(
        string id,
        string version,
        CompositionMembershipOrigin origin,
        PluginOperationalState? operationalState = null) =>
        CompositionMembership.Create(PluginId.Parse(id), PluginVersion.Parse(version), origin, operationalState);

    public static DependencyResolutionRequest Request(
        ApplicationInstanceIdentity? instance = null,
        ApplicationDefinition? application = null,
        IReadOnlyList<PluginManifest>? manifests = null,
        IReadOnlyList<CapabilityProviderSelection>? capabilityProviders = null) =>
        DependencyResolutionRequest.Create(
            instance ?? Instance(),
            application ?? Definition([Reference("sample-plugin-alpha", "^1.0.0")]),
            [],
            [],
            capabilityProviders ?? [],
            [],
            manifests ?? []);

    private static List<CapabilityId> Capabilities(string[]? values)
    {
        var capabilities = new List<CapabilityId>();
        if (values is null)
            return capabilities;
        foreach (var value in values)
            capabilities.Add(CapabilityId.Parse(value));
        return capabilities;
    }
}
