# DruChi Elements — Stage 2.12 Final Runtime and Composition Source Discovery

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-12  
**Version:** 1.0  
**Status:** Source discovery completed; implementation design gates recorded  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `685a01a7a035f198721228eb2698539522bf107d`  
**Owner decisions:** OR-11.1 through OR-11.5 approved, all Option A  
**Architecture:** Full runtime catalogue; Admin Experience catalogue reuse; Section → Block → Element composition

## 1. Purpose

Verify the concrete tenant composition, revision snapshot, publication pointer, API and published website runtime boundaries before implementing the Element catalogue integration. This stage also checks whether the approved Block composition level already exists and identifies safe additive extension points.

This is source discovery and design refinement only. No source code, tests, migrations, configuration, dependencies or runtime behavior were changed.

## 2. Executive findings

1. Existing tenant content is persisted in the Studio tenant database through `StudioTenantStore` and the `studio` schema.
2. `WebsiteSection` stores `SectionType`, `SchemaId`, `SchemaVersion`, `SortOrder` and `ContentJson`. Its optional `SectionComposition` currently contains only VisualTreatment and InteractionPreset references.
3. The current tenant schema has no first-class `WebsiteBlock` or `BlockInstance` table/entity in the inspected Studio domain/persistence files. The Owner-approved Section → Block → Element hierarchy therefore requires a new explicit Block contract and additive migration, not an assumption that a Block model already exists.
4. Revision snapshots are stored as JSON in `studio.ContentRevision.ContentSnapshotJson`. `PublishedWebsiteSnapshot` is an immutable pointer to a specific approved/published revision, not a self-contained copy of all website content.
5. The inspected Host Studio API exposes website/page/section/revision operations under `/api/v1/studio/instances/{instanceId}`. The section update request accepts content JSON and treatment/preset references but no typed Block/Element references.
6. The inspected `EAOS.Host/PlatformFoundation/StudioEndpoints.cs` does not expose a public website-by-host route or a published website rendering endpoint. No public website renderer, host/domain resolver, published snapshot read API, CDN/cache invalidation implementation or client rendering integration was verified in the inspected source paths/tree.
7. The Studio frontend `studioWebsiteApi.ts` is a management API client for websites/pages; it does not provide a Block/Element composition API or public renderer.
8. Existing tests cover Studio website API and platform permissions, plus broader Host and SaaSManagement boundaries. Exact tenant composition/revision/runtime integration coverage must be expanded when the runtime is implemented.

## 3. Verified source evidence

### 3.1 Tenant domain contracts

**File:** `src/server/EAOS.DruChi.Studio/Domain/WebsiteContent.cs`

Verified:
- `WebsiteSection` has stable ID, PageId, SectionType, SchemaId, SchemaVersion, SortOrder and ContentJson.
- Section content must be a valid JSON object.
- `CatalogReference` stores CatalogId and integer Version.
- `SectionComposition` contains SectionId, optional VisualTreatment and optional InteractionPreset.
- No Block or Element instance domain record is defined in this file.

Implication:
- Do not overload `SchemaId` as an Element ID.
- Do not overload `CatalogReference` without an explicit catalogue type and stable version identity.
- Add a typed Block/Element composition contract with explicit version references.

### 3.2 Tenant SQL schema

**File:** `src/server/EAOS.DruChi.Studio/Persistence/Migrations/202612220001_InitialStudioTenantSchema.sql`

Verified tables:
- `studio.Website`
- `studio.WebsitePage`
- `studio.WebsiteSection`
- `studio.ContentRevision`
- `studio.PublishedWebsiteSnapshot`

`WebsiteSection` columns include:
- `SectionType`
- `SchemaId`
- `SchemaVersion`
- `SortOrder`
- `ContentJson`
- `CompositionJson`

`ContentRevision` stores `ContentSnapshotJson`, state, revision number and actor/time metadata, with RowVersion and unique page/revision number.

`PublishedWebsiteSnapshot` stores a unique current pointer per page to a specific revision ID and revision number. It does not duplicate the revision content JSON.

Implication:
- A future additive migration must preserve existing tables, section JSON and treatment/preset composition behavior.
- The immutable revision JSON must contain the exact pinned Block/Element version IDs and instance properties required for deterministic rendering.
- Because the publication record is a pointer, public runtime must retrieve the referenced revision and validate its state/ownership before rendering.

### 3.3 Tenant persistence implementation

**File:** `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs`

Verified:
- `SaveSection` serializes `SectionComposition` into `CompositionJson`.
- Revision creation and save use serializable transactions and verify the page belongs to the specified website.
- Revision content is stored as JSON.
- Published snapshot persistence is handled by the store's publication methods (implementation must be tested for pointer update and state transition invariants).

Implication:
- Composition validation cannot be performed only in the browser. The Host/tenant persistence service must resolve and validate canonical Element/Block references before saving or publishing a revision.
- Existing transaction and tenant ownership checks must be retained.
- If a cross-database catalogue lookup is required, define an explicit validation service boundary and failure behavior; do not hold an unbounded tenant SQL transaction open during remote calls.

### 3.4 Host tenant API

**File:** `src/server/EAOS.Host/PlatformFoundation/StudioEndpoints.cs`

Verified routes cover:
- Website create/list/get.
- Page create/update/archive/list.
- Section list/update.
- Revision create/list/get/transition.
- Revision publish.

The section update request currently contains SectionType, SchemaId, SchemaVersion, SortOrder, ContentJson, VisualTreatmentId/Version and InteractionPresetId/Version.

No typed Block or Element instance reference is present in this request.

The endpoint derives the actor using the existing request identity/onboarding boundary and delegates tenant database access to `StudioTenantDatabaseAccess`.

Implication:
- Additive Block/Element composition endpoints or a versioned section-composition request contract are needed.
- Keep the existing website/page/section/revision route ownership in EAOS.Host.
- Do not place canonical Element authoring operations in these instance-scoped tenant routes.

### 3.5 Studio frontend management API

**File:** `src/clients/web/druchi-studio/src/website-management/studioWebsiteApi.ts`

Verified:
- Uses the authenticated SMP access token.
- Exposes website and page management methods.
- No section composition, Block, Element catalogue or public rendering method was found in this client.
- This is a management client, not evidence of a public website runtime.

Implication:
- A new catalogue client belongs with the platform catalogue UI/API integration.
- Tenant composition authoring requires a deliberate API/client contract extension.
- Do not mistake website/page CRUD UI for an existing visual builder.

## 4. Public website runtime and rendering discovery

The recursive repository tree and inspected Studio/Host source paths did not identify a dedicated public website request host, domain-to-tenant website resolver, published snapshot read endpoint or website composition renderer.

The current verified runtime is therefore incomplete for end-to-end website rendering of catalogue Elements.

The following are **not verified as implemented**:
- Public request routing by verified custom domain or platform-managed subdomain.
- Public website lookup by host/domain.
- Published snapshot retrieval for anonymous public requests.
- Section → Block → Element rendering.
- Static Element resolver consumption by public website runtime.
- Version-aware cache keys and invalidation.
- CDN behavior and publication cache invalidation.
- Fallback behavior when a pinned Element version becomes unavailable.

Do not report these as existing capabilities. They are required product/runtime work and must be designed before claiming that a published website can render catalogue Elements.

## 5. Approved composition model and required extension

Owner-approved hierarchy:

`Website → Page → Section → Block → Element instance`

### 5.1 Proposed domain concepts

- **Section:** Existing tenant content/layout region. Retain current identity, ordering, section schema and treatment/preset references.
- **Block:** New reusable composition unit placed within a Section. A Block instance has stable instance identity, a governed Block definition/schema reference and ordering.
- **Element instance:** Atomic component instance placed within a Block. It pins canonical Element ID and exact published ElementVersion ID and carries property values validated against that version.
- **Template:** Website/page-level composition, distinct from Element and Block.

### 5.2 Recommended storage approach for first implementation

Do not immediately add a relational table for every nested Element property. First define a versioned, strict composition JSON contract in the tenant revision snapshot. The Block and Element instance records may be represented as nested typed JSON values in the first increment if the existing authoring/query requirements do not require independent relational CRUD.

However:
- If Blocks need independent reuse across pages/sites, independent lifecycle or queryable ownership, they require canonical Block definitions in the platform catalogue and tenant Block instances as references.
- Do not duplicate canonical Block/Element definitions into tenant JSON.
- A tenant snapshot may embed the pinned stable IDs, version IDs and validated instance property values required to reproduce the published output.
- Existing Section `CompositionJson` must be evolved additively with a composition schema version and explicit typed references; preserve old payload read compatibility.

### 5.3 Required validation

On save and publish:
- Validate Section and Block ownership within the website/page.
- Resolve Block definitions and Element versions through the canonical platform catalogue.
- Reject draft, unknown, retired or incompatible versions for new publication.
- Validate Element instance properties against the exact pinned Element version schema.
- Preserve deprecated-but-supported versions already pinned by existing published revisions.
- Enforce depth, count and payload-size limits.
- Reject unknown executable content, dynamic module references and unapproved export IDs.
- Persist only after successful validation; publication must not proceed on stale/unavailable catalogue state.

## 6. Publication snapshot and retirement implications

The published snapshot is a pointer to an immutable revision. Therefore the revision content snapshot must be sufficient to reconstruct the exact published composition.

Recommended invariants:
1. The revision JSON includes composition schema version.
2. Each Block/Element reference includes stable ID and immutable version ID.
3. Each Element instance includes only validated property values.
4. Publication validation confirms all referenced versions are Published and compatible.
5. Published snapshot points to the approved revision; renderer loads that exact revision, not mutable current Section rows.
6. Catalogue updates do not change an existing revision.
7. Retirement is blocked while any published revision references the version.
8. Retirement reference checks must account for all active published snapshots, not just current draft Section rows.
9. A migration to a new version creates a new content revision and publication pointer update.

A catalogue reference count may be maintained as an optimization, but retirement eligibility must be derived from authoritative published revision references or a transactionally reliable index. A stale counter must never permit premature retirement.

## 7. Required cross-database validation boundary

Canonical Element definitions reside in SaaSManagementDB; website composition is stored in tenant application databases. These are separate transactional boundaries.

Recommended orchestration:
1. Host receives tenant website composition request and authenticates/authorizes the tenant actor.
2. Host resolves tenant/application instance through the existing tenant boundary.
3. A platform catalogue client/service resolves exact Element and Block versions and validates status/compatibility/property values.
4. Host validates website/page/section ownership in tenant DB.
5. Host persists validated composition/revision in tenant DB.
6. Publish operation revalidates all pinned references before transitioning the revision and updating the published pointer.

Do not attempt an implicit distributed transaction across SaaSManagementDB and tenant DB. Define explicit consistency semantics and failure behavior. Published version immutability ensures that a successful validation cannot be invalidated by editing the same version; retirement is blocked while references exist.

## 8. Test and verification map

Existing relevant files identified:
- `src/clients/web/druchi-studio/src/website-management/studioWebsiteApi.test.ts`
- `src/server/EAOS.DruChi.Studio/Domain/WebsiteContent.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs`
- `src/server/EAOS.Host/PlatformFoundation/StudioEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/StudioTenantDatabaseAccess.cs`
- `src/server/EAOS.DruChi.Studio/StudioPermissions.cs`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts`

Future tests required:
- Backward-compatible parsing of existing section composition JSON.
- Block nesting, stable instance IDs, order and depth/count limits.
- Exact Element ID/version pinning and property schema validation.
- Rejection of draft/unpublished/retired versions for new content.
- Preservation of existing deprecated pinned versions.
- Cross-tenant and cross-website ownership isolation.
- Revision snapshot includes all pinned references and values.
- Published snapshot loads exact revision; never mutable latest section rows.
- Retirement blocked while a published revision references the version.
- Cross-database catalogue unavailable/stale response fails closed.
- Public host/domain resolution and published runtime behavior once implemented.
- Existing website/page/revision/publication and Studio permission regression.

No tests/builds were run in this discovery stage.

## 9. Implementation gates and recommended next sequence

### Gate 2.12-A — Public runtime ownership
The public website request host and renderer are not verified. Before implementing Element runtime rendering, identify the application/host responsible for serving tenant public domains and its deployment/runtime boundary.

### Gate 2.12-B — Block ownership
Owner approved Elements inside Blocks inside Sections, but no first-class Block model was found in the inspected source. Decide whether Block definitions are canonical platform assets (recommended if reusable across websites) and Block instances are tenant composition records. Define Block versioning/retirement relationship with Element versions.

### Gate 2.12-C — Revision composition contract
Define a versioned JSON schema for Section → Block → Element composition and a migration/read-compatibility strategy for existing Section payloads.

### Gate 2.12-D — Catalogue retirement reference index
Design authoritative published-reference discovery across tenant databases. Since tenant DBs are separate per instance, a platform-level reference index or reliable inventory process may be required. Do not assume a single SQL query can discover all references.

### Gate 2.12-E — End-to-end verification
Map the actual test project commands and build graph before implementation. Add tests at domain, persistence, API, Studio UI and public runtime boundaries.

### Recommended next task

**Stage 2.13 — Block and Element Composition Contract, Ownership and Cross-Database Reference Design.**

This should define:
- Whether Blocks are canonical platform catalogue assets or tenant-local definitions.
- Block ID/version and lifecycle model.
- Section → Block → Element instance JSON schema.
- Pinned version semantics and property validation.
- Authoring and published runtime contracts.
- Retirement reference tracking across tenant databases.
- Migration compatibility for existing Section/CompositionJson/ContentRevision payloads.

Do not start schema/API/runtime code until these details are approved and the public website runtime owner is identified.

## 10. Stage 2.12 completion record

- Verified branch head before work: `3ef923a6230affbdfbb5b0b21ba4e83e679d28cc`.
- Recorded Owner approval OR-11.1 through OR-11.5 in a separate decision record.
- Inspected tenant domain contracts, tenant schema migration, persistence store, Host Studio routes and Studio website management API.
- Confirmed the Section → Block → Element hierarchy is an approved direction but Block is not currently a verified first-class model.
- Confirmed publication records point to a specific ContentRevision; revision JSON is the composition snapshot source.
- No public website renderer/domain resolver/published read path was verified.
- Source code changed: none.
- Tests/builds run: none.

**Stage 2.12 outcome:** Tenant composition and publication boundaries are mapped. The existing tenant revision snapshot can carry pinned references, but first-class Block ownership and the public website rendering boundary remain explicit architecture gates.