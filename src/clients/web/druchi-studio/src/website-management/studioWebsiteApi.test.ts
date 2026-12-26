import { afterEach, describe, expect, it, vi } from "vitest";
import { createStudioWebsiteApi, StudioWebsiteApiError } from "./studioWebsiteApi";

describe("Studio website API", () => {
  afterEach(() => { sessionStorage.clear(); vi.unstubAllGlobals(); });
  it("sends the trusted instance scope, application code and bearer token when creating a website", async () => {
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    const fetcher = vi.fn(async () => new Response(JSON.stringify({
      id: "website-1", tenantId: "tenant-1", applicationInstanceId: "instance-1",
      name: "Storefront", primaryHost: "shop.example.com", createdAtUtc: "2026-12-22T00:00:00Z"
    }), { status: 201, headers: { "content-type": "application/json" } }));
    const api = createStudioWebsiteApi("https://localhost:5000/", fetcher as typeof fetch);
    const website = await api.createWebsite({ instanceId: "instance-1", applicationCode: "druchi-commerce" }, {
      name: "Storefront", primaryHost: "shop.example.com"
    });
    expect(website.id).toBe("website-1");
    expect(fetcher).toHaveBeenCalledWith(
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites?applicationCode=druchi-commerce",
      expect.objectContaining({
        method: "POST",
        headers: expect.objectContaining({ Authorization: "Bearer test-access-token" }),
        body: JSON.stringify({ name: "Storefront", primaryHost: "shop.example.com" })
      })
    );
  });
  it("lists websites scoped to the selected application instance", async () => {
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    const fetcher = vi.fn(async () => new Response(JSON.stringify({ items: [{
      id: "website-2", tenantId: "tenant-1", applicationInstanceId: "instance-1",
      name: "Retail storefront", primaryHost: "shop.example.com", createdAtUtc: "2026-12-22T00:00:00Z"
    }] }), { status: 200, headers: { "content-type": "application/json" } }));
    const api = createStudioWebsiteApi("https://localhost:5000", fetcher as typeof fetch);
    const result = await api.listWebsites({ instanceId: "instance-1", applicationCode: "druchi-commerce" });
    expect(result.items).toHaveLength(1);
    expect(result.items[0]?.name).toBe("Retail storefront");
    expect(fetcher).toHaveBeenCalledWith(
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "GET" })
    );
  });
  it("saves governed section content and lists sections under the selected page", async () => {
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    const section = {
      id: "section-1", pageId: "page-1", sectionType: "hero", schemaId: "website.hero", schemaVersion: 1,
      sortOrder: 0, contentJson: JSON.stringify({ compositionSchemaVersion: 1, blocks: [] })
    };
    const fetcher = vi.fn()
      .mockResolvedValueOnce(new Response(JSON.stringify({ items: [section] }), { status: 200, headers: { "content-type": "application/json" } }))
      .mockResolvedValueOnce(new Response(JSON.stringify(section), { status: 200, headers: { "content-type": "application/json" } }));
    const api = createStudioWebsiteApi("https://localhost:5000", fetcher as typeof fetch);
    const scope = { instanceId: "instance-1", applicationCode: "druchi-commerce" };
    const listed = await api.listSections(scope, "website-1", "page-1");
    expect(listed.items).toHaveLength(1);
    await api.saveSection(scope, "website-1", "page-1", "section-1", {
      sectionType: "hero", schemaId: "website.hero", schemaVersion: 1, sortOrder: 0,
      contentJson: section.contentJson
    });
    expect(fetcher).toHaveBeenNthCalledWith(1,
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites/website-1/pages/page-1/sections?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "GET" })
    );
    expect(fetcher).toHaveBeenNthCalledWith(2,
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites/website-1/pages/page-1/sections/section-1?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "PUT", body: JSON.stringify({
        sectionType: "hero", schemaId: "website.hero", schemaVersion: 1, sortOrder: 0, contentJson: section.contentJson
      }) })
    );
  });

  it("creates, transitions and publishes immutable prepared content revisions", async () => {
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    const revision = {
      id: "revision-1", websiteId: "website-1", pageId: "page-1", revisionNumber: 1,
      contentSnapshotJson: "{}", state: "Draft", createdAtUtc: "2026-12-26T00:00:00Z", createdBy: "editor"
    };
    const published = {
      id: "snapshot-1", websiteId: "website-1", pageId: "page-1", revisionId: "revision-1",
      revisionNumber: 1, publishedAtUtc: "2026-12-26T00:00:00Z", publishedBy: "editor"
    };
    const fetcher = vi.fn()
      .mockResolvedValueOnce(new Response(JSON.stringify({ items: [revision] }), { status: 200, headers: { "content-type": "application/json" } }))
      .mockResolvedValueOnce(new Response(JSON.stringify(revision), { status: 201, headers: { "content-type": "application/json" } }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ ...revision, state: "InReview" }), { status: 200, headers: { "content-type": "application/json" } }))
      .mockResolvedValueOnce(new Response(JSON.stringify(published), { status: 200, headers: { "content-type": "application/json" } }));
    const api = createStudioWebsiteApi("https://localhost:5000", fetcher as typeof fetch);
    const scope = { instanceId: "instance-1", applicationCode: "druchi-commerce" };
    expect((await api.listRevisions(scope, "website-1", "page-1")).items).toHaveLength(1);
    expect((await api.createPreparedRevision(scope, "website-1", "page-1")).id).toBe("revision-1");
    expect((await api.transitionRevision(scope, "website-1", "page-1", "revision-1", "Draft", "InReview")).state).toBe("InReview");
    expect((await api.publishRevision(scope, "website-1", "page-1", "revision-1")).revisionId).toBe("revision-1");
    expect(fetcher).toHaveBeenNthCalledWith(2,
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites/website-1/pages/page-1/revisions?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "POST" })
    );
    expect(fetcher).toHaveBeenNthCalledWith(4,
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites/website-1/pages/page-1/revisions/revision-1/publish?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "POST" })
    );
  });

  it("refuses tenant website operations without an authenticated SMP token", async () => {
    const fetcher = vi.fn();
    const api = createStudioWebsiteApi("https://localhost:5000", fetcher as typeof fetch);
    await expect(api.getWebsite({ instanceId: "instance-1", applicationCode: "druchi-commerce" }, "website-1"))
      .rejects.toBeInstanceOf(StudioWebsiteApiError);
    expect(fetcher).not.toHaveBeenCalled();
  });
  it("surfaces the host problem detail for rejected requests", async () => {
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    const fetcher = vi.fn(async () => new Response(JSON.stringify({ detail: "Application instance is not ready." }), {
      status: 409, headers: { "content-type": "application/problem+json" }
    }));
    const api = createStudioWebsiteApi("https://localhost:5000", fetcher as typeof fetch);
    await expect(api.listPages({ instanceId: "instance-1", applicationCode: "druchi-commerce" }, "website-1"))
      .rejects.toThrow("Application instance is not ready.");
  });
  it("updates page properties and archives without deleting page history", async () => {
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    const fetcher = vi.fn()
      .mockResolvedValueOnce(new Response(JSON.stringify({
        id: "page-1", websiteId: "website-1", parentPageId: "page-parent",
        title: "About us", slug: "about", sortOrder: 3, status: "Draft"
      }), { status: 200, headers: { "content-type": "application/json" } }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }));
    const api = createStudioWebsiteApi("https://localhost:5000", fetcher as typeof fetch);
    const scope = { instanceId: "instance-1", applicationCode: "druchi-commerce" };
    const updated = await api.updatePage(scope, "website-1", "page-1", {
      title: "About us", slug: "about", parentPageId: "page-parent", sortOrder: 3
    });
    expect(updated.parentPageId).toBe("page-parent");
    expect(fetcher).toHaveBeenNthCalledWith(1,
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites/website-1/pages/page-1?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "PUT" })
    );
    await expect(api.archivePage(scope, "website-1", "page-1")).resolves.toBeUndefined();
    expect(fetcher).toHaveBeenNthCalledWith(2,
      "https://localhost:5000/api/v1/studio/instances/instance-1/websites/website-1/pages/page-1/archive?applicationCode=druchi-commerce",
      expect.objectContaining({ method: "POST" })
    );
  });

});