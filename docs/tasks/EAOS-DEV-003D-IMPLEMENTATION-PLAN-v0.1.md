# EAOS-DEV-003D — Implementation Plan

**Version:** 0.1
**Status:** Approved 2026-12-01
**Specification:** `docs/tasks/EAOS-DEV-003D-SPECIFICATION-v0.1.md`
**Inspection:** `docs/governance/reports/EAOS-DEV-003D-REPOSITORY-INSPECTION.md`
**Implementation authorization:** Granted 2026-12-01 for D-1 through D-8. Stop if a task leaves this plan.

Sequence: D-1, then D-2, then D-3, then D-4, then D-5, then D-6, then D-7, then D-8.

D-APP-06 and D-APP-09 are approved, so D-2 and D-7 are in the authorized sequence. D-3 through D-6 still require D-2, because they implement behavior on the component D-2 creates. Stop if the installed version is not `9.3.1`.

Paths marked **proposed** do not exist. Paths marked **existing** were inspected. No source file in these manifests is edited by preparation.

Protected throughout:

- Button props, classes, compatibility record, and the current six runtime exports except the explicit export-list edit named in an approved task.
- `ThemeProvider`, `useTheme`, token dictionary, and `TOKEN_CONTRACT_VERSION`.
- `AppConfigurationScreen` and its tests.
- Theme Designer storage key `eaos.studio.themeTokens.prototype.v1`.
- Package boundaries other than the single dependency named in D-2.
- DEV-003E and DEV-003F files. None are created.

Stop conditions:

- A task would export a TanStack type from `index.ts`.
- A task would add `@tanstack/react-virtual` or any virtualization prop.
- A task would modify a file outside its manifest.
- A type change is required during D-3, D-4, D-5, or D-6. Stop and return to D-1 rather than editing a third file in that task.
- The owner declines the TanStack dependency. Record the stop. Do not substitute another table engine.

## EAOS-DEV-003D-1 — Public types

**Objective.** Add the DTS-182 public types and re-export them, with no runtime export and no new dependency.

**Traceability.** DTS-182 §§4–9.

**Manifest.**

| Action | Path | Existence |
|---|---|---|
| Create | `src/shared/frontend/ui/src/data-table-types.ts` | Proposed |
| Modify | `src/shared/frontend/ui/src/index.ts` | Existing |
| Create | `src/clients/web/druchi-studio/src/elements/data-table-types.test.ts` | Proposed |

**Contract.**

- The file contains the types in DTS-182 §5 and §9 and no React component.
- `index.ts` adds `export type` lines only.
- `Object.keys` of `@eaos/ui` stays the current six names.
- The test imports the public types from `@eaos/ui` and asserts the default state shapes and the 1-based pagination fields at the type level, following the `satisfies` style in the boundary test.

**Dependencies.** Accepted C public exports.

**Verification.** `pnpm --filter @eaos/druchi-studio test` and `typecheck`.

**Acceptance.** The new test compiles. The boundary export list is unchanged.

**Untouched.** `package.json`, `pnpm-lock.yaml`, `button.tsx`, `theme-context.tsx`, `data-table.tsx`.

**Rollback.** Delete the two new files and remove the type re-exports.

## EAOS-DEV-003D-2 — Render the table through an internal engine

**Objective.** Render rows, headers, footer slots, empty, loading, and error states, and publish the `DataTable` runtime export. Install the approved TanStack adapter inside the component file.

**Traceability.** DTS-182 §§3–7 and §§11–14. DTS-109 internal-engine rule.

**Manifest.**

| Action | Path | Existence |
|---|---|---|
| Modify | `src/shared/frontend/ui/package.json` | Existing |
| Create | `src/shared/frontend/ui/src/data-table.tsx` | Proposed |
| Modify | `src/shared/frontend/ui/src/index.ts` | Existing |
| Modify | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` | Existing |
| Create | `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` | Proposed |

`pnpm-lock.yaml` is an existing file. It changes because the implementation command installs the dependency. It is not a sixth design file, and it is part of the task's required result. That is why this manifest is larger than five paths.

**Reason for the size.** The boundary test fails if `DataTable` is exported without editing the expected key list. The component file must exist to export. The component must import the engine, so the package manifest has to change in the same task or the import cannot typecheck. Splitting any of those leaves a failing suite or an unchecked module. `@eaos/ui` has no test script of its own. Studio `tsc` only checks UI files that Studio imports.

**Contract.**

- Add `@tanstack/react-table` at the exact version `9.3.1` as a direct dependency of `@eaos/ui`. Do not add a caret. Do not add it to the Studio package. `@tanstack/table-core` and `@tanstack/react-store` may appear in the lockfile as transitive dependencies of that pin. Do not add them as direct dependencies.
- TanStack imports stay inside `data-table.tsx` and are not re-exported.
- The public component implements DTS-182 render rules: caption, row keys, cell and header and footer rendering, duplicate-id alert, `className` append, loading, empty, and error.
- Sort, filter, and pagination controls may be present as disabled structure only if D-3, D-4, and D-5 would otherwise have no element to attach. Prefer rendering the table without those controls in D-2, and add each control in its own task.
- `mode` is accepted and stored. D-2 always renders `data` in the given order, which is the server-mode rule and the client-mode rule before sort and filter exist.
- Update `ExpectedValueExport` and the sorted key list to include `DataTable` only.
- Do not export `DATA_TABLE_COMPATIBILITY` in this task.

**Dependencies.** D-1 and approval item D-APP-06.

**Verification.** `pnpm install` from the repository root, then Studio `test` and `typecheck`. Review the lockfile diff for the new package and nothing else intended.

**Acceptance.** A test renders two rows in `getRowId` order, appends `className`, shows the caption, and covers empty, loading, and error. The runtime key list includes `DataTable` and excludes every TanStack name. Button assertions in the boundary test still pass.

**Untouched.** `button.tsx`, `theme-context.tsx`, design-tokens, `App.tsx`, `AppConfigurationScreen.tsx`.

**Rollback.** Remove the dependency, delete `data-table.tsx` and its test, restore `index.ts` and the boundary list, and restore the lockfile by reinstalling from that restored manifest. Do not use `git reset` or `git checkout` against unrelated dirty files.

## EAOS-DEV-003D-3 — Sorting

**Objective.** Implement single-column sort for client and server modes.

**Traceability.** DTS-183 §4 and §11.

**Manifest.**

| Action | Path | Existence |
|---|---|---|
| Modify | `src/shared/frontend/ui/src/data-table.tsx` | Proposed until D-2 creates it |
| Modify | `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` | Proposed until D-2 creates it |

**Contract.**

- Header buttons cycle ascending, descending, and unsorted.
- Client mode orders rows. Server mode does not.
- The sorting array length stays 0 or 1.
- Controlled `sorting` is not mutated.

**Dependencies.** D-2.

**Verification.** Studio `test` and `typecheck`.

**Acceptance.** The DTS-183 §4 tests pass. D-2 render tests still pass.

**Rollback.** Restore the two files to the D-2 versions. Leave the dependency in place.

## EAOS-DEV-003D-4 — Global filter

**Objective.** Add the search field and client/server filter behavior, including the return to page 1.

**Traceability.** DTS-183 §5 and §11.

**Manifest.** Same two files as D-3.

**Contract.**

- The input's accessible name is "Search rows".
- Client mode filters before sort and page.
- Server mode emits `onGlobalFilterChange` and then `onPaginationChange` with page 1.
- No debounce inside the component.

**Dependencies.** D-2. Page reset updates the pagination state from D-1 even when the pager buttons from D-5 are not rendered yet. The approved sequence still runs D-3 before D-4 so only one task edits the shared test file at a time.

**Verification.** Studio `test` and `typecheck`.

**Acceptance.** The DTS-183 §5 tests pass.

**Rollback.** Restore the two files to the D-3 versions.

## EAOS-DEV-003D-5 — Pagination

**Objective.** Add previous, next, and optional page-size controls.

**Traceability.** DTS-183 §6.

**Manifest.** Same two files as D-3.

**Contract.**

- Default page 1 and page size 25.
- Client mode slices. Server mode does not.
- `rowCount` computes the server last page.
- Page-size buttons render only when `pageSizeOptions` has more than one entry.

**Dependencies.** D-2. The filter task's page reset is asserted again after this task.

**Verification.** Studio `test` and `typecheck`.

**Acceptance.** The DTS-183 §6 tests pass.

**Rollback.** Restore the two files to the previous task's versions.

## EAOS-DEV-003D-6 — Row selection

**Objective.** Add the current-page checkbox column.

**Traceability.** DTS-183 §7.

**Manifest.** Same two files as D-3.

**Contract.**

- `enableRowSelection={false}` is the default and renders no checkboxes.
- The header checkbox changes only visible ids.
- Selection entries for ids not in the current `data` remain.
- No bulk-action toolbar.

**Dependencies.** D-2.

**Verification.** Studio `test` and `typecheck`.

**Acceptance.** The DTS-183 §7 tests pass.

**Rollback.** Restore the two files to the previous task's versions.

## EAOS-DEV-003D-7 — Compatibility record

**Objective.** Publish the static DataTable compatibility record if the owner approves D-APP-09.

**Traceability.** DTS-182 §16. DTS-186 §5. Compatibility matrix §3.

**Manifest.**

| Action | Path | Existence |
|---|---|---|
| Create | `src/shared/frontend/ui/src/data-table-compatibility.ts` | Proposed |
| Modify | `src/shared/frontend/ui/src/index.ts` | Existing |
| Modify | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` | Existing |
| Create | `src/clients/web/druchi-studio/src/elements/data-table-compatibility.test.tsx` | Proposed |

**Contract.**

- Value export name: `DATA_TABLE_COMPATIBILITY`.
- Fields match the Button record's static shape: id, package, introduced version, props, defaults, minimum token contract, contexts, required token keys, keyboard and focus summary, deprecation, and breaking-change status.
- No functions and no executable strings.
- The boundary test gains this name in the same task.

**Dependencies.** D-2. Runs after D-6 so the recorded props match the implemented surface. If an earlier behavior task is declined, the record describes only the tasks that landed, and this task waits until that scope decision is written down.

**Verification.** Boundary test, the new test, and `typecheck`.

**Acceptance.** The export list matches the runtime keys. `DataTable` behavior tests still pass.

**Exclusions.** If D-APP-09 is declined, do not create the file and do not add the export.

**Rollback.** Delete the two new files and restore the export list.

## EAOS-DEV-003D-8 — Studio preview

**Objective.** Show a client-mode table and a server-mode table under the existing Components section, in both theme contexts, without removing Button Preview.

**Traceability.** DTS-183 §18. DEV-003C Button Preview mount in `App.tsx`.

**Manifest.**

| Action | Path | Existence |
|---|---|---|
| Create | `src/clients/web/druchi-studio/src/elements/DataTablePreview.tsx` | Proposed |
| Create | `src/clients/web/druchi-studio/src/elements/DataTablePreview.test.tsx` | Proposed |
| Modify | `src/clients/web/druchi-studio/src/App.tsx` | Existing, already dirty from earlier increments |

**Contract.**

- `App.tsx` still renders `ButtonPreview` when `section === "Components"`. It also renders `DataTablePreview`.
- The edit is the import and that composition. No other App behavior changes.
- The preview uses `ThemeProvider` twice, Admin and CMS, with sample rows held in component state.
- It does not write `eaos.studio.themeTokens.prototype.v1`.
- It does not import the App Configuration screen or the API client.
- One table uses `mode="client"`. The other uses `mode="server"` with a fixed `rowCount` and rows that do not change order when a header is activated. The test asserts that difference.

**Dependencies.** D-6 for the full control set. If selection was declined, the preview omits checkboxes and says so in the heading.

**Verification.** Studio `test`. After implementation authorization, the existing Studio preview is checked in the browser. `lint` and `build` run once at the end of the authorized session. Review the `tsconfig.tsbuildinfo` diff. Do not restore it without recording the prior bytes.

**Acceptance.** Components still shows the Button gallery. Admin and CMS tables are both present. Theme Designer storage assertions in existing tests still pass.

**Untouched.** `ButtonPreview.tsx`, `styles.css`, `AppConfigurationScreen.tsx`.

**Rollback.** Remove the two new files and the App.tsx import and composition lines only.

## Commands

These commands already exist, except the install, which runs only inside an authorized D-2.

| Command | When |
|---|---|
| `pnpm install` | Authorized D-2 only, from the repository root |
| `pnpm --filter @eaos/druchi-studio test` | After each authorized child task |
| `pnpm --filter @eaos/druchi-studio typecheck` | After each authorized child task |
| `pnpm --filter @eaos/druchi-studio lint` | After the last authorized child task in a session |
| `pnpm --filter @eaos/druchi-studio build` | Once, at the end of authorized implementation |

Do not add a test framework. Do not install `@tanstack/react-virtual`. Do not run these commands as part of preparing this plan.

## Dependency order

`D-1 → D-2 → D-3 → D-4 → D-5 → D-6 → D-7 → D-8`

The approved sequence is the one at the top of this plan. A different order, including running D-4 before D-3, needs an amendment in the owner register. The sequence keeps one writer on the shared test file.

D-7 and D-8 are the last tasks because they describe and display the surface the earlier tasks implemented.
