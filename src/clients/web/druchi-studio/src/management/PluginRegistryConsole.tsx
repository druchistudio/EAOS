import { useCallback, useEffect, useState } from "react";
import { studioHostConfig } from "../platform/eaosHostConfig";
import { smpAccessToken } from "../auth/SmpSignIn";

type Release = { releaseId: string; pluginId: string; pluginName: string; publisherId: string; version: string; packageSha256: string; status: "Draft" | "Published" | "Deprecated" | "Revoked" };
type Publisher = { publisherId: string; displayName: string; status: "Active" | "Suspended" };
type PublisherKey = { publisherId: string; keyId: string; algorithm: string; authorizedPluginIds: string[]; status: string };

export function PluginRegistryConsole() {
  const host = studioHostConfig();
  const [releases, setReleases] = useState<Release[]>([]);
  const [publisherId, setPublisherId] = useState("");
  const [publisher, setPublisher] = useState<Publisher | null>(null);
  const [keys, setKeys] = useState<PublisherKey[]>([]);
  const [displayName, setDisplayName] = useState("");
  const [keyId, setKeyId] = useState("");
  const [algorithm, setAlgorithm] = useState("ECDSA-P256-SHA256");
  const [publicKeyPem, setPublicKeyPem] = useState("");
  const [pluginIds, setPluginIds] = useState("");
  const [packageFile, setPackageFile] = useState<File | null>(null);
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(host.problem ? "Set VITE_EAOS_HOST_URL before using the plugin registry." : null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const request = useCallback(async <T,>(path: string, init: RequestInit = {}): Promise<T> => {
    if (host.problem) throw new Error("EAOS Host URL is not configured.");
    const token = smpAccessToken();
    if (!token) throw new Error("Your SMP session has expired. Sign in again.");
    const headers = new Headers(init.headers);
    headers.set("Accept", "application/json");
    headers.set("Authorization", "Bearer " + token);
    if (init.body && !(init.body instanceof Blob) && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
    const response = await fetch(host.baseUrl + "/api/v1/platform/registry" + path, { ...init, headers });
    if (response.status === 401) {
      sessionStorage.removeItem("eaos.smp.identity.access");
      window.location.assign("/");
    }
    if (!response.ok) {
      const payload = await response.json().catch(() => ({})) as { detail?: string; title?: string; code?: string };
      const message = payload.detail ?? payload.title ?? payload.code;
      throw new Error(message ? `${message} (HTTP ${response.status})` : `The plugin registry request was rejected. (HTTP ${response.status})`);
    }
    if (response.status === 204) return undefined as T;
    return await response.json() as T;
  }, [host.baseUrl, host.problem]);

  const loadReleases = useCallback(async () => {
    const body = await request<{ items: Release[] }>("/releases");
    setReleases(body.items);
  }, [request]);

  const loadPublisher = useCallback(async () => {
    if (!publisherId.trim()) return;
    const id = encodeURIComponent(publisherId.trim());
    const [record, keyResponse] = await Promise.all([
      request<Publisher>("/publishers/" + id),
      request<{ items: PublisherKey[] }>("/publishers/" + id + "/keys")
    ]);
    setPublisher(record); setKeys(keyResponse.items);
  }, [publisherId, request]);

  useEffect(() => {
    if (!host.problem) void loadReleases().catch((reason: unknown) => setError(reason instanceof Error ? reason.message : "Registry could not be loaded."));
  }, [host.problem, loadReleases]);

  async function run(action: () => Promise<void>, success: string) {
    setBusy(true); setError(null); setNotice(null);
    try { await action(); setNotice(success); }
    catch (reason) { setError(reason instanceof Error ? reason.message : "The registry operation failed."); }
    finally { setBusy(false); }
  }

  async function registerPublisher() {
    await run(async () => {
      const created = await request<Publisher>("/publishers", { method: "POST", body: JSON.stringify({ publisherId: publisherId.trim(), displayName: displayName.trim() }) });
      setPublisher(created); await loadReleases();
    }, "Publisher registered.");
  }

  async function enrollKey() {
    await run(async () => {
      await request("/publishers/" + encodeURIComponent(publisherId.trim()) + "/keys", {
        method: "POST", body: JSON.stringify({ keyId: keyId.trim(), algorithm, publicKeyPem, authorizedPluginIds: pluginIds.split(",").map(x => x.trim()).filter(Boolean) })
      });
      setPublicKeyPem(""); await loadPublisher();
    }, "Publisher public key enrolled.");
  }

  async function setPublisherStatus(status: "Active" | "Suspended") {
    await run(async () => {
      await request("/publishers/" + encodeURIComponent(publisherId.trim()) + "/status", {
        method: "PUT", body: JSON.stringify({ status, reason: reason || "Changed by SMP administrator" })
      });
      await loadPublisher();
    }, "Publisher status updated.");
  }

  async function revokeKey(key: PublisherKey) {
    await run(async () => {
      await request("/publishers/" + encodeURIComponent(key.publisherId) + "/keys/" + encodeURIComponent(key.keyId) + "/revoke", {
        method: "POST", body: JSON.stringify({ algorithm: key.algorithm, reason: reason || "Revoked by SMP administrator" })
      });
      await loadPublisher();
    }, "Publisher key revoked.");
  }

  async function uploadPackage() {
    if (!packageFile) return;
    await run(async () => {
      await request("/packages", { method: "POST", body: packageFile, headers: { "Content-Type": "application/vnd.eaos.plugin-package" } });
      setPackageFile(null); await loadReleases();
    }, "Package validated and accepted as Draft.");
  }

  async function changeRelease(release: Release, action: "publish" | "deprecate" | "revoke") {
    await run(async () => {
      await request("/releases/" + release.releaseId + "/" + action, { method: "POST", body: JSON.stringify({ reason: reason || action + " by SMP administrator" }) });
      await loadReleases();
    }, "Release " + action + " action completed.");
  }

  async function download(release: Release) {
    await run(async () => {
      const token = smpAccessToken();
      const response = await fetch(host.baseUrl + "/api/v1/platform/registry/releases/" + release.releaseId + "/download", { headers: { Authorization: "Bearer " + token } });
      if (!response.ok) throw new Error("Release download was rejected.");
      const url = URL.createObjectURL(await response.blob());
      const anchor = document.createElement("a");
      anchor.href = url; anchor.download = release.pluginId + "-" + release.version + ".eaospkg"; anchor.click();
      URL.revokeObjectURL(url);
    }, "Release download started.");
  }

  return <section>
    <div className="page-heading"><div><div className="eyebrow">PLATFORM SECURITY</div><h1>Plugin Package Registry</h1><p>Manage publisher trust, validate signed packages and control release publication.</p></div>
      <button type="button" disabled={busy} onClick={() => void run(loadReleases, "Registry refreshed.")}>Refresh</button>
    </div>
    {error && <p className="notice error" role="alert">{error}</p>}
    {notice && <p className="notice" role="status">{notice}</p>}
    <div className="panel">
      <div className="panel-head"><div><h2>Publisher trust</h2><p>Register publishers and manage enrolled public keys.</p></div></div>
      <div className="registry-form-grid">
        <label>Publisher ID<input value={publisherId} onChange={e => setPublisherId(e.target.value)} placeholder="publisher-id" /></label>
        <label>Display name<input value={displayName} onChange={e => setDisplayName(e.target.value)} placeholder="Publisher name" /></label>
        <button type="button" disabled={busy || !publisherId.trim() || !displayName.trim()} onClick={() => void registerPublisher()}>Register publisher</button>
        <button type="button" disabled={busy || !publisherId.trim()} onClick={() => void run(loadPublisher, "Publisher loaded.")}>Load publisher</button>
      </div>
      {publisher && <div className="registry-detail"><strong>{publisher.displayName}</strong><span>{publisher.publisherId}</span><span className="scope-pill">{publisher.status}</span>
        <label>Reason<input value={reason} onChange={e => setReason(e.target.value)} placeholder="Reason for trust-state change" /></label>
        {publisher.status === "Active" ? <button type="button" disabled={busy} onClick={() => void setPublisherStatus("Suspended")}>Suspend publisher</button> : <button type="button" disabled={busy} onClick={() => void setPublisherStatus("Active")}>Reactivate publisher</button>}
      </div>}
      <h3>Enroll public key</h3>
      <div className="registry-form-grid">
        <label>Key ID<input value={keyId} onChange={e => setKeyId(e.target.value)} placeholder="publisher-key-2026-01" /></label>
        <label>Algorithm<select value={algorithm} onChange={e => setAlgorithm(e.target.value)}><option>ECDSA-P256-SHA256</option><option>Ed25519</option><option>RSA-PSS-SHA256</option></select></label>
        <label>Authorized plugin IDs<input value={pluginIds} onChange={e => setPluginIds(e.target.value)} placeholder="product-catalogue, route-sales" /></label>
        <label>Public key PEM<textarea rows={5} value={publicKeyPem} onChange={e => setPublicKeyPem(e.target.value)} placeholder="-----BEGIN PUBLIC KEY-----" /></label>
        <button type="button" disabled={busy || !publisherId.trim() || !keyId.trim() || !publicKeyPem.trim() || !pluginIds.trim()} onClick={() => void enrollKey()}>Enroll key</button>
      </div>
      {keys.length > 0 && <div className="registry-table-wrap"><table><thead><tr><th>Key ID</th><th>Algorithm</th><th>Plugin scope</th><th>Status</th><th>Action</th></tr></thead><tbody>
        {keys.map(key => <tr key={key.keyId + key.algorithm}><td>{key.keyId}</td><td>{key.algorithm}</td><td>{key.authorizedPluginIds.join(", ")}</td><td>{key.status}</td><td>{key.status === "Active" && <button type="button" disabled={busy} onClick={() => void revokeKey(key)}>Revoke</button>}</td></tr>)}
      </tbody></table></div>}
    </div>
    <div className="panel">
      <div className="panel-head"><div><h2>Package intake</h2><p>Only validated packages are accepted. New releases start in Draft state.</p></div></div>
      <label>Signed .eaospkg file<input type="file" accept=".eaospkg,application/vnd.eaos.plugin-package" onChange={e => setPackageFile(e.target.files?.[0] ?? null)} /></label>
      <button type="button" disabled={busy || !packageFile} onClick={() => void uploadPackage()}>Validate and submit package</button>
      <small>Maximum package size: 256 MiB. Signatures are checked against enrolled publisher keys.</small>
    </div>
    <div className="panel">
      <div className="panel-head"><div><h2>Plugin releases</h2><p>Publish, deprecate, revoke and download accepted releases.</p></div></div>
      <div className="registry-table-wrap"><table><thead><tr><th>Plugin</th><th>Version</th><th>Publisher</th><th>SHA-256</th><th>Status</th><th>Actions</th></tr></thead><tbody>
        {releases.map(release => <tr key={release.releaseId}><td><strong>{release.pluginName}</strong><small>{release.pluginId}</small></td><td>{release.version}</td><td>{release.publisherId}</td><td><code>{release.packageSha256.slice(0, 16)}…</code></td><td>{release.status}</td><td className="registry-actions">
          {release.status === "Draft" && <button type="button" disabled={busy} onClick={() => void changeRelease(release, "publish")}>Publish</button>}
          {release.status === "Published" && <button type="button" disabled={busy} onClick={() => void changeRelease(release, "deprecate")}>Deprecate</button>}
          {(release.status === "Published" || release.status === "Deprecated") && <button type="button" disabled={busy} onClick={() => void download(release)}>Download</button>}
          {release.status !== "Revoked" && <button type="button" disabled={busy} onClick={() => void changeRelease(release, "revoke")}>Revoke</button>}
        </td></tr>)}
      </tbody></table>{releases.length === 0 && <p className="empty">No plugin releases have been registered.</p>}</div>
    </div>
  </section>;
}
