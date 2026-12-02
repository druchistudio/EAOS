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
  TYPOGRAPHY_SCALES,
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
  TokenValueType,
  TypographyScaleId
} from "./contract";
export { resolveTheme } from "./resolve";
export type { ResolveThemeInput, ResolveThemeResult, TokenFallback } from "./resolve";
export type { TokenIssue } from "./validate";
