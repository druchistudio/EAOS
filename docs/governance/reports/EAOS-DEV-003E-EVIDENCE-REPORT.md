# EAOS-DEV-003E — Virtualization evidence

| Field | Value |
|---|---|
| Task | DEV-003E evidence preparation |
| Status | Evidence recorded. Virtualization not implemented. |
| Date | 1 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Authorization | `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md` |

This report does not authorize implementation. The authorization record was not changed. No DataTable contract, dependency, or application source file was left changed by this preparation.

## 1. Repository inspection

Inspected checkout, not an assumed layout.

| Item | Finding |
|---|---|
| Public component | `DataTable` from `src/shared/frontend/ui/src/data-table.tsx`, exported by `src/shared/frontend/ui/src/index.ts` |
| Public types | `src/shared/frontend/ui/src/data-table-types.ts` |
| Compatibility record | `DATA_TABLE_COMPATIBILITY` in `src/shared/frontend/ui/src/data-table-compatibility.ts` |
| Engine | `@tanstack/react-table` `9.3.1`, imported through `useTable` and `tableFeatures`. The lockfile has that exact version. |
| Virtualization package | `@tanstack/react-virtual` is not in `package.json` or the lockfile. |
| Rendering | A native `<table>` with caption, column headers, and body rows. It is not an ARIA grid. |
| Client mode | The engine filters and sorts the whole `data` array. The body then renders `pageSize` rows. The default page size is 25. |
| Server mode | Filtering and sorting are manual. Every row in the supplied `data` array is rendered. `rowCount` is only the pager total. |
| Controlled state | `sorting`, `globalFilter`, `pagination`, and `selection` are controlled when passed and uncontrolled when omitted. |
| Selection | Off by default. When enabled, checkboxes cover the current page only. |
| Empty, loading, error | Empty text or a caller node, a loading row when `data` is empty, and an error alert with optional Retry. |
| Studio consumer | `DataTablePreview.tsx` renders three Admin client rows and three CMS server rows. No other application imports `DataTable`. |
| Tests | `data-table.test.tsx`, `data-table-types.test.ts`, `data-table-compatibility.test.tsx`, and `DataTablePreview.test.tsx`. |

The client body is `rowModel.slice(pageStart, pageStart + pageSize)`. Server mode uses the whole row model. There is no windowing.

## 2. Benchmark environment

| Item | Value |
|---|---|
| Machine | Windows `win32` `x64` |
| Runtime | Node `v22.22.2` |
| Test runner | Vitest `3.2.7` |
| DOM | jsdom `26.1.0`. User agent reported `Mozilla/5.0 (win32) AppleWebKit/537.36 (KHTML, like Gecko) jsdom/26.1.0` |
| React | `19.3.1` |
| Table engine | `@tanstack/react-table` `9.3.1` |
| Browser | Not used. No paint, frame, scroll, or Chrome measurement was taken. |

The temporary file `src/clients/web/druchi-studio/src/elements/data-table-baseline.bench.test.tsx` imported `DataTable` from `@eaos/ui`, rendered it with Testing Library, and was deleted after the run. It is not part of the Studio suite.

Command:

`pnpm --filter @eaos/druchi-studio exec vitest run --no-file-parallelism src/elements/data-table-baseline.bench.test.tsx`

The test function passed: 1 file, 1 test, 184.58 seconds, started 23:38:30. The process then exited 1 because Vitest reported `Timeout calling "onTaskUpdate"` after the long task. The JSON lines below were printed before that runner error. The numbers are from that passing test, not from a second run.

## 3. Dataset and workload

Each row has `id`, `name` (`Record N`), `status` (`open`, `closed`, or `review`), `score`, `updated` (`2026-01-DD`), and a note longer than 48 characters.

Columns:

| Column | Rendering |
|---|---|
| Name | Accessor text |
| Status | Accessor plus a `<span>` whose text is `In review` or the raw status |
| Score | Accessor number |
| Updated | Accessor date string |
| Note | No accessor. Cell renders the first 48 characters inside a titled `<span>` |
| Action | Unsortable cell with a `<button>` labeled `Open {rowId}` |

Selection was enabled for the timed page-25, client-all, and server-all mounts, adding a checkbox column. The separate full-list DOM count omitted selection, so that count is 6 cells per row rather than 7.

Sizes: 100, 1,000, 5,000, and 10,000 rows. The 10,000-row run completed.

Each size was mounted 5 times in three ways:

- Client mode, default page size 25.
- Client mode, controlled `pagination={{ page: 1, pageSize: count }}`.
- Server mode, the whole array passed as `data` and `rowCount` set to that length.

One further client page-25 render measured a filter change to `record 42`, one Score sort click, and one Next page click. Those three times are single samples, not medians. Mount times are the median of the five samples.

Scroll was not measured. jsdom does not produce a usable scroll frame time. Node heap after the whole run was `1,519,049,880` bytes. That figure includes discarded jsdom trees and is not a browser memory profile, so it is not used as a pass or fail.

## 4. Measured results

Mount median, milliseconds:

| Rows | Client page 25 | Client all rows | Server all supplied rows |
|---:|---:|---:|---:|
| 100 | 57.58 | 170.31 | 169.09 |
| 1,000 | 52.12 | 1,483.49 | 1,440.76 |
| 5,000 | 59.98 | 4,645.68 | 4,180.98 |
| 10,000 | 86.62 | 8,428.48 | 8,808.51 |

Page-25 samples at 10,000 rows were 81.74, 83.01, 87.41, 88.89, and 86.62 ms. The client-all samples were 11,869.65, 8,339.65, 7,238.89, 8,692.80, and 8,428.48 ms.

Single interaction on the default page-25 table, milliseconds:

| Rows | Filter `record 42` | Sort Score | Next page |
|---:|---:|---:|---:|
| 100 | 74.94 | 331.34 | 190.12 |
| 1,000 | 93.92 | 153.12 | 146.24 |
| 5,000 | 199.29 | 276.70 | 283.08 |
| 10,000 | 318.68 | 970.18 | 997.00 |

DOM counts:

| Workload | Body rows | Body cells |
|---|---:|---:|
| Client page 25, every dataset size | 25 | 175 |
| Client page 25 after Next page | 25 | 175 |
| Filter at 100 rows | 1 | 7 |
| Filter at 1,000 rows | 11 | 77 |
| Filter at 5,000 and 10,000 rows | 25 | 175 |
| Client page size equal to the dataset, without the selection column | 100, 1,000, 5,000, 10,000 | 600, 6,000, 30,000, 60,000 |

The page-25 DOM does not grow with the source length. Filter and sort still walk the whole client array, which is why Next page at 10,000 rows costs about a second even though only 25 rows are created.

## 5. Proposed thresholds

These thresholds were chosen as the decision line for this evidence, before treating any number as a reason to virtualize.

Default client table, page size 25:

- Unacceptable initial render: median above 500 ms at 10,000 rows.
- Unacceptable interaction: a filter, sort, or page change above 500 ms at 1,000 rows, or above 1,000 ms at 10,000 rows.
- Unacceptable DOM: more body rows than the page size.

Full-list render, meaning client page size equal to the dataset or server mode given every row:

- Unacceptable mount: median above 500 ms, or more than 2,000 body cells.

Comparison:

- The default page-25 path does not cross its threshold. The 10,000-row mount median is 86.62 ms. Filter is 318.68 ms. Sort is 970.18 ms and Next page is 997.00 ms, both under 1,000 ms and both close to that line. DOM stays at 25 rows.
- The full-list path crosses its threshold at 1,000 rows, at about 1.5 seconds and 6,000 cells, and is far past it at 5,000 and 10,000 rows.

The 10,000-row sort and page change are slow because the component rebuilds the filtered and sorted model for every source row. A viewport virtualizer would still do that work and would still render only the already-paged 25 rows. It does not remove the cost that approaches the interaction threshold.

The full-list cost is row count plus the six or seven cells per row. Pagination already addresses it in client mode. Server mode addresses it when the caller passes one page in `data` and keeps the total in `rowCount`. The Studio preview already uses that server shape with three rows.

## 6. Virtualization evaluation

Not implemented. Evaluated only against the measurements above.

| Concern | Assessment |
|---|---|
| Semantic table | The accepted table exposes every current-page row in DOM order. Windowing would remove off-screen rows from that table. |
| Keyboard and focus | Tab order follows the rendered controls. A virtual window would have to preserve that order and move focus when the window changes. |
| Selection | Selection is the current page. A window that is not the page would change which rows the header checkbox means. |
| Sorting and filtering | The measured slow path is the full model. Virtualization does not replace that model. |
| Pagination | Default page size 25 already limits the body. Virtualization would duplicate that limit inside one page. |
| Row height | The measured cells wrap text and include buttons. Heights are not fixed. A virtualizer would need measured or estimated heights. |
| Empty and loading | Those states replace the body. They do not need windowing. |
| Fallback | Any virtual path would still need the current table for small pages. That is a second render path to maintain. |
| Dependency | `@tanstack/react-virtual` could implement the window. It is not installed, and this evidence does not justify installing it. |

## 7. Recommendation

Retain the accepted non-virtualized DataTable. Do not implement DEV-003E virtualization and do not add a virtualization dependency.

Reopen the question only if a future product requirement says one view must show more than a page of rows at once. That reopen needs a browser measurement. This jsdom run does not provide paint, scroll, keyboard, or screen-reader evidence.
