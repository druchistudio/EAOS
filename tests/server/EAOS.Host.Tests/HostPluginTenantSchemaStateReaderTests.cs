using EAOS.Host.PlatformFoundation;
using EAOS.PluginInstallation;

namespace EAOS.Host.Tests;

public sealed class HostPluginTenantSchemaStateReaderTests
{
    private sealed class InstallationStore(PluginInstallationRecord? record) : IPluginInstallationStore
    {
        public PluginInstallationRecord? Get(Guid installationId) => record?.InstallationId == installationId ? record : null;
        public PluginInstallationRecord? Find(string applicationInstanceId, string pluginId) => null;
        public PluginInstallationRecord Create(PluginInstallationRecord installation) => throw new NotSupportedException();
        public PluginInstallationRecord Transition(Guid installationId, PluginInstallationStatus expected, PluginInstallationStatus next, string actor, string reason, string? failureCode = null, string? failureDetail = null) => throw new NotSupportedException();
        public IReadOnlyList<PluginInstallationRecord> List(string? applicationInstanceId = null) => [];
        public IReadOnlyList<PluginInstallationEvent> GetEvents(Guid installationId) => [];
    }

    private sealed class TenantState(TenantPluginSchemaState? state) : IPluginTenantSchemaStateSource
    {
        public string? LastInstanceId { get; private set; }
        public string? LastPluginId { get; private set; }
        public TenantPluginSchemaState? ReadPluginTenantSchemaState(string applicationInstanceId, string pluginId)
        {
            LastInstanceId = applicationInstanceId;
            LastPluginId = pluginId;
            return state;
        }
    }

    [Fact]
    public async Task Reader_resolves_installation_to_tenant_database_state()
    {
        var id = Guid.NewGuid();
        var expected = new TenantPluginSchemaState("sample.plugin", "1.2.0", 9, true, false);
        var record = new PluginInstallationRecord(id, Guid.NewGuid(), "sample.plugin", "2.0.0",
            "commerce-instance-1", "commerce", new string('a', 64), "packages/a.zip",
            PluginInstallationStatus.Installed, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "admin");
        var source = new TenantState(expected);
        var reader = new HostPluginTenantSchemaStateReader(new InstallationStore(record), source);

        var actual = await reader.ReadAsync(id, "sample.plugin", CancellationToken.None);

        Assert.Equal(expected, actual);
        Assert.Equal("commerce-instance-1", source.LastInstanceId);
        Assert.Equal("sample.plugin", source.LastPluginId);
    }

    [Fact]
    public async Task Reader_rejects_installation_plugin_identity_mismatch()
    {
        var id = Guid.NewGuid();
        var record = new PluginInstallationRecord(id, Guid.NewGuid(), "different.plugin", "2.0.0",
            "commerce-instance-1", "commerce", new string('a', 64), "packages/a.zip",
            PluginInstallationStatus.Installed, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "admin");
        var source = new TenantState(new TenantPluginSchemaState("different.plugin", "1.0.0", 2, true, false));
        var reader = new HostPluginTenantSchemaStateReader(new InstallationStore(record), source);

        var actual = await reader.ReadAsync(id, "sample.plugin", CancellationToken.None);

        Assert.Null(actual);
        Assert.Null(source.LastInstanceId);
    }
}
