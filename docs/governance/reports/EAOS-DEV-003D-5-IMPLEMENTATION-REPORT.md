# EAOS-DEV-003D-5 — Implementation Report

| Field | Value |
|---|---|
| Task | D-5 Pagination and client/server behavior |
| Status | Complete |
| Date | 1 December 2026 |

## Files

| Action | Path |
|---|---|
| Modified | `src/shared/frontend/ui/src/data-table.tsx` |
| Modified | `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` |

## Implementation

Previous and Next are native buttons. Previous is disabled on page 1. Client mode slices the filtered and sorted row model with a start index of `(page - 1) * pageSize`. Server mode does not slice. Client last page comes from the filtered length, and a passed `rowCount` is ignored. Server last page is `max(1, ceil(rowCount / pageSize))`. When server mode omits `rowCount`, Next stays enabled and the pager reads "Page N." Page-size buttons render only when `pageSizeOptions` has more than one entry. Choosing one emits page 1 and that size. `page` below 1 becomes 1. `pageSize` below 1 becomes 25.

The D-4 clear assertion now expects the filtered set to be restored and only the current page to render. With page size 1, clearing the filter shows Ada and reports "2 rows."

## Public API and dependencies

No new public type, export, or dependency. `rowPaginationFeature` is not registered. The adapter applies the public 1-based page after the engine's filter and sort models.

## Verification

| Command | Exit |
|---|---|
| `pnpm --filter @eaos/druchi-studio typecheck` | 0 |
| `pnpm --filter @eaos/druchi-studio test -- src/elements/data-table.test.tsx` | 0. 15 tests passed. |
| `git diff --check` on the two D-5 files | 0 |

## Known limitations

A controlled page past the last page renders an empty body. The component does not move that page back by itself.

## Deviations

Paging is local to the adapter rather than TanStack's pagination feature. Consumers still pass `{ page, pageSize }` and never see a 0-based index.

## Next task

D-6 can add the current-page selection column on the same two files.
