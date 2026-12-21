using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginVersionCompatibilityPreflightTests
{
    private sealed class Reader(TenantPluginSchemaState? state) : IPluginTenantSchemaStateReader
    {
        public Task<TenantPluginSchemaState?> ReadAsync(Guid installationId, string pluginId, CancellationToken cancellationToken) => Task.FromResult(state);
    }

    private sealed class Compatibility(bool sourceSupported, bool upgradeSupported, bool rollbackSupported)
        : IPluginTenantSchemaCompatibilityResolver
    {
        public bool CanRunAgainstTenantSchema(string pluginId, string runtimeVersion, string schemaVersion) =>
            runtimeVersion == schemaVersion ? sourceSupported : rollbackSupported;
        public bool CanUpgradeTenantSchema(string pluginId, string targetVersion, string currentSchemaVersion) => upgradeSupported;
    }

    private static (PluginVersionOperation Operation, PluginInstallationVersion Source, PluginInstallationVersion Target) Records(
        PluginVersionOperationKind kind = PluginVersionOperationKind.Upgrade)
    {
        var installation = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var sourceVersion = kind == PluginVersionOperationKind.Rollback ? "2.0.0" : "1.0.0";
        var targetVersion = kind == PluginVersionOperationKind.Rollback ? "1.0.0" : "2.0.0";
        var source = new PluginInstallationVersion(sourceId, installation, "sample.plugin", sourceVersion,
            Guid.NewGuid(), new string('a', 64), "host", PluginInstallationVersionState.Current, 7, now, "admin");
        var target = new PluginInstallationVersion(targetId, installation, "sample.plugin", targetVersion,
            Guid.NewGuid(), new string('b', 64), "host", PluginInstallationVersionState.Retained, 7, now, "admin");
        var operation = new PluginVersionOperation(Guid.NewGuid(), installation, kind,
            PluginVersionOperationStatus.Requested, sourceId, targetId, "key", 0, now, now, "admin");
        return (operation, source, target);
    }

    [Fact]
    public async Task Upgrade_requires_authoritative_state_and_compatible_target()
    {
        var x = Records();
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(new("sample.plugin", "1.0.0", 7, true, false)), new Compatibility(true, true, false));
        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);
        Assert.True(result.IsAllowed);
        Assert.Equal("1.0.0", result.CurrentSchemaVersion);
        Assert.Equal(7, result.CurrentMigrationWatermark);
    }

    [Fact]
    public async Task Unknown_schema_state_fails_closed()
    {
        var x = Records();
        var gate = new PluginVersionCompatibilityPreflight(new Reader(null), new Compatibility(true, true, true));
        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);
        Assert.Equal("tenant-schema-state-unknown", result.FailureCode);
    }

    [Fact]
    public async Task Watermark_drift_blocks_preflight()
    {
        var x = Records();
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(new("sample.plugin", "1.0.0", 8, true, false)), new Compatibility(true, true, true));
        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);
        Assert.Equal("tenant-migration-watermark-mismatch", result.FailureCode);
    }

    private sealed class ActiveWatermarkReader(PluginActiveSchemaWatermark? watermark) : IPluginActiveSchemaWatermarkReader
    {
        public PluginActiveSchemaWatermark? Get(Guid installationId, string pluginId) => watermark;
    }

    [Fact]
    public async Task Promoted_version_uses_separate_active_schema_watermark_after_upgrade()
    {
        var x = Records();
        var state = new TenantPluginSchemaState("sample.plugin", "2.0.0", 43, true, false);
        var active = new PluginActiveSchemaWatermark(x.Operation.InstallationId, "sample.plugin",
            x.Source.VersionRecordId, "2.0.0", 43, DateTimeOffset.UtcNow);
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(state), new Compatibility(true, true, true), new ActiveWatermarkReader(active));

        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);

        Assert.True(result.IsAllowed);
        Assert.Equal(43, result.CurrentMigrationWatermark);
    }

    [Fact]
    public async Task Active_schema_watermark_must_reference_current_source_version()
    {
        var x = Records();
        var state = new TenantPluginSchemaState("sample.plugin", "2.0.0", 43, true, false);
        var active = new PluginActiveSchemaWatermark(x.Operation.InstallationId, "sample.plugin",
            Guid.NewGuid(), "2.0.0", 43, DateTimeOffset.UtcNow);
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(state), new Compatibility(true, true, true), new ActiveWatermarkReader(active));

        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);

        Assert.Equal("active-schema-watermark-mismatch", result.FailureCode);
    }

    [Fact]
    public async Task Failed_migration_history_blocks_preflight()
    {
        var x = Records();
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(new("sample.plugin", "1.0.0", 7, true, true)), new Compatibility(true, true, true));
        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);
        Assert.Equal("tenant-migration-failure-present", result.FailureCode);
    }

    [Fact]
    public async Task Rollback_requires_retained_runtime_to_support_current_schema()
    {
        var x = Records(PluginVersionOperationKind.Rollback);
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(new("sample.plugin", "2.0.0", 7, true, false)), new Compatibility(true, false, false));
        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);
        Assert.Equal("rollback-runtime-incompatible", result.FailureCode);
    }

    [Fact]
    public async Task Rollback_does_not_require_down_migrations()
    {
        var x = Records(PluginVersionOperationKind.Rollback);
        var gate = new PluginVersionCompatibilityPreflight(
            new Reader(new("sample.plugin", "2.0.0", 7, true, false)), new Compatibility(true, false, true));
        var result = await gate.EvaluateAsync(x.Operation, x.Source, x.Target);
        Assert.True(result.IsAllowed);
    }
}
