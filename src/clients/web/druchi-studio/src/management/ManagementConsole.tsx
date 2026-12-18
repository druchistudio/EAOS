import { useEffect, useMemo, useState } from "react";
import type { DetailRow, RuntimeRecord } from "../../../application/src/engines/types.ts";
import { studioHostConfig } from "../platform/eaosHostConfig";
import { ManagementEntityForm, type ManagementFormRequest } from "./ManagementEntityForm";
import { ManagementListView } from "./ManagementListView";
import { managementLists, recordsFor, type ManagementListId } from "./managementLists";

export type ManagementSection = "Plans" | "Entitlements" | "Tenants" | "Instances" | "Databases" | "Provisioning" | "Migrations";

const sectionList: Record<ManagementSection, ManagementListId> = {
  Plans: "plans",
  Entitlements: "entitlements",
  Tenants: "tenants",
  Instances: "instances",
  Databases: "databases",
  Provisioning: "provisioning",
  Migrations: "migrations"
};

export function ManagementConsole({ section }: { section: ManagementSection }) {
  const host = studioHostConfig();
  const listId = sectionList[section];
  const entity = managementLists[listId];
  const [error, setError] = useState<string | null>(host.problem ? "Set VITE_EAOS_HOST_URL to the EAOS host before opening platform management." : null);
  const [phase, setPhase] = useState<"loading" | "ready" | "error">(host.problem ? "error" : "loading");
  const [items, setItems] = useState<Record<string, unknown>[]>([]);
  const [applicationCode, setApplicationCode] = useState("");
  const [notice, setNotice] = useState<string | null>(null);
  const [formRequest, setFormRequest] = useState<ManagementFormRequest | null>(null);
  const records = useMemo(() => recordsFor(listId, items), [listId, items]);

  async function load() {
    if (host.problem) return;
    setError(null);
    setPhase("loading");
    const params = new URLSearchParams();
    if (applicationCode) params.set("applicationCode", applicationCode);
    const path = section === "Plans" || section === "Entitlements" ? `/plans?${params}`
      : section === "Tenants" ? `/tenants?${params}`
      : section === "Instances" || section === "Provisioning" ? `/instances?${params}`
      : section === "Databases" ? "/databases"
      : `/migrations?${params}`;
    const body = await getJson<{ items?: Record<string, unknown>[]; total?: number; pageSize?: number }>(host.baseUrl, path);
    let next = body.items ?? [];
    if (section === "Tenants" && typeof body.total === "number" && body.total > next.length) {
      const size = body.pageSize && body.pageSize > 0 ? body.pageSize : next.length || 25;
      const pages = Math.ceil(body.total / size);
      for (let page = 2; page <= pages; page += 1) {
        const more = await getJson<{ items?: Record<string, unknown>[] }>(host.baseUrl, `/tenants?${params}&page=${page}&pageSize=${size}`);
        next = next.concat(more.items ?? []);
      }
    }
    setItems(next);
    setPhase("ready");
  }

  useEffect(() => { void load().catch((reason: unknown) => { setPhase("error"); setError(reason instanceof Error ? reason.message : "The management API is unavailable."); }); }, [section, applicationCode]);

  async function commitPlan(operation: "create" | "edit", row: DetailRow) {
    const creating = operation === "create";
    const benefits = row.values.benefits.split(",").map((item) => item.trim()).filter((item) => item.length > 0);
    if (benefits.length === 0) benefits.push("Included capabilities");
    const body = {
      id: row.values.id,
      applicationCode: row.values.applicationCode,
      displayName: row.values.displayName,
      description: row.values.description,
      priceAmount: Number(row.values.priceAmount),
      status: row.values.status || "active",
      benefits,
      internalLevel: creating ? Number(row.values.internalLevel) : undefined
    };
    await (creating ? postJson(host.baseUrl, "/plans", body) : send(host.baseUrl, `/plans/${row.values.id}`, { method: "PUT", body: JSON.stringify(body) }));
    setNotice(creating ? "Plan created. Existing subscriptions were not changed." : "Plan revision saved. Existing subscriptions were not rewritten.");
    await load();
  }

  function openRow(action: "view" | "edit", row: RuntimeRecord) {
    setFormRequest({ operation: action, record: row });
  }

  async function runAction(actionId: string, row: RuntimeRecord) {
    if (section === "Tenants" && (actionId === "suspend" || actionId === "activate")) {
      const status = actionId === "suspend" ? "suspended" : "active";
      await postJson(host.baseUrl, `/tenants/${row.id}/status`, { status });
      setNotice(status === "suspended" ? "Tenant suspended. Records and databases were kept." : "Tenant activated. Records and databases were kept.");
      await load();
      return;
    }
    if (section === "Provisioning" && actionId === "retry") {
      if (row.values.provisioningState !== "Failed" && row.values.provisioningState !== "Pending") {
        setError("Retry stays available only when the server marks the attempt as failed or waiting.");
        return;
      }
      await postJson(host.baseUrl, `/instances/${row.id}/provisioning/retry`, {});
      setNotice("Provisioning retry was requested through the existing service.");
      await load();
    }
  }

  return <section>
    <div className="eyebrow">PLATFORM MANAGEMENT</div>
    {error ? <p className="notice error" role="alert">{error}</p> : null}
    {notice ? <p className="notice">{notice}</p> : null}
    <div className="panel">
      <label>Application
        <select value={applicationCode} onChange={(event) => setApplicationCode(event.target.value)}>
          <option value="">All</option>
          <option value="commerce">Commerce</option>
          <option value="academy">Academic</option>
        </select>
      </label>
      <button type="button" onClick={() => void load().catch((reason: unknown) => { setPhase("error"); setError(reason instanceof Error ? reason.message : "The management API is unavailable."); })}>Refresh</button>
    </div>
    <ManagementListView
      entity={entity}
      records={records}
      status={phase}
      error={error}
      preferenceUrl={host.problem ? undefined : `${host.baseUrl}/api/v1/platform/management/lists/${entity.id}/preferences`}
      preferenceHeaders={headers()}
      onOpen={openRow}
      onCreate={entity.list.allowCreate ? () => setFormRequest({ operation: "create", record: null }) : undefined}
      onAction={(actionId, row) => void runAction(actionId, row).catch((reason: unknown) => setError(reason instanceof Error ? reason.message : "The management action was rejected."))}
    />
    <ManagementEntityForm
      key={entity.id}
      entity={entity}
      request={formRequest}
      onClose={() => setFormRequest(null)}
      onCommit={(operation, row) => {
        if (section !== "Plans") return Promise.reject(new Error("This record is read only."));
        return commitPlan(operation, row).catch((reason: unknown) => {
          const message = reason instanceof Error ? reason.message : "The plan was not saved.";
          setError(message);
          throw reason instanceof Error ? reason : new Error(message);
        });
      }}
    />
  </section>;
}

export function RegisteredCatalogue({ kind }: { kind: "plugins" | "applications" }) {
  const host = studioHostConfig();
  const entity = kind === "plugins" ? managementLists.plugins : managementLists.applications;
  const [items, setItems] = useState<Record<string, unknown>[]>([]);
  const [error, setError] = useState<string | null>(host.problem ? "The operational catalogue needs the EAOS host." : null);
  const [phase, setPhase] = useState<"loading" | "ready" | "error">(host.problem ? "error" : "loading");
  const [formRequest, setFormRequest] = useState<ManagementFormRequest | null>(null);
  const records = useMemo(() => recordsFor(kind, items), [kind, items]);
  useEffect(() => {
    if (host.problem) return;
    setPhase("loading");
    void getJson<{ items: Record<string, unknown>[] }>(host.baseUrl, `/${kind}`)
      .then((body) => { setItems(body.items); setPhase("ready"); })
      .catch((reason: unknown) => { setPhase("error"); setError(reason instanceof Error ? reason.message : "The catalogue could not be loaded."); });
  }, [kind, host.baseUrl, host.problem]);
  return <section>
    {error ? <p className="notice error" role="alert">{error}</p> : null}
    <ManagementListView
      entity={entity}
      records={records}
      status={phase}
      error={error}
      preferenceUrl={host.problem ? undefined : `${host.baseUrl}/api/v1/platform/management/lists/${entity.id}/preferences`}
      preferenceHeaders={headers()}
      onOpen={(_action, row) => setFormRequest({ operation: "view", record: row })}
    />
    <ManagementEntityForm
      key={entity.id}
      entity={entity}
      request={formRequest}
      onClose={() => setFormRequest(null)}
      onCommit={() => Promise.reject(new Error("Catalogue records are opened from the authoring workbench."))}
    />
  </section>;
}

function headers(): HeadersInit {
  const token = sessionStorage.getItem("eaos.smp.identity.access");
  return {
    Accept: "application/json",
    "Content-Type": "application/json",
    ...(token ? { Authorization: `Bearer ${token}` } : {})
  };
}

async function getJson<T>(host: string, path: string): Promise<T> {
  return send<T>(host, path, { method: "GET" });
}

async function postJson<T>(host: string, path: string, body: unknown): Promise<T> {
  return send<T>(host, path, { method: "POST", body: JSON.stringify(body) });
}

let smpSessionRedirectStarted = false;

async function send<T>(host: string, path: string, init: RequestInit): Promise<T> {
  const response = await fetch(`${host}/api/v1/platform/management${path}`, { ...init, headers: { ...headers(), ...init.headers } });
  if (response.status === 401) {
    sessionStorage.removeItem("eaos.smp.identity.access");
    sessionStorage.removeItem("eaos.smp.identity.restricted");
    if (!smpSessionRedirectStarted) {
      smpSessionRedirectStarted = true;
      window.location.assign("/");
    }
  }
  const body: unknown = await response.json().catch(() => ({}));
  if (!response.ok) {
    const detail = typeof body === "object" && body !== null && "detail" in body ? String((body as { detail: string }).detail) : "The management request was rejected.";
    throw new Error(detail);
  }
  return body as T;
}
