# EAOS-DEV-003 Owner Approval Register

**Register version:** 0.1  
**Decision date:** 1 December 2026  
**Parent specification:** `EAOS-DEV-003-SPECIFICATION-v0.3.md`  
**Baseline:** `EAOS-BASELINE-2026-12-01-POST-DEV002`  
**Working branch:** `feature/EAOS-DEV-003`

## 1. Owner decision recorded

The owner explicitly instructed on 1 December 2026:

> “Now approve DEV-003A through DEV-003F and give me final document files to save in repository so that we can start DEV-003.”

**Recorded decision:** Approved the scope and roadmap of all six child increments DEV-003A through DEV-003F as described in the v0.3 parent specification and increment plan.

This approval is limited to the defined scopes and governance sequence. It does not waive per-increment DTS approval, repository inspection, exact manifest approval, verification planning or explicit implementation authorization.

## 2. Approval matrix

| ID | Increment | Owner scope decision | Implementation readiness |
|---|---|---|---|
| DEV-003A | Public API and adapter boundary | Approved | Pending DTS approval, repository inventory and exact manifest |
| DEV-003B | Tokens and Admin/CMS theme contexts | Approved | Pending A acceptance, DTS approval, inventory and exact manifest |
| DEV-003C | Typography, accessibility and compatibility | Approved | Pending A/B acceptance, DTS approval, inventory and exact manifest |
| DEV-003D | DataTable API and advanced behavior | Approved | Blocked pending complete DTS-182/183 approval and A/B/C gates |
| DEV-003E | DataTable virtualization | Approved | Blocked pending D, complete DTS-184 approval and performance evidence |
| DEV-003F | Forms and validation | Approved | Blocked pending complete DTS-185 approval and A/B/C gates |

## 3. Detailed specification status

| DTS | Title / area | Source status in inspected materials | Required action |
|---|---|---|---|
| DTS-177 | DruChi Elements public component API | Draft v0.1 carried forward | Owner review/approval before A |
| DTS-178 | shadcn/ui and Radix adapter strategy | Draft v0.1 carried forward | Owner review/approval before A |
| DTS-179 | Design tokens and theme engine | Draft v0.1 carried forward | Owner review/approval before B |
| DTS-180 | Admin and CMS theme isolation | Draft v0.1 carried forward | Owner review/approval before B |
| DTS-181 | Typography and accessibility scale | Draft v0.1 carried forward | Owner review/approval before C |
| DTS-182 | DruChi Elements DataTable API | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before D |
| DTS-183 | Advanced DataTable behavior | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before D |
| DTS-184 | DataTable virtualization | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before E |
| DTS-185 | Forms and validation components | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before F |
| DTS-186 | Component accessibility and compatibility | Draft v0.1 carried forward | Owner review/approval before C |

DTS-109 remains an approved technology direction, not a substitute for the detailed DTS-182/183/184 contracts. It establishes TanStack Table as the initial internal headless engine, DruChi Elements ownership of the public DataTable API, internalization of TanStack-specific types, and optional TanStack Virtual subject to measured need.

## 4. Repository and implementation gates

- Baseline tag and verified Git bundle were confirmed by the owner on 1 December 2026.
- Active feature branch: `feature/EAOS-DEV-003`.
- Owner reported clean working tree and matching HEAD/baseline hashes.
- The baseline is a recovery reference; it does not prove a database backup.
- Exact source file manifests have not been inspected or approved.
- No source-code implementation is authorized by this register alone.
- The first next action is the read-only DEV-003A repository inventory.
- Following inventory, the owner reviews and approves the exact DEV-003A manifest and verification commands before implementation.

## 5. Web Studio boundary

Web Studio WS-DEC-001–018 remain owner-approved as recorded in the Web Studio approval register, subject to the WS-DEC-002 qualification. DEV-003 supplies atomic DruChi Elements component contracts only. The Block/Section/Page creation and grouping investigation remains a Web Studio specification responsibility and is not silently included in DEV-003.

## 6. Closeout note — 1 December 2026

The readiness column in section 2 is the status at scope approval. DEV-003B has since been implemented and owner-accepted. DEV-003C is closed — owner accepted 2026-12-01, including C-APP-06 and all seven visual checks. That acceptance satisfies the C dependency for later increments. DEV-003D is the next eligible increment and is not authorized. D still requires approved DTS-182 and DTS-183, a repository inspection, an exact implementation manifest, and explicit owner authorization. E and F remain blocked on their existing gates.

## 7. Change control

Any change to approved increment scope, dependencies, public contracts, package boundaries, dependencies, repository structure, database/persistence behavior or Web Studio ownership requires a separate owner decision. Cursor recommendations are proposals until explicitly approved.

## 8. DEV-003D preparation — 1 December 2026

Section 2 remains the readiness recorded at scope approval. Section 3 remains the specification-status table from that same record, including the sentence that a complete DTS-182 or DTS-183 file had not been found. Section 6 remains the DEV-003C closeout. This section does not rewrite those earlier sections. The drafts listed below are the current DTS-182 and DTS-183 texts.

DEV-003A source is present and was the dependency for accepted B. This preparation does not open a new A decision. DEV-003B is owner accepted. DEV-003C is closed — owner accepted 2026-12-01.

DEV-003D specification and repository inspection are prepared:

- `docs/specifications/druchi-elements/DTS-182-druchi-elements-datatable-api.md`
- `docs/specifications/druchi-elements/DTS-183-advanced-datatable-behavior.md`
- `docs/tasks/EAOS-DEV-003D-SPECIFICATION-v0.1.md`
- `docs/tasks/EAOS-DEV-003D-IMPLEMENTATION-PLAN-v0.1.md`
- `docs/governance/reports/EAOS-DEV-003D-REPOSITORY-INSPECTION.md`
- `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`

Those drafts were pending when section 8 was written. On 1 December 2026 the owner approved them, including the corrections in DTS-182 §20 and DTS-183 §20, and authorized implementation of D-1 through D-8. The later closeout is in section 9. DEV-003E and DEV-003F are not started. DTS-184 and DTS-185 remain unwritten. Virtualization is not authorized.

## 9. DEV-003D closeout — 1 December 2026

Section 6 remains the note written when D was the next unauthorized increment. Section 8 remains the preparation and authorization record. This section does not rewrite them.

Owner decision: ACCEPT. Status: CLOSED — OWNER ACCEPTED. D-APP-10 is approved. D-1 through D-8 are accepted. The decision is recorded in `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`. The eight implementation reports are preserved. No source change, commit, or push was made for this closeout. The later E/F authorization is in section 10.

## 10. DEV-003E and DEV-003F authorization — 1 December 2026

Section 9 remains the DEV-003D closeout. This section does not rewrite it.

Owner record `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md` authorizes DEV-003F implementation and evidence-driven DEV-003E implementation. The approved sequence is F, then E. Further DTS-184, DTS-185, and exact-manifest approval are waived for these two increments only. The evidence requirement for virtualization is not waived. Implementation has not started.

## 11. DEV-003A scope amendment — 2 December 2026

Section 2 remains the scope-approval matrix. Section 3 remains the DTS status recorded at that approval. This section does not rewrite them.

The owner approved Option 1 from `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`. The amendment is `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`.

DEV-003A acceptance, when later considered, is limited to the native Button public API boundary. The internal shadcn/Radix adapter, the adapter portions of draft DTS-177 and DTS-178, SMP compilation, tenant compilation, and three-consumer compatibility are deferred. They remain in the historical scope.

This decision does not accept DEV-003A. It does not close parent DEV-003. DTS-177 and DTS-178 remain unapproved drafts.

## 12. DEV-003A owner acceptance — 2 December 2026

Section 2 remains the original scope-approval matrix. Section 11 remains the scope amendment. This section does not rewrite them.

**Decision:** ACCEPT.

**Decision authority:** Product Owner.

**Decision date:** 2 December 2026.

**Accepted scope:** the amended DEV-003A scope in `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`.

**Owner comments:**

> Accept DEV-003A against the approved narrowed scope amendment. Retain all deferred requirements as outstanding; do not close the DEV-003 parent yet.

**Status:** CLOSED — OWNER ACCEPTED (AMENDED SCOPE).

The accepted boundary is:

1. `@eaos/ui` exposes a single public entry point.
2. Public `Button` and `ButtonProps` exports are available.
3. Button uses native HTML `<button>` semantics.
4. Supported variants are `default`, `secondary`, `outline`, and `ghost`.
5. Consumers do not need to import Radix or shadcn types to use the public Button API.
6. DruChi Studio is the verified consumer.

Evidence basis: `docs/governance/reports/EAOS-DEV-003A-SCOPE-AMENDMENT-REPORT.md` and `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`. Closeout: `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`.

The following requirements remain deferred, not implemented, and not accepted:

1. Internal shadcn/Radix adapter implementation.
2. Approval and implementation of adapter-related portions of DTS-177 and DTS-178.
3. SMP compilation against `@eaos/ui`.
4. Tenant application compilation against `@eaos/ui`.
5. Three-consumer compatibility verification.

DTS-177 and DTS-178 remain unapproved drafts. This acceptance does not approve them.

Parent DEV-003 remains in progress and open. This acceptance does not close it. Parent reconciliation and a separate owner decision are still required.
