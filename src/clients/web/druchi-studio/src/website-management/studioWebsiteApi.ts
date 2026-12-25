import { smpAccessToken } from "../auth/SmpSignIn";

export interface StudioWebsite {
  id: string;
  tenantId: string;
  applicationInstanceId: string;
  name: string;
  primaryHost: string;
  createdAtUtc: string;
}
export interface StudioPage {
  id: string;
  websiteId: string;
  parentPageId: string | null;
  title: string;
  slug: string;
  sortOrder: number;
  status: string;
}
export interface StudioWebsiteScope { instanceId: string; applicationCode: string; }
export interface StudioPageInput { title: string; slug: string; parentPageId: string | null; sortOrder: number; }
export class StudioWebsiteApiError extends Error {
  constructor(message: string, readonly status: number) { super(message); }
}
export function createStudioWebsiteApi(baseUrl: string, fetchImpl: typeof fetch = fetch) {
  async function send<T>(path: string, method: string, body?: unknown): Promise<T> {
    const token = smpAccessToken();
    if (!token) throw new StudioWebsiteApiError("Sign in to the EAOS SMP session before managing tenant websites.", 401);
    let response: Response;
    try {
      response = await fetchImpl(`${baseUrl.replace(/\/$/, "")}${path}`, {
        method,
        headers: { Accept: "application/json", Authorization: `Bearer ${token}`, ...(body === undefined ? {} : { "Content-Type": "application/json" }) },
        ...(body === undefined ? {} : { body: JSON.stringify(body) })
      });
    } catch { throw new StudioWebsiteApiError("EAOS.Host cannot be reached.", 0); }
    if (response.status === 204) return undefined as T;
    const payload = await response.json().catch(() => null) as (T & { detail?: string; title?: string }) | null;
    if (!response.ok) throw new StudioWebsiteApiError(payload?.detail || payload?.title || `Studio request failed (HTTP ${response.status}).`, response.status);
    if (payload === null) throw new StudioWebsiteApiError("EAOS.Host returned an empty response.", response.status);
    return payload as T;
  }
  const base = (scope: StudioWebsiteScope) => `/api/v1/studio/instances/${encodeURIComponent(scope.instanceId)}`;
  const query = (scope: StudioWebsiteScope) => `?applicationCode=${encodeURIComponent(scope.applicationCode)}`;
  const pages = (scope: StudioWebsiteScope, websiteId: string) => `${base(scope)}/websites/${encodeURIComponent(websiteId)}/pages`;
  const pagePath = (scope: StudioWebsiteScope, websiteId: string, pageId: string) => `${pages(scope, websiteId)}/${encodeURIComponent(pageId)}`;
  const page = (scope: StudioWebsiteScope, websiteId: string, pageId: string) => `${pagePath(scope, websiteId, pageId)}${query(scope)}`;
  return {
    createWebsite: (scope: StudioWebsiteScope, input: { name: string; primaryHost: string }) =>
      send<StudioWebsite>(`${base(scope)}/websites${query(scope)}`, "POST", { name: input.name, primaryHost: input.primaryHost }),
    listWebsites: (scope: StudioWebsiteScope) =>
      send<{ items: StudioWebsite[] }>(`${base(scope)}/websites${query(scope)}`, "GET"),
    getWebsite: (scope: StudioWebsiteScope, websiteId: string) =>
      send<StudioWebsite>(`${base(scope)}/websites/${encodeURIComponent(websiteId)}${query(scope)}`, "GET"),
    listPages: (scope: StudioWebsiteScope, websiteId: string) =>
      send<{ items: StudioPage[] }>(`${pages(scope, websiteId)}${query(scope)}`, "GET"),
    createPage: (scope: StudioWebsiteScope, websiteId: string, input: StudioPageInput) =>
      send<StudioPage>(`${pages(scope, websiteId)}${query(scope)}`, "POST", input),
    updatePage: (scope: StudioWebsiteScope, websiteId: string, pageId: string, input: StudioPageInput) =>
      send<StudioPage>(page(scope, websiteId, pageId), "PUT", input),
    archivePage: (scope: StudioWebsiteScope, websiteId: string, pageId: string) =>
      send<void>(`${pagePath(scope, websiteId, pageId)}/archive${query(scope)}`, "POST")
  };
}
