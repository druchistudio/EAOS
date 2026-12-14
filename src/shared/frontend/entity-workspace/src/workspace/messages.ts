export const WORKSPACE_MESSAGE_SCHEMA_VERSION = 1;

export const WORKSPACE_EVENT_TYPES = [
  "workspace.open.requested",
  "workspace.ready",
  "form.open.requested",
  "form.focus.requested",
  "form.dirty.changed",
  "form.save.started",
  "record.saved",
  "form.close.requested",
  "form.closed",
  "workspace.close.requested",
  "workspace.state.changed",
  "workspace.error"
] as const;

export type WorkspaceEventType = (typeof WORKSPACE_EVENT_TYPES)[number];

export interface WorkspaceMessage {
  messageId: string;
  correlationId: string;
  workspaceId: string;
  formInstanceId?: string;
  type: WorkspaceEventType;
  payload?: Record<string, unknown>;
  timestamp: string;
  schemaVersion: number;
}

const FORBIDDEN_PAYLOAD_KEYS = new Set(["accesstoken", "refreshtoken", "connectionstring", "password", "tenantid", "authorization"]);

export interface MessageValidationOptions {
  expectedWorkspaceId: string;
  expectedOrigin?: string;
  actualOrigin?: string;
}

export function validateWorkspaceMessage(input: unknown, options: MessageValidationOptions): { ok: true; message: WorkspaceMessage } | { ok: false; reason: string } {
  if (!input || typeof input !== "object") return { ok: false, reason: "Message body is missing." };
  const body = input as Partial<WorkspaceMessage> & { payload?: unknown };
  if (body.schemaVersion !== WORKSPACE_MESSAGE_SCHEMA_VERSION) return { ok: false, reason: "Unsupported message schema." };
  if (!body.messageId || !body.correlationId) return { ok: false, reason: "Message identity is required." };
  if (body.workspaceId !== options.expectedWorkspaceId) return { ok: false, reason: "Workspace identity does not match." };
  if (!body.type || !WORKSPACE_EVENT_TYPES.includes(body.type)) return { ok: false, reason: "Event type is not allowed." };
  if (options.expectedOrigin && options.actualOrigin && options.actualOrigin !== options.expectedOrigin) return { ok: false, reason: "Message origin is not accepted." };
  if (body.payload !== undefined) {
    if (!body.payload || typeof body.payload !== "object" || Array.isArray(body.payload)) return { ok: false, reason: "Payload must be an object." };
    for (const key of Object.keys(body.payload)) {
      if (FORBIDDEN_PAYLOAD_KEYS.has(key.toLowerCase())) return { ok: false, reason: "Payload cannot carry secrets or tenant authority." };
    }
  }
  return { ok: true, message: body as WorkspaceMessage };
}

export function workspaceChannelName(workspaceId: string): string {
  return `eaos-workspace:${workspaceId}`;
}

export interface WorkspaceCommunicationDeps {
  workspaceId: string;
  origin: string;
  post: (message: WorkspaceMessage) => void;
  now?: () => string;
  createId?: () => string;
}

export class WorkspaceCommunicationService {
  private readonly listeners = new Set<(message: WorkspaceMessage) => void>();
  private authorizedByMessage = false;

  constructor(private readonly deps: WorkspaceCommunicationDeps) {}

  get grantsAuthorization(): boolean {
    return this.authorizedByMessage;
  }

  publish(type: WorkspaceEventType, payload?: Record<string, unknown>, formInstanceId?: string): WorkspaceMessage {
    const message: WorkspaceMessage = {
      messageId: this.deps.createId?.() ?? crypto.randomUUID(),
      correlationId: this.deps.createId?.() ?? crypto.randomUUID(),
      workspaceId: this.deps.workspaceId,
      formInstanceId,
      type,
      payload,
      timestamp: this.deps.now?.() ?? new Date().toISOString(),
      schemaVersion: WORKSPACE_MESSAGE_SCHEMA_VERSION
    };
    this.deps.post(message);
    for (const listener of this.listeners) listener(message);
    return message;
  }

  receive(input: unknown, actualOrigin?: string): WorkspaceMessage | null {
    const result = validateWorkspaceMessage(input, {
      expectedWorkspaceId: this.deps.workspaceId,
      expectedOrigin: this.deps.origin,
      actualOrigin
    });
    if (!result.ok) return null;
    this.authorizedByMessage = false;
    for (const listener of this.listeners) listener(result.message);
    return result.message;
  }

  subscribe(listener: (message: WorkspaceMessage) => void): () => void {
    this.listeners.add(listener);
    return () => this.listeners.delete(listener);
  }
}
