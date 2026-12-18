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
export {
  APPEARANCE_SETTING_KEYS,
  INTERFACE_ZOOM,
  USER_SETTINGS_CACHE_KEY,
  UserSettingsProvider,
  USER_SETTING_CATEGORIES,
  appearanceFromSettings,
  clearCachedUserSettings,
  clearUserSettingsCache,
  createUserSettingsClient,
  defaultInterfaceZoom,
  interfaceZoomStyle,
  isInterfaceZoom,
  normalizeInterfaceZoom,
  readCachedUserSettings,
  useUserSettings,
  useUserSettingsOptional,
  writeCachedUserSettings
} from "./user-settings";
export type {
  FavouriteSettingItem,
  FavouriteSettingValue,
  SetSettingOptions,
  UserSettingDto,
  UserSettingMutationStatus,
  UserSettingsClient,
  UserSettingsContextValue,
  UserSettingsProviderProps,
  UserSettingsScope
} from "./user-settings";
