/**
 * Shared User Settings contracts for EAOS application and SMP clients.
 * Server persistence is authoritative when online. Browser cache is scoped by user + instance.
 */

export const USER_SETTING_CATEGORIES = {
  appearance: "appearance",
  list: "list",
  form: "form",
  favourites: "favourites",
  import: "import"
} as const;

export type UserSettingCategory = (typeof USER_SETTING_CATEGORIES)[keyof typeof USER_SETTING_CATEGORIES];

export const APPEARANCE_SETTING_KEYS = {
  adminLayout: "admin.layout",
  themeMode: "theme.mode",
  theme: "theme",
  typography: "typography",
  typographyRoles: "typography.roles",
  interfaceZoom: "interface.zoom"
} as const;

export const INTERFACE_ZOOM = {
  minimum: 50,
  maximum: 200,
  increment: 5,
  defaultValue: 100
} as const;

export type ThemeModePreference = "light" | "dark" | "system";

export interface UserSettingDto {
  readonly id: number;
  readonly userId: string;
  readonly category: string;
  readonly settingKey: string;
  readonly settingValue: unknown;
  readonly schemaVersion: number;
  readonly createdAt: string;
  readonly updatedAt: string;
  readonly rowVersion: string;
}

export interface UserSettingCollectionDto {
  readonly settings: readonly UserSettingDto[];
}

export interface UserSettingCategoryDto {
  readonly category: string;
  readonly settings: readonly UserSettingDto[];
}

export interface UserSettingUpdateRequest {
  readonly settingValue: unknown;
  readonly schemaVersion?: number;
  readonly expectedRowVersion?: string;
}

export interface FavouriteSettingItem {
  readonly type: "task" | "report" | "navigation" | "shortcut";
  readonly reference: string;
}

export interface FavouriteSettingValue {
  readonly items: readonly FavouriteSettingItem[];
}

export function isInterfaceZoom(value: unknown): value is number {
  return typeof value === "number"
    && Number.isInteger(value)
    && value >= INTERFACE_ZOOM.minimum
    && value <= INTERFACE_ZOOM.maximum
    && value % INTERFACE_ZOOM.increment === 0;
}

export function normalizeInterfaceZoom(value: unknown, fallback = INTERFACE_ZOOM.defaultValue): number {
  if (isInterfaceZoom(value)) return value;
  if (typeof value === "number" && Number.isFinite(value)) {
    const stepped = Math.round(value / INTERFACE_ZOOM.increment) * INTERFACE_ZOOM.increment;
    return Math.min(INTERFACE_ZOOM.maximum, Math.max(INTERFACE_ZOOM.minimum, stepped));
  }
  return fallback;
}

export function interfaceZoomStyle(zoomPercent: number): { zoom: number; ["--eaos-interface-zoom"]: string } {
  const zoom = normalizeInterfaceZoom(zoomPercent) / 100;
  return {
    zoom,
    ["--eaos-interface-zoom"]: String(zoom)
  };
}
