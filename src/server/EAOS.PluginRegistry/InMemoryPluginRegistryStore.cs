namespace EAOS.PluginRegistry;

public sealed class InMemoryPluginRegistryStore : IPluginRegistryStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, PublisherRecord> _publishers = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Publisher, string Key, string Algorithm), PublisherKeyRecord> _keys = new();
    private readonly Dictionary<Guid, PluginReleaseRecord> _releases = new();
    private readonly Dictionary<string, Guid> _digests = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PluginRegistryAuditRecord> _audit = [];

    public PublisherRecord CreatePublisher(PublisherRecord publisher, string actor)
    {
        lock (_gate)
        {
            if (!_publishers.TryAdd(publisher.PublisherId, publisher))
                throw new PluginRegistryException("Publisher already exists.");
            AddAudit(actor, PluginRegistryAuditAction.PublisherCreated, "publisher", publisher.PublisherId, "{}");
            return publisher;
        }
    }

    public PublisherRecord? GetPublisher(string publisherId)
    { lock (_gate) return _publishers.GetValueOrDefault(publisherId); }

    public PublisherRecord SetPublisherStatus(string publisherId, PublisherStatus status, string actor, string reason)
    {
        lock (_gate)
        {
            if (!_publishers.TryGetValue(publisherId, out var publisher)) throw new PluginRegistryException("Publisher was not found.");
            var updated = publisher with { Status = status };
            _publishers[publisherId] = updated;
            var action = status == PublisherStatus.Suspended ? PluginRegistryAuditAction.PublisherSuspended : PluginRegistryAuditAction.PublisherReactivated;
            AddAudit(actor, action, "publisher", publisherId, System.Text.Json.JsonSerializer.Serialize(new { reason }));
            return updated;
        }
    }

    public PublisherKeyRecord EnrollKey(PublisherKeyRecord key, string actor)
    {
        lock (_gate)
        {
            var identity = (key.PublisherId, key.KeyId, key.Algorithm);
            if (!_keys.TryAdd(identity, key))
                throw new PluginRegistryException("Publisher key identity already exists; key records are immutable.");
            AddAudit(actor, PluginRegistryAuditAction.KeyEnrolled, "publisher-key", $"{key.PublisherId}/{key.KeyId}/{key.Algorithm}",
                System.Text.Json.JsonSerializer.Serialize(new { key.AuthorizedPluginIds, key.NotBefore, key.ExpiresAt }));
            return key;
        }
    }

    public PublisherKeyRecord? GetKey(string publisherId, string keyId, string algorithm)
    { lock (_gate) return _keys.GetValueOrDefault((publisherId, keyId, algorithm)); }

    public IReadOnlyList<PublisherKeyRecord> GetKeys(string publisherId)
    { lock (_gate) return _keys.Values.Where(x => x.PublisherId == publisherId).ToArray(); }

    public void RevokeKey(string publisherId, string keyId, string algorithm, string actor, string reason)
    {
        lock (_gate)
        {
            var identity = (publisherId, keyId, algorithm);
            if (!_keys.TryGetValue(identity, out var key)) throw new PluginRegistryException("Publisher key was not found.");
            if (key.Status == PublisherKeyStatus.Revoked) return;
            _keys[identity] = key with { Status = PublisherKeyStatus.Revoked };
            AddAudit(actor, PluginRegistryAuditAction.KeyRevoked, "publisher-key", $"{publisherId}/{keyId}/{algorithm}",
                System.Text.Json.JsonSerializer.Serialize(new { reason }));
        }
    }

    public PluginReleaseRecord AddRelease(PluginReleaseRecord release, string actor)
    {
        lock (_gate)
        {
            if (_digests.ContainsKey(release.PackageSha256))
                throw new PluginRegistryException("A package with this SHA-256 digest is already registered.");
            if (_releases.Values.Any(x => x.PluginId == release.PluginId && x.Version == release.Version))
                throw new PluginRegistryException("This plugin version is already registered.");
            var stored = release.Copy();
            _releases.Add(stored.ReleaseId, stored);
            _digests.Add(stored.PackageSha256, stored.ReleaseId);
            AddAudit(actor, PluginRegistryAuditAction.ReleaseAccepted, "plugin-release", stored.ReleaseId.ToString("D"),
                System.Text.Json.JsonSerializer.Serialize(new { stored.PluginId, stored.Version, stored.PackageSha256 }));
            return stored.Copy();
        }
    }

    public PluginReleaseRecord? GetRelease(Guid releaseId)
    { lock (_gate) return _releases.TryGetValue(releaseId, out var release) ? release.Copy() : null; }

    public PluginReleaseRecord? GetReleaseByDigest(string sha256)
    { lock (_gate) return _digests.TryGetValue(sha256, out var id) ? _releases[id].Copy() : null; }

    public IReadOnlyList<PluginReleaseSummary> ListReleases(string? pluginId = null)
    {
        lock (_gate)
            return _releases.Values.Where(x => pluginId is null || x.PluginId == pluginId)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new PluginReleaseSummary(x.ReleaseId, x.PluginId, x.PluginCode, x.PluginName,
                    x.PublisherId, x.Version, x.PackageSha256, x.Status, x.CreatedAt, x.PublishedAt)).ToArray();
    }

    public PluginReleaseRecord ChangeReleaseStatus(Guid releaseId, PluginReleaseStatus status, string actor, string reason)
    {
        lock (_gate)
        {
            if (!_releases.TryGetValue(releaseId, out var release)) throw new PluginRegistryException("Release was not found.");
            var valid = (release.Status, status) switch
            {
                (PluginReleaseStatus.Draft, PluginReleaseStatus.Published) => true,
                (PluginReleaseStatus.Published, PluginReleaseStatus.Deprecated or PluginReleaseStatus.Revoked) => true,
                (PluginReleaseStatus.Deprecated, PluginReleaseStatus.Revoked) => true,
                _ => false
            };
            if (!valid) throw new PluginRegistryException($"Release status transition {release.Status} -> {status} is not allowed.");
            var now = DateTimeOffset.UtcNow;
            var updated = release with
            {
                Status = status,
                PublishedAt = status == PluginReleaseStatus.Published ? now : release.PublishedAt,
                StatusChangedAt = now
            };
            _releases[releaseId] = updated;
            var action = status switch
            {
                PluginReleaseStatus.Published => PluginRegistryAuditAction.ReleasePublished,
                PluginReleaseStatus.Deprecated => PluginRegistryAuditAction.ReleaseDeprecated,
                _ => PluginRegistryAuditAction.ReleaseRevoked
            };
            AddAudit(actor, action, "plugin-release", releaseId.ToString("D"),
                System.Text.Json.JsonSerializer.Serialize(new { reason, from = release.Status, to = status }));
            return updated.Copy();
        }
    }

    public IReadOnlyList<PluginRegistryAuditRecord> GetAudit(string? subjectId = null)
    { lock (_gate) return _audit.Where(x => subjectId is null || x.SubjectId == subjectId).ToArray(); }

    private void AddAudit(string actor, PluginRegistryAuditAction action, string subjectType, string subjectId, string details) =>
        _audit.Add(new PluginRegistryAuditRecord(Guid.NewGuid(), actor, action, subjectType, subjectId, details, DateTimeOffset.UtcNow));
}
