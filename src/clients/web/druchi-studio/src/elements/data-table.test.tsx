import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { DataTable } from "@eaos/ui";

type Person = { id: string; name: string; note: { text: string } | null };

const columns = [
  { id: "name", header: "Name", accessor: (row: Person) => row.name },
  {
    id: "note",
    header: "Note",
    accessor: (row: Person) => row.note,
    cell: ({ value }: { value: unknown }) => (value && typeof value === "object" && "text" in value ? String(value.text) : "")
  }
];

const rows: Person[] = [
  { id: "b", name: "Beryl", note: null },
  { id: "a", name: "Ada", note: { text: "kept" } }
];

function renderTable(overrides: Partial<Parameters<typeof DataTable<Person>>[0]> = {}) {
  return render(
    <DataTable
      label="People"
      data={rows}
      columns={columns}
      getRowId={(row) => row.id}
      {...overrides}
    />
  );
}

describe("DataTable foundation", () => {
  it("renders rows in getRowId order with the caption and consumer class", () => {
    const { container } = renderTable({ className: "consumer-extra" });
    const table = screen.getByRole("table", { name: "People" });
    expect(table.className).toContain("border-collapse");
    expect(container.firstElementChild?.className).toContain("consumer-extra");
    expect(container.firstElementChild?.className).toContain("eaos-data-table");
    expect(table.parentElement?.className).toContain("eaos-data-table-body");
    expect(table.parentElement?.style.overflow).toBe("auto");
    expect(container.firstElementChild?.getAttribute("data-mode")).toBe("client");
    const body = table.querySelectorAll("tbody tr");
    expect(body).toHaveLength(2);
    expect(body[0]?.textContent).toContain("Beryl");
    expect(body[1]?.textContent).toContain("Ada");
    expect(body[1]?.textContent).toContain("kept");
  });

  it("renders an empty cell for a non-primitive accessor without a cell renderer", () => {
    renderTable({
      columns: [{ id: "note", header: "Note", accessor: (row: Person) => row.note }]
    });
    const cell = screen.getByRole("table").querySelector("tbody tr td");
    expect(cell?.textContent).toBe("");
    expect(cell?.textContent).not.toContain("[object Object]");
  });

  it("shows the empty state and a custom empty node", () => {
    const { rerender } = renderTable({ data: [] });
    expect(screen.getByText("No rows to display.")).toBeTruthy();
    rerender(
      <DataTable label="People" data={[]} columns={columns} getRowId={(row) => row.id} empty="Nothing here" />
    );
    expect(screen.getByText("Nothing here")).toBeTruthy();
  });

  it("shows a loading status without rows and keeps rows while a later load is busy", () => {
    const { rerender } = renderTable({ data: [], loading: true });
    expect(screen.getByRole("status").textContent).toBe("Loading.");
    expect(screen.queryByText("Beryl")).toBeNull();
    expect(screen.getByRole("table").closest("[aria-busy]")?.getAttribute("aria-busy")).toBe("true");
    rerender(<DataTable label="People" data={rows} columns={columns} getRowId={(row) => row.id} loading />);
    expect(screen.getByText("Beryl")).toBeTruthy();
    expect(screen.getByRole("table").closest("[aria-busy]")?.getAttribute("aria-busy")).toBe("true");
  });

  it("shows an error instead of rows and runs retry", async () => {
    const user = userEvent.setup();
    const onRetry = vi.fn();
    renderTable({ error: { message: "The list failed.", onRetry } });
    expect(screen.getByRole("alert").textContent).toContain("The list failed.");
    expect(screen.queryByText("Beryl")).toBeNull();
    await user.click(screen.getByRole("button", { name: "Retry" }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  it("alerts on a duplicate column id and renders a footer for the visible rows", () => {
    const { rerender } = renderTable({
      columns: [
        { id: "name", header: "Name", accessor: (row: Person) => row.name },
        { id: "name", header: "Again", accessor: (row: Person) => row.name }
      ]
    });
    expect(screen.getByRole("alert").textContent).toContain('Duplicate column id "name".');
    expect(screen.queryByRole("table")).toBeNull();
    rerender(
      <DataTable
        label="People"
        data={rows}
        getRowId={(row) => row.id}
        columns={[
          { id: "name", header: "Name", accessor: (row: Person) => row.name, footer: "Names" },
          {
            id: "count",
            header: (context) => context.columnId,
            footer: (context) => String(context.rows.length)
          }
        ]}
      />
    );
    expect(screen.getByText("Names")).toBeTruthy();
    expect(screen.getByText("2")).toBeTruthy();
    expect(screen.getByRole("columnheader", { name: "count" })).toBeTruthy();
  });
});

describe("DataTable sorting", () => {
  type ScoreRow = { id: string; name: string; score: number | null };

  const scoreRows: ScoreRow[] = [
    { id: "2", name: "B", score: 2 },
    { id: "1", name: "A", score: null },
    { id: "3", name: "C", score: 1 }
  ];

  function names() {
    return [...screen.getByRole("table").querySelectorAll("tbody tr")].map((row) => row.textContent ?? "");
  }

  it("cycles one column, replaces it with another, and keeps ties and missing accessors in incoming order", async () => {
    const user = userEvent.setup();
    render(
      <DataTable
        label="Scores"
        data={scoreRows}
        getRowId={(row) => row.id}
        columns={[
          { id: "name", header: "Name", accessor: (row: ScoreRow) => row.name },
          { id: "score", header: "Score", accessor: (row: ScoreRow) => row.score },
          { id: "locked", header: "Locked", accessor: (row: ScoreRow) => row.name, enableSorting: false },
          { id: "plain", header: "Plain" }
        ]}
      />
    );
    expect(screen.queryByRole("button", { name: "Locked" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Score" }));
    expect(screen.getByRole("columnheader", { name: "Score" }).getAttribute("aria-sort")).toBe("ascending");
    expect(names().map((text) => text.includes("C") && !text.includes("B") ? "C" : text.includes("B") ? "B" : "A")).toEqual(["C", "B", "A"]);
    await user.click(screen.getByRole("button", { name: "Score" }));
    expect(screen.getByRole("columnheader", { name: "Score" }).getAttribute("aria-sort")).toBe("descending");
    expect(names().map((text) => (text.includes("A") ? "A" : text.includes("B") ? "B" : "C"))).toEqual(["A", "B", "C"]);
    await user.click(screen.getByRole("button", { name: "Score" }));
    expect(screen.getByRole("columnheader", { name: "Score" }).getAttribute("aria-sort")).toBe("none");
    expect(names().map((text) => (text.includes("B") ? "B" : text.includes("A") ? "A" : "C"))).toEqual(["B", "A", "C"]);
    await user.click(screen.getByRole("button", { name: "Name" }));
    expect(screen.getByRole("columnheader", { name: "Score" }).getAttribute("aria-sort")).toBe("none");
    expect(screen.getByRole("columnheader", { name: "Name" }).getAttribute("aria-sort")).toBe("ascending");
    const beforePlain = names().map((text) => text);
    await user.click(screen.getByRole("button", { name: "Plain" }));
    expect(names().map((text) => text)).toEqual(beforePlain);
  });

  it("keeps equal values in incoming order", async () => {
    const user = userEvent.setup();
    render(
      <DataTable
        label="Ties"
        data={[
          { id: "1", name: "Same" },
          { id: "2", name: "Same" },
          { id: "3", name: "Same" }
        ]}
        getRowId={(row) => row.id}
        columns={[
          { id: "id", header: "Id", accessor: (row: { id: string }) => row.id, enableSorting: false },
          { id: "name", header: "Name", accessor: (row: { name: string }) => row.name }
        ]}
      />
    );
    await user.click(screen.getByRole("button", { name: "Name" }));
    const ids = [...screen.getByRole("table").querySelectorAll("tbody tr")].map((row) => row.querySelector("td")?.textContent);
    expect(ids).toEqual(["1", "2", "3"]);
  });

  it("does not reorder server-mode rows and emits one sort callback", async () => {
    const user = userEvent.setup();
    const onSortingChange = vi.fn();
    render(
      <DataTable
        label="Server"
        mode="server"
        data={scoreRows}
        getRowId={(row) => row.id}
        onSortingChange={onSortingChange}
        columns={[{ id: "name", header: "Name", accessor: (row: ScoreRow) => row.name }]}
      />
    );
    await user.click(screen.getByRole("button", { name: "Name" }));
    expect(names()[0]).toContain("B");
    expect(onSortingChange).toHaveBeenCalledTimes(1);
    expect(onSortingChange).toHaveBeenCalledWith([{ id: "name", direction: "asc" }]);
  });
});

describe("DataTable global filter", () => {
  type Item = { id: string; name: string; code: string; secret: string };

  const items: Item[] = [
    { id: "1", name: "Ada", code: "A-1", secret: "hidden-token" },
    { id: "2", name: "Beryl", code: "B-2", secret: "other" }
  ];

  function rowText() {
    return [...screen.getByRole("table").querySelectorAll("tbody tr")].map((row) => row.textContent ?? "");
  }

  it("filters every accessor column, including unsorted ones, and skips columns without an accessor", async () => {
    const user = userEvent.setup();
    const onGlobalFilterChange = vi.fn();
    const onPaginationChange = vi.fn();
    render(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        defaultPagination={{ page: 2, pageSize: 1 }}
        onGlobalFilterChange={onGlobalFilterChange}
        onPaginationChange={onPaginationChange}
        columns={[
          { id: "name", header: "Name", accessor: (row: Item) => row.name, enableSorting: false },
          { id: "code", header: "Code", accessor: (row: Item) => row.code },
          { id: "secret", header: "Secret" }
        ]}
      />
    );
    expect(screen.getByRole("columnheader", { name: "Name" }).getAttribute("data-sortable")).toBeNull();
    expect(screen.getByRole("columnheader", { name: "Code" }).getAttribute("data-sortable")).toBe("true");
    expect(screen.queryByRole("button", { name: "Name" })).toBeNull();
    await user.type(screen.getByRole("textbox", { name: "Search rows" }), "ada");
    expect(rowText().some((text) => text.includes("Ada"))).toBe(true);
    expect(rowText().some((text) => text.includes("Beryl"))).toBe(false);
    expect(screen.getByText("1 rows.")).toBeTruthy();
    expect(onGlobalFilterChange).toHaveBeenCalled();
    expect(onPaginationChange).toHaveBeenCalledWith({ page: 1, pageSize: 1 });
    expect(onGlobalFilterChange.mock.invocationCallOrder[0]).toBeLessThan(onPaginationChange.mock.invocationCallOrder[0]);
    await user.clear(screen.getByRole("textbox", { name: "Search rows" }));
    expect(screen.getByText("2 rows.")).toBeTruthy();
    expect(rowText().some((text) => text.includes("Ada"))).toBe(true);
    expect(rowText().some((text) => text.includes("Beryl"))).toBe(false);
    await user.type(screen.getByRole("textbox", { name: "Search rows" }), "hidden-token");
    expect(screen.getByText("0 rows.")).toBeTruthy();
  });

  it("does not hide server-mode rows and emits the filter text", async () => {
    const user = userEvent.setup();
    const onGlobalFilterChange = vi.fn();
    const onPaginationChange = vi.fn();
    render(
      <DataTable
        label="Items"
        mode="server"
        data={items}
        getRowId={(row) => row.id}
        onGlobalFilterChange={onGlobalFilterChange}
        onPaginationChange={onPaginationChange}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    await user.type(screen.getByRole("textbox", { name: "Search rows" }), "z");
    expect(rowText().some((text) => text.includes("Ada"))).toBe(true);
    expect(rowText().some((text) => text.includes("Beryl"))).toBe(true);
    expect(screen.getByText("Showing this page.")).toBeTruthy();
    expect(onGlobalFilterChange).toHaveBeenLastCalledWith("z");
    expect(onPaginationChange).toHaveBeenLastCalledWith({ page: 1, pageSize: 25 });
  });

  it("keeps rapid typed characters when a frozen controlled globalFilter does not echo", async () => {
    const user = userEvent.setup();
    const onGlobalFilterChange = vi.fn();
    const { rerender } = render(
      <DataTable
        label="Items"
        mode="server"
        data={items}
        getRowId={(row) => row.id}
        globalFilter=""
        onGlobalFilterChange={onGlobalFilterChange}
        loading={false}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    const search = screen.getByRole("textbox", { name: "Search rows" });
    expect(search.tagName).toBe("INPUT");
    expect(search.closest(".eaos-data-table")).toBeTruthy();
    await user.type(search, "ada");
    expect((search as HTMLInputElement).value).toBe("ada");
    rerender(
      <DataTable
        label="Items"
        mode="server"
        data={items}
        getRowId={(row) => row.id}
        globalFilter=""
        onGlobalFilterChange={onGlobalFilterChange}
        loading={true}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect((screen.getByRole("textbox", { name: "Search rows" }) as HTMLInputElement).value).toBe("ada");
    expect(document.activeElement).toBe(screen.getByRole("textbox", { name: "Search rows" }));
    expect(onGlobalFilterChange).toHaveBeenLastCalledWith("ada");
  });

  it("syncs the search draft when the parent intentionally changes globalFilter", async () => {
    const user = userEvent.setup();
    const { rerender } = render(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        globalFilter="ad"
        onGlobalFilterChange={() => undefined}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect((screen.getByRole("textbox", { name: "Search rows" }) as HTMLInputElement).value).toBe("ad");
    await user.type(screen.getByRole("textbox", { name: "Search rows" }), "a");
    expect((screen.getByRole("textbox", { name: "Search rows" }) as HTMLInputElement).value).toBe("ada");
    rerender(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        globalFilter=""
        onGlobalFilterChange={() => undefined}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect((screen.getByRole("textbox", { name: "Search rows" }) as HTMLInputElement).value).toBe("");
  });
});

describe("DataTable pagination", () => {
  type Item = { id: string; name: string };

  const items: Item[] = [
    { id: "1", name: "Ada" },
    { id: "2", name: "Beryl" },
    { id: "3", name: "Cleo" }
  ];

  function rowText() {
    return [...screen.getByRole("table").querySelectorAll("tbody tr")].map((row) => row.textContent ?? "");
  }

  it("slices the client page, ignores rowCount, and disables Previous on page 1", async () => {
    const user = userEvent.setup();
    render(
      <DataTable
        label="Items"
        data={items}
        rowCount={99}
        getRowId={(row) => row.id}
        defaultPagination={{ page: 1, pageSize: 1 }}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect(rowText()).toEqual(["Ada"]);
    expect(screen.getByText("Showing 1–1 of 3 rows | Page 1 of 3")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Previous page" }).hasAttribute("disabled")).toBe(true);
    expect(screen.queryByRole("button", { name: "25" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Next page" }));
    expect(rowText()).toEqual(["Beryl"]);
    await user.click(screen.getByRole("button", { name: "Next page" }));
    expect(rowText()).toEqual(["Cleo"]);
    expect(screen.getByRole("button", { name: "Next page" }).hasAttribute("disabled")).toBe(true);
  });

  it("keeps server rows and emits the next page", async () => {
    const user = userEvent.setup();
    const onPaginationChange = vi.fn();
    render(
      <DataTable
        label="Items"
        mode="server"
        data={items.slice(0, 2)}
        rowCount={4}
        getRowId={(row) => row.id}
        defaultPagination={{ page: 1, pageSize: 1 }}
        onPaginationChange={onPaginationChange}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect(rowText().map((text) => text.includes("Ada") || text.includes("Beryl")).every(Boolean)).toBe(true);
    expect(rowText()).toHaveLength(2);
    expect(screen.getByText("Showing 1–2 of 4 rows | Page 1 of 4")).toBeTruthy();
    expect(screen.queryByText("Page 1 of 4.")).toBeNull();
    await user.click(screen.getByRole("button", { name: "Next page" }));
    expect(onPaginationChange).toHaveBeenCalledWith({ page: 2, pageSize: 1 });
    expect(rowText()).toHaveLength(2);
  });

  it("leaves Next enabled when a server table has no rowCount", () => {
    render(
      <DataTable
        label="Items"
        mode="server"
        data={items.slice(0, 1)}
        getRowId={(row) => row.id}
        defaultPagination={{ page: 1, pageSize: 1 }}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect(screen.getByText("Page 1.")).toBeTruthy();
    expect(screen.queryByText("Page 1 of 1.")).toBeNull();
    expect(screen.getByRole("button", { name: "Next page" }).hasAttribute("disabled")).toBe(false);
  });

  it("returns to page 1 when the page size changes", async () => {
    const user = userEvent.setup();
    const onPaginationChange = vi.fn();
    render(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        defaultPagination={{ page: 2, pageSize: 1 }}
        pageSizeOptions={[1, 2]}
        onPaginationChange={onPaginationChange}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect(rowText()).toEqual(["Beryl"]);
    await user.selectOptions(screen.getByRole("combobox", { name: "Rows per page" }), "2");
    expect(onPaginationChange).toHaveBeenCalledWith({ page: 1, pageSize: 2 });
    expect(rowText()).toEqual(["Ada", "Beryl"]);
  });
});

describe("DataTable row selection", () => {
  type Item = { id: string; name: string };

  const items: Item[] = [
    { id: "1", name: "Ada" },
    { id: "2", name: "Beryl" },
    { id: "3", name: "Cleo" }
  ];

  it("renders no checkboxes unless row selection is enabled", () => {
    render(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect(screen.queryByRole("checkbox")).toBeNull();
  });

  it("selects and clears only the current page", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    render(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        enableRowSelection
        defaultPagination={{ page: 1, pageSize: 1 }}
        onSelectionChange={onSelectionChange}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    await user.click(screen.getByRole("checkbox", { name: "Select all rows on this page" }));
    expect(onSelectionChange).toHaveBeenLastCalledWith({ "1": true });
    await user.click(screen.getByRole("button", { name: "Next page" }));
    await user.click(screen.getByRole("checkbox", { name: "Select all rows on this page" }));
    expect(onSelectionChange).toHaveBeenLastCalledWith({ "1": true, "2": true });
    await user.click(screen.getByRole("checkbox", { name: "Select all rows on this page" }));
    expect(onSelectionChange).toHaveBeenLastCalledWith({ "1": true });
  });

  it("keeps a selected id that is not on the current page", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    render(
      <DataTable
        label="Items"
        data={items}
        getRowId={(row) => row.id}
        enableRowSelection
        getRowLabel={(row) => `Choose ${row.name}`}
        defaultSelection={{ "2": true }}
        defaultPagination={{ page: 1, pageSize: 1 }}
        onSelectionChange={onSelectionChange}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    expect((screen.getByRole("checkbox", { name: "Choose Ada" }) as HTMLInputElement).checked).toBe(false);
    await user.click(screen.getByRole("checkbox", { name: "Select all rows on this page" }));
    expect(onSelectionChange).toHaveBeenLastCalledWith({ "1": true, "2": true });
    await user.click(screen.getByRole("button", { name: "Next page" }));
    expect((screen.getByRole("checkbox", { name: "Choose Beryl" }) as HTMLInputElement).checked).toBe(true);
  });

  it("leaves server selection entries that are outside the passed rows", async () => {
    const user = userEvent.setup();
    const onSelectionChange = vi.fn();
    render(
      <DataTable
        label="Items"
        mode="server"
        data={items.slice(0, 2)}
        getRowId={(row) => row.id}
        enableRowSelection
        defaultSelection={{ "9": true }}
        onSelectionChange={onSelectionChange}
        columns={[{ id: "name", header: "Name", accessor: (row: Item) => row.name }]}
      />
    );
    await user.click(screen.getByRole("checkbox", { name: "Select all rows on this page" }));
    expect(onSelectionChange).toHaveBeenLastCalledWith({ "1": true, "2": true, "9": true });
    await user.click(screen.getByRole("checkbox", { name: "Select all rows on this page" }));
    expect(onSelectionChange).toHaveBeenLastCalledWith({ "9": true });
  });
});

describe("DataTable spacing and identifier type", () => {
  it("uses 2px header and filter padding, 3px pagination top padding, and no extra body padding", () => {
    renderTable({ enableColumnFilters: true });
    const header = screen.getByRole("columnheader", { name: "Name" });
    const headerStyle = getComputedStyle(header);
    expect(headerStyle.paddingTop).toBe("2px");
    expect(headerStyle.paddingBottom).toBe("2px");
    expect(header.className).toContain("px-3");
    const filterCell = header.closest("table")?.querySelector("thead tr:nth-child(2) td");
    if (!(filterCell instanceof HTMLElement)) throw new Error("Missing filter cell");
    const filterStyle = getComputedStyle(filterCell);
    expect(filterStyle.paddingTop).toBe("2px");
    expect(filterStyle.paddingBottom).toBe("2px");
    expect(filterCell.className).toContain("px-3");
    const filterInput = filterCell.querySelector("input");
    expect(filterInput?.className).toContain("eaos-header-filter");
    const body = screen.getByRole("cell", { name: "Ada" });
    const bodyStyle = getComputedStyle(body);
    expect(bodyStyle.paddingTop).toBe("0px");
    expect(bodyStyle.paddingBottom).toBe("0px");
    const pager = screen.getByRole("navigation", { name: "Pagination" });
    const pagerStyle = getComputedStyle(pager);
    expect(pagerStyle.paddingTop).toBe("3px");
    expect(pagerStyle.paddingBottom).toBe("0px");
    expect(pagerStyle.paddingLeft).toBe("8px");
    expect(pagerStyle.paddingRight).toBe("8px");
    const sheet = document.querySelector("style")?.textContent ?? "";
    expect(sheet).toContain("max-width: 800px");
    expect(sheet).toContain("min-width: 801px");
  });

  it("renders a field identifier at the same size as an ordinary cell", () => {
    const legacy = document.createElement("style");
    legacy.textContent = ".table-panel code { font-size: 9px; color: #96a1b1; }";
    document.head.appendChild(legacy);
    render(
      <div className="table-panel">
        <DataTable
          label="Fields"
          data={[{ id: "configurationCode", label: "Configuration code" }]}
          getRowId={(row) => row.id}
          columns={[
            { id: "name", header: "Field Name", accessor: (row: { id: string }) => row.id, cell: ({ row }: { row: { id: string } }) => <code>{row.id}</code> },
            { id: "label", header: "Display Label", accessor: (row: { label: string }) => row.label }
          ]}
        />
      </div>
    );
    const identifier = screen.getByText("configurationCode");
    const ordinary = screen.getByText("Configuration code");
    const sheet = [...document.querySelectorAll("style")].map((node) => node.textContent ?? "").join("\n");
    expect(sheet).toContain(".eaos-data-table td code");
    expect(sheet).toContain("font-size: var(--eaos-role-table-cell-text-size, 1em)");
    expect(ordinary.closest("td")?.getAttribute("style")).toContain("--eaos-role-table-cell-text-size");
    expect(getComputedStyle(identifier).fontSize).not.toBe("9px");
    expect(getComputedStyle(identifier).fontSize).toContain("--eaos-role-table-cell-text-size");
    legacy.remove();
  });
});
