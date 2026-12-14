import type { TokenInputValue } from "./contract";
import {
  darkerShade,
  hexColor,
  paletteColor,
  refColor,
  resolveThemeColor,
  utilityColor,
  type ButtonVariantTokens,
  type ComponentProfile,
  type LayoutProfile,
  type NavigationStates,
  type RoleSizeKey,
  type SemanticColors,
  type ThemeAppearanceProfile,
  type ThemeColor,
  type ThemeDefinition,
  type ThemePalette,
  type TypographyRole,
  type TypographyRoleId,
  type VisualTreatmentReference
} from "./theme-definition";

export const THEME_PROFILE_VERSION = 1;

const FONT_STACK = 'Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif';

const SHADE_ROWS: readonly (readonly [string, string, string, string, string, string])[] = [
  ["50", "#eff6ff", "#f5f3ff", "#f0fdfa", "#f8fafc", "#fff7ed"],
  ["100", "#dbeafe", "#ede9fe", "#ccfbf1", "#f1f5f9", "#ffedd5"],
  ["200", "#bfdbfe", "#ddd6fe", "#99f6e4", "#e2e8f0", "#fed7aa"],
  ["300", "#93c5fd", "#c4b5fd", "#5eead4", "#cbd5e1", "#fdba74"],
  ["400", "#60a5fa", "#a78bfa", "#2dd4bf", "#94a3b8", "#fb923c"],
  ["500", "#3b82f6", "#8b5cf6", "#14b8a6", "#64748b", "#f97316"],
  ["600", "#2563eb", "#7c3aed", "#0d9488", "#475569", "#ea580c"],
  ["700", "#1d4ed8", "#6d28d9", "#0f766e", "#334155", "#c2410c"],
  ["800", "#1e40af", "#5b21b6", "#115e59", "#1e293b", "#9a3412"],
  ["900", "#1e3a8a", "#4c1d95", "#134e4a", "#0f172a", "#7c2d12"]
];

export function assembleDefaultThemeDefinition<TConfiguration>(
  visualTreatment: VisualTreatmentReference<TConfiguration>
): ThemeDefinition<TConfiguration> {
  const light = appearance(visualTreatment);
  const dark = structuredClone(light);
  return {
    schemaVersion: THEME_PROFILE_VERSION,
    themeId: "eaos-admin-default",
    themeName: "EAOS Admin Default",
    description: "",
    themeVersion: 1,
    ownerType: "eaos",
    ownerId: "eaos",
    scope: "global",
    status: "draft",
    applicability: "admin",
    designMode: "light",
    runtimeAppearance: "system",
    appearances: { light, dark }
  };
}

export function profileTokenOverrides(appearance: ThemeAppearanceProfile): Record<string, TokenInputValue> {
  const overrides: Record<string, TokenInputValue> = {};
  const assign = (key: string, color: ThemeColor) => {
    const value = resolveThemeColor(appearance, color);
    if (value) overrides[key] = { kind: "color", value };
  };
  assign("color.primary", appearance.semantic.primary);
  assign("color.primaryForeground", appearance.semantic.primaryForeground);
  assign("color.secondary", appearance.semantic.secondary);
  assign("color.secondaryForeground", appearance.semantic.secondaryForeground);
  assign("color.accent", appearance.semantic.accent);
  assign("color.accentForeground", appearance.semantic.accentForeground);
  assign("color.background", appearance.semantic.background);
  assign("color.surface", appearance.semantic.surface);
  assign("color.input", appearance.components.inputBorder);
  assign("color.focus", appearance.semantic.ring);
  assign("color.success", appearance.semantic.successBackground);
  assign("color.successForeground", appearance.semantic.successForeground);
  assign("color.danger", appearance.semantic.errorBackground);
  assign("color.dangerForeground", utilityColor("white"));
  assign("color.foreground", appearance.semantic.foreground);
  assign("color.mutedForeground", appearance.semantic.mutedForeground);
  assign("color.placeholderForeground", appearance.semantic.placeholderForeground);
  return overrides;
}

function appearance<TConfiguration>(
  visualTreatment: VisualTreatmentReference<TConfiguration>
): ThemeAppearanceProfile<TConfiguration> {
  const semantic = semanticColors();
  return {
    palettes: {
      primary: palette("Primary", 1),
      secondary: palette("Secondary", 2),
      accent: palette("Accent", 3),
      neutral: palette("Neutral", 4),
      custom: palette("Custom", 5)
    },
    white: "#ffffff",
    black: "#000000",
    semantic,
    navigation: {
      sidebar: {
        background: paletteColor("neutral", "900"),
        foreground: utilityColor("white"),
        border: paletteColor("neutral", "800"),
        divider: paletteColor("neutral", "800"),
        icon: paletteColor("neutral", "200"),
        mutedText: paletteColor("neutral", "400"),
        hoverBackground: paletteColor("neutral", "800"),
        hoverForeground: utilityColor("white"),
        selectedBackground: paletteColor("primary", "700"),
        selectedForeground: utilityColor("white"),
        selectedBorderColor: paletteColor("primary", "400"),
        selectedBorderPosition: "left",
        selectedBorderThickness: "3px",
        selectedBorderRadius: "0px",
        navigationRole: "navigation-text",
        navigationGroupRole: "navigation-group-text",
        states: states(paletteColor("neutral", "900"), utilityColor("white"), paletteColor("neutral", "800"), utilityColor("white"), paletteColor("primary", "700"), utilityColor("white"), paletteColor("primary", darkerShade("700")), semantic.ring, semantic.disabledForeground)
      },
      topBar: {
        background: paletteColor("neutral", "900"),
        foreground: utilityColor("white"),
        border: paletteColor("neutral", "800"),
        divider: paletteColor("neutral", "800"),
        icon: paletteColor("neutral", "200"),
        mutedText: paletteColor("neutral", "400"),
        hoverBackground: paletteColor("neutral", "800"),
        hoverForeground: utilityColor("white"),
        selectedBackground: paletteColor("primary", "700"),
        selectedForeground: utilityColor("white"),
        selectedBorderColor: paletteColor("primary", "400"),
        selectedBorderPosition: "bottom",
        selectedBorderThickness: "2px",
        selectedBorderRadius: "0px",
        applicationNameRole: "application-name-text",
        controlRole: "primary-content-text",
        states: states(paletteColor("neutral", "900"), utilityColor("white"), paletteColor("neutral", "800"), utilityColor("white"), paletteColor("primary", "700"), utilityColor("white"), paletteColor("primary", darkerShade("700")), semantic.ring, semantic.disabledForeground)
      },
      rightPanel: {
        background: utilityColor("white"),
        foreground: refColor("semantic.foreground"),
        border: paletteColor("neutral", "200"),
        mutedText: refColor("semantic.mutedForeground"),
        icon: paletteColor("neutral", "700"),
        titleRole: "panel-title-text",
        states: states(utilityColor("white"), refColor("semantic.foreground"), paletteColor("neutral", "100"), refColor("semantic.foreground"), paletteColor("primary", "50"), paletteColor("primary", "700"), paletteColor("primary", darkerShade("50")), semantic.ring, semantic.disabledForeground)
      },
      rightPanelTabBar: {
        background: utilityColor("white"),
        foreground: refColor("semantic.foreground"),
        border: paletteColor("neutral", "200"),
        unselectedForeground: refColor("semantic.mutedForeground"),
        hoverBackground: paletteColor("neutral", "100"),
        hoverForeground: refColor("semantic.foreground"),
        tabRole: "tab-text",
        states: states(utilityColor("white"), refColor("semantic.foreground"), paletteColor("neutral", "100"), refColor("semantic.foreground"), paletteColor("primary", "50"), paletteColor("primary", "700"), paletteColor("primary", darkerShade("50")), semantic.ring, semantic.disabledForeground)
      },
      rightPanelSelectedTab: {
        background: paletteColor("primary", "50"),
        foreground: paletteColor("primary", "700"),
        border: paletteColor("primary", "600"),
        indicatorColor: paletteColor("primary", "600"),
        indicatorPosition: "bottom",
        radius: "0px",
        focusRing: semantic.ring,
        states: states(paletteColor("primary", "50"), paletteColor("primary", "700"), paletteColor("neutral", "100"), paletteColor("primary", "700"), paletteColor("primary", "50"), paletteColor("primary", "700"), paletteColor("primary", darkerShade("50")), semantic.ring, semantic.disabledForeground)
      },
      footer: {
        background: paletteColor("neutral", "100"),
        foreground: refColor("semantic.foreground"),
        mutedText: refColor("semantic.mutedForeground"),
        icon: paletteColor("neutral", "600"),
        border: paletteColor("neutral", "200"),
        statusRole: "footer-status-text",
        selectedBorderColor: refColor("semantic.border"),
        selectedBorderPosition: "none",
        selectedBorderThickness: "0px",
        selectedBorderRadius: "0px",
        states: {
          default: { background: paletteColor("neutral", "100"), foreground: paletteColor("neutral", "700") },
          hover: { background: refColor("semantic.mutedBackground"), foreground: refColor("semantic.foreground") },
          active: { background: refColor("semantic.selectionBackground"), foreground: refColor("semantic.foreground") },
          focus: { background: paletteColor("neutral", "100"), foreground: paletteColor("neutral", "700") },
          selected: { background: refColor("semantic.selectionBackground"), foreground: refColor("semantic.foreground") },
          disabled: { background: paletteColor("neutral", "100"), foreground: semantic.disabledForeground }
        }
      }
    },
    components: components(semantic),
    typographyScale: 1,
    roles: roles(),
    layout: layout(),
    visualTreatment
  };
}

function palette(displayName: string, column: 1 | 2 | 3 | 4 | 5): ThemePalette {
  const shades = Object.fromEntries(SHADE_ROWS.map((row) => [row[0], row[column]])) as ThemePalette["shades"];
  return { displayName, shades };
}

function semanticColors(): SemanticColors {
  return {
    primary: paletteColor("primary", "600"),
    primaryForeground: utilityColor("white"),
    secondary: paletteColor("secondary", "600"),
    secondaryForeground: utilityColor("white"),
    accent: paletteColor("accent", "500"),
    accentForeground: paletteColor("neutral", "900"),
    surface: utilityColor("white"),
    surfaceForeground: hexColor("#111111"),
    background: hexColor("#f5f7fb"),
    foreground: hexColor("#111111"),
    // Factory status defaults only. Backgrounds are the reference colors.
    // Foreground is the better of #ffffff and #000000 by relative-luminance contrast.
    // Border is a 0.28 linear sRGB mix of the background toward that foreground.
    successBackground: hexColor("#117335"),
    successForeground: hexColor("#ffffff"),
    successBorder: hexColor("#549a6e"),
    warningBackground: hexColor("#fbbf24"),
    warningForeground: hexColor("#000000"),
    warningBorder: hexColor("#b58a1a"),
    errorBackground: hexColor("#dc2626"),
    errorForeground: hexColor("#ffffff"),
    errorBorder: hexColor("#e66363"),
    infoBackground: hexColor("#4d53cc"),
    infoForeground: hexColor("#ffffff"),
    infoBorder: hexColor("#7f83da"),
    mutedBackground: paletteColor("neutral", "100"),
    mutedForeground: paletteColor("neutral", "700"),
    border: paletteColor("neutral", "200"),
    subtleBorder: paletteColor("neutral", "100"),
    ring: paletteColor("primary", "600"),
    disabledForeground: paletteColor("neutral", "600"),
    placeholderForeground: paletteColor("neutral", "600"),
    overlay: hexColor("#000000", 0.5),
    selectionBackground: paletteColor("primary", "100"),
    selectionForeground: paletteColor("primary", "900")
  };
}

function states(
  background: ThemeColor,
  foreground: ThemeColor,
  hoverBackground: ThemeColor,
  hoverForeground: ThemeColor,
  selectedBackground: ThemeColor,
  selectedForeground: ThemeColor,
  activeBackground: ThemeColor,
  ring: ThemeColor,
  disabledForeground: ThemeColor
): NavigationStates {
  return {
    default: { background, foreground },
    hover: { background: hoverBackground, foreground: hoverForeground },
    active: { background: activeBackground, foreground: selectedForeground },
    focus: { background, foreground: ring },
    selected: { background: selectedBackground, foreground: selectedForeground },
    disabled: { background, foreground: disabledForeground }
  };
}

function variant(background: ThemeColor, foreground: ThemeColor, border: ThemeColor): ButtonVariantTokens {
  return { background, foreground, border };
}

function components(semantic: SemanticColors): ComponentProfile {
  return {
    cardBackground: refColor("semantic.surface"),
    cardForeground: refColor("semantic.surfaceForeground"),
    cardBorder: refColor("semantic.border"),
    cardRadius: "12px",
    cardTitleRole: "card-title-text",
    cardDescriptionRole: "card-description-text",
    cardElevation: "soft",
    dialogTitleBackground: paletteColor("neutral", "100"),
    dialogTitleForeground: refColor("semantic.foreground"),
    dialogTitleBorder: refColor("semantic.border"),
    dialogTitleRole: "panel-title-text",
    dialogSurface: refColor("semantic.surface"),
    dialogForeground: refColor("semantic.surfaceForeground"),
    dialogBorder: refColor("semantic.border"),
    dialogElevation: "raised",
    mutedBackground: refColor("semantic.mutedBackground"),
    mutedForeground: refColor("semantic.mutedForeground"),
    border: refColor("semantic.border"),
    subtleBorder: refColor("semantic.subtleBorder"),
    ring: refColor("semantic.ring"),
    focusRingWidth: "2px",
    focusRingOffset: "2px",
    controlRadius: "6px",
    inputBackground: refColor("semantic.surface"),
    inputForeground: refColor("semantic.surfaceForeground"),
    inputBorder: refColor("semantic.border"),
    inputFocusBorder: paletteColor("primary", "600"),
    placeholderForeground: refColor("semantic.placeholderForeground"),
    disabledBackground: paletteColor("neutral", "100"),
    disabledForeground: refColor("semantic.disabledForeground"),
    validationErrorBorder: refColor("semantic.errorBorder"),
    validationSuccessBorder: refColor("semantic.successBorder"),
    tableHeaderBackground: paletteColor("neutral", "100"),
    tableHeaderForeground: refColor("semantic.foreground"),
    tableRowBackground: refColor("semantic.surface"),
    tableAlternateRowBackground: paletteColor("neutral", "50"),
    tableHoverRowBackground: paletteColor("neutral", "100"),
    tableSelectedRowBackground: paletteColor("primary", "50"),
    tableGridBorder: refColor("semantic.border"),
    tableHeaderRole: "table-header-text",
    tableCellRole: "table-cell-text",
    tableDensity: "comfortable",
    buttons: {
      primary: variant(refColor("semantic.primary"), refColor("semantic.primaryForeground"), refColor("semantic.primary")),
      secondary: variant(refColor("semantic.secondary"), refColor("semantic.secondaryForeground"), refColor("semantic.secondary")),
      outline: variant(refColor("semantic.surface"), refColor("semantic.foreground"), refColor("semantic.border")),
      ghost: variant(refColor("semantic.background"), refColor("semantic.foreground"), refColor("semantic.subtleBorder")),
      destructive: variant(refColor("semantic.errorForeground"), utilityColor("white"), refColor("semantic.errorBorder")),
      success: variant(refColor("semantic.successBackground"), utilityColor("white"), refColor("semantic.successBorder")),
      danger: variant(refColor("semantic.errorBackground"), utilityColor("white"), refColor("semantic.errorBorder"))
    },
    density: "comfortable",
    elevation: "soft",
    radiusScale: { none: "0px", xs: "2px", sm: "4px", md: "6px", lg: "12px", xl: "16px", full: "9999px" }
  };
}

function role(id: TypographyRoleId, size: RoleSizeKey, fontWeight: number, lineHeight: number, inheritsFrom?: TypographyRoleId): TypographyRole {
  return {
    id,
    fontFamily: FONT_STACK,
    size,
    fontWeight,
    lineHeight,
    letterSpacing: "0em",
    textTransform: "none",
    italic: false,
    ...(inheritsFrom ? { inheritsFrom } : {})
  };
}

function roles(): ThemeAppearanceProfile["roles"] {
  const entries: TypographyRole[] = [
    role("application-name-text", "xl", 600, 1.25),
    role("page-header-text", "xl", 600, 1.25, "application-name-text"),
    role("page-description-text", "sm", 400, 1.5),
    role("section-description-text", "sm", 400, 1.5, "page-description-text"),
    role("card-description-text", "sm", 400, 1.5, "page-description-text"),
    role("section-header-text", "lg", 600, 1.3),
    role("panel-title-text", "lg", 600, 1.3, "section-header-text"),
    role("card-title-text", "lg", 600, 1.3, "section-header-text"),
    role("primary-content-text", "md", 400, 1.5),
    role("navigation-text", "md", 400, 1.5, "primary-content-text"),
    role("tab-text", "md", 400, 1.5, "primary-content-text"),
    role("input-text", "md", 400, 1.5, "primary-content-text"),
    role("table-cell-text", "md", 400, 1.5, "primary-content-text"),
    role("secondary-content-text", "sm", 400, 1.5),
    role("breadcrumb-text", "sm", 400, 1.5, "secondary-content-text"),
    role("helper-text", "sm", 400, 1.5, "secondary-content-text"),
    role("caption-text", "sm", 400, 1.5, "secondary-content-text"),
    role("footer-status-text", "sm", 400, 1.5, "secondary-content-text"),
    role("tooltip-text", "sm", 400, 1.5, "secondary-content-text"),
    role("placeholder-text", "sm", 400, 1.5, "secondary-content-text"),
    role("button-text", "sm", 500, 1.4),
    role("form-label-text", "md", 500, 1.4),
    role("table-header-text", "sm", 500, 1.4, "button-text"),
    role("badge-text", "sm", 500, 1.4, "button-text"),
    role("navigation-group-text", "sm", 500, 1.4, "button-text")
  ];
  return Object.fromEntries(entries.map((entry) => [entry.id, entry])) as ThemeAppearanceProfile["roles"];
}

function layout(): LayoutProfile {
  return {
    spacingScale: [0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 16],
    spacingUnitPx: 4,
    topBarHeight: "48px",
    sidebarWidth: "264px",
    sidebarCollapsedWidth: "76px",
    rightPanelWidth: "320px",
    footerHeight: "28px",
    controlHeight: "36px",
    buttonHeight: "36px",
    inputHeight: "36px",
    contentPadding: "12px",
    density: "comfortable",
    elevation: "soft",
    motion: "smooth",
    sidebarDurationMs: 200,
    rightPanelDurationMs: 200,
    dropdownDurationMs: 150,
    easing: "ease-in-out",
    reducedMotionMs: 0
  };
}

