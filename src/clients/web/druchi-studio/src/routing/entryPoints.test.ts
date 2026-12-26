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
    expect(sectionVisible("studio", "Web Studio")).toBe(true);
    expect(sectionVisible("smp", "Admin Templates")).toBe(true);
    expect(sectionVisible("smp", "Publication")).toBe(true);
    // Studio exposes the visual libraries inside Web Studio, not the SMP contract-management routes.
    expect(sectionVisible("studio", "Element Catalogue")).toBe(false);
    expect(sectionVisible("studio", "Block Catalogue")).toBe(false);
    expect(sectionVisible("studio", "Section Catalogue")).toBe(false);
    expect(sectionVisible("studio", "Page Template Catalogue")).toBe(false);
    expect(sectionVisible("studio", "Website Template Catalogue")).toBe(false);
    expect(sectionVisible("studio", "Blocks")).toBe(true);
    expect(sectionVisible("studio", "Web Studio")).toBe(true);

    // SMP Admin must retain every catalogue/contract-management screen.
    expect(sectionVisible("smp", "Admin Templates")).toBe(true);
    expect(sectionVisible("smp", "Admin Themes")).toBe(true);
    expect(sectionVisible("smp", "Visual Treatments")).toBe(true);
    expect(sectionVisible("smp", "Element Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Block Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Section Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Page Template Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Website Template Catalogue")).toBe(true);
    expect(sectionVisible("smp", "Publication")).toBe(true);
    expect(sectionVisible("smp", "Application Defaults")).toBe(true);
    expect(sectionVisible("smp", "Admin Audit")).toBe(true);
    expect(sectionVisible("smp", "Blocks")).toBe(false);
  });
});