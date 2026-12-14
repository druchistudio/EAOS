import { beforeEach, describe, expect, it } from "vitest";
import { FAVOURITES_KEY, favouriteScope, logicalScreen, readFavourites, removeFavourite, toggleFavourite, updatePanel } from "./store";

const commerce = favouriteScope("user-a", "commerce", "instance-1");
const otherUser = favouriteScope("user-b", "commerce", "instance-1");
const otherInstance = favouriteScope("user-a", "commerce", "instance-2");

describe("application favourites", () => {
  beforeEach(() => localStorage.removeItem(FAVOURITES_KEY));

  it("stores a list screen once and removes it on the next toggle", () => {
    const screen = logicalScreen({
      entityId: "product",
      entityName: "Products",
      operation: "list",
      listPath: "/applications/commerce/instances/instance-1/app/product",
      createPath: "/applications/commerce/instances/instance-1/app/product/create"
    });
    expect(toggleFavourite(commerce, screen.group, screen.entry)).toBe(true);
    expect(readFavourites(commerce).tasks).toHaveLength(1);
    expect(toggleFavourite(commerce, screen.group, screen.entry)).toBe(false);
    expect(readFavourites(commerce).tasks).toHaveLength(0);
  });

  it("keeps edit and view on the list route and away from the record id", () => {
    const screen = logicalScreen({
      entityId: "product",
      entityName: "Products",
      operation: "edit",
      listPath: "/applications/commerce/instances/instance-1/app/product",
      createPath: "/applications/commerce/instances/instance-1/app/product/create"
    });
    expect(screen.entry.path).toBe("/applications/commerce/instances/instance-1/app/product");
    expect(screen.entry.path).not.toContain("record-9");
    expect(screen.group).toBe("tasks");
  });

  it("puts report screens in Reports and isolates user and instance", () => {
    const report = logicalScreen({
      entityId: "sales-report",
      entityName: "Sales Report",
      operation: "list",
      listPath: "/applications/commerce/instances/instance-1/app/sales-report",
      createPath: "/applications/commerce/instances/instance-1/app/sales-report/create"
    });
    toggleFavourite(commerce, report.group, report.entry);
    expect(readFavourites(commerce).reports.map((item) => item.title)).toEqual(["Sales Report"]);
    expect(readFavourites(commerce).tasks).toHaveLength(0);
    expect(readFavourites(otherUser).reports).toHaveLength(0);
    expect(readFavourites(otherInstance).reports).toHaveLength(0);
    removeFavourite(commerce, "reports", report.entry.id);
    expect(readFavourites(commerce).reports).toHaveLength(0);
  });

  it("keeps panel settings with the same user and instance and leaves other scopes unchanged", () => {
    updatePanel(commerce, { tab: "settings", appearanceMode: "dark", typographyScale: 1.6 });
    const screen = logicalScreen({
      entityId: "product",
      entityName: "Products",
      operation: "list",
      listPath: "/applications/commerce/instances/instance-1/app/product",
      createPath: "/applications/commerce/instances/instance-1/app/product/create"
    });
    toggleFavourite(commerce, screen.group, screen.entry);
    expect(readFavourites(commerce).panel).toMatchObject({ tab: "settings", appearanceMode: "dark", typographyScale: 1.6 });
    expect(readFavourites(commerce).tasks).toHaveLength(1);
    expect(readFavourites(otherUser).panel.appearanceMode).toBe("light");
    expect(readFavourites(otherInstance).panel.typographyScale).toBe(1);
    updatePanel(commerce, { typographyScale: 3.4 });
    expect(readFavourites(commerce).panel.typographyScale).toBe(1.6);
  });
});
