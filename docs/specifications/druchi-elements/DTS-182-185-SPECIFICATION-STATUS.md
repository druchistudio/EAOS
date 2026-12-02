# DTS-182–185 Specification Status and Required Closure

**Date:** 1 December 2026  
**Parent:** EAOS-DEV-003 v0.3  
**Status:** DTS-182 and DTS-183 are approved and DEV-003D is closed — owner accepted. DTS-184 and DTS-185 remain unwritten and are not approved. Further detailed approval before E/F implementation is waived by `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md`. Sections 1 through 6 retain the earlier record. See section 7.

## 1. Evidence inspected

The EAOS Master Plan v1.5 Batch I lists:
- DTS-182 — DruChi Elements `DataTable` API.
- DTS-183 — Advanced DataTable behavior.
- DTS-184 — DataTable virtualization.
- DTS-185 — Forms and validation components.

The inspected DEV-003 v0.1 package contains detailed draft documents for DTS-177, 178, 179, 180, 181 and 186, but not DTS-182–185. The v0.2 DEV-003 package did not add detailed DTS-182–185 documents. The inspected approval register records DTS-109 as an owner-approved technology direction with detailed specification pending.

This document records the gap; it does not invent or replace the missing detailed specifications.

## 2. DTS-109 direction that governs DataTable specification

The owner-approved DTS-109 direction establishes:
- TanStack Table as the initial headless table engine inside DruChi Elements.
- shadcn/ui as the initial presentation foundation.
- DruChi Elements owns and exports the developer-facing `DataTable` API and public types.
- Consumer applications use DruChi Elements `DataTable`; they do not build directly against TanStack Table or shadcn/ui.
- TanStack-specific types remain behind the DruChi Elements boundary.
- TanStack Virtual may be evaluated based on measured performance needs.
- Server-side query, pagination, filtering, sorting, selection, accessibility and authorization contracts require detailed specification.
- Unbounded datasets must not be loaded into the browser by default.

## 3. Required content before approval

### DTS-182 — DruChi Elements DataTable API
The detailed specification author must define the public component/API contract, typed columns and row model boundary, controlled/uncontrolled state semantics, public callbacks, consumer configuration, defaults, empty/loading/error states, accessibility, theme/token requirements, compatibility/versioning, and the boundary around internal TanStack types. Exact API choices remain open until owner review.

### DTS-183 — Advanced DataTable behavior
The detailed specification author must define the advanced behavior that the public API supports, including sorting, filtering, pagination, selection, column visibility/order/resizing if approved, server-side operation contracts, bounded data loading, state ownership, error/loading behavior, accessibility and interaction requirements. Do not assume every possible table feature is required.

### DTS-184 — DataTable virtualization
The detailed specification author must define the performance problem and benchmark method first, dataset/row/column scenarios, measurable thresholds, non-virtualized baseline, supported virtualization modes, accessibility/keyboard implications, interaction behavior, fallback behavior and dependency decision. TanStack Virtual remains optional; do not add it without measured justification and owner approval.

### DTS-185 — Forms and validation components
The detailed specification author must define the DruChi Elements field/control API, typed values, field state, validation integration and adapter boundary, synchronous/asynchronous validation responsibilities if in scope, error/help messaging, accessibility, form layout primitives, theme/token requirements, and the boundary between shared UI validation presentation and application-owned business/server validation. Do not place business rules or authorization in DruChi Elements.

## 4. Gate

- DEV-003D cannot begin implementation until DTS-182 and DTS-183 are complete and owner-approved.
- DEV-003E cannot begin implementation until DTS-184 is complete and owner-approved, DEV-003D is accepted, and benchmark evidence supports virtualization.
- DEV-003F cannot begin implementation until DTS-185 is complete and owner-approved and the A/B/C foundation gates are met.

## 5. Update after DEV-003D preparation — 1 December 2026

Sections 1 through 4 record the gap found before this preparation. They are not rewritten.

DTS-182 v0.1 and DTS-183 v0.1 now exist as drafts:

- `docs/specifications/druchi-elements/DTS-182-druchi-elements-datatable-api.md`
- `docs/specifications/druchi-elements/DTS-183-advanced-datatable-behavior.md`

The filenames are the Master Plan v1.5 Batch I names. Both files are waiting for owner approval. Their existence does not authorize implementation.

DTS-184 and DTS-185 are still absent. DEV-003E and DEV-003F are not started.

Approval and implementation authorization are recorded only in `docs/governance/DEV-003D-OWNER-APPROVAL-REGISTER-v0.1.md`. Every item in that register is pending.

## 6. Update after DEV-003D acceptance — 1 December 2026

Section 5 records the preparation state. It is not rewritten.

DTS-182 and DTS-183 were approved on 1 December 2026 and are the accepted DataTable contract for the closed DEV-003D increment. D-APP-10 is approved. DTS-184 and DTS-185 are still absent. DEV-003E and DEV-003F are not authorized.

## 7. Update after the E/F authorization — 1 December 2026

Section 6 records the DEV-003D closeout. It is not rewritten.

DTS-184 and DTS-185 are still unwritten and are not approved. Owner record `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md` waives further detailed approval of those two specifications, and further exact-manifest approval, before DEV-003E and DEV-003F implementation. The waiver is not an approval of either document. It does not apply to any other increment. DEV-003E still requires measurements that justify virtualization. DEV-003F is authorized to proceed. Neither implementation has started.
