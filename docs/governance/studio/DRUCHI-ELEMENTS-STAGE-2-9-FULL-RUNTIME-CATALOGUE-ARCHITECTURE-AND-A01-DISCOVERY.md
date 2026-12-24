# DruChi Elements — Full Runtime Catalogue Architecture and A-01 Discovery

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-9  
**Version:** 1.0  
**Status:** Architecture discovery completed; proposed target architecture submitted for Owner review  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified base commit:** `7ffb421b9c309444c2bce7e6604f7d47af0994f1`  
**Decision basis:** Owner selected Option 2 — Full Runtime Catalogue

## 1. Purpose and outcome

The Owner selected Option 2: a persistent, API-backed, versioned DruChi Elements runtime catalogue integrated with DruChi Studio authoring and preview workflows.

This document performs the next task: full-runtime architecture discovery and persistence ownership analysis. It revises the earlier A-01 stop-gate conclusion in light of the Option 2 direction.

**Outcome:** Existing Studio architecture provides relevant persistence, migration, API and authoring patterns, but no existing general-purpose DruChi Elements runtime catalogue was verified. The catalogue should be a new Studio-owned capability, integrated with existing Host/platform persistence conventions, not a reuse of the plugin catalogue or tenant website content tables.

This document is a discovery and architecture proposal. No source implementation is performed in this task.

## 2. Verified repository evidence

### 2.1 Public component boundary

- `src/shared/frontend/ui/src/index.ts` is the explicit root export boundary for `@eaos/ui`.
- `src/shared/frontend/ui/package.json` exposes multiple explicit package subpaths. These subpaths are not automatically eligible as public element bindings.
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts` is a descriptive compliance inventory.
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts` and `druchi-elements-boundary.test.tsx` protect the relationship between the compliance inventory and public exports.
- The compliance matrix is not a runtime registry and must remain an audit/conformance artifact.

### 2.2 Existing Studio tenant persistence

Verified files:

- `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantMigrationRunner.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantSchema.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/Migrations/202612220001_InitialStudioTenantSchema.sql`

The current Studio tenant persistence owns website-specific data in the tenant application database, including:

- `studio.Website`
- `studio.WebsitePage`
- `studio.WebsiteSection`
- `studio.ContentRevision`
- `studio.PublishedWebsiteSnapshot`

The schema stores section schema identifiers/versions and composition JSON, including references for visual treatment and interaction preset. This is evidence of an existing tenant content composition persistence boundary.

**It is not the appropriate owner for the canonical global element catalogue.** Element definitions are EAOS/Studio product-owned authoring assets and must be discoverable across tenant websites and Studio authoring sessions. Duplicating the canonical catalogue into every tenant database would create version drift and unnecessary provisioning/migration coupling.

### 2.3 Existing Host API and tenant access

Verified file:

- `src/server/EAOS.Host/PlatformFoundation/StudioEndpoints.cs`

The current `/api/v1/studio/instances/{instanceId}/...` endpoints delegate tenant website operations through `StudioTenantDatabaseAccess`. They demonstrate the tenant website/content API boundary and actor resolution.

The element catalogue should not be added to these instance-scoped tenant content routes merely because they are Studio endpoints. The canonical catalogue has platform-wide authoring ownership and a different lifecycle from tenant website pages/sections.

### 2.4 Existing plugin catalogue is not the element catalogue

Verified files:

- `src/clients/web/druchi-studio/src/platform/catalogueModelApi.ts`
- `src/clients/web/druchi-studio/src/platform/platformAuthoringApi.ts`

These APIs concern plugin registration, application composition, plugin entities and plugin model authoring. They are not a UI element catalogue.

Do not add element records to plugin tables or overload plugin model definitions to represent React presentation components. Plugin metadata and UI element metadata have different ownership, lifecycle and execution semantics.

### 2.5 Existing theme catalogue patterns

Verified files:

- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue-state.ts`

The theme builder already demonstrates a catalogue-oriented client contract with versioned entries, lifecycle/status, editable versions, ETags, validation and publish/archive/reactivate operations. This is a useful API/UX pattern to evaluate and reuse where appropriate.

Themes are not elements, and the theme catalogue must not become the element store. Visual Treatment and design-token ownership remain separate.

### 2.6 Existing website content workflow

Verified files:

- `src/clients/web/druchi-studio/src/website-management/studioWebsiteApi.ts`
- `src/server/EAOS.DruChi.Studio/Domain/WebsiteContent.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs`

The website API and tenant store manage websites/pages/sections/revisions. Website sections refer to a schema ID/version and persist content/composition JSON. This is the natural tenant-level consumer of stable catalogue identifiers and versions, but it should not own the canonical definitions.

### 2.7 Specification status

- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md` remains a draft and must be reconciled before implementation.
- Stage 2.1–2.8 governance documents remain the audit and planning evidence.
- No existing approved full runtime element-catalogue schema or API was identified.

## 3. Ownership recommendation

### 3.1 Canonical catalogue ownership

**Recommended owner:** DruChi Studio platform/authoring capability hosted by EAOS.Host, using the existing platform/control-plane persistence boundary after its exact connection and migration ownership are confirmed.

The canonical catalogue is authored by authorised EAOS employees and shared across Studio tenants. It is not tenant-authored website content and is not a plugin registry.

Responsibilities:

- Store canonical element metadata and immutable/versioned revisions.
- Maintain categories, tags, status and lifecycle.
- Maintain property schema and supported configuration contract.
- Bind element records to approved public export identifiers.
- Validate metadata and compatibility before publication.
- Provide authenticated catalogue read/search and authorised authoring operations.
- Maintain deprecation and compatibility policy.

### 3.2 Tenant website composition ownership

The tenant application database remains the owner of a website's use of catalogue entries:

- Website section/block composition references.
- Element stable ID and pinned compatible version.
- Element instance configuration/content values.
- Ordering and nesting in page/section composition.
- Draft/revision/published snapshot lifecycle.

Tenant content should store stable identifiers and version references, not copies of canonical executable definitions. The public website renderer must resolve only approved, published, compatible definitions through the platform contract or a safe versioned runtime package.

### 3.3 Shared UI ownership

`@eaos/ui` remains the source of actual React component implementations. It does not own catalogue authoring persistence or website composition.

A static allowlist maps catalogue export identifiers to explicit root exports. Persisted metadata never contains an import path or executable component implementation.

### 3.4 Visual Treatment and other non-element concepts

Keep separate:
- Atomic public elements: `@eaos/ui` root exports.
- Visual Treatments: existing treatment subsystem and its own definitions/presets.
- Interaction presets: separately governed safe configuration contracts.
- Blocks and Sections: Studio composition/content concepts.
- Templates: website-level composition and presentation definitions.
- Engine capabilities: behavior owned by the relevant engine/service.

Relationships between these records must use stable typed references and version compatibility, not arbitrary string paths.

## 4. Proposed target architecture

1. **Authoring UI:** authorised EAOS staff manage the element catalogue in DruChi Studio.
2. **Studio Catalogue API:** Host endpoints expose list/search/detail and authoring lifecycle operations.
3. **Catalogue application service:** validates contracts, authorisation, versions, compatibility and lifecycle transitions.
4. **Canonical catalogue persistence:** platform/control-plane store; exact existing DB/context/migration owner must be confirmed before implementation.
5. **Public export allowlist:** static code-owned mapping from safe export identifiers to approved `@eaos/ui` root exports.
6. **Resolver:** validates metadata and resolves identifiers only through the allowlist; no dynamic imports.
7. **Preview adapter:** Studio preview consumes validated metadata and the same component contract intended for runtime.
8. **Tenant composition:** website section/page records persist stable element references, pinned versions and safe configuration.
9. **Published runtime:** published website snapshots resolve only approved, published, compatible definitions; draft definitions do not leak into published output.

## 5. Proposed catalogue lifecycle

Candidate lifecycle:

`Draft → Validated → Published → Deprecated → Retired`

Rules:
- Draft revisions are editable.
- Validation checks schema, export binding, property definitions, composition references and compatibility.
- Published revisions are immutable.
- Updates create a new revision.
- Deprecation blocks new usage according to policy but preserves existing pinned references while supported.
- Retirement is permitted only when no supported published website depends on the revision, or a migration path is approved.
- Lifecycle transitions are audited and authorisation-checked.

Exact status vocabulary and transitions must be reconciled with theme catalogue conventions and existing Host governance before coding.

## 6. Proposed data model boundaries

This is a conceptual model, not an approved SQL schema.

### Canonical platform catalogue

- **Element:** stable ID, canonical name, category, description, owner, lifecycle.
- **ElementVersion:** immutable version, schema version, public export identifier, compatibility range, status, timestamps.
- **ElementPropertyDefinition:** typed property contract, defaults, constraints, editor hints and required/readonly flags.
- **ElementCategory / Tag:** governed discoverability metadata.
- **ElementCapability:** supported composition/interaction capability identifiers, allowlisted.
- **ElementValidation:** versioned validation result and issue list.
- **ElementAudit:** actor, action, revision and timestamp.

Whether these are normalized tables or versioned JSON documents is a persistence design decision. Do not create tables until the platform/control-plane store and repository persistence conventions are verified.

### Tenant website composition

- WebsiteSection or a future composition record references stable element ID and pinned version.
- Element instance values are JSON validated against the published property schema.
- The section's current revision/published snapshot captures the selected element version and configuration needed for deterministic rendering.
- Tenant records do not mutate canonical element metadata.

## 7. API capability proposal

Candidate read operations:
- List/search published elements available to the Studio builder.
- Get element detail and a specific version.
- List categories and supported capabilities.
- Resolve a set of stable element/version references for preview or publish validation.

Candidate authoring operations (EAOS-authorised staff only):
- Create element draft.
- Update draft metadata/property schema.
- Validate draft.
- Publish a new immutable version.
- Deprecate or retire a version/element.
- Clone a definition as a new draft, if supported by existing authoring conventions.

API route names, HTTP verbs and payloads must be designed after inspecting existing Host route grouping, authorization policies, platform database access and error conventions. No route is prescribed as implemented by this document.

## 8. Security and execution model

- Catalogue authoring is restricted to explicitly authorised EAOS employees/roles.
- Tenant users may consume approved published catalogue records according to application entitlements; they cannot author canonical definitions.
- Server validates all writes and lifecycle transitions.
- Public export identifiers are exact static keys, not module paths.
- Resolver uses a compile-time/static allowlist; no `import()`, `require()`, `eval`, `Function`, HTML injection or arbitrary SVG execution.
- Property values are validated against a typed schema and rendered through component contracts.
- Unknown schema versions and unknown export identifiers fail closed.
- Published website output must not resolve drafts.
- Tenant boundary and website ownership checks remain mandatory for composition operations.
- Audit authoring and publication actions.

## 9. Architecture decisions still requiring verification before schema/API implementation

The following must be confirmed in the next task before A-02 onward:

1. Exact platform/control-plane database context and connection provider available to EAOS.Host for Studio product-owned authoring data.
2. Existing persistence patterns for versioned Studio theme catalogue endpoints, including backend implementation and authorization.
3. Whether a suitable existing platform catalogue service/schema can be extended without conflating plugin metadata, themes or tenant website content.
4. Existing authorization policy/role identifiers for EAOS employee-only authoring.
5. Host DI and endpoint registration conventions for a new Studio catalogue application service.
6. Existing test projects/fixtures for Host endpoints, SQL persistence, tenant database boundaries and Studio frontend API.
7. Website section composition compatibility and migration path for adding element ID/version references while preserving existing section schema/content.
8. Published website runtime resolution location and cache/invalidation/version-pinning strategy.

If the platform persistence owner cannot be established from source, stop and request Owner direction rather than creating an arbitrary database context or reusing tenant storage.

## 10. Recommended implementation sequence after architecture approval

| Phase | Scope | Exit condition |
|---|---|---|
| A1 | Architecture/persistence/authorization discovery | Confirmed platform DB owner, API host, auth policy, tenant composition consumer and runtime resolver |
| A2 | Versioned metadata contract | Owner-approved schemas and lifecycle |
| A3 | Static export allowlist and resolver | Exact root export mapping and negative tests |
| A4 | Persistence and application service | Migrations, repository/service tests, immutable versions |
| A5 | Authenticated catalogue API | Read/search and authorised authoring endpoints |
| A6 | Studio catalogue UI | Search, browse, detail and authoring lifecycle |
| A7 | Preview integration | Safe rendering of approved catalogue versions |
| A8 | Website composition/runtime integration | Pinned references, validation and published-only resolution |
| A9 | Compatibility, migration and release verification | Existing website content preserved; regression suite passes |

This sequence supersedes the static-only interpretation of A-01. It does not remove the original stop gates; it makes them explicit for the full runtime scope.

## 11. Scope exclusions

This architecture task does not implement:
- New UI elements or changes to existing components.
- Shared Lucide Icon API (planned under Batch E).
- Dialog accessibility or Navigation public API changes.
- New Visual Treatment engine or preset registry.
- Media upload/storage/gallery.
- Plugin catalogue/model changes.
- Changes to EAOS Core or shared engine responsibilities.
- Tenant-facing element authoring.
- Dynamic component imports or executable metadata.

## 12. Stage 2.9 completion record

- Verified branch head before work: `7ffb421b9c309444c2bce7e6604f7d47af0994f1`.
- Inspected public UI export/package boundary and compliance tests.
- Inspected Studio tenant schema, migration runner and tenant store.
- Inspected Host Studio tenant endpoints and tenant access boundary.
- Inspected plugin catalogue and platform authoring API separation.
- Inspected theme catalogue client contract and lifecycle conventions.
- Inspected website API and section/revision composition boundary.
- Identified canonical catalogue as Studio platform-owned data, distinct from tenant website composition.
- Source code changed: none.
- Tests/builds run: none.

**Stage 2.9 outcome:** Option 2 architecture discovery completed. The recommended owner is the DruChi Studio platform authoring capability, with canonical definitions in the platform/control-plane persistence boundary and tenant websites storing pinned references/configuration. Exact database context, authorization and published runtime resolver remain mandatory discovery gates before implementation.
