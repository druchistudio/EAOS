import React, { useMemo, useState, type ReactNode } from "react";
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
import {
  buttonTextStyle,
  captionTextStyle,
  helperTextStyle,
  inputTextStyle,
  labelTextStyle,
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

const wrapperClass = "overflow-x-auto";
const tableClass = "w-full border-collapse text-left";
const cellClass = "border-b border-[var(--color-input,#d5deea)] bg-[var(--color-surface,#ffffff)] px-3 py-2 align-top break-words";
const headerClass = "border-b border-[var(--color-input,#d5deea)] bg-[var(--color-background,#f5f7fb)] px-3 py-2 text-left align-top break-words";
const treatedCellClass = "vt-cell border-b px-3 py-2 align-top break-words";
const treatedHeaderClass = "vt-head border-b px-3 py-2 text-left align-top break-words";
const retryClass = "inline-flex items-center rounded-md bg-primary px-3 py-2 text-primary-foreground outline-none focus-visible:ring-2 focus-visible:ring-offset-2";
const sortButtonClass = "rounded-sm outline-none focus-visible:ring-2 focus-visible:ring-offset-2";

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
  rowCount,
  selection,
  defaultSelection = {},
  onSelectionChange,
  enableRowSelection = false,
  getRowLabel,
  treatment = null,
  treatmentMode = "light",
  treatmentViewport = "regular",
  treatmentPage
}: DataTableProps<TData>) {
  const applied = useAppliedComponent("table");
  const effective = resolveAppliedTreatment(treatment, applied, treatmentMode, treatmentPage);
  const rendered = useRenderedTreatment(effective.treatment, "table", effective.mode, treatmentViewport, effective.page);
  const headClass = rendered ? treatedHeaderClass : headerClass;
  const bodyClass = rendered ? treatedCellClass : cellClass;
  const duplicateId = duplicateColumnId(columns);
  const [uncontrolledSorting, setUncontrolledSorting] = useState<DataTableSortingState>(defaultSorting);
  const sortingState = sorting ?? uncontrolledSorting;
  const activeSort = sortingState[0] ?? null;
  const [uncontrolledFilter, setUncontrolledFilter] = useState(defaultGlobalFilter);
  const filterState = globalFilter ?? uncontrolledFilter;
  const [uncontrolledPagination, setUncontrolledPagination] = useState<DataTablePaginationState>(defaultPagination);
  const paginationState = normalizePagination(pagination ?? uncontrolledPagination);
  const [uncontrolledSelection, setUncontrolledSelection] = useState<DataTableRowSelectionState>(defaultSelection);
  const selectionState = selection ?? uncontrolledSelection;
  const previousOrder = React.useRef<readonly string[]>([]);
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
          compareColumn(rowA, rowB, column, activeSort?.id === column.id ? activeSort.direction : "asc", previousOrder.current)
      })),
    [columns, duplicateId, activeSort]
  );
  const table = useTable({
    features,
    data: source as never,
    columns: engineColumns as never,
    getRowId: getRowId as never,
    manualSorting: mode === "server",
    manualFiltering: mode === "server",
    enableMultiSort: false,
    globalFilterFn: ((row: { original: TData }, _columnId: string, filterValue: unknown) =>
      rowMatches(row.original, columns, typeof filterValue === "string" ? filterValue : "")) as never,
    state: {
      sorting: activeSort ? [{ id: activeSort.id, desc: false }] : [],
      globalFilter: filterState
    }
  });
  const rowModel = table.getRowModel().rows.map((row) => ({
    id: row.id,
    original: row.original as TData
  }));
  previousOrder.current = rowModel.map((row) => row.id);
  const filteredCount = rowModel.length;
  const pageStart = (paginationState.page - 1) * paginationState.pageSize;
  const visibleModel = mode === "client" ? rowModel.slice(pageStart, pageStart + paginationState.pageSize) : rowModel;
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
  const columnCount = Math.max(columns.length + (enableRowSelection ? 1 : 0), 1);
  const pageIds = visibleModel.map((row) => row.id);
  const pageAllSelected = pageIds.length > 0 && pageIds.every((id) => selectionState[id] === true);

  return (
    <div
      className={composeClassNames(wrapperClass, className)}
      data-mode={mode}
      data-loading={loading ? "true" : "false"}
      data-vt={rendered?.scope}
      aria-busy={loading}
      style={{ ...primaryContentTextStyle, ...(rendered ? treatmentStyle(rendered.variables) : {}) }}
    >
      {rendered ? <TreatmentStyles /> : null}
      {duplicateId !== null ? (
        <div role="alert" style={helperTextStyle}>Duplicate column id "{duplicateId}".</div>
      ) : (
        <>
        <label style={labelTextStyle}>
          Search rows
          <input
            className={rendered ? "vt-search" : undefined}
            style={inputTextStyle}
            value={filterState}
            onChange={(event) => {
              const next = event.target.value;
              if (globalFilter === undefined) setUncontrolledFilter(next);
              onGlobalFilterChange?.(next);
              const nextPage = { page: 1, pageSize: paginationState.pageSize };
              if (pagination === undefined) setUncontrolledPagination(nextPage);
              onPaginationChange?.(nextPage);
            }}
          />
        </label>
        {!(loading && data.length === 0) ? <p role="status" style={helperTextStyle}>{filterMessage(mode, filteredCount, paginationState, rowCount)}</p> : null}
        <table className={tableClass}>
          <caption style={captionTextStyle}>{label}</caption>
          <thead>
            <tr>
              {enableRowSelection ? (
                <th scope="col" className={headClass} style={tableHeaderTextStyle}>
                  <input
                    type="checkbox"
                    aria-label="Select all rows on this page"
                    checked={pageAllSelected}
                    onChange={(event) => commitSelection(setPageSelection(selectionState, pageIds, event.target.checked))}
                  />
                </th>
              ) : null}
              {columns.map((column) => {
                const direction = activeSort?.id === column.id ? activeSort.direction : "none";
                const sortable = column.enableSorting !== false;
                return (
                  <th key={column.id} scope="col" className={headClass} style={tableHeaderTextStyle} aria-sort={ariaSort(direction)}>
                    {sortable ? (
                      <button
                        type="button"
                        className={sortButtonClass}
                        style={tableHeaderTextStyle}
                        onClick={() => {
                          const next = cycleSort(sortingState, column.id);
                          if (sorting === undefined) setUncontrolledSorting(next);
                          onSortingChange?.(next);
                        }}
                      >
                        {renderHeader(column, direction)}
                      </button>
                    ) : (
                      renderHeader(column, direction)
                    )}
                  </th>
                );
              })}
            </tr>
          </thead>
          <tbody>
            {error !== null ? null : loading && data.length === 0 ? (
              <tr>
                <td className={bodyClass} style={tableCellTextStyle} colSpan={columnCount}>
                  <div role="status">Loading.</div>
                </td>
              </tr>
            ) : showRows && renderedRows.length === 0 ? (
              <tr>
                <td className={bodyClass} style={tableCellTextStyle} colSpan={columnCount}>
                  {empty ?? "No rows to display."}
                </td>
              </tr>
            ) : showRows ? (
              visibleModel.map((row) => {
                const rowId = row.id;
                return (
                  <tr key={rowId} data-selected={selectionState[rowId] === true ? "true" : undefined}>
                    {enableRowSelection ? (
                      <td className={bodyClass} style={tableCellTextStyle}>
                        <input
                          type="checkbox"
                          aria-label={getRowLabel ? getRowLabel(row.original, rowId) : `Select row ${rowId}`}
                          checked={selectionState[rowId] === true}
                          onChange={(event) => commitSelection(setPageSelection(selectionState, [rowId], event.target.checked))}
                        />
                      </td>
                    ) : null}
                    {columns.map((column) => {
                      const value = column.accessor ? column.accessor(row.original) : undefined;
                      return (
                        <td key={column.id} className={bodyClass} style={tableCellTextStyle}>
                          {renderCell(column, row.original, rowId, value)}
                        </td>
                      );
                    })}
                  </tr>
                );
              })
            ) : null}
          </tbody>
          {columns.some((column) => column.footer !== undefined) ? (
            <tfoot>
              <tr>
                {enableRowSelection ? <td className={bodyClass} style={tableCellTextStyle} /> : null}
                {columns.map((column) => (
                  <td key={column.id} className={bodyClass} style={tableCellTextStyle}>
                    {renderFooter(column, footerRows)}
                  </td>
                ))}
              </tr>
            </tfoot>
          ) : null}
        </table>
        <nav aria-label="Pagination" className={rendered ? "vt-pager flex flex-wrap items-center gap-2 py-2" : "flex flex-wrap items-center gap-2 py-2"} style={captionTextStyle}>
          <button
            type="button"
            className={sortButtonClass}
            style={buttonTextStyle}
            disabled={paginationState.page <= 1}
            onClick={() => commitPagination({ page: paginationState.page - 1, pageSize: paginationState.pageSize })}
          >
            Previous page
          </button>
          <button
            type="button"
            className={sortButtonClass}
            style={buttonTextStyle}
            disabled={nextPageDisabled(mode, paginationState, filteredCount, rowCount)}
            onClick={() => commitPagination({ page: paginationState.page + 1, pageSize: paginationState.pageSize })}
          >
            Next page
          </button>
          {pageSizeOptions.length > 1
            ? pageSizeOptions.map((size) => (
                <button
                  key={size}
                  type="button"
                  className={sortButtonClass}
                  style={buttonTextStyle}
                  aria-pressed={size === paginationState.pageSize}
                  onClick={() => commitPagination({ page: 1, pageSize: size })}
                >
                  {size}
                </button>
              ))
            : null}
          {pageLabel(mode, paginationState, filteredCount, rowCount)}
        </nav>
        </>
      )}
      {error !== null && duplicateId === null ? (
        <div role="alert" style={helperTextStyle}>
          <p>{error.message}</p>
          {error.onRetry ? (
            <button type="button" className={retryClass} style={buttonTextStyle} onClick={error.onRetry}>
              Retry
            </button>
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

function cycleSort(current: DataTableSortingState, columnId: string): DataTableSortingState {
  const active = current[0];
  if (active === undefined || active.id !== columnId) return [{ id: columnId, direction: "asc" }];
  if (active.direction === "asc") return [{ id: columnId, direction: "desc" }];
  return [];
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

function pageLabel(
  mode: "client" | "server",
  paginationState: DataTablePaginationState,
  filteredCount: number,
  rowCount: number | undefined
): string | null {
  if (mode === "server" && rowCount !== undefined) return null;
  if (mode === "server") return `Page ${paginationState.page}.`;
  const lastPage = Math.max(1, Math.ceil(filteredCount / paginationState.pageSize));
  return `Page ${paginationState.page} of ${lastPage}.`;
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
