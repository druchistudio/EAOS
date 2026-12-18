import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { applyListQuery } from "./engine";
import { ListViewEngine } from "./MenuList";
import { cloneValues, defaultPreference, mergePreference, preferenceIssues, resolveListPresentation, stageClone, takeClone, validateListPresentation } from "./listPresentation";
import type { RuntimeEntity, RuntimeRecord } from "./types";

const product = catalogueEntity();

describe("list presentation metadata", () => {
  it("uses the configured product columns and keeps description hidden by default", () => {
    const presentation = resolveListPresentation(product);
    expect(presentation.issues).toEqual([]);
    expect(presentation.defaultVisible).toEqual(["name", "sku", "categoryId", "brandId", "mrp", "status"]);
    expect(presentation.available.map((field) => field.id)).toContain("description");
    expect(presentation.defaultVisible).not.toContain("description");
    expect(presentation.primary?.id).toBe("name");
    expect(presentation.secondary.map((field) => field.id)).toEqual(["sku", "categoryId"]);
    expect(presentation.status.map((field) => field.id)).toEqual(["status"]);
    expect(presentation.value?.id).toBe("mrp");
    expect(presentation.allowClone).toBe(true);
    expect(presentation.allowDelete).toBe(true);
    expect(defaultPreference(product).sorts).toEqual([{ id: "name", direction: "asc" }]);
  });

  it("rejects unknown fields, unsupported components, bad grouping, and a newer schema", () => {
    const broken = catalogueEntity();
    broken.list.availableColumns = ["missing"];
    broken.list.groupable = ["description"];
    broken.fields[0]!.component = "plugin-widget";
    broken.list.schemaVersion = 2;
    const issues = validateListPresentation(broken);
    expect(issues.some((issue) => issue.includes("missing"))).toBe(true);
    expect(issues.some((issue) => issue.includes("not sortable") || issue.includes("Grouping"))).toBe(true);
    expect(issues.some((issue) => issue.includes("unsupported component"))).toBe(true);
    expect(issues.some((issue) => issue.includes("schema"))).toBe(true);
  });

  it("drops an invalid saved preference and keeps a valid one", () => {
    const saved = defaultPreference(product);
    saved.visibleColumns = ["name", "sku"];
    saved.pageSize = 10;
    expect(mergePreference(product, saved).pageSize).toBe(10);
    expect(preferenceIssues(product, { ...saved, visibleColumns: ["secret"] }).join(" ")).toMatch(/secret/);
    expect(mergePreference(product, { ...saved, visibleColumns: ["secret"] }).visibleColumns).toEqual(defaultPreference(product).visibleColumns);
  });

  it("omits system identifiers and clone-omitted fields", () => {
    const values = cloneValues(product, record("prd-1", { sku: "SKU-1", name: "Red saree", status: "active", version: "4", mrp: "10.00", description: "Silk" }));
    expect(values.sku).toBeUndefined();
    expect(values.status).toBeUndefined();
    expect(values.version).toBeUndefined();
    expect(values.name).toBe("Red saree");
    expect(values.mrp).toBe("10.00");
    stageClone(product.id, values);
    expect(takeClone(product.id)).toEqual(values);
    expect(takeClone(product.id)).toBeNull();
  });
});

describe("responsive list view", () => {
  const rows = [record("prd-1", { sku: "SKU-1", name: "Red saree", categoryId: "Apparel", brandId: "Loom", mrp: "10.00", status: "active", description: "Silk" })];

  function renderList(presentation: "table" | "cards", handlers: { onOpen?: (action: "view" | "edit", row: RuntimeRecord) => void; onClone?: (row: RuntimeRecord) => void; onDelete?: (row: RuntimeRecord) => void } = {}) {
    return render(
      <ListViewEngine
        entity={product}
        rows={rows}
        total={1}
        page={1}
        pageSize={25}
        search=""
        sort="name"
        direction="asc"
        filters={{}}
        selected={[]}
        status="ready"
        presentation={presentation}
        onSearch={() => undefined}
        onSort={() => undefined}
        onFilter={() => undefined}
        onPage={() => undefined}
        onToggle={() => undefined}
        onToggleAll={() => undefined}
        onOpen={handlers.onOpen ?? (() => undefined)}
        onClone={handlers.onClone}
        onDelete={handlers.onDelete}
        onAction={() => undefined}
      />
    );
  }

  it("renders a DataTable on medium and large screens and cards on a small screen from the same records", async () => {
    const user = userEvent.setup();
    const { rerender } = renderList("table");
    expect(screen.getByRole("table", { name: "Product" })).toBeTruthy();
    expect(document.querySelector("[data-presentation='table']")).toBeTruthy();
    expect(document.querySelector(".eaos-entity-list")).toBeTruthy();
    expect(screen.getByRole("columnheader", { name: /Product name|Name/ })).toBeTruthy();
    expect(screen.queryByRole("columnheader", { name: /Description/ })).toBeNull();
    rerender(
      <ListViewEngine entity={product} rows={rows} total={1} page={1} pageSize={25} search="" sort="name" direction="asc" filters={{}} selected={[]} status="ready" presentation="cards" onSearch={() => undefined} onSort={() => undefined} onFilter={() => undefined} onPage={() => undefined} onToggle={() => undefined} onToggleAll={() => undefined} onOpen={() => undefined} onAction={() => undefined} />
    );
    expect(screen.queryByRole("table")).toBeNull();
    expect(document.querySelector("[data-presentation='cards']")).toBeTruthy();
    expect(document.querySelector("[data-list-implementation='eaos-list-cards']")).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Red saree" })).toBeTruthy();
    expect(screen.getByText("SKU-1")).toBeTruthy();
    expect(screen.getByText("active")).toBeTruthy();
    expect(screen.queryByText("Silk")).toBeNull();
    await user.click(screen.getByRole("button", { name: "Actions" }));
    expect(screen.getByRole("menuitem", { name: "View" })).toBeTruthy();
    expect(screen.getByRole("menuitem", { name: "Edit" })).toBeTruthy();
    expect(screen.queryByRole("menuitem", { name: /Edit Product/ })).toBeNull();
  });

  it("opens view, keeps clone conditional, and confirms delete without changing the saved preference", async () => {
    const user = userEvent.setup();
    const onOpen = vi.fn();
    const onDelete = vi.fn();
    const onPreferenceChange = vi.fn();
    render(
      <ListViewEngine
        entity={product}
        rows={rows}
        total={1}
        page={1}
        pageSize={25}
        search=""
        sort="name"
        direction="asc"
        filters={{}}
        selected={[]}
        status="ready"
        presentation="cards"
        preference={defaultPreference(product)}
        onSearch={() => undefined}
        onSort={() => undefined}
        onFilter={() => undefined}
        onPage={() => undefined}
        onToggle={() => undefined}
        onToggleAll={() => undefined}
        onOpen={onOpen}
        onClone={() => undefined}
        onDelete={onDelete}
        onPreferenceChange={onPreferenceChange}
        onAction={() => undefined}
      />
    );
    await user.click(screen.getByRole("button", { name: "Actions" }));
    expect(screen.getByRole("menuitem", { name: "Clone" })).toBeTruthy();
    await user.click(screen.getByRole("menuitem", { name: "View" }));
    expect(onOpen).toHaveBeenCalledWith("view", rows[0]);
    await user.click(screen.getByRole("button", { name: "Actions" }));
    await user.click(screen.getByRole("menuitem", { name: "Delete" }));
    expect(screen.getByRole("dialog", { name: "Delete" }).textContent).toContain("Red saree");
    await user.click(screen.getByRole("button", { name: "Delete" }));
    expect(onDelete).toHaveBeenCalledTimes(1);
    expect(onPreferenceChange).not.toHaveBeenCalled();
  });

  it("hides a row action whose visible rule does not match the record", async () => {
    const user = userEvent.setup();
    const gated = catalogueEntity();
    gated.actions = [...gated.actions, { id: "retry", label: "Retry", commandId: "retry", placement: "row", modes: ["view"], confirm: true, visibleWhen: "status=failed" }];
    render(<ListViewEngine entity={gated} rows={rows} total={1} page={1} pageSize={25} search="" sort="name" direction="asc" filters={{}} selected={[]} status="ready" presentation="cards" onSearch={() => undefined} onSort={() => undefined} onFilter={() => undefined} onPage={() => undefined} onToggle={() => undefined} onToggleAll={() => undefined} onOpen={() => undefined} onAction={() => undefined} />);
    await user.click(screen.getByRole("button", { name: "Actions" }));
    expect(screen.queryByRole("menuitem", { name: "Retry" })).toBeNull();
    expect(screen.getByRole("menuitem", { name: "View" })).toBeTruthy();
  });

  it("hides clone when the entity does not allow it", async () => {
    const user = userEvent.setup();
    const plain = catalogueEntity();
    plain.list.allowClone = false;
    plain.list.allowDelete = false;
    render(<ListViewEngine entity={plain} rows={rows} total={1} page={1} pageSize={25} search="" sort="name" direction="asc" filters={{}} selected={[]} status="ready" presentation="cards" onSearch={() => undefined} onSort={() => undefined} onFilter={() => undefined} onPage={() => undefined} onToggle={() => undefined} onToggleAll={() => undefined} onOpen={() => undefined} onAction={() => undefined} />);
    await user.click(screen.getByRole("button", { name: "Actions" }));
    expect(screen.queryByRole("menuitem", { name: "Clone" })).toBeNull();
    expect(screen.queryByRole("menuitem", { name: "Delete" })).toBeNull();
  });
});

describe("row action menu dismissal", () => {
  const rows = [
    record("prd-1", { sku: "SKU-1", name: "Red saree", categoryId: "Apparel", brandId: "Loom", mrp: "10.00", status: "active", description: "Silk" }),
    record("prd-2", { sku: "SKU-2", name: "Blue saree", categoryId: "Apparel", brandId: "Loom", mrp: "12.00", status: "active", description: "Cotton" })
  ];

  function renderMenus(handlers: { onOpen?: (action: "view" | "edit", row: RuntimeRecord) => void } = {}, nextRows = rows) {
    return render(
      <ListViewEngine
        entity={product}
        rows={nextRows}
        total={nextRows.length}
        page={1}
        pageSize={25}
        search=""
        sort="name"
        direction="asc"
        filters={{}}
        selected={[]}
        status="ready"
        presentation="table"
        onSearch={() => undefined}
        onSort={() => undefined}
        onFilter={() => undefined}
        onPage={() => undefined}
        onToggle={() => undefined}
        onToggleAll={() => undefined}
        onOpen={handlers.onOpen ?? (() => undefined)}
        onAction={() => undefined}
      />
    );
  }

  it("closes on an outside click without running an action, and toggles from the trigger", async () => {
    const user = userEvent.setup();
    const onOpen = vi.fn();
    renderMenus({ onOpen });
    const trigger = screen.getAllByRole("button", { name: "Actions" })[0]!;
    await user.click(trigger);
    expect(screen.getByRole("menu")).toBeTruthy();
    fireEvent.pointerDown(document.body);
    expect(screen.queryByRole("menu")).toBeNull();
    expect(onOpen).not.toHaveBeenCalled();
    await user.click(trigger);
    expect(screen.getByRole("menu")).toBeTruthy();
    await user.click(trigger);
    expect(screen.queryByRole("menu")).toBeNull();
  });

  it("closes on Escape and returns focus to the trigger", async () => {
    const user = userEvent.setup();
    renderMenus();
    const trigger = screen.getAllByRole("button", { name: "Actions" })[0]!;
    await user.click(trigger);
    expect(screen.getByRole("menu")).toBeTruthy();
    fireEvent.keyDown(document, { key: "Escape" });
    expect(screen.queryByRole("menu")).toBeNull();
    expect(document.activeElement).toBe(trigger);
  });

  it("keeps the menu open for a pointer inside it, then runs the chosen action once", async () => {
    const user = userEvent.setup();
    const onOpen = vi.fn();
    renderMenus({ onOpen });
    await user.click(screen.getAllByRole("button", { name: "Actions" })[0]!);
    fireEvent.pointerDown(screen.getByRole("menu"));
    expect(screen.getByRole("menu")).toBeTruthy();
    await user.click(screen.getByRole("menuitem", { name: "View" }));
    expect(onOpen).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole("menu")).toBeNull();
  });

  it("closes the previous menu when another row opens", async () => {
    const user = userEvent.setup();
    renderMenus();
    const triggers = screen.getAllByRole("button", { name: "Actions" });
    await user.click(triggers[0]!);
    await user.click(triggers[1]!);
    expect(screen.getAllByRole("menu")).toHaveLength(1);
  });

  it("closes on a route change and when the row is removed", async () => {
    const user = userEvent.setup();
    const view = renderMenus();
    await user.click(screen.getAllByRole("button", { name: "Actions" })[0]!);
    expect(screen.getByRole("menu")).toBeTruthy();
    fireEvent(window, new PopStateEvent("popstate"));
    expect(screen.queryByRole("menu")).toBeNull();
    await user.click(screen.getAllByRole("button", { name: "Actions" })[0]!);
    view.rerender(
      <ListViewEngine
        entity={product}
        rows={[]}
        total={0}
        page={1}
        pageSize={25}
        search=""
        sort="name"
        direction="asc"
        filters={{}}
        selected={[]}
        status="ready"
        presentation="table"
        onSearch={() => undefined}
        onSort={() => undefined}
        onFilter={() => undefined}
        onPage={() => undefined}
        onToggle={() => undefined}
        onToggleAll={() => undefined}
        onOpen={() => undefined}
        onAction={() => undefined}
      />
    );
    expect(screen.queryByRole("button", { name: "Actions" })).toBeNull();
    expect(screen.queryByRole("menu")).toBeNull();
  });
});

describe("shared list query", () => {
  it("applies combined filters, numeric sort, and grouping without reading unknown fields", () => {
    const rows = [
      record("1", { name: "B", sku: "B", categoryId: "Cloth", mrp: "2.00", status: "active" }),
      record("2", { name: "A", sku: "A", categoryId: "Cloth", mrp: "10.00", status: "active" }),
      record("3", { name: "C", sku: "C", categoryId: "Food", mrp: "3.00", status: "archived" })
    ];
    const page = applyListQuery(product, rows, { filters: { status: "active", categoryId: "Cloth" }, sorts: [{ id: "mrp", direction: "asc" }], group: "categoryId", page: 1, pageSize: 25 });
    expect(page.items.map((item) => item.id)).toEqual(["1", "2"]);
    expect(() => applyListQuery(product, rows, { group: "description" })).toThrow(/cannot group/);
    expect(() => applyListQuery(product, rows, { sort: "secret" })).toThrow(/cannot be sorted/);
  });
});

function catalogueEntity(): RuntimeEntity {
  return {
    id: "product-catalogue.product",
    pluginId: "product-catalogue",
    name: "Product",
    description: "Catalogue product",
    routeKeys: ["products"],
    completeness: "operational",
    persistence: "service",
    offline: false,
    routeDefaults: {},
    fields: [
      field("name", "Name", "text"),
      field("sku", "SKU", "text"),
      field("categoryId", "Category", "lookup"),
      field("brandId", "Brand", "lookup"),
      field("mrp", "MRP", "decimal"),
      field("status", "Status", "text", { createMode: "hidden", searchable: false, filterable: true }),
      field("description", "Description", "multiline", { sortable: false, filterable: false }),
      field("productType", "Type", "select")
    ],
    list: {
      columns: ["name", "sku", "categoryId", "brandId", "mrp", "status"],
      availableColumns: ["name", "sku", "categoryId", "brandId", "mrp", "status", "description", "productType"],
      primaryField: "name",
      mobileSecondary: ["sku", "categoryId"],
      mobileStatus: ["status"],
      mobileValue: "mrp",
      groupable: ["categoryId", "brandId", "status", "productType"],
      defaultSort: "name",
      defaultDirection: "asc",
      search: true,
      filter: true,
      pageSize: 25,
      rowActions: ["view", "edit"],
      bulkActions: [],
      allowCreate: true,
      allowView: true,
      allowEdit: true,
      allowClone: true,
      allowDelete: true,
      cloneOmit: ["sku"],
      schemaVersion: 1
    },
    sections: [],
    details: [],
    actions: []
  };
}

function field(id: string, label: string, component: string, extras: Partial<RuntimeEntity["fields"][number]> = {}): RuntimeEntity["fields"][number] {
  return {
    id,
    label,
    component,
    required: false,
    readOnly: false,
    options: [],
    searchable: true,
    sortable: true,
    filterable: true,
    responsive: "always",
    createMode: "editable",
    editMode: "editable",
    viewMode: "readonly",
    ...extras
  };
}

function record(id: string, values: Record<string, string>): RuntimeRecord {
  return { id, version: 1, values, details: {} };
}
