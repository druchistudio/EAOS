using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Registration;

namespace EAOS.ModulePlatform.Resolution;

/// <summary>
/// Resolves module dependencies against manifests already accepted by <see cref="ModuleRegistry"/>.
/// The highest registered version that satisfies every range is tried first. A lower version is used
/// only when a higher version cannot complete a valid graph.
/// Resolution does not register, install, activate, deactivate, or charge a module.
/// An additional priced dependency is reported as pending customer approval and is not authorized.
/// </summary>
public static class ModuleDependencyResolver
{
    private const int MaxSteps = 10000;

    public static ModuleResolutionResult Resolve(
        ModuleRegistry registry,
        IReadOnlyList<ModuleId>? mandatoryBaseline,
        IReadOnlyList<ModuleId>? alreadySelected)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(mandatoryBaseline);
        ArgumentNullException.ThrowIfNull(alreadySelected);
        return new Solver(registry.Manifests, mandatoryBaseline, alreadySelected).Resolve();
    }

    private sealed class Solver
    {
        private readonly Dictionary<string, List<ModuleManifest>> _versions = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ModuleId> _ids = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ModuleMembership> _explicit = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<SemanticVersionRange>> _constraints = new(StringComparer.Ordinal);
        private readonly Dictionary<string, ModuleManifest> _assignment = new(StringComparer.Ordinal);
        private int _steps;

        public Solver(
            IReadOnlyList<ModuleManifest> manifests,
            IReadOnlyList<ModuleId> mandatoryBaseline,
            IReadOnlyList<ModuleId> alreadySelected)
        {
            foreach (var manifest in manifests)
            {
                var key = manifest.Id.Value;
                if (!_versions.TryGetValue(key, out var versions))
                {
                    versions = [];
                    _versions[key] = versions;
                    _ids[key] = manifest.Id;
                }

                versions.Add(manifest);
            }

            foreach (var versions in _versions.Values)
                versions.Sort(static (left, right) => SemanticVersion.Compare(right.Version.Value, left.Version.Value));

            AddRoots(mandatoryBaseline, ModuleMembership.MandatoryBaseline, "mandatoryBaseline");
            AddRoots(alreadySelected, ModuleMembership.AlreadySelected, "alreadySelected");
        }

        public ModuleResolutionResult Resolve()
        {
            if (_constraints.Count == 0)
            {
                return new ModuleResolutionResult(
                    ModuleResolutionStatus.Resolved,
                    [],
                    [],
                    [],
                    [],
                    []);
            }

            var outcome = Search();
            if (!outcome.IsSuccess)
                return ModuleResolutionResult.Failed(outcome.Diagnostic!);
            return Build();
        }

        private void AddRoots(IReadOnlyList<ModuleId> moduleIds, ModuleMembership membership, string role)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var moduleId in moduleIds)
            {
                if (!moduleId.IsAssigned)
                    throw new ArgumentException("Module id is required.", role);
                if (!seen.Add(moduleId.Value))
                    throw new ArgumentException("A module can be supplied once.", role);

                _ids[moduleId.Value] = moduleId;
                if (_explicit.ContainsKey(moduleId.Value))
                    continue;

                _explicit[moduleId.Value] = membership;
                _constraints[moduleId.Value] = [];
            }
        }

        private Outcome Search()
        {
            if (++_steps > MaxSteps)
            {
                var key = _constraints.Keys.OrderBy(static item => item, StringComparer.Ordinal).First();
                return Outcome.Failed(Diagnostic(
                    ModuleResolutionDiagnosticCode.Conflict,
                    _ids[key],
                    [],
                    [],
                    "Dependency resolution did not finish within the search limit."));
            }

            var pending = _constraints.Keys
                .Where(id => !_assignment.ContainsKey(id))
                .OrderBy(static id => id, StringComparer.Ordinal)
                .ToList();
            if (pending.Count == 0)
            {
                if (TryFindCycle(out var path))
                {
                    return Outcome.Failed(Diagnostic(
                        ModuleResolutionDiagnosticCode.Cycle,
                        path[0],
                        path,
                        [],
                        "Circular dependency: " + string.Join(" -> ", path.Select(static moduleId => moduleId.Value)) + "."));
                }

                return Outcome.Success();
            }

            var id = pending[0];
            var ranges = _constraints[id];
            var candidates = Candidates(id, ranges);
            if (candidates.Count == 0)
                return Outcome.Failed(Diagnose(id, ranges));

            Outcome? firstFailure = null;
            foreach (var candidate in candidates)
            {
                _assignment[id] = candidate;
                var undo = new List<Undo>();
                if (!PushDependencies(candidate, undo, out var pushFailure))
                {
                    Pop(undo);
                    _assignment.Remove(id);
                    firstFailure ??= Outcome.Failed(pushFailure!);
                    continue;
                }

                var outcome = Search();
                if (outcome.IsSuccess)
                    return outcome;

                Pop(undo);
                _assignment.Remove(id);
                firstFailure ??= outcome;
            }

            return firstFailure!;
        }

        private bool PushDependencies(ModuleManifest manifest, List<Undo> undo, out ModuleResolutionDiagnostic? failure)
        {
            failure = null;
            foreach (var dependency in manifest.Dependencies.OrderBy(static item => item.ModuleId.Value, StringComparer.Ordinal))
            {
                var key = dependency.ModuleId.Value;
                _ids[key] = dependency.ModuleId;
                var created = !_constraints.ContainsKey(key);
                if (created)
                    _constraints[key] = [];
                _constraints[key].Add(dependency.VersionRange);
                undo.Add(new Undo(key, created));

                if (_assignment.TryGetValue(key, out var assigned)
                    && !dependency.VersionRange.IsSatisfiedBy(assigned.Version.Value))
                {
                    failure = Diagnose(key, _constraints[key]);
                    return false;
                }
            }

            return true;
        }

        private void Pop(List<Undo> undo)
        {
            for (var i = undo.Count - 1; i >= 0; i--)
            {
                if (undo[i].RemoveKey)
                    _constraints.Remove(undo[i].Key);
                else
                    _constraints[undo[i].Key].RemoveAt(_constraints[undo[i].Key].Count - 1);
            }
        }

        private List<ModuleManifest> Candidates(string id, List<SemanticVersionRange> ranges)
        {
            if (!_versions.TryGetValue(id, out var manifests))
                return [];

            var matches = new List<ModuleManifest>();
            foreach (var manifest in manifests)
            {
                if (Satisfies(manifest, ranges))
                    matches.Add(manifest);
            }

            return matches;
        }

        private static bool Satisfies(ModuleManifest manifest, List<SemanticVersionRange> ranges)
        {
            foreach (var range in ranges)
            {
                if (!range.IsSatisfiedBy(manifest.Version.Value))
                    return false;
            }

            return true;
        }

        private ModuleResolutionDiagnostic Diagnose(string id, List<SemanticVersionRange> ranges)
        {
            var moduleId = _ids[id];
            if (!_versions.TryGetValue(id, out var manifests) || manifests.Count == 0)
            {
                return Diagnostic(
                    ModuleResolutionDiagnosticCode.Missing,
                    moduleId,
                    [],
                    [],
                    $"Module '{moduleId.Value}' is not registered.");
            }

            var unmatched = new List<string>();
            foreach (var range in ranges)
            {
                var satisfied = false;
                foreach (var manifest in manifests)
                {
                    if (range.IsSatisfiedBy(manifest.Version.Value))
                    {
                        satisfied = true;
                        break;
                    }
                }

                if (!satisfied)
                    unmatched.Add(range.DeclaredText);
            }

            unmatched.Sort(StringComparer.Ordinal);
            if (unmatched.Count > 0)
            {
                return Diagnostic(
                    ModuleResolutionDiagnosticCode.Incompatible,
                    moduleId,
                    [],
                    unmatched,
                    $"Module '{moduleId.Value}' has no registered version that satisfies {string.Join(", ", unmatched)}.");
            }

            var declared = ranges.Select(static range => range.DeclaredText).Distinct(StringComparer.Ordinal).OrderBy(static text => text, StringComparer.Ordinal).ToList();
            return Diagnostic(
                ModuleResolutionDiagnosticCode.Conflict,
                moduleId,
                [],
                declared,
                $"Module '{moduleId.Value}' has no registered version that satisfies every required range: {string.Join(", ", declared)}.");
        }

        private bool TryFindCycle(out List<ModuleId> path)
        {
            var color = new Dictionary<string, int>(StringComparer.Ordinal);
            var stack = new List<string>();
            foreach (var id in _assignment.Keys.OrderBy(static key => key, StringComparer.Ordinal))
            {
                if (color.GetValueOrDefault(id) == 0 && Visit(id, color, stack, out path))
                    return true;
            }

            path = [];
            return false;
        }

        private bool Visit(string id, Dictionary<string, int> color, List<string> stack, out List<ModuleId> path)
        {
            color[id] = 1;
            stack.Add(id);
            foreach (var dependency in DependenciesOf(id))
            {
                var key = dependency.ModuleId.Value;
                if (!_assignment.ContainsKey(key))
                    continue;
                var state = color.GetValueOrDefault(key);
                if (state == 1)
                {
                    var start = stack.IndexOf(key);
                    path = stack.Skip(start).Select(moduleId => _ids[moduleId]).ToList();
                    path.Add(_ids[key]);
                    return true;
                }

                if (state == 0 && Visit(key, color, stack, out path))
                    return true;
            }

            stack.RemoveAt(stack.Count - 1);
            color[id] = 2;
            path = [];
            return false;
        }

        private ModuleResolutionResult Build()
        {
            var paths = DependencyPaths();
            var authorized = new HashSet<string>(StringComparer.Ordinal);
            var pending = new HashSet<string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            foreach (var id in _explicit.Keys.OrderBy(static key => key, StringComparer.Ordinal))
            {
                authorized.Add(id);
                queue.Enqueue(id);
            }

            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                foreach (var dependency in DependenciesOf(id))
                {
                    var key = dependency.ModuleId.Value;
                    if (authorized.Contains(key) || pending.Contains(key))
                        continue;
                    if (!_explicit.ContainsKey(key) && _assignment[key].License.RequiresCustomerApproval)
                    {
                        pending.Add(key);
                        continue;
                    }

                    authorized.Add(key);
                    queue.Enqueue(key);
                }
            }

            var blocked = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in _assignment.Keys)
            {
                if (authorized.Contains(id) || pending.Contains(id))
                    continue;
                if (_assignment[id].License.RequiresCustomerApproval)
                    pending.Add(id);
                else
                    blocked.Add(id);
            }

            var modules = new List<ResolvedModule>();
            foreach (var id in _assignment.Keys.OrderBy(static key => key, StringComparer.Ordinal))
            {
                var manifest = _assignment[id];
                var authorization = authorized.Contains(id)
                    ? ModuleAuthorization.Authorized
                    : pending.Contains(id)
                        ? ModuleAuthorization.PendingCustomerApproval
                        : ModuleAuthorization.BlockedByPendingApproval;
                modules.Add(new ResolvedModule(
                    manifest.Id,
                    manifest.Version,
                    _explicit.TryGetValue(id, out var membership) ? membership : ModuleMembership.OptionalDependency,
                    authorization,
                    manifest.License.RequiresCustomerApproval,
                    manifest.License.PriceAmount,
                    manifest.License.CurrencyCode,
                    RequiredEntitlements(manifest),
                    paths[id]));
            }

            var pendingApprovals = new List<ModulePendingApproval>();
            foreach (var module in modules)
            {
                if (module.Authorization != ModuleAuthorization.PendingCustomerApproval)
                    continue;
                pendingApprovals.Add(new ModulePendingApproval(
                    module.Id,
                    module.Version,
                    module.PriceAmount ?? 0m,
                    module.CurrencyCode ?? "",
                    module.RequiredEntitlementIds,
                    module.DependencyPath));
            }

            var order = InstallationOrder(authorized);
            if (order.Count != authorized.Count)
            {
                if (TryFindCycle(out var path))
                {
                    return ModuleResolutionResult.Failed(Diagnostic(
                        ModuleResolutionDiagnosticCode.Cycle,
                        path[0],
                        path,
                        [],
                        "Circular dependency: " + string.Join(" -> ", path.Select(static moduleId => moduleId.Value)) + "."));
                }

                return ModuleResolutionResult.Failed(Diagnostic(
                    ModuleResolutionDiagnosticCode.Conflict,
                    modules[0].Id,
                    [],
                    [],
                    "Installation order is incomplete."));
            }

            var status = pending.Count > 0
                ? ModuleResolutionStatus.PendingApproval
                : ModuleResolutionStatus.Resolved;
            return new ModuleResolutionResult(
                status,
                modules,
                order,
                Edges(),
                pendingApprovals,
                []);
        }

        private Dictionary<string, IReadOnlyList<ModuleId>> DependencyPaths()
        {
            var parent = new Dictionary<string, string>(StringComparer.Ordinal);
            var queue = new Queue<string>();
            foreach (var id in _explicit.Keys.OrderBy(static key => key, StringComparer.Ordinal))
            {
                parent[id] = id;
                queue.Enqueue(id);
            }

            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                foreach (var dependency in DependenciesOf(id))
                {
                    var key = dependency.ModuleId.Value;
                    if (parent.ContainsKey(key))
                        continue;
                    parent[key] = id;
                    queue.Enqueue(key);
                }
            }

            var paths = new Dictionary<string, IReadOnlyList<ModuleId>>(StringComparer.Ordinal);
            foreach (var id in _assignment.Keys)
                paths[id] = PathFor(id, parent);
            return paths;
        }

        private IReadOnlyList<ModuleId> PathFor(string id, Dictionary<string, string> parent)
        {
            var chain = new List<ModuleId>();
            var current = id;
            var guard = 0;
            while (true)
            {
                chain.Add(_ids[current]);
                if (!parent.TryGetValue(current, out var previous) || previous == current)
                    break;
                current = previous;
                if (++guard > _assignment.Count)
                    break;
            }

            chain.Reverse();
            return chain;
        }

        private IReadOnlyList<ModuleId> InstallationOrder(HashSet<string> authorized)
        {
            var indegree = new Dictionary<string, int>(StringComparer.Ordinal);
            var dependents = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var id in authorized)
            {
                indegree[id] = 0;
                dependents[id] = [];
            }

            foreach (var id in authorized)
            {
                foreach (var dependency in DependenciesOf(id))
                {
                    var key = dependency.ModuleId.Value;
                    if (!authorized.Contains(key))
                        continue;
                    indegree[id]++;
                    dependents[key].Add(id);
                }
            }

            var ready = new SortedSet<string>(authorized.Where(id => indegree[id] == 0), StringComparer.Ordinal);
            var order = new List<ModuleId>();
            while (ready.Count > 0)
            {
                var id = ready.Min!;
                ready.Remove(id);
                order.Add(_ids[id]);
                foreach (var dependent in dependents[id])
                {
                    indegree[dependent]--;
                    if (indegree[dependent] == 0)
                        ready.Add(dependent);
                }
            }

            return order;
        }

        private IReadOnlyList<ModuleDependencyEdge> Edges()
        {
            var edges = new List<ModuleDependencyEdge>();
            foreach (var id in _assignment.Keys.OrderBy(static key => key, StringComparer.Ordinal))
            {
                foreach (var dependency in DependenciesOf(id))
                {
                    var selected = _assignment[dependency.ModuleId.Value];
                    edges.Add(new ModuleDependencyEdge(
                        _ids[id],
                        dependency.ModuleId,
                        dependency.VersionRange.DeclaredText,
                        selected.Version));
                }
            }

            return edges;
        }

        private IEnumerable<ModuleDependencyDeclaration> DependenciesOf(string id) =>
            _assignment[id].Dependencies.OrderBy(static dependency => dependency.ModuleId.Value, StringComparer.Ordinal);

        private static IReadOnlyList<string> RequiredEntitlements(ModuleManifest manifest)
        {
            var ids = new List<string>();
            foreach (var entitlement in manifest.Entitlements)
            {
                if (entitlement.Role == EntitlementRole.Requires)
                    ids.Add(entitlement.EntitlementId);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        private ModuleResolutionDiagnostic Diagnostic(
            ModuleResolutionDiagnosticCode code,
            ModuleId moduleId,
            IReadOnlyList<ModuleId> path,
            IReadOnlyList<string> ranges,
            string message) =>
            new(code, moduleId, path, ranges, message);

        private readonly record struct Undo(string Key, bool RemoveKey);
    }

    private sealed class Outcome
    {
        private Outcome(ModuleResolutionDiagnostic? diagnostic) => Diagnostic = diagnostic;

        public bool IsSuccess => Diagnostic is null;
        public ModuleResolutionDiagnostic? Diagnostic { get; }

        public static Outcome Success() => new(null);
        public static Outcome Failed(ModuleResolutionDiagnostic diagnostic) => new(diagnostic);
    }
}
