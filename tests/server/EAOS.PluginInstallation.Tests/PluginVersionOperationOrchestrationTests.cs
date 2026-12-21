using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginVersionOperationOrchestrationTests
{
    private sealed class SchemaReader(TenantPluginSchemaState? state) : IPluginTenantSchemaStateReader
    {
        public TenantPluginSchemaState? State { get; set; } = state;
        public Task<TenantPluginSchemaState?> ReadAsync(Guid installationId, string pluginId, CancellationToken cancellationToken) =>
            Task.FromResult(State);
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
        private readonly List<PluginVersionMigrationCheckpoint> _checkpoints = [];
        public PluginInstallationVersion? GetVersion(Guid id) => _versions.GetValueOrDefault(id);
        public IReadOnlyList<PluginInstallationVersion> ListVersions(Guid id) => _versions.Values.Where(x => x.InstallationId == id).ToArray();
        public PluginInstallationVersion CreateVersion(PluginInstallationVersion version) { _versions.Add(version.VersionRecordId, version); return version; }
        public PluginInstallationVersion TransitionVersionState(Guid id, PluginInstallationVersionState expected, PluginInstallationVersionState next)
        {
            var current = _versions[id];
            if (current.State != expected) throw new PluginInstallationException("version-state-conflict", "Unexpected version state.");
            var updated = current with { State = next };
            _versions[id] = updated;
            return updated;
        }
        public (PluginInstallationVersion Source, PluginInstallationVersion Target) PromoteCurrentVersion(Guid installationId, Guid sourceVersionRecordId, Guid targetVersionRecordId)
        {
            var source = _versions[sourceVersionRecordId];
            var target = _versions[targetVersionRecordId];
            if (source.InstallationId != installationId || target.InstallationId != installationId)
                throw new PluginInstallationException("version-record-mismatch", "Wrong installation.");
            if (source.State == PluginInstallationVersionState.Previous && target.State == PluginInstallationVersionState.Current)
                return (source, target);
            if (source.State != PluginInstallationVersionState.Current || target.State is not (PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained))
                throw new PluginInstallationException("version-state-conflict", "Unexpected version state.");
            source = source with { State = PluginInstallationVersionState.Previous };
            target = target with { State = PluginInstallationVersionState.Current };
            _versions[sourceVersionRecordId] = source;
            _versions[targetVersionRecordId] = target;
            return (source, target);
        }
        public string? PromotedSchemaVersion { get; private set; }
        public long? PromotedMigrationWatermark { get; private set; }
        public bool FailCompletedTransitionOnce { get; set; }
        public (PluginInstallationVersion Source, PluginInstallationVersion Target) PromoteCurrentVersion(
            Guid installationId, Guid sourceVersionRecordId, Guid targetVersionRecordId,
            string schemaVersion, long migrationWatermark)
        {
            var promoted = PromoteCurrentVersion(installationId, sourceVersionRecordId, targetVersionRecordId);
            PromotedSchemaVersion = schemaVersion;
            PromotedMigrationWatermark = migrationWatermark;
            return promoted;
        }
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
            if (next == PluginVersionOperationStatus.Completed && FailCompletedTransitionOnce)
            {
                FailCompletedTransitionOnce = false;
                throw new PluginInstallationException("simulated-journal-interruption", "Completed event write interrupted after promotion.");
            }
            if (current.ConcurrencyToken != token || !PluginVersionOperationPolicy.CanTransition(current.Status, next)) throw new PluginInstallationException("operation-conflict", "Invalid operation transition.");
            var updated = current with { Status = next, ConcurrencyToken = token + 1, Actor = actor, FailureCode = failureCode, FailureDetail = failureDetail };
            _operations[id] = updated;
            return updated;
        }
        public IReadOnlyList<PluginVersionOperationEvent> GetEvents(Guid id) => [];
        public PluginVersionMigrationCheckpoint AddCheckpoint(PluginVersionMigrationCheckpoint checkpoint) { _checkpoints.Add(checkpoint); return checkpoint; }
        public IReadOnlyList<PluginVersionMigrationCheckpoint> GetCheckpoints(Guid id) => _checkpoints.Where(x => x.OperationId == id).ToArray();
    }

    private sealed class ExecutionAdapter(SchemaReader reader, bool failMigrations = false) : IPluginVersionExecutionAdapter
    {
        public bool RuntimeSwitched { get; private set; }
        public Task StageTargetAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<PluginVersionMigrationCheckpoint> CaptureCheckpointAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken) =>
            Task.FromResult(new PluginVersionMigrationCheckpoint(Guid.NewGuid(), operation.OperationId, "__eaos_schema_checkpoint__", source.PluginId, source.Version, "Succeeded", reader.State?.MigrationWatermark ?? source.MigrationWatermark, null, null, DateTimeOffset.UtcNow));
        public Task<PluginVersionMigrationExecutionResult> ApplyMigrationsAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken)
        {
            if (failMigrations) throw new PluginInstallationException("migration-failed", "Target migration failed after checkpoint.");
            reader.State = new TenantPluginSchemaState(target.PluginId, "2.0.0", 43, true, false);
            var checkpoint = new PluginVersionMigrationCheckpoint(Guid.NewGuid(), operation.OperationId, "target-migration-001", target.PluginId, target.Version, "Succeeded", 43, null, null, DateTimeOffset.UtcNow);
            return Task.FromResult(new PluginVersionMigrationExecutionResult("2.0.0", 43, [checkpoint]));
        }
        public Task SwitchRuntimeAsync(PluginVersionOperation operation, PluginInstallationVersion source, PluginInstallationVersion target, CancellationToken cancellationToken)
        {
            RuntimeSwitched = true;
            return Task.CompletedTask;
        }
    }

    private sealed class ActiveWatermarkReader(PluginActiveSchemaWatermark watermark) : IPluginActiveSchemaWatermarkReader
    {
        public PluginActiveSchemaWatermark? Get(Guid installationId, string pluginId) => watermark;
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
    public async Task Upgrade_execution_journals_checkpoint_migrations_and_runtime_switch()
    {
        var versions = new VersionStore();
        var installationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var source = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "1.0.0",
            Guid.NewGuid(), new string('a', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Current, 42, now, "admin"));
        var target = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "2.0.0",
            Guid.NewGuid(), new string('b', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Retained, 42, now, "admin"));
        var requested = new PluginVersionOperation(Guid.NewGuid(), installationId, PluginVersionOperationKind.Upgrade,
            PluginVersionOperationStatus.Requested, source.VersionRecordId, target.VersionRecordId, "upgrade-safe-1", 0, now, now, "admin");
        var operation = versions.StartOperation(requested);
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.PreflightPassed, "admin", "Preflight passed.");
        var reader = new SchemaReader(new("sample.plugin", "1.0.0", 42, true, false));
        var adapter = new ExecutionAdapter(reader);
        var service = new PluginVersionUpgradeExecutionService(versions, reader, new Compatibility(), new Runtime(), adapter);

        var completed = await service.ExecuteAsync(operation.OperationId, "admin");

        Assert.Equal(PluginVersionOperationStatus.Completed, completed.Status);
        Assert.Equal(PluginInstallationVersionState.Previous, versions.GetVersion(source.VersionRecordId)!.State);
        Assert.Equal(PluginInstallationVersionState.Current, versions.GetVersion(target.VersionRecordId)!.State);
        Assert.Equal("2.0.0", versions.PromotedSchemaVersion);
        Assert.Equal(43, versions.PromotedMigrationWatermark);
        Assert.True(adapter.RuntimeSwitched);
        Assert.Equal(2, versions.GetCheckpoints(operation.OperationId).Count);
    }


    [Fact]
    public async Task Upgrade_execution_accepts_immutable_source_watermark_with_promoted_active_watermark()
    {
        var versions = new VersionStore();
        var installationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var source = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "1.0.0",
            Guid.NewGuid(), new string('a', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Current, 42, now, "admin"));
        var target = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "2.0.0",
            Guid.NewGuid(), new string('b', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Retained, 42, now, "admin"));
        var operation = versions.StartOperation(new PluginVersionOperation(Guid.NewGuid(), installationId,
            PluginVersionOperationKind.Upgrade, PluginVersionOperationStatus.PreflightPassed,
            source.VersionRecordId, target.VersionRecordId, "upgrade-active-watermark-1", 0, now, now, "admin"));
        var reader = new SchemaReader(new("sample.plugin", "2.0.0", 43, true, false));
        var active = new ActiveWatermarkReader(new PluginActiveSchemaWatermark(installationId,
            "sample.plugin", source.VersionRecordId, "2.0.0", 43, now));
        var service = new PluginVersionUpgradeExecutionService(versions, reader, new Compatibility(),
            new Runtime(), new ExecutionAdapter(reader), active);

        var completed = await service.ExecuteAsync(operation.OperationId, "admin");

        Assert.Equal(PluginVersionOperationStatus.Completed, completed.Status);
        Assert.Equal(PluginInstallationVersionState.Current, versions.GetVersion(target.VersionRecordId)!.State);
        Assert.Equal(43, versions.PromotedMigrationWatermark);
    }

    [Fact]
    public async Task Upgrade_execution_recovers_after_atomic_version_promotion_before_completion_event()
    {
        var versions = new VersionStore();
        var installationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var source = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "1.0.0",
            Guid.NewGuid(), new string('a', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Previous, 42, now, "admin"));
        var target = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "2.0.0",
            Guid.NewGuid(), new string('b', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Current, 43, now, "admin"));
        var requested = new PluginVersionOperation(Guid.NewGuid(), installationId, PluginVersionOperationKind.Upgrade,
            PluginVersionOperationStatus.Requested, source.VersionRecordId, target.VersionRecordId, "upgrade-recover-1", 0, now, now, "admin");
        var operation = versions.StartOperation(requested);
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.PreflightPassed, "admin", "Preflight passed.");
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.Staged, "admin", "Target staged.");
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.CheckpointCaptured, "admin", "Checkpoint captured.");
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.MigrationsApplied, "admin", "Migrations applied.");
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.RuntimeSwitched, "admin", "Runtime switched.");
        var reader = new SchemaReader(new("sample.plugin", "2.0.0", 43, true, false));
        var adapter = new ExecutionAdapter(reader);
        var service = new PluginVersionUpgradeExecutionService(versions, reader, new Compatibility(), new Runtime(), adapter);

        var completed = await service.ExecuteAsync(operation.OperationId, "admin");

        Assert.Equal(PluginVersionOperationStatus.Completed, completed.Status);
        Assert.Equal(PluginInstallationVersionState.Previous, versions.GetVersion(source.VersionRecordId)!.State);
        Assert.Equal(PluginInstallationVersionState.Current, versions.GetVersion(target.VersionRecordId)!.State);
    }

    [Fact]
    public async Task Upgrade_replays_when_atomic_promotion_commits_before_completed_event()
    {
        var versions = new VersionStore { FailCompletedTransitionOnce = true };
        var installationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var source = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "1.0.0",
            Guid.NewGuid(), new string('a', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Current, 42, now, "admin"));
        var target = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "2.0.0",
            Guid.NewGuid(), new string('b', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Retained, 42, now, "admin"));
        var operation = versions.StartOperation(new PluginVersionOperation(Guid.NewGuid(), installationId,
            PluginVersionOperationKind.Upgrade, PluginVersionOperationStatus.RuntimeSwitched,
            source.VersionRecordId, target.VersionRecordId, "upgrade-replay-promote-1", 0, now, now, "admin"));
        var reader = new SchemaReader(new("sample.plugin", "2.0.0", 43, true, false));
        var service = new PluginVersionUpgradeExecutionService(versions, reader, new Compatibility(),
            new Runtime(), new ExecutionAdapter(reader));

        await Assert.ThrowsAsync<PluginInstallationException>(() => service.ExecuteAsync(operation.OperationId, "admin"));
        Assert.Equal(PluginVersionOperationStatus.RuntimeSwitched, versions.GetOperation(operation.OperationId)!.Status);
        Assert.Equal(PluginInstallationVersionState.Previous, versions.GetVersion(source.VersionRecordId)!.State);
        Assert.Equal(PluginInstallationVersionState.Current, versions.GetVersion(target.VersionRecordId)!.State);

        var completed = await service.ExecuteAsync(operation.OperationId, "admin");

        Assert.Equal(PluginVersionOperationStatus.Completed, completed.Status);
        Assert.Equal("2.0.0", versions.PromotedSchemaVersion);
        Assert.Equal(43, versions.PromotedMigrationWatermark);
    }

    [Fact]
    public async Task Upgrade_execution_requires_intervention_when_migrations_fail_after_checkpoint()
    {
        var versions = new VersionStore();
        var installationId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var source = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "1.0.0",
            Guid.NewGuid(), new string('a', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Current, 42, now, "admin"));
        var target = versions.CreateVersion(new PluginInstallationVersion(Guid.NewGuid(), installationId, "sample.plugin", "2.0.0",
            Guid.NewGuid(), new string('b', 64), "test.runtime;test.migrations", PluginInstallationVersionState.Retained, 42, now, "admin"));
        var requested = new PluginVersionOperation(Guid.NewGuid(), installationId, PluginVersionOperationKind.Upgrade,
            PluginVersionOperationStatus.Requested, source.VersionRecordId, target.VersionRecordId, "upgrade-safe-2", 0, now, now, "admin");
        var operation = versions.StartOperation(requested);
        operation = versions.TransitionOperation(operation.OperationId, operation.ConcurrencyToken,
            PluginVersionOperationStatus.PreflightPassed, "admin", "Preflight passed.");
        var reader = new SchemaReader(new("sample.plugin", "1.0.0", 42, true, false));
        var adapter = new ExecutionAdapter(reader, failMigrations: true);
        var service = new PluginVersionUpgradeExecutionService(versions, reader, new Compatibility(), new Runtime(), adapter);

        var error = await Assert.ThrowsAsync<PluginInstallationException>(() => service.ExecuteAsync(operation.OperationId, "admin"));

        Assert.Equal("migration-failed", error.Code);
        Assert.Equal(PluginVersionOperationStatus.NeedsIntervention, versions.GetOperation(operation.OperationId)!.Status);
        Assert.False(adapter.RuntimeSwitched);
        Assert.Equal(1, versions.GetCheckpoints(operation.OperationId).Count);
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
