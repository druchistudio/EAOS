import { useCallback, useEffect, useState } from "react";
import type { ThemeDefinition } from "@eaos/design-tokens";
import {
  isCatalogueDocument,
  publishedVersion,
  requestCatalogue,
  workingVersion,
  type CatalogueDocument,
  type CatalogueTheme,
  type CatalogueVersion
} from "./theme-catalogue";

export interface AdminThemeCatalogue {
  online: boolean;
  tenantThemesEnabled: boolean;
  themes: CatalogueTheme[];
  assignmentThemeKey: string | null;
  note: string;
  revision: number;
  refresh: () => Promise<void>;
  saveDraft: (definition: ThemeDefinition) => Promise<void>;
  createTheme: (definition: ThemeDefinition) => Promise<string>;
  cloneTheme: (themeKey: string) => Promise<string>;
  deleteDraft: (themeKey: string) => Promise<void>;
  validateDraft: (themeKey: string) => Promise<void>;
  publishDraft: (themeKey: string) => Promise<void>;
  archiveTheme: (themeKey: string) => Promise<void>;
  reactivateTheme: (themeKey: string) => Promise<void>;
  selectPublished: (themeKey: string) => Promise<void>;
  theme: (themeKey: string) => CatalogueTheme | null;
  working: (themeKey: string) => CatalogueVersion | null;
  publishedDefinition: (themeKey: string) => ThemeDefinition | null;
}

const empty: CatalogueDocument = { kind: "admin-theme-catalogue", tenantThemesEnabled: false, items: [], assignment: null };

export function useAdminThemeCatalogue(): AdminThemeCatalogue {
  const [document, setDocument] = useState<CatalogueDocument>(empty);
  const [online, setOnline] = useState(false);
  const [note, setNote] = useState("");
  const [revision, setRevision] = useState(0);
  const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL?.trim() ?? "";

  const apply = useCallback((next: CatalogueDocument, message: string) => {
    setDocument(next);
    setOnline(true);
    setNote(message);
    setRevision((value) => value + 1);
  }, []);

  const refresh = useCallback(async () => {
    if (!baseUrl) return;
    try {
      const next = await requestCatalogue(baseUrl, "/api/v1/admin-themes");
      apply(next, "");
    } catch {
      setOnline(false);
    }
  }, [apply, baseUrl]);

  useEffect(() => {
    const controller = new AbortController();
    if (!baseUrl) return;
    fetch(new URL("/api/v1/admin-themes", baseUrl.endsWith("/") ? baseUrl : `${baseUrl}/`), { signal: controller.signal, headers: { accept: "application/json" } })
      .then(async (response) => {
        if (!response.ok) return null;
        return response.json() as Promise<unknown>;
      })
      .then((body) => {
        if (isCatalogueDocument(body)) apply(body, "");
      })
      .catch(() => undefined);
    return () => controller.abort();
  }, [apply, baseUrl]);

  async function mutate(path: string, method: string, body?: unknown, etag?: string, message = "") {
    if (!baseUrl) throw new Error("The theme catalogue is not configured.");
    const next = await requestCatalogue(baseUrl, path, {
      method,
      body: body === undefined ? undefined : JSON.stringify(body),
      headers: etag ? { "If-Match": etag } : undefined
    });
    apply(next, message);
    return next;
  }

  function theme(themeKey: string) {
    return document.items.find((item) => item.themeKey === themeKey) ?? null;
  }

  return {
    online,
    tenantThemesEnabled: document.tenantThemesEnabled,
    themes: document.items,
    assignmentThemeKey: document.assignment?.themeKey ?? null,
    note,
    revision,
    refresh,
    async saveDraft(definition) {
      const current = theme(definition.themeId);
      const version = current ? workingVersion(current) : null;
      if (!current || !version) {
        await mutate("/api/v1/admin-themes", "POST", { definition }, undefined, "Draft saved in the theme catalogue.");
        return;
      }
      await mutate(`/api/v1/admin-themes/${encodeURIComponent(current.themeKey)}/draft`, "PUT", { definition }, version.eTag, "Draft saved in the theme catalogue.");
    },
    async createTheme(definition) {
      await mutate("/api/v1/admin-themes", "POST", { definition }, undefined, "Draft saved in the theme catalogue.");
      return definition.themeId;
    },
    async cloneTheme(themeKey) {
      const before = new Set(document.items.map((item) => item.themeKey));
      const next = await mutate(`/api/v1/admin-themes/${encodeURIComponent(themeKey)}/clone`, "POST", undefined, undefined, "Theme cloned as a new draft.");
      return next.items.find((item) => !before.has(item.themeKey))?.themeKey ?? themeKey;
    },
    async deleteDraft(themeKey) {
      await mutate(`/api/v1/admin-themes/${encodeURIComponent(themeKey)}/delete-draft`, "POST", { confirm: true }, undefined, "Draft deleted from the theme catalogue.");
    },
    async validateDraft(themeKey) {
      const version = workingVersion(theme(themeKey)!);
      await mutate(`/api/v1/admin-themes/${encodeURIComponent(themeKey)}/validate`, "POST", undefined, version?.eTag, "Validation completed.");
    },
    async publishDraft(themeKey) {
      const version = workingVersion(theme(themeKey)!);
      await mutate(`/api/v1/admin-themes/${encodeURIComponent(themeKey)}/publish`, "POST", undefined, version?.eTag, "Published version is immutable.");
    },
    async archiveTheme(themeKey) {
      await mutate(`/api/v1/admin-themes/${encodeURIComponent(themeKey)}/archive`, "POST", undefined, undefined, "Theme archived. Published history remains readable.");
    },
    async reactivateTheme(themeKey) {
      await mutate(`/api/v1/admin-themes/${encodeURIComponent(themeKey)}/reactivate`, "POST", undefined, undefined, "Theme reactivated. The published payload was not modified.");
    },
    async selectPublished(themeKey) {
      await mutate("/api/v1/admin-themes/assignment", "PUT", { themeKey }, undefined, "Published theme selected for the Admin shell.");
    },
    theme,
    working(themeKey) {
      const current = theme(themeKey);
      return current ? workingVersion(current) : null;
    },
    publishedDefinition(themeKey) {
      const current = theme(themeKey);
      const version = current ? publishedVersion(current) : null;
      return version?.definition ?? null;
    }
  };
}
