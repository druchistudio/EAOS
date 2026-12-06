import {
  assembleDefaultThemeDefinition,
  validateThemeDefinition,
  type ThemeDefinition,
  type ThemeDiagnostic,
  type VisualTreatmentReference
} from "@eaos/design-tokens";
import { cloneTreatment, defaultTreatment } from "./defaults";
import { presetSelectionIssue } from "./permissions";
import { findPreset } from "./presets";
import type { TreatmentDefinition } from "./types";
import { validateTreatment } from "./validate";

export function createDefaultThemeDefinition(): ThemeDefinition<TreatmentDefinition> {
  return assembleDefaultThemeDefinition(enterpriseMinimalReference());
}

export function validateDefaultThemeDefinition(theme: ThemeDefinition<TreatmentDefinition> = createDefaultThemeDefinition()) {
  return validateThemeDefinition(theme, treatmentDiagnostics(theme));
}

function enterpriseMinimalReference(): VisualTreatmentReference<TreatmentDefinition> {
  const preset = findPreset("enterprise-minimal");
  const authorized = presetSelectionIssue("admin", "enterprise-minimal") === null;
  if (!preset || !authorized) {
    return {
      presetId: "enterprise-minimal",
      schemaVersion: 1,
      configuration: defaultTreatment("theme-enterprise-minimal", "enterprise-minimal")
    };
  }
  const configuration = cloneTreatment(preset.treatment);
  configuration.id = "theme-enterprise-minimal";
  const validated = validateTreatment(configuration);
  return {
    presetId: preset.id,
    schemaVersion: 1,
    configuration: validated.ok ? validated.value : defaultTreatment("theme-enterprise-minimal", "enterprise-minimal")
  };
}

function treatmentDiagnostics(theme: ThemeDefinition<TreatmentDefinition>): ThemeDiagnostic[] {
  const issues: ThemeDiagnostic[] = [];
  for (const mode of ["light", "dark"] as const) {
    const reference = theme.appearances[mode].visualTreatment;
    const path = `appearances.${mode}.visualTreatment`;
    if (presetSelectionIssue("admin", reference.presetId)) {
      issues.push({ path, code: "TREATMENT_NOT_AUTHORIZED", message: "This preset is not approved for the Admin theme profile." });
    }
    if (!findPreset(reference.presetId) && reference.presetId === "enterprise-minimal") {
      issues.push({ path, code: "TREATMENT_PRESET_UNAVAILABLE", message: "Enterprise Minimal is not in the treatment registry." });
    }
    const validated = validateTreatment(reference.configuration);
    if (!validated.ok) {
      issues.push({
        path,
        code: "TREATMENT_INVALID",
        message: validated.issues.map((issue) => `${issue.path} ${issue.message}`).join(" ")
      });
    }
  }
  return issues;
}
