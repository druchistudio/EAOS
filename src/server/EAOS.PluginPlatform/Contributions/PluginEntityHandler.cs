namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// CRUD for one plugin entity. The host delegates runtime list, save, and delete here.
/// </summary>
public interface IPluginEntityHandler
{
    string EntityId { get; }

    IReadOnlyList<PluginRuntimeRecord> List(PluginEntitySession session);

    PluginRuntimeRecord Save(PluginEntitySession session, string? recordId, int expectedVersion, IReadOnlyDictionary<string, string?> values);

    void Delete(PluginEntitySession session, string recordId);
}

/// <summary>
/// Tenant database coordinates the host passes to a plugin handler. The handler does not choose the database.
/// </summary>
public sealed record PluginEntitySession(
    string ConnectionString,
    string DatabaseName,
    string SchemaName,
    string TenantId,
    string InstanceId,
    string ApplicationCode);

public sealed class PluginRuntimeRecord
{
    public string Id { get; init; } = "";

    public int Version { get; init; }

    public Dictionary<string, string?> Values { get; init; } = [];
}

public sealed class PluginEntityException : Exception
{
    public PluginEntityException(string code, string message) : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
