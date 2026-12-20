import { useEffect, useState } from "react";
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

  useEffect(() => {
    let cancelled = false;
    getJson<LaunchDocument>(hostUrl, `/api/v1/platform/onboarding/instances/${instanceId}?applicationCode=${encodeURIComponent(applicationCode)}`, fetchImpl)
      .then((document) => {
        if (cancelled) return;
        if (document.applicationCode !== applicationCode) {
          setError("This instance belongs to a different application.");
          return;
        }
        setLaunch(document);
      })
      .catch((reason: unknown) => {
        if (!cancelled) setError(reason instanceof Error ? reason.message : "The application could not be launched.");
      });
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl, applicationCode, instanceId]);

  if (error) {
    return (
      <section className="page-heading">
        <h1>Application not ready</h1>
        <p className="notice error" role="alert">{error}</p>
      </section>
    );
  }
  if (launch === null) return <p role="status">Opening the provisioned application…</p>;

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
    </section>
  );
}

async function getJson<T>(hostUrl: string, path: string, fetchImpl?: typeof fetch): Promise<T> {
  return send<T>(hostUrl, path, fetchImpl, { method: "GET" });
}

async function send<T>(hostUrl: string, path: string, fetchImpl: typeof fetch | undefined, init: RequestInit): Promise<T> {
  const response = await (fetchImpl ?? fetch)(`${hostUrl}${path}`, {
    ...init,
    headers: { Accept: "application/json", "Content-Type": "application/json", ...(init.headers ?? {}) }
  });
  const body: unknown = await response.json().catch(() => ({}));
  if (!response.ok) {
    const detail = body && typeof body === "object" && "detail" in body && typeof body.detail === "string" ? body.detail : "The request was rejected.";
    throw new Error(detail);
  }
  return body as T;
}
