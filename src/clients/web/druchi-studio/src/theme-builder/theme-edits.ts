import {
  PALETTE_IDS,
  SHADE_KEYS,
  resolveThemeColor,
  type ThemeAppearanceProfile,
  type ThemeColor,
  type ThemeDefinition,
  type TypographyRole,
  type TypographyRoleId
} from "@eaos/design-tokens";

type PaletteId = (typeof PALETTE_IDS)[number];
type ShadeKey = (typeof SHADE_KEYS)[number];
type ThemePalette = { displayName: string; shades: Record<ShadeKey, string> };
type Writable<T> = {
  -readonly [K in keyof T]: T[K] extends (...args: never[]) => unknown ? T[K] : T[K] extends object ? Writable<T[K]> : T[K];
};

export type EditableAppearance = "light" | "dark";
export type AppearanceMutator<T = unknown> = (appearance: Writable<ThemeAppearanceProfile<T>>) => void;

const MOTION_MS = {
  reduced: { sidebar: 0, panel: 0, dropdown: 0 },
  snappy: { sidebar: 80, panel: 80, dropdown: 60 },
  smooth: { sidebar: 200, panel: 200, dropdown: 150 },
  dramatic: { sidebar: 400, panel: 360, dropdown: 240 }
} as const;

export function cloneTheme<T>(theme: ThemeDefinition<T>): ThemeDefinition<T> {
  return structuredClone(theme);
}

export function editAppearance<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  edit: (appearance: Writable<ThemeAppearanceProfile<T>>) => void
): ThemeDefinition<T> {
  const next = cloneTheme(theme);
  edit(next.appearances[mode] as Writable<ThemeAppearanceProfile<T>>);
  return next;
}

export function setPaletteShade<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  palette: PaletteId,
  shade: ShadeKey,
  hex: string
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    const current = appearance.palettes[palette];
    writablePalettes(appearance)[palette] = { ...current, shades: { ...current.shades, [shade]: hex } };
  });
}

export function setPaletteShades<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  palette: PaletteId,
  shades: Record<ShadeKey, string>
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    writablePalettes(appearance)[palette] = { ...appearance.palettes[palette], shades };
  });
}

export function setPaletteName<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  palette: PaletteId,
  displayName: string
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    writablePalettes(appearance)[palette] = { ...appearance.palettes[palette], displayName };
  });
}

export function setSemanticColor<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  key: keyof ThemeAppearanceProfile["semantic"],
  color: ThemeColor
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    appearance.semantic[key] = color;
  });
}

export function setTypographyScale<T>(theme: ThemeDefinition<T>, mode: EditableAppearance, scale: number): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    appearance.typographyScale = scale;
  });
}

export function setRole<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  roleId: TypographyRoleId,
  patch: Partial<Omit<TypographyRole, "id">>
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    appearance.roles[roleId] = { ...appearance.roles[roleId], ...patch, id: roleId };
  });
}

export function setDensity<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  density: ThemeAppearanceProfile["components"]["density"]
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    appearance.components.density = density;
    appearance.components.tableDensity = density;
    appearance.layout.density = density;
  });
}

export function setElevation<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  elevation: ThemeAppearanceProfile["components"]["elevation"]
): ThemeDefinition<T> {
  return editAppearance(theme, mode, (appearance) => {
    appearance.components.elevation = elevation;
    appearance.layout.elevation = elevation;
  });
}

export function setMotion<T>(
  theme: ThemeDefinition<T>,
  mode: EditableAppearance,
  motion: ThemeAppearanceProfile["layout"]["motion"]
): ThemeDefinition<T> {
  const timing = MOTION_MS[motion];
  return editAppearance(theme, mode, (appearance) => {
    appearance.layout.motion = motion;
    appearance.layout.sidebarDurationMs = timing.sidebar;
    appearance.layout.rightPanelDurationMs = timing.panel;
    appearance.layout.dropdownDurationMs = timing.dropdown;
  });
}

const paletteRef = (palette: PaletteId, shade: ShadeKey): ThemeColor => ({ source: "palette", palette, shade });
const utilityRef = (utility: "white" | "black"): ThemeColor => ({ source: "utility", utility });

/** Gives the editor's Dark profile its own dark surfaces. Light is not read or changed. */
export function withReadableDarkProfile<T>(theme: ThemeDefinition<T>): ThemeDefinition<T> {
  return editAppearance(theme, "dark", (appearance) => {
    appearance.semantic.background = paletteRef("neutral", "900");
    appearance.semantic.foreground = utilityRef("white");
    appearance.semantic.surface = paletteRef("neutral", "800");
    appearance.semantic.surfaceForeground = paletteRef("neutral", "50");
    appearance.semantic.mutedBackground = paletteRef("neutral", "800");
    appearance.semantic.mutedForeground = paletteRef("neutral", "300");
    appearance.semantic.border = paletteRef("neutral", "700");
    appearance.semantic.subtleBorder = paletteRef("neutral", "800");
    appearance.semantic.placeholderForeground = paletteRef("neutral", "400");
    appearance.semantic.selectionBackground = paletteRef("primary", "800");
    appearance.semantic.selectionForeground = utilityRef("white");
    appearance.navigation.topBar.background = paletteRef("neutral", "800");
    appearance.navigation.topBar.foreground = utilityRef("white");
    appearance.navigation.topBar.border = paletteRef("neutral", "700");
    appearance.navigation.sidebar.background = paletteRef("neutral", "800");
    appearance.navigation.sidebar.foreground = utilityRef("white");
    appearance.navigation.sidebar.mutedText = paletteRef("neutral", "400");
    appearance.navigation.sidebar.border = paletteRef("neutral", "700");
    appearance.navigation.rightPanel.background = paletteRef("neutral", "800");
    appearance.navigation.rightPanel.foreground = utilityRef("white");
    appearance.navigation.rightPanel.border = paletteRef("neutral", "700");
    appearance.navigation.rightPanelTabBar.background = paletteRef("neutral", "900");
    appearance.navigation.rightPanelTabBar.foreground = paletteRef("neutral", "300");
    appearance.navigation.rightPanelSelectedTab.background = paletteRef("primary", "700");
    appearance.navigation.rightPanelSelectedTab.foreground = utilityRef("white");
    appearance.navigation.footer.background = paletteRef("neutral", "900");
    appearance.navigation.footer.foreground = paletteRef("neutral", "300");
    appearance.navigation.footer.border = paletteRef("neutral", "700");
    appearance.components.dialogTitleBackground = paletteRef("neutral", "800");
    appearance.components.dialogTitleForeground = utilityRef("white");
    appearance.components.tableHeaderBackground = paletteRef("neutral", "800");
    appearance.components.tableHeaderForeground = utilityRef("white");
    appearance.components.tableRowBackground = paletteRef("neutral", "900");
    appearance.components.tableAlternateRowBackground = paletteRef("neutral", "800");
    appearance.components.inputBackground = paletteRef("neutral", "800");
    appearance.components.inputForeground = utilityRef("white");
    appearance.components.inputBorder = paletteRef("neutral", "700");
    appearance.components.disabledBackground = paletteRef("neutral", "800");
    appearance.components.disabledForeground = paletteRef("neutral", "300");
  });
}

export function resolvedSemantic(appearance: ThemeAppearanceProfile, key: keyof ThemeAppearanceProfile["semantic"]): string | null {
  return resolveThemeColor(appearance, appearance.semantic[key]);
}

function writablePalettes<T>(appearance: ThemeAppearanceProfile<T>): Record<PaletteId, ThemePalette> {
  return appearance.palettes as Record<PaletteId, ThemePalette>;
}
