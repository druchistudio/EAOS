using System.Reflection;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.Contracts.Tests;

public class InstanceCompositionTests
{
    [Fact]
    public void Belongs_to_one_instance_and_reuses_composition_version()
    {
        var definition = Baseline();
        var north = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            definition,
            CompositionVersion.Parse("1.2.0"),
            BaselineMembers());
        var south = InstancePluginComposition.Create(
            PluginContractSamples.Instance(instanceId: "dev-commerce-south"),
            definition,
            CompositionVersion.Parse("1.2.0"),
            BaselineMembers());

        Assert.Equal("dev-commerce-north", north.InstanceId.Value);
        Assert.Equal(typeof(CompositionVersion), north.CompositionVersion.GetType());
        Assert.NotEqual(typeof(PluginVersion), north.CompositionVersion.GetType());
        Assert.NotEqual(typeof(ApplicationDefinitionVersion), north.CompositionVersion.GetType());
        Assert.NotEqual(typeof(MetadataSchemaVersion), north.CompositionVersion.GetType());
        Assert.NotEqual(typeof(MetadataDefinitionVersion), north.CompositionVersion.GetType());
        Assert.NotEqual(typeof(DatabaseMigrationVersion), north.CompositionVersion.GetType());
        Assert.Null(typeof(InstancePluginComposition).GetProperty("Id"));
        Assert.Throws<ArgumentException>(() => InstancePluginComposition.EnsureSameInstance(north, south));
    }

    [Fact]
    public void Keeps_mandatory_optional_and_transitive_membership_distinct()
    {
        var definition = PluginContractSamples.Definition(
            [PluginContractSamples.Reference("sample-plugin-alpha", "^1.0.0")],
            [PluginContractSamples.Reference("sample-plugin-epsilon", "^1.0.0")]);
        var composition = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            definition,
            CompositionVersion.Parse("1.0.0"),
            [
                PluginContractSamples.Member("sample-plugin-zeta", "1.0.0", CompositionMembershipOrigin.Transitive),
                PluginContractSamples.Member("sample-plugin-epsilon", "1.0.0", CompositionMembershipOrigin.Optional),
                PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory)
            ]);

        Assert.Equal(
            [CompositionMembershipOrigin.Transitive, CompositionMembershipOrigin.Optional, CompositionMembershipOrigin.Mandatory],
            composition.Memberships.Select(membership => membership.Origin));
        Assert.Equal(["sample-plugin-zeta", "sample-plugin-epsilon", "sample-plugin-alpha"], composition.Memberships.Select(membership => membership.PluginId.Value));
    }

    [Fact]
    public void Records_only_a_supplied_enabled_or_disabled_fact()
    {
        var definition = Baseline();
        var unrecorded = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            definition,
            CompositionVersion.Parse("1.0.0"),
            BaselineMembers());
        var disabledOptional = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            PluginContractSamples.Definition(
                [PluginContractSamples.Reference("sample-plugin-alpha", "^1.0.0")],
                [PluginContractSamples.Reference("sample-plugin-epsilon", "^1.0.0")]),
            CompositionVersion.Parse("1.0.0"),
            [
                PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory),
                PluginContractSamples.Member("sample-plugin-epsilon", "1.0.0", CompositionMembershipOrigin.Optional, PluginOperationalState.Disabled)
            ]);

        Assert.Null(unrecorded.Memberships[0].OperationalState);
        Assert.Equal(PluginOperationalState.Disabled, disabledOptional.Memberships[0].OperationalState);
        Assert.Null(disabledOptional.Memberships[1].OperationalState);
        Assert.Equal(6, Enum.GetValues<PluginLifecycleFact>().Length);
        Assert.NotEqual(typeof(PluginLifecycleFact), typeof(PluginOperationalState));
        Assert.NotEqual(typeof(PluginOperationalState), typeof(ApplicationInstanceStatus));
        Assert.Null(typeof(CompositionMembership).GetProperty(nameof(PluginLifecycleFact)));
        Assert.Throws<ArgumentException>(() => InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            definition,
            CompositionVersion.Parse("1.0.0"),
            [PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory, PluginOperationalState.Disabled)]));
        Assert.DoesNotContain(
            typeof(InstancePluginComposition).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
            method => method.Name is "Enable" or "Disable" or "Install" or "Activate" or "Load");
    }

    [Fact]
    public void Rejects_a_proposal_whose_version_does_not_change_precedence()
    {
        var current = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            Baseline(),
            CompositionVersion.Parse("1.0.0"),
            BaselineMembers());
        var samePrecedence = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            Baseline(),
            CompositionVersion.Parse("1.0.0+build.1"),
            BaselineMembers());
        var next = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            Baseline(),
            CompositionVersion.Parse("1.1.0"),
            BaselineMembers());
        var manifests = BaselineManifests();

        Assert.Throws<ArgumentException>(() => CompositionProposal.Create(current, samePrecedence, manifests, []));
        var proposal = CompositionProposal.Create(current, next, manifests, []);
        Assert.Same(current, proposal.Current);
        Assert.Equal("1.0.0", current.CompositionVersion.ToString());
        Assert.Equal("1.1.0", proposal.Candidate.CompositionVersion.ToString());
    }

    [Fact]
    public void Accepts_only_an_explicit_valid_replacement()
    {
        var current = CurrentComposition();
        var candidate = CandidateComposition();
        var manifests = ReplacementManifests();
        var alternative = new DependencyAlternative(
            PluginId.Parse("sample-plugin-alpha"),
            PluginId.Parse("sample-plugin-epsilon"),
            new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-zeta"), SemanticVersionRange.Parse("^1.0.0")));

        var accepted = DependencyAlternativeRules.Evaluate(candidate, manifests, [alternative]);
        var proposal = CompositionProposal.Create(current, candidate, manifests, [alternative]);
        var missing = DependencyAlternativeRules.Evaluate(candidate, manifests, []);
        var invalid = DependencyAlternativeRules.Evaluate(
            candidate,
            manifests,
            [
                new DependencyAlternative(
                    PluginId.Parse("sample-plugin-alpha"),
                    PluginId.Parse("sample-plugin-epsilon"),
                    new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-zeta"), SemanticVersionRange.Parse("^2.0.0")))
            ]);

        Assert.Empty(accepted);
        Assert.Same(current, proposal.Current);
        Assert.Equal(DependencyDiagnosticCode.MissingReplacement, missing[0].Code);
        Assert.Equal(DependencyDiagnosticCode.InvalidReplacement, invalid[0].Code);
        Assert.Throws<ArgumentException>(() => CompositionProposal.Create(current, candidate, manifests, []));
        Assert.Equal("1.0.0", current.CompositionVersion.ToString());
        Assert.True(current.Contains(PluginId.Parse("sample-plugin-epsilon")));
        Assert.DoesNotContain(
            typeof(DependencyAlternativeRules).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly),
            method => method.Name.Contains("Search", StringComparison.Ordinal) || method.Name.Contains("Discover", StringComparison.Ordinal));
    }

    [Fact]
    public void Does_not_infer_a_replacement_from_another_registered_plugin()
    {
        var candidate = CandidateComposition();
        var diagnostics = DependencyAlternativeRules.Evaluate(candidate, ReplacementManifests(), []);

        Assert.Equal(DependencyDiagnosticCode.MissingReplacement, diagnostics[0].Code);
        Assert.Equal("sample-plugin-epsilon", diagnostics[0].RelatedPluginIds[0].Value);
        Assert.Contains(candidate.Memberships, membership => membership.PluginId.Value == "sample-plugin-zeta");
    }

    private static ApplicationDefinition Baseline() =>
        PluginContractSamples.Definition(
        [
            PluginContractSamples.Reference("sample-plugin-alpha", "^1.0.0"),
            PluginContractSamples.Reference("sample-plugin-beta", "^1.0.0"),
            PluginContractSamples.Reference("sample-plugin-gamma", "^1.0.0"),
            PluginContractSamples.Reference("sample-plugin-delta", "^1.0.0")
        ]);

    private static CompositionMembership[] BaselineMembers() =>
    [
        PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory),
        PluginContractSamples.Member("sample-plugin-beta", "1.0.0", CompositionMembershipOrigin.Mandatory),
        PluginContractSamples.Member("sample-plugin-gamma", "1.0.0", CompositionMembershipOrigin.Mandatory),
        PluginContractSamples.Member("sample-plugin-delta", "1.0.0", CompositionMembershipOrigin.Mandatory)
    ];

    private static PluginManifest[] BaselineManifests() =>
    [
        PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
        PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
        PluginContractSamples.Manifest("sample-plugin-gamma", "1.0.0"),
        PluginContractSamples.Manifest("sample-plugin-delta", "1.0.0")
    ];

    private static ApplicationDefinition CatalogueDefinition() =>
        PluginContractSamples.Definition([PluginContractSamples.Reference("sample-plugin-alpha", "^1.0.0")]);

    private static InstancePluginComposition CurrentComposition() =>
        InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            CatalogueDefinition(),
            CompositionVersion.Parse("1.0.0"),
            [
                PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory),
                PluginContractSamples.Member("sample-plugin-epsilon", "1.0.0", CompositionMembershipOrigin.Transitive)
            ]);

    private static InstancePluginComposition CandidateComposition() =>
        InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            CatalogueDefinition(),
            CompositionVersion.Parse("1.1.0"),
            [
                PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory),
                PluginContractSamples.Member("sample-plugin-zeta", "1.0.0", CompositionMembershipOrigin.Transitive)
            ]);

    private static PluginManifest[] ReplacementManifests() =>
    [
        PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0", [("sample-plugin-epsilon", "^1.0.0")]),
        PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0"),
        PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0")
    ];
}
