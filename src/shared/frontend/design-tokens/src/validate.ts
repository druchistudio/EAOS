import { validateTokenInput, type TokenDefinition, type TokenInputValue } from "./contract";

export interface TokenIssue {
  readonly token: string;
  readonly code:
    | "unsupported-version"
    | "invalid-context"
    | "invalid-mode"
    | "unknown-key"
    | "protected"
    | "invalid-value"
    | "invalid-required"
    | "component-override-forbidden"
    | "unknown-reference"
    | "cycle"
    | "type-mismatch"
    | "missing-required";
  readonly message: string;
}

export type OverrideLayer = "product" | "context" | "component";

export function applyExactOverrides(
  definitions: readonly TokenDefinition[],
  base: ReadonlyMap<string, TokenInputValue>,
  overrides: Readonly<Record<string, TokenInputValue>> | undefined,
  layer: OverrideLayer
): { readonly next: Map<string, TokenInputValue>; readonly issues: TokenIssue[] } {
  const next = new Map(base);
  const issues: TokenIssue[] = [];
  if (!overrides) return { next, issues };
  const byKey = new Map(definitions.map((entry) => [entry.key, entry]));
  for (const key of Object.keys(overrides).sort()) {
    const entry = byKey.get(key);
    if (!entry) {
      issues.push({ token: key, code: "unknown-key", message: `Unknown token ${key}.` });
      continue;
    }
    if (entry.protection === "protected") {
      issues.push({ token: key, code: "protected", message: `Protected token ${key} cannot be overridden.` });
      continue;
    }
    if (layer === "component" && entry.componentOverride !== "allowed") {
      issues.push({ token: key, code: "component-override-forbidden", message: `Component override is not permitted for ${key}.` });
      continue;
    }
    const valueIssue = validateTokenInput(entry.type, overrides[key]);
    if (valueIssue) {
      issues.push({ token: key, code: entry.requirement === "required" ? "invalid-required" : "invalid-value", message: valueIssue });
      continue;
    }
    next.set(key, overrides[key]);
  }
  return { next, issues };
}
