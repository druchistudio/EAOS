import { useEffect, useState } from "react";
import { Button } from "@eaos/ui";
import { bindLocalInstances } from "../runtime/authenticationReconciliation";
import { DesktopWindows, InstanceDatabaseSet } from "../runtime/instanceDatabase";
import { AccountDiscovery } from "./AccountDiscovery";
import { discoverWorkspaces, eligibleInstances, LaunchApiError, openWorkspace, type OpenedWorkspace, type WorkspaceDiscovery, type WorkspaceInstance } from "./discoveryApi";
import { InstanceSelector } from "./InstanceSelector";
import { installedProduct } from "./productIdentity";

interface OpenWindow {
  windowId: string;
  workspace: OpenedWorkspace;
  note: string;
}

export function InstalledEntry({
  platform,
  clientId,
  hostUrl,
  fetchImpl
}: {
  platform: "desktop" | "mobile";
  clientId: string;
  hostUrl: string;
  fetchImpl?: typeof fetch;
}) {
  const product = installedProduct(clientId);
  const [stores] = useState(() => {
    const databases = new InstanceDatabaseSet();
    bindLocalInstances(databases);
    return { databases, windows: new DesktopWindows() };
  });
  const [authed, setAuthed] = useState(false);
  const [discovery, setDiscovery] = useState<WorkspaceDiscovery | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [offline, setOffline] = useState(false);
  const [selecting, setSelecting] = useState(true);
  const [busy, setBusy] = useState<string | null>(null);
  const [openWindows, setOpenWindows] = useState<OpenWindow[]>([]);
  const [activeWindow, setActiveWindow] = useState<string | null>(null);

  useEffect(() => {
    if (!authed) return;
    let cancelled = false;
    discoverWorkspaces(hostUrl, fetchImpl, clientId)
      .then((result) => {
        if (cancelled) return;
        setDiscovery(result);
      })
      .catch((reason: unknown) => {
        if (cancelled) return;
        if (reason instanceof LaunchApiError && reason.code === "network") setOffline(true);
        setError(reason instanceof Error ? reason.message : "Workspaces could not be loaded.");
      });
    return () => { cancelled = true; };
  }, [authed, hostUrl, fetchImpl, clientId]);

  useEffect(() => {
    if (!discovery || openWindows.length > 0) return;
    const eligible = eligibleInstances(discovery);
    if (eligible.length !== 1 || !eligible[0]) return;
    void choose(eligible[0]);
    // The single eligible workspace is opened once; further selection is explicit.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [discovery]);

  async function choose(instance: WorkspaceInstance) {
    setBusy(instance.instanceId);
    setError(null);
    try {
      const opened = await openWorkspace(hostUrl, fetchImpl, clientId, instance.instanceId);
      const windowId = platform === "mobile" ? "mobile" : `window-${opened.instanceId}`;
      if (platform === "mobile")
        stores.windows.close(windowId);
      stores.windows.open(windowId, opened.instanceId);
      stores.windows.require(windowId, opened.instanceId);
      stores.databases.open({ tenantId: opened.tenantId, applicationCode: opened.applicationCode, instanceId: opened.instanceId });
      stores.databases.setAuthentication(opened.instanceId, "access");
      setOpenWindows((current) => {
        const previous = current.find((item) => item.windowId === windowId);
        const next = current.filter((item) => item.windowId !== windowId);
        return [...next, { windowId, workspace: opened, note: previous?.note ?? "" }];
      });
      setActiveWindow(windowId);
      setSelecting(false);
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "This workspace could not be opened.");
    } finally {
      setBusy(null);
    }
  }

  if (!product.applicationCode) {
    return <section className="entry-card"><h1>Application not registered</h1><p role="alert">This installation is not a registered EAOS application.</p></section>;
  }
  if (!authed) {
    return (
      <div className="entry-frame">
        <AccountDiscovery productName={product.name} hostUrl={hostUrl} clientId={clientId} fetchImpl={fetchImpl} onAuthenticated={() => setAuthed(true)} />
      </div>
    );
  }
  if (offline) return <section className="entry-card"><h1>{product.name}</h1><p role="alert">Network unavailable.</p></section>;
  if (!discovery) return <p className="entry-status" role="status">Finding your workspaces…</p>;

  const visible = platform === "mobile" ? openWindows.filter((item) => item.windowId === activeWindow) : openWindows;
  return (
    <div className="entry-frame entry-wide">
      {error ? <p className="notice error" role="alert">{error}</p> : null}
      {selecting || openWindows.length === 0 ? (
        <InstanceSelector productName={discovery.applicationName || product.name} discovery={discovery} busyInstanceId={busy} onOpen={(instance) => void choose(instance)} />
      ) : null}
      {visible.length > 0 ? (
        <div className={platform === "desktop" ? "window-grid" : "window-grid single"}>
          {visible.map((item) => (
            <article key={item.windowId} className="workspace-card" aria-label={item.workspace.displayName}>
              <div>
                <p className="entry-kicker">{item.workspace.applicationName}</p>
                <h2>{item.workspace.organizationName}</h2>
                <p>{item.workspace.displayName}</p>
                <label className="field">Note for this workspace
                  <input value={item.note} onChange={(event) => {
                    const note = event.target.value;
                    setOpenWindows((current) => current.map((window) => window.windowId === item.windowId ? { ...window, note } : window));
                  }} />
                </label>
              </div>
              {platform === "desktop" ? (
                <Button type="button" variant="outline" onClick={() => { stores.windows.close(item.windowId); setOpenWindows((current) => current.filter((window) => window.windowId !== item.windowId)); }}>Close window</Button>
              ) : null}
            </article>
          ))}
        </div>
      ) : null}
      {!selecting && discovery.organizations.flatMap((organization) => organization.instances).length > 1 ? (
        <Button type="button" variant="outline" onClick={() => setSelecting(true)}>{platform === "mobile" ? "Switch workspace" : "Open another workspace"}</Button>
      ) : null}
    </div>
  );
}
