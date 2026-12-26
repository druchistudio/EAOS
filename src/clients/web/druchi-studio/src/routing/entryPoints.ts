export type RuntimeEntry = "studio" | "smp" | "combined";

const studioSections = new Set([
  "Overview",
  "App Configuration",
  "Web Studio",
  "Theme Designer",
  "Visual Studio",
  "Websites",
  "Applications",
  "Plugins",
  "Models",
  "Metadata",
  "Preview",
  "Components",
  "Blocks",
  "Admin Templates",
  "Admin Themes",
  "Visual Treatments",
  "Element Catalogue",
  "Block Catalogue",
  "Section Catalogue",
  "Page Template Catalogue",
  "Website Template Catalogue"
]);

const smpSections = new Set([
  "Web Studio",
  "Plugin Registry",
  "Plugin Installation",
  "Applications",
  "Plugins",
  "Models",
  "Preview",
  "Payments",
  "Plans",
  "Entitlements",
  "Tenants",
  "Instances",
  "Databases",
  "Provisioning",
  "Migrations",
  "Admin Templates",
  "Admin Themes",
  "Visual Treatments",
  "Element Catalogue",
  "Block Catalogue",
  "Section Catalogue",
  "Page Template Catalogue",
  "Website Template Catalogue",
  "Publication",
  "Application Defaults",
  "Admin Audit"
]);

export function normalizeEntry(value: string | undefined): RuntimeEntry {
  if (value === "studio" || value === "smp")
    return value;
  return "combined";
}

export function sectionVisible(entry: RuntimeEntry, section: string): boolean {
  if (entry === "studio")
    return studioSections.has(section);
  if (entry === "smp")
    return smpSections.has(section);
  return true;
}
