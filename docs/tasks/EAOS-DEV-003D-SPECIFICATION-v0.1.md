# EAOS-DEV-003D — DataTable API and Advanced Behavior

**Version:** 0.1
**Status:** Approved 2026-12-01, with the corrections recorded in DTS-182 §20 and DTS-183 §20
**Parent:** EAOS-DEV-003 — DruChi Elements
**DTS:** DTS-182 v0.1, DTS-183 v0.1
**Dependency:** DEV-003B owner accepted 1 December 2026. DEV-003C closed — owner accepted 1 December 2026. DEV-003A source is present and this specification does not open a new A decision.
**Implementation authorization:** Granted 2026-12-01 for D-1 through D-8. DEV-003E and DEV-003F are not authorized.

## 1. Purpose and objectives

Specify the first DruChi Elements DataTable and the advanced behavior that increment D actually delivers.

Objectives:

1. Publish an EAOS-owned `DataTable` and its public types from `@eaos/ui`.
2. Keep any table engine behind that API.
3. Support client and server sorting, global filtering, and pagination.
4. Support current-page row selection without a bulk-action toolbar.
5. Meet the native-table accessibility contract and the existing theme variables.
6. Prove the component in DruChi Studio without replacing the App Configuration table.

## 2. Scope and explicit exclusions

Included, subject to the approval register:

- The public contract in `docs/specifications/druchi-elements/DTS-182-druchi-elements-datatable-api.md`.
- The required behaviors in `docs/specifications/druchi-elements/DTS-183-advanced-datatable-behavior.md`.
- A direct `@tanstack/react-table` dependency of `@eaos/ui`, pinned at `9.3.1`.
- A Studio preview mounted beside the existing Button preview.
- Boundary-test updates in the same tasks that add runtime exports.

Excluded:

- Virtualization, TanStack Virtual, and DTS-184.
- Multi-column sort, column filters, column visibility, column order, row expansion, sticky headers, pinned columns, column resize, grouping, aggregation, URL sync, and a bulk-action bar.
- New design tokens and any change to `TOKEN_CONTRACT_VERSION`.
- Changes to Button, ThemeProvider, the token dictionary, or Theme Designer storage.
- Migration of `AppConfigurationScreen` onto DataTable.
- SMP and tenant application scaffolding.
- shadcn/ui or Radix packages. Neither is installed.
- SaaS Management APIs, App Configuration persistence, database schemas, and provisioning.
- DEV-003E and DEV-003F.
- A commit or push.

## 3. Dependencies

- Accepted Button public props, `BUTTON_COMPATIBILITY`, and the six runtime exports.
- Accepted `ThemeProvider`, Admin/CMS isolation, and `--eaos-font-body`.
- DTS-109 direction: TanStack Table is the internal engine, and its types stay internal.
- DTS-182 and DTS-183 are drafts until the owner approves them in `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`.

## 4. DTS traceability

| Requirement | Source | Specification response |
|---|---|---|
| DruChi Elements owns the public API | DTS-109, DTS-182 §§3–4 | Exports from `@eaos/ui` only |
| TanStack types stay internal | DTS-109, DTS-182 §4 | Adapter is not exported |
| Generic columns and cells | DTS-182 §§5–7 | Proposed types in DTS-182 |
| Stable row keys | DTS-182 §8 | Required `getRowId` |
| Controlled and uncontrolled state | DTS-182 §9 | Four channels, one rule |
| Sort, filter, page, select | Parent plan §DEV-003D, DTS-183 §§4–7 | Required slice |
| Server-side operation | DTS-183 §11 | `mode="server"` |
| Bounded data | DTS-109, DTS-183 §3 | Caller passes a page or a bounded array. No silent cap. |
| Authorization stays outside | Parent spec §11 | No permission props |
| Empty, loading, error | DTS-182 §11 | Specified states |
| Accessibility | DTS-186, DTS-183 §16 | Native table, buttons, checkboxes |
| Theme | DTS-179, DTS-180 | Existing CSS variables. No new tokens. |
| Typography scale | DTS-181 | Table text uses `--eaos-font-body` |
| Compatibility record | DTS-186, matrix §3 | `DATA_TABLE_COMPATIBILITY`, pending export approval |
| Three consumers compile | DTS-186 | Studio can be checked. SMP and the tenant app are README boundaries. |
| Virtualization | DTS-184 absent | Not in this increment |

## 5. Functional requirements

1. `DataTable` renders the caller's columns and rows.
2. `getRowId` supplies the React key and the selection key.
3. Client mode filters, then sorts, then pages.
4. Server mode renders `data` unchanged and emits callbacks.
5. Sorting keeps zero or one column.
6. Global filter is one text field. Changing it returns to page 1.
7. Default page is 1 and default page size is 25.
8. Selection checkboxes appear only when `enableRowSelection` is true, and the header checkbox covers the current page.
9. Loading, empty, and error follow DTS-182 §11.
10. `className` appends on the wrapper.
11. The component does not read `localStorage` and does not call `useTheme`.

## 6. Non-functional requirements

- No new package other than the proposed `@tanstack/react-table` dependency of `@eaos/ui`.
- No virtualization and no benchmark dependency.
- Contract version stays `"1"`.
- Studio `tsc -b` may rewrite `tsconfig.tsbuildinfo`. That file is reviewed after a build and is not restored blindly.
- The pre-existing dirty working tree is preserved. Implementation, once authorized, edits only the files named in an approved child manifest.

## 7. Public API and consumer compatibility

Current runtime exports remain valid:

`BUTTON_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `Button`, `DRUCHI_ELEMENTS_PACKAGE`, `ThemeProvider`, `useTheme`.

Proposed additions:

- Value: `DataTable`.
- Value, if the export approval is granted: `DATA_TABLE_COMPATIBILITY`.
- Types listed in DTS-182 §4.

No Button prop changes. SMP and the tenant application are not created to satisfy the three-consumer sentence.

## 8. Design-token and theme-context integration

DataTable consumes the CSS variables ThemeProvider already writes for `color.background`, `color.surface`, `color.input`, `color.focus`, `color.primary`, and `color.primaryForeground`, plus `--eaos-font-body`. It does not add dictionary keys. Admin and CMS isolation stays in the provider.

## 9. Accessibility requirements

Native `table`, caption from `label`, sort buttons with `aria-sort`, a search field named "Search rows", pager buttons, and native selection checkboxes. Arrow-key grid navigation is out of scope. Details are DTS-182 §12 and DTS-183 §16.

## 10. Browser and runtime compatibility

No `browserslist` file exists. This specification does not invent a browser matrix.

Recorded runtime from `pnpm-lock.yaml`:

- React 19.3.1, with `@eaos/ui` peer `react` `^19.0.0`
- TypeScript 7.0.2
- Tailwind CSS 4.3.5
- Vitest 3.2.7 and Testing Library React 16.3.3
- Vite studio dev server

Desktop remains Tauri 2 and mobile remains Tauri 2 with Capacitor. Those shells are not modified.

## 11. Error handling and fallback

- Duplicate column ids render an alert instead of a grid.
- `page` below 1 becomes 1. `pageSize` below 1 becomes 25.
- A non-primitive accessor value without a cell renderer renders an empty cell.
- `error` hides rows. `onRetry` is the only retry control.
- Missing theme context does not throw, because DataTable does not call `useTheme`.
- There is no fallback from Admin to CMS.

## 12. Testing and acceptance criteria

Use the existing Studio commands:

- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`
- `pnpm --filter @eaos/druchi-studio lint`
- `pnpm --filter @eaos/druchi-studio build`

Acceptance:

- Public types and runtime exports match the approved contract.
- No TanStack type is exported from `@eaos/ui`.
- Client and server behavior match DTS-183 §§4–7 and §11.
- Existing Button boundary assertions still pass, except the export list updated in the same task that adds an export.
- App Configuration tests still describe that screen's own table.
- Theme Designer storage is not written by the DataTable preview.

Browser checks at the four compatibility-matrix widths are part of implementation verification after authorization. They are not claimed by this draft.

## 13. Risks and constraints

| Risk | Constraint |
|---|---|
| `@tanstack/react-table` is not installed yet. | D-2 installs the verified pin `9.3.1`. The version check is DTS-182 §20. |
| The boundary test pins the six runtime exports. | The task that adds `DataTable` updates the test. The compatibility export is a separate approval. |
| Architecture v1.2 names shadcn/ui beside TanStack Table. | The repository has not installed shadcn or Radix. This draft follows the implemented Button pattern. |
| D-2 touches more than five files because the export, the test, and the dependency move together. | The extra files are documented in the implementation plan. |
| `App.tsx` is already modified by earlier uncommitted work. | The preview task adds the DataTable mount and leaves the rest of that file alone. |
| Client mode could be fed a huge array. | No numeric cap is invented. Server mode is the large-data path. Virtualization stays in E. |
| The cited illustrative API file is missing. | This draft does not reconstruct it. |

## 14. Definition of Done

Done means the owner has approved this specification, DTS-182, DTS-183, the child manifests, the dependency decision, and implementation authorization; the authorized child tasks are implemented inside their manifests; the Studio test, typecheck, lint, and build commands pass; the Studio preview shows the table; and an implementation report records the results. This document's existence is not that completion.

## 15. Owner approval

The owner approved this specification, DTS-182, DTS-183, the required scope, `@tanstack/react-table@9.3.1`, native table presentation, the compatibility export, and child tasks D-1 through D-8 on 2026-12-01. Implementation of those tasks is authorized. Final acceptance stays open until the implementation reports record verification.

The corrections applied before source changes are DTS-182 §20 and DTS-183 §20: `DataTableError` is a public type, header/cell/footer contexts are fully defined, `DataTableLabelContext` is withdrawn, the React type-only import convention is defined, global filtering covers every accessor column, client sorting of a column without an accessor keeps incoming order, and the TanStack version is pinned.

Approval state lives in `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`.
