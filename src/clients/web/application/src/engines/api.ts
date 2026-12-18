import { readIdentityAccess, refreshIdentitySession } from "../entry/discoveryApi";
import { isSessionAuthFailure, notifySessionExpired } from "../entry/sessionExpiry";
import { instanceIdFromRuntimePath, reconcileBoundInstance } from "../runtime/authenticationReconciliation";
import type { ListViewPreference, RuntimeDocument, RuntimeLookup, RuntimePage, RuntimeRecord, SaveBody } from "./types";

export class RuntimeApiError extends Error {
  readonly code: string;
  readonly fields: { fieldId: string; message: string }[];

  constructor(code: string, message: string, fields: { fieldId: string; message: string }[] = []) {
    super(message);
    this.name = "RuntimeApiError";
    this.code = code;
    this.fields = fields;
  }
}

let refreshInFlight: Promise<boolean> | null = null;

async function tryRefreshIdentity(hostUrl: string, fetchImpl: typeof fetch | undefined): Promise<boolean> {
  if (refreshInFlight) return refreshInFlight;
  refreshInFlight = refreshIdentitySession(hostUrl, fetchImpl).finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

export function runtimeBase(instanceId: string, applicationCode: string): string {
  return `/api/v1/platform/runtime/instances/${instanceId}?applicationCode=${encodeURIComponent(applicationCode)}`;
}

export function identityHeaders(input: {
  mode: "development" | "production";
  developmentSubject?: string;
  authorization?: string;
}): Record<string, string> {
  const authorization = input.authorization?.trim();
  if (authorization)
    return { Authorization: authorization.startsWith("Bearer ") ? authorization : `Bearer ${authorization}` };
  if (input.mode !== "development")
    return {};
  const subject = input.developmentSubject?.trim() ?? "";
  if (!/^[A-Za-z0-9][A-Za-z0-9-]{2,63}$/.test(subject))
    return {};
  return { "X-EAOS-Development-User": subject };
}

/** Development subject used when no authenticated entitlement subject is stored. */
export function developmentIdentitySubject(): string {
  const subject = import.meta.env.VITE_EAOS_DEVELOPMENT_USER ?? "dev-operator";
  const trimmed = typeof subject === "string" ? subject.trim() : "";
  return trimmed || "dev-operator";
}

function requestIdentity(): Record<string, string> {
  // Host-scoped identity only. Do not pick an arbitrary access key from another host.
  const stored = readIdentityAccess() ?? undefined;
  return identityHeaders({
    mode: import.meta.env.PROD ? "production" : "development",
    developmentSubject: developmentIdentitySubject(),
    authorization: stored
  });
}

export async function runtimeRequest<T>(hostUrl: string, path: string, fetchImpl: typeof fetch | undefined, init?: RequestInit, retried = false): Promise<T> {
  const response = await (fetchImpl ?? fetch)(`${hostUrl.replace(/\/$/, "")}${path}`, {
    ...init,
    headers: { Accept: "application/json", ...requestIdentity(), ...init?.headers }
  });
  const body: unknown = await response.json().catch(() => ({}));
  if (!response.ok) {
    const record = typeof body === "object" && body !== null ? body as { code?: string; detail?: string; title?: string; fields?: { fieldId?: string; message?: string }[] } : {};
    const fields = (record.fields ?? []).flatMap((field) => field.fieldId && field.message ? [{ fieldId: field.fieldId, message: field.message }] : []);
    const code = record.code ?? "request-failed";
    if (isSessionAuthFailure(response.status, code)) {
      if (!retried && await tryRefreshIdentity(hostUrl, fetchImpl)) {
        return runtimeRequest<T>(hostUrl, path, fetchImpl, init, true);
      }
      notifySessionExpired();
    }
    const instanceId = instanceIdFromRuntimePath(path);
    if (instanceId) reconcileBoundInstance(instanceId, code);
    throw new RuntimeApiError(code, record.detail ?? record.title ?? "The request was rejected.", fields);
  }
  return body as T;
}

export function metadataPath(instanceId: string, applicationCode: string): string {
  return `/api/v1/platform/runtime/instances/${instanceId}?applicationCode=${encodeURIComponent(applicationCode)}`;
}

export function recordsPath(instanceId: string, applicationCode: string, routeKey: string, query: { search?: string; sort?: string; direction?: string; sorts?: { id: string; direction: string }[]; group?: string; page?: number; pageSize?: number; filters?: Record<string, string> }): string {
  const params = new URLSearchParams({ applicationCode });
  if (query.search) params.set("search", query.search);
  if (query.sort) params.set("sort", query.sort);
  if (query.direction) params.set("direction", query.direction);
  if (query.sorts && query.sorts.length > 0) params.set("sorts", query.sorts.map((item) => `${item.id}:${item.direction}`).join(","));
  if (query.group) params.set("group", query.group);
  params.set("page", String(query.page ?? 1));
  params.set("pageSize", String(query.pageSize ?? 25));
  for (const [key, value] of Object.entries(query.filters ?? {})) {
    if (value) params.set(`f.${key}`, value);
  }
  return `/api/v1/platform/runtime/instances/${instanceId}/entities/${routeKey}/records?${params.toString()}`;
}

export function savePath(instanceId: string, applicationCode: string, routeKey: string, recordId?: string): string {
  const suffix = recordId ? `/${recordId}` : "";
  return `/api/v1/platform/runtime/instances/${instanceId}/entities/${routeKey}/records${suffix}?applicationCode=${encodeURIComponent(applicationCode)}`;
}

export interface RuntimeDashboardEvent {
  source: string;
  title: string;
  detail?: string | null;
}

export interface RuntimeDashboard {
  applicationCode: string;
  planName?: string | null;
  valuationMethod: string;
  productCount: number;
  lowStockCount: number;
  stockValue: string;
  purchaseCount: number;
  purchaseAmount: string;
  salesCount: number;
  salesAmount: string;
  recent: RuntimeDashboardEvent[];
}

export async function loadMetadata(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string): Promise<RuntimeDocument> {
  return runtimeRequest<RuntimeDocument>(hostUrl, metadataPath(instanceId, applicationCode), fetchImpl);
}

export async function loadDashboard(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string): Promise<RuntimeDashboard> {
  return runtimeRequest<RuntimeDashboard>(hostUrl, `/api/v1/platform/runtime/instances/${instanceId}/dashboard?applicationCode=${encodeURIComponent(applicationCode)}`, fetchImpl);
}

export async function loadRecords(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, query: { search?: string; sort?: string; direction?: string; sorts?: { id: string; direction: string }[]; group?: string; page?: number; pageSize?: number; filters?: Record<string, string> }): Promise<RuntimePage> {
  return runtimeRequest<RuntimePage>(hostUrl, recordsPath(instanceId, applicationCode, routeKey, query), fetchImpl);
}

export function listPreferencePath(instanceId: string, applicationCode: string, routeKey: string): string {
  return `/api/v1/platform/runtime/instances/${instanceId}/entities/${routeKey}/list-preferences?applicationCode=${encodeURIComponent(applicationCode)}`;
}

export async function loadListPreference(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string): Promise<ListViewPreference | null> {
  const body = await runtimeRequest<{ preference: ListViewPreference | null }>(hostUrl, listPreferencePath(instanceId, applicationCode, routeKey), fetchImpl);
  return body.preference;
}

export async function saveListPreference(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, preference: ListViewPreference): Promise<ListViewPreference> {
  const body = await runtimeRequest<{ preference: ListViewPreference }>(hostUrl, listPreferencePath(instanceId, applicationCode, routeKey), fetchImpl, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(preference)
  });
  return body.preference;
}

export async function deleteRecord(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, recordId: string): Promise<void> {
  await runtimeRequest<unknown>(hostUrl, `${savePath(instanceId, applicationCode, routeKey, recordId)}`, fetchImpl, { method: "DELETE" });
}

export async function loadRecord(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, recordId: string): Promise<RuntimeRecord> {
  return runtimeRequest<RuntimeRecord>(hostUrl, `${savePath(instanceId, applicationCode, routeKey, recordId)}`, fetchImpl);
}

export async function saveRecord(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, body: SaveBody, recordId?: string): Promise<RuntimeRecord> {
  return runtimeRequest<RuntimeRecord>(hostUrl, savePath(instanceId, applicationCode, routeKey, recordId), fetchImpl, {
    method: recordId ? "PUT" : "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
}

export async function runCommand(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, commandId: string, body: SaveBody): Promise<RuntimeRecord> {
  return runtimeRequest<RuntimeRecord>(hostUrl, `/api/v1/platform/runtime/instances/${instanceId}/entities/${routeKey}/commands/${commandId}?applicationCode=${encodeURIComponent(applicationCode)}`, fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
}

export async function loadEntitlement(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string): Promise<Record<string, unknown>> {
  return runtimeRequest(hostUrl, `/api/v1/platform/runtime/instances/${instanceId}/entitlement?applicationCode=${encodeURIComponent(applicationCode)}`, fetchImpl);
}

export async function loadVerificationKey(hostUrl: string, fetchImpl: typeof fetch | undefined): Promise<{ keyId: string; publicKey: string; keys?: { keyId: string; publicKey: string; status: string }[] }> {
  return runtimeRequest(hostUrl, "/api/v1/platform/entitlements/verification-key", fetchImpl);
}

export async function loadLookups(hostUrl: string, fetchImpl: typeof fetch | undefined, instanceId: string, applicationCode: string, routeKey: string, fieldId: string): Promise<RuntimeLookup[]> {
  const body = await runtimeRequest<{ items: RuntimeLookup[] }>(hostUrl, `/api/v1/platform/runtime/instances/${instanceId}/entities/${routeKey}/lookups/${fieldId}?applicationCode=${encodeURIComponent(applicationCode)}`, fetchImpl);
  return body.items;
}
