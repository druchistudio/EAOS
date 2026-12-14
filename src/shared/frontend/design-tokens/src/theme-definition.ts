export const THEME_SCHEMA_VERSION = 1;

export const PALETTE_IDS = ["primary", "secondary", "accent", "neutral", "custom"] as const;
export const SHADE_KEYS = ["50", "100", "200", "300", "400", "500", "600", "700", "800", "900"] as const;
export const ROLE_SIZE_KEYS = ["xs", "sm", "md", "lg", "xl", "xxl"] as const;
export const TYPOGRAPHY_ROLE_IDS = [
  "application-name-text",
  "page-header-text",
  "page-description-text",
  "section-header-text",
  "section-description-text",
  "panel-title-text",
  "primary-content-text",
  "secondary-content-text",
  "card-title-text",
  "card-description-text",
  "navigation-text",
  "navigation-group-text",
  "breadcrumb-text",
  "tab-text",
  "button-text",
  "form-label-text",
  "input-text",
  "placeholder-text",
  "helper-text",
  "table-header-text",
  "table-cell-text",
  "badge-text",
  "caption-text",
  "footer-status-text",
  "tooltip-text"
] as const;

export const ROLE_SIZE_REM: Readonly<Record<RoleSizeKey, number>> = {
  xs: 0.75,
  sm: 0.875,
  md: 1,
  lg: 1.125,
  xl: 1.25,
  xxl: 1.5
};

export const PROFILE_RADIUS_LENGTHS = {
  none: "0px",
  xs: "2px",
  sm: "4px",
  md: "6px",
  lg: "12px",
  xl: "16px",
  full: "9999px"
} as const;

const HEX = /^#[0-9a-f]{6}$/;
const STABLE_ID = /^[a-z0-9][a-z0-9-]{2,63}$/;
const UUID_ID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const LENGTH = /^(?:0|[1-9]\d*)(?:\.\d+)?(?:px|rem)$/;

export type PaletteId = (typeof PALETTE_IDS)[number];
export type ShadeKey = (typeof SHADE_KEYS)[number];
export type RoleSizeKey = (typeof ROLE_SIZE_KEYS)[number];
export type TypographyRoleId = (typeof TYPOGRAPHY_ROLE_IDS)[number];
export type ThemeDiagnosticCode =
  | "SCHEMA_VERSION"
  | "IDENTITY"
  | "APPEARANCE_MISSING"
  | "PALETTE_SHADE"
  | "REFERENCE_UNKNOWN"
  | "INHERITANCE_CYCLE"
  | "TYPOGRAPHY_SCALE_RANGE"
  | "TYPOGRAPHY_SCALE_STEP"
  | "TYPOGRAPHY_ROLE"
  | "RADIUS_LOCKED"
  | "TREATMENT_PRESET_UNAVAILABLE"
  | "TREATMENT_INVALID"
  | "TREATMENT_NOT_AUTHORIZED"
  | "ACTIVE_STEP_UNRESOLVED"
  | "TYPOGRAPHY_SCALE_NOT_ON_STEP";

export interface ThemeDiagnostic {
  readonly path: string;
  readonly code: ThemeDiagnosticCode;
  readonly message: string;
}

export type ThemeColor =
  | { readonly source: "palette"; readonly palette: PaletteId; readonly shade: ShadeKey }
  | { readonly source: "utility"; readonly utility: "white" | "black" }
  | { readonly source: "hex"; readonly value: string; readonly alpha?: number }
  | { readonly source: "ref"; readonly ref: string };

export interface ThemePalette {
  readonly displayName: string;
  readonly shades: Readonly<Record<ShadeKey, string>>;
}

export interface SemanticColors {
  readonly primary: ThemeColor;
  readonly primaryForeground: ThemeColor;
  readonly secondary: ThemeColor;
  readonly secondaryForeground: ThemeColor;
  readonly accent: ThemeColor;
  readonly accentForeground: ThemeColor;
  readonly surface: ThemeColor;
  readonly surfaceForeground: ThemeColor;
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly successBackground: ThemeColor;
  readonly successForeground: ThemeColor;
  readonly successBorder: ThemeColor;
  readonly warningBackground: ThemeColor;
  readonly warningForeground: ThemeColor;
  readonly warningBorder: ThemeColor;
  readonly errorBackground: ThemeColor;
  readonly errorForeground: ThemeColor;
  readonly errorBorder: ThemeColor;
  readonly infoBackground: ThemeColor;
  readonly infoForeground: ThemeColor;
  readonly infoBorder: ThemeColor;
  readonly mutedBackground: ThemeColor;
  readonly mutedForeground: ThemeColor;
  readonly border: ThemeColor;
  readonly subtleBorder: ThemeColor;
  readonly ring: ThemeColor;
  readonly disabledForeground: ThemeColor;
  readonly placeholderForeground: ThemeColor;
  readonly overlay: ThemeColor;
  readonly selectionBackground: ThemeColor;
  readonly selectionForeground: ThemeColor;
}

export interface NavigationState {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
}

export interface NavigationStates {
  readonly default: NavigationState;
  readonly hover: NavigationState;
  readonly active: NavigationState;
  readonly focus: NavigationState;
  readonly selected: NavigationState;
  readonly disabled: NavigationState;
}

export type BorderPosition = "none" | "all" | "left" | "top" | "right" | "bottom";
export type IndicatorPosition = "none" | "bottom" | "top" | "left" | "right";

export interface SidebarNavigation {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly border: ThemeColor;
  readonly divider: ThemeColor;
  readonly icon: ThemeColor;
  readonly mutedText: ThemeColor;
  readonly hoverBackground: ThemeColor;
  readonly hoverForeground: ThemeColor;
  readonly selectedBackground: ThemeColor;
  readonly selectedForeground: ThemeColor;
  readonly selectedBorderColor: ThemeColor;
  readonly selectedBorderPosition: BorderPosition;
  readonly selectedBorderThickness: string;
  readonly selectedBorderRadius: string;
  readonly navigationRole: TypographyRoleId;
  readonly navigationGroupRole: TypographyRoleId;
  readonly states: NavigationStates;
}

export interface TopBarNavigation {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly border: ThemeColor;
  readonly divider: ThemeColor;
  readonly icon: ThemeColor;
  readonly mutedText: ThemeColor;
  readonly hoverBackground: ThemeColor;
  readonly hoverForeground: ThemeColor;
  readonly selectedBackground: ThemeColor;
  readonly selectedForeground: ThemeColor;
  readonly selectedBorderColor: ThemeColor;
  readonly selectedBorderPosition: BorderPosition;
  readonly selectedBorderThickness: string;
  readonly selectedBorderRadius: string;
  readonly applicationNameRole: TypographyRoleId;
  /** Section 8 names a top-bar control role that section 10.3 does not list. This points at Primary Content Text. */
  readonly controlRole: TypographyRoleId;
  readonly states: NavigationStates;
}

export interface RightPanelContainer {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly border: ThemeColor;
  readonly mutedText: ThemeColor;
  readonly icon: ThemeColor;
  readonly titleRole: TypographyRoleId;
  readonly states: NavigationStates;
}

export interface RightPanelTabBar {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly border: ThemeColor;
  readonly unselectedForeground: ThemeColor;
  readonly hoverBackground: ThemeColor;
  readonly hoverForeground: ThemeColor;
  readonly tabRole: TypographyRoleId;
  readonly states: NavigationStates;
}

export interface RightPanelSelectedTab {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly border: ThemeColor;
  readonly indicatorColor: ThemeColor;
  readonly indicatorPosition: IndicatorPosition;
  readonly radius: string;
  readonly focusRing: ThemeColor;
  readonly states: NavigationStates;
}

export interface FooterNavigation {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly mutedText: ThemeColor;
  readonly icon: ThemeColor;
  readonly border: ThemeColor;
  readonly statusRole: TypographyRoleId;
  readonly selectedBorderColor: ThemeColor;
  readonly selectedBorderPosition: "none";
  readonly selectedBorderThickness: string;
  readonly selectedBorderRadius: string;
  readonly states: NavigationStates;
}

export interface NavigationProfile {
  readonly sidebar: SidebarNavigation;
  readonly topBar: TopBarNavigation;
  readonly rightPanel: RightPanelContainer;
  readonly rightPanelTabBar: RightPanelTabBar;
  readonly rightPanelSelectedTab: RightPanelSelectedTab;
  readonly footer: FooterNavigation;
}

export interface ButtonVariantTokens {
  readonly background: ThemeColor;
  readonly foreground: ThemeColor;
  readonly border: ThemeColor;
}

export interface ComponentProfile {
  readonly cardBackground: ThemeColor;
  readonly cardForeground: ThemeColor;
  readonly cardBorder: ThemeColor;
  readonly cardRadius: string;
  readonly cardTitleRole: TypographyRoleId;
  readonly cardDescriptionRole: TypographyRoleId;
  readonly cardElevation: "flat" | "soft" | "raised" | "floating";
  readonly dialogTitleBackground: ThemeColor;
  readonly dialogTitleForeground: ThemeColor;
  readonly dialogTitleBorder: ThemeColor;
  readonly dialogTitleRole: TypographyRoleId;
  readonly dialogSurface: ThemeColor;
  readonly dialogForeground: ThemeColor;
  readonly dialogBorder: ThemeColor;
  readonly dialogElevation: "flat" | "soft" | "raised" | "floating";
  readonly mutedBackground: ThemeColor;
  readonly mutedForeground: ThemeColor;
  readonly border: ThemeColor;
  readonly subtleBorder: ThemeColor;
  readonly ring: ThemeColor;
  readonly focusRingWidth: string;
  readonly focusRingOffset: string;
  readonly controlRadius: string;
  readonly inputBackground: ThemeColor;
  readonly inputForeground: ThemeColor;
  readonly inputBorder: ThemeColor;
  readonly inputFocusBorder: ThemeColor;
  readonly placeholderForeground: ThemeColor;
  readonly disabledBackground: ThemeColor;
  readonly disabledForeground: ThemeColor;
  readonly validationErrorBorder: ThemeColor;
  readonly validationSuccessBorder: ThemeColor;
  readonly tableHeaderBackground: ThemeColor;
  readonly tableHeaderForeground: ThemeColor;
  readonly tableRowBackground: ThemeColor;
  readonly tableAlternateRowBackground: ThemeColor;
  readonly tableHoverRowBackground: ThemeColor;
  readonly tableSelectedRowBackground: ThemeColor;
  readonly tableGridBorder: ThemeColor;
  readonly tableHeaderRole: TypographyRoleId;
  readonly tableCellRole: TypographyRoleId;
  readonly tableDensity: "compact" | "comfortable" | "spacious";
  readonly buttons: {
    readonly primary: ButtonVariantTokens;
    readonly secondary: ButtonVariantTokens;
    readonly outline: ButtonVariantTokens;
    readonly ghost: ButtonVariantTokens;
    readonly destructive: ButtonVariantTokens;
    readonly success: ButtonVariantTokens;
    readonly danger: ButtonVariantTokens;
  };
  readonly density: "compact" | "comfortable" | "spacious";
  readonly elevation: "flat" | "soft" | "raised" | "floating";
  readonly radiusScale: Readonly<typeof PROFILE_RADIUS_LENGTHS>;
}

export interface TypographyRole {
  readonly id: TypographyRoleId;
  readonly fontFamily: string;
  readonly size: RoleSizeKey;
  readonly fontWeight: number;
  readonly lineHeight: number | string;
  readonly letterSpacing: string;
  readonly textTransform: "none" | "uppercase" | "lowercase" | "capitalize";
  readonly italic: boolean;
  readonly inheritsFrom?: TypographyRoleId;
}

export interface LayoutProfile {
  readonly spacingScale: readonly number[];
  readonly spacingUnitPx: number;
  readonly topBarHeight: string;
  readonly sidebarWidth: string;
  readonly sidebarCollapsedWidth: string;
  readonly rightPanelWidth: string;
  readonly footerHeight: string;
  readonly controlHeight: string;
  readonly buttonHeight: string;
  readonly inputHeight: string;
  readonly contentPadding: string;
  readonly density: "compact" | "comfortable" | "spacious";
  readonly elevation: "flat" | "soft" | "raised" | "floating";
  readonly motion: "reduced" | "snappy" | "smooth" | "dramatic";
  readonly sidebarDurationMs: number;
  readonly rightPanelDurationMs: number;
  readonly dropdownDurationMs: number;
  readonly easing: string;
  readonly reducedMotionMs: number;
}

/** Structural treatment payload. Runtime validation uses the existing validateTreatment. */
export interface VisualTreatmentReference<TConfiguration = unknown> {
  readonly presetId: string;
  readonly schemaVersion: 1;
  readonly configuration: TConfiguration;
}

export interface ThemeAppearanceProfile<TConfiguration = unknown> {
  readonly palettes: Readonly<Record<PaletteId, ThemePalette>>;
  readonly white: string;
  readonly black: string;
  readonly semantic: SemanticColors;
  readonly navigation: NavigationProfile;
  readonly components: ComponentProfile;
  readonly typographyScale: number;
  readonly roles: Readonly<Record<TypographyRoleId, TypographyRole>>;
  readonly layout: LayoutProfile;
  readonly visualTreatment: VisualTreatmentReference<TConfiguration>;
}

export interface ThemeDefinition<TConfiguration = unknown> {
  readonly schemaVersion: number;
  readonly themeId: string;
  readonly themeName: string;
  readonly description: string;
  readonly themeVersion: number;
  readonly themeFamilyId?: string;
  readonly ownerType: "eaos" | "tenant";
  readonly ownerId: string;
  readonly scope: "global" | "tenant";
  readonly status: "draft" | "validated" | "published" | "archived";
  readonly applicability: "admin" | "cms";
  readonly designMode: "light" | "dark";
  readonly runtimeAppearance: "light" | "dark" | "system";
  readonly appearances: {
    readonly light: ThemeAppearanceProfile<TConfiguration>;
    readonly dark: ThemeAppearanceProfile<TConfiguration>;
  };
}

export interface ThemeValidation {
  readonly ok: boolean;
  readonly issues: readonly ThemeDiagnostic[];
}

export function typographyScaleTenths(value: number): number | null {
  if (!Number.isFinite(value)) return null;
  const tenths = Math.round(value * 10);
  if (Math.abs(value * 10 - tenths) > 1e-6) return null;
  return tenths;
}

export function isTypographyScale(value: number): boolean {
  const tenths = typographyScaleTenths(value);
  return tenths !== null && tenths >= 6 && tenths <= 30;
}

export function typographyScaleValues(): readonly number[] {
  return Array.from({ length: 25 }, (_, index) => (6 + index) / 10);
}

export function paletteColor(palette: PaletteId, shade: ShadeKey): ThemeColor {
  return { source: "palette", palette, shade };
}

export function utilityColor(utility: "white" | "black"): ThemeColor {
  return { source: "utility", utility };
}

export function hexColor(value: string, alpha?: number): ThemeColor {
  return alpha === undefined ? { source: "hex", value } : { source: "hex", value, alpha };
}

export function refColor(ref: string): ThemeColor {
  return { source: "ref", ref };
}

export function darkerShade(shade: ShadeKey): ShadeKey {
  const index = SHADE_KEYS.indexOf(shade);
  return SHADE_KEYS[Math.min(index + 1, SHADE_KEYS.length - 1)];
}

export function resolveThemeColor(appearance: ThemeAppearanceProfile, color: ThemeColor, stack: readonly string[] = []): string | null {
  if (color.source === "hex") return HEX.test(color.value) ? color.value : null;
  if (color.source === "utility") return color.utility === "white" ? appearance.white : appearance.black;
  if (color.source === "palette") {
    const shade = appearance.palettes[color.palette]?.shades[color.shade];
    return typeof shade === "string" && HEX.test(shade) ? shade : null;
  }
  if (stack.includes(color.ref)) return null;
  const target = semanticByRef(appearance, color.ref);
  if (!target) return null;
  return resolveThemeColor(appearance, target, [...stack, color.ref]);
}

export function effectiveFontSize(size: RoleSizeKey, scale: number): string {
  const rem = Math.round(ROLE_SIZE_REM[size] * scale * 1000) / 1000;
  return `${rem}rem`;
}

export function effectiveLineHeight(lineHeight: number | string, scale: number): number | string {
  if (typeof lineHeight === "number") return lineHeight;
  const match = /^((?:0|[1-9]\d*)(?:\.\d+)?)(px|rem)$/.exec(lineHeight);
  if (!match) return lineHeight;
  const next = Math.round(Number(match[1]) * scale * 1000) / 1000;
  return `${next}${match[2]}`;
}

export function resolveRole(appearance: ThemeAppearanceProfile, id: TypographyRoleId): TypographyRole | null {
  const seen = new Set<string>();
  let currentId: TypographyRoleId | undefined = id;
  let resolved: TypographyRole | null = null;
  while (currentId) {
    if (seen.has(currentId)) return null;
    seen.add(currentId);
    const role: TypographyRole | undefined = appearance.roles[currentId];
    if (!role) return resolved;
    resolved = role;
    currentId = role.inheritsFrom;
  }
  return resolved;
}

export interface ResolvedRoleStyle {
  readonly fontSize: string;
  readonly lineHeight: number | string;
  readonly letterSpacing: string;
  readonly fontWeight: number;
  readonly fontFamily: string;
  readonly width: string;
  readonly height: string;
  readonly padding: string;
  readonly borderWidth: string;
  readonly radius: string;
}

/** Font size and length line-height follow the scale. Geometry arguments are returned unchanged. */
export function resolveRoleStyle(
  appearance: ThemeAppearanceProfile,
  id: TypographyRoleId,
  geometry: { width: string; height: string; padding: string; borderWidth: string; radius: string }
): ResolvedRoleStyle | null {
  const role = resolveRole(appearance, id);
  if (!role || !isTypographyScale(appearance.typographyScale)) return null;
  return {
    fontSize: effectiveFontSize(role.size, appearance.typographyScale),
    lineHeight: effectiveLineHeight(role.lineHeight, appearance.typographyScale),
    letterSpacing: role.letterSpacing,
    fontWeight: role.fontWeight,
    fontFamily: role.fontFamily,
    width: geometry.width,
    height: geometry.height,
    padding: geometry.padding,
    borderWidth: geometry.borderWidth,
    radius: geometry.radius
  };
}

export function validateThemeDefinition(theme: ThemeDefinition, treatmentIssues: readonly ThemeDiagnostic[] = []): ThemeValidation {
  const issues: ThemeDiagnostic[] = [...treatmentIssues];
  if (theme.schemaVersion !== THEME_SCHEMA_VERSION) {
    issues.push(issue("(schema)", "SCHEMA_VERSION", "Unsupported theme schema version."));
  }
  if (!isThemeId(theme.themeId) || theme.themeName.trim().length === 0 || theme.themeName.trim().length > 80 || theme.themeVersion < 1) {
    issues.push(issue("themeId", "IDENTITY", "Theme identity, name, or version is invalid."));
  }
  if (theme.description.length > 280) {
    issues.push(issue("description", "IDENTITY", "Description is longer than 280 characters."));
  }
  if (theme.themeFamilyId !== undefined && theme.themeFamilyId.trim().length === 0) {
    issues.push(issue("themeFamilyId", "IDENTITY", "Theme family id must be absent or non-empty."));
  }
  if (theme.ownerId.trim().length === 0) {
    issues.push(issue("ownerId", "IDENTITY", "Owner id is empty."));
  }
  if (!theme.appearances?.light || !theme.appearances?.dark) {
    issues.push(issue("appearances", "APPEARANCE_MISSING", "Light and Dark appearances are both required."));
    return { ok: !issues.some((item) => item.code !== "ACTIVE_STEP_UNRESOLVED" && item.code !== "TYPOGRAPHY_SCALE_NOT_ON_STEP"), issues };
  }
  validateAppearance(theme.appearances.light, "appearances.light", issues);
  validateAppearance(theme.appearances.dark, "appearances.dark", issues);
  const blocking = issues.filter((item) => item.code !== "ACTIVE_STEP_UNRESOLVED" && item.code !== "TYPOGRAPHY_SCALE_NOT_ON_STEP");
  return { ok: blocking.length === 0, issues };
}

function validateAppearance(appearance: ThemeAppearanceProfile, path: string, issues: ThemeDiagnostic[]) {
  for (const paletteId of PALETTE_IDS) {
    const palette = appearance.palettes?.[paletteId];
    if (!palette || palette.displayName.trim().length === 0) {
      issues.push(issue(`${path}.palettes.${paletteId}`, "PALETTE_SHADE", "Palette is missing."));
      continue;
    }
    for (const shade of SHADE_KEYS) {
      const value = palette.shades?.[shade];
      if (typeof value !== "string" || !HEX.test(value)) {
        issues.push(issue(`${path}.palettes.${paletteId}.${shade}`, "PALETTE_SHADE", "Shade must be a #RRGGBB color."));
      }
    }
  }
  if (!HEX.test(appearance.white) || !HEX.test(appearance.black)) {
    issues.push(issue(`${path}.utilities`, "PALETTE_SHADE", "White and black utilities must be #RRGGBB colors."));
  }
  const tenths = typographyScaleTenths(appearance.typographyScale);
  if (tenths === null || tenths < 6 || tenths > 30) {
    if (!Number.isFinite(appearance.typographyScale) || appearance.typographyScale < 0.6 || appearance.typographyScale > 3) {
      issues.push(issue(`${path}.typographyScale`, "TYPOGRAPHY_SCALE_RANGE", "Typography scale must be from 0.6 to 3.0."));
    } else {
      issues.push(issue(`${path}.typographyScale`, "TYPOGRAPHY_SCALE_STEP", "Typography scale must use a 0.1 step."));
    }
  }
  for (const roleId of TYPOGRAPHY_ROLE_IDS) {
    const role = appearance.roles?.[roleId];
    if (!role || !ROLE_SIZE_KEYS.includes(role.size)) {
      issues.push(issue(`${path}.roles.${roleId}`, "TYPOGRAPHY_ROLE", "Typography role is missing or has an unknown size."));
      continue;
    }
    if (role.inheritsFrom && !appearance.roles[role.inheritsFrom]) {
      issues.push(issue(`${path}.roles.${roleId}`, "REFERENCE_UNKNOWN", "Typography role inheritance target is missing."));
    }
    if (roleInheritanceCycle(appearance, roleId)) {
      issues.push(issue(`${path}.roles.${roleId}`, "INHERITANCE_CYCLE", "Typography role inheritance cycles."));
    }
  }
  const radius = appearance.components?.radiusScale;
  if (!radius || radius.md !== "6px" || radius.lg !== "12px" || radius.xl !== "16px") {
    issues.push(issue(`${path}.components.radiusScale`, "RADIUS_LOCKED", "Profile radii 6px, 12px, and 16px are locked."));
  }
  if (!radius || radius.none !== "0px" || radius.xs !== "2px" || radius.sm !== "4px" || radius.full !== "9999px") {
    issues.push(issue(`${path}.components.radiusScale`, "RADIUS_LOCKED", "Profile radius vocabulary does not match the approved scale."));
  }
  if (appearance.navigation?.footer?.states?.active?.background?.source === "ref") {
    issues.push(issue(`${path}.navigation.footer.states.active.background`, "ACTIVE_STEP_UNRESOLVED", "Active navigation color cannot move one palette step."));
  }
  for (const [key, color] of Object.entries(appearance.semantic ?? {})) {
    if (!isThemeColor(color) || resolveThemeColor(appearance, color) === null) {
      issues.push(issue(`${path}.semantic.${key}`, "REFERENCE_UNKNOWN", "Semantic color does not resolve."));
    }
  }
  if (!LENGTH.test(appearance.layout?.topBarHeight ?? "") || !LENGTH.test(appearance.layout?.sidebarWidth ?? "")) {
    issues.push(issue(`${path}.layout`, "IDENTITY", "Layout dimensions must be px or rem lengths."));
  }
  const treatment = appearance.visualTreatment;
  if (!treatment || treatment.schemaVersion !== 1 || treatment.presetId.trim().length === 0) {
    issues.push(issue(`${path}.visualTreatment`, "TREATMENT_INVALID", "Visual treatment reference is incomplete."));
  }
}

function roleInheritanceCycle(appearance: ThemeAppearanceProfile, start: TypographyRoleId): boolean {
  const seen = new Set<string>();
  let current: TypographyRoleId | undefined = start;
  while (current) {
    if (seen.has(current)) return true;
    seen.add(current);
    current = appearance.roles[current]?.inheritsFrom;
  }
  return false;
}

function semanticByRef(appearance: ThemeAppearanceProfile, ref: string): ThemeColor | null {
  if (ref.startsWith("semantic.")) {
    const key = ref.slice("semantic.".length) as keyof SemanticColors;
    const color = appearance.semantic[key];
    return isThemeColor(color) ? color : null;
  }
  return null;
}

function isThemeColor(value: unknown): value is ThemeColor {
  if (!value || typeof value !== "object") return false;
  const source = (value as { source?: unknown }).source;
  return source === "palette" || source === "utility" || source === "hex" || source === "ref";
}

function isThemeId(value: string): boolean {
  return STABLE_ID.test(value) || UUID_ID.test(value);
}

function issue(path: string, code: ThemeDiagnosticCode, message: string): ThemeDiagnostic {
  return { path, code, message };
}
