import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { Button, DataTable, FieldGroup, FormSection, Input } from "@eaos/ui";
import {
  ADMIN_LAYOUT_TEMPLATES,
  ADMIN_SHELL_GEOMETRY,
  contrastRatio,
  conciseRowActionLabel,
  createLayoutTemplateClient,
  layoutTemplateById,
  layoutTemplateFromConfiguration,
  layoutTemplateScopeId
} from "@eaos/ui/layout";
import { paginationItems, paginationSummary } from "@eaos/ui/pagination";

describe("Admin layout templates", () => {
  it("registers four templates on one shell geometry", () => {
    expect(ADMIN_LAYOUT_TEMPLATES.map((template) => template.id)).toEqual([
      "classic-sidebar",
      "compact-sidebar",
      "horizontal-navigation",
      "workspace-layout"
    ]);
    expect(ADMIN_SHELL_GEOMETRY.topbarHeight).toBe(48);
    expect(ADMIN_SHELL_GEOMETRY.sidebarExpanded).toBe(200);
    expect(ADMIN_SHELL_GEOMETRY.sidebarCollapsed).toBe(76);
    expect(ADMIN_SHELL_GEOMETRY.rightPanelReference).toBe(320);
    expect(ADMIN_SHELL_GEOMETRY.footerHeight).toBe(28);
    for (const template of ADMIN_LAYOUT_TEMPLATES) {
      expect(template.version).toBe("1.0.1");
      expect(template.sidebar.collapsedWidth).toBe(76);
      expect(template.topbar.height).toBe(48);
      expect(template.footer.height).toBe(28);
    }
    expect(layoutTemplateById("missing").id).toBe("classic-sidebar");
    expect(layoutTemplateFromConfiguration([
      { key: "admin.layout.template", value: "horizontal-navigation", status: "Draft" },
      { key: "admin.layout.template", value: "workspace-layout", status: "Active" }
    ]).id).toBe("workspace-layout");
    expect(layoutTemplateFromConfiguration([
      { key: "admin.layout.template", value: "not-a-template", status: "Active" }
    ]).id).toBe("classic-sidebar");
    expect(layoutTemplateScopeId("commerce", "dev-commerce-north")).not.toBe(layoutTemplateScopeId("academy", "dev-academy-campus"));
    expect(layoutTemplateScopeId("commerce", "Instance A")).not.toBe(layoutTemplateScopeId("commerce", "Instance B"));
  });

  it("publishes one instance without changing another", async () => {
    const store = new Map<string, { id: string; eTag: string; scopeId: string; value: string }>();
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (init?.method === "POST") {
        const body = JSON.parse(String(init.body)) as { scopeId: string; value: string };
        const saved = { id: body.scopeId, eTag: "etag-1", scopeId: body.scopeId, value: body.value };
        store.set(body.scopeId, saved);
        return new Response(JSON.stringify(saved), { status: 201, headers: { ETag: "etag-1" } });
      }
      const items = [...store.values()].map((item) => ({ ...item, key: "admin.layout.template", status: "Active", scopeType: "Feature" }));
      return new Response(JSON.stringify({ items }), { status: 200 });
    });
    const client = createLayoutTemplateClient("http://saas.test", fetchImpl as typeof fetch);
    const commerce = layoutTemplateScopeId("commerce", "north")!;
    const academy = layoutTemplateScopeId("academy", "campus")!;
    await client.save(commerce, "horizontal-navigation", null);
    await client.save(academy, "workspace-layout", null);
    expect((await client.load(commerce)).status === "ready" && (await client.load(commerce))).toMatchObject({ status: "ready", stored: { templateId: "horizontal-navigation" } });
    expect(await client.load(academy)).toMatchObject({ status: "ready", stored: { templateId: "workspace-layout" } });
    expect(await client.load("studio")).toEqual({ status: "missing" });
  });
});

describe("pagination sequence", () => {
  it("builds the specified page window with ellipses", () => {
    expect(paginationItems(26, 52)).toEqual([1, 2, 3, "ellipsis", 25, 26, 27, "ellipsis", 50, 51, 52]);
    expect(paginationItems(2, 51)).toEqual([1, 2, 3, "ellipsis", 49, 50, 51]);
    expect(paginationItems(1, 3)).toEqual([1, 2, 3]);
    expect(paginationSummary(2, 25, 1275, 25)).toBe("Showing 26–50 of 1,275 rows | Page 2 of 51");
  });
});

describe("shared control appearance", () => {
  it("maps action names onto semantic button variants", () => {
    const { rerender } = render(<Button action="save">Save</Button>);
    expect(screen.getByRole("button", { name: "Save" }).getAttribute("data-variant")).toBe("success");
    rerender(<Button action="cancel">Cancel</Button>);
    expect(screen.getByRole("button", { name: "Cancel" }).getAttribute("data-variant")).toBe("danger");
    rerender(<Button action="edit">Edit</Button>);
    expect(screen.getByRole("button", { name: "Edit" }).getAttribute("data-variant")).toBe("default");
    rerender(<Button action="close" aria-label="Close" loading><span aria-hidden="true">×</span></Button>);
    const close = screen.getByRole("button", { name: "Close" });
    expect(close.getAttribute("data-variant")).toBe("danger");
    expect(close.getAttribute("data-loading")).toBe("true");
    expect((close as HTMLButtonElement).disabled).toBe(true);
    expect(close.getAttribute("title")).toBe("Close");
  });

  it("gives inputs a visible border before focus", () => {
    render(<Input aria-label="Name" value="" onValueChange={() => undefined} />);
    const input = screen.getByRole("textbox", { name: "Name" });
    // Resting 1px border comes from the Tailwind `border` utility; inline width is
    // intentionally unset so focus can thicken to 2px.
    expect(input.className).toMatch(/(?:^|\s)border(?:\s|$)/);
    expect(input.style.borderWidth).toBe("");
    expect(input.style.borderStyle).toBe("solid");
    expect(input.className).toContain("border-[var(--color-muted-foreground");
    expect(input.style.background).toContain("--color-surface");
    expect(input.style.minHeight).toBe("36px");
  });

  it("collapses a section and reports invalid fields inside it", async () => {
    const user = userEvent.setup();
    render(
      <FormSection title="Details" collapsible invalid>
        <Input aria-label="Code" value="" onValueChange={() => undefined} invalid />
      </FormSection>
    );
    expect(screen.getByRole("status").textContent).toContain("Contains invalid fields");
    await user.click(screen.getByRole("button", { name: "Details" }));
    expect(screen.queryByRole("textbox", { name: "Code" })).toBeNull();
    expect(screen.getByRole("status").textContent).toContain("Contains invalid fields");
  });

  it("collapses a field group", async () => {
    const user = userEvent.setup();
    const onExpandedChange = vi.fn();
    render(
      <FieldGroup legend="Address" collapsible onExpandedChange={onExpandedChange}>
        <Input aria-label="City" value="" onValueChange={() => undefined} />
      </FieldGroup>
    );
    await user.click(screen.getByRole("button", { name: /Address/ }));
    expect(onExpandedChange).toHaveBeenCalledWith(false);
  });
});

describe("row action labels and contrast", () => {
  it("drops the entity name from standard row actions", () => {
    expect(conciseRowActionLabel("Edit Computer")).toBe("Edit");
    expect(conciseRowActionLabel("Delete Customer")).toBe("Delete");
    expect(conciseRowActionLabel("View Product")).toBe("View");
    expect(conciseRowActionLabel("Add New")).toBe("Add New");
    expect(conciseRowActionLabel("Archive")).toBe("Archive");
  });

  it("keeps approved light and dark pairs readable", () => {
    expect(contrastRatio("#111111", "#f5f7fb")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#334155", "#f5f7fb")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#475569", "#ffffff")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#ffffff", "#2563eb")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#ffffff", "#117335")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#000000", "#fbbf24")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#ffffff", "#4d53cc")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#ffffff", "#0f172a")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#cbd5e1", "#0f172a")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#94a3b8", "#1e293b")).toBeGreaterThanOrEqual(4.5);
    expect(contrastRatio("#ffffff", "#1e293b")).toBeGreaterThanOrEqual(4.5);
    const danger = contrastRatio("#ffffff", "#dc2626");
    expect(danger).toBeGreaterThanOrEqual(4.5);
  });
});

describe("DataTable workspace pagination", () => {
  it("pages with icon buttons, a page field, and ellipses", async () => {
    const user = userEvent.setup();
    const onPaginationChange = vi.fn();
    const rows = Array.from({ length: 60 }, (_, index) => ({ id: String(index + 1), name: `Row ${index + 1}` }));
    render(
      <DataTable
        label="Rows"
        data={rows}
        getRowId={(row) => row.id}
        defaultPagination={{ page: 2, pageSize: 25 }}
        pageSizeOptions={[10, 25, 50]}
        onPaginationChange={onPaginationChange}
        enableGlobalFilter={false}
        columns={[{ id: "name", header: "Name", accessor: (row: { name: string }) => row.name }]}
        rowActions={() => <Button action="edit" aria-label="Edit Computer">Edit</Button>}
      />
    );
    const table = screen.getByRole("table", { name: "Rows" });
    expect(table.parentElement?.className).toContain("eaos-data-table-body");
    expect(screen.getByText("Showing 26–50 of 60 rows | Page 2 of 3")).toBeTruthy();
    expect((screen.getByRole("button", { name: "First page" }) as HTMLButtonElement).disabled).toBe(false);
    expect(screen.getByRole("button", { name: "Previous page" }).querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Next page" }).querySelector("svg")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Last page" }).querySelector("svg")).toBeTruthy();
    expect(screen.getAllByRole("button", { name: "Edit Computer" })[0]?.textContent).toBe("Edit");
    const pageNumber = screen.getByRole("textbox", { name: "Page number" });
    await user.clear(pageNumber);
    await user.type(pageNumber, "3");
    await user.tab();
    expect(onPaginationChange).toHaveBeenCalledWith({ page: 3, pageSize: 25 });
    await user.selectOptions(screen.getByRole("combobox", { name: "Rows per page" }), "10");
    expect(onPaginationChange).toHaveBeenCalledWith({ page: 1, pageSize: 10 });
  });
});
