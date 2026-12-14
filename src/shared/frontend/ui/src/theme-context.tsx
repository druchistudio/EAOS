import React from "react";
import {
  BUTTON_TOKEN_REQUIREMENTS,
  TOKEN_CONTRACT_VERSION,
  TYPOGRAPHY_ROLE_IDS,
  effectiveFontSize,
  isTypographyScale,
  resolveRole,
  resolveRoleStyle,
  resolveTheme,
  type ResolveThemeResult,
  type ThemeAppearanceProfile,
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
  "color.focus": ["--color-focus", "--tw-ring-color"],
  "color.success": ["--color-success"],
  "color.successForeground": ["--color-success-foreground"],
  "color.danger": ["--color-danger"],
  "color.dangerForeground": ["--color-danger-foreground"],
  "color.foreground": ["--color-foreground"],
  "color.mutedForeground": ["--color-muted-foreground"],
  "color.placeholderForeground": ["--color-placeholder-foreground"]
};

const SCALAR_VALUE = /^(?:#[0-9a-f]{3}|#[0-9a-f]{6}|(?:0|[1-9]\d*)(?:\.\d+)?(?:px|rem))$/;

export interface ThemeContextValue {
  readonly context: ThemeContextName;
  readonly mode: ThemeMode;
  readonly values: Readonly<Record<string, string>>;
  readonly cssVariables: Readonly<Record<string, string>>;
  readonly typographyScale: number;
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
  appearance,
  typographyScale = 1,
  children
}: {
  context: ThemeContextName;
  mode?: ThemeMode;
  productDefaults?: Readonly<Record<string, TokenInputValue>>;
  contextOverrides?: Readonly<Record<string, TokenInputValue>>;
  componentOverrides?: Readonly<Record<string, TokenInputValue>>;
  appearance?: ThemeAppearanceProfile;
  typographyScale?: number;
  children?: React.ReactNode;
}) {
  const scale = appearance ? appearance.typographyScale : typographyScale;
  if (!isTypographyScale(scale)) {
    return (
      <div data-theme={context} data-theme-mode={mode} data-theme-status="invalid" role="alert">
        Typography scale must be from 0.6 to 3.0 in steps of 0.1.
      </div>
    );
  }
  const result = resolveTheme({
    contractVersion: TOKEN_CONTRACT_VERSION,
    context,
    mode,
    productDefaults,
    contextOverrides,
    componentOverrides,
    appearance
  });
  if (!result.ok) {
    return (
      <div data-theme={context} data-theme-mode={mode} data-theme-status="invalid" role="alert">
        {result.errors[0]?.message ?? "Theme resolution failed."}
      </div>
    );
  }

  const cssVariables = cssVariablesFrom(result);
  const fontBody = appearance
    ? resolveRoleStyle(appearance, "primary-content-text", emptyRoleGeometry)?.fontSize ?? "1rem"
    : `${scale}rem`;
  const buttonText = buttonTextVariables(scale, appearance);
  const value: ThemeContextValue = {
    context,
    mode,
    values: result.values,
    cssVariables,
    typographyScale: scale
  };
  const style = {
    backgroundColor: result.values["color.background"],
    ...cssVariables,
    "--eaos-type-scale": String(scale),
    "--eaos-font-body": fontBody,
    ...buttonText,
    ...roleVariableReset(fontBody),
    ...(appearance ? roleVariables(appearance) : {})
  } as React.CSSProperties;
  const rootId = React.useId().replace(/:/g, "");
  const focusColor = cssVariables["--color-focus"];
  const focusRule = focusColor
    ? `[data-theme-root="${rootId}"] button{--tw-ring-color:${focusColor}}`
    : "";
  const scaleRule = `[data-theme-root="${rootId}"]{--eaos-font-body:${fontBody}}`;
  const placeholderRule = `[data-theme-root="${rootId}"] input::placeholder,[data-theme-root="${rootId}"] textarea::placeholder{color:var(--color-placeholder-foreground,#475569);opacity:1;font-family:var(--eaos-role-placeholder-text-family,inherit);font-size:var(--eaos-role-placeholder-text-size,inherit);font-weight:var(--eaos-role-placeholder-text-weight,inherit);line-height:var(--eaos-role-placeholder-text-line-height,inherit);letter-spacing:var(--eaos-role-placeholder-text-spacing,inherit);text-transform:var(--eaos-role-placeholder-text-transform,inherit);font-style:var(--eaos-role-placeholder-text-style,inherit)}[data-theme-root="${rootId}"] input:disabled,[data-theme-root="${rootId}"] textarea:disabled,[data-theme-root="${rootId}"] select:disabled{color:var(--color-muted-foreground,#334155)}`;
  const motionRule = `@media (prefers-reduced-motion: reduce){[data-theme-root="${rootId}"] button{transition:none}}`;
  const rules = [focusRule, scaleRule, placeholderRule, motionRule].filter((rule) => rule.length > 0).join("");

  return (
    <ThemeReactContext.Provider value={value}>
      <div data-theme={context} data-theme-mode={mode} data-theme-status="ready" data-theme-root={rootId} style={style}>
        {rules.length > 0 ? <style>{rules}</style> : null}
        {children}
      </div>
    </ThemeReactContext.Provider>
  );
}

const emptyRoleGeometry = { width: "0px", height: "0px", padding: "0px", borderWidth: "0px", radius: "0px" };

/**
 * `button-text` is size `sm`, weight 500, and line height 1.4 in the Stage 1 role.
 * An appearance supplies the resolved role. Without one, the same size step follows
 * `typographyScale`, and the other metrics stay on those role defaults. The font
 * family is published only from an appearance so this path does not load a treatment.
 */
function buttonTextVariables(scale: number, appearance: ThemeAppearanceProfile | undefined): Record<string, string> {
  const resolved = appearance ? resolveRoleStyle(appearance, "button-text", emptyRoleGeometry) : null;
  const role = appearance ? resolveRole(appearance, "button-text") : null;
  if (resolved && role) {
    return {
      "--eaos-button-text-size": resolved.fontSize,
      "--eaos-button-text-line-height": String(resolved.lineHeight),
      "--eaos-button-text-letter-spacing": resolved.letterSpacing,
      "--eaos-button-text-weight": String(resolved.fontWeight),
      "--eaos-button-text-family": resolved.fontFamily,
      "--eaos-button-text-transform": role.textTransform,
      "--eaos-button-text-style": role.italic ? "italic" : "normal"
    };
  }
  return {
    "--eaos-button-text-size": effectiveFontSize("sm", scale),
    "--eaos-button-text-line-height": "1.4",
    "--eaos-button-text-letter-spacing": "0em",
    "--eaos-button-text-weight": "500",
    "--eaos-button-text-transform": "none",
    "--eaos-button-text-style": "normal"
  };
}

/** Keeps a nested provider from inheriting another context's role variables. */
function roleVariableReset(fontBody: string): Record<string, string> {
  const variables: Record<string, string> = {};
  for (const id of TYPOGRAPHY_ROLE_IDS) {
    const prefix = `--eaos-role-${id}`;
    variables[`${prefix}-size`] = fontBody;
    variables[`${prefix}-line-height`] = "inherit";
    variables[`${prefix}-weight`] = "inherit";
    variables[`${prefix}-family`] = "inherit";
    variables[`${prefix}-spacing`] = "inherit";
    variables[`${prefix}-transform`] = "inherit";
    variables[`${prefix}-style`] = "inherit";
  }
  return variables;
}

function roleVariables(appearance: ThemeAppearanceProfile): Record<string, string> {
  const variables: Record<string, string> = {};
  for (const id of TYPOGRAPHY_ROLE_IDS) {
    const resolved = resolveRoleStyle(appearance, id, emptyRoleGeometry);
    const role = appearance.roles[id];
    if (!resolved || !role) continue;
    const prefix = `--eaos-role-${id}`;
    variables[`${prefix}-size`] = resolved.fontSize;
    variables[`${prefix}-line-height`] = String(resolved.lineHeight);
    variables[`${prefix}-weight`] = String(resolved.fontWeight);
    variables[`${prefix}-family`] = resolved.fontFamily;
    variables[`${prefix}-spacing`] = resolved.letterSpacing;
    variables[`${prefix}-transform`] = role.textTransform;
    variables[`${prefix}-style`] = role.italic ? "italic" : "normal";
  }
  return variables;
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
