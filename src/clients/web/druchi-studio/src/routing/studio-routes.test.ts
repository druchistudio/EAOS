import { describe, expect, it } from "vitest";
import { normalizeStudioPath, pathForSection, sectionForPath, studioPaths, type StudioSection } from "./studioRoutes";

const sections = Object.keys(studioPaths) as StudioSection[];

describe("studio routes", () => {
  it("maps every studio section to one path", () => {
    const paths = sections.map(pathForSection);
    expect(new Set(paths).size).toBe(paths.length);
    expect(paths).toContain("/admin");
    expect(paths).toContain("/admin/theme-builder");
    expect(paths).toContain("/admin/applications");
    expect(paths).toContain("/admin/plugins");
    expect(pathForSection("Blocks")).toBe("/admin/blocks");
    expect(pathForSection("Web Studio")).toBe("/admin/web-studio");
  });

  it("resolves a direct path, including a trailing slash, back to its section", () => {
    for (const section of sections) {
      const path = pathForSection(section);
      expect(sectionForPath(path)).toBe(section);
      if (path !== "/")
        expect(sectionForPath(`${path}/`)).toBe(section);
    }
  });

  it("leaves an unknown path unresolved", () => {
    expect(sectionForPath("/studio/theme-builder")).toBeNull();
    expect(sectionForPath("/missing")).toBeNull();
    expect(normalizeStudioPath("/admin/applications/")).toBe("/admin/applications");
  });
});
