import {
  APPEARANCE_SETTING_KEYS,
  INTERFACE_ZOOM,
  USER_SETTING_CATEGORIES,
  normalizeInterfaceZoom,
  type ThemeModePreference,
  type UserSettingDto
} from "./contracts";

export const USER_SETTINGS_CACHE_KEY = "eaos.user-settings.cache.v1";
export const USER_SETTINGS_EVENT = "eaos-user-settings-changed";

export interface UserSettingsScope {
  readonly userId: string;
  readonly applicationCode: string;
  readonly instanceId: string;
}

export interface CachedUserSettings {
  readonly settings: readonly UserSettingDto[];
  readonly loadedAt: string;
}

type CacheFile = Record<string, CachedUserSettings>;

export function userSettingsScopeKey(scope: UserSettingsScope): string {
  return [scope.userId, scope.applicationCode, scope.instanceId].map(encodeURIComponent).join("|");
}

export function readCachedUserSettings(scope: UserSettingsScope): CachedUserSettings | null {
  if (typeof localStorage === "undefined") return null;
  try {
    const parsed = JSON.parse(localStorage.getItem(USER_SETTINGS_CACHE_KEY) ?? "{}") as CacheFile;
    const entry = parsed[userSettingsScopeKey(scope)];
    if (!entry || !Array.isArray(entry.settings)) return null;
    return entry;
  } catch {
    return null;
  }
}

export function writeCachedUserSettings(scope: UserSettingsScope, settings: readonly UserSettingDto[]): void {
  if (typeof localStorage === "undefined") return;
  const file = readCacheFile();
  file[userSettingsScopeKey(scope)] = { settings: [...settings], loadedAt: new Date().toISOString() };
  localStorage.setItem(USER_SETTINGS_CACHE_KEY, JSON.stringify(file));
  window.dispatchEvent(new CustomEvent(USER_SETTINGS_EVENT, { detail: scope }));
}

export function clearCachedUserSettings(scope?: UserSettingsScope): void {
  if (typeof localStorage === "undefined") return;
  if (!scope) {
    localStorage.removeItem(USER_SETTINGS_CACHE_KEY);
    window.dispatchEvent(new Event(USER_SETTINGS_EVENT));
    return;
  }
  const file = readCacheFile();
  delete file[userSettingsScopeKey(scope)];
  localStorage.setItem(USER_SETTINGS_CACHE_KEY, JSON.stringify(file));
  window.dispatchEvent(new CustomEvent(USER_SETTINGS_EVENT, { detail: scope }));
}

export function getSettingValue(settings: readonly UserSettingDto[], category: string, key: string): unknown {
  return settings.find((item) => item.category === category && item.settingKey === key)?.settingValue;
}

export function appearanceFromSettings(settings: readonly UserSettingDto[]): {
  appearanceMode: ThemeModePreference;
  themeId: string;
  typographyScale: number;
  interfaceZoom: number;
  adminLayout: string | null;
} {
  const mode = getSettingValue(settings, USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.themeMode);
  const theme = getSettingValue(settings, USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.theme);
  const typography = getSettingValue(settings, USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.typography);
  const zoom = getSettingValue(settings, USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.interfaceZoom);
  const layout = getSettingValue(settings, USER_SETTING_CATEGORIES.appearance, APPEARANCE_SETTING_KEYS.adminLayout);
  const typographyScale = coerceTypographyScale(typography);
  return {
    appearanceMode: mode === "dark" || mode === "system" || mode === "light" ? mode : "light",
    themeId: typeof theme === "string" && theme.trim() ? theme : "eaos-admin-default",
    typographyScale,
    interfaceZoom: normalizeInterfaceZoom(zoom, INTERFACE_ZOOM.defaultValue),
    adminLayout: typeof layout === "string" && layout.trim() ? layout : null
  };
}

function coerceTypographyScale(value: unknown): number {
  const numeric = typeof value === "number" ? value
    : typeof value === "string" && value.trim() !== "" && Number.isFinite(Number(value)) ? Number(value)
      : null;
  if (numeric === null || numeric < 0.6 || numeric > 3) return 1;
  return Math.round(numeric * 10) / 10;
}

function readCacheFile(): CacheFile {
  try {
    const parsed = JSON.parse(localStorage.getItem(USER_SETTINGS_CACHE_KEY) ?? "{}") as unknown;
    return parsed && typeof parsed === "object" ? parsed as CacheFile : {};
  } catch {
    return {};
  }
}
