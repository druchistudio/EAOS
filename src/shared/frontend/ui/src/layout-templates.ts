/**
 * Shared Admin Layout Template registry.
 * Templates configure one shell. They do not define forms, tables, or buttons.
 * Version matches the governing design-system specification 1.0.1.
 */

export const ADMIN_LAYOUT_TEMPLATE_VERSION = "1.0.1" as const;

export const LAYOUT_TEMPLATE_CONFIGURATION_KEY = "admin.layout.template";

/** Shell geometry. Typography scale must not change these lengths. */
export const ADMIN_SHELL_GEOMETRY = {
  topbarHeight: 48,
  sidebarExpanded: 200,
  sidebarCollapsed: 76,
  sidebarMin: 200,
  sidebarMax: 320,
  rightPanelReference: 320,
  rightPanelMin: 280,
  rightPanelMax: 420,
  footerHeight: 28,
  contentPadding: 12,
  fieldGap: 8,
  controlHeight: 36,
  radiusSm: 6
} as const;

export type AdminLayoutTemplateId =
  | "classic-sidebar"
  | "compact-sidebar"
  | "horizontal-navigation"
  | "workspace-layout";

export interface AdminLayoutTemplate {
  readonly id: AdminLayoutTemplateId;
  readonly version: typeof ADMIN_LAYOUT_TEMPLATE_VERSION;
  readonly name: string;
  readonly description: string;
  readonly navigation: "sidebar" | "horizontal" | "minimal";
  readonly sidebar: {
    readonly visible: boolean;
    readonly expandedWidth: number;
    readonly collapsedWidth: number;
    readonly defaultCollapsed: boolean;
  };
  readonly topbar: { readonly visible: boolean; readonly height: number };
  readonly footer: { readonly visible: boolean; readonly height: number };
  readonly rightPanel: { readonly visible: boolean; readonly width: number };
}

export const ADMIN_LAYOUT_TEMPLATES: readonly AdminLayoutTemplate[] = [
  {
    id: "classic-sidebar",
    version: ADMIN_LAYOUT_TEMPLATE_VERSION,
    name: "Classic Sidebar",
    description: "Left sidebar, top bar, optional right panel, and main workspace.",
    navigation: "sidebar",
    sidebar: { visible: true, expandedWidth: ADMIN_SHELL_GEOMETRY.sidebarExpanded, collapsedWidth: ADMIN_SHELL_GEOMETRY.sidebarCollapsed, defaultCollapsed: false },
    topbar: { visible: true, height: 48 },
    footer: { visible: true, height: 28 },
    rightPanel: { visible: true, width: 320 }
  },
  {
    id: "compact-sidebar",
    version: ADMIN_LAYOUT_TEMPLATE_VERSION,
    name: "Compact Sidebar",
    description: "Collapsed navigation and a wider workspace. The right panel stays closed.",
    navigation: "sidebar",
    sidebar: { visible: true, expandedWidth: ADMIN_SHELL_GEOMETRY.sidebarExpanded, collapsedWidth: ADMIN_SHELL_GEOMETRY.sidebarCollapsed, defaultCollapsed: true },
    topbar: { visible: true, height: 48 },
    footer: { visible: true, height: 28 },
    rightPanel: { visible: false, width: 320 }
  },
  {
    id: "horizontal-navigation",
    version: ADMIN_LAYOUT_TEMPLATE_VERSION,
    name: "Horizontal Navigation",
    description: "Application sections in a horizontal bar under the top bar.",
    navigation: "horizontal",
    sidebar: { visible: true, expandedWidth: ADMIN_SHELL_GEOMETRY.sidebarExpanded, collapsedWidth: ADMIN_SHELL_GEOMETRY.sidebarCollapsed, defaultCollapsed: false },
    topbar: { visible: true, height: 48 },
    footer: { visible: true, height: 28 },
    rightPanel: { visible: true, width: 320 }
  },
  {
    id: "workspace-layout",
    version: ADMIN_LAYOUT_TEMPLATE_VERSION,
    name: "Workspace Layout",
    description: "Minimal navigation and the maximum content workspace.",
    navigation: "minimal",
    sidebar: { visible: true, expandedWidth: ADMIN_SHELL_GEOMETRY.sidebarExpanded, collapsedWidth: ADMIN_SHELL_GEOMETRY.sidebarCollapsed, defaultCollapsed: true },
    topbar: { visible: true, height: 48 },
    footer: { visible: true, height: 28 },
    rightPanel: { visible: false, width: 320 }
  }
];

export function isAdminLayoutTemplateId(value: unknown): value is AdminLayoutTemplateId {
  return ADMIN_LAYOUT_TEMPLATES.some((template) => template.id === value);
}

export function layoutTemplateById(id: string | null | undefined): AdminLayoutTemplate {
  return ADMIN_LAYOUT_TEMPLATES.find((template) => template.id === id) ?? ADMIN_LAYOUT_TEMPLATES[0]!;
}

/** How the shared shell places navigation for one template. */
export function shellNavigationPlacement(id: string | null | undefined): "sidebar" | "rail" | "horizontal" {
  const template = layoutTemplateById(id);
  if (template.navigation === "horizontal") return "horizontal";
  if (template.sidebar.defaultCollapsed) return "rail";
  return "sidebar";
}

/** Reads a published application configuration value. Draft and deprecated rows are ignored. */
export function layoutTemplateFromConfiguration(
  records: readonly { key?: string | null; value?: unknown; status?: string | null; scopeId?: string | null }[],
  scopeId?: string
): AdminLayoutTemplate {
  const published = records.find((record) => {
    if (record.key !== LAYOUT_TEMPLATE_CONFIGURATION_KEY) return false;
    if (record.status && record.status !== "Active") return false;
    if (scopeId && record.scopeId !== scopeId) return false;
    return typeof record.value === "string";
  });
  const value = typeof published?.value === "string" ? published.value : null;
  if (!value || !isAdminLayoutTemplateId(value)) return ADMIN_LAYOUT_TEMPLATES[0]!;
  return layoutTemplateById(value);
}

/** Feature scope id for one application, or one application instance. */
export function layoutTemplateScopeId(applicationCode: string, instanceId?: string | null): string | null {
  const application = scopeToken(applicationCode, 24);
  if (!application) return null;
  if (!instanceId) return application;
  const instance = scopeToken(instanceId, 38);
  if (!instance) return application;
  return `${application}-${instance}`.slice(0, 64);
}

function scopeToken(value: string, max: number): string {
  const cleaned = value.toLowerCase().replace(/[^a-z0-9-]/g, "").replace(/^[^a-z]+/, "");
  return cleaned.slice(0, max);
}

export interface StoredLayoutTemplate {
  id: string;
  eTag: string;
  templateId: AdminLayoutTemplateId;
}

export type LayoutTemplateLoad =
  | { status: "missing" }
  | { status: "ready"; stored: StoredLayoutTemplate }
  | { status: "invalid" }
  | { status: "unavailable"; message: string };

export interface LayoutTemplateClient {
  load(scopeId: string, signal?: AbortSignal): Promise<LayoutTemplateLoad>;
  save(scopeId: string, templateId: AdminLayoutTemplateId, current: { id: string; eTag: string } | null, signal?: AbortSignal): Promise<StoredLayoutTemplate>;
}

export function createLayoutTemplateClient(baseUrl: string, fetchImpl: typeof fetch = fetch): LayoutTemplateClient {
  const root = baseUrl.replace(/\/$/, "");
  return {
    async load(scopeId, signal) {
      try {
        const query = new URLSearchParams({
          scopeType: "Feature",
          status: "Active",
          search: LAYOUT_TEMPLATE_CONFIGURATION_KEY,
          page: "1",
          pageSize: "20"
        });
        const response = await fetchImpl(`${root}/api/v1/app-configurations?${query}`, {
          method: "GET",
          headers: { Accept: "application/json" },
          signal
        });
        if (response.status === 401) return { status: "unavailable", message: "The layout service requires the trusted platform identity." };
        if (!response.ok) return { status: "unavailable", message: "The layout template could not be loaded." };
        const body = await response.json() as { items?: unknown };
        if (!Array.isArray(body.items)) return { status: "invalid" };
        const match = body.items.find((item) => configurationMatches(item, scopeId));
        if (!match) return { status: "missing" };
        const templateId = recordString(match, "value");
        const id = recordString(match, "id");
        const eTag = recordString(match, "eTag");
        if (!templateId || !isAdminLayoutTemplateId(templateId) || !id || !eTag) return { status: "invalid" };
        return { status: "ready", stored: { id, eTag, templateId } };
      } catch {
        return { status: "unavailable", message: "The layout template service could not be reached." };
      }
    },
    async save(scopeId, templateId, current, signal) {
      if (!isAdminLayoutTemplateId(templateId)) throw new Error("This layout template cannot be stored.");
      const body = {
        scopeType: "Feature",
        scopeId,
        key: LAYOUT_TEMPLATE_CONFIGURATION_KEY,
        valueType: "String",
        schemaVersion: 1,
        label: "Admin layout template",
        description: "Published layout template for this application instance.",
        category: "layout",
        value: templateId
      };
      const response = await fetchImpl(current ? `${root}/api/v1/app-configurations/${current.id}` : `${root}/api/v1/app-configurations`, {
        method: current ? "PUT" : "POST",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
          ...(current ? { "If-Match": current.eTag } : {})
        },
        body: JSON.stringify(body),
        signal
      });
      if (!response.ok) throw new Error("The layout template was not saved.");
      const saved = await response.json() as unknown;
      const id = recordString(saved, "id");
      const eTag = response.headers.get("ETag") || recordString(saved, "eTag");
      if (!id || !eTag) throw new Error("The layout template response was incomplete.");
      return { id, eTag, templateId };
    }
  };
}

function configurationMatches(value: unknown, scopeId: string): boolean {
  if (!isRecord(value)) return false;
  return value.key === LAYOUT_TEMPLATE_CONFIGURATION_KEY && value.scopeId === scopeId && value.status === "Active" && value.scopeType === "Feature";
}

function recordString(value: unknown, key: string): string | null {
  if (!isRecord(value)) return null;
  const item = value[key];
  return typeof item === "string" && item.trim() ? item : null;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

const ROW_ACTION_VERBS = ["View", "Edit", "Delete", "Clone", "Choose", "Open"] as const;

/** Visible row-action text. The full label stays available as the accessible name. */
export function conciseRowActionLabel(label: string): string {
  const trimmed = label.trim();
  if (/^add new\b/i.test(trimmed)) return "Add New";
  for (const verb of ROW_ACTION_VERBS) {
    if (new RegExp(`^${verb}\\b`, "i").test(trimmed) && trimmed.length > verb.length) return verb;
  }
  return trimmed;
}

export function relativeLuminance(hex: string): number {
  const value = hex.replace("#", "");
  const channels = [0, 2, 4].map((start) => {
    const channel = Number.parseInt(value.slice(start, start + 2), 16) / 255;
    return channel <= 0.03928 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * channels[0]! + 0.7152 * channels[1]! + 0.0722 * channels[2]!;
}

export function contrastRatio(foreground: string, background: string): number {
  const lighter = Math.max(relativeLuminance(foreground), relativeLuminance(background));
  const darker = Math.min(relativeLuminance(foreground), relativeLuminance(background));
  return (lighter + 0.05) / (darker + 0.05);
}
