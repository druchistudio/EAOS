# EAOS-DEV-003A–F — Approved Increment Plan

**Version:** 0.1  
**Date:** 1 December 2026  
**Approval basis:** Owner instruction in the EAOS project conversation on 1 December 2026  
**Status:** Six increment scopes approved; no source-code implementation manifest approved yet

## 1. Approval interpretation

The owner has explicitly instructed: “Now approve DEV-003A through DEV-003F.” This record treats that instruction as approval of the six child-increment scopes and the parent roadmap described below.

This is not blanket authorization to start all six implementations. Each increment retains its own readiness gate, exact manifest, DTS approval requirements, verification plan and implementation authorization. The parent DEV-003 item is not a source-code change authorization.

## 2. Approved increments

### DEV-003A — Public API and adapter boundary

**DTS:** 177, 178  
**Scope approved:** Establish the DruChi Elements public package boundary, explicit exports, EAOS-owned public types, a small repository-selected component slice, internal shadcn/ui/Radix adapter boundary and import-boundary tests.

**Acceptance evidence:**
- Consumer fixture imports only from DruChi Elements.
- Consumer fixture does not require shadcn/ui or Radix types.
- Internal foundation imports are confined to the approved adapter boundary.
- Existing consumers and tests remain compatible.

**Not included:** Full component catalogue, new Web Studio registry, application business components or broad refactoring.

**Readiness gate:** Actual repository inventory, component slice decision, approval of DTS-177/178, exact manifest (normally 3–5 changed files), and exact existing test/typecheck commands.

### DEV-003B — Tokens and Admin/CMS theme contexts

**DTS:** 179, 180  
**Scope approved:** Versioned token contract, token resolution/validation and independent Admin/CMS theme context integration for the approved DruChi Elements component slice.

**Acceptance evidence:**
- Required and optional token behavior is explicit.
- Admin and CMS contexts resolve independently.
- Tests demonstrate no cross-context mutation/leakage.
- Existing Theme Designer persistence/API remains untouched.

**Readiness gate:** DEV-003A public boundary accepted; repository theme/token inventory; approval of DTS-179/180; exact manifest and commands.

### DEV-003C — Typography, accessibility and compatibility

**DTS:** 181, 186; Web Studio compatibility matrix  
**Scope approved:** Eight typography options and multipliers, keyboard/focus/accessibility/responsive baseline, and descriptive compatibility metadata for selected components.

**Acceptance evidence:**
- `xxs=0.8`, `xs=0.9`, `sm=0.95`, `md=1.0`, `lg=1.1`, `xl=1.2`, `xxl=1.4`, `xxxl=1.6`.
- Admin/CMS scales remain independent.
- Layout geometry is not scaled by typography preference.
- Applicable accessibility, responsive and consumer-compatibility tests pass.

**Readiness gate:** A and B accepted; approval of DTS-181/186; exact manifest and commands.

### DEV-003D — DataTable API and advanced behavior

**DTS:** 182, 183; DTS-109 approved direction  
**Scope approved:** DruChi Elements-owned public `DataTable` API and advanced behavior, with TanStack Table internal and TanStack-specific types hidden from consumers.

**Acceptance evidence:** To be finalized in complete, owner-approved DTS-182 and DTS-183 before implementation. Required topics include public API/types, server-side sorting/filtering/pagination, selection, accessibility, bounded data loading and authorization boundary.

**Readiness gate:** Complete DTS-182/183 authored and owner-approved; A/B/C accepted; repository inventory and exact manifest.

### DEV-003E — DataTable virtualization

**DTS:** 184; DTS-109 approved direction  
**Scope approved:** Optional virtualization for the DruChi Elements DataTable only when measured performance evidence justifies it. TanStack Virtual remains behind the DruChi Elements API.

**Acceptance evidence:** Benchmark dataset, performance thresholds, non-virtualized baseline, virtualization trigger criteria, behavior and accessibility acceptance must be defined in owner-approved DTS-184.

**Readiness gate:** D accepted; complete DTS-184 owner-approved; benchmark evidence demonstrates need; exact manifest and commands. If evidence does not justify virtualization, record a no-implementation decision rather than adding a dependency.

### DEV-003F — Forms and validation

**DTS:** 185  
**Scope approved:** Reusable DruChi Elements form controls and validation integration within the shared UI boundary. Application-specific business validation, authorization and server persistence remain outside the component library.

**Acceptance evidence:** To be finalized in complete, owner-approved DTS-185 before implementation. It must cover field/control API, validation integration, error presentation, accessibility, typed values and boundary between shared presentation and application-owned business validation.

**Readiness gate:** Complete DTS-185 owner-approved; A/B/C accepted; repository inventory and exact manifest. F may be scheduled independently of D/E once A/B/C are accepted, subject to owner-approved sequencing.

## 3. Approved dependency plan

Default controlled sequence:

`003A → 003B → 003C → 003D → 003E → 003F`

Hard dependency graph:
- B requires A.
- C requires A and B.
- D requires A, B, C and approved DTS-182/183.
- E requires D, approved DTS-184 and performance evidence.
- F requires A, B, C and approved DTS-185; F does not inherently require D or E.

A different sequence requires documented repository evidence and owner approval.

## 4. Universal per-increment gate

Before code changes:
1. Applicable DTS approved.
2. Actual checkout inspected.
3. Existing code and consumers inventoried.
4. Exact create/modify/do-not-touch manifest approved.
5. Normally 3–5 changed files per atomic Cursor task; exceptions explicitly approved.
6. Existing verification commands recorded.
7. Acceptance criteria and evidence defined.
8. Owner explicitly authorizes that increment's implementation.

## 5. Status register

| Increment | Scope approval | Detailed DTS approval | Exact manifest | Implementation |
|---|---|---|---|---|
| 003A | Approved | Pending explicit approval of 177/178 | Pending inventory | Not authorized yet |
| 003B | Approved | Pending explicit approval of 179/180 | Pending inventory | Not authorized yet |
| 003C | Approved | Pending explicit approval of 181/186 | Pending inventory | Not authorized yet |
| 003D | Approved | DTS-182/183 not yet supplied as complete detailed specs | Pending inventory | Blocked |
| 003E | Approved | DTS-184 not yet supplied as complete detailed spec | Pending benchmark/inventory | Blocked |
| 003F | Approved | DTS-185 not yet supplied as complete detailed spec | Pending inventory | Blocked |

## 6. Owner review checkpoint

The owner requires visible, reviewable output. DEV-003A is the first candidate for implementation after its readiness gate. At the end of A, provide:
- actual running UI or component preview using existing approved repository tooling;
- screenshots or equivalent visual evidence;
- consumer fixture compile result;
- import-boundary test result;
- exact commands and outputs;
- changed-file manifest and handoff record.

Do not continue to B until the owner has reviewed the A output and explicitly authorizes the next increment.

## 7. Status after DEV-003B acceptance — 1 December 2026

Section 5 remains the status recorded when the six scopes were approved. This section records the later closeout. It does not rewrite section 5.

| Increment | Status on 1 December 2026 |
|---|---|
| 003A | Source is present on the branch and was the dependency for accepted B. This closeout does not open a new A decision. |
| 003B | **Complete — owner accepted 2026-12-01.** DTS-179 v0.1 and DTS-180 v0.1 accepted for that increment. No commit or push. |
| 003C | Implemented 2026-12-01. C-1 through C-5 are in the working tree. Owner visual acceptance remains open. DTS-181 and DTS-186 texts were confirmed for this slice and were not rewritten. |
| 003D | Unchanged. Blocked pending complete DTS-182/183 and accepted A/B/C. |
| 003E | Unchanged. Blocked pending D, DTS-184, and measured evidence. |
| 003F | Unchanged. Blocked pending DTS-185 and accepted A/B/C. |

## 8. Status after DEV-003C acceptance — 1 December 2026

Section 5 remains the status recorded when the six scopes were approved. Section 7 remains the status recorded after DEV-003B acceptance and the later DEV-003C implementation handoff. This section records the DEV-003C closeout. It does not rewrite sections 5 or 7.

| Increment | Status on 1 December 2026, after DEV-003C acceptance |
|---|---|
| 003A | Source is present on the branch and was the dependency for accepted B. This closeout does not open a new A decision. |
| 003B | **Complete — owner accepted 2026-12-01.** Unchanged by this closeout. |
| 003C | **Closed — owner accepted 2026-12-01.** C-1 through C-5 accepted. C-APP-06 accepted. All seven visual checks passed. The C dependency for later increments is satisfied. No commit or push. |
| 003D | Next eligible increment. Not authorized and not started. Accepted A, B, and C satisfy the predecessor dependency only. Readiness still requires approved DTS-182 and DTS-183, a repository inspection, an exact implementation manifest, and explicit owner implementation authorization. |
| 003E | Unchanged. Blocked pending accepted D, approved DTS-184, and measured evidence. |
| 003F | Predecessor A, B, and C status is recorded: B and C are owner accepted, and A remains the existing source dependency. F stays blocked pending approved DTS-185, repository inspection, an exact manifest, and explicit owner authorization. |

## 9. Status after DEV-003D preparation — 1 December 2026

Sections 5, 7, and 8 remain the records of scope approval, DEV-003B acceptance, and DEV-003C acceptance. This section does not rewrite them.

| Increment | Status on 1 December 2026, after DEV-003D preparation |
|---|---|
| 003A | Unchanged. Source is present on the branch and was the dependency for accepted B. This preparation does not open a new A decision. |
| 003B | **Complete — owner accepted 2026-12-01.** Unchanged. |
| 003C | **Closed — owner accepted 2026-12-01.** Unchanged. |
| 003D | Specification and repository inspection are prepared. DTS-182 v0.1 and DTS-183 v0.1 are drafts awaiting owner approval. The implementation plan and owner register are drafted. Every approval in that register is pending. **Implementation is not authorized and has not started.** |
| 003E | Not started. Blocked pending accepted D, approved DTS-184, and measured evidence. DTS-184 is not written. |
| 003F | Not started. Blocked pending approved DTS-185, repository inspection, an exact manifest, and explicit owner authorization. DTS-185 is not written. |

## 10. DEV-003D implementation authorization — 1 December 2026

Section 9 records preparation. This section records the later owner decision. It does not rewrite section 9.

The owner approved DTS-182, DTS-183, the DEV-003D specification, the implementation plan, and child tasks D-1 through D-8. The corrections in DTS-182 §20 and DTS-183 §20 are part of that approval. `@tanstack/react-table` is pinned at `9.3.1`.

DEV-003E and DEV-003F are not authorized. Virtualization is not part of this authorization.

## 11. Status after DEV-003D acceptance — 1 December 2026

Sections 5, 7, 8, 9, and 10 remain the records of scope approval, earlier closeouts, preparation, and implementation authorization. This section does not rewrite them.

| Increment | Status on 1 December 2026, after DEV-003D acceptance |
|---|---|
| 003A | Unchanged. Source is present. This closeout does not open a new A decision. |
| 003B | **Complete — owner accepted 2026-12-01.** Unchanged. |
| 003C | **Closed — owner accepted 2026-12-01.** Unchanged. |
| 003D | **Closed — owner accepted 2026-12-01.** D-APP-10 approved. D-1 through D-8 accepted. The eight implementation reports are preserved. No commit or push. |
| 003E | Not started and not authorized. Accepted D satisfies only the D predecessor. DTS-184 and measured performance evidence are still required. |
| 003F | Not started and not authorized. DTS-185, a repository inspection, an exact manifest, and explicit owner authorization are still required. |

## 12. DEV-003E and DEV-003F authorization — 1 December 2026

Section 11 remains the status after DEV-003D acceptance. This section does not rewrite it.

Owner record `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md` changes the next work order to DEV-003F, then DEV-003E. DTS-184 and DTS-185 are not written and are not approved.

| Increment | Status on 1 December 2026, after the E/F authorization |
|---|---|
| 003A | Unchanged. Source is present. This record does not open a new A decision. |
| 003B | **Complete — owner accepted 2026-12-01.** Unchanged. |
| 003C | **Closed — owner accepted 2026-12-01.** Unchanged. |
| 003D | **Closed — owner accepted 2026-12-01.** Unchanged. It satisfies the D predecessor for E. |
| 003E | Authorized only if benchmark evidence justifies virtualization. Not started. Further DTS-184 and exact-manifest approval are waived. The evidence requirement is not waived. |
| 003F | Implementation authorized. Not started. Sequenced before E. Further DTS-185 and exact-manifest approval are waived. Adapter architecture and the listed coverage are approved. |

## 13. DEV-003A scope amendment — 2 December 2026

Sections 2 and 5 remain the original approved A scope and the status at scope approval. Sections 7 through 12 remain their later closeout and authorization records. This section does not rewrite them.

The owner approved Option 1 from `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`. Record: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`.

The narrowed A acceptance boundary is the native Button public API: `@eaos/ui` as the single entry, `Button` and `ButtonProps`, a native `<button>`, and variants `default`, `secondary`, `outline`, and `ghost`. DruChi Studio is the only verified consumer. Consumers are not required to import Radix or shadcn types.

Deferred, and not deleted from the historical scope: the internal shadcn/Radix adapter; approval and implementation of the adapter portions of draft DTS-177 and DTS-178; SMP compilation; tenant compilation; and any three-consumer compatibility claim.

This amendment does not accept DEV-003A and does not close parent DEV-003.

## 14. DEV-003A owner acceptance — 2 December 2026

Sections 2 and 5 remain the original approved A scope. Section 13 remains the scope amendment. This section does not rewrite them.

Owner decision: ACCEPT, 2 December 2026. Status: **CLOSED — OWNER ACCEPTED (AMENDED SCOPE).**

Acceptance reference: `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`, section 12. Governing scope: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`. Closeout: `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`.

The accepted boundary is the native Button public API recorded in section 13. The deferred adapter, DTS-177 and DTS-178 adapter approval, SMP compilation, tenant compilation, and three-consumer compatibility remain outstanding.

Parent DEV-003 remains in progress and open. This acceptance does not close it.
