import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { applyListQuery, composeMenu, listColumns, resolveFieldComponent, validateRecord } from "./engine";
import { FormViewEngine } from "./FormView";
import { ListViewEngine, MenuEngine } from "./MenuList";
import type { FormServices } from "./FormView";
import type { RuntimeEntity, RuntimeMenu, RuntimeRecord } from "./types";

const unit = entity("sample.unit", "sample", "Unit", ["units"], [field("code", "Code", "text", true), field("name", "Name", "text", true)]);
const bin = entity("other.bin", "other", "Bin", ["bins"], [field("code", "Bin code", "text", true)]);

describe("metadata engines", () => {
  it("builds ordered menus and drops inactive permissions and entitlements", async () => {
    const menus: RuntimeMenu[] = [
      menu("group", "Group", null, 20),
      menu("late", "Later", "group", 12, "later"),
      menu("early", "Earlier", "group", 11, "earlier"),
      menu("hidden", "Hidden", "group", 1, "hidden", "missing.read"),
      menu("paid", "Paid", "group", 2, "paid", null, "missing.feature")
    ];
    const tree = composeMenu(menus, { permissions: ["sample.read"], entitlements: [] });
    expect(tree.map((node) => node.menu.label)).toEqual(["Group"]);
    expect(tree[0]?.children.map((node) => node.menu.label)).toEqual(["Earlier", "Later"]);
    const user = userEvent.setup();
    render(<MenuEngine menus={menus} access={{ permissions: ["sample.read"], entitlements: [] }} onOpen={() => undefined} />);
    expect(screen.queryByRole("button", { name: "Earlier" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Expand Group" }));
    expect(screen.getByRole("button", { name: "Earlier" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Hidden" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Paid" })).toBeNull();
  });

  it("shows a subscription upgrade as disabled and does not open it", async () => {
    const user = userEvent.setup();
    let opened = "";
    const menus: RuntimeMenu[] = [
      menu("group", "Inventory", null, 1),
      { ...menu("advanced", "Advanced valuation", "group", 2, "valuation", "sample.read", "inventory.advanced-valuation"), accessOutcome: "UpgradeRequired", accessMessage: "Available on the Commerce Plus plan." }
    ];
    render(<MenuEngine menus={menus} access={{ permissions: ["sample.read"], entitlements: [] }} onOpen={(item) => { opened = item.id; }} />);
    await user.click(screen.getByRole("button", { name: "Expand Inventory" }));
    const button = screen.getByRole("button", { name: "Advanced valuation" });
    expect((button as HTMLButtonElement).disabled).toBe(true);
    expect(button.getAttribute("title")).toBe("Available on the Commerce Plus plan.");
    expect(button.getAttribute("title") ?? "").not.toMatch(/\d/);
    await user.click(button);
    expect(opened).toBe("");
  });

  it("renders list columns and queries from the entity metadata", () => {
    expect(listColumns(unit).map((field) => field.label)).toEqual(["Code", "Name"]);
    expect(listColumns(bin).map((field) => field.label)).toEqual(["Bin code"]);
    const rows = [record("1", { code: "B", name: "Bolt" }), record("2", { code: "A", name: "Ask" })];
    const page = applyListQuery(unit, rows, { search: "ask", sort: "code", direction: "asc", page: 1, pageSize: 1 });
    expect(page.items.map((item) => item.id)).toEqual(["2"]);
    expect(page.total).toBe(1);
    expect(() => applyListQuery(unit, rows, { sort: "secret" })).toThrow(/cannot be sorted/);
    render(<ListViewEngine entity={bin} rows={[record("9", { code: "N1" })]} total={1} page={1} pageSize={25} search="" sort="code" direction="asc" filters={{}} selected={[]} status="ready" onSearch={() => undefined} onSort={() => undefined} onFilter={() => undefined} onPage={() => undefined} onToggle={() => undefined} onToggleAll={() => undefined} onOpen={() => undefined} onAction={() => undefined} />);
    expect(screen.getByRole("columnheader", { name: /Bin code/ })).toBeTruthy();
    expect(screen.queryByRole("columnheader", { name: "SKU" })).toBeNull();
  });

  it("validates fields, tracks dirty state, and opens a nested popup from metadata", async () => {
    const user = userEvent.setup();
    const child = entity("sample.child", "sample", "Child", ["children"], [field("value", "Value", "text", true)], "parent");
    const parent = entity("sample.parent", "sample", "Parent", ["parents"], [field("title", "Title", "decimal", true, 2), field("kind", "Kind", "select", true)], "service", [child]);
    parent.fields[1]?.options.push({ value: "open", label: "Open" }, { value: "closed", label: "Closed" });
    parent.details = [{ id: "lines", label: "Lines", childEntityId: child.id, presentation: "popup", columns: ["value"], allowAdd: true, allowEdit: true, allowDelete: true }];
    expect(validateRecord(parent, [parent, child], { title: "", kind: "open" }, { lines: [] }, "create").title).toMatch(/required/);
    expect(validateRecord(parent, [parent, child], { title: "1.234", kind: "open" }, { lines: [] }, "create").title).toMatch(/decimal places/);
    expect(resolveFieldComponent("lookup")).toBe("lookup");
    expect(resolveFieldComponent("plugin-widget")).toBeNull();

    render(<FormViewEngine entity={parent} entities={[parent, child]} mode="create" record={null} services={services()} onDirty={() => undefined} />);
    const title = screen.getByLabelText(/Title/);
    await user.type(title, "10.00");
    expect(document.querySelector("[data-dirty='true']")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Add Lines" }));
    expect(screen.getByRole("dialog", { name: "Lines" })).toBeTruthy();
    expect(screen.getByLabelText(/Value/)).toBeTruthy();
  });
});

function entity(id: string, pluginId: string, name: string, routeKeys: string[], fields: RuntimeEntity["fields"], persistence: RuntimeEntity["persistence"] = "service", children: RuntimeEntity[] = []): RuntimeEntity {
  return {
    id,
    pluginId,
    name,
    description: `${name} from metadata`,
    routeKeys,
    completeness: "operational",
    persistence,
    offline: false,
    routeDefaults: {},
    fields,
    list: { columns: fields.map((field) => field.id), defaultSort: fields[0]?.id ?? null, defaultDirection: "asc", search: true, filter: true, pageSize: 25, rowActions: ["view", "edit"], bulkActions: [], allowCreate: true, allowView: true, allowEdit: true },
    sections: [{ id: "main", label: name, fieldIds: fields.map((field) => field.id), actionIds: [] }],
    details: children.map((child) => ({ id: child.id, label: child.name, childEntityId: child.id, presentation: "inline", columns: child.fields.map((field) => field.id), allowAdd: true, allowEdit: true, allowDelete: true })),
    actions: []
  };
}

function field(id: string, label: string, component: string, required: boolean, scale?: number): RuntimeEntity["fields"][number] {
  return {
    id, label, component, required, readOnly: false, scale: scale ?? null, options: [], searchable: true, sortable: true, filterable: true, responsive: "always",
    createMode: "editable", editMode: "editable", viewMode: "readonly"
  };
}

function menu(id: string, label: string, parentId: string | null, order: number, routeKey?: string, permission?: string | null, entitlement?: string | null): RuntimeMenu {
  return { id, pluginId: "sample", label, parentId, order, routeKey: routeKey ?? null, entityId: null, open: "list", permission: permission ?? "sample.read", entitlement: entitlement ?? null };
}

function record(id: string, values: Record<string, string>): RuntimeRecord {
  return { id, version: 1, values, details: {} };
}

function services(): FormServices {
  return {
    lookups: {},
    ensureLookup: () => undefined,
    query: async () => [],
    save: async () => record("saved", {}),
    command: async () => record("saved", {})
  };
}
