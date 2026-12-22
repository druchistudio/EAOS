using EAOS.DruChi.Studio.Domain;

namespace EAOS.DruChi.Studio.Tests;

public sealed class WebsiteDomainTests
{
    [Fact]
    public void Website_requires_tenant_and_application_instance_ownership()
    {
        var website = Website.Create(Guid.NewGuid(), " tenant-1 ", " commerce-1 ", " Storefront ", "WWW.Example.com.", DateTimeOffset.UtcNow);

        Assert.Equal("tenant-1", website.TenantId);
        Assert.Equal("commerce-1", website.ApplicationInstanceId);
        Assert.Equal("www.example.com", website.PrimaryHost);
    }

    [Fact]
    public void Website_rejects_host_with_scheme_or_path()
    {
        var error = Assert.Throws<StudioDomainException>(() =>
            Website.Create(Guid.NewGuid(), "tenant-1", "studio-1", "Website", "https://example.com/path", DateTimeOffset.UtcNow));

        Assert.Equal("website-host-invalid", error.Code);
    }

    [Theory]
    [InlineData("About", "about")]
    [InlineData("/products/kitchen/", "products/kitchen")]
    [InlineData("ABOUT_US", "about_us")]
    public void Page_slug_is_normalized(string input, string expected)
    {
        Assert.Equal(expected, WebsitePage.NormalizeSlug(input));
    }

    [Theory]
    [InlineData("products//item")]
    [InlineData("../admin")]
    [InlineData("two words")]
    [InlineData("products?sort=1")]
    public void Page_slug_rejects_unsafe_or_ambiguous_segments(string input)
    {
        Assert.Throws<StudioDomainException>(() => WebsitePage.NormalizeSlug(input));
    }

    [Fact]
    public void Page_cannot_be_its_own_parent()
    {
        var id = Guid.NewGuid();

        var error = Assert.Throws<StudioDomainException>(() =>
            WebsitePage.Create(id, Guid.NewGuid(), id, "Home", "home"));

        Assert.Equal("page-parent-cycle", error.Code);
    }

    [Fact]
    public void Section_content_must_be_a_json_object()
    {
        var error = Assert.Throws<StudioDomainException>(() =>
            WebsiteSection.Create(Guid.NewGuid(), Guid.NewGuid(), "hero", "hero.v1", 1, 0, "[1,2,3]"));

        Assert.Equal("section-content-object-required", error.Code);
    }

    [Fact]
    public void Revision_lifecycle_requires_approval_before_publication()
    {
        var revision = ContentRevision.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, """{"title":"Hello"}""", "editor-1", DateTimeOffset.UtcNow);

        var error = Assert.Throws<StudioDomainException>(() =>
            PublishedWebsiteSnapshot.Create(Guid.NewGuid(), revision, DateTimeOffset.UtcNow, "publisher-1"));

        Assert.Equal("publication-revision-not-approved", error.Code);
    }

    [Fact]
    public void Approved_revision_can_be_published_as_an_immutable_pointer()
    {
        var revision = ContentRevision.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 3, """{"title":"Hello"}""", "editor-1", DateTimeOffset.UtcNow)
            .TransitionTo(ContentRevisionState.InReview)
            .TransitionTo(ContentRevisionState.Approved);

        var snapshot = PublishedWebsiteSnapshot.Create(Guid.NewGuid(), revision, DateTimeOffset.UtcNow, "publisher-1");

        Assert.Equal(revision.Id, snapshot.RevisionId);
        Assert.Equal(revision.RevisionNumber, snapshot.RevisionNumber);
        Assert.Equal(ContentRevisionState.Approved, revision.State);
    }

    [Theory]
    [InlineData(ContentRevisionState.InReview)]
    [InlineData(ContentRevisionState.Approved)]
    [InlineData(ContentRevisionState.Published)]
    [InlineData(ContentRevisionState.Rejected)]
    [InlineData(ContentRevisionState.Superseded)]
    public void Persisted_revision_state_can_be_restored(ContentRevisionState state)
    {
        var revision = ContentRevision.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2,
            """{"title":"Persisted"}""", state, DateTimeOffset.UtcNow, "editor-1");

        Assert.Equal(state, revision.State);
    }

    [Fact]
    public void Restoring_an_undefined_revision_state_is_rejected()
    {
        Assert.Throws<StudioDomainException>(() => ContentRevision.Restore(Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), 1, """{"title":"Invalid"}""", (ContentRevisionState)999,
            DateTimeOffset.UtcNow, "editor-1"));
    }

    [Fact]
    public void Published_revision_cannot_be_returned_to_draft()
    {
        var revision = ContentRevision.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, """{"title":"Hello"}""", "editor-1", DateTimeOffset.UtcNow)
            .TransitionTo(ContentRevisionState.InReview)
            .TransitionTo(ContentRevisionState.Approved)
            .TransitionTo(ContentRevisionState.Published);

        Assert.Throws<StudioDomainException>(() => revision.TransitionTo(ContentRevisionState.Draft));
    }
    [Fact]
    public void Page_can_be_archived_without_changing_its_content_identity()
    {
        var page = WebsitePage.Create(Guid.NewGuid(), Guid.NewGuid(), null, "About", "about", 2);

        var archived = page.WithStatus(WebsitePageStatus.Archived);

        Assert.Equal(page.Id, archived.Id);
        Assert.Equal(page.WebsiteId, archived.WebsiteId);
        Assert.Equal(page.Title, archived.Title);
        Assert.Equal(WebsitePageStatus.Archived, archived.Status);
        Assert.Equal(WebsitePageStatus.Draft, page.Status);
    }

}