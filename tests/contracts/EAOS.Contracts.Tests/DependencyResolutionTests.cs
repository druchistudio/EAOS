using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.Contracts.Tests;

public class DependencyResolutionTests
{
    [Fact]
    public void Selects_the_greatest_version_that_satisfies_one_range()
    {
        var lowerFirst = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0")
        };
        var higherFirst = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0")
        };

        var forward = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-beta"), [SemanticVersionRange.Parse("^1.0.0")], lowerFirst);
        var reverse = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-beta"), [SemanticVersionRange.Parse("^1.0.0")], higherFirst);

        Assert.True(forward.IsSelected);
        Assert.Equal("1.2.0", forward.Selected!.Identity.Version.ToString());
        Assert.Equal(forward.Selected.Identity.Version.ToString(), reverse.Selected!.Identity.Version.ToString());
    }

    [Fact]
    public void Selects_the_greatest_version_inside_a_non_empty_intersection()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-beta", "2.0.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.4.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0")
        };
        var ranges = new[]
        {
            SemanticVersionRange.Parse("^1.0.0"),
            SemanticVersionRange.Parse(">=1.2.0 <2.0.0")
        };

        var selected = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-beta"), ranges, manifests);

        Assert.True(selected.IsSelected);
        Assert.Equal("1.4.0", selected.Selected!.Identity.Version.ToString());
        Assert.DoesNotContain(selected.Diagnostics, diagnostic => diagnostic.Code == DependencyDiagnosticCode.Conflict);
    }

    [Fact]
    public void Build_metadata_does_not_change_precedence_or_outrank_the_release()
    {
        var onlyBuild = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0")],
            [
                PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
                PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0+build.2")
            ]);
        var tie = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0")],
            [
                PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0+build.2"),
                PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0")
            ]);

        Assert.Equal("1.2.0+build.2", onlyBuild.Selected!.Identity.Version.ToString());
        Assert.Equal(0, SemanticVersion.Compare(SemanticVersion.Parse("1.2.0"), SemanticVersion.Parse("1.2.0+build.2")));
        Assert.False(tie.IsSelected);
        Assert.Equal(DependencyDiagnosticCode.AmbiguousPluginVersion, tie.Diagnostics[0].Code);
    }

    [Fact]
    public void Reports_missing_incompatible_and_conflict_as_distinct_codes()
    {
        var present = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "2.0.0")
        };

        var missing = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-gamma"), [SemanticVersionRange.Parse("^1.0.0")], present);
        var incompatible = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-beta"), [SemanticVersionRange.Parse("^3.0.0")], [present[0]]);
        var conflict = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^2.0.0")],
            present);

        Assert.Equal(DependencyDiagnosticCode.Missing, missing.Diagnostics[0].Code);
        Assert.Equal(DependencyDiagnosticCode.Incompatible, incompatible.Diagnostics[0].Code);
        Assert.Equal(DependencyDiagnosticCode.Conflict, conflict.Diagnostics[0].Code);
        Assert.NotEqual(missing.Diagnostics[0].Code, incompatible.Diagnostics[0].Code);
        Assert.NotEqual(incompatible.Diagnostics[0].Code, conflict.Diagnostics[0].Code);
    }

    [Fact]
    public void Reports_unsatisfied_constraints_when_each_range_matches_a_different_version()
    {
        var selected = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse(">=1.0.0 <1.5.0"), SemanticVersionRange.Parse(">=1.2.0 <2.0.0")],
            [
                PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
                PluginContractSamples.Manifest("sample-plugin-beta", "1.6.0")
            ]);

        Assert.False(selected.IsSelected);
        Assert.Equal(DependencyDiagnosticCode.UnsatisfiedConstraints, selected.Diagnostics[0].Code);
    }

    [Fact]
    public void Selection_does_not_change_an_existing_composition()
    {
        var definition = PluginContractSamples.Definition([PluginContractSamples.Reference("sample-plugin-beta", "^1.0.0")]);
        var composition = InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            definition,
            CompositionVersion.Parse("1.0.0"),
            [PluginContractSamples.Member("sample-plugin-beta", "1.0.0", CompositionMembershipOrigin.Mandatory)]);

        var selected = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0")],
            [
                PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
                PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0")
            ]);

        Assert.Equal("1.2.0", selected.Selected!.Identity.Version.ToString());
        Assert.Equal("1.0.0", composition.Memberships[0].Version.ToString());
        Assert.Equal("1.0.0", composition.CompositionVersion.ToString());
    }

    [Fact]
    public void Selects_the_only_capability_provider_without_using_list_position()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("other-plugin", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        var selected = CapabilityProviderRules.Resolve(CapabilityId.Parse("sample-plugin-epsilon-read"), manifests, null);

        Assert.True(selected.IsSelected);
        Assert.Equal("sample-plugin-epsilon", selected.ProviderId.Value);
        Assert.Equal(ProviderSelectionKind.SingleRegisteredProvider, selected.Kind);
    }

    [Fact]
    public void Requires_an_explicit_provider_when_several_plugins_declare_a_capability()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("z-plugin", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("a-plugin", "9.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };
        var capability = CapabilityId.Parse("sample-plugin-epsilon-read");

        var ambiguous = CapabilityProviderRules.Resolve(capability, manifests, null);
        var chosen = CapabilityProviderRules.Resolve(
            capability,
            manifests,
            new CapabilityProviderSelection(capability, PluginId.Parse("z-plugin")));
        var invalid = CapabilityProviderRules.Resolve(
            capability,
            manifests,
            new CapabilityProviderSelection(capability, PluginId.Parse("other-plugin")));
        var undeclared = CapabilityProviderRules.Resolve(
            capability,
            [PluginContractSamples.Manifest("other-plugin", "1.0.0")],
            new CapabilityProviderSelection(capability, PluginId.Parse("other-plugin")));

        Assert.Equal(DependencyDiagnosticCode.AmbiguousCapabilityProvider, ambiguous.Diagnostic!.Code);
        Assert.Equal(["a-plugin", "z-plugin"], ambiguous.Diagnostic.RelatedPluginIds.Select(plugin => plugin.Value));
        Assert.Equal("z-plugin", chosen.ProviderId.Value);
        Assert.Equal(ProviderSelectionKind.ExplicitSelection, chosen.Kind);
        Assert.Equal(DependencyDiagnosticCode.InvalidProviderSelection, invalid.Diagnostic!.Code);
        Assert.Equal(DependencyDiagnosticCode.Missing, undeclared.Diagnostic!.Code);
        Assert.NotEqual(DependencyDiagnosticCode.InvalidProviderSelection, undeclared.Diagnostic.Code);
        Assert.NotEqual(ambiguous.Diagnostic.Code, invalid.Diagnostic.Code);
    }

    [Fact]
    public void Request_keeps_the_instance_and_does_not_record_lifecycle_facts()
    {
        var instance = PluginContractSamples.Instance();
        var manifests = new List<PluginManifest> { PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0") };
        var request = DependencyResolutionRequest.Create(
            instance,
            PluginContractSamples.Definition([PluginContractSamples.Reference("sample-plugin-beta", "^1.0.0")]),
            [PluginId.Parse("sample-plugin-beta")],
            [new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^1.0.0"))],
            [],
            [],
            manifests);

        manifests.Clear();
        Assert.Same(instance, request.Instance);
        Assert.Equal("1.0.0", request.CurrentCompositionVersion.ToString());
        Assert.Single(request.RegisteredManifests);
        Assert.Single(request.ExplicitVersionConstraints);
        Assert.Null(request.GetType().GetProperty("Entitled"));
        Assert.Null(request.GetType().GetProperty("Installed"));
        Assert.Null(request.GetType().GetProperty("Enabled"));
        var otherApplication = ApplicationDefinition.Create(
            ApplicationId.Parse("academy"),
            ApplicationCode.Parse("academy"),
            "Academy",
            null,
            ApplicationDefinitionVersion.Parse("1.0.0"),
            ApplicationDefinitionStatus.Active,
            [],
            [],
            [],
            MetadataNamespace.Parse("academy"));
        Assert.Throws<ArgumentException>(() => DependencyResolutionRequest.Create(instance, otherApplication, [], [], [], [], []));
    }

    [Fact]
    public void Invalid_result_keeps_diagnostic_codes_and_has_no_proposal()
    {
        var request = PluginContractSamples.Request();
        var composition = InstancePluginComposition.Create(
            request.Instance,
            request.Application,
            request.CurrentCompositionVersion,
            [PluginContractSamples.Member("sample-plugin-alpha", "1.0.0", CompositionMembershipOrigin.Mandatory)]);
        var result = DependencyResolutionResult.Create(
            request,
            null,
            [
                DependencyDiagnostic.Cycle(PluginId.Parse("sample-plugin-beta")),
                DependencyDiagnostic.MissingPlugin(PluginId.Parse("sample-plugin-gamma")),
                DependencyDiagnostic.Conflict(PluginId.Parse("sample-plugin-beta"), [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^2.0.0")])
            ],
            null);

        Assert.False(result.IsValid);
        Assert.False(result.CanProceedToConfirmation);
        Assert.Null(result.Proposal);
        Assert.Equal(
            [DependencyDiagnosticCode.Missing, DependencyDiagnosticCode.Conflict, DependencyDiagnosticCode.Cycle],
            result.Diagnostics.Select(diagnostic => diagnostic.Code));
        Assert.Equal("1.0.0", composition.CompositionVersion.ToString());
        Assert.Throws<ArgumentException>(() => DependencyResolutionResult.Create(
            request,
            null,
            [DependencyDiagnostic.Cycle(PluginId.Parse("sample-plugin-beta"))],
            CompositionProposal.Create(
                composition,
                InstancePluginComposition.Create(
                    request.Instance,
                    request.Application,
                    CompositionVersion.Parse("1.1.0"),
                    composition.Memberships),
                [PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0")],
                [])));
    }
}
