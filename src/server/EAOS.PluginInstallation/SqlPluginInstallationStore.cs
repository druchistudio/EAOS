using Microsoft.Data.SqlClient;

namespace EAOS.PluginInstallation;

/// <summary>Durable installation state store. The additive schema is deployed explicitly.</summary>
public sealed class SqlPluginInstallationStore(string connectionString) : IPluginInstallationStore
{
    private SqlConnection Open()
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    public PluginInstallationRecord? Get(Guid installationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE InstallationId=@id";
        command.Parameters.AddWithValue("@id", installationId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public PluginInstallationRecord? Find(string applicationInstanceId, string pluginId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE ApplicationInstanceId=@instance AND PluginId=@plugin";
        command.Parameters.AddWithValue("@instance", applicationInstanceId);
        command.Parameters.AddWithValue("@plugin", pluginId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public PluginInstallationRecord Create(PluginInstallationRecord item)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT installation.PluginInstallation
            (InstallationId,RegistryReleaseId,PluginId,PluginVersion,ApplicationInstanceId,ApplicationCode,PackageSha256,PackageLocation,Status,CreatedAt,UpdatedAt,Actor)
            VALUES(@id,@release,@plugin,@version,@instance,@app,@digest,@location,@status,@created,@updated,@actor)
            """;
        Bind(command, item);
        command.ExecuteNonQuery();
        AddEvent(connection, transaction, item.InstallationId, PluginInstallationStatus.Staged, PluginInstallationStatus.Staged,
            item.Actor, "Installation staged.");
        transaction.Commit();
        return item;
    }

    public PluginInstallationRecord Transition(Guid installationId, PluginInstallationStatus expected,
        PluginInstallationStatus next, string actor, string reason, string? failureCode = null, string? failureDetail = null)
    {
        if (!InMemoryPluginInstallationStore.Allowed(expected, next))
            throw new PluginInstallationException("invalid-installation-transition", $"Installation transition {expected} -> {next} is not permitted.");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var read = connection.CreateCommand();
        read.Transaction = transaction;
        read.CommandText = "SELECT Status FROM installation.PluginInstallation WITH (UPDLOCK,HOLDLOCK) WHERE InstallationId=@id";
        read.Parameters.AddWithValue("@id", installationId);
        var current = read.ExecuteScalar() as string;
        if (current is null) throw new PluginInstallationException("installation-not-found", "Plugin installation was not found.");
        if (!string.Equals(current, expected.ToString(), StringComparison.Ordinal))
            throw new PluginInstallationException("installation-state-conflict", $"Expected {expected} but installation is {current}.");

        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = """
            UPDATE installation.PluginInstallation SET Status=@next,UpdatedAt=SYSUTCDATETIME(),Actor=@actor,
              FailureCode=@failureCode,FailureDetail=@failureDetail WHERE InstallationId=@id AND Status=@expected
            """;
        update.Parameters.AddWithValue("@next", next.ToString());
        update.Parameters.AddWithValue("@actor", actor);
        update.Parameters.AddWithValue("@failureCode", (object?)failureCode ?? DBNull.Value);
        update.Parameters.AddWithValue("@failureDetail", (object?)failureDetail ?? DBNull.Value);
        update.Parameters.AddWithValue("@id", installationId);
        update.Parameters.AddWithValue("@expected", expected.ToString());
        if (update.ExecuteNonQuery() != 1) throw new PluginInstallationException("installation-state-conflict", "Installation state changed concurrently.");
        AddEvent(connection, transaction, installationId, expected, next, actor, reason);
        transaction.Commit();
        return Get(installationId)!;
    }

    public IReadOnlyList<PluginInstallationRecord> List(string? applicationInstanceId = null)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE @instance IS NULL OR ApplicationInstanceId=@instance ORDER BY UpdatedAt DESC";
        command.Parameters.AddWithValue("@instance", (object?)applicationInstanceId ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var items = new List<PluginInstallationRecord>();
        while (reader.Read()) items.Add(Read(reader));
        return items;
    }

    public IReadOnlyList<PluginInstallationEvent> GetEvents(Guid installationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EventId,InstallationId,FromStatus,ToStatus,Actor,Reason,OccurredAt
            FROM installation.PluginInstallationEvent WHERE InstallationId=@id ORDER BY OccurredAt,EventId
            """;
        command.Parameters.AddWithValue("@id", installationId);
        using var reader = command.ExecuteReader();
        var result = new List<PluginInstallationEvent>();
        while (reader.Read())
            result.Add(new PluginInstallationEvent(reader.GetGuid(0), reader.GetGuid(1),
                Enum.Parse<PluginInstallationStatus>(reader.GetString(2)), Enum.Parse<PluginInstallationStatus>(reader.GetString(3)),
                reader.GetString(4), reader.GetString(5), new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc))));
        return result;
    }

    private static readonly string SelectSql = """
        SELECT InstallationId,RegistryReleaseId,PluginId,PluginVersion,ApplicationInstanceId,ApplicationCode,
          PackageSha256,PackageLocation,Status,CreatedAt,UpdatedAt,Actor,FailureCode,FailureDetail
        FROM installation.PluginInstallation
        """;

    private static PluginInstallationRecord Read(SqlDataReader r) => new(
        r.GetGuid(0), r.GetGuid(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5),
        r.GetString(6), r.GetString(7), Enum.Parse<PluginInstallationStatus>(r.GetString(8)),
        Utc(r.GetDateTime(9)), Utc(r.GetDateTime(10)), r.GetString(11),
        r.IsDBNull(12) ? null : r.GetString(12), r.IsDBNull(13) ? null : r.GetString(13));

    private static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static void Bind(SqlCommand c, PluginInstallationRecord x)
    {
        c.Parameters.AddWithValue("@id", x.InstallationId); c.Parameters.AddWithValue("@release", x.RegistryReleaseId);
        c.Parameters.AddWithValue("@plugin", x.PluginId); c.Parameters.AddWithValue("@version", x.PluginVersion);
        c.Parameters.AddWithValue("@instance", x.ApplicationInstanceId); c.Parameters.AddWithValue("@app", x.ApplicationCode);
        c.Parameters.AddWithValue("@digest", x.PackageSha256); c.Parameters.AddWithValue("@location", x.PackageLocation);
        c.Parameters.AddWithValue("@status", x.Status.ToString()); c.Parameters.AddWithValue("@created", x.CreatedAt.UtcDateTime);
        c.Parameters.AddWithValue("@updated", x.UpdatedAt.UtcDateTime); c.Parameters.AddWithValue("@actor", x.Actor);
    }

    private static void AddEvent(SqlConnection c, SqlTransaction tx, Guid id, PluginInstallationStatus from,
        PluginInstallationStatus to, string actor, string reason)
    {
        using var command = c.CreateCommand();
        command.Transaction = tx;
        command.CommandText = """
            INSERT installation.PluginInstallationEvent(EventId,InstallationId,FromStatus,ToStatus,Actor,Reason,OccurredAt)
            VALUES(@event,@id,@from,@to,@actor,@reason,SYSUTCDATETIME())
            """;
        command.Parameters.AddWithValue("@event", Guid.NewGuid()); command.Parameters.AddWithValue("@id", id);
        command.Parameters.AddWithValue("@from", from.ToString()); command.Parameters.AddWithValue("@to", to.ToString());
        command.Parameters.AddWithValue("@actor", actor); command.Parameters.AddWithValue("@reason", reason);
        command.ExecuteNonQuery();
    }
}
