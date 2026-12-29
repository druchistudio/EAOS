/// <reference path="../css.d.ts" />
import React, { createContext, useContext, useEffect, useMemo, useState, type CSSProperties, type ElementType, type HTMLAttributes, type ReactNode } from "react";
import { APPEARANCE_SETTING_KEYS, useUserSettingsOptional } from "../user-settings";
import type { TypographyRoleId as ThemeTypographyRoleId } from "@eaos/design-tokens";
import "./typography-settings.css";

export const TYPOGRAPHY_SETTING_CATEGORY = "appearance";
export const TYPOGRAPHY_SETTING_KEY = APPEARANCE_SETTING_KEYS.typographyRoles;
export const TYPOGRAPHY_SETTING_SCHEMA_VERSION = 1;
export const TYPOGRAPHY_MIN_REM = 0.6;
export const TYPOGRAPHY_MAX_REM = 3;
export const TYPOGRAPHY_STEP_REM = 0.025;
export const TYPOGRAPHY_BASE_SIZE = "1rem";
export const TYPOGRAPHY_LOCAL_STORAGE_KEY = "eaos.typography.preferences.v1";
const TYPOGRAPHY_LOCAL_EVENT = "eaos-typography-preferences-changed";

export const TYPOGRAPHY_ROLE_IDS = [
  "app-title", "app-subtitle", "page-title", "page-description",
  "section-title", "section-description", "subsection-title", "card-title",
  "dialog-title", "dialog-description", "body", "body-small", "body-strong",
  "lead", "caption", "helper-text", "muted-text", "eyebrow", "blockquote",
  "sidebar-label", "sidebar-description", "sidebar-group-title", "sidebar-submenu-label",
  "breadcrumb-label", "breadcrumb-current", "tab-label", "menu-item-label", "button-label",
  "form-label", "form-label-required", "form-description", "form-helper",
  "form-error", "form-success", "form-placeholder", "form-value", "form-section-title",
  "data-table-header", "data-table-cell", "data-table-secondary", "data-table-numeric",
  "data-table-total", "metric-value", "metric-label", "metric-trend", "currency-value",
  "status-label", "alert-title", "alert-description", "toast-title", "toast-description",
  "badge-label", "tooltip-text", "empty-state-title", "empty-state-description"
] as const;

export type TypographyRoleId = (typeof TYPOGRAPHY_ROLE_IDS)[number];
export type TypographyRoleOverrides = Readonly<Partial<Record<TypographyRoleId, number>>>;

export const TYPOGRAPHY_THEME_ROLE_MAP: Readonly<Partial<Record<TypographyRoleId, ThemeTypographyRoleId>>> = {
  "app-title": "application-name-text",
  "app-subtitle": "secondary-content-text",
  "page-title": "page-header-text",
  "page-description": "page-description-text",
  "section-title": "section-header-text",
  "section-description": "section-description-text",
  "subsection-title": "panel-title-text",
  "card-title": "card-title-text",
  "dialog-title": "panel-title-text",
  "dialog-description": "page-description-text",
  "body": "primary-content-text",
  "body-small": "secondary-content-text",
  "body-strong": "primary-content-text",
  "lead": "primary-content-text",
  "caption": "caption-text",
  "helper-text": "helper-text",
  "muted-text": "secondary-content-text",
  "eyebrow": "navigation-group-text",
  "blockquote": "primary-content-text",
  "sidebar-label": "navigation-text",
  "sidebar-description": "secondary-content-text",
  "sidebar-group-title": "navigation-group-text",
  "sidebar-submenu-label": "navigation-text",
  "breadcrumb-label": "breadcrumb-text",
  "breadcrumb-current": "breadcrumb-text",
  "tab-label": "tab-text",
  "menu-item-label": "navigation-text",
  "button-label": "button-text",
  "form-label": "form-label-text",
  "form-label-required": "form-label-text",
  "form-description": "page-description-text",
  "form-helper": "helper-text",
  "form-error": "helper-text",
  "form-success": "helper-text",
  "form-placeholder": "placeholder-text",
  "form-value": "input-text",
  "form-section-title": "section-header-text",
  "data-table-header": "table-header-text",
  "data-table-cell": "table-cell-text",
  "data-table-secondary": "secondary-content-text",
  "data-table-numeric": "table-cell-text",
  "data-table-total": "table-cell-text",
  "metric-label": "secondary-content-text",
  "metric-trend": "caption-text",
  "currency-value": "primary-content-text",
  "status-label": "badge-text",
  "alert-title": "panel-title-text",
  "alert-description": "page-description-text",
  "toast-title": "panel-title-text",
  "toast-description": "secondary-content-text",
  "badge-label": "badge-text",
  "tooltip-text": "tooltip-text",
  "empty-state-title": "panel-title-text",
  "empty-state-description": "secondary-content-text"
};

const THEME_ROLE_DEFAULT_SIZE_REM: Readonly<Record<ThemeTypographyRoleId, number>> = {
  "application-name-text": 1.25,
  "page-header-text": 1.25,
  "page-description-text": 0.875,
  "section-header-text": 1.125,
  "section-description-text": 0.875,
  "panel-title-text": 1.125,
  "primary-content-text": 1,
  "secondary-content-text": 0.875,
  "card-title-text": 1.125,
  "card-description-text": 0.875,
  "navigation-text": 1,
  "navigation-group-text": 0.875,
  "breadcrumb-text": 0.875,
  "tab-text": 1,
  "button-text": 0.875,
  "form-label-text": 1,
  "input-text": 1,
  "placeholder-text": 0.875,
  "helper-text": 0.875,
  "table-header-text": 0.875,
  "table-cell-text": 1,
  "badge-text": 0.875,
  "caption-text": 0.875,
  "footer-status-text": 0.875,
  "tooltip-text": 0.875
};

export interface TypographyRoleDefinition {
  readonly label: string;
  readonly description: string;
  readonly defaultSizeRem: number;
  readonly fontWeight: number;
  readonly lineHeight: number;
  readonly letterSpacing?: string;
  readonly textTransform?: "none" | "uppercase" | "lowercase" | "capitalize";
}

function role(label: string, description: string, defaultSizeRem: number, fontWeight = 400, lineHeight = 1.5, textTransform: TypographyRoleDefinition["textTransform"] = "none"): TypographyRoleDefinition {
  return { label, description, defaultSizeRem, fontWeight, lineHeight, textTransform };
}

/** Platform fallback defaults. Applications may supply role-specific defaults through TypographyProvider. */
export const DEFAULT_TYPOGRAPHY_ROLES: Readonly<Record<TypographyRoleId, TypographyRoleDefinition>> = {
  "app-title": role("Application title", "Application identity in the application shell.", 2, 700, 1.2),
  "app-subtitle": role("Application subtitle", "Supporting application descriptor.", 0.9),
  "page-title": role("Page title", "Primary heading for a page.", 1.75, 600, 1.25),
  "page-description": role("Page description", "Introductory explanation beneath a page title.", 0.95, 400, 1.55),
  "section-title": role("Section title", "Major section heading.", 1.25, 600, 1.3),
  "section-description": role("Section description", "Supporting explanation for a section.", 0.9),
  "subsection-title": role("Subsection title", "Heading within a section.", 1.05, 600, 1.35),
  "card-title": role("Card title", "Heading for a content card.", 1, 600, 1.35),
  "dialog-title": role("Dialog title", "Heading for a modal dialog.", 1.125, 600, 1.3),
  "dialog-description": role("Dialog description", "Supporting dialog explanation.", 0.9),
  "body": role("Body", "Standard interface and content text.", 1),
  "body-small": role("Small body", "Compact supporting content.", 0.9),
  "body-strong": role("Strong body", "Emphasized body content.", 1, 600),
  "lead": role("Lead", "Introductory or prominent paragraph.", 1.125, 400, 1.6),
  "caption": role("Caption", "Compact supplementary information.", 0.75, 400, 1.4),
  "helper-text": role("Helper text", "Additional instruction associated with content or a field.", 0.8, 400, 1.45),
  "muted-text": role("Muted text", "Low-emphasis supporting content.", 0.9),
  "eyebrow": role("Eyebrow", "Short introductory overline.", 0.7, 700, 1.3, "uppercase"),
  "blockquote": role("Blockquote", "Quoted or cited content.", 1, 400, 1.6),
  "sidebar-label": role("Sidebar label", "Primary sidebar navigation item.", 0.9, 500, 1.35),
  "sidebar-description": role("Sidebar description", "Supporting sidebar navigation description.", 0.75, 400, 1.4),
  "sidebar-group-title": role("Sidebar group title", "Sidebar navigation group heading.", 0.7, 600, 1.3, "uppercase"),
  "sidebar-submenu-label": role("Sidebar submenu label", "Nested sidebar navigation item.", 0.8, 500, 1.35),
  "breadcrumb-label": role("Breadcrumb label", "Non-current breadcrumb item.", 0.8),
  "breadcrumb-current": role("Current breadcrumb", "Current location in breadcrumb navigation.", 0.8, 600),
  "tab-label": role("Tab label", "Tab navigation text.", 0.9, 500, 1.35),
  "menu-item-label": role("Menu item label", "Dropdown and context menu item.", 0.9, 500, 1.35),
  "button-label": role("Button label", "Text within an interactive button.", 0.875, 500, 1.35),
  "form-label": role("Form label", "Label associated with a form control.", 0.9, 500, 1.4),
  "form-label-required": role("Required form label", "Required field label; required state remains separately conveyed.", 0.9, 600, 1.4),
  "form-description": role("Form description", "Field or form section explanation.", 0.8),
  "form-helper": role("Form helper", "Additional field instruction.", 0.75, 400, 1.4),
  "form-error": role("Form error", "Field validation error.", 0.8, 500, 1.4),
  "form-success": role("Form success", "Field validation success.", 0.8, 500, 1.4),
  "form-placeholder": role("Form placeholder", "Placeholder text; never a replacement for a label.", 0.9),
  "form-value": role("Form value", "Entered or selected field value.", 0.95),
  "form-section-title": role("Form section title", "Heading for a group of form fields.", 1.05, 600, 1.35),
  "data-table-header": role("Data table header", "Column heading in a data table.", 0.8, 600, 1.35),
  "data-table-cell": role("Data table cell", "Standard data table value.", 0.9, 400, 1.4),
  "data-table-secondary": role("Secondary table text", "Supporting text within a table cell.", 0.75, 400, 1.35),
  "data-table-numeric": role("Numeric table value", "Numeric data with tabular alignment.", 0.9, 500, 1.4),
  "data-table-total": role("Table total", "Subtotal or total row value.", 0.95, 700, 1.4),
  "metric-value": role("Metric value", "Primary KPI or dashboard value.", 1.75, 700, 1.15),
  "metric-label": role("Metric label", "Description of a KPI value.", 0.8, 500),
  "metric-trend": role("Metric trend", "Growth or decline annotation.", 0.75, 600),
  "currency-value": role("Currency value", "Monetary amount in business interfaces.", 0.95, 600),
  "status-label": role("Status label", "Text inside a status indicator.", 0.75, 600, 1.3),
  "alert-title": role("Alert title", "Heading within an alert.", 0.95, 600),
  "alert-description": role("Alert description", "Alert supporting explanation.", 0.8),
  "toast-title": role("Toast title", "Notification heading.", 0.9, 600),
  "toast-description": role("Toast description", "Notification details.", 0.8),
  "badge-label": role("Badge label", "Compact badge text.", 0.7, 600, 1.2),
  "tooltip-text": role("Tooltip text", "Text displayed in a tooltip.", 0.75, 400, 1.35),
  "empty-state-title": role("Empty-state title", "Heading shown when a view has no content.", 1.125, 600, 1.3),
  "empty-state-description": role("Empty-state description", "Explanation and next-step guidance for an empty view.", 0.9)
};

export function isTypographyRoleId(value: unknown): value is TypographyRoleId {
  return typeof value === "string" && (TYPOGRAPHY_ROLE_IDS as readonly string[]).includes(value);
}

export function normalizeTypographySize(value: unknown, fallback = 1): number {
  if (typeof value !== "number" || !Number.isFinite(value)) return fallback;
  const stepped = Math.round(value / TYPOGRAPHY_STEP_REM) * TYPOGRAPHY_STEP_REM;
  return Math.min(TYPOGRAPHY_MAX_REM, Math.max(TYPOGRAPHY_MIN_REM, Math.round(stepped * 1000) / 1000));
}

export function validateTypographyOverrides(value: unknown): TypographyRoleOverrides {
  if (!value || typeof value !== "object" || Array.isArray(value)) return {};
  const result: Partial<Record<TypographyRoleId, number>> = {};
  for (const [key, raw] of Object.entries(value)) {
    if (!isTypographyRoleId(key) || typeof raw !== "number" || !Number.isFinite(raw) || raw < TYPOGRAPHY_MIN_REM || raw > TYPOGRAPHY_MAX_REM) continue;
    result[key] = normalizeTypographySize(raw);
  }
  return result;
}

function readLocalTypographyOverrides(storageKey: string): TypographyRoleOverrides {
  if (typeof localStorage === "undefined") return {};
  try { return validateTypographyOverrides(JSON.parse(localStorage.getItem(storageKey) ?? "{}")); } catch { return {}; }
}

function clearLocalTypographyOverrides(storageKey: string): void {
  if (typeof localStorage === "undefined") return;
  try {
    localStorage.removeItem(storageKey);
    if (typeof window !== "undefined") window.dispatchEvent(new Event(TYPOGRAPHY_LOCAL_EVENT));
  } catch {
    // The server preference remains authoritative if local cleanup is unavailable.
  }
}

function writeLocalTypographyOverrides(value: TypographyRoleOverrides, storageKey: string): boolean {
  if (typeof localStorage === "undefined") return false;
  try {
    localStorage.setItem(storageKey, JSON.stringify(value));
    if (typeof window !== "undefined") window.dispatchEvent(new Event("eaos-typography-preferences-changed"));
    return true;
  } catch {
    return false;
  }
}

export interface TypographyContextValue {
  readonly applicationDefaults: Readonly<Partial<Record<TypographyRoleId, Partial<TypographyRoleDefinition>>>>;
  readonly storageKey: string;
}
const TypographyContext = createContext<TypographyContextValue>({
  applicationDefaults: {},
  storageKey: TYPOGRAPHY_LOCAL_STORAGE_KEY
});

function buildTypographyStyles(
  applicationDefaults: TypographyContextValue["applicationDefaults"],
  overrides: TypographyRoleOverrides
): string {
  const rootVariables: string[] = [];
  for (const [roleId, size] of Object.entries(overrides)) {
    if (size !== undefined && isTypographyRoleId(roleId)) rootVariables.push(`--eaos-typography-${roleId}-user-size:${size}rem`);
  }
  for (const roleId of TYPOGRAPHY_ROLE_IDS) {
    const configured = applicationDefaults[roleId];
    if (!configured) continue;
    if (configured.defaultSizeRem !== undefined) rootVariables.push(`--eaos-typography-${roleId}-default-size:${normalizeTypographySize(configured.defaultSizeRem)}rem`);
    if (configured.fontWeight !== undefined) rootVariables.push(`--eaos-typography-${roleId}-default-weight:${configured.fontWeight}`);
    if (configured.lineHeight !== undefined) rootVariables.push(`--eaos-typography-${roleId}-default-line-height:${configured.lineHeight}`);
    if (configured.letterSpacing !== undefined && /^[+-]?(?:\d+(?:\.\d+)?|\.\d+)(?:px|em|rem)$/.test(configured.letterSpacing)) rootVariables.push(`--eaos-typography-${roleId}-default-spacing:${configured.letterSpacing}`);
    if (configured.textTransform !== undefined) rootVariables.push(`--eaos-typography-${roleId}-default-transform:${configured.textTransform}`);
  }
  const roleRules = TYPOGRAPHY_ROLE_IDS.map((roleId) => {
    const definition = resolvedRoleDefinition(roleId, applicationDefaults);
    const themeRole = TYPOGRAPHY_THEME_ROLE_MAP[roleId];
    const sizeFallback = themeRole ? `var(--eaos-role-${themeRole}-size,${definition.defaultSizeRem}rem)` : `${definition.defaultSizeRem}rem`;
    const weightFallback = themeRole ? `var(--eaos-role-${themeRole}-weight,${definition.fontWeight})` : String(definition.fontWeight);
    const lineFallback = themeRole ? `var(--eaos-role-${themeRole}-line-height,${definition.lineHeight})` : String(definition.lineHeight);
    const spacingFallback = themeRole ? `var(--eaos-role-${themeRole}-spacing,${definition.letterSpacing ?? "normal"})` : (definition.letterSpacing ?? "normal");
    const transformFallback = themeRole ? `var(--eaos-role-${themeRole}-transform,${definition.textTransform ?? "none"})` : (definition.textTransform ?? "none");
    const styleFallback = themeRole ? `var(--eaos-role-${themeRole}-style,normal)` : "normal";
    const familyFallback = themeRole ? `var(--eaos-role-${themeRole}-family,inherit)` : "inherit";
    return `[data-typography-role="${roleId}"]{font-size:var(--eaos-typography-${roleId}-user-size,var(--eaos-typography-${roleId}-default-size,${sizeFallback}))!important;font-weight:var(--eaos-typography-${roleId}-default-weight,${weightFallback})!important;line-height:var(--eaos-typography-${roleId}-default-line-height,${lineFallback})!important;letter-spacing:var(--eaos-typography-${roleId}-default-spacing,${spacingFallback})!important;text-transform:var(--eaos-typography-${roleId}-default-transform,${transformFallback})!important;font-family:${familyFallback}!important;font-style:${styleFallback}!important;}`;
  }).join("\n");
  const placeholder = `[data-typography-placeholder="form-placeholder"]::placeholder{font-size:var(--eaos-typography-form-placeholder-user-size,var(--eaos-typography-form-placeholder-default-size,var(--eaos-role-placeholder-text-size,0.875rem)))!important;font-weight:var(--eaos-typography-form-placeholder-default-weight,var(--eaos-role-placeholder-text-weight,400))!important;line-height:var(--eaos-typography-form-placeholder-default-line-height,var(--eaos-role-placeholder-text-line-height,1.5))!important;letter-spacing:var(--eaos-typography-form-placeholder-default-spacing,var(--eaos-role-placeholder-text-spacing,normal))!important;}`;
  return `:root{${rootVariables.join(";")}}
${roleRules}
${placeholder}`;
}

export function TypographyProvider({ children, applicationDefaults = {}, storageKey = TYPOGRAPHY_LOCAL_STORAGE_KEY }: {
  readonly children: ReactNode;
  readonly applicationDefaults?: Readonly<Partial<Record<TypographyRoleId, Partial<TypographyRoleDefinition>>>>;
  readonly storageKey?: string;
}) {
  const userSettings = useUserSettingsOptional();
  const [localOverrides, setLocalOverrides] = useState<TypographyRoleOverrides>(() => readLocalTypographyOverrides(storageKey));
  useEffect(() => {
    const sync = () => setLocalOverrides(readLocalTypographyOverrides(storageKey));
    window.addEventListener(TYPOGRAPHY_LOCAL_EVENT, sync);
    window.addEventListener("storage", sync);
    return () => {
      window.removeEventListener(TYPOGRAPHY_LOCAL_EVENT, sync);
      window.removeEventListener("storage", sync);
    };
  }, [storageKey]);
  const accountValue = userSettings?.getSetting(TYPOGRAPHY_SETTING_CATEGORY, TYPOGRAPHY_SETTING_KEY);
  const overrides = userSettings?.enabled && accountValue !== undefined
    ? validateTypographyOverrides(accountValue)
    : localOverrides;
  const styles = useMemo(() => buildTypographyStyles(applicationDefaults, overrides), [applicationDefaults, overrides]);
  return (
    <TypographyContext.Provider value={{ applicationDefaults, storageKey }}>
      <style data-eaos-typography-contract>{styles}</style>
      {children}
    </TypographyContext.Provider>
  );
}

function resolvedRoleDefinition(roleId: TypographyRoleId, applicationDefaults: TypographyContextValue["applicationDefaults"]): TypographyRoleDefinition {
  const application = applicationDefaults[roleId] ?? {};
  const themeRole = TYPOGRAPHY_THEME_ROLE_MAP[roleId];
  const definition = { ...DEFAULT_TYPOGRAPHY_ROLES[roleId], ...application };
  const defaultSizeRem = application.defaultSizeRem !== undefined
    ? normalizeTypographySize(application.defaultSizeRem, DEFAULT_TYPOGRAPHY_ROLES[roleId].defaultSizeRem)
    : themeRole ? THEME_ROLE_DEFAULT_SIZE_REM[themeRole] : DEFAULT_TYPOGRAPHY_ROLES[roleId].defaultSizeRem;
  return { ...definition, defaultSizeRem };
}

function typographyStyle(
  roleId: TypographyRoleId,
  definition: TypographyRoleDefinition,
  applicationDefault: Partial<TypographyRoleDefinition> | undefined,
  userOverride: number | undefined
): CSSProperties {
  const themeRole = TYPOGRAPHY_THEME_ROLE_MAP[roleId];
  const prefix = themeRole ? `--eaos-role-${themeRole}` : null;
  return {
    fontSize: userOverride !== undefined
      ? `${userOverride}rem`
      : `var(--eaos-typography-${roleId}-user-size,var(--eaos-typography-${roleId}-default-size,${applicationDefault?.defaultSizeRem !== undefined || !prefix ? `${definition.defaultSizeRem}rem` : `var(${prefix}-size,${definition.defaultSizeRem}rem)`}))`,
    lineHeight: `var(--eaos-typography-${roleId}-default-line-height,${applicationDefault?.lineHeight !== undefined || !prefix ? definition.lineHeight : `var(${prefix}-line-height,${definition.lineHeight})`})`,
    fontWeight: `var(--eaos-typography-${roleId}-default-weight,${applicationDefault?.fontWeight !== undefined || !prefix ? definition.fontWeight : `var(${prefix}-weight,${definition.fontWeight})`})`,
    letterSpacing: `var(--eaos-typography-${roleId}-default-spacing,${applicationDefault?.letterSpacing !== undefined || !prefix ? definition.letterSpacing ?? "normal" : `var(${prefix}-spacing,${definition.letterSpacing ?? "normal"})`})`,
    fontFamily: prefix ? `var(${prefix}-family, inherit)` : "inherit",
    textTransform: `var(--eaos-typography-${roleId}-default-transform,${applicationDefault?.textTransform !== undefined || !prefix ? definition.textTransform ?? "none" : `var(${prefix}-transform,${definition.textTransform ?? "none"})`})` as CSSProperties["textTransform"],
    fontStyle: prefix ? `var(${prefix}-style, normal)` : "normal"
  } satisfies CSSProperties;
}

export function useTypographyRole(roleId: TypographyRoleId) {
  const context = useContext(TypographyContext);
  const userSettings = useUserSettingsOptional();
  const definition = resolvedRoleDefinition(roleId, context.applicationDefaults);
  const [localOverrides, setLocalOverrides] = useState<TypographyRoleOverrides>(() => readLocalTypographyOverrides(context.storageKey));
  useEffect(() => {
    const sync = () => setLocalOverrides(readLocalTypographyOverrides(context.storageKey));
    window.addEventListener("eaos-typography-preferences-changed", sync);
    window.addEventListener("storage", sync);
    return () => {
      window.removeEventListener("eaos-typography-preferences-changed", sync);
      window.removeEventListener("storage", sync);
    };
  }, [context.storageKey]);
  const raw = userSettings?.getSetting(TYPOGRAPHY_SETTING_CATEGORY, TYPOGRAPHY_SETTING_KEY);
  const overrides = userSettings?.enabled && raw !== undefined ? validateTypographyOverrides(raw) : localOverrides;
  const fontSizeRem = overrides[roleId] ?? definition.defaultSizeRem;
  return {
    role: roleId,
    fontSizeRem,
    style: typographyStyle(roleId, definition, context.applicationDefaults[roleId], overrides[roleId])
  };
}

export interface TypographyProps extends Omit<HTMLAttributes<HTMLElement>, "children"> {
  readonly variant: TypographyRoleId;
  readonly as?: ElementType;
  readonly htmlFor?: string;
  readonly children?: ReactNode;
}

export function Typography({ variant: roleId, as: Component = "span", children, style, ...props }: TypographyProps) {
  const context = useContext(TypographyContext);
  const definition = resolvedRoleDefinition(roleId, context.applicationDefaults);
  const resolvedStyle = typographyStyle(roleId, definition, context.applicationDefaults[roleId], undefined);
  return <Component {...props} data-typography-role={roleId} style={{ ...style, ...resolvedStyle } as CSSProperties}>{children}</Component>;
}

export interface TypographySettingsProps {
  readonly roles?: readonly TypographyRoleId[];
  readonly title?: string;
  readonly description?: string;
}

export function TypographySettings({ roles = TYPOGRAPHY_ROLE_IDS, title = "Typography", description = "Customize semantic text sizes. Values sync to your account when UserSettingsProvider is connected; otherwise they are saved locally." }: TypographySettingsProps) {
  const settings = useUserSettingsOptional();
  const typographyContext = useContext(TypographyContext);
  const accountValue = settings?.getSetting(TYPOGRAPHY_SETTING_CATEGORY, TYPOGRAPHY_SETTING_KEY);
  const stored = settings?.enabled && accountValue !== undefined
    ? validateTypographyOverrides(accountValue)
    : validateTypographyOverrides(readLocalTypographyOverrides(typographyContext.storageKey));
  const [draft, setDraft] = useState<TypographyRoleOverrides>(stored);
  const [query, setQuery] = useState("");
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => setDraft(stored), [settings?.settings]);
  const visibleRoles = roles.filter((id) => {
    const definition = resolvedRoleDefinition(id, typographyContext.applicationDefaults);
    const term = query.trim().toLowerCase();
    return !term || `${id} ${definition.label} ${definition.description}`.toLowerCase().includes(term);
  });

  async function persist(next: TypographyRoleOverrides) {
    if (!settings?.enabled) {
      const saved = writeLocalTypographyOverrides(next, typographyContext.storageKey);
      setMessage(saved ? "Typography preferences saved on this device." : "Browser storage is unavailable; preferences could not be saved.");
      return;
    }
    setSaving(true);
    setMessage(null);
    try {
      if (Object.keys(next).length === 0) await settings.deleteSetting(TYPOGRAPHY_SETTING_CATEGORY, TYPOGRAPHY_SETTING_KEY);
      else await settings.setSetting(TYPOGRAPHY_SETTING_CATEGORY, TYPOGRAPHY_SETTING_KEY, next, { persistDelayMs: 250 });
      clearLocalTypographyOverrides(typographyContext.storageKey);
      setMessage("Typography preferences saved to your account.");
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Typography preferences could not be saved.");
    } finally {
      setSaving(false);
    }
  }

  function update(roleId: TypographyRoleId, value: number) {
    const definition = resolvedRoleDefinition(roleId, typographyContext.applicationDefaults);
    const next = { ...draft, [roleId]: normalizeTypographySize(value, definition.defaultSizeRem) };
    setDraft(next);
    void persist(next);
  }

  function reset(roleId: TypographyRoleId) {
    const next = { ...draft };
    delete (next as Partial<Record<TypographyRoleId, number>>)[roleId];
    setDraft(next);
    void persist(next);
  }

  function resetAll() {
    setDraft({});
    void persist({});
  }

  return (
    <section className="eaos-typography-settings" aria-labelledby="eaos-typography-settings-title">
      <header className="eaos-typography-settings__header">
        <div><Typography variant="section-title" as="h2" id="eaos-typography-settings-title">{title}</Typography><Typography variant="section-description" as="p">{description}</Typography></div>
        <button type="button" onClick={resetAll} disabled={saving || Object.keys(draft).length === 0}><Typography variant="button-label">Reset all</Typography></button>
      </header>
      <label className="eaos-typography-settings__search"><Typography variant="form-label" as="span">Find a text role</Typography><input data-typography-role="form-value" data-typography-placeholder="form-placeholder" type="search" value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Search typography roles" /></label>
      <div className="eaos-typography-settings__preview" aria-label="Typography preview">
        <Typography variant="page-title" as="h3">Page title preview</Typography>
        <Typography variant="section-title" as="h4">Section title preview</Typography>
        <Typography variant="body" as="p">Standard body text preview for your application.</Typography>
        <Typography variant="form-label" as="p">Form label preview</Typography>
        <Typography variant="caption" as="p">Supporting information preview.</Typography>
      </div>
      <div className="eaos-typography-settings__list">
        {visibleRoles.map((id) => {
          const definition = resolvedRoleDefinition(id, typographyContext.applicationDefaults);
          const value = draft[id] ?? definition.defaultSizeRem;
          const customized = draft[id] !== undefined;
          return <div className="eaos-typography-settings__row" key={id}>
            <div className="eaos-typography-settings__role"><Typography variant="form-label" as="strong">{id}</Typography><Typography variant="form-helper" as="span">{definition.label} · {definition.description}</Typography></div>
            <label className="eaos-typography-settings__control"><Typography variant="form-value" as="span">{value.toFixed(3)}rem</Typography><input aria-label={`${id} font size in rem`} type="range" min={TYPOGRAPHY_MIN_REM} max={TYPOGRAPHY_MAX_REM} step={TYPOGRAPHY_STEP_REM} value={value} disabled={saving} onChange={(event) => update(id, Number(event.target.value))} /><Typography variant="caption" as="small">Default {definition.defaultSizeRem.toFixed(3)}rem · range {TYPOGRAPHY_MIN_REM}–{TYPOGRAPHY_MAX_REM}rem</Typography></label>
            <button type="button" onClick={() => reset(id)} disabled={!customized || saving}><Typography variant="button-label">Reset</Typography></button>
          </div>;
        })}
        {visibleRoles.length === 0 && <Typography variant="empty-state-description" as="p" aria-live="polite">No typography roles match this search.</Typography>}
      </div>
      <Typography variant="form-helper" as="p" className="eaos-typography-settings__status" role="status" aria-live="polite">{saving ? "Saving typography preferences…" : message ?? (settings?.enabled ? "Changes are saved to your user preferences." : "Changes are saved locally on this device.")}</Typography>
    </section>
  );
}
