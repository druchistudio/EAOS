import React, { useEffect, useMemo, useState, type CSSProperties, type ReactNode } from "react";
import { useAppliedComponent, resolveAppliedTreatment } from "./treatment/applied-admin";
import { TreatmentStyles, treatmentStyle } from "./treatment/host";
import { useRenderedTreatment } from "./treatment/host";
import {
  columnFilteringFeature,
  createFilteredRowModel,
  createSortedRowModel,
  globalFilteringFeature,
  rowSortingFeature,
  tableFeatures,
  useTable
} from "@tanstack/react-table";
import { PaginationBar } from "./data-table-pagination";
import { Button } from "./button";
import { Checkbox } from "./checkbox";
import { DatePicker } from "./date-picker";
import { Dialog } from "./dialog";
import { Input } from "./input";
import { Label } from "./label";
import { Select } from "./select";
import {
  captionTextStyle,
  errorTextStyle,
  primaryContentTextStyle,
  tableCellTextStyle,
  tableHeaderTextStyle
} from "./form-control";
import type {
  DataTableCellContext,
  DataTableColumn,
  DataTableFooterContext,
  DataTableHeaderContext,
  DataTablePaginationState,
  DataTableProps,
  DataTableRowSelectionState,
  DataTableSortingState
} from "./data-table-types";

const features = tableFeatures({
  columnFilteringFeature,
  globalFilteringFeature,
  rowSortingFeature,
  filteredRowModel: createFilteredRowModel(),
  sortedRowModel: createSortedRowModel()
});

const wrapperClass = "eaos-data-table tw:flex min-h-0 min-w-0 max-w-full flex-col";
const tableClass = "w-full border-collapse text-left";
const cellClass = "border-b border-[var(--color-input,#d5deea)] bg-[var(--color-surface,#ffffff)] px-3 align-middle break-words";
const headerClass = "border-b border-[var(--color-input,#d5deea)] bg-[var(--color-background,#f5f7fb)] px-3 text-left align-middle break-words";
const treatedCellClass = "vt-cell border-b px-3 align-middle break-words";
const treatedHeaderClass = "vt-head border-b px-3 text-left align-middle break-words";
const compactCellClass = cellClass;
const compactHeaderClass = headerClass;
const sortButtonClass = "eaos-sort-button rounded-sm outline-none focus-visible:ring-2 focus-visible:ring-offset-2";

const tableLayoutStyle = `
.eaos-data-table { padding: 2px 3px 0; --eaos-table-row-height: calc(var(--eaos-role-table-cell-text-size, var(--eaos-font-body, 1rem)) * var(--eaos-role-table-cell-text-line-height, 1.5) + 8px); }
.eaos-data-table[data-density="compact"] { --eaos-table-row-height: calc(var(--eaos-role-table-cell-text-size, var(--eaos-font-body, 1rem)) * var(--eaos-role-table-cell-text-line-height, 1.5) + 4px); }
.eaos-data-table thead th, .eaos-data-table thead td, .eaos-data-table tbody td, .eaos-data-table tfoot td { height: var(--eaos-table-row-height); vertical-align: middle; box-sizing: border-box; color: var(--color-foreground, #111111); }
.eaos-data-table thead th, .eaos-data-table thead td { padding-top: 2px; padding-bottom: 2px; }
.eaos-data-table tbody td, .eaos-data-table tfoot td { padding-top: 0; padding-bottom: 0; }
.eaos-data-table td code { font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, "Liberation Mono", monospace; font-size: var(--eaos-role-table-cell-text-size, 1em); font-weight: var(--eaos-role-table-cell-text-weight, inherit); line-height: var(--eaos-role-table-cell-text-line-height, inherit); letter-spacing: var(--eaos-role-table-cell-text-spacing, inherit); color: inherit; }
.eaos-data-table thead th { position: sticky; top: 0; z-index: 2; background: var(--color-background, #f5f7fb); font-weight: 600; }
.eaos-data-table thead td { position: sticky; top: var(--eaos-table-row-height); z-index: 1; background: var(--color-background, #f5f7fb); }
.eaos-data-table tbody tr:hover td { background: color-mix(in srgb, var(--color-primary, #2563eb) 7%, var(--color-surface, #ffffff)); }
.eaos-data-table tbody td, .eaos-data-table tfoot td { background: var(--color-surface, #ffffff); }
.eaos-data-table thead th[data-sortable="true"] { cursor: pointer; }
.eaos-data-table thead th[data-sortable="true"]:hover { background: color-mix(in srgb, var(--color-primary, #2563eb) 10%, var(--color-background, #f5f7fb)); }
.eaos-data-table thead th[aria-sort="ascending"], .eaos-data-table thead th[aria-sort="descending"] { background: color-mix(in srgb, var(--color-primary, #2563eb) 16%, var(--color-background, #f5f7fb)); }
.eaos-data-table .eaos-sort-button { display: flex; align-items: center; gap: 4px; width: 100%; height: 100%; margin: 0; padding: 0; border: 0; background: transparent; color: inherit; font: inherit; text-align: inherit; cursor: pointer; }
.eaos-data-table .eaos-sort-mark { display: inline-flex; flex: 0 0 0.875rem; width: 0.875rem; justify-content: center; }
.eaos-data-table .eaos-col-resize { position: absolute; top: 0; right: 0; bottom: 0; width: 8px; cursor: col-resize; touch-action: none; }
.eaos-data-table .eaos-col-resize::after { content: ""; position: absolute; top: 20%; bottom: 20%; left: 3px; width: 1px; background: var(--color-input, #d5deea); }
.eaos-data-table .eaos-table-pager { height: var(--eaos-table-row-height); min-height: var(--eaos-table-row-height); max-height: var(--eaos-table-row-height); box-sizing: border-box; align-items: center; overflow-x: auto; padding-top: 3px; padding-bottom: 0; }
.eaos-data-table .eaos-table-toolbar { display: flex; flex-direction: row; align-items: center; justify-content: space-between; gap: 12px; min-width: 0; min-height: var(--eaos-table-row-height); }
.eaos-data-table .eaos-table-heading { display: flex; align-items: center; gap: 8px; min-width: 0; }
.eaos-data-table .eaos-table-title { flex: 0 1 auto; min-width: 0; margin: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-family: var(--eaos-role-section-header-text-family, inherit); font-weight: var(--eaos-role-section-header-text-weight, 600); font-size: var(--eaos-role-section-header-text-size, 1.125rem); line-height: var(--eaos-role-section-header-text-line-height, 1.3); letter-spacing: var(--eaos-role-section-header-text-spacing, 0em); }
.eaos-data-table .eaos-table-actions { display: flex; flex: 1 1 auto; align-items: center; justify-content: flex-end; gap: 8px; min-width: 0; overflow-x: auto; }
.eaos-data-table table { width: max-content; min-width: 100%; }
.eaos-data-table .eaos-header-filter { width: 100%; min-height: 0; height: 24px; padding: 0 4px; }
.eaos-data-table .eaos-sr-only { position: absolute; width: 1px; height: 1px; padding: 0; margin: -1px; overflow: hidden; clip: rect(0, 0, 0, 0); white-space: nowrap; border: 0; }
.eaos-data-table .eaos-filter-fields { display: grid; gap: 12px; }
.eaos-data-table .eaos-filter-actions { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 12px; }
@media (max-width: 800px) {
  .eaos-data-table .eaos-table-toolbar { flex-direction: column; align-items: stretch; }
  .eaos-data-table .eaos-table-actions { justify-content: flex-start; flex-wrap: wrap; overflow-x: visible; }
  .eaos-data-table .eaos-table-filters { display: none; }
}
@media (min-width: 801px) {
  .eaos-data-table .eaos-table-filter-trigger { display: none; }
}
`;

export function DataTable<TData>({
  data,
  columns,
  getRowId,
  label,
  className,
  mode = "client",
  loading = false,
  error = null,
  empty,
  sorting,
  defaultSorting = [],
  onSortingChange,
  globalFilter,
  defaultGlobalFilter = "",
  onGlobalFilterChange,
  pagination,
  defaultPagination = { page: 1, pageSize: 25 },
  onPaginationChange,
  pageSizeOptions = [25],
  showPagination = true,
  rowCount,
  selection,
  defaultSelection = {},
  onSelectionChange,
  enableRowSelection = false,
  getRowLabel,
  treatment = null,
  treatmentMode = "light",
  treatmentViewport = "regular",
  treatmentPage,
  enableMultiSort = false,
  enableGlobalFilter = true,
  enableColumnFilters = false,
  columnFilters,
  defaultColumnFilters = {},
  onColumnFiltersChange,
  enableColumnCustomization = false,
  columnVisibility,
  defaultColumnVisibility = {},
  onColumnVisibilityChange,
  columnOrder,
  defaultColumnOrder = [],
  onColumnOrderChange,
  enableColumnResizing = false,
  columnSizing,
  defaultColumnSizing = {},
  onColumnSizingChange,
  enableGrouping = false,
  grouping,
  defaultGrouping = [],
  onGroupingChange,
  onResetPreferences,
  toolbarActions,
  titleActions,
  showTitle = true,
  rowActions,
  density = "regular"
}: DataTableProps<TData>) {
  const applied = useAppliedComponent("table");
  const effective = resolveAppliedTreatment(treatment, applied, treatmentMode, treatmentPage);
  const rendered = useRenderedTreatment(effective.treatment, "table", effective.mode, treatmentViewport, effective.page);
  const compact = density === "compact" && !rendered;
  const headClass = rendered ? treatedHeaderClass : compact ? compactHeaderClass : headerClass;
  const bodyClass = rendered ? treatedCellClass : compact ? compactCellClass : cellClass;
  const duplicateId = duplicateColumnId(columns);
  const [uncontrolledSorting, setUncontrolledSorting] = useState<DataTableSortingState>(defaultSorting);
  const sortingState = sorting ?? uncontrolledSorting;
  const activeSort = sortingState[0] ?? null;
  const [uncontrolledFilter, setUncontrolledFilter] = useState(defaultGlobalFilter);
  // Controlled search keeps a local draft so keystrokes survive when a parent
  // freezes `globalFilter` (for example an empty string with a no-op onChange).
  // The draft syncs only when the prop changes from outside this table.
  const [controlledDraft, setControlledDraft] = useState(globalFilter ?? "");
  const lastControlledProp = React.useRef(globalFilter);
  React.useEffect(() => {
    if (globalFilter === undefined) return;
    if (globalFilter === lastControlledProp.current) return;
    lastControlledProp.current = globalFilter;
    setControlledDraft(globalFilter);
  }, [globalFilter]);
  const filterState = globalFilter === undefined ? uncontrolledFilter : controlledDraft;
  const [uncontrolledPagination, setUncontrolledPagination] = useState<DataTablePaginationState>(defaultPagination);
  const paginationState = normalizePagination(pagination ?? uncontrolledPagination);
  const [uncontrolledSelection, setUncontrolledSelection] = useState<DataTableRowSelectionState>(defaultSelection);
  const selectionState = selection ?? uncontrolledSelection;
  const [uncontrolledColumnFilters, setUncontrolledColumnFilters] = useState<Record<string, string>>({ ...defaultColumnFilters });
  const columnFilterState = columnFilters ?? uncontrolledColumnFilters;
  const [uncontrolledVisibility, setUncontrolledVisibility] = useState<Record<string, boolean>>({ ...defaultColumnVisibility });
  const visibilityState = columnVisibility ?? uncontrolledVisibility;
  const [uncontrolledOrder, setUncontrolledOrder] = useState<readonly string[]>(defaultColumnOrder);
  const orderState = columnOrder ?? uncontrolledOrder;
  const [uncontrolledSizing, setUncontrolledSizing] = useState<Record<string, number>>({ ...defaultColumnSizing });
  const sizingState = columnSizing ?? uncontrolledSizing;
  const [uncontrolledGrouping, setUncontrolledGrouping] = useState<readonly string[]>(defaultGrouping);
  const groupingState = grouping ?? uncontrolledGrouping;
  const [collapsedGroups, setCollapsedGroups] = useState<ReadonlySet<string>>(new Set());
  const [columnsOpen, setColumnsOpen] = useState(false);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [draftFilters, setDraftFilters] = useState<Record<string, string>>({});
  const narrow = useNarrowTable();
  const previousOrder = React.useRef<readonly string[]>([]);
  const shown = useMemo(
    () => presentColumns(columns, enableColumnCustomization, orderState, visibilityState),
    [columns, enableColumnCustomization, orderState, visibilityState]
  );
  const source = useMemo(() => data.slice(), [data]);
  const engineColumns = useMemo(
    () =>
      (duplicateId === null ? columns : []).map((column) => ({
        id: column.id,
        accessorFn: (row: TData) => (column.accessor ? column.accessor(row) : undefined),
        header: column.id,
        enableSorting: column.enableSorting !== false,
        sortUndefined: false as const,
        sortFn: (rowA: { id: string; original: TData; index: number }, rowB: { id: string; original: TData; index: number }) =>
          compareColumn(rowA, rowB, column, sortingState.find((item) => item.id === column.id)?.direction ?? "asc", previousOrder.current)
      })),
    [columns, duplicateId, sortingState]
  );
  const table = useTable({
    features,
    data: source as never,
    columns: engineColumns as never,
    getRowId: getRowId as never,
    manualSorting: mode === "server",
    manualFiltering: mode === "server",
    enableMultiSort,
    globalFilterFn: ((row: { original: TData }, _columnId: string, filterValue: unknown) =>
      rowMatches(row.original, columns, typeof filterValue === "string" ? filterValue : "")) as never,
    state: {
      sorting: (enableMultiSort ? sortingState : activeSort ? [activeSort] : []).map((item) => ({ id: item.id, desc: false })),
      globalFilter: filterState
    }
  });
  const rowModel = table.getRowModel().rows.map((row) => ({
    id: row.id,
    original: row.original as TData
  }));
  previousOrder.current = rowModel.map((row) => row.id);
  const columnFilteredModel = enableColumnFilters && mode === "client"
    ? rowModel.filter((row) => matchesColumnFilters(row.original, columns, columnFilterState))
    : rowModel;
  const orderedModel = enableGrouping && groupingState.length > 0 && mode === "client"
    ? sortByGroup(columnFilteredModel, groupingState[0] ?? "", columns)
    : columnFilteredModel;
  const filteredCount = orderedModel.length;
  const pageStart = (paginationState.page - 1) * paginationState.pageSize;
  const visibleModel = mode === "client" ? orderedModel.slice(pageStart, pageStart + paginationState.pageSize) : orderedModel;
  const renderedRows = visibleModel.map((row) => row.original);
  const showRows = duplicateId === null && error === null && !(loading && data.length === 0);
  const footerRows = showRows ? renderedRows : [];
  const commitPagination = (next: DataTablePaginationState) => {
    const normalized = normalizePagination(next);
    if (pagination === undefined) setUncontrolledPagination(normalized);
    onPaginationChange?.(normalized);
  };
  const commitSelection = (next: DataTableRowSelectionState) => {
    if (selection === undefined) setUncontrolledSelection(next);
    onSelectionChange?.(next);
  };
  const columnCount = Math.max(shown.length + (enableRowSelection ? 1 : 0) + (rowActions ? 1 : 0), 1);
  const commitVisibility = (next: Record<string, boolean>) => {
    if (columnVisibility === undefined) setUncontrolledVisibility(next);
    onColumnVisibilityChange?.(next);
  };
  const commitOrder = (next: readonly string[]) => {
    if (columnOrder === undefined) setUncontrolledOrder(next);
    onColumnOrderChange?.(next);
  };
  const commitSizing = (next: Record<string, number>) => {
    if (columnSizing === undefined) setUncontrolledSizing(next);
    onColumnSizingChange?.(next);
  };
  const commitGrouping = (next: readonly string[]) => {
    if (grouping === undefined) setUncontrolledGrouping(next);
    onGroupingChange?.(next);
    setCollapsedGroups(new Set());
  };
  const commitColumnFilters = (next: Record<string, string>) => {
    if (columnFilters === undefined) setUncontrolledColumnFilters(next);
    onColumnFiltersChange?.(next);
    const nextPage = { page: 1, pageSize: paginationState.pageSize };
    if (pagination === undefined) setUncontrolledPagination(nextPage);
    onPaginationChange?.(nextPage);
  };
  const resetPreferences = () => {
    const visibility = { ...defaultColumnVisibility };
    const order = defaultColumnOrder;
    const sizing = { ...defaultColumnSizing };
    const filters = { ...defaultColumnFilters };
    if (columnVisibility === undefined) setUncontrolledVisibility(visibility);
    if (columnOrder === undefined) setUncontrolledOrder(order);
    if (columnSizing === undefined) setUncontrolledSizing(sizing);
    if (columnFilters === undefined) setUncontrolledColumnFilters(filters);
    if (sorting === undefined) setUncontrolledSorting(defaultSorting);
    if (grouping === undefined) setUncontrolledGrouping(defaultGrouping);
    onColumnVisibilityChange?.(visibility);
    onColumnOrderChange?.(order);
    onColumnSizingChange?.(sizing);
    onColumnFiltersChange?.(filters);
    onSortingChange?.(defaultSorting);
    onGroupingChange?.(defaultGrouping);
    onResetPreferences?.();
    setCollapsedGroups(new Set());
  };
  const pageIds = visibleModel.map((row) => row.id);
  const pageAllSelected = pageIds.length > 0 && pageIds.every((id) => selectionState[id] === true);
  const moveColumn = (id: string, delta: number) => {
    const current = orderState.length > 0 ? [...orderState] : columns.map((column) => column.id);
    for (const column of columns) if (!current.includes(column.id)) current.push(column.id);
    const index = current.indexOf(id);
    const target = index + delta;
    if (index < 0 || target < 0 || target >= current.length) return;
    const [item] = current.splice(index, 1);
    if (item === undefined) return;
    current.splice(target, 0, item);
    commitOrder(current);
  };
  const resizeTo = (id: string, width: number, minWidth?: number) => {
    commitSizing({ ...sizingState, [id]: Math.max(minWidth ?? 72, Math.round(width)) });
  };
  const resizeByKey = (event: React.KeyboardEvent<HTMLButtonElement>, id: string, minWidth?: number) => {
    if (event.key !== "ArrowRight" && event.key !== "ArrowLeft") return;
    event.preventDefault();
    const current = sizingState[id] ?? minWidth ?? 160;
    resizeTo(id, current + (event.key === "ArrowRight" ? 16 : -16), minWidth);
  };
  const startResize = (event: React.PointerEvent<HTMLButtonElement>, id: string, minWidth?: number) => {
    event.preventDefault();
    event.stopPropagation();
    const startX = event.clientX;
    const startWidth = sizingState[id] ?? event.currentTarget.parentElement?.getBoundingClientRect().width ?? minWidth ?? 160;
    const previousUserSelect = document.body.style.userSelect;
    document.body.style.userSelect = "none";
    const move = (pointer: PointerEvent) => resizeTo(id, startWidth + pointer.clientX - startX, minWidth);
    const stop = () => {
      document.body.style.userSelect = previousUserSelect;
      window.removeEventListener("pointermove", move);
      window.removeEventListener("pointerup", stop);
    };
    window.addEventListener("pointermove", move);
    window.addEventListener("pointerup", stop);
  };
  const renderDataRows = () => {
    const groupId = enableGrouping ? groupingState[0] : undefined;
    const groupColumn = groupId ? columns.find((column) => column.id === groupId) : undefined;
    let previousKey = "";
    const nodes: ReactNode[] = [];
    for (const row of visibleModel) {
      const rowId = row.id;
      if (groupColumn) {
        const value = groupColumn.accessor ? groupColumn.accessor(row.original) : undefined;
        const labelText = displayText(value) || "Empty";
        const key = `${groupColumn.id}:${labelText}`;
        if (key !== previousKey) {
          previousKey = key;
          const collapsed = collapsedGroups.has(key);
          nodes.push(
            <tr key={key}>
              <th data-typography-role="data-table-header" className={headClass} scope="rowgroup" colSpan={columnCount} style={tableHeaderTextStyle}>
                <Button
                  size="sm"
                  variant="ghost"
                  aria-expanded={!collapsed}
                  style={{ minHeight: 0, height: "calc(var(--eaos-table-row-height) - 4px)", paddingTop: 0, paddingBottom: 0 }}
                  onClick={() => {
                    setCollapsedGroups((current) => {
                      const next = new Set(current);
                      if (next.has(key)) next.delete(key);
                      else next.add(key);
                      return next;
                    });
                  }}
                >
                  {collapsed ? `Expand ${labelText}` : `Collapse ${labelText}`}
                </Button>
              </th>
            </tr>
          );
        }
        if (collapsedGroups.has(key)) continue;
      }
      nodes.push(
        <tr key={rowId} data-selected={selectionState[rowId] === true ? "true" : undefined}>
          {enableRowSelection ? (
            <td data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle}>
              <Checkbox
                aria-label={getRowLabel ? getRowLabel(row.original, rowId) : `Select row ${rowId}`}
                value={selectionState[rowId] === true}
                onValueChange={(checked) => commitSelection(setPageSelection(selectionState, [rowId], checked))}
              />
            </td>
          ) : null}
          {shown.map((column) => {
            const value = column.accessor ? column.accessor(row.original) : undefined;
            return (
              <td key={column.id} data-typography-role="data-table-cell" className={composeClassNames(bodyClass, column.truncate ? "max-w-xs overflow-hidden text-ellipsis whitespace-nowrap" : undefined)} style={{ ...tableCellTextStyle, ...columnBox(column, sizingState, enableColumnResizing) }} title={column.truncate ? displayText(value) : undefined}>
                {renderCell(column, row.original, rowId, value)}
              </td>
            );
          })}
          {rowActions ? <td data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle}>{rowActions(row.original, rowId)}</td> : null}
        </tr>
      );
    }
    return nodes;
  };

  return (
    <div
      className={composeClassNames(wrapperClass, className)}
      data-mode={mode}
      data-loading={loading ? "true" : "false"}
      data-density={density}
      data-vt={rendered?.scope}
      aria-busy={loading}
      style={{ ...primaryContentTextStyle, height: "100%", maxHeight: "100%", minHeight: 0, overflow: "hidden", ...(rendered ? treatmentStyle(rendered.variables) : {}) }}
    >
      <style>{tableLayoutStyle}</style>
      {rendered ? <TreatmentStyles /> : null}
      {duplicateId !== null ? (
        <div role="alert" data-typography-role="form-error" style={errorTextStyle}>Duplicate column id "{duplicateId}".</div>
      ) : (
        <>
        <div className="eaos-table-toolbar" data-narrow={narrow ? "true" : "false"}>
          <div className="eaos-table-heading">
            {showTitle ? <TableGlyph /> : null}
            {showTitle ? <p className="eaos-table-title" data-typography-role="section-title" aria-hidden="true">{label}</p> : null}
            {titleActions}
          </div>
          <div className="eaos-table-actions">
            {enableGlobalFilter ? (
              <Input
                aria-label="Search rows"
                placeholder="Search"
                className={rendered ? "vt-search eaos-header-filter" : "eaos-header-filter"}
                value={filterState}
                style={{ width: "11rem", maxWidth: "36vw", minHeight: 0, height: 24, padding: "4px" }}
                onValueChange={(next) => {
                  if (globalFilter === undefined) setUncontrolledFilter(next);
                  else setControlledDraft(next);
                  onGlobalFilterChange?.(next);
                  const nextPage = { page: 1, pageSize: paginationState.pageSize };
                  if (pagination === undefined) setUncontrolledPagination(nextPage);
                  onPaginationChange?.(nextPage);
                }}
              />
            ) : null}
            {enableColumnFilters && narrow ? (
              <Button
                size="sm"
                variant="outline"
                className="eaos-table-filter-trigger"
                aria-label={activeFilterCount(columnFilterState) > 0 ? `Filters, ${activeFilterCount(columnFilterState)} active` : "Filters"}
                onClick={() => {
                  setDraftFilters({ ...columnFilterState });
                  setFiltersOpen(true);
                }}
              >
                <FilterGlyph />
                {activeFilterCount(columnFilterState) > 0 ? <span>{activeFilterCount(columnFilterState)}</span> : null}
              </Button>
            ) : null}
            {enableColumnCustomization ? (
              <Button size="sm" variant="outline" aria-expanded={columnsOpen} onClick={() => setColumnsOpen((open) => !open)}>Columns</Button>
            ) : null}
            {enableGrouping ? (
              <Label style={{ display: "inline-flex", alignItems: "center", gap: 8, whiteSpace: "nowrap" }}>
                Group By
                <Select
                  aria-label="Group by"
                  value={groupingState[0] ?? ""}
                  style={{ width: "9rem" }}
                  onValueChange={(value) => commitGrouping(value ? [value] : [])}
                >
                  <option value="">None</option>
                  {columns.filter((column) => column.enableGrouping === true).map((column) => (
                    <option key={column.id} value={column.id}>{columnLabel(column)}</option>
                  ))}
                </Select>
              </Label>
            ) : null}
            {toolbarActions}
          </div>
        </div>
        <Dialog open={filtersOpen} title="Filters" onClose={() => setFiltersOpen(false)}>
          <div className="eaos-filter-fields">
            {shown.filter((column) => column.enableFiltering !== false).map((column) => (
              <Label key={column.id} style={{ display: "tw:flex", flexDirection: "column", alignItems: "stretch", gap: 4 }}>
                {columnLabel(column)}
                {columnFilterControl(column, draftFilters[column.id] ?? "", (value) => setDraftFilters((current) => ({ ...current, [column.id]: value })), "dialog")}
              </Label>
            ))}
          </div>
          <div className="eaos-filter-actions">
            <Button size="sm" onClick={() => { commitColumnFilters(draftFilters); setFiltersOpen(false); }}>Apply</Button>
            <Button size="sm" variant="outline" onClick={() => setDraftFilters({})}>Clear</Button>
            <Button size="sm" variant="outline" onClick={() => setFiltersOpen(false)}>Close</Button>
          </div>
        </Dialog>
        {columnsOpen && enableColumnCustomization ? (
          <div role="dialog" aria-label="Columns" className="tw:grid tw:gap-2 tw:py-2">
            {columns.map((column) => {
              const labelText = columnLabel(column);
              const hidden = visibilityState[column.id] === false;
              return (
                <div key={column.id} className="tw:flex tw:flex-wrap tw:items-center tw:gap-2">
                  <Label>
                    <Checkbox
                      value={!hidden || column.enableHiding === false}
                      disabled={column.enableHiding === false}
                      onValueChange={() => commitVisibility({ ...visibilityState, [column.id]: hidden })}
                    />
                    {`Show ${labelText}`}
                  </Label>
                  <Button size="sm" variant="outline" aria-label={`Move ${labelText} earlier`} onClick={() => moveColumn(column.id, -1)}>Move earlier</Button>
                  <Button size="sm" variant="outline" aria-label={`Move ${labelText} later`} onClick={() => moveColumn(column.id, 1)}>Move later</Button>
                </div>
              );
            })}
            <Button size="sm" variant="outline" onClick={resetPreferences}>Reset columns</Button>
            <Button size="sm" variant="outline" onClick={() => setColumnsOpen(false)}>Close</Button>
          </div>
        ) : null}
        {!(loading && data.length === 0) && !filterMessage(mode, filteredCount, paginationState, rowCount).startsWith("Page ") ? (
          <p className="eaos-sr-only" data-typography-role="body-small" role="status">{filterMessage(mode, filteredCount, paginationState, rowCount)}</p>
        ) : null}
        <div className="eaos-data-table-body" style={{ flex: "1 1 auto", minHeight: 0, minWidth: 0, overflow: "auto", maxHeight: "calc(100dvh - 148px)" }}>
        <table className={tableClass}>
          <caption className="eaos-sr-only" data-typography-role="caption" style={captionTextStyle}>{label}</caption>
          <thead>
            <tr>
              {enableRowSelection ? (
                <th data-typography-role="data-table-header" scope="col" className={headClass} style={tableHeaderTextStyle}>
                  <Checkbox
                    aria-label="Select all rows on this page"
                    value={pageAllSelected}
                    onValueChange={(checked) => commitSelection(setPageSelection(selectionState, pageIds, checked))}
                  />
                </th>
              ) : null}
              {shown.map((column) => {
                const direction = sortingState.find((item) => item.id === column.id)?.direction ?? "none";
                const sortable = column.enableSorting !== false;
                const box = columnBox(column, sizingState, enableColumnResizing);
                return (
                  <th key={column.id} data-typography-role="data-table-header" scope="col" className={headClass} style={{ ...tableHeaderTextStyle, ...box }} aria-sort={sortable ? ariaSort(direction) : undefined} data-sortable={sortable ? "true" : undefined}>
                    {sortable ? (
                      <button
                        type="button"
                        className={sortButtonClass}
                        onClick={() => {
                          const next = cycleSort(sortingState, column.id, enableMultiSort);
                          if (sorting === undefined) setUncontrolledSorting(next);
                          onSortingChange?.(next);
                        }}
                      >
                        <span>{renderHeader(column, direction)}</span>
                        <span className="eaos-sort-mark" aria-hidden="true">{direction === "asc" ? "↑" : direction === "desc" ? "↓" : ""}</span>
                      </button>
                    ) : (
                      renderHeader(column, direction)
                    )}
                    {enableColumnResizing ? (
                      <button
                        type="button"
                        className="eaos-col-resize tw:cursor-col-resize tw:border-0 tw:bg-transparent tw:p-0"
                        aria-label={`Resize column ${column.id}`}
                        onKeyDown={(event) => resizeByKey(event, column.id, column.minWidth)}
                        onPointerDown={(event) => startResize(event, column.id, column.minWidth)}
                      />
                    ) : null}
                  </th>
                );
              })}
              {rowActions ? <th data-typography-role="data-table-header" scope="col" className={headClass} style={tableHeaderTextStyle}>Actions</th> : null}
            </tr>
            {enableColumnFilters && !narrow ? (
              <tr>
                {enableRowSelection ? <td data-typography-role="data-table-header" className={headClass} /> : null}
                {shown.map((column) => (
                  <td key={column.id} data-typography-role="data-table-header" className={headClass}>
                    {column.enableFiltering === false ? null : columnFilterControl(column, columnFilterState[column.id] ?? "", (value) => commitColumnFilters({ ...columnFilterState, [column.id]: value }), "header")}
                  </td>
                ))}
                {rowActions ? <td data-typography-role="data-table-header" className={headClass} /> : null}
              </tr>
            ) : null}
          </thead>
          <tbody>
            {error !== null ? null : loading && data.length === 0 ? (
              <tr>
                <td data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle} colSpan={columnCount}>
                  <div role="status">Loading.</div>
                </td>
              </tr>
            ) : showRows && renderedRows.length === 0 ? (
              <tr>
                <td data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle} colSpan={columnCount}>
                  {empty ?? "No rows to display."}
                </td>
              </tr>
            ) : showRows ? (
              renderDataRows()
            ) : null}
          </tbody>
          {shown.some((column) => column.footer !== undefined) ? (
            <tfoot>
              <tr>
                {enableRowSelection ? <td data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle} /> : null}
                {shown.map((column) => (
                  <td key={column.id} data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle}>
                    {renderFooter(column, footerRows)}
                  </td>
                ))}
                {rowActions ? <td data-typography-role="data-table-cell" className={bodyClass} style={tableCellTextStyle} /> : null}
              </tr>
            </tfoot>
          ) : null}
        </table>
        </div>
        {showPagination ? <PaginationBar
          page={paginationState.page}
          pageSize={paginationState.pageSize}
          pageCount={mode === "server" && rowCount === undefined ? paginationState.page + 1 : Math.max(1, Math.ceil(((mode === "server" ? rowCount : filteredCount) ?? 0) / paginationState.pageSize))}
          total={mode === "server" && rowCount === undefined ? null : (mode === "server" ? rowCount ?? 0 : filteredCount)}
          visibleCount={visibleModel.length}
          pageSizeOptions={pageSizeOptions}
          nextDisabled={nextPageDisabled(mode, paginationState, filteredCount, rowCount)}
          onPaginationChange={commitPagination}
        /> : null}
        </>
      )}
      {error !== null && duplicateId === null ? (
        <div role="alert" data-typography-role="form-error" style={errorTextStyle}>
          <p>{error.message}</p>
          {error.onRetry ? (
            <Button size="sm" onClick={error.onRetry}>Retry</Button>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}

function renderHeader<TData>(column: DataTableColumn<TData>, direction: "asc" | "desc" | "none"): ReactNode {
  const context: DataTableHeaderContext<TData> = { columnId: column.id, direction };
  return typeof column.header === "function" ? column.header(context) : column.header;
}

function cycleSort(current: DataTableSortingState, columnId: string, multi = false): DataTableSortingState {
  if (!multi) {
    const active = current[0];
    if (active === undefined || active.id !== columnId) return [{ id: columnId, direction: "asc" }];
    if (active.direction === "asc") return [{ id: columnId, direction: "desc" }];
    return [];
  }
  const index = current.findIndex((item) => item.id === columnId);
  if (index < 0) return [...current, { id: columnId, direction: "asc" }];
  const active = current[index];
  if (active?.direction === "asc") return current.map((item, itemIndex) => itemIndex === index ? { id: columnId, direction: "desc" } : item);
  return current.filter((_, itemIndex) => itemIndex !== index);
}

function ariaSort(direction: "asc" | "desc" | "none"): "ascending" | "descending" | "none" {
  if (direction === "asc") return "ascending";
  if (direction === "desc") return "descending";
  return "none";
}

function compareColumn<TData>(
  rowA: { id: string; original: TData; index: number },
  rowB: { id: string; original: TData; index: number },
  column: DataTableColumn<TData>,
  direction: "asc" | "desc",
  previousOrder: readonly string[]
): number {
  const left = column.accessor ? column.accessor(rowA.original) : undefined;
  const right = column.accessor ? column.accessor(rowB.original) : undefined;
  const signed = direction === "desc" ? -compareAscending(left, right) : compareAscending(left, right);
  if (signed !== 0) return signed;
  return positionBeforeSort(rowA, previousOrder) - positionBeforeSort(rowB, previousOrder);
}

function positionBeforeSort(row: { id: string; index: number }, previousOrder: readonly string[]): number {
  const position = previousOrder.indexOf(row.id);
  return position === -1 ? row.index : position;
}

function compareAscending(left: unknown, right: unknown): number {
  if (left == null && right == null) return 0;
  if (left == null) return 1;
  if (right == null) return -1;
  if (typeof left === "number" && typeof right === "number") return left - right;
  return String(left).localeCompare(String(right));
}

function renderCell<TData>(column: DataTableColumn<TData>, row: TData, rowId: string, value: unknown): ReactNode {
  if (column.cell) {
    const context: DataTableCellContext<TData> = { row, rowId, columnId: column.id, value };
    return column.cell(context);
  }
  return displayText(value);
}

function renderFooter<TData>(column: DataTableColumn<TData>, rows: readonly TData[]): ReactNode {
  if (column.footer === undefined) return null;
  if (typeof column.footer === "function") {
    const context: DataTableFooterContext<TData> = { columnId: column.id, rows };
    return column.footer(context);
  }
  return column.footer;
}

function displayText(value: unknown): string {
  if (typeof value === "string" || typeof value === "number" || typeof value === "boolean") return String(value);
  return "";
}

function setPageSelection(
  current: DataTableRowSelectionState,
  ids: readonly string[],
  selected: boolean
): DataTableRowSelectionState {
  const next: Record<string, boolean> = { ...current };
  for (const id of ids) {
    if (selected) next[id] = true;
    else delete next[id];
  }
  return next;
}

function normalizePagination(value: DataTablePaginationState): DataTablePaginationState {
  return {
    page: value.page < 1 ? 1 : value.page,
    pageSize: value.pageSize < 1 ? 25 : value.pageSize
  };
}

function rowMatches<TData>(row: TData, columns: readonly DataTableColumn<TData>[], filterValue: string): boolean {
  if (filterValue === "") return true;
  const query = filterValue.toLowerCase();
  return columns.some((column) => {
    if (!column.accessor) return false;
    return filterText(column.accessor(row)).toLowerCase().includes(query);
  });
}

function filterText(value: unknown): string {
  if (typeof value === "string" || typeof value === "number" || typeof value === "boolean") return String(value);
  return "";
}

function nextPageDisabled(
  mode: "client" | "server",
  paginationState: DataTablePaginationState,
  filteredCount: number,
  rowCount: number | undefined
): boolean {
  if (mode === "server" && rowCount === undefined) return false;
  const total = mode === "server" ? rowCount ?? 0 : filteredCount;
  return paginationState.page >= Math.max(1, Math.ceil(total / paginationState.pageSize));
}

function filterMessage(
  mode: "client" | "server",
  visibleCount: number,
  paginationState: DataTablePaginationState,
  rowCount: number | undefined
): string {
  if (mode === "client") return `${visibleCount} rows.`;
  if (rowCount === undefined) return "Showing this page.";
  const lastPage = Math.max(1, Math.ceil(rowCount / paginationState.pageSize));
  return `Page ${paginationState.page} of ${lastPage}.`;
}

function duplicateColumnId<TData>(columns: readonly DataTableColumn<TData>[]): string | null {
  const seen = new Set<string>();
  for (const column of columns) {
    if (seen.has(column.id)) return column.id;
    seen.add(column.id);
  }
  return null;
}

function composeClassNames(...parts: Array<string | undefined>): string {
  return parts.filter((part) => part !== undefined && part.trim().length > 0).join(" ");
}

function presentColumns<TData>(
  columns: readonly DataTableColumn<TData>[],
  customize: boolean,
  order: readonly string[],
  visibility: Readonly<Record<string, boolean>>
): readonly DataTableColumn<TData>[] {
  const ordered = order.length > 0 ? applyOrder(columns, order) : columns;
  if (!customize) return ordered;
  return ordered.filter((column) => column.enableHiding === false || visibility[column.id] !== false);
}

function applyOrder<TData>(columns: readonly DataTableColumn<TData>[], order: readonly string[]): DataTableColumn<TData>[] {
  const remaining = new Map(columns.map((column) => [column.id, column]));
  const next: DataTableColumn<TData>[] = [];
  for (const id of order) {
    const column = remaining.get(id);
    if (!column) continue;
    next.push(column);
    remaining.delete(id);
  }
  for (const column of columns) if (remaining.has(column.id)) next.push(column);
  return next;
}

function matchesColumnFilters<TData>(row: TData, columns: readonly DataTableColumn<TData>[], filters: Readonly<Record<string, string>>): boolean {
  for (const [id, raw] of Object.entries(filters)) {
    const expected = raw.trim();
    if (!expected) continue;
    const column = columns.find((item) => item.id === id);
    if (!column?.accessor) return false;
    const actual = filterText(column.accessor(row));
    const variant = column.filterVariant ?? "text";
    if (variant === "number") {
      const left = Number(actual);
      const right = Number(expected);
      if (Number.isNaN(left) || Number.isNaN(right) || left !== right) return false;
    } else if (variant === "text") {
      if (!actual.toLowerCase().includes(expected.toLowerCase())) return false;
    } else if (actual.toLowerCase() !== expected.toLowerCase()) {
      return false;
    }
  }
  return true;
}

function sortByGroup<TData>(
  rows: { id: string; original: TData }[],
  groupId: string,
  columns: readonly DataTableColumn<TData>[]
): { id: string; original: TData }[] {
  const column = columns.find((item) => item.id === groupId);
  if (!column?.accessor) return rows;
  const accessor = column.accessor;
  return [...rows].sort((left, right) => compareAscending(accessor(left.original), accessor(right.original)));
}

function columnLabel<TData>(column: DataTableColumn<TData>): string {
  return typeof column.header === "string" ? column.header : column.id;
}

function columnBox<TData>(column: DataTableColumn<TData>, sizing: Readonly<Record<string, number>>, resizing: boolean): CSSProperties {
  const style: CSSProperties = {};
  if (resizing && sizing[column.id] != null) {
    style.width = sizing[column.id];
    style.minWidth = column.minWidth ?? 72;
  }
  if (column.align === "end") style.textAlign = "right";
  if (column.align === "center") style.textAlign = "center";
  return style;
}

function columnFilterControl<TData>(column: DataTableColumn<TData>, value: string, onChange: (value: string) => void, layout: "header" | "dialog" = "header"): ReactNode {
  const label = `Filter ${columnLabel(column)}`;
  const fieldStyle: CSSProperties = layout === "dialog"
    ? { width: "100%" }
    : { width: "100%", minHeight: 0, height: 24, padding: "0 4px" };
  if (column.filterVariant === "boolean" || column.filterVariant === "select") {
    const options = column.filterVariant === "boolean"
      ? [{ value: "true", label: "Yes" }, { value: "false", label: "No" }]
      : column.filterOptions ?? [];
    return (
      <Select aria-label={label} value={value} className={layout === "header" ? "eaos-header-filter" : undefined} style={fieldStyle} onValueChange={onChange}>
        <option value="">Any</option>
        {options.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
      </Select>
    );
  }
  if (column.filterVariant === "date") {
    return <DatePicker aria-label={label} value={value} className={layout === "header" ? "eaos-header-filter" : undefined} style={fieldStyle} onValueChange={onChange} />;
  }
  return (
    <Input
      aria-label={label}
      type={column.filterVariant === "number" ? "number" : "text"}
      value={value}
      className={layout === "header" ? "eaos-header-filter" : undefined}
      style={fieldStyle}
      onValueChange={onChange}
    />
  );
}

function activeFilterCount(filters: Readonly<Record<string, string>>): number {
  return Object.values(filters).filter((value) => value.trim() !== "").length;
}

function useNarrowTable(): boolean {
  const [narrow, setNarrow] = useState(() => typeof window !== "undefined" && typeof window.matchMedia === "function" && window.matchMedia("(max-width: 800px)").matches);
  useEffect(() => {
    if (typeof window.matchMedia !== "function") return;
    const media = window.matchMedia("(max-width: 800px)");
    const update = () => setNarrow(media.matches);
    update();
    media.addEventListener("change", update);
    window.addEventListener("resize", update);
    return () => {
      media.removeEventListener("change", update);
      window.removeEventListener("resize", update);
    };
  }, []);
  return narrow;
}

function TableGlyph() {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="4" width="18" height="16" rx="2" />
      <path d="M3 9h18M3 14h18M9 9v11" />
    </svg>
  );
}

function FilterGlyph() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M4 5h16l-6 7v5l-4 2v-7z" />
    </svg>
  );
}
