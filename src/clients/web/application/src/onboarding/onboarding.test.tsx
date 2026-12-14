import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import App from "../App";
import { createMemoryHistory } from "../router/history";

const catalogue = {
  resolution: "development-only",
  authoritativeSource: "server-configuration",
  productionAuthentication: "not-implemented",
  tenant: { id: "dev-tenant", displayName: "Development Tenant" },
  applications: [
    {
      code: "commerce",
      name: "DruChi Commerce",
      businessFunctionalityImplemented: false,
      instances: []
    },
    {
      code: "academy",
      name: "DruChi Academy",
      businessFunctionalityImplemented: false,
      instances: []
    }
  ]
};

describe("application onboarding", () => {
  it("registers commerce, approves a paid dependency, and submits payment for verification", async () => {
    const user = userEvent.setup();
    const history = createMemoryHistory("/onboarding");
    const seen: string[] = [];
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      seen.push(`${init?.method ?? "GET"} ${url}`);
      if (url.includes("/onboarding/host")) return json({ kind: "product-root", applicationCode: "commerce", tenantId: null, instanceId: null, hostname: "commerce.localhost", availability: "registration" });
      if (url.includes("/api/v1/development/application-context")) return json(catalogue);
      if (url.includes("/api/v1/platform/onboarding/applications/commerce/plans")) return json({ items: [starter] });
      if (url.includes("/api/v1/platform/onboarding/applications/commerce/plugins")) return json({ items: plugins });
      if (url.endsWith("/api/v1/platform/onboarding/applications")) return json({
        items: [
          { code: "commerce", name: "DruChi Commerce", summary: "Retail and distribution.", mandatoryPlugins: ["Product Catalogue", "Inventory", "Purchase", "Sales"] },
          { code: "academy", name: "DruChi Academic", summary: "School operations.", mandatoryPlugins: ["Academic Structure", "Student Admission", "Attendance"] }
        ]
      });
      if (url.endsWith("/api/v1/platform/onboarding/tenants")) return json({ id: "tenant-11111111", organizationName: "North Trading", adminEmail: "north@example.com", status: "registered" });
      if (url.endsWith("/api/v1/platform/onboarding/quotes")) {
        const body = JSON.parse(String(init?.body)) as { approvedDependencyIds?: string[] };
        if (!body.approvedDependencyIds?.includes("credit-collections")) return json(pendingQuote);
        return json(payableQuote);
      }
      if (url.includes("/payment-methods")) return json({
        items: [{ id: "bank-transfer", name: "Bank transfer / NEFT / RTGS / IMPS", instructions: "Transfer the invoice amount using the account details published by your administrator.", requiresReference: true }]
      });
      if (url.endsWith("/pay")) {
        expect(init?.body).toBeInstanceOf(FormData);
        const body = init?.body as FormData;
        expect(body.get("paymentSucceeded")).toBeNull();
        expect(body.get("amount")).toBe("124.00");
        expect(body.get("methodId")).toBe("bank-transfer");
        return json({ paymentId: "payment-11111111", checkoutId: "checkout-11111111", amount: 124, currencyCode: "USD", status: "Verification in Progress", invoiceNumber: "inv-11111111", expectedAmount: 124, provisioned: false });
      }
      if (url.includes("/plugins/accounts/records") && (init?.method ?? "GET") === "GET") return json({ items: [] });
      if (url.includes("/plugins/accounts/records")) return json({ id: "rec-1", pluginId: "accounts", kind: "ledger-entry", title: "Opening balance", amount: 15, referenceId: null, linkedRecordId: null });
      if (url.includes("/instances/commerce-22222222")) return json(launch);
      return json({ title: "not used", status: 404, detail: "not used" }, 404);
    });

    render(<App history={history} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("heading", { name: "Register DruChi Commerce" })).toBeTruthy();
    expect(screen.queryByText(/Level \d/)).toBeNull();

    await user.type(screen.getByLabelText("Organization name"), "North Trading");
    await user.type(screen.getByLabelText("Admin email"), "north@example.com");
    await user.type(screen.getByLabelText("Mobile number"), "+919800000001");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(await screen.findByRole("heading", { name: "Starter" })).toBeTruthy();
    expect(screen.queryByText(/Level \d/)).toBeNull();
    await user.click(screen.getByRole("button", { name: "Select Starter" }));
    await user.click(await screen.findByRole("checkbox", { name: "Add Accounts" }));
    await user.click(screen.getByRole("checkbox", { name: "Add Online Ordering" }));
    await user.click(screen.getByRole("button", { name: "Review charges" }));
    expect(await screen.findByText(/Online Ordering requires Credit & Collections/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Submit payment" })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Approve Credit & Collections" }));
    expect(await screen.findByText("Amount due USD 124.00")).toBeTruthy();
    expect(await screen.findByText(/account details published by your administrator/)).toBeTruthy();
    await user.type(screen.getByLabelText("Transaction reference"), "NEFT-124");
    fireEvent.change(screen.getByLabelText("Payment date"), { target: { value: "2026-12-07" } });
    const proof = new File(["proof"], "receipt.pdf", { type: "application/pdf" });
    await user.upload(screen.getByLabelText("Payment proof"), proof);
    await user.click(screen.getByRole("button", { name: "Submit payment" }));
    expect(await screen.findByText("Payment status: Verification in Progress")).toBeTruthy();
    expect(history.getPath()).toBe("/onboarding");
    expect(seen.some((entry) => entry.includes("paymentSucceeded"))).toBe(false);
  }, 20000);

  it("shows academic plans and the accounts dependency for fees", async () => {
    const user = userEvent.setup();
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes("/onboarding/host")) return json({ kind: "product-root", applicationCode: "academy", tenantId: null, instanceId: null, hostname: "academy.localhost", availability: "registration" });
      if (url.includes("/api/v1/development/application-context")) return json(catalogue);
      if (url.includes("/applications/academy/plans")) return json({
        items: [{
          id: "academy-institution",
          displayName: "Institution",
          description: "Campus, plus examination and fees.",
          benefits: ["Everything in Campus", "Examination and fees"],
          priceAmount: 89,
          currencyCode: "USD",
          billingPeriod: "Monthly",
          includedPluginNames: ["Academic Structure", "Student Admission", "Attendance", "Examination", "Fees"]
        }]
      });
      if (url.includes("/applications/academy/plugins")) return json({
        items: [{
          id: "accounts",
          name: "Accounts",
          description: "Ledger shared by Commerce and Academic.",
          features: ["Ledger entry"],
          mandatory: false,
          includedInPlan: false,
          additionalPrice: 30,
          currencyCode: "USD",
          dependencyNames: []
        }]
      });
      if (url.endsWith("/api/v1/platform/onboarding/applications")) return json({
        items: [
          { code: "commerce", name: "DruChi Commerce", summary: "Retail.", mandatoryPlugins: ["Sales"] },
          { code: "academy", name: "DruChi Academic", summary: "School operations.", mandatoryPlugins: ["Academic Structure"] }
        ]
      });
      if (url.endsWith("/tenants")) return json({ id: "tenant-22222222" });
      if (url.endsWith("/quotes")) return json({
        checkoutId: "checkout-22222222",
        applicationCode: "academy",
        applicationName: "DruChi Academic",
        planId: "academy-institution",
        planName: "Institution",
        currencyCode: "USD",
        billingPeriod: "Monthly",
        lines: [{ kind: "plan", pluginId: null, description: "Institution subscription", amount: 89 }],
        pendingApprovals: [{ pluginId: "accounts", name: "Accounts", amount: 30, currencyCode: "USD", requiredBy: "Fees" }],
        blockingMessages: [],
        amountDue: 89,
        payable: false
      });
      return json({ title: "not used", status: 404, detail: "not used" }, 404);
    });

    render(<App history={createMemoryHistory("/onboarding")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await user.type(await screen.findByLabelText("Organization name"), "Campus Academy");
    await user.type(screen.getByLabelText("Admin email"), "campus@example.com");
    await user.type(screen.getByLabelText("Mobile number"), "+919800000002");
    await user.click(screen.getByRole("button", { name: "Continue" }));
    expect(await screen.findByRole("heading", { name: "Institution" })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Starter" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Select Institution" }));
    await user.click(await screen.findByRole("button", { name: "Review charges" }));
    expect(await screen.findByText(/Fees requires Accounts/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Submit payment" })).toBeNull();
    expect(screen.getByRole("button", { name: "Approve Accounts" })).toBeTruthy();
    expect(screen.queryByText(/Level \d/)).toBeNull();
    expect(initBody(fetchImpl)).not.toContain("numericLevel");
  });
});

const starter = {
  id: "commerce-starter",
  displayName: "Starter",
  description: "Mandatory commerce plugins for a new store.",
  benefits: ["Product catalogue, inventory, purchase, and sales"],
  priceAmount: 49,
  currencyCode: "USD",
  billingPeriod: "Monthly",
  includedPluginNames: ["Product Catalogue", "Inventory", "Purchase", "Sales"]
};

const plugins = [
  {
    id: "accounts",
    name: "Accounts",
    description: "Ledger shared by Commerce and Academic.",
    features: ["Ledger entry"],
    mandatory: false,
    includedInPlan: false,
    additionalPrice: 30,
    currencyCode: "USD",
    dependencyNames: []
  },
  {
    id: "online-ordering",
    name: "Online Ordering",
    description: "Customer web orders.",
    features: ["Web order"],
    mandatory: false,
    includedInPlan: false,
    additionalPrice: 20,
    currencyCode: "USD",
    dependencyNames: ["Sales", "Credit & Collections"]
  }
];

const pendingQuote = {
  checkoutId: "checkout-11111111",
  applicationCode: "commerce",
  applicationName: "DruChi Commerce",
  planId: "commerce-starter",
  planName: "Starter",
  currencyCode: "USD",
  billingPeriod: "Monthly",
  lines: [
    { kind: "plan", pluginId: null, description: "Starter subscription", amount: 49 },
    { kind: "ala-carte", pluginId: "online-ordering", description: "Online Ordering", amount: 20 },
    { kind: "ala-carte", pluginId: "accounts", description: "Accounts", amount: 30 }
  ],
  pendingApprovals: [{ pluginId: "credit-collections", name: "Credit & Collections", amount: 25, currencyCode: "USD", requiredBy: "Online Ordering" }],
  blockingMessages: [],
  amountDue: 99,
  payable: false
};

const payableQuote = {
  ...pendingQuote,
  lines: [...pendingQuote.lines, { kind: "dependency", pluginId: "credit-collections", description: "Credit & Collections", amount: 25 }],
  pendingApprovals: [],
  amountDue: 124,
  payable: true
};

const launch = {
  instanceId: "commerce-22222222",
  tenantId: "tenant-11111111",
  applicationCode: "commerce",
  applicationName: "DruChi Commerce",
  planName: "Starter",
  status: "ready",
  databaseKey: "tenant-11111111/commerce/commerce-22222222",
  plugins: [
    { pluginId: "sales", name: "Sales", state: "active" },
    { pluginId: "accounts", name: "Accounts", state: "active" }
  ],
  features: [{ featureId: "sales.bulk-discount", name: "Bulk item discount", pluginId: "sales", entitled: false, upgradePlanName: "Growth" }]
};

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json" }
  });
}

function initBody(fetchImpl: { mock: { calls: unknown[][] } }): string {
  return fetchImpl.mock.calls.map((call) => String(call[1] && typeof call[1] === "object" && "body" in call[1] ? call[1].body : "")).join("\n");
}
