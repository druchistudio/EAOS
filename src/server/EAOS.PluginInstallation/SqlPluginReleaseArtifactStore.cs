using Microsoft.Data.SqlClient;

namespace EAOS.PluginInstallation;

/// <summary>
/// Durable control-plane store for immutable release artifacts. There is deliberately no
/// ApplicationInstanceId or InstallationId column: staging a release cannot replace an
/// installed package or claim the active-version binding.
/// </summary>
public sealed class SqlPluginReleaseArtifactStore(string connectionString) : IPluginReleaseArtifactStore
{
    public PluginReleaseArtifact? Get(Guid artifactId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE ArtifactId=@id";
        command.Parameters.AddWithValue("@id", artifactId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public PluginReleaseArtifact? Find(Guid registryReleaseId, string packageSha256)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE RegistryReleaseId=@release AND PackageSha256=@digest";
        command.Parameters.AddWithValue("@release", registryReleaseId);
        command.Parameters.AddWithValue("@digest", packageSha256);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Read(reader) : null;
    }

    public PluginReleaseArtifact Create(PluginReleaseArtifact artifact)
    {
        PluginReleaseArtifactPolicy.Validate(artifact);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        using (var existing = connection.CreateCommand())
        {
            existing.Transaction = transaction;
            existing.CommandText = SelectSql + " WITH (UPDLOCK,HOLDLOCK) WHERE RegistryReleaseId=@release AND PackageSha256=@digest";
            existing.Parameters.AddWithValue("@release", artifact.RegistryReleaseId);
            existing.Parameters.AddWithValue("@digest", artifact.PackageSha256);
            using var reader = existing.ExecuteReader();
            if (reader.Read())
            {
                var persisted = Read(reader);
                reader.Close();
                if (persisted.PluginId != artifact.PluginId
                    || persisted.PluginVersion != artifact.PluginVersion
                    || persisted.ManifestSha256 != artifact.ManifestSha256
                    || persisted.TrustedProviderId != artifact.TrustedProviderId
                    || persisted.PackageLocation != artifact.PackageLocation)
                    throw new PluginInstallationException("release-artifact-identity-conflict", "The release artifact key already exists with different immutable provenance.");
                transaction.Commit();
                return persisted;
            }
        }

        using (var insert = connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT installation.PluginReleaseArtifact
                (ArtifactId,RegistryReleaseId,PluginId,PluginVersion,PackageSha256,ManifestSha256,
                 TrustedProviderId,PackageLocation,StagedAt,Actor)
                VALUES(@id,@release,@plugin,@version,@package,@manifest,@provider,@location,@staged,@actor)
                """;
            insert.Parameters.AddWithValue("@id", artifact.ArtifactId);
            insert.Parameters.AddWithValue("@release", artifact.RegistryReleaseId);
            insert.Parameters.AddWithValue("@plugin", artifact.PluginId);
            insert.Parameters.AddWithValue("@version", artifact.PluginVersion);
            insert.Parameters.AddWithValue("@package", artifact.PackageSha256);
            insert.Parameters.AddWithValue("@manifest", artifact.ManifestSha256);
            insert.Parameters.AddWithValue("@provider", artifact.TrustedProviderId);
            insert.Parameters.AddWithValue("@location", artifact.PackageLocation);
            insert.Parameters.AddWithValue("@staged", artifact.StagedAt.UtcDateTime);
            insert.Parameters.AddWithValue("@actor", artifact.Actor);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
        return artifact;
    }

    public IReadOnlyList<PluginReleaseArtifact> List(string? pluginId = null)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SelectSql + " WHERE @plugin IS NULL OR PluginId=@plugin ORDER BY StagedAt DESC,ArtifactId";
        command.Parameters.AddWithValue("@plugin", (object?)pluginId ?? DBNull.Value);
        using var reader = command.ExecuteReader();
        var result = new List<PluginReleaseArtifact>();
        while (reader.Read()) result.Add(Read(reader));
        return result;
    }

    private const string SelectSql = """
        SELECT ArtifactId,RegistryReleaseId,PluginId,PluginVersion,PackageSha256,ManifestSha256,
               TrustedProviderId,PackageLocation,StagedAt,Actor
        FROM installation.PluginReleaseArtifact
        """;

    private static PluginReleaseArtifact Read(SqlDataReader reader) => new(
        reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetString(3),
        reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
        new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(8), DateTimeKind.Utc)), reader.GetString(9));

    private static SqlConnection Open()
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        return connection;
    }
}
