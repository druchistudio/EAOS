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
});
