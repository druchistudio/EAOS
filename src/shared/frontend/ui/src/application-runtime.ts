import { ADMIN_LAYOUT_TEMPLATES, layoutTemplateById, type AdminLayoutTemplateId } from "./layout-templates";
import type { NavigationGroup } from "./navigation";

/** Platform default when an application has not published a theme. */
export const PLATFORM_DEFAULT_THEME_ID = "eaos-admin-default";

export type NavigationPresentation = "accordion" | "tree";

export interface ApplicationIdentity {
  readonly code: string;
  readonly displayName: string;
  readonly mark?: string;
}

export interface ApplicationRouteDefinition {
  readonly id: string;
  readonly path: string;
}

/**
 * What an application is allowed to supply.
 * The platform runtime owns the Admin Shell.
 */
export interface ApplicationRegistration {
  readonly identity: ApplicationIdentity;
  readonly navigation: readonly NavigationGroup[];
  readonly navigationPresentation: NavigationPresentation;
  readonly routes: readonly ApplicationRouteDefinition[];
  readonly permissions?: readonly string[];
  readonly entitlements?: readonly string[];
  readonly layoutTemplateId?: string | null;
  readonly themeId?: string | null;
  readonly panel?: boolean;
}

export interface ResolvedApplicationRuntime {
  readonly identity: ApplicationIdentity;
  readonly navigation: readonly NavigationGroup[];
  readonly navigationPresentation: NavigationPresentation;
  readonly navigationEmpty: boolean;
  readonly routes: readonly ApplicationRouteDefinition[];
  readonly permissions: readonly string[];
  readonly entitlements: readonly string[];
  readonly layoutTemplateId: AdminLayoutTemplateId;
  readonly themeId: string;
  readonly panel: boolean;
}

export function resolveApplicationRuntime(registration: ApplicationRegistration): ResolvedApplicationRuntime {
  const template = layoutTemplateById(registration.layoutTemplateId);
  const navigation = registration.navigation ?? [];
  return {
    identity: registration.identity,
    navigation,
    navigationPresentation: registration.navigationPresentation,
    navigationEmpty: navigation.every((group) => group.items.length === 0),
    routes: registration.routes ?? [],
    permissions: registration.permissions ?? [],
    entitlements: registration.entitlements ?? [],
    layoutTemplateId: template.id,
    themeId: registration.themeId?.trim() || PLATFORM_DEFAULT_THEME_ID,
    panel: registration.panel === true && template.rightPanel.visible
  };
}

/**
 * An empty configured host means "use this page origin".
 * Vite forwards `/api` from that origin. A direct absolute URL is used when one is configured.
 */
export function resolveApiBaseUrl(configured: string | null | undefined, pageOrigin: string): string {
  const trimmed = configured?.trim() ?? "";
  if (trimmed) return trimmed.replace(/\/$/, "");
  const origin = pageOrigin.trim().replace(/\/$/, "");
  if (!origin) throw new Error("The EAOS host URL is not configured and the page has no origin.");
  return origin;
}

export const PLATFORM_APPLICATIONS: readonly ApplicationRegistration[] = [
  {
    identity: { code: "commerce", displayName: "DruChi Commerce", mark: "C" },
    navigationPresentation: "tree",
    navigation: [],
    routes: [{ id: "runtime", path: "/applications/commerce/instances/:instanceId/app" }],
    panel: false
  },
  {
    identity: { code: "academy", displayName: "DruChi Academy", mark: "A" },
    navigationPresentation: "tree",
    navigation: [],
    routes: [{ id: "runtime", path: "/applications/academy/instances/:instanceId/app" }],
    panel: false
  },
  {
    identity: { code: "smp", displayName: "EAOS SMP", mark: "S" },
    navigationPresentation: "accordion",
    navigation: [],
    routes: [{ id: "shell", path: "/" }],
    panel: true
  },
  {
    identity: { code: "studio", displayName: "DruChi Studio", mark: "D" },
    navigationPresentation: "accordion",
    navigation: [],
    routes: [{ id: "shell", path: "/" }],
    panel: true
  },
  {
    identity: { code: "fixture", displayName: "EAOS Fixture", mark: "F" },
    navigationPresentation: "tree",
    navigation: [
      {
        id: "work",
        label: "Work",
        items: [{ id: "home", label: "Home", path: "/fixture" }]
      }
    ],
    routes: [{ id: "home", path: "/fixture" }],
    panel: false
  }
];

export function registrationByCode(code: string): ApplicationRegistration {
  return PLATFORM_APPLICATIONS.find((registration) => registration.identity.code === code) ?? {
    identity: { code, displayName: code },
    navigationPresentation: "tree",
    navigation: [],
    routes: []
  };
}

export function shellUsesApprovedTemplate(templateId: string): boolean {
  return ADMIN_LAYOUT_TEMPLATES.some((template) => template.id === templateId);
}
