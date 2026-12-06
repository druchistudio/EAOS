using System.Buffers.Binary;

namespace EAOS.SaaSManagement.Themes;

public sealed class MemoryThemeCatalogueStore : IThemeCatalogueStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, ThemeCatalogueRead> _owners = new(StringComparer.Ordinal);
    private readonly List<ThemeAuditRow> _audits = [];
    private long _token;

    public bool DatabaseConfigured => true;
    public IReadOnlyList<ThemeAuditRow> Audits
    {
        get { lock (_gate) return _audits.ToArray(); }
    }

    public Task<IReadOnlyList<ThemeAuditRow>> ReadAuditsAsync(string ownerId, CancellationToken cancellationToken)
    {
        lock (_gate)
            return Task.FromResult<IReadOnlyList<ThemeAuditRow>>(_audits.Where(audit => audit.OwnerId == ownerId).OrderByDescending(audit => audit.OccurredAtUtc).Take(100).ToArray());
    }

    public Task<ThemeCatalogueRead> ReadAsync(string ownerId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(Copy(_owners.TryGetValue(ownerId, out var found) ? found : new ThemeCatalogueRead()));
        }
    }

    public Task<ThemeCatalogueRead?> TryWriteAsync(string ownerId, ThemeCatalogueRead before, ThemeCatalogueRead after, ThemeAuditRow audit, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var current = _owners.TryGetValue(ownerId, out var found) ? found : new ThemeCatalogueRead();
            if (!SameTokens(current, before)) return Task.FromResult<ThemeCatalogueRead?>(null);
            if (BreaksPublishedHistory(before, after))
                throw new InvalidOperationException("Published theme versions are immutable.");
            foreach (var theme in after.Themes)
            {
                var previous = before.Themes.FirstOrDefault(item => item.Id == theme.Id);
                if (previous is null || !Same(previous, theme)) theme.Token = NextToken();
            }
            foreach (var version in after.Versions)
            {
                var previous = before.Versions.FirstOrDefault(item => item.Id == version.Id);
                if (previous is null || !Same(previous, version)) version.Token = NextToken();
            }
            if (after.Assignment is not null)
            {
                var previous = before.Assignment;
                if (previous is null || previous.ThemeVersionId != after.Assignment.ThemeVersionId) after.Assignment.Token = NextToken();
                else after.Assignment.Token = previous.Token.ToArray();
            }
            _owners[ownerId] = Copy(after);
            _audits.Add(audit);
            return Task.FromResult<ThemeCatalogueRead?>(Copy(_owners[ownerId]));
        }
    }

    private byte[] NextToken()
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteInt64BigEndian(bytes, ++_token);
        return bytes;
    }

    private static bool SameTokens(ThemeCatalogueRead current, ThemeCatalogueRead before)
    {
        if (current.Themes.Count != before.Themes.Count || current.Versions.Count != before.Versions.Count) return false;
        foreach (var theme in before.Themes)
        {
            var actual = current.Themes.FirstOrDefault(item => item.Id == theme.Id);
            if (actual is null || !actual.Token.SequenceEqual(theme.Token)) return false;
        }
        foreach (var version in before.Versions)
        {
            var actual = current.Versions.FirstOrDefault(item => item.Id == version.Id);
            if (actual is null || !actual.Token.SequenceEqual(version.Token)) return false;
        }
        if ((current.Assignment is null) != (before.Assignment is null)) return false;
        if (current.Assignment is not null && before.Assignment is not null && !current.Assignment.Token.SequenceEqual(before.Assignment.Token)) return false;
        return true;
    }

    private static bool BreaksPublishedHistory(ThemeCatalogueRead before, ThemeCatalogueRead after)
    {
        foreach (var version in before.Versions.Where(item => item.Status is "Published" or "Archived"))
        {
            var next = after.Versions.FirstOrDefault(item => item.Id == version.Id);
            if (next is null) return true;
            if (!string.Equals(next.Payload, version.Payload, StringComparison.Ordinal) || next.VersionNumber != version.VersionNumber || next.ThemeDefinitionId != version.ThemeDefinitionId)
                return true;
            if (version.Status == "Archived" && next.Status != "Archived") return true;
            if (version.Status == "Published" && next.Status is not ("Published" or "Archived")) return true;
        }
        return false;
    }

    private static bool Same(ThemeRow left, ThemeRow right)
        => left.Name == right.Name && left.Description == right.Description && left.Lifecycle == right.Lifecycle
           && left.CurrentDraftVersionId == right.CurrentDraftVersionId && left.PublishedVersionId == right.PublishedVersionId
           && left.Applicability == right.Applicability;

    private static bool Same(VersionRow left, VersionRow right)
        => left.Payload == right.Payload && left.Status == right.Status && left.ValidationSummary == right.ValidationSummary
           && left.ValidationPayloadHash == right.ValidationPayloadHash && left.PublishedAtUtc == right.PublishedAtUtc;

    private static ThemeCatalogueRead Copy(ThemeCatalogueRead source)
    {
        return new ThemeCatalogueRead
        {
            Themes = source.Themes.Select(theme => new ThemeRow
            {
                Id = theme.Id, ThemeKey = theme.ThemeKey, Name = theme.Name, Description = theme.Description,
                OwnerType = theme.OwnerType, OwnerId = theme.OwnerId, PublishingScope = theme.PublishingScope,
                Applicability = theme.Applicability, Lifecycle = theme.Lifecycle, CurrentDraftVersionId = theme.CurrentDraftVersionId,
                PublishedVersionId = theme.PublishedVersionId, Token = theme.Token.ToArray(), CreatedAtUtc = theme.CreatedAtUtc,
                CreatedBy = theme.CreatedBy, UpdatedAtUtc = theme.UpdatedAtUtc, UpdatedBy = theme.UpdatedBy
            }).ToList(),
            Versions = source.Versions.Select(version => new VersionRow
            {
                Id = version.Id, ThemeDefinitionId = version.ThemeDefinitionId, VersionNumber = version.VersionNumber,
                SchemaVersion = version.SchemaVersion, ProfileVersion = version.ProfileVersion, Payload = version.Payload,
                Status = version.Status, ValidationSummary = version.ValidationSummary, ValidationPayloadHash = version.ValidationPayloadHash,
                Token = version.Token.ToArray(), CreatedAtUtc = version.CreatedAtUtc, CreatedBy = version.CreatedBy,
                PublishedAtUtc = version.PublishedAtUtc, PublishedBy = version.PublishedBy
            }).ToList(),
            Assignment = source.Assignment is null ? null : new AssignmentRow
            {
                OwnerId = source.Assignment.OwnerId, ThemeDefinitionId = source.Assignment.ThemeDefinitionId,
                ThemeVersionId = source.Assignment.ThemeVersionId, Token = source.Assignment.Token.ToArray(),
                UpdatedAtUtc = source.Assignment.UpdatedAtUtc, UpdatedBy = source.Assignment.UpdatedBy
            }
        };
    }
}

public sealed class UnconfiguredThemeCatalogueStore : IThemeCatalogueStore
{
    public bool DatabaseConfigured => false;
    public Task<IReadOnlyList<ThemeAuditRow>> ReadAuditsAsync(string ownerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ThemeAuditRow>>([]);
    public Task<ThemeCatalogueRead> ReadAsync(string ownerId, CancellationToken cancellationToken) => Task.FromResult(new ThemeCatalogueRead());
    public Task<ThemeCatalogueRead?> TryWriteAsync(string ownerId, ThemeCatalogueRead before, ThemeCatalogueRead after, ThemeAuditRow audit, CancellationToken cancellationToken)
        => Task.FromResult<ThemeCatalogueRead?>(null);
}
