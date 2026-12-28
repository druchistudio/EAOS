import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { shellNavigationPlacement } from "@eaos/ui/layout";
import {
  ApplicationRuntimeHost,
  registrationByCode,
  resolveApiBaseUrl,
  resolveApplicationRuntime
} from "@eaos/ui/runtime";

function fixtureRegistration() {
  const registration = registrationByCode("fixture");
  return {
    ...registration,
    navigationPresentation: "accordion" as const,
    navigation: [{
      id: "work",
      label: "Work",
      items: [{ id: "home", label: "Home", path: "/fixture" }]
    }],
    routes: [{ id: "home", path: "/fixture" }]
  };
}

describe("universal admin shell runtime", () => {
  it("resolves an empty host URL to the page origin", () => {
    expect(resolveApiBaseUrl("", "http://127.0.0.1:5174")).toBe("http://127.0.0.1:5174");
    expect(resolveApiBaseUrl("http://localhost:5000/", "http://127.0.0.1:5174")).toBe("http://localhost:5000");
  });

  it("uses classic sidebar, the platform theme, and an empty navigation state by default", () => {
    const resolved = resolveApplicationRuntime({
      identity: { code: "future", displayName: "Future Application" },
      navigationPresentation: "tree",
      navigation: [],
      routes: [],
      layoutTemplateId: "not-a-template",
      themeId: " "
    });
    expect(resolved.layoutTemplateId).toBe("classic-sidebar");
    expect(resolved.themeId).toBe("eaos-admin-default");
    expect(resolved.navigationEmpty).toBe(true);
    expect(resolved.panel).toBe(false);
  });

  it("mounts one shell for a fixture registration without a custom shell", () => {
    const fixture = fixtureRegistration();
    render(
      <ApplicationRuntimeHost registration={fixture} onSignOut={() => undefined}>
        <p>Fixture workspace</p>
      </ApplicationRuntimeHost>
    );
    expect(document.querySelectorAll("[data-shell='eaos-universal-admin']").length).toBe(1);
    expect(document.querySelector("[data-runtime-host='eaos-application-runtime']")).toBeTruthy();
    expect(document.querySelectorAll("[data-region='topbar']").length).toBe(1);
    expect(document.querySelectorAll(".sidebar").length).toBe(1);
    expect(document.querySelectorAll("[data-region='statusbar']").length).toBe(1);
    expect(document.querySelectorAll("[data-region='main']").length).toBe(1);
    expect(document.querySelector("[data-renderer='eaos-navigation']")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Search anything" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Notifications" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Help" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Info panel" })).toBeNull();
    expect(screen.getByRole("button", { name: "Account menu" })).toBeTruthy();
    expect(screen.getByText("Fixture workspace")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Home" })).toBeTruthy();
    const shell = document.querySelector("[data-shell='eaos-universal-admin']") as HTMLElement;
    expect(shell.getAttribute("data-application")).toBe("fixture");
    expect(shell.style.getPropertyValue("--admin-topbar-height")).toBe("48px");
    expect(shell.style.getPropertyValue("--admin-footer-height")).toBe("28px");
    expect(shell.style.getPropertyValue("--admin-sidebar-width")).toBe("200px");
    expect(shell.style.getPropertyValue("--admin-content-padding")).toBe("12px");
    expect(document.querySelector("[data-region='main']")?.getAttribute("style")).toContain("min-width: 0");
    expect(document.querySelector(".eaos-admin-shell .content")).toBeTruthy();
    expect(document.querySelector(".content")?.getAttribute("class")).toContain("content");
  });

  it("gives every registration the same shell without an application shell implementation", () => {
    for (const registration of ["commerce", "academy", "smp", "studio", "fixture"].map((code) => registrationByCode(code))) {
      const view = render(
        <ApplicationRuntimeHost registration={registration} onSignOut={() => undefined}>
          <p>{registration.identity.displayName} workspace</p>
        </ApplicationRuntimeHost>
      );
      const shells = document.querySelectorAll("[data-shell='eaos-universal-admin']");
      expect(shells.length).toBe(1);
      expect(shells[0]?.getAttribute("data-application")).toBe(registration.identity.code);
      expect(shells[0]?.getAttribute("data-runtime-host")).toBe("eaos-application-runtime");
      expect(document.querySelectorAll("[data-region='topbar']").length).toBe(1);
      expect(document.querySelectorAll(".sidebar[data-navigation-host='eaos-navigation']").length).toBe(1);
      expect(document.querySelectorAll("[data-region='statusbar']").length).toBe(1);
      expect(document.querySelectorAll("[data-region='main']").length).toBe(1);
      expect(screen.getByText(`${registration.identity.displayName} workspace`)).toBeTruthy();
      const resolved = resolveApplicationRuntime(registration);
      if (resolved.navigationEmpty) {
        expect(screen.getByRole("status").textContent).toContain(registration.identity.displayName);
      } else {
        expect(document.querySelector("[data-renderer='eaos-navigation']")).toBeTruthy();
      }
      if (resolved.panel) expect(screen.getByRole("button", { name: "Info panel" })).toBeTruthy();
      else expect(screen.queryByRole("button", { name: "Info panel" })).toBeNull();
      view.unmount();
    }
  });

  it("keeps tree navigation collapsed until a node is opened", () => {
    render(
      <ApplicationRuntimeHost
        registration={{
          identity: { code: "future", displayName: "Future Application", mark: "F" },
          navigationPresentation: "tree",
          navigation: [{
            id: "catalogue",
            label: "Catalogue",
            items: [{
              id: "products",
              label: "Products",
              children: [{ id: "stock", label: "Stock", path: "/future/stock" }]
            }]
          }],
          routes: [{ id: "stock", path: "/future/stock" }],
          permissions: ["catalogue.read"]
        }}
      >
        <p>Future workspace</p>
      </ApplicationRuntimeHost>
    );
    const disclosure = document.querySelector(".eaos-nav-arrow");
    expect(disclosure?.getAttribute("data-direction")).toBe("right");
    expect(screen.queryByRole("button", { name: "Stock" })).toBeNull();
    expect(document.querySelectorAll("[data-shell='eaos-universal-admin']").length).toBe(1);
  });

  it("renders each template through the same shell", () => {
    const fixture = registrationByCode("fixture");
    for (const templateId of ["classic-sidebar", "compact-sidebar", "horizontal-navigation", "workspace-layout"] as const) {
      const view = render(
        <ApplicationRuntimeHost registration={fixture} templateId={templateId} currentPath="/fixture" onSignOut={() => undefined}>
          <p>Fixture workspace</p>
        </ApplicationRuntimeHost>
      );
      const shell = document.querySelector("[data-shell='eaos-universal-admin']");
      expect(shell?.getAttribute("data-layout-template")).toBe(templateId);
      expect(shell?.getAttribute("data-navigation-placement")).toBe(shellNavigationPlacement(templateId));
      expect(document.querySelectorAll("[data-region='topbar']").length).toBe(1);
      expect(document.querySelectorAll("[data-region='statusbar']").length).toBe(1);
      expect(document.querySelectorAll("[data-renderer='eaos-navigation']").length).toBe(1);
      expect(document.querySelectorAll("[data-shell='eaos-universal-admin']").length).toBe(1);
      expect(screen.getByText("Fixture workspace")).toBeTruthy();
      const sidebar = document.querySelector(".sidebar");
      if (templateId === "horizontal-navigation") {
        expect(document.querySelector("[data-renderer='eaos-navigation']")?.getAttribute("data-orientation")).toBe("horizontal");
        expect(sidebar?.className).not.toContain("collapsed");
      } else if (templateId === "compact-sidebar" || templateId === "workspace-layout") {
        expect(sidebar?.className).toContain("collapsed");
        expect(screen.getByRole("button", { name: "Home" }).getAttribute("title")).toBe("Home");
      } else {
        expect(sidebar?.className).not.toContain("collapsed");
        expect(screen.getByRole("button", { name: "Home" }).textContent).toContain("Home");
      }
      view.unmount();
    }
  });

  it("opens horizontal submenus over the workspace without moving it", async () => {
    const user = userEvent.setup();
    const paths: string[] = [];
    const registration = {
      identity: { code: "fixture", displayName: "EAOS Fixture", mark: "F" },
      navigationPresentation: "accordion" as const,
      navigation: [{
        id: "work",
        label: "Work",
        items: [
          { id: "home", label: "Home", path: "/fixture" },
          {
            id: "catalogue",
            label: "Catalogue",
            children: [
              { id: "products", label: "Products", path: "/fixture/products" },
              { id: "stock", label: "Stock", children: [{ id: "bins", label: "Bins", path: "/fixture/bins" }] }
            ]
          }
        ]
      }, {
        id: "platform",
        label: "Platform",
        items: [{ id: "settings", label: "Settings", path: "/fixture/settings" }]
      }],
      routes: [],
      panel: false
    };
    function box(selector: string) {
      const rect = document.querySelector(selector)!.getBoundingClientRect();
      return { top: rect.top, left: rect.left, width: rect.width, height: rect.height };
    }
    const view = render(
      <ApplicationRuntimeHost registration={registration} templateId="horizontal-navigation" currentPath="/fixture" onNavigate={(path) => paths.push(path)}>
        <p>Fixture workspace</p>
      </ApplicationRuntimeHost>
    );
    const main = document.querySelector("[data-region='main']") as HTMLElement;
    const bar = document.querySelector(".sidebar") as HTMLElement;
    main.scrollTop = 24;
    const beforeBar = box(".sidebar");
    const beforeMain = box("[data-region='main']");
    expect(screen.queryByRole("button", { name: "Home" })).toBeNull();
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();

    await user.click(screen.getByRole("button", { name: "Work" }));
    const overlay = document.querySelector(".eaos-nav-overlay");
    expect(overlay).toBeTruthy();
    expect(bar.contains(overlay)).toBe(false);
    expect(main.contains(overlay)).toBe(false);
    expect(overlay?.parentElement).toBe(document.body);
    expect(box(".sidebar")).toEqual(beforeBar);
    expect(box("[data-region='main']")).toEqual(beforeMain);
    expect(main.scrollTop).toBe(24);
    expect(screen.getByRole("button", { name: "Home" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Platform" }));
    expect(screen.queryByRole("button", { name: "Home" })).toBeNull();
    expect(screen.getByRole("button", { name: "Settings" })).toBeTruthy();
    expect(box(".sidebar")).toEqual(beforeBar);
    expect(box("[data-region='main']")).toEqual(beforeMain);

    await user.click(screen.getByRole("button", { name: "Work" }));
    await user.click(screen.getByRole("button", { name: "Catalogue" }));
    expect(document.querySelectorAll(".eaos-nav-overlay").length).toBe(2);
    expect(screen.getByRole("button", { name: "Stock" })).toBeTruthy();
    expect(box("[data-region='main']")).toEqual(beforeMain);
    await user.click(screen.getByRole("button", { name: "Stock" }));
    expect(document.querySelectorAll(".eaos-nav-overlay").length).toBe(3);
    expect(screen.getByRole("button", { name: "Bins" })).toBeTruthy();
    expect(box(".sidebar")).toEqual(beforeBar);
    expect(box("[data-region='main']")).toEqual(beforeMain);
    expect(main.scrollTop).toBe(24);

    await user.click(screen.getByRole("button", { name: "Work" }));
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(box("[data-region='main']")).toEqual(beforeMain);

    await user.click(screen.getByRole("button", { name: "Work" }));
    await user.keyboard("{Escape}");
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Work" }));

    await user.click(screen.getByRole("button", { name: "Work" }));
    await user.click(document.body);
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();

    await user.click(screen.getByRole("button", { name: "Work" }));
    await user.click(screen.getByRole("button", { name: "Home" }));
    expect(paths).toEqual(["/fixture"]);
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(main.scrollTop).toBe(24);
    await user.click(screen.getByRole("button", { name: "Work" }));
    view.rerender(
      <ApplicationRuntimeHost registration={registration} templateId="horizontal-navigation" currentPath="/fixture/settings" onNavigate={(path) => paths.push(path)}>
        <p>Fixture workspace</p>
      </ApplicationRuntimeHost>
    );
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(main.scrollTop).toBe(24);
    await user.click(screen.getByRole("button", { name: "Work" }));
    await user.keyboard("{ArrowDown}");
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Home" }));
    await user.keyboard("{ArrowDown}");
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Catalogue" }));
    await user.keyboard("{ArrowRight}");
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Products" }));
    await user.keyboard("{ArrowLeft}");
    expect(screen.queryByRole("button", { name: "Products" })).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Catalogue" }));
    await user.keyboard("{Escape}");
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Work" }));
    expect(box(".sidebar")).toEqual(beforeBar);
    expect(box("[data-region='main']")).toEqual(beforeMain);
    view.unmount();

    const classic = render(
      <ApplicationRuntimeHost registration={registration} templateId="classic-sidebar" currentPath="/fixture">
        <p>Fixture workspace</p>
      </ApplicationRuntimeHost>
    );
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(document.querySelector(".sidebar")?.contains(screen.getByRole("button", { name: "Work" }))).toBe(true);
    expect(screen.getByRole("button", { name: "Work" }).getAttribute("aria-expanded")).toBe("true");
    expect(document.querySelector(".sidebar")?.contains(screen.getByRole("button", { name: "Home" }))).toBe(true);
    classic.unmount();

    for (const templateId of ["compact-sidebar", "workspace-layout"] as const) {
      const rail = render(
        <ApplicationRuntimeHost registration={registration} templateId={templateId} currentPath="/fixture">
          <p>Fixture workspace</p>
        </ApplicationRuntimeHost>
      );
      expect(document.querySelector("[data-navigation-placement]")?.getAttribute("data-navigation-placement")).toBe("rail");
      expect(document.querySelector(".sidebar")?.className).toContain("collapsed");
      expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
      expect(document.querySelector(".sidebar")?.contains(screen.getByRole("button", { name: "Home" }))).toBe(true);
      rail.unmount();
    }
  });

  it("places the horizontal right panel beside the workspace", async () => {
    const user = userEvent.setup();
    const registration = {
      identity: { code: "fixture", displayName: "EAOS Fixture", mark: "F" },
      navigationPresentation: "accordion" as const,
      navigation: [{
        id: "work",
        label: "Work",
        items: [{ id: "home", label: "Home", path: "/fixture" }]
      }, {
        id: "platform",
        label: "Platform",
        items: [{ id: "settings", label: "Settings", path: "/fixture/settings" }]
      }],
      routes: [],
      panel: true
    };
    const panel = (
      <div className="info-panel-body" data-region="info-panel-body">
        <p>Panel details</p>
      </div>
    );
    function box(selector: string) {
      const rect = document.querySelector(selector)!.getBoundingClientRect();
      return { top: rect.top, left: rect.left, width: rect.width, height: rect.height };
    }
    const closed = render(
      <ApplicationRuntimeHost registration={registration} templateId="horizontal-navigation" currentPath="/fixture" showPanel infoOpen={false} panel={panel}>
        <p>Fixture workspace</p>
      </ApplicationRuntimeHost>
    );
    const workspace = document.querySelector("[data-region='workspace']") as HTMLElement;
    const main = document.querySelector("[data-region='main']") as HTMLElement;
    const panelEl = document.querySelector("[data-region='info-panel']") as HTMLElement;
    expect(panelEl.hasAttribute("hidden")).toBe(true);
    expect(main.parentElement).toBe(workspace);
    expect(panelEl.parentElement).toBe(workspace);
    expect(main.contains(panelEl)).toBe(false);
    expect(main.compareDocumentPosition(panelEl) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    closed.unmount();

    const view = render(
      <ApplicationRuntimeHost registration={registration} templateId="horizontal-navigation" currentPath="/fixture" showPanel infoOpen panel={panel}>
        <p>Fixture workspace</p>
      </ApplicationRuntimeHost>
    );
    const openMain = document.querySelector("[data-region='main']") as HTMLElement;
    const openPanel = document.querySelector("[data-region='info-panel']") as HTMLElement;
    const openWorkspace = document.querySelector("[data-region='workspace']") as HTMLElement;
    const body = document.querySelector("[data-region='info-panel-body']") as HTMLElement;
    expect(openPanel.hasAttribute("hidden")).toBe(false);
    expect(openPanel.parentElement).toBe(openWorkspace);
    expect(openMain.nextElementSibling).toBe(openPanel);
    openMain.scrollTop = 36;
    body.scrollTop = 14;
    expect(openMain.scrollTop).toBe(36);
    expect(body.scrollTop).toBe(14);
    const beforeMain = box("[data-region='main']");
    const beforePanel = box("[data-region='info-panel']");
    const beforeBar = box(".sidebar");
    await user.click(screen.getByRole("button", { name: "Work" }));
    expect(document.querySelector(".eaos-nav-overlay")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Platform" }));
    expect(screen.getByRole("button", { name: "Settings" })).toBeTruthy();
    await user.keyboard("{Escape}");
    expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
    expect(box("[data-region='main']")).toEqual(beforeMain);
    expect(box("[data-region='info-panel']")).toEqual(beforePanel);
    expect(box(".sidebar")).toEqual(beforeBar);
    expect(openMain.scrollTop).toBe(36);
    expect(body.scrollTop).toBe(14);
    view.unmount();

    for (const templateId of ["classic-sidebar", "compact-sidebar", "workspace-layout"] as const) {
      const other = render(
        <ApplicationRuntimeHost registration={registration} templateId={templateId} currentPath="/fixture" showPanel infoOpen panel={panel}>
          <p>Fixture workspace</p>
        </ApplicationRuntimeHost>
      );
      const otherMain = document.querySelector("[data-region='main']") as HTMLElement;
      const otherPanel = document.querySelector("[data-region='info-panel']") as HTMLElement;
      expect(otherPanel.parentElement).toBe(otherMain.parentElement);
      expect(otherMain.contains(otherPanel)).toBe(false);
      expect(document.querySelector(".eaos-admin-shell")?.getAttribute("data-layout-template")).toBe(templateId);
      expect(document.querySelector(".eaos-nav-overlay")).toBeNull();
      other.unmount();
    }
  });

  it("provides neutral fallback registrations without a shared product registry", () => {
    const codes = ["commerce", "academy", "smp", "studio", "fixture"];
    const registrations = codes.map((code) => registrationByCode(code));
    expect(registrations.map((item) => item.identity.code)).toEqual(codes);
    for (const registration of registrations) {
      expect(registration.identity.displayName).toBe(registration.identity.code);
      expect(registration.navigationPresentation).toBe("tree");
      expect(registration.navigation).toEqual([]);
      expect(registration.routes).toEqual([]);
    }
  });
});
