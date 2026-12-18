import { hexColor, isTypographyScale, validateThemeDefinition, type ThemeDefinition } from "@eaos/design-tokens";
import { ADMIN_LAYOUT_TEMPLATES, type AdminLayoutTemplateId } from "../layout-templates";
import { PLATFORM_DEFAULT_THEME_ID } from "../application-runtime";
import { parseTreatmentDocument, type TreatmentDocument } from "../treatment/persistence";
import { TREATMENT_SCHEMA_VERSION } from "../treatment/types";
import { validateTreatment } from "../treatment/validate";
import type { TenantAdminExperienceState } from "./api";
import { validateOverrideShape } from "./typography";
import type { AdminDiagnostic, AdminThemeOverrides, AdminTreatmentOverrides } from "./types";

/**
 * Turns a server-resolved Admin Experience into what the existing runtime already accepts:
 *   - a registered layout template id (for `ApplicationRegistration.layoutTemplateId` / `ApplicationThemeRoot.layoutTemplate`),
 *   - a Theme document (for the existing ThemeProvider path), and
 *   - a Visual Treatment document (for `ApplicationThemeRoot.document`).
 *
 * This file only adapts. It does not render, it does not define tokens, and it does not change the shell.
 * When anything is missing or invalid the platform fallback applies and the reason is reported as a diagnostic.
 */

export interface AppliedAdminExperience {
  readonly layoutTemplateId: AdminLayoutTemplateId;
  /** Null means "use the platform default theme". */
  readonly theme: ThemeDefinition | null;
  readonly themeId: string;
  /** Null means "no treatment document". */
  readonly treatment: TreatmentDocument | null;
  readonly diagnostics: readonly AdminDiagnostic[];
  readonly source: "server" | "cache" | "fallback";
}

export const PLATFORM_FALLBACK_LAYOUT: AdminLayoutTemplateId = "classic-sidebar";

export function fallbackExperience(reason?: AdminDiagnostic): AppliedAdminExperience {
  return { layoutTemplateId: PLATFORM_FALLBACK_LAYOUT, theme: null, themeId: PLATFORM_DEFAULT_THEME_ID, treatment: null, diagnostics: reason ? [reason] : [], source: "fallback" };
}

function strictTreatmentDocument(value: unknown): boolean {
  if (typeof value !== "object" || value === null) return false;
  const document = value as Record<string, unknown>;
  if (document.schemaVersion !== TREATMENT_SCHEMA_VERSION || document.context !== "admin") return false;
  const admin = document.admin as { slots?: Record<string, { treatment?: unknown }>; mode?: unknown; activeSlot?: unknown } | undefined;
  if (!admin?.slots || (admin.mode !== "light" && admin.mode !== "dark") || (admin.activeSlot !== "a" && admin.activeSlot !== "b")) return false;
  return (["a", "b"] as const).every((name) => validateTreatment(admin.slots?.[name]?.treatment).ok);
}

const isLayoutId = (value: unknown): value is AdminLayoutTemplateId => ADMIN_LAYOUT_TEMPLATES.some((template) => template.id === value);

/**
 * Applies the tenant's theme overrides. It sets only the single global typography scale, the density, and the primary and accent colors.
 * Density never changes a font-size token. No font family, size, weight, line height, or letter spacing is ever written.
 */
export function applyThemeOverrides<T>(theme: ThemeDefinition<T>, overrides: AdminThemeOverrides | null | undefined): ThemeDefinition<T> {
  if (!overrides) return theme;
  const adapt = (appearance: ThemeDefinition<T>["appearances"]["light"]): ThemeDefinition<T>["appearances"]["light"] => {
    let next = appearance;
    if (overrides.typographyScale !== undefined) next = { ...next, typographyScale: overrides.typographyScale };
    if (overrides.density !== undefined) next = { ...next, layout: { ...next.layout, density: overrides.density } };
    if (overrides.colors) {
      next = {
        ...next,
        semantic: {
          ...next.semantic,
          ...(overrides.colors.primary ? { primary: hexColor(overrides.colors.primary) } : {}),
          ...(overrides.colors.accent ? { accent: hexColor(overrides.colors.accent) } : {})
        }
      };
    }
    return next;
  };
  return { ...theme, appearances: { light: adapt(theme.appearances.light), dark: adapt(theme.appearances.dark) } };
}

export function applyTreatmentOverrides(document: TreatmentDocument, overrides: AdminTreatmentOverrides | null | undefined): TreatmentDocument {
  if (!overrides || !document.admin) return document;
  return { ...document, admin: { ...document.admin, ...(overrides.mode ? { mode: overrides.mode } : {}), ...(overrides.activeSlot ? { activeSlot: overrides.activeSlot } : {}) } };
}

/** A server response is untrusted input. Anything that is not a complete resolved state is treated as no state. */
export function isUsableAdminState(value: unknown): value is TenantAdminExperienceState {
  if (typeof value !== "object" || value === null) return false;
  const state = value as Partial<TenantAdminExperienceState>;
  const effective = state.effective;
  return typeof effective === "object" && effective !== null
    && typeof effective.template === "object" && effective.template !== null
    && typeof effective.theme === "object" && effective.theme !== null
    && typeof effective.layoutTemplateId === "string" && Array.isArray(effective.diagnostics)
    && typeof state.capabilities === "object" && state.capabilities !== null
    && typeof state.available === "object" && state.available !== null
    && Array.isArray(state.upgrades);
}

export function applyAdminExperience(state: TenantAdminExperienceState | null, source: "server" | "cache" = "server"): AppliedAdminExperience {
  if (!isUsableAdminState(state)) return fallbackExperience({ code: "NO_STATE", layer: "client", message: "No Admin Experience is available. The platform fallback applies." });
  const diagnostics: AdminDiagnostic[] = [...state.effective.diagnostics];

  let layoutTemplateId = PLATFORM_FALLBACK_LAYOUT;
  if (isLayoutId(state.effective.layoutTemplateId)) layoutTemplateId = state.effective.layoutTemplateId;
  else diagnostics.push({ code: "LAYOUT_UNKNOWN", layer: "client", message: `Layout template ${state.effective.layoutTemplateId} is not registered. The platform fallback layout applies.` });

  const shapeIssues = validateOverrideShape(state.effective.themeOverrides, state.effective.treatmentOverrides);
  const overridesOk = shapeIssues.length === 0;
  for (const issue of shapeIssues) diagnostics.push({ code: issue.code, layer: "client", message: `${issue.field}: ${issue.message}` });

  let theme: ThemeDefinition | null = null;
  let themeId = PLATFORM_DEFAULT_THEME_ID;
  const themeDocument = state.effective.theme.document;
  if (themeDocument && state.effective.theme.source !== "platform-fallback") {
    const candidate = themeDocument as unknown as ThemeDefinition;
    const base = validateThemeDefinition(candidate);
    if (!base.ok) diagnostics.push({ code: "THEME_INVALID", layer: "client", message: `Theme ${state.effective.theme.assetKey} failed validation. The platform default theme applies.` });
    else {
      let applied = candidate;
      if (overridesOk && state.effective.themeOverrides) {
        const merged = applyThemeOverrides(candidate, state.effective.themeOverrides);
        const mergedResult = validateThemeDefinition(merged);
        if (mergedResult.ok && (state.effective.themeOverrides.typographyScale === undefined || isTypographyScale(state.effective.themeOverrides.typographyScale))) applied = merged;
        else diagnostics.push({ code: "OVERRIDE_INCOMPATIBLE", layer: "client", message: "Customizations do not fit the theme. The theme applies without them." });
      }
      theme = applied;
      themeId = candidate.themeId;
    }
  }

  let treatment: TreatmentDocument | null = null;
  const treatmentDocument = state.effective.treatment?.document;
  if (treatmentDocument) {
    try {
      // parseTreatmentDocument repairs what it cannot read. A governed document must be valid as published, so it is checked first.
      const valid = strictTreatmentDocument(treatmentDocument);
      const parsed = parseTreatmentDocument(treatmentDocument, "admin");
      if (!valid) diagnostics.push({ code: "TREATMENT_INVALID", layer: "client", message: `Visual treatment ${state.effective.treatment?.assetKey} failed validation. No treatment is applied.` });
      else treatment = overridesOk ? applyTreatmentOverrides(parsed, state.effective.treatmentOverrides) : parsed;
    } catch {
      diagnostics.push({ code: "TREATMENT_INVALID", layer: "client", message: `Visual treatment ${state.effective.treatment?.assetKey} could not be read. No treatment is applied.` });
    }
  }

  return { layoutTemplateId, theme, themeId, treatment, diagnostics, source };
}
