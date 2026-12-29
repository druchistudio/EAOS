import {
  DesktopWorkspaceAdapter,
  InMemoryDesktopWindowPort,
  MobileWorkspaceAdapter,
  WebWorkspaceAdapter,
  assertWorkspaceUrlSafe,
  createBrowserWebTabPort,
  detectPlatform,
  resolvePresentation,
  workspaceTargetName,
  type DesktopWindowPort,
  type PresentationPlatform,
  type ResolvedEntityPresentation
} from "@eaos/entity-workspace";
import { STUDIO_AUTHORING_ENTITY_ID, studioAuthoringPresentationForEntity } from "./studioAuthoringPresentation";
export { STUDIO_AUTHORING_ENTITY_ID } from "./studioAuthoringPresentation";

export const STUDIO_AUTHORING_APPLICATION_ID = "druchi-studio";
export const STUDIO_AUTHORING_WORKSPACE_PATH = "/models/workspace";

const OPEN_STORAGE_KEY = "eaos.studio.entityAuthoring.opens.v1";
const SAVED_STORAGE_KEY = "eaos.studio.entityAuthoring.saved.v1";

export interface StudioAuthoringOpenRequest {
  requestId: string;
  operation: "create" | "edit";
  pluginId: string;
  authoredEntityId?: string;
  draftKey: string;
}

export interface StudioAuthoringSavedNotice {
  pluginId: string;
  entityId: string;
}

export interface StudioAuthoringLaunchResult {
  container: "named-tab" | "in-app-fallback" | "desktop" | "current-window";
  targetName: string;
  url: string;
  reused: boolean;
  presentation: ResolvedEntityPresentation;
}

interface LaunchEnvironment {
  platform?: PresentationPlatform;
  openWindow?: (url: string, target: string) => Window | null;
  desktop?: DesktopWindowPort;
  navigate?: (url: string) => void;
}

const listeners = new Set<(request: StudioAuthoringOpenRequest) => void>();
const savedListeners = new Set<(notice: StudioAuthoringSavedNotice) => void>();
let webPort: ReturnType<typeof createBrowserWebTabPort> | null = null;
let webAdapter: WebWorkspaceAdapter | null = null;
let desktopPort: DesktopWindowPort | null = null;

export function resetStudioAuthoringWorkspaceState(): void {
  listeners.clear();
  savedListeners.clear();
  webPort = null;
  webAdapter = null;
  desktopPort = null;
  try {
    localStorage.removeItem(OPEN_STORAGE_KEY);
    localStorage.removeItem(SAVED_STORAGE_KEY);
  } catch {
    /* Storage can be unavailable in a locked browser profile. */
  }
}

export function subscribeStudioAuthoringOpens(listener: (request: StudioAuthoringOpenRequest) => void): () => void {
  listeners.add(listener);
  for (const request of readStoredOpens()) listener(request);
  const onStorage = (event: StorageEvent) => {
    if (event.key !== OPEN_STORAGE_KEY) return;
    for (const request of readStoredOpens()) listener(request);
  };
  window.addEventListener("storage", onStorage);
  return () => {
    listeners.delete(listener);
    window.removeEventListener("storage", onStorage);
  };
}

export function subscribeStudioAuthoringSaved(listener: (notice: StudioAuthoringSavedNotice) => void): () => void {
  savedListeners.add(listener);
  const onStorage = (event: StorageEvent) => {
    if (event.key !== SAVED_STORAGE_KEY || !event.newValue) return;
    const notice = parseSavedNotice(event.newValue);
    if (notice) listener(notice);
  };
  window.addEventListener("storage", onStorage);
  return () => {
    savedListeners.delete(listener);
    window.removeEventListener("storage", onStorage);
  };
}

export function publishStudioAuthoringSaved(notice: StudioAuthoringSavedNotice): void {
  for (const listener of savedListeners) listener(notice);
  try {
    localStorage.setItem(SAVED_STORAGE_KEY, JSON.stringify(notice));
  } catch {
    /* Same-document listeners already received the notice. */
  }
}

export function studioAuthoringPresentation(operation: "create" | "edit", platform: PresentationPlatform): ResolvedEntityPresentation {
  return resolvePresentation({
    operation,
    platform,
    entity: studioAuthoringPresentationForEntity(STUDIO_AUTHORING_ENTITY_ID),
    workArea: { x: 0, y: 0, width: 1920, height: 1080 }
  });
}

export async function launchStudioEntityAuthoring(input: {
  operation: "create" | "edit";
  pluginId: string;
  authoredEntityId?: string;
}, environment: LaunchEnvironment = {}): Promise<StudioAuthoringLaunchResult> {
  if (!input.pluginId.trim())
    throw new Error("A saved plugin is required before entity authoring can open.");
  if (input.operation === "edit" && !input.authoredEntityId?.trim())
    throw new Error("Edit Entity requires the selected entity.");
  const platform = environment.platform ?? detectPlatform();
  const presentation = studioAuthoringPresentation(input.operation, platform);
  if (presentation.mode !== "workspace")
    throw new Error("Entity authoring is configured for Workspace Mode.");
  const url = STUDIO_AUTHORING_WORKSPACE_PATH;
  assertWorkspaceUrlSafe(url);
  const targetName = workspaceTargetName(STUDIO_AUTHORING_APPLICATION_ID);
  const request = enqueueOpen(input);
  const opened = await openContainer(platform, targetName, url, presentation, environment);
  if (!opened.available)
    return { container: "in-app-fallback", targetName, url, reused: false, presentation };
  return {
    container: opened.container,
    targetName,
    url,
    reused: opened.reused,
    presentation
  };
}

export function consumeStudioAuthoringOpen(requestId: string): void {
  const remaining = readStoredOpens().filter(item => item.requestId !== requestId);
  writeStoredOpens(remaining);
}

function enqueueOpen(input: { operation: "create" | "edit"; pluginId: string; authoredEntityId?: string }): StudioAuthoringOpenRequest {
  const request: StudioAuthoringOpenRequest = {
    requestId: createKey(),
    operation: input.operation,
    pluginId: input.pluginId,
    authoredEntityId: input.authoredEntityId,
    draftKey: input.operation === "create" ? createKey() : `${input.pluginId}:${input.authoredEntityId}`
  };
  const stored = readStoredOpens().filter(item => item.requestId !== request.requestId);
  stored.push(request);
  writeStoredOpens(stored);
  for (const listener of listeners) listener(request);
  return request;
}

async function openContainer(
  platform: PresentationPlatform,
  targetName: string,
  url: string,
  presentation: ResolvedEntityPresentation,
  environment: LaunchEnvironment
): Promise<{ available: boolean; reused: boolean; container: StudioAuthoringLaunchResult["container"] }> {
  if (platform === "desktop") {
    desktopPort = environment.desktop ?? desktopPort ?? new InMemoryDesktopWindowPort();
    const adapter = new DesktopWorkspaceAdapter(desktopPort);
    const result = await adapter.open({ targetName, url, window: presentation });
    return { available: result.available, reused: result.reused, container: "desktop" };
  }
  if (platform === "mobile") {
    const navigate = environment.navigate ?? ((next: string) => {
      window.history.pushState(null, "", next);
      window.dispatchEvent(new PopStateEvent("popstate"));
    });
    const adapter = new MobileWorkspaceAdapter(navigate);
    const result = await adapter.open({ targetName, url });
    return { available: result.available, reused: result.reused, container: "current-window" };
  }
  if (!webPort) {
    webPort = createBrowserWebTabPort(environment.openWindow ?? ((next, target) => window.open(next, target)));
    webAdapter = new WebWorkspaceAdapter(webPort);
  }
  const result = await webAdapter!.open({ targetName, url, window: presentation });
  return { available: result.available, reused: result.reused, container: "named-tab" };
}

function parseSavedNotice(raw: string): StudioAuthoringSavedNotice | null {
  try {
    const parsed = JSON.parse(raw) as StudioAuthoringSavedNotice;
    if (!parsed || typeof parsed.pluginId !== "string" || typeof parsed.entityId !== "string") return null;
    return { pluginId: parsed.pluginId, entityId: parsed.entityId };
  } catch {
    return null;
  }
}

function readStoredOpens(): StudioAuthoringOpenRequest[] {
  try {
    const raw = localStorage.getItem(OPEN_STORAGE_KEY);
    if (!raw) return [];
    const parsed = JSON.parse(raw) as StudioAuthoringOpenRequest[];
    if (!Array.isArray(parsed)) return [];
    return parsed.filter(item => item && typeof item.requestId === "string" && typeof item.pluginId === "string" && (item.operation === "create" || item.operation === "edit"));
  } catch {
    return [];
  }
}

function writeStoredOpens(requests: StudioAuthoringOpenRequest[]): void {
  try {
    if (requests.length === 0) localStorage.removeItem(OPEN_STORAGE_KEY);
    else localStorage.setItem(OPEN_STORAGE_KEY, JSON.stringify(requests));
  } catch {
    /* The open still reaches same-document listeners. */
  }
}

function createKey(): string {
  if (typeof crypto !== "undefined" && "randomUUID" in crypto) return crypto.randomUUID();
  return `authoring-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}
