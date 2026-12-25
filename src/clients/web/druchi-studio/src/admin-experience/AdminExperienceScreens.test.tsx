import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AdminExperienceScreen } from "./AdminExperienceScreens";
import { sectionVisible } from "../routing/entryPoints";
import { pathForSection, sectionForPath } from "../routing/studioRoutes";

const version = (status: string, extra: Record<string, unknown> = {}) => ({
  versionId: "11111111-1111-1111-1111-111111111111",
  assetType: "Template",
  assetKey: "finance-classic",
  version: "1.1.0",
  status,
  name: "Finance classic",
  description: "",
  checksum: "abc",
  schemaVersion: 1,
  compatibility: { runtimeMin: "1.0.0", runtimeMaxMajor: 1 },
  references: [],
  createdBy: "author",
  createdAtUtc: "2026-12-17T00:00:00Z",
  updatedAtUtc: "2026-12-17T00:00:00Z",
  eTag: '"AAAA"',
  ...extra
});

interface Call { readonly method: string; readonly url: string; readonly ifMatch: string | null; readonly body: unknown }

function stubApi(permissions: string[], versions: unknown[]) {
  const calls: Call[] = [];
  const json = (body: unknown, status = 200, eTag?: string) =>
    new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json", ...(eTag ? { ETag: eTag } : {}) } });
  vi.stubGlobal("fetch", vi.fn(async (url: string, init: RequestInit = {}) => {
    const headers = (init.headers ?? {}) as Record<string, string>;
    calls.push({ method: init.method ?? "GET", url, ifMatch: headers["If-Match"] ?? null, body: init.body ? JSON.parse(String(init.body)) : null });
    if (url.endsWith("/permissions")) return json({ actorId: "tester", permissions });
    if (url.includes("/assets?")) return json({ items: [{ assetType: "Template", assetKey: "finance-classic", name: "Finance classic", description: "", versionCount: 1, latestPublished: null, openDraft: versions[0], updatedAtUtc: "2026-12-17T00:00:00Z" }], total: 1 });
    if (url.endsWith("/assets/templates/finance-classic")) return json({ assetType: "Template", assetKey: "finance-classic", name: "Finance classic", description: "", createdBy: "author", createdAtUtc: "2026-12-17T00:00:00Z", versions });
    if (url.endsWith("/publish")) return json(version("Published"), 200, '"BBBB"');
    return json({ title: "Not found", detail: "x" }, 404);
  }));
  return calls;
}

beforeEach(() => vi.stubEnv("VITE_SAAS_MANAGEMENT_API_URL", "http://saas.test"));
afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.unstubAllEnvs(); });

describe("Admin Experience management screens", () => {
  it("explains the missing API address instead of failing silently", () => {
    vi.stubEnv("VITE_SAAS_MANAGEMENT_API_URL", "");
    render(<AdminExperienceScreen section="Admin Templates" />);
    expect(screen.getByText(/VITE_SAAS_MANAGEMENT_API_URL/)).toBeTruthy();
  });

  it("lists the server catalogue and shows only the actions the caller's permissions allow", async () => {
    stubApi(["admin-experience.catalogue.read"], [version("Draft")]);
    render(<AdminExperienceScreen section="Admin Templates" />);
    expect(await screen.findByText("finance-classic")).toBeTruthy();
    await userEvent.click(screen.getByRole("button", { name: "Version history" }));
    expect(await screen.findByText("No actions")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Publish" })).toBeNull();
    expect(screen.queryByRole("button", { name: /New template/ })).toBeNull();
  });

  it("publishes a validated version with an explicit scope and the version's own If-Match", async () => {
    const calls = stubApi(["admin-experience.catalogue.read", "admin-experience.publish"], [version("Validated")]);
    render(<AdminExperienceScreen section="Admin Templates" />);
    await userEvent.click(await screen.findByRole("button", { name: "Version history" }));
    await userEvent.selectOptions(await screen.findByLabelText("Publication scope"), "Applications");
    await userEvent.type(screen.getByLabelText("Scope values"), "commerce, academy");
    await userEvent.click(screen.getByRole("button", { name: "Publish" }));
    await waitFor(() => expect(calls.some((call) => call.url.endsWith("/publish"))).toBe(true));
    const publish = calls.find((call) => call.url.endsWith("/publish"))!;
    expect(publish.method).toBe("POST");
    expect(publish.ifMatch).toBe('"AAAA"');
    expect(publish.body).toEqual({ scopeKind: "Applications", scopeValues: ["commerce", "academy"] });
    // Publishing never writes an application policy or a tenant selection.
    expect(calls.filter((call) => call.method !== "GET" && !call.url.endsWith("/publish"))).toHaveLength(0);
  });

  it("shows a server rejection as an actionable problem", async () => {
    stubApi(["admin-experience.catalogue.read", "admin-experience.draft.write"], [version("Draft")]);
    render(<AdminExperienceScreen section="Admin Templates" />);
    expect(await screen.findByRole("button", { name: "New template" })).toBeTruthy();
    await userEvent.click(screen.getByRole("button", { name: "New template" }));
    await userEvent.type(screen.getByLabelText("Asset key"), "x");
    await userEvent.click(screen.getByRole("button", { name: "Save draft" }));
    expect(await screen.findByRole("alert")).toBeTruthy();
  });
});

describe("Admin Experience routing and entry points", () => {
  it("gives every section its own path and keeps publication management on SMP", () => {
    for (const section of ["Admin Templates", "Admin Themes", "Visual Treatments", "Publication", "Application Defaults", "Admin Audit"] as const) {
      expect(sectionForPath(pathForSection(section))).toBe(section);
      expect(sectionVisible("smp", section)).toBe(true);
    }
    expect(sectionVisible("studio", "Admin Templates")).toBe(true);
    expect(sectionVisible("studio", "Publication")).toBe(false);
    expect(sectionVisible("studio", "Application Defaults")).toBe(false);
  });
});
