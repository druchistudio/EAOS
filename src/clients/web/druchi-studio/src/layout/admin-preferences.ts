import type { TokenInputValue } from "@eaos/design-tokens";
import { isTypographyScale } from "@eaos/design-tokens";
import { isAdminLayoutTemplateId, type AdminLayoutTemplateId } from "@eaos/ui/layout";
import { DEFAULT_RUNTIME_THEME_ID, type RuntimeAppearanceMode } from "./runtime-theme";

/**
 * Browser-local Admin Layout preferences.
 * This is not server-side, tenant, or cross-device persistence.
 * `eaos.studio.themeTokens.prototype.v1` is still read for the legacy studio slot.
 * Theme Designer does not write that store.
 */
export const ADMIN_LAYOUT_PREFERENCES_KEY = "eaos.studio.adminLayout.preferences.v1";

/** Matches `@eaos/druchi-studio` package.json. There is no runtime version endpoint. */
export const STUDIO_RELEASE = "0.1.0";

export const ADMIN_THEMES = [
  {
    id: "light",
    label: "Light",
    description: "Canonical Admin theme. Primary #2563eb, accent #14b8a6, surface #ffffff, background #f5f7fb."
  },
  {
    id: "dark",
    label: "Dark",
    description: "Layout appearance. Primary and accent stay canonical. Background and surface use Admin context overrides."
  },
  {
    id: "studio",
    label: "Saved Theme Designer",
    description: "Legacy slot. Applies prototype token colors stored in this browser. Theme Designer does not edit that store."
  }
] as const;

export type AdminThemeId = (typeof ADMIN_THEMES)[number]["id"];

/**
 * Legacy eight-value ids. `sm` is 0.95 and is not on the 0.1 typographyScale grid.
 * Read-time mapping does not round it and does not write the preference back.
 */
const LEGACY_TYPOGRAPHY_MULTIPLIERS: Readonly<Record<string, number>> = {
  xxs: 0.8,
  xs: 0.9,
  sm: 0.95,
  md: 1,
  lg: 1.1,
  xl: 1.2,
  xxl: 1.4,
  xxxl: 1.6
};

export interface TypographyScaleRead {
  readonly scale: number;
  readonly diagnostic: "TYPOGRAPHY_SCALE_NOT_ON_STEP" | null;
  readonly legacyId: string | null;
}

export type InfoPanelTab = "actions" | "settings" | "info";

export interface StudioThemeTokens {
  primary: string;
  accent: string;
  surface: string;
  background: string;
  radius: string;
  font: string;
}

export interface AdminLayoutPreferences {
  /** Legacy slot. Read for migration only. Runtime selection uses appearanceMode. */
  themeId: AdminThemeId;
  appearanceMode: RuntimeAppearanceMode;
  themeDefinitionId: string;
  typographyScale: number;
  /** Present only while a legacy typographyId is still the stored value. */
  legacyTypographyId: string | null;
  typographyDiagnostic: "TYPOGRAPHY_SCALE_NOT_ON_STEP" | null;
  infoPanelOpen: boolean;
  infoPanelPinned: boolean;
  infoPanelTab: InfoPanelTab;
  sidebarCollapsed: boolean;
  /** Cache of the last resolved or published template. An unsaved draft is not stored here. */
  layoutTemplateId: AdminLayoutTemplateId;
}

export const defaultAdminLayoutPreferences: AdminLayoutPreferences = {
  themeId: "light",
  appearanceMode: "light",
  themeDefinitionId: DEFAULT_RUNTIME_THEME_ID,
  typographyScale: 1,
  legacyTypographyId: null,
  typographyDiagnostic: null,
  infoPanelOpen: false,
  infoPanelPinned: false,
  infoPanelTab: "actions",
  sidebarCollapsed: false,
  layoutTemplateId: "classic-sidebar"
};

export interface QuickAction {
  id: string;
  label: string;
  description: string;
  onSelect: () => void;
}

export interface StatusItem {
  id: string;
  section: "left" | "middle" | "right";
  label: string;
}

const HEX = /^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$/;

const DARK_SURFACE_OVERRIDES: Record<string, string> = {
  "color.background": "#0f172a",
  "color.surface": "#1e293b",
  "color.foreground": "#ffffff",
  "color.mutedForeground": "#cbd5e1",
  "color.placeholderForeground": "#94a3b8",
  "color.secondary": "#243044",
  "color.secondaryForeground": "#e7eef8",
  "color.input": "#3d4d66"
};

export function readLegacyTypographyScale(value: unknown): TypographyScaleRead {
  if (isRecord(value) && typeof value.typographyScale === "number" && isTypographyScale(value.typographyScale)) {
    return { scale: value.typographyScale, diagnostic: null, legacyId: null };
  }
  const legacyId = isRecord(value) && typeof value.typographyId === "string" ? value.typographyId : null;
  if (legacyId && Object.prototype.hasOwnProperty.call(LEGACY_TYPOGRAPHY_MULTIPLIERS, legacyId)) {
    const multiplier = LEGACY_TYPOGRAPHY_MULTIPLIERS[legacyId];
    if (!isTypographyScale(multiplier)) {
      return { scale: 1, diagnostic: "TYPOGRAPHY_SCALE_NOT_ON_STEP", legacyId };
    }
    return { scale: multiplier, diagnostic: null, legacyId };
  }
  return { scale: 1, diagnostic: null, legacyId: null };
}

export function readAdminLayoutPreferences(): AdminLayoutPreferences {
  try {
    const raw = localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY);
    if (!raw) return defaultAdminLayoutPreferences;
    const parsed = JSON.parse(raw) as Partial<AdminLayoutPreferences> & { typographyId?: unknown };
    const typography = readLegacyTypographyScale(parsed);
    return {
      themeId: isThemeId(parsed.themeId) ? parsed.themeId : defaultAdminLayoutPreferences.themeId,
      appearanceMode: readAppearanceMode(parsed),
      themeDefinitionId: typeof parsed.themeDefinitionId === "string" && parsed.themeDefinitionId.length > 0
        ? parsed.themeDefinitionId
        : defaultAdminLayoutPreferences.themeDefinitionId,
      typographyScale: typography.scale,
      legacyTypographyId: typography.legacyId,
      typographyDiagnostic: typography.diagnostic,
      infoPanelOpen: parsed.infoPanelOpen === true,
      infoPanelPinned: parsed.infoPanelPinned === true,
      infoPanelTab: isInfoTab(parsed.infoPanelTab) ? parsed.infoPanelTab : defaultAdminLayoutPreferences.infoPanelTab,
      sidebarCollapsed: parsed.sidebarCollapsed === true,
      layoutTemplateId: isAdminLayoutTemplateId(parsed.layoutTemplateId) ? parsed.layoutTemplateId : defaultAdminLayoutPreferences.layoutTemplateId
    };
  } catch {
    return defaultAdminLayoutPreferences;
  }
}

export function writeAdminLayoutPreferences(preferences: AdminLayoutPreferences) {
  const payload: Record<string, unknown> = {
    themeId: preferences.themeId,
    appearanceMode: preferences.appearanceMode,
    themeDefinitionId: preferences.themeDefinitionId,
    infoPanelOpen: preferences.infoPanelOpen,
    infoPanelPinned: preferences.infoPanelPinned,
    infoPanelTab: preferences.infoPanelTab,
    sidebarCollapsed: preferences.sidebarCollapsed,
    layoutTemplateId: preferences.layoutTemplateId
  };
  if (preferences.legacyTypographyId) {
    payload.typographyId = preferences.legacyTypographyId;
  } else {
    payload.typographyScale = preferences.typographyScale;
  }
  localStorage.setItem(ADMIN_LAYOUT_PREFERENCES_KEY, JSON.stringify(payload));
}

export function buildAdminContextOverrides(
  themeId: AdminThemeId,
  tokens: StudioThemeTokens
): Record<string, TokenInputValue> {
  const overrides: Record<string, TokenInputValue> = {};
  if (themeId === "dark") {
    for (const [key, value] of Object.entries(DARK_SURFACE_OVERRIDES)) {
      overrides[key] = { kind: "color", value };
    }
  }
  if (themeId === "studio") {
    assignColor(overrides, "color.primary", tokens.primary);
    assignColor(overrides, "color.accent", tokens.accent);
    assignColor(overrides, "color.surface", tokens.surface);
    assignColor(overrides, "color.background", tokens.background);
    assignColor(overrides, "color.focus", tokens.primary);
  }
  return overrides;
}

export function appearanceFor(themeId: AdminThemeId, tokens: StudioThemeTokens): "light" | "dark" {
  if (themeId === "dark") return "dark";
  if (themeId === "studio" && HEX.test(tokens.background) && isDarkHex(tokens.background)) return "dark";
  return "light";
}

export function themeLabel(themeId: AdminThemeId): string {
  return ADMIN_THEMES.find((theme) => theme.id === themeId)?.label ?? themeId;
}

export function typographyLabel(scale: number): string {
  return `${scale}x`;
}

function assignColor(overrides: Record<string, TokenInputValue>, key: string, value: string) {
  if (HEX.test(value)) overrides[key] = { kind: "color", value };
}

function isDarkHex(value: string): boolean {
  const hex = value.length === 4
    ? `#${value[1]}${value[1]}${value[2]}${value[2]}${value[3]}${value[3]}`
    : value;
  const red = Number.parseInt(hex.slice(1, 3), 16);
  const green = Number.parseInt(hex.slice(3, 5), 16);
  const blue = Number.parseInt(hex.slice(5, 7), 16);
  return (0.2126 * red + 0.7152 * green + 0.0722 * blue) / 255 < 0.45;
}

function isThemeId(value: unknown): value is AdminThemeId {
  return ADMIN_THEMES.some((theme) => theme.id === value);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function readAppearanceMode(parsed: Partial<AdminLayoutPreferences>): RuntimeAppearanceMode {
  if (parsed.appearanceMode === "light" || parsed.appearanceMode === "dark" || parsed.appearanceMode === "system") {
    return parsed.appearanceMode;
  }
  if (parsed.themeId === "dark") return "dark";
  return "light";
}

function isInfoTab(value: unknown): value is InfoPanelTab {
  return value === "actions" || value === "settings" || value === "info";
}

const quickListeners = new Set<() => void>();
let extraQuickActions: QuickAction[] = [];

export function registerQuickActions(actions: readonly QuickAction[]): () => void {
  extraQuickActions = [...extraQuickActions, ...actions];
  notify(quickListeners);
  return () => {
    const ids = new Set(actions.map((action) => action.id));
    extraQuickActions = extraQuickActions.filter((action) => !ids.has(action.id));
    notify(quickListeners);
  };
}

export function subscribeQuickActions(listener: () => void): () => void {
  quickListeners.add(listener);
  return () => quickListeners.delete(listener);
}

export function getRegisteredQuickActions(): QuickAction[] {
  return extraQuickActions;
}

const statusListeners = new Set<() => void>();
let extraStatusItems: StatusItem[] = [];

export function registerStatusItems(items: readonly StatusItem[]): () => void {
  extraStatusItems = [...extraStatusItems, ...items];
  notify(statusListeners);
  return () => {
    const ids = new Set(items.map((item) => item.id));
    extraStatusItems = extraStatusItems.filter((item) => !ids.has(item.id));
    notify(statusListeners);
  };
}

export function subscribeStatusItems(listener: () => void): () => void {
  statusListeners.add(listener);
  return () => statusListeners.delete(listener);
}

export function getRegisteredStatusItems(): StatusItem[] {
  return extraStatusItems;
}

export function resetLayoutRegistries() {
  extraQuickActions = [];
  extraStatusItems = [];
  notify(quickListeners);
  notify(statusListeners);
}

function notify(listeners: Set<() => void>) {
  for (const listener of listeners) listener();
}
