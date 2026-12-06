import {
  THEME_CONTEXTS,
  TOKEN_CONTRACT_VERSION,
  tokenDictionary,
  validateTokenInput,
  type ThemeContextName,
  type ThemeMode,
  type TokenInputValue,
  type TokenLiteral
} from "./contract";
import { profileTokenOverrides } from "./theme-profile";
import type { ThemeAppearanceProfile } from "./theme-definition";
import { applyExactOverrides, type TokenIssue } from "./validate";

export interface TokenFallback {
  readonly token: string;
  readonly context: ThemeContextName;
  readonly source: "platform";
}

export interface ResolveThemeInput {
  readonly contractVersion: string;
  readonly context: ThemeContextName;
  readonly mode: ThemeMode;
  readonly productDefaults?: Readonly<Record<string, TokenInputValue>>;
  readonly contextOverrides?: Readonly<Record<string, TokenInputValue>>;
  readonly componentOverrides?: Readonly<Record<string, TokenInputValue>>;
  readonly appearance?: ThemeAppearanceProfile;
}

export interface ResolveThemeResult {
  readonly ok: boolean;
  readonly contractVersion: string;
  readonly context: ThemeContextName;
  readonly mode: ThemeMode;
  readonly values: Readonly<Record<string, string>>;
  readonly errors: readonly TokenIssue[];
  readonly fallbacks: readonly TokenFallback[];
}

export function resolveTheme(input: ResolveThemeInput): ResolveThemeResult {
  const gate: TokenIssue[] = [];
  if (input.contractVersion !== TOKEN_CONTRACT_VERSION) {
    gate.push({ token: "(contract)", code: "unsupported-version", message: `Unsupported token contract version ${input.contractVersion}.` });
  }
  if (!THEME_CONTEXTS.includes(input.context)) {
    gate.push({ token: "(context)", code: "invalid-context", message: "Theme context must be admin or cms." });
  }
  if (input.mode !== "preview" && input.mode !== "applied") {
    gate.push({ token: "(mode)", code: "invalid-mode", message: "Theme mode must be preview or applied." });
  }
  if (gate.length > 0) return failure(input, gate);

  const platform = new Map(tokenDictionary.map((entry) => [entry.key, entry.value]));
  const product = applyExactOverrides(tokenDictionary, platform, input.productDefaults, "product");
  const contextOverrides = {
    ...(input.appearance ? profileTokenOverrides(input.appearance) : {}),
    ...input.contextOverrides
  };
  const context = applyExactOverrides(tokenDictionary, product.next, contextOverrides, "context");
  const component = applyExactOverrides(tokenDictionary, context.next, input.componentOverrides, "component");
  const overrideIssues = [...product.issues, ...context.issues, ...component.issues];
  if (overrideIssues.length > 0) return failure(input, overrideIssues);

  const byKey = new Map(tokenDictionary.map((entry) => [entry.key, entry]));
  const working = component.next;
  const errors: TokenIssue[] = [];
  const memo = new Map<string, string>();

  function resolveKey(key: string, stack: readonly string[]): string | null {
    const cached = memo.get(key);
    if (cached !== undefined) return cached;
    if (stack.includes(key)) {
      errors.push({ token: key, code: "cycle", message: `Reference cycle at ${key}.` });
      return null;
    }
    const entry = byKey.get(key);
    const value = working.get(key);
    if (!entry || value === undefined) {
      errors.push({ token: key, code: "missing-required", message: `Missing token ${key}.` });
      return null;
    }
    if (value.kind === "reference") {
      const target = byKey.get(value.token);
      if (!target || !working.has(value.token)) {
        errors.push({ token: key, code: "unknown-reference", message: `Unknown reference ${value.token}.` });
        return null;
      }
      if (target.type !== entry.type) {
        errors.push({ token: key, code: "type-mismatch", message: `${key} cannot reference ${value.token}.` });
        return null;
      }
      const resolved = resolveKey(value.token, [...stack, key]);
      if (resolved === null) return null;
      memo.set(key, resolved);
      return resolved;
    }
    const valueIssue = validateTokenInput(entry.type, value);
    if (valueIssue) {
      errors.push({
        token: key,
        code: entry.requirement === "required" ? "invalid-required" : "invalid-value",
        message: valueIssue
      });
      return null;
    }
    const rendered = renderLiteral(value);
    if (rendered === null) {
      errors.push({ token: key, code: "invalid-value", message: `${key} does not render to a scalar value.` });
      return null;
    }
    memo.set(key, rendered);
    return rendered;
  }

  const values: Record<string, string> = {};
  for (const entry of tokenDictionary) {
    const rendered = resolveKey(entry.key, []);
    if (rendered !== null) values[entry.key] = rendered;
  }
  if (errors.length > 0) return failure(input, errors);

  const supplied = new Set([
    ...Object.keys(input.productDefaults ?? {}),
    ...Object.keys(input.contextOverrides ?? {}),
    ...Object.keys(input.componentOverrides ?? {})
  ]);
  const fallbacks = tokenDictionary
    .filter((entry) => entry.requirement === "optional" && !supplied.has(entry.key))
    .map((entry) => ({ token: entry.key, context: input.context, source: "platform" as const }));

  return {
    ok: true,
    contractVersion: TOKEN_CONTRACT_VERSION,
    context: input.context,
    mode: input.mode,
    values,
    errors: [],
    fallbacks
  };
}

function failure(input: ResolveThemeInput, errors: readonly TokenIssue[]): ResolveThemeResult {
  return {
    ok: false,
    contractVersion: input.contractVersion,
    context: input.context,
    mode: input.mode,
    values: {},
    errors: [...errors].sort((left, right) => left.token.localeCompare(right.token) || left.code.localeCompare(right.code)),
    fallbacks: []
  };
}

function renderLiteral(value: TokenLiteral): string | null {
  switch (value.kind) {
    case "color":
      return value.value.toLowerCase();
    case "length":
    case "radius":
    case "letterSpacing":
    case "fontFamily":
      return value.value;
    case "number":
    case "fontWeight":
      return String(value.value);
    case "lineHeight":
      return String(value.value);
    case "shadow":
      return null;
    default:
      return null;
  }
}
