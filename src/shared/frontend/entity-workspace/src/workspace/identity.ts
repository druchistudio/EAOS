import type { EntityFormOperation } from "../presentation/model";

export interface TrustedWorkspaceContext {
  tenantId: string;
  applicationId: string;
  applicationInstanceId: string;
  userId: string;
  origin: string;
}

export function workspaceIdFor(context: Pick<TrustedWorkspaceContext, "tenantId" | "applicationId" | "applicationInstanceId">): string {
  return `ws:${encodeURIComponent(context.tenantId)}:${encodeURIComponent(context.applicationId)}:${encodeURIComponent(context.applicationInstanceId)}`;
}

export function workspaceTargetName(applicationId: string): string {
  return `eaos-entity-workspace:${applicationId}`;
}

export function workspaceRoute(applicationCode: string, instanceId: string): string {
  return `/applications/${applicationCode}/instances/${instanceId}/workspace`;
}

const UNSAFE_QUERY = ["access_token", "accesstoken", "token", "tenantid", "connectionstring", "password"];

export function assertWorkspaceUrlSafe(url: string): void {
  const query = url.includes("?") ? url.slice(url.indexOf("?") + 1) : "";
  const keys = query.split("&").map((part) => part.split("=")[0]?.toLowerCase() ?? "");
  if (keys.some((key) => UNSAFE_QUERY.includes(key))) {
    throw new Error("Workspace URLs cannot carry tokens, tenant authority, or connection strings.");
  }
}

export function readAuthorityFromUrl(search: string): { ignored: true; tenantId: null; accessToken: null } {
  const params = new URLSearchParams(search.startsWith("?") ? search.slice(1) : search);
  void params.get("tenantId");
  void params.get("access_token");
  return { ignored: true, tenantId: null, accessToken: null };
}

export interface FormIdentityInput {
  entityId: string;
  operation: EntityFormOperation;
  recordId?: string;
  parentContext?: string;
  reuseKey?: string;
}

export function formReuseIdentity(input: FormIdentityInput, draftId: string): string {
  if (input.operation === "create") {
    return input.reuseKey ? `create:${input.entityId}:${input.reuseKey}` : `create:${input.entityId}:${draftId}`;
  }
  const context = input.parentContext ?? "";
  return `${input.operation}:${input.entityId}:${input.recordId ?? ""}:${context}`;
}

export interface PersistedFormState {
  formInstanceId: string;
  entityId: string;
  operation: EntityFormOperation;
  recordId?: string;
  parentContext?: string;
  title: string;
  values: Record<string, unknown>;
  dirty: boolean;
}

export interface PersistedWorkspaceState {
  schemaVersion: 1;
  workspaceId: string;
  tenantId: string;
  applicationId: string;
  applicationInstanceId: string;
  activeFormId: string | null;
  forms: PersistedFormState[];
  remembered: Record<string, { maximized: boolean; x: number; y: number; width: number; height: number }>;
}

export function sanitizePersistedState(input: PersistedWorkspaceState): PersistedWorkspaceState {
  const clone = structuredClone(input);
  const record = clone as PersistedWorkspaceState & { accessToken?: unknown; connectionString?: unknown };
  delete record.accessToken;
  delete record.connectionString;
  return clone;
}

export interface WorkspaceStateStore {
  save(state: PersistedWorkspaceState): void;
  load(): PersistedWorkspaceState | null;
}

export class MemoryWorkspaceStateStore implements WorkspaceStateStore {
  private value: PersistedWorkspaceState | null = null;

  save(state: PersistedWorkspaceState): void {
    this.value = sanitizePersistedState(state);
  }

  load(): PersistedWorkspaceState | null {
    return this.value ? sanitizePersistedState(this.value) : null;
  }
}

export class SessionWorkspaceStateStore implements WorkspaceStateStore {
  constructor(
    private readonly storage: Pick<Storage, "getItem" | "setItem">,
    private readonly workspaceId: string
  ) {}

  save(state: PersistedWorkspaceState): void {
    this.storage.setItem(this.key(), JSON.stringify(sanitizePersistedState(state)));
  }

  load(): PersistedWorkspaceState | null {
    const raw = this.storage.getItem(this.key());
    if (!raw) return null;
    const parsed = JSON.parse(raw) as PersistedWorkspaceState;
    if (parsed.workspaceId !== this.workspaceId || parsed.schemaVersion !== 1) return null;
    return sanitizePersistedState(parsed);
  }

  private key(): string {
    return `eaos-workspace-state:${this.workspaceId}`;
  }
}

export function draftStorageKey(tenantId: string, userId: string, applicationInstanceId: string, formInstanceId: string): string {
  return `draft:${tenantId}:${userId}:${applicationInstanceId}:${formInstanceId}`;
}

export interface DraftExecutor {
  run(sql: string, params: Record<string, string>): void;
  get(sql: string, params: Record<string, string>): string | null;
}

export class TenantDraftStore {
  constructor(
    private readonly executor: DraftExecutor,
    private readonly scope: { tenantId: string; userId: string; applicationInstanceId: string }
  ) {}

  put(formInstanceId: string, payload: string): void {
    const params = this.params(formInstanceId, payload);
    this.executor.run(
      "INSERT INTO entity_form_draft (tenant_id, user_id, instance_id, form_instance_id, payload) VALUES (@tenant, @user, @instance, @form, @payload)",
      params
    );
  }

  get(formInstanceId: string): string | null {
    return this.executor.get(
      "SELECT payload FROM entity_form_draft WHERE tenant_id = @tenant AND user_id = @user AND instance_id = @instance AND form_instance_id = @form",
      this.params(formInstanceId)
    );
  }

  private params(formInstanceId: string, payload = ""): Record<string, string> {
    return {
      "@tenant": this.scope.tenantId,
      "@user": this.scope.userId,
      "@instance": this.scope.applicationInstanceId,
      "@form": formInstanceId,
      "@payload": payload
    };
  }
}
