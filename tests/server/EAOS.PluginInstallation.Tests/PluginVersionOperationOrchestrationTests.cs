using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginVersionOperationOrchestrationTests
{
    private sealed class SchemaReader(TenantPluginSchemaState? state) : IPluginTenantSchemaStateReader
    {
        public Task<TenantPluginSchemaState?> ReadAsync(Guid installationId, string pluginId, CancellationToken cancellationToken) =>
            Task.FromResult(state);
    }

    private sealed class Runtime(bool available = true) : IPluginRuntimeActivationGate
    {
        public bool CanActivate(string pluginId, string version) => available;
        public string? GetTrustedProviderId(string pluginId, string version) => available ? "test.runtime;test.migrations" : null;
        public Task ApplyTenantMigrationsAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task ActivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeactivateAsync(string applicationInstanceId, string pluginId, string version, string actor, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class VersionStore : IPluginVersionManagementStore
    {
        private readonly Dictionary<Guid, PluginInstallationVersion> _versions = [];
        private readonly Dictionary<Guid, PluginVersionOperation> _operations = [];
        public PluginInstallationVersion? GetVersion(Guid id) => _versions.GetValueOrDefault(id);
        public IReadOnlyList<PluginInstallationVersion> ListVersions(Guid id) => _versions.Values.Where(x => x.InstallationId == id).ToArray();
        public PluginInstallationVersion CreateVersion(PluginInstallationVersion version) { _versions.Add(version.VersionRecordId, version); return version; }
        public PluginInstallationVersion TransitionVersionState(Guid id, PluginInstallationVersionState expected, PluginInstallationVersionState next) => throw new NotImplementedException();
        public PluginVersionOperation? GetOperation(Guid id) => _operations.GetValueOrDefault(id);
        public PluginVersionOperation? FindOperation(Guid id, string key) => null;
        public PluginVersionOperation StartOperation(PluginVersionOperation operation)
        {
            var existing = _operations.Values.FirstOrDefault(x => x.InstallationId == operation.InstallationId && x.IdempotencyKey == operation.IdempotencyKey);
            if (existing is not null) return existing;
            _operations.Add(operation.OperationId, operation);
            return operation;
        }
        public PluginVersionOperation TransitionOperation(Guid id, long token, PluginVersionOperationStatus next, string actor, string reason, string? failureCode = null, string? failureDetail = null)
        {
            var current = _operations[id];
            if (current.ConcurrencyToken != token || !PluginVersionOperationPolicy.CanTransition(current.Status, next)) throw new PluginInstallationException("operation-conflict", "Invalid operation transition.");
            var updated = current with { Status = next, ConcurrencyToken = token + 1, Actor = actor, FailureCode = failureCode, FailureDetail = failureDetail };
            _operations[id] = updated;
            return updated;
        }
        public IReadOnlyList<PluginVersionOperationEvent> GetEvents(Guid id) => [];
        public PluginVersionMigrationCheckpoint AddCheckpoint(PluginVersionMigrationCheckpoint checkpoint) => throw new NotImplementedException();
        public IReadOnlyList<PluginVersionMigrationCheckpoint> GetCheckpoints(Guid id) => [];
    }

    private sealed class Compatibility : IPluginTenantSchemaCompatibilityResolver
    {
        public bool CanRunAgainstTenantSchema(string pluginId, string runtimeVersion, string schemaVersion) => true;
        public bool CanUpgradeTenantSchema(string pluginId, string targetVersion, string currentSchemaVersion) => true;
    }

    private static PluginVersionOperationOrchestrationService Create(
        InMemoryPluginInstallationStore installations, VersionStore versions,
        TenantPluginSchemaState? state, bool runtimeAvailable = true)
    {
        var reader = new SchemaReader(state);
        var gate = new PluginVersionCompatibilityPreflight(reader, new Compatibility());
        var preflight = new PluginVersionOperationPreflightService(versions, gate);
        return new PluginVersionOperationOrchestrationService(installations, versions, reader, new Runtime(runtimeAvailable), preflight);
    }


    [Fact]
    public async Task Operation_request_is_preflighted_before_any_later_state_transition()
    {
        var installations = new InMemoryPluginInstallationStore();
        var versions = new VersionStore();
        var installationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "1.0.0",
            Guid.NewGuid(), new string('a', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Current, 42, now, "admin"));
        var source = versions.ListVersions(installationId).Single();
        versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "2.0.0",
            Guid.NewGuid(), new string('b', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Retained, 42, now, "admin"));
        var target = versions.ListVersions(installationId).Single(x => x.Version == "2.0.0");
        var reader = new SchemaReader(new("sample.plugin", "1.0.0", 42, true, false));
        var gate = new PluginVersionCompatibilityPreflight(reader, new Compatibility());
        var preflight = new PluginVersionOperationPreflightService(versions, gate);
        var service = new PluginVersionOperationOrchestrationService(installations, versions, reader, new Runtime(), preflight);

        var result = await service.RequestAsync(installationId, PluginVersionOperationKind.Upgrade,
            source.VersionRecordId, target.VersionRecordId, "upgrade-42", "admin");

        Assert.Equal(PluginVersionOperationStatus.PreflightPassed, result.Operation.Status);
        Assert.True(result.Preflight.IsAllowed);
        Assert.Equal(42, result.Preflight.CurrentMigrationWatermark);
    }

    [Fact]
    public async Task Version_record_captures_authoritative_schema_watermark()
    {
        var installations = new InMemoryPluginInstallationStore();
        var versions = new VersionStore();
        var id = Guid.NewGuid();
        installations.Create(new PluginInstallationRecord(id, Guid.NewGuid(), "sample.plugin", "1.0.0",
            "instance-a", "commerce", new string('a', 64), "package", PluginInstallationStatus.Installed,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "admin"));
        var service = Create(installations, versions, new("sample.plugin", "1.0.0", 42, true, false));

        var record = await service.RecordVersionAsync(id, "admin");

        Assert.Equal(42, record.MigrationWatermark);
        Assert.Equal("test.runtime;test.migrations", record.TrustedProviderId);
        Assert.Equal(PluginInstallationVersionState.Current, record.State);
    }

    [Fact]
    public async Task Version_record_fails_closed_when_schema_is_not_authoritative()
    {
        var installations = new InMemoryPluginInstallationStore();
        var versions = new VersionStore();
        var id = Guid.NewGuid();
        installations.Create(new PluginInstallationRecord(id, Guid.NewGuid(), "sample.plugin", "1.0.0",
            "instance-a", "commerce", new string('a', 64), "package", PluginInstallationStatus.Installed,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "admin"));
        var service = Create(installations, versions, new("sample.plugin", "1.0.0", 42, false, false));

        var error = await Assert.ThrowsAsync<PluginInstallationException>(() => service.RecordVersionAsync(id, "admin"));

        Assert.Equal("tenant-schema-state-unknown", error.Code);
        Assert.Empty(versions.ListVersions(id));
    }

    [Fact]
    public async Task Version_record_requires_exact_trusted_runtime_provider()
    {
        var installations = new InMemoryPluginInstallationStore();
        var versions = new VersionStore();
        var id = Guid.NewGuid();
        installations.Create(new PluginInstallationRecord(id, Guid.NewGuid(), "sample.plugin", "1.0.0",
            "instance-a", "commerce", new string('a', 64), "package", PluginInstallationStatus.Installed,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "admin"));
        var service = Create(installations, versions, new("sample.plugin", "1.0.0", 42, true, false), runtimeAvailable: false);

        var error = await Assert.ThrowsAsync<PluginInstallationException>(() => service.RecordVersionAsync(id, "admin"));

        Assert.Equal("runtime-provider-unavailable", error.Code);
    }
}
