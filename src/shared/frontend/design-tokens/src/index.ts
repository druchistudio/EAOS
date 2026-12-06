export const defaultDesignTokens = {
  color: {
    primary: "#2563eb",
    accent: "#14b8a6",
    surface: "#ffffff",
    background: "#f5f7fb"
  },
  radius: { sm: "6px", md: "12px", lg: "16px" }
} as const;
export type DesignTokens = typeof defaultDesignTokens;

export {
  BUTTON_TOKEN_REQUIREMENTS,
  THEME_CONTEXTS,
  TOKEN_CONTRACT_VERSION,
  tokenDictionary,
  validateDictionary,
  validateTokenInput
} from "./contract";
export type {
  ComponentOverridePolicy,
  DictionaryIssue,
  OverrideProtection,
  ThemeContextName,
  ThemeMode,
  TokenDefinition,
  TokenInputValue,
  TokenLayer,
  TokenLiteral,
  TokenRequirement,
  TokenValueType
} from "./contract";
export {
  PALETTE_IDS,
  PROFILE_RADIUS_LENGTHS,
  ROLE_SIZE_KEYS,
  ROLE_SIZE_REM,
  SHADE_KEYS,
  THEME_SCHEMA_VERSION,
  TYPOGRAPHY_ROLE_IDS,
  effectiveFontSize,
  effectiveLineHeight,
  hexColor,
  isTypographyScale,
  paletteColor,
  refColor,
  resolveRole,
  resolveRoleStyle,
  resolveThemeColor,
  typographyScaleValues,
  utilityColor,
  validateThemeDefinition
} from "./theme-definition";
export type {
  ThemeAppearanceProfile,
  ThemeColor,
  ThemeDefinition,
  ThemeDiagnostic,
  ThemeValidation,
  TypographyRole,
  TypographyRoleId,
  VisualTreatmentReference
} from "./theme-definition";
export {
  THEME_PROFILE_VERSION,
  assembleDefaultThemeDefinition,
  profileTokenOverrides
} from "./theme-profile";
export { resolveTheme } from "./resolve";
export type { ResolveThemeInput, ResolveThemeResult, TokenFallback } from "./resolve";
export type { TokenIssue } from "./validate";
