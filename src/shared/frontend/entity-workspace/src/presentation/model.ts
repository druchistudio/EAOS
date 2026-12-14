export type EntityFormOperation = "create" | "edit" | "view";
export type PresentationMode = "popup" | "workspace";
export type PresentationTarget = "auto" | "new-tab" | "sdi" | "current-window";
export type PresentationPlatform = "web" | "desktop" | "mobile";
export type WorkspaceReusePolicy = "reuse-workspace" | "create-if-missing";
export type SidebarChrome = "hidden" | "compact" | "expanded" | "inherit";
export type ApplicationHeaderChrome = "hidden" | "compact" | "full";
export type InformationBarChrome = "hidden" | "compact" | "expanded" | "collapsible";
export type VisibilityChrome = "visible" | "hidden";
export type WorkspaceWindowState = "auto" | "normal" | "maximized" | "remember";
export type WorkspaceSizeProfile = "compact" | "standard" | "large" | "auto";
export type MobileFormPresentation = "full-screen" | "bottom-sheet";
export type MobileActionPlacement = "sticky-bottom" | "inline";
export type PresentationSource =
  | "builtin"
  | "application"
  | "entity"
  | "operation"
  | "platform"
  | "remembered"
  | "capability-fallback";

export interface FormChromeMetadata {
  sidebar?: SidebarChrome;
  applicationHeader?: ApplicationHeaderChrome;
  informationBar?: InformationBarChrome;
  breadcrumb?: VisibilityChrome;
  workspaceTabs?: VisibilityChrome;
}

export interface WorkspaceWindowMetadata {
  state?: WorkspaceWindowState;
  sizeProfile?: WorkspaceSizeProfile;
  width?: number;
  height?: number;
  minWidth?: number;
  minHeight?: number;
  /** Null is an explicit unlimited maximum. Undefined inherits. */
  maxWidth?: number | null;
  maxHeight?: number | null;
  resizable?: boolean;
  rememberState?: boolean;
}

export interface MobilePresentationMetadata {
  presentation?: MobileFormPresentation;
  informationBar?: InformationBarChrome;
  actions?: MobileActionPlacement;
}

export interface OperationFormPresentation {
  mode?: PresentationMode;
  target?: PresentationTarget;
  reusePolicy?: WorkspaceReusePolicy;
  chrome?: FormChromeMetadata;
  window?: WorkspaceWindowMetadata;
  mobile?: MobilePresentationMetadata;
  platformOverrides?: Partial<Record<PresentationPlatform, OperationFormPresentation>>;
}

export interface EntityFormPresentationMetadata {
  schemaVersion: number;
  defaults?: OperationFormPresentation;
  create?: OperationFormPresentation;
  edit?: OperationFormPresentation;
  view?: OperationFormPresentation;
  extensions?: Record<string, string>;
}

export interface FormComplexityHint {
  visibleFieldCount: number;
  tabCount: number;
  sectionCount: number;
  childGridCount: number;
  transactionLayout: boolean;
  simultaneousPanelCount: number;
}

export interface DisplayWorkArea {
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface RememberedWindowState {
  maximized: boolean;
  x: number;
  y: number;
  width: number;
  height: number;
}

export interface PresentationDiagnostic {
  code: "unsupported-schema" | "prohibited" | "invalid";
  path: string;
  message: string;
}

export const SUPPORTED_PRESENTATION_SCHEMA = 1;

export const SIMPLE_COMPLEXITY: FormComplexityHint = {
  visibleFieldCount: 1,
  tabCount: 1,
  sectionCount: 1,
  childGridCount: 0,
  transactionLayout: false,
  simultaneousPanelCount: 1
};

const FORBIDDEN_EXTENSIONS = new Set(["tenantid", "accesstoken", "refreshtoken", "connectionstring", "password", "authorization"]);

export function validatePresentation(metadata: EntityFormPresentationMetadata | null | undefined): PresentationDiagnostic[] {
  if (!metadata) return [];
  const diagnostics: PresentationDiagnostic[] = [];
  if (metadata.schemaVersion !== SUPPORTED_PRESENTATION_SCHEMA) {
    diagnostics.push({ code: "unsupported-schema", path: "schemaVersion", message: "Form presentation schema version 1 is the supported version." });
  }
  for (const key of Object.keys(metadata.extensions ?? {})) {
    if (FORBIDDEN_EXTENSIONS.has(key.toLowerCase())) {
      diagnostics.push({ code: "prohibited", path: `extensions.${key}`, message: "Presentation metadata cannot carry tenant, token, or connection secrets." });
    }
  }
  validateOperation(metadata.defaults, "defaults", true, diagnostics);
  validateOperation(metadata.create, "create", true, diagnostics);
  validateOperation(metadata.edit, "edit", true, diagnostics);
  validateOperation(metadata.view, "view", true, diagnostics);
  return diagnostics;
}

function validateOperation(operation: OperationFormPresentation | undefined, path: string, allowOverrides: boolean, diagnostics: PresentationDiagnostic[]): void {
  if (!operation) return;
  if (operation.platformOverrides) {
    if (!allowOverrides) {
      diagnostics.push({ code: "prohibited", path: `${path}.platformOverrides`, message: "A platform override cannot contain another platform override." });
      return;
    }
    for (const platform of ["web", "desktop", "mobile"] as const) {
      const layer = operation.platformOverrides[platform];
      if (!layer) continue;
      validateOperation(layer, `${path}.platformOverrides.${platform}`, false, diagnostics);
      if (layer.target && !targetAllowed(platform, layer.target)) {
        diagnostics.push({ code: "invalid", path: `${path}.platformOverrides.${platform}.target`, message: "The platform override target is not valid for that platform." });
      }
    }
  }
  if (operation.mobile?.informationBar === "expanded") {
    diagnostics.push({ code: "invalid", path: `${path}.mobile.informationBar`, message: "Mobile information bar does not support expanded." });
  }
  const window = operation.window;
  if (!window) return;
  for (const key of ["width", "height", "minWidth", "minHeight"] as const) {
    const value = window[key];
    if (value !== undefined && value <= 0) diagnostics.push({ code: "invalid", path: `${path}.window.${key}`, message: "A presentation dimension must be positive." });
  }
  if (window.width !== undefined && window.minWidth !== undefined && window.width < window.minWidth) {
    diagnostics.push({ code: "invalid", path: `${path}.window.width`, message: "Width cannot be smaller than the minimum width." });
  }
}

function targetAllowed(platform: PresentationPlatform, target: PresentationTarget): boolean {
  if (target === "auto") return true;
  if (platform === "web") return target === "new-tab";
  if (platform === "desktop") return target === "sdi";
  return target === "current-window";
}

export function resolveSizeProfile(requested: WorkspaceSizeProfile, complexity: FormComplexityHint): Exclude<WorkspaceSizeProfile, "auto"> {
  if (requested !== "auto") return requested;
  if (complexity.transactionLayout || complexity.childGridCount > 0 || complexity.simultaneousPanelCount >= 2 || complexity.tabCount >= 3) return "large";
  if (complexity.tabCount >= 2 || complexity.sectionCount >= 3 || complexity.visibleFieldCount >= 12) return "standard";
  return "compact";
}
