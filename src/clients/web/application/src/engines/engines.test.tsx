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

  it("keeps typed text and select values when parent passes a new defaults object of the same content", async () => {
    const user = userEvent.setup();
    const sample = entity("sample.unit", "sample", "Unit", ["units"], [
      field("code", "Code", "text", true),
      field("kind", "Kind", "select", true),
      field("notes", "Notes", "text", false)
    ]);
    sample.fields[1]?.options.push({ value: "open", label: "Open" }, { value: "closed", label: "Closed" });
    let dirtySignals = 0;
    const view = render(
      <FormViewEngine
        entity={sample}
        entities={[sample]}
        mode="create"
        record={null}
        defaults={{ code: "" }}
        services={services()}
        onDirty={() => { dirtySignals += 1; }}
      />
    );

    const code = screen.getByLabelText(/Code/);
    await user.type(code, "SKU-1");
    await user.selectOptions(screen.getByLabelText(/Kind/), "open");
    expect((code as HTMLInputElement).value).toBe("SKU-1");
    expect((screen.getByLabelText(/Kind/) as HTMLSelectElement).value).toBe("open");
    expect(dirtySignals).toBeGreaterThan(0);

    view.rerender(
      <FormViewEngine
        entity={sample}
        entities={[sample]}
        mode="create"
        record={null}
        defaults={{ code: "" }}
        services={services()}
        onDirty={() => { dirtySignals += 1; }}
      />
    );

    expect((screen.getByLabelText(/Code/) as HTMLInputElement).value).toBe("SKU-1");
    expect((screen.getByLabelText(/Kind/) as HTMLSelectElement).value).toBe("open");
    await user.type(screen.getByLabelText(/Notes/), "keep");
    expect((screen.getByLabelText(/Code/) as HTMLInputElement).value).toBe("SKU-1");
    expect((screen.getByLabelText(/Kind/) as HTMLSelectElement).value).toBe("open");
    expect((screen.getByLabelText(/Notes/) as HTMLInputElement).value).toBe("keep");
  });

  it("keeps edit-mode values across unrelated rerenders and does not clear an intentional select", async () => {
    const user = userEvent.setup();
    const sample = entity("sample.unit", "sample", "Unit", ["units"], [
      field("code", "Code", "text", true),
      field("kind", "Kind", "select", true)
    ]);
    sample.fields[1]?.options.push({ value: "open", label: "Open" }, { value: "closed", label: "Closed" });
    const loaded = record("row-1", { code: "A1", kind: "open" });
    const view = render(
      <FormViewEngine entity={sample} entities={[sample]} mode="edit" record={loaded} services={services()} onDirty={() => undefined} />
    );

    await user.clear(screen.getByLabelText(/Code/));
    await user.type(screen.getByLabelText(/Code/), "B2");
    await user.selectOptions(screen.getByLabelText(/Kind/), "closed");

    view.rerender(
      <FormViewEngine entity={sample} entities={[sample]} mode="edit" record={{ ...loaded }} services={services()} onDirty={() => undefined} />
    );

    expect((screen.getByLabelText(/Code/) as HTMLInputElement).value).toBe("B2");
    expect((screen.getByLabelText(/Kind/) as HTMLSelectElement).value).toBe("closed");

    await user.selectOptions(screen.getByLabelText(/Kind/), "");
    expect((screen.getByLabelText(/Kind/) as HTMLSelectElement).value).toBe("");
  });

  it("preserves popup field edits when the parent form rerenders with a new defaults object", async () => {
    const user = userEvent.setup();
    const child = entity("sample.child", "sample", "Child", ["children"], [field("value", "Value", "text", true)], "parent");
    const parent = entity("sample.parent", "sample", "Parent", ["parents"], [field("title", "Title", "text", true)], "service", [child]);
    parent.details = [{ id: "lines", label: "Lines", childEntityId: child.id, presentation: "popup", columns: ["value"], allowAdd: true, allowEdit: true, allowDelete: true }];
    const view = render(
      <FormViewEngine entity={parent} entities={[parent, child]} mode="create" record={null} defaults={{}} services={services()} onDirty={() => undefined} />
    );

    await user.click(screen.getByRole("button", { name: "Add Lines" }));
    await user.type(screen.getByLabelText(/Value/), "line-1");

    view.rerender(
      <FormViewEngine entity={parent} entities={[parent, child]} mode="create" record={null} defaults={{}} services={services()} onDirty={() => undefined} />
    );

    expect((screen.getByLabelText(/Value/) as HTMLInputElement).value).toBe("line-1");
  });

  it("uses the canonical Lookup Combobox and keeps Choose with authenticated query results", async () => {
    const user = userEvent.setup();
    const product = entity("commerce.product", "commerce", "Product", ["products"], [
      field("name", "Name", "text", true),
      field("sku", "SKU", "text", true)
    ]);
    const order = entity("commerce.order", "commerce", "Order", ["orders"], [
      { ...field("productId", "Product", "lookup", true), lookupEntityId: product.id }
    ]);
    let ensured: string[] = [];
    const formServices: FormServices = {
      lookups: {
        [product.id]: [
          { id: "p1", label: "Red saree" },
          { id: "p2", label: "Blue shirt" },
          { id: "p3", label: "Green scarf" }
        ]
      },
      ensureLookup: (entityId) => { ensured.push(entityId); },
      query: async () => [
        record("p1", { name: "Red saree", sku: "R1" }),
        record("p2", { name: "Blue shirt", sku: "B1" }),
        record("p-new", { name: "New product", sku: "N1" })
      ],
      save: async (_entity, body) => record("p-new", body.values),
      command: async () => record("saved", {})
    };

    render(<FormViewEngine entity={order} entities={[order, product]} mode="create" record={null} services={formServices} onDirty={() => undefined} />);
    expect(document.querySelector("[data-lookup='true']")).toBeTruthy();
    expect(screen.queryByPlaceholderText("Search…")).toBeNull();
    await user.click(document.querySelector(".eaos-lookup-trigger") as HTMLButtonElement);
    const search = await screen.findByPlaceholderText("Search…");
    expect(search.closest("[cmdk-input-wrapper]")).toBeTruthy();
    await user.type(search, "blue");
    expect((search as HTMLInputElement).value).toBe("blue");
    expect(screen.getByRole("option", { name: "Blue shirt" })).toBeTruthy();
    expect(screen.queryByRole("option", { name: "Red saree" })).toBeNull();
    await user.click(screen.getByRole("option", { name: "Blue shirt" }));
    expect((document.querySelector(".eaos-lookup-trigger") as HTMLButtonElement).textContent).toContain("Blue shirt");

    await user.click(screen.getByRole("button", { name: "Choose" }));
    const pickDialog = await screen.findByRole("dialog", { name: "Product" });
    const listSearch = screen.getByRole("textbox", { name: "Search rows" });
    await user.type(listSearch, "New");
    expect((listSearch as HTMLInputElement).value).toBe("New");
    expect(pickDialog.textContent).toContain("New product");
    expect(pickDialog.textContent).not.toContain("Red saree");
    await user.click(screen.getByRole("button", { name: "Create" }));
    await user.type(screen.getByLabelText(/Name/), "Created later");
    await user.type(screen.getByLabelText(/SKU/), "CL-1");
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(ensured).toContain(product.id);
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
