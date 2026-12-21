namespace EAOS.PluginInstallation;

public enum PluginInstallationStatus
{
    Staged,
    Installed,
    Active,
    Deactivated,
    Failed,
    Revoked
}

public sealed record PluginInstallationRecord(
    Guid InstallationId,
    Guid RegistryReleaseId,
    string PluginId,
    string PluginVersion,
    string ApplicationInstanceId,
    string ApplicationCode,
    string PackageSha256,
    string PackageLocation,
    PluginInstallationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string Actor,
    string? FailureCode = null,
    string? FailureDetail = null);

public sealed record PluginInstallationEvent(
    Guid EventId,
    Guid InstallationId,
    PluginInstallationStatus FromStatus,
    PluginInstallationStatus ToStatus,
    string Actor,
    string Reason,
    DateTimeOffset OccurredAt);

public sealed class PluginInstallationException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public interface IPluginInstallationStore
{
    PluginInstallationRecord? Get(Guid installationId);
    PluginInstallationRecord? Find(string applicationInstanceId, string pluginId);
    PluginInstallationRecord Create(PluginInstallationRecord installation);
    PluginInstallationRecord Transition(Guid installationId, PluginInstallationStatus expected,
        PluginInstallationStatus next, string actor, string reason, string? failureCode = null, string? failureDetail = null);
    IReadOnlyList<PluginInstallationRecord> List(string? applicationInstanceId = null);
    IReadOnlyList<PluginInstallationEvent> GetEvents(Guid installationId);
}

public interface IPluginInstallationArtifactStore
{
    Task<string> StorePackageAsync(string sha256, ReadOnlyMemory<byte> packageBytes, CancellationToken cancellationToken);
    Task<Stream> OpenPackageAsync(string sha256, CancellationToken cancellationToken);
}

public interface IPluginApplicationCompositionReader
{
    Task<bool> IsPluginSelectedAsync(string applicationInstanceId, string applicationCode, string pluginId, string actor, CancellationToken cancellationToken);
    Task<bool> IsDependencySatisfiedAsync(string applicationInstanceId, string dependencyPluginId,
        string versionRange, string actor, CancellationToken cancellationToken);
}

/// <summary>
/// Runtime adapter is implemented only by an explicitly registered, trusted in-process plugin.
/// It must use the existing PluginContributionRegistry and tenant migration pipeline; it must
/// never load assemblies or execute migration code from the staged package.
/// </summary>
public interface IPluginRuntimeActivationGate
{
    bool CanActivate(string pluginId, string version);
    string? GetTrustedProviderId(string pluginId, string version);
    Task ApplyTenantMigrationsAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken);
    Task ActivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken);
    Task DeactivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken);
}

public interface IPluginInstallationClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemPluginInstallationClock : IPluginInstallationClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
