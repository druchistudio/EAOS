namespace EAOS.DruChi.Studio.Domain;

public enum ContentRevisionState
{
    Draft = 1,
    InReview = 2,
    Approved = 3,
    Published = 4,
    Rejected = 5,
    Superseded = 6
}

public sealed record ContentRevision
{
    private ContentRevision(Guid id, Guid websiteId, Guid pageId, int revisionNumber, string contentSnapshotJson, ContentRevisionState state, DateTimeOffset createdAtUtc, string createdBy)
    {
        Id = id;
        WebsiteId = websiteId;
        PageId = pageId;
        RevisionNumber = revisionNumber;
        ContentSnapshotJson = contentSnapshotJson;
        State = state;
        CreatedAtUtc = createdAtUtc;
        CreatedBy = createdBy;
    }

    public Guid Id { get; }
    public Guid WebsiteId { get; }
    public Guid PageId { get; }
    public int RevisionNumber { get; }
    public string ContentSnapshotJson { get; }
    public ContentRevisionState State { get; private init; }
    public DateTimeOffset CreatedAtUtc { get; }
    public string CreatedBy { get; }

    public static ContentRevision Create(Guid id, Guid websiteId, Guid pageId, int revisionNumber, string contentSnapshotJson, string createdBy, DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty || websiteId == Guid.Empty || pageId == Guid.Empty)
            throw new StudioDomainException("revision-identity-required", "Revision, website and page identifiers are required.");
        if (revisionNumber < 1) throw new StudioDomainException("revision-number-invalid", "Revision number must be positive.");
        if (string.IsNullOrWhiteSpace(contentSnapshotJson))
            throw new StudioDomainException("revision-snapshot-invalid", "Revision snapshot must contain valid JSON.");
        try
        {
            using var snapshot = System.Text.Json.JsonDocument.Parse(contentSnapshotJson);
        }
        catch (System.Text.Json.JsonException)
        {
            throw new StudioDomainException("revision-snapshot-invalid", "Revision snapshot must contain valid JSON.");
        }
        if (string.IsNullOrWhiteSpace(createdBy)) throw new StudioDomainException("revision-actor-required", "Revision creator is required.");
        return new ContentRevision(id, websiteId, pageId, revisionNumber, contentSnapshotJson, ContentRevisionState.Draft, createdAtUtc.ToUniversalTime(), createdBy.Trim());
    }

    public ContentRevision TransitionTo(ContentRevisionState next)
    {
        var allowed = State switch
        {
            ContentRevisionState.Draft => next is ContentRevisionState.InReview or ContentRevisionState.Superseded,
            ContentRevisionState.InReview => next is ContentRevisionState.Approved or ContentRevisionState.Rejected or ContentRevisionState.Draft,
            ContentRevisionState.Approved => next is ContentRevisionState.Published or ContentRevisionState.Superseded,
            ContentRevisionState.Rejected => next is ContentRevisionState.Draft or ContentRevisionState.Superseded,
            _ => false
        };
        if (!allowed) throw new StudioDomainException("revision-transition-invalid", $"Revision cannot transition from {State} to {next}.");
        return this with { State = next };
    }

    private static System.Text.Json.Utf8JsonReader CreateReader(string value) => new(System.Text.Encoding.UTF8.GetBytes(value));
}
