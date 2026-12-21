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
        public PluginInstallationVersion? GetVersion(Guid id) => _versions.GetValueOrDefault(id);
        public IReadOnlyList<PluginInstallationVersion> ListVersions(Guid id) => _versions.Values.Where(x => x.InstallationId == id).ToArray();
        public PluginInstallationVersion CreateVersion(PluginInstallationVersion version) { _versions.Add(version.VersionRecordId, version); return version; }
        public PluginInstallationVersion TransitionVersionState(Guid id, PluginInstallationVersionState expected, PluginInstallationVersionState next) => throw new NotImplementedException();
        public PluginVersionOperation? GetOperation(Guid id) => null;
        public PluginVersionOperation? FindOperation(Guid id, string key) => null;
        public PluginVersionOperation StartOperation(PluginVersionOperation operation) => throw new NotImplementedException();
        public PluginVersionOperation TransitionOperation(Guid id, long token, PluginVersionOperationStatus next, string actor, string reason, string? failureCode = null, string? failureDetail = null) => throw new NotImplementedException();
        public IReadOnlyList<PluginVersionOperationEvent> GetEvents(Guid id) => [];
        public PluginVersionMigrationCheckpoint AddCheckpoint(PluginVersionMigrationCheckpoint checkpoint) => throw new NotImplementedException();
        public IReadOnlyList<PluginVersionMigrationCheckpoint> GetCheckpoints(Guid id) => [];
    }

    private static PluginVersionOperationOrchestrationService Create(
        InMemoryPluginInstallationStore installations, VersionStore versions,
        TenantPluginSchemaState? state, bool runtimeAvailable = true)
    {
        var reader = new SchemaReader(state);
        var gate = new PluginVersionCompatibilityPreflight(reader, new RegisteredPluginTenantSchemaCompatibilityResolver());
        var preflight = new PluginVersionOperationPreflightService(versions, gate);
        return new PluginVersionOperationOrchestrationService(installations, versions, reader, new Runtime(runtimeAvailable), preflight);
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
