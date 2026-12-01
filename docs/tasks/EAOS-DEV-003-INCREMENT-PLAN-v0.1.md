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
