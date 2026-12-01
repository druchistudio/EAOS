using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using Microsoft.Extensions.Logging;

namespace EAOS.SaaSManagement.AppConfiguration;

public sealed class AppConfigurationService
{
    private readonly IAppConfigurationStore _store;
    private readonly IPlatformExecutionContextAccessor _identity;
    private readonly IRequestCorrelationContext _correlation;
    private readonly ILogger<AppConfigurationService> _logger;

    public AppConfigurationService(IAppConfigurationStore store, IPlatformExecutionContextAccessor identity, IRequestCorrelationContext correlation, ILogger<AppConfigurationService> logger)
    {
        _store = store;
        _identity = identity;
        _correlation = correlation;
        _logger = logger;
    }

    public async Task<AppConfigurationOutcome> ListAsync(string? ownerType, string? scopeType, string? status, string? search, int? page, int? pageSize, CancellationToken cancellationToken)
    {
        if (Current() is null)
            return new AppConfigurationOutcome.Unauthenticated();
        if (RejectOwner(ownerType) is { } rejected)
            return rejected;

        var errors = new List<FieldError>();
        AppConfigurationScopeType? parsedScope = null;
        if (!string.IsNullOrEmpty(scopeType))
        {
            if (!Enum.TryParse<AppConfigurationScopeType>(scopeType, ignoreCase: false, out var scope) || !Enum.IsDefined(scope))
                errors.Add(new FieldError("scopeType", "UNSUPPORTED_VALUE", "scopeType is not a supported value."));
            else
                parsedScope = scope;
        }

        AppConfigurationStatus? parsedStatus = null;
        if (!string.IsNullOrEmpty(status) && !string.Equals(status, "All", StringComparison.Ordinal))
        {
            if (!Enum.TryParse<AppConfigurationStatus>(status, ignoreCase: false, out var parsed) || !Enum.IsDefined(parsed))
                errors.Add(new FieldError("status", "UNSUPPORTED_VALUE", "status is not a supported value."));
            else
                parsedStatus = parsed;
        }

        var resolvedPage = page ?? 1;
        var resolvedPageSize = pageSize ?? AppConfigurationLimits.DefaultPageSize;
        if (page is < 1)
            errors.Add(new FieldError("page", "PAGE_INVALID", "page must be 1 or greater."));
        if (pageSize is < 1 or > AppConfigurationLimits.MaxPageSize)
            errors.Add(new FieldError("pageSize", "PAGE_SIZE_INVALID", "pageSize must be between 1 and 100."));
        if (search is not null && search.Trim().Length > AppConfigurationLimits.SearchMaxLength)
            errors.Add(new FieldError("search", "SEARCH_TOO_LONG", "search must be 100 characters or fewer."));
        if (errors.Count > 0)
            return new AppConfigurationOutcome.ValidationFailed(errors);

        var result = await _store.ListAsync(Current()!.PlatformOwnerId, parsedScope, parsedStatus, search, resolvedPage, resolvedPageSize, cancellationToken);
        return new AppConfigurationOutcome.ListSuccess(new AppConfigurationListResponse(
            result.Items.Select(AppConfigurationResponses.ToResponse).ToArray(),
            AppConfigurationResponses.OwnerScopes,
            resolvedPage,
            resolvedPageSize,
            result.TotalCount));
    }

    public async Task<AppConfigurationOutcome> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        if (Current() is null)
            return new AppConfigurationOutcome.Unauthenticated();
        var record = await _store.FindAsync(Current()!.PlatformOwnerId, id, cancellationToken);
        return record is null
            ? new AppConfigurationOutcome.NotFound()
            : new AppConfigurationOutcome.Success(AppConfigurationResponses.ToResponse(record));
    }

    public async Task<AppConfigurationOutcome> CreateAsync(JsonElement body, CancellationToken cancellationToken)
    {
        if (Current() is null)
            return new AppConfigurationOutcome.Unauthenticated();
        if (!AppConfigurationValueRules.TryValidateWrite(body, true, out var write, out var errors) || write is null)
            return new AppConfigurationOutcome.ValidationFailed(errors);
        var saved = await _store.CreateAsync(write, Actor(), cancellationToken);
        return FromStore(saved, "Created");
    }

    public async Task<AppConfigurationOutcome> UpdateAsync(Guid id, JsonElement body, string? ifMatch, CancellationToken cancellationToken)
    {
        if (Current() is null)
            return new AppConfigurationOutcome.Unauthenticated();
        if (!TryRowVersion(ifMatch, out var version, out var precondition))
            return precondition!;
        if (!AppConfigurationValueRules.TryValidateWrite(body, false, out var write, out var errors) || write is null)
            return new AppConfigurationOutcome.ValidationFailed(errors);
        try
        {
            var saved = await _store.UpdateAsync(id, version, write, Actor(), cancellationToken);
            return FromStore(saved, "Updated");
        }
        catch (ArgumentException)
        {
            return new AppConfigurationOutcome.ValidationFailed([new FieldError("key", "IMMUTABLE_IDENTITY", "Configuration identity cannot be changed.")]);
        }
    }

    public async Task<AppConfigurationOutcome> DeprecateAsync(Guid id, string? ifMatch, CancellationToken cancellationToken)
    {
        if (Current() is null)
            return new AppConfigurationOutcome.Unauthenticated();
        if (!TryRowVersion(ifMatch, out var version, out var precondition))
            return precondition!;
        var saved = await _store.DeprecateAsync(id, version, Actor(), cancellationToken);
        return FromStore(saved, "Deprecated");
    }

    public AppConfigurationOutcome? RejectOwner(string? ownerType)
    {
        if (string.IsNullOrEmpty(ownerType) || ownerType == nameof(AppConfigurationOwnerType.Platform))
            return null;
        if (ownerType is nameof(AppConfigurationOwnerType.Product) or nameof(AppConfigurationOwnerType.Tenant))
            return new AppConfigurationOutcome.FeatureDisabled("Product and tenant configuration require trusted context and tenant database routing, which are not implemented.");
        return new AppConfigurationOutcome.ValidationFailed([new FieldError("ownerType", "UNSUPPORTED_VALUE", "ownerType is not a supported value.")]);
    }

    private PlatformExecutionContext? Current() => _identity.Current;

    private ActorMetadata Actor()
    {
        var current = Current() ?? throw new InvalidOperationException("Trusted platform identity is not established.");
        return new ActorMetadata(current.ActorId, current.PlatformOwnerId, _correlation.CorrelationId, _correlation.TraceId);
    }

    private AppConfigurationOutcome FromStore(StoreResult result, string operation)
    {
        switch (result)
        {
            case StoreResult.Saved saved:
                _logger.LogInformation("App configuration {Operation} completed for {ConfigurationId}.", operation, saved.Record.Id);
                return new AppConfigurationOutcome.Success(AppConfigurationResponses.ToResponse(saved.Record));
            case StoreResult.Missing:
                return new AppConfigurationOutcome.NotFound();
            case StoreResult.DuplicateKey:
                return new AppConfigurationOutcome.KeyConflict();
            case StoreResult.Stale:
                return new AppConfigurationOutcome.StaleVersion();
            case StoreResult.NotActive:
                return new AppConfigurationOutcome.AlreadyDeprecated();
            default:
                return new AppConfigurationOutcome.NotFound();
        }
    }

    private static bool TryRowVersion(string? ifMatch, out byte[] version, out AppConfigurationOutcome? failure)
    {
        version = [];
        if (string.IsNullOrWhiteSpace(ifMatch))
        {
            failure = new AppConfigurationOutcome.PreconditionRequired();
            return false;
        }
        if (!RowVersionCodec.TryParse(ifMatch, out version))
        {
            failure = new AppConfigurationOutcome.InvalidPrecondition();
            return false;
        }
        failure = null;
        return true;
    }
}
