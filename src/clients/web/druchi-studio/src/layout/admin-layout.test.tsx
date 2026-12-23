import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { tokenDictionary } from "@eaos/design-tokens";
import { layoutTemplateScopeId } from "@eaos/ui/layout";
import { ThemeProvider, useTheme } from "@eaos/ui";
import App from "../App";
import { AdminLayout } from "./AdminLayout";
import {
  ADMIN_LAYOUT_PREFERENCES_KEY,
  STUDIO_RELEASE,
  buildAdminContextOverrides,
  registerQuickActions,
  registerStatusItems,
  resetLayoutRegistries,
  type StudioThemeTokens
} from "./admin-preferences";

function readProjectFile(relativePath: string) {
  const candidates = [
    resolve(process.cwd(), relativePath),
    resolve(process.cwd(), "src/clients/web/druchi-studio", relativePath)
  ];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error(`Missing ${relativePath}`);
  return readFileSync(found, "utf8");
}

const layoutCss = readProjectFile("src/layout/admin-layout.css");
const shellCss = readProjectFile("../../../shared/frontend/ui/src/universal-admin-shell.css");
const studioCss = readProjectFile("src/styles.css");
const packageJson = JSON.parse(readProjectFile("package.json")) as { version: string };

const tokens: StudioThemeTokens = {
  primary: "#2563eb",
  accent: "#14b8a6",
  surface: "#ffffff",
  background: "#f5f7fb",
  radius: "12",
  font: "Inter"
};

function dictionaryValue(key: string) {
  return tokenDictionary.find((token) => token.key === key)?.value;
}

function renderAdminApp() {
  sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
  window.history.replaceState(null, "", "/admin");
  return render(<App />);
}

function adminRoot(): HTMLElement {
  const root = document.querySelector("[data-theme='admin']");
  if (!(root instanceof HTMLElement)) throw new Error("Missing admin theme root");
  return root;
}

function stubMatchMedia(matches: boolean) {
  vi.stubGlobal("matchMedia", (query: string) => ({
    matches,
    media: query,
    onchange: null,
    addListener() {},
    removeListener() {},
    addEventListener() {},
    removeEventListener() {},
    dispatchEvent() { return false; }
  }));
}

describe("Admin Layout shell", () => {
  beforeEach(() => {
    localStorage.clear();
    installFetch();
  });

  afterEach(() => {
    resetLayoutRegistries();
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  function installFetch() {
    vi.stubGlobal("fetch", vi.fn(async () => new Response(JSON.stringify({
      items: [],
      ownerScopes: [],
      page: 1,
      pageSize: 25,
      totalCount: 0
    }), { status: 200, headers: { "content-type": "application/json" } })));
  }

  it("changes the shared shell for each layout template", () => {
    expect(shellCss).toContain('[data-layout-template="horizontal-navigation"]');
    expect(shellCss).toContain('[data-layout-template="workspace-layout"]');
    expect(shellCss).toContain('[data-layout-template="compact-sidebar"]');
    expect(shellCss).toContain("width: var(--admin-sidebar-width, 200px)");
    expect(shellCss).toContain("width: 76px");
    expect(shellCss).toContain("flex: 0 0 48px");
    expect(shellCss).toContain("flex: 0 0 28px");
    expect(shellCss).toContain("100dvh");
    expect(layoutCss).not.toContain("flex: 0 0 48px");
    expect(layoutCss).not.toContain("width: var(--admin-sidebar-width, 200px)");
    expect(layoutCss).not.toContain("translateX(-105%)");
  });

  it("mounts the universal admin shell for studio and the signed-in SMP frame", () => {
    renderAdminApp();
    const shells = document.querySelectorAll("[data-shell='eaos-universal-admin']");
    expect(shells.length).toBe(1);
    expect(shells[0]?.getAttribute("data-application")).toBe("studio");
    expect(shells[0]?.className).toContain("admin-layout");
    expect(document.querySelector("[data-renderer='eaos-navigation']")).toBeTruthy();
    expect(document.querySelector("[data-region='topbar']")).toBeTruthy();
    expect(document.querySelector("[data-region='statusbar']")).toBeTruthy();
  });

  it("keeps the top bar, sidebar, main region and footer in separate scroll regions", () => {
    renderAdminApp();
    const layout = document.querySelector(".admin-layout");
    const topbar = document.querySelector("[data-region='topbar']");
    const sidebarScroll = document.querySelector("[data-region='sidebar-scroll']");
    const main = document.querySelector("[data-region='main']");
    const footer = document.querySelector("[data-region='statusbar']");
    expect(layout).toBeTruthy();
    expect(topbar?.parentElement).toBe(layout);
    expect(footer?.parentElement).toBe(layout);
    expect(main?.parentElement?.className).toContain("admin-workspace");
    expect(main?.contains(footer)).toBe(false);
    expect(main?.contains(topbar)).toBe(false);
    expect(sidebarScroll).toBeTruthy();
    expect(shellCss).toContain("flex: 0 0 48px");
    expect(shellCss).toContain("overflow-y: auto");
    expect(shellCss).toContain("overflow: auto");
    expect(shellCss).toContain("flex: 0 0 28px");
    expect(shellCss).toMatch(/html:has\(\.eaos-admin-shell\),\s*body:has\(\.eaos-admin-shell\)\s*\{[^}]*overflow:\s*hidden/s);
    expect(shellCss).toContain("overflow: hidden");
    expect(studioCss).not.toContain("max-width:1440px");
    expect(studioCss).not.toContain(".sidebar{");
    expect(studioCss).not.toContain(".topbar{");
    expect(studioCss).toContain(".welcome-card");
    expect(studioCss).toContain(".icon-btn");
    expect(shellCss).toContain("max-width: none");
    expect(shellCss).toContain("padding: 12px");
    expect(shellCss).not.toContain("padding: 34px");
    expect(shellCss).toContain("flex: 0 0 320px");
    expect(shellCss).toContain("@media (max-width: 900px)");
    expect(shellCss).toContain("translateX(-105%)");
    expect(shellCss).toContain("prefers-reduced-motion: reduce");
    expect(layoutCss).not.toContain("flex: 0 0 320px");
  });

  it("opens and closes the info panel from the top bar and the close button", async () => {
    const user = userEvent.setup();
    renderAdminApp();
    const toggle = screen.getByRole("button", { name: "Info panel" });
    expect(toggle.getAttribute("aria-pressed")).toBe("false");
    expect(document.getElementById("admin-info-panel")?.hasAttribute("hidden")).toBe(true);

    await user.click(toggle);
    expect(toggle.getAttribute("aria-pressed")).toBe("true");
    expect(document.getElementById("admin-info-panel")?.hasAttribute("hidden")).toBe(false);
    const tabNames = screen.getAllByRole("tab").map((tab) => tab.textContent);
    expect(tabNames).toEqual(["Favourites", "Settings", "Info"]);
    expect(screen.getByRole("heading", { name: "Info Panel" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "App Configuration", description: undefined })).toBeTruthy();

    await user.click(toggle);
    expect(toggle.getAttribute("aria-pressed")).toBe("false");
    expect(document.getElementById("admin-info-panel")?.hasAttribute("hidden")).toBe(true);

    await user.click(toggle);
    await user.click(screen.getByRole("button", { name: "Close info panel" }));
    expect(document.getElementById("admin-info-panel")?.hasAttribute("hidden")).toBe(true);
  });

  it("shows only implemented actions and moves between tabs with the keyboard", async () => {
    const user = userEvent.setup();
    const unregister = registerQuickActions([
      { id: "registered", label: "Registered action", description: "Added by a module.", onSelect() {} }
    ]);
    renderAdminApp();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    expect(screen.getByRole("button", { name: /Open the Theme Designer/ })).toBeTruthy();
    expect(screen.getByRole("button", { name: /Added by a module/ })).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Import Data|Export CSV|New Report|Add User/ })).toBeNull();

    const actions = screen.getByRole("tab", { name: "Favourites" });
    actions.focus();
    await user.keyboard("{ArrowRight}");
    expect(screen.getByRole("tab", { name: "Settings" }).getAttribute("aria-selected")).toBe("true");
    expect(screen.getByRole("combobox", { name: "Theme Mode" })).toBeTruthy();
    await user.keyboard("{ArrowRight}");
    expect(screen.getByRole("tab", { name: "Info" }).getAttribute("aria-selected")).toBe("true");
    expect(screen.getAllByText("DruChi Studio").length).toBeGreaterThan(0);
    expect(screen.getByText("This browser only")).toBeTruthy();
    expect(screen.getByText(STUDIO_RELEASE)).toBeTruthy();
    unregister();
  });

  it("applies saved themes and typography across the admin theme root and keeps canonical tokens", async () => {
    const user = userEvent.setup();
    renderAdminApp();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    expect(screen.queryByRole("heading", { name: "Appearance" })).toBeNull();
    expect(screen.queryByText(/Page typography/i)).toBeNull();
    expect(screen.queryByLabelText("Admin Theme")).toBeNull();
    const mode = screen.getByRole("combobox", { name: "Theme Mode" });
    expect(mode.textContent).toContain("Light");
    expect(mode.textContent).toContain("Dark");
    expect(mode.textContent).toContain("System");
    const themeSelect = screen.getByRole("combobox", { name: "Theme" });
    expect(themeSelect.textContent).toContain("EAOS Admin Default");
    const slider = screen.getByRole("slider", { name: "Typography" });
    expect(slider.getAttribute("min")).toBe("0.6");
    expect(slider.getAttribute("max")).toBe("3");
    expect(slider.getAttribute("step")).toBe("0.1");
    const lightShell = document.querySelector(".admin-layout") as HTMLElement;
    expect(lightShell.style.getPropertyValue("--shell-panel-header-bg").trim().toLowerCase()).toBe("#4c1d95");
    expect(lightShell.style.getPropertyValue("--shell-panel-header-fg").trim().toLowerCase()).toBe("#f5f3ff");
    expect(layoutCss).toContain("font-weight: var(--eaos-role-navigation-group-text-weight, 500)");
    expect(shellCss).toContain("var(--shell-panel-header-bg");

    await user.selectOptions(mode, "dark");
    const darkRoot = adminRoot();
    const layout = document.querySelector(".admin-layout");
    expect(darkRoot.getAttribute("data-theme")).toBe("admin");
    expect(layout?.getAttribute("data-appearance")).toBe("dark");
    expect((layout as HTMLElement).style.getPropertyValue("--shell-panel-header-bg").trim().toLowerCase()).toBe("#f5f3ff");
    expect((layout as HTMLElement).style.getPropertyValue("--shell-panel-header-fg").trim().toLowerCase()).toBe("#4c1d95");
    expect(layout?.getAttribute("data-runtime-mode")).toBe("dark");
    expect(layout?.getAttribute("data-theme-definition")).toBe("eaos-admin-default");
    expect(darkRoot.style.getPropertyValue("--color-background").trim()).toBe("#0f172a");
    expect(darkRoot.style.getPropertyValue("--color-surface").trim()).toBe("#1e293b");
    expect(darkRoot.style.getPropertyValue("--color-primary").trim()).toBe("#2563eb");
    expect(darkRoot.style.getPropertyValue("--color-background").trim()).not.toBe("#0f1724");
    expect((layout as HTMLElement).style.getPropertyValue("--color-foreground").trim()).toBe("#ffffff");
    expect(darkRoot.contains(document.querySelector("[data-region='statusbar']"))).toBe(true);
    expect(darkRoot.contains(document.querySelector("[data-region='topbar']"))).toBe(true);
    expect(darkRoot.contains(document.querySelector("[data-region='sidebar']"))).toBe(true);
    expect(layoutCss).toContain("var(--color-primary");
    expect(layoutCss).toContain("var(--color-surface");
    expect(layoutCss).toContain("var(--eaos-type-scale");
    expect(layoutCss).toContain("var(--eaos-role-page-header-text-size");
    expect(shellCss).toContain("var(--eaos-role-navigation-text-size");

    fireEvent.change(slider, { target: { value: "1.6" } });
    expect(adminRoot().style.getPropertyValue("--eaos-type-scale").trim()).toBe("1.6");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-typography")).toBe("1.6");
    expect(layoutCss).not.toContain("min-height: calc(36px * var(--admin-type-scale))");

    const stored = localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY);
    expect(stored).toContain("\"appearanceMode\":\"dark\"");
    expect(stored).toContain("\"themeDefinitionId\":\"eaos-admin-default\"");
    expect(stored).toContain("\"typographyScale\":1.6");
    expect(stored).not.toContain("typographyId");
    expect(dictionaryValue("primitive.color.blue")).toEqual({ kind: "color", value: "#2563eb" });
    expect(dictionaryValue("primitive.color.teal")).toEqual({ kind: "color", value: "#14b8a6" });
    expect(dictionaryValue("primitive.color.white")).toEqual({ kind: "color", value: "#ffffff" });
    expect(dictionaryValue("primitive.color.page")).toEqual({ kind: "color", value: "#f5f7fb" });
    expect(dictionaryValue("primitive.radius.sm")).toEqual({ kind: "radius", value: "6px" });
    expect(dictionaryValue("primitive.radius.md")).toEqual({ kind: "radius", value: "12px" });
    expect(dictionaryValue("primitive.radius.lg")).toEqual({ kind: "radius", value: "16px" });
    expect(tokenDictionary.some((token) => token.key === "typography.scale")).toBe(false);
  });

  it("resolves System from the device preference without changing the selected theme", async () => {
    stubMatchMedia(true);
    const user = userEvent.setup();
    renderAdminApp();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    const theme = screen.getByRole("combobox", { name: "Theme" });
    expect((theme as HTMLSelectElement).value).toBe("eaos-admin-default");
    await user.selectOptions(screen.getByRole("combobox", { name: "Theme Mode" }), "system");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("dark");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-runtime-mode")).toBe("system");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-theme-definition")).toBe("eaos-admin-default");
    expect((theme as HTMLSelectElement).value).toBe("eaos-admin-default");
  });

  it("keeps the admin shell on the theme definition when prototype tokens differ", async () => {
    localStorage.setItem("eaos.studio.themeTokens.prototype.v1", JSON.stringify({ ...tokens, primary: "#112233" }));
    renderAdminApp();
    expect(adminRoot().style.getPropertyValue("--color-primary").trim()).toBe("#2563eb");
    expect(localStorage.getItem("eaos.studio.themeTokens.prototype.v1")).toContain("#112233");
  });

  it("restores theme, typography and panel state from browser storage", async () => {
    localStorage.setItem(ADMIN_LAYOUT_PREFERENCES_KEY, JSON.stringify({
      themeId: "dark",
      typographyId: "lg",
      infoPanelOpen: true,
      infoPanelTab: "info",
      sidebarCollapsed: true
    }));
    renderAdminApp();
    expect(adminRoot().style.getPropertyValue("--eaos-type-scale").trim()).toBe("1.1");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("dark");
    expect(adminRoot().style.getPropertyValue("--color-background").trim()).toBe("#0f172a");
    expect(document.querySelector(".sidebar")?.className).toContain("collapsed");
    expect(screen.getByRole("tab", { name: "Info" }).getAttribute("aria-selected")).toBe("true");
    expect(screen.getByText("1.1x")).toBeTruthy();
    expect(localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY)).toContain("\"typographyId\":\"lg\"");
  });

  it("keeps an admin theme root distinct from a nested CMS provider", () => {
    function CmsProbe() {
      const theme = useTheme();
      return <span>{theme.context}:{theme.values["color.primary"]}</span>;
    }
    render(
      <AdminLayout section="Overview" groups={[]} onNavigate={() => {}} tokens={tokens} saved={false} quickActions={[]}>
        <ThemeProvider context="cms" mode="applied" contextOverrides={{ "color.primary": { kind: "color", value: "#7c3aed" } }}>
          <CmsProbe />
        </ThemeProvider>
      </AdminLayout>
    );
    expect(screen.getByText("cms:#7c3aed")).toBeTruthy();
    expect(adminRoot().style.getPropertyValue("--color-primary").trim()).toBe("#2563eb");
    expect(document.querySelectorAll("[data-theme='cms']").length).toBe(1);
    expect(document.querySelectorAll("[data-theme='admin']").length).toBe(1);
  });

  it("does not fabricate footer status and accepts registered status items", () => {
    const unregister = registerStatusItems([{ id: "custom", section: "middle", label: "Custom module status" }]);
    renderAdminApp();
    const footer = document.querySelector("[data-region='statusbar']");
    expect(footer?.textContent).toContain("DruChi Studio");
    expect(footer?.textContent).toContain("Overview");
    expect(footer?.textContent).toContain("Development");
    expect(footer?.textContent).toContain(`v${STUDIO_RELEASE}`);
    expect(footer?.textContent).toContain("Custom module status");
    expect(footer?.textContent).not.toContain("operational");
    expect(footer?.textContent).not.toContain("Synchron");
    expect(packageJson.version).toBe(STUDIO_RELEASE);
    unregister();
  });

  it("keeps a 200px sidebar and a single-open accordion", async () => {
    expect(shellCss).toMatch(/\.eaos-admin-shell \.sidebar\s*\{[^}]*width:\s*var\(--admin-sidebar-width,\s*200px\)/s);
    expect(shellCss).toMatch(/\.eaos-admin-shell \.sidebar\s*\{[^}]*flex:\s*0 0 var\(--admin-sidebar-width,\s*200px\)/s);
    expect(shellCss).toMatch(/\.eaos-admin-shell \.sidebar\.collapsed\s*\{[^}]*width:\s*76px/s);
    expect(shellCss).toContain("min(var(--admin-sidebar-width, 200px), 86vw)");
    expect(shellCss).toContain("translateX(-105%)");
    expect(shellCss).toContain("rotate(90deg)");
    expect(layoutCss).not.toMatch(/\.admin-layout \.sidebar\s*\{[^}]*width:\s*var\(--admin-sidebar-width,\s*200px\)/s);

    const user = userEvent.setup();
    window.history.pushState(null, "", "/admin");
    renderAdminApp();
    const workspace = screen.getByRole("button", { name: "WORKSPACE" });
    const platform = screen.getByRole("button", { name: "PLATFORM" });
    const customers = screen.getByRole("button", { name: "CUSTOMERS" });
    expect(workspace.getAttribute("aria-expanded")).toBe("true");
    expect(platform.getAttribute("aria-expanded")).toBe("false");
    expect(customers.getAttribute("aria-expanded")).toBe("false");
    expect(workspace.getAttribute("aria-controls")).toBe(document.getElementById(workspace.getAttribute("aria-controls") ?? "")?.id);
    expect(document.getElementById(workspace.getAttribute("aria-controls") ?? "")?.hasAttribute("hidden")).toBe(false);
    expect(document.getElementById(platform.getAttribute("aria-controls") ?? "")?.hasAttribute("hidden")).toBe(true);
    expect(screen.getByRole("button", { name: "Overview" }).getAttribute("aria-current")).toBe("page");
    expect(screen.queryByRole("button", { name: "Plugins" })).toBeNull();
    expect(workspace.querySelector(".nav-chevron")).toBeTruthy();
    expect(workspace.classList.contains("is-expanded")).toBe(true);
    expect(platform.classList.contains("is-expanded")).toBe(false);
    expect(screen.getByRole("button", { name: "Help & Documentation" }).querySelector(".nav-chevron")).toBeNull();
    expect(screen.getByRole("button", { name: "Help & Documentation" }).hasAttribute("aria-expanded")).toBe(false);
    expect(document.querySelectorAll(".nav-group[aria-expanded='true']").length).toBe(1);

    await user.click(platform);
    expect(platform.getAttribute("aria-expanded")).toBe("true");
    expect(platform.classList.contains("is-expanded")).toBe(true);
    expect(workspace.getAttribute("aria-expanded")).toBe("false");
    expect(workspace.classList.contains("is-expanded")).toBe(false);
    expect(customers.getAttribute("aria-expanded")).toBe("false");
    expect(screen.getByRole("button", { name: "Plugins" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Overview" })).toBeNull();
    expect(document.querySelectorAll(".nav-group[aria-expanded='true']").length).toBe(1);

    await user.click(platform);
    expect(platform.getAttribute("aria-expanded")).toBe("false");
    expect(platform.classList.contains("is-expanded")).toBe(false);
    expect(screen.queryByRole("button", { name: "Plugins" })).toBeNull();
    expect(document.querySelectorAll(".nav-group[aria-expanded='true']").length).toBe(0);

    platform.focus();
    await user.keyboard("{Enter}");
    expect(platform.getAttribute("aria-expanded")).toBe("true");
    await user.keyboard(" ");
    expect(platform.getAttribute("aria-expanded")).toBe("false");
    await user.keyboard("{Enter}");
    const plugins = screen.getByRole("button", { name: "Plugins" });
    await user.click(plugins);
    expect(plugins.getAttribute("aria-current")).toBe("page");
    expect(plugins.classList.contains("active")).toBe(true);
    expect(platform.getAttribute("aria-expanded")).toBe("true");
    expect(workspace.getAttribute("aria-expanded")).toBe("false");
  });

  it("expands the parent group for the current route", () => {
    window.history.pushState(null, "", "/tenants");
    renderAdminApp();
    const customers = screen.getByRole("button", { name: "CUSTOMERS" });
    expect(customers.getAttribute("aria-expanded")).toBe("true");
    expect(customers.classList.contains("is-expanded")).toBe(true);
    expect(screen.getByRole("button", { name: "Tenants" }).getAttribute("aria-current")).toBe("page");
    expect(screen.getByRole("button", { name: "Application Instances" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "WORKSPACE" }).getAttribute("aria-expanded")).toBe("false");
    expect(screen.queryByRole("button", { name: "Overview" })).toBeNull();
    expect(document.querySelectorAll(".nav-group[aria-expanded='true']").length).toBe(1);
    window.history.pushState(null, "", "/");
  });

  it("uses a drawer class below the compact breakpoint", async () => {
    stubMatchMedia(true);
    const user = userEvent.setup();
    renderAdminApp();
    await user.click(screen.getByRole("button", { name: "Open navigation" }));
    expect(document.querySelector(".admin-layout")?.className).toContain("is-nav-open");
    expect(screen.getByRole("button", { name: "WORKSPACE" }).getAttribute("aria-expanded")).toBe("true");
    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    expect(screen.getByRole("button", { name: "PLATFORM" }).getAttribute("aria-expanded")).toBe("true");
    expect(screen.getByRole("button", { name: "WORKSPACE" }).getAttribute("aria-expanded")).toBe("false");
    expect(screen.getByRole("button", { name: "Plugins" })).toBeTruthy();
    expect(document.querySelector(".admin-layout")?.className).toContain("is-nav-open");
    await user.click(screen.getByRole("button", { name: "Close navigation" }));
    expect(document.querySelector(".admin-layout")?.className).not.toContain("is-nav-open");
  });

  it("navigates from a quick action without closing the panel", async () => {
    const user = userEvent.setup();
    renderAdminApp();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("button", { name: /Open the application workbench/ }));
    expect(screen.getByRole("heading", { name: "Applications" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Info panel" }).getAttribute("aria-pressed")).toBe("true");
  });

  it("builds dark overrides without replacing canonical primary or accent", () => {
    const dark = buildAdminContextOverrides("dark", { ...tokens, primary: "#112233", accent: "#abcdef" });
    expect(dark["color.primary"]).toBeUndefined();
    expect(dark["color.accent"]).toBeUndefined();
    expect(dark["typography.scale"]).toBeUndefined();
    const studio = buildAdminContextOverrides("studio", { ...tokens, primary: "#112233" });
    expect(studio["color.primary"]).toEqual({ kind: "color", value: "#112233" });
    expect(studio["typography.scale"]).toBeUndefined();
  });

  it("uses one navigation engine for every layout template", async () => {
    const templates = ["classic-sidebar", "compact-sidebar", "horizontal-navigation", "workspace-layout"] as const;
    const scopeId = layoutTemplateScopeId("studio");
    for (const layoutTemplateId of templates) {
      vi.stubGlobal("fetch", vi.fn(async () => new Response(JSON.stringify({
        items: [{
          id: "layout-1",
          eTag: "etag-1",
          key: "admin.layout.template",
          scopeType: "Feature",
          scopeId,
          status: "Active",
          value: layoutTemplateId
        }]
      }), { status: 200, headers: { "content-type": "application/json" } })));
      const view = renderAdminApp();
      await waitFor(() => expect(document.querySelector(".admin-layout")?.getAttribute("data-layout-template")).toBe(layoutTemplateId));
      expect(document.querySelector(".admin-layout")?.getAttribute("data-navigation-placement")).toBe(
        layoutTemplateId === "horizontal-navigation" ? "horizontal" : layoutTemplateId === "classic-sidebar" ? "sidebar" : "rail"
      );
      expect(document.querySelectorAll("[data-renderer='eaos-navigation']").length).toBe(1);
      expect(document.querySelector("[data-engine='menu']")?.getAttribute("data-renderer")).toBe("eaos-navigation");
      if (layoutTemplateId === "horizontal-navigation") {
        expect(document.querySelector("[data-renderer='eaos-navigation']")?.getAttribute("data-orientation")).toBe("horizontal");
      }
      if (layoutTemplateId === "compact-sidebar" || layoutTemplateId === "workspace-layout") {
        expect(document.querySelector(".sidebar")?.className).toContain("collapsed");
        expect(screen.getByRole("button", { name: "Overview" }).getAttribute("title")).toBe("Overview");
      }
      view.unmount();
    }
  });

  it("previews a draft immediately and does not replace the published template when publish fails", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = init?.method ?? "GET";
      if (method === "POST" || method === "PUT") return new Response("no", { status: 500 });
      return new Response(JSON.stringify({ items: [] }), { status: 200, headers: { "content-type": "application/json" } });
    }));
    renderAdminApp();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    await user.selectOptions(screen.getByRole("combobox", { name: "Layout template" }), "horizontal-navigation");
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("horizontal-navigation");
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-navigation-placement")).toBe("horizontal");
    expect(document.querySelectorAll("[data-renderer='eaos-navigation']").length).toBe(1);
    expect(document.querySelector("[data-appearance]")?.getAttribute("data-appearance")).toBe("light");
    expect(JSON.parse(localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY) ?? "{}").layoutTemplateId).toBe("classic-sidebar");
    await user.click(screen.getByRole("button", { name: "Publish layout" }));
    expect((await screen.findByRole("alert")).textContent).toBe("The layout template was not published.");
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("horizontal-navigation");
    expect(JSON.parse(localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY) ?? "{}").layoutTemplateId).toBe("classic-sidebar");
    await user.click(screen.getByRole("button", { name: "Revert layout" }));
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("classic-sidebar");
    vi.stubGlobal("fetch", vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const method = init?.method ?? "GET";
      if (method === "POST" || method === "PUT") {
        return new Response(JSON.stringify({ id: "layout-9", eTag: "etag-9", value: "compact-sidebar" }), {
          status: 201,
          headers: { "content-type": "application/json", ETag: "etag-9" }
        });
      }
      return new Response(JSON.stringify({ items: [] }), { status: 200, headers: { "content-type": "application/json" } });
    }));
    await user.selectOptions(screen.getByRole("combobox", { name: "Layout template" }), "compact-sidebar");
    expect(document.querySelector(".sidebar")?.className).toContain("collapsed");
    await user.click(screen.getByRole("button", { name: "Publish layout" }));
    await waitFor(() => expect(JSON.parse(localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY) ?? "{}").layoutTemplateId).toBe("compact-sidebar"));
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar");
    expect(screen.getByText("This preview matches the published layout.")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "App Configuration" }));
    expect(screen.getByRole("heading", { name: "App Configuration" })).toBeTruthy();
    expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe("compact-sidebar");
    expect(document.querySelector("[data-appearance]")?.getAttribute("data-appearance")).toBe("light");
  });

  it("keeps the horizontal right panel on the workspace row", () => {
    const horizontal = shellCss.slice(shellCss.indexOf('[data-layout-template="horizontal-navigation"] .admin-workspace'));
    expect(horizontal).toContain("grid-template-columns: minmax(0, 1fr) auto");
    expect(horizontal).toContain("grid-template-rows: 48px minmax(0, 1fr)");
    expect(horizontal).not.toMatch(/\[data-layout-template="horizontal-navigation"\] \.admin-workspace\s*\{[^}]*flex-direction:\s*column/s);
    expect(shellCss).toMatch(/\[data-layout-template="horizontal-navigation"\] \.admin-main\s*\{[^}]*grid-row:\s*2/s);
    expect(shellCss).toMatch(/\[data-layout-template="horizontal-navigation"\] \.admin-info-panel\s*\{[^}]*grid-row:\s*2/s);
    expect(shellCss).toMatch(/\[data-layout-template="horizontal-navigation"\] \.sidebar[\s\S]*?height:\s*48px/);
    expect(shellCss).toMatch(/\[data-layout-template="horizontal-navigation"\] \.sidebar[\s\S]*?max-height:\s*48px/);
    expect(shellCss).toMatch(/\.eaos-admin-shell \.sidebar\s*\{[^}]*width:\s*var\(--admin-sidebar-width,\s*200px\)/s);
    expect(shellCss).toMatch(/\[data-layout-template="compact-sidebar"\] \.sidebar\.collapsed,\s*\.eaos-admin-shell\[data-layout-template="workspace-layout"\] \.sidebar\.collapsed\s*\{[^}]*width:\s*76px/s);
    expect(shellCss).toMatch(/grid-template-columns:\s*minmax\(calc\(var\(--admin-context-inset, 204px\) - var\(--admin-topbar-inline-pad, 12px\)\), max-content\)/);
    expect(shellCss).toMatch(/\[data-layout-template="compact-sidebar"\] \.admin-info-panel\s*\{[^}]*position:\s*absolute/s);
    expect(shellCss).toMatch(/\.admin-main[\s\S]*overflow:\s*auto/);
    expect(shellCss).toMatch(/\.info-panel-body\s*\{[^}]*overflow:\s*auto/s);
  });

  it("keeps the info panel body as its own scroll region", () => {
    renderAdminApp();
    fireEvent.click(screen.getByRole("button", { name: "Info panel" }));
    expect(document.querySelector("[data-region='info-panel-body']")).toBeTruthy();
    expect(shellCss).toContain(".info-panel-body");
    expect(shellCss).toMatch(/\.info-panel-body\s*\{[^}]*overflow:\s*auto/s);
    expect(layoutCss).not.toMatch(/\.info-panel-body\s*\{[^}]*overflow:\s*auto/s);
  });
});
