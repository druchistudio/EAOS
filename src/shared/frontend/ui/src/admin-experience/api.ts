import type {
  AdminApplicationPolicy,
  AdminAssetDetail,
  AdminAssetRef,
  AdminAssetSegment,
  AdminAssetSummary,
  AdminValidationReport,
  AdminVersionDto,
  AdminCatalogue,
  AdminEffectiveExperience,
  AdminFieldError,
  AdminProblem,
  AdminThemeOverrides,
  AdminTreatmentOverrides
} from "./types";

export type FetchLike = (input: string, init?: RequestInit) => Promise<Response>;

export interface AdminExperienceClientOptions {
  /** Origin of the host. An empty string means the page origin. */
  readonly baseUrl?: string;
  readonly fetch?: FetchLike;
  /** Extra headers such as an access token. Identity is decided by the server and never by the request body. */
  readonly headers?: () => Record<string, string> | Promise<Record<string, string>>;
}

/** A failed call. It keeps the ProblemDetails fields so that screens can show the server's own diagnostics. */
export class AdminExperienceError extends Error {
  readonly problem: AdminProblem;
  constructor(problem: AdminProblem) {
    super(problem.detail || problem.title);
    this.name = "AdminExperienceError";
    this.problem = problem;
  }
  get status(): number {
    return this.problem.status;
  }
  get isConflict(): boolean {
    return this.problem.status === 412 || this.problem.status === 409;
  }
  get isUnavailable(): boolean {
    return this.problem.status === 0 || this.problem.status >= 500;
  }
}

export interface Conditional<T> {
  readonly value: T;
  readonly eTag: string | null;
}

export interface NotModified {
  readonly notModified: true;
}

export function isNotModified(value: unknown): value is NotModified {
  return typeof value === "object" && value !== null && (value as NotModified).notModified === true;
}

async function problemOf(response: Response): Promise<AdminProblem> {
  let body: Record<string, unknown> = {};
  try {
    body = (await response.json()) as Record<string, unknown>;
  } catch {
    body = {};
  }
  const errors = Array.isArray(body.errors) ? (body.errors as AdminFieldError[]) : [];
  return {
    status: response.status,
    code: typeof body.code === "string" ? body.code : "ERROR",
    title: typeof body.title === "string" ? body.title : response.statusText || "Request failed",
    detail: typeof body.detail === "string" ? body.detail : "",
    errors
  };
}

function createTransport(options: AdminExperienceClientOptions) {
  const base = (options.baseUrl ?? "").replace(/\/$/, "");
  const fetcher: FetchLike = options.fetch ?? ((input, init) => fetch(input, init));
  return async function send(method: string, path: string, init: { body?: unknown; ifMatch?: string | null; ifNoneMatch?: string | null } = {}): Promise<Response> {
    const headers: Record<string, string> = { Accept: "application/json", ...(await options.headers?.()) };
    if (init.body !== undefined) headers["Content-Type"] = "application/json";
    if (init.ifMatch) headers["If-Match"] = init.ifMatch;
    if (init.ifNoneMatch) headers["If-None-Match"] = init.ifNoneMatch;
    try {
      return await fetcher(base + path, { method, headers, body: init.body === undefined ? undefined : JSON.stringify(init.body), credentials: "omit" });
    } catch (error) {
      // A network failure is reported with status 0 so that callers can fall back to cached documents.
      throw new AdminExperienceError({ status: 0, code: "NETWORK", title: "Network unavailable", detail: error instanceof Error ? error.message : "The request could not be sent.", errors: [] });
    }
  };
}

async function readJson<T>(response: Response): Promise<Conditional<T>> {
  if (!response.ok) throw new AdminExperienceError(await problemOf(response));
  return { value: (await response.json()) as T, eTag: response.headers.get("ETag") };
}

// -- Platform (SMP) catalogue ---------------------------------------------------------------------------------------

export interface CreateAssetInput {
  readonly assetType: "AdminTemplate" | "Theme" | "VisualTreatment" | "Element" | "Block" | "Section" | "PageTemplate" | "WebsiteTemplate";
  readonly assetKey: string;
  readonly name: string;
  readonly description?: string;
  readonly document: Record<string, unknown>;
  readonly references?: readonly { readonly assetType: string; readonly assetKey: string; readonly versionId: string }[];
}

export interface PublishInput {
  readonly scopeKind: "Platform" | "Applications" | "Restricted";
  readonly scopeValues?: readonly string[];
}

export interface PolicyInput {
  readonly defaultTemplate?: AdminAssetRef | null;
  readonly defaultTheme?: AdminAssetRef | null;
  readonly allowedTemplates: readonly AdminAssetRef[];
  readonly allowedThemes: readonly AdminAssetRef[];
  readonly allowedTreatments: readonly AdminAssetRef[];
  readonly allowTenantTemplateSelection: boolean;
  /** Tenants may choose a theme from the available themes. Independent of `allowTenantThemeCustomization`. */
  readonly allowTenantThemeSelection: boolean;
  /** Tenants may change typography scale, density, and colors. Independent of `allowTenantThemeSelection`. */
  readonly allowTenantThemeCustomization: boolean;
  readonly allowTenantTreatmentCustomization: boolean;
  /** Always false until a per-user preference store exists. The server refuses true. */
  readonly allowUserOverride: boolean;
}

export interface AdminAuditEntry {
  readonly id: number;
  readonly occurredAtUtc: string;
  readonly actorId: string;
  readonly action: string;
  readonly assetType?: string | null;
  readonly assetKey?: string | null;
  readonly versionId?: string | null;
  readonly scope?: string | null;
  readonly detail?: string | null;
}

/** The platform catalogue client used by Studio and the SMP screens. Every state change sends the ETag of the last read. */
export function createPlatformCatalogueClient(options: AdminExperienceClientOptions = {}) {
  const send = createTransport(options);
  const root = "/api/v1/admin-experience";
  const version = (segment: AdminAssetSegment, key: string, versionId: string) => `${root}/assets/${segment}/${encodeURIComponent(key)}/versions/${versionId}`;
  const act = async <T = AdminVersionDto>(segment: AdminAssetSegment, key: string, versionId: string, action: string, eTag: string, body?: unknown) =>
    readJson<T>(await send("POST", `${version(segment, key, versionId)}/${action}`, { ifMatch: eTag, body }));

  return {
    permissions: async () => (await readJson<{ actorId: string; permissions: string[] }>(await send("GET", `${root}/permissions`))).value,
    listAssets: async (segment?: AdminAssetSegment) => (await readJson<{ items: AdminAssetSummary[] }>(await send("GET", `${root}/assets${segment ? `?type=${segment}` : ""}`))).value.items,
    listDrafts: async () => (await readJson<{ items: AdminVersionDto[] }>(await send("GET", `${root}/drafts`))).value.items,
    getAsset: async (segment: AdminAssetSegment, key: string) => readJson<AdminAssetDetail>(await send("GET", `${root}/assets/${segment}/${encodeURIComponent(key)}`)),
    createAsset: async (input: CreateAssetInput) => readJson<AdminVersionDto>(await send("POST", `${root}/assets`, { body: input })),
    createVersion: async (segment: AdminAssetSegment, key: string, bump: "patch" | "minor" | "major") =>
      readJson<AdminVersionDto>(await send("POST", `${root}/assets/${segment}/${encodeURIComponent(key)}/versions`, { body: { bump } })),
    getVersion: async (segment: AdminAssetSegment, key: string, versionId: string) => readJson<AdminVersionDto>(await send("GET", version(segment, key, versionId))),
    updateDraft: async (segment: AdminAssetSegment, key: string, versionId: string, eTag: string, body: { name?: string; description?: string; document?: Record<string, unknown> }) =>
      readJson<AdminVersionDto>(await send("PUT", version(segment, key, versionId), { ifMatch: eTag, body })),
    deleteDraft: async (segment: AdminAssetSegment, key: string, versionId: string, eTag: string) => {
      const response = await send("DELETE", version(segment, key, versionId), { ifMatch: eTag });
      if (!response.ok) throw new AdminExperienceError(await problemOf(response));
    },
    submit: (segment: AdminAssetSegment, key: string, versionId: string, eTag: string) => act(segment, key, versionId, "submit", eTag),
    returnToDraft: (segment: AdminAssetSegment, key: string, versionId: string, eTag: string) => act(segment, key, versionId, "return", eTag),
    validate: (segment: AdminAssetSegment, key: string, versionId: string, eTag: string) => act<AdminValidationReport>(segment, key, versionId, "validate", eTag),
    publish: (segment: AdminAssetSegment, key: string, versionId: string, eTag: string, input: PublishInput) => act(segment, key, versionId, "publish", eTag, input),
    deprecate: (segment: AdminAssetSegment, key: string, versionId: string, eTag: string, input: { replacementVersionId?: string; reason?: string } = {}) =>
      act(segment, key, versionId, "deprecate", eTag, input),
    retire: (segment: AdminAssetSegment, key: string, versionId: string, eTag: string, input: { replacementVersionId?: string; reason?: string } = {}) =>
      act(segment, key, versionId, "retire", eTag, input),
    /** Published documents never change for one version id. */
    getDocument: async (versionId: string, applicationCode?: string, tenantId?: string) => {
      const query = new URLSearchParams();
      if (applicationCode) query.set("applicationCode", applicationCode);
      if (tenantId) query.set("tenantId", tenantId);
      const suffix = query.size > 0 ? `?${query}` : "";
      return readJson<{ versionId: string; checksum: string; document: Record<string, unknown> }>(await send("GET", `${root}/documents/${versionId}${suffix}`));
    },
    listApplications: async () => (await readJson<{ items: AdminApplicationPolicy[] }>(await send("GET", `${root}/applications`))).value.items,
    getPolicy: async (applicationCode: string) => readJson<AdminApplicationPolicy>(await send("GET", `${root}/applications/${encodeURIComponent(applicationCode)}/policy`)),
    putPolicy: async (applicationCode: string, eTag: string | null, input: PolicyInput) =>
      readJson<AdminApplicationPolicy>(await send("PUT", `${root}/applications/${encodeURIComponent(applicationCode)}/policy`, { ifMatch: eTag, body: input })),
    /** Revalidates with the last ETag. Returns `{ notModified: true }` when the server confirms the cached list. */
    getCatalogue: async (applicationCode: string, tenantId?: string, ifNoneMatch?: string | null): Promise<Conditional<AdminCatalogue> | NotModified> => {
      const suffix = tenantId ? `?tenantId=${encodeURIComponent(tenantId)}` : "";
      const response = await send("GET", `${root}/applications/${encodeURIComponent(applicationCode)}/catalogue${suffix}`, { ifNoneMatch });
      if (response.status === 304) return { notModified: true };
      return readJson<AdminCatalogue>(response);
    },
    readAudit: async (filter: { type?: string; key?: string; action?: string; applicationCode?: string; page?: number; pageSize?: number } = {}) => {
      const query = new URLSearchParams();
      for (const [name, value] of Object.entries(filter)) if (value !== undefined) query.set(name, String(value));
      return (await readJson<{ items: AdminAuditEntry[]; total: number }>(await send("GET", `${root}/audit${query.size > 0 ? `?${query}` : ""}`))).value;
    }
  };
}

export type PlatformCatalogueClient = ReturnType<typeof createPlatformCatalogueClient>;

// -- Tenant application ---------------------------------------------------------------------------------------------

export interface TenantAvailableAsset {
  readonly assetKey: string;
  readonly name: string;
  readonly description: string;
  readonly versions: readonly { readonly versionId: string; readonly version: string; readonly checksum: string }[];
}

export interface TenantAdminExperienceState {
  readonly applicationCode: string;
  readonly tenantId: string;
  readonly capabilities: {
    readonly templateSelection: boolean;
    readonly themeSelection: boolean;
    readonly themeCustomization: boolean;
    readonly treatmentCustomization: boolean;
    readonly userOverride: boolean;
  };
  readonly selection: unknown;
  readonly eTag: string | null;
  readonly effective: AdminEffectiveExperience & {
    readonly template: AdminEffectiveExperience["template"] & { readonly document?: Record<string, unknown> | null };
    readonly theme: AdminEffectiveExperience["theme"] & { readonly document?: Record<string, unknown> | null };
    readonly treatment?: (NonNullable<AdminEffectiveExperience["treatment"]> & { readonly document?: Record<string, unknown> | null }) | null;
  };
  readonly available: {
    readonly templates: readonly TenantAvailableAsset[];
    readonly themes: readonly TenantAvailableAsset[];
    readonly treatments: readonly TenantAvailableAsset[];
  };
  readonly upgrades: readonly {
    readonly assetType: string;
    readonly assetKey: string;
    readonly currentVersionId: string;
    readonly currentVersion: string;
    readonly targetVersionId: string;
    readonly targetVersion: string;
    readonly currentStatus: string;
  }[];
  readonly catalogueETag?: string | null;
  readonly resolvedAtUtc: string;
}

export interface TenantSelectionInput {
  readonly template?: AdminAssetRef | null;
  readonly theme?: AdminAssetRef | null;
  readonly treatment?: AdminAssetRef | null;
  readonly themeOverrides?: AdminThemeOverrides | null;
  readonly treatmentOverrides?: AdminTreatmentOverrides | null;
}

export interface TenantUpgradeInput {
  readonly assetType: "AdminTemplate" | "Theme" | "VisualTreatment";
  readonly targetVersionId: string;
  readonly acknowledgeConflicts?: boolean;
}

export interface TenantUpgradePreview {
  readonly assetType: string;
  readonly assetKey: string;
  readonly currentVersion: string;
  readonly targetVersion: string;
  readonly change: string;
  readonly canApplyWithoutLoss: boolean;
  readonly conflicts: readonly { readonly path: string; readonly code: string; readonly message: string }[];
}

/** The tenant client for one application instance. Tenant and identity are resolved by the server from the signed-in session. */
export function createTenantAdminExperienceClient(instanceId: string, applicationCode: string, options: AdminExperienceClientOptions = {}) {
  const send = createTransport(options);
  const root = `/api/v1/platform/runtime/instances/${encodeURIComponent(instanceId)}/admin-experience`;
  const query = `?applicationCode=${encodeURIComponent(applicationCode)}`;
  return {
    getState: async () => readJson<TenantAdminExperienceState>(await send("GET", `${root}/${query}`)),
    save: async (input: TenantSelectionInput, eTag: string | null) => readJson<TenantAdminExperienceState>(await send("PUT", `${root}/${query}`, { ifMatch: eTag, body: input })),
    restoreDefaults: async (eTag: string | null) => readJson<TenantAdminExperienceState>(await send("DELETE", `${root}/${query}`, { ifMatch: eTag })),
    previewUpgrade: async (input: TenantUpgradeInput) => (await readJson<TenantUpgradePreview>(await send("POST", `${root}/upgrade/preview${query}`, { body: input }))).value,
    applyUpgrade: async (input: TenantUpgradeInput, eTag: string | null) => readJson<TenantAdminExperienceState>(await send("POST", `${root}/upgrade${query}`, { ifMatch: eTag, body: input }))
  };
}

export type TenantAdminExperienceClient = ReturnType<typeof createTenantAdminExperienceClient>;
