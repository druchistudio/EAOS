import type { LoginResult } from "@eaos/identity-ui-kit";

export const sessionTokenKey = "eaos.session.access-token";

export interface PublicHost {
  kind: string;
  applicationCode: string;
  tenantId: string | null;
  instanceId: string | null;
  hostname: string;
  availability: string;
}

export interface WorkspaceInstance {
  instanceId: string;
  organizationName: string;
  displayName: string;
  code: string;
  applicationName: string;
  availability: string;
  canOpen: boolean;
}

export interface WorkspaceOrganization {
  tenantId: string;
  organizationName: string;
  instances: WorkspaceInstance[];
}

export interface WorkspaceDiscovery {
  applicationCode: string;
  applicationName: string;
  organizations: WorkspaceOrganization[];
}

export interface OpenedWorkspace {
  instanceId: string;
  tenantId: string;
  applicationCode: string;
  applicationName: string;
  organizationName: string;
  displayName: string;
  availability: string;
}

export class LaunchApiError extends Error {
  readonly code: string;
  readonly status: number;

  constructor(status: number, code: string, message: string) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

export function readSessionToken(): string | null {
  try {
    return sessionStorage.getItem(sessionTokenKey);
  } catch {
    return null;
  }
}

export function saveSessionToken(token: string): void {
  sessionStorage.setItem(sessionTokenKey, token);
}

export function clearSessionToken(): void {
  sessionStorage.removeItem(sessionTokenKey);
}

const identityAccessKey = "eaos.identity.access";
const identityRefreshKey = "eaos.identity.refresh";
const identityRestrictedKey = "eaos.identity.restricted";

function identityKey(name: string): string {
  const host = typeof window === "undefined" ? "server" : window.location.host;
  return `${name}:${host}`;
}

export function readIdentityAccess(): string | null {
  try {
    return sessionStorage.getItem(identityKey(identityAccessKey));
  } catch {
    return null;
  }
}

export function readIdentityRefresh(): string | null {
  try {
    return sessionStorage.getItem(identityKey(identityRefreshKey));
  } catch {
    return null;
  }
}

export function readRestrictedToken(): string | null {
  try {
    return sessionStorage.getItem(identityKey(identityRestrictedKey));
  } catch {
    return null;
  }
}

export function saveIdentitySession(accessToken: string, refreshToken: string): void {
  sessionStorage.setItem(identityKey(identityAccessKey), accessToken);
  sessionStorage.setItem(identityKey(identityRefreshKey), refreshToken);
  sessionStorage.removeItem(identityKey(identityRestrictedKey));
}

export function saveRestrictedToken(token: string): void {
  sessionStorage.setItem(identityKey(identityRestrictedKey), token);
  sessionStorage.removeItem(identityKey(identityAccessKey));
  sessionStorage.removeItem(identityKey(identityRefreshKey));
}

export function clearIdentitySession(): void {
  sessionStorage.removeItem(identityKey(identityAccessKey));
  sessionStorage.removeItem(identityKey(identityRefreshKey));
  sessionStorage.removeItem(identityKey(identityRestrictedKey));
}

function endpoint(hostUrl: string, path: string): string {
  return `${hostUrl.replace(/\/$/, "")}${path}`;
}

async function send<T>(hostUrl: string, path: string, fetchImpl: typeof fetch | undefined, init: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await (fetchImpl ?? fetch)(endpoint(hostUrl, path), {
      ...init,
      headers: { Accept: "application/json", ...init.headers }
    });
  } catch {
    throw new LaunchApiError(0, "network", "Network unavailable.");
  }
  const body: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const record = typeof body === "object" && body !== null ? body as { code?: string; detail?: string } : {};
    throw new LaunchApiError(response.status, record.code ?? "request-failed", record.detail ?? "The request was rejected.");
  }
  return body as T;
}

export function resolveHost(hostUrl: string, fetchImpl?: typeof fetch): Promise<PublicHost> {
  return send<PublicHost>(hostUrl, "/api/v1/platform/onboarding/host", fetchImpl, { method: "GET" });
}

export function beginDiscovery(hostUrl: string, fetchImpl: typeof fetch | undefined, contact: string, clientId: string): Promise<{ status: string; message: string }> {
  return send(hostUrl, "/api/v1/platform/onboarding/discovery", fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ contact, clientId })
  });
}

export async function verifyDiscovery(hostUrl: string, fetchImpl: typeof fetch | undefined, contact: string, code: string, clientId: string): Promise<void> {
  const session = await send<{ sessionToken?: string }>(hostUrl, "/api/v1/platform/onboarding/discovery/verify", fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ contact, code, clientId })
  });
  if (!session.sessionToken)
    throw new LaunchApiError(401, "invalid-code", "The verification code is not valid or has expired.");
  saveSessionToken(session.sessionToken);
}

export function discoverWorkspaces(hostUrl: string, fetchImpl: typeof fetch | undefined, clientId: string): Promise<WorkspaceDiscovery> {
  const token = readSessionToken();
  return send(hostUrl, `/api/v1/platform/onboarding/workspaces?clientId=${encodeURIComponent(clientId)}`, fetchImpl, {
    method: "GET",
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
}

export function openWorkspace(hostUrl: string, fetchImpl: typeof fetch | undefined, clientId: string, instanceId: string): Promise<OpenedWorkspace> {
  const token = readSessionToken();
  return send(hostUrl, "/api/v1/platform/onboarding/workspaces/open", fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: JSON.stringify({ clientId, instanceId })
  });
}

export function openWebSession(hostUrl: string, fetchImpl?: typeof fetch): Promise<OpenedWorkspace> {
  const token = readSessionToken();
  return send(hostUrl, "/api/v1/platform/onboarding/web/session", fetchImpl, {
    method: "POST",
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
}

export function eligibleInstances(discovery: WorkspaceDiscovery): WorkspaceInstance[] {
  return discovery.organizations.flatMap((organization) => organization.instances).filter((instance) => instance.canOpen);
}

function bearer(): Record<string, string> {
  const token = readIdentityAccess() ?? readRestrictedToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

function identityResult(error: unknown): LoginResult {
  if (error instanceof LaunchApiError && error.code === "network") return { status: "offline", message: error.message };
  if (error instanceof LaunchApiError && error.code === "invalid-credentials") return { status: "rejected", message: error.message };
  if (error instanceof LaunchApiError && error.code === "account-inactive") return { status: "disabled", message: error.message };
  if (error instanceof LaunchApiError && error.code === "account-locked") return { status: "locked", message: error.message };
  if (error instanceof LaunchApiError && (error.code === "invalid-session" || error.code === "session-expired")) return { status: "expired", message: error.message };
  return { status: "error", message: error instanceof Error ? error.message : "Authentication failed." };
}

export async function signInWithPassword(hostUrl: string, fetchImpl: typeof fetch | undefined, username: string, password: string): Promise<LoginResult> {
  try {
    const body = await send<IdentityCredential>(hostUrl, "/api/v1/platform/identity/login", fetchImpl, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ username, password })
    });
    return storeCredential(body);
  } catch (error) {
    return identityResult(error);
  }
}

export async function changeIdentityPassword(hostUrl: string, fetchImpl: typeof fetch | undefined, currentPassword: string, nextPassword: string): Promise<LoginResult> {
  try {
    const body = await send<IdentityCredential>(hostUrl, "/api/v1/platform/identity/change-password", fetchImpl, {
      method: "POST",
      headers: { "Content-Type": "application/json", ...bearer() },
      body: JSON.stringify({ currentPassword, nextPassword })
    });
    return storeCredential(body);
  } catch (error) {
    return identityResult(error);
  }
}

export async function requestIdentityRecovery(hostUrl: string, fetchImpl: typeof fetch | undefined, username: string): Promise<void> {
  await send(hostUrl, "/api/v1/platform/identity/forgot-password", fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ username })
  });
}

export async function resetIdentityPassword(hostUrl: string, fetchImpl: typeof fetch | undefined, username: string, token: string, password: string): Promise<void> {
  await send(hostUrl, "/api/v1/platform/identity/reset-password", fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ username, token, password })
  });
}

export async function signOutIdentity(hostUrl: string, fetchImpl: typeof fetch | undefined): Promise<void> {
  try {
    await send(hostUrl, "/api/v1/platform/identity/logout", fetchImpl, { method: "POST", headers: bearer() });
  } finally {
    clearIdentitySession();
  }
}

export async function refreshIdentitySession(hostUrl: string, fetchImpl?: typeof fetch): Promise<boolean> {
  const refreshToken = readIdentityRefresh();
  if (!refreshToken) return false;
  try {
    const body = await send<IdentityCredential>(hostUrl, "/api/v1/platform/identity/refresh", fetchImpl, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken })
    });
    return storeCredential(body).status === "authenticated";
  } catch {
    return false;
  }
}

export function openIdentitySession(hostUrl: string, fetchImpl?: typeof fetch): Promise<{ userId: string }> {
  return send(hostUrl, "/api/v1/platform/identity/session", fetchImpl, { method: "GET", headers: bearer() });
}

interface IdentityCredential {
  status?: string;
  accessToken?: string;
  refreshToken?: string;
  restrictedToken?: string;
}

function storeCredential(body: IdentityCredential): LoginResult {
  if (body.status === "password-change-required" && body.restrictedToken) {
    saveRestrictedToken(body.restrictedToken);
    return { status: "password-change-required" };
  }
  if (body.status === "authenticated" && body.accessToken && body.refreshToken) {
    saveIdentitySession(body.accessToken, body.refreshToken);
    return { status: "authenticated" };
  }
  clearIdentitySession();
  return { status: "error", message: "The sign-in response was incomplete." };
}
