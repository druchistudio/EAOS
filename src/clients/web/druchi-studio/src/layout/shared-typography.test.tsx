import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";
import { effectiveFontSize } from "@eaos/design-tokens";

function readProjectFile(relativePath: string) {
  const candidates = [
    resolve(process.cwd(), relativePath),
    resolve(process.cwd(), "src/clients/web/druchi-studio", relativePath)
  ];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error(`Missing ${relativePath}`);
  return readFileSync(found, "utf8");
}

const layoutCss = readProjectFile("src/layout/admin-layout.css");
const studioCss = readProjectFile("src/styles.css");
const shellCss = readProjectFile("../../../shared/frontend/ui/src/universal-admin-shell.css");
const applicationCss = readProjectFile("../application/src/styles.css");
const tableSource = readProjectFile("../../../shared/frontend/ui/src/data-table.tsx");

describe("shared typography scale", () => {
  it("resolves one scale for the sizes used by shared admin roles", () => {
    expect(effectiveFontSize("md", 1)).toBe("1rem");
    expect(effectiveFontSize("sm", 1)).toBe("0.875rem");
    expect(effectiveFontSize("lg", 1)).toBe("1.125rem");
    expect(effectiveFontSize("xl", 1)).toBe("1.25rem");
    expect(effectiveFontSize("md", 0.6)).toBe("0.6rem");
    expect(effectiveFontSize("md", 0.8)).toBe("0.8rem");
    expect(effectiveFontSize("xl", 1.2)).toBe("1.5rem");
    expect(effectiveFontSize("md", 1.5)).toBe("1.5rem");
    expect(effectiveFontSize("sm", 2)).toBe("1.75rem");
    expect(effectiveFontSize("md", 3)).toBe("3rem");
  });

  it("points SMP and application shells at the same role tokens", () => {
    for (const token of [
      "--eaos-role-page-header-text-size",
      "--eaos-role-section-header-text-size",
      "--eaos-role-table-header-text-size",
      "--eaos-role-table-cell-text-size",
      "--eaos-role-form-label-text-size",
      "--eaos-role-input-text-size"
    ]) {
      expect(layoutCss).toContain(token);
      expect(applicationCss).toContain(token);
    }
    expect(shellCss).toContain("--eaos-role-navigation-text-size");
    expect(shellCss).toContain("--eaos-role-application-name-text-size");
    expect(shellCss).toContain("--eaos-role-breadcrumb-text-size");
    expect(layoutCss).toContain("--eaos-role-button-text-size");
    expect(applicationCss).not.toContain("button, a { font: inherit; }");
    expect(studioCss).not.toContain(".table-panel code {font-size:9px");
    expect(layoutCss).not.toContain(".admin-layout .table-panel code");
    expect(tableSource).toContain("padding-top: 2px; padding-bottom: 2px;");
    expect(tableSource).toContain("padding-top: 3px; padding-bottom: 0;");
    expect(tableSource).toContain("padding-top: 0; padding-bottom: 0;");
    expect(tableSource).toContain("max-width: 800px");
  });
});
