import { ADMIN_APPROVED_PRESET_IDS } from "./permissions";
import { parseTreatmentDocument, type TreatmentDocument } from "./persistence";
import { TREATMENT_SCHEMA_VERSION } from "./types";

export const APPLICATION_THEME_KEY = "theme.admin";
export const APPLICATION_THEME_SCOPE = "Feature" as const;
export type ApplicationThemeCode = string;

export interface StoredApplicationTheme {
  id: string;
  eTag: string;
  document: TreatmentDocument;
}

export type ApplicationThemeLoad =
  | { status: "missing" }
  | { status: "ready"; theme: StoredApplicationTheme }
  | { status: "invalid" }
  | { status: "unavailable"; message: string };

export interface ApplicationThemeClient {
  load(applicationCode: ApplicationThemeCode, signal?: AbortSignal): Promise<ApplicationThemeLoad>;
  save(applicationCode: ApplicationThemeCode, document: TreatmentDocument, current: { id: string; eTag: string } | null, signal?: AbortSignal): Promise<StoredApplicationTheme>;
}

export function isApplicationThemeCode(value: string): value is ApplicationThemeCode {
  return value.length <= 64 && /^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(value);
}

export function applicationThemeLabel(applicationCode: ApplicationThemeCode, displayName?: string): string {
  return displayName?.trim() || applicationCode;
}

export function applicationThemePayload(document: TreatmentDocument): TreatmentDocument {
  return {
    schemaVersion: TREATMENT_SCHEMA_VERSION,
    context: "admin",
    customPresets: [],
    clipboard: null,
    elements: [],
    admin: document.admin
  };
}

export function readStoredAdminTheme(value: unknown): TreatmentDocument | null {
  if (!isRecord(value) || value.schemaVersion !== TREATMENT_SCHEMA_VERSION || value.context !== "admin" || !isRecord(value.admin)) return null;
  const admin = value.admin;
  const slots = isRecord(admin.slots) ? admin.slots : null;
  const slotA = slots && isRecord(slots.a) ? slots.a : null;
  const slotB = slots && isRecord(slots.b) ? slots.b : null;
  if (!slotA || !slotB || typeof slotA.presetId !== "string" || typeof slotB.presetId !== "string") return null;
  if (!isApprovedPreset(slotA.presetId) || !isApprovedPreset(slotB.presetId)) return null;
  if (admin.mode !== "light" && admin.mode !== "dark") return null;
  if (admin.activeSlot !== "a" && admin.activeSlot !== "b") return null;
  const parsed = parseTreatmentDocument(value, "admin");
  if (!parsed.admin || parsed.admin.slots.a.presetId !== slotA.presetId || parsed.admin.slots.b.presetId !== slotB.presetId) return null;
  if (parsed.admin.mode !== admin.mode || parsed.admin.activeSlot !== admin.activeSlot) return null;
  return applicationThemePayload(parsed);
}

export function createApplicationThemeClient(baseUrl: string, fetchImpl: typeof fetch = fetch): ApplicationThemeClient {
  const root = baseUrl.replace(/\/$/, "");
  return {
    async load(applicationCode, signal) {
      if (!isApplicationThemeCode(applicationCode)) return { status: "invalid" };
      try {
        const response = await fetchImpl(`${root}/api/v1/app-configurations?scopeType=Feature&status=Active&search=${encodeURIComponent(APPLICATION_THEME_KEY)}&page=1&pageSize=20`, {
          method: "GET",
          headers: { Accept: "application/json" },
          signal
        });
        if (response.status === 401) return { status: "unavailable", message: "The theme service requires the trusted platform identity." };
        if (!response.ok) return { status: "unavailable", message: "The application theme could not be loaded." };
        const body = await response.json() as { items?: unknown };
        if (!Array.isArray(body.items)) return { status: "invalid" };
        const matches = body.items.filter((item) => configurationMatches(item, applicationCode));
        if (matches.length === 0) return { status: "missing" };
        const document = readStoredAdminTheme(recordValue(matches[0]));
        const id = recordString(matches[0], "id");
        const eTag = recordString(matches[0], "eTag");
        if (!document || !id || !eTag) return { status: "invalid" };
        return { status: "ready", theme: { id, eTag, document } };
      } catch {
        return { status: "unavailable", message: "The application theme service could not be reached." };
      }
    },
    async save(applicationCode, document, current, signal) {
      if (!isApplicationThemeCode(applicationCode)) throw new Error("The application code is invalid.");
      const payload = applicationThemePayload(document);
      if (!readStoredAdminTheme(payload)) throw new Error("This theme cannot be stored.");
      const body = {
        scopeType: APPLICATION_THEME_SCOPE,
        scopeId: applicationCode,
        key: APPLICATION_THEME_KEY,
        valueType: "Json",
        schemaVersion: TREATMENT_SCHEMA_VERSION,
        label: `${applicationThemeLabel(applicationCode)} admin theme`,
        description: "Structured visual treatment for this application. Generated CSS is not stored.",
        category: "theme",
        value: payload
      };
      const response = await fetchImpl(current ? `${root}/api/v1/app-configurations/${current.id}` : `${root}/api/v1/app-configurations`, {
        method: current ? "PUT" : "POST",
        headers: {
          Accept: "application/json",
          "Content-Type": "application/json",
          ...(current ? { "If-Match": current.eTag } : {})
        },
        body: JSON.stringify(body),
        signal
      });
      if (!response.ok) throw new Error("The application theme was not saved.");
      const saved = await response.json() as unknown;
      const id = recordString(saved, "id");
      const eTag = response.headers.get("ETag") || recordString(saved, "eTag");
      const stored = readStoredAdminTheme(recordValue(saved)) ?? payload;
      if (!id || !eTag) throw new Error("The application theme response was incomplete.");
      return { id, eTag, document: stored };
    }
  };
}

function isApprovedPreset(value: string): boolean {
  return (ADMIN_APPROVED_PRESET_IDS as readonly string[]).includes(value);
}

function configurationMatches(value: unknown, applicationCode: ApplicationThemeCode): boolean {
  if (!isRecord(value)) return false;
  return value.key === APPLICATION_THEME_KEY && value.scopeType === APPLICATION_THEME_SCOPE && value.scopeId === applicationCode && value.status === "Active";
}

function recordValue(value: unknown): unknown {
  return isRecord(value) ? value.value : undefined;
}

function recordString(value: unknown, key: string): string | null {
  if (!isRecord(value) || typeof value[key] !== "string" || value[key].length === 0) return null;
  return value[key];
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
