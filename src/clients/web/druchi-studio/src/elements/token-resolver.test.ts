import { describe, expect, it } from "vitest";
import { resolveTheme, type TokenInputValue } from "@eaos/design-tokens";

const color = (value: string): TokenInputValue => ({ kind: "color", value });

function resolve(partial: Partial<Parameters<typeof resolveTheme>[0]> = {}) {
  return resolveTheme({
    contractVersion: "1",
    context: "admin",
    mode: "applied",
    ...partial
  });
}

describe("design token resolver", () => {
  it("resolves platform defaults for admin and cms without borrowing the other context", () => {
    const admin = resolve();
    const cms = resolve({
      context: "cms",
      contextOverrides: { "color.accent": color("#c2410c"), "color.primary": color("#7c3aed") }
    });

    expect(admin.ok).toBe(true);
    expect(admin.values["color.primary"]).toBe("#2563eb");
    expect(admin.values["color.accent"]).toBe("#14b8a6");
    expect(admin.values["color.background"]).toBe("#f5f7fb");
    expect(admin.values["color.surface"]).toBe("#ffffff");
    expect(admin.values["color.accentSubtle"]).toBe("#e7eefb");
    expect(admin.values["radius.sm"]).toBe("6px");
    expect(admin.values["radius.md"]).toBe("12px");
    expect(admin.values["radius.lg"]).toBe("16px");
    expect(admin.values["typography.scale"]).toBe("1");
    expect(cms.values["typography.scale"]).toBe("1");
    expect(admin.values["color.accent"]).not.toBe("#e7eefb");
    expect(cms.values["color.accent"]).toBe("#c2410c");
    expect(cms.values["color.primary"]).toBe("#7c3aed");
    expect(admin.values["color.accent"]).toBe("#14b8a6");
    expect(JSON.stringify(admin.values)).not.toContain("#c2410c");
    expect(JSON.stringify(admin.values)).not.toContain("#7c3aed");
  });

  it("applies precedence by exact key and rejects protected, unknown and nested values", () => {
    const layered = resolve({
      productDefaults: { "color.primary": color("#111111") },
      contextOverrides: { "color.primary": color("#222222") }
    });
    expect(layered.values["color.primary"]).toBe("#222222");

    const productOnly = resolve({ productDefaults: { "color.primary": color("#111111") } });
    expect(productOnly.values["color.primary"]).toBe("#111111");

    const protectedToken = resolve({ contextOverrides: { "primitive.color.teal": color("#000000") } });
    expect(protectedToken.ok).toBe(false);
    expect(protectedToken.errors.some((issue) => issue.code === "protected")).toBe(true);
    expect(protectedToken.values).toEqual({});

    const unknown = resolve({ contextOverrides: { "color.notAToken": color("#abcdef") } });
    expect(unknown.ok).toBe(false);
    expect(unknown.errors.some((issue) => issue.code === "unknown-key")).toBe(true);
    expect(JSON.stringify(unknown.values)).not.toContain("#abcdef");

    const nested = resolve({
      productDefaults: { "color.primary": { color: { primary: "#333333" } } as unknown as TokenInputValue }
    });
    expect(nested.ok).toBe(false);
    expect(nested.errors.some((issue) => issue.code === "invalid-required")).toBe(true);
    expect(nested.values["color.primary"]).toBeUndefined();
  });

  it("permits only an explicit component override and keeps optional fallback inside the active context", () => {
    const allowed = resolve({
      componentOverrides: { "button.radius": { kind: "radius", value: "16px" } }
    });
    expect(allowed.ok).toBe(true);
    expect(allowed.values["button.radius"]).toBe("16px");
    expect(allowed.values["radius.sm"]).toBe("6px");

    const forbidden = resolve({ componentOverrides: { "color.primary": color("#333333") } });
    expect(forbidden.ok).toBe(false);
    expect(forbidden.errors.some((issue) => issue.code === "component-override-forbidden")).toBe(true);
    expect(forbidden.values).toEqual({});

    const admin = resolve();
    expect(admin.fallbacks).toContainEqual({ token: "color.accentSubtle", context: "admin", source: "platform" });
    expect(admin.fallbacks.map((fallback) => fallback.token)).not.toContain("color.primary");
    expect(admin.fallbacks.every((fallback) => fallback.context === "admin")).toBe(true);

    const supplied = resolve({ contextOverrides: { "color.accentSubtle": color("#dde7f8") } });
    expect(supplied.fallbacks.map((fallback) => fallback.token)).not.toContain("color.accentSubtle");
    expect(supplied.values["color.accentSubtle"]).toBe("#dde7f8");
  });

  it("rejects cycles, bad references, invalid required values and unsupported versions", () => {
    const cycle = resolve({
      contextOverrides: {
        "color.primary": { kind: "reference", token: "color.accent" },
        "color.accent": { kind: "reference", token: "color.primary" }
      }
    });
    expect(cycle.ok).toBe(false);
    expect(cycle.errors.some((issue) => issue.code === "cycle")).toBe(true);
    expect(cycle.values).toEqual({});

    const missing = resolve({
      contextOverrides: { "color.primary": { kind: "reference", token: "color.missing" } }
    });
    expect(missing.errors.some((issue) => issue.code === "unknown-reference")).toBe(true);

    const mismatch = resolve({
      contextOverrides: { "color.primary": { kind: "reference", token: "radius.sm" } }
    });
    expect(mismatch.errors.some((issue) => issue.code === "type-mismatch")).toBe(true);

    const invalid = resolve({ contextOverrides: { "color.primary": color("rgb(0,0,0)") } });
    expect(invalid.ok).toBe(false);
    expect(invalid.errors.some((issue) => issue.token === "color.primary")).toBe(true);

    const version = resolve({ contractVersion: "999" });
    expect(version.ok).toBe(false);
    expect(version.errors.some((issue) => issue.code === "unsupported-version")).toBe(true);
    expect(version.values).toEqual({});
  });

  it("resolves independent typography scales and rejects any other multiplier", () => {
    const admin = resolve({
      context: "admin",
      contextOverrides: { "typography.scale": { kind: "number", value: 1.6 } }
    });
    const cms = resolve({
      context: "cms",
      contextOverrides: { "typography.scale": { kind: "number", value: 0.8 } }
    });
    expect(admin.ok).toBe(true);
    expect(admin.values["typography.scale"]).toBe("1.6");
    expect(admin.values["radius.sm"]).toBe("6px");
    expect(admin.values["color.primary"]).toBe("#2563eb");
    expect(cms.ok).toBe(true);
    expect(cms.values["typography.scale"]).toBe("0.8");
    expect(cms.values["typography.scale"]).not.toBe(admin.values["typography.scale"]);

    const other = resolve({ contextOverrides: { "typography.scale": { kind: "number", value: 2 } } });
    expect(other.ok).toBe(false);
    expect(other.values).toEqual({});

    const component = resolve({ componentOverrides: { "typography.scale": { kind: "number", value: 1.6 } } });
    expect(component.ok).toBe(false);
    expect(component.errors.some((issue) => issue.code === "component-override-forbidden")).toBe(true);

    const primitive = resolve({ contextOverrides: { "primitive.typography.xxxl": { kind: "number", value: 1 } } });
    expect(primitive.ok).toBe(false);
    expect(primitive.errors.some((issue) => issue.code === "protected")).toBe(true);
  });

  it("uses the same rules for preview and applied input", () => {
    const overrides = { "color.primary": color("#0f766e"), "color.background": color("#ecfeff") };
    const preview = resolve({ mode: "preview", context: "cms", contextOverrides: overrides });
    const applied = resolve({ mode: "applied", context: "cms", contextOverrides: overrides });
    expect(preview.ok).toBe(true);
    expect(preview.values).toEqual(applied.values);
    expect(preview.errors).toEqual(applied.errors);
    expect(preview.fallbacks).toEqual(applied.fallbacks);
    expect(preview.mode).toBe("preview");
    expect(applied.mode).toBe("applied");
  });
});
