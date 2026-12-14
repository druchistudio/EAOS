import type { ThemeAppearanceProfile, ThemeDefinition } from "@eaos/design-tokens";
import { adminShellStyle } from "@eaos/ui/runtime";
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

export function shellStyle(profile: ThemeAppearanceProfile, appearance: "light" | "dark" = "light"): Record<string, string> {
  return adminShellStyle(profile, appearance);
}
