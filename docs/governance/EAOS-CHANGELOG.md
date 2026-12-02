# EAOS Development Changelog

## 2026-11-22 — Initial working project package
- Created initial monorepo layout from the approved repository structure.
- Added DruChi Studio React application shell.
- Added interactive App Configuration and Theme Designer prototype screens.
- Added shared frontend package boundaries, including `identity-ui-kit`.
- Added ASP.NET Core host project skeletons and health endpoints.
- Included available architecture, governance and Batch A–D specification source documents.
- No database, secrets or native shell binaries provisioned.

## 2026-11-22 — EAOS-DEV-002 accepted
- Owner accepted EAOS-DEV-002 based on independent verification report `EAOS-RPT-20261122-002`.
- Completed Platform App Configuration persistence in `SaaSManagementDB`, the SaaS Management API, and DruChi Studio integration.
- Independent verification confirmed the database schema and migration, API behavior, security restrictions, configuration history, frontend tests, typecheck, production build, and Studio workflows.
- Verification results: 35 unit tests passed; 7 persistence tests passed; 5 API tests passed using the existing compiled test assembly (`--no-build`); 13 frontend tests passed; frontend typecheck and production build passed.
- Non-blocking verification findings: the full solution build and normal API test rebuild were blocked by a file lock from the already-running `EAOS.Host` process; the development React StrictMode request cancellation returned HTTP 499 before a successful HTTP 200 request; expected duplicate-key conflicts produce error-level log noise; the induced browser API-failure banner was not manually verified in the browser.
- Product and Tenant configuration remain unavailable. Production sign-in, tenant database routing, secret-vault integration, Theme Designer server persistence, physical deletion, and full-width layout remain outside EAOS-DEV-002.
- No application source code or tests were changed during independent verification.
- Local verification records `verify.rpt002.api` and `verify.rpt002.studio` remain as Deprecated rows in `SaaSManagementDB`; the pre-existing `studio.theme.mode` row also remains Deprecated.
- EAOS-DEV-003 and full-width layout work were not started or authorized by this acceptance.

## 2026-12-01 — EAOS-DEV-003B accepted
- Owner accepted EAOS-DEV-003B, including Specification v0.1, DTS-179 v0.1, DTS-180 v0.1, and tasks B-1 through B-4.
- Automated verification passed: 37 Studio tests, typecheck, lint, and build.
- Physical keyboard Tab verification passed in Google Chrome at `http://127.0.0.1:5174/`. Admin focus rings were blue. CMS focus rings were violet.
- The tracked `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` review was completed and the file was preserved.
- No commit and no push were made.
- Non-blocking limitations remain recorded in the implementation report and were not turned into new scope: Tailwind still supplies Button height, corner, and shadow; outline fill follows the page background; the focus ring uses a scoped rule; SMP and the tenant application are still README boundaries.
- EAOS-DEV-003C was not implemented by this acceptance. D, E, F, and full-width layout were not started.

## 2026-12-01 — EAOS-DEV-003C implemented
- Owner approved DEV-003C Specification v0.1, DTS-181 v0.1 with font catalogue, H1–H6 defaults, and minimum readable size deferred, and DTS-186 v0.1 for the existing Button and Studio slice.
- Owner authorized C-1 through C-5, including minimum Button heights and the public `BUTTON_COMPATIBILITY` export.
- Implemented the typography scale contract, independent Admin and CMS theme scales, Button text scaling, static compatibility metadata, and the eight-scale Button Preview.
- Verification: 42 Studio tests passed; typecheck, lint, production build, and `git diff --check` exited 0.
- Browser observation at `http://127.0.0.1:5174/` showed independent Admin and CMS colors and all eight typography scales. Owner visual acceptance was not recorded.
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` was reviewed and left as the build wrote it.
- SMP and the tenant application remain README boundaries, so the three-consumer compatibility compile remains outstanding.
- No commit and no push were made. D, E, F, and full-width layout were not started.

## 2026-12-01 — EAOS-DEV-003C accepted and closed
- Owner accepted EAOS-DEV-003C after visual review. Decision: **EAOS-DEV-003C: ACCEPTED — OWNER VISUAL ACCEPTANCE PASSED.**
- C-1 through C-5 are implemented and owner accepted. C-APP-06 is accepted and completed.
- All seven visual checks passed: Button variants and sizes; independent Admin and CMS themes; all eight typography scales in both contexts; scaled Button type without clipped labels; visible context-specific focus; reduced motion; usable Component Gallery at normal and large scales.
- Automated evidence is retained from `EAOS-DEV-003C-IMPLEMENTATION-REPORT.md` and was not re-run: 42 Studio tests passed across 9 files; typecheck, lint, and production build exited 0; the build transformed 2,145 modules; `git diff --check` exited 0 with CRLF warnings only; preview `http://127.0.0.1:5174/`.
- Known boundaries remain: deferred font catalogue, H1–H6 defaults, and minimum readable size; README-only SMP and tenant applications, so three-consumer compilation is outstanding; outline fill follows the page background; Button corner and shadow still use Tailwind utilities; numeric tokens stay limited to the eight typography multipliers.
- No commit and no push were made. The working tree, including `tsconfig.tsbuildinfo`, was preserved.
- DEV-003C is closed and can satisfy the C dependency of a later increment. DEV-003D is the next eligible increment and is not authorized. D still requires approved DTS-182 and DTS-183, a repository inspection, an exact implementation manifest, and explicit owner authorization. E, F, and full-width layout were not started.

## 2026-12-01 — EAOS-DEV-003D specification prepared
- Prepared the DEV-003D specification package for owner review. No DataTable source, test, prototype, package manifest, or lockfile was changed.
- Added draft DTS-182 and DTS-183 under the Master Plan v1.5 filenames. Added the DEV-003D specification, implementation plan, repository inspection, owner approval register, and preparation report.
- The owner register is entirely pending. Implementation is not authorized.
- DEV-003A source remains the existing uncommitted dependency. DEV-003B remains owner accepted. DEV-003C remains closed and owner accepted. DEV-003E and DEV-003F were not started. DTS-184 and DTS-185 remain unwritten.
- No commit and no push were made.

## 2026-12-01 — EAOS-DEV-003D authorized
- The owner approved DTS-182, DTS-183, the DEV-003D specification and implementation plan, and authorized D-1 through D-8.
- Corrections applied before source changes: `DataTableError` is a public type; header, cell, and footer contexts are fully defined; `DataTableLabelContext` is withdrawn; type modules use `import type` from React; global filtering covers every accessor column; a client sort without an accessor keeps incoming order.
- `@tanstack/react-table` `9.3.1` was verified with `npm view` before install. Peer React is `>=18`. The lockfile React is `19.3.1`. Node on this machine is `v22.22.2`.
- DEV-003E, DEV-003F, and virtualization were not authorized. No commit and no push were made.

## 2026-12-01 — EAOS-DEV-003D D-1 through D-8 implemented
- Implemented the approved DataTable contract in `@eaos/ui`: public types, the native table, single-column sort, global filter, pagination, current-page selection, and `DATA_TABLE_COMPATIBILITY`.
- DruChi Studio renders the DataTable preview beside Button Preview, with an Admin client table and a CMS server table.
- Studio verification: 64 tests passed, typecheck exited 0, lint exited 0, and the production build exited 0. `git diff --check` exited 0 with CRLF warnings only.
- The production build rewrote `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. The prior file was 23498 bytes, SHA-256 `3E9464353A5547BF54F244CAC714CE02F1FC3FD138167D4577CD3A50E3686A0E`. The file after the build is 28371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`. It was left in place.
- Final acceptance is open. No commit and no push were made.

## 2026-12-01 — EAOS-DEV-003D closed, owner accepted
- Owner decision: ACCEPT. Status: CLOSED — OWNER ACCEPTED. D-APP-10 is approved.
- D-1 through D-8 are accepted. The eight implementation reports are preserved and were not rewritten.
- No tests, typecheck, lint, or build were re-run for this closeout. Retained evidence remains 64 Studio tests passed, with typecheck, lint, and production build at exit 0.
- Accepted limitations: no-accessor columns sort as empty text; no indeterminate page-checkbox state; a controlled page can stay past the last page; one row is reported as "1 rows."; `tsconfig.tsbuildinfo` stays at the post-build 28371-byte file and was not reverted; the browser screenshot was unavailable and DOM plus accessibility evidence was used; live plugin data and representative workloads have not been used for integration validation.
- No application source was changed. No commit and no push were made.
- DEV-003E and DEV-003F were not started. DTS-184 and DTS-185 remain unwritten.

## 2026-12-01 — EAOS-DEV-003E/F owner authorization
- Record `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md` (`EAOS-DEV-003EF-OWNER-AUTH-20261201-001`) approves DEV-003F implementation and evidence-driven DEV-003E implementation. The approved sequence is F, then E. DTS-184 and DTS-185 are not written and are not approved.
- The owner waived further DTS-184, DTS-185, and exact-manifest approval for these two increments only. The waiver does not change the rule for other increments. DTS-184 and DTS-185 remain unwritten.
- DEV-003E still requires the accepted DEV-003D predecessor and measurements that justify virtualization. If they do not, virtualization and any virtualization dependency stay out.
- DEV-003F uses adapter-based validation, owns field state and presentation, and keeps application business validation, authorization, and server persistence outside DruChi Elements.
- No application source was changed. No implementation was started. No commit and no push were made.

## 2026-12-01 — EAOS-DEV-003F closed, owner accepted
- Owner decision: ACCEPT. Status: CLOSED — OWNER ACCEPTED. Acceptance date: 2026-12-01.
- F-1 through F-11 are complete. Evidence: `docs/governance/reports/EAOS-DEV-003F-COMPATIBILITY-REPORT.md`. The report was not rewritten.
- No tests, typecheck, or lint were re-run for this closeout. Retained evidence remains 176 Studio tests passed across 23 files, with typecheck and lint at exit 0. The production build was not run.
- Accepted limitations: no upload, calendar popup, or third-party form library; no API persistence; required files use application validation rather than the native file constraint; removing a focused caller-rendered FieldArray control leaves focus on `document.body`; wizard progress buttons do not add `focus-visible:ring-2`; screen-reader output, computed contrast, the operating-system file dialog, and real-browser keyboard behavior for native select, date, and time were not verified.
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` remains 28,371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`.
- The DEV-003F implementation remains uncommitted. No application source was changed for this closeout. No commit and no push were made.
- The DEV-003EF authorization record was not changed. DEV-003E implementation was not started.

## 2026-12-01 — EAOS-DEV-003E evidence prepared
- Inspected the accepted non-virtualized DataTable and measured it in jsdom. Evidence: `docs/governance/reports/EAOS-DEV-003E-EVIDENCE-REPORT.md`.
- Default client pages stayed at 25 body rows through 10,000 source rows. Initial render median at 10,000 rows was 86.62 ms. Rendering all 10,000 rows took about 8.4 to 8.8 seconds and created 60,000 cells.
- The recommendation is to retain the current implementation. Virtualization was not implemented. `@tanstack/react-virtual` was not added.
- The temporary benchmark file was removed. No DataTable contract, dependency, or application source change remains from this preparation.
- No commit and no push were made.

## 2026-12-02 — EAOS-DEV-003E closed, no implementation required
- Status: CLOSED — NO IMPLEMENTATION REQUIRED (EVIDENCE-BASED DECISION). This closeout is not an owner acceptance.
- Evidence preparation is complete. Decision: retain the accepted non-virtualized DataTable.
- Evidence, preserved unchanged: `docs/governance/reports/EAOS-DEV-003E-EVIDENCE-REPORT.md`.
- Virtualization was not implemented. `@tanstack/react-virtual` was not added. No DataTable public API or application source was changed.
- The jsdom benchmark measurements and limitations stay in the evidence report. The benchmark test function passed, and the Vitest process exited 1 because of `Timeout calling "onTaskUpdate"`.
- The default page-of-25 workload remained within the proposed thresholds. Full-list rendering exceeded those thresholds, and existing pagination and server-page usage address that workload.
- Reopening virtualization requires a product requirement to display more than one page at once and browser-based performance measurements.
- The DEV-003EF authorization record was not changed. No other development increment was started. No commit and no push were made.

## 2026-12-02 — EAOS-DEV-003A scope amended
- The owner approved Option 1 from `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`.
- Record: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`. DEV-003A acceptance, if later granted, is limited to the native Button public API: `@eaos/ui`, `Button`, `ButtonProps`, a native `<button>`, and variants `default`, `secondary`, `outline`, and `ghost`. DruChi Studio is the only verified consumer.
- Deferred, and retained in the historical scope: the internal shadcn/Radix adapter; approval and implementation of the adapter portions of draft DTS-177 and DTS-178; SMP compilation; tenant compilation; and any three-consumer compatibility claim.
- This amendment does not accept DEV-003A and does not close parent DEV-003.
- No application source, test, package manifest, lockfile, or dependency was changed. No commit and no push were made.

## 2026-12-02 — EAOS-DEV-003A owner accepted (amended scope)
- Owner decision: ACCEPT. Status: CLOSED — OWNER ACCEPTED (AMENDED SCOPE).
- Owner comments: “Accept DEV-003A against the approved narrowed scope amendment. Retain all deferred requirements as outstanding; do not close the DEV-003 parent yet.”
- Governing scope: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`. Section 6 of that record points at this acceptance. Sections 1 through 5 of the amendment were not rewritten. Closeout: `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`.
- Accepted boundary: `@eaos/ui` single public entry; `Button` and `ButtonProps`; native `<button>`; variants `default`, `secondary`, `outline`, and `ghost`; no Radix or shadcn consumer types; DruChi Studio is the verified consumer.
- Deferred and still outstanding: the internal shadcn/Radix adapter; approval and implementation of the adapter portions of DTS-177 and DTS-178; SMP compilation; tenant compilation; three-consumer compatibility. DTS-177 and DTS-178 remain unapproved drafts.
- Parent DEV-003 remains in progress and open. This closeout does not accept or complete the parent.
- No application source, test, package manifest, lockfile, or dependency was changed. No new tests were run. No commit and no push were made.
