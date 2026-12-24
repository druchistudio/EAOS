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
            if (snapshot.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object)
                throw new StudioDomainException("revision-snapshot-object-required", "Revision snapshot must be a JSON object.");
        }
        catch (System.Text.Json.JsonException)
        {
            throw new StudioDomainException("revision-snapshot-invalid", "Revision snapshot must contain valid JSON.");
        }
        if (string.IsNullOrWhiteSpace(createdBy)) throw new StudioDomainException("revision-actor-required", "Revision creator is required.");
        return new ContentRevision(id, websiteId, pageId, revisionNumber, contentSnapshotJson, ContentRevisionState.Draft, createdAtUtc.ToUniversalTime(), createdBy.Trim());
    }

    /// <summary>Creates a revision from tenant content plus a trusted server-generated render manifest.</summary>
    public static ContentRevision CreatePrepared(Guid id, Guid websiteId, Guid pageId, int revisionNumber,
        string contentSnapshotJson, string serverGeneratedManifestJson, string createdBy, DateTimeOffset createdAtUtc)
    {
        var snapshot = StudioRevisionSnapshot.Create(contentSnapshotJson, serverGeneratedManifestJson);
        return Create(id, websiteId, pageId, revisionNumber, snapshot.Json, createdBy, createdAtUtc);
    }

    public static ContentRevision Restore(Guid id, Guid websiteId, Guid pageId, int revisionNumber,
        string contentSnapshotJson, ContentRevisionState state, DateTimeOffset createdAtUtc, string createdBy)
    {
        if (!Enum.IsDefined(state))
            throw new StudioDomainException("revision-state-invalid", "Stored revision state is invalid.");
        return Create(id, websiteId, pageId, revisionNumber, contentSnapshotJson, createdBy, createdAtUtc) with { State = state };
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

}
