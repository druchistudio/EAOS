using EAOS.Contracts.AppConfiguration;

namespace EAOS.SaaSManagement.AppConfiguration;

public sealed class PlatformExecutionContext
{
    public PlatformExecutionContext(string actorId, string platformOwnerId)
    {
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(actorId) || !DevelopmentIdentityPolicy.IsStableIdentifier(platformOwnerId))
            throw new InvalidOperationException("Platform execution context identifiers are not valid.");
        ActorId = actorId;
        PlatformOwnerId = platformOwnerId;
    }

    public string ActorId { get; }
    public string PlatformOwnerId { get; }
}

public interface IPlatformExecutionContextAccessor
{
    PlatformExecutionContext? Current { get; }
}

public sealed class DevelopmentPlatformExecutionContextAccessor : IPlatformExecutionContextAccessor
{
    public DevelopmentPlatformExecutionContextAccessor(PlatformExecutionContext current) => Current = current;
    public PlatformExecutionContext? Current { get; }
}

public sealed class UnauthenticatedPlatformExecutionContextAccessor : IPlatformExecutionContextAccessor
{
    public PlatformExecutionContext? Current => null;
}

public sealed class AppConfigurationRecord
{
    public required Guid Id { get; init; }
    public required AppConfigurationOwnerType OwnerType { get; init; }
    public required string OwnerId { get; init; }
    public required AppConfigurationScopeType ScopeType { get; init; }
    public string? ScopeId { get; init; }
    public required string Key { get; init; }
    public required AppConfigurationValueType ValueType { get; init; }
    public string? CanonicalValue { get; init; }
    public string? SecretReference { get; init; }
    public required int SchemaVersion { get; init; }
    public required AppConfigurationStatus Status { get; init; }
    public required byte[] RowVersion { get; init; }
    public required string Label { get; init; }
    public string? Description { get; init; }
    public string? Category { get; init; }
    public required DateTimeOffset UpdatedAtUtc { get; init; }
}

public sealed class AppConfigurationWrite
{
    public required AppConfigurationScopeType ScopeType { get; init; }
    public string? ScopeId { get; init; }
    public required string Key { get; init; }
    public required AppConfigurationValueType ValueType { get; init; }
    public string? CanonicalValue { get; init; }
    public string? SecretReference { get; init; }
    public required int SchemaVersion { get; init; }
    public required string Label { get; init; }
    public string? Description { get; init; }
    public string? Category { get; init; }
}

public sealed record ActorMetadata(string ActorId, string OwnerId, string CorrelationId, string TraceId);

public abstract record StoreResult
{
    private StoreResult() { }
    public sealed record Saved(AppConfigurationRecord Record) : StoreResult;
    public sealed record Missing : StoreResult;
    public sealed record DuplicateKey : StoreResult;
    public sealed record Stale : StoreResult;
    public sealed record NotActive : StoreResult;
}

public sealed class AppConfigurationPage
{
    public required IReadOnlyList<AppConfigurationRecord> Items { get; init; }
    public required int TotalCount { get; init; }
}

public sealed class DevelopmentIdentityOptions
{
    public const string SectionName = "DevelopmentIdentity";
    public bool Enabled { get; set; }
    public string ActorId { get; set; } = "";
    public string PlatformOwnerId { get; set; } = "";
}

public interface IRequestCorrelationContext
{
    string CorrelationId { get; }
    string TraceId { get; }
}

public sealed class MissingRequestCorrelationContext : IRequestCorrelationContext
{
    public string CorrelationId => "unspecified";
    public string TraceId => "unspecified";
}

public static class DevelopmentIdentityRegistration
{
    public static IPlatformExecutionContextAccessor CreateAccessor(bool isDevelopmentEnvironment, DevelopmentIdentityOptions options)
    {
        DevelopmentIdentityPolicy.EnsureSafe(isDevelopmentEnvironment, options.Enabled);
        if (!options.Enabled)
            return new UnauthenticatedPlatformExecutionContextAccessor();
        if (!DevelopmentIdentityPolicy.IsStableIdentifier(options.ActorId) || !DevelopmentIdentityPolicy.IsStableIdentifier(options.PlatformOwnerId))
            throw new InvalidOperationException("Development identity ActorId and PlatformOwnerId must be stable server-configured identifiers.");
        return new DevelopmentPlatformExecutionContextAccessor(new PlatformExecutionContext(options.ActorId, options.PlatformOwnerId));
    }
}

public interface IAppConfigurationStore
{
    Task<AppConfigurationPage> ListAsync(string ownerId, AppConfigurationScopeType? scopeType, AppConfigurationStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken);
    Task<AppConfigurationRecord?> FindAsync(string ownerId, Guid id, CancellationToken cancellationToken);
    Task<StoreResult> CreateAsync(AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken);
    Task<StoreResult> UpdateAsync(Guid id, byte[] expectedRowVersion, AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken);
    Task<StoreResult> DeprecateAsync(Guid id, byte[] expectedRowVersion, ActorMetadata actor, CancellationToken cancellationToken);
}

public abstract record AppConfigurationOutcome
{
    private AppConfigurationOutcome() { }
    public sealed record Success(AppConfigurationResponse Response) : AppConfigurationOutcome;
    public sealed record ListSuccess(AppConfigurationListResponse Response) : AppConfigurationOutcome;
    public sealed record NotFound : AppConfigurationOutcome;
    public sealed record ValidationFailed(IReadOnlyList<FieldError> Errors) : AppConfigurationOutcome;
    public sealed record KeyConflict : AppConfigurationOutcome;
    public sealed record StaleVersion : AppConfigurationOutcome;
    public sealed record AlreadyDeprecated : AppConfigurationOutcome;
    public sealed record FeatureDisabled(string Detail) : AppConfigurationOutcome;
    public sealed record Unauthenticated : AppConfigurationOutcome;
    public sealed record PreconditionRequired : AppConfigurationOutcome;
    public sealed record InvalidPrecondition : AppConfigurationOutcome;
}
