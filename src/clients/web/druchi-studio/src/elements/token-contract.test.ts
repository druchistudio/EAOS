import { describe, expect, it } from "vitest";
import {
  BUTTON_TOKEN_REQUIREMENTS,
  defaultDesignTokens,
  TOKEN_CONTRACT_VERSION,
  TYPOGRAPHY_SCALES,
  tokenDictionary,
  validateDictionary,
  validateTokenInput,
  type TokenDefinition
} from "@eaos/design-tokens";

function entry(key: string): TokenDefinition {
  const found = tokenDictionary.find((token) => token.key === key);
  if (!found) throw new Error(`Missing token ${key}`);
  return found;
}

function literal(key: string): string {
  const value = entry(key).value;
  if (value.kind !== "color" && value.kind !== "radius") throw new Error(`${key} is not a color or radius literal`);
  return value.value;
}

describe("design token contract", () => {
  it("keeps a contract version independent of the package version and preserves the legacy object", () => {
    expect(TOKEN_CONTRACT_VERSION).toBe("1");
    expect(defaultDesignTokens).toEqual({
      color: {
        primary: "#2563eb",
        accent: "#14b8a6",
        surface: "#ffffff",
        background: "#f5f7fb"
      },
      radius: { sm: "6px", md: "12px", lg: "16px" }
    });
  });

  it("defines one dictionary with primitive, semantic and component layers", () => {
    expect(validateDictionary(tokenDictionary)).toEqual([]);
    expect(new Set(tokenDictionary.map((token) => token.key)).size).toBe(tokenDictionary.length);
    expect(new Set(tokenDictionary.map((token) => token.layer))).toEqual(new Set(["primitive", "semantic", "component"]));
  });

  it("preserves the approved canonical colors and radius steps", () => {
    expect(literal("primitive.color.blue")).toBe("#2563eb");
    expect(literal("primitive.color.teal")).toBe("#14b8a6");
    expect(literal("primitive.color.page")).toBe("#f5f7fb");
    expect(literal("primitive.color.white")).toBe("#ffffff");
    expect(literal("primitive.color.accentSubtle")).toBe("#e7eefb");
    expect(literal("primitive.radius.sm")).toBe("6px");
    expect(literal("primitive.radius.md")).toBe("12px");
    expect(literal("primitive.radius.lg")).toBe("16px");
    expect(entry("color.accent").value).toEqual({ kind: "reference", token: "primitive.color.teal" });
    expect(entry("color.background").value).toEqual({ kind: "reference", token: "primitive.color.page" });
    expect(entry("color.surface").value).toEqual({ kind: "reference", token: "primitive.color.white" });
    expect(entry("color.accentSubtle").requirement).toBe("optional");
    expect(entry("color.accent").description).toContain("#14b8a6");
  });

  it("defines the eight protected reading-size multipliers and the semantic scale", () => {
    expect(TYPOGRAPHY_SCALES.map((option) => [option.id, option.multiplier])).toEqual([
      ["xxs", 0.8],
      ["xs", 0.9],
      ["sm", 0.95],
      ["md", 1],
      ["lg", 1.1],
      ["xl", 1.2],
      ["xxl", 1.4],
      ["xxxl", 1.6]
    ]);
    for (const option of TYPOGRAPHY_SCALES) {
      const token = entry(`primitive.typography.${option.id}`);
      expect(token.protection).toBe("protected");
      expect(token.componentOverride).toBe("forbidden");
      expect(token.value).toEqual({ kind: "number", value: option.multiplier });
    }
    expect(entry("typography.scale").value).toEqual({ kind: "reference", token: "primitive.typography.md" });
    expect(entry("typography.scale").componentOverride).toBe("forbidden");
    expect(entry("typography.scale").protection).toBe("overridable");
    expect(validateTokenInput("number", { kind: "number", value: 1.6 })).toBeNull();
    expect(validateTokenInput("number", { kind: "number", value: 1.11 })).toContain("eight");
    expect(validateTokenInput("number", { kind: "number", value: Number.NaN })).toContain("eight");
  });

  it("classifies protection and declares the Button key set for both contexts", () => {
    expect(entry("primitive.color.teal").protection).toBe("protected");
    expect(entry("color.primary").componentOverride).toBe("forbidden");
    expect(entry("button.radius").layer).toBe("component");
    expect(entry("button.radius").componentOverride).toBe("allowed");
    for (const key of BUTTON_TOKEN_REQUIREMENTS.requiredKeys) {
      const token = entry(key);
      expect(token.requirement).toBe("required");
      expect(token.contexts).toEqual(["admin", "cms"]);
    }
    expect(BUTTON_TOKEN_REQUIREMENTS.minimumContractVersion).toBe(TOKEN_CONTRACT_VERSION);
  });

  it("rejects invalid values and a broken dictionary", () => {
    expect(validateTokenInput("color", { kind: "color", value: "#14b8a6" })).toBeNull();
    expect(validateTokenInput("color", { kind: "color", value: "red" })).toContain("literal");
    expect(validateTokenInput("color", { kind: "color", value: "var(--color-accent)" })).toContain("literal");
    expect(validateTokenInput("color", { kind: "color", value: "#14b8a6; color: red" })).toContain("literal");
    expect(validateTokenInput("radius", { kind: "radius", value: "12px" })).toBeNull();
    expect(validateTokenInput("radius", { kind: "radius", value: "calc(6px)" })).toContain("px or rem");
    expect(validateTokenInput("shadow", { kind: "shadow", offsetX: "0px", offsetY: "1px", blur: "2px", spread: "0px", color: "0 1px 2px red" })).toContain("hex");
    expect(validateTokenInput("fontFamily", { kind: "fontFamily", value: "Inter; background: url(http://x)" })).toContain("family");

    const broken: TokenDefinition[] = [
      ...tokenDictionary,
      { ...entry("color.primary"), key: "color.primary" }
    ];
    expect(validateDictionary(broken).some((issue) => issue.code === "duplicate-key")).toBe(true);

    const executable: TokenDefinition[] = tokenDictionary.map((token) => token.key === "primitive.color.teal"
      ? { ...token, value: { kind: "color", value: "expression(alert(1))" } }
      : token);
    expect(validateDictionary(executable).some((issue) => issue.token === "primitive.color.teal" && issue.code === "invalid-value")).toBe(true);
  });
});
