import type { ThemeDefinition } from "@eaos/design-tokens";

export interface CatalogueIssue {
  path: string;
  code: string;
  message: string;
  severity: string;
}

export interface CatalogueVersion {
  versionNumber: number;
  status: string;
  editable: boolean;
  eTag: string;
  definition: ThemeDefinition;
  validation: { ok: boolean; issues: CatalogueIssue[] } | null;
}

export interface CatalogueTheme {
  themeKey: string;
  name: string;
  description: string;
  lifecycle: string;
  applicability: string;
  versions: CatalogueVersion[];
}

export interface CatalogueDocument {
  kind: "admin-theme-catalogue";
  tenantThemesEnabled: boolean;
  items: CatalogueTheme[];
  assignment: { themeKey: string; versionNumber: number; definition: ThemeDefinition } | null;
}

export function isCatalogueDocument(value: unknown): value is CatalogueDocument {
  if (!value || typeof value !== "object") return false;
  const document = value as Partial<CatalogueDocument>;
  return document.kind === "admin-theme-catalogue" && Array.isArray(document.items);
}

export function workingVersion(theme: CatalogueTheme): CatalogueVersion | null {
  return theme.versions.find((version) => version.editable) ?? theme.versions[theme.versions.length - 1] ?? null;
}

export function publishedVersion(theme: CatalogueTheme): CatalogueVersion | null {
  if (theme.lifecycle !== "Published" || theme.applicability !== "admin") return null;
  const version = [...theme.versions].reverse().find((item) => item.status === "Published");
  return version ?? null;
}

export async function requestCatalogue(baseUrl: string, path: string, init: RequestInit = {}): Promise<CatalogueDocument> {
  const response = await fetch(new URL(path, baseUrl.endsWith("/") ? baseUrl : `${baseUrl}/`), {
    ...init,
    headers: {
      accept: "application/json",
      ...(init.body ? { "content-type": "application/json" } : {}),
      ...(init.headers ?? {})
    }
  });
  const text = await response.text();
  const body = text ? JSON.parse(text) as unknown : null;
  if (!response.ok || !isCatalogueDocument(body)) {
    const detail = body && typeof body === "object" && "detail" in body ? String((body as { detail?: unknown }).detail ?? "") : "";
    throw new Error(detail || `Theme catalogue request failed (${response.status}).`);
  }
  return body;
}
