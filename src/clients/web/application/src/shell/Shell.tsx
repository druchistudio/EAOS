import { useEffect } from "react";
import { Button } from "@eaos/ui";
import { ApplicationThemeRoot, type ApplicationThemeCode } from "@eaos/ui/treatment";
import { useApplicationContext } from "../application-context/ApplicationContext";
import { deriveActiveContext } from "../application-context/derive-active-context";
import type { DevelopmentApplication, DevelopmentCatalogue, TenantApplicationCode } from "../application-context/contracts";
import { Link, useRouter } from "../router/Router";
import { applicationPath, instancePath } from "../router/routes";
import { useApplicationTheme } from "../theme/use-application-theme";
import { ContextHierarchy } from "./ContextHierarchy";
import { ThemeWorkspace } from "./ThemeWorkspace";

const launcherEntries: readonly { code: TenantApplicationCode | "studio"; summary: string }[] = [
  { code: "commerce", summary: "Retail application entry. Catalogue, inventory, purchase, and POS are not part of this increment." },
  { code: "academy", summary: "Academy business functionality is not implemented. This entry only selects the Academy application context." },
  { code: "studio", summary: "Opens the existing DruChi Studio application. Studio is not embedded in this tenant application." }
];

export function Shell({ studioUrl, saasUrl, fetchImpl }: { studioUrl: string; saasUrl: string; fetchImpl?: typeof fetch }) {
  const { route, navigate } = useRouter();
  const contextState = useApplicationContext();
  const applicationCode: ApplicationThemeCode | null = route.kind === "application" || route.kind === "instance" ? route.applicationCode : null;
  const theme = useApplicationTheme(applicationCode, saasUrl, fetchImpl);
  const themeDocument = theme.status === "ready" ? theme.document : null;

  useEffect(() => {
    document.title = titleFor(route.kind);
  }, [route]);

  return (
    <ApplicationThemeRoot document={themeDocument} className="app-shell shell">
      <nav className="app-nav" aria-label="Application navigation">
        <strong>EAOS</strong>
        <Link className="text-link" to="/" current={route.kind === "launcher"}>Applications</Link>
        {applicationCode ? <Link className="text-link" to={applicationPath(applicationCode)} current={route.kind === "application" || route.kind === "instance"}>{applicationCode === "commerce" ? "DruChi Commerce" : "DruChi Academy"}</Link> : null}
      </nav>
      <div className="app-column">
        <TopBar />
        <main className="content">
          <DevelopmentNotice />
          {theme.status === "loading" ? <p role="status">Loading application theme…</p> : null}
          {theme.message ? <p className="notice">{theme.message}</p> : null}
          {route.kind === "not-found" ? (
            <section className="page-heading">
              <h1>Page not found</h1>
              <p>That address is not an EAOS application route.</p>
              <div className="actions">
                <Button onClick={() => navigate("/")}>Back to applications</Button>
              </div>
            </section>
          ) : (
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
                <ReadyShell catalogue={contextState.catalogue} studioUrl={studioUrl} />
              ) : null}
            </>
          )}
        </main>
      </div>
    </ApplicationThemeRoot>
  );
}

function ReadyShell({ catalogue, studioUrl }: { catalogue: DevelopmentCatalogue; studioUrl: string }) {
  const { route, navigate } = useRouter();
  const active = deriveActiveContext(catalogue, route);
  if (route.kind === "launcher") {
    return (
      <>
        <ContextHierarchy context={active} />
        <Launcher catalogue={catalogue} studioUrl={studioUrl} />
      </>
    );
  }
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
      <InstanceShell activeProblem={active.instanceProblem} applicationName={active.application?.name ?? route.applicationCode} navigate={navigate} applicationCode={route.applicationCode} />
    </>
  );
}

function Launcher({ catalogue, studioUrl }: { catalogue: DevelopmentCatalogue; studioUrl: string }) {
  const { navigate } = useRouter();
  const configured = catalogue.applications.length > 0;
  return (
    <section className="page-heading">
      <h1>Applications</h1>
      <p>Select an application for {catalogue.tenant.displayName}. Instances shown here come from the development server configuration.</p>
      {!configured ? <p className="notice">No development applications are configured on the EAOS host.</p> : null}
      <div className="launcher-grid">
        {launcherEntries.map((entry) => {
          if (entry.code === "studio") {
            return (
              <article className="card" key={entry.code}>
                <h2>DruChi Studio</h2>
                <p>{entry.summary}</p>
                <a className="external-link" href={studioUrl} target="_blank" rel="noreferrer">Open DruChi Studio</a>
              </article>
            );
          }
          const applicationCode = entry.code;
          const application = catalogue.applications.find((item) => item.code === applicationCode) ?? null;
          const available = application !== null && application.instances.length > 0;
          return (
            <article className="card" key={applicationCode}>
              <h2>{application?.name ?? (applicationCode === "commerce" ? "DruChi Commerce" : "DruChi Academy")}</h2>
              <p>{entry.summary}</p>
              {application === null ? <p>The development host did not configure this application.</p> : null}
              {application !== null && application.instances.length === 0 ? <p>No development instances are configured for this application.</p> : null}
              <Button disabled={!available} onClick={() => navigate(applicationPath(applicationCode))}>
                {applicationCode === "commerce" ? "Open DruChi Commerce" : "Open DruChi Academy"}
              </Button>
            </article>
          );
        })}
      </div>
    </section>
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
  navigate
}: {
  activeProblem: "none" | "not-selected" | "unknown" | "different-application";
  applicationName: string;
  applicationCode: TenantApplicationCode;
  navigate: (path: string) => void;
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
        <p>This is the Commerce application route. Product catalogue, inventory, purchase, POS, payments, and invoicing are later increments and are not available here.</p>
      ) : null}
      {activeProblem === "none" && applicationCode === "academy" ? (
        <p>Academy business functionality is not implemented. This screen only confirms the selected Academy application instance.</p>
      ) : null}
      {activeProblem === "none" ? <ThemeWorkspace /> : null}
      <div className="actions">
        <Button variant="outline" onClick={() => navigate(applicationPath(applicationCode))}>Change instance</Button>
        <Button variant="ghost" onClick={() => navigate("/")}>All applications</Button>
      </div>
    </section>
  );
}

function TopBar() {
  return (
    <header className="topbar">
      <div className="brand">
        <strong>EAOS</strong>
        <span>Applications</span>
      </div>
      <nav className="top-nav" aria-label="Application">
        <Link className="text-link" to="/">Launcher</Link>
      </nav>
    </header>
  );
}

function DevelopmentNotice() {
  return (
    <p className="banner">
      Development fixtures from the EAOS host. This is not production data. Production authentication and tenant resolution are not implemented.
    </p>
  );
}

function titleFor(kind: string): string {
  if (kind === "not-found") return "Not found | EAOS";
  if (kind === "launcher") return "Applications | EAOS";
  return "Application | EAOS";
}
