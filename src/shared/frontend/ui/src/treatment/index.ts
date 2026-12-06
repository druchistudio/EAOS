export { ApplicationThemeRoot, AppliedAdminThemeProvider, readAppliedAdminDocument, resolveAdminShell, useAppliedAdminShell, useAppliedComponent } from "./applied-admin";
export type { AppliedAdminThemeValue } from "./applied-admin";
export {
  APPLICATION_THEME_CODES,
  APPLICATION_THEME_KEY,
  APPLICATION_THEME_SCOPE,
  applicationThemeLabel,
  applicationThemePayload,
  createApplicationThemeClient,
  isApplicationThemeCode,
  readStoredAdminTheme
} from "./application-theme";
export type { ApplicationThemeClient, ApplicationThemeCode, ApplicationThemeLoad, StoredApplicationTheme } from "./application-theme";
export { parseColor, readableText, toHex } from "./color";
export { applyPatch, cloneTreatment, defaultTreatment } from "./defaults";
export { TreatmentStyles, treatmentStyle, useRenderedTreatment } from "./host";
export {
  ADMIN_APPROVED_PRESET_IDS,
  ADMIN_BORDER_STYLES,
  ADMIN_HOVER_PRESETS,
  ADMIN_SURFACE_KINDS,
  adminRestrictionIssues,
  presetSelectionIssue
} from "./permissions";
export {
  ADMIN_TREATMENT_EVENT,
  ADMIN_TREATMENT_KEY,
  STUDIO_TREATMENT_KEY,
  adminSlot,
  createAdminDocument,
  createStudioDocument,
  elementFromPreset,
  nextCustomPresetId,
  parseTreatmentDocument,
  readTreatmentDocument,
  storageKey,
  writeTreatmentDocument
} from "./persistence";
export type { AdminSlot, AdminThemeSettings, CustomPresetRecord, KeyValueStore, StudioElement, TreatmentDocument } from "./persistence";
export { findPreset, GALLERY_PRESET_IDS, listPresets, treatmentPresets } from "./presets";
export { gradientCss, renderTreatment, scopeId, TREATMENT_ENGINE_CSS } from "./render";
export type { RenderedTreatment } from "./render";
export { Surface } from "./surface";
export {
  ADMIN_OVERRIDE_KINDS,
  COMPONENT_CAPABILITIES,
  COMPONENT_KINDS,
  TREATMENT_SCHEMA_VERSION
} from "./types";
export type {
  AdminOverrideKind,
  BorderStyle,
  BorderTreatment,
  ComponentCapability,
  ComponentKind,
  DecorationTreatment,
  EditorId,
  GradientDefinition,
  GradientStop,
  HoverPreset,
  InteractionTreatment,
  Preset,
  PresetCategory,
  ShadowTreatment,
  SurfaceKind,
  SurfaceTreatment,
  TreatmentDefinition,
  TreatmentEasing,
  TreatmentIssue,
  TreatmentMode,
  TreatmentPatch,
  TreatmentViewport
} from "./types";
export { createDefaultThemeDefinition, validateDefaultThemeDefinition } from "./theme-profile";
export { validateTreatment } from "./validate";
export type { TreatmentValidation } from "./validate";
