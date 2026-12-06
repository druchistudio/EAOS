import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { tokenDictionary } from "@eaos/design-tokens";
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

  it("keeps the top bar, sidebar, main region and footer in separate scroll regions", () => {
    render(<App />);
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
    expect(layoutCss).toContain("flex: 0 0 48px");
    expect(layoutCss).toContain("overflow-y: auto");
    expect(layoutCss).toContain("overflow: auto");
    expect(layoutCss).toContain("flex: 0 0 28px");
    expect(layoutCss).toMatch(/html,\s*body,\s*#root\s*\{[^}]*overflow:\s*hidden/s);
    expect(layoutCss).toContain("overflow: hidden");
    expect(studioCss).not.toContain("max-width:1440px");
    expect(studioCss).toContain("max-width:none");
    expect(layoutCss).toContain("max-width: none");
    expect(layoutCss).toContain("padding: 12px");
    expect(layoutCss).not.toContain("padding: 34px");
    expect(layoutCss).toContain("flex: 0 0 320px");
    expect(layoutCss).toContain("@media (max-width: 900px)");
    expect(layoutCss).toContain("translateX(-105%)");
    expect(layoutCss).toContain("prefers-reduced-motion: reduce");
  });

  it("opens and closes the info panel from the top bar and the close button", async () => {
    const user = userEvent.setup();
    render(<App />);
    const toggle = screen.getByRole("button", { name: "Info panel" });
    expect(toggle.getAttribute("aria-pressed")).toBe("false");
    expect(document.getElementById("admin-info-panel")?.hasAttribute("hidden")).toBe(true);

    await user.click(toggle);
    expect(toggle.getAttribute("aria-pressed")).toBe("true");
    expect(document.getElementById("admin-info-panel")?.hasAttribute("hidden")).toBe(false);
    const tabNames = screen.getAllByRole("tab").map((tab) => tab.textContent);
    expect(tabNames).toEqual(["Quick Actions", "Settings", "Info"]);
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
    render(<App />);
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    expect(screen.getByRole("button", { name: /Open the Theme Designer/ })).toBeTruthy();
    expect(screen.getByRole("button", { name: /Added by a module/ })).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Import Data|Export CSV|New Report|Add User/ })).toBeNull();

    const actions = screen.getByRole("tab", { name: "Quick Actions" });
    actions.focus();
    await user.keyboard("{ArrowRight}");
    expect(screen.getByRole("tab", { name: "Settings" }).getAttribute("aria-selected")).toBe("true");
    expect(screen.getByText("Theme Mode")).toBeTruthy();
    expect(screen.getByRole("radio", { name: "Light" })).toBeTruthy();
    await user.keyboard("{ArrowRight}");
    expect(screen.getByRole("tab", { name: "Info" }).getAttribute("aria-selected")).toBe("true");
    expect(screen.getAllByText("DruChi Studio").length).toBeGreaterThan(0);
    expect(screen.getByText("This browser only")).toBeTruthy();
    expect(screen.getByText(STUDIO_RELEASE)).toBeTruthy();
    unregister();
  });

  it("applies saved themes and typography across the admin theme root and keeps canonical tokens", async () => {
    const user = userEvent.setup();
    render(<App />);
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    expect(screen.getByRole("radio", { name: "Light" })).toBeTruthy();
    expect(screen.getByRole("radio", { name: "Dark" })).toBeTruthy();
    expect(screen.getByRole("radio", { name: "System" })).toBeTruthy();
    expect(screen.getByLabelText("Admin Theme")).toBeTruthy();
    expect(screen.queryByLabelText("Application")).toBeNull();
    const themeSelect = screen.getByLabelText("Admin Theme");
    expect(themeSelect.textContent).toContain("EAOS Admin Default");

    await user.click(screen.getByRole("radio", { name: "Dark" }));
    const darkRoot = adminRoot();
    const layout = document.querySelector(".admin-layout");
    expect(darkRoot.getAttribute("data-theme")).toBe("admin");
    expect(layout?.getAttribute("data-appearance")).toBe("dark");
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
    expect(layoutCss).toContain("var(--eaos-role-navigation-text-size");

    await user.clear(screen.getByRole("spinbutton", { name: "Typography scale" }));
    await user.type(screen.getByRole("spinbutton", { name: "Typography scale" }), "1.6");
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
    render(<App />);
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    const theme = screen.getByLabelText("Admin Theme");
    expect((theme as HTMLSelectElement).value).toBe("eaos-admin-default");
    await user.click(screen.getByRole("radio", { name: "System" }));
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("dark");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-runtime-mode")).toBe("system");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-theme-definition")).toBe("eaos-admin-default");
    expect((theme as HTMLSelectElement).value).toBe("eaos-admin-default");
  });

  it("keeps the admin shell on the theme definition when prototype tokens differ", async () => {
    localStorage.setItem("eaos.studio.themeTokens.prototype.v1", JSON.stringify({ ...tokens, primary: "#112233" }));
    render(<App />);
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
    render(<App />);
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
    render(<App />);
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

  it("uses a drawer class below the compact breakpoint", async () => {
    stubMatchMedia(true);
    const user = userEvent.setup();
    render(<App />);
    await user.click(screen.getByRole("button", { name: "Open navigation" }));
    expect(document.querySelector(".admin-layout")?.className).toContain("is-nav-open");
    await user.click(screen.getByRole("button", { name: "Close navigation" }));
    expect(document.querySelector(".admin-layout")?.className).not.toContain("is-nav-open");
  });

  it("navigates from a quick action without closing the panel", async () => {
    const user = userEvent.setup();
    render(<App />);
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

  it("keeps the info panel body as its own scroll region", () => {
    render(<App />);
    fireEvent.click(screen.getByRole("button", { name: "Info panel" }));
    expect(document.querySelector("[data-region='info-panel-body']")).toBeTruthy();
    expect(layoutCss).toContain(".info-panel-body");
    expect(layoutCss).toMatch(/\.info-panel-body\s*\{[^}]*overflow:\s*auto/s);
  });
});
