# Phase 0 Repository Audit — DruChi Studio Catalogue and Shared Rendering

**Status:** In progress  
**Plan:** [EAOS DruChi Studio Catalogue and Shared Rendering Implementation Plan](../EAOS-DRUCHI-STUDIO-CATALOGUE-AND-SHARED-RENDERING-IMPLEMENTATION-PLAN.md)  
**Branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Audit baseline commit:** `2c0107028ddffdf5c5f964b09a8e8bd8a4ad51b9`  
**Audit record commit:** See Git history for this document.

This is an evidence-based source inspection record. It is not a claim that the full implementation or runtime verification has completed. No application source, API contract or database record is changed by this audit document.

## 1. Confirmed source observations

### 1.1 Existing Admin Experience asset types are narrower than the approved target taxonomy

The shared frontend contract at `src/shared/frontend/ui/src/admin-experience/types.ts` currently declares:

- `AdminAssetType = "Template" | "Theme" | "VisualTreatment" | "Element" | "Block"`
- `AdminAssetSegment = "templates" | "themes" | "treatments" | "elements" | "blocks"`

The SMP Admin screen mapping in `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.tsx` also contains management entries for Admin Templates, Admin Themes, Visual Treatments, Element Catalogue and Block Catalogue, and declares the Section, Page Template and Website Template screens in its section type. The backend service currently reports a validation message whose accepted type list is Template, Theme, VisualTreatment, Element and Block.

**Implication:** The approved six-type taxonomy cannot be implemented by changing only a Studio label or frontend union. Backend validators, persistence constraints, API route/segment mappings, lifecycle operations, policy references, tests and compatibility consumers need to be inventoried first. This plan explicitly locks current backend contracts and persisted data, so any required backend evolution must be separately proposed and approved before it is changed.

### 1.2 Current Blocks Library is a type-specific implementation

`src/clients/web/druchi-studio/src/elements/DruChiBlocksLibrary.tsx` currently:

- Creates a Platform Catalogue client using `VITE_SAAS_MANAGEMENT_API_URL` and the SMP access token.
- Loads `blocks` asset summaries from SMP.
- Loads selected published/draft Block documents and resolves exact pinned child Element versions.
- Builds Block-specific industry, lifecycle, search and inspector state.
- Renders child exports through `StudioElementRenderer`.

The page currently contains type-specific labels and filters, and its CSS includes a dedicated Block artwork/card layout. Its `.db-main` has `padding:4px 0 0`, which gives 4px top padding but not 4px on all workspace sides.

**Implication:** Reuse is possible, but a shared asset-library abstraction must preserve the existing Block behaviour and avoid breaking its tested routes and inspector. The requested 4px workspace padding needs a targeted adjustment after the effective shell/container geometry is checked.

### 1.3 StudioElementRenderer is a separate frontend adapter

`src/clients/web/druchi-studio/src/elements/StudioElementRenderer.tsx` contains a static allowlisted switch for `eaos.ui.Button` and renders it with `@eaos/ui`. It does not dynamically import code from catalogue documents.

**Implication:** This is a source-controlled Element adapter, not proof that the full Studio preview and public website use one common runtime renderer. Its relationship to the published public-page rendering path must be traced before changing it. Do not extend this file into a second composition engine.

### 1.4 Server-side deterministic composition and immutable manifest facilities exist

The inspected server source includes:

- `src/server/EAOS.DruChi.Studio/Domain/StudioCompositionResolver.cs`: expands tenant placements against exact published platform catalogue pins; applies depth and expanded-node bounds; constructs a deterministic manifest with dependency records and checksum.
- `src/server/EAOS.DruChi.Studio/Domain/StudioPublishedRenderDocument.cs`: reads an immutable revision snapshot, validates schema and manifest checksum, and deliberately performs no catalogue lookup during public rendering.
- `src/shared/frontend/ui/src/treatment/render.ts`: contains the shared Visual Treatment rendering logic.

**Implication:** Existing server composition and immutable snapshot contracts are important foundations. However, source presence alone does not prove which browser runtime consumes these documents or whether the public runtime and Studio preview share the same component/composition pipeline. That requires call-site tracing and tests.

### 1.5 Existing Block catalogue UI currently resolves direct Element children

The inspected Block Library resolves each `children` entry through its `element` pin and reads the exact Element document from SMP. The source includes unresolved-pin and missing-export error states.

**Implication:** The current preview path must be checked against the approved nested Block composition contract. Do not assume nested Block rendering is already supported end-to-end merely because the backend graph validator and server composition resolver support nested definitions.

## 2. Phase 0 items still requiring verification

The following are not yet established by this source inspection:

1. The exact backend asset-type constants, database constraints and all API route mappings.
2. The actual origin and complete contents of the 37 Elements Library catalogue entries, including the relationship between 37 catalogue entries, 8 categories and 30 public exports.
3. Whether all 37 entries are source hard-coded, partially persisted, or already represented by different SMP records.
4. The root cause of `Network unavailable — Failed to fetch` on the five SMP Admin catalogue pages. This requires actual request/response, host configuration, authentication and CORS evidence; source inspection alone is insufficient.
5. The public tenant website's actual client-side rendering entry point and how it consumes `StudioPublishedRenderDocument` / revision manifests.
6. Whether the shared UI package already exposes a reusable safe export/adapter registry that can be used by both Studio and public runtime.
7. Whether the existing database has any persisted Section, Page Template or Website Template assets and what the API currently returns for these types.
8. Existing references to the four `Template` records (`compact-sidebar`, `horizontal-navigation`, `workspace-layout`, `classic-sidebar`) across SQL constraints, APIs, policies, tenant selections, tests and runtime code.

These items must be resolved before a migration or broad source refactor is attempted.

## 3. Implementation safety decisions

- Do not modify `AdminExperienceAsset` rows or their asset types during this audit.
- Do not delete, replace or overwrite any of the 37 Element catalogue entries.
- Do not change SMP backend API contracts or existing persisted backend data.
- Do not add new asset-type values to the database or public API until compatibility and migration requirements are understood and approved.
- Do not create a second renderer.
- Do not create duplicated Element/Block/Section/Page/Website Template preview implementations.
- Do not change shared engines, Admin Shell, tenant runtime or protected UI kits outside separately approved scope.
- Continue on the existing branch; do not create a new branch.

## 4. Next audit sequence

1. Complete backend asset type, validator, persistence, endpoint, and API client mapping inventory.
2. Trace the five SMP Admin failed-fetch paths from page configuration to request URL, host/CORS/auth and response.
3. Locate and classify all 37 Element entries, then reconcile them against SMP catalogue records without destructive changes.
4. Trace Studio preview and public website rendering call paths from asset/revision input to actual UI component output.
5. Trace current Section/Page Template/Website Template data and routes.
6. Produce a Phase 0 findings/decision report with exact source paths, risks and smallest safe implementation slices.

Only after these checks should Phase 1 code changes begin. Any necessary backend contract or persisted-data change must be brought back for explicit approval, consistent with the governing implementation plan.
