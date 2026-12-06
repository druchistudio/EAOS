import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { createAdminDocument } from "@eaos/ui/treatment";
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
      instances: [{ instanceId: "dev-commerce-north", firmId: "dev-firm-north", firmName: "North Trading", label: "North Trading instance", source: "development-fixture", databaseIsolation: "isolated-instance-database-not-provisioned" }]
    },
    {
      code: "academy",
      name: "DruChi Academy",
      businessFunctionalityImplemented: false,
      instances: [{ instanceId: "dev-academy-campus", firmId: "dev-firm-campus", firmName: "Campus Academy", label: "Campus Academy instance", source: "development-fixture", databaseIsolation: "isolated-instance-database-not-provisioned" }]
    }
  ]
};

describe("application theme runtime", () => {
  it("applies the saved commerce theme, keeps it after remount, and uses a different academy theme", async () => {
    const user = userEvent.setup();
    const commerce = createAdminDocument();
    const source = createAdminDocument();
    const academy = source.admin
      ? { ...source, admin: { ...source.admin, mode: "dark" as const, activeSlot: "b" as const } }
      : source;
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      expect(url).not.toContain("tenantId");
      expect(url).not.toContain("instanceId");
      expect(new Headers(init?.headers).get("X-Tenant-Id")).toBeNull();
      if (url.includes("/api/v1/app-configurations")) {
        return json({
          items: [
            record("commerce", commerce),
            record("academy", academy)
          ]
        });
      }
      return json(catalogue);
    });

    const first = render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchImpl} saasUrl="http://saas.test" hostUrl="http://host.test" studioUrl="http://studio.test" />);
    expect(await screen.findByText(/not available here/)).toBeTruthy();
    await waitFor(() => expect(document.querySelector(".app-shell")?.getAttribute("data-vt-mode")).toBe("light"));
    expect(document.querySelector(".app-shell")?.getAttribute("data-vt-shell")).toBeTruthy();
    expect(screen.getByRole("table", { name: "Representative rows" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: /pay|checkout|invoice/i })).toBeNull();

    first.unmount();
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchImpl} saasUrl="http://saas.test" hostUrl="http://host.test" studioUrl="http://studio.test" />);
    await waitFor(() => expect(document.querySelector(".app-shell")?.getAttribute("data-vt-mode")).toBe("light"));

    await user.click(screen.getByRole("link", { name: "Applications" }));
    await user.click(screen.getByRole("button", { name: "Open DruChi Academy" }));
    await user.click(screen.getByRole("button", { name: "Select Campus Academy" }));
    await waitFor(() => expect(document.querySelector(".app-shell")?.getAttribute("data-vt-mode")).toBe("dark"));
    expect(document.querySelector(".app-shell")?.getAttribute("style")).toContain("--vt-page: #070b14");
  });

  it("leaves the shell unthemed when the stored document is not a supported admin theme", async () => {
    const fetchImpl = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/api/v1/app-configurations")) {
        return json({ items: [{ ...record("commerce", createAdminDocument()), value: { schemaVersion: 1, context: "admin", admin: { mode: "light", activeSlot: "a", slots: { a: { presetId: "glass-neon" }, b: { presetId: "midnight-glow" } } } } }] });
      }
      return json(catalogue);
    });
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchImpl} saasUrl="http://saas.test" hostUrl="http://host.test" />);
    expect(await screen.findByText(/not usable/)).toBeTruthy();
    expect(document.querySelector(".app-shell")?.getAttribute("data-vt-shell")).toBeNull();
  });
});

function record(scopeId: string, value: unknown) {
  return { id: `theme-${scopeId}`, scopeType: "Feature", scopeId, key: "theme.admin", status: "Active", valueType: "Json", eTag: "\"etag\"", value };
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}
