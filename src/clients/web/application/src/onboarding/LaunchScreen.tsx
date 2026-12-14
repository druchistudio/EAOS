import { useEffect, useState } from "react";
import { Button } from "@eaos/ui";
import type { TenantApplicationCode } from "../application-context/contracts";
import { Link } from "../router/Router";
import { runtimePath } from "../router/routes";

interface LaunchPlugin {
  pluginId: string;
  name: string;
  state: string;
}

interface LaunchFeature {
  featureId: string;
  name: string;
  entitled: boolean;
  upgradePlanName: string | null;
}

interface LaunchDocument {
  instanceId: string;
  applicationCode: TenantApplicationCode;
  applicationName: string;
  planName: string;
  status: string;
  databaseKey: string;
  plugins: LaunchPlugin[];
  features: LaunchFeature[];
}

interface PluginRecord {
  id: string;
  title: string;
  amount: number | null;
  kind: string;
}

export function LaunchScreen({
  hostUrl,
  fetchImpl,
  applicationCode,
  instanceId
}: {
  hostUrl: string;
  fetchImpl?: typeof fetch;
  applicationCode: TenantApplicationCode;
  instanceId: string;
}) {
  const [launch, setLaunch] = useState<LaunchDocument | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [records, setRecords] = useState<PluginRecord[]>([]);
  const [title, setTitle] = useState("");
  const [amount, setAmount] = useState("");
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    getJson<LaunchDocument>(hostUrl, `/api/v1/platform/onboarding/instances/${instanceId}?applicationCode=${encodeURIComponent(applicationCode)}`, fetchImpl)
      .then(async (document) => {
        if (cancelled) return;
        if (document.applicationCode !== applicationCode) {
          setError("This instance belongs to a different application.");
          return;
        }
        setLaunch(document);
        if (document.plugins.some((plugin) => plugin.pluginId === "accounts" && plugin.state === "active")) {
          const listed = await getJson<{ items: PluginRecord[] }>(
            hostUrl,
            `/api/v1/platform/onboarding/instances/${instanceId}/plugins/accounts/records?applicationCode=${encodeURIComponent(applicationCode)}`,
            fetchImpl
          );
          if (!cancelled) setRecords(listed.items);
        }
      })
      .catch((reason: unknown) => {
        if (!cancelled) setError(reason instanceof Error ? reason.message : "The application could not be launched.");
      });
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl, applicationCode, instanceId]);

  async function postEntry() {
    setMessage(null);
    try {
      const created = await postJson<PluginRecord>(
        hostUrl,
        `/api/v1/platform/onboarding/instances/${instanceId}/plugins/accounts/records?applicationCode=${encodeURIComponent(applicationCode)}`,
        fetchImpl,
        { kind: "ledger-entry", title, amount: Number(amount) }
      );
      setRecords((current) => [...current, created]);
      setTitle("");
      setAmount("");
    } catch (reason) {
      setMessage(reason instanceof Error ? reason.message : "The account entry was not saved.");
    }
  }

  if (error) {
    return (
      <section className="page-heading">
        <h1>Application not ready</h1>
        <p className="notice error" role="alert">{error}</p>
      </section>
    );
  }
  if (launch === null) return <p role="status">Opening the provisioned application…</p>;

  const accounts = launch.plugins.find((plugin) => plugin.pluginId === "accounts");
  return (
    <section className="page-heading">
      <h1>{launch.applicationName}</h1>
      <p>{launch.planName} is {launch.status}.</p>
      <ul aria-label="Active plugins">
        {launch.plugins.map((plugin) => (
          <li key={plugin.pluginId}>{plugin.name}: {plugin.state}</li>
        ))}
      </ul>
      <ul aria-label="Plan features">
        {launch.features.map((feature) => (
          <li key={feature.featureId}>
            {feature.name}: {feature.entitled ? "included" : feature.upgradePlanName ? `included with ${feature.upgradePlanName}` : "not active"}
          </li>
        ))}
      </ul>
      <div className="actions">
        <Link className="text-link" to={runtimePath(launch.applicationCode, instanceId)}>Open application</Link>
      </div>
      {accounts?.state === "active" ? (
        <form className="panel" onSubmit={(event) => { event.preventDefault(); void postEntry(); }}>
          <h2>Accounts</h2>
          <p>Entries stay in this application instance.</p>
          <label className="field">Entry title
            <input value={title} onChange={(event) => setTitle(event.target.value)} />
          </label>
          <label className="field">Amount
            <input value={amount} onChange={(event) => setAmount(event.target.value)} />
          </label>
          <div className="actions">
            <Button type="submit" disabled={title.trim().length === 0 || Number(amount) <= 0}>Post account entry</Button>
          </div>
          {message ? <p className="notice error" role="alert">{message}</p> : null}
          <ul aria-label="Account entries">
            {records.map((record) => <li key={record.id}>{record.title}{record.amount === null ? "" : `: ${record.amount.toFixed(2)}`}</li>)}
          </ul>
        </form>
      ) : null}
    </section>
  );
}

async function getJson<T>(hostUrl: string, path: string, fetchImpl?: typeof fetch): Promise<T> {
  return send<T>(hostUrl, path, fetchImpl, { method: "GET" });
}

async function postJson<T>(hostUrl: string, path: string, fetchImpl: typeof fetch | undefined, body: unknown): Promise<T> {
  return send<T>(hostUrl, path, fetchImpl, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body)
  });
}

async function send<T>(hostUrl: string, path: string, fetchImpl: typeof fetch | undefined, init: RequestInit): Promise<T> {
  const response = await (fetchImpl ?? fetch)(`${hostUrl.replace(/\/$/, "")}${path}`, {
    ...init,
    headers: { Accept: "application/json", ...init.headers }
  });
  const body: unknown = await response.json();
  if (!response.ok) {
    const detail = typeof body === "object" && body !== null && "detail" in body ? String(body.detail) : "Request failed";
    throw new Error(detail);
  }
  return body as T;
}
