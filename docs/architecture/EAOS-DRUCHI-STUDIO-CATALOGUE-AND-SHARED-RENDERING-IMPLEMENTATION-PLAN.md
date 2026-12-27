# EAOS / DruChi Studio Catalogue and Shared Rendering Implementation Plan

**Status:** Proposed — pending owner approval  
**Prepared:** 2026-12-27  
**Target branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Purpose:** Record the agreed implementation scope, architecture constraints, phases and acceptance criteria before source-code implementation begins.

## 1. Objective

Complete the EAOS Admin Experience asset catalogue and DruChi Studio Visual Libraries so that catalogue assets are governed and persisted by SMP, are presented through reusable visual-library UI, and are rendered consistently in Studio previews and published public websites.

This document is a planning and governance reference. It does not authorize implementation changes. Implementation begins only after explicit owner approval of this plan.

## 2. Non-negotiable architecture and scope constraints

1. **SMP remains the single source of truth** for Admin Experience catalogue assets, definitions, versions, publication state, dependencies and lifecycle.
2. **Existing backend API contracts and currently persisted backend asset data are locked.** Do not modify their contracts, semantics, or existing records as part of this work. Any unavoidable compatibility issue must be reported for separate approval before implementation.
3. Do not create parallel Studio-owned catalogue storage, duplicate APIs, or hard-coded catalogue records.
4. Reuse the existing EAOS composition and rendering engines. Do not introduce a second renderer for Visual Library previews or public websites.
5. **One rendering pipeline** must serve Visual Library Preview, Studio Builder Preview, Full Page Preview and published public-page rendering. Editing controls, selection outlines and inspector UI may be overlays, but must not replace or fork rendering logic.
6. Preserve exact immutable asset-version references, dependency validation, publication reservations and render-manifest governance already approved for EAOS.
7. Do not change EAOS Core architecture, plugin boundaries, tenant provisioning, shared engines, Admin Shell, completed UI kits, tenant runtime or unrelated application code.
8. Preserve the Tailwind CSS v4 prefix syntax `tw:` and the EAOS semantic typography system.
9. Reuse one shared visual-library presentation and preview implementation across Elements, Blocks, Sections, Page Templates and Website Templates. Do not create duplicated rendering code per asset type.
10. Keep SMP contract management in SMP Admin. DruChi Studio navigation must remain focused on Visual Libraries and Visual Builders.

## 3. Catalogue asset taxonomy

The intended asset types are:

1. `Layout`
2. `Element`
3. `Block`
4. `Section`
5. `Page Template`
6. `Website Template`

### Layout versus Element

Retain `Layout` as a distinct asset type. Layout assets describe structural arrangements and navigation/workspace compositions; Elements describe reusable UI components. Do not classify layout assets as Elements.

The four existing assets currently recorded with type `Template` are:

- `compact-sidebar` — Compact Sidebar
- `horizontal-navigation` — Horizontal Navigation
- `workspace-layout` — Workspace Layout
- `classic-sidebar` — Classic Sidebar

They are intended to be Layout assets. However, the existing backend data is locked under this plan. Changing their stored type requires a separately reviewed, explicitly approved migration plan, including compatibility analysis, reference updates and rollback. Do not silently update or delete these records.

The `Template` type should not be used for new assets once an approved migration and compatibility strategy has been established. Page Template and Website Template remain distinct asset types.

## 4. Element catalogue persistence

The current Elements Library reports:

- 37 catalogue entries
- 8 categories
- 30 public exports

The origin and persistence status of all 37 entries must first be traced in the repository. These entries must not be removed, overwritten or replaced before their definitions and metadata have been safely persisted and verified as SMP Element assets.

Required approach:

1. Inventory all 37 entries and their definitions, category assignments, public export identifiers and compatibility metadata.
2. Identify which entries are already represented by persisted SMP Element assets.
3. Persist missing entries through existing SMP catalogue contracts and lifecycle workflows.
4. Preserve identifiers, definitions, categories and public-export mappings.
5. Verify all 37 are returned by SMP and rendered from SMP data in Studio.
6. Retain the 8 categories and 30 public exports as verified catalogue facts; do not assume that every catalogue entry is necessarily a public export.

Do not use hard-coded fallback records to make the library appear populated.

## 5. Shared rendering and Visual Library requirements

### Shared rendering pipeline

The existing EAOS composition and rendering engine is the only rendering authority for:

- Element previews
- Block previews
- Section previews
- Page Template previews
- Website Template previews
- Studio Builder previews
- Full Page Preview
- Published tenant public pages

All surfaces must use the same normalized definitions, asset resolution, immutable dependency pins, design tokens, visual treatments, responsive rules and component implementations.

Preview and public rendering must be compared using the same asset versions and equivalent rendering configuration. Differences must be limited to explicitly supported environment context, not separate implementation logic.

### Reusable Visual Library UI

Use the current Blocks Library as the presentation and interaction baseline. Extract or reuse a shared asset-library experience rather than duplicating it.

The shared experience must support, where applicable:

- SMP-backed catalogue loading and unavailable/error states
- Search and category/industry filters
- Lifecycle/publication state
- Asset cards and meaningful visual previews
- Details and dependency inspection
- Immutable version and checksum information
- Preview selection and responsive preview controls
- Appropriate empty states

Sections, Page Templates and Website Templates must use the visual-library experience, not the SMP Admin management-page UI.

The Blocks Library must render its JSON composition definition and resolve its pinned Element/Block dependencies to show the actual visual preview. Showing metadata alone is insufficient.

Provide **4px padding** for the Blocks Library workspace, respecting the existing shell geometry and layout constraints.

## 6. Button variant governance

The requested Button variant names are:

1. Default
2. Primary
3. Secondary
4. Accent
5. Neutral
6. Highlight
7. Success
8. Warning
9. Info
10. Danger
11. Custom
12. Outline
13. Ghost
14. Disabled

Governance interpretation:

- Default must use the component's default semantic color, distinct from the predefined semantic colors listed above.
- Custom must use governed custom-color properties and validation; it must not accept arbitrary unsafe styling.
- Disabled is a component state, not a color treatment. It should be represented as a state/property and exposed wherever the component supports it, rather than treated as a competing visual variant.
- The other entries are visual variants/treatments where applicable.
- Variant applicability must be declared by each component's schema/contract. Do not force Button-specific variants onto unrelated components.
- Do not change existing backend API contracts or the locked persisted Element definition as part of this plan. Any schema/API evolution required for these variants must be separately proposed and approved first.

## 7. SMP Admin catalogue pages

The following five pages under the ADMIN EXPERIENCE group currently report `Network unavailable — Failed to fetch`:

1. Element Catalogue
2. Block Catalogue
3. Section Catalogue
4. Page Template Catalogue
5. Website Template Catalogue

Investigate the actual browser network request, API base URL, authentication/session, CORS, route, response status and error handling. Identify the root cause before making changes.

Acceptance criteria:

- Each page loads using existing SMP Admin Experience APIs and contracts.
- No duplicate endpoints or parallel catalogue services are introduced.
- Loading, empty, unauthorized and genuine network-failure states are distinguishable.
- Existing backend contracts and data remain unchanged.

## 8. Implementation phases

### Phase 0 — Baseline and repository audit

- Confirm target branch and latest commit.
- Review current catalogue contracts, persisted asset types and migrations.
- Trace all 37 Element entries, their source definitions and export mappings.
- Trace the existing shared composition/rendering engine and its consumers in Studio and public runtime.
- Trace the five SMP Admin page failures to their actual network/API cause.
- Inventory existing UI, preview and renderer reuse opportunities.
- Record findings and risks before implementation.

**Exit criteria:** Evidence-backed audit, dependency map and implementation tasks. No backend contract or persisted data changes.

### Phase 1 — SMP Admin catalogue connectivity

- Fix the root cause of the five catalogue pages' failed fetches.
- Preserve existing APIs and backend contracts.
- Verify all five pages against the actual SMP host with appropriate identity and authorization.

**Exit criteria:** All five pages load correct API-backed catalogue data; error states are accurate.

### Phase 2 — Persist the complete Element catalogue

- Preserve and inventory all 37 existing catalogue entries before any removal or replacement.
- Persist missing entries as Element assets using existing SMP contracts and governed publication workflows.
- Preserve categories, public exports, definitions and identifiers.
- Verify database persistence and API retrieval.

**Exit criteria:** All 37 entries are safely persisted and returned by SMP; no catalogue entry is lost.

### Phase 3 — Shared Visual Library experience

- Reuse/refactor the Blocks Library into a shared asset-library UI.
- Connect Elements, Blocks, Sections, Page Templates and Website Templates to SMP data.
- Replace SMP Admin-style pages currently shown for Sections, Page Templates and Website Templates with visual libraries.
- Implement asset-type-appropriate filters, metadata and empty states.
- Apply the required 4px Blocks workspace padding.

**Exit criteria:** All five Studio Visual Libraries use the shared UI and SMP-backed catalogue data, without duplicate rendering implementations.

### Phase 4 — Shared rendering engine integration and parity

- Verify the existing EAOS rendering engine is used by Studio preview and public runtime.
- Correct Blocks JSON definition rendering and exact dependency resolution.
- Connect all five Visual Libraries and Studio builders to the same renderer.
- Verify Full Page Preview uses the same pipeline.
- Verify published public pages use the same renderer and immutable render manifest.
- Add preview/public parity regression tests using the same asset versions and configuration.

**Exit criteria:** No independent preview/public renderer exists; the same definitions and versions render consistently across all surfaces.

### Phase 5 — Variant and visual-treatment governance

- Review existing Element schemas and visual-treatment infrastructure.
- Map the requested Button variants to existing supported semantics.
- Treat Disabled as state and Custom as governed custom color.
- Identify other components for which each treatment is applicable.
- Propose any required schema or contract evolution separately before changing locked backend contracts.

**Exit criteria:** Approved, schema-governed variant/state matrix with no unsafe custom styling and no unapproved API changes.

### Phase 6 — Layout taxonomy migration proposal

- Analyse all references to the four existing `Template` layout records.
- Assess compatibility across SMP APIs, stored references, Studio consumers and runtime.
- Prepare a non-destructive migration and rollback plan to reclassify them as `Layout`.
- Remove the obsolete `Template` type from new-asset creation only after migration compatibility and owner approval.

**Exit criteria:** Owner-approved migration plan and verified compatibility. No silent mutation of locked data.

### Phase 7 — End-to-end verification and CI

- Run backend unit/integration/API tests.
- Run frontend type-checks, unit tests and production builds.
- Run SMP Admin browser tests for all five catalogues.
- Run Studio browser tests for all five Visual Libraries.
- Test real SMP-backed catalogue data, asset JSON rendering, nested dependencies and lifecycle states.
- Run Chromium visual and accessibility QA.
- Run shared-renderer preview/public parity tests.
- Verify database counts, immutable version references, checksums and idempotency where applicable.
- Push approved implementation and verify the complete GitHub Actions workflow.

**Exit criteria:** All required tests pass, no unexplained console/network failures, evidence is retained, and GitHub CI is green.

## 9. Acceptance criteria summary

The work is complete only when all of the following are demonstrated:

- Existing backend API contracts and locked persisted data remain unchanged unless separately approved.
- The six-type target taxonomy is implemented through an approved, compatibility-safe migration strategy.
- All 37 existing Element catalogue entries are preserved and persisted before any removal/replacement.
- All five SMP Admin catalogue pages load from existing SMP APIs.
- All five Studio Visual Libraries use the shared visual-library UI and SMP as their data source.
- Block JSON definitions render actual compositions with exact pinned dependencies.
- Studio preview, builder preview, Full Page Preview and public tenant pages use the same EAOS rendering engine.
- Preview/public parity is covered by automated tests.
- Button variant/state semantics are governed by component contracts.
- Workspace spacing, accessibility and responsive behaviour pass QA.
- GitHub Actions is green on the final pushed commit.

## 10. Explicit exclusions

This plan does not authorize:

- Rewriting or replacing the existing EAOS rendering/composition engines.
- Changing locked SMP backend API contracts or existing persisted asset data.
- Introducing a second renderer or per-library rendering implementation.
- Creating Studio-owned catalogue persistence.
- Removing any of the 37 existing Element entries before persistence and verification.
- Changing Admin Shell, tenant runtime, plugin architecture, tenant provisioning or unrelated shared infrastructure.
- Creating a new branch without owner instruction.
- Implementing the proposed work before explicit owner approval.

---

**Approval requested:** Approve this implementation plan as the governing reference before source-code changes begin. Any scope or architecture exception must be raised for separate approval.
