import React from "react";
import {
  BUTTON_TOKEN_REQUIREMENTS,
  TOKEN_CONTRACT_VERSION,
  TYPOGRAPHY_SCALES,
  resolveTheme,
  type ResolveThemeResult,
  type ThemeContextName,
  type ThemeMode,
  type TokenInputValue
} from "@eaos/design-tokens";

export { BUTTON_TOKEN_REQUIREMENTS };

const CSS_VARIABLES: Readonly<Record<string, readonly string[]>> = {
  "color.primary": ["--color-primary"],
  "color.primaryForeground": ["--color-primary-foreground"],
  "color.secondary": ["--color-secondary"],
  "color.secondaryForeground": ["--color-secondary-foreground"],
  "color.accent": ["--color-accent"],
  "color.accentForeground": ["--color-accent-foreground"],
  "color.accentSubtle": ["--color-accent-subtle"],
  "color.background": ["--color-background"],
  "color.surface": ["--color-surface"],
  "color.input": ["--color-input"],
  "color.focus": ["--color-focus", "--tw-ring-color"]
};

const SCALAR_VALUE = /^(?:#[0-9a-f]{3}|#[0-9a-f]{6}|(?:0|[1-9]\d*)(?:\.\d+)?(?:px|rem))$/;

export interface ThemeContextValue {
  readonly context: ThemeContextName;
  readonly mode: ThemeMode;
  readonly values: Readonly<Record<string, string>>;
  readonly cssVariables: Readonly<Record<string, string>>;
}

const ThemeReactContext = React.createContext<ThemeContextValue | null>(null);

export function useTheme(): ThemeContextValue {
  const value = React.useContext(ThemeReactContext);
  if (value === null) {
    throw new Error(
      "DruChi Elements theme context is missing. Wrap the tree in ThemeProvider with an explicit admin or cms context. Context is not inferred from the URL or hostname, and a missing provider does not fall back to the other theme."
    );
  }
  return value;
}

export function ThemeProvider({
  context,
  mode = "applied",
  productDefaults,
  contextOverrides,
  componentOverrides,
  children
}: {
  context: ThemeContextName;
  mode?: ThemeMode;
  productDefaults?: Readonly<Record<string, TokenInputValue>>;
  contextOverrides?: Readonly<Record<string, TokenInputValue>>;
  componentOverrides?: Readonly<Record<string, TokenInputValue>>;
  children?: React.ReactNode;
}) {
  const result = resolveTheme({
    contractVersion: TOKEN_CONTRACT_VERSION,
    context,
    mode,
    productDefaults,
    contextOverrides,
    componentOverrides
  });
  if (!result.ok) {
    return (
      <div data-theme={context} data-theme-mode={mode} data-theme-status="invalid" role="alert">
        {result.errors[0]?.message ?? "Theme resolution failed."}
      </div>
    );
  }

  const cssVariables = cssVariablesFrom(result);
  const value: ThemeContextValue = {
    context,
    mode,
    values: result.values,
    cssVariables
  };
  const scale = approvedScale(result.values["typography.scale"]);
  const style = {
    backgroundColor: result.values["color.background"],
    ...cssVariables,
    ...(scale ? { "--eaos-type-scale": scale } : {})
  } as React.CSSProperties;
  const rootId = React.useId().replace(/:/g, "");
  const focusColor = cssVariables["--color-focus"];
  const focusRule = focusColor
    ? `[data-theme-root="${rootId}"] button{--tw-ring-color:${focusColor}}`
    : "";
  const scaleRule = scale
    ? `[data-theme-root="${rootId}"]{--eaos-font-body:calc(1rem * var(--eaos-type-scale))}`
    : "";
  const motionRule = `@media (prefers-reduced-motion: reduce){[data-theme-root="${rootId}"] button{transition:none}}`;
  const rules = [focusRule, scaleRule, motionRule].filter((rule) => rule.length > 0).join("");

  return (
    <ThemeReactContext.Provider value={value}>
      <div data-theme={context} data-theme-mode={mode} data-theme-status="ready" data-theme-root={rootId} style={style}>
        {rules.length > 0 ? <style>{rules}</style> : null}
        {children}
      </div>
    </ThemeReactContext.Provider>
  );
}

function approvedScale(value: string | undefined): string | null {
  if (value === undefined) return null;
  return TYPOGRAPHY_SCALES.some((option) => String(option.multiplier) === value) ? value : null;
}

function cssVariablesFrom(result: ResolveThemeResult): Record<string, string> {
  const style: Record<string, string> = {};
  for (const [token, names] of Object.entries(CSS_VARIABLES)) {
    const value = result.values[token];
    if (value === undefined || !SCALAR_VALUE.test(value)) continue;
    for (const name of names) style[name] = value;
  }
  return style;
}
