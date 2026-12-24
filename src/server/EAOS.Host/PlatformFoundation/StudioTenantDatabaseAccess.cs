using EAOS.DruChi.Studio.Domain;
using EAOS.DruChi.Studio.Persistence;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Host-owned adapter that opens Studio persistence against the database selected
/// by trusted EAOS instance state and actor authorization. Tenant identity is
/// sourced only from the resolved instance, never from request payloads.
/// </summary>
public sealed class StudioTenantDatabaseAccess(OnboardingService onboarding, StudioCompositionResolver compositionResolver)
{
    private readonly StudioTenantStore _store = new();

    public void EnsureSchema(string instanceId, string applicationCode, AccessActor actor)
    {
        var (_, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.website.create");
        using (connection) _store.EnsureSchema(connection);
    }

    public Website CreateWebsite(string instanceId, string applicationCode, AccessActor actor, string name, string primaryHost)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.website.create");
        using (connection)
        {
            var website = Website.Create(Guid.NewGuid(), scope.TenantId, scope.ApplicationInstanceId,
                name, primaryHost, DateTimeOffset.UtcNow);
            _store.SaveWebsite(connection, website);
            return website;
        }
    }

    public IReadOnlyList<Website> ListWebsites(string instanceId, string applicationCode, AccessActor actor)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: false, permission: "druchi-studio.website.read");
        using (connection)
            return _store.ListWebsites(connection, scope.TenantId, scope.ApplicationInstanceId);
    }

    public Website? GetWebsite(string instanceId, string applicationCode, AccessActor actor, Guid websiteId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: false, permission: "druchi-studio.website.read");
        using (connection)
            return _store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId);
    }

    public IReadOnlyList<WebsitePage> ListPages(string instanceId, string applicationCode, AccessActor actor, Guid websiteId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: false, permission: "druchi-studio.page.read");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null)
                throw new OnboardingException(404, "studio-website-not-found", "The website does not exist in this application instance.");
            return _store.ListPages(connection, websiteId);
        }
    }

    public void CreatePage(string instanceId, string applicationCode, AccessActor actor, WebsitePage page)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.page.create");
        using (connection)
        {
            if (_store.GetWebsite(connection, page.WebsiteId, scope.TenantId, scope.ApplicationInstanceId) is null)
                throw new OnboardingException(404, "studio-website-not-found", "The website does not exist in this application instance.");
            if (page.ParentPageId is Guid parentId && _store.GetPage(connection, page.WebsiteId, parentId) is null)
                throw new OnboardingException(400, "studio-parent-page-invalid", "Parent page must belong to the same website.");
            _store.SavePage(connection, page);
        }
    }

    public void UpdatePage(string instanceId, string applicationCode, AccessActor actor, WebsitePage page)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.page.update");
        using (connection)
        {
            if (_store.GetWebsite(connection, page.WebsiteId, scope.TenantId, scope.ApplicationInstanceId) is null)
                throw new OnboardingException(404, "studio-website-not-found", "The website does not exist in this application instance.");
            var existing = _store.GetPage(connection, page.WebsiteId, page.Id)
                ?? throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            _store.UpdatePage(connection, page.WithStatus(existing.Status));
        }
    }

    public void ArchivePage(string instanceId, string applicationCode, AccessActor actor, Guid websiteId, Guid pageId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.page.archive");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null)
                throw new OnboardingException(404, "studio-website-not-found", "The website does not exist in this application instance.");
            var existing = _store.GetPage(connection, websiteId, pageId)
                ?? throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            if (existing.Status == WebsitePageStatus.Archived) return;
            if (!_store.ArchivePage(connection, websiteId, pageId))
                throw new StudioDomainException("page-has-active-children", "A page with active child pages cannot be archived.");
        }
    }

    public IReadOnlyList<WebsiteSection> ListSections(string instanceId, string applicationCode, AccessActor actor, Guid websiteId, Guid pageId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: false, permission: "druchi-studio.section.read");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null
                || _store.GetPage(connection, websiteId, pageId) is null)
                throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            return _store.ListSections(connection, websiteId, pageId);
        }
    }

    public void SaveSection(string instanceId, string applicationCode, AccessActor actor, Guid websiteId,
        WebsiteSection section, SectionComposition? composition = null)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.section.create");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null
                || _store.GetPage(connection, websiteId, section.PageId) is null)
                throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            _store.SaveSection(connection, section, composition);
        }
    }

    public async Task<ContentRevision> CreatePreparedRevisionAsync(string instanceId, string applicationCode, AccessActor actor,
        Guid websiteId, Guid pageId, CancellationToken cancellationToken)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.revision.create");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null)
                throw new OnboardingException(404, "studio-website-not-found", "The website does not exist in this application instance.");
            var page = _store.GetPage(connection, websiteId, pageId)
                ?? throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            var sections = _store.ListSections(connection, websiteId, pageId);
            var manifest = await compositionResolver.BuildManifestAsync(
                sections, applicationCode, scope.TenantId, cancellationToken);
            var contentSnapshot = JsonSerializer.Serialize(new
            {
                snapshotSchemaVersion = 1,
                websiteId,
                page,
                sections
            });
            return _store.CreatePreparedRevision(connection, websiteId, pageId, contentSnapshot, manifest,
                string.IsNullOrWhiteSpace(actor.Subject) ? actor.UserId : actor.Subject, DateTimeOffset.UtcNow);
        }
    }

    public ContentRevision? GetRevision(string instanceId, string applicationCode, AccessActor actor,
        Guid websiteId, Guid pageId, Guid revisionId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: false, permission: "druchi-studio.revision.read");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null)
                return null;
            return _store.GetRevision(connection, websiteId, pageId, revisionId);
        }
    }

    public IReadOnlyList<ContentRevision> ListRevisions(string instanceId, string applicationCode, AccessActor actor,
        Guid websiteId, Guid pageId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: false, permission: "druchi-studio.revision.read");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null
                || _store.GetPage(connection, websiteId, pageId) is null)
                throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            return _store.ListRevisions(connection, websiteId, pageId);
        }
    }

    public ContentRevision TransitionRevision(string instanceId, string applicationCode, AccessActor actor,
        Guid websiteId, Guid pageId, Guid revisionId, ContentRevisionState expectedState, ContentRevisionState nextState)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.revision.review");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null
                || _store.GetPage(connection, websiteId, pageId) is null)
                throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            return _store.TransitionRevision(connection, websiteId, pageId, revisionId, expectedState, nextState);
        }
    }

    public PublishedWebsiteSnapshot PublishRevision(string instanceId, string applicationCode, AccessActor actor,
        Guid websiteId, Guid pageId, Guid revisionId)
    {
        var (scope, connection) = Open(instanceId, applicationCode, actor, write: true, permission: "druchi-studio.revision.publish");
        using (connection)
        {
            if (_store.GetWebsite(connection, websiteId, scope.TenantId, scope.ApplicationInstanceId) is null
                || _store.GetPage(connection, websiteId, pageId) is null)
                throw new OnboardingException(404, "studio-page-not-found", "The page does not exist in this website.");
            using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
            var revision = _store.GetRevision(connection, websiteId, pageId, revisionId)
                ?? throw new OnboardingException(404, "studio-revision-not-found", "The revision does not exist in this page.");
            var snapshot = PublishedWebsiteSnapshot.Create(Guid.NewGuid(), revision, DateTimeOffset.UtcNow,
                string.IsNullOrWhiteSpace(actor.Subject) ? actor.UserId : actor.Subject);
            _store.Publish(connection, transaction, snapshot);
            transaction.Commit();
            return snapshot;
        }
    }

    /// <summary>
    /// Public read path. Tenant identity and database selection come exclusively from
    /// EAOS verified-host resolution; the client supplies only a page slug.
    /// </summary>
    public StudioPublishedRenderDocument? GetPublicPublishedPage(
        string? requestHost, string? forwardedHost, string? remoteIp, string slug)
    {
        var normalizedSlug = (slug ?? "").Trim().Trim('/');
        if (normalizedSlug.Length > 300 || normalizedSlug.Contains("..", StringComparison.Ordinal)
            || normalizedSlug.Contains('\\') || normalizedSlug.Any(char.IsControl))
            throw new OnboardingException(400, "invalid-page-slug", "The page path is invalid.");

        var scope = onboarding.ResolvePublicStudioTenant(requestHost, forwardedHost, remoteIp);
        using var connection = new SqlConnection(scope.ConnectionString);
        connection.Open();
        return _store.GetPublishedRenderDocumentByHostAndSlug(
            connection, scope.TenantId, scope.ApplicationInstanceId, scope.Hostname, normalizedSlug);
    }

    private (StudioTenantDatabaseScope Scope, SqlConnection Connection) Open(
        string instanceId, string applicationCode, AccessActor actor, bool write, string permission)
    {
        ArgumentNullException.ThrowIfNull(actor);
        onboarding.Authorize(instanceId, applicationCode, actor, write ? "write" : "read", permission);
        var scope = onboarding.ResolveStudioTenantDatabase(instanceId, applicationCode, actor, write);
        var connection = new SqlConnection(scope.ConnectionString);
        try
        {
            connection.Open();
            return (scope, connection);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
