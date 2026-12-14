import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import App from "../App";
import { createMemoryHistory } from "../router/history";

const applications = {
  items: [
    { code: "commerce", name: "DruChi Commerce", summary: "Retail.", mandatoryPlugins: ["Sales"] },
    { code: "academy", name: "DruChi Academic", summary: "School.", mandatoryPlugins: ["Admission"] }
  ]
};

describe("root host and instance subdomain", () => {
  it("shows commerce registration for a product root without asking for a sign-in", async () => {
    const history = createMemoryHistory("/");
    render(<App history={history} fetchImpl={fetchFor({ kind: "product-root", applicationCode: "commerce", tenantId: null, instanceId: null, hostname: "127.0.0.1", availability: "registration" })} />);
    expect(await screen.findByRole("heading", { name: "Register DruChi Commerce" })).toBeTruthy();
    expect(history.getPath()).toBe("/");
    expect(screen.queryByRole("heading", { name: "Welcome to DruChi Commerce" })).toBeNull();
    expect(screen.queryByLabelText(/Email address or mobile number/)).toBeNull();
    expect(screen.queryByText("DruChi Academic")).toBeNull();
  });

  it("shows academic registration for an academic product root", async () => {
    const history = createMemoryHistory("/");
    render(<App history={history} fetchImpl={fetchFor({ kind: "product-root", applicationCode: "academy", tenantId: null, instanceId: null, hostname: "127.0.0.1", availability: "registration" })} />);
    expect(await screen.findByRole("heading", { name: "Register DruChi Academic" })).toBeTruthy();
    expect(history.getPath()).toBe("/");
    expect(screen.queryByRole("heading", { name: "Welcome to DruChi Academic" })).toBeNull();
  });

  it("shows commerce login for a resolved instance and not registration", async () => {
    const history = createMemoryHistory("/");
    render(<App history={history} fetchImpl={fetchFor({ kind: "instance", applicationCode: "commerce", tenantId: "tenant-1", instanceId: "commerce-e70f1bdd", hostname: "commerce-e70f1bdd.commerce.localhost", availability: "available", databaseName: "secret-database" })} />);
    expect(await screen.findByRole("heading", { name: "Sign in to DruChi Commerce" })).toBeTruthy();
    expect(screen.getByLabelText(/Username/)).toBeTruthy();
    expect(screen.getByLabelText(/^Password/)).toBeTruthy();
    expect(screen.queryByLabelText(/Email address or mobile number/)).toBeNull();
    expect(history.getPath()).toBe("/");
    expect(screen.queryByRole("heading", { name: "Register DruChi Commerce" })).toBeNull();
    expect(screen.queryByText("secret-database")).toBeNull();
    expect(screen.queryByText("commerce-e70f1bdd")).toBeNull();
  });

  it("shows academic login for a resolved academic instance", async () => {
    const history = createMemoryHistory("/");
    render(<App history={history} fetchImpl={fetchFor({ kind: "instance", applicationCode: "academy", tenantId: "tenant-1", instanceId: "academy-313d334c", hostname: "academy-313d334c.academy.localhost", availability: "available" })} />);
    expect(await screen.findByRole("heading", { name: "Sign in to DruChi Academic" })).toBeTruthy();
    expect(screen.getByLabelText(/Username/)).toBeTruthy();
    expect(history.getPath()).toBe("/");
    expect(screen.queryByRole("heading", { name: "Register DruChi Academic" })).toBeNull();
    expect(screen.queryByText("academy-313d334c")).toBeNull();
  });

  it("shows an unassigned-host error instead of registration or login", async () => {
    const history = createMemoryHistory("/");
    render(<App history={history} fetchImpl={problem(404, "unknown-host", "This host is not assigned to an application instance.")} />);
    expect(await screen.findByRole("heading", { name: "Address not available" })).toBeTruthy();
    expect(screen.getByRole("alert").textContent).toMatch(/not assigned/);
    expect(history.getPath()).toBe("/");
    expect(screen.queryByRole("heading", { name: /Register DruChi/ })).toBeNull();
    expect(screen.queryByRole("heading", { name: /Welcome to DruChi/ })).toBeNull();
  });

  it("shows an unavailable instance error instead of registration or login", async () => {
    const history = createMemoryHistory("/");
    render(<App history={history} fetchImpl={problem(409, "suspended-host", "This application instance is suspended.")} />);
    expect(await screen.findByRole("heading", { name: "Address not available" })).toBeTruthy();
    expect(screen.getByRole("alert").textContent).toMatch(/suspended/);
    expect(history.getPath()).toBe("/");
    expect(screen.queryByRole("heading", { name: /Register DruChi/ })).toBeNull();
    expect(screen.queryByRole("heading", { name: /Welcome to DruChi/ })).toBeNull();
    expect(screen.queryByText(/database/i)).toBeNull();
  });
});

function fetchFor(host: unknown): typeof fetch {
  return vi.fn(async (input: RequestInfo | URL) => {
    const url = String(input);
    if (url.includes("/onboarding/host")) return json(host);
    if (url.endsWith("/applications")) return json(applications);
    if (url.includes("/development/application-context")) return json({ resolution: "development-only", authoritativeSource: "server-configuration", productionAuthentication: "not-implemented", tenant: { id: "dev-tenant", displayName: "Development Tenant" }, applications: [] });
    return json({ title: "unused", status: 404, detail: "unused" }, 404);
  }) as typeof fetch;
}

function problem(status: number, code: string, detail: string): typeof fetch {
  return vi.fn(async (input: RequestInfo | URL) => {
    const url = String(input);
    if (url.includes("/onboarding/host")) return json({ type: `urn:eaos:problem:${code}`, title: "Onboarding rejected", status, detail, code }, status);
    return json({ title: "unused", status: 404, detail: "unused" }, 404);
  }) as typeof fetch;
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json" } });
}
