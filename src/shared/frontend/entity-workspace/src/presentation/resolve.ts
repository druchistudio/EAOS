import {
  SIMPLE_COMPLEXITY,
  resolveSizeProfile,
  validatePresentation,
  type ApplicationHeaderChrome,
  type DisplayWorkArea,
  type EntityFormOperation,
  type EntityFormPresentationMetadata,
  type FormComplexityHint,
  type InformationBarChrome,
  type MobileActionPlacement,
  type MobileFormPresentation,
  type OperationFormPresentation,
  type PresentationMode,
  type PresentationPlatform,
  type PresentationSource,
  type PresentationTarget,
  type RememberedWindowState,
  type SidebarChrome,
  type VisibilityChrome,
  type WorkspaceSizeProfile,
  type WorkspaceWindowState
} from "./model";

export const COMPACT_WIDTH = 750;
export const COMPACT_HEIGHT = 550;
export const STANDARD_WIDTH = 1000;
export const STANDARD_HEIGHT = 700;
export const LARGE_WIDTH = 1200;
export const LARGE_HEIGHT = 850;

export interface ResolvedEntityPresentation {
  mode: PresentationMode;
  modeSource: PresentationSource;
  target: PresentationTarget;
  targetSource: PresentationSource;
  sidebar: SidebarChrome;
  sidebarSource: PresentationSource;
  sidebarInherited: boolean;
  applicationHeader: ApplicationHeaderChrome;
  informationBar: InformationBarChrome;
  informationBarSource: PresentationSource;
  informationBarExplicitlyHidden: boolean;
  breadcrumb: VisibilityChrome;
  workspaceTabs: VisibilityChrome;
  windowSizingApplied: boolean;
  attemptsBrowserResize: false;
  layout: "popup" | "constrained" | "fill" | "normal" | "maximized" | "fullscreen" | "bottom-sheet";
  requestedState: WorkspaceWindowState;
  sizeProfile: Exclude<WorkspaceSizeProfile, "auto">;
  maximized: boolean;
  width: number;
  height: number;
  contentWidth: number;
  contentHeight: number;
  minWidth: number;
  minHeight: number;
  maxWidth: number | null;
  maxHeight: number | null;
  resizable: boolean;
  rememberState: boolean;
  rememberedStateRestored: boolean;
  mobilePresentation: MobileFormPresentation;
  mobileInformationBar: InformationBarChrome;
  mobileActions: MobileActionPlacement;
  metadataGrantsPermission: false;
  windowStateSource: PresentationSource;
  x: number;
  y: number;
}

export interface PresentationResolutionRequest {
  operation: EntityFormOperation;
  platform: PresentationPlatform;
  entity?: EntityFormPresentationMetadata | null;
  applicationDefaults?: OperationFormPresentation | null;
  complexity?: FormComplexityHint;
  workArea?: DisplayWorkArea;
  remembered?: RememberedWindowState | null;
}

interface Draft {
  mode: PresentationMode;
  modeSource: PresentationSource;
  target: PresentationTarget;
  targetSource: PresentationSource;
  sidebar: SidebarChrome;
  sidebarSource: PresentationSource;
  sidebarInherited: boolean;
  applicationHeader: ApplicationHeaderChrome;
  informationBar: InformationBarChrome;
  informationBarSource: PresentationSource;
  breadcrumb: VisibilityChrome;
  workspaceTabs: VisibilityChrome;
  state: WorkspaceWindowState;
  windowStateSource: PresentationSource;
  sizeProfile: WorkspaceSizeProfile;
  width?: number;
  height?: number;
  minWidth?: number;
  minHeight?: number;
  maxWidth?: number | null;
  maxHeight?: number | null;
  maxWidthSet: boolean;
  maxHeightSet: boolean;
  resizable: boolean;
  rememberState: boolean;
  mobilePresentation: MobileFormPresentation;
  mobileInformationBar: InformationBarChrome;
  mobileActions: MobileActionPlacement;
}

export function resolvePresentation(request: PresentationResolutionRequest): ResolvedEntityPresentation {
  const diagnostics = validatePresentation(request.entity);
  if (diagnostics.length > 0) {
    throw new Error(`Form presentation metadata is invalid: ${diagnostics.map((item) => item.path).join(", ")}`);
  }
  const platform = request.platform;
  const operation = request.operation;
  const entityLayer = operationLayer(request.entity, operation);
  const draft = builtin(operation, platform);
  overlay(draft, request.applicationDefaults, "application");
  overlay(draft, request.entity?.defaults, "entity");
  overlay(draft, platformLayer(request.applicationDefaults, platform), "platform");
  overlay(draft, platformLayer(request.entity?.defaults, platform), "platform");
  overlay(draft, entityLayer, "operation");
  overlay(draft, platformLayer(entityLayer, platform), "platform");

  if (draft.sidebar === "inherit") {
    const applicationSidebar = request.applicationDefaults?.chrome?.sidebar;
    draft.sidebar = applicationSidebar && applicationSidebar !== "inherit" ? applicationSidebar : "hidden";
    draft.sidebarSource = applicationSidebar && applicationSidebar !== "inherit" ? "application" : "builtin";
    draft.sidebarInherited = true;
  }

  const work = request.workArea ?? { x: 0, y: 0, width: 1280, height: 800 };
  const complexity = request.complexity ?? SIMPLE_COMPLEXITY;
  const profile = resolveSizeProfile(draft.sizeProfile, complexity);
  const box = profileBox(profile);
  let width = draft.width ?? box.width;
  let height = draft.height ?? box.height;
  const minWidth = draft.minWidth ?? box.minWidth;
  const minHeight = draft.minHeight ?? box.minHeight;
  let remembered = false;
  let maximized = false;
  let state = draft.state;
  if (state === "remember" && !draft.rememberState) state = "auto";
  const canRemember = draft.rememberState && (state === "remember" || state === "auto");
  if (canRemember && request.remembered && rememberedValid(request.remembered, work, minWidth, minHeight)) {
    remembered = true;
    maximized = request.remembered.maximized;
    width = request.remembered.width;
    height = request.remembered.height;
    draft.windowStateSource = "remembered";
  } else if (state === "remember") {
    state = "auto";
    draft.windowStateSource = "capability-fallback";
  }

  let fillViewport = false;
  if (!remembered && state === "maximized") {
    maximized = platform === "desktop";
    fillViewport = platform === "web";
  }
  if (!remembered && state === "auto" && profile === "large" && (width > work.width || height > work.height)) {
    maximized = platform === "desktop";
    fillViewport = platform === "web";
  }
  width = clamp(width, minWidth, draft.maxWidthSet ? draft.maxWidth ?? Number.MAX_SAFE_INTEGER : Number.MAX_SAFE_INTEGER);
  height = clamp(height, minHeight, draft.maxHeightSet ? draft.maxHeight ?? Number.MAX_SAFE_INTEGER : Number.MAX_SAFE_INTEGER);
  if (width > work.width || height > work.height) {
    if (state === "normal" || (state === "auto" && profile !== "large")) {
      width = Math.min(width, Math.max(minWidth, work.width));
      height = Math.min(height, Math.max(minHeight, work.height));
      maximized = false;
      fillViewport = false;
    } else if (platform === "desktop") maximized = true;
    else if (platform === "web") fillViewport = true;
  }
  if (remembered && request.remembered) fillViewport = request.remembered.maximized && platform === "web";

  const mode = draft.mode;
  const windowApplied = mode === "workspace" && platform === "desktop";
  let mobilePresentation = draft.mobilePresentation;
  const layout = layoutFor(mode, platform, mobilePresentation, complexity, maximized || fillViewport, state);
  if (!windowApplied) maximized = false;
  if (layout === "fullscreen") mobilePresentation = "full-screen";
  const x = work.x + Math.max(0, Math.floor((work.width - width) / 2));
  const y = work.y + Math.max(0, Math.floor((work.height - height) / 2));

  return {
    mode,
    modeSource: draft.modeSource,
    target: resolveTarget(draft.target, platform),
    targetSource: draft.target === "auto" ? "capability-fallback" : draft.targetSource,
    sidebar: draft.sidebar,
    sidebarSource: draft.sidebarSource,
    sidebarInherited: draft.sidebarInherited,
    applicationHeader: draft.applicationHeader,
    informationBar: draft.informationBar,
    informationBarSource: draft.informationBarSource,
    informationBarExplicitlyHidden: draft.informationBar === "hidden" && ["operation", "entity", "platform", "application"].includes(draft.informationBarSource),
    breadcrumb: draft.breadcrumb,
    workspaceTabs: draft.workspaceTabs,
    windowSizingApplied: windowApplied,
    attemptsBrowserResize: false,
    layout,
    requestedState: state,
    sizeProfile: profile,
    maximized: maximized && windowApplied,
    width: windowApplied ? width : 0,
    height: windowApplied ? height : 0,
    contentWidth: mode === "workspace" && platform !== "mobile" ? width : 0,
    contentHeight: mode === "workspace" && platform !== "mobile" ? height : 0,
    minWidth: windowApplied ? minWidth : 0,
    minHeight: windowApplied ? minHeight : 0,
    maxWidth: windowApplied ? draft.maxWidth ?? null : null,
    maxHeight: windowApplied ? draft.maxHeight ?? null : null,
    resizable: platform === "desktop" && draft.resizable,
    rememberState: draft.rememberState,
    rememberedStateRestored: remembered && mode === "workspace" && platform !== "mobile",
    mobilePresentation,
    mobileInformationBar: draft.mobileInformationBar,
    mobileActions: draft.mobileActions,
    metadataGrantsPermission: false,
    windowStateSource: draft.windowStateSource,
    x: windowApplied ? x : 0,
    y: windowApplied ? y : 0
  };
}

function layoutFor(
  mode: PresentationMode,
  platform: PresentationPlatform,
  mobile: MobileFormPresentation,
  complexity: FormComplexityHint,
  fill: boolean,
  state: WorkspaceWindowState
): ResolvedEntityPresentation["layout"] {
  if (mode === "popup") return "popup";
  if (platform === "mobile") {
    const simple = !complexity.transactionLayout && complexity.childGridCount === 0 && complexity.tabCount <= 1 && complexity.sectionCount <= 1 && complexity.visibleFieldCount <= 8 && complexity.simultaneousPanelCount < 2;
    return mobile === "bottom-sheet" && simple ? "bottom-sheet" : "fullscreen";
  }
  if (platform === "web") return state === "maximized" || fill ? "fill" : "constrained";
  return fill ? "maximized" : "normal";
}

function rememberedValid(saved: RememberedWindowState, work: DisplayWorkArea, minWidth: number, minHeight: number): boolean {
  if (saved.maximized) return work.width >= minWidth && work.height >= minHeight;
  if (saved.width < minWidth || saved.height < minHeight) return false;
  if (saved.width > work.width || saved.height > work.height) return false;
  return saved.x >= work.x && saved.y >= work.y && saved.x + saved.width <= work.x + work.width && saved.y + saved.height <= work.y + work.height;
}

function resolveTarget(target: PresentationTarget, platform: PresentationPlatform): PresentationTarget {
  if (target !== "auto") return target;
  if (platform === "desktop") return "sdi";
  if (platform === "mobile") return "current-window";
  return "new-tab";
}

function profileBox(profile: Exclude<WorkspaceSizeProfile, "auto">): { width: number; height: number; minWidth: number; minHeight: number } {
  if (profile === "compact") return { width: COMPACT_WIDTH, height: COMPACT_HEIGHT, minWidth: 600, minHeight: 450 };
  if (profile === "large") return { width: LARGE_WIDTH, height: LARGE_HEIGHT, minWidth: 1000, minHeight: 700 };
  return { width: STANDARD_WIDTH, height: STANDARD_HEIGHT, minWidth: 700, minHeight: 500 };
}

function operationLayer(metadata: EntityFormPresentationMetadata | null | undefined, operation: EntityFormOperation): OperationFormPresentation | undefined {
  if (operation === "edit") return metadata?.edit;
  if (operation === "view") return metadata?.view;
  return metadata?.create;
}

function platformLayer(layer: OperationFormPresentation | null | undefined, platform: PresentationPlatform): OperationFormPresentation | undefined {
  return layer?.platformOverrides?.[platform];
}

function builtin(operation: EntityFormOperation, platform: PresentationPlatform): Draft {
  return {
    mode: "popup",
    modeSource: "builtin",
    target: "auto",
    targetSource: "builtin",
    sidebar: "hidden",
    sidebarSource: "builtin",
    sidebarInherited: false,
    applicationHeader: "compact",
    informationBar: operation === "create" ? "hidden" : "compact",
    informationBarSource: "builtin",
    breadcrumb: platform === "mobile" ? "hidden" : "visible",
    workspaceTabs: platform === "mobile" ? "hidden" : "visible",
    state: "auto",
    windowStateSource: "builtin",
    sizeProfile: "auto",
    maxWidthSet: false,
    maxHeightSet: false,
    resizable: platform === "desktop",
    rememberState: false,
    mobilePresentation: "full-screen",
    mobileInformationBar: "collapsible",
    mobileActions: "sticky-bottom"
  };
}

function overlay(draft: Draft, layer: OperationFormPresentation | null | undefined, source: PresentationSource): void {
  if (!layer) return;
  if (layer.mode) {
    draft.mode = layer.mode;
    draft.modeSource = source;
  }
  if (layer.target) {
    draft.target = layer.target;
    draft.targetSource = source;
  }
  const chrome = layer.chrome;
  if (chrome?.sidebar) {
    draft.sidebar = chrome.sidebar;
    draft.sidebarSource = source;
    draft.sidebarInherited = false;
  }
  if (chrome?.applicationHeader) draft.applicationHeader = chrome.applicationHeader;
  if (chrome?.informationBar) {
    draft.informationBar = chrome.informationBar;
    draft.informationBarSource = source;
  }
  if (chrome?.breadcrumb) draft.breadcrumb = chrome.breadcrumb;
  if (chrome?.workspaceTabs) draft.workspaceTabs = chrome.workspaceTabs;
  const window = layer.window;
  if (window?.state) {
    draft.state = window.state;
    draft.windowStateSource = source;
  }
  if (window?.sizeProfile) draft.sizeProfile = window.sizeProfile;
  if (window?.width !== undefined) draft.width = window.width;
  if (window?.height !== undefined) draft.height = window.height;
  if (window?.minWidth !== undefined) draft.minWidth = window.minWidth;
  if (window?.minHeight !== undefined) draft.minHeight = window.minHeight;
  if (window && "maxWidth" in window) {
    draft.maxWidth = window.maxWidth;
    draft.maxWidthSet = true;
  }
  if (window && "maxHeight" in window) {
    draft.maxHeight = window.maxHeight;
    draft.maxHeightSet = true;
  }
  if (window?.resizable !== undefined) draft.resizable = window.resizable;
  if (window?.rememberState !== undefined) draft.rememberState = window.rememberState;
  if (layer.mobile?.presentation) draft.mobilePresentation = layer.mobile.presentation;
  if (layer.mobile?.informationBar) draft.mobileInformationBar = layer.mobile.informationBar;
  if (layer.mobile?.actions) draft.mobileActions = layer.mobile.actions;
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(Math.max(value, min), max);
}
