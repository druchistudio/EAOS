namespace EAOS.PluginInstallation;

public sealed record PluginInstanceRuntimeResolution(
    string ApplicationInstanceId,
    string PluginId,
    string PluginVersion,
    Guid InstallationId,
    Guid VersionRecordId,
    string TrustedProviderId);

/// <summary>
/// Resolves runtime identity from the durable per-instance active-version binding.
/// It never loads an assembly or resolves a provider from package contents.
/// </summary>
public sealed class PluginInstanceRuntimeResolver(
    IPluginActiveVersionBindingReader bindings,
    IPluginRuntimeActivationGate trustedProviders)
{
    public PluginInstanceRuntimeResolution Resolve(string applicationInstanceId, string pluginId)
    {
        if (string.IsNullOrWhiteSpace(applicationInstanceId))
            throw new ArgumentException("Application instance id is required.", nameof(applicationInstanceId));
        if (string.IsNullOrWhiteSpace(pluginId))
            throw new ArgumentException("Plugin id is required.", nameof(pluginId));

        var binding = bindings.Get(applicationInstanceId.Trim(), pluginId.Trim())
            ?? throw new PluginInstallationException("active-version-binding-not-found",
                "No active plugin version is bound to this application instance.");

        var version = bindings.ResolveCurrentVersion(applicationInstanceId.Trim(), pluginId.Trim())
            ?? throw new PluginInstallationException("active-version-binding-inconsistent",
                "The active plugin version binding does not resolve to a Current version record.");

        if (version.InstallationId != binding.InstallationId
            || version.VersionRecordId != binding.VersionRecordId
            || !string.Equals(version.PluginId, binding.PluginId, StringComparison.Ordinal)
            || !string.Equals(version.Version, binding.PluginVersion, StringComparison.Ordinal))
            throw new PluginInstallationException("active-version-binding-inconsistent",
                "The active plugin version binding and immutable version record disagree.");

        var providerId = trustedProviders.GetTrustedProviderId(version.PluginId, version.Version);
        if (providerId is null || !string.Equals(providerId, version.TrustedProviderId, StringComparison.Ordinal))
            throw new PluginInstallationException("trusted-provider-identity-changed",
                "The active version does not resolve to its exact Host-registered trusted provider.");

        return new PluginInstanceRuntimeResolution(
            binding.ApplicationInstanceId, binding.PluginId, binding.PluginVersion,
            binding.InstallationId, binding.VersionRecordId, providerId);
    }
}
