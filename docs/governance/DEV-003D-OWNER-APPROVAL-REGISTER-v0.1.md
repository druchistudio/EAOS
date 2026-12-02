# EAOS-DEV-003D — Owner Approval Register

**Version:** 0.1
**Date:** 1 December 2026
**Status:** CLOSED — OWNER ACCEPTED 2026-12-01. D-APP-10 is approved.
**Specification:** `docs/tasks/EAOS-DEV-003D-SPECIFICATION-v0.1.md`
**Plan:** `docs/tasks/EAOS-DEV-003D-IMPLEMENTATION-PLAN-v0.1.md`
**Inspection:** `docs/governance/reports/EAOS-DEV-003D-REPOSITORY-INSPECTION.md`
**DTS-182:** `docs/specifications/druchi-elements/DTS-182-druchi-elements-datatable-api.md`
**DTS-183:** `docs/specifications/druchi-elements/DTS-183-advanced-datatable-behavior.md`

The filename follows `docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md` and `docs/governance/DEV-003C-OWNER-APPROVAL-REGISTER-v0.1.md`.

## 1. Specification approval

**D-APP-01 — Specification v0.1**

- [x] Approved 2026-12-01. `EAOS-DEV-003D-SPECIFICATION-v0.1.md` is approved within its documented scope, including the corrections in DTS-182 §20 and DTS-183 §20.
- [ ] Reject or amend. Record the amendment here.

## 2. DTS approval

**D-APP-02 — DTS-182**

- [x] Approved 2026-12-01. `DTS-182-druchi-elements-datatable-api.md` is the DataTable public contract for this increment, including `DataTableError`, the header, cell, and footer contexts, the React type-only import convention, and the `@tanstack/react-table@9.3.1` pin.
- [ ] Reject or amend. Record the amendment here.

**D-APP-03 — DTS-183**

- [x] Approved 2026-12-01. `DTS-183-advanced-datatable-behavior.md` is the advanced-behavior contract for this increment, including global filtering of every accessor column and the no-accessor sort rule.
- [ ] Reject or amend. Record the amendment here.

## 3. Scope and feature decisions

**D-APP-04 — Required scope**

- [x] Approved 2026-12-01. DEV-003D implements the required rows in DTS-183 §2: single-column sort, global filter, pagination, current-page selection, server mode, empty/loading/error, native table keyboard behavior, and horizontal scroll.
- [ ] Amend the required set. Record the change here before any child task is authorized.

Included in that approval, unless amended:

- `page` is 1-based.
- Default `pageSize` is 25.
- Sorting state is an array of length 0 or 1.
- "Select all" means the current page.
- No numeric client-mode row cap is added.
- Mixed client/server channels are out of scope.
- Optional and deferred rows in DTS-183 §2 stay out of the child tasks.

**D-APP-06 — TanStack Table dependency**

- [x] Approved 2026-12-01. Add `@tanstack/react-table` at exact version `9.3.1` as a direct dependency of `@eaos/ui` during D-2. TanStack types are not exported. Transitive `@tanstack/table-core` `9.3.1` and `@tanstack/react-store` are recorded and are not extra direct dependencies.
- [ ] Declined. D-2 and every later child task stop. Do not invent a replacement engine in this increment.

**D-APP-07 — Presentation foundation**

- [x] Approved 2026-12-01. DataTable uses a native HTML table, Tailwind utilities, and the existing ThemeProvider CSS variables. shadcn/ui and Radix are not added.
- [ ] Declined. Record the required presentation package. The current manifests are not authorized until they are rewritten.

**D-APP-09 — Compatibility export**

- [x] Approved 2026-12-01. Export `DATA_TABLE_COMPATIBILITY` from `@eaos/ui` and update the boundary test in D-7.
- [ ] Declined. D-7 is not authorized. D-1 through D-6 and D-8 may still proceed if their own items are approved.

## 4. Child-task scope

**D-APP-05 — Child tasks**

- [x] Approved 2026-12-01. D-1 through D-8, including the manifests in the implementation plan.
- [ ] Approved with exclusions. Name the excluded task ids here.

| Task | Files | Decision |
|---|---|---|
| D-1 Public types | 2 create, 1 modify | Accepted 2026-12-01. `EAOS-DEV-003D-1-IMPLEMENTATION-REPORT.md` |
| D-2 Render, export, and TanStack dependency | 2 create, 3 modify, plus lockfile from install | Accepted 2026-12-01. `EAOS-DEV-003D-2-IMPLEMENTATION-REPORT.md`. Also updated the D-1 runtime-export assertion. |
| D-3 Sorting | 2 modify | Accepted 2026-12-01. `EAOS-DEV-003D-3-IMPLEMENTATION-REPORT.md` |
| D-4 Global filter | 2 modify | Accepted 2026-12-01. `EAOS-DEV-003D-4-IMPLEMENTATION-REPORT.md` |
| D-5 Pagination | 2 modify | Accepted 2026-12-01. `EAOS-DEV-003D-5-IMPLEMENTATION-REPORT.md` |
| D-6 Row selection | 2 modify | Accepted 2026-12-01. `EAOS-DEV-003D-6-IMPLEMENTATION-REPORT.md` |
| D-7 Compatibility record | 2 create, 2 modify | Accepted 2026-12-01. `EAOS-DEV-003D-7-IMPLEMENTATION-REPORT.md`. Also updated the D-1 runtime-key assertion. |
| D-8 Studio preview | 2 create, 1 modify | Accepted 2026-12-01. `EAOS-DEV-003D-8-IMPLEMENTATION-REPORT.md` |

D-2 is larger than five paths because the new export, the boundary test, the component, and the package dependency fail if they are split. The implementation plan states that reason. Approving D-APP-05 approves that exception.

## 5. Implementation authorization

**D-APP-08**

- [x] Authorized 2026-12-01. Implement the approved child tasks D-1 through D-8 only.
- [ ] Not granted by preparation of these documents.

Authorization does not include DEV-003E, DEV-003F, virtualization, a new token, App Configuration migration, Theme Designer storage, or a commit.

## 6. Final acceptance

**D-APP-10**

- [x] Approved 2026-12-01. Owner decision: ACCEPT. Status: CLOSED — OWNER ACCEPTED. Evidence is the preserved reports `EAOS-DEV-003D-1-IMPLEMENTATION-REPORT.md` through `EAOS-DEV-003D-8-IMPLEMENTATION-REPORT.md`. Retained verification, not re-run at closeout: 64 Studio tests passed; typecheck, lint, and production build exited 0.
- [ ] Not available at preparation time.

## 7. Effect

D-APP-01, D-APP-02, D-APP-03, D-APP-04, D-APP-05, D-APP-06, D-APP-07, D-APP-08, D-APP-09, and D-APP-10 are approved. D-1 through D-8 are accepted.

DEV-003D is CLOSED — OWNER ACCEPTED. DEV-003E, DEV-003F, virtualization, a new token, App Configuration migration, Theme Designer storage, and a commit are not authorized.

## 8. Specification corrections authorized with this decision

Applied before implementation source changes:

- `DataTableError` is on the public type-export list.
- `DataTableHeaderContext`, `DataTableCellContext`, and `DataTableFooterContext` are fully defined. `DataTableLabelContext` is withdrawn.
- Public type modules use `import type` from `react`.
- Global filtering reads every accessor column, including columns that disable sorting.
- A client sort on a column without an accessor keeps the incoming row order.
- `@tanstack/react-table` is verified and pinned at `9.3.1`.

## 9. Accepted limitations and deviations

Accepted with this closeout. They are not new tasks.

- A client sort on a column without an accessor treats every value as empty text and keeps the incoming order.
- A partially selected page has no indeterminate visual state. The page checkbox looks unchecked until every visible row is selected.
- A controlled page can remain past the last page. The component does not move it back.
- Client status text does not change for one row. One match reads "1 rows."
- The production build changed `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` from 23498 bytes, SHA-256 `3E9464353A5547BF54F244CAC714CE02F1FC3FD138167D4577CD3A50E3686A0E`, to 28371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`. Closeout does not revert or regenerate it.
- The browser screenshot was unavailable because the Cursor window was hidden. DOM and accessibility evidence from `http://127.0.0.1:5173/` was used.
- Live plugin data and representative workloads have not been used for integration validation.
- `data-table-types.test.ts` was updated outside the original D-2 and D-7 manifests so the runtime-key assertion stayed true. The eight implementation reports remain the record of that deviation.
