using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Plugins;

/// <summary>
/// Why a plugin is in a composition. This is not <see cref="PluginRequirement"/>.
/// Mandatory outranks optional, and optional outranks transitive.
/// </summary>
public enum CompositionMembershipOrigin
{
    Mandatory,
    Optional,
    Transitive
}

/// <summary>
/// Approved lifecycle vocabulary. These names are not a single status field.
/// </summary>
public enum PluginLifecycleFact
{
    Available,
    Entitled,
    Installed,
    Enabled,
    Disabled,
    FunctionAvailable
}

/// <summary>
/// Operational state recorded only when a caller supplies it.
/// Null on a membership means the fact was not recorded.
/// </summary>
public enum PluginOperationalState
{
    Enabled,
    Disabled
}

/// <summary>How a capability provider was chosen. Registration order is not a kind.</summary>
public enum ProviderSelectionKind
{
    None,
    SingleRegisteredProvider,
    ExplicitSelection
}

/// <summary>
/// Stable diagnostic identifiers. Message text is not the contract.
/// <see cref="Incompatible"/> is one range with no registered version.
/// <see cref="Conflict"/> is an empty intersection of two or more ranges.
/// <see cref="Missing"/> is an absent plugin identity or an absent capability provider.
/// </summary>
public enum DependencyDiagnosticCode
{
    Missing,
    Incompatible,
    Conflict,
    Cycle,
    AmbiguousCapabilityProvider,
    AmbiguousPluginVersion,
    InvalidProviderSelection,
    InvalidReplacement,
    MissingReplacement,
    UnsatisfiedConstraints
}

/// <summary>
/// One reason a plugin is included. A capability explanation has no version range.
/// </summary>
public readonly record struct DependencyExplanation
{
    private DependencyExplanation(
        CompositionMembershipOrigin origin,
        PluginId consumerId,
        SemanticVersionRange? versionRange,
        CapabilityId capabilityId,
        ProviderSelectionKind providerSelection)
    {
        Origin = origin;
        ConsumerId = consumerId;
        VersionRange = versionRange;
        CapabilityId = capabilityId;
        ProviderSelection = providerSelection;
    }

    public CompositionMembershipOrigin Origin { get; }
    public PluginId ConsumerId { get; }
    public SemanticVersionRange? VersionRange { get; }
    public CapabilityId CapabilityId { get; }
    public ProviderSelectionKind ProviderSelection { get; }
    public bool HasConsumer => ConsumerId.IsAssigned;
    public bool HasVersionRange => VersionRange is not null;
    public bool HasCapability => CapabilityId.IsAssigned;

    public static DependencyExplanation DirectSelection(CompositionMembershipOrigin origin, SemanticVersionRange versionRange)
    {
        if (origin is not (CompositionMembershipOrigin.Mandatory or CompositionMembershipOrigin.Optional))
            throw new ArgumentException("Direct selection is mandatory or optional.", nameof(origin));
        ArgumentNullException.ThrowIfNull(versionRange);
        return new DependencyExplanation(origin, default, versionRange, default, ProviderSelectionKind.None);
    }

    public static DependencyExplanation PluginRequirement(PluginId consumerId, PluginDependencyDeclaration dependency)
    {
        if (!consumerId.IsAssigned)
            throw new ArgumentException("Plugin requirement requires a consumer.", nameof(consumerId));
        if (!dependency.IsAssigned)
            throw new ArgumentException("Plugin requirement requires a dependency.", nameof(dependency));
        if (consumerId == dependency.PluginId)
            throw new ArgumentException("A plugin cannot depend on itself.", nameof(dependency));
        return new DependencyExplanation(CompositionMembershipOrigin.Transitive, consumerId, dependency.VersionRange, default, ProviderSelectionKind.None);
    }

    public static DependencyExplanation CapabilityRequirement(
        PluginId consumerId,
        CapabilityId capabilityId,
        ProviderSelectionKind providerSelection)
    {
        if (!consumerId.IsAssigned)
            throw new ArgumentException("Capability requirement requires a consumer.", nameof(consumerId));
        if (!capabilityId.IsAssigned)
            throw new ArgumentException("Capability requirement requires a capability.", nameof(capabilityId));
        if (!Enum.IsDefined(providerSelection))
            throw new ArgumentException("Provider selection kind is not valid.", nameof(providerSelection));
        return new DependencyExplanation(CompositionMembershipOrigin.Transitive, consumerId, null, capabilityId, providerSelection);
    }
}

/// <summary>One plugin in a graph. The same plugin id is one node.</summary>
public sealed class DependencyNode
{
    private DependencyNode(
        PluginId pluginId,
        PluginVersion version,
        CompositionMembershipOrigin origin,
        IReadOnlyList<DependencyExplanation> explanations)
    {
        PluginId = pluginId;
        Version = version;
        Origin = origin;
        Explanations = explanations;
    }

    public PluginId PluginId { get; }
    public PluginVersion Version { get; }
    public CompositionMembershipOrigin Origin { get; }
    public IReadOnlyList<DependencyExplanation> Explanations { get; }

    public static DependencyNode Create(
        PluginId pluginId,
        PluginVersion version,
        IReadOnlyList<DependencyExplanation>? explanations)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Dependency node requires a plugin id.", nameof(pluginId));
        if (!version.IsAssigned)
            throw new ArgumentException("Dependency node requires a plugin version.", nameof(version));

        var copy = IdentityCollections.Copy(explanations, nameof(explanations));
        if (copy.Length == 0)
            throw new ArgumentException("Dependency node requires an explanation.", nameof(explanations));

        var ordered = new List<DependencyExplanation>(copy);
        ordered.Sort(CompareExplanations);
        return new DependencyNode(pluginId, version, Strongest(ordered), ordered);
    }

    private static CompositionMembershipOrigin Strongest(List<DependencyExplanation> explanations)
    {
        var strongest = CompositionMembershipOrigin.Transitive;
        foreach (var explanation in explanations)
        {
            if (!Enum.IsDefined(explanation.Origin))
                throw new ArgumentException("Membership origin is not valid.", nameof(explanations));
            if (explanation.Origin == CompositionMembershipOrigin.Mandatory)
                return CompositionMembershipOrigin.Mandatory;
            if (explanation.Origin == CompositionMembershipOrigin.Optional)
                strongest = CompositionMembershipOrigin.Optional;
        }

        return strongest;
    }

    private static int CompareExplanations(DependencyExplanation left, DependencyExplanation right)
    {
        var origin = left.Origin.CompareTo(right.Origin);
        if (origin != 0)
            return origin;
        var consumer = string.CompareOrdinal(left.ConsumerId.Value ?? "", right.ConsumerId.Value ?? "");
        if (consumer != 0)
            return consumer;
        var capability = string.CompareOrdinal(left.CapabilityId.Value ?? "", right.CapabilityId.Value ?? "");
        if (capability != 0)
            return capability;
        var provider = left.ProviderSelection.CompareTo(right.ProviderSelection);
        if (provider != 0)
            return provider;
        return string.CompareOrdinal(left.VersionRange?.DeclaredText ?? "", right.VersionRange?.DeclaredText ?? "");
    }
}

/// <summary>A plugin-to-plugin edge. It reuses <see cref="PluginDependencyDeclaration"/>.</summary>
public readonly record struct PluginDependencyEdge
{
    public PluginDependencyEdge(PluginId consumerId, PluginDependencyDeclaration dependency, PluginVersion? selectedVersion)
    {
        if (!consumerId.IsAssigned)
            throw new ArgumentException("Plugin edge requires a consumer.", nameof(consumerId));
        if (!dependency.IsAssigned)
            throw new ArgumentException("Plugin edge requires a dependency declaration.", nameof(dependency));
        if (consumerId == dependency.PluginId)
            throw new ArgumentException("A plugin cannot depend on itself.", nameof(dependency));
        if (selectedVersion is { IsAssigned: false })
            throw new ArgumentException("Selected plugin version is incomplete.", nameof(selectedVersion));

        ConsumerId = consumerId;
        Dependency = dependency;
        SelectedVersion = selectedVersion is { IsAssigned: true } version ? version : null;
    }

    public PluginId ConsumerId { get; }
    public PluginDependencyDeclaration Dependency { get; }
    public PluginVersion? SelectedVersion { get; }
}

/// <summary>A plugin-to-capability edge. It has no semantic version range.</summary>
public readonly record struct CapabilityDependencyEdge
{
    public CapabilityDependencyEdge(PluginId consumerId, CapabilityId capabilityId, PluginId providerId)
    {
        if (!consumerId.IsAssigned)
            throw new ArgumentException("Capability edge requires a consumer.", nameof(consumerId));
        if (!capabilityId.IsAssigned)
            throw new ArgumentException("Capability edge requires a capability.", nameof(capabilityId));

        ConsumerId = consumerId;
        CapabilityId = capabilityId;
        ProviderId = providerId.IsAssigned ? providerId : default;
    }

    public PluginId ConsumerId { get; }
    public CapabilityId CapabilityId { get; }
    public PluginId ProviderId { get; }
    public bool HasProvider => ProviderId.IsAssigned;
}

/// <summary>Structured resolution failure. The code is the machine-readable identifier.</summary>
public sealed class DependencyDiagnostic
{
    private DependencyDiagnostic(
        DependencyDiagnosticCode code,
        PluginId subjectPluginId,
        CapabilityId capabilityId,
        IReadOnlyList<PluginId> relatedPluginIds,
        IReadOnlyList<SemanticVersionRange> ranges)
    {
        Code = code;
        SubjectPluginId = subjectPluginId;
        CapabilityId = capabilityId;
        RelatedPluginIds = relatedPluginIds;
        Ranges = ranges;
    }

    public DependencyDiagnosticCode Code { get; }
    public PluginId SubjectPluginId { get; }
    public CapabilityId CapabilityId { get; }
    public IReadOnlyList<PluginId> RelatedPluginIds { get; }
    public IReadOnlyList<SemanticVersionRange> Ranges { get; }

    public static int Compare(DependencyDiagnostic left, DependencyDiagnostic right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        var code = left.Code.CompareTo(right.Code);
        if (code != 0)
            return code;
        var plugin = string.CompareOrdinal(left.SubjectPluginId.Value ?? "", right.SubjectPluginId.Value ?? "");
        if (plugin != 0)
            return plugin;
        var capability = string.CompareOrdinal(left.CapabilityId.Value ?? "", right.CapabilityId.Value ?? "");
        if (capability != 0)
            return capability;
        var related = ComparePluginIds(left.RelatedPluginIds, right.RelatedPluginIds);
        if (related != 0)
            return related;
        return CompareRanges(left.Ranges, right.Ranges);
    }

    private static int ComparePluginIds(IReadOnlyList<PluginId> left, IReadOnlyList<PluginId> right)
    {
        var count = left.Count.CompareTo(right.Count);
        if (count != 0)
            return count;
        for (var i = 0; i < left.Count; i++)
        {
            var comparison = string.CompareOrdinal(left[i].Value, right[i].Value);
            if (comparison != 0)
                return comparison;
        }

        return 0;
    }

    private static int CompareRanges(IReadOnlyList<SemanticVersionRange> left, IReadOnlyList<SemanticVersionRange> right)
    {
        var count = left.Count.CompareTo(right.Count);
        if (count != 0)
            return count;
        for (var i = 0; i < left.Count; i++)
        {
            var comparison = string.CompareOrdinal(left[i].DeclaredText, right[i].DeclaredText);
            if (comparison != 0)
                return comparison;
        }

        return 0;
    }

    public static DependencyDiagnostic MissingPlugin(PluginId pluginId) =>
        Create(DependencyDiagnosticCode.Missing, RequirePlugin(pluginId, nameof(pluginId)), default, [], []);

    public static DependencyDiagnostic MissingCapability(CapabilityId capabilityId) =>
        Create(DependencyDiagnosticCode.Missing, default, RequireCapability(capabilityId, nameof(capabilityId)), [], []);

    public static DependencyDiagnostic Incompatible(PluginId pluginId, SemanticVersionRange range)
    {
        ArgumentNullException.ThrowIfNull(range);
        return Create(DependencyDiagnosticCode.Incompatible, RequirePlugin(pluginId, nameof(pluginId)), default, [], [range]);
    }

    public static DependencyDiagnostic Conflict(PluginId pluginId, IReadOnlyList<SemanticVersionRange>? ranges) =>
        Create(DependencyDiagnosticCode.Conflict, RequirePlugin(pluginId, nameof(pluginId)), default, [], RequireRanges(ranges));

    public static DependencyDiagnostic Cycle(PluginId pluginId) =>
        Create(DependencyDiagnosticCode.Cycle, RequirePlugin(pluginId, nameof(pluginId)), default, [], []);

    public static DependencyDiagnostic AmbiguousCapability(CapabilityId capabilityId, IReadOnlyList<PluginId>? candidates) =>
        Create(DependencyDiagnosticCode.AmbiguousCapabilityProvider, default, RequireCapability(capabilityId, nameof(capabilityId)), RequirePlugins(candidates), []);

    public static DependencyDiagnostic AmbiguousPluginVersion(PluginId pluginId) =>
        Create(DependencyDiagnosticCode.AmbiguousPluginVersion, RequirePlugin(pluginId, nameof(pluginId)), default, [], []);

    public static DependencyDiagnostic InvalidProvider(CapabilityId capabilityId, PluginId providerId) =>
        Create(DependencyDiagnosticCode.InvalidProviderSelection, RequirePlugin(providerId, nameof(providerId)), RequireCapability(capabilityId, nameof(capabilityId)), [], []);

    public static DependencyDiagnostic InvalidReplacement(PluginId dependentPluginId, PluginId replacementPluginId) =>
        Create(DependencyDiagnosticCode.InvalidReplacement, RequirePlugin(dependentPluginId, nameof(dependentPluginId)), default, [RequirePlugin(replacementPluginId, nameof(replacementPluginId))], []);

    public static DependencyDiagnostic MissingReplacement(PluginId dependentPluginId, PluginId replacedPluginId) =>
        Create(DependencyDiagnosticCode.MissingReplacement, RequirePlugin(dependentPluginId, nameof(dependentPluginId)), default, [RequirePlugin(replacedPluginId, nameof(replacedPluginId))], []);

    public static DependencyDiagnostic UnsatisfiedConstraints(PluginId pluginId, IReadOnlyList<SemanticVersionRange>? ranges) =>
        Create(DependencyDiagnosticCode.UnsatisfiedConstraints, RequirePlugin(pluginId, nameof(pluginId)), default, [], RequireRanges(ranges));

    private static DependencyDiagnostic Create(
        DependencyDiagnosticCode code,
        PluginId subjectPluginId,
        CapabilityId capabilityId,
        IReadOnlyList<PluginId> relatedPluginIds,
        IReadOnlyList<SemanticVersionRange> ranges)
    {
        if (!Enum.IsDefined(code))
            throw new ArgumentException("Diagnostic code is not valid.", nameof(code));
        return new DependencyDiagnostic(code, subjectPluginId, capabilityId, relatedPluginIds, ranges);
    }

    private static PluginId RequirePlugin(PluginId pluginId, string paramName)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Plugin id is required.", paramName);
        return pluginId;
    }

    private static CapabilityId RequireCapability(CapabilityId capabilityId, string paramName)
    {
        if (!capabilityId.IsAssigned)
            throw new ArgumentException("Capability id is required.", paramName);
        return capabilityId;
    }

    private static IReadOnlyList<PluginId> RequirePlugins(IReadOnlyList<PluginId>? pluginIds)
    {
        var copy = IdentityCollections.Copy(pluginIds, nameof(pluginIds));
        var ordered = new List<PluginId>(copy.Length);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pluginId in copy)
        {
            if (!pluginId.IsAssigned)
                throw new ArgumentException("Plugin id is required.", nameof(pluginIds));
            if (seen.Add(pluginId.Value))
                ordered.Add(pluginId);
        }

        ordered.Sort(static (left, right) => string.CompareOrdinal(left.Value, right.Value));
        return ordered;
    }

    private static IReadOnlyList<SemanticVersionRange> RequireRanges(IReadOnlyList<SemanticVersionRange>? ranges)
    {
        var copy = IdentityCollections.Copy(ranges, nameof(ranges));
        if (copy.Length == 0)
            throw new ArgumentException("At least one version range is required.", nameof(ranges));
        var ordered = new List<SemanticVersionRange>(copy);
        ordered.Sort(static (left, right) => string.CompareOrdinal(left.DeclaredText, right.DeclaredText));
        return ordered;
    }
}

/// <summary>
/// Caller-supplied dependency graph. Nodes are ordered by plugin id.
/// Plugin edges precede capability edges. Registration order is not used.
/// This type does not discover further dependencies.
/// </summary>
public sealed class DependencyGraph
{
    private DependencyGraph(
        IReadOnlyList<DependencyNode> nodes,
        IReadOnlyList<PluginDependencyEdge> pluginEdges,
        IReadOnlyList<CapabilityDependencyEdge> capabilityEdges)
    {
        Nodes = nodes;
        PluginEdges = pluginEdges;
        CapabilityEdges = capabilityEdges;
    }

    public IReadOnlyList<DependencyNode> Nodes { get; }
    public IReadOnlyList<PluginDependencyEdge> PluginEdges { get; }
    public IReadOnlyList<CapabilityDependencyEdge> CapabilityEdges { get; }

    public static DependencyGraph Create(
        IReadOnlyList<DependencyNode>? nodes,
        IReadOnlyList<PluginDependencyEdge>? pluginEdges,
        IReadOnlyList<CapabilityDependencyEdge>? capabilityEdges)
    {
        var nodeCopy = IdentityCollections.Copy(nodes, nameof(nodes));
        var pluginCopy = IdentityCollections.Copy(pluginEdges, nameof(pluginEdges));
        var capabilityCopy = IdentityCollections.Copy(capabilityEdges, nameof(capabilityEdges));
        foreach (var node in nodeCopy)
        {
            if (node is null)
                throw new ArgumentException("Dependency node is required.", nameof(nodes));
        }

        var orderedNodes = new List<DependencyNode>(nodeCopy);
        orderedNodes.Sort(static (left, right) => string.CompareOrdinal(left.PluginId.Value, right.PluginId.Value));
        for (var i = 1; i < orderedNodes.Count; i++)
        {
            if (orderedNodes[i].PluginId == orderedNodes[i - 1].PluginId)
                throw new ArgumentException("A shared plugin is represented once.", nameof(nodes));
        }

        var orderedPluginEdges = new List<PluginDependencyEdge>(pluginCopy);
        orderedPluginEdges.Sort(ComparePluginEdges);
        for (var i = 1; i < orderedPluginEdges.Count; i++)
        {
            if (SamePluginEdge(orderedPluginEdges[i], orderedPluginEdges[i - 1]))
                throw new ArgumentException("A plugin dependency edge can be supplied once.", nameof(pluginEdges));
        }

        var orderedCapabilityEdges = new List<CapabilityDependencyEdge>(capabilityCopy);
        orderedCapabilityEdges.Sort(CompareCapabilityEdges);
        for (var i = 1; i < orderedCapabilityEdges.Count; i++)
        {
            if (SameCapabilityEdge(orderedCapabilityEdges[i], orderedCapabilityEdges[i - 1]))
                throw new ArgumentException("A capability dependency edge can be supplied once.", nameof(capabilityEdges));
        }

        return new DependencyGraph(orderedNodes, orderedPluginEdges, orderedCapabilityEdges);
    }

    public DependencyNode? Find(PluginId pluginId)
    {
        foreach (var node in Nodes)
        {
            if (node.PluginId == pluginId)
                return node;
        }

        return null;
    }

    private static int ComparePluginEdges(PluginDependencyEdge left, PluginDependencyEdge right)
    {
        var consumer = string.CompareOrdinal(left.ConsumerId.Value, right.ConsumerId.Value);
        if (consumer != 0)
            return consumer;
        return string.CompareOrdinal(left.Dependency.PluginId.Value, right.Dependency.PluginId.Value);
    }

    private static int CompareCapabilityEdges(CapabilityDependencyEdge left, CapabilityDependencyEdge right)
    {
        var consumer = string.CompareOrdinal(left.ConsumerId.Value, right.ConsumerId.Value);
        if (consumer != 0)
            return consumer;
        return string.CompareOrdinal(left.CapabilityId.Value, right.CapabilityId.Value);
    }

    private static bool SamePluginEdge(PluginDependencyEdge left, PluginDependencyEdge right) =>
        left.ConsumerId == right.ConsumerId && left.Dependency.PluginId == right.Dependency.PluginId;

    private static bool SameCapabilityEdge(CapabilityDependencyEdge left, CapabilityDependencyEdge right) =>
        left.ConsumerId == right.ConsumerId && left.CapabilityId == right.CapabilityId;
}
