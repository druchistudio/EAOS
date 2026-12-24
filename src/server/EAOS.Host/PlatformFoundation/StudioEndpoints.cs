using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;
using EAOS.DruChi.Studio.Domain;

namespace EAOS.Host.PlatformFoundation;

public static class StudioEndpoints
{
    public static void MapDruChiStudio(this WebApplication app, string? corsPolicy)
    {
        app.MapGet("/api/v1/public/studio/pages/{**slug}", (HttpContext http, string? slug, StudioTenantDatabaseAccess studio) =>
        {
            try
            {
                var document = studio.GetPublicPublishedPage(
                    http.Request.Host.Value,
                    http.Request.Headers["X-Forwarded-Host"].FirstOrDefault(),
                    http.Connection.RemoteIpAddress?.ToString(),
                    slug ?? "");
                if (document is null)
                    return Results.NotFound();
                http.Response.Headers.CacheControl = "public, no-cache, max-age=0, must-revalidate";
                return Results.Ok(document);
            }
            catch (OnboardingException exception)
            {
                var body = ProblemDetailsDocument.Create(exception.Status, exception.Code, "Public Studio page not found",
                    exception.Message, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                    http.Items["eaos.correlationId"] as string);
                return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
            }
        }).AllowAnonymous();

        var group = app.MapGroup("/api/v1/studio");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapPost("/instances/{instanceId}/websites", (HttpContext http, string instanceId, string? applicationCode,
            StudioCreateWebsiteRequest request, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => Results.Created($"/api/v1/studio/instances/{instanceId}/websites",
                studio.CreateWebsite(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), request.Name, request.PrimaryHost))));

        group.MapGet("/instances/{instanceId}/websites", (HttpContext http, string instanceId,
            string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => Results.Ok(new { items = studio.ListWebsites(instanceId, RequireApplication(applicationCode), Actor(http, onboarding)) })));

        group.MapGet("/instances/{instanceId}/websites/{websiteId:guid}", (HttpContext http, string instanceId, Guid websiteId,
            string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => studio.GetWebsite(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId) is { } website
                ? Results.Ok(website) : Results.NotFound()));

        group.MapGet("/instances/{instanceId}/websites/{websiteId:guid}/pages", (HttpContext http, string instanceId, Guid websiteId,
            string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => Results.Ok(new { items = studio.ListPages(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId) })));

        group.MapPost("/instances/{instanceId}/websites/{websiteId:guid}/pages", (HttpContext http, string instanceId, Guid websiteId,
            string? applicationCode, StudioPageRequest request, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () =>
            {
                var page = WebsitePage.Create(Guid.NewGuid(), websiteId, request.ParentPageId, request.Title, request.Slug, request.SortOrder);
                studio.CreatePage(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), page);
                return Results.Created($"/api/v1/studio/instances/{instanceId}/websites/{websiteId}/pages/{page.Id}", page);
            }));

        group.MapPut("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}", (HttpContext http, string instanceId,
            Guid websiteId, Guid pageId, string? applicationCode, StudioPageRequest request, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () =>
            {
                var page = WebsitePage.Create(pageId, websiteId, request.ParentPageId, request.Title, request.Slug, request.SortOrder);
                studio.UpdatePage(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), page);
                return Results.Ok(page);
            }));

        group.MapPost("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/archive", (HttpContext http, string instanceId,
            Guid websiteId, Guid pageId, string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () =>
            {
                studio.ArchivePage(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId, pageId);
                return Results.NoContent();
            }));

        group.MapGet("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/sections", (HttpContext http,
            string instanceId, Guid websiteId, Guid pageId, string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => Results.Ok(new { items = studio.ListSections(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId, pageId) })));

        group.MapPut("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/sections/{sectionId:guid}", (HttpContext http,
            string instanceId, Guid websiteId, Guid pageId, Guid sectionId, string? applicationCode, StudioSectionRequest request,
            OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () =>
            {
                var section = WebsiteSection.Create(sectionId, pageId, request.SectionType, request.SchemaId,
                    request.SchemaVersion, request.SortOrder, request.ContentJson);
                SectionComposition? composition = null;
                if (request.VisualTreatmentId is not null || request.InteractionPresetId is not null)
                    composition = new SectionComposition(sectionId,
                        request.VisualTreatmentId is null ? null : CatalogReference.Create(request.VisualTreatmentId, request.VisualTreatmentVersion),
                        request.InteractionPresetId is null ? null : CatalogReference.Create(request.InteractionPresetId, request.InteractionPresetVersion));
                studio.SaveSection(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId, section, composition);
                return Results.Ok(section);
            }));

        group.MapGet("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/revisions", (HttpContext http,
            string instanceId, Guid websiteId, Guid pageId, string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => Results.Ok(new { items = studio.ListRevisions(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId, pageId) })));

        group.MapPost("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/revisions", async (HttpContext http,
            string instanceId, Guid websiteId, Guid pageId, string? applicationCode, OnboardingService onboarding,
            StudioTenantDatabaseAccess studio, CancellationToken cancellationToken) =>
            await ExecuteAsync(http, async () => Results.Created($"/api/v1/studio/instances/{instanceId}/websites/{websiteId}/pages/{pageId}/revisions",
                await studio.CreatePreparedRevisionAsync(instanceId, RequireApplication(applicationCode), Actor(http, onboarding),
                    websiteId, pageId, cancellationToken))));

        group.MapGet("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/revisions/{revisionId:guid}", (HttpContext http,
            string instanceId, Guid websiteId, Guid pageId, Guid revisionId, string? applicationCode, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => studio.GetRevision(instanceId, RequireApplication(applicationCode), Actor(http, onboarding), websiteId, pageId, revisionId) is { } revision
                ? Results.Ok(revision) : Results.NotFound()));

        group.MapPost("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/revisions/{revisionId:guid}/transition",
            (HttpContext http, string instanceId, Guid websiteId, Guid pageId, Guid revisionId, string? applicationCode,
                StudioRevisionTransitionRequest request, OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () =>
            {
                if (!Enum.TryParse<ContentRevisionState>(request.ExpectedState, true, out var expected)
                    || !Enum.IsDefined(expected)
                    || !Enum.TryParse<ContentRevisionState>(request.NextState, true, out var next)
                    || !Enum.IsDefined(next))
                    throw new StudioDomainException("revision-state-invalid", "Expected and next revision states must be valid.");
                return Results.Ok(studio.TransitionRevision(instanceId, RequireApplication(applicationCode), Actor(http, onboarding),
                    websiteId, pageId, revisionId, expected, next));
            }));

        group.MapPost("/instances/{instanceId}/websites/{websiteId:guid}/pages/{pageId:guid}/revisions/{revisionId:guid}/publish",
            (HttpContext http, string instanceId, Guid websiteId, Guid pageId, Guid revisionId, string? applicationCode,
                OnboardingService onboarding, StudioTenantDatabaseAccess studio) =>
            Execute(http, () => Results.Ok(studio.PublishRevision(instanceId, RequireApplication(applicationCode),
                Actor(http, onboarding), websiteId, pageId, revisionId))));
    }

    private static AccessActor Actor(HttpContext http, OnboardingService service) => RequestIdentity.Resolve(http, service);

    private static string RequireApplication(string? value) =>
        string.IsNullOrWhiteSpace(value) ? throw new OnboardingException(400, "application-code-required", "Application code is required.") : value.Trim();

    private static async Task<IResult> ExecuteAsync(HttpContext http, Func<Task<IResult>> action)
    {
        try
        {
            RequestIdentity.RejectUntrusted(http);
            return await action();
        }
        catch (StudioDomainException exception)
        {
            return Results.Problem(statusCode: 400, title: "Studio request rejected", detail: exception.Message,
                extensions: new Dictionary<string, object?> { ["code"] = exception.Code });
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(exception.Status, exception.Code, "Studio request rejected",
                exception.Message, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RequestIdentity.RejectUntrusted(http);
            return action();
        }
        catch (StudioDomainException exception)
        {
            return Results.Problem(statusCode: 400, title: "Studio request rejected", detail: exception.Message,
                extensions: new Dictionary<string, object?> { ["code"] = exception.Code });
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(exception.Status, exception.Code, "Studio request rejected",
                exception.Message, http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}

public sealed record StudioCreateWebsiteRequest(string Name, string PrimaryHost);
public sealed record StudioPageRequest(string Title, string Slug, Guid? ParentPageId, int SortOrder = 0);
public sealed record StudioSectionRequest(string SectionType, string SchemaId, int SchemaVersion, int SortOrder, string ContentJson,
    string? VisualTreatmentId = null, int VisualTreatmentVersion = 1,
    string? InteractionPresetId = null, int InteractionPresetVersion = 1);

public sealed record StudioRevisionTransitionRequest(string ExpectedState, string NextState);
