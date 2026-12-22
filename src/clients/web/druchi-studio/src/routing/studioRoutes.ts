export const studioPaths = {
  Overview: "/",
  "App Configuration": "/app-configuration",
  "Theme Designer": "/theme-builder",
  "Visual Studio": "/visual-studio",
  Websites: "/websites",
  Applications: "/applications",
  Plugins: "/plugins",
  "Plugin Registry": "/plugin-registry",
  "Plugin Installation": "/plugin-installation",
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
  "Admin Templates": "/admin-experience/templates",
  "Admin Themes": "/admin-experience/themes",
  "Visual Treatments": "/admin-experience/treatments",
  Publication: "/admin-experience/publication",
  "Application Defaults": "/admin-experience/defaults",
  "Admin Audit": "/admin-experience/audit"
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
