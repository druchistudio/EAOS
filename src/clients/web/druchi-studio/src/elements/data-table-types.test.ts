import type { ReactNode } from "react";
import { describe, expect, it } from "vitest";
import * as elements from "@eaos/ui";
import type {
  DataTableCellContext,
  DataTableColumn,
  DataTableError,
  DataTableFooterContext,
  DataTableHeaderContext,
  DataTableMode,
  DataTablePaginationState,
  DataTableProps,
  DataTableRowSelectionState,
  DataTableSort,
  DataTableSortingState
} from "@eaos/ui";

type Row = { id: string; name: string };

type Direction = DataTableHeaderContext<Row>["direction"];
type DirectionExact = [Direction] extends ["asc" | "desc" | "none"]
  ? ["asc" | "desc" | "none"] extends [Direction]
    ? true
    : false
  : false;
type CellFields = DataTableCellContext<Row> extends {
  readonly row: Row;
  readonly rowId: string;
  readonly columnId: string;
  readonly value: unknown;
}
  ? true
  : false;
type FooterRows = DataTableFooterContext<Row>["rows"] extends readonly Row[] ? true : false;
type ErrorFields = DataTableError extends { readonly message: string; readonly onRetry?: () => void } ? true : false;
type PageField = DataTablePaginationState extends { page: number; pageSize: number } ? true : false;
type SortDirection = DataTableSort["direction"] extends "asc" | "desc" ? true : false;
type SortingArray = DataTableSortingState extends readonly DataTableSort[] ? true : false;
type ModeNames = DataTableMode extends "client" | "server" ? true : false;
type SelectionMap = DataTableRowSelectionState extends Readonly<Record<string, boolean>> ? true : false;
type HeaderCallback = DataTableColumn<Row>["header"] extends string | ((context: DataTableHeaderContext<Row>) => ReactNode) ? true : false;
type ErrorProp = DataTableProps<Row>["error"] extends DataTableError | null | undefined ? true : false;
type GetRowIdRequired = DataTableProps<Row>["getRowId"] extends (row: Row, index: number) => string ? true : false;
type RuntimeHasNoTanStack = "useTable" extends keyof typeof elements
  ? false
  : "ColumnDef" extends keyof typeof elements
    ? false
    : "Row" extends keyof typeof elements
      ? false
      : true;

const directionExact: DirectionExact = true;
const cellFields: CellFields = true;
const footerRows: FooterRows = true;
const errorFields: ErrorFields = true;
const pageField: PageField = true;
const sortDirection: SortDirection = true;
const sortingArray: SortingArray = true;
const modeNames: ModeNames = true;
const selectionMap: SelectionMap = true;
const headerCallback: HeaderCallback = true;
const errorProp: ErrorProp = true;
const getRowIdRequired: GetRowIdRequired = true;
const runtimeHasNoTanStack: RuntimeHasNoTanStack = true;

void directionExact;
void cellFields;
void footerRows;
void errorFields;
void pageField;
void sortDirection;
void sortingArray;
void modeNames;
void selectionMap;
void headerCallback;
void errorProp;
void getRowIdRequired;
void runtimeHasNoTanStack;

describe("DataTable public types", () => {
  it("keeps TanStack names off the public runtime", () => {
    expect(Object.keys(elements).sort()).toEqual([
      "BUTTON_COMPATIBILITY",
      "BUTTON_TOKEN_REQUIREMENTS",
      "Button",
      "Checkbox",
      "DATA_TABLE_COMPATIBILITY",
      "DRUCHI_ELEMENTS_PACKAGE",
      "DataTable",
      "DatePicker",
      "DateRangePicker",
      "Description",
      "ErrorMessage",
      "FORMS_COMPATIBILITY",
      "FieldArray",
      "FieldGroup",
      "FileUpload",
      "Form",
      "FormField",
      "FormSection",
      "FormWizard",
      "Input",
      "Label",
      "Lookup",
      "RadioGroup",
      "RequiredIndicator",
      "Select",
      "Slider",
      "Switch",
      "Textarea",
      "ThemeProvider",
      "TimePicker",
      "useFormState",
      "useTheme"
    ]);
  });
});
