using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.Contracts.Tests;

public class DependencyGraphTests
{
    [Fact]
    public void Represents_a_shared_dependency_once_and_keeps_every_dependant()
    {
        var inventory = PluginId.Parse("inventory");
        var version = PluginVersion.Parse("1.0.0");
        var dependency = new PluginDependencyDeclaration(inventory, SemanticVersionRange.Parse("^1.0.0"));
        var graph = DependencyGraph.Create(
            [
                Node("sales", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))),
                Node("inventory", "1.0.0",
                    DependencyExplanation.PluginRequirement(PluginId.Parse("sales"), dependency),
                    DependencyExplanation.PluginRequirement(PluginId.Parse("product-catalogue"), dependency)),
                Node("product-catalogue", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Optional, SemanticVersionRange.Parse("^1.0.0")))
            ],
            [
                new PluginDependencyEdge(PluginId.Parse("sales"), dependency, version),
                new PluginDependencyEdge(PluginId.Parse("product-catalogue"), dependency, version)
            ],
            []);

        Assert.Equal(["inventory", "product-catalogue", "sales"], graph.Nodes.Select(node => node.PluginId.Value));
        Assert.Equal(["product-catalogue", "sales"], graph.PluginEdges.Select(edge => edge.ConsumerId.Value));
        var shared = graph.Find(inventory);
        Assert.NotNull(shared);
        Assert.Equal(CompositionMembershipOrigin.Transitive, shared.Origin);
        Assert.Equal(["product-catalogue", "sales"], shared.Explanations.Select(explanation => explanation.ConsumerId.Value));
        Assert.Throws<ArgumentException>(() => DependencyGraph.Create(
            [
                Node("inventory", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))),
                Node("inventory", "1.2.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Optional, SemanticVersionRange.Parse("^1.0.0")))
            ],
            [],
            []));
    }

    [Fact]
    public void Orders_nodes_edges_and_diagnostics_without_using_input_order()
    {
        var capability = new CapabilityDependencyEdge(PluginId.Parse("sales"), CapabilityId.Parse("pricing-read"), PluginId.Parse("pricing"));
        var earlierCapability = new CapabilityDependencyEdge(PluginId.Parse("product-catalogue"), CapabilityId.Parse("pricing-read"), PluginId.Parse("pricing"));
        var dependency = new PluginDependencyDeclaration(PluginId.Parse("inventory"), SemanticVersionRange.Parse("^1.0.0"));
        var graph = DependencyGraph.Create(
            [
                Node("sales", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))),
                Node("pricing", "1.0.0", DependencyExplanation.CapabilityRequirement(PluginId.Parse("sales"), CapabilityId.Parse("pricing-read"), ProviderSelectionKind.SingleRegisteredProvider)),
                Node("product-catalogue", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Optional, SemanticVersionRange.Parse("^1.0.0"))),
                Node("inventory", "1.0.0", DependencyExplanation.PluginRequirement(PluginId.Parse("sales"), dependency))
            ],
            [
                new PluginDependencyEdge(PluginId.Parse("sales"), dependency, PluginVersion.Parse("1.0.0")),
                new PluginDependencyEdge(PluginId.Parse("product-catalogue"), dependency, PluginVersion.Parse("1.0.0"))
            ],
            [capability, earlierCapability]);

        Assert.Equal(["inventory", "pricing", "product-catalogue", "sales"], graph.Nodes.Select(node => node.PluginId.Value));
        Assert.Equal(["product-catalogue", "sales"], graph.PluginEdges.Select(edge => edge.ConsumerId.Value));
        Assert.Equal(["product-catalogue", "sales"], graph.CapabilityEdges.Select(edge => edge.ConsumerId.Value));
        Assert.Equal(DependencyEdgePosition(graph), graph.PluginEdges.Count + graph.CapabilityEdges.Count);
    }

    [Fact]
    public void Distinguishes_plugin_edges_from_capability_edges()
    {
        Assert.Null(typeof(CapabilityDependencyEdge).GetProperty(nameof(SemanticVersionRange)));
        Assert.Null(typeof(PluginDependencyEdge).GetProperty(nameof(CapabilityId)));
        Assert.NotNull(typeof(CapabilityDependencyEdge).GetProperty(nameof(CapabilityDependencyEdge.CapabilityId)));
        Assert.NotNull(typeof(PluginDependencyEdge).GetProperty(nameof(PluginDependencyEdge.Dependency)));
        Assert.Throws<ArgumentException>(() => new PluginDependencyEdge(
            PluginId.Parse("inventory"),
            new PluginDependencyDeclaration(PluginId.Parse("inventory"), SemanticVersionRange.Parse("^1.0.0")),
            PluginVersion.Parse("1.0.0")));
    }

    [Fact]
    public void Uses_the_strongest_membership_origin()
    {
        var node = DependencyNode.Create(
            PluginId.Parse("inventory"),
            PluginVersion.Parse("1.0.0"),
            [
                DependencyExplanation.PluginRequirement(
                    PluginId.Parse("sales"),
                    new PluginDependencyDeclaration(PluginId.Parse("inventory"), SemanticVersionRange.Parse("^1.0.0"))),
                DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Optional, SemanticVersionRange.Parse("^1.0.0")),
                DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))
            ]);

        Assert.Equal(CompositionMembershipOrigin.Mandatory, node.Origin);
        Assert.Equal(CompositionMembershipOrigin.Mandatory, node.Explanations[0].Origin);
    }

    [Fact]
    public void Represents_a_cycle_as_an_invalid_result()
    {
        var request = PluginContractSamples.Request();
        var result = DependencyResolutionResult.Create(
            request,
            null,
            [DependencyDiagnostic.Cycle(PluginId.Parse("inventory"))],
            null);

        Assert.Equal(DependencyDiagnosticCode.Cycle, result.Diagnostics[0].Code);
        Assert.False(result.IsValid);
        Assert.False(result.CanProceedToConfirmation);
        Assert.Null(result.Proposal);
        Assert.Equal(request.Instance.Id, result.InstanceId);
    }

    [Fact]
    public void Rejects_a_valid_result_whose_selected_version_misses_the_range()
    {
        var dependency = new PluginDependencyDeclaration(PluginId.Parse("inventory"), SemanticVersionRange.Parse("^2.0.0"));
        var graph = DependencyGraph.Create(
            [
                Node("product-catalogue", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))),
                Node("inventory", "1.0.0", DependencyExplanation.PluginRequirement(PluginId.Parse("product-catalogue"), dependency))
            ],
            [new PluginDependencyEdge(PluginId.Parse("product-catalogue"), dependency, PluginVersion.Parse("1.0.0"))],
            []);

        Assert.Throws<ArgumentException>(() => DependencyResolutionResult.Create(PluginContractSamples.Request(), graph, [], null));
    }

    [Fact]
    public void Contracts_expose_no_connection_or_browser_authority()
    {
        foreach (var type in new[]
        {
            typeof(DependencyGraph),
            typeof(DependencyResolutionRequest),
            typeof(DependencyResolutionResult),
            typeof(InstancePluginComposition),
            typeof(CompositionProposal)
        })
        {
            foreach (var property in type.GetProperties())
                AssertSafeName(property.Name);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                AssertSafeName(method.Name);
        }
    }

    private static int DependencyEdgePosition(DependencyGraph graph)
    {
        var count = 0;
        foreach (var _ in graph.PluginEdges)
            count++;
        foreach (var _ in graph.CapabilityEdges)
            count++;
        return count;
    }

    private static DependencyNode Node(string id, string version, params DependencyExplanation[] explanations) =>
        DependencyNode.Create(PluginId.Parse(id), PluginVersion.Parse(version), explanations);

    private static void AssertSafeName(string name)
    {
        Assert.DoesNotContain("connection", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("browser", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("request", name, StringComparison.OrdinalIgnoreCase);
    }
}
