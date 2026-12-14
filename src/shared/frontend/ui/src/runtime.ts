export {
  PLATFORM_APPLICATIONS,
  PLATFORM_DEFAULT_THEME_ID,
  registrationByCode,
  resolveApiBaseUrl,
  resolveApplicationRuntime,
  shellUsesApprovedTemplate,
  type ApplicationIdentity,
  type ApplicationRegistration,
  type ApplicationRouteDefinition,
  type NavigationPresentation,
  type ResolvedApplicationRuntime
} from "./application-runtime";
export { AdminFooter, AdminRightPanel, AdminSidebar, AdminTopbar, AdminWorkspace } from "./admin-shell";
export type { AdminFooterItem, AdminShellBranding, AdminShellCrumb, AdminShellProfile, AdminShellWorkspaceOption } from "./admin-shell";
export { ApplicationRuntimeHost } from "./application-runtime-host";
export type { ApplicationRuntimeHostProps } from "./application-runtime-host";
export { readableDarkAppearance } from "./readable-dark";
export { adminShellStyle, EmptyNavigationState, UniversalAdminShell } from "./universal-admin-shell";
export type { UniversalAdminShellProps } from "./universal-admin-shell";
