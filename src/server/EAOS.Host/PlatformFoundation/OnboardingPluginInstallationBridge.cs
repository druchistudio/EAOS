using EAOS.PluginInstallation;
using EAOS.Contracts.Identity;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Bridges package installation to Host-owned composition and lifecycle services.
/// Runtime identity is always checked against the durable application-instance version binding.
/// Package contents are never loaded as executable providers.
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
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        var dependency = detail.Plugins.FirstOrDefault(x => x.Id == dependencyPluginId && x.Selected);
        if (dependency is null) return Task.FromResult(false);
        try
        {
            var activeVersion = onboarding.ResolvePluginVersionForInstance(applicationInstanceId, dependencyPluginId);
            return Task.FromResult(SemanticVersionRange.Parse(versionRange)
                .IsSatisfiedBy(SemanticVersion.Parse(activeVersion)));
        }
        catch (ArgumentException)
        {
            return Task.FromResult(false);
        }
    }

    public bool CanActivate(string pluginId, string version) =>
        GetTrustedProviderId(pluginId, version) is not null;

    public string? GetTrustedProviderId(string pluginId, string version)
    {
        if (!onboarding.HasTrustedPluginRuntimeProvider(pluginId, version)
            || !PluginContributionRegistry.TryGetRuntimeSource(pluginId, version, out var runtime)
            || !PluginContributionRegistry.TryGetMigrationSource(pluginId, version, out var migration))
            return null;
        return runtime.GetType().FullName + ";" + migration.GetType().FullName;
    }

    public Task ApplyTenantMigrationsAsync(string applicationInstanceId, string pluginId, string version,
        string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        EnsureBoundVersion(applicationInstanceId, pluginId, version);
        onboarding.ApplySelectedPluginMigrationsFromSmp(actor, ManagementAuthorization.Permission,
            applicationInstanceId, detail.Summary.ApplicationCode, pluginId);
        return Task.CompletedTask;
    }

    public Task ActivateAsync(string applicationInstanceId, string pluginId, string version,
        string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        EnsureBoundVersion(applicationInstanceId, pluginId, version);
        onboarding.ActivateSelectedPluginFromSmp(actor, ManagementAuthorization.Permission,
            applicationInstanceId, detail.Summary.ApplicationCode, pluginId);
        return Task.CompletedTask;
    }

    public Task DeactivateAsync(string applicationInstanceId, string pluginId, string version,
        string actor, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var detail = onboarding.ManagementInstance(actor, ManagementAuthorization.Permission, applicationInstanceId);
        EnsureBoundVersion(applicationInstanceId, pluginId, version);
        onboarding.DeactivateSelectedPluginFromSmp(actor, ManagementAuthorization.Permission,
            applicationInstanceId, detail.Summary.ApplicationCode, pluginId);
        return Task.CompletedTask;
    }

    private void EnsureBoundVersion(string applicationInstanceId, string pluginId, string requestedVersion)
    {
        var activeVersion = onboarding.ResolvePluginVersionForInstance(applicationInstanceId, pluginId);
        if (!string.Equals(activeVersion, requestedVersion, StringComparison.Ordinal))
            throw new PluginInstallationException("runtime-version-mismatch",
                "The requested plugin version does not match the active application-instance binding.");
    }
}
