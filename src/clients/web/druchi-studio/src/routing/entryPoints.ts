export type RuntimeEntry = "studio" | "smp" | "combined";

const studioSections = new Set([
  "Overview",
  "App Configuration",
  "Theme Designer",
  "Visual Studio",
  "Applications",
  "Plugins",
  "Models",
  "Metadata",
  "Preview",
  "Components"
]);

const smpSections = new Set([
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
  "Migrations"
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
