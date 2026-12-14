import type { ReactNode } from "react";
import type { TreatmentDefinition, TreatmentMode, TreatmentViewport } from "./treatment/types";

export type DataTableMode = "client" | "server";

export interface DataTableSort {
  id: string;
  direction: "asc" | "desc";
}

export type DataTableSortingState = readonly DataTableSort[];

export interface DataTablePaginationState {
  page: number;
  pageSize: number;
}

export type DataTableRowSelectionState = Readonly<Record<string, boolean>>;

export interface DataTableError {
  readonly message: string;
  readonly onRetry?: () => void;
}

export interface DataTableHeaderContext<TData> {
  readonly columnId: string;
  readonly direction: "asc" | "desc" | "none";
}

export interface DataTableCellContext<TData> {
  readonly row: TData;
  readonly rowId: string;
  readonly columnId: string;
  readonly value: unknown;
}

export interface DataTableFooterContext<TData> {
  readonly columnId: string;
  readonly rows: readonly TData[];
}

export type DataTableAlign = "start" | "center" | "end";

export type DataTableFilterVariant = "text" | "number" | "date" | "boolean" | "select";

export interface DataTableFilterOption {
  value: string;
  label: string;
}

export interface DataTableColumn<TData> {
  id: string;
  header: string | ((context: DataTableHeaderContext<TData>) => ReactNode);
  accessor?: (row: TData) => unknown;
  cell?: (context: DataTableCellContext<TData>) => ReactNode;
  footer?: string | ((context: DataTableFooterContext<TData>) => ReactNode);
  enableSorting?: boolean;
  enableFiltering?: boolean;
  enableGrouping?: boolean;
  enableHiding?: boolean;
  filterVariant?: DataTableFilterVariant;
  filterOptions?: readonly DataTableFilterOption[];
  align?: DataTableAlign;
  minWidth?: number;
  truncate?: boolean;
}

export interface DataTableProps<TData> {
  data: readonly TData[];
  columns: readonly DataTableColumn<TData>[];
  getRowId: (row: TData, index: number) => string;
  label: string;
  className?: string;
  mode?: DataTableMode;
  loading?: boolean;
  error?: DataTableError | null;
  empty?: ReactNode;
  sorting?: DataTableSortingState;
  defaultSorting?: DataTableSortingState;
  onSortingChange?: (sorting: DataTableSortingState) => void;
  globalFilter?: string;
  defaultGlobalFilter?: string;
  onGlobalFilterChange?: (value: string) => void;
  pagination?: DataTablePaginationState;
  defaultPagination?: DataTablePaginationState;
  onPaginationChange?: (pagination: DataTablePaginationState) => void;
  pageSizeOptions?: readonly number[];
  showPagination?: boolean;
  rowCount?: number;
  selection?: DataTableRowSelectionState;
  defaultSelection?: DataTableRowSelectionState;
  onSelectionChange?: (selection: DataTableRowSelectionState) => void;
  enableRowSelection?: boolean;
  getRowLabel?: (row: TData, rowId: string) => string;
  treatment?: TreatmentDefinition | null;
  treatmentMode?: TreatmentMode;
  treatmentViewport?: TreatmentViewport;
  treatmentPage?: string;
  /** Opt-in. The default table keeps one-column sorting. */
  enableMultiSort?: boolean;
  /** Opt-in. The default table always shows the global search field. */
  enableGlobalFilter?: boolean;
  enableColumnFilters?: boolean;
  columnFilters?: Readonly<Record<string, string>>;
  defaultColumnFilters?: Readonly<Record<string, string>>;
  onColumnFiltersChange?: (filters: Record<string, string>) => void;
  enableColumnCustomization?: boolean;
  columnVisibility?: Readonly<Record<string, boolean>>;
  defaultColumnVisibility?: Readonly<Record<string, boolean>>;
  onColumnVisibilityChange?: (visibility: Record<string, boolean>) => void;
  columnOrder?: readonly string[];
  defaultColumnOrder?: readonly string[];
  onColumnOrderChange?: (order: readonly string[]) => void;
  enableColumnResizing?: boolean;
  columnSizing?: Readonly<Record<string, number>>;
  defaultColumnSizing?: Readonly<Record<string, number>>;
  onColumnSizingChange?: (sizing: Record<string, number>) => void;
  enableGrouping?: boolean;
  grouping?: readonly string[];
  defaultGrouping?: readonly string[];
  onGroupingChange?: (grouping: readonly string[]) => void;
  onResetPreferences?: () => void;
  /** Actions rendered after Group By. List views pass Create and configured bulk actions. */
  toolbarActions?: ReactNode;
  /** Controls placed on the title side of the toolbar, before the search and other actions. */
  titleActions?: ReactNode;
  /** When false, the visible title is omitted. The caption remains for the accessible name. */
  showTitle?: boolean;
  rowActions?: (row: TData, rowId: string) => ReactNode;
  density?: "regular" | "compact";
}
