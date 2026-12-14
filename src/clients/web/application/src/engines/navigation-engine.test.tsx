import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { filterNavigation, navigationItemActive, NavigationMenu, type NavigationGroup } from "@eaos/ui/navigation";
import { MenuEngine } from "./MenuList";
import type { RuntimeMenu } from "./types";

const groups: NavigationGroup[] = [
  {
    id: "workspace",
    label: "WORKSPACE",
    items: [
      { id: "home", label: "Overview", path: "/overview" },
      { id: "orders", label: "Orders", path: "/orders", badge: "3", children: [{ id: "drafts", label: "Drafts", path: "/orders/drafts" }] }
    ]
  },
  {
    id: "platform",
    label: "PLATFORM",
    items: [{ id: "plugins", label: "Plugins", path: "/plugins", permission: "plugin.read" }]
  }
];

describe("shared navigation engine", () => {
  it("filters permissions and matches nested routes", () => {
    const visible = filterNavigation(groups, { permissions: [] });
    expect(visible.flatMap((group) => group.items.map((item) => item.id))).toEqual(["home", "orders"]);
    expect(navigationItemActive({ path: "/orders", match: "prefix" }, "/orders/drafts")).toBe(true);
    expect(navigationItemActive({ path: "/orders", match: "exact" }, "/orders/drafts")).toBe(false);
  });

  it("keeps one accordion open and marks the active item", async () => {
    const user = userEvent.setup();
    render(<NavigationMenu accordion activeId="home" groups={groups} onSelect={() => undefined} />);
    expect(document.querySelector("[data-renderer='eaos-navigation']")).toBeTruthy();
    expect(screen.getByRole("button", { name: "WORKSPACE" }).getAttribute("aria-expanded")).toBe("true");
    expect(screen.getByRole("button", { name: "Overview" }).getAttribute("aria-current")).toBe("page");
    expect(screen.queryByRole("button", { name: "Plugins" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    expect(screen.getByRole("button", { name: "Plugins" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Overview" })).toBeNull();
  });

  it("renders runtime menus through the same engine", async () => {
    const user = userEvent.setup();
    const menus: RuntimeMenu[] = [
      { id: "group", pluginId: "catalogue", label: "Catalogue", parentId: null, order: 1, open: "list" },
      { id: "products", pluginId: "catalogue", label: "Products", parentId: "group", order: 1, routeKey: "products", open: "list", icon: "box" }
    ];
    render(<MenuEngine menus={menus} activeRoute="products" onOpen={() => undefined} />);
    const root = document.querySelector("[data-renderer='eaos-navigation']");
    expect(root?.getAttribute("data-engine")).toBe("menu");
    expect(screen.queryByRole("button", { name: "Products" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Expand Catalogue" }));
    expect(screen.getByRole("button", { name: "Products" }).className).toContain("active");
    expect(screen.getByRole("button", { name: "Products" }).getAttribute("data-icon")).toBe("box");
    expect(screen.queryByRole("button", { name: "Dashboard" })).toBeNull();
  });

  it("places Dashboard first when the application has a home route", async () => {
    const user = userEvent.setup();
    const homes: string[] = [];
    const menus: RuntimeMenu[] = [
      { id: "group", pluginId: "catalogue", label: "Catalogue", parentId: null, order: 1, open: "list" },
      { id: "products", pluginId: "catalogue", label: "Products", parentId: "group", order: 1, routeKey: "products", open: "list" }
    ];
    render(<MenuEngine menus={menus} onOpen={() => undefined} onHome={() => homes.push("home")} />);
    const dashboard = screen.getByRole("button", { name: "Dashboard" });
    expect(dashboard.getAttribute("aria-current")).toBe("page");
    const buttons = screen.getAllByRole("button").map((button) => button.textContent?.trim());
    expect(buttons[0]).toBe("Dashboard");
    expect(screen.getByRole("button", { name: "Expand Catalogue" })).toBeTruthy();
    await user.click(dashboard);
    expect(homes).toEqual(["home"]);
  });

  it("sorts items, shows badges, and keeps disabled items out of selection", () => {
    const selected: string[] = [];
    render(
      <NavigationMenu
        currentPath="/orders/drafts"
        groups={[{
          id: "sales",
          label: "Sales",
          items: [
            { id: "later", label: "Later", path: "/later", order: 2 },
            { id: "orders", label: "Orders", path: "/orders", order: 1, badge: "3", tooltip: "Open orders", children: [{ id: "drafts", label: "Drafts", path: "/orders/drafts" }] },
            { id: "locked", label: "Locked", path: "/locked", disabled: true, external: true, tooltip: "Requires a plan." }
          ]
        }]}
        onSelect={(item) => selected.push(item.id)}
      />
    );
    const buttons = screen.getAllByRole("button").map((button) => button.textContent);
    expect(buttons.indexOf("Orders3")).toBeLessThan(buttons.indexOf("Later"));
    const orders = screen.getAllByRole("button").find((button) => button.getAttribute("aria-current") === "page");
    expect(orders?.textContent).toContain("Orders");
    expect(screen.queryByRole("button", { name: "Drafts" })).toBeNull();
    expect(screen.getByText("3").className).toContain("eaos-nav-badge");
    expect(orders?.getAttribute("title")).toBe("Open orders");
    const locked = screen.getByRole("button", { name: "Locked" });
    expect(locked.hasAttribute("disabled")).toBe(true);
    expect(locked.getAttribute("data-external")).toBe("true");
    expect(locked.getAttribute("title")).toBe("Requires a plan.");
    locked.click();
    expect(selected).toEqual([]);
  });

  it("moves keyboard focus between visible items and labels a collapsed item", async () => {
    const user = userEvent.setup();
    const { rerender } = render(<NavigationMenu accordion activeId="home" groups={groups} onSelect={() => undefined} />);
    screen.getByRole("button", { name: "WORKSPACE" }).focus();
    await user.keyboard("{ArrowDown}");
    expect(document.activeElement?.getAttribute("aria-label")).toBe("Overview");
    await user.keyboard("{Home}");
    expect(document.activeElement?.getAttribute("aria-label") ?? document.activeElement?.textContent).toContain("WORKSPACE");
    rerender(<NavigationMenu accordion showLabels={false} forceExpanded activeId="home" groups={groups} onSelect={() => undefined} />);
    expect(screen.getByRole("button", { name: "Overview" }).getAttribute("title")).toBe("Overview");
    expect(screen.getByRole("button", { name: "Overview" }).textContent).toBe("");
  });

  it("expands one tree node at a time and keeps leaves without an arrow", async () => {
    const user = userEvent.setup();
    const selected: string[] = [];
    const { rerender } = render(
      <NavigationMenu
        activeId="drafts"
        currentPath="/orders/drafts"
        groups={[
          {
            id: "sales",
            label: "Sales",
            items: [
              { id: "orders", label: "Orders", path: "/orders", icon: <span data-icon-slot="orders" />, children: [{ id: "drafts", label: "Drafts", path: "/orders/drafts" }, { id: "nested", label: "Nested", children: [{ id: "held", label: "Held", path: "/orders/held" }] }] },
              { id: "stock", label: "Stock", children: [{ id: "bins", label: "Bins", path: "/bins" }] },
              { id: "later", label: "Later", path: "/later" }
            ]
          }
        ]}
        onSelect={(item) => selected.push(item.id)}
      />
    );
    expect(screen.queryByRole("button", { name: "Drafts" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Bins" })).toBeNull();
    expect(screen.queryByRole("button", { expanded: true })).toBeNull();
    const later = screen.getByRole("button", { name: "Later" });
    expect(later.closest(".eaos-nav-node")?.querySelector(".eaos-nav-arrow")).toBeNull();
    expect(later.hasAttribute("aria-expanded")).toBe(false);
    const ordersArrow = screen.getByRole("button", { name: "Expand Orders" });
    const ordersNode = ordersArrow.closest(".eaos-nav-node");
    expect(ordersNode?.firstElementChild).toBe(ordersArrow);
    expect(ordersArrow.querySelector(".eaos-nav-arrow")?.getAttribute("data-direction")).toBe("right");
    expect(ordersArrow.compareDocumentPosition(ordersNode?.querySelector("[data-icon-slot='orders']") ?? ordersArrow) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(screen.getByRole("button", { name: "Orders" }).getAttribute("aria-current")).toBe("page");

    await user.click(screen.getByRole("button", { name: "Orders" }));
    expect(selected).toEqual(["orders"]);
    expect(screen.queryByRole("button", { name: "Drafts" })).toBeNull();

    await user.click(ordersArrow);
    expect(ordersArrow.getAttribute("aria-expanded")).toBe("true");
    expect(ordersArrow.querySelector(".eaos-nav-arrow")?.getAttribute("data-direction")).toBe("down");
    expect(screen.getByRole("button", { name: "Drafts" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Drafts" }).getAttribute("aria-current")).toBe("page");
    expect(screen.queryByRole("button", { name: "Bins" })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Expand Stock" }));
    expect(screen.queryByRole("button", { name: "Drafts" })).toBeNull();
    expect(screen.getByRole("button", { name: "Bins" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Expand Orders" }).getAttribute("aria-expanded")).toBe("false");

    await user.click(screen.getByRole("button", { name: "Collapse Stock" }));
    expect(screen.queryByRole("button", { name: "Bins" })).toBeNull();
    expect(screen.queryByRole("button", { expanded: true })).toBeNull();

    ordersArrow.focus();
    await user.keyboard("{Enter}");
    expect(screen.getByRole("button", { name: "Drafts" })).toBeTruthy();
    await user.keyboard("{ArrowDown}");
    expect(document.activeElement?.textContent).toContain("Orders");

    rerender(
      <NavigationMenu
        groups={[{ id: "next", label: "Next", items: [{ id: "fresh", label: "Fresh", path: "/fresh" }] }]}
        onSelect={() => undefined}
      />
    );
    expect(screen.queryByRole("button", { expanded: true })).toBeNull();
    expect(screen.queryByRole("button", { name: "Drafts" })).toBeNull();
  });

  it("keeps a disabled item that the caller marked disabled even without the permission", () => {
    const visible = filterNavigation([{ id: "g", label: "G", items: [{ id: "locked", label: "Locked", disabled: true, permission: "secret" }] }], { permissions: [] });
    expect(visible[0]?.items.map((item) => item.id)).toEqual(["locked"]);
  });
});
