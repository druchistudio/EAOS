import { resolveThemeColor, type ThemeAppearanceProfile, type ThemeColor, type ThemeDefinition } from "@eaos/design-tokens";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { cloneTheme, withReadableDarkProfile } from "../theme-builder/theme-edits";

export type RuntimeAppearanceMode = "light" | "dark" | "system";

export interface RuntimeThemeChoice {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly theme: ThemeDefinition;
}

const defaultRuntimeTheme = withReadableDarkProfile(cloneTheme(createDefaultThemeDefinition()));

/** In-memory catalog. This is not a server-published theme list. */
export const RUNTIME_THEMES: readonly RuntimeThemeChoice[] = [
  {
    id: defaultRuntimeTheme.themeId,
    name: defaultRuntimeTheme.themeName,
    description: "Default Admin theme. Light and Dark are profiles of this definition.",
    theme: defaultRuntimeTheme
  }
];

export const DEFAULT_RUNTIME_THEME_ID = defaultRuntimeTheme.themeId;

export function runtimeThemeById(id: string): RuntimeThemeChoice {
  return RUNTIME_THEMES.find((theme) => theme.id === id) ?? RUNTIME_THEMES[0];
}

export function systemPrefersDark(): boolean {
  return window.matchMedia?.("(prefers-color-scheme: dark)")?.matches === true;
}

export function resolveRuntimeAppearance(mode: RuntimeAppearanceMode, prefersDark: boolean): "light" | "dark" {
  if (mode === "system") return prefersDark ? "dark" : "light";
  return mode;
}

export function resolveRuntimeProfile(
  theme: ThemeDefinition,
  mode: RuntimeAppearanceMode,
  prefersDark: boolean
): ThemeAppearanceProfile {
  return theme.appearances[resolveRuntimeAppearance(mode, prefersDark)];
}

export function withRuntimeTypographyScale(profile: ThemeAppearanceProfile, scale: number): ThemeAppearanceProfile {
  return { ...profile, typographyScale: scale };
}

export function shellStyle(profile: ThemeAppearanceProfile): Record<string, string> {
  const paint = (color: ThemeColor) => resolveThemeColor(profile, color) ?? "transparent";
  return {
    "--color-foreground": paint(profile.semantic.foreground),
    "--color-muted-foreground": paint(profile.semantic.mutedForeground),
    "--color-border": paint(profile.semantic.border),
    "--shell-topbar-bg": paint(profile.navigation.topBar.background),
    "--shell-topbar-fg": paint(profile.navigation.topBar.foreground),
    "--shell-topbar-border": paint(profile.navigation.topBar.border),
    "--shell-sidebar-bg": paint(profile.navigation.sidebar.background),
    "--shell-sidebar-fg": paint(profile.navigation.sidebar.foreground),
    "--shell-sidebar-muted": paint(profile.navigation.sidebar.mutedText),
    "--shell-sidebar-selected-bg": paint(profile.navigation.sidebar.selectedBackground),
    "--shell-sidebar-selected-fg": paint(profile.navigation.sidebar.selectedForeground),
    "--shell-panel-bg": paint(profile.navigation.rightPanel.background),
    "--shell-panel-fg": paint(profile.navigation.rightPanel.foreground),
    "--shell-panel-border": paint(profile.navigation.rightPanel.border),
    "--shell-tab-bg": paint(profile.navigation.rightPanelTabBar.background),
    "--shell-tab-fg": paint(profile.navigation.rightPanelTabBar.unselectedForeground),
    "--shell-tab-selected-bg": paint(profile.navigation.rightPanelSelectedTab.background),
    "--shell-tab-selected-fg": paint(profile.navigation.rightPanelSelectedTab.foreground),
    "--shell-footer-bg": paint(profile.navigation.footer.background),
    "--shell-footer-fg": paint(profile.navigation.footer.foreground),
    "--shell-footer-border": paint(profile.navigation.footer.border)
  };
}
