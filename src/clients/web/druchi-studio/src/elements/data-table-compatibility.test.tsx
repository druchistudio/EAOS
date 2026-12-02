import { describe, expect, it } from "vitest";
import { DATA_TABLE_COMPATIBILITY } from "@eaos/ui";

describe("DataTable compatibility", () => {
  it("publishes a static record for the implemented surface", () => {
    expect(DATA_TABLE_COMPATIBILITY.id).toBe("DataTable");
    expect(DATA_TABLE_COMPATIBILITY.package).toBe("@eaos/ui");
    expect(DATA_TABLE_COMPATIBILITY.introducedVersion).toBe("0.1.0");
    expect(DATA_TABLE_COMPATIBILITY.props).toContain("getRowId");
    expect(DATA_TABLE_COMPATIBILITY.props).toContain("enableRowSelection");
    expect(DATA_TABLE_COMPATIBILITY.defaults).toEqual({
      mode: "client",
      sorting: [],
      globalFilter: "",
      page: 1,
      pageSize: 25,
      pageSizeOptions: [25],
      enableRowSelection: false
    });
    expect(DATA_TABLE_COMPATIBILITY.minimumTokenContract).toBe("1");
    expect(DATA_TABLE_COMPATIBILITY.contexts).toEqual(["admin", "cms"]);
    expect(DATA_TABLE_COMPATIBILITY.requiredTokenKeys).toEqual([
      "color.background",
      "color.surface",
      "color.input",
      "color.focus",
      "color.primary",
      "color.primaryForeground"
    ]);
    expect(DATA_TABLE_COMPATIBILITY.keyboard).toContain("Tab");
    expect(DATA_TABLE_COMPATIBILITY.focus).toContain("focus");
    expect(DATA_TABLE_COMPATIBILITY.deprecation).toBe("none");
    expect(DATA_TABLE_COMPATIBILITY.breakingChange).toBe("none");
    expect(valuesAreData(DATA_TABLE_COMPATIBILITY)).toBe(true);
  });
});

function valuesAreData(value: unknown): boolean {
  if (typeof value === "function") return false;
  if (Array.isArray(value)) return value.every(valuesAreData);
  if (value !== null && typeof value === "object") return Object.values(value).every(valuesAreData);
  return true;
}
