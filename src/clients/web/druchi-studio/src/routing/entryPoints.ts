export type RuntimeEntry = "studio" | "smp" | "combined";

const studioSections = new Set([
  "Overview",
  "App Configuration",
  "Theme Designer",
  "Visual Studio",
  "Websites",
  "Applications",
  "Plugins",
  "Models",
  "Metadata",
  "Preview",
  "Components",
  "Admin Templates",
  "Admin Themes",
  "Visual Treatments"
]);

const smpSections = new Set([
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
