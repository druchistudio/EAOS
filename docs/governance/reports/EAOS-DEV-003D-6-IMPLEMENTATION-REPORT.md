# EAOS-DEV-003D-6 — Implementation Report

| Field | Value |
|---|---|
| Task | D-6 Current-page row selection |
| Status | Complete |
| Date | 1 December 2026 |

## Files

| Action | Path |
|---|---|
| Modified | `src/shared/frontend/ui/src/data-table.tsx` |
| Modified | `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` |

## Implementation

`enableRowSelection` defaults to false and renders no checkboxes. When it is true, the header checkbox is named "Select all rows on this page" and each row checkbox is named by `getRowLabel` or `Select row ${rowId}`. The header control adds or removes only the ids on the current page. Cleared ids are omitted from the map. Ids that are not on the page stay in the map, including ids absent from `data`. Paging does not clear the map. Selection state is controlled when `selection` is passed. TanStack row selection is not registered.

## Public API and dependencies

No new public type, export, or dependency.

## Verification

| Command | Exit |
|---|---|
| `pnpm --filter @eaos/druchi-studio typecheck` | 0 |
| `pnpm --filter @eaos/druchi-studio test -- src/elements/data-table.test.tsx` | 0. 19 tests passed. |
| `git diff --check` on the two D-6 files | 0 |

## Known limitations

The page checkbox is checked only when every visible row is selected. A mixed page looks unchecked. The next click selects the remaining visible ids and leaves hidden ids in place.

## Deviations

None in the public contract.

## Next task

D-7 can add `DATA_TABLE_COMPATIBILITY` and update the boundary test.
