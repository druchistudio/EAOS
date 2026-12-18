/**
 * Browser-local application favourites.
 * Scoped by authenticated user, application code, and instance.
 * This is the same lifecycle as other browser admin preferences:
 * it survives refresh and a later sign-in on this browser.
 * It is not AppConfiguration and it is not SMP Quick Actions.
 * Panel tab, theme mode, theme, and typography scale live on the same
 * scoped document so application settings stay isolated without a second store.
 */
export type FavouriteGroup = "tasks" | "reports";

export interface FavouriteEntry {
  readonly id: string;
  readonly title: string;
  readonly path: string;
}

export interface FavouriteScope {
  readonly userId: string;
  readonly applicationCode: string;
  readonly instanceId: string;
}

export type PanelTab = "actions" | "settings" | "info";
export type PanelAppearanceMode = "light" | "dark" | "system";

/** View state for the application Right Panel. Same scope and lifecycle as favourites. */
export interface PanelPreferences {
  readonly tab: PanelTab;
  readonly appearanceMode: PanelAppearanceMode;
  readonly themeId: string;
  readonly typographyScale: number;
  /** Interface zoom percent 50–200 step 5. Independent of typographyScale. */
  readonly interfaceZoom: number;
}

export interface FavouriteDocument {
  readonly tasks: readonly FavouriteEntry[];
  readonly reports: readonly FavouriteEntry[];
  readonly pinned: boolean;
  readonly panel: PanelPreferences;
}

export const FAVOURITES_KEY = "eaos.application.favourites.v1";
export const FAVOURITES_EVENT = "eaos-favourites-changed";

export const DEFAULT_PANEL_PREFERENCES: PanelPreferences = {
  tab: "actions",
  appearanceMode: "light",
  themeId: "eaos-admin-default",
  typographyScale: 1,
  interfaceZoom: 100
};

const emptyDocument: FavouriteDocument = { tasks: [], reports: [], pinned: false, panel: DEFAULT_PANEL_PREFERENCES };

export function emptyFavourites(): FavouriteDocument {
  return emptyDocument;
}

export function favouriteScope(userId: string | null | undefined, applicationCode: string, instanceId: string): FavouriteScope {
  const id = userId?.trim();
  return { userId: id && id.length > 0 ? id : "anonymous", applicationCode, instanceId };
}

export function logicalScreen(input: {
  entityId: string;
  entityName: string;
  operation: "list" | "create" | "edit" | "view";
  listPath: string;
  createPath: string;
}): { group: FavouriteGroup; entry: FavouriteEntry } {
  const report = /report/i.test(input.entityId) || /report/i.test(input.entityName);
  const group: FavouriteGroup = report ? "reports" : "tasks";
  if (input.operation === "create") {
    return { group, entry: { id: `${group}:${input.entityId}:create`, title: `New ${input.entityName}`, path: input.createPath } };
  }
  if (input.operation === "list") {
    return { group, entry: { id: `${group}:${input.entityId}:list`, title: input.entityName, path: input.listPath } };
  }
  return { group, entry: { id: `${group}:${input.entityId}:form`, title: input.entityName, path: input.listPath } };
}

export function readFavourites(scope: FavouriteScope): FavouriteDocument {
  return readStore()[scopeKey(scope)] ?? emptyDocument;
}

export function toggleFavourite(scope: FavouriteScope, group: FavouriteGroup, entry: FavouriteEntry): boolean {
  const current = readFavourites(scope);
  const list = current[group];
  const exists = list.some((item) => item.id === entry.id);
  const next = exists ? list.filter((item) => item.id !== entry.id) : [...list, sanitize(entry)];
  writeScope(scope, { ...current, [group]: next });
  return !exists;
}

export function removeFavourite(scope: FavouriteScope, group: FavouriteGroup, id: string): void {
  const current = readFavourites(scope);
  writeScope(scope, { ...current, [group]: current[group].filter((item) => item.id !== id) });
}

export function togglePanelPin(scope: FavouriteScope): boolean {
  const current = readFavourites(scope);
  const pinned = !current.pinned;
  writeScope(scope, { ...current, pinned });
  return pinned;
}

export function updatePanel(scope: FavouriteScope, patch: Partial<PanelPreferences>): PanelPreferences {
  const current = readFavourites(scope);
  const panel = normalizePanel({ ...current.panel, ...patch });
  const typographyScale = patch.typographyScale !== undefined && isPanelScale(patch.typographyScale)
    ? patch.typographyScale
    : current.panel.typographyScale;
  const interfaceZoom = patch.interfaceZoom !== undefined && isInterfaceZoom(patch.interfaceZoom)
    ? patch.interfaceZoom
    : current.panel.interfaceZoom;
  const next = { ...panel, typographyScale, interfaceZoom };
  writeScope(scope, { ...current, panel: next });
  return next;
}

function sanitize(entry: FavouriteEntry): FavouriteEntry {
  return {
    id: entry.id,
    title: entry.title.trim() || "Favourite",
    path: entry.path.split("?")[0]?.split("#")[0] ?? entry.path
  };
}

function scopeKey(scope: FavouriteScope): string {
  return [scope.userId, scope.applicationCode, scope.instanceId].map(encodeURIComponent).join("|");
}

function readStore(): Record<string, FavouriteDocument> {
  if (typeof localStorage === "undefined") return {};
  try {
    const parsed = JSON.parse(localStorage.getItem(FAVOURITES_KEY) ?? "{}") as unknown;
    if (!parsed || typeof parsed !== "object") return {};
    return Object.fromEntries(Object.entries(parsed as Record<string, unknown>).flatMap(([key, value]) => {
      const document = normalize(value);
      return document ? [[key, document]] : [];
    }));
  } catch {
    return {};
  }
}

function normalize(value: unknown): FavouriteDocument | null {
  if (!value || typeof value !== "object") return null;
  const record = value as { tasks?: unknown; reports?: unknown; pinned?: unknown; panel?: unknown };
  return {
    tasks: entries(record.tasks),
    reports: entries(record.reports),
    pinned: record.pinned === true,
    panel: normalizePanel(record.panel)
  };
}

function normalizePanel(value: unknown): PanelPreferences {
  const record = value && typeof value === "object" ? value as Partial<PanelPreferences> : {};
  const scale = typeof record.typographyScale === "number" && isPanelScale(record.typographyScale)
    ? record.typographyScale
    : DEFAULT_PANEL_PREFERENCES.typographyScale;
  const zoom = typeof record.interfaceZoom === "number" && isInterfaceZoom(record.interfaceZoom)
    ? record.interfaceZoom
    : DEFAULT_PANEL_PREFERENCES.interfaceZoom;
  return {
    tab: record.tab === "settings" || record.tab === "info" || record.tab === "actions" ? record.tab : DEFAULT_PANEL_PREFERENCES.tab,
    appearanceMode: record.appearanceMode === "dark" || record.appearanceMode === "system" || record.appearanceMode === "light"
      ? record.appearanceMode
      : DEFAULT_PANEL_PREFERENCES.appearanceMode,
    themeId: typeof record.themeId === "string" && record.themeId.trim().length > 0 ? record.themeId : DEFAULT_PANEL_PREFERENCES.themeId,
    typographyScale: scale,
    interfaceZoom: zoom
  };
}

function isInterfaceZoom(value: number): boolean {
  return Number.isInteger(value) && value >= 50 && value <= 200 && value % 5 === 0;
}

function isPanelScale(value: number): boolean {
  return value >= 0.6 && value <= 3 && Math.abs(value * 10 - Math.round(value * 10)) < 1e-6;
}

function entries(value: unknown): FavouriteEntry[] {
  if (!Array.isArray(value)) return [];
  const seen = new Set<string>();
  const result: FavouriteEntry[] = [];
  for (const item of value) {
    if (!item || typeof item !== "object") continue;
    const record = item as { id?: unknown; title?: unknown; path?: unknown };
    if (typeof record.id !== "string" || typeof record.title !== "string" || typeof record.path !== "string") continue;
    if (seen.has(record.id) || record.path.includes("?") || record.path.includes("#")) continue;
    seen.add(record.id);
    result.push({ id: record.id, title: record.title, path: record.path });
  }
  return result;
}

function writeScope(scope: FavouriteScope, document: FavouriteDocument): void {
  if (typeof localStorage === "undefined") return;
  const store = readStore();
  store[scopeKey(scope)] = {
    tasks: document.tasks.map(sanitize),
    reports: document.reports.map(sanitize),
    pinned: document.pinned,
    panel: normalizePanel(document.panel)
  };
  try {
    localStorage.setItem(FAVOURITES_KEY, JSON.stringify(store));
  } catch (reason) {
    throw new Error(reason instanceof Error && reason.message ? reason.message : "The setting could not be saved.");
  }
  window.dispatchEvent(new Event(FAVOURITES_EVENT));
}
