using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.Infrastructure.AppConfiguration;

public sealed class UnconfiguredAppConfigurationStore : IAppConfigurationStore
{
    public Task<AppConfigurationPage> ListAsync(string ownerId, AppConfigurationScopeType? scopeType, AppConfigurationStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
        => throw NotConfigured();

    public Task<AppConfigurationRecord?> FindAsync(string ownerId, Guid id, CancellationToken cancellationToken)
        => throw NotConfigured();

    public Task<StoreResult> CreateAsync(AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken)
        => throw NotConfigured();

    public Task<StoreResult> UpdateAsync(Guid id, byte[] expectedRowVersion, AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken)
        => throw NotConfigured();

    public Task<StoreResult> DeprecateAsync(Guid id, byte[] expectedRowVersion, ActorMetadata actor, CancellationToken cancellationToken)
        => throw NotConfigured();

    private static InvalidOperationException NotConfigured()
        => new("SaaSManagementDB is not configured.");
}
