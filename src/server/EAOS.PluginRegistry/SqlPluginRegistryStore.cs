using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace EAOS.PluginRegistry;

/// <summary>SQL Server-backed registry store. The registry schema is created only by the explicit deployment script.</summary>
public sealed class SqlPluginRegistryStore(string connectionString) : IPluginRegistryStore
{
    private readonly string _connectionString = string.IsNullOrWhiteSpace(connectionString)
        ? throw new ArgumentException("Registry connection string is required.", nameof(connectionString))
        : connectionString;

    private SqlConnection Open()
    {
        var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public PublisherRecord CreatePublisher(PublisherRecord publisher, string actor)
    {
        using var c = Open(); using var tx = c.BeginTransaction();
        using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = "INSERT registry.Publisher(PublisherId,DisplayName,Status,CreatedAt) VALUES(@id,@name,@status,@at)";
        cmd.Parameters.AddWithValue("@id", publisher.PublisherId); cmd.Parameters.AddWithValue("@name", publisher.DisplayName);
        cmd.Parameters.AddWithValue("@status", publisher.Status.ToString()); cmd.Parameters.AddWithValue("@at", publisher.CreatedAt.UtcDateTime);
        cmd.ExecuteNonQuery();
        Audit(c, tx, actor, PluginRegistryAuditAction.PublisherCreated, "publisher", publisher.PublisherId, "{}");
        tx.Commit(); return publisher;
    }

    public PublisherRecord? GetPublisher(string publisherId)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT PublisherId,DisplayName,Status,CreatedAt FROM registry.Publisher WHERE PublisherId=@id";
        cmd.Parameters.AddWithValue("@id", publisherId); using var r = cmd.ExecuteReader();
        return r.Read() ? new PublisherRecord(r.GetString(0), r.GetString(1), Enum.Parse<PublisherStatus>(r.GetString(2)), new DateTimeOffset(DateTime.SpecifyKind(r.GetDateTime(3), DateTimeKind.Utc))) : null;
    }

    public PublisherRecord SetPublisherStatus(string publisherId, PublisherStatus status, string actor, string reason)
    {
        using var c = Open(); using var tx = c.BeginTransaction();
        using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = "UPDATE registry.Publisher SET Status=@status WHERE PublisherId=@id";
        cmd.Parameters.AddWithValue("@status", status.ToString()); cmd.Parameters.AddWithValue("@id", publisherId);
        if (cmd.ExecuteNonQuery() == 0) throw new PluginRegistryException("Publisher was not found.");
        var action = status == PublisherStatus.Suspended ? PluginRegistryAuditAction.PublisherSuspended : PluginRegistryAuditAction.PublisherReactivated;
        Audit(c, tx, actor, action, "publisher", publisherId, JsonSerializer.Serialize(new { reason }));
        tx.Commit(); return GetPublisher(publisherId)!;
    }

    public PublisherKeyRecord EnrollKey(PublisherKeyRecord key, string actor)
    {
        using var c = Open(); using var tx = c.BeginTransaction(); using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT registry.PublisherKey(PublisherId,KeyId,Algorithm,PublicKeyPem,AuthorizedPluginIds,Status,CreatedAt,NotBefore,ExpiresAt)
            VALUES(@publisher,@key,@algorithm,@pem,@plugins,@status,@created,@notBefore,@expires)
            """;
        cmd.Parameters.AddWithValue("@publisher", key.PublisherId); cmd.Parameters.AddWithValue("@key", key.KeyId);
        cmd.Parameters.AddWithValue("@algorithm", key.Algorithm); cmd.Parameters.AddWithValue("@pem", key.PublicKeyPem);
        cmd.Parameters.AddWithValue("@plugins", JsonSerializer.Serialize(key.AuthorizedPluginIds));
        cmd.Parameters.AddWithValue("@status", key.Status.ToString()); cmd.Parameters.AddWithValue("@created", key.CreatedAt.UtcDateTime);
        cmd.Parameters.AddWithValue("@notBefore", (object?)key.NotBefore?.UtcDateTime ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@expires", (object?)key.ExpiresAt?.UtcDateTime ?? DBNull.Value);
        cmd.ExecuteNonQuery();
        Audit(c, tx, actor, PluginRegistryAuditAction.KeyEnrolled, "publisher-key", $"{key.PublisherId}/{key.KeyId}/{key.Algorithm}", "{}");
        tx.Commit(); return key;
    }

    public PublisherKeyRecord? GetKey(string publisherId, string keyId, string algorithm)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT PublisherId,KeyId,Algorithm,PublicKeyPem,AuthorizedPluginIds,Status,CreatedAt,NotBefore,ExpiresAt FROM registry.PublisherKey WHERE PublisherId=@p AND KeyId=@k AND Algorithm=@a";
        cmd.Parameters.AddWithValue("@p", publisherId); cmd.Parameters.AddWithValue("@k", keyId); cmd.Parameters.AddWithValue("@a", algorithm);
        using var r = cmd.ExecuteReader(); return r.Read() ? ReadKey(r) : null;
    }

    public IReadOnlyList<PublisherKeyRecord> GetKeys(string publisherId)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT PublisherId,KeyId,Algorithm,PublicKeyPem,AuthorizedPluginIds,Status,CreatedAt,NotBefore,ExpiresAt FROM registry.PublisherKey WHERE PublisherId=@p ORDER BY CreatedAt";
        cmd.Parameters.AddWithValue("@p", publisherId); using var r = cmd.ExecuteReader(); var items = new List<PublisherKeyRecord>();
        while (r.Read()) items.Add(ReadKey(r)); return items;
    }

    public void RevokeKey(string publisherId, string keyId, string algorithm, string actor, string reason)
    {
        using var c = Open(); using var tx = c.BeginTransaction(); using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = "UPDATE registry.PublisherKey SET Status='Revoked' WHERE PublisherId=@p AND KeyId=@k AND Algorithm=@a AND Status='Active'";
        cmd.Parameters.AddWithValue("@p", publisherId); cmd.Parameters.AddWithValue("@k", keyId); cmd.Parameters.AddWithValue("@a", algorithm);
        if (cmd.ExecuteNonQuery() == 0) throw new PluginRegistryException("Active publisher key was not found.");
        Audit(c, tx, actor, PluginRegistryAuditAction.KeyRevoked, "publisher-key", $"{publisherId}/{keyId}/{algorithm}", JsonSerializer.Serialize(new { reason }));
        tx.Commit();
    }

    public PluginReleaseRecord AddRelease(PluginReleaseRecord release, string actor)
    {
        using var c = Open(); using var tx = c.BeginTransaction();
        using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT registry.PluginRelease(ReleaseId,PluginId,PluginCode,PluginName,PublisherId,Version,PackageSha256,ManifestSha256,KeyId,SignatureAlgorithm,Status,PackageBytes,CreatedAt)
            VALUES(@id,@plugin,@code,@name,@publisher,@version,@digest,@manifest,@key,@algorithm,'Draft',@bytes,@created)
            """;
        cmd.Parameters.AddWithValue("@id", release.ReleaseId); cmd.Parameters.AddWithValue("@plugin", release.PluginId);
        cmd.Parameters.AddWithValue("@code", release.PluginCode); cmd.Parameters.AddWithValue("@name", release.PluginName);
        cmd.Parameters.AddWithValue("@publisher", release.PublisherId); cmd.Parameters.AddWithValue("@version", release.Version);
        cmd.Parameters.AddWithValue("@digest", release.PackageSha256); cmd.Parameters.AddWithValue("@manifest", release.ManifestSha256);
        cmd.Parameters.AddWithValue("@key", release.KeyId); cmd.Parameters.AddWithValue("@algorithm", release.SignatureAlgorithm);
        cmd.Parameters.Add("@bytes", SqlDbType.VarBinary, -1).Value = release.PackageBytes;
        cmd.Parameters.AddWithValue("@created", release.CreatedAt.UtcDateTime);
        cmd.ExecuteNonQuery();
        Audit(c, tx, actor, PluginRegistryAuditAction.ReleaseAccepted, "plugin-release", release.ReleaseId.ToString("D"),
            JsonSerializer.Serialize(new { release.PluginId, release.Version, release.PackageSha256 }));
        tx.Commit(); return release.Copy();
    }

    public PluginReleaseRecord? GetRelease(Guid releaseId)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ReleaseId,PluginId,PluginCode,PluginName,PublisherId,Version,PackageSha256,ManifestSha256,KeyId,SignatureAlgorithm,Status,PackageBytes,CreatedAt,PublishedAt,StatusChangedAt FROM registry.PluginRelease WHERE ReleaseId=@id";
        cmd.Parameters.AddWithValue("@id", releaseId); using var r = cmd.ExecuteReader(); return r.Read() ? ReadRelease(r) : null;
    }

    public PluginReleaseRecord? GetReleaseByDigest(string sha256)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT ReleaseId,PluginId,PluginCode,PluginName,PublisherId,Version,PackageSha256,ManifestSha256,KeyId,SignatureAlgorithm,Status,PackageBytes,CreatedAt,PublishedAt,StatusChangedAt FROM registry.PluginRelease WHERE PackageSha256=@d";
        cmd.Parameters.AddWithValue("@d", sha256); using var r = cmd.ExecuteReader(); return r.Read() ? ReadRelease(r) : null;
    }

    public IReadOnlyList<PluginReleaseSummary> ListReleases(string? pluginId = null)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = """
            SELECT ReleaseId,PluginId,PluginCode,PluginName,PublisherId,Version,PackageSha256,Status,CreatedAt,PublishedAt
            FROM registry.PluginRelease WHERE @plugin IS NULL OR PluginId=@plugin ORDER BY CreatedAt DESC
            """;
        cmd.Parameters.AddWithValue("@plugin", (object?)pluginId ?? DBNull.Value); using var r = cmd.ExecuteReader();
        var items = new List<PluginReleaseSummary>();
        while (r.Read()) items.Add(new PluginReleaseSummary(r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
            r.GetString(4), r.GetString(5), r.GetString(6), Enum.Parse<PluginReleaseStatus>(r.GetString(7)),
            Utc(r.GetDateTime(8)), r.IsDBNull(9) ? null : Utc(r.GetDateTime(9))));
        return items;
    }

    public PluginReleaseRecord ChangeReleaseStatus(Guid releaseId, PluginReleaseStatus status, string actor, string reason)
    {
        using var c = Open(); using var tx = c.BeginTransaction();
        using var read = c.CreateCommand(); read.Transaction = tx;
        read.CommandText = "SELECT Status FROM registry.PluginRelease WITH (UPDLOCK,HOLDLOCK) WHERE ReleaseId=@id";
        read.Parameters.AddWithValue("@id", releaseId); var current = read.ExecuteScalar() as string;
        if (current is null) throw new PluginRegistryException("Release was not found.");
        var from = Enum.Parse<PluginReleaseStatus>(current);
        if (!((from == PluginReleaseStatus.Draft && status == PluginReleaseStatus.Published)
            || (from == PluginReleaseStatus.Published && status is PluginReleaseStatus.Deprecated or PluginReleaseStatus.Revoked)
            || (from == PluginReleaseStatus.Deprecated && status == PluginReleaseStatus.Revoked)))
            throw new PluginRegistryException($"Release status transition {from} -> {status} is not allowed.");
        using var update = c.CreateCommand(); update.Transaction = tx;
        update.CommandText = "UPDATE registry.PluginRelease SET Status=@status,PublishedAt=CASE WHEN @status='Published' THEN SYSUTCDATETIME() ELSE PublishedAt END,StatusChangedAt=SYSUTCDATETIME() WHERE ReleaseId=@id";
        update.Parameters.AddWithValue("@status", status.ToString()); update.Parameters.AddWithValue("@id", releaseId); update.ExecuteNonQuery();
        var action = status switch { PluginReleaseStatus.Published => PluginRegistryAuditAction.ReleasePublished, PluginReleaseStatus.Deprecated => PluginRegistryAuditAction.ReleaseDeprecated, _ => PluginRegistryAuditAction.ReleaseRevoked };
        Audit(c, tx, actor, action, "plugin-release", releaseId.ToString("D"), JsonSerializer.Serialize(new { reason, from, to = status }));
        tx.Commit(); return GetRelease(releaseId)!;
    }

    public IReadOnlyList<PluginRegistryAuditRecord> GetAudit(string? subjectId = null)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT AuditId,Actor,Action,SubjectType,SubjectId,DetailsJson,OccurredAt FROM registry.Audit WHERE @subject IS NULL OR SubjectId=@subject ORDER BY OccurredAt,AuditId";
        cmd.Parameters.AddWithValue("@subject", (object?)subjectId ?? DBNull.Value); using var r = cmd.ExecuteReader();
        var items = new List<PluginRegistryAuditRecord>();
        while (r.Read()) items.Add(new PluginRegistryAuditRecord(r.GetGuid(0), r.GetString(1),
            Enum.Parse<PluginRegistryAuditAction>(r.GetString(2)), r.GetString(3), r.GetString(4), r.GetString(5), Utc(r.GetDateTime(6))));
        return items;
    }

    private static PublisherKeyRecord ReadKey(SqlDataReader r) => new(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3),
        JsonSerializer.Deserialize<HashSet<string>>(r.GetString(4)) ?? [], Enum.Parse<PublisherKeyStatus>(r.GetString(5)),
        Utc(r.GetDateTime(6)), r.IsDBNull(7) ? null : Utc(r.GetDateTime(7)), r.IsDBNull(8) ? null : Utc(r.GetDateTime(8)));

    private static PluginReleaseRecord ReadRelease(SqlDataReader r) => new(r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
        r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7), r.GetString(8), r.GetString(9),
        Enum.Parse<PluginReleaseStatus>(r.GetString(10)), (byte[])r[11], Utc(r.GetDateTime(12)),
        r.IsDBNull(13) ? null : Utc(r.GetDateTime(13)), r.IsDBNull(14) ? null : Utc(r.GetDateTime(14)));

    private static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static void Audit(SqlConnection c, SqlTransaction tx, string actor, PluginRegistryAuditAction action,
        string subjectType, string subjectId, string details)
    {
        using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = "INSERT registry.Audit(AuditId,Actor,Action,SubjectType,SubjectId,DetailsJson,OccurredAt) VALUES(@id,@actor,@action,@type,@subject,@details,SYSUTCDATETIME())";
        cmd.Parameters.AddWithValue("@id", Guid.NewGuid()); cmd.Parameters.AddWithValue("@actor", actor);
        cmd.Parameters.AddWithValue("@action", action.ToString()); cmd.Parameters.AddWithValue("@type", subjectType);
        cmd.Parameters.AddWithValue("@subject", subjectId); cmd.Parameters.AddWithValue("@details", details);
        cmd.ExecuteNonQuery();
    }
}
