namespace EAOS.DruChi.Studio.Domain;

public enum WebsitePageStatus
{
    Draft = 1,
    Published = 2,
    Archived = 3
}

public sealed record WebsitePage
{
    private WebsitePage(Guid id, Guid websiteId, Guid? parentPageId, string title, string slug, int sortOrder, WebsitePageStatus status)
    {
        Id = id;
        WebsiteId = websiteId;
        ParentPageId = parentPageId;
        Title = title;
        Slug = slug;
        SortOrder = sortOrder;
        Status = status;
    }

    public Guid Id { get; }
    public Guid WebsiteId { get; }
    public Guid? ParentPageId { get; }
    public string Title { get; }
    public string Slug { get; }
    public int SortOrder { get; }
    public WebsitePageStatus Status { get; private init; }

    public static WebsitePage Create(Guid id, Guid websiteId, Guid? parentPageId, string title, string slug, int sortOrder = 0)
    {
        if (id == Guid.Empty) throw new StudioDomainException("page-id-required", "A page identifier is required.");
        if (websiteId == Guid.Empty) throw new StudioDomainException("website-id-required", "A website identifier is required.");
        if (parentPageId == id) throw new StudioDomainException("page-parent-cycle", "A page cannot be its own parent.");
        if (sortOrder < 0) throw new StudioDomainException("page-sort-order-invalid", "Page sort order cannot be negative.");
        title = Required(title, "page-title-required", "A page title is required.");
        if (title.Length > 160) throw new StudioDomainException("page-title-too-long", "Page title cannot exceed 160 characters.");
        slug = NormalizeSlug(slug);
        return new WebsitePage(id, websiteId, parentPageId, title, slug, sortOrder, WebsitePageStatus.Draft);
    }

    public WebsitePage WithStatus(WebsitePageStatus status)
    {
        if (!Enum.IsDefined(status)) throw new StudioDomainException("page-status-invalid", "Page status is not supported.");
        return this with { Status = status };
    }

    public static string NormalizeSlug(string value)
    {
        value = Required(value, "page-slug-required", "A page slug is required.").Trim().Trim('/');
        if (value.Length > 180 || value.Contains("//", StringComparison.Ordinal) || value.Any(char.IsWhiteSpace))
            throw new StudioDomainException("page-slug-invalid", "Page slug must be at most 180 characters and contain no whitespace or empty path segments.");
        var segments = value.Split('/');
        if (segments.Any(segment => segment is "." or ".." || segment.Length == 0))
            throw new StudioDomainException("page-slug-invalid", "Page slug contains an invalid path segment.");
        if (segments.Any(segment => segment.Any(character => !(char.IsAsciiLetterOrDigit(character) || character == '-' || character == '_'))))
            throw new StudioDomainException("page-slug-invalid", "Page slug may contain only letters, digits, hyphens, underscores and path separators.");
        return string.Join('/', segments).ToLowerInvariant();
    }

    private static string Required(string value, string code, string message)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new StudioDomainException(code, message);
        return value.Trim();
    }
}
