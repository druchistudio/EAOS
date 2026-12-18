import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { layoutTemplateScopeId } from "@eaos/ui/layout";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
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
  it("opens the product site for the resolved root and does not offer other products", async () => {
    const history = createMemoryHistory("/?tenantId=browser-tenant");
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      expect(url).not.toContain("tenantId");
      expect(url).not.toContain("connection");
      const headers = new Headers(init?.headers);
      expect(headers.get("X-Tenant-Id")).toBeNull();
      expect(headers.get("X-Instance-Id")).toBeNull();
      if (url.includes("/onboarding/host")) return json({ kind: "product-root", applicationCode: "commerce", tenantId: null, instanceId: null, hostname: "commerce.localhost", availability: "registration", databaseName: "secret-database" });
      if (url.endsWith("/applications")) return json({ items: [
        { code: "commerce", name: "DruChi Commerce", summary: "Retail.", mandatoryPlugins: ["Sales"] },
        { code: "academy", name: "DruChi Academic", summary: "School.", mandatoryPlugins: ["Admission"] }
      ] });
      return json(catalogue);
    });

    render(<App history={history} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("heading", { name: "Register DruChi Commerce" })).toBeTruthy();
    expect(history.getPath()).toBe("/");
    expect(screen.queryByText("secret-database")).toBeNull();
    expect(screen.queryByRole("link", { name: "Open DruChi Studio" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Choose DruChi Academic" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Open DruChi Academy" })).toBeNull();
  });

  it("keeps an internal instance route inside that application", async () => {
    const user = userEvent.setup();
    const history = createMemoryHistory("/applications/commerce");
    render(<App history={history} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await user.click(await screen.findByRole("button", { name: "Select North Trading" }));
    expect(history.getPath()).toBe("/applications/commerce/instances/dev-commerce-north");
    expect(level("firm").textContent).toContain("North Trading");
    expect(screen.queryByRole("button", { name: "Select Campus Academy" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Change instance" }));
    await user.click(screen.getByRole("button", { name: "Select South Trading" }));
    expect(level("firm").textContent).toContain("South Trading");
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

  it("does not render database connection material from a host payload", async () => {
    const fetchImpl = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/onboarding/host")) return json({ kind: "instance", applicationCode: "commerce", tenantId: "tenant-1", instanceId: "commerce-north001", hostname: "north-retail.localhost", availability: "available", databaseName: "secret-database", connectionString: "Server=secret-database" });
      return json(catalogue);
    });
    render(<App history={createMemoryHistory("/")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("heading", { name: "Sign in to DruChi Commerce" })).toBeTruthy();
    expect(screen.queryByText(/secret-database/)).toBeNull();
    expect(screen.queryByText("DruChi Academic")).toBeNull();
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

  it("renders the published layout for one instance and leaves the other unchanged", async () => {
    const user = userEvent.setup();
    const commerceScope = layoutTemplateScopeId("commerce", "dev-commerce-north");
    const academyScope = layoutTemplateScopeId("academy", "dev-academy-campus");
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes("/app-configurations") && (init?.method === "POST" || init?.method === "PUT")) {
        return json({ id: "saved-layout", eTag: "etag-layout", value: "compact-sidebar" }, init.method === "POST" ? 201 : 200);
      }
      if (url.includes("/app-configurations")) {
        return json({ items: [
          { id: "commerce-layout", eTag: "etag-commerce", key: "admin.layout.template", scopeType: "Feature", scopeId: commerceScope, status: "Active", value: "horizontal-navigation" },
          { id: "academy-layout", eTag: "etag-academy", key: "admin.layout.template", scopeType: "Feature", scopeId: academyScope, status: "Active", value: "workspace-layout" }
        ] });
      }
      return json(catalogue);
    });
    const { unmount } = render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" saasUrl="http://saas.test" />);
    await waitFor(() => expect(document.querySelector(".app-shell.shell")?.getAttribute("data-layout-template")).toBe("horizontal-navigation"));
    await user.selectOptions(screen.getByRole("combobox", { name: "Application layout template" }), "compact-sidebar");
    expect(document.querySelector("[data-layout-preview]")?.getAttribute("data-layout-preview")).toBe("compact-sidebar");
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar");
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-navigation-placement")).toBe("rail");
    expect(screen.getByText("Preview Compact Sidebar. Published Horizontal Navigation.")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Revert layout" }));
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("horizontal-navigation");
    await user.selectOptions(screen.getByRole("combobox", { name: "Application layout template" }), "compact-sidebar");
    await user.click(screen.getByRole("button", { name: "Publish layout" }));
    await waitFor(() => expect(document.querySelector(".app-shell.shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar"));
    expect(screen.getByText("Preview Compact Sidebar. Published Compact Sidebar.")).toBeTruthy();
    unmount();
    render(<App history={createMemoryHistory("/applications/academy/instances/dev-academy-campus")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" saasUrl="http://saas.test" />);
    await waitFor(() => expect(document.querySelector(".app-shell.shell")?.getAttribute("data-layout-template")).toBe("workspace-layout"));
  });

  it("applies the settings layout template through the shared layout client", async () => {
    const user = userEvent.setup();
    const commerceScope = layoutTemplateScopeId("commerce", "dev-commerce-north");
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes("/app-configurations") && (init?.method === "PUT" || init?.method === "POST")) {
        return json({ id: "saved-layout", eTag: "etag-next", value: "compact-sidebar" }, init.method === "POST" ? 201 : 200);
      }
      if (url.includes("/app-configurations")) {
        return json({ items: [
          { id: "commerce-layout", eTag: "etag-commerce", key: "admin.layout.template", scopeType: "Feature", scopeId: commerceScope, status: "Active", value: "classic-sidebar" }
        ] });
      }
      return json(catalogue);
    });
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" saasUrl="http://saas.test" />);
    await waitFor(() => expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("classic-sidebar"));
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    const layoutTemplate = screen.getByRole("combobox", { name: "Admin Layout" });
    expect((layoutTemplate as HTMLSelectElement).value).toBe("classic-sidebar");
    await user.selectOptions(layoutTemplate, "compact-sidebar");
    await waitFor(() => expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar"));
    expect(document.querySelector(".sidebar")?.className).toContain("collapsed");
    expect(document.querySelector(".sidebar .eaos-nav-disclosure-spacer")).toBeNull();
    expect(screen.getByRole("button", { name: "Dashboard" }).getAttribute("title")).toBe("Dashboard");
    await user.click(screen.getByRole("button", { name: "Expand navigation" }));
    expect(document.querySelector(".sidebar")?.className).not.toContain("collapsed");
    expect(screen.getByRole("button", { name: "Dashboard" }).textContent).toContain("Dashboard");
    localStorage.removeItem("eaos.application.favourites.v1");
    const save = fetchImpl.mock.calls.find((call) => {
      const init = call[1] as RequestInit | undefined;
      return String(call[0]).includes("/app-configurations") && (init?.method === "PUT" || init?.method === "POST");
    });
    expect(String(save?.[1] && (save[1] as RequestInit).body)).toContain("compact-sidebar");
  });

  it("opens and closes the navigation drawer below 900px", async () => {
    vi.stubGlobal("matchMedia", (query: string) => ({
      matches: query.includes("900px"),
      media: query,
      addEventListener() {},
      removeEventListener() {}
    }));
    const user = userEvent.setup();
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await user.click(await screen.findByRole("button", { name: "Open navigation" }));
    expect(document.querySelector(".eaos-admin-shell")?.className).toContain("is-nav-open");
    expect(document.querySelector(".sidebar")?.getAttribute("data-navigation-host")).toBe("eaos-navigation");
    expect(document.querySelector("[data-region='topbar']")).toBeTruthy();
    expect(document.querySelector("[data-region='statusbar']")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Close navigation", expanded: true }));
    expect(document.querySelector(".app-shell.shell")?.className).not.toContain("is-nav-open");
    vi.unstubAllGlobals();
  });

  it("shows Favourites, Settings, and Info on the application panel", async () => {
    const user = userEvent.setup();
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await user.click(await screen.findByRole("button", { name: "Info panel" }));
    expect(screen.getAllByRole("tab").map((tab) => tab.textContent)).toEqual(["Favourites", "Settings", "Info"]);
    expect(screen.getByRole("tab", { name: "Favourites" }).getAttribute("aria-selected")).toBe("true");
    expect(document.querySelector("#admin-info-panel > .info-panel-tabs")).toBeTruthy();
    expect(document.querySelector(".eaos-favourites .info-panel-tabs")).toBeNull();
    expect(document.querySelector(".eaos-favourites h3")).toBeNull();
    expect(screen.getByRole("button", { name: "Tasks" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Reports" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Tasks" }));
    expect(screen.getByText("No tasks have been added.")).toBeTruthy();
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    expect(screen.getByRole("combobox", { name: "Theme Mode" })).toBeTruthy();
    expect(screen.getByRole("combobox", { name: "Theme" })).toBeTruthy();
    const slider = screen.getByRole("slider", { name: "Typography" });
    expect(slider.getAttribute("min")).toBe("0.6");
    expect(slider.getAttribute("max")).toBe("3");
    expect(slider.getAttribute("step")).toBe("0.1");
    const zoom = screen.getByRole("slider", { name: /Interface Zoom/ });
    expect(zoom.getAttribute("min")).toBe("50");
    expect(zoom.getAttribute("max")).toBe("200");
    expect(zoom.getAttribute("step")).toBe("5");
    expect(zoom.getAttribute("aria-valuenow")).toBe("100");
    expect(screen.getByText("Adjust the overall application interface size.")).toBeTruthy();
    const resetZoom = screen.getByRole("button", { name: "Reset to 100%" });
    expect(resetZoom).toBeTruthy();
    expect(resetZoom.getAttribute("data-variant")).toBe("info");
    const layoutTemplate = screen.getByRole("combobox", { name: "Admin Layout" });
    expect(Array.from(layoutTemplate.querySelectorAll("option")).map((option) => option.textContent)).toEqual([
      "Classic Sidebar",
      "Compact Sidebar",
      "Horizontal Navigation",
      "Workspace Layout"
    ]);
    const settingLabels = Array.from(document.querySelectorAll(".info-panel-section label")).map((label) => label.textContent);
    expect(settingLabels).toEqual(["Admin Layout", "Theme Mode", "Theme", "Typography", "Interface Zoom (100%)"]);
    expect(screen.queryByRole("heading", { name: "Appearance" })).toBeNull();
    expect(screen.queryByText("Page typography")).toBeNull();
    await user.click(screen.getByRole("tab", { name: "Info" }));
    await waitFor(() => expect(document.querySelector(".info-list")?.textContent).toContain("Development Tenant"));
    const info = document.querySelector(".info-list");
    expect(info?.textContent).toContain("DruChi Commerce");
    expect(info?.textContent).toContain("North Trading");
    expect(info?.textContent).toContain("North Trading instance");
    await user.click(screen.getByRole("tab", { name: "Favourites" }));
    expect(screen.getByRole("button", { name: "Tasks" })).toBeTruthy();
  });

  it("does not render the Admin Experience settings form in application page content", async () => {
    const user = userEvent.setup();
    const adminExperience = {
      applicationCode: "commerce",
      tenantId: "dev-tenant",
      capabilities: {
        templateSelection: true,
        themeSelection: true,
        themeCustomization: false,
        treatmentCustomization: true,
        userOverride: false
      },
      selection: null,
      eTag: "\"etag\"",
      effective: {
        template: {
          assetType: "Template",
          assetKey: "classic",
          versionId: "11111111-1111-1111-1111-111111111111",
          version: "1.0.0",
          source: "application-default",
          document: { layoutTemplateId: "classic-sidebar" }
        },
        layoutTemplateId: "classic-sidebar",
        theme: {
          assetType: "Theme",
          assetKey: "harbor",
          versionId: "22222222-2222-2222-2222-222222222222",
          version: "1.0.0",
          source: "application-default",
          document: createDefaultThemeDefinition() as unknown as Record<string, unknown>
        },
        treatment: null,
        themeOverrides: null,
        treatmentOverrides: null,
        diagnostics: []
      },
      available: { templates: [], themes: [], treatments: [] },
      upgrades: [],
      catalogueETag: "\"cat\"",
      resolvedAtUtc: "2026-12-18T00:00:00Z"
    };
    const fetchImpl = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/admin-experience")) return json(adminExperience);
      return json(catalogue);
    });
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await waitFor(() => expect(document.querySelector(".eaos-admin-shell")).toBeTruthy());
    expect(screen.queryByRole("heading", { name: "Admin experience" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Restore application defaults" })).toBeNull();
    expect(screen.queryByLabelText("Visual treatment")).toBeNull();
    await user.click(await screen.findByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    expect(screen.getByRole("combobox", { name: "Admin Layout" })).toBeTruthy();
    expect(screen.getByRole("combobox", { name: "Theme Mode" })).toBeTruthy();
    expect(screen.getByRole("combobox", { name: "Theme" })).toBeTruthy();
    expect(screen.getByRole("slider", { name: "Typography" })).toBeTruthy();
    expect(screen.getByRole("slider", { name: /Interface Zoom/ })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Admin experience" })).toBeNull();
  });

  it("applies interface zoom immediately, resets to 100%, and keeps typography independent", async () => {
    const user = userEvent.setup();
    localStorage.removeItem("eaos.application.favourites.v1");
    localStorage.removeItem("eaos.user-settings.cache.v1");
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north")} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await user.click(await screen.findByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    const shell = document.querySelector(".eaos-admin-shell") as HTMLElement;
    expect(shell.getAttribute("data-interface-zoom")).toBe("100");
    expect(shell.style.zoom || shell.style.getPropertyValue("zoom")).toBeTruthy();

    const zoom = screen.getByRole("slider", { name: /Interface Zoom/ });
    fireEvent.change(zoom, { target: { value: "150" } });
    await waitFor(() => expect(shell.getAttribute("data-interface-zoom")).toBe("150"));
    expect(screen.getByRole("slider", { name: /Interface Zoom \(150%\)/ })).toBeTruthy();

    const typography = screen.getByRole("slider", { name: "Typography" });
    fireEvent.change(typography, { target: { value: "1.5" } });
    await waitFor(() => expect(shell.getAttribute("data-typography")).toBe("1.5"));
    expect(shell.getAttribute("data-interface-zoom")).toBe("150");

    await user.click(screen.getByRole("button", { name: "Reset to 100%" }));
    await waitFor(() => expect(shell.getAttribute("data-interface-zoom")).toBe("100"));
    expect(shell.getAttribute("data-typography")).toBe("1.5");
  });

  it("shows the application name, tenant context, subscription, and a working sign out", async () => {
    vi.stubGlobal("matchMedia", (query: string) => ({
      matches: false,
      media: query,
      addEventListener() {},
      removeEventListener() {}
    }));
    const history = createMemoryHistory("/applications/commerce/instances/dev-commerce-north");
    const user = userEvent.setup();
    render(<App history={history} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    await waitFor(() => expect(document.querySelector(".admin-context-title")?.textContent).toBe("Development Tenant"));
    expect(document.querySelector(".app-title")?.textContent).toBe("DruChi Commerce");
    const topbar = document.querySelector("[data-region='topbar']");
    expect(topbar?.textContent).toContain("DruChi Commerce");
    expect(topbar?.textContent).not.toContain("EAOS");
    expect(document.querySelector(".top-account-name")?.textContent).toBe("dev-operator");
    expect(document.querySelector(".admin-context-title")?.textContent).toBe("Development Tenant");
    expect(document.querySelector(".admin-context [aria-current='page']")?.textContent).toBe("DruChi Commerce");
    const shell = document.querySelector(".eaos-admin-shell") as HTMLElement;
    expect(shell.style.getPropertyValue("--admin-context-inset")).toBe("204px");
    expect(document.querySelector(".brand strong")?.textContent).toBe("Unavailable");
    expect(document.querySelector(".brand span")?.textContent).toBe("Subscription");
    expect(document.querySelector(".workspace-switch")).toBeNull();
    expect(screen.getByRole("button", { name: "Dashboard" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Collapse navigation" }));
    await waitFor(() => expect(shell.style.getPropertyValue("--admin-context-inset")).toBe("80px"));
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("button", { name: "Pin Right Panel" }));
    expect(screen.getByRole("button", { name: "Unpin Right Panel" }).getAttribute("aria-pressed")).toBe("true");
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    const lightSidebar = shell.style.getPropertyValue("--shell-sidebar-bg");
    await user.selectOptions(screen.getByRole("combobox", { name: "Theme Mode" }), "dark");
    await waitFor(() => expect(shell.getAttribute("data-appearance")).toBe("dark"));
    expect(shell.style.getPropertyValue("--shell-sidebar-bg")).not.toBe(lightSidebar);
    expect(shell.getAttribute("data-runtime-mode")).toBe("dark");
    await user.click(screen.getByRole("button", { name: "Account menu" }));
    await user.click(screen.getByRole("menuitem", { name: "Sign out" }));
    await waitFor(() => expect(history.getPath()).toBe("/"));
    vi.unstubAllGlobals();
  });

  it("opens the entity workspace from the server catalogue and ignores browser authority", async () => {
    const openSpy = vi.spyOn(window, "open").mockReturnValue(null);
    window.history.pushState({}, "", "/applications/commerce/instances/dev-commerce-north/workspace?tenantId=browser-tenant&access_token=secret");
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north/workspace?tenantId=browser-tenant&access_token=secret")} fetchImpl={fetchOk(catalogue)} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" />);
    expect(await screen.findByRole("region", { name: "Entity workspace" })).toBeTruthy();
    expect(screen.getByText(/No production entity definitions are registered/)).toBeTruthy();
    expect(screen.queryByText("browser-tenant")).toBeNull();
    expect(screen.queryByText("secret")).toBeNull();
    expect(openSpy).not.toHaveBeenCalled();
    openSpy.mockRestore();
  });

  it("shows Layout Template on the commerce runtime shell and renders compact navigation icons", async () => {
    const user = userEvent.setup();
    const scope = layoutTemplateScopeId("commerce", "dev-commerce-north");
    let published = "classic-sidebar";
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes("/app-configurations") && (init?.method === "PUT" || init?.method === "POST")) {
        published = "compact-sidebar";
        return json({ id: "saved-layout", eTag: "etag-next", value: published }, init.method === "POST" ? 201 : 200);
      }
      if (url.includes("/app-configurations")) {
        return json({ items: [
          { id: "commerce-layout", eTag: "etag-commerce", key: "admin.layout.template", scopeType: "Feature", scopeId: scope, status: "Active", value: published }
        ] });
      }
      if (url.includes("/dashboard")) {
        return json({ applicationCode: "commerce", planName: "Silver", valuationMethod: "FIFO", productCount: 0, lowStockCount: 0, stockValue: "0.00", purchaseCount: 0, purchaseAmount: "0.00", salesCount: 0, salesAmount: "0.00", recent: [] });
      }
      if (url.includes("/runtime/instances/")) {
        return json({
          applicationCode: "commerce",
          activePlugins: ["product-catalogue", "inventory", "purchase", "sales"],
          permissions: [],
          entitlements: [],
          entities: [],
          menus: [
            menu("catalogue", "product-catalogue", "Product Catalogue", null, 10),
            menu("catalogue-products", "product-catalogue", "Products", "catalogue", 11, "products"),
            menu("inventory", "inventory", "Inventory", null, 20),
            menu("inventory-stock", "inventory", "Stock", "inventory", 21, "inventory"),
            menu("purchase", "purchase", "Purchase", null, 40),
            menu("purchase-orders", "purchase", "Purchase orders", "purchase", 41, "purchase-orders"),
            menu("sales", "sales", "Sales", null, 50),
            menu("sales-invoices", "sales", "Sales invoices", "sales", 51, "sales-invoices")
          ]
        });
      }
      return json(catalogue);
    });
    localStorage.removeItem("eaos.application.favourites.v1");
    const history = createMemoryHistory("/applications/commerce/instances/dev-commerce-north/app");
    const view = render(<App history={history} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" saasUrl="http://saas.test" />);
    expect(await screen.findByRole("heading", { name: "DruChi Commerce" })).toBeTruthy();
    expect(await screen.findByRole("button", { name: "Product Catalogue" })).toBeTruthy();
    for (const [label, icon] of [
      ["Dashboard", null],
      ["Product Catalogue", "product-catalogue"],
      ["Inventory", "inventory"],
      ["Purchase", "purchase"],
      ["Sales", "sales"]
    ] as const) {
      const item = screen.getByRole("button", { name: label });
      if (icon) {
        expect(item.querySelector(".eaos-nav-icon")?.getAttribute("data-navigation-icon")).toBe(icon);
        expect(item.querySelector(".eaos-nav-arrow")).toBeNull();
        expect(screen.getByRole("button", { name: `Expand ${label}` }).querySelector(".eaos-nav-arrow")).toBeTruthy();
      } else {
        expect(item.querySelector("svg")).toBeTruthy();
        expect(item.querySelector(".eaos-nav-arrow")).toBeNull();
      }
    }
    const infoPanel = screen.getByRole("button", { name: "Info panel" });
    if (infoPanel.getAttribute("aria-expanded") !== "true") fireEvent.click(infoPanel);
    await user.click(await screen.findByRole("tab", { name: "Settings" }));
    const labels = Array.from(document.querySelectorAll(".info-panel-section label")).map((label) => label.textContent);
    expect(labels).toEqual(["Admin Layout", "Theme Mode", "Theme", "Typography", "Interface Zoom (100%)"]);
    const layoutTemplate = screen.getByRole("combobox", { name: "Admin Layout" });
    expect(Array.from(layoutTemplate.querySelectorAll("option")).map((option) => option.textContent)).toEqual([
      "Classic Sidebar",
      "Compact Sidebar",
      "Horizontal Navigation",
      "Workspace Layout"
    ]);
    await user.selectOptions(layoutTemplate, "compact-sidebar");
    await waitFor(() => expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar"));
    installShellCss(await readShellCss());
    const rail = document.querySelector(".sidebar");
    expect(rail?.className).toContain("collapsed");
    expect(appliedWidth(rail as Element)).toBe("76px");
    expect(appliedWidth(screen.getByRole("button", { name: "Product Catalogue" }).querySelector("svg") as Element)).toBe("16px");
    expect(screen.getByRole("button", { name: "Product Catalogue" }).getAttribute("title")).toBe("Product Catalogue");
    await user.click(screen.getByRole("button", { name: "Expand navigation" }));
    expect(document.querySelector(".sidebar")?.className).not.toContain("collapsed");
    expect(appliedWidth(document.querySelector(".sidebar") as Element)).toBe("200px");
    view.unmount();
    localStorage.removeItem("eaos.application.favourites.v1");
    render(<App history={createMemoryHistory("/applications/commerce/instances/dev-commerce-north/app")} fetchImpl={fetchImpl as typeof fetch} studioUrl="http://localhost:5173" hostUrl="http://localhost:5000" saasUrl="http://saas.test" />);
    await waitFor(() => expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar"));
    localStorage.removeItem("eaos.application.favourites.v1");
    document.querySelector("style[data-shell-css='application-admin']")?.remove();
  });
});

function level(name: string) {
  const hierarchy = screen.getByRole("list", { name: "Active application context" });
  const item = hierarchy.querySelector(`[data-context-level="${name}"]`);
  if (!(item instanceof HTMLElement)) throw new Error(`Missing context level ${name}`);
  return within(item).getByText((_: string, element) => element?.tagName === "STRONG");
}

async function readShellCss(): Promise<string> {
  const fsModule = await import("node:" + "fs") as { readFileSync(path: string, encoding: "utf8"): string };
  const cwd = (globalThis as unknown as { process: { cwd(): string } }).process.cwd();
  return fsModule.readFileSync(`${cwd}/../../../shared/frontend/ui/src/universal-admin-shell.css`, "utf8");
}

function installShellCss(css: string) {
  const style = document.createElement("style");
  style.dataset.shellCss = "application-admin";
  style.textContent = css;
  document.head.appendChild(style);
}

function mediaMatches(condition: string): boolean {
  if (typeof window.matchMedia !== "function") return false;
  try { return window.matchMedia(condition).matches; } catch { return false; }
}

function appliedWidth(element: Element): string {
  const shell = element.closest(".eaos-admin-shell") as HTMLElement | null;
  const variable = shell?.style.getPropertyValue("--admin-sidebar-width").trim() || "200px";
  const best = { score: -1, order: 0, width: "" };
  let order = 0;
  const visit = (rules: CSSRuleList) => {
    for (const rule of Array.from(rules)) {
      if (rule instanceof CSSMediaRule) {
        if (mediaMatches(rule.conditionText)) visit(rule.cssRules);
        continue;
      }
      if (!(rule instanceof CSSStyleRule)) continue;
      const raw = rule.style.getPropertyValue("width").trim();
      if (!raw) continue;
      order += 1;
      let matches = false;
      try { matches = element.matches(rule.selectorText); } catch { matches = false; }
      if (!matches) continue;
      const score = selectorSpecificity(rule.selectorText);
      const width = raw.startsWith("var(--admin-sidebar-width") ? variable : raw;
      if (score > best.score || (score === best.score && order >= best.order)) {
        best.score = score;
        best.order = order;
        best.width = width;
      }
    }
  };
  for (const sheet of Array.from(document.styleSheets)) {
    try { visit(sheet.cssRules); } catch { /* unreadable sheet */ }
  }
  return best.width;
}

function selectorSpecificity(selector: string): number {
  const ids = selector.match(/#[\w-]+/g)?.length ?? 0;
  const classes = (selector.match(/\[[^\]]+\]|\.[\w-]+|:(?!not\b)[\w-]+/g) ?? []).length;
  const stripped = selector.replace(/#[\w-]+|\[[^\]]+\]|\.[\w-]+|::?[\w-]+(\([^)]*\))?/g, " ");
  const elements = stripped.split(/[\s>+~]+/).filter((part) => part && part !== "*").length;
  return ids * 100 + classes * 10 + elements;
}

function menu(id: string, pluginId: string, label: string, parentId: string | null, order: number, routeKey?: string) {
  return { id, pluginId, label, parentId, order, icon: pluginId, routeKey: routeKey ?? null, open: "list" };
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
  return vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => userSettingsOr(body, input, init)) as typeof fetch;
}

function userSettingsOr(fallback: unknown, input: RequestInfo | URL, init?: RequestInit): Response {
  const url = String(input);
  if (!url.includes("/user-settings")) return json(fallback);
  const method = (init?.method ?? "GET").toUpperCase();
  if (method === "PUT") {
    const parts = url.split("/user-settings/")[1]?.split("?")[0]?.split("/") ?? [];
    const category = decodeURIComponent(parts[0] ?? "appearance");
    const settingKey = decodeURIComponent(parts[1] ?? "unknown");
    const payload = JSON.parse(String(init?.body ?? "{}")) as { settingValue?: unknown };
    return json({
      id: 1,
      userId: "dev-operator",
      category,
      settingKey,
      settingValue: payload.settingValue,
      schemaVersion: 1,
      createdAt: "2026-12-18T00:00:00.000Z",
      updatedAt: "2026-12-18T00:00:00.000Z",
      rowVersion: "AAAA"
    });
  }
  if (method === "DELETE") return new Response(null, { status: 204 });
  return json({ settings: [] });
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json" }
  });
}
