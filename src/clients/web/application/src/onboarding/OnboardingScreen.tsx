import { useEffect, useState } from "react";
import { Button } from "@eaos/ui";
import type { TenantApplicationCode } from "../application-context/contracts";
import { launchPath } from "../router/routes";
import { useRouter } from "../router/Router";

type ApplicationCode = TenantApplicationCode;

interface ApplicationItem {
  code: ApplicationCode;
  name: string;
  summary: string;
  mandatoryPlugins: string[];
}

interface PlanItem {
  id: string;
  displayName: string;
  description: string;
  benefits: string[];
  priceAmount: number;
  currencyCode: string;
  billingPeriod: string;
  includedPluginNames: string[];
}

interface PluginItem {
  id: string;
  name: string;
  description: string;
  features: string[];
  mandatory: boolean;
  includedInPlan: boolean;
  additionalPrice: number | null;
  currencyCode: string | null;
  dependencyNames: string[];
}

interface InvoiceLine {
  kind: string;
  pluginId: string | null;
  description: string;
  amount: number;
}

interface PendingApproval {
  pluginId: string;
  name: string;
  amount: number;
  currencyCode: string;
  requiredBy: string;
}

interface Quote {
  checkoutId: string;
  applicationCode: ApplicationCode;
  applicationName: string;
  planId: string;
  planName: string;
  currencyCode: string;
  billingPeriod: string;
  lines: InvoiceLine[];
  pendingApprovals: PendingApproval[];
  blockingMessages: string[];
  amountDue: number;
  payable: boolean;
  invoiceNumber?: string | null;
}

interface PaymentMethod {
  id: string;
  name: string;
  instructions: string;
  requiresReference: boolean;
}

interface PaymentResult {
  paymentId: string;
  status: string;
  invoiceNumber: string;
  amount: number;
  currencyCode: string;
  customerMessage?: string | null;
  instanceId?: string | null;
  applicationCode?: ApplicationCode | null;
  provisioned: boolean;
}

export function OnboardingScreen({ hostUrl, fetchImpl, onlyApplication = null, productLabel }: { hostUrl: string; fetchImpl?: typeof fetch; onlyApplication?: ApplicationCode | null; productLabel?: string }) {
  const { navigate } = useRouter();
  const [applications, setApplications] = useState<ApplicationItem[] | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [organizationName, setOrganizationName] = useState("");
  const [adminEmail, setAdminEmail] = useState("");
  const [mobileNumber, setMobileNumber] = useState("");
  const [tenantId, setTenantId] = useState<string | null>(null);
  const [applicationCode, setApplicationCode] = useState<ApplicationCode | null>(null);
  const [plans, setPlans] = useState<PlanItem[]>([]);
  const [planId, setPlanId] = useState<string | null>(null);
  const [plugins, setPlugins] = useState<PluginItem[]>([]);
  const [selected, setSelected] = useState<string[]>([]);
  const [approved, setApproved] = useState<string[]>([]);
  const [checkoutId, setCheckoutId] = useState<string | null>(null);
  const [quote, setQuote] = useState<Quote | null>(null);
  const [methods, setMethods] = useState<PaymentMethod[]>([]);
  const [methodId, setMethodId] = useState("bank-transfer");
  const [reference, setReference] = useState("");
  const [paymentDate, setPaymentDate] = useState("");
  const [paidAmount, setPaidAmount] = useState("");
  const [notes, setNotes] = useState("");
  const [proof, setProof] = useState<File | null>(null);
  const [payment, setPayment] = useState<PaymentResult | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    let cancelled = false;
    loadApplications(hostUrl, fetchImpl)
      .then((items) => { if (!cancelled) setApplications(items); })
      .catch((error: unknown) => { if (!cancelled) setLoadError(messageFrom(error)); });
    return () => { cancelled = true; };
  }, [hostUrl, fetchImpl]);

  useEffect(() => {
    if (!tenantId || !onlyApplication || applicationCode === onlyApplication) return;
    void chooseApplication(onlyApplication);
  }, [tenantId, onlyApplication, applicationCode]);

  async function register() {
    setBusy(true);
    setMessage(null);
    try {
      const tenant = await postJson<{ id: string }>(hostUrl, "/api/v1/platform/onboarding/tenants", fetchImpl, {
        organizationName,
        adminEmail,
        mobileNumber
      });
      setTenantId(tenant.id);
    } catch (error) {
      setMessage(messageFrom(error));
    } finally {
      setBusy(false);
    }
  }

  async function chooseApplication(code: ApplicationCode) {
    setBusy(true);
    setMessage(null);
    setApplicationCode(code);
    setPlanId(null);
    setPlugins([]);
    setSelected([]);
    setApproved([]);
    setQuote(null);
    try {
      const body = await getJson<{ items: PlanItem[] }>(hostUrl, `/api/v1/platform/onboarding/applications/${code}/plans`, fetchImpl);
      setPlans(body.items);
    } catch (error) {
      setMessage(messageFrom(error));
    } finally {
      setBusy(false);
    }
  }

  async function choosePlan(nextPlanId: string) {
    if (!applicationCode) return;
    setBusy(true);
    setMessage(null);
    setPlanId(nextPlanId);
    setSelected([]);
    setApproved([]);
    setQuote(null);
    try {
      const body = await getJson<{ items: PluginItem[] }>(
        hostUrl,
        `/api/v1/platform/onboarding/applications/${applicationCode}/plugins?planId=${encodeURIComponent(nextPlanId)}`,
        fetchImpl
      );
      setPlugins(body.items);
    } catch (error) {
      setMessage(messageFrom(error));
    } finally {
      setBusy(false);
    }
  }

  function togglePlugin(pluginId: string) {
    setSelected((current) => current.includes(pluginId) ? current.filter((id) => id !== pluginId) : [...current, pluginId]);
    setApproved([]);
    setQuote(null);
  }

  async function review(nextApproved: string[]) {
    if (!tenantId || !applicationCode || !planId) return;
    setBusy(true);
    setMessage(null);
    try {
      const next = await postJson<Quote>(hostUrl, "/api/v1/platform/onboarding/quotes", fetchImpl, {
        tenantId,
        applicationCode,
        planId,
        checkoutId,
        selectedPluginIds: selected,
        approvedDependencyIds: nextApproved
      });
      setCheckoutId(next.checkoutId);
      setApproved(nextApproved);
      setQuote(next);
      setPaidAmount(next.amountDue.toFixed(2));
      if (next.payable)
        setMethods(await getJson<{ items: PaymentMethod[] }>(hostUrl, "/api/v1/platform/onboarding/payment-methods", fetchImpl).then((body) => body.items));
    } catch (error) {
      setMessage(messageFrom(error));
    } finally {
      setBusy(false);
    }
  }

  async function submitPayment() {
    if (!quote?.payable || !checkoutId || !tenantId) return;
    setBusy(true);
    setMessage(null);
    try {
      const body = new FormData();
      body.set("tenantId", tenantId);
      body.set("methodId", methodId);
      body.set("reference", reference);
      body.set("paymentDate", paymentDate);
      body.set("amount", paidAmount);
      body.set("notes", notes);
      if (proof) body.set("proof", proof);
      const submitted = await send<PaymentResult>(hostUrl, `/api/v1/platform/onboarding/checkouts/${checkoutId}/pay`, fetchImpl, { method: "POST", body });
      setPayment(submitted);
    } catch (error) {
      setMessage(messageFrom(error));
    } finally {
      setBusy(false);
    }
  }

  async function refreshPayment() {
    if (!checkoutId || !tenantId) return;
    setBusy(true);
    setMessage(null);
    try {
      const current = await getJson<PaymentResult>(hostUrl, `/api/v1/platform/onboarding/checkouts/${checkoutId}/payment?tenantId=${encodeURIComponent(tenantId)}`, fetchImpl);
      setPayment(current);
      if (current.provisioned && current.instanceId && current.applicationCode)
        navigate(launchPath(current.applicationCode, current.instanceId));
    } catch (error) {
      setMessage(messageFrom(error));
    } finally {
      setBusy(false);
    }
  }

  const plan = plans.find((item) => item.id === planId) ?? null;

  return (
    <section className="page-heading">
      <h1>{productLabel ? `Register ${productLabel}` : "Register an application"}</h1>
      <p>{productLabel ? `Create your organization and choose a ${productLabel} plan. Charges are confirmed before payment.` : "Choose a plan and any additional plugins. Charges are confirmed before payment."}</p>
      {loadError ? <p className="notice error" role="alert">{loadError}</p> : null}
      {message ? <p className="notice error" role="alert">{message}</p> : null}
      {applications === null && !loadError ? <p role="status">Loading applications…</p> : null}

      {tenantId === null ? (
        <form className="panel" onSubmit={(event) => { event.preventDefault(); void register(); }}>
          <h2>Organization</h2>
          <label className="field">Organization name
            <input value={organizationName} onChange={(event) => setOrganizationName(event.target.value)} />
          </label>
          <label className="field">Admin email
            <input type="email" value={adminEmail} onChange={(event) => setAdminEmail(event.target.value)} />
          </label>
          <label className="field">Mobile number
            <input type="tel" value={mobileNumber} onChange={(event) => setMobileNumber(event.target.value)} placeholder="+919800000000" />
          </label>
          <div className="actions">
            <Button type="submit" disabled={busy || organizationName.trim().length < 2 || !adminEmail.includes("@") || !validMobile(mobileNumber)}>Continue</Button>
          </div>
        </form>
      ) : null}

      {productLabel && !onlyApplication ? <p className="notice">Registration for {productLabel} is not available from this deployment.</p> : null}

      {tenantId && applicationCode === null && !onlyApplication && applications ? (
        <div className="launcher-grid">
          {applications.map((application) => (
            <article className="card" key={application.code}>
              <h2>{application.name}</h2>
              <p>{application.summary}</p>
              <p>Includes {application.mandatoryPlugins.join(", ")}.</p>
              <Button disabled={busy} onClick={() => void chooseApplication(application.code)}>Choose {application.name}</Button>
            </article>
          ))}
        </div>
      ) : null}

      {applicationCode && planId === null ? (
        <div className="launcher-grid">
          {plans.map((item) => (
            <article className="card" key={item.id}>
              <h2>{item.displayName}</h2>
              <p>{item.description}</p>
              <p>{money(item.priceAmount, item.currencyCode)} / {item.billingPeriod}</p>
              <ul>
                {item.benefits.map((benefit) => <li key={benefit}>{benefit}</li>)}
              </ul>
              <p>Includes {item.includedPluginNames.join(", ")}.</p>
              <Button disabled={busy} onClick={() => void choosePlan(item.id)}>Select {item.displayName}</Button>
            </article>
          ))}
        </div>
      ) : null}

      {plan && quote === null ? (
        <div className="panel">
          <h2>{plan.displayName} plugins</h2>
          <ul className="plugin-list">
            {plugins.map((plugin) => (
              <li key={plugin.id}>
                <strong>{plugin.name}</strong>
                <p>{plugin.description}</p>
                {plugin.features.length > 0 ? <p>{plugin.features.join(", ")}</p> : null}
                {plugin.dependencyNames.length > 0 ? <p>Depends on {plugin.dependencyNames.join(", ")}.</p> : null}
                {plugin.includedInPlan ? <p>Included in {plan.displayName}</p> : null}
                {!plugin.includedInPlan && plugin.additionalPrice !== null ? <p>Additional {money(plugin.additionalPrice, plugin.currencyCode ?? plan.currencyCode)}</p> : null}
                {!plugin.mandatory && !plugin.includedInPlan ? (
                  <label>
                    <input
                      type="checkbox"
                      checked={selected.includes(plugin.id)}
                      onChange={() => togglePlugin(plugin.id)}
                    />
                    {" "}Add {plugin.name}
                  </label>
                ) : null}
              </li>
            ))}
          </ul>
          <div className="actions">
            <Button disabled={busy} onClick={() => void review(approved)}>Review charges</Button>
          </div>
        </div>
      ) : null}

      {quote ? (
        <div className="panel">
          <h2>Charges for {quote.applicationName}</h2>
          <p>{quote.planName} · {quote.billingPeriod}</p>
          <ul aria-label="Invoice lines">
            {quote.lines.map((line) => (
              <li key={`${line.kind}-${line.pluginId ?? line.description}`}>
                {line.description}: {money(line.amount, quote.currencyCode)}
              </li>
            ))}
          </ul>
          {quote.pendingApprovals.map((pending) => (
            <p key={pending.pluginId}>
              {pending.requiredBy} requires {pending.name}, which is not included. Additional charge {money(pending.amount, pending.currencyCode)}.
            </p>
          ))}
          {quote.blockingMessages.map((item) => <p key={item}>{item}</p>)}
          <p>Amount due {money(quote.amountDue, quote.currencyCode)}</p>
          {quote.invoiceNumber ? <p>Invoice {quote.invoiceNumber}</p> : null}
          <div className="actions">
            {quote.pendingApprovals.map((pending) => (
              <Button key={pending.pluginId} disabled={busy} onClick={() => void review([...approved, pending.pluginId])}>
                Approve {pending.name}
              </Button>
            ))}
          </div>
          {quote.payable && payment === null ? (
            <form onSubmit={(event) => { event.preventDefault(); void submitPayment(); }}>
              <h3>Manual payment</h3>
              <label className="field">Payment method
                <select value={methodId} onChange={(event) => setMethodId(event.target.value)}>
                  {methods.map((method) => <option key={method.id} value={method.id}>{method.name}</option>)}
                </select>
              </label>
              <p>{methods.find((method) => method.id === methodId)?.instructions}</p>
              <label className="field">Transaction reference
                <input value={reference} onChange={(event) => setReference(event.target.value)} />
              </label>
              <label className="field">Payment date
                <input type="date" value={paymentDate} onChange={(event) => setPaymentDate(event.target.value)} />
              </label>
              <label className="field">Amount paid
                <input value={paidAmount} onChange={(event) => setPaidAmount(event.target.value)} />
              </label>
              <label className="field">Notes
                <input value={notes} onChange={(event) => setNotes(event.target.value)} />
              </label>
              <label className="field">Payment proof
                <input type="file" accept="image/png,image/jpeg,image/webp,application/pdf" onChange={(event) => setProof(event.target.files?.[0] ?? null)} />
              </label>
              <div className="actions">
                <Button type="submit" disabled={busy || paymentDate.length === 0}>Submit payment</Button>
              </div>
            </form>
          ) : null}
          {payment ? (
            <div>
              <p>Payment status: {payment.status}</p>
              <p>Invoice {payment.invoiceNumber}</p>
              {payment.customerMessage ? <p>{payment.customerMessage}</p> : null}
              {payment.status === "Payment Rejected" || payment.status === "Resubmission Required" ? (
                <Button disabled={busy} onClick={() => setPayment(null)}>Correct and resubmit</Button>
              ) : null}
              <Button disabled={busy} onClick={() => void refreshPayment()}>Refresh payment status</Button>
            </div>
          ) : null}
        </div>
      ) : null}
    </section>
  );
}

async function loadApplications(hostUrl: string, fetchImpl?: typeof fetch): Promise<ApplicationItem[]> {
  const body = await getJson<{ items: ApplicationItem[] }>(hostUrl, "/api/v1/platform/onboarding/applications", fetchImpl);
  return body.items;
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
  const response = await (fetchImpl ?? fetch)(join(hostUrl, path), {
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

function join(hostUrl: string, path: string): string {
  return `${hostUrl.replace(/\/$/, "")}${path}`;
}

function validMobile(value: string): boolean {
  const compact = value.trim().replace(/[^\d+]/g, "");
  const normalized = compact.startsWith("00") ? `+${compact.slice(2)}` : compact;
  return /^\+[1-9]\d{7,14}$/.test(normalized);
}

function money(amount: number, currency: string): string {
  return `${currency} ${amount.toFixed(2)}`;
}

function messageFrom(error: unknown): string {
  return error instanceof Error ? error.message : "The request failed.";
}
