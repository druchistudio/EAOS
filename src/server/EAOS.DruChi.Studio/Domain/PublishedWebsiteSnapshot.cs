namespace EAOS.DruChi.Studio.Domain;

/// <summary>
/// Immutable publication pointer. A published snapshot references a specific approved revision;
/// draft content is never represented by this record.
/// </summary>
public sealed record PublishedWebsiteSnapshot
{
    private PublishedWebsiteSnapshot(Guid id, Guid websiteId, Guid pageId, Guid revisionId, int revisionNumber, DateTimeOffset publishedAtUtc, string publishedBy)
    {
        Id = id;
        WebsiteId = websiteId;
        PageId = pageId;
        RevisionId = revisionId;
        RevisionNumber = revisionNumber;
        PublishedAtUtc = publishedAtUtc;
        PublishedBy = publishedBy;
    }

    public Guid Id { get; }
    public Guid WebsiteId { get; }
    public Guid PageId { get; }
    public Guid RevisionId { get; }
    public int RevisionNumber { get; }
    public DateTimeOffset PublishedAtUtc { get; }
    public string PublishedBy { get; }

    public static PublishedWebsiteSnapshot Create(Guid id, ContentRevision revision, DateTimeOffset publishedAtUtc, string publishedBy)
    {
        ArgumentNullException.ThrowIfNull(revision);
        if (id == Guid.Empty) throw new StudioDomainException("publication-id-required", "A publication identifier is required.");
        if (revision.State != ContentRevisionState.Approved)
            throw new StudioDomainException("publication-revision-not-approved", "Only an approved content revision can be published.");
        if (string.IsNullOrWhiteSpace(publishedBy)) throw new StudioDomainException("publication-actor-required", "A publishing actor is required.");
        var published = revision.TransitionTo(ContentRevisionState.Published);
        return new PublishedWebsiteSnapshot(id, published.WebsiteId, published.PageId, published.Id, published.RevisionNumber, publishedAtUtc.ToUniversalTime(), publishedBy.Trim());
    }
}
