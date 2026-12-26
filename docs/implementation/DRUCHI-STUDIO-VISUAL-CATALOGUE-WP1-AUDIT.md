# WP-1 Audit — SMP Visual Catalogue Integration

**Status:** Audit completed; implementation constraints confirmed.  
**Branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Baseline inspected:** `71d3d2e1d79255cb5f8d70398d1c8d1c5ce56fd3`  
**Locked architecture:** [DruChi Studio Visual Catalogue Integration](../specifications/DRUCHI-STUDIO-VISUAL-CATALOGUE-INTEGRATION.md)

## 1. Findings

### 1.1 Backend catalogue is already the authoritative source

Inspected:
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceModels.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs`

The server already defines all eight asset types:
- Template
- Theme
- VisualTreatment
- Element
- Block
- Section
- PageTemplate
- WebsiteTemplate

The URL segment mapper already recognizes `blocks`, `sections`, `page-templates`, and `website-templates`. No new catalogue entity or Studio-owned storage is required.

The catalogue service already exposes the central lifecycle and governance operations: list/read, create draft, create version, update draft, submit, validate, publish, deprecate, retire, immutable document retrieval, permissions, and audit. Published versions are immutable. Exact reference/version validation is server-owned.

The validator and existing composition tests govern nested asset documents and exact version references. The approved composition direction is already represented by the server model; this work must consume it rather than reimplement it.

### 1.2 Important list/document response distinction

`ListAssetsAsync` returns `latestPublished` and `openDraft` summaries using `VersionDto(... includeDocument: false)`. Therefore, the document is intentionally absent from list summaries.

`GetVersionAsync` returns `VersionDto(... includeDocument: true)`, so Studio must fetch the exact selected version when it needs document-backed preview or composition details. The immutable document endpoint is available for immutable versions, but the version endpoint is the appropriate common read for both an authorized open draft and a published version.

**Observed defect:** The current Studio gallery's `documentOf(summary)` reads `latestPublished.document` / `openDraft.document` directly from list summaries. Those fields are not returned by the backend list API. As a result, gallery composition previews cannot reliably display actual catalogue documents and fall back to generic/empty preview structures. The fix belongs in DruChi Studio: lazily fetch the exact selected version document via the existing SMP API.

### 1.3 Frontend contract type gap

Inspected:
- `src/shared/frontend/ui/src/admin-experience/types.ts`
- `src/shared/frontend/ui/src/admin-experience/api.ts`

The shared frontend type definitions and `CreateAssetInput` currently enumerate only Template, Theme, VisualTreatment, Element, and Block. The backend already supports Section, PageTemplate, and WebsiteTemplate. Studio currently bridges the mismatch using product-local casts.

**Decision:** Do not change the protected completed `@eaos/ui` package as part of this work. Encapsulate the extension in a DruChi Studio product-local adapter with explicit asset-type/segment types and narrow boundary casts. Revisit a shared type change only with separate owner approval.

The existing shared client already provides the required transport methods (`listAssets`, `getAsset`, `getVersion`, `createAsset`, `createVersion`, `updateDraft`, `submit`, `validate`, `publish`, `deprecate`, `retire`, `getDocument`). The Studio adapter can use these without introducing a new API or storage layer.

### 1.4 Studio currently mixes visual-library and contract-management responsibilities

Inspected:
- `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.tsx`
- `src/clients/web/druchi-studio/src/elements/WebStudioWorkspace.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/routing/entryPoints.ts`
- `src/clients/web/druchi-studio/src/routing/studioRoutes.ts`

The current `AdminExperienceScreens.tsx` combines:
- Visual library cards and filters.
- Draft creation.
- Version history and management.
- Lifecycle actions and governance controls.

`WebStudioWorkspace.tsx` embeds these combined screens for Elements, Blocks, Sections, Page Templates, and Website Templates. The current visual cards expose “Create” and “Manage versions”, so the Studio surface is not yet separated into read-only/reuse-oriented Visual Libraries and distinct Visual Builders.

The main Admin navigation also contains Admin Templates, Admin Themes, Visual Treatments, Publication, Application Defaults, and Admin Audit. These are SMP governance/contract-management surfaces and must remain visible only in the SMP entry, not in the Studio entry. Visual Libraries and Visual Builders remain in Studio.

### 1.5 API summary behavior and lifecycle safety

- List summaries expose metadata, version count, latest published version metadata, and an authorized open-draft summary.
- Draft visibility is permission-filtered by the service.
- Version reads include the full document.
- Immutable document reads require an immutable lifecycle state and publication scope.
- Writes use ETags/If-Match concurrency.
- Publish requires validated state and explicit scope.
- Deprecation/retirement are server-controlled; retirement of visual composition assets currently fails closed until reference registry/publication reservation/reconciliation safety is active.

No Studio-side lifecycle state machine should be added.

## 2. Required implementation sequence after audit

1. Add a Studio-local catalogue adapter that models the full existing backend asset types without modifying `@eaos/ui`.
2. Split the SMP governance screens from the Studio visual-library presentation. SMP retains draft/version/lifecycle/governance operations.
3. Make Studio Visual Libraries read-only for catalogue governance: list, search/filter, preview, inspect composition, and select/reuse. Remove create/manage lifecycle controls from the library cards.
4. Add separate Visual Builder routes/workspaces for Block, Section, Page Template, and Website Template. Builders save drafts through the existing SMP client/API. Do not create a Studio catalogue store.
5. Fetch selected version documents from SMP `getVersion` for document-backed preview and exact dependency/version inspection.
6. Add tests for read-only library behavior, exact-version document loading, builder draft persistence, and Studio/SMP navigation separation.

## 3. Confirmed protected boundaries

No changes are authorized to:
- EAOS Core architecture or module/plugin boundaries.
- Shared engines or runtime.
- Admin Shell or shared navigation/layout.
- Completed `@eaos/ui` package, primitives, or shared admin-experience contracts.
- Tenant runtime/provisioning.

Implementation should remain in DruChi Studio product-specific code and consume existing SMP contracts. If a requirement cannot be met without changing a protected surface, pause and request owner approval.

## 4. Implementation started

Initial Studio-side separation work has been committed:

- Added an explicit `studio-library` surface to the existing Studio product screen. SMP governance screens retain the default `smp` surface.
- Hid create-draft and manage-version actions when the screen is embedded as a Studio Visual Library. Those operations remain available on the SMP surface.
- Changed Studio visual-card preview expansion to fetch the exact selected version document through the existing SMP `getVersion` API. This corrects the previous assumption that list summaries contain documents.
- Updated Studio workspace calls to request the read-only library surface.
- Removed SMP catalogue-management sections from the Studio main Admin navigation allowlist while retaining them in the SMP entry allowlist.
- Updated entry-point tests to assert that SMP catalogue-management sections are not visible in the Studio entry and remain visible in SMP.

The shared `@eaos/ui` package, backend contracts, shared engines, Admin Shell, and tenant runtime were not modified.

**CI:** GitHub Actions run [#286](https://github.com/druchistudio/EAOS/actions/runs/51990609856) is running for commit `92a9fce52d750ca2074a5177feb3b9a748824a16`. No passing result is claimed yet.

**Remaining in WP-2/WP-3:** Finish the Studio-only library presentation, add the separate visual-builder workspaces, and cover the complete read/reuse and draft-save flows with tests.

## 5. Audit result

**Backend capability:** Sufficient for the initial Studio integration; no parallel catalogue/API is needed.  
**Frontend shared contract types:** Incomplete for the three composition asset types; solve locally in Studio.  
**Current Studio separation:** Not compliant yet; library screens currently include governance/create controls.  
**Preview document loading:** Not compliant yet; list summaries intentionally omit documents, and Studio must fetch exact versions.  
**Next implementation target:** WP-2 + the Studio/SMP responsibility split, beginning with a local adapter and read-only visual-library path.
