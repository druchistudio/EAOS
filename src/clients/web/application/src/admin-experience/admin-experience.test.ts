import { describe, expect, it } from "vitest";
import contractSource from "../../../../../server/EAOS.SaaSManagement/AdminExperience/AdminExperienceModels.cs?raw";
import resolutionSource from "../../../../../server/EAOS.SaaSManagement/AdminExperience/AdminExperienceResolution.cs?raw";
import {
  ADMIN_LAYOUT_TEMPLATES,
  ADMIN_LAYOUT_TEMPLATE_VERSION,
  ADMIN_SHELL_GEOMETRY,
  LAYOUT_TEMPLATE_CONFIGURATION_KEY
} from "@eaos/ui/layout";
import { PLATFORM_DEFAULT_THEME_ID, resolveApplicationRuntime } from "@eaos/ui/runtime";
import { createAdminDocument, createDefaultThemeDefinition } from "@eaos/ui/treatment";
import {
  AdminExperienceError,
  TYPOGRAPHY_SCALE_LIMITS,
  adminCacheKeys,
  applyAdminExperience,
  createAdminExperienceCache,
  createIndexedDbDocumentStore,
  createMemoryDocumentStore,
  createPlatformCatalogueClient,
  createTenantAdminExperienceClient,
  fallbackExperience,
  type AdminCacheScope,
  type AdminMetadataStorage,
  type FetchLike,
  type TenantAdminExperienceState
} from "@eaos/ui/admin-experience";

const SCOPE: AdminCacheScope = { tenantId: "tenant-a", applicationCode: "commerce", instanceId: "inst-1" };
const OTHER_TENANT: AdminCacheScope = { tenantId: "tenant-b", applicationCode: "commerce", instanceId: "inst-1" };

function makeState(patch: Partial<{ layout: string; theme: unknown; treatment: unknown; themeOverrides: unknown; treatmentOverrides: unknown; tenantId: string; themeVersionId: string }> = {}): TenantAdminExperienceState {
  const themeDocument = patch.theme === undefined ? (createDefaultThemeDefinition() as unknown as Record<string, unknown>) : (patch.theme as Record<string, unknown> | null);
  return {
    applicationCode: "commerce",
    tenantId: patch.tenantId ?? "tenant-a",
    capabilities: { templateSelection: true, themeSelection: true, themeCustomization: true, treatmentCustomization: true, userOverride: false },
    selection: null,
    eTag: "\"abc\"",
    effective: {
      template: { assetType: "AdminTemplate", assetKey: patch.layout ?? "classic-sidebar", versionId: "11111111-1111-1111-1111-111111111111", version: "1.0.0", source: "application-default", document: { layoutTemplateId: patch.layout ?? "classic-sidebar" } },
      layoutTemplateId: patch.layout ?? "classic-sidebar",
      theme: { assetType: "Theme", assetKey: "harbor", versionId: patch.themeVersionId ?? "22222222-2222-2222-2222-222222222222", version: "1.0.0", source: "application-default", document: themeDocument },
      treatment: patch.treatment === null ? null : { assetType: "VisualTreatment", assetKey: "calm", versionId: "33333333-3333-3333-3333-333333333333", version: "1.0.0", source: "application-default", document: (patch.treatment ?? createAdminDocument()) as Record<string, unknown> },
      themeOverrides: (patch.themeOverrides ?? null) as never,
      treatmentOverrides: (patch.treatmentOverrides ?? null) as never,
      diagnostics: []
    },
    available: { templates: [], themes: [], treatments: [] },
    upgrades: [],
    catalogueETag: "\"cat\"",
    resolvedAtUtc: "2026-12-17T00:00:00Z"
  };
}

function memoryMetadata(): AdminMetadataStorage & { readonly values: Map<string, string> } {
  const values = new Map<string, string>();
  return { values, getItem: (key) => values.get(key) ?? null, setItem: (key, value) => void values.set(key, value), removeItem: (key) => void values.delete(key) };
}

function json(status: number, body: unknown, headers: Record<string, string> = {}): Response {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json", ...headers } });
}

describe("admin experience API client", () => {
  it("sends the last ETag in If-Match and never sends identity in the body", async () => {
    const calls: { url: string; init?: RequestInit }[] = [];
    const fetcher: FetchLike = async (url, init) => {
      calls.push({ url, init });
      return json(200, makeState(), { ETag: "\"next\"" });
    };
    const client = createTenantAdminExperienceClient("inst 1", "commerce", { baseUrl: "https://host.example/", fetch: fetcher });
    const saved = await client.save({ themeOverrides: { typographyScale: 1.2 } }, "\"abc\"");
    expect(saved.eTag).toBe("\"next\"");
    expect(calls[0].url).toBe("https://host.example/api/v1/platform/runtime/instances/inst%201/admin-experience/?applicationCode=commerce");
    expect((calls[0].init?.headers as Record<string, string>)["If-Match"]).toBe("\"abc\"");
    expect(calls[0].init?.body).not.toMatch(/tenantId|actorId|userId/i);
  });

  it("never sends ambient credentials: auth is a bearer header, and the hosts' CORS policies do not allow credentialed requests", async () => {
    // Found in live browser verification: credentials "include" made the browser block every cross-origin call.
    const calls: { url: string; init?: RequestInit }[] = [];
    const client = createPlatformCatalogueClient({ baseUrl: "https://saas.example", fetch: async (url, init) => { calls.push({ url, init }); return json(200, { items: [], total: 0 }); } });
    await client.listAssets("admin-templates");
    expect(calls[0].init?.credentials).toBe("omit");
  });

  it("keeps ProblemDetails and tells conflicts from outages", async () => {
    const problem = { status: 412, code: "PRECONDITION_FAILED", title: "The record changed", detail: "Reload.", errors: [{ field: "x", code: "c", message: "m" }] };
    const conflict = createPlatformCatalogueClient({ fetch: async () => json(412, problem) });
    const error = await conflict.getPolicy("commerce").catch((reason) => reason);
    expect(error).toBeInstanceOf(AdminExperienceError);
    expect(error.isConflict).toBe(true);
    expect(error.problem.errors[0].field).toBe("x");

    const offline = createPlatformCatalogueClient({ fetch: async () => Promise.reject(new TypeError("Failed to fetch")) });
    const down = await offline.listApplications().catch((reason) => reason);
    expect(down.status).toBe(0);
    expect(down.isUnavailable).toBe(true);
  });

  it("revalidates the catalogue with If-None-Match and reads 304 as not modified", async () => {
    let seen = "";
    const client = createPlatformCatalogueClient({
      fetch: async (_url, init) => {
        seen = (init?.headers as Record<string, string>)["If-None-Match"] ?? "";
        return new Response(null, { status: 304 });
      }
    });
    expect(await client.getCatalogue("commerce", undefined, "\"cat\"")).toEqual({ notModified: true });
    expect(seen).toBe("\"cat\"");
  });
});

describe("admin experience browser cache", () => {
  it("stores documents once per immutable version and keeps only small metadata in localStorage", async () => {
    const documents = createMemoryDocumentStore();
    const metadata = memoryMetadata();
    const cache = createAdminExperienceCache({ documents, metadata });
    await cache.remember(SCOPE, makeState());
    const stored = await documents.get(adminCacheKeys.document(SCOPE, "22222222-2222-2222-2222-222222222222"));
    expect(stored?.value).toMatchObject({ themeId: expect.any(String) });
    // The cached state itself holds references, not documents.
    const state = (await documents.get(adminCacheKeys.state(SCOPE)))!.value as TenantAdminExperienceState;
    expect(state.effective.theme.document).toBeNull();
    // Metadata is small and has no document.
    const meta = metadata.values.get(adminCacheKeys.metadata(SCOPE))!;
    expect(meta.length).toBeLessThan(300);
    expect(JSON.parse(meta)).toEqual({ eTag: "\"abc\"", catalogueETag: "\"cat\"", storedAtUtc: expect.any(String) });
    expect([...metadata.values.values()].join("")).not.toContain("palettes");
    expect(cache.lastEtag(SCOPE)).toBe("\"abc\"");
    // A second remember never rewrites an immutable document.
    const before = (await documents.get(adminCacheKeys.document(SCOPE, "22222222-2222-2222-2222-222222222222")))!.storedAtUtc;
    await new Promise((done) => setTimeout(done, 5));
    await cache.remember(SCOPE, makeState());
    expect((await documents.get(adminCacheKeys.document(SCOPE, "22222222-2222-2222-2222-222222222222")))!.storedAtUtc).toBe(before);
  });

  it("serves the last known good experience when the network fails, and marks it stale", async () => {
    const cache = createAdminExperienceCache({ documents: createMemoryDocumentStore(), metadata: memoryMetadata() });
    const online = await cache.load({ getState: async () => ({ value: makeState(), eTag: "\"abc\"" }) }, SCOPE);
    expect(online).toMatchObject({ source: "network", stale: false });
    const offline = await cache.load({ getState: async () => Promise.reject(new AdminExperienceError({ status: 0, code: "NETWORK", title: "", detail: "", errors: [] })) }, SCOPE);
    expect(offline.source).toBe("cache");
    expect(offline.stale).toBe(true);
    expect(offline.state?.effective.theme.document).not.toBeNull();
    const down = await cache.load({ getState: async () => Promise.reject(new AdminExperienceError({ status: 503, code: "CATALOGUE_UNAVAILABLE", title: "", detail: "", errors: [] })) }, SCOPE);
    expect(down.source).toBe("cache");
  });

  it("falls back to nothing when the cache is empty or incomplete", async () => {
    const documents = createMemoryDocumentStore();
    const cache = createAdminExperienceCache({ documents, metadata: memoryMetadata() });
    const failing = { getState: async () => Promise.reject(new AdminExperienceError({ status: 0, code: "NETWORK", title: "", detail: "", errors: [] })) };
    expect((await cache.load(failing, SCOPE)).state).toBeNull();
    await cache.remember(SCOPE, makeState());
    await documents.delete(adminCacheKeys.document(SCOPE, "22222222-2222-2222-2222-222222222222"));
    expect((await cache.load(failing, SCOPE)).state).toBeNull(); // A partial theme is never shown.
  });

  it("ends access immediately: a 401, 403, or 404 clears the cache for that scope", async () => {
    for (const status of [401, 403, 404]) {
      const documents = createMemoryDocumentStore();
      const metadata = memoryMetadata();
      const cache = createAdminExperienceCache({ documents, metadata });
      await cache.remember(SCOPE, makeState());
      const result = await cache.load({ getState: async () => Promise.reject(new AdminExperienceError({ status, code: "X", title: "", detail: "", errors: [] })) }, SCOPE);
      expect(result.state, String(status)).toBeNull();
      expect(documents.size).toBe(0);
      expect(metadata.values.size).toBe(0);
    }
  });

  it("isolates tenants: keys carry the tenant and a state for another tenant is never stored or read", async () => {
    const documents = createMemoryDocumentStore();
    const cache = createAdminExperienceCache({ documents, metadata: memoryMetadata() });
    await cache.remember(SCOPE, makeState());
    expect(await cache.readCached(OTHER_TENANT)).toBeNull();
    for (const key of await documents.keys("ax:")) expect(key.startsWith("ax:v1:tenant-a:commerce:")).toBe(true);
    // A state that belongs to another tenant is refused when written under this scope.
    await cache.remember(OTHER_TENANT, makeState({ tenantId: "tenant-a" }));
    expect(await documents.keys("ax:v1:tenant-b:")).toEqual([]);
    // Clearing one tenant leaves the other alone.
    await cache.remember(OTHER_TENANT, makeState({ tenantId: "tenant-b" }));
    await cache.clear(SCOPE);
    expect(await cache.readCached(OTHER_TENANT)).not.toBeNull();
    expect(await cache.readCached(SCOPE)).toBeNull();
  });

  it("prunes old documents and never removes the active ones", async () => {
    const documents = createMemoryDocumentStore();
    const cache = createAdminExperienceCache({ documents, metadata: null });
    for (let index = 0; index < 30; index++) await documents.put(adminCacheKeys.document(SCOPE, `old-${index}`), { value: {}, storedAtUtc: `2026-01-${String(index + 1).padStart(2, "0")}T00:00:00Z` });
    await cache.remember(SCOPE, makeState());
    const keys = await documents.keys(`${adminCacheKeys.prefix(SCOPE)}doc:`);
    expect(keys.length).toBeLessThanOrEqual(24);
    expect(keys).toContain(adminCacheKeys.document(SCOPE, "22222222-2222-2222-2222-222222222222"));
  });

  it("reports that IndexedDB is unavailable instead of failing", () => {
    expect(createIndexedDbDocumentStore(undefined)).toBeNull();
  });
});

describe("runtime adapter", () => {
  it("applies the platform fallback when nothing is available", () => {
    const applied = applyAdminExperience(null);
    expect(applied).toMatchObject({ layoutTemplateId: "classic-sidebar", theme: null, treatment: null, themeId: PLATFORM_DEFAULT_THEME_ID, source: "fallback" });
    expect(fallbackExperience().diagnostics).toEqual([]);
  });

  it("returns registered layout ids, the themeId, and the treatment unchanged when nothing is customized", () => {
    const applied = applyAdminExperience(makeState({ layout: "compact-sidebar" }));
    expect(applied.layoutTemplateId).toBe("compact-sidebar");
    expect(applied.theme).toEqual(createDefaultThemeDefinition());
    expect(applied.themeId).toBe(createDefaultThemeDefinition().themeId);
    expect(applied.treatment?.admin?.activeSlot).toBe("a");
    expect(applied.diagnostics).toEqual([]);
  });

  it("falls back to the classic sidebar for an unregistered layout and says so", () => {
    const applied = applyAdminExperience(makeState({ layout: "nebula" }));
    expect(applied.layoutTemplateId).toBe("classic-sidebar");
    expect(applied.diagnostics.map((item) => item.code)).toContain("LAYOUT_UNKNOWN");
  });

  it("applies permitted customizations to the theme and treatment only", () => {
    const applied = applyAdminExperience(makeState({ themeOverrides: { typographyScale: 1.3, density: "compact", colors: { primary: "#123456" } }, treatmentOverrides: { mode: "dark", activeSlot: "b" } }));
    expect(applied.theme?.appearances.light.typographyScale).toBe(1.3);
    expect(applied.theme?.appearances.dark.typographyScale).toBe(1.3);
    expect(applied.theme?.appearances.light.layout.density).toBe("compact");
    expect(applied.theme?.appearances.light.semantic.primary).toEqual({ source: "hex", value: "#123456" });
    expect(applied.treatment?.admin).toMatchObject({ mode: "dark", activeSlot: "b" });
    // The base documents are not mutated.
    expect(createDefaultThemeDefinition().appearances.light.typographyScale).toBe(TYPOGRAPHY_SCALE_LIMITS.default);
  });

  it("ignores forbidden typography overrides, applies the theme without them, and reports it", () => {
    const applied = applyAdminExperience(makeState({ themeOverrides: { fontSize: 22, typographyScale: 1.2 } }));
    expect(applied.diagnostics.map((item) => item.code)).toContain("TYPOGRAPHY_PROPERTY_FORBIDDEN");
    expect(applied.theme?.appearances.light.typographyScale).toBe(1);
    expect(applied.theme?.appearances.light.roles).toEqual(createDefaultThemeDefinition().appearances.light.roles);
  });

  it("uses the platform default theme when the theme document is invalid", () => {
    const broken = { ...(createDefaultThemeDefinition() as unknown as Record<string, unknown>), schemaVersion: 99 };
    const applied = applyAdminExperience(makeState({ theme: broken }));
    expect(applied.theme).toBeNull();
    expect(applied.themeId).toBe(PLATFORM_DEFAULT_THEME_ID);
    expect(applied.diagnostics.map((item) => item.code)).toContain("THEME_INVALID");
  });

  it("applies no treatment when the treatment document is unreadable", () => {
    const applied = applyAdminExperience(makeState({ treatment: { schemaVersion: 99, context: "admin" } }));
    expect(applied.treatment).toBeNull();
    expect(applied.diagnostics.map((item) => item.code)).toContain("TREATMENT_INVALID");
  });
});

describe("protected runtime is unchanged", () => {
  it("keeps the registered layout templates, their ids, and the shell geometry", () => {
    expect(ADMIN_LAYOUT_TEMPLATES.map((template) => template.id)).toEqual(["classic-sidebar", "compact-sidebar", "horizontal-navigation", "workspace-layout"]);
    expect(ADMIN_LAYOUT_TEMPLATE_VERSION).toBe("1.0.1");
    expect(LAYOUT_TEMPLATE_CONFIGURATION_KEY).toBe("admin.layout.template");
    // Reported, not changed: the governing document says 264 for the expanded sidebar and the repository has 200.
    expect(ADMIN_SHELL_GEOMETRY).toMatchObject({ topbarHeight: 48, sidebarExpanded: 200, sidebarCollapsed: 76, footerHeight: 28, rightPanelReference: 320 });
  });

  it("resolves an application runtime exactly as before and ignores the Admin Experience", () => {
    const runtime = resolveApplicationRuntime({
      identity: { code: "commerce", displayName: "Commerce" },
      navigation: [],
      navigationPresentation: "tree",
      routes: [],
      layoutTemplateId: "compact-sidebar",
      themeId: "harbor",
      panel: true
    });
    expect(runtime).toMatchObject({ layoutTemplateId: "compact-sidebar", themeId: "harbor", panel: false, navigationEmpty: true });
    expect(resolveApplicationRuntime({ identity: { code: "x", displayName: "x" }, navigation: [], navigationPresentation: "tree", routes: [], layoutTemplateId: "nebula" }).layoutTemplateId).toBe("classic-sidebar");
    expect(resolveApplicationRuntime({ identity: { code: "x", displayName: "x" }, navigation: [], navigationPresentation: "tree", routes: [] }).themeId).toBe(PLATFORM_DEFAULT_THEME_ID);
  });

  it("feeds the existing registration seam: the applied layout and theme id are valid inputs", () => {
    const applied = applyAdminExperience(makeState({ layout: "horizontal-navigation" }));
    const runtime = resolveApplicationRuntime({ identity: { code: "commerce", displayName: "Commerce" }, navigation: [], navigationPresentation: "tree", routes: [], layoutTemplateId: applied.layoutTemplateId, themeId: applied.themeId });
    expect(runtime.layoutTemplateId).toBe("horizontal-navigation");
  });
});

describe("server and client contracts agree", () => {
  const contract = contractSource;

  it("shares the typography scale limits", () => {
    const read = (name: string) => Number(new RegExp(`${name}\\s*=\\s*([0-9.]+);`).exec(contract)?.[1]);
    expect(read("TypographyScaleMin")).toBe(TYPOGRAPHY_SCALE_LIMITS.min);
    expect(read("TypographyScaleMax")).toBe(TYPOGRAPHY_SCALE_LIMITS.max);
    expect(read("TypographyScaleStep")).toBeCloseTo(TYPOGRAPHY_SCALE_LIMITS.step);
    expect(read("TypographyScaleDefault")).toBe(TYPOGRAPHY_SCALE_LIMITS.default);
  });

  it("shares the registered layout template ids and the shell runtime version", () => {
    const ids = [...contract.matchAll(/new\("([a-z-]+)", "(?:sidebar|horizontal|minimal)"/g)].map((match) => match[1]);
    expect(ids).toEqual(ADMIN_LAYOUT_TEMPLATES.map((template) => template.id));
    expect(/ShellRuntimeVersion = "([0-9.]+)"/.exec(contract)?.[1]).toBe(ADMIN_LAYOUT_TEMPLATE_VERSION);
    expect(/PlatformFallbackThemeKey = "([a-z-]+)"/.exec(contract)?.[1]).toBe(PLATFORM_DEFAULT_THEME_ID);
  });

  it("shares the tenant override surface", () => {
    const rules = resolutionSource;
    expect(/ThemeKeys = \[([^\]]+)\]/.exec(rules)?.[1].match(/"(\w+)"/g)?.map((item) => item.replaceAll("\"", ""))).toEqual(["typographyScale", "density", "colors"]);
    expect(/TreatmentKeys = \[([^\]]+)\]/.exec(rules)?.[1].match(/"(\w+)"/g)?.map((item) => item.replaceAll("\"", ""))).toEqual(["mode", "activeSlot"]);
  });
});
