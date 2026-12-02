import { TOKEN_CONTRACT_VERSION } from "@eaos/design-tokens";

export const DATA_TABLE_COMPATIBILITY = {
  id: "DataTable",
  package: "@eaos/ui",
  introducedVersion: "0.1.0",
  props: [
    "data",
    "columns",
    "getRowId",
    "label",
    "className",
    "mode",
    "loading",
    "error",
    "empty",
    "sorting",
    "defaultSorting",
    "onSortingChange",
    "globalFilter",
    "defaultGlobalFilter",
    "onGlobalFilterChange",
    "pagination",
    "defaultPagination",
    "onPaginationChange",
    "pageSizeOptions",
    "rowCount",
    "selection",
    "defaultSelection",
    "onSelectionChange",
    "enableRowSelection",
    "getRowLabel"
  ],
  defaults: {
    mode: "client",
    sorting: [],
    globalFilter: "",
    page: 1,
    pageSize: 25,
    pageSizeOptions: [25],
    enableRowSelection: false
  },
  minimumTokenContract: TOKEN_CONTRACT_VERSION,
  contexts: ["admin", "cms"],
  requiredTokenKeys: [
    "color.background",
    "color.surface",
    "color.input",
    "color.focus",
    "color.primary",
    "color.primaryForeground"
  ],
  keyboard: "Tab moves focus in DOM order. Enter and Space activate native sort, pager, and retry buttons. The table is not an ARIA grid.",
  focus: "A visible focus-visible ring uses the active theme context focus color.",
  deprecation: "none",
  breakingChange: "none"
} as const;
