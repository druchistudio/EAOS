export const studioPaths = {
  Overview: "/admin",
  "App Configuration": "/admin/app-configuration",
  "Theme Designer": "/admin/theme-builder",
  "Visual Studio": "/admin/visual-studio",
  Websites: "/websites",
  Applications: "/applications",
  Plugins: "/plugins",
  "Plugin Registry": "/admin/plugin-registry",
  "Plugin Installation": "/admin/plugin-installation",
  Models: "/models",
  /** Legacy address. Authoring is on Models. The page shows a compatibility notice and does not rewrite stored metadata. */
  Metadata: "/metadata",
  Preview: "/preview",
  Components: "/components",
  Payments: "/payments",
  Plans: "/plans",
  Entitlements: "/entitlements",
  Tenants: "/tenants",
  Instances: "/instances",
  Databases: "/databases",
  Provisioning: "/provisioning",
  Migrations: "/migrations",
  "Admin Templates": "/admin/admin-experience/templates",
  "Admin Themes": "/admin/admin-experience/themes",
  "Visual Treatments": "/admin/admin-experience/treatments",
  Publication: "/admin-experience/publication",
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
  return normalizeStudioPath(pathname) === "/models/workspace";
}
