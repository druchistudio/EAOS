using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Plugins;

/// <summary>
/// One plugin in an instance composition.
/// Operational state is recorded only when the caller supplies Enabled or Disabled.
/// </summary>
public sealed class CompositionMembership
{
    private CompositionMembership(
        PluginId pluginId,
        PluginVersion version,
        CompositionMembershipOrigin origin,
        PluginOperationalState? operationalState)
    {
        PluginId = pluginId;
        Version = version;
        Origin = origin;
        OperationalState = operationalState;
    }

    public PluginId PluginId { get; }
    public PluginVersion Version { get; }
    public CompositionMembershipOrigin Origin { get; }
    public PluginOperationalState? OperationalState { get; }

    public static CompositionMembership Create(
        PluginId pluginId,
        PluginVersion version,
        CompositionMembershipOrigin origin,
        PluginOperationalState? operationalState)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Composition membership requires a plugin id.", nameof(pluginId));
        if (!version.IsAssigned)
            throw new ArgumentException("Composition membership requires a plugin version.", nameof(version));
        if (!Enum.IsDefined(origin))
            throw new ArgumentException("Membership origin is not valid.", nameof(origin));
        if (operationalState is { } state && !Enum.IsDefined(state))
            throw new ArgumentException("Operational state is not valid.", nameof(operationalState));

        return new CompositionMembership(pluginId, version, origin, operationalState);
    }
}

/// <summary>
/// The plugin composition of one application instance.
/// It has no second identity and no entitlement, installation, or function-availability field.
/// </summary>
public sealed class InstancePluginComposition
{
    private InstancePluginComposition(
        ApplicationInstanceId instanceId,
        ApplicationId applicationId,
        ApplicationDefinitionVersion definitionVersion,
        CompositionVersion compositionVersion,
        IReadOnlyList<CompositionMembership> memberships)
    {
        InstanceId = instanceId;
        ApplicationId = applicationId;
        DefinitionVersion = definitionVersion;
        CompositionVersion = compositionVersion;
        Memberships = memberships;
    }

    public ApplicationInstanceId InstanceId { get; }
    public ApplicationId ApplicationId { get; }
    public ApplicationDefinitionVersion DefinitionVersion { get; }
    public CompositionVersion CompositionVersion { get; }
    public IReadOnlyList<CompositionMembership> Memberships { get; }

    public static InstancePluginComposition Create(
        ApplicationInstanceIdentity instance,
        ApplicationDefinition application,
        CompositionVersion compositionVersion,
        IReadOnlyList<CompositionMembership>? memberships)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(application);
        if (!compositionVersion.IsAssigned)
            throw new ArgumentException("Composition version is required.", nameof(compositionVersion));
        if (application.Id != instance.ApplicationId)
            throw new ArgumentException("The application definition does not match the instance.", nameof(application));

        var copy = IdentityCollections.Copy(memberships, nameof(memberships));
        var ordered = new List<CompositionMembership>(copy.Length);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var membership in copy)
        {
            if (membership is null)
                throw new ArgumentException("Composition membership is required.", nameof(memberships));
            if (!seen.Add(membership.PluginId.Value))
                throw new ArgumentException("A plugin can appear once in a composition.", nameof(memberships));
            ordered.Add(membership);
        }

        ordered.Sort(static (left, right) => string.CompareOrdinal(left.PluginId.Value, right.PluginId.Value));
        EnsureOrigins(instance, application, ordered);
        return new InstancePluginComposition(instance.Id, application.Id, application.Version, compositionVersion, ordered);
    }

    public bool Contains(PluginId pluginId)
    {
        foreach (var membership in Memberships)
        {
            if (membership.PluginId == pluginId)
                return true;
        }

        return false;
    }

    public static void EnsureSameInstance(InstancePluginComposition left, InstancePluginComposition right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.InstanceId != right.InstanceId)
            throw new ArgumentException("A composition cannot be reused for another application instance.");
    }

    private static void EnsureOrigins(
        ApplicationInstanceIdentity instance,
        ApplicationDefinition application,
        List<CompositionMembership> memberships)
    {
        foreach (var reference in application.MandatoryPlugins)
        {
            var membership = Find(memberships, reference.PluginId);
            if (membership is null || membership.Origin != CompositionMembershipOrigin.Mandatory)
                throw new ArgumentException("A mandatory plugin must be present as mandatory membership.");
            if (!reference.VersionRange.IsSatisfiedBy(membership.Version.Value))
                throw new ArgumentException("A mandatory membership version does not satisfy the application range.");
            if (instance.InstanceStatus == ApplicationInstanceStatus.Active
                && membership.OperationalState == PluginOperationalState.Disabled)
                throw new ArgumentException("A mandatory plugin cannot be disabled while the instance is active.");
        }

        foreach (var membership in memberships)
        {
            if (membership.Origin == CompositionMembershipOrigin.Mandatory && !ContainsReference(application.MandatoryPlugins, membership.PluginId))
                throw new ArgumentException("Mandatory membership must come from the application baseline.");
            if (membership.Origin == CompositionMembershipOrigin.Optional)
            {
                var reference = FindReference(application.OptionalPlugins, membership.PluginId);
                if (reference is null)
                    throw new ArgumentException("Optional membership must be an application optional plugin.");
                if (!reference.Value.VersionRange.IsSatisfiedBy(membership.Version.Value))
                    throw new ArgumentException("An optional membership version does not satisfy the application range.");
            }

            if (membership.Origin == CompositionMembershipOrigin.Transitive && ContainsReference(application.MandatoryPlugins, membership.PluginId))
                throw new ArgumentException("A mandatory plugin cannot be recorded as transitive.");
        }
    }

    private static CompositionMembership? Find(List<CompositionMembership> memberships, PluginId pluginId)
    {
        foreach (var membership in memberships)
        {
            if (membership.PluginId == pluginId)
                return membership;
        }

        return null;
    }

    private static bool ContainsReference(IReadOnlyList<PluginReference> references, PluginId pluginId) =>
        FindReference(references, pluginId) is not null;

    private static PluginReference? FindReference(IReadOnlyList<PluginReference> references, PluginId pluginId)
    {
        foreach (var reference in references)
        {
            if (reference.PluginId == pluginId)
                return reference;
        }

        return null;
    }
}

/// <summary>
/// A candidate composition for the same instance. The current composition object is not changed.
/// A candidate version that compares equal, including build metadata, is rejected.
/// </summary>
public sealed class CompositionProposal
{
    private CompositionProposal(
        InstancePluginComposition current,
        InstancePluginComposition candidate,
        IReadOnlyList<DependencyAlternative> alternatives)
    {
        Current = current;
        Candidate = candidate;
        Alternatives = alternatives;
    }

    public InstancePluginComposition Current { get; }
    public InstancePluginComposition Candidate { get; }
    public IReadOnlyList<DependencyAlternative> Alternatives { get; }

    public static CompositionProposal Create(
        InstancePluginComposition current,
        InstancePluginComposition candidate,
        IReadOnlyList<PluginManifest>? manifests,
        IReadOnlyList<DependencyAlternative>? alternatives)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(candidate);
        InstancePluginComposition.EnsureSameInstance(current, candidate);
        if (SemanticVersion.Compare(current.CompositionVersion.Value, candidate.CompositionVersion.Value) == 0)
            throw new ArgumentException("A proposed composition version must differ in semantic precedence.", nameof(candidate));

        var alternativeCopy = IdentityCollections.Copy(alternatives, nameof(alternatives));
        var diagnostics = DependencyAlternativeRules.Evaluate(candidate, manifests, alternativeCopy);
        if (diagnostics.Count > 0)
            throw new ArgumentException(RejectionMessage(diagnostics[0]), nameof(alternatives));

        return new CompositionProposal(current, candidate, alternativeCopy);
    }

    private static string RejectionMessage(DependencyDiagnostic diagnostic) =>
        diagnostic.Code == DependencyDiagnosticCode.MissingReplacement
            ? "A required dependency was removed without an explicit replacement."
            : "The replacement dependency is not valid.";
}

/// <summary>
/// Checks explicit replacements against direct manifest dependencies.
/// It does not search the registry for a substitute and it does not recurse.
/// </summary>
public static class DependencyAlternativeRules
{
    public static IReadOnlyList<DependencyDiagnostic> Evaluate(
        InstancePluginComposition candidate,
        IReadOnlyList<PluginManifest>? manifests,
        IReadOnlyList<DependencyAlternative>? alternatives)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        var manifestCopy = IdentityCollections.Copy(manifests, nameof(manifests));
        var alternativeCopy = IdentityCollections.Copy(alternatives, nameof(alternatives));
        foreach (var manifest in manifestCopy)
        {
            if (manifest is null)
                throw new ArgumentException("Plugin manifest is required.", nameof(manifests));
        }

        var seenAlternatives = new HashSet<string>(StringComparer.Ordinal);
        foreach (var alternative in alternativeCopy)
        {
            if (!alternative.IsAssigned)
                throw new ArgumentException("Alternative dependency is incomplete.", nameof(alternatives));
            if (!seenAlternatives.Add(alternative.DependentPluginId.Value + "|" + alternative.ReplacedPluginId.Value))
                throw new ArgumentException("An alternative can be supplied once for a dependency.", nameof(alternatives));
        }

        var diagnostics = new List<DependencyDiagnostic>();
        foreach (var membership in candidate.Memberships)
        {
            var manifest = FindManifest(manifestCopy, membership.PluginId, membership.Version);
            if (manifest is null)
                throw new ArgumentException("Composition membership requires a registered manifest.", nameof(manifests));

            foreach (var dependency in manifest.Dependencies)
            {
                if (DependencyVersionIsSatisfied(candidate, manifestCopy, dependency))
                    continue;

                var existingMembership = FindMembership(candidate, dependency.PluginId);
                DependencyAlternative? alternative = null;
                foreach (var candidateAlternative in alternativeCopy)
                {
                    if (candidateAlternative.DependentPluginId == membership.PluginId
                        && candidateAlternative.ReplacedPluginId == dependency.PluginId)
                    {
                        alternative = candidateAlternative;
                        break;
                    }
                }

                if (alternative is null)
                {
                    diagnostics.Add(existingMembership is null
                        ? DependencyDiagnostic.MissingReplacement(membership.PluginId, dependency.PluginId)
                        : DependencyDiagnostic.Incompatible(dependency.PluginId, dependency.VersionRange));
                    continue;
                }

                if (!ReplacementIsValid(candidate, manifestCopy, alternative.Value))
                    diagnostics.Add(DependencyDiagnostic.InvalidReplacement(membership.PluginId, alternative.Value.Replacement.PluginId));
            }
        }

        diagnostics.Sort(DependencyDiagnostic.Compare);
        return diagnostics;
    }

    private static bool ReplacementIsValid(
        InstancePluginComposition candidate,
        PluginManifest[] manifests,
        DependencyAlternative alternative)
    {
        CompositionMembership? replacementMembership = null;
        foreach (var membership in candidate.Memberships)
        {
            if (membership.PluginId == alternative.Replacement.PluginId)
            {
                replacementMembership = membership;
                break;
            }
        }

        if (replacementMembership is null)
            return false;
        if (!alternative.Replacement.VersionRange.IsSatisfiedBy(replacementMembership.Version.Value))
            return false;
        return FindManifest(manifests, replacementMembership.PluginId, replacementMembership.Version) is not null;
    }

    private static bool DependencyVersionIsSatisfied(
        InstancePluginComposition candidate,
        PluginManifest[] manifests,
        PluginDependencyDeclaration dependency)
    {
        var existing = FindMembership(candidate, dependency.PluginId);
        if (existing is null)
            return false;
        if (FindManifest(manifests, existing.PluginId, existing.Version) is null)
            return false;
        return dependency.VersionRange.IsSatisfiedBy(existing.Version.Value);
    }

    private static CompositionMembership? FindMembership(InstancePluginComposition candidate, PluginId pluginId)
    {
        foreach (var membership in candidate.Memberships)
        {
            if (membership.PluginId == pluginId)
                return membership;
        }

        return null;
    }

    private static PluginManifest? FindManifest(PluginManifest[] manifests, PluginId pluginId, PluginVersion version)
    {
        foreach (var manifest in manifests)
        {
            if (manifest.Identity.Id == pluginId && manifest.Identity.Version.Value.Equals(version.Value))
                return manifest;
        }

        return null;
    }
}
