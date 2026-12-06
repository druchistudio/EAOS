import { cloneTreatment } from "./defaults";
import { findPreset, GALLERY_PRESET_IDS } from "./presets";
import type { AdminOverrideKind, ComponentKind, TreatmentDefinition, TreatmentMode } from "./types";
import { ADMIN_OVERRIDE_KINDS, TREATMENT_SCHEMA_VERSION } from "./types";
import { validateTreatment } from "./validate";

export const STUDIO_TREATMENT_KEY = "eaos.studio.visualTreatment.v1";
export const ADMIN_TREATMENT_KEY = "eaos.admin.visualTreatment.v1";

export interface KeyValueStore {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
}

export interface StudioElement {
  readonly id: string;
  readonly component: ComponentKind;
  readonly label: string;
  readonly originPresetId: string;
  readonly treatment: TreatmentDefinition;
}

export interface CustomPresetRecord {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly treatment: TreatmentDefinition;
}

export interface AdminSlot {
  readonly name: string;
  readonly presetId: string;
  readonly pageBackground: { readonly light: string; readonly dark: string };
  readonly treatment: TreatmentDefinition;
  readonly overrides: Partial<Record<AdminOverrideKind, TreatmentDefinition>>;
}

export interface AdminThemeSettings {
  readonly mode: TreatmentMode;
  readonly activeSlot: "a" | "b";
  readonly slots: { readonly a: AdminSlot; readonly b: AdminSlot };
}

export interface TreatmentDocument {
  readonly schemaVersion: typeof TREATMENT_SCHEMA_VERSION;
  readonly context: "studio" | "admin";
  readonly customPresets: readonly CustomPresetRecord[];
  readonly clipboard: TreatmentDefinition | null;
  readonly elements: readonly StudioElement[];
  readonly admin: AdminThemeSettings | null;
}

export function browserStore(): KeyValueStore {
  return localStorage;
}

export function createStudioDocument(): TreatmentDocument {
  const elements = GALLERY_PRESET_IDS.map((presetId) => elementFromPreset(presetId));
  elements.push(elementFromPreset("enterprise-minimal", "reuse-target", "Reuse target"));
  return {
    schemaVersion: TREATMENT_SCHEMA_VERSION,
    context: "studio",
    customPresets: [],
    clipboard: null,
    elements,
    admin: null
  };
}

export function createAdminDocument(): TreatmentDocument {
  return {
    schemaVersion: TREATMENT_SCHEMA_VERSION,
    context: "admin",
    customPresets: [],
    clipboard: null,
    elements: [],
    admin: {
      mode: "light",
      activeSlot: "a",
      slots: {
        a: adminSlot("enterprise-minimal", "Configuration A"),
        b: adminSlot("midnight-glow", "Configuration B")
      }
    }
  };
}

export function readTreatmentDocument(context: "studio" | "admin", store: KeyValueStore = browserStore()): TreatmentDocument {
  const fallback = context === "admin" ? createAdminDocument() : createStudioDocument();
  try {
    const raw = store.getItem(storageKey(context));
    if (!raw) return fallback;
    return parseTreatmentDocument(JSON.parse(raw) as unknown, context);
  } catch {
    return fallback;
  }
}

export const ADMIN_TREATMENT_EVENT = "eaos-admin-treatment-change";

export function writeTreatmentDocument(document: TreatmentDocument, store: KeyValueStore = browserStore()) {
  const parsed = parseTreatmentDocument(document, document.context);
  store.setItem(storageKey(parsed.context), JSON.stringify(parsed));
  if (parsed.context === "admin" && typeof window !== "undefined" && store === localStorage) {
    window.dispatchEvent(new Event(ADMIN_TREATMENT_EVENT));
  }
}

export function parseTreatmentDocument(value: unknown, context: "studio" | "admin"): TreatmentDocument {
  const fallback = context === "admin" ? createAdminDocument() : createStudioDocument();
  if (!isRecord(value) || value.schemaVersion !== TREATMENT_SCHEMA_VERSION || value.context !== context) return fallback;
  if (context === "studio") {
    const elements = Array.isArray(value.elements) ? value.elements.flatMap(readElement) : [];
    return {
      schemaVersion: TREATMENT_SCHEMA_VERSION,
      context,
      customPresets: Array.isArray(value.customPresets) ? value.customPresets.flatMap(readCustomPreset) : [],
      clipboard: readTreatment(value.clipboard),
      elements: elements.length > 0 ? elements : fallback.elements,
      admin: null
    };
  }
  return {
    schemaVersion: TREATMENT_SCHEMA_VERSION,
    context,
    customPresets: [],
    clipboard: null,
    elements: [],
    admin: readAdmin(value.admin) ?? fallback.admin
  };
}

export function elementFromPreset(presetId: string, elementId = `card-${presetId}`, label?: string): StudioElement {
  const preset = requiredPreset(presetId);
  return {
    id: elementId,
    component: "card",
    label: label ?? preset.name,
    originPresetId: presetId,
    treatment: { ...cloneTreatment(preset.treatment), id: elementId }
  };
}

export function adminSlot(presetId: string, name: string): AdminSlot {
  const preset = requiredPreset(presetId);
  return {
    name,
    presetId,
    pageBackground: { light: preset.page.light, dark: preset.page.dark },
    treatment: { ...cloneTreatment(preset.treatment), id: `admin-${presetId}` },
    overrides: {}
  };
}

export function nextCustomPresetId(presets: readonly { id: string }[]): string {
  const numbers = presets.map((preset) => /^custom-(\d+)$/.exec(preset.id)?.[1]).filter((value): value is string => value !== undefined).map(Number);
  return `custom-${numbers.length === 0 ? 1 : Math.max(...numbers) + 1}`;
}

export function storageKey(context: "studio" | "admin"): string {
  return context === "admin" ? ADMIN_TREATMENT_KEY : STUDIO_TREATMENT_KEY;
}

function readElement(value: unknown): StudioElement[] {
  if (!isRecord(value) || typeof value.id !== "string" || typeof value.label !== "string" || typeof value.originPresetId !== "string") return [];
  if (!isComponent(value.component)) return [];
  const treatment = readTreatment(value.treatment);
  if (!treatment) return [];
  return [{ id: value.id, component: value.component, label: value.label, originPresetId: value.originPresetId, treatment }];
}

function readCustomPreset(value: unknown): CustomPresetRecord[] {
  if (!isRecord(value) || typeof value.id !== "string" || typeof value.name !== "string") return [];
  const treatment = readTreatment(value.treatment);
  if (!treatment) return [];
  const description = typeof value.description === "string" ? value.description.slice(0, 160) : "Saved treatment preset.";
  return [{ id: value.id, name: value.name.slice(0, 48), description, treatment }];
}

function readAdmin(value: unknown): AdminThemeSettings | null {
  if (!isRecord(value) || !isRecord(value.slots)) return null;
  const a = readSlot(value.slots.a, "Configuration A");
  const b = readSlot(value.slots.b, "Configuration B");
  if (!a || !b) return null;
  return {
    mode: value.mode === "dark" ? "dark" : "light",
    activeSlot: value.activeSlot === "b" ? "b" : "a",
    slots: { a, b }
  };
}

function readSlot(value: unknown, fallbackName: string): AdminSlot | null {
  if (!isRecord(value) || typeof value.presetId !== "string") return null;
  const treatment = readTreatment(value.treatment);
  if (!treatment) return null;
  const page = isRecord(value.pageBackground) ? value.pageBackground : {};
  const preset = findPreset(value.presetId);
  const overrides: AdminSlot["overrides"] = {};
  if (isRecord(value.overrides)) {
    for (const kind of ADMIN_OVERRIDE_KINDS) {
      const parsed = readTreatment(value.overrides[kind]);
      if (parsed) overrides[kind] = parsed;
    }
  }
  return {
    name: typeof value.name === "string" ? value.name.slice(0, 48) : fallbackName,
    presetId: value.presetId,
    pageBackground: {
      light: typeof page.light === "string" && /^#(?:[0-9a-fA-F]{6})$/.test(page.light) ? page.light : preset?.page.light ?? "#f5f7fb",
      dark: typeof page.dark === "string" && /^#(?:[0-9a-fA-F]{6})$/.test(page.dark) ? page.dark : preset?.page.dark ?? "#0f1724"
    },
    treatment,
    overrides
  };
}

function readTreatment(value: unknown): TreatmentDefinition | null {
  if (value === null || value === undefined) return null;
  const parsed = validateTreatment(value);
  return parsed.ok ? parsed.value : null;
}

function requiredPreset(presetId: string) {
  const preset = findPreset(presetId);
  if (!preset) throw new Error(`Missing treatment preset ${presetId}.`);
  return preset;
}

function isComponent(value: unknown): value is ComponentKind {
  return value === "button" || value === "card" || value === "panel" || value === "dialog" || value === "form" || value === "table" || value === "surface";
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
