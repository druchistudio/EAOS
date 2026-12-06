import { describe, expect, it } from "vitest";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { isCatalogueDocument, publishedVersion, workingVersion, type CatalogueTheme } from "./theme-catalogue";

const definition = createDefaultThemeDefinition();

function theme(status: string, lifecycle: string): CatalogueTheme {
  return {
    themeKey: definition.themeId,
    name: definition.themeName,
    description: definition.description,
    lifecycle,
    applicability: "admin",
    versions: [
      { versionNumber: 1, status, editable: status === "Draft" || status === "Validated", eTag: "\"AQIDBAUGBwg=\"", definition, validation: null }
    ]
  };
}

describe("theme catalogue document", () => {
  it("accepts the catalogue kind and ignores other payloads", () => {
    expect(isCatalogueDocument({ kind: "admin-theme-catalogue", tenantThemesEnabled: false, items: [], assignment: null })).toBe(true);
    expect(isCatalogueDocument({ items: [], ownerScopes: [], page: 1, pageSize: 25, totalCount: 0 })).toBe(false);
  });

  it("uses a draft for editing and a published version for runtime selection", () => {
    const draft = theme("Draft", "Draft");
    expect(workingVersion(draft)?.editable).toBe(true);
    expect(publishedVersion(draft)).toBeNull();
    const published = theme("Published", "Published");
    expect(publishedVersion(published)?.definition.themeId).toBe("eaos-admin-default");
    expect(publishedVersion({ ...published, lifecycle: "Archived" })).toBeNull();
  });
});
