import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { DataTable } from "@eaos/ui";

type Item = { id: string; name: string; code: string; amount: number; status: string };

const items: Item[] = [
  { id: "1", name: "Ada", code: "A-1", amount: 2, status: "active" },
  { id: "2", name: "Beryl", code: "B-2", amount: 10, status: "archived" },
  { id: "3", name: "Cleo", code: "C-3", amount: 2, status: "active" }
];

const columns = [
  { id: "name", header: "Name", accessor: (row: Item) => row.name, enableGrouping: true },
  { id: "code", header: "Code", accessor: (row: Item) => row.code, filterVariant: "text" as const },
  { id: "amount", header: "Amount", accessor: (row: Item) => row.amount, filterVariant: "number" as const, align: "end" as const, enableGrouping: true },
  { id: "status", header: "Status", accessor: (row: Item) => row.status, filterVariant: "select" as const, filterOptions: [{ value: "active", label: "Active" }, { value: "archived", label: "Archived" }], enableGrouping: true }
];

function renderAdvanced(overrides: Partial<Parameters<typeof DataTable<Item>>[0]> = {}) {
  return render(
    <DataTable
      label="Items"
      data={items}
      columns={columns}
      getRowId={(row) => row.id}
      enableMultiSort
      enableColumnFilters
      enableColumnCustomization
      enableColumnResizing
      enableGrouping
      defaultColumnVisibility={{ code: false }}
      defaultColumnOrder={["name", "amount", "status", "code"]}
      pageSizeOptions={[2, 3]}
      defaultPagination={{ page: 1, pageSize: 3 }}
      {...overrides}
    />
  );
}

function bodyText() {
  return [...screen.getByRole("table").querySelectorAll("tbody tr")].map((row) => row.textContent ?? "");
}

describe("DataTable extended capabilities", () => {
  it("sorts by more than one column and filters those columns together", async () => {
    const user = userEvent.setup();
    renderAdvanced({ enableColumnCustomization: false, enableColumnResizing: false, defaultColumnVisibility: {} });
    await user.click(screen.getByRole("button", { name: "Status" }));
    await user.click(screen.getByRole("button", { name: "Amount" }));
    const grouped = bodyText().map((text) => text.includes("Ada") ? "Ada" : text.includes("Beryl") ? "Beryl" : "Cleo");
    expect(grouped.indexOf("Ada")).toBeLessThan(grouped.indexOf("Beryl"));
    await user.selectOptions(screen.getByRole("combobox", { name: "Filter Status" }), "active");
    await user.type(screen.getByRole("spinbutton", { name: "Filter Amount" }), "2");
    const visible = bodyText().join(" ");
    expect(visible).toContain("Ada");
    expect(visible).toContain("Cleo");
    expect(visible).not.toContain("Beryl");
  });

  it("hides, shows, reorders, resizes, and restores columns", async () => {
    const user = userEvent.setup();
    const onColumnVisibilityChange = vi.fn();
    const onColumnOrderChange = vi.fn();
    const onReset = vi.fn();
    renderAdvanced({ onColumnVisibilityChange, onColumnOrderChange, onResetPreferences: onReset });
    expect(screen.queryByRole("columnheader", { name: /Code/ })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Columns" }));
    const dialog = screen.getByRole("dialog", { name: "Columns" });
    await user.click(within(dialog).getByRole("checkbox", { name: "Show Code" }));
    expect(onColumnVisibilityChange).toHaveBeenCalled();
    await user.click(within(dialog).getByRole("button", { name: "Move Amount earlier" }));
    expect(onColumnOrderChange).toHaveBeenCalled();
    const resize = screen.getByRole("button", { name: "Resize column name" });
    resize.focus();
    await user.keyboard("{ArrowRight}");
    expect(screen.getByRole("columnheader", { name: /Name/ }).style.width).not.toBe("");
    await user.click(within(dialog).getByRole("button", { name: "Reset columns" }));
    expect(onReset).toHaveBeenCalled();
    expect(screen.getByRole("columnheader", { name: /Name/ }).getAttribute("data-sortable")).toBe("true");
    expect(screen.queryByRole("columnheader", { name: /Code/ })).toBeNull();
  });

  it("groups rows and collapses a group without dropping the other rows", async () => {
    const user = userEvent.setup();
    renderAdvanced({ enableColumnCustomization: false, enableColumnResizing: false, defaultColumnVisibility: {} });
    await user.selectOptions(screen.getByRole("combobox", { name: "Group by" }), "status");
    expect(screen.getByRole("button", { name: "Collapse active" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Collapse archived" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Collapse active" }));
    const text = bodyText().join(" ");
    expect(text).not.toContain("Ada");
    expect(text).not.toContain("Cleo");
    expect(text).toContain("Beryl");
  });

  it("keeps empty, loading, and error states", () => {
    const { rerender } = renderAdvanced({ data: [], enableColumnCustomization: false, enableColumnFilters: false, enableGrouping: false, enableColumnResizing: false });
    expect(screen.getByText("No rows to display.")).toBeTruthy();
    rerender(<DataTable label="Items" data={[]} columns={columns} getRowId={(row) => row.id} loading />);
    expect(screen.getByRole("status").textContent).toBe("Loading.");
    rerender(<DataTable label="Items" data={items} columns={columns} getRowId={(row) => row.id} error={{ message: "The list failed." }} />);
    expect(screen.getByRole("alert").textContent).toContain("The list failed.");
    expect(screen.queryByText("Ada")).toBeNull();
  });

  it("applies and clears column filters from the dialog below 800px", async () => {
    vi.stubGlobal("matchMedia", () => ({
      matches: true,
      media: "(max-width: 800px)",
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
      addListener: () => undefined,
      removeListener: () => undefined,
      dispatchEvent: () => false,
      onchange: null
    }));
    try {
      const user = userEvent.setup();
      renderAdvanced({ enableColumnCustomization: false, enableGrouping: false, enableColumnResizing: false, defaultColumnVisibility: {} });
      expect(screen.queryByRole("combobox", { name: "Filter Status" })).toBeNull();
      await user.click(screen.getByRole("button", { name: "Filters" }));
      const dialog = screen.getByRole("dialog", { name: "Filters" });
      await user.selectOptions(within(dialog).getByRole("combobox", { name: "Filter Status" }), "active");
      await user.click(within(dialog).getByRole("button", { name: "Apply" }));
      expect(screen.queryByRole("dialog", { name: "Filters" })).toBeNull();
      expect(bodyText().join(" ")).not.toContain("Beryl");
      expect(screen.getByRole("button", { name: "Filters, 1 active" }).textContent).toContain("1");
      await user.click(screen.getByRole("button", { name: "Filters, 1 active" }));
      const again = screen.getByRole("dialog", { name: "Filters" });
      await user.click(within(again).getByRole("button", { name: "Clear" }));
      await user.click(within(again).getByRole("button", { name: "Close" }));
      expect(screen.queryByRole("dialog", { name: "Filters" })).toBeNull();
      expect(bodyText().join(" ")).not.toContain("Beryl");
      await user.click(screen.getByRole("button", { name: "Filters, 1 active" }));
      const restored = screen.getByRole("dialog", { name: "Filters" });
      expect((within(restored).getByRole("combobox", { name: "Filter Status" }) as HTMLSelectElement).value).toBe("active");
      await user.click(within(restored).getByRole("button", { name: "Clear" }));
      await user.click(within(restored).getByRole("button", { name: "Apply" }));
      expect(bodyText().join(" ")).toContain("Beryl");
      expect(screen.getByRole("button", { name: "Filters" })).toBeTruthy();
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
