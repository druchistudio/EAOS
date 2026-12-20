import { useCallback, useEffect, useState } from "react";
import { studioHostConfig } from "../platform/eaosHostConfig";
import { smpAccessToken } from "../auth/SmpSignIn";

type Instance = { id: string; applicationCode: string; tenantName: string; status: string; provisioningState: string };
type InstanceDetail = { summary: Instance; plugins: { id: string; name: string; version: string; selected: boolean; installed: boolean; active: boolean }[] };
type Release = { releaseId: string; pluginId: string; pluginName: string; version: string; publisherId: string; status: string; packageSha256: string };
type Installation = { installationId: string; registryReleaseId: string; pluginId: string; pluginVersion: string; applicationInstanceId: string; applicationCode: string; packageSha256: string; status: "Staged" | "Installed" | "Active" | "Deactivated" | "Failed" | "Revoked"; failureCode?: string | null; failureDetail?: string | null };

export function PluginInstallationConsole() {
  const host = studioHostConfig();
  const [instances, setInstances] = useState<Instance[]>([]);
  const [instanceId, setInstanceId] = useState("");
  const [detail, setDetail] = useState<InstanceDetail | null>(null);
  const [releases, setReleases] = useState<Release[]>([]);
  const [installations, setInstallations] = useState<Installation[]>([]);
  const [releaseId, setReleaseId] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(host.problem ? "Set VITE_EAOS_HOST_URL before using plugin installation management." : null);
  const [notice, setNotice] = useState<string | null>(null);

  const request = useCallback(async <T,>(path: string, init: RequestInit = {}): Promise<T> => {
    if (host.problem) throw new Error("EAOS Host URL is not configured.");
    const token = smpAccessToken();
    if (!token) throw new Error("Your SMP session has expired. Sign in again.");
    const headers = new Headers(init.headers);
    headers.set("Accept", "application/json");
    headers.set("Authorization", "Bearer " + token);
    if (init.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
    const response = await fetch(host.baseUrl + path, { ...init, headers });
    if (response.status === 401) {
      sessionStorage.removeItem("eaos.smp.identity.access");
      window.location.assign("/");
    }
    if (!response.ok) {
      const payload = await response.json().catch(() => ({})) as { detail?: string; title?: string; code?: string };
      const message = payload.detail ?? payload.title ?? payload.code;
      throw new Error(message ? `${message} (HTTP ${response.status})` : `The plugin installation request was rejected. (HTTP ${response.status})`);
    }
    return response.status === 204 ? undefined as T : await response.json() as T;
  }, [host.baseUrl, host.problem]);

  const loadInstances = useCallback(async () => {
    const body = await request<{ items: Instance[] }>("/api/v1/platform/management/instances");
    const ready = body.items.filter(x => x.status === "ready" && x.provisioningState === "Completed");
    setInstances(ready);
    if (!instanceId && ready.length > 0) setInstanceId(ready[0].id);
  }, [instanceId, request]);

  const loadReleases = useCallback(async () => {
    const body = await request<{ items: Release[] }>("/api/v1/platform/registry/releases");
    setReleases(body.items.filter(x => x.status === "Published"));
  }, [request]);

  const loadSelectedInstance = useCallback(async () => {
    if (!instanceId) { setDetail(null); setInstallations([]); return; }
    const [nextDetail, records] = await Promise.all([
      request<InstanceDetail>("/api/v1/platform/management/instances/" + encodeURIComponent(instanceId)),
      request<{ items: Installation[] }>("/api/v1/platform/installation/records?instanceId=" + encodeURIComponent(instanceId))
    ]);
    setDetail(nextDetail);
    setInstallations(records.items);
  }, [instanceId, request]);

  useEffect(() => {
    if (host.problem) return;
    void Promise.all([loadInstances(), loadReleases()]).catch(reason => setError(reason instanceof Error ? reason.message : "Installation data could not be loaded."));
  }, [host.problem, loadInstances, loadReleases]);

  useEffect(() => {
    if (!instanceId) return;
    void loadSelectedInstance().catch(reason => setError(reason instanceof Error ? reason.message : "Application instance could not be loaded."));
  }, [instanceId, loadSelectedInstance]);

  async function run(action: () => Promise<void>, success: string) {
    setBusy(true); setError(null); setNotice(null);
    try { await action(); setNotice(success); }
    catch (reason) { setError(reason instanceof Error ? reason.message : "Plugin installation operation failed."); }
    finally { setBusy(false); }
  }

  async function stage() {
    const instance = instances.find(x => x.id === instanceId);
    if (!instance || !releaseId) return;
    await run(async () => {
      await request("/api/v1/platform/installation/releases/" + releaseId + "/stage", {
        method: "POST",
        body: JSON.stringify({ applicationInstanceId: instance.id, applicationCode: instance.applicationCode })
      });
      await loadSelectedInstance();
    }, "Plugin package staged after registry and composition verification.");
  }

  async function transition(item: Installation, action: "install" | "activate" | "deactivate") {
    await run(async () => {
      await request("/api/v1/platform/installation/records/" + item.installationId + "/" + action, { method: "POST" });
      await loadSelectedInstance();
    }, "Plugin " + action + " operation completed.");
  }

  const selectedRelease = releases.find(x => x.releaseId === releaseId);
  const selectedPlugin = selectedRelease && detail?.plugins.find(x => x.id === selectedRelease.pluginId);
  return <section>
    <div className="page-heading"><div><div className="eyebrow">PLATFORM OPERATIONS</div><h1>Plugin Installation</h1><p>Stage published releases and manage trusted runtime activation for explicitly configured application instances.</p></div>
      <button type="button" disabled={busy} onClick={() => void run(async () => { await Promise.all([loadInstances(), loadReleases()]); await loadSelectedInstance(); }, "Installation data refreshed.")}>Refresh</button>
    </div>
    {error && <p className="notice error" role="alert">{error}</p>}
    {notice && <p className="notice" role="status">{notice}</p>}
    <div className="panel">
      <div className="panel-head"><div><h2>Target application instance</h2><p>Only ready application instances can receive an installation operation.</p></div></div>
      <label>Application instance<select value={instanceId} onChange={e => setInstanceId(e.target.value)}>
        <option value="">Select an application instance</option>
        {instances.map(item => <option key={item.id} value={item.id}>{item.tenantName} · {item.applicationCode} · {item.id}</option>)}
      </select></label>
      {detail && <div className="registry-detail"><strong>{detail.summary.applicationCode}</strong><span>{detail.summary.id}</span><span className="scope-pill">{detail.summary.status} / {detail.summary.provisioningState}</span></div>}
    </div>
    <div className="panel">
      <div className="panel-head"><div><h2>Stage a published release</h2><p>The release must match an already-selected plugin in this instance's Application Plugin Setup.</p></div></div>
      <label>Published plugin release<select value={releaseId} onChange={e => setReleaseId(e.target.value)}>
        <option value="">Select a published release</option>
        {releases.map(item => <option key={item.releaseId} value={item.releaseId}>{item.pluginName} · {item.version} · {item.pluginId}</option>)}
      </select></label>
      {selectedRelease && <p className="registry-hint">Publisher: {selectedRelease.publisherId} · SHA-256: <code>{selectedRelease.packageSha256.slice(0, 20)}…</code></p>}
      {selectedPlugin && <p className="registry-hint">Plugin Setup: {selectedPlugin.selected ? "Selected" : "Not selected"} · Host runtime: {selectedPlugin.active ? "Active" : selectedPlugin.installed ? "Installed" : "Not installed"}</p>}
      <button type="button" disabled={busy || !instanceId || !releaseId} onClick={() => void stage()}>Verify and stage release</button>
    </div>
    <div className="panel">
      <div className="panel-head"><div><h2>Installation records</h2><p>Migration and activation are separate operations. Package content is never loaded dynamically.</p></div></div>
      <div className="registry-table-wrap"><table><thead><tr><th>Plugin</th><th>Version</th><th>Release</th><th>Status</th><th>Actions</th></tr></thead><tbody>
        {installations.map(item => <tr key={item.installationId}>
          <td><strong>{item.pluginId}</strong><small>{item.applicationCode}</small></td><td>{item.pluginVersion}</td>
          <td><code>{item.packageSha256.slice(0, 14)}…</code></td><td>{item.status}{item.failureCode ? <small>{item.failureCode}</small> : null}</td>
          <td className="registry-actions">
            {item.status === "Staged" && <button type="button" disabled={busy} onClick={() => void transition(item, "install")}>Install</button>}
            {(item.status === "Installed" || item.status === "Deactivated") && <button type="button" disabled={busy} onClick={() => void transition(item, "activate")}>Activate</button>}
            {item.status === "Active" && <button type="button" disabled={busy} onClick={() => void transition(item, "deactivate")}>Deactivate</button>}
          </td>
        </tr>)}
      </tbody></table>{installations.length === 0 && <p className="empty">No plugin installation records for this application instance.</p>}</div>
    </div>
  </section>;
}
