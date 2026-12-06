import { render, screen, waitFor, within } from "@testing-library/react";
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
      instances: [
        fixture("dev-commerce-north", "dev-firm-north", "North Trading"),
        fixture("dev-commerce-south", "dev-firm-south", "South Trading")
      ]
    },
    {
      code: "academy",
      name: "DruChi Academy",
      businessFunctionalityImplemented: false,
      instances: [fixture("dev-academy-campus", "dev-firm-campus", "Campus Academy")]
    }
  ]
};

describe("tenant application shell", () => {
  it("selects an application and then an instance without sending browser context identifiers", async () => {
    const user = userEvent.setup();
    const history = createMemoryHistory("/?tenantId=browser-tenant");
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      expect(url).not.toContain("tenantId");
      expect(url).not.toContain("instanceId");
      expect(url).not.toContain("connection");
      const headers = new Headers(init?.headers);
      expect(headers.get("X-Tenant-Id")).toBeNull();
      expect(headers.get("X-Instance-Id")).toBeNull();
      expect(headers.get("X-Connection-String")).toBeNull();
      return json(catalogue);
    });

    render(<App history={history} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);

    expect(await screen.findByRole("heading", { name: "Applications" })).toBeTruthy();
    expect(screen.getByText("Development Tenant")).toBeTruthy();
    expect(screen.queryByText("browser-tenant")).toBeNull();
    expect(screen.getByRole("link", { name: "Open DruChi Studio" }).getAttribute("href")).toBe("http://localhost:5173");
    expect(screen.getByText(/Academy business functionality is not implemented/)).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Open DruChi Commerce" }));
    expect(history.getPath()).toBe("/applications/commerce");
    expect(screen.getByRole("button", { name: "Select North Trading" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Select Campus Academy" })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Select North Trading" }));
    expect(history.getPath()).toBe("/applications/commerce/instances/dev-commerce-north");
    expect(level("firm").textContent).toContain("North Trading");
    expect(level("instance").textContent).toContain("North Trading instance");
    expect(screen.getByText(/not available here/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: /pay|checkout|invoice/i })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Change instance" }));
    await user.click(screen.getByRole("button", { name: "Select South Trading" }));
    expect(level("firm").textContent).toContain("South Trading");
    expect(level("firm").textContent).not.toContain("North Trading");

    await user.click(screen.getByRole("button", { name: "All applications" }));
    await user.click(screen.getByRole("button", { name: "Open DruChi Academy" }));
    await user.click(screen.getByRole("button", { name: "Select Campus Academy" }));
    expect(history.getPath()).toBe("/applications/academy/instances/dev-academy-campus");
    expect(level("application").textContent).toContain("DruChi Academy");
    expect(level("firm").textContent).toContain("Campus Academy");
    expect(level("firm").textContent).not.toContain("South Trading");
    expect(screen.getByText(/Academy business functionality is not implemented/)).toBeTruthy();
  });

  it("shows an empty state when the selected application has no instances", async () => {
    const empty = {
      ...catalogue,
      applications: [{ ...catalogue.applications[0], instances: [] }, catalogue.applications[1]]
    };
    render(<App history={createMemoryHistory("/applications/commerce")} fetchImpl={fetchOk(empty)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByText(/No development instances are configured/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Select / })).toBeNull();
  });

  it("shows an error when the host cannot supply context", async () => {
    const fetchImpl = vi.fn(async () => json({
      title: "Development context unavailable",
      status: 404,
      detail: "Development application context is not available. Production authentication and tenant resolution are not implemented.",
      code: "DEVELOPMENT_CONTEXT_UNAVAILABLE"
    }, 404));
    render(<App history={createMemoryHistory("/")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect((await screen.findByRole("alert")).textContent).toMatch(/Production authentication and tenant resolution are not implemented/);
  });

  it("does not render database connection material from a rejected payload", async () => {
    const fetchImpl = vi.fn(async () => json({ ...catalogue, connectionString: "Server=secret-database" }));
    render(<App history={createMemoryHistory("/")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("alert")).toBeTruthy();
    expect(screen.queryByText(/secret-database/)).toBeNull();
  });

  it("rejects an instance that belongs to another application", async () => {
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-academy-campus")} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect((await screen.findByRole("alert")).textContent).toMatch(/different application/);
    await waitFor(() => expect(level("firm").textContent).toContain("Not selected"));
    expect(level("firm").textContent).not.toContain("Campus Academy");
  });

  it("shows not-found for an invalid route", async () => {
    render(<App history={createMemoryHistory("/applications/studio")} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("heading", { name: "Page not found" })).toBeTruthy();
    expect(screen.queryByTitle("DruChi Studio")).toBeNull();
  });
});

function level(name: string) {
  const hierarchy = screen.getByRole("list", { name: "Active application context" });
  const item = hierarchy.querySelector(`[data-context-level="${name}"]`);
  if (!(item instanceof HTMLElement)) throw new Error(`Missing context level ${name}`);
  return within(item).getByText((_: string, element) => element?.tagName === "STRONG");
}

function fixture(instanceId: string, firmId: string, firmName: string) {
  return {
    instanceId,
    firmId,
    firmName,
    label: `${firmName} instance`,
    source: "development-fixture",
    databaseIsolation: "isolated-instance-database-not-provisioned"
  };
}

function fetchOk(body: unknown): typeof fetch {
  return vi.fn(async () => json(body)) as typeof fetch;
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json" }
  });
}
