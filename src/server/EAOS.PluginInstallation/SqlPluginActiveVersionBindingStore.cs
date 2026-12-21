using Microsoft.Data.SqlClient;

namespace EAOS.PluginInstallation;

/// <summary>Read-only resolver for the transactionally maintained per-instance active plugin version binding.</summary>
public sealed class SqlPluginActiveVersionBindingStore(string connectionString) : IPluginActiveVersionBindingReader
{
    public PluginActiveVersionBinding? Get(string applicationInstanceId, string pluginId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE b.ApplicationInstanceId=@instance AND b.PluginId=@plugin";
        command.Parameters.AddWithValue("@instance", Required(applicationInstanceId, "Application instance id"));
        command.Parameters.AddWithValue("@plugin", Required(pluginId, "Plugin id"));
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public IReadOnlyList<PluginActiveVersionBinding> List(string applicationInstanceId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE b.ApplicationInstanceId=@instance ORDER BY b.PluginId";
        command.Parameters.AddWithValue("@instance", Required(applicationInstanceId, "Application instance id"));
        using var reader = command.ExecuteReader();
        var result = new List<PluginActiveVersionBinding>();
        while (reader.Read()) result.Add(Read(reader));
        return result;
    }

    public PluginInstallationVersion? ResolveCurrentVersion(string applicationInstanceId, string pluginId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT v.VersionRecordId,v.InstallationId,v.PluginId,v.PluginVersion,v.RegistryReleaseId,
                   v.PackageSha256,v.TrustedProviderId,v.State,v.MigrationWatermark,v.RecordedAt,v.Actor
            FROM installation.PluginActiveVersionBinding b
            JOIN installation.PluginInstallationVersion v ON v.VersionRecordId=b.VersionRecordId
            WHERE b.ApplicationInstanceId=@instance AND b.PluginId=@plugin
              AND v.State=N'Current'
              AND v.InstallationId=b.InstallationId
              AND v.PluginId=b.PluginId
              AND v.PluginVersion=b.PluginVersion
            """;
        command.Parameters.AddWithValue("@instance", Required(applicationInstanceId, "Application instance id"));
        command.Parameters.AddWithValue("@plugin", Required(pluginId, "Plugin id"));
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return new PluginInstallationVersion(
            reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetString(3),
            reader.GetGuid(4), reader.GetString(5), reader.GetString(6),
            Enum.Parse<PluginInstallationVersionState>(reader.GetString(7), false),
            reader.GetInt64(8), new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(9), DateTimeKind.Utc)),
            reader.GetString(10));
    }

    private static PluginActiveVersionBinding Read(SqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetGuid(2), reader.GetGuid(3),
        reader.GetString(4), new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc)));

    private SqlConnection Open()
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    private const string SelectSql = """
        SELECT b.ApplicationInstanceId,b.PluginId,b.InstallationId,b.VersionRecordId,b.PluginVersion,b.UpdatedAt
        FROM installation.PluginActiveVersionBinding b
        """;

    private static string Required(string value, string label) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException(label + " is required.") : value.Trim();
}
