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

export interface DataTableColumn<TData> {
  id: string;
  header: string | ((context: DataTableHeaderContext<TData>) => ReactNode);
  accessor?: (row: TData) => unknown;
  cell?: (context: DataTableCellContext<TData>) => ReactNode;
  footer?: string | ((context: DataTableFooterContext<TData>) => ReactNode);
  enableSorting?: boolean;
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
}
