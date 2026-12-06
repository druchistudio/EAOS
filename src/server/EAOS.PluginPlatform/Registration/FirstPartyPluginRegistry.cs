using System.Diagnostics.CodeAnalysis;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Plugins;

namespace EAOS.PluginPlatform.Registration;

/// <summary>
/// Explicit first-party plugin registration.
/// Callers pass manifests constructed in code. This type does not scan assemblies,
/// load executables, read a browser request, persist registrations, or resolve dependencies.
/// A rejected call leaves the previously accepted manifests in place.
/// Duplicate identity uses <see cref="PluginManifestRules"/>, which ignores build metadata
/// when semantic precedence is equal. A different precedence version of the same plugin id
/// remains a separate registration and does not replace the earlier one.
/// </summary>
public sealed class FirstPartyPluginRegistry
{
    private readonly List<PluginManifest> _manifests = [];

    public int Count => _manifests.Count;

    /// <summary>Accepted manifests in the order <see cref="Register"/> accepted them.</summary>
    public IReadOnlyList<PluginManifest> Manifests => _manifests.ToArray();

    public PluginManifest Register(PluginManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var combined = new PluginManifest[_manifests.Count + 1];
        _manifests.CopyTo(combined);
        combined[^1] = manifest;
        PluginManifestRules.EnsureDistinctDeclarations(combined);

        _manifests.Add(manifest);
        return manifest;
    }

    public IReadOnlyList<PluginManifest> Find(PluginId pluginId)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Plugin id is required.", nameof(pluginId));

        var matches = new List<PluginManifest>();
        foreach (var manifest in _manifests)
        {
            if (manifest.Identity.Id == pluginId)
                matches.Add(manifest);
        }

        return matches;
    }

    /// <summary>
    /// Finds one accepted manifest by plugin id and semantic precedence.
    /// Build metadata does not select a different registration.
    /// </summary>
    public bool TryGet(PluginId pluginId, PluginVersion version, [NotNullWhen(true)] out PluginManifest? manifest)
    {
        if (!pluginId.IsAssigned)
            throw new ArgumentException("Plugin id is required.", nameof(pluginId));
        if (!version.IsAssigned)
            throw new ArgumentException("Plugin version is required.", nameof(version));

        foreach (var candidate in _manifests)
        {
            if (candidate.Identity.Id == pluginId
                && SemanticVersion.Compare(candidate.Identity.Version.Value, version.Value) == 0)
            {
                manifest = candidate;
                return true;
            }
        }

        manifest = null;
        return false;
    }
}
