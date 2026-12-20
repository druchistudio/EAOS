namespace EAOS.PluginRegistry;

public enum PublisherStatus { Active, Suspended }
public enum PublisherKeyStatus { Active, Revoked }
public enum PluginReleaseStatus { Draft, Published, Deprecated, Revoked }
public enum PluginRegistryAuditAction { PublisherCreated, PublisherSuspended, PublisherReactivated, KeyEnrolled, KeyRotated, KeyRevoked, ReleaseAccepted, ReleasePublished, ReleaseDeprecated, ReleaseRevoked }

public sealed record PublisherRecord(string PublisherId, string DisplayName, PublisherStatus Status, DateTimeOffset CreatedAt);
public sealed record PublisherKeyRecord(string PublisherId, string KeyId, string Algorithm, string PublicKeyPem,
    IReadOnlySet<string> AuthorizedPluginIds, PublisherKeyStatus Status, DateTimeOffset CreatedAt,
    DateTimeOffset? NotBefore = null, DateTimeOffset? ExpiresAt = null);
public sealed record PluginReleaseRecord(Guid ReleaseId, string PluginId, string PluginCode, string PluginName,
    string PublisherId, string Version, string PackageSha256, string ManifestSha256, string KeyId,
    string SignatureAlgorithm, PluginReleaseStatus Status, byte[] PackageBytes, DateTimeOffset CreatedAt,
    DateTimeOffset? PublishedAt = null, DateTimeOffset? StatusChangedAt = null)
{
    public PluginReleaseRecord Copy() => this with { PackageBytes = PackageBytes.ToArray() };
}
public sealed record PluginRegistryAuditRecord(Guid AuditId, string Actor, PluginRegistryAuditAction Action,
    string SubjectType, string SubjectId, string DetailsJson, DateTimeOffset OccurredAt);
public sealed record PluginReleaseSummary(Guid ReleaseId, string PluginId, string PluginCode, string PluginName,
    string PublisherId, string Version, string PackageSha256, PluginReleaseStatus Status,
    DateTimeOffset CreatedAt, DateTimeOffset? PublishedAt);

public sealed class PluginRegistryException(string message) : Exception(message) { }

public interface IPluginRegistryStore
{
    PublisherRecord CreatePublisher(PublisherRecord publisher, string actor);
    PublisherRecord? GetPublisher(string publisherId);
    PublisherRecord SetPublisherStatus(string publisherId, PublisherStatus status, string actor, string reason);
    PublisherKeyRecord EnrollKey(PublisherKeyRecord key, string actor);
    PublisherKeyRecord? GetKey(string publisherId, string keyId, string algorithm);
    IReadOnlyList<PublisherKeyRecord> GetKeys(string publisherId);
    void RevokeKey(string publisherId, string keyId, string algorithm, string actor, string reason);
    PluginReleaseRecord AddRelease(PluginReleaseRecord release, string actor);
    PluginReleaseRecord? GetRelease(Guid releaseId);
    PluginReleaseRecord? GetReleaseByDigest(string sha256);
    IReadOnlyList<PluginReleaseSummary> ListReleases(string? pluginId = null);
    PluginReleaseRecord ChangeReleaseStatus(Guid releaseId, PluginReleaseStatus status, string actor, string reason);
    IReadOnlyList<PluginRegistryAuditRecord> GetAudit(string? subjectId = null);
}
