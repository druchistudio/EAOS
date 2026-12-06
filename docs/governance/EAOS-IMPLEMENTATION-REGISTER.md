# EAOS Implementation Register

**As of:** 4 December 2026

## 1. Development task register

| Task          | Scope                                                   | Status                                                   | Evidence / notes                                                                                                     |
|---------------|---------------------------------------------------------|----------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------|
| EAOS-DEV-001  | Initial monorepo and DruChi Studio prototype            | Prepared; retained as completed initial project package  | Initial package recorded in changelog                                                                                |
| EAOS-DEV-002  | AppConfiguration API and SQL Server Express persistence | Complete — owner accepted 2026-11-22                     | `EAOS-RPT-20261122-002`                                                                                              |
| EAOS-DEV-003  | DruChi Elements                                         | Open / in progress; parent not accepted                  | Parent reconciliation and owner acceptance pending                                                                   |
| EAOS-DEV-003A | Native Button public API boundary                       | Closed — owner accepted 2026-12-02 against amended scope | Adapter, DTS-177/178 adapter approval, SMP compilation, tenant compilation and three-consumer compatibility deferred |
| EAOS-DEV-003B | Tokens and Admin/CMS theme context                      | Complete — owner accepted 2026-12-01                     | B-1 through B-4; automated and keyboard evidence                                                                     |
| EAOS-DEV-003C | Typography, accessibility and compatibility             | Closed — owner accepted 2026-12-01                       | Seven visual checks accepted; deferred font catalogue/H1-H6/minimum size and three-consumer compatibility remain     |
| EAOS-DEV-003D | DataTable API and advanced behavior                     | Closed — owner accepted 2026-12-01                       | D-APP-10; D-1 through D-8                                                                                            |
| EAOS-DEV-003E | DataTable virtualization                                | Closed — no implementation required                      | Evidence-based decision, not owner acceptance; retain non-virtualized DataTable                                      |
| EAOS-DEV-003F | Forms and validation                                    | Closed — owner accepted 2026-12-01                       | F-1 through F-11; recorded limitations retained                                                                      |

## 2. EAOS-PRODUCT-001 milestone register

**Milestone:** Working EAOS Application Shell + DruChi Commerce POS
Vertical Slice  
**Status:** P001-A is Owner Accepted — 2 December 2026. P001-B is implementing. P001-B-01 is Owner Accepted — 2 December 2026. P001-B-02 is Owner Accepted — 3 December 2026. P001-B-03 is Owner Accepted — 3 December 2026. P001-B-04 specification is Owner Accepted — 3 December 2026. D22 and D23 are Owner Approved — 3 December 2026. D6 and D8 remain Deferred. The numeric precision, scale, and rounding policy is Owner Approved — 3 December 2026. IMP-01 through IMP-06 are implemented and verified in Cursor evidence. Final audit findings F-01 through F-04 are corrected, including rejection of every assigned browser-supplied plugin id, and remain pending owner review. D6 and D8 remain Deferred. P001-B-04 implementation is not owner-accepted. P001-B-05 through P001-B-09 are not started. DEV-003 parent remains open / in progress.

| Increment | Title                                                  | Status                 | Gate / dependency                                                                                      |
|-----------|--------------------------------------------------------|------------------------|--------------------------------------------------------------------------------------------------------|
| P001-A    | EAOS Application Shell and Instance Context            | Owner Accepted — 2 December 2026 | Evidence: `docs/governance/reports/EAOS-PRODUCT-001A-IMPLEMENTATION-REPORT.md` |
| P001-B    | Application Composition and Plugin Foundation          | Implementing           | B-01, B-02, and B-03 are owner accepted. B-04 specification is Owner Accepted — 3 December 2026. D22 and D23 are Owner Approved — 3 December 2026. D6 and D8 remain Deferred. IMP-01 through IMP-06 are implemented and verified in Cursor evidence. F-01 through F-04 corrections are implemented, including rejection of every assigned browser-supplied plugin id. P001-B-04 implementation remains pending owner acceptance. P001-B-05 through P001-B-09 are not started. P001-B remains implementing |
| P001-C    | Product Catalogue                                      | Design review required | Owner must approve ERD, entities, fields, APIs, validations, UI and entitlements before implementation |
| P001-D    | Instance Database Provisioning and Migration           | Planned                | Depends on approved instance/composition contracts; sequencing to be specified                         |
| P001-E    | Subscription and Entitlement Foundation                | Planned                | Application-specific entitlement labels; server-side enforcement                                       |
| P001-F    | Optional Plugin Installation and Dependency Resolution | Planned                | Depends on plugin manifests, provisioning/migration and entitlement foundations                        |
| P001-G    | Inventory, Procurement, Distribution & Manufacturing   | Design review required | Owner must approve full model/features before implementation                                           |
| P001-H    | POS, Sales, Payments and Invoicing                     | Design review required | Owner must approve full model/features before implementation                                           |
| P001-I    | Reporting and End-to-End Integration                   | Planned                | Same-application instance consolidation only; cross-application reporting excluded                     |

### P001-B tasks

| Task | Scope | Status | Evidence |
|------|-------|--------|----------|
| P001-B-01 | Application, instance, and plugin identity contracts | Owner Accepted — 2 December 2026 | `docs/governance/reports/EAOS-PRODUCT-001B-01-IMPLEMENTATION-REPORT.md` is preserved as the implementation evidence. Tilde ranges use the next-minor upper bound, including zero versions. Duplicate declarations use semantic precedence and ignore build metadata. Exact version equality still includes build metadata |
| P001-B-02 | Plugin manifest and explicit first-party registration | Owner Accepted — 3 December 2026 | `docs/governance/reports/EAOS-PRODUCT-001B-02-IMPLEMENTATION-REPORT.md` is preserved as the implementation evidence |
| P001-B-03 | Dependency and instance-composition contracts | Owner Accepted — 3 December 2026 | Accepted after final verification of C1–C5, including missing-capability precedence. The implementation report was not modified. `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md` |
| P001-B-04 | Metadata definition and schema-validation contracts | Specification Owner Accepted — 3 December 2026. Numeric policy Owner Approved — 3 December 2026. D6 and D8 remain Deferred. IMP-01 through IMP-06 implemented and verified. Final audit findings F-01 through F-04 corrected, including rejection of every assigned browser-supplied plugin id, pending owner review. Implementation is not owner-accepted | `docs/tasks/P001-B-04.md`; `docs/tasks/P001-B-04-IMPLEMENTATION-PLAN.md`; `docs/governance/reports/EAOS-PRODUCT-001B-04-IMPLEMENTATION-REPORT.md` |
| P001-B-05 through P001-B-09 | Remaining approved P001-B scope | Not started | Not authorized |

## 3. Design-review deliverables before implementation

### P001-C — Product Catalogue

Must present: - ERD and entity boundaries. - Field catalogue, data
types, required/optional rules and constraints. - SKU, barcode,
categories, units/conversions, variants/specifications, dynamic
attributes, MRP/multiple prices, tax classification and serial/batch
tracking scope. - API contracts and DTOs. - Validations, calculations,
lookup sources and business rules. - Metadata-driven list/form/detail
UI. - Projection-compatible parent/child metadata. - Plugin
dependencies, subscription entitlements and optional capabilities. -
Acceptance criteria and test scenarios.

### P001-G — Inventory, Procurement, Distribution & Manufacturing

Must present: - Proposed plugin boundaries and dependency graph. - ERD
and entity/field specifications. - Stock ledger invariants and balance
derivation. - Stock adjustments (increase/decrease), reasons,
authorization and approvals. - Inter-branch/warehouse/godown transfers
and lifecycle. - Purchase, supplier, receipt, return and procurement
workflows. - B2B/wholesale/distributor sales and route sales. - Route,
salesperson, van stock, collections, returns and reconciliation. -
Manufacturing/processing, BOM/recipe, consumption, yield, waste and
by-products. - Re-processing, rework, conversion, recovery, repacking
and source-batch traceability. - Costing and valuation implications. -
API contracts, validations, UI screens, metadata and projections. -
Dependencies, entitlements, acceptance criteria and tests.

### P001-H — POS, Sales, Payments and Invoicing

Must present: - ERD and entity/field specifications. - Clear shared
Sales domain boundary with P001-G wholesale/route sales. - POS
terminal/session, cart, pricing, tax and discount calculation. - Cash
payment and future payment method boundaries. - Invoice/receipt
generation and persistence. - Inventory deduction and transaction
consistency. - Returns, cancellations, reversals and daybook. - API
contracts, DTOs, validations, business rules and UI. - Plugin
dependencies, entitlements, acceptance criteria and test scenarios.

## 4. Required task lifecycle

`Proposed → Specified → Owner Approved → Authorized → Implementing → Verification → Owner Review → Accepted/Closed`

Alternative terminal states: - `Rejected` - `Blocked` - `Deferred` -
`Closed — No Implementation Required (Evidence-Based)`

Do not skip states or infer approval from discussion.

## 5. Status update rule

After each accepted implementation increment, update: 1. Task-specific
implementation report and evidence. 2.
`EAOS-IMPLEMENTATION-REGISTER.md`. 3. `EAOS-CURRENT-STATE.md`. 4.
`EAOS-CHANGELOG.md`.

Keep the same task status and evidence references across all records.

## 6. Platform workbench

| Task | Scope | Status | Evidence |
|------|-------|--------|----------|
| EAOS-PLATFORM-001 | DruChi Studio platform workbench foundation and the first authoring vertical slice | Implementation Complete — Pending Owner Review | `docs/governance/reports/EAOS-PLATFORM-001-IMPLEMENTATION-REPORT.md` remains the historical evidence for the first slice. Not owner-accepted |
| EAOS-PLATFORM-001-CORRECTION | Independent plugin catalogue and application composition | Implementation Complete — Pending Owner Review | `docs/governance/reports/EAOS-PLATFORM-001-CORRECTION-IMPLEMENTATION-REPORT.md`. Catalogue CRUD is independent of applications. Composition references catalogue ids. Accepted B-01 through B-04 contracts were not changed. Not owner-accepted |

## 7. Admin layout

| Task | Scope | Status | Evidence |
|------|-------|--------|----------|
| EAOS-ADMIN-LAYOUT-001 | DruChi Studio admin layout: fixed regions, Info Panel, theme and typography, status footer | Implementation Complete — Pending Owner Review | `docs/governance/reports/EAOS-ADMIN-LAYOUT-001-IMPLEMENTATION-REPORT.md`. Canonical DEV-003B tokens were not changed. Not owner-accepted |

## 8. Visual treatment

| Task | Scope | Status | Evidence |
|------|-------|--------|----------|
| EAOS-VISUAL-TREATMENT-001 | Shared visual treatment schema and renderer for DruChi Studio and Admin Theme Designer | Implementation Complete — Pending Owner Review | `docs/governance/reports/EAOS-VISUAL-TREATMENT-001-IMPLEMENTATION-REPORT.md`. Studio and Admin stores are separate. Canonical DEV-003B tokens were not changed. Not owner-accepted |
| EAOS-VISUAL-TREATMENT-001A | Visual quality and application of the saved admin theme to the DruChi Studio shell | Implementation Complete — Pending Owner Review | `docs/governance/reports/EAOS-VISUAL-TREATMENT-001A-IMPLEMENTATION-REPORT.md`. Browser stores stay isolated. No server persistence API was added. Not owner-accepted |
| EAOS-VISUAL-TREATMENT-002 | Application theme runtime and AppConfiguration persistence for the tenant application shell | Implementation Complete — Pending Owner Review | `docs/governance/reports/EAOS-VISUAL-TREATMENT-002-IMPLEMENTATION-REPORT.md`. One shared treatment runtime. Platform-owned Feature scope isolates Commerce and Academy. Not owner-accepted |

## 9. Admin Theme Designer

| Task | Scope | Status | Evidence |
|------|-------|--------|----------|
| EAOS-ADMIN-THEME-001 | Admin Theme Designer, Version 1.3 plan | Stage 0 — Repository Inspection: Accepted — 4 December 2026. D1–D10 Owner Approved — 4 December 2026 (D2 amended). Stage 1 — Theme Definition and Profile Contract: Accepted — 4 December 2026. Stage 2: Authorized — 4 December 2026. Scope decisions 1–7 are Owner Decision: Final. Increment 1 (EAOS-ADMIN-THEME-001-S2-I1): Owner Accepted — 4 December 2026. Increment 2 (EAOS-ADMIN-THEME-001-S2-I2): Accepted by EAOS-ADMIN-THEME-COMPLETE-001. EAOS-ADMIN-THEME-COMPLETE-001: Incomplete — Pending Owner Review. Stage 2 is not accepted | Stage 0: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-0-INSPECTION-REPORT.md`. Stage 1: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-IMPLEMENTATION-REPORT.md`. Decision register: `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md`. Scope decisions: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-SCOPE-DECISIONS.md`. Increment 1: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-1-REPORT.md`. Increment 2: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-2-REPORT.md`. Complete assignment: `docs/governance/reports/EAOS-ADMIN-THEME-001-COMPLETE-IMPLEMENTATION-REPORT.md` |
| EAOS-ADMIN-THEME-001 Stage 1 Package-Boundary Correction | Treatment-aware Theme Definition factory moved into `@eaos/ui`; `@eaos/design-tokens` no longer imports internal UI treatment modules | Accepted — 4 December 2026 | `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-PACKAGE-BOUNDARY-REVIEW.md`. Cursor-reported verification: Studio typecheck passed; 27 test files and 218 tests passed; Studio build passed. Not independently verified by this record. Separate from Stage 1 acceptance |
| EAOS-ADMIN-THEME-002 | One Admin runtime theme resolution path: Settings selects Theme Mode and an Admin Theme; the shell ThemeProvider applies that profile | Accepted — 5 December 2026 | `docs/governance/reports/EAOS-ADMIN-THEME-002-RUNTIME-UNIFICATION-REPORT.md` |
| EAOS-ADMIN-THEME-002A | Theme Designer page consumes the Admin runtime theme and typography scale; draft preview stays isolated | Accepted — 5 December 2026 | `docs/governance/reports/EAOS-ADMIN-THEME-002A-RUNTIME-INTEGRATION-REPORT.md` |
| EAOS-ADMIN-THEME-002B | Compact 36/64 Theme Designer workbench, five brand families, status colors, and Settings-driven draft preview | Accepted — 5 December 2026. R1 corrections are recorded separately and are also accepted | `docs/governance/reports/EAOS-ADMIN-THEME-002B-WORKBENCH-REPORT.md` |
| EAOS-ADMIN-THEME-002B-R1 | Remove the Theme Designer prototype section, set default status colors, lock shade generation, and document session deletion safeguards | Accepted — 5 December 2026 | `docs/governance/reports/EAOS-ADMIN-THEME-002B-R1-CORRECTION-REPORT.md` |
| EAOS-ADMIN-THEME-003 | Admin typography role consumption across the shell, shared controls, and Admin pages | Accepted — 5 December 2026 | `docs/governance/reports/EAOS-ADMIN-THEME-003-TYPOGRAPHY-COMPLIANCE-REPORT.md` |
| EAOS-ADMIN-THEME-004 | Persistent Admin Theme Catalogue, versioning, validation, publish, archive, and Settings selection | Implemented. Consolidated by EAOS-ADMIN-THEME-005. Not separately accepted | `docs/governance/reports/EAOS-ADMIN-THEME-004-IMPLEMENTATION-REPORT.md` |
| EAOS-ADMIN-THEME-005 | Archive reactivation, contrast diagnostics, and Admin Theme closure | Implementation Complete — Pending Owner Review. Not accepted | `docs/governance/reports/EAOS-ADMIN-THEME-005-IMPLEMENTATION-REPORT.md` |
