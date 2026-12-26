import { describe, expect, it } from "vitest";
import { normalizeEntry, sectionVisible } from "./entryPoints";

describe("SMP and Studio entry points", () => {
  it("keeps customer authoring on Studio and management on SMP", () => {
    expect(normalizeEntry(undefined)).toBe("combined");
    expect(sectionVisible("studio", "Theme Designer")).toBe(true);
    expect(sectionVisible("studio", "Tenants")).toBe(false);
    expect(sectionVisible("studio", "Payments")).toBe(false);
    expect(sectionVisible("smp", "Tenants")).toBe(true);
    expect(sectionVisible("smp", "Provisioning")).toBe(true);
    expect(sectionVisible("smp", "Theme Designer")).toBe(false);
    expect(sectionVisible("smp", "Plugins")).toBe(true);
    expect(sectionVisible("studio", "Models")).toBe(true);
    expect(sectionVisible("studio", "Blocks")).toBe(true);
    expect(sectionVisible("studio", "Section Catalogue")).toBe(true);
    expect(sectionVisible("studio", "Page Template Catalogue")).toBe(true);
    expect(sectionVisible("studio", "Website Template Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Blocks")).toBe(false);
    expect(sectionVisible("smp", "Section Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Page Template Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Website Template Catalogue")).toBe(true);
  });
});