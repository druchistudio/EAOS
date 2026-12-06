import { describe, expect, it } from "vitest";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { SHADE_KEYS } from "@eaos/design-tokens";
import { applyShadeFamily, generateShadeFamily, mixHex, parseHex, SHADE_MIX, STATUS_BORDER_MIX } from "./color";
import { contrastRatio } from "./contrast";
import { cloneTheme, resolvedSemantic, setPaletteShades, setSemanticColor, withReadableDarkProfile } from "./theme-edits";

const LOCKED_FAMILY = {
  "50": "#eff3f7",
  "100": "#dee7ef",
  "200": "#becede",
  "300": "#95afca",
  "400": "#648bb1",
  "500": "#336699",
  "600": "#2d5a87",
  "700": "#25496e",
  "800": "#1c3753",
  "900": "#122537"
};

const STATUS_BACKGROUNDS = {
  success: "#117335",
  warning: "#fbbf24",
  error: "#fb0404",
  info: "#4d53cc"
} as const;

describe("ten-shade palette generation", () => {
  it("is deterministic and keeps shade 500 equal to the normalized base", () => {
    const first = generateShadeFamily("#336699");
    const second = generateShadeFamily("  #336699");
    expect(first).toEqual(second);
    expect(first).toEqual(LOCKED_FAMILY);
    expect(generateShadeFamily("#AABBCC")).toEqual(generateShadeFamily("#aabbcc"));
    expect(first?.["500"]).toBe("#336699");
    expect(SHADE_MIX.map((step) => step.shade)).toEqual([...SHADE_KEYS]);
  });

  it("orders shades from lighter to darker and rejects an invalid base", () => {
    const family = generateShadeFamily("#336699");
    expect(family).toBeTruthy();
    for (const shade of SHADE_KEYS) expect(parseHex(family?.[shade] ?? "")).toBeTruthy();
    const againstWhite = SHADE_KEYS.map((shade) => contrastRatio(family?.[shade] ?? "", "#ffffff")?.ratio ?? 0);
    expect(againstWhite[0]).toBeLessThan(againstWhite[4]);
    expect(againstWhite[5]).toBeGreaterThan(againstWhite[0]);
    expect(againstWhite[9]).toBeGreaterThan(againstWhite[5]);
    for (let index = 1; index < againstWhite.length; index += 1) {
      expect(againstWhite[index]).toBeGreaterThanOrEqual(againstWhite[index - 1]);
    }
    const before = createDefaultThemeDefinition().appearances.light.palettes.primary;
    expect(generateShadeFamily("blue")).toBeNull();
    expect(generateShadeFamily("#33669")).toBeNull();
    expect(generateShadeFamily("#33669900")).toBeNull();
    expect(createDefaultThemeDefinition().appearances.light.palettes.primary).toEqual(before);
  });

  it("changes only the selected family, keeps locked shades, and leaves explicit hex colors", () => {
    const theme = createDefaultThemeDefinition();
    const light = theme.appearances.light;
    const generated = generateShadeFamily("#336699");
    expect(generated).toBeTruthy();
    const current = { ...light.palettes.primary.shades };
    current["200"] = "#abcdef";
    const kept = applyShadeFamily(current, generated!, new Set(["200"]), false);
    const replaced = applyShadeFamily(current, generated!, new Set(["200"]), true);
    expect(kept["200"]).toBe("#abcdef");
    expect(kept["500"]).toBe("#336699");
    expect(replaced["200"]).toBe(generated?.["200"]);
    const withOverride = setSemanticColor(theme, "light", "background", { source: "hex", value: "#123456" });
    const next = setPaletteShades(withOverride, "light", "primary", kept);
    const appearance = next.appearances.light;
    expect(appearance.palettes.secondary).toEqual(light.palettes.secondary);
    expect(appearance.palettes.accent).toEqual(light.palettes.accent);
    expect(appearance.palettes.neutral).toEqual(light.palettes.neutral);
    expect(appearance.palettes.custom).toEqual(light.palettes.custom);
    expect(appearance.semantic.primary).toEqual({ source: "palette", palette: "primary", shade: "600" });
    expect(resolvedSemantic(appearance, "primary")).toBe(kept["600"]);
    expect(resolvedSemantic(appearance, "background")).toBe("#123456");
    expect(next.appearances.dark.palettes.primary).toEqual(theme.appearances.dark.palettes.primary);
  });
});

describe("default status colors", () => {
  it("uses the reference backgrounds and the higher-contrast foreground in both profiles", () => {
    const factory = createDefaultThemeDefinition();
    const editor = withReadableDarkProfile(cloneTheme(factory));
    for (const appearance of [factory.appearances.light, factory.appearances.dark, editor.appearances.light, editor.appearances.dark]) {
      for (const [name, background] of Object.entries(STATUS_BACKGROUNDS)) {
        const foreground = resolvedSemantic(appearance, `${name}Foreground` as "successForeground");
        const border = resolvedSemantic(appearance, `${name}Border` as "successBorder");
        const white = contrastRatio("#ffffff", background);
        const black = contrastRatio("#000000", background);
        const chosen = (white?.ratio ?? 0) >= (black?.ratio ?? 0) ? "#ffffff" : "#000000";
        expect(resolvedSemantic(appearance, `${name}Background` as "successBackground")).toBe(background);
        expect(foreground).toBe(chosen);
        expect(contrastRatio(foreground ?? "", background)?.ratio).toBeGreaterThanOrEqual(4.5);
        expect(border).toBe(mixHex(background, chosen, STATUS_BORDER_MIX));
        expect(border).not.toBe(background);
      }
    }
    const edited = setSemanticColor(factory, "light", "successBackground", { source: "hex", value: "#010203" });
    expect(resolvedSemantic(edited.appearances.light, "successBackground")).toBe("#010203");
    expect(resolvedSemantic(edited.appearances.dark, "successBackground")).toBe(STATUS_BACKGROUNDS.success);
  });
});
