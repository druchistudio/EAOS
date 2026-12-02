# EAOS-DEV-003A — Scope Amendment

**Record ID:** EAOS-DEV-003A-SCOPE-AMENDMENT-20261202-001
**Version:** 0.1
**Date:** 2 December 2026
**Parent:** EAOS-DEV-003 — DruChi Elements
**Increment:** EAOS-DEV-003A — Public API and adapter boundary
**Decision authority:** Product Owner
**Status:** SCOPE AMENDED. Later owner acceptance, 2 December 2026: CLOSED — OWNER ACCEPTED (AMENDED SCOPE). See section 6.

This record narrows the DEV-003A acceptance boundary. It does not accept the implementation. It does not close parent DEV-003.

## 1. Owner decision

The owner explicitly approved Option 1 from `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`.

**Decision:** Narrow DEV-003A to the native Button public API boundary, using the existing implementation and evidence.

The original parent scope in `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md` section 2 and `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md` remains the historical scope. This amendment does not delete it.

There is no standalone DEV-003A specification file. The increment plan and parent specification are the scope sources.

## 2. Accepted scope

The narrowed acceptance boundary is:

- `@eaos/ui` is the single public package entry point.
- `Button` and `ButtonProps` are the public Button API.
- The underlying element contract is a native HTML `<button>`.
- Variants are `default`, `secondary`, `outline`, and `ghost`.
- Consumers are not required to import Radix or shadcn types.
- DruChi Studio is the only currently verified consumer.
- The existing Button boundary tests and the fresh verification in the parent reconciliation review are the evidence for this boundary.

## 3. Deferred scope

The owner defers these original requirements. They are excluded from the narrowed A acceptance boundary and are not withdrawn from the historical record:

1. Internal shadcn/Radix adapter implementation.
2. Approval and implementation of the original adapter requirements in DTS-177 and DTS-178, to the extent they apply to that deferred adapter.
3. SMP consumer compilation.
4. Tenant application consumer compilation.
5. Any claim of three-consumer compatibility.

DTS-177 v0.1 and DTS-178 v0.1 remain drafts. This amendment does not approve them.

## 4. Known evidence limitations

- The fresh review command passed 11 tests across 2 files. The historical A-2 result of 22 tests was not re-run.
- Current Button uses minimum heights and a font variable. Historical fixed-height visual evidence is not current visual acceptance.
- Studio is the only verified consumer.
- SMP and tenant compilation remain unverified because they are deferred.
- Later increments edited the same Button, package entry, and preview files. The checkout is not an untouched A snapshot.
- The implementation remains uncommitted.

## 5. Effect

This decision prepares the narrowed scope for a later owner acceptance decision. It is not that acceptance. Parent DEV-003 stays open.

## 6. Later owner acceptance — 2 December 2026

Sections 1 through 5 record the scope amendment and remain unchanged. This section does not rewrite them.

On 2 December 2026 the owner accepted DEV-003A against the narrowed scope in section 2. Decision: ACCEPT. Status: CLOSED — OWNER ACCEPTED (AMENDED SCOPE).

Owner comments: “Accept DEV-003A against the approved narrowed scope amendment. Retain all deferred requirements as outstanding; do not close the DEV-003 parent yet.”

The deferred requirements in section 3 remain outstanding. DTS-177 and DTS-178 remain unapproved drafts. Parent DEV-003 remains in progress and open.

Acceptance record: `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`, section 12. Closeout: `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`.
