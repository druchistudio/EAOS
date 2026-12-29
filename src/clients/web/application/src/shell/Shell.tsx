import { Suspense, lazy, useEffect, useState, type ReactNode } from "react";
import { Button } from "@eaos/ui";
import { ADMIN_LAYOUT_TEMPLATES, isAdminLayoutTemplateId, layoutTemplateById, type AdminLayoutTemplateId } from "@eaos/ui/layout";
import { ApplicationRuntimeHost } from "@eaos/ui/runtime";
import { applicationRegistrationByCode } from "./application-registration";
import { NavigationHostProvider } from "./navigation-host";
import { useApplicationLayout, type ApplicationLayoutState } from "./use-application-layout";
import { ApplicationThemeRoot } from "@eaos/ui/treatment";
import { useApplicationContext } from "../application-context/ApplicationContext";
import { deriveActiveContext } from "../application-context/derive-active-context";
import type { DevelopmentApplication, DevelopmentCatalogue, TenantApplicationCode } from "../application-context/contracts";
import { useRouter } from "../router/Router";
import { applicationPath, instancePath, runtimePath, workspacePath } from "../router/routes";
import { useApplicationTheme } from "../theme/use-application-theme";
import { ContextHierarchy } from "./ContextHierarchy";
import { ThemeWorkspace } from "./ThemeWorkspace";
import { useTenantAdminExperience } from "../admin-experience/use-tenant-admin-experience";
import { ApplicationPanelChrome } from "../favourites/ApplicationPanelChrome";
import { favouriteScope } from "../favourites/store";
import { readSessionIdentity } from "../engines/authorization";
import { ApplicationHomeMenu } from "./ApplicationHomeMenu";

const RuntimeScreen = lazy(() => import("../runtime/RuntimeScreen").then((module) => ({ default: module.RuntimeScreen })));
const EntityWorkspaceScreen = lazy(() => import("../workspace/EntityWorkspaceScreen").then((module) => ({ default: module.EntityWorkspaceScreen })));
const LaunchScreen = lazy(() => import("../onboarding/LaunchScreen").then((module) => ({ default: module.LaunchScreen })));
const InstalledEntry = lazy(() => import("../entry/InstalledEntry").then((module) => ({ default: module.InstalledEntry })));
const WebEntry = lazy(() => import("../entry/WebEntry").then((module) => ({ default: module.WebEntry })));

function ModuleLoading() {
  return <p role="status">Loading application module…</p>;
}
import { accountDisplayName, accountInitials, contextCrumbs, pageLabel, settingsUserId, signOutApplication, subscriptionBranding } from "./application-identity";

export function Shell({ saasUrl, hostUrl, fetchImpl, platform = "web", clientId = "druchi-commerce-desktop" }: { studioUrl: string; saasUrl: string; hostUrl: string; fetchImpl?: typeof fetch; platform?: "web" | "desktop" | "mobile"; clientId?: string }) {
  const { route, navigate } = useRouter();
  const contextState = useApplicationContext();
  const applicationCode: TenantApplicationCode | null = route.kind === "application" || route.kind === "instance" || route.kind === "workspace" || route.kind === "commerce" || route.kind === "runtime" ? route.applicationCode : null;
  const theme = useApplicationTheme(applicationCode, saasUrl, fetchImpl);
  const instanceId = "instanceId" in route ? route.instanceId : null;
  // Additive: a governed Admin Experience (when the platform publishes one for this instance) takes precedence. Otherwise nothing changes.
  const experience = useTenantAdminExperience({ hostUrl, tenantId: contextState.catalogue?.tenant.id ?? null, applicationCode, instanceId, fetchImpl });
  const themeDocument = experience.applied.treatment ?? (theme.status === "ready" ? theme.document : null);
  const layout = useApplicationLayout(applicationCode, instanceId, saasUrl, fetchImpl);
  const governedLayout = experience.state && experience.state.effective.template.source !== "platform-fallback" ? layoutTemplateById(experience.applied.layoutTemplateId) : null;
  const activeLayout = governedLayout ?? layout.active;
  const [shellMenu, setShellMenu] = useState<ReactNode>(null);
  const [compactNav, setCompactNav] = useState(() => typeof window.matchMedia === "function" && window.matchMedia("(max-width: 900px)").matches);
  const [navOpen, setNavOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(activeLayout.sidebar.defaultCollapsed);
  useEffect(() => {
    if (typeof window.matchMedia !== "function") return;
    const media = window.matchMedia("(max-width: 900px)");
    const onChange = () => {
      setCompactNav(media.matches);
      if (!media.matches) setNavOpen(false);
    };
    media.addEventListener?.("change", onChange);
    return () => media.removeEventListener?.("change", onChange);
  }, []);

  useEffect(() => {
    setCollapsed(activeLayout.sidebar.defaultCollapsed);
  }, [activeLayout.id, activeLayout.sidebar.defaultCollapsed]);

  const routeKey = `${route.kind}:${"instanceId" in route ? route.instanceId : ""}:${"entityKey" in route ? route.entityKey : ""}:${"section" in route ? route.section : ""}`;
  useEffect(() => {
    setNavOpen(false);
  }, [routeKey]);

  useEffect(() => {
    document.title = titleFor(route.kind);
  }, [route]);

  if (platform === "web" && (route.kind === "entry" || route.kind === "host-runtime" || route.kind === "onboarding")) {
    return (
      <ApplicationThemeRoot document={themeDocument} className="app-shell">
        <Suspense fallback={<ModuleLoading />}><WebEntry route={route} hostUrl={hostUrl} fetchImpl={fetchImpl} saasUrl={saasUrl} /></Suspense>
      </ApplicationThemeRoot>
    );
  }
  if (platform !== "web" && route.kind === "entry") {
    return (
      <ApplicationThemeRoot document={themeDocument} className="app-shell">
        <Suspense fallback={<ModuleLoading />}><InstalledEntry platform={platform} clientId={clientId} hostUrl={hostUrl} fetchImpl={fetchImpl} /></Suspense>
      </ApplicationThemeRoot>
    );
  }

  if (route.kind === "workspace") {
    return (
      <ApplicationThemeRoot document={themeDocument} className="app-shell workspace-route">
        {contextState.status === "loading" ? <p role="status">Loading development application context…</p> : null}
        {contextState.status === "error" ? <p className="notice error" role="alert">{contextState.message}</p> : null}
        {contextState.status === "ready" && contextState.catalogue ? (
          <Suspense fallback={<ModuleLoading />}><EntityWorkspaceScreen catalogue={contextState.catalogue} applicationCode={route.applicationCode} instanceId={route.instanceId} search={window.location.search} /></Suspense>
        ) : null}
      </ApplicationThemeRoot>
    );
  }

  const catalogue = contextState.status === "ready" ? contextState.catalogue : null;
  const active = catalogue ? deriveActiveContext(catalogue, route) : null;
  const registration = applicationRegistrationByCode(applicationCode ?? "eaos");
  const displayName = active?.application?.name ?? registration.identity.displayName;
  const mark = registration.identity.mark ?? displayName.slice(0, 1).toUpperCase();
  const userName = accountDisplayName();
  const homeHref = applicationCode === "commerce" && instanceId
    ? runtimePath(applicationCode, instanceId)
    : instanceId && applicationCode
      ? instancePath(applicationCode, instanceId)
      : applicationCode
        ? applicationPath(applicationCode)
        : "/";
  const currentPage = route.kind === "runtime" && route.entityKey
    ? pageLabel(route.entityKey)
    : route.kind === "commerce"
      ? pageLabel(route.section)
      : route.kind === "launch"
        ? "Launch"
        : null;
  const dashboardHref = applicationCode === "commerce" && instanceId ? runtimePath(applicationCode, instanceId) : null;
  const panelScope = favouriteScope(settingsUserId(), applicationCode ?? "eaos", instanceId ?? "unassigned");
  const identity = {
    tenant: active?.tenant.displayName ?? "Not selected",
    application: active?.application?.name ?? displayName,
    firm: active?.firm?.name ?? "Not selected",
    instance: active?.instance?.label ?? instanceId ?? "Not selected",
    layoutTemplate: activeLayout.name
  };
  const layoutPolicyMessage = governedLayout
    ? "A platform or tenant Admin Experience layout is in effect. Personal layout changes cannot override it."
    : null;
  const layoutPanelMessage = layout.message ?? layoutPolicyMessage;
  return (
    <ApplicationThemeRoot document={themeDocument} className={`app-shell shell${compactNav && navOpen ? " is-nav-open" : ""}`} layoutTemplate={activeLayout.id}>
      <ApplicationPanelChrome
        scope={panelScope}
        identity={identity}
        hostUrl={hostUrl}
        fetchImpl={fetchImpl}
        layoutTemplateId={activeLayout.id}
        layoutMessage={layoutPanelMessage}
        onLayoutTemplate={governedLayout ? undefined : (templateId) => {
          if (!isAdminLayoutTemplateId(templateId)) return;
          layout.setDraft(templateId);
          void layout.publish(templateId);
        }}
      >
      {(chrome) => (
      <ApplicationRuntimeHost
        registration={{
          ...registration,
          identity: { code: applicationCode ?? "eaos", displayName, mark },
          layoutTemplateId: activeLayout.id,
          panel: true
        }}
        templateId={activeLayout.id}
        interfaceZoom={chrome.interfaceZoom}
        showPanel
        branding={subscriptionBranding(readSessionIdentity().planName)}
        breadcrumbs={[{ label: displayName }]}
        contextTitle={identity.tenant}
        contextCrumbs={contextCrumbs(homeHref, displayName, currentPage)}
        onContextNavigate={navigate}
        workspace={null}
        profile={{ initials: accountInitials(userName), name: userName }}
        onSignOut={() => { void signOutApplication(hostUrl, fetchImpl, navigate); }}
        collapsed={collapsed}
        compact={compactNav}
        navOpen={compactNav && navOpen}
        onToggleNavigation={() => {
          if (compactNav) setNavOpen((current) => !current);
          else setCollapsed((current) => !current);
        }}
        onDismissNavigation={() => setNavOpen(false)}
        navigation={shellMenu ?? (dashboardHref ? <ApplicationHomeMenu href={dashboardHref} navigate={navigate} active={route.kind === "runtime" && route.entityKey === null} /> : undefined)}
        infoPinned={chrome.pinned}
        onToggleInfoPin={chrome.onTogglePin}
        panel={chrome.panel}
        style={chrome.style}
        markers={chrome.markers}
        footerItems={[
          { id: "application", section: "left", label: displayName },
          { id: "environment", section: "middle", label: "Development" },
          { id: "platform", section: "right", label: "EAOS" }
        ]}
      >
        <NavigationHostProvider value={setShellMenu}>
          {theme.status === "loading" ? <p role="status">Loading application theme…</p> : null}
          {theme.message ? <p className="notice">{theme.message}</p> : null}
          {route.kind === "launch" ? (
            <Suspense fallback={<ModuleLoading />}><LaunchScreen hostUrl={hostUrl} fetchImpl={fetchImpl} applicationCode={route.applicationCode} instanceId={route.instanceId} /></Suspense>
          ) : null}
          {route.kind === "commerce" ? (
            <Suspense fallback={<ModuleLoading />}><RuntimeScreen hostUrl={hostUrl} fetchImpl={fetchImpl} applicationCode={route.applicationCode} instanceId={route.instanceId} entityKey={route.section} operation="list" /></Suspense>
          ) : null}
          {route.kind === "runtime" ? (
            <Suspense fallback={<ModuleLoading />}><RuntimeScreen hostUrl={hostUrl} fetchImpl={fetchImpl} applicationCode={route.applicationCode} instanceId={route.instanceId} entityKey={route.entityKey} operation={route.operation} recordId={route.recordId} /></Suspense>
          ) : null}
          {route.kind === "onboarding" || route.kind === "entry" || route.kind === "host-runtime" ? null : route.kind === "not-found" ? (
            <section className="page-heading">
              <h1>Page not found</h1>
              <p>That address is not an EAOS application route.</p>
              <div className="actions">
                <Button onClick={() => navigate("/")}>Back</Button>
              </div>
            </section>
          ) : (
            <>
              {route.kind === "launch" || route.kind === "commerce" || route.kind === "runtime" ? null : (
                <>
              {contextState.status === "loading" ? <p role="status">Loading development application context…</p> : null}
              {contextState.status === "error" ? (
                <div className="notice error" role="alert">
                  <p>{contextState.message}</p>
                  <div className="actions">
                    <Button onClick={contextState.reload}>Try again</Button>
                  </div>
                </div>
              ) : null}
              {contextState.status === "ready" && contextState.catalogue ? (
                <ReadyShell catalogue={contextState.catalogue} layout={layout} governedLayout={governedLayout !== null} />
              ) : null}
                </>
              )}
            </>
          )}
        </NavigationHostProvider>
      </ApplicationRuntimeHost>
      )}
      </ApplicationPanelChrome>
    </ApplicationThemeRoot>
  );
}

function ReadyShell({ catalogue, layout, governedLayout }: { catalogue: DevelopmentCatalogue; layout: ApplicationLayoutState; governedLayout: boolean }) {
  const { route, navigate } = useRouter();
  const active = deriveActiveContext(catalogue, route);
  if (route.kind === "application") {
    return (
      <>
        <ContextHierarchy context={active} />
        <ApplicationInstances application={active.application} requested={route.applicationCode} navigate={navigate} />
      </>
    );
  }
  if (route.kind !== "instance") return null;
  return (
    <>
      <ContextHierarchy context={active} />
      <InstanceShell activeProblem={active.instanceProblem} applicationName={active.application?.name ?? route.applicationCode} navigate={navigate} applicationCode={route.applicationCode} instanceId={route.instanceId} layout={layout} governedLayout={governedLayout} />
    </>
  );
}

function ApplicationInstances({
  application,
  requested,
  navigate
}: {
  application: DevelopmentApplication | null;
  requested: TenantApplicationCode;
  navigate: (path: string) => void;
}) {
  const name = application?.name ?? (requested === "commerce" ? "DruChi Commerce" : "DruChi Academy");
  return (
    <section className="page-heading">
      <h1>{name}</h1>
      <p>Select the firm and application instance. Each instance keeps its own boundary. One firm belongs to one instance.</p>
      {requested === "academy" ? <p className="notice">Academy business functionality is not implemented.</p> : null}
      {application === null ? <p className="notice">This application is not in the development context returned by the server.</p> : null}
      {application !== null && application.instances.length === 0 ? <p className="notice">No development instances are configured for this application.</p> : null}
      <div className="instance-grid">
        {application?.instances.map((instance) => (
          <article className="card" key={instance.instanceId}>
            <h2>{instance.firmName}</h2>
            <p>{instance.label}</p>
            <p>{instance.source}. Isolated from every other application instance.</p>
            <Button onClick={() => navigate(instancePath(application.code, instance.instanceId))}>
              Select {instance.firmName}
            </Button>
          </article>
        ))}
      </div>
    </section>
  );
}

function InstanceShell({
  activeProblem,
  applicationName,
  applicationCode,
  instanceId,
  navigate,
  layout,
  governedLayout
}: {
  activeProblem: "none" | "not-selected" | "unknown" | "different-application";
  applicationName: string;
  applicationCode: TenantApplicationCode;
  instanceId: string;
  navigate: (path: string) => void;
  layout: ApplicationLayoutState;
  governedLayout: boolean;
}) {
  return (
    <section className="panel">
      <h1>{applicationName}</h1>
      {activeProblem === "different-application" ? (
        <p className="notice error" role="alert">This instance belongs to a different application. It was not activated.</p>
      ) : null}
      {activeProblem === "unknown" ? (
        <p className="notice error" role="alert">The requested application instance is not part of the server-configured development context.</p>
      ) : null}
      {activeProblem === "none" && applicationCode === "commerce" ? (
        <>
          <p>DruChi Commerce opens on its dashboard. Menus, lists, and forms come from the active plugins. POS and payment collection are not available here.</p>
          <div className="actions">
            <Button onClick={() => navigate(runtimePath(applicationCode, instanceId))}>Open application</Button>
          </div>
        </>
      ) : null}
      {activeProblem === "none" && applicationCode === "academy" ? (
        <>
          <p>Academy business functionality is not implemented beyond the shared menu and form engines. POS and payment collection are not available here.</p>
          <div className="actions">
            <Button onClick={() => navigate(runtimePath(applicationCode, instanceId))}>Open application</Button>
          </div>
        </>
      ) : null}
      {activeProblem === "none" ? <ThemeWorkspace /> : null}
      {activeProblem === "none" && !governedLayout ? <LayoutChoice layout={layout} /> : null}
      <div className="actions">
        {activeProblem === "none" ? <Button variant="outline" onClick={() => navigate(workspacePath(applicationCode, instanceId))}>Open entity workspace</Button> : null}
        <Button variant="outline" onClick={() => navigate(applicationPath(applicationCode))}>Change instance</Button>
      </div>
    </section>
  );
}

function LayoutChoice({ layout }: { layout: ApplicationLayoutState }) {
  const preview = layout.active;
  const published = preview.id === layout.template.id;
  return (
    <form className="panel" onSubmit={(event) => { event.preventDefault(); void layout.publish(preview.id); }}>
      <h2>Layout template</h2>
      <label>
        Published template
        <select aria-label="Application layout template" value={preview.id} onChange={(event) => layout.setDraft(event.target.value as AdminLayoutTemplateId)}>
          {ADMIN_LAYOUT_TEMPLATES.map((template) => <option key={template.id} value={template.id}>{template.name}</option>)}
        </select>
      </label>
      <p data-layout-preview={preview.id}>Preview {preview.name}. Published {layout.template.name}.</p>
      <Button type="submit" action="save" disabled={published}>Publish layout</Button>
      <Button type="button" variant="outline" disabled={published} onClick={layout.revert}>Revert layout</Button>
      {layout.message ? <p role="alert">{layout.message}</p> : null}
    </form>
  );
}

function titleFor(kind: string): string {
  if (kind === "not-found") return "Not found | EAOS";
  if (kind === "entry" || kind === "host-runtime") return "Workspace | EAOS";
  if (kind === "onboarding") return "Register | EAOS";
  if (kind === "launch") return "Application | EAOS";
  if (kind === "workspace") return "Entity workspace | EAOS";
  return "Application | EAOS";
}
