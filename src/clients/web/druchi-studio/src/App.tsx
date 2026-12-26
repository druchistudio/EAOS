import { useEffect, useState, type ReactNode } from "react";
import { isStudioAuthoringWorkspacePath, pathForSection, sectionForPath, type StudioSection } from "./routing/studioRoutes";
import { normalizeEntry, sectionVisible } from "./routing/entryPoints";
import { isRequestCancelled } from "@eaos/api-client";
import {
  Activity, Blocks, Brush, Database, Eye, FileCog, LayoutDashboard, LayoutGrid,
  Palette, Puzzle, Receipt, Settings2, SlidersHorizontal, WandSparkles, PackageCheck
} from "lucide-react";
import { AppConfigurationScreen } from "./app-configuration/AppConfigurationScreen";
import { StudioAuthoringWorkspaceRoute } from "./platform/StudioAuthoringWorkspaceRoute";
import { PlatformWorkbench } from "./platform/PlatformWorkbench";
import ButtonPreview from "./elements/ButtonPreview";
import DataTablePreview from "./elements/DataTablePreview";
import FormsPreview from "./elements/FormsPreview";
import { AdminLayout } from "./layout/AdminLayout";
import { ThemeBuilder } from "./theme-builder/ThemeBuilder";
import { StudioTreatmentScreen } from "./visual-treatment/StudioTreatmentScreen";
import type { AdminNavGroup } from "./layout/admin-layout-context";
import type { QuickAction, StudioThemeTokens } from "./layout/admin-preferences";
import { PaymentVerificationScreen } from "./payments/PaymentVerificationScreen";
import { PluginRegistryConsole } from "./management/PluginRegistryConsole";
import { PluginInstallationConsole } from "./management/PluginInstallationConsole";
import { ManagementConsole, RegisteredCatalogue, type ManagementSection } from "./management/ManagementConsole";
import { Button, Typography, TypographyProvider } from "@eaos/ui";
import { UserSettingsProvider } from "@eaos/ui/user-settings";
import { AdminExperienceScreen, type AdminExperienceSection } from "./admin-experience/AdminExperienceScreens";
import { createStudioAppConfigurationApi, type AppConfigurationRecord } from "./services/appConfigurationApi";
import { restoreSmpSession, signOutSmp, SmpSignIn, smpAccessToken, smpUserId } from "./auth/SmpSignIn";
import { studioHostConfig } from "./platform/eaosHostConfig";
import { WebsitesScreen } from "./website-management/WebsitesScreen";
import { StudioLandingPage } from "./landing/StudioLandingPage";
import WebStudioWorkspace from "./elements/WebStudioWorkspace";
import DruChiBlocksLibrary from "./elements/DruChiBlocksLibrary";

type Section = StudioSection;

const themeKey = "eaos.studio.themeTokens.prototype.v1";
const defaultTokens: StudioThemeTokens = { primary: "#2563eb", accent: "#14b8a6", surface: "#ffffff", background: "#f5f7fb", radius: "12", font: "Inter" };

const navigation: readonly AdminNavGroup[] = [
  {
    label: "WORKSPACE",
    items: [
      { id: "Overview", label: "Overview", icon: <LayoutDashboard size={18} /> },
      { id: "App Configuration", label: "App Configuration", icon: <SlidersHorizontal size={18} /> },
      { id: "Web Studio", label: "Web Studio", icon: <Blocks size={18} /> },
      { id: "Theme Designer", label: "Theme Designer", icon: <Palette size={18} /> },
      { id: "Visual Studio", label: "Visual Studio", icon: <Brush size={18} /> },
      { id: "Websites", label: "Website Platform", icon: <LayoutGrid size={18} /> }
    ]
  },
  {
    label: "PLATFORM",
    items: [
      { id: "Applications", label: "Applications", icon: <LayoutGrid size={18} /> },
      { id: "Plugins", label: "Plugins", icon: <Puzzle size={18} /> },
      { id: "Plugin Registry", label: "Plugin Registry", icon: <PackageCheck size={18} /> },
      { id: "Plugin Installation", label: "Plugin Installation", icon: <PackageCheck size={18} /> },
      { id: "Models", label: "Models", icon: <Database size={18} /> },
      { id: "Preview", label: "Preview", icon: <Eye size={18} /> },
      { id: "Payments", label: "Payments", icon: <Receipt size={18} /> }
    ]
  },
  {
    label: "ADMIN EXPERIENCE",
    items: [
      { id: "Admin Templates", label: "Admin Templates", icon: <LayoutGrid size={18} /> },
      { id: "Admin Themes", label: "Admin Themes", icon: <Palette size={18} /> },
      { id: "Visual Treatments", label: "Visual Treatments", icon: <Brush size={18} /> },
      { id: "Element Catalogue", label: "Element Catalogue", icon: <Blocks size={18} /> },
      { id: "Block Catalogue", label: "Block Catalogue Data", icon: <Blocks size={18} /> },
      { id: "Section Catalogue", label: "Section Catalogue Data", icon: <LayoutGrid size={18} /> },
      { id: "Page Template Catalogue", label: "Page Template Catalogue Data", icon: <LayoutGrid size={18} /> },
      { id: "Website Template Catalogue", label: "Website Templates Catalogue Data", icon: <LayoutGrid size={18} /> },
      { id: "Publication", label: "Publication", icon: <Activity size={18} /> },
      { id: "Application Defaults", label: "Application Defaults", icon: <SlidersHorizontal size={18} /> },
      { id: "Admin Audit", label: "Audit History", icon: <FileCog size={18} /> }
    ]
  },
  {
    label: "SUBSCRIPTIONS",
    items: [
      { id: "Plans", label: "Subscription Plans", icon: <Receipt size={18} /> },
      { id: "Entitlements", label: "Feature Entitlements", icon: <SlidersHorizontal size={18} /> }
    ]
  },
  {
    label: "CUSTOMERS",
    items: [
      { id: "Tenants", label: "Tenants", icon: <LayoutGrid size={18} /> },
      { id: "Instances", label: "Application Instances", icon: <LayoutGrid size={18} /> }
    ]
  },
  {
    label: "INFRASTRUCTURE",
    items: [
      { id: "Databases", label: "Databases", icon: <Database size={18} /> },
      { id: "Provisioning", label: "Provisioning Monitor", icon: <Activity size={18} /> },
      { id: "Migrations", label: "Migration History", icon: <FileCog size={18} /> }
    ]
  }
];

function readTokens(): StudioThemeTokens {
  try {
    const raw = localStorage.getItem(themeKey);
    if (!raw) return defaultTokens;
    const parsed = JSON.parse(raw) as Partial<StudioThemeTokens>;
    return { ...defaultTokens, ...parsed };
  } catch {
    return defaultTokens;
  }
}

function currentPath(): string {
  return window.location.pathname;
}

export default function App() {
  const entry = normalizeEntry(import.meta.env.VITE_EAOS_ENTRY);
  const [pathname, setPathname] = useState(currentPath);
  useEffect(() => {
    document.title = entry === "smp" ? "EAOS SMP" : "DruChi Studio | EAOS";
  }, [entry, pathname]);
  const groups = navigation
    .map(group => ({ ...group, items: group.items.filter(item => sectionVisible(entry, item.id)) }))
    .filter(group => group.items.length > 0);
  const matched = sectionForPath(pathname);
  const section = matched && sectionVisible(entry, matched) ? matched : null;
  const [smpGate, setSmpGate] = useState<"checking" | "login" | "change" | "ready">(entry === "smp" || currentPath().startsWith("/admin") ? "checking" : "ready");
  const [tokens] = useState<StudioThemeTokens>(readTokens);
  const [saved] = useState(false);

  useEffect(() => { localStorage.removeItem("eaos.studio.appConfiguration.prototype.v1"); }, []);

  useEffect(() => {
    if (entry !== "smp" && !pathname.startsWith("/admin")) return;
    const host = studioHostConfig();
    if (host.problem) {
      setSmpGate("login");
      return;
    }
    let cancelled = false;
    restoreSmpSession(host.baseUrl).then((status) => {
      if (cancelled) return;
      setSmpGate(status === "authenticated" ? "ready" : status === "password-change-required" ? "change" : "login");
    });
    return () => { cancelled = true; };
  }, [entry, pathname]);

  useEffect(() => {
    const restore = () => setPathname(currentPath());
    window.addEventListener("popstate", restore);
    return () => window.removeEventListener("popstate", restore);
  }, []);

  function openSection(next: Section) {
    const path = pathForSection(next);
    if (currentPath() !== path)
      window.history.pushState(null, "", path);
    setPathname(path);
  }

  async function completeSmpAuthentication() {
    const host = studioHostConfig();
    if (host.problem) {
      setSmpGate("login");
      return;
    }
    const status = await restoreSmpSession(host.baseUrl);
    if (status !== "authenticated") {
      setSmpGate(status === "password-change-required" ? "change" : "login");
      return;
    }
    setSmpGate("ready");
    if (entry !== "smp") {
      window.history.pushState(null, "", "/admin");
      setPathname("/admin");
    }
  }

  const quickActions: readonly QuickAction[] = [
    { id: "overview", label: "Overview", description: "Open the workspace overview.", onSelect: () => openSection("Overview") },
    { id: "configuration", label: "App Configuration", description: "Open platform configuration.", onSelect: () => openSection("App Configuration") },
    { id: "theme", label: "Theme Designer", description: "Open the Theme Designer.", onSelect: () => openSection("Theme Designer") },
    { id: "visual-studio", label: "Visual Studio", description: "Open Visual Studio treatments.", onSelect: () => openSection("Visual Studio") },
    { id: "applications", label: "Applications", description: "Open the application workbench.", onSelect: () => openSection("Applications") },
    { id: "plugins", label: "Plugins", description: "Open the plugin catalogue.", onSelect: () => openSection("Plugins") },
    { id: "components", label: "Components", description: "Open DruChi Elements previews.", onSelect: () => openSection("Components") }
  ];

  if (pathname === "/")
    return <StudioLandingPage onSignIn={() => { window.history.pushState(null, "", "/admin/login"); setPathname("/admin/login"); }} />;

  if (entry !== "smp" && pathname.startsWith("/admin") && (smpGate !== "ready" || !smpAccessToken()))
    return <SmpSignIn applicationName="DruChi Studio" onAuthenticated={() => { void completeSmpAuthentication(); }} />;

  if (entry === "smp" && smpGate !== "ready") {
    if (smpGate === "checking") return <p role="status">Checking the SMP session…</p>;
    return <SmpSignIn applicationName="EAOS SMP" initialScreen={smpGate === "change" ? "forced-password-change" : "sign-in"} onAuthenticated={() => { void completeSmpAuthentication(); }} />;
  }

  // The Elements Library is a dedicated Studio workspace, intentionally rendered
  // outside AdminLayout so the existing Admin Shell remains unchanged.
  if (pathname === "/admin/web-studio")
    return <SmpTypographyBoundary><WebStudioWorkspace /></SmpTypographyBoundary>;

  if (pathname === "/admin/components") {
    window.history.replaceState(null, "", "/admin/web-studio");
    return <SmpTypographyBoundary><WebStudioWorkspace initialArea="components" /></SmpTypographyBoundary>;
  }
  if (pathname === "/admin/blocks") {
    window.history.replaceState(null, "", "/admin/web-studio");
    return <SmpTypographyBoundary><WebStudioWorkspace initialArea="blocks" /></SmpTypographyBoundary>;
  }

  if (isStudioAuthoringWorkspacePath(pathname))
    return <SmpTypographyBoundary><StudioAuthoringWorkspaceRoute /></SmpTypographyBoundary>;

  return (
    <SmpTypographyBoundary>
    <AdminLayout
      section={section ?? "Not found"}
      groups={groups}
      onNavigate={(id) => openSection(id as Section)}
      tokens={tokens}
      saved={saved}
      quickActions={quickActions}
      onSignOut={() => { const host = studioHostConfig(); void signOutSmp(host.baseUrl).then(() => { setSmpGate("login"); window.history.pushState(null, "", "/admin/login"); setPathname("/admin/login"); }); }}
    >
      {section === null && <NotFound pathname={pathname} />}
      {section === "Overview" && <Overview setSection={openSection} />}
      {section === "App Configuration" && <AppConfigurationScreen />}
      {section === "Theme Designer" && <ThemeDesigner />}
      {section === "Visual Studio" && <StudioTreatmentScreen />}
      {section === "Websites" && <WebsitesScreen />}
      {section === "Components" && <><ButtonPreview /><DataTablePreview /><FormsPreview /></>}
      {section === "Blocks" && <DruChiBlocksLibrary />}
      {(section === "Applications" || section === "Plugins") && <RegisteredCatalogue kind={section === "Plugins" ? "plugins" : "applications"} />}
      {(section === "Applications" || section === "Plugins" || section === "Models" || section === "Metadata" || section === "Preview") && <PlatformWorkbench section={section} onOpenModels={() => openSection("Models")} />}
      {section === "Payments" && <PaymentVerificationScreen />}
      {section === "Plugin Registry" && <PluginRegistryConsole />}
      {section === "Plugin Installation" && <PluginInstallationConsole />}
      {isManagementSection(section) && <ManagementConsole section={section} />}
      {isAdminExperienceSection(section) && <AdminExperienceScreen section={section} />}
    </AdminLayout>
    </SmpTypographyBoundary>
  );
}


function SmpTypographyBoundary({ children }: { children: ReactNode }) {
  const host = studioHostConfig();
  const userId = smpUserId();
  const token = smpAccessToken();
  const storageKey = userId
    ? `eaos.typography.smp.${encodeURIComponent(userId)}`
    : "eaos.typography.smp.unverified";
  const content = <TypographyProvider storageKey={storageKey}>{children}</TypographyProvider>;

  if (host.problem || !host.baseUrl || !userId || !token) return content;

  return (
    <UserSettingsProvider
      scope={{ userId, applicationCode: "smp", instanceId: "smp" }}
      hostUrl={host.baseUrl}
      headers={(): Record<string, string> => {
        const currentToken = smpAccessToken();
        return currentToken ? { Authorization: `Bearer ${currentToken}` } : {};
      }}
      endpoint="management"
      enabled
    >
      {content}
    </UserSettingsProvider>
  );
}


function isAdminExperienceSection(section: Section | null): section is AdminExperienceSection {
  return section === "Admin Templates" || section === "Admin Themes" || section === "Visual Treatments" || section === "Element Catalogue" || section === "Block Catalogue" || section === "Section Catalogue" || section === "Page Template Catalogue" || section === "Website Template Catalogue" || section === "Publication" || section === "Application Defaults" || section === "Admin Audit";
}

function isManagementSection(section: Section | null): section is ManagementSection {
  return section === "Plans" || section === "Entitlements" || section === "Tenants" || section === "Instances" || section === "Databases" || section === "Provisioning" || section === "Migrations";
}

function NotFound({ pathname }: { pathname: string }) {
  return <PageHeading eyebrow="STUDIO" title="Page not found" description={`No DruChi Studio page is registered at ${pathname}.`} />;
}

function PageHeading({eyebrow, title, description, action}: {eyebrow:string;title:string;description:string;action?:React.ReactNode}) {
  return <div className="page-heading"><div><Typography variant="eyebrow" as="div" className="eyebrow">{eyebrow}</Typography><Typography variant="page-title" as="h1">{title}</Typography><Typography variant="page-description" as="p">{description}</Typography></div>{action}</div>;
}
function Overview({setSection}:{setSection:(s:Section)=>void}) {
  const [items, setItems] = useState<AppConfigurationRecord[]>([]);
  const [totalCount, setTotalCount] = useState<number | null>(null);
  const [unavailable, setUnavailable] = useState(false);
  useEffect(() => {
    const baseUrl = import.meta.env.VITE_SAAS_MANAGEMENT_API_URL;
    if (!baseUrl?.trim()) { setUnavailable(true); return; }
    const controller = new AbortController();
    const api = createStudioAppConfigurationApi(baseUrl);
    api.getConfigurations({ page: 1, pageSize: 4, status: "All", signal: controller.signal })
      .then(response => { setItems(response.body.items); setTotalCount(response.body.totalCount); setUnavailable(false); })
      .catch(error => { if (!controller.signal.aborted && !isRequestCancelled(error)) setUnavailable(true); });
    return () => controller.abort();
  }, []);
  return <>
    <PageHeading eyebrow="WORKSPACE OVERVIEW" title="Good morning, Admin" description="Your EAOS development workspace at a glance." action={<Button type="button" action="add" onClick={() => setSection("App Configuration")}><Settings2 size={16}/> Manage settings</Button>}/>
    <div className="welcome-card"><div><div className="welcome-tag"><WandSparkles size={14}/> EAOS PLATFORM</div><h2>Build your enterprise workspace.</h2><p>Configure platform behavior, define design tokens and shape the experience delivered to every application.</p><Button type="button" onClick={() => setSection("Theme Designer")}>Open Theme Designer</Button></div><div className="welcome-art"><div className="art-window"><div className="art-bar"><i/><i/><i/></div><div className="art-lines"><b/><b/><b/><b/></div><div className="art-circles"><i/><i/><i/></div></div><div className="art-float"><Palette size={22}/></div></div></div>
    <div className="section-title"><div><h2>Workspace at a glance</h2><p>Current configuration and platform status</p></div></div>
    <div className="stat-grid">
      <Stat icon={<FileCog/>} label="Configuration keys" value={totalCount === null ? "…" : String(totalCount)} detail={unavailable ? "SaaS Management API unavailable" : "Platform configuration"}/>
      <Stat icon={<Palette/>} label="Theme tokens" value="6" detail="Active design values"/>
      <Stat icon={<Blocks/>} label="Platform modules" value="3" detail="Initial workspace areas"/>
      <Stat icon={<Activity/>} label="Environment" value="Development" detail="Local preview"/>
    </div>
    <div className="two-col">
      <div className="panel"><div className="panel-head"><div><h3>Recent configuration</h3><p>Platform settings from SaaS Management</p></div><Button type="button" variant="outline" size="sm" onClick={() => setSection("App Configuration")}>View all</Button></div>{items.map(x=><div className="recent-row" key={x.id}><div className="recent-icon"><Settings2 size={16}/></div><div className="recent-copy"><strong>{x.label}</strong><span>{x.key}</span></div><span className="scope-pill">{x.scopeType}</span></div>)}{items.length === 0 && <p className="empty">{unavailable ? "Configuration could not be loaded." : "No platform configuration has been created yet."}</p>}</div>
      <div className="panel"><div className="panel-head"><div><h3>Development progress</h3><p>Initial working increment</p></div><span className="status-dot">Active</span></div><div className="progress-item"><div><span>Studio application shell</span><b>Ready</b></div><div className="progress-track"><i style={{width:"100%"}}/></div></div><div className="progress-item"><div><span>Configuration editor</span><b>Connected</b></div><div className="progress-track"><i style={{width:"100%"}}/></div></div><div className="progress-item"><div><span>Theme designer</span><b>Prototype</b></div><div className="progress-track"><i style={{width:"72%"}}/></div></div><div className="progress-item"><div><span>Server persistence</span><b>Connected</b></div><div className="progress-track"><i style={{width:"100%"}}/></div></div></div>
    </div>
  </>;
}
function Stat({icon,label,value,detail}:{icon:React.ReactNode;label:string;value:string;detail:string}) { return <div className="stat-card"><div className="stat-icon">{icon}</div><span>{label}</span><strong>{value}</strong><small>{detail}</small></div>; }

function ThemeDesigner() {
  return <ThemeBuilder />;
}
