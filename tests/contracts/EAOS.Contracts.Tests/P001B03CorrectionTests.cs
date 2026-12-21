using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.Contracts.Tests;

public class P001B03CorrectionTests
{
    [Fact]
    public void Classifies_individually_satisfiable_disjoint_ranges_as_conflict()
    {
        var result = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^2.0.0")],
            [PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"), PluginContractSamples.Manifest("sample-plugin-beta", "2.0.0")]);

        Assert.Equal(DependencyDiagnosticCode.Conflict, result.Diagnostics[0].Code);
        Assert.False(result.IsSelected);
    }

    [Fact]
    public void Classifies_two_unsatisfied_ranges_as_incompatible()
    {
        var result = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^3.0.0")],
            [PluginContractSamples.Manifest("sample-plugin-beta", "2.0.0")]);

        Assert.Equal(2, result.Diagnostics.Count);
        Assert.All(result.Diagnostics, diagnostic => Assert.Equal(DependencyDiagnosticCode.Incompatible, diagnostic.Code));
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == DependencyDiagnosticCode.Conflict);
    }

    [Fact]
    public void Classifies_one_unsatisfied_range_as_incompatible_when_another_range_matches()
    {
        var result = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^3.0.0")],
            [PluginContractSamples.Manifest("sample-plugin-beta", "1.4.0")]);

        Assert.Equal(DependencyDiagnosticCode.Incompatible, result.Diagnostics[0].Code);
        Assert.Equal("^3.0.0", result.Diagnostics[0].Ranges[0].DeclaredText);
        Assert.DoesNotContain(result.Diagnostics, diagnostic => diagnostic.Code == DependencyDiagnosticCode.Conflict);
    }

    [Fact]
    public void Classifies_overlapping_ranges_without_a_common_registered_version_as_unsatisfied()
    {
        var result = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse(">=1.0.0 <1.5.0"), SemanticVersionRange.Parse(">=1.2.0 <2.0.0")],
            [PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"), PluginContractSamples.Manifest("sample-plugin-beta", "1.6.0")]);

        Assert.Equal(DependencyDiagnosticCode.UnsatisfiedConstraints, result.Diagnostics[0].Code);
    }

    [Fact]
    public void Selects_the_greatest_jointly_compatible_registered_version()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.4.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0")
        };
        var reversed = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-beta", "1.4.0")
        };
        var ranges = new[] { SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse(">=1.2.0 <2.0.0") };

        var forward = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-beta"), ranges, manifests);
        var reverse = PluginVersionSelection.Select(PluginId.Parse("sample-plugin-beta"), ranges, reversed);

        Assert.Equal("1.4.0", forward.Selected!.Identity.Version.ToString());
        Assert.Equal(forward.Selected.Identity.Version.ToString(), reverse.Selected!.Identity.Version.ToString());
    }

    [Fact]
    public void Accepts_an_existing_dependency_membership_inside_the_declared_range()
    {
        var composition = Composition(
            [("sample-plugin-alpha", "^1.0.0"), ("sample-plugin-epsilon", "^1.0.0")],
            [("sample-plugin-alpha", "1.0.0"), ("sample-plugin-epsilon", "1.2.0")]);
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0", [("sample-plugin-epsilon", "^1.0.0")]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.2.0")
        };

        var diagnostics = DependencyAlternativeRules.Evaluate(composition, manifests, []);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Rejects_an_existing_dependency_membership_outside_the_declared_range()
    {
        var composition = Composition(
            [("sample-plugin-alpha", "^1.0.0"), ("sample-plugin-epsilon", "^2.0.0")],
            [("sample-plugin-alpha", "1.0.0"), ("sample-plugin-epsilon", "2.0.0")]);
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0", [("sample-plugin-epsilon", "^1.0.0")]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0")
        };

        var diagnostics = DependencyAlternativeRules.Evaluate(composition, manifests, []);

        Assert.True(composition.Contains(PluginId.Parse("sample-plugin-epsilon")));
        Assert.Equal(DependencyDiagnosticCode.Incompatible, diagnostics[0].Code);
        Assert.Equal("sample-plugin-epsilon", diagnostics[0].SubjectPluginId.Value);
        Assert.Equal("^1.0.0", diagnostics[0].Ranges[0].DeclaredText);
    }

    [Fact]
    public void Accepts_an_explicit_replacement_for_an_incompatible_existing_membership()
    {
        var composition = Composition(
            [("sample-plugin-alpha", "^1.0.0"), ("sample-plugin-epsilon", "^2.0.0"), ("sample-plugin-zeta", "^1.0.0")],
            [("sample-plugin-alpha", "1.0.0"), ("sample-plugin-epsilon", "2.0.0"), ("sample-plugin-zeta", "1.0.0")]);
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0", [("sample-plugin-epsilon", "^1.0.0")]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0"),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0")
        };
        var alternative = new DependencyAlternative(
            PluginId.Parse("sample-plugin-alpha"),
            PluginId.Parse("sample-plugin-epsilon"),
            new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-zeta"), SemanticVersionRange.Parse("^1.0.0")));

        var diagnostics = DependencyAlternativeRules.Evaluate(composition, manifests, [alternative]);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Rejects_an_invalid_replacement_for_an_incompatible_existing_membership()
    {
        var composition = Composition(
            [("sample-plugin-alpha", "^1.0.0"), ("sample-plugin-epsilon", "^2.0.0"), ("sample-plugin-zeta", "^1.0.0")],
            [("sample-plugin-alpha", "1.0.0"), ("sample-plugin-epsilon", "2.0.0"), ("sample-plugin-zeta", "1.0.0")]);
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0", [("sample-plugin-epsilon", "^1.0.0")]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0"),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0")
        };
        var alternative = new DependencyAlternative(
            PluginId.Parse("sample-plugin-alpha"),
            PluginId.Parse("sample-plugin-epsilon"),
            new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-zeta"), SemanticVersionRange.Parse("^2.0.0")));

        var diagnostics = DependencyAlternativeRules.Evaluate(composition, manifests, [alternative]);

        Assert.Equal(DependencyDiagnosticCode.InvalidReplacement, diagnostics[0].Code);
        Assert.Equal("sample-plugin-zeta", diagnostics[0].RelatedPluginIds[0].Value);
    }

    [Fact]
    public void Does_not_let_plugin_id_membership_bypass_the_dependency_range()
    {
        var composition = Composition(
            [("sample-plugin-alpha", "^1.0.0"), ("sample-plugin-epsilon", "^2.0.0")],
            [("sample-plugin-alpha", "1.0.0"), ("sample-plugin-epsilon", "2.0.0")]);
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0", [("sample-plugin-epsilon", "^1.0.0")]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0")
        };

        var diagnostics = DependencyAlternativeRules.Evaluate(composition, manifests, []);

        Assert.Contains(composition.Memberships, membership => membership.PluginId.Value == "sample-plugin-epsilon");
        Assert.NotEmpty(diagnostics);
        Assert.NotEqual(DependencyDiagnosticCode.MissingReplacement, diagnostics[0].Code);
    }

    [Fact]
    public void Accepts_a_capability_when_the_selected_provider_version_declares_it()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0")
        };

        var result = CapabilityResult(manifests, "1.0.0");

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_a_selected_provider_version_that_does_not_declare_the_capability()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        Assert.Throws<ArgumentException>(() => CapabilityResult(manifests, "1.0.0"));
    }

    [Fact]
    public void Rejects_a_capability_edge_without_a_provider_node()
    {
        var graph = DependencyGraph.Create(
            [Node("sample-plugin-alpha", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0")))],
            [],
            [new CapabilityDependencyEdge(PluginId.Parse("sample-plugin-alpha"), CapabilityId.Parse("sample-plugin-epsilon-read"), PluginId.Parse("sample-plugin-epsilon"))]);

        Assert.Throws<ArgumentException>(() => DependencyResolutionResult.Create(
            PluginContractSamples.Request(),
            graph,
            [],
            null));
    }

    [Fact]
    public void Reports_multiple_capability_providers_without_an_explicit_selection_as_ambiguous()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        var result = CapabilityProviderRules.Resolve(CapabilityId.Parse("sample-plugin-epsilon-read"), manifests, null);

        Assert.False(result.IsSelected);
        Assert.Equal(DependencyDiagnosticCode.AmbiguousCapabilityProvider, result.Diagnostic!.Code);
    }

    [Fact]
    public void Accepts_an_explicit_provider_when_the_selected_version_declares_the_capability()
    {
        var capability = CapabilityId.Parse("sample-plugin-epsilon-read");
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.4.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };
        var selection = new CapabilityProviderSelection(capability, PluginId.Parse("sample-plugin-epsilon"));

        var provider = CapabilityProviderRules.Resolve(capability, manifests, selection);
        var result = CapabilityResult(manifests, "1.4.0", selection);

        Assert.Equal(ProviderSelectionKind.ExplicitSelection, provider.Kind);
        Assert.Equal("sample-plugin-epsilon", provider.ProviderId.Value);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_an_explicit_provider_when_the_selected_version_does_not_declare_the_capability()
    {
        var capability = CapabilityId.Parse("sample-plugin-epsilon-read");
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };
        var selection = new CapabilityProviderSelection(capability, PluginId.Parse("sample-plugin-epsilon"));

        var provider = CapabilityProviderRules.Resolve(capability, manifests, selection);

        Assert.Equal(ProviderSelectionKind.ExplicitSelection, provider.Kind);
        Assert.Throws<ArgumentException>(() => CapabilityResult(manifests, "1.0.0", selection));
    }

    [Fact]
    public void Accepts_the_only_capability_provider_without_an_explicit_selection()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        var result = ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", null);

        Assert.True(result.IsValid);
        Assert.Empty(result.Diagnostics);
    }

    [Fact]
    public void Rejects_one_of_several_providers_when_the_request_has_no_selection()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        var result = ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", null);

        Assert.False(result.IsValid);
        Assert.Equal(DependencyDiagnosticCode.AmbiguousCapabilityProvider, result.Diagnostics[0].Code);
        Assert.Null(result.Proposal);
    }

    [Fact]
    public void Accepts_the_provider_named_by_the_request_when_several_providers_exist()
    {
        var selection = Selection("sample-plugin-epsilon");
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        var result = ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", selection);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_a_graph_provider_that_differs_from_the_explicit_selection()
    {
        var selection = Selection("sample-plugin-epsilon");
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        var result = ProviderResolution(manifests, "sample-plugin-zeta", "1.0.0", selection);

        Assert.False(result.IsValid);
        Assert.Equal(DependencyDiagnosticCode.InvalidProviderSelection, result.Diagnostics[0].Code);
        Assert.Equal("sample-plugin-zeta", result.Diagnostics[0].SubjectPluginId.Value);
    }

    [Fact]
    public void Rejects_an_explicit_provider_whose_selected_version_does_not_declare_the_capability()
    {
        var selection = Selection("sample-plugin-epsilon");
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };

        Assert.Throws<ArgumentException>(() => ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", selection));
    }

    [Fact]
    public void Rejects_a_provider_edge_when_no_registered_manifest_declares_the_capability()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0")
        };

        var result = ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", null);

        Assert.False(result.IsValid);
        Assert.Equal(DependencyDiagnosticCode.Missing, result.Diagnostics[0].Code);
        Assert.Equal("sample-plugin-epsilon-read", result.Diagnostics[0].CapabilityId.Value);
    }

    [Fact]
    public void Reports_missing_when_an_explicit_selection_names_a_capability_nobody_declares()
    {
        var selection = Selection("sample-plugin-epsilon");
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0")
        };
        var reversed = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0")
        };

        var forward = ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", selection);
        var reverse = ProviderResolution(reversed, "sample-plugin-epsilon", "1.0.0", selection);

        Assert.Equal(DependencyDiagnosticCode.Missing, forward.Diagnostics[0].Code);
        Assert.Equal(DependencyDiagnosticCode.Missing, reverse.Diagnostics[0].Code);
        Assert.DoesNotContain(forward.Diagnostics, diagnostic => diagnostic.Code == DependencyDiagnosticCode.InvalidProviderSelection);
        Assert.DoesNotContain(reverse.Diagnostics, diagnostic => diagnostic.Code == DependencyDiagnosticCode.InvalidProviderSelection);
        Assert.Equal("sample-plugin-epsilon-read", forward.Diagnostics[0].CapabilityId.Value);
    }

    [Fact]
    public void Counts_multiple_versions_of_one_plugin_as_one_capability_provider()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"])
        };
        var reversed = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-epsilon", "2.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0")
        };

        var forward = ProviderResolution(manifests, "sample-plugin-epsilon", "2.0.0", null);
        var reverse = ProviderResolution(reversed, "sample-plugin-epsilon", "2.0.0", null);

        Assert.True(forward.IsValid);
        Assert.True(reverse.IsValid);
    }

    [Fact]
    public void Rejects_an_explicit_selection_that_contradicts_the_only_provider()
    {
        var manifests = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0"),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0")
        };

        var result = ProviderResolution(manifests, "sample-plugin-epsilon", "1.0.0", Selection("sample-plugin-zeta"));

        Assert.False(result.IsValid);
        Assert.Equal(DependencyDiagnosticCode.InvalidProviderSelection, result.Diagnostics[0].Code);
        Assert.Equal("sample-plugin-zeta", result.Diagnostics[0].SubjectPluginId.Value);
    }

    [Fact]
    public void Does_not_use_provider_registration_order_to_choose_a_provider()
    {
        var sample-plugin-epsilonFirst = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0")
        };
        var sample-plugin-zetaFirst = new[]
        {
            PluginContractSamples.Manifest("sample-plugin-zeta", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-epsilon", "1.0.0", declaredCapabilities: ["sample-plugin-epsilon-read"]),
            PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0")
        };

        var sample-plugin-epsilonEdge = ProviderResolution(sample-plugin-epsilonFirst, "sample-plugin-epsilon", "1.0.0", null);
        var sample-plugin-zetaEdge = ProviderResolution(sample-plugin-zetaFirst, "sample-plugin-zeta", "1.0.0", null);
        var selected = ProviderResolution(sample-plugin-zetaFirst, "sample-plugin-epsilon", "1.0.0", Selection("sample-plugin-epsilon"));

        Assert.Equal(DependencyDiagnosticCode.AmbiguousCapabilityProvider, sample-plugin-epsilonEdge.Diagnostics[0].Code);
        Assert.Equal(sample-plugin-epsilonEdge.Diagnostics[0].Code, sample-plugin-zetaEdge.Diagnostics[0].Code);
        Assert.True(selected.IsValid);
    }

    [Fact]
    public void Request_helper_retains_an_explicit_capability_provider_selection()
    {
        var selection = Selection("sample-plugin-epsilon");

        var request = PluginContractSamples.Request(capabilityProviders: [selection]);

        Assert.Single(request.CapabilityProviders);
        Assert.Equal(selection.CapabilityId, request.CapabilityProviders[0].CapabilityId);
        Assert.Equal(selection.ProviderId, request.CapabilityProviders[0].ProviderId);
    }

    [Fact]
    public void Compares_exact_plugin_versions_with_build_metadata()
    {
        var same = SemanticVersion.Parse("1.2.3-rc.1+build.9");
        var copy = SemanticVersion.Parse("1.2.3-rc.1+build.9");
        var otherBuild = SemanticVersion.Parse("1.2.3-rc.1+build.8");

        Assert.True(same.Equals(copy));
        Assert.False(same.Equals(otherBuild));
        Assert.Equal(0, SemanticVersion.Compare(same, otherBuild));
    }

    [Fact]
    public void Keeps_equal_precedence_for_build_metadata_only_registration_differences()
    {
        var tie = PluginVersionSelection.Select(
            PluginId.Parse("sample-plugin-beta"),
            [SemanticVersionRange.Parse("^1.0.0")],
            [
                PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0+build.1"),
                PluginContractSamples.Manifest("sample-plugin-beta", "1.2.0+build.2")
            ]);

        Assert.Equal(DependencyDiagnosticCode.AmbiguousPluginVersion, tie.Diagnostics[0].Code);
        Assert.Equal(0, SemanticVersion.Compare(SemanticVersion.Parse("1.2.0+build.1"), SemanticVersion.Parse("1.2.0+build.2")));
    }

    [Fact]
    public void Does_not_treat_build_metadata_as_a_new_composition_version()
    {
        var current = Composition(
            [("sample-plugin-alpha", "^1.0.0")],
            [("sample-plugin-alpha", "1.0.0")],
            "1.0.0");
        var samePrecedence = Composition(
            [("sample-plugin-alpha", "^1.0.0")],
            [("sample-plugin-alpha", "1.0.0")],
            "1.0.0+build.4");
        var manifests = new[] { PluginContractSamples.Manifest("sample-plugin-alpha", "1.0.0") };

        Assert.Throws<ArgumentException>(() => CompositionProposal.Create(current, samePrecedence, manifests, []));
        Assert.Equal(0, SemanticVersion.Compare(current.CompositionVersion.Value, samePrecedence.CompositionVersion.Value));
    }

    [Fact]
    public void Rejects_a_graph_edge_whose_version_differs_only_by_build_metadata()
    {
        var dependency = new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^1.0.0"));
        var graph = DependencyGraph.Create(
            [
                Node("sample-plugin-alpha", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))),
                Node("sample-plugin-beta", "1.2.0+build.1", DependencyExplanation.PluginRequirement(PluginId.Parse("sample-plugin-alpha"), dependency))
            ],
            [new PluginDependencyEdge(PluginId.Parse("sample-plugin-alpha"), dependency, PluginVersion.Parse("1.2.0"))],
            []);

        Assert.Throws<ArgumentException>(() => DependencyResolutionResult.Create(PluginContractSamples.Request(), graph, [], null));
    }

    [Fact]
    public void Orders_diagnostics_identically_for_reversed_secondary_fields()
    {
        var request = PluginContractSamples.Request();
        var lowerRange = DependencyDiagnostic.Incompatible(PluginId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^1.0.0"));
        var higherRange = DependencyDiagnostic.Incompatible(PluginId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^2.0.0"));
        var sample-plugin-zeta = DependencyDiagnostic.InvalidReplacement(PluginId.Parse("sample-plugin-alpha"), PluginId.Parse("sample-plugin-zeta"));
        var ledger = DependencyDiagnostic.InvalidReplacement(PluginId.Parse("sample-plugin-alpha"), PluginId.Parse("ledger"));
        var narrow = DependencyDiagnostic.Conflict(PluginId.Parse("sample-plugin-epsilon"), [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^2.0.0")]);
        var wide = DependencyDiagnostic.Conflict(PluginId.Parse("sample-plugin-epsilon"), [SemanticVersionRange.Parse("^1.0.0"), SemanticVersionRange.Parse("^3.0.0")]);

        var forward = DependencyResolutionResult.Create(request, null, [higherRange, lowerRange, ledger, sample-plugin-zeta, wide, narrow], null);
        var reverse = DependencyResolutionResult.Create(request, null, [narrow, wide, sample-plugin-zeta, ledger, lowerRange, higherRange], null);

        Assert.Equal(Codes(forward), Codes(reverse));
        Assert.Equal(new[] { "^1.0.0", "^2.0.0" }, RangeTexts(forward, DependencyDiagnosticCode.Incompatible));
        Assert.Equal(RangeTexts(forward, DependencyDiagnosticCode.Incompatible), RangeTexts(reverse, DependencyDiagnosticCode.Incompatible));
        Assert.Equal(new[] { "sample-plugin-zeta", "ledger" }, RelatedTexts(forward, DependencyDiagnosticCode.InvalidReplacement));
        Assert.Equal(RelatedTexts(forward, DependencyDiagnosticCode.InvalidReplacement), RelatedTexts(reverse, DependencyDiagnosticCode.InvalidReplacement));
        Assert.Equal(new[] { "^1.0.0|^2.0.0", "^1.0.0|^3.0.0" }, ConflictTexts(forward));
        Assert.Equal(ConflictTexts(forward), ConflictTexts(reverse));
        Assert.NotEqual(0, DependencyDiagnostic.Compare(lowerRange, higherRange));
        Assert.NotEqual(0, DependencyDiagnostic.Compare(sample-plugin-zeta, ledger));
        Assert.NotEqual(0, DependencyDiagnostic.Compare(narrow, wide));
    }

    [Fact]
    public void Orders_explanations_identically_for_reversed_secondary_fields()
    {
        var catalogue = PluginId.Parse("sample-plugin-alpha");
        var lower = DependencyExplanation.PluginRequirement(
            catalogue,
            new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^1.0.0")));
        var higher = DependencyExplanation.PluginRequirement(
            catalogue,
            new PluginDependencyDeclaration(PluginId.Parse("sample-plugin-beta"), SemanticVersionRange.Parse("^2.0.0")));
        var single = DependencyExplanation.CapabilityRequirement(
            catalogue,
            CapabilityId.Parse("sample-plugin-epsilon-read"),
            ProviderSelectionKind.SingleRegisteredProvider);
        var explicitSelection = DependencyExplanation.CapabilityRequirement(
            catalogue,
            CapabilityId.Parse("sample-plugin-epsilon-read"),
            ProviderSelectionKind.ExplicitSelection);

        var forward = Node("sample-plugin-beta", "1.0.0", higher, lower, explicitSelection, single);
        var reverse = Node("sample-plugin-beta", "1.0.0", single, explicitSelection, lower, higher);

        Assert.Equal(ExplanationKeys(forward), ExplanationKeys(reverse));
        Assert.Equal(
            ["^1.0.0", "^2.0.0", "SingleRegisteredProvider", "ExplicitSelection"],
            ExplanationKeys(forward));
    }

    private static InstancePluginComposition Composition(
        (string Id, string Range)[] mandatory,
        (string Id, string Version)[] members,
        string compositionVersion = "1.0.0")
    {
        var references = new PluginReference[mandatory.Length];
        var memberships = new CompositionMembership[members.Length];
        for (var i = 0; i < mandatory.Length; i++)
            references[i] = PluginContractSamples.Reference(mandatory[i].Id, mandatory[i].Range);
        for (var i = 0; i < members.Length; i++)
            memberships[i] = PluginContractSamples.Member(members[i].Id, members[i].Version, CompositionMembershipOrigin.Mandatory);
        return InstancePluginComposition.Create(
            PluginContractSamples.Instance(),
            PluginContractSamples.Definition(references),
            CompositionVersion.Parse(compositionVersion),
            memberships);
    }

    private static DependencyResolutionResult CapabilityResult(
        PluginManifest[] manifests,
        string providerVersion,
        CapabilityProviderSelection? selection = null) =>
        ProviderResolution(manifests, "sample-plugin-epsilon", providerVersion, selection);

    private static CapabilityProviderSelection Selection(string providerId) =>
        new(CapabilityId.Parse("sample-plugin-epsilon-read"), PluginId.Parse(providerId));

    private static DependencyResolutionResult ProviderResolution(
        PluginManifest[] manifests,
        string edgeProviderId,
        string providerVersion,
        CapabilityProviderSelection? selection)
    {
        var capability = CapabilityId.Parse("sample-plugin-epsilon-read");
        var providerId = PluginId.Parse(edgeProviderId);
        var graph = DependencyGraph.Create(
            [
                Node("sample-plugin-alpha", "1.0.0", DependencyExplanation.DirectSelection(CompositionMembershipOrigin.Mandatory, SemanticVersionRange.Parse("^1.0.0"))),
                Node(edgeProviderId, providerVersion, DependencyExplanation.CapabilityRequirement(
                    PluginId.Parse("sample-plugin-alpha"),
                    capability,
                    selection is null ? ProviderSelectionKind.SingleRegisteredProvider : ProviderSelectionKind.ExplicitSelection))
            ],
            [],
            [new CapabilityDependencyEdge(PluginId.Parse("sample-plugin-alpha"), capability, providerId)]);
        return DependencyResolutionResult.Create(
            PluginContractSamples.Request(
                manifests: manifests,
                capabilityProviders: selection is null ? [] : [selection.Value]),
            graph,
            [],
            null);
    }

    private static DependencyNode Node(string id, string version, params DependencyExplanation[] explanations) =>
        DependencyNode.Create(PluginId.Parse(id), PluginVersion.Parse(version), explanations);

    private static string[] Codes(DependencyResolutionResult result)
    {
        var codes = new string[result.Diagnostics.Count];
        for (var i = 0; i < result.Diagnostics.Count; i++)
            codes[i] = result.Diagnostics[i].Code.ToString();
        return codes;
    }

    private static string[] RangeTexts(DependencyResolutionResult result, DependencyDiagnosticCode code)
    {
        var texts = new List<string>();
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Code == code)
                texts.Add(diagnostic.Ranges[0].DeclaredText);
        }

        return texts.ToArray();
    }

    private static string[] RelatedTexts(DependencyResolutionResult result, DependencyDiagnosticCode code)
    {
        var texts = new List<string>();
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Code == code)
                texts.Add(diagnostic.RelatedPluginIds[0].Value);
        }

        return texts.ToArray();
    }

    private static string[] ConflictTexts(DependencyResolutionResult result)
    {
        var texts = new List<string>();
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Code == DependencyDiagnosticCode.Conflict)
                texts.Add(diagnostic.Ranges[0].DeclaredText + "|" + diagnostic.Ranges[1].DeclaredText);
        }

        return texts.ToArray();
    }

    private static string[] ExplanationKeys(DependencyNode node)
    {
        var keys = new string[node.Explanations.Count];
        for (var i = 0; i < node.Explanations.Count; i++)
        {
            var explanation = node.Explanations[i];
            keys[i] = explanation.VersionRange?.DeclaredText ?? explanation.ProviderSelection.ToString();
        }

        return keys;
    }
}
