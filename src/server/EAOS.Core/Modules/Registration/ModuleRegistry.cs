using System.Diagnostics.CodeAnalysis;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;

namespace EAOS.ModulePlatform.Registration;

/// <summary>
/// Explicit registration of validated module manifests.
/// Callers pass manifests constructed by <see cref="ModuleManifest.Create"/>.
/// This type does not scan assemblies, load executables, read a browser request,
/// persist registrations, resolve dependencies, activate a module, or change lifecycle.
/// A rejected call leaves the previously accepted manifests in place.
/// Duplicate identity uses <see cref="ModuleManifestRules"/>, which ignores build metadata
/// when semantic precedence is equal. A different precedence version of the same module id
/// remains a separate registration and does not replace the earlier one.
/// The same module id keeps one publisher, category, and database schema boundary.
/// </summary>
public sealed class ModuleRegistry
{
    private readonly List<ModuleManifest> _manifests = [];

    public int Count => _manifests.Count;

    /// <summary>Accepted manifests in the order <see cref="Register"/> accepted them.</summary>
    public IReadOnlyList<ModuleManifest> Manifests => _manifests.ToArray();

    public ModuleManifest Register(ModuleManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var combined = new ModuleManifest[_manifests.Count + 1];
        _manifests.CopyTo(combined);
        combined[^1] = manifest;
        ModuleManifestRules.EnsureDistinctDeclarations(combined);

        _manifests.Add(manifest);
        return manifest;
    }

    /// <summary>Accepted versions of one module id, in registration order. An unknown id returns an empty list.</summary>
    public IReadOnlyList<ModuleManifest> Find(ModuleId moduleId)
    {
        if (!moduleId.IsAssigned)
            throw new ArgumentException("Module id is required.", nameof(moduleId));

        var matches = new List<ModuleManifest>();
        foreach (var manifest in _manifests)
        {
            if (manifest.Id == moduleId)
                matches.Add(manifest);
        }

        return matches;
    }

    /// <summary>
    /// Finds one accepted manifest by module id and semantic precedence.
    /// Build metadata does not select a different registration.
    /// </summary>
    public bool TryGet(ModuleId moduleId, ModuleVersion version, [NotNullWhen(true)] out ModuleManifest? manifest)
    {
        if (!moduleId.IsAssigned)
            throw new ArgumentException("Module id is required.", nameof(moduleId));
        if (!version.IsAssigned)
            throw new ArgumentException("Module version is required.", nameof(version));

        foreach (var candidate in _manifests)
        {
            if (candidate.Id == moduleId && SemanticVersion.Compare(candidate.Version.Value, version.Value) == 0)
            {
                manifest = candidate;
                return true;
            }
        }

        manifest = null;
        return false;
    }
}
