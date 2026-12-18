import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";
import * as ui from "@eaos/ui";
import {
  COMPLIANCE_STATUSES,
  EXCLUDED_PACKAGE_EXPORTS,
  NON_ELEMENT_VALUE_EXPORTS,
  complianceMatrix,
  renderComplianceMatrixMarkdown,
  type ComplianceRow
} from "./druchi-elements-compliance-matrix";

function readRepoFile(fromRepoRoot: string, fromStudio: string) {
  const candidates = [resolve(process.cwd(), fromRepoRoot), resolve(process.cwd(), fromStudio)];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error(`Missing ${fromRepoRoot}`);
  return readFileSync(found, "utf8");
}

const requiredFields: readonly (keyof ComplianceRow)[] = [
  "id",
  "element",
  "entryPoint",
  "source",
  "semanticColors",
  "typography",
  "density",
  "radius",
  "elevation",
  "motion",
  "states",
  "accessibility",
  "evidence",
  "status",
  "gaps"
];

describe("DruChi Elements compliance matrix", () => {
  it("matches the public package entries and excludes only the treatment entry", () => {
    const packageJson = JSON.parse(
      readRepoFile(
        "src/shared/frontend/ui/package.json",
        "../../../../src/shared/frontend/ui/package.json"
      )
    ) as { exports: Record<string, string> };
    expect(Object.keys(packageJson.exports).sort()).toEqual([
      ".",
      "./admin-experience",
      "./layout",
      "./navigation",
      "./pagination",
      "./runtime",
      "./treatment",
      "./user-settings"
    ]);
    expect(EXCLUDED_PACKAGE_EXPORTS.map((item) => item.entry)).toEqual(["./treatment"]);
  });

  it("includes every function export once and rejects unknown or duplicate rows", () => {
    const valueExports = Object.keys(ui).sort();
    const functionExports = valueExports.filter((name) => typeof ui[name as keyof typeof ui] === "function").sort();
    const otherExports = valueExports.filter((name) => typeof ui[name as keyof typeof ui] !== "function").sort();
    const ids = complianceMatrix.map((row) => row.id);

    expect(otherExports).toEqual([...NON_ELEMENT_VALUE_EXPORTS].sort());
    expect(new Set(ids).size).toBe(ids.length);
    expect(ids.slice().sort()).toEqual(functionExports);
    expect(ids).not.toContain("Card");
    expect(ids).not.toContain("Dialog");
    expect(ids).not.toContain("Navigation");
    expect(ids).not.toContain("Footer");
  });

  it("populates every field, uses the approved status vocabulary, and does not mark gaps as Compliant", () => {
    for (const row of complianceMatrix) {
      for (const field of requiredFields) {
        expect(row[field].trim().length, `${row.id} ${field}`).toBeGreaterThan(0);
      }
      expect(COMPLIANCE_STATUSES).toContain(row.status);
      const assessments = [
        row.semanticColors,
        row.typography,
        row.density,
        row.radius,
        row.elevation,
        row.motion,
        row.states,
        row.accessibility,
        row.gaps
      ];
      if (row.status === "Compliant") {
        expect(row.gaps).toBe("None");
        expect(assessments.some((value) => value.includes("Not Verified") || value.includes("Not supported"))).toBe(false);
      }
      if (row.status === "Partial" || row.status === "Non-compliant") {
        expect(row.gaps).not.toBe("None");
      }
      if (assessments.some((value) => value.includes("Not Verified") || value.includes("Not supported"))) {
        expect(row.status).not.toBe("Compliant");
      }
    }
  });

  it("keeps the architecture markdown equal to the structured matrix", () => {
    expect(
      readRepoFile(
        "docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md",
        "../../../../docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md"
      )
    ).toBe(renderComplianceMatrixMarkdown());
  });
});
