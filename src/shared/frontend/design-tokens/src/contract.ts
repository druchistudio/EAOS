export const TOKEN_CONTRACT_VERSION = "1";

export const THEME_CONTEXTS = ["admin", "cms"] as const;

export type ThemeContextName = (typeof THEME_CONTEXTS)[number];
export type ThemeMode = "preview" | "applied";
export type TokenLayer = "primitive" | "semantic" | "component";
export type TokenValueType =
  | "color"
  | "length"
  | "number"
  | "fontFamily"
  | "fontWeight"
  | "lineHeight"
  | "letterSpacing"
  | "shadow"
  | "radius";
export type TokenRequirement = "required" | "optional";
export type OverrideProtection = "protected" | "overridable";
export type ComponentOverridePolicy = "allowed" | "forbidden";

export interface ColorValue { readonly kind: "color"; readonly value: string; }
export interface LengthValue { readonly kind: "length"; readonly value: string; }
export interface RadiusValue { readonly kind: "radius"; readonly value: string; }
export interface NumberValue { readonly kind: "number"; readonly value: number; }
export interface FontFamilyValue { readonly kind: "fontFamily"; readonly value: string; }
export interface FontWeightValue { readonly kind: "fontWeight"; readonly value: number; }
export interface LineHeightValue { readonly kind: "lineHeight"; readonly value: string | number; }
export interface LetterSpacingValue { readonly kind: "letterSpacing"; readonly value: string; }
export interface ShadowValue {
  readonly kind: "shadow";
  readonly offsetX: string;
  readonly offsetY: string;
  readonly blur: string;
  readonly spread: string;
  readonly color: string;
}
export interface ReferenceValue { readonly kind: "reference"; readonly token: string; }

export type TokenLiteral =
  | ColorValue
  | LengthValue
  | RadiusValue
  | NumberValue
  | FontFamilyValue
  | FontWeightValue
  | LineHeightValue
  | LetterSpacingValue
  | ShadowValue;

export type TokenInputValue = TokenLiteral | ReferenceValue;

export interface TokenDefinition {
  readonly key: string;
  readonly layer: TokenLayer;
  readonly type: TokenValueType;
  readonly requirement: TokenRequirement;
  readonly contexts: readonly ThemeContextName[];
  readonly protection: OverrideProtection;
  readonly componentOverride: ComponentOverridePolicy;
  readonly description: string;
  readonly value: TokenInputValue;
}

export interface DictionaryIssue {
  readonly token: string;
  readonly code: string;
  readonly message: string;
}

export const BUTTON_TOKEN_REQUIREMENTS = {
  component: "Button",
  minimumContractVersion: TOKEN_CONTRACT_VERSION,
  requiredKeys: [
    "color.primary",
    "color.primaryForeground",
    "color.secondary",
    "color.secondaryForeground",
    "color.accent",
    "color.accentForeground",
    "color.background",
    "color.surface",
    "color.input",
    "color.focus",
    "color.success",
    "color.successForeground",
    "color.danger",
    "color.dangerForeground"
  ]
} as const;

const KEY_PATTERN = /^[a-z][a-zA-Z0-9]*(?:\.[a-z][a-zA-Z0-9]*)*$/;
const COLOR_PATTERN = /^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$/;
const LENGTH_PATTERN = /^(?:0|[1-9]\d*)(?:\.\d+)?(?:px|rem)$/;
const SIGNED_LENGTH_PATTERN = /^-?(?:0|[1-9]\d*)(?:\.\d+)?(?:px|rem)$/;
const FONT_FAMILY_PATTERN = /^[A-Za-z][A-Za-z0-9 ]{0,63}$/;

function definition(
  key: string,
  layer: TokenLayer,
  type: TokenValueType,
  requirement: TokenRequirement,
  protection: OverrideProtection,
  componentOverride: ComponentOverridePolicy,
  description: string,
  value: TokenInputValue
): TokenDefinition {
  return {
    key,
    layer,
    type,
    requirement,
    contexts: ["admin", "cms"],
    protection,
    componentOverride,
    description,
    value
  };
}

function color(value: string): ColorValue {
  return { kind: "color", value };
}

function radius(value: string): RadiusValue {
  return { kind: "radius", value };
}

function ref(token: string): ReferenceValue {
  return { kind: "reference", token };
}

function primitiveColor(key: string, value: string, description: string): TokenDefinition {
  return definition(key, "primitive", "color", "required", "protected", "forbidden", description, color(value));
}

function primitiveRadius(key: string, value: string, description: string): TokenDefinition {
  return definition(key, "primitive", "radius", "required", "protected", "forbidden", description, radius(value));
}

function semanticColor(key: string, target: string, requirement: TokenRequirement, description: string): TokenDefinition {
  return definition(key, "semantic", "color", requirement, "overridable", "forbidden", description, ref(target));
}

function semanticRadius(key: string, target: string, description: string): TokenDefinition {
  return definition(key, "semantic", "radius", "required", "overridable", "forbidden", description, ref(target));
}

/**
 * Canonical dictionary. Primitive palette entries are protected.
 * Semantic names are the values components consume.
 * `color.background` is the page canvas. `color.surface` is the control surface.
 * `color.accent` stays `#14b8a6`. `#e7eefb` is `color.accentSubtle`, not accent.
 */
export const tokenDictionary: readonly TokenDefinition[] = [
  primitiveColor("primitive.color.blue", "#2563eb", "Platform blue used by primary and focus."),
  primitiveColor("primitive.color.teal", "#14b8a6", "Platform teal used by accent."),
  primitiveColor("primitive.color.white", "#ffffff", "White used by surface and foreground."),
  primitiveColor("primitive.color.page", "#f5f7fb", "Page canvas."),
  primitiveColor("primitive.color.accentSubtle", "#e7eefb", "Subtle accent tint. This is not the accent."),
  primitiveColor("primitive.color.secondary", "#e8eef6", "Secondary fill used by Button."),
  primitiveColor("primitive.color.secondaryForeground", "#243044", "Text on the secondary fill."),
  primitiveColor("primitive.color.input", "#d5deea", "Input and outline border."),
  primitiveColor("primitive.color.ink", "#111111", "Near-black primary text for light surfaces."),
  primitiveColor("primitive.color.muted", "#334155", "Secondary text. Darker than placeholders and lighter than primary text."),
  primitiveColor("primitive.color.placeholder", "#475569", "Placeholder and disabled text."),
  primitiveColor("primitive.color.success", "#117335", "Approved success background from the theme profile."),
  primitiveColor("primitive.color.danger", "#dc2626", "Owner-approved danger action background. White foreground meets WCAG AA 4.5:1."),
  primitiveRadius("primitive.radius.sm", "6px", "Small radius step."),
  primitiveRadius("primitive.radius.md", "12px", "Medium radius step."),
  primitiveRadius("primitive.radius.lg", "16px", "Large radius step."),
  semanticColor("color.primary", "primitive.color.blue", "required", "Primary action color."),
  semanticColor("color.primaryForeground", "primitive.color.white", "required", "Text on the primary action."),
  semanticColor("color.secondary", "primitive.color.secondary", "required", "Secondary action fill."),
  semanticColor("color.secondaryForeground", "primitive.color.secondaryForeground", "required", "Text on the secondary action."),
  semanticColor("color.accent", "primitive.color.teal", "required", "Accent. Canonical value is #14b8a6."),
  semanticColor("color.accentForeground", "primitive.color.white", "required", "Text on the canonical accent."),
  semanticColor("color.accentSubtle", "primitive.color.accentSubtle", "optional", "Optional subtle accent tint. Canonical value is #e7eefb."),
  semanticColor("color.background", "primitive.color.page", "required", "Application page background. Canonical value is #f5f7fb."),
  semanticColor("color.surface", "primitive.color.white", "required", "Cards, panels and control surfaces. Canonical value is #ffffff."),
  semanticColor("color.input", "primitive.color.input", "required", "Control border."),
  semanticColor("color.focus", "primitive.color.blue", "required", "Focus ring color."),
  semanticColor("color.success", "primitive.color.success", "required", "Save and other persistence-confirmation backgrounds."),
  semanticColor("color.successForeground", "primitive.color.white", "required", "Text on a success action. Canonical value is white."),
  semanticColor("color.danger", "primitive.color.danger", "required", "Cancel and other danger-action backgrounds."),
  semanticColor("color.dangerForeground", "primitive.color.white", "required", "Text on a danger action. Canonical value is white."),
  semanticColor("color.foreground", "primitive.color.ink", "required", "Primary text on light surfaces. Canonical value is #111111."),
  semanticColor("color.mutedForeground", "primitive.color.muted", "required", "Secondary text. Distinct from primary text."),
  semanticColor("color.placeholderForeground", "primitive.color.placeholder", "required", "Placeholder and disabled text."),
  semanticRadius("radius.sm", "primitive.radius.sm", "Small radius, 6px."),
  semanticRadius("radius.md", "primitive.radius.md", "Medium radius, 12px."),
  semanticRadius("radius.lg", "primitive.radius.lg", "Large radius, 16px."),
  definition(
    "button.radius",
    "component",
    "radius",
    "optional",
    "overridable",
    "allowed",
    "Button corner currently rendered by rounded-md, which matches the 6px radius step. radius.md and radius.lg stay available and are not retargeted onto that utility.",
    ref("radius.sm")
  ),
  definition(
    "button.focus",
    "component",
    "color",
    "required",
    "overridable",
    "forbidden",
    "Button focus color. Component overrides are not permitted.",
    ref("color.focus")
  )
];

export function validateTokenInput(type: TokenValueType, value: unknown): string | null {
  if (value === null || typeof value !== "object" || Array.isArray(value)) {
    return "A token value must be a typed object.";
  }
  const record = value as { kind?: unknown };
  if (record.kind === "reference") {
    const token = (value as { token?: unknown }).token;
    if (typeof token !== "string" || !KEY_PATTERN.test(token)) {
      return "A reference must name a token key.";
    }
    return null;
  }
  switch (type) {
    case "color":
      return readColor(value);
    case "length":
      return readLength(value, false);
    case "radius":
      return readRadius(value);
    case "number":
      return readNumber(value);
    case "fontFamily":
      return readFontFamily(value);
    case "fontWeight":
      return readFontWeight(value);
    case "lineHeight":
      return readLineHeight(value);
    case "letterSpacing":
      return readLength(value, true);
    case "shadow":
      return readShadow(value);
    default:
      return "Unsupported token type.";
  }
}

export function validateDictionary(dictionary: readonly TokenDefinition[]): DictionaryIssue[] {
  const issues: DictionaryIssue[] = [];
  const seen = new Set<string>();
  if (TOKEN_CONTRACT_VERSION.trim().length === 0) {
    issues.push({ token: "(contract)", code: "invalid-version", message: "Token contract version is empty." });
  }
  for (const entry of dictionary) {
    if (!KEY_PATTERN.test(entry.key)) {
      issues.push({ token: entry.key, code: "invalid-key", message: "Token key is not a dotted identifier." });
    }
    if (seen.has(entry.key)) {
      issues.push({ token: entry.key, code: "duplicate-key", message: "Token key is duplicated." });
    }
    seen.add(entry.key);
    if (entry.description.trim().length === 0) {
      issues.push({ token: entry.key, code: "missing-description", message: "Token description is empty." });
    }
    if (entry.contexts.length === 0 || entry.contexts.some((context) => !THEME_CONTEXTS.includes(context))) {
      issues.push({ token: entry.key, code: "invalid-context", message: "Token must support admin, cms, or both." });
    }
    if (entry.layer === "primitive") {
      if (entry.protection !== "protected" || entry.componentOverride !== "forbidden" || entry.value.kind === "reference") {
        issues.push({ token: entry.key, code: "invalid-primitive", message: "Primitives are protected literal platform values." });
      }
    }
    if (entry.componentOverride === "allowed" && entry.layer !== "component") {
      issues.push({ token: entry.key, code: "invalid-component-override", message: "Only a component token may allow a component override." });
    }
    const valueIssue = validateTokenInput(entry.type, entry.value);
    if (valueIssue) {
      issues.push({ token: entry.key, code: "invalid-value", message: valueIssue });
    }
  }
  const byKey = new Map(dictionary.map((entry) => [entry.key, entry]));
  for (const entry of dictionary) {
    if (entry.value.kind !== "reference") continue;
    const target = byKey.get(entry.value.token);
    if (!target) {
      issues.push({ token: entry.key, code: "unknown-reference", message: `Missing reference ${entry.value.token}.` });
      continue;
    }
    if (target.type !== entry.type) {
      issues.push({ token: entry.key, code: "type-mismatch", message: `Reference ${entry.value.token} has a different type.` });
    }
    if (referenceCycle(entry.key, byKey)) {
      issues.push({ token: entry.key, code: "cycle", message: "Token reference cycle." });
    }
  }
  for (const layer of ["primitive", "semantic", "component"] as const) {
    if (!dictionary.some((entry) => entry.layer === layer)) {
      issues.push({ token: "(dictionary)", code: "missing-layer", message: `Missing ${layer} layer.` });
    }
  }
  return issues;
}

function referenceCycle(start: string, byKey: ReadonlyMap<string, TokenDefinition>): boolean {
  const stack = new Set<string>();
  let current = start;
  while (true) {
    if (stack.has(current)) return true;
    stack.add(current);
    const entry = byKey.get(current);
    if (!entry || entry.value.kind !== "reference") return false;
    current = entry.value.token;
  }
}

function readColor(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "color" || typeof value.value !== "string" || !COLOR_PATTERN.test(value.value)) {
    return "Color values must be a #RGB or #RRGGBB literal.";
  }
  return null;
}

function readLength(value: unknown, signed: boolean): string | null {
  const pattern = signed ? SIGNED_LENGTH_PATTERN : LENGTH_PATTERN;
  if (!isRecord(value) || (value.kind !== "length" && value.kind !== "letterSpacing") || typeof value.value !== "string" || !pattern.test(value.value)) {
    return "Length values must be a px or rem literal.";
  }
  return null;
}

function readRadius(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "radius" || typeof value.value !== "string" || !LENGTH_PATTERN.test(value.value)) {
    return "Radius values must be a px or rem literal.";
  }
  return null;
}

function readNumber(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "number" || typeof value.value !== "number" || !Number.isFinite(value.value)) {
    return "Number values must be a finite number.";
  }
  return null;
}

function readFontFamily(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "fontFamily" || typeof value.value !== "string" || !FONT_FAMILY_PATTERN.test(value.value)) {
    return "Font family values must be a plain family name.";
  }
  return null;
}

function readFontWeight(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "fontWeight" || typeof value.value !== "number" || !Number.isInteger(value.value) || value.value < 1 || value.value > 1000) {
    return "Font weight must be an integer from 1 to 1000.";
  }
  return null;
}

function readLineHeight(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "lineHeight") return "Line height must be a typed value.";
  if (typeof value.value === "number" && Number.isFinite(value.value) && value.value > 0) return null;
  if (typeof value.value === "string" && LENGTH_PATTERN.test(value.value)) return null;
  return "Line height must be a positive number or a px or rem literal.";
}

function readShadow(value: unknown): string | null {
  if (!isRecord(value) || value.kind !== "shadow") return "Shadow must be a structured value.";
  const offsets = [value.offsetX, value.offsetY, value.blur, value.spread];
  if (offsets.some((part) => typeof part !== "string" || !LENGTH_PATTERN.test(part))) {
    return "Shadow offsets must be px or rem literals.";
  }
  if (typeof value.color !== "string" || !COLOR_PATTERN.test(value.color)) {
    return "Shadow color must be a hex literal.";
  }
  return null;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
