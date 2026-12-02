# DTS-182 — DruChi Elements DataTable API

**Version:** 0.1
**Status:** Approved 2026-12-01 for DEV-003D implementation, including the corrections in section 20
**Batch:** I — DruChi Elements and design system
**Parent workstream:** EAOS-DEV-003
**Child increment:** EAOS-DEV-003D
**Authority:** DTS-109 direction; TECH-022; DTS-177; DTS-178; DTS-179; DTS-180; DTS-186; EAOS v1.1/v1.2
**Implementation authorization:** Not granted

The filename follows Master Plan v1.5 Batch I: `DTS-182-druchi-elements-datatable-api.md`. The preparation prompt listed `DTS-182-datatable-api-and-public-contract.md`. This repository's existing DTS files use the master-plan names. One file is published. The deviation is recorded in the DEV-003D inspection report.

The DTS approval record cites `specifications/clients/DRUCHI-ELEMENTS-TECHNICAL-DESIGN.md` for an illustrative API. That file is not in this checkout. This draft does not reconstruct it. Exact props below are a proposal for owner review.

## 1. Purpose

Define the public DataTable contract owned by DruChi Elements.

Consumers import `DataTable` and its public types from `@eaos/ui`. They do not import TanStack Table, shadcn/ui, or Radix. TanStack Table, if the owner approves that dependency, stays an internal adapter. Its types are not part of this public contract.

Behavior for sorting, filtering, pagination, selection, and server mode is specified in DTS-183. This document owns identity, exports, types, state ownership, styling, theme integration, stability, and the test contract.

## 2. Classification

| Item | Class |
|---|---|
| Public `DataTable` in `@eaos/ui` | Required for DEV-003D |
| EAOS-owned generic row, column, cell, header, and footer types | Required for DEV-003D |
| Stable `getRowId` | Required for DEV-003D |
| Controlled and uncontrolled sorting, global filter, pagination, and selection state | Required for DEV-003D |
| Empty, loading, and error presentation props | Required for DEV-003D |
| `className` extension and existing theme CSS variables | Required for DEV-003D |
| `DATA_TABLE_COMPATIBILITY` static record | Required for DEV-003D, subject to the export approval in the DEV-003D register |
| Internal TanStack Table adapter | Required for DEV-003D only if the owner approves the new dependency |
| Column filters, column visibility, column order, row expansion | Optional extension |
| Multi-column sort beyond one column | Optional extension |
| Sticky header, pinned columns, column resize | Optional extension |
| Grouping, aggregation engine, URL sync, bulk-action toolbar | Deferred |
| Virtualization and TanStack Virtual | Deferred to DEV-003E and DTS-184 |
| New table-specific design tokens | Deferred. This contract uses tokens that already exist. |
| shadcn/ui or Radix packages | Out of scope. They are not installed, and Button does not use them. |

## 3. Component identity and package ownership

| Field | Contract |
|---|---|
| Component ID | `DataTable` |
| Package | `@eaos/ui` (`DRUCHI_ELEMENTS_PACKAGE`) |
| Import | `import { DataTable } from "@eaos/ui"` |
| Introduced version | `0.1.0` |
| Owner | DruChi Elements |
| Runtime element | A native HTML `table` inside a wrapper `div` |
| Foundation | Internal adapter only. No public foundation type. |

`@eaos/ui` remains the only public UI package. This specification does not create a second component package or a DataTable package.

The component does not fetch data, does not call the SaaS Management API, and does not decide authorization. The caller passes the current rows and the callbacks.

## 4. Public exports

Proposed runtime exports, added to the current six:

- `DataTable`
- `DATA_TABLE_COMPATIBILITY`

Proposed type exports:

- `DataTableProps`
- `DataTableColumn`
- `DataTableCellContext`
- `DataTableHeaderContext`
- `DataTableFooterContext`
- `DataTableSort`
- `DataTableSortingState`
- `DataTablePaginationState`
- `DataTableRowSelectionState`
- `DataTableMode`
- `DataTableError`

`DataTableLabelContext` was named in the preparation draft and had no definition. It is not a public type. The label is the required `label` string.

`export type` does not add a runtime key. The boundary test at `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` pins runtime keys. Any task that adds `DataTable` or `DATA_TABLE_COMPATIBILITY` updates that list in the same task.

### React type-only import convention

The public types module imports React types only:

```ts
import type { ReactNode } from "react";
```

Exported signatures use `ReactNode`, `DataTableHeaderContext`, `DataTableCellContext`, and `DataTableFooterContext`. They do not use the `React` namespace and they do not import a React value. The types module imports no `@tanstack/*` module.

A component file that needs both a runtime function and a type uses one statement with the `type` modifier, in the same form as `button.tsx`:

```ts
import React, { useMemo, type ReactNode } from "react";
```

`button.tsx` imports the React value. The Studio test run resolves JSX in `@eaos/ui` through that value, so `data-table.tsx` does the same. The types module still imports no React value. TanStack imports stay in the component file and are not re-exported from `index.ts`.

The public module must not export `ColumnDef`, `Table`, `Row`, `Header`, or any other TanStack type. A consumer fixture that imports those names from `@eaos/ui` must fail to compile.

## 5. Generic row typing

`DataTable` and `DataTableColumn` are generic over `TData`.

```ts
interface DataTableColumn<TData> {
  id: string;
  header: string | ((context: DataTableHeaderContext<TData>) => ReactNode);
  accessor?: (row: TData) => unknown;
  cell?: (context: DataTableCellContext<TData>) => ReactNode;
  footer?: string | ((context: DataTableFooterContext<TData>) => ReactNode);
  enableSorting?: boolean;
}

interface DataTableProps<TData> {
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
}
```

`TData` is the caller's row type. The table stores no copy of the caller's objects beyond the render that received them. It does not mutate `data`, `columns`, or controlled state objects.

Column `id` values are unique within one table. A duplicate `id` is a developer error: the table renders an alert instead of a misleading grid, and it does not guess which column wins.

## 6. Cell rendering

```ts
interface DataTableCellContext<TData> {
  readonly row: TData;
  readonly rowId: string;
  readonly columnId: string;
  readonly value: unknown;
}
```

`value` is the `accessor` result for that row. When the column has no `accessor`, `value` is `undefined`.

- When `cell` is present, the table renders its result.
- When `cell` is absent and `accessor` is present, the table renders the accessor result as text. `null` and `undefined` render as an empty cell.
- When both are absent, the cell is empty.
- Objects are not stringified with the default `Object` conversion. A non-primitive accessor result without `cell` renders empty and is covered by a test. Callers that need rich content pass `cell`.

The table does not inject click handlers on the row. Navigation and editing stay in the caller's `cell` content.

## 7. Header and footer rendering

```ts
interface DataTableHeaderContext<TData> {
  readonly columnId: string;
  readonly direction: "asc" | "desc" | "none";
}

interface DataTableFooterContext<TData> {
  readonly columnId: string;
  readonly rows: readonly TData[];
}
```

`TData` on the header context keeps the header callback in the same generic family as the column. The header context does not include the row array.

`header` is required. A string becomes the header text. A function receives `DataTableHeaderContext<TData>`. `direction` is the active sort for that column.

A sortable column renders that header inside a native `button`. A column with `enableSorting: false` renders header content without a sort button. The default for `enableSorting` is `true` in this draft.

`footer` is optional. When at least one column defines `footer`, the table renders one `tfoot` row. String footers are text. Function footers receive `DataTableFooterContext<TData>`. `rows` is the current page, in displayed order, and is empty when the body is showing the empty, loading-without-rows, or error state. It is not an unloaded server set. This slot is a render prop. It is not a grouping or aggregation engine. Aggregation remains deferred.

## 8. Row identity

`getRowId` is required. The returned string is the React key, the selection key, and the value announced for a selection checkbox when `getRowLabel` is absent.

The index argument exists so a caller can see position. Callers use a stable business id when one exists. Index-only keys are the caller's choice for a static array, and this contract does not hide that choice behind a default.

The component does not fall back to the array index when `getRowId` is missing, because a missing function is a type error.

## 9. Controlled and uncontrolled state

Sorting, global filter, pagination, and selection each follow one rule:

- The matching value prop (`sorting`, `globalFilter`, `pagination`, `selection`) makes that channel controlled.
- `default*` supplies the initial uncontrolled value.
- `on*Change` runs for both modes after an internal user action.
- A controlled channel ignores `default*` after the first render.
- The component never writes into a controlled prop.

Defaults when both the value and the default are omitted:

| Channel | Default |
|---|---|
| `mode` | `"client"` |
| `sorting` | `[]` |
| `globalFilter` | `""` |
| `pagination` | `{ page: 1, pageSize: 25 }` |
| `selection` | `{}` |
| `enableRowSelection` | `false` |
| `loading` | `false` |
| `error` | `null` |
| `pageSizeOptions` | `[25]` |

`page` is 1-based. `pageSize` 25 matches the only paged list in the repository: `pageSize` in `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx`. The internal adapter translates `page` to a 0-based engine index. That translation is not visible to consumers.

The owner approved these defaults on 2026-12-01. They are not a silent library default copied from TanStack.

State shapes:

```ts
type DataTableMode = "client" | "server";

interface DataTableSort {
  id: string;
  direction: "asc" | "desc";
}

type DataTableSortingState = readonly DataTableSort[];

interface DataTablePaginationState {
  page: number;
  pageSize: number;
}

type DataTableRowSelectionState = Readonly<Record<string, boolean>>;

interface DataTableError {
  message: string;
  onRetry?: () => void;
}
```

DEV-003D accepts a sorting array of length 0 or 1. A second entry is outside the required behavior and is specified as optional multi-column sort in DTS-183. Representing the required state as an array keeps a later multi-column approval additive.

`page` less than 1 is treated as page 1. `pageSize` less than 1 is treated as the default 25. The component does not throw for those values.

## 10. Sorting, filtering, pagination, and selection APIs

The props in section 5 are the full required public surface. DTS-183 defines what the component does with them in client mode and server mode.

This API does not include, in the required surface:

- a column-filter map
- a column-visibility map
- a column-order array
- an expanded-row map
- a grouping model
- a URL or storage adapter

Those can be added later as optional props. Adding them is a new approval. Removing or renaming the required props is a breaking change.

`rowCount` is required for `mode="server"` when the pager must show a last page. The caller passes the total row count from the server. In client mode the component derives counts from `data` and ignores `rowCount`.

## 11. Empty, loading, and error states

| Prop | Required behavior |
|---|---|
| `loading` and `data` empty | The body shows a status message "Loading." and no data rows. The table sets `aria-busy="true"`. |
| `loading` and `data` not empty | Current rows stay visible. The wrapper sets `aria-busy="true"`. |
| `error` set | An `alert` shows `error.message`. Rows are not shown. `onRetry`, when present, is a button labelled "Retry" that calls the caller. |
| Not loading, no error, and no rows | The body shows `empty` when provided, otherwise the text "No rows to display." |
| `error` and `loading` both set | The alert wins. Loading does not hide an error. |

The table does not invent a toast, and it does not clear the caller's error.

## 12. Accessibility and keyboard interaction

The required pattern is a native HTML table, not an ARIA grid.

- The `label` prop is the `<caption>` and the accessible name.
- Column headers are `th` with `scope="col"`.
- Sort state uses `aria-sort` values `ascending`, `descending`, or `none`.
- The sort control is a native button. Enter and Space activate it.
- Selection uses native checkboxes. The page checkbox is named "Select all rows on this page". A row checkbox uses `getRowLabel` or `Select row ${rowId}`.
- The pager is a group of native buttons: "Previous page", "Next page", and one button per entry in `pageSizeOptions` when that list has more than one entry.
- Loading uses `role="status"`. Errors use `role="alert"`.
- Focus uses `focus-visible` and the existing `--color-focus` variable.
- Disabled pager buttons use the native `disabled` attribute.
- Text wraps. Row height is not fixed, so the eight typography scales do not clip cell text.
- Arrow-key movement between cells is not part of this contract. It would replace native table semantics with a grid pattern. That pattern is deferred.

DTS-186's rule stands: do not add an ARIA role that repeats what the native element already means.

## 13. Styling and className

`className` is appended on the wrapper `div`, after the component classes, using the same empty-string filtering rule as Button. It does not replace internal classes and it is not required for ordinary use.

Proposed wrapper behavior:

- `overflow-x: auto` so narrow widths scroll horizontally.
- Text size follows `var(--eaos-font-body, 1rem)` so the accepted typography scale applies. Tailwind `text-sm` does not follow that variable. Button already avoids that trap.
- Borders and fills use the CSS variables ThemeProvider already writes.
- No global stylesheet and no write to `styles.css` is required by this contract.

Responsive behavior at `<640`, `640–1024`, `1025–1365`, and `>=1366` is the same: the table remains a table and scrolls inside the wrapper. A stacked card layout is an optional extension, not the DEV-003D default.

## 14. ThemeProvider and design tokens

DataTable does not call `useTheme()`. Button does not either. Inside `ThemeProvider`, the table inherits the active context's CSS variables. Outside `ThemeProvider`, it still renders, and missing variables fall back the same way Button classes do. A missing provider does not switch Admin to CMS.

Required token keys, all already in the accepted dictionary:

- `color.background`
- `color.surface`
- `color.input`
- `color.focus`
- `color.primary`
- `color.primaryForeground`

The text size uses the existing `--eaos-font-body` variable from the accepted provider. This contract does not add a token, does not change `TOKEN_CONTRACT_VERSION`, and does not modify `tokenDictionary`.

Admin and CMS roots on one page stay independent because each provider writes variables on its own root. DataTable adds no cross-root state.

## 15. Server-side compatibility

`mode="server"` is the public switch. Details are in DTS-183. The API consequences are:

- `data` is the current page, already ordered and filtered by the caller.
- The component does not sort, filter, or slice that array.
- `rowCount` is the caller's total, used only to compute the last page.
- Callbacks report the next sorting, filter, or pagination state. They do not receive a query string, an HTTP client, or an authorization result.
- The component does not import `@eaos/api-client`.

TanStack Query is named in the architecture as a data-fetching direction. It is not a dependency of this package and is not part of this API.

## 16. Stability and compatibility

`DATA_TABLE_COMPATIBILITY` follows the Button record: static fields only, no functions and no executable strings.

| Field | Proposed value |
|---|---|
| `id` | `"DataTable"` |
| `package` | `"@eaos/ui"` |
| `introducedVersion` | `"0.1.0"` |
| `minimumTokenContract` | `TOKEN_CONTRACT_VERSION` (`"1"`) |
| `contexts` | `["admin", "cms"]` |
| `deprecation` | `"none"` |
| `breakingChange` | `"none"` |

Non-breaking changes are an optional prop with a safe default, an additional `pageSizeOptions` entry supplied by the caller, and an internal engine change that preserves this public behavior.

Breaking changes are a renamed export or prop, a changed default, a change from 1-based `page` to 0-based, a change to callback order, a change from native table semantics to a grid, and a required new token. Those require a versioned migration and owner approval under DTS-186.

## 17. Testing and acceptance

Tests use the existing Studio Vitest and Testing Library setup. This specification adds no test framework and no accessibility package.

Acceptance for the public contract:

- `@eaos/ui` exports `DataTable` and the public types above.
- The runtime export list matches the boundary test, including the new names only in the task that adds them.
- A type test rejects a TanStack type re-exported from `@eaos/ui`.
- `getRowId` values are the row keys.
- Controlled props are not mutated. Uncontrolled props keep internal state.
- `className` appears on the wrapper and does not remove the component classes.
- Caption text is the accessible name.
- Empty, loading, and error render the states in section 11.
- Admin and CMS wrappers on one page do not share selection or page state.
- The component renders at typography scale `1.6` without a fixed row height.
- Direct imports of `@tanstack/react-table` from `src/clients/web/druchi-studio/src` outside the public package fail review. Studio production code imports `@eaos/ui`.

Commands, after implementation is authorized:

- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`
- `pnpm --filter @eaos/druchi-studio lint`
- `pnpm --filter @eaos/druchi-studio build`

SMP and the tenant application have README boundaries only. This contract does not create those applications in order to claim a three-consumer compile.

## 18. Dependencies

| Dependency | Proposal |
|---|---|
| `@tanstack/react-table` | Direct dependency of `@eaos/ui`, pinned at `9.3.1`. Internal adapter only. See section 20. |
| `@tanstack/react-virtual` | Not part of DTS-182. |
| shadcn/ui, `@radix-ui/*` | Not added. The implemented Button is local Tailwind, and neither package is installed. |
| `@eaos/design-tokens` | Existing workspace dependency. No dictionary change. |
| React | Existing peer `^19.0.0`. Resolved `19.3.1` in the lockfile. |

If the owner declines the TanStack dependency, implementation stops. A hand-written state engine would contradict the DTS-109 direction. That outcome is recorded. It is not replaced inside DEV-003D by a second table engine.

## 19. Owner decisions recorded 2026-12-01

The owner approved the recommended contract and authorized D-1 through D-8. The register is `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`.

Approved:

1. This public contract, including 1-based `page`, default `pageSize` 25, and a sorting array limited to one column.
2. `@tanstack/react-table` at the exact version in section 20, as a direct dependency of `@eaos/ui`.
3. Native table markup with the existing theme variables. shadcn and Radix are not added.
4. The `DATA_TABLE_COMPATIBILITY` runtime export in D-7.
5. Implementation of D-1 through D-8. DEV-003E, DEV-003F, and virtualization remain unauthorized.

Final acceptance of the implemented result is still open until verification is recorded.

## 20. Corrections applied before implementation — 2026-12-01

These are the corrections the owner required before source changes. They do not add features beyond the approved scope.

1. `DataTableError` is a public type export. Its shape is `{ readonly message: string; readonly onRetry?: () => void }`.
2. Header, cell, and footer contexts are the interfaces in sections 6 and 7. `DataTableLabelContext` is withdrawn because it had no definition.
3. The React type-only import convention is section 4.
4. `@tanstack/react-table` is pinned at `9.3.1`.

Version check, run before install:

`npm view @tanstack/react-table version peerDependencies dependencies --json`

Result:

- `version`: `9.3.1`
- `peerDependencies.react`: `>=18`
- direct dependencies: `@tanstack/table-core` `9.3.1` and `@tanstack/react-store` `^0.11.2`
- package `engines.node`: `>=20`

The lockfile already resolves React `19.3.1`, which satisfies `>=18`. The published package's own dev dependencies use React `^19.3.0` and `@types/react` `^19.3.0`. This machine's Node is `v22.22.2`, which satisfies `>=20`.

`9.3.1` is the current registry release. The adapter uses the v9 entry point `useTable` and `tableFeatures`. It does not import `@tanstack/react-table/legacy`. The package.json pin is the exact version `9.3.1`, with no caret. `@tanstack/table-core` and `@tanstack/react-store` are transitive dependencies of that pin, not extra direct dependencies. `@tanstack/react-virtual` is not included.
