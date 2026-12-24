# DruChi Elements — Stage 2.11 Owner Decision Record

**Document ID:** EAOS-DRUCHI-ELEMENTS-OWNER-DECISION-002  
**Version:** 1.0  
**Status:** Approved by Owner  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Decision basis:** Stage 2.11 Element Catalogue Contract and Integration Design

## 1. Owner decisions

The Owner approved all five recommendations:

| Decision | Approved option | Decision |
|---|---|---|
| OR-11.1 — Catalogue persistence and lifecycle | Option A — Extend existing Admin Experience catalogue infrastructure with a distinct Element asset type and Element-specific typed contract/validator | **Approved** |
| OR-11.2 — Authorization | Option A — Role separation with controlled publishing | **Approved** |
| OR-11.3 — Property schema and export binding | Option A — Restricted JSON Schema subset and static public export allowlist | **Approved** |
| OR-11.4 — Website composition | Option A — Elements inside Blocks, Blocks inside Sections | **Approved** |
| OR-11.5 — Version retirement | Option A — Block retirement while published website revisions reference the version | **Approved** |

## 2. Binding implementation direction

### 2.1 Catalogue infrastructure

- Extend the existing Admin Experience catalogue infrastructure with a distinct Element asset type.
- Reuse the established SaaSManagementDB persistence, immutable versioning, validation, ETag/concurrency, audit and lifecycle patterns.
- Element gets a dedicated typed document contract and validator.
- Preserve existing Template, Theme and VisualTreatment document contracts and behavior.
- Do not create a parallel catalogue store or database.

### 2.2 Authorization

Use the existing trusted SMP identity and granular Admin Experience-style permissions.

Required role capabilities:
- Consumer: read published Elements.
- Author: create/edit drafts and submit for review.
- Reviewer: review and validate.
- Publisher: publish validated versions and perform separately granted deprecation/retirement.
- Administrator: manage approved catalogue policy and operations.
- Auditor: read audit records.

Production publication must enforce separation of duties: an author cannot publish their own submission. Exact SMP role-claim mapping must be verified from the actual configured production identity/role source before assigning roles. This approval does not imply that every SMP ADMIN or USER receives a new permission.

### 2.3 Element contract

- Use the restricted JSON Schema profile documented in Stage 2.11.
- Use exact, source-owned export identifiers mapped by a static allowlist to approved `@eaos/ui` root exports.
- Reject arbitrary module paths, dynamic imports, executable expressions, scripts, HTML/CSS injection, arbitrary SVG, event handlers and unsupported schema keywords.
- Property adapters remain source-owned and validate/select props before rendering.

### 2.4 Website composition

The approved conceptual composition is:

`Website → Page → Section → Block → Element instance`

- Section owns a content/layout region.
- Block is a reusable composition unit within a Section.
- Element is an atomic component instance within a Block.
- Templates compose page/section/block structures.
- Visual Treatments and interaction presets remain separately governed references.

The currently inspected repository has `WebsiteSection` and `SectionComposition`, but no verified first-class Block domain/persistence model. Implementation must introduce or identify the Block contract in a separately reviewed additive design; it must not silently treat existing Section content JSON as a fully implemented Block model.

### 2.5 Retirement policy

- Deprecated versions cannot be selected for new compositions by default.
- Existing published references remain resolvable.
- Retirement is blocked while any supported published website revision references the version.
- Migrate references through an explicit website content revision and publication workflow.
- Do not silently replace a pinned version with latest.
- Any emergency exception requires a separate Owner-approved policy and migration/fallback plan; no general time-based forced retirement is authorized.

## 3. Scope of this approval

These decisions approve the architectural direction and bind subsequent design and implementation planning. They do not by themselves authorize source-code changes beyond the specific implementation authorization already given for Batch A, which was paused at A-01. The present work is Stage 2.12 source discovery and design refinement only.

Before database/API/runtime implementation, the next implementation authorization must identify the exact stage/task range and retain the stop gates.

## 4. Required next work

Proceed with Stage 2.12 final source discovery:
- Verify published website request/runtime entry point and whether a public renderer exists.
- Verify revision snapshot content capture and publication pointer behavior.
- Verify existing section composition payloads and migration-safe extension points.
- Verify Block model absence/presence and determine additive composition contract.
- Map exact tests and project ownership.
- Preserve explicit unresolved gates where no implementation exists.

**Owner approval:** OR-11.1 through OR-11.5 — all Option A approved.
