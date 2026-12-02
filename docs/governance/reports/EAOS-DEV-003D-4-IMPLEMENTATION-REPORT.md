# EAOS-DEV-003D-4 — Implementation Report

| Field | Value |
|---|---|
| Task | D-4 Global filtering |
| Status | Complete |
| Date | 1 December 2026 |

## Files

| Action | Path |
|---|---|
| Modified | `src/shared/frontend/ui/src/data-table.tsx` |
| Modified | `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` |

## Implementation

The internal table registers `columnFilteringFeature` because `@tanstack/react-table@9.3.1` requires it before `globalFilteringFeature` and `filteredRowModel`. No column-filter control is rendered and no column-filter type is exported. The search field is a native input named "Search rows". Matching is a case-insensitive substring over every column that has an `accessor`, including columns with `enableSorting: false`. Columns without an accessor, and non-primitive accessor values, contribute no text. Client mode hides non-matching rows. Server mode sets `manualFiltering` and leaves `data` intact. A text change calls `onGlobalFilterChange` and then `onPaginationChange` with page 1. There is no debounce. Client status text is the filtered count, for example "1 rows." Server status text is "Showing this page." when `rowCount` is omitted, and "Page N of M." when `rowCount` is set.

## Public API and dependencies

No new public type, export, or dependency. `columnFilteringFeature` is an internal engine requirement of the already pinned `@tanstack/react-table@9.3.1`.

## Verification

| Command | Exit |
|---|---|
| `pnpm --filter @eaos/druchi-studio typecheck` | 0, after adding `columnFilteringFeature`. The first typecheck exited 1 because the global-filter feature was registered without it. |
| `pnpm --filter @eaos/druchi-studio test -- src/elements/data-table.test.tsx` | 0. 11 tests passed. |
| `git diff --check` on the two D-4 files | 0 |

## Known limitations

Pager buttons are not rendered yet. The filter already resets pagination state to page 1. Client status counts filtered rows, including rows that a later page slice will hide.

## Deviations

None in the public contract. The internal feature set includes column filtering only because the installed engine rejects global filtering without it.

## Next task

D-5 can add previous, next, and optional page-size controls on the same two files.
