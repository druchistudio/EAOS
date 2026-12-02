# EAOS-DEV-003D-8 — Implementation Report

| Field | Value |
|---|---|
| Task | D-8 DruChi Studio DataTable preview and visual verification |
| Status | Complete |
| Date | 1 December 2026 |

## Files

| Action | Path |
|---|---|
| Created | `src/clients/web/druchi-studio/src/elements/DataTablePreview.tsx` |
| Created | `src/clients/web/druchi-studio/src/elements/DataTablePreview.test.tsx` |
| Modified | `src/clients/web/druchi-studio/src/App.tsx` |

`App.tsx` still renders `ButtonPreview` on the Components section and also renders `DataTablePreview`. Button Preview, `styles.css`, and App Configuration were not edited for this task.

## Implementation

The preview mounts two `ThemeProvider` roots. Admin contains a client-mode table with row selection. CMS contains a server-mode table with `rowCount` set to the sample length. Sample rows stay in component state. The preview does not read or write `eaos.studio.themeTokens.prototype.v1`.

## Public API and dependencies

No new public export or dependency. Studio consumes `DataTable` and `ThemeProvider` from `@eaos/ui`.

## Verification

| Command | Exit |
|---|---|
| `pnpm --filter @eaos/druchi-studio test -- src/elements/DataTablePreview.test.tsx src/App.test.tsx` | 0. 2 tests passed. |
| `pnpm --filter @eaos/druchi-studio test` | 0. 13 files, 64 tests passed. |
| `pnpm --filter @eaos/druchi-studio typecheck` | 0 |
| `pnpm --filter @eaos/druchi-studio lint` | 0. The script is `tsc --noEmit`. |
| `pnpm --filter @eaos/druchi-studio build` | 0. Vite transformed 2253 modules. |
| `git diff --check` | 0. CRLF warnings only. |

The production build rewrote `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. Before the build it was 23498 bytes, SHA-256 `3E9464353A5547BF54F244CAC714CE02F1FC3FD138167D4577CD3A50E3686A0E`. After the build it is 28371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`. The new file was left in place.

Browser check on the already running Studio server at `http://127.0.0.1:5173/`:

- Components still shows Button Preview and DataTable Preview.
- The Admin root background is `rgb(245, 247, 251)` and its table is `mode="client"` with caption "Client rows".
- The CMS root background is `rgb(253, 244, 255)` and its table is `mode="server"` with caption "Server rows".
- Both tables are native tables. Column headers use `scope="col"`. Sortable headers expose `aria-sort`. No ARIA grid role is set.
- Clicking Score on the client table orders Beryl, Ada, Cleo and sets `aria-sort="ascending"`. A second click sets `aria-sort="descending"` and orders Cleo, Ada, Beryl.
- Clicking Score on the server table sets `aria-sort="ascending"` and leaves the rows as Ada, Cleo, Beryl.
- The client page checkbox checks the visible row checkboxes. The inputs are not `readOnly` or `disabled`.
- Searching "beryl" in the client field leaves one row and the status "1 rows." The server table still shows all three rows.
- Previous is disabled on page 1. A screenshot could not be captured because the Cursor window was hidden. The accessibility tree and DOM reads above are the browser evidence.

Keyboard activation of a focused sort button with Enter is covered by `DataTablePreview.test.tsx`, which passed. The browser key tool dispatches a DOM event and did not run the browser's native button activation, so that browser key press is not counted as a pass.

## Public boundary

`@eaos/ui` runtime keys are `BUTTON_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `Button`, `DATA_TABLE_COMPATIBILITY`, `DRUCHI_ELEMENTS_PACKAGE`, `DataTable`, `ThemeProvider`, and `useTheme`. Studio source does not import `@tanstack/react-table`. The public entry does not export TanStack names.

## Working tree

Branch `feature/EAOS-DEV-003`, ahead of `origin/feature/EAOS-DEV-003` by 1. Existing uncommitted A/B/C files remain. No commit and no push were made.

## Known limitations

Client status text uses the filtered count, so one match reads "1 rows." A controlled page past the last page is not pulled back. The page checkbox looks unchecked when only some visible rows are selected. Paging is applied in the adapter after the engine's filter and sort models. `rowPaginationFeature` is not registered.

## Deviations

`data-table-types.test.ts` was updated in D-7 so its runtime-key list includes `DATA_TABLE_COMPATIBILITY`.

## Next task

D-APP-10 final acceptance is open. DEV-003E is not authorized.
