export const studioPaths = {
  Overview: "/admin",
  "App Configuration": "/admin/app-configuration",
  "Web Studio": "/admin/web-studio",
  "Theme Designer": "/admin/theme-builder",
  "Visual Studio": "/admin/visual-studio",
  "Element Catalogue": "/admin/elements",
  "Block Catalogue": "/admin/blocks/catalogue",
  "Section Catalogue": "/admin/sections",
  "Page Template Catalogue": "/admin/page-templates",
  "Website Template Catalogue": "/admin/website-templates",
  Websites: "/admin/websites",
  Applications: "/admin/applications",
  Plugins: "/admin/plugins",
  "Plugin Registry": "/admin/plugin-registry",
  "Plugin Installation": "/admin/plugin-installation",
  Models: "/admin/models",
  /** Legacy address. Authoring is on Models. The page shows a compatibility notice and does not rewrite stored metadata. */
  Metadata: "/admin/metadata",
  Preview: "/admin/preview",
  Components: "/admin/components",
  Blocks: "/admin/blocks",
  Payments: "/admin/payments",
  Plans: "/admin/plans",
  Entitlements: "/admin/entitlements",
  Tenants: "/admin/tenants",
  Instances: "/admin/instances",
  Databases: "/admin/databases",
  Provisioning: "/admin/provisioning",
  Migrations: "/admin/migrations",
  "Admin Templates": "/admin/admin-experience/templates",
  "Admin Themes": "/admin/admin-experience/themes",
  "Visual Treatments": "/admin/admin-experience/treatments",
  Publication: "/admin/admin-experience/publication",
  "Application Defaults": "/admin/admin-experience/defaults",
  "Admin Audit": "/admin/admin-experience/audit"
} as const;

export type StudioSection = keyof typeof studioPaths;
const sections = Object.keys(studioPaths) as StudioSection[];

export function normalizeStudioPath(pathname: string): string {
  const path = pathname.startsWith("/") ? pathname : `/${pathname}`;
  if (path.length > 1 && path.endsWith("/"))
    return path.slice(0, -1);
  return path;
}

export function sectionForPath(pathname: string): StudioSection | null {
  const path = normalizeStudioPath(pathname);
  return sections.find(section => studioPaths[section] === path) ?? null;
}

export function pathForSection(section: StudioSection): string {
  return studioPaths[section];
}

export function isStudioAuthoringWorkspacePath(pathname: string): boolean {
  return normalizeStudioPath(pathname) === "/admin/models/workspace";
}
