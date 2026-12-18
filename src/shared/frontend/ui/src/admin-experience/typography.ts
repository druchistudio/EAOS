import { isTypographyScale } from "@eaos/design-tokens";
import type { AdminFieldError } from "./types";

/**
 * The single global typography multiplier. It is the only typography value a tenant may set.
 * These limits mirror AdminRuntimeContract on the server. Both sides enforce them.
 */
export const TYPOGRAPHY_SCALE_LIMITS = { min: 0.6, max: 3, step: 0.1, default: 1 } as const;

export function validateTypographyScale(value: unknown, field = "typographyScale"): AdminFieldError | null {
  if (typeof value !== "number" || !isTypographyScale(value))
    return { field, code: "TYPOGRAPHY_SCALE_RANGE", message: "Typography scale must be from 0.6 to 3.0 in steps of 0.1." };
  return null;
}

const THEME_OVERRIDE_KEYS: readonly string[] = ["typographyScale", "density", "colors"];
const COLOR_KEYS: readonly string[] = ["primary", "accent"];
const DENSITIES: readonly string[] = ["compact", "comfortable", "spacious"];
const TREATMENT_OVERRIDE_KEYS: readonly string[] = ["mode", "activeSlot"];
const HEX = /^#[0-9a-fA-F]{6}$/;
const TYPOGRAPHY_NAME = /font|typography|size|weight|lineheight|letterspacing|scale|heading|^roles$/i;

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

/** Same rules as AdminExperienceOverrideRules.ValidateShape on the server. The server stays authoritative. */
export function validateOverrideShape(themeOverrides: unknown, treatmentOverrides: unknown): readonly AdminFieldError[] {
  const errors: AdminFieldError[] = [];
  if (themeOverrides !== undefined && themeOverrides !== null) {
    if (!isRecord(themeOverrides)) errors.push({ field: "themeOverrides", code: "INVALID", message: "themeOverrides must be an object." });
    else {
      for (const name of Object.keys(themeOverrides)) {
        if (THEME_OVERRIDE_KEYS.includes(name)) continue;
        const typography = TYPOGRAPHY_NAME.test(name);
        errors.push({
          field: `themeOverrides.${name}`,
          code: typography ? "TYPOGRAPHY_PROPERTY_FORBIDDEN" : "UNSUPPORTED_PROPERTY",
          message: typography
            ? "Typography is owned by the canonical typography system. A tenant can set only the single global typographyScale."
            : "This theme property cannot be customized."
        });
      }
      if ("typographyScale" in themeOverrides) {
        const issue = validateTypographyScale(themeOverrides.typographyScale, "themeOverrides.typographyScale");
        if (issue) errors.push(issue);
      }
      if ("density" in themeOverrides && (typeof themeOverrides.density !== "string" || !DENSITIES.includes(themeOverrides.density)))
        errors.push({ field: "themeOverrides.density", code: "INVALID", message: "density must be compact, comfortable, or spacious." });
      if ("colors" in themeOverrides) {
        const colors = themeOverrides.colors;
        if (!isRecord(colors)) errors.push({ field: "themeOverrides.colors", code: "INVALID", message: "colors must be an object." });
        else
          for (const [name, value] of Object.entries(colors)) {
            if (!COLOR_KEYS.includes(name))
              errors.push({ field: `themeOverrides.colors.${name}`, code: "UNSUPPORTED_PROPERTY", message: "Only primary and accent colors can be customized." });
            else if (typeof value !== "string" || !HEX.test(value))
              errors.push({ field: `themeOverrides.colors.${name}`, code: "INVALID", message: "Colors must use the #RRGGBB format." });
          }
      }
    }
  }
  if (treatmentOverrides !== undefined && treatmentOverrides !== null) {
    if (!isRecord(treatmentOverrides)) errors.push({ field: "treatmentOverrides", code: "INVALID", message: "treatmentOverrides must be an object." });
    else {
      for (const name of Object.keys(treatmentOverrides))
        if (!TREATMENT_OVERRIDE_KEYS.includes(name))
          errors.push({ field: `treatmentOverrides.${name}`, code: "UNSUPPORTED_PROPERTY", message: "Only the light or dark mode and the active slot can be customized." });
      if ("mode" in treatmentOverrides && treatmentOverrides.mode !== "light" && treatmentOverrides.mode !== "dark")
        errors.push({ field: "treatmentOverrides.mode", code: "INVALID", message: "mode must be light or dark." });
      if ("activeSlot" in treatmentOverrides && treatmentOverrides.activeSlot !== "a" && treatmentOverrides.activeSlot !== "b")
        errors.push({ field: "treatmentOverrides.activeSlot", code: "INVALID", message: "activeSlot must be a or b." });
    }
  }
  return errors;
}
