using EAOS.PluginInstallation;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Bridges package installation to existing Host-owned composition, migration and ModuleLifecycle
/// services. It never loads assemblies from the package artifact store.
/// </summary>
public sealed class OnboardingPluginInstallationBridge(OnboardingService onboarding)
    : IPluginApplicationCompositionReader, IPluginRuntimeActivationGate
{
    public Task<bool> IsPluginSelectedAsync(string applicationInstanceId, string applicationCode,
        string pluginId, string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(onboarding.IsPluginSelectedForInstallation(
            actor, ManagementAuthorization.Permission, applicationInstanceId, applicationCode, pluginId));
    }

    public Task<bool> IsDependencySatisfiedAsync(string applicationInstanceId, string dependencyPluginId,
        string versionRange, string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // The Host's ModuleDependencyResolver performs the authoritative semantic-version
        // dependency check again immediately before lifecycle activation. Staging checks that
        // the dependency is selected in the same explicit application composition.
        return Task.FromResult(onboarding.IsDependencySelectedForInstallation(
            actor, ManagementAuthorization.Permission, applicationInstanceId, dependencyPluginId));
    }

    public bool CanActivate(string pluginId, string version) =>
        onboarding.HasTrustedPluginRuntimeProvider(pluginId, version);

    public Task ApplyTenantMigrationsAsync(string applicationInstanceId, string pluginId, string version,
        string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        if (!string.Equals(detail.Plugins.FirstOrDefault(x => x.Id == pluginId)?.Version, version, StringComparison.Ordinal))
            throw new PluginInstallationException("runtime-version-mismatch", "The registered Host plugin version does not match the staged package version.");
        onboarding.ApplySelectedPluginMigrationsFromSmp(actor, ManagementAuthorization.Permission,
            applicationInstanceId, detail.Summary.ApplicationCode, pluginId);
        return Task.CompletedTask;
    }

    public Task ActivateAsync(string applicationInstanceId, string pluginId, string version,
        string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        if (!string.Equals(detail.Plugins.FirstOrDefault(x => x.Id == pluginId)?.Version, version, StringComparison.Ordinal))
            throw new PluginInstallationException("runtime-version-mismatch", "The registered Host plugin version does not match the staged package version.");
        onboarding.ActivateSelectedPluginFromSmp(actor, ManagementAuthorization.Permission,
            applicationInstanceId, detail.Summary.ApplicationCode, pluginId);
        return Task.CompletedTask;
    }

    public Task DeactivateAsync(string applicationInstanceId, string pluginId, string version,
        string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        if (!string.Equals(detail.Plugins.FirstOrDefault(x => x.Id == pluginId)?.Version, version, StringComparison.Ordinal))
            throw new PluginInstallationException("runtime-version-mismatch", "The registered Host plugin version does not match the staged package version.");
        onboarding.DeactivateSelectedPluginFromSmp(actor, ManagementAuthorization.Permission,
            applicationInstanceId, detail.Summary.ApplicationCode, pluginId);
        return Task.CompletedTask;
    }
}
