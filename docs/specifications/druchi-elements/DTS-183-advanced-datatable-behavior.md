# DTS-183 — Advanced DataTable Behavior

**Version:** 0.1
**Status:** Approved 2026-12-01 for DEV-003D implementation, including the corrections in section 20
**Batch:** I — DruChi Elements and design system
**Parent workstream:** EAOS-DEV-003
**Child increment:** EAOS-DEV-003D
**Authority:** DTS-109 direction; DTS-182 v0.1; DTS-186; EAOS-DEV-003 specification v0.3 §10.1
**Implementation authorization:** Not granted

The filename follows Master Plan v1.5 Batch I: `DTS-183-advanced-datatable-behavior.md`. The preparation prompt listed `DTS-183-datatable-advanced-behavior.md`. One file is published under the master-plan name.

Public types live in DTS-182. This document says what those types do, which behaviors DEV-003D includes, and which behaviors stay out.

## 1. Evidence used to set the scope

The checkout on 1 December 2026 contains:

- One public component, Button, plus `ThemeProvider`.
- No DataTable source, no table primitive in `@eaos/ui`, and no `@tanstack` package in `pnpm-lock.yaml`.
- One application table, a native `<table>` in `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx`. That screen already pages server data at `pageSize` 25, with search, scope, and status filters owned by the screen. It is not a DruChi Elements component.
- No virtualization, no benchmark, and no performance test.
- Studio as the only application that can render `@eaos/ui`.

The parent increment requires a DruChi Elements DataTable with server-side sorting, filtering, and pagination, selection, accessibility, and bounded loading. It also keeps virtualization in DEV-003E.

The required DEV-003D slice below is the smallest set that meets that parent gate without taking on grid navigation, a second design system, or a virtualizer. Everything else in this document is optional or deferred.

## 2. Scope classification

| Capability | Class | DEV-003D child work |
|---|---|---|
| Single-column sort | Required | Yes |
| Global text filter | Required | Yes |
| Pagination and page size | Required | Yes |
| Row selection for the current page | Required | Yes |
| Server mode for sort, filter, and pagination | Required | Yes |
| Empty, loading, and error | Required | Yes |
| Native table keyboard behavior | Required | Yes |
| Horizontal scroll at narrow widths | Required | Yes |
| Multi-column sort | Optional extension | No, unless a later approval adds it |
| Per-column filters | Optional extension | No |
| Column visibility | Optional extension | No |
| Column order | Optional extension | No |
| Row expansion | Optional extension | No |
| Sticky header | Optional extension | No |
| Pinned columns | Optional extension | No |
| Column resize | Deferred | No |
| Grouping and aggregation | Deferred | No |
| Bulk-action toolbar | Deferred. Callers render actions outside the table. | No |
| URL or storage sync | Deferred | No |
| Stacked card layout | Deferred | No |
| Arrow-key grid navigation | Deferred | No |
| Virtualization, windowing, TanStack Virtual | Deferred to DEV-003E / DTS-184 | No |
| Replacing the App Configuration table | Out of scope | No |

## 3. Shared rules

These rules apply to every required capability.

**State.** Controlled and uncontrolled behavior is the DTS-182 rule. The component does not mutate caller arrays or controlled objects.

**Client mode.** `mode="client"` sorts, filters, and slices the `data` array the caller passed. The caller is responsible for passing a bounded array. The repository has no measured row threshold, so this draft does not invent a numeric cap and does not truncate silently.

**Server mode.** `mode="server"` renders `data` in the given order. It does not sort, filter, or slice. User actions call the public callbacks. The caller refetches and passes the next page. The component does not perform HTTP, caching, or authorization.

**Authorization.** A disabled control inside caller-provided cell content is the caller's decision. DataTable does not read permissions, tenants, or App Configuration.

**Bounded loading.** Server mode plus `rowCount` is the supported way to show a large source. Client mode is for the array in memory. Unbounded browser loading remains forbidden by DTS-109. This component never fetches the rest of a set on its own.

**Accessibility.** Native table, native buttons, and native checkboxes, as in DTS-182 §12. Tests use Testing Library roles and attributes. No axe package is added.

**Theme.** Both modes use the active ThemeProvider root. Behavior does not change between Admin and CMS. Colors and focus do.

## 4. Single-column sorting

**User-facing behavior.** Activating a sortable header cycles that column through ascending, descending, and unsorted. Choosing a different column clears the previous column. Only one sort is active. A column with `enableSorting: false` does not cycle.

**API.** `sorting`, `defaultSorting`, and `onSortingChange` from DTS-182. The array length is 0 or 1. Direction is `"asc"` or `"desc"`.

Client comparison uses the `accessor` result when the column has one.

- Two numbers compare numerically.
- A number compared with a non-number uses the default-locale string form of each value.
- Other set values compare as strings with the default locale.
- `null` and `undefined` are empty. In ascending order, empty values sort after values that have content. In descending order, empty values sort before those values.
- A column with no `accessor` still renders a sort button when `enableSorting` is not `false`. Every row's sort value for that column is empty text. Empty compares equal to empty, so those rows keep the order they had before that sort.
- Any tie, including two empty values, keeps the incoming order. The implementation breaks remaining ties by the row's position before the sort, so the result does not depend on the engine's sort stability.

A column with `enableSorting: false` has no sort button in either case, with or without an accessor.

**State.** Uncontrolled sorting starts at `defaultSorting` or `[]`. Controlled sorting renders the caller's array and emits the next array.

**Client.** The component orders rows before pagination.

**Server.** The component does not reorder `data`. It emits the next sorting state. The caller returns rows already ordered.

**Accessibility.** The header button name is the header text. `aria-sort` on the `th` matches the active direction.

**Tests.** A three-row client table sorts ascending, descending, then clears. A second column replaces the first. Server mode keeps the input order and records one callback. A non-sortable column has no button. A column with no accessor keeps the incoming row order while its header cycles. Equal values keep their incoming order. `null` sorts after a set value when ascending.

**Constraints.** No TanStack sort type is public. Multi-column sort is the optional extension in section 12.

## 5. Global filter

**User-facing behavior.** One text field labelled "Search rows" filters the table. Empty text shows the unfiltered rows. Matching is a case-insensitive substring against every column that defines `accessor`. `enableSorting: false` does not remove a column from the filter. A column without `accessor` contributes no filter text. Strings, numbers, and booleans use their ordinary text. `null` and `undefined` contribute empty text. Objects and arrays are not converted with the default object string, so they contribute no text. Column-specific operators are not included.

**API.** `globalFilter`, `defaultGlobalFilter`, and `onGlobalFilterChange`.

**State.** The field is controlled when `globalFilter` is set.

**Client.** Filtering runs before sorting and pagination. Changing the text sets `page` back to 1.

**Server.** The field does not hide rows locally. `onGlobalFilterChange` receives the next string, and `onPaginationChange` receives page 1 when the text changes. The caller applies the search.

**Accessibility.** The input has an accessible name "Search rows". The status text reports the visible count after a client filter, for example "2 rows." Server mode does not announce a filtered count the server did not send. It announces "Showing this page." when `rowCount` is absent, and "Page N of M." when `rowCount` is present.

**Tests.** Client mode hides non-matching rows and returns to page 1. A value on a column with `enableSorting: false` still matches. A value that exists only on a column without `accessor` does not match. Server mode leaves `data` intact and emits the text. Clearing the field restores client rows.

**Constraints.** The App Configuration screen keeps its own search box. This field does not replace that screen.

## 6. Pagination and page size

**User-facing behavior.** Previous and Next move one page. The current page and last page are visible when the count is known. Choosing a page size from `pageSizeOptions` sets `pageSize` and returns to page 1. With the default options list `[25]`, no page-size buttons are shown, and the page size stays 25.

**API.** `pagination`, `defaultPagination`, `onPaginationChange`, `pageSizeOptions`, and `rowCount`. `page` starts at 1.

**State.** Controlled when `pagination` is set.

**Client.** The component slices the filtered, sorted array. Last page is computed from that length. An empty result is page 1 of 1.

**Server.** The component does not slice. Last page is `max(1, ceil(rowCount / pageSize))`. Previous is disabled on page 1. Next is disabled on the last page. If `rowCount` is omitted, Next stays enabled and the label shows the current page without a last page. That omission is allowed so a caller can stream, and it is the caller's duty to stop. The recommended server contract is to pass `rowCount`.

**Accessibility.** Buttons are named "Previous page" and "Next page". The page status is text, not color. Disabled buttons are native-disabled.

**Tests.** Client mode shows only the current slice and disables Previous on page 1. Server mode does not drop rows from `data` and emits the next page. Changing page size emits page 1.

**Constraints.** Default 25 is taken from the existing Studio configuration list. It is proposed with this draft, not measured as an optimal size.

## 7. Row selection

**User-facing behavior.** When `enableRowSelection` is false, there is no selection column. When it is true, each row has a checkbox and the header has a page checkbox. The page checkbox selects or clears only the row ids currently rendered. Ids already selected on another page stay selected. The table does not show a bulk-action bar.

**API.** `selection`, `defaultSelection`, `onSelectionChange`, `enableRowSelection`, and `getRowLabel`. Selection is a map of row id to `true`. Absent and `false` both mean not selected. The component omits cleared ids rather than storing `false`, so a controlled round-trip stays small.

**State.** Controlled when `selection` is set. Paging does not clear the map.

**Client and server.** Selection is identical in both modes because it never implies the rows that are not in `data`. "Select all" means the current page only. A caller that needs every id in a server result set performs that action outside DataTable, with the server's authorization.

**Accessibility.** Checkbox names are specified in DTS-182. Selection is also exposed by the checked state, not by color alone.

**Tests.** The page checkbox checks and unchecks only visible ids. A preselected hidden id survives a client page change. Server mode uses the ids in `data` and leaves other map entries in place. `enableRowSelection={false}` renders no checkboxes.

**Constraints.** Single-select is an optional extension. This required behavior is multi-select on the current page.

## 8. Column visibility, order, expansion, and layout extras

These are specified so a later approval has a place to land. They are not DEV-003D tasks.

| Capability | Intended behavior if later approved | API impact | Why it waits |
|---|---|---|---|
| Column visibility | A map of column id to boolean hides columns. Hidden columns are removed from the header and body, not merely styled. | Additive `columnVisibility` and `onColumnVisibilityChange`. | No consumer in the repo needs a column picker. The boundary test would grow again. |
| Column order | An id list reorders columns. Unknown ids are ignored. | Additive `columnOrder`. | Same reason. Order is already the `columns` array order. |
| Row expansion | One extra row under a selected row, rendered by the caller. | Additive `expanded` map and `renderExpanded`. | Needs a keyboard contract beyond the native table. |
| Sticky header | The header stays visible inside the scroll wrapper. | No new prop if it is always on. | It changes overlap with Studio chrome. Needs a visual check the current slice does not require. |
| Pinned columns | Named columns stay in view during horizontal scroll. | Additive pin props. | Easy to break row alignment and focus. Separate approval. |
| Column resize | Drag handles change widths. | Additive width state. | Pointer behavior and keyboard alternative are a separate contract. |

If the owner adds one of these to DEV-003D, the implementation plan needs a new child task. This document does not pre-authorize that task.

## 9. Grouping, aggregation, and bulk actions

**Grouping and aggregation** would change the row model: group headers, collapsed groups, and computed cells. That is a different public model from `TData[]`. It stays deferred until a consumer and a DTS revision define the group type. Footer render props in DTS-182 remain available for caller-computed summaries of the current page.

**Bulk actions** such as delete, export, or deprecate stay outside DataTable. The App Configuration screen already owns row actions in the application. A toolbar inside the shared table would start to embed product actions. Callers place buttons next to the table and read `selection`.

## 10. Loading, empty, and error behavior

DTS-182 §11 is the contract. Additional behavior:

- A retry button is rendered only when `error.onRetry` is set. The button calls that function once per activation.
- Loading with existing rows keeps the rows, so a refetch does not blank a page the user is reading. This matches the Studio configuration screen, which can show a stale list while a later request fails. DataTable itself does not render the Studio stale-note. The caller can pass that copy through `empty` or surrounding layout.
- Empty copy defaults to "No rows to display." The caller replaces it with `empty` when the message depends on filters or permissions.
- The component does not auto-dismiss `error`.

**Tests.** Error hides rows and shows the message. Retry runs the callback. Loading with rows keeps the row text and sets `aria-busy`. Loading without rows shows the loading status.

## 11. Server-side sorting, filtering, and pagination

One mode flag covers all three. A mixed mode, such as client sort with server pages, is not part of this draft. Mixed modes need their own approval because the callback and `data` meanings would differ per channel.

Callback order when the user changes the global filter in server mode:

1. `onGlobalFilterChange(nextText)`
2. `onPaginationChange({ page: 1, pageSize })`

Callback order when the user changes sort in server mode:

1. `onSortingChange(nextSorting)`

Page size change:

1. `onPaginationChange({ page: 1, pageSize: nextSize })`

The component does not debounce. Callers debounce their requests. The component does not cancel an in-flight request.

`rowCount` smaller than `data.length` still renders every passed row and uses `rowCount` only for the pager. Callers should pass a consistent page. The table does not throw.

## 12. Optional multi-column sort

If later approved, `DataTableSortingState` already allows more than one entry. The optional behavior would apply entries from first to last, keep the existing public type, and document a maximum length. Until that approval, the required implementation keeps at most one entry: activating a column replaces the array with that single column or with `[]` when cleared.

This is recorded so the public type does not need a breaking change later. The required implementation still refuses to sort by two columns at once.

## 13. State persistence and URL synchronization

Not in DEV-003D.

The table holds React state only. It does not read or write `localStorage`, the Theme Designer key `eaos.studio.themeTokens.prototype.v1`, the address bar, or App Configuration. A caller that wants a bookmarkable page stores `pagination`, `sorting`, and `globalFilter` itself and passes them as controlled props.

## 14. Large data and virtualization

DEV-003D does not virtualize rows or columns.

- No `@tanstack/react-virtual` dependency.
- No windowing prop.
- No benchmark harness.
- No claim that client mode is safe for an unlimited array.

DTS-184 remains unwritten. DEV-003E stays blocked until D is accepted, DTS-184 is approved, and a measured baseline shows that the non-virtualized table misses an agreed threshold. If that evidence never appears, E can close with a no-implementation decision, as the increment plan already allows.

The performance requirement for D is narrower:

- Server mode renders the rows it was given.
- Client mode work is proportional to the `data` array the caller chose to pass.
- Sort and filter do not copy the caller's row objects. They copy references into the ordered result.
- No new timer, observer, or animation is introduced.

## 15. Responsive presentation

At all four compatibility-matrix widths, the wrapper scrolls horizontally and the caption, search field, and pager remain reachable by keyboard. Columns are not dropped automatically. Cell text wraps. The typography scale variable applies to table text, including `xxxl` = 1.6.

A layout that turns each row into a card below 640 px is deferred. It changes reading order and selection naming, and it needs its own visual acceptance.

## 16. Accessibility summary

| Surface | Requirement | Test |
|---|---|---|
| Table | Native `table` with caption from `label` | Role and name |
| Sort | Button plus `aria-sort` | Enter and Space cycle one column |
| Search | Named text field | Typing filters in client mode |
| Pager | Named buttons, native disabled | Previous disabled on page 1 |
| Selection | Named checkboxes | Page checkbox affects visible ids |
| Loading | `status` and `aria-busy` | Asserted with rows and without |
| Error | `alert` | Message visible, rows hidden |
| Focus | Visible ring using `--color-focus` | Class or computed variable present inside a provider |
| Motion | No new animation | Reduced-motion rule from ThemeProvider remains sufficient |

Manual screen-reader confirmation is an implementation evidence item after authorization. This draft does not claim it has been done. Automated coverage is the role and keyboard assertions above. No screen-reader automation tool is installed.

## 17. Dependencies and architectural constraints

- Public behavior stays stable if the internal engine changes.
- The internal engine is `@tanstack/react-table` `9.3.1`, recorded in DTS-182 §20. TanStack types stay inside the adapter module, which `index.ts` does not export.
- The adapter may live as unexported functions in the proposed `data-table.tsx`, or in a proposed sibling `data-table-adapter.ts` that is not on the public export list.
- Theme dictionary, Button, and ThemeProvider behavior accepted in DEV-003B and DEV-003C stay unchanged.
- App Configuration's table, API query, and page size stay unchanged.
- No Vue, Electron, .NET MAUI, or second token package.
- No SaaS Management API, database, or Theme Designer persistence change.

## 18. Acceptance for the required slice

DEV-003D behavior is accepted only when all of the following are true and the owner records final acceptance:

- Client sort, global filter, and pagination work on a bounded in-memory array and compose in that order: filter, then sort, then page.
- Server mode performs none of those three locally and emits the callbacks in section 11.
- Selection is limited to a checkbox column and survives paging.
- Empty, loading, and error match DTS-182 §11.
- Keyboard users can search, sort, page, and select without a pointer.
- Admin and CMS previews on one page keep separate table state.
- The App Configuration screen still uses its own table.
- No virtualization dependency is present.
- Studio test, typecheck, lint, and build have been run and recorded after implementation authorization.

Preparation of this document does not satisfy that list.

## 19. Owner decisions recorded 2026-12-01

The owner approved:

1. The required set in section 2, and the exclusion of the optional and deferred rows.
2. Mixed client/server channels stay out of scope.
3. "Select all" means the current page.
4. No numeric client-mode row cap is added.
5. Implementation of D-1 through D-8. Final acceptance remains open until the verification in section 18 is recorded.

## 20. Corrections applied before implementation — 2026-12-01

1. Client sorting for a column without an `accessor` is specified in section 4: the sort button remains, every sort value is empty text, and the incoming order is kept. Ties use the pre-sort position.
2. Global filtering covers every accessor column, including columns with `enableSorting: false`. Columns without an accessor do not contribute filter text. Non-primitives are not object-stringified. The rule is section 5.
