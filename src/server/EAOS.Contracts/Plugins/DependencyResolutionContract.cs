using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Plugins;

/// <summary>An explicit capability provider. The contract does not rank providers.</summary>
public readonly record struct CapabilityProviderSelection
{
    public CapabilityProviderSelection(CapabilityId capabilityId, PluginId providerId)
    {
        if (!capabilityId.IsAssigned)
            throw new ArgumentException("Capability provider selection requires a capability.", nameof(capabilityId));
        if (!providerId.IsAssigned)
            throw new ArgumentException("Capability provider selection requires a plugin.", nameof(providerId));
        CapabilityId = capabilityId;
        ProviderId = providerId;
    }

    public CapabilityId CapabilityId { get; }
    public PluginId ProviderId { get; }
    public bool IsAssigned => CapabilityId.IsAssigned && ProviderId.IsAssigned;
}

/// <summary>
/// An explicit replacement for one direct dependency.
/// The contract does not search for a replacement.
/// </summary>
public readonly record struct DependencyAlternative
{
    public DependencyAlternative(PluginId dependentPluginId, PluginId replacedPluginId, PluginDependencyDeclaration replacement)
    {
        if (!dependentPluginId.IsAssigned)
            throw new ArgumentException("Alternative dependency requires the dependent plugin.", nameof(dependentPluginId));
        if (!replacedPluginId.IsAssigned)
            throw new ArgumentException("Alternative dependency requires the replaced plugin.", nameof(replacedPluginId));
        if (!replacement.IsAssigned)
            throw new ArgumentException("Alternative dependency requires a replacement declaration.", nameof(replacement));
        if (replacement.PluginId == dependentPluginId || replacement.PluginId == replacedPluginId)
            throw new ArgumentException("The replacement must name a different plugin.", nameof(replacement));

        DependentPluginId = dependentPluginId;
        ReplacedPluginId = replacedPluginId;
        Replacement = replacement;
    }

    public PluginId DependentPluginId { get; }
    public PluginId ReplacedPluginId { get; }
    public PluginDependencyDeclaration Replacement { get; }
    public bool IsAssigned => DependentPluginId.IsAssigned && ReplacedPluginId.IsAssigned && Replacement.IsAssigned;
}

/// <summary>
/// Inputs for a later resolution. Creating a request does not select plugins or change the instance.
/// Registration order is stored only as a copied manifest list and is not a graph order.
/// </summary>
public sealed class DependencyResolutionRequest
{
    private DependencyResolutionRequest(
        ApplicationInstanceIdentity instance,
        ApplicationDefinition application,
        IReadOnlyList<PluginId> optionalSelections,
        IReadOnlyList<PluginDependencyDeclaration> explicitVersionConstraints,
        IReadOnlyList<CapabilityProviderSelection> capabilityProviders,
        IReadOnlyList<DependencyAlternative> alternatives,
        IReadOnlyList<PluginManifest> registeredManifests)
    {
        Instance = instance;
        Application = application;
        OptionalSelections = optionalSelections;
        ExplicitVersionConstraints = explicitVersionConstraints;
        CapabilityProviders = capabilityProviders;
        Alternatives = alternatives;
        RegisteredManifests = registeredManifests;
    }

    public ApplicationInstanceIdentity Instance { get; }
    public ApplicationDefinition Application { get; }
    public CompositionVersion CurrentCompositionVersion => Instance.CompositionVersion;
    public IReadOnlyList<PluginId> OptionalSelections { get; }
    public IReadOnlyList<PluginDependencyDeclaration> ExplicitVersionConstraints { get; }
    public IReadOnlyList<CapabilityProviderSelection> CapabilityProviders { get; }
    public IReadOnlyList<DependencyAlternative> Alternatives { get; }
    public IReadOnlyList<PluginManifest> RegisteredManifests { get; }

    public static DependencyResolutionRequest Create(
        ApplicationInstanceIdentity instance,
        ApplicationDefinition application,
        IReadOnlyList<PluginId>? optionalSelections,
        IReadOnlyList<PluginDependencyDeclaration>? explicitVersionConstraints,
        IReadOnlyList<CapabilityProviderSelection>? capabilityProviders,
        IReadOnlyList<DependencyAlternative>? alternatives,
        IReadOnlyList<PluginManifest>? registeredManifests)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(application);
        if (application.Id != instance.ApplicationId)
            throw new ArgumentException("The application definition does not match the instance.", nameof(application));

        return new DependencyResolutionRequest(
            instance,
            application,
            CopyPlugins(optionalSelections, nameof(optionalSelections)),
            CopyConstraints(explicitVersionConstraints),
            CopyProviders(capabilityProviders),
            CopyAlternatives(alternatives),
            CopyManifests(registeredManifests));
    }

    private static IReadOnlyList<PluginId> CopyPlugins(IReadOnlyList<PluginId>? pluginIds, string paramName)
    {
        var copy = IdentityCollections.Copy(pluginIds, paramName);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pluginId in copy)
        {
            if (!pluginId.IsAssigned)
                throw new ArgumentException("Plugin id is required.", paramName);
            if (!seen.Add(pluginId.Value))
                throw new ArgumentException("A plugin selection can be supplied once.", paramName);
        }

        return copy;
    }

    private static IReadOnlyList<PluginDependencyDeclaration> CopyConstraints(IReadOnlyList<PluginDependencyDeclaration>? constraints)
    {
        var copy = IdentityCollections.Copy(constraints, nameof(constraints));
        foreach (var constraint in copy)
        {
            if (!constraint.IsAssigned)
                throw new ArgumentException("Version constraint is incomplete.", nameof(constraints));
        }

        return copy;
    }

    private static IReadOnlyList<CapabilityProviderSelection> CopyProviders(IReadOnlyList<CapabilityProviderSelection>? providers)
    {
        var copy = IdentityCollections.Copy(providers, nameof(providers));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var provider in copy)
        {
            if (!provider.IsAssigned)
                throw new ArgumentException("Capability provider selection is incomplete.", nameof(providers));
            if (!seen.Add(provider.CapabilityId.Value))
                throw new ArgumentException("A capability provider can be selected once.", nameof(providers));
        }

        return copy;
    }

    private static IReadOnlyList<DependencyAlternative> CopyAlternatives(IReadOnlyList<DependencyAlternative>? alternatives)
    {
        var copy = IdentityCollections.Copy(alternatives, nameof(alternatives));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var alternative in copy)
        {
            if (!alternative.IsAssigned)
                throw new ArgumentException("Alternative dependency is incomplete.", nameof(alternatives));
            if (!seen.Add(alternative.DependentPluginId.Value + "|" + alternative.ReplacedPluginId.Value))
                throw new ArgumentException("An alternative can be supplied once for a dependency.", nameof(alternatives));
        }

        return copy;
    }

    private static IReadOnlyList<PluginManifest> CopyManifests(IReadOnlyList<PluginManifest>? manifests)
    {
        var copy = IdentityCollections.Copy(manifests, nameof(manifests));
        foreach (var manifest in copy)
        {
            if (manifest is null)
                throw new ArgumentException("Plugin manifest is required.", nameof(manifests));
        }

        return copy;
    }
}

/// <summary>
/// The greatest registered version that satisfies every supplied range.
/// This is a contract selection for one plugin id. It does not walk dependencies.
/// </summary>
public static class PluginVersionSelection
{
    public static PluginSelectionResult Select(
        PluginId pluginId,
        IReadOnlyList<SemanticVersionRange>? ranges,
        IReadOnlyList<PluginManifest>? manifests)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Plugin id is required.", nameof(pluginId));
        var rangeCopy = IdentityCollections.Copy(ranges, nameof(ranges));
        var manifestCopy = IdentityCollections.Copy(manifests, nameof(manifests));
        foreach (var range in rangeCopy)
            ArgumentNullException.ThrowIfNull(range);
        foreach (var manifest in manifestCopy)
        {
            if (manifest is null)
                throw new ArgumentException("Plugin manifest is required.", nameof(manifests));
        }

        var matching = new List<PluginManifest>();
        foreach (var manifest in manifestCopy)
        {
            if (manifest.Identity.Id == pluginId)
                matching.Add(manifest);
        }

        if (matching.Count == 0)
            return PluginSelectionResult.Failed(DependencyDiagnostic.MissingPlugin(pluginId));

        var incompatible = new List<DependencyDiagnostic>();
        foreach (var range in rangeCopy)
        {
            if (!AnySatisfies(matching, range))
                incompatible.Add(DependencyDiagnostic.Incompatible(pluginId, range));
        }

        if (incompatible.Count > 0)
        {
            incompatible.Sort(DependencyDiagnostic.Compare);
            return PluginSelectionResult.Failed(incompatible);
        }

        if (rangeCopy.Length >= 2 && IntersectionIsEmpty(rangeCopy))
            return PluginSelectionResult.Failed(DependencyDiagnostic.Conflict(pluginId, rangeCopy));

        var candidates = new List<PluginManifest>();
        foreach (var manifest in matching)
        {
            if (SatisfiesAll(manifest, rangeCopy))
                candidates.Add(manifest);
        }

        if (candidates.Count == 0)
            return PluginSelectionResult.Failed(DependencyDiagnostic.UnsatisfiedConstraints(pluginId, rangeCopy));

        var best = candidates[0];
        var tie = false;
        for (var i = 1; i < candidates.Count; i++)
        {
            var comparison = SemanticVersion.Compare(candidates[i].Identity.Version.Value, best.Identity.Version.Value);
            if (comparison > 0)
            {
                best = candidates[i];
                tie = false;
            }
            else if (comparison == 0)
            {
                tie = true;
            }
        }

        if (tie)
            return PluginSelectionResult.Failed(DependencyDiagnostic.AmbiguousPluginVersion(pluginId));

        return PluginSelectionResult.Chosen(best);
    }

    private static bool AnySatisfies(List<PluginManifest> manifests, SemanticVersionRange range)
    {
        foreach (var manifest in manifests)
        {
            if (range.IsSatisfiedBy(manifest.Identity.Version.Value))
                return true;
        }

        return false;
    }

    private static bool SatisfiesAll(PluginManifest manifest, SemanticVersionRange[] ranges)
    {
        foreach (var range in ranges)
        {
            if (!range.IsSatisfiedBy(manifest.Identity.Version.Value))
                return false;
        }

        return true;
    }

    private static bool IntersectionIsEmpty(SemanticVersionRange[] ranges)
    {
        Bound? lower = null;
        Bound? upper = null;
        foreach (var range in ranges)
        {
            foreach (var constraint in range.Constraints)
            {
                switch (constraint.Operator)
                {
                    case SemanticVersionOperator.GreaterThanOrEqual:
                        lower = StrongerLower(lower, new Bound(constraint.Version, true));
                        break;
                    case SemanticVersionOperator.GreaterThan:
                        lower = StrongerLower(lower, new Bound(constraint.Version, false));
                        break;
                    case SemanticVersionOperator.LessThanOrEqual:
                        upper = StrongerUpper(upper, new Bound(constraint.Version, true));
                        break;
                    case SemanticVersionOperator.LessThan:
                        upper = StrongerUpper(upper, new Bound(constraint.Version, false));
                        break;
                    case SemanticVersionOperator.Equal:
                        lower = StrongerLower(lower, new Bound(constraint.Version, true));
                        upper = StrongerUpper(upper, new Bound(constraint.Version, true));
                        break;
                }
            }
        }

        if (lower is null || upper is null)
            return false;

        var comparison = SemanticVersion.Compare(lower.Value.Version, upper.Value.Version);
        if (comparison > 0)
            return true;
        if (comparison < 0)
            return false;
        return !lower.Value.Inclusive || !upper.Value.Inclusive;
    }

    private static Bound StrongerLower(Bound? current, Bound candidate)
    {
        if (current is null)
            return candidate;
        var comparison = SemanticVersion.Compare(candidate.Version, current.Value.Version);
        if (comparison > 0)
            return candidate;
        if (comparison < 0)
            return current.Value;
        return new Bound(candidate.Version, current.Value.Inclusive && candidate.Inclusive);
    }

    private static Bound StrongerUpper(Bound? current, Bound candidate)
    {
        if (current is null)
            return candidate;
        var comparison = SemanticVersion.Compare(candidate.Version, current.Value.Version);
        if (comparison < 0)
            return candidate;
        if (comparison > 0)
            return current.Value;
        return new Bound(candidate.Version, current.Value.Inclusive && candidate.Inclusive);
    }

    private readonly record struct Bound(SemanticVersion Version, bool Inclusive);
}

/// <summary>One plugin version selection. A failure does not change any composition.</summary>
public sealed class PluginSelectionResult
{
    private PluginSelectionResult(PluginManifest? selected, IReadOnlyList<DependencyDiagnostic> diagnostics)
    {
        Selected = selected;
        Diagnostics = diagnostics;
    }

    public PluginManifest? Selected { get; }
    public IReadOnlyList<DependencyDiagnostic> Diagnostics { get; }
    public bool IsSelected => Selected is not null && Diagnostics.Count == 0;

    internal static PluginSelectionResult Chosen(PluginManifest selected) =>
        new(selected, []);

    internal static PluginSelectionResult Failed(DependencyDiagnostic diagnostic) =>
        new(null, [diagnostic]);

    internal static PluginSelectionResult Failed(IReadOnlyList<DependencyDiagnostic> diagnostics) =>
        new(null, diagnostics);
}

/// <summary>
/// Capability provider rule. One declaring plugin is selected.
/// Several declaring plugins require an explicit provider. No ranking is applied.
/// </summary>
public static class CapabilityProviderRules
{
    public static CapabilityProviderResult Resolve(
        CapabilityId capabilityId,
        IReadOnlyList<PluginManifest>? manifests,
        CapabilityProviderSelection? explicitSelection)
    {
        if (!capabilityId.IsAssigned)
            throw new ArgumentException("Capability id is required.", nameof(capabilityId));
        if (explicitSelection is { IsAssigned: false })
            throw new ArgumentException("Capability provider selection is incomplete.", nameof(explicitSelection));
        if (explicitSelection is { } selection && selection.CapabilityId != capabilityId)
            throw new ArgumentException("Capability provider selection does not match the capability.", nameof(explicitSelection));

        var manifestCopy = IdentityCollections.Copy(manifests, nameof(manifests));
        foreach (var manifest in manifestCopy)
        {
            if (manifest is null)
                throw new ArgumentException("Plugin manifest is required.", nameof(manifests));
        }

        var providers = DistinctProviders(capabilityId, manifestCopy);
        if (providers.Count == 0)
            return CapabilityProviderResult.Failed(DependencyDiagnostic.MissingCapability(capabilityId));

        if (explicitSelection is { } chosen)
            return ResolveExplicit(capabilityId, chosen.ProviderId, manifestCopy);
        if (providers.Count == 1)
            return CapabilityProviderResult.Chosen(providers[0], ProviderSelectionKind.SingleRegisteredProvider);
        return CapabilityProviderResult.Failed(DependencyDiagnostic.AmbiguousCapability(capabilityId, providers));
    }

    private static CapabilityProviderResult ResolveExplicit(
        CapabilityId capabilityId,
        PluginId providerId,
        PluginManifest[] manifests)
    {
        var found = false;
        var declares = false;
        foreach (var manifest in manifests)
        {
            if (manifest.Identity.Id != providerId)
                continue;
            found = true;
            if (Declares(manifest, capabilityId))
                declares = true;
        }

        if (!found || !declares)
            return CapabilityProviderResult.Failed(DependencyDiagnostic.InvalidProvider(capabilityId, providerId));
        return CapabilityProviderResult.Chosen(providerId, ProviderSelectionKind.ExplicitSelection);
    }

    private static List<PluginId> DistinctProviders(CapabilityId capabilityId, PluginManifest[] manifests)
    {
        var providers = new List<PluginId>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var manifest in manifests)
        {
            if (!Declares(manifest, capabilityId))
                continue;
            if (seen.Add(manifest.Identity.Id.Value))
                providers.Add(manifest.Identity.Id);
        }

        providers.Sort(static (left, right) => string.CompareOrdinal(left.Value, right.Value));
        return providers;
    }

    private static bool Declares(PluginManifest manifest, CapabilityId capabilityId)
    {
        foreach (var declared in manifest.DeclaredCapabilities)
        {
            if (declared == capabilityId)
                return true;
        }

        return false;
    }
}

/// <summary>The selected capability provider, or a structured failure.</summary>
public sealed class CapabilityProviderResult
{
    private CapabilityProviderResult(PluginId providerId, ProviderSelectionKind kind, DependencyDiagnostic? diagnostic)
    {
        ProviderId = providerId;
        Kind = kind;
        Diagnostic = diagnostic;
    }

    public PluginId ProviderId { get; }
    public ProviderSelectionKind Kind { get; }
    public DependencyDiagnostic? Diagnostic { get; }
    public bool IsSelected => Diagnostic is null && ProviderId.IsAssigned;

    internal static CapabilityProviderResult Chosen(PluginId providerId, ProviderSelectionKind kind) =>
        new(providerId, kind, null);

    internal static CapabilityProviderResult Failed(DependencyDiagnostic diagnostic) =>
        new(default, ProviderSelectionKind.None, diagnostic);
}

/// <summary>
/// A resolution preview. An invalid result has no proposed composition.
/// Creating a result does not change the request's instance or an existing composition.
/// </summary>
public sealed class DependencyResolutionResult
{
    private DependencyResolutionResult(
        ApplicationInstanceId instanceId,
        CompositionVersion currentCompositionVersion,
        DependencyGraph? graph,
        IReadOnlyList<DependencyDiagnostic> diagnostics,
        CompositionProposal? proposal)
    {
        InstanceId = instanceId;
        CurrentCompositionVersion = currentCompositionVersion;
        Graph = graph;
        Diagnostics = diagnostics;
        Proposal = proposal;
    }

    public ApplicationInstanceId InstanceId { get; }
    public CompositionVersion CurrentCompositionVersion { get; }
    public DependencyGraph? Graph { get; }
    public IReadOnlyList<DependencyDiagnostic> Diagnostics { get; }
    public CompositionProposal? Proposal { get; }
    public bool IsValid => Diagnostics.Count == 0;
    public bool CanProceedToConfirmation => IsValid;

    public static DependencyResolutionResult Create(
        DependencyResolutionRequest request,
        DependencyGraph? graph,
        IReadOnlyList<DependencyDiagnostic>? diagnostics,
        CompositionProposal? proposal)
    {
        ArgumentNullException.ThrowIfNull(request);
        var copy = IdentityCollections.Copy(diagnostics, nameof(diagnostics));
        foreach (var diagnostic in copy)
        {
            if (diagnostic is null)
                throw new ArgumentException("Diagnostic is required.", nameof(diagnostics));
        }

        var ordered = new List<DependencyDiagnostic>(copy);
        ordered.Sort(DependencyDiagnostic.Compare);
        if (ordered.Count > 0)
        {
            if (proposal is not null)
                throw new ArgumentException("An invalid resolution cannot carry a proposed composition.", nameof(proposal));
            return new DependencyResolutionResult(request.Instance.Id, request.CurrentCompositionVersion, graph, ordered, null);
        }

        if (graph is null)
            throw new ArgumentException("A valid resolution requires a graph.", nameof(graph));
        EnsurePluginEdgesAreConsistent(graph);
        var providerDiagnostics = CollectCapabilitySelectionDiagnostics(graph, request);
        if (providerDiagnostics.Count > 0)
        {
            if (proposal is not null)
                throw new ArgumentException("An invalid resolution cannot carry a proposed composition.", nameof(proposal));
            providerDiagnostics.Sort(DependencyDiagnostic.Compare);
            return new DependencyResolutionResult(request.Instance.Id, request.CurrentCompositionVersion, graph, providerDiagnostics, null);
        }

        EnsureSelectedCapabilityVersions(graph, request.RegisteredManifests);
        if (proposal is not null)
            EnsureProposalMatches(request, proposal);
        return new DependencyResolutionResult(request.Instance.Id, request.CurrentCompositionVersion, graph, ordered, proposal);
    }

    private static void EnsureProposalMatches(DependencyResolutionRequest request, CompositionProposal proposal)
    {
        if (proposal.Current.InstanceId != request.Instance.Id)
            throw new ArgumentException("The proposal belongs to a different application instance.", nameof(proposal));
        if (SemanticVersion.Compare(proposal.Current.CompositionVersion.Value, request.CurrentCompositionVersion.Value) != 0)
            throw new ArgumentException("The proposal does not start from the instance composition version.", nameof(proposal));
    }

    private static void EnsurePluginEdgesAreConsistent(DependencyGraph graph)
    {
        foreach (var edge in graph.PluginEdges)
        {
            if (edge.SelectedVersion is not { IsAssigned: true } selected)
                throw new ArgumentException("A valid plugin edge requires a selected version.");
            if (!edge.Dependency.VersionRange.IsSatisfiedBy(selected.Value))
                throw new ArgumentException("A selected version does not satisfy its dependency range.");
            var target = graph.Find(edge.Dependency.PluginId);
            var consumer = graph.Find(edge.ConsumerId);
            if (target is null || consumer is null)
                throw new ArgumentException("A valid graph includes the consumer and the dependency.");
            if (!target.Version.Value.Equals(selected.Value))
                throw new ArgumentException("A dependency node and its edge name different versions.");
        }
    }

    private static List<DependencyDiagnostic> CollectCapabilitySelectionDiagnostics(
        DependencyGraph graph,
        DependencyResolutionRequest request)
    {
        var diagnostics = new List<DependencyDiagnostic>();
        foreach (var edge in graph.CapabilityEdges)
        {
            if (!edge.HasProvider)
                throw new ArgumentException("A valid capability edge requires a provider.");
            if (graph.Find(edge.ConsumerId) is null)
                throw new ArgumentException("A valid graph includes the capability consumer.");
            if (graph.Find(edge.ProviderId) is null)
                throw new ArgumentException("A valid graph includes the capability provider.");

            CapabilityProviderSelection? selection = null;
            foreach (var candidate in request.CapabilityProviders)
            {
                if (candidate.CapabilityId == edge.CapabilityId)
                {
                    selection = candidate;
                    break;
                }
            }

            var resolved = CapabilityProviderRules.Resolve(edge.CapabilityId, request.RegisteredManifests, selection);
            if (!resolved.IsSelected)
            {
                diagnostics.Add(resolved.Diagnostic!);
                continue;
            }

            if (resolved.ProviderId != edge.ProviderId)
                diagnostics.Add(DependencyDiagnostic.InvalidProvider(edge.CapabilityId, edge.ProviderId));
        }

        return diagnostics;
    }

    private static void EnsureSelectedCapabilityVersions(DependencyGraph graph, IReadOnlyList<PluginManifest> manifests)
    {
        foreach (var edge in graph.CapabilityEdges)
        {
            var provider = graph.Find(edge.ProviderId);
            if (provider is null)
                throw new ArgumentException("A valid graph includes the capability provider.");
            var providerManifest = FindExactManifest(manifests, provider.PluginId, provider.Version);
            if (providerManifest is null || !Declares(providerManifest, edge.CapabilityId))
                throw new ArgumentException("The selected provider version does not declare the capability.");
        }
    }

    private static PluginManifest? FindExactManifest(IReadOnlyList<PluginManifest> manifests, PluginId pluginId, PluginVersion version)
    {
        foreach (var manifest in manifests)
        {
            if (manifest.Identity.Id == pluginId && manifest.Identity.Version.Value.Equals(version.Value))
                return manifest;
        }

        return null;
    }

    private static bool Declares(PluginManifest manifest, CapabilityId capabilityId)
    {
        foreach (var declared in manifest.DeclaredCapabilities)
        {
            if (declared == capabilityId)
                return true;
        }

        return false;
    }
}
