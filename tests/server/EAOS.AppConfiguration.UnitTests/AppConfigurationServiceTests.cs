using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using Microsoft.Extensions.Logging.Abstractions;

namespace EAOS.AppConfiguration.UnitTests;

public class AppConfigurationServiceTests
{
    private readonly MemoryStore _store = new();
    private readonly MutableIdentity _identity = new();
    private readonly AppConfigurationService _service;

    public AppConfigurationServiceTests()
    {
        _service = new AppConfigurationService(_store, _identity, new MissingRequestCorrelationContext(), NullLogger<AppConfigurationService>.Instance);
    }

    [Fact]
    public async Task Create_valid_configuration_uses_trusted_owner()
    {
        var outcome = await _service.CreateAsync(Json("""
            {
              "ownerId": "client-supplied",
              "ownerType": "Tenant",
              "scopeType": "Application",
              "key": "studio.theme.mode",
              "valueType": "String",
              "value": "dark",
              "schemaVersion": 1,
              "label": "Theme mode"
            }
            """), CancellationToken.None);

        var success = Assert.IsType<AppConfigurationOutcome.Success>(outcome);
        Assert.Equal("platform", _store.LastActor!.OwnerId);
        Assert.Equal("dev-platform-administrator", _store.LastActor.ActorId);
        Assert.Equal("studio.theme.mode", success.Response.Key);
        Assert.Equal("dark", success.Response.Value!.Value.GetString());
        Assert.False(success.Response.SecretReferenceConfigured);
        Assert.DoesNotContain("client-supplied", JsonSerializer.Serialize(success.Response));
    }

    [Fact]
    public async Task Create_rejects_invalid_configuration()
    {
        var outcome = await _service.CreateAsync(Json("""
            {"scopeType":"Application","key":"Bad Key","valueType":"String","value":"dark","schemaVersion":1,"label":"Theme"}
            """), CancellationToken.None);

        var failed = Assert.IsType<AppConfigurationOutcome.ValidationFailed>(outcome);
        Assert.Contains(failed.Errors, error => error.Field == "key");
        Assert.Empty(_store.Rows);
    }

    [Fact]
    public async Task Create_rejects_duplicate_identity()
    {
        var body = Json("""
            {"scopeType":"Module","scopeId":"studio","key":"studio.theme.mode","valueType":"String","value":"dark","schemaVersion":1,"label":"Theme"}
            """);
        Assert.IsType<AppConfigurationOutcome.Success>(await _service.CreateAsync(body, CancellationToken.None));
        Assert.IsType<AppConfigurationOutcome.KeyConflict>(await _service.CreateAsync(body, CancellationToken.None));
    }

    [Fact]
    public async Task Get_returns_configuration_for_trusted_owner_only()
    {
        var created = Assert.IsType<AppConfigurationOutcome.Success>(await _service.CreateAsync(Valid("studio.list.page"), CancellationToken.None));
        var found = Assert.IsType<AppConfigurationOutcome.Success>(await _service.GetAsync(created.Response.Id, CancellationToken.None));
        Assert.Equal(created.Response.ETag, found.Response.ETag);

        _identity.Current = new PlatformExecutionContext("dev-platform-administrator", "other-owner");
        Assert.IsType<AppConfigurationOutcome.NotFound>(await _service.GetAsync(created.Response.Id, CancellationToken.None));
    }

    [Fact]
    public async Task List_filters_and_pages_in_stable_order()
    {
        await _service.CreateAsync(Valid("studio.zeta", "Zeta"), CancellationToken.None);
        await _service.CreateAsync(Valid("studio.alpha", "Alpha label"), CancellationToken.None);
        await _service.CreateAsync(Json("""
            {"scopeType":"Feature","scopeId":"billing","key":"billing.alpha","valueType":"Boolean","value":true,"schemaVersion":1,"label":"Billing"}
            """), CancellationToken.None);

        var page = Assert.IsType<AppConfigurationOutcome.ListSuccess>(await _service.ListAsync(null, "Application", "Active", "alpha", 1, 1, CancellationToken.None));
        Assert.Equal(1, page.Response.TotalCount);
        Assert.Equal("studio.alpha", page.Response.Items[0].Key);
        Assert.Equal(1, page.Response.PageSize);
    }

    [Fact]
    public async Task Update_and_deprecate_require_current_etag()
    {
        var created = Assert.IsType<AppConfigurationOutcome.Success>(await _service.CreateAsync(Valid("studio.theme.mode"), CancellationToken.None));
        var updated = Assert.IsType<AppConfigurationOutcome.Success>(await _service.UpdateAsync(created.Response.Id, Json("""
            {"scopeType":"Application","key":"studio.theme.mode","valueType":"String","value":"light","schemaVersion":2,"label":"Theme mode"}
            """), created.Response.ETag, CancellationToken.None));
        Assert.Equal("light", updated.Response.Value!.Value.GetString());
        Assert.NotEqual(created.Response.ETag, updated.Response.ETag);

        Assert.IsType<AppConfigurationOutcome.StaleVersion>(await _service.UpdateAsync(created.Response.Id, Valid("studio.theme.mode"), created.Response.ETag, CancellationToken.None));
        Assert.IsType<AppConfigurationOutcome.PreconditionRequired>(await _service.DeprecateAsync(created.Response.Id, null, CancellationToken.None));
        var deprecated = Assert.IsType<AppConfigurationOutcome.Success>(await _service.DeprecateAsync(created.Response.Id, updated.Response.ETag, CancellationToken.None));
        Assert.Equal("Deprecated", deprecated.Response.Status);
        Assert.IsType<AppConfigurationOutcome.AlreadyDeprecated>(await _service.DeprecateAsync(created.Response.Id, deprecated.Response.ETag, CancellationToken.None));
    }

    [Fact]
    public async Task Rejects_invalid_scope_secret_plaintext_and_identity_change()
    {
        var invalidScope = Assert.IsType<AppConfigurationOutcome.ValidationFailed>(await _service.CreateAsync(Json("""
            {"scopeType":"Workspace","key":"studio.theme.mode","valueType":"String","value":"dark","schemaVersion":1,"label":"Theme"}
            """), CancellationToken.None));
        Assert.Contains(invalidScope.Errors, error => error.Field == "scopeType");

        var secret = Assert.IsType<AppConfigurationOutcome.ValidationFailed>(await _service.CreateAsync(Json("""
            {"scopeType":"Application","key":"studio.secret","valueType":"SecretReference","value":"do-not-store-this-plaintext","secretReference":"secretref:exampletoken1","schemaVersion":1,"label":"Secret"}
            """), CancellationToken.None));
        Assert.Contains(secret.Errors, error => error.Code == "SECRET_VALUE_FORBIDDEN");
        Assert.DoesNotContain(secret.Errors, error => error.Message.Contains("do-not-store", StringComparison.Ordinal));

        var created = Assert.IsType<AppConfigurationOutcome.Success>(await _service.CreateAsync(Json("""
            {"scopeType":"Application","key":"studio.secret","valueType":"SecretReference","secretReference":"secretref:exampletoken1","schemaVersion":1,"label":"Secret"}
            """), CancellationToken.None));
        var serialized = JsonSerializer.Serialize(created.Response);
        Assert.True(created.Response.SecretReferenceConfigured);
        Assert.Null(created.Response.Value);
        Assert.DoesNotContain("secretref:", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("exampletoken1", serialized, StringComparison.Ordinal);

        var changed = Assert.IsType<AppConfigurationOutcome.ValidationFailed>(await _service.UpdateAsync(created.Response.Id, Json("""
            {"scopeType":"Application","key":"studio.secret.renamed","valueType":"SecretReference","secretReference":"secretref:exampletoken1","schemaVersion":1,"label":"Secret"}
            """), created.Response.ETag, CancellationToken.None));
        Assert.Contains(changed.Errors, error => error.Code == "IMMUTABLE_IDENTITY");
    }

    [Fact]
    public async Task Missing_identity_is_unauthorized_and_tenant_scope_is_not_enabled()
    {
        _identity.Current = null;
        Assert.IsType<AppConfigurationOutcome.Unauthenticated>(await _service.ListAsync("Tenant", null, null, null, null, null, CancellationToken.None));

        _identity.Current = new PlatformExecutionContext("dev-platform-administrator", "platform");
        Assert.IsType<AppConfigurationOutcome.FeatureDisabled>(await _service.ListAsync("Product", null, null, null, null, null, CancellationToken.None));
        Assert.IsType<AppConfigurationOutcome.InvalidPrecondition>(await _service.UpdateAsync(Guid.NewGuid(), Valid("studio.theme.mode"), "\"not-an-etag\"", CancellationToken.None));
    }

    [Fact]
    public void Development_identity_is_disabled_unless_explicitly_enabled_in_development()
    {
        var disabled = DevelopmentIdentityRegistration.CreateAccessor(true, new DevelopmentIdentityOptions());
        Assert.Null(disabled.Current);

        var enabled = DevelopmentIdentityRegistration.CreateAccessor(true, new DevelopmentIdentityOptions
        {
            Enabled = true,
            ActorId = "dev-platform-administrator",
            PlatformOwnerId = "platform"
        });
        Assert.Equal("platform", enabled.Current!.PlatformOwnerId);

        var exception = Assert.Throws<InvalidOperationException>(() => DevelopmentIdentityRegistration.CreateAccessor(false, new DevelopmentIdentityOptions { Enabled = true }));
        Assert.Contains("Development identity", exception.Message, StringComparison.Ordinal);
    }

    private static JsonElement Valid(string key, string label = "Theme mode") => Json($$"""
        {"scopeType":"Application","key":"{{key}}","valueType":"String","value":"dark","schemaVersion":1,"label":"{{label}}"}
        """);

    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private sealed class MutableIdentity : IPlatformExecutionContextAccessor
    {
        public PlatformExecutionContext? Current { get; set; } = new("dev-platform-administrator", "platform");
    }

    private sealed class MemoryStore : IAppConfigurationStore
    {
        private int _version;
        public List<AppConfigurationRecord> Rows { get; } = [];
        public ActorMetadata? LastActor { get; private set; }

        public Task<AppConfigurationPage> ListAsync(string ownerId, AppConfigurationScopeType? scopeType, AppConfigurationStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
        {
            IEnumerable<AppConfigurationRecord> query = Rows.Where(row => row.OwnerId == ownerId);
            if (scopeType is not null)
                query = query.Where(row => row.ScopeType == scopeType);
            if (status is not null)
                query = query.Where(row => row.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(row => row.Key.Contains(term, StringComparison.OrdinalIgnoreCase) || row.Label.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            var ordered = query.OrderBy(row => row.Key, StringComparer.Ordinal).ThenBy(row => row.Id).ToArray();
            return Task.FromResult(new AppConfigurationPage
            {
                Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
                TotalCount = ordered.Length
            });
        }

        public Task<AppConfigurationRecord?> FindAsync(string ownerId, Guid id, CancellationToken cancellationToken)
            => Task.FromResult(Rows.SingleOrDefault(row => row.Id == id && row.OwnerId == ownerId));

        public Task<StoreResult> CreateAsync(AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken)
        {
            LastActor = actor;
            if (Rows.Any(row => row.OwnerId == actor.OwnerId && row.ScopeType == write.ScopeType && row.ScopeId == write.ScopeId && row.Key == write.Key))
                return Task.FromResult<StoreResult>(new StoreResult.DuplicateKey());
            var record = Record(Guid.NewGuid(), write, actor.OwnerId, AppConfigurationStatus.Active);
            Rows.Add(record);
            return Task.FromResult<StoreResult>(new StoreResult.Saved(record));
        }

        public Task<StoreResult> UpdateAsync(Guid id, byte[] expectedRowVersion, AppConfigurationWrite write, ActorMetadata actor, CancellationToken cancellationToken)
        {
            var index = Rows.FindIndex(row => row.Id == id && row.OwnerId == actor.OwnerId);
            if (index < 0)
                return Task.FromResult<StoreResult>(new StoreResult.Missing());
            var current = Rows[index];
            if (current.Status != AppConfigurationStatus.Active)
                return Task.FromResult<StoreResult>(new StoreResult.NotActive());
            if (!current.RowVersion.SequenceEqual(expectedRowVersion))
                return Task.FromResult<StoreResult>(new StoreResult.Stale());
            if (current.Key != write.Key || current.ScopeType != write.ScopeType || current.ScopeId != write.ScopeId)
                throw new ArgumentException("Configuration identity cannot be changed.");
            var saved = Record(id, write, actor.OwnerId, AppConfigurationStatus.Active);
            Rows[index] = saved;
            return Task.FromResult<StoreResult>(new StoreResult.Saved(saved));
        }

        public Task<StoreResult> DeprecateAsync(Guid id, byte[] expectedRowVersion, ActorMetadata actor, CancellationToken cancellationToken)
        {
            var index = Rows.FindIndex(row => row.Id == id && row.OwnerId == actor.OwnerId);
            if (index < 0)
                return Task.FromResult<StoreResult>(new StoreResult.Missing());
            var current = Rows[index];
            if (current.Status != AppConfigurationStatus.Active)
                return Task.FromResult<StoreResult>(new StoreResult.NotActive());
            if (!current.RowVersion.SequenceEqual(expectedRowVersion))
                return Task.FromResult<StoreResult>(new StoreResult.Stale());
            var saved = Copy(current, AppConfigurationStatus.Deprecated);
            Rows[index] = saved;
            return Task.FromResult<StoreResult>(new StoreResult.Saved(saved));
        }

        private AppConfigurationRecord Record(Guid id, AppConfigurationWrite write, string ownerId, AppConfigurationStatus status) => new()
        {
            Id = id,
            OwnerType = AppConfigurationOwnerType.Platform,
            OwnerId = ownerId,
            ScopeType = write.ScopeType,
            ScopeId = write.ScopeId,
            Key = write.Key,
            ValueType = write.ValueType,
            CanonicalValue = write.CanonicalValue,
            SecretReference = write.SecretReference,
            SchemaVersion = write.SchemaVersion,
            Status = status,
            RowVersion = NextVersion(),
            Label = write.Label,
            Description = write.Description,
            Category = write.Category,
            UpdatedAtUtc = DateTimeOffset.UnixEpoch
        };

        private AppConfigurationRecord Copy(AppConfigurationRecord current, AppConfigurationStatus status) => new()
        {
            Id = current.Id,
            OwnerType = current.OwnerType,
            OwnerId = current.OwnerId,
            ScopeType = current.ScopeType,
            ScopeId = current.ScopeId,
            Key = current.Key,
            ValueType = current.ValueType,
            CanonicalValue = current.CanonicalValue,
            SecretReference = current.SecretReference,
            SchemaVersion = current.SchemaVersion,
            Status = status,
            RowVersion = NextVersion(),
            Label = current.Label,
            Description = current.Description,
            Category = current.Category,
            UpdatedAtUtc = current.UpdatedAtUtc
        };

        private byte[] NextVersion()
        {
            _version++;
            var version = new byte[8];
            version[7] = (byte)_version;
            return version;
        }
    }
}
