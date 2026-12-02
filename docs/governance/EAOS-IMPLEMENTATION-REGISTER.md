# EAOS Implementation Register

| Task | Scope | Status | Verification |
|---|---|---|---|
| EAOS-DEV-001 | Initial monorepo and DruChi Studio working prototype | Prepared; retained as completed initial project package | Initial package preparation recorded in `EAOS-CHANGELOG.md` |
| EAOS-DEV-002 | AppConfiguration API and SQL Server Express persistence | **Complete — owner accepted 2026-11-22** | `EAOS-RPT-20261122-002`: PASS WITH NON-BLOCKING FINDINGS |
| EAOS-DEV-003 | DruChi Elements public components and theme-token integration | In progress / open. A is closed — owner accepted (amended scope). B, C, D, and F are owner accepted. E is closed with no implementation required. Deferred A requirements remain outstanding. Parent is not accepted and is not complete. | `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`. Scope: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`. E/F authorization remains `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md`. |
| EAOS-DEV-003A | Native Button public API boundary | **Closed — owner accepted (amended scope) 2026-12-02.** | `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md` and `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`. Adapter, DTS-177/178 adapter approval, SMP compilation, tenant compilation, and three-consumer compatibility remain deferred. Parent DEV-003 remains open. |
| EAOS-DEV-003B | Tokens and Admin/CMS theme context | **Complete — owner accepted 2026-12-01** | Automated verification passed. Physical keyboard Tab PASS. `tsconfig.tsbuildinfo` reviewed and preserved. No commit or push. |
| EAOS-DEV-003C | Typography, accessibility and compatibility | **Closed — owner accepted 2026-12-01** | Owner visual acceptance passed all seven checks. Automated results retained from the implementation report: 42 Studio tests, typecheck, lint, build, and `git diff --check`. No new test run at closeout. No commit or push. |
| EAOS-DEV-003D | DataTable API and advanced behavior | **Closed — owner accepted 2026-12-01** | D-APP-10 approved. D-1 through D-8 accepted. Reports D-1 through D-8 retained. Studio suite 64 passed. No new test run at closeout. |
| EAOS-DEV-003E | DataTable virtualization | **Closed — no implementation required (evidence-based decision)** | Evidence preparation complete. Retain the accepted non-virtualized DataTable. `docs/governance/reports/EAOS-DEV-003E-EVIDENCE-REPORT.md`. Not an owner acceptance. |
| EAOS-DEV-003F | Forms and validation | **Closed — owner accepted 2026-12-01** | F-1 through F-11 accepted. Evidence: `docs/governance/reports/EAOS-DEV-003F-COMPATIBILITY-REPORT.md`. Studio suite 176 passed. No new test run at closeout. Source remains uncommitted. |

## EAOS-DEV-002 acceptance evidence

- Owner decision: Accept.
- Independent verification report: `docs/governance/reports/EAOS-RPT-20261122-002-DEV002-VERIFICATION.md`.
- Backend unit tests: 35 passed.
- Persistence tests: 7 passed.
- API tests: 5 passed using the existing compiled test assembly (`--no-build`); the normal rebuild was blocked by a file lock.
- Frontend tests: 13 passed.
- Frontend typecheck and production build: passed.
- Database inspection, live API checks, and Studio browser workflows: passed.
- Non-blocking findings and verification limitations are documented in the independent verification report and `EAOS-CHANGELOG.md`.

## EAOS-DEV-003B acceptance evidence

- Owner decision: Accept, 1 December 2026.
- Specification: `docs/tasks/EAOS-DEV-003B-SPECIFICATION-v0.1.md`.
- DTS: DTS-179 v0.1 and DTS-180 v0.1.
- B-1, B-2, B-3, and B-4: accepted and completed.
- Report: `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md`.
- Studio tests: 37 passed. Typecheck, lint, and build exited 0.
- Physical keyboard Tab on `http://127.0.0.1:5174/` passed. Admin focus rings were blue. CMS focus rings were violet.
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` was reviewed and left unchanged.
- No commit and no push.
- Non-blocking limitations remain in report section 10. They are not new tasks.

DEV-003A source is present on this branch and was the dependency for the accepted B work. This closeout does not open a separate A acceptance decision.

## EAOS-DEV-003C acceptance evidence

- Owner decision: Accept, 1 December 2026. **EAOS-DEV-003C: ACCEPTED — OWNER VISUAL ACCEPTANCE PASSED.**
- C-1, C-2, C-3, C-4, and C-5: implemented and owner accepted.
- C-APP-06: accepted and completed.
- Owner visual checks passed: variants and sizes; independent Admin and CMS themes; all eight scales in both contexts; scaled type without clipped labels; visible context-specific focus; reduced motion; usable gallery at normal and large scales.
- Automated evidence is retained from `docs/governance/reports/EAOS-DEV-003C-IMPLEMENTATION-REPORT.md` and was not re-run for this closeout: 42 Studio tests passed across 9 files; typecheck, lint, and production build exited 0; the build transformed 2,145 modules; `git diff --check` exited 0 with CRLF warnings only; preview URL `http://127.0.0.1:5174/`.
- No commit and no push.
- Known boundaries remain: deferred font catalogue, H1–H6 defaults, and minimum readable size; README-only SMP and tenant applications, so three-consumer compilation is outstanding; outline fill follows the page background; Button corner and shadow still use Tailwind utilities; numeric tokens stay limited to the eight typography multipliers.
- DEV-003C is closed and can satisfy the C dependency of a later increment.

## EAOS-DEV-003D acceptance evidence

- Owner decision: ACCEPT, 1 December 2026. **EAOS-DEV-003D: CLOSED — OWNER ACCEPTED.**
- D-APP-10 is approved in `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`.
- D-1, D-2, D-3, D-4, D-5, D-6, D-7, and D-8 are accepted.
- Reports preserved: `docs/governance/reports/EAOS-DEV-003D-1-IMPLEMENTATION-REPORT.md` through `docs/governance/reports/EAOS-DEV-003D-8-IMPLEMENTATION-REPORT.md`.
- Automated evidence is retained from those reports and was not re-run for this closeout: 64 Studio tests passed; typecheck, lint, and production build exited 0; `git diff --check` exited 0 with CRLF warnings only.
- Engine pin: `@tanstack/react-table@9.3.1`. TanStack types are not public.
- No commit and no push.
- Accepted limitations and deviations:
  - A client sort on a column without an accessor treats every value as empty text and keeps the incoming order.
  - A partially selected page has no indeterminate visual state.
  - A controlled page can remain past the last page.
  - One filtered row is reported as "1 rows."
  - `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` changed during the production build and is preserved. Before: 23498 bytes, SHA-256 `3E9464353A5547BF54F244CAC714CE02F1FC3FD138167D4577CD3A50E3686A0E`. After: 28371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`.
  - The browser screenshot was unavailable. DOM and accessibility evidence from `http://127.0.0.1:5173/` was used.
  - Live plugin data and representative workloads have not been used for integration validation.
  - The D-1 runtime-key test was updated when later exports were added. The implementation reports record that deviation.
- DEV-003D is closed and can satisfy the D dependency of a later increment. That sentence records the D closeout boundary. Later E/F authorization is in the authorization record.

## EAOS-DEV-003F acceptance evidence

- Owner decision: ACCEPT, 1 December 2026. **EAOS-DEV-003F: CLOSED — OWNER ACCEPTED.**
- F-1, F-2, F-3, F-4, F-5, F-6, F-7, F-8, F-9, F-10, and F-11 are complete and accepted.
- Evidence report: `docs/governance/reports/EAOS-DEV-003F-COMPATIBILITY-REPORT.md`.
- Automated evidence is retained from that report and was not re-run for this closeout: 176 Studio tests passed across 23 files; typecheck and lint exited 0; `git diff --check` exited 0 with CRLF warnings only. The production build was not run.
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` remains 28,371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`.
- No commit and no push. The implementation changes remain uncommitted.
- Accepted limitations:
  - No upload, calendar popup, or third-party form library.
  - No API persistence. `ServerFieldIssues` is supplied by the application.
  - A required file is enforced by application validation. The file input does not use the native `required` attribute.
  - Removing a focused caller-rendered FieldArray control leaves focus on `document.body`.
  - Wizard progress buttons do not add `focus-visible:ring-2`. The step heading uses a focus outline.
  - Screen-reader output, computed contrast, the operating-system file dialog, and real-browser keyboard behavior for native select, date, and time were not verified.
  - DTS-185 remains unwritten. The authorization waiver is unchanged.
- DEV-003F is closed. This acceptance does not implement DEV-003E.

## EAOS-DEV-003E evidence closeout

- Status: **CLOSED — NO IMPLEMENTATION REQUIRED (EVIDENCE-BASED DECISION).** This is not an owner acceptance.
- Evidence preparation is complete. Decision: retain the accepted non-virtualized DataTable.
- Evidence report, preserved unchanged: `docs/governance/reports/EAOS-DEV-003E-EVIDENCE-REPORT.md`.
- Virtualization was not implemented. `@tanstack/react-virtual` was not added.
- No DataTable public API or application source was changed. No dependency was added.
- The jsdom measurements and limitations remain in the evidence report.
- The benchmark test function passed. The Vitest process exited 1 because of `Timeout calling "onTaskUpdate"`.
- The default page-of-25 workload remained within the proposed thresholds.
- Full-list rendering exceeded the proposed thresholds. Existing pagination and server-page usage address that workload.
- Reopening virtualization requires a product requirement to display more than one page at once and browser-based performance measurements.
- The DEV-003EF authorization record is unchanged. No commit and no push.

## EAOS-DEV-003A acceptance evidence

- Owner decision: ACCEPT, 2 December 2026. **EAOS-DEV-003A: CLOSED — OWNER ACCEPTED (AMENDED SCOPE).**
- Owner comments: “Accept DEV-003A against the approved narrowed scope amendment. Retain all deferred requirements as outstanding; do not close the DEV-003 parent yet.”
- Governing scope: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`.
- Evidence: `docs/governance/reports/EAOS-DEV-003A-SCOPE-AMENDMENT-REPORT.md` and `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`.
- Closeout: `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`.
- Accepted boundary: `@eaos/ui` single public entry; `Button` and `ButtonProps`; native `<button>`; variants `default`, `secondary`, `outline`, and `ghost`; no Radix or shadcn types required of consumers; DruChi Studio is the verified consumer.
- Retained evidence limits: the fresh review passed 11 tests across 2 files; the historical 22-test run was not repeated; current Button uses minimum heights and a font variable, so historical fixed-height visuals are not current visual acceptance.
- Deferred and not accepted: the internal shadcn/Radix adapter; approval and implementation of the adapter portions of DTS-177 and DTS-178; SMP compilation; tenant compilation; three-consumer compatibility. DTS-177 and DTS-178 remain unapproved drafts.
- No new test run and no production build at this closeout. No application source was changed. No commit and no push.
- Parent DEV-003 remains in progress and open. This acceptance does not close it.

## Authorization boundaries

- EAOS-DEV-002 is accepted and closed.
- EAOS-DEV-003A is closed — owner accepted 2026-12-02 against the amended native Button public API boundary. The shadcn/Radix adapter, the adapter portions of draft DTS-177 and DTS-178, SMP compilation, tenant compilation, and three-consumer compatibility remain deferred and are not accepted. Parent DEV-003 remains in progress and open.
- EAOS-DEV-003B is accepted and closed. Its source remains uncommitted.
- EAOS-DEV-003C is accepted and closed. Its source remains uncommitted.
- EAOS-DEV-003D is accepted and closed. D-1 through D-8 are accepted. Its source remains uncommitted. The engine pin is `@tanstack/react-table@9.3.1`.
- EAOS-DEV-003F is closed and owner accepted. F-1 through F-11 are complete. Its source remains uncommitted. Further DTS-185 approval was waived. DTS-185 remains unwritten.
- EAOS-DEV-003E is closed: no implementation required. The decision is evidence-based and is not an owner acceptance. The accepted non-virtualized DataTable stays in place. `@tanstack/react-virtual` was not added. Reopening requires a product requirement to display more than one page at once and browser-based measurements.
- The E/F waiver does not change the approval rule for any other increment.
- Do not start full-width layout work until it has its own approved task, specification, and exact file manifest.
- Do not infer implementation authorization from a task appearing in this register.
