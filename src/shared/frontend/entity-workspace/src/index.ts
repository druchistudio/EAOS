export type {
  ApplicationHeaderChrome,
  DisplayWorkArea,
  EntityFormOperation,
  EntityFormPresentationMetadata,
  FormChromeMetadata,
  FormComplexityHint,
  InformationBarChrome,
  MobileActionPlacement,
  MobileFormPresentation,
  OperationFormPresentation,
  PresentationDiagnostic,
  PresentationMode,
  PresentationPlatform,
  PresentationSource,
  PresentationTarget,
  RememberedWindowState,
  SidebarChrome,
  VisibilityChrome,
  WorkspaceReusePolicy,
  WorkspaceSizeProfile,
  WorkspaceWindowMetadata,
  WorkspaceWindowState
} from "./presentation/model";
export { SIMPLE_COMPLEXITY, SUPPORTED_PRESENTATION_SCHEMA, resolveSizeProfile, validatePresentation } from "./presentation/model";
export { COMPACT_HEIGHT, COMPACT_WIDTH, LARGE_HEIGHT, LARGE_WIDTH, STANDARD_HEIGHT, STANDARD_WIDTH, resolvePresentation } from "./presentation/resolve";
export type { PresentationResolutionRequest, ResolvedEntityPresentation } from "./presentation/resolve";
export {
  DesktopWorkspaceAdapter,
  InMemoryDesktopWindowPort,
  InAppWorkspaceAdapter,
  MobileWorkspaceAdapter,
  WebWorkspaceAdapter,
  createBrowserWebTabPort,
  createTauriDesktopPort,
  detectPlatform
} from "./adapters/adapters";
export type { ContainerOpenResult, DesktopWindowPort, DesktopWindowRecord, TauriWindowApi, WebTabPort, WorkspaceContainerAdapter } from "./adapters/adapters";
export {
  MemoryWorkspaceStateStore,
  SessionWorkspaceStateStore,
  TenantDraftStore,
  assertWorkspaceUrlSafe,
  draftStorageKey,
  formReuseIdentity,
  readAuthorityFromUrl,
  sanitizePersistedState,
  workspaceIdFor,
  workspaceRoute,
  workspaceTargetName
} from "./workspace/identity";
export type { DraftExecutor, FormIdentityInput, PersistedWorkspaceState, TrustedWorkspaceContext, WorkspaceStateStore } from "./workspace/identity";
export { WorkspaceLifecycleManager } from "./workspace/lifecycle";
export type { CloseGuard, WorkspaceFormRecord } from "./workspace/lifecycle";
export { WORKSPACE_EVENT_TYPES, WORKSPACE_MESSAGE_SCHEMA_VERSION, WorkspaceCommunicationService, validateWorkspaceMessage, workspaceChannelName } from "./workspace/messages";
export type { WorkspaceEventType, WorkspaceMessage } from "./workspace/messages";
export { EntityWorkspaceManager } from "./workspace/manager";
export type { OpenFormInput, WorkspaceSnapshot } from "./workspace/manager";
export { MODELS_STABLE_ENTITY_ID, MODELS_WORKSPACE_ENTITY_ID, STUDIO_ENTITY_AUTHORING_ID, formPresentationForEntity } from "./policies/models-presentation";
export { EntityFormError, EntityFormService, InWindowPopupHost, assertNoUntrustedAuthority } from "./service/entity-form-service";
export type { EntityFormHandle, EntityFormOpenRequest, EntityFormServiceOptions, PopupHost } from "./service/entity-form-service";
export {
  EntityFormFooter,
  EntityFormHeader,
  EntityFormHost,
  EntityFormToolbar,
  EntityInformationBar,
  UnsavedChangesDialog,
  WorkspaceCloseDialog,
  WorkspaceHeader,
  WorkspaceShell,
  WorkspaceSwitcher,
  WorkspaceTitleBar,
  workspaceActionTitle,
  WorkspaceTabBar,
  useWorkspaceSnapshot
} from "./ui/shell";
