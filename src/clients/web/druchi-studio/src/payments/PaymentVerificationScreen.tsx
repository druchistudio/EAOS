import { useEffect, useMemo, useState } from "react";
import { studioHostConfig } from "../platform/eaosHostConfig";
import { ManagementListView } from "../management/ManagementListView";
import { managementLists, paymentRecords } from "../management/managementLists";

const actor = "eaos-admin";

interface PaymentListItem {
  paymentId: string;
  invoiceNumber: string;
  tenantName: string;
  applicationCode: string;
  instanceId: string | null;
  planName: string;
  methodName: string;
  amount: number;
  currencyCode?: string;
  submittedAtUtc: string;
  state: string;
  statusLabel: string;
}

interface PaymentDetail {
  paymentId: string;
  invoiceNumber: string;
  tenantName: string;
  applicationCode: string;
  instanceId: string | null;
  planName: string;
  state: string;
  statusLabel: string;
  expectedAmount: number;
  submittedAmount: number;
  currencyCode: string;
  methodName: string;
  reference: string | null;
  paymentDate: string;
  notes: string | null;
  hasProof: boolean;
  customerMessage: string | null;
  provisioned: boolean;
  lines: { description: string; amount: number }[];
  submissions: { methodName: string; reference: string | null; paymentDate: string; amount: number; notes: string | null; submittedAtUtc: string }[];
  audits: { actorId: string; previousState: string; newState: string; reason: string; atUtc: string }[];
}

interface MethodItem {
  id: string;
  name: string;
  instructions: string;
}

export function PaymentVerificationScreen() {
  const host = studioHostConfig();
  const [items, setItems] = useState<PaymentListItem[]>([]);
  const [detail, setDetail] = useState<PaymentDetail | null>(null);
  const [methods, setMethods] = useState<MethodItem[]>([]);
  const [status, setStatus] = useState("All");
  const [applicationCode, setApplicationCode] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [search, setSearch] = useState("");
  const [note, setNote] = useState("");
  const [confirmed, setConfirmed] = useState(false);
  const [instructions, setInstructions] = useState("");
  const [methodId, setMethodId] = useState("bank-transfer");
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [listPhase, setListPhase] = useState<"loading" | "ready" | "error">(host.problem ? "error" : "loading");
  const records = useMemo(() => paymentRecords(items as unknown as Record<string, unknown>[]), [items]);

  async function load() {
    if (host.problem) return;
    setListPhase("loading");
    const params = new URLSearchParams();
    if (status) params.set("status", status);
    if (applicationCode) params.set("applicationCode", applicationCode);
    if (from) params.set("from", from);
    if (to) params.set("to", to);
    if (search.trim()) params.set("search", search.trim());
    const body = await getJson<{ items: PaymentListItem[] }>(host.baseUrl, `/api/v1/platform/payments?${params.toString()}`);
    setItems(body.items);
    const methodBody = await getJson<{ items: MethodItem[] }>(host.baseUrl, "/api/v1/platform/payments/methods");
    setMethods(methodBody.items);
    const selected = methodBody.items.find((item) => item.id === methodId) ?? methodBody.items[0];
    if (selected) setInstructions(selected.instructions);
    setListPhase("ready");
  }

  useEffect(() => {
    void load().catch((error: unknown) => { setListPhase("error"); setMessage(error instanceof Error ? error.message : "Payments could not be loaded."); });
  }, [host.baseUrl, host.problem]);

  async function open(paymentId: string) {
    setMessage(null);
    setConfirmed(false);
    setNote("");
    const next = await getJson<PaymentDetail>(host.baseUrl, `/api/v1/platform/payments/${paymentId}`);
    setDetail(next);
  }

  async function act(action: "verify" | "reject" | "resubmission") {
    if (!detail) return;
    setBusy(true);
    setMessage(null);
    try {
      await postJson(host.baseUrl, `/api/v1/platform/payments/${detail.paymentId}/${action}`, { note });
      await open(detail.paymentId);
      await load();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "The payment action failed.");
    } finally {
      setBusy(false);
    }
  }

  async function saveInstructions() {
    setBusy(true);
    setMessage(null);
    try {
      await send(host.baseUrl, `/api/v1/platform/payments/methods/${methodId}`, { method: "PUT", body: JSON.stringify({ instructions, enabled: true }) });
      setMessage("Payment instructions saved.");
      await load();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Instructions could not be saved.");
    } finally {
      setBusy(false);
    }
  }

  if (host.problem)
    return <section className="page-heading"><h1>Payment verification</h1><p>Set VITE_EAOS_HOST_URL to the EAOS host before verifying payments.</p></section>;

  return (
    <section className="page-heading">
      <div className="eyebrow">SAAS MANAGEMENT</div>
      <h1>Payment verification</h1>
      <p>Review offline payments. Approval settles the invoice and starts application provisioning.</p>
      {message ? <p className="screen-notice error" role="alert">{message}</p> : null}
      <div className="panel">
        <div className="models-toolbar">
          <label>Search
            <input value={search} onChange={(event) => setSearch(event.target.value)} />
          </label>
          <label>Status
            <select value={status} onChange={(event) => setStatus(event.target.value)}>
              <option value="All">All</option>
              <option value="UnderVerification">Verification in Progress</option>
              <option value="Verified">Payment Verified</option>
              <option value="Rejected">Payment Rejected</option>
              <option value="ResubmissionRequired">Resubmission Required</option>
            </select>
          </label>
          <label>Application
            <select value={applicationCode} onChange={(event) => setApplicationCode(event.target.value)}>
              <option value="">All</option>
              <option value="commerce">DruChi Commerce</option>
              <option value="academy">DruChi Academy</option>
            </select>
          </label>
          <label>From
            <input type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
          </label>
          <label>To
            <input type="date" value={to} onChange={(event) => setTo(event.target.value)} />
          </label>
          <button type="button" className="primary" onClick={() => void load().catch((error: unknown) => { setListPhase("error"); setMessage(error instanceof Error ? error.message : "Payments could not be loaded."); })}>Apply filters</button>
        </div>
        <ManagementListView
          entity={managementLists.payments}
          records={records}
          status={listPhase}
          error={listPhase === "error" ? message : null}
          heading={false}
          preferenceUrl={host.problem ? undefined : `${host.baseUrl}/api/v1/platform/management/lists/smp.payments/preferences`}
          preferenceHeaders={headers()}
          onOpen={(_action, row) => void open(row.id)}
        />
      </div>

      {detail ? (
        <div className="panel detail-panel">
          <h2>{detail.statusLabel}</h2>
          <dl className="detail-grid">
            <div><dt>Tenant</dt><dd>{detail.tenantName}</dd></div>
            <div><dt>Application</dt><dd>{detail.applicationCode}</dd></div>
            <div><dt>Instance</dt><dd>{detail.instanceId ?? "Not provisioned"}</dd></div>
            <div><dt>Plan</dt><dd>{detail.planName}</dd></div>
            <div><dt>Invoice</dt><dd>{detail.invoiceNumber}</dd></div>
            <div><dt>Expected amount</dt><dd>{detail.currencyCode} {detail.expectedAmount.toFixed(2)}</dd></div>
            <div><dt>Submitted amount</dt><dd>{detail.currencyCode} {detail.submittedAmount.toFixed(2)}</dd></div>
            <div><dt>Method</dt><dd>{detail.methodName}</dd></div>
            <div><dt>Reference</dt><dd>{detail.reference ?? "None"}</dd></div>
            <div><dt>Payment date</dt><dd>{detail.paymentDate}</dd></div>
          </dl>
          <h3>Invoice lines</h3>
          <ul>{detail.lines.map((line) => <li key={line.description}>{line.description}: {detail.currencyCode} {line.amount.toFixed(2)}</li>)}</ul>
          <p>Customer notes: {detail.notes ?? "None"}</p>
          {detail.customerMessage ? <p>Last message to the customer: {detail.customerMessage}</p> : null}
          {detail.hasProof ? <p><button type="button" onClick={() => void openProof(host.baseUrl, detail.paymentId)}>Open payment proof</button></p> : <p>No payment proof was attached.</p>}
          <h3>Submission history</h3>
          <ul>{detail.submissions.map((item) => <li key={item.submittedAtUtc}>{item.submittedAtUtc.slice(0, 10)} · {item.methodName} · {item.reference ?? "No reference"} · {item.amount.toFixed(2)}</li>)}</ul>
          <h3>Verification history</h3>
          <ul>{detail.audits.map((item) => <li key={item.atUtc + item.newState}>{item.atUtc.slice(0, 19)} · {item.actorId} · {item.previousState} to {item.newState} · {item.reason}</li>)}</ul>
          {detail.state === "UnderVerification" ? (
            <form onSubmit={(event) => event.preventDefault()}>
              <label>Verification note
                <textarea value={note} onChange={(event) => setNote(event.target.value)} />
              </label>
              <label className="check-row">
                <input type="checkbox" checked={confirmed} onChange={(event) => setConfirmed(event.target.checked)} />
                I confirm this decision matches the invoice.
              </label>
              <div className="modal-actions">
                <button type="button" className="primary" disabled={busy || !confirmed || note.trim().length < 3} onClick={() => void act("verify")}>Verify and approve payment</button>
                <button type="button" disabled={busy || note.trim().length < 3} onClick={() => void act("reject")}>Reject payment</button>
                <button type="button" disabled={busy || note.trim().length < 3} onClick={() => void act("resubmission")}>Request resubmission</button>
              </div>
            </form>
          ) : null}
          {detail.provisioned ? <p>Provisioning completed. The application can be launched.</p> : null}
        </div>
      ) : null}

      <div className="panel">
        <h2>Payment instructions</h2>
        <label>Method
          <select value={methodId} onChange={(event) => {
            const next = event.target.value;
            setMethodId(next);
            setInstructions(methods.find((item) => item.id === next)?.instructions ?? "");
          }}>
            {methods.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select>
        </label>
        <label>Instructions shown to the customer
          <textarea value={instructions} onChange={(event) => setInstructions(event.target.value)} />
        </label>
        <button type="button" className="primary" disabled={busy} onClick={() => void saveInstructions()}>Save instructions</button>
      </div>
    </section>
  );
}

async function openProof(host: string, paymentId: string) {
  const response = await fetch(`${host}/api/v1/platform/payments/${paymentId}/proof`, { headers: headers() });
  if (!response.ok) throw new Error("Payment proof could not be opened.");
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  window.open(url, "_blank", "noopener");
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
}

function headers(): HeadersInit {
  return {
    Accept: "application/json",
    "X-EAOS-Platform-Actor": actor,
    "X-EAOS-Platform-Permission": "payment-verification"
  };
}

async function getJson<T>(host: string, path: string): Promise<T> {
  return send<T>(host, path, { method: "GET" });
}

async function postJson<T>(host: string, path: string, body: unknown): Promise<T> {
  return send<T>(host, path, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
}

async function send<T>(host: string, path: string, init: RequestInit): Promise<T> {
  const response = await fetch(`${host}${path}`, { ...init, headers: { ...headers(), ...init.headers } });
  if (response.status === 204) return undefined as T;
  const body: unknown = await response.json();
  if (!response.ok) {
    const detail = typeof body === "object" && body !== null && "detail" in body ? String((body as { detail: string }).detail) : "Request failed";
    throw new Error(detail);
  }
  return body as T;
}
