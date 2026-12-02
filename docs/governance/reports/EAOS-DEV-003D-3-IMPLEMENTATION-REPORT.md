# EAOS-DEV-003D-3 — Implementation Report

| Field | Value |
|---|---|
| Task | D-3 Single-column sorting |
| Status | Complete |
| Date | 1 December 2026 |

## Files

| Action | Path |
|---|---|
| Modified | `src/shared/frontend/ui/src/data-table.tsx` |
| Modified | `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` |

## Implementation

The internal table now registers `rowSortingFeature` and `createSortedRowModel()`. Sort state stays the public array of length 0 or 1. The engine receives `desc: false` and the component's comparator applies direction, so a tie is not reversed when the direction changes. Ties use the row order from the previous render. A column without an accessor sorts as empty text. `mode="server"` sets `manualSorting`. Header buttons cycle ascending, descending, and unsorted. `enableSorting: false` renders no button. `aria-sort` is on the `th`.

## Verification

| Command | Exit |
|---|---|
| `pnpm --filter @eaos/druchi-studio typecheck` | 0 |
| `pnpm --filter @eaos/druchi-studio test -- src/elements/data-table.test.tsx` | 0. 9 tests passed. |
| `git diff --check` on the two D-3 files | 0 |

## Next task

D-4 can add the global filter on the same two files.
