# DruChi Studio Visual Catalogue Integration — Locked Architecture & Implementation Plan

**Status:** OWNER APPROVED — LOCKED  
**Applies to:** EAOS / DruChi Studio  
**Implementation branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Decision:** SMP owns catalogue contracts and lifecycle; DruChi Studio is the visual authoring and consumption workspace.  
**Change control:** Any deviation from this document requires explicit owner approval before implementation.

## 1. Purpose

Establish one governed catalogue for reusable visual assets while keeping the Web Studio focused on visual creation and composition. Prevent duplicate catalogue records, parallel contracts, and divergent lifecycle logic.

## 2. Product and responsibility boundaries

### 2.1 SaaS Management Platform (SMP) Admin

SMP Admin remains the authoritative governance and catalogue-management surface. Existing SMP contracts, APIs, screens, permissions, and lifecycle workflows remain here.

SMP owns:
- Catalogue asset identity and canonical metadata.
- Asset types, keys, ownership, scope, compatibility, and references.
- Draft creation and version management.
- Validation, submission, approval/publication lifecycle, deprecation, and retirement.
- Immutable version/document retrieval.
- Permission enforcement, audit history, and dependency/reference governance.

Do not relocate SMP contract-management screens into Web Studio.

### 2.2 DruChi Studio

Web Studio contains only:
1. **Visual Libraries** — Elements, Blocks, Sections, Page Templates, and Website Templates.
2. **Visual Builders** — Block Builder, Section Builder, Page Template Builder, and Website Template Builder (plus the existing Elements authoring experience where applicable).

Studio is a visual workspace, not a second catalogue-management system. Do not add contract-management navigation entries, lifecycle administration screens, or a Studio-owned catalogue store.

## 3. Single source of truth and integration rule

The existing SMP catalogue contracts and APIs are the only source of truth for reusable catalogue assets.

- Visual Builders create and edit reusable assets by calling the existing SMP APIs/contracts.
- Visual Libraries read the same SMP APIs/contracts to list and inspect catalogue assets.
- SMP remains authoritative for identity, validation, versions, permissions, lifecycle, and publication.
- Studio may maintain transient UI state and presentation-specific view models, but must not persist duplicate catalogue records or create parallel asset contracts/storage.
- Do not introduce a Studio-specific catalogue database, duplicate asset tables, alternate lifecycle state machine, or shadow API.
- If an API capability appears missing, first audit the existing SMP contract/service/API. Propose the smallest compatible extension to the existing SMP contract only if demonstrably required; do not create a parallel contract system.

## 4. Authoring workflow

For each reusable asset type — Block, Section, Page Template, and Website Template:

1. An authorized EAOS Employee opens the corresponding Studio Visual Builder.
2. The builder composes the asset using existing governed assets and supported composition contracts.
3. The builder captures the asset document and required metadata.
4. On save, Studio calls the existing SMP catalogue API to create or update a draft asset/version.
5. SMP validates the submitted document and its references using the existing validator and governance rules.
6. The asset follows the existing SMP lifecycle. Only assets/versions made available under SMP publication and authorization rules appear as reusable published catalogue items.
7. Studio displays the authoritative result/status returned by SMP; Studio does not independently decide publication or lifecycle state.

The same principle applies to Elements through their existing catalogue arrangement; do not redesign or duplicate that arrangement as part of this work.

## 5. Visual Library read workflow

1. Studio requests the relevant asset type and permitted scope from SMP catalogue APIs.
2. SMP returns authorized catalogue records, versions, lifecycle metadata, and document/preview data supported by its existing contracts.
3. Studio renders visual library cards from those authoritative records and documents.
4. Cards should support, where returned by the contract and allowed by permissions:
   - Meaningful visual preview of the actual asset/composition.
   - Industry/category filtering and search.
   - Draft versus published distinction and version information.
   - Composition/dependency inspection.
   - Preview and reuse/select actions.
5. Selecting an asset must retain its exact immutable version reference where composition contracts require it.
6. Studio must not create or cache a second authoritative catalogue. Any client cache is disposable and must be refreshed from SMP.

## 6. Composition and version integrity

- Preserve the existing SMP asset types and exact composition contracts for Blocks, Sections, Page Templates, and Website Templates.
- Composition references must pin exact immutable version IDs wherever required by the validator.
- Do not silently substitute a newer version for an explicitly selected version.
- Continue to enforce dependency validation, authorization, publication scope, and retirement/reference safety in SMP.
- Studio must surface validation errors from SMP in a usable authoring context without reimplementing governance rules locally.

## 7. Implementation work packages

### WP-1 — SMP contract and API audit
- Inventory existing SMP asset types, request/response contracts, endpoints, permissions, scopes, lifecycle transitions, validators, immutable document retrieval, and composition-reference rules.
- Verify what list endpoints return for latest published and open draft assets, including whether documents are included or require a separate fetch.
- Compare backend support with frontend API types and current Studio/SMP call sites.
- Identify type mismatches and missing capabilities.
- Prefer a Studio-product-local adapter/view model when sufficient. Do not modify protected shared UI kits or shared infrastructure merely to avoid a local adapter.
- If a change to a protected shared contract/UI kit is unavoidable, stop and request owner approval before making it.

### WP-2 — Studio catalogue read integration
- Connect each Visual Library to the existing SMP catalogue read APIs.
- Remove or avoid local/mock/duplicate catalogue sources for these assets.
- Implement loading, empty, error, permission, and pagination states as supported by the API.
- Render real catalogue metadata and available document-backed previews.

### WP-3 — Visual Builder save integration
- Connect Block, Section, Page Template, and Website Template builders to existing SMP draft-create/update/version APIs.
- Preserve the SMP asset key, type, metadata, references, and document contract.
- Make save outcomes and validation errors explicit to the user.
- Do not persist a parallel Studio asset record.

### WP-4 — Validation and publication integration
- Submit and validate through existing SMP workflows.
- Display authoritative lifecycle status and validation results.
- Keep publication, deprecation, and retirement governance in SMP Admin.
- Do not add contract-management screens to the Studio sidebar.

### WP-5 — Visual Library completeness
- Ensure all five libraries (Elements, Blocks, Sections, Page Templates, Website Templates) consume their designated authoritative catalogue source.
- Add meaningful document-derived previews and composition details.
- Preserve industry-wise variants and applicable permissions.
- Distinguish draft assets from reusable published assets.

### WP-6 — Version-aware composition
- Ensure builders and selection flows preserve exact version references.
- Show selected version and dependency information.
- Surface invalid, unavailable, or retired references based on SMP responses.
- Do not introduce local lifecycle or dependency governance.

### WP-7 — End-to-end verification
- Verify employee authoring → SMP draft persistence → SMP validation/lifecycle → Studio library read → asset selection → exact-version composition.
- Verify permissions and scope boundaries.
- Verify no duplicate Studio catalogue persistence or contract-management navigation.
- Run relevant unit, integration, accessibility, browser, and CI checks available in the repository.
- Report exact commit and CI evidence; do not claim deployment unless separately verified.

## 8. Non-negotiable scope constraints

- SMP contracts and contract-management screens stay in SMP Admin.
- Web Studio sidebar/workspace contains only Visual Libraries and Visual Builders for this capability; no contract-management entries/screens.
- SMP is the single source of truth for reusable catalogue assets.
- No Studio-owned duplicate catalogue, parallel contracts, shadow APIs, or lifecycle state machine.
- Do not modify EAOS Core architecture, module/plugin boundaries, tenant provisioning, shared engines, Admin Shell, or completed core UI kits.
- Implement within DruChi Studio product-specific code and consume established EAOS/SMP capabilities through their existing contracts.
- If a protected dependency must change, stop and request explicit approval.
- Continue on the existing implementation branch; do not create a new branch unless instructed.
- Preserve Tailwind CSS v4 utility prefix syntax `tw:` and the approved semantic typography system.
- Do not regress the approved DruChi Elements Library presentation baseline.

## 9. Acceptance criteria

1. SMP Admin remains the only contract/catalogue governance surface.
2. Web Studio exposes Visual Libraries and Visual Builders only for these capabilities.
3. A newly authored Block, Section, Page Template, or Website Template is persisted as an SMP catalogue draft through the existing SMP API.
4. Visual Libraries read the same SMP catalogue records and documents; no duplicate authoritative Studio records exist.
5. SMP owns validation, permissions, versions, publication, deprecation, and retirement.
6. Composition preserves exact immutable version references.
7. Industry variants and supported visual previews are represented from authoritative catalogue data.
8. No protected EAOS architecture, shared engine, Admin Shell, or completed core UI kit is modified without separate approval.
9. End-to-end tests and CI demonstrate the integrated workflow.

## 10. Execution order and decision rule

Execute WP-1 first. Do not begin broad UI or builder rewrites before the audit confirms the exact existing API contracts and identifies the smallest implementation path. After WP-1, implement the remaining work packages in order, updating this document's progress section without weakening the locked architecture.

**When implementation convenience conflicts with this document, this document wins.**

## 11. Progress log

- **2026-12-27:** Owner approved and locked this architecture and work-package plan. Repository persistence and WP-1 audit initiated.
