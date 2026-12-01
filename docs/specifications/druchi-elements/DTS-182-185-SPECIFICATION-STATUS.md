# DTS-182–185 Specification Status and Required Closure

**Date:** 1 December 2026  
**Parent:** EAOS-DEV-003 v0.3  
**Status:** Specification gaps identified; implementation blocked for D/E/F until detailed DTS approval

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
