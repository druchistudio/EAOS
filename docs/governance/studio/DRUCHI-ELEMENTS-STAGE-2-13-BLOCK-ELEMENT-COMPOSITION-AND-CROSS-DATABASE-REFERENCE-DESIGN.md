# DruChi Elements — Stage 2.13 Block and Element Composition Contract, Ownership and Cross-Database Reference Design

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-13  
**Version:** 1.0  
**Status:** OR-13.1A/B and OR-13.2 through OR-13.4 Owner-approved; implementation authorized 2026-12-24 and in progress  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `9818df804dc38bf27d9ebf3a921171478a0fcaa8`  
**Governing decisions:** OR-11.1 through OR-11.5 — all Option A approved  
**Scope:** Documentation only; no source, test, schema, dependency or runtime changes

---

## 1. Purpose and design outcomes

This stage defines the ownership, identity, versioning, tenant composition payload and cross-database reference strategy for the approved hierarchy:

`Website → Page → Section → Block instance → Element instance`

The design must:
- Reuse the existing Admin Experience catalogue infrastructure in SaaSManagementDB.
- Add Element and Block as distinct canonical asset types without creating a parallel catalogue subsystem.
- Keep canonical definitions and lifecycle records in the platform database.
- Keep website-specific Block/Element instances in the tenant Studio database.
- Pin immutable published versions in website revision snapshots.
- Validate references across the platform/tenant database boundary without distributed transactions.
- Prevent retirement while active published website revisions reference a version.
- Preserve old website section/revision payload compatibility.
- Keep rendering bound to source-controlled `@eaos/ui` public exports, not arbitrary executable definitions.

## 2. Source baseline verified

### 2.1 Existing Admin Experience catalogue

Inspected:
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceModels.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs`
- `src/server/EAOS.Infrastructure/AdminExperience/AdminExperienceEntityConfiguration.cs`
- `src/server/EAOS.Host/PlatformFoundation/AdminExperienceEndpoints.cs`

Verified current asset types are Template, Theme and VisualTreatment. The existing catalogue already has:
- `saas.AdminExperienceAsset` and `saas.AdminExperienceVersion` persistence.
- Semantic version fields, schema/runtime compatibility, checksums and immutable version states.
- Draft/submitted/validated/published/deprecated/retired lifecycle.
- Scope and application policy.
- Audit records and ETag/row-version concurrency.
- Central catalogue service and server-side document validation.
- Read-only tenant selection APIs separated from platform catalogue authoring.

**Design consequence:** Extend these exact infrastructure patterns with Element and Block asset types and typed validators. Do not create `ElementCatalogueDbContext`, a separate Element database, or a second lifecycle implementation.

### 2.2 Existing Studio tenant composition

Inspected:
- `src/server/EAOS.DruChi.Studio/Domain/WebsiteContent.cs`
- `src/server/EAOS.DruChi.Studio/Domain/ContentRevision.cs`
- `src/server/EAOS.DruChi.Studio/Domain/PublishedWebsiteSnapshot.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs`
- `src/server/EAOS.DruChi.Studio/Persistence/Migrations/202612220001_InitialStudioTenantSchema.sql`
- `src/server/EAOS.Host/PlatformFoundation/StudioEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/StudioTenantDatabaseAccess.cs`

Verified:
- Section stores section type/schema/version/order/content JSON.
- SectionComposition currently stores optional VisualTreatment and InteractionPreset references.
- ContentRevision stores immutable JSON snapshot and state.
- PublishedWebsiteSnapshot points to a specific page revision.
- No first-class Block entity/table was verified.
- Current section API does not accept typed Block or Element references.

### 2.3 Existing component boundary

The public `@eaos/ui` root export `src/shared/frontend/ui/src/index.ts` is the component allowlist boundary. Existing elements, including canonical Lookup and protected DataTable, must be consumed through approved exports and preserve their established contracts. Engines remain owners of data flow and lifecycle.

---

## 3. Ownership model

### 3.1 Platform-owned canonical definitions

Canonical reusable definitions live in SaaSManagementDB, schema `saas`, through the existing Admin Experience asset/version infrastructure.

| Asset type | Canonical owner | Purpose |
|---|---|---|
| Element | EAOS platform catalogue | Typed atomic presentation component definition |
| Block | EAOS platform catalogue | Reusable composition definition containing ordered Element slots/instances |
| Template | EAOS platform catalogue | Website/page composition starting point |
| Theme | EAOS platform catalogue | Design tokens/theme definition |
| VisualTreatment | EAOS platform catalogue | Presentation treatment |
| InteractionPreset | Existing governed catalogue only if already implemented as such; otherwise remains a separately designed asset type | Reusable interaction configuration |

Block definitions are platform-owned and reusable across tenants. A Block definition is not a tenant's live page instance.

### 3.2 Tenant-owned composition instances

Tenant Studio database owns:
- Website, Page and Section instances.
- Block instance placements and instance-specific configuration.
- Element instance values and ordering within a Block.
- Draft and immutable content revisions.
- Published page-to-revision pointers.

Tenant records reference canonical Block and Element versions. They never become owners of canonical definitions.

### 3.3 Source-owned executable mapping

A source-controlled registry maps approved export identifiers to exact `@eaos/ui` root exports and typed property adapters.

Example conceptual mapping:

| Export identifier | Static target | Adapter responsibility |
|---|---|---|
| `eaos.ui.Button` | `Button` | Validate supported variant, size, label and action contract |
| `eaos.ui.Input` | `Input` | Validate input type and controlled value contract |
| `eaos.ui.DataTable` | `DataTable` | Only approved metadata-driven integration; preserve canonical DataTable contract |

The above is illustrative, not a statement that all listed components are already approved for public website composition. Each export must be explicitly allowlisted and compatibility-tested.

No catalogue document can specify arbitrary import paths, JavaScript, JSX, HTML, CSS, event handlers, scripts or dynamic module names.

---

## 4. Canonical asset identity and versioning

### 4.1 Stable asset identity

Each canonical asset has:
- `AssetId`: immutable GUID.
- `AssetType`: `Element` or `Block`.
- `AssetKey`: stable, unique key within the existing OwnerId/AssetType scope.
- `OwnerId`: platform owner scope used by existing Admin Experience catalogue.
- Name and description.

Do not use display name or mutable key as the foreign identity in tenant composition. Use immutable `AssetId`.

### 4.2 Immutable version identity

Each version has:
- `VersionId`: immutable GUID, primary pinning identifier.
- `AssetId`: canonical asset identity.
- Semantic version (major/minor/patch).
- Asset schema version.
- Runtime compatibility.
- Canonical document and checksum.
- Status and validation/publication/audit metadata.

**Tenant compositions must pin VersionId, not only semantic version text.** Semantic version is for display and compatibility; VersionId is the authoritative identity.

### 4.3 Asset type expansion

Extend:
- `AdminExperienceAssetTypes`
- URL segment mapping
- EF check constraints and indexes
- AdminExperience catalogue service routing/validation
- API authoring/read operations
- authorization permission checks
- test fixtures and migration model snapshot

Add `Element` and `Block` without changing existing Template, Theme and VisualTreatment document semantics. The existing Admin Experience validator must dispatch to dedicated Element/Block validators rather than applying unrelated template/theme rules.

### 4.4 Version lifecycle

Use the existing lifecycle as baseline:
- Draft → Submitted → Validated → Published
- Draft/Submitted/Validated may be rejected or returned to draft according to existing service policy.
- Published → Deprecated → Retired.

Published version documents remain immutable. New website composition may select only a Published version that is compatible with the consuming runtime and application scope. Existing published website revisions may continue to reference a Deprecated version. Retired versions must not be newly selected and cannot be retired while an active published revision references them.

The existing Admin Experience service's lifecycle, ETag, audit and separation-of-duties behavior must be reused. Any extension to support reference-aware retirement must be explicit and tested.

---

## 5. Element definition contract

An Element definition describes a single approved public component contract. It is not an executable component implementation.

### 5.1 Required fields

Conceptual document:

```json
{
  "schemaVersion": 1,
  "exportId": "eaos.ui.Button",
  "display": {
    "name": "Button",
    "category": "Actions",
    "description": "Triggers an approved user action."
  },
  "compatibility": {
    "uiPackage": "@eaos/ui",
    "runtimeMin": "1.0.0",
    "runtimeMaxMajor": 1
  },
  "properties": {
    "type": "object",
    "additionalProperties": false,
    "properties": {
      "content": { "type": "string", "minLength": 1, "maxLength": 120 },
      "variant": {
        "type": "string",
        "enum": ["default", "secondary", "outline", "ghost", "success", "danger", "info"]
      },
      "size": { "type": "string", "enum": ["sm", "md", "lg"] },
      "disabled": { "type": "boolean" },
      "type": { "type": "string", "enum": ["button", "submit", "reset"] }
    },
    "required": ["content"]
  },
  "slots": []
}
```

The initial implemented adapter is intentionally limited to the source-controlled `@eaos/ui` root export `Button` (`eaos.ui.Button`). Its adapter contract uses `content`, `variant`, `size`, `disabled` and `type`; the server validator rejects unknown properties and any unregistered export. Additional public exports require an explicit typed adapter and matching server schema before they can be published.

### 5.2 Restricted property schema

Allowed JSON Schema subset should include only the constructs required by the property editor and runtime adapter, such as:
- object, array, string, number, integer, boolean, null where explicitly needed;
- properties, required, items;
- enum, const;
- minimum/maximum, minLength/maxLength, pattern only where safe and bounded;
- minItems/maxItems;
- additionalProperties fixed to false for object contracts;
- explicit defaults only when safe and deterministic.

Reject:
- `$ref` to remote or untrusted documents;
- arbitrary `$schema` dialect extensions;
- `$dynamicRef`, `$recursiveRef`, executable annotations;
- arbitrary HTML, CSS, SVG or script payloads;
- event-handler properties or callback expressions;
- arbitrary URL-bearing resource properties unless an approved media/link adapter owns validation;
- unknown schema keywords.

Enforce byte size, nesting depth, collection count, string length and regex complexity limits.

### 5.3 Runtime adapter contract

For each allowlisted `exportId`, source code defines:
- Exact imported public export.
- Allowed property schema implementation.
- Safe property transformation.
- Accessibility requirements.
- Supported runtime/package compatibility.
- Render and error fallback behavior.

The catalogue cannot define adapter code. Property validation occurs on the server for persistence/publication and again at the runtime boundary as defense in depth.

---

## 6. Block definition contract

### 6.1 Block is a reusable platform asset

A Block is a named, versioned composition definition. It may be used by many websites and tenants. It is not itself an Element and does not replace Section.

Block definition responsibilities:
- Define ordered child slots containing either a pinned Element version or a pinned nested Block version.
- Support multiple levels of BlockVersion → BlockVersion composition within the governed depth limit.
- Define layout and responsive composition data using approved structured tokens.
- Define allowed child Element types/versions or compatibility constraints.
- Define safe defaults and property mappings.
- Define Block-level accessibility/semantic requirements.
- Declare runtime compatibility.

Block definitions must not contain executable code or arbitrary markup.

### 6.2 Block document example

```json
{
  "schemaVersion": 1,
  "display": {
    "name": "Call to Action",
    "category": "Marketing"
  },
  "layout": {
    "kind": "stack",
    "gapToken": "space-4",
    "responsive": {
      "small": "stack",
      "large": "row"
    }
  },
  "slots": [
    { "id": "title", "allowedChildTypes": ["Element"], "minItems": 1, "maxItems": 1 },
    { "id": "action", "allowedChildTypes": ["Element"], "minItems": 1, "maxItems": 1 }
  ],
  "children": [
    {
      "slotId": "title",
      "order": 10,
      "element": {
        "assetId": "11111111-1111-1111-1111-111111111111",
        "versionId": "22222222-2222-2222-2222-222222222222"
      },
      "propertyDefaults": {
        "text": "Ready to get started?"
      }
    },
    {
      "slotId": "action",
      "order": 20,
      "element": {
        "assetId": "33333333-3333-3333-3333-333333333333",
        "versionId": "44444444-4444-4444-4444-444444444444"
      },
      "propertyDefaults": {
        "label": "Contact us"
      }
    }
  ]
}
```

The GUIDs are illustrative placeholders. Each Block must declare typed slots with allowed child asset types and cardinality before listing children. Every child must reference one declared slot, and its pinned asset type must be allowed by that slot.

### 6.3 Block-to-Element references

A Block version document may pin exact Element versions and nested Block versions. This creates a canonical, version-specific dependency graph:
- BlockVersion → ElementVersion.
- BlockVersion → BlockVersion.

**Owner-approved OR-13.1B:** Multi-level BlockVersion → BlockVersion nesting is supported in v1. The graph is finite, bounded and acyclic; this is not unrestricted recursive composition.

On Block validation/publication:
- Every referenced Element/Block version must exist, match its declared asset type and be Published and eligible for new dependency use.
- Runtime compatibility and owner/application scope must be satisfied at every graph edge.
- The complete transitive dependency graph must be acyclic; reject direct and indirect cycles.
- Enforce a configurable maximum Block nesting depth, a hard platform ceiling, per-Block child limits and total expanded dependency limits before recursive expansion.
- Property defaults and slot overrides must validate against the exact pinned child version schema.
- Required slots must be satisfied; child type constraints must match the slot contract.
- Dependency closure and checksums must be deterministic and complete.

A published Block version is immutable. Changing any direct or transitive dependency requires publishing a new Block version. A new parent version must pin the exact child Block/Element versions it was validated against.

### 6.4 Nested Block contract — Owner approved

OR-13.1A — Canonical Block definitions remain platform-owned; tenant Block instances and permitted overrides remain tenant-owned.

OR-13.1B — Multiple levels of nested Blocks are supported in v1. The following controls are mandatory:
- Each Block slot declares allowed child asset types and, where required, compatibility constraints.
- A Block child reference pins exact AssetId and VersionId; no floating/latest references.
- A cycle-detection pass runs against the complete version graph during Block validation/publication and tenant revision preparation.
- The resolver tracks the active traversal path to reject cycles and separately tracks visited version IDs to deduplicate dependency inventory without suppressing legitimate repeated placements.
- Nesting depth is measured from a Section placement to the deepest Block; the initial proposed default is 8 Block levels, with a hard platform ceiling of 16. The effective configured limit may be lower and cannot exceed the hard ceiling.
- Total expanded nodes, child count, manifest bytes, traversal work and catalogue batch size are bounded independently of depth.
- Repeated use of the same Block version in separate branches is allowed when it does not form a cycle; each placement retains a distinct instance identity.
- Validation errors identify the composition path and offending AssetId/VersionId without exposing cross-tenant catalogue details.
- Rendering consumes a pre-expanded immutable manifest and does not perform unbounded recursive catalogue calls.

The numeric limits are proposed defaults for profiling and confirmation in implementation design; the architectural requirement for bounded depth and cycle prevention is approved. This replaces the former no-nested-Blocks recommendation.

---

## 7. Tenant composition contract

### 7.1 Identity model

A tenant composition instance must distinguish:
- `instanceId`: unique ID for the placed Block or Element instance.
- `assetId`: stable canonical asset identity.
- `versionId`: exact immutable published version.
- `properties`: validated instance-specific values.
- `sortOrder`: deterministic order.
- `slotId`: Block child slot identity where applicable.

Do not identify a placed instance by asset ID alone; the same Element or Block can appear multiple times with different properties.

### 7.2 Proposed versioned section composition JSON

```json
{
  "compositionSchemaVersion": 1,
  "blocks": [
    {
      "instanceId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "assetId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      "versionId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
      "sortOrder": 10,
      "properties": {},
      "elements": [
        {
          "instanceId": "dddddddd-dddd-dddd-dddd-dddddddddddd",
          "slotId": "title",
          "assetId": "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
          "versionId": "ffffffff-ffff-ffff-ffff-ffffffffffff",
          "sortOrder": 10,
          "properties": {
            "text": "Welcome"
          }
        }
      ]
    }
  ]
}
```

This is a conceptual wire example. It does not prescribe that Block definition children and tenant element instances must be duplicated in this exact shape. The final contract should choose one source of truth:
- Block definition provides child slot/Element version defaults.
- Tenant Block instance stores only instance overrides and optional supported visibility/ordering overrides.
- The revision snapshot stores the resolved, deterministic composition needed by the renderer, including pinned dependency versions.

Avoid storing two conflicting copies of the same child list. Canonical Block definitions remain in SaaSManagementDB; tenant composition stores Block instance identity, pinned BlockVersionId and instance override values. The published revision may carry a normalized render manifest generated by the server.

### 7.3 Recommended normalized render manifest

At revision creation/publication, the server resolves canonical Block definitions and expands their Element dependencies into an immutable normalized manifest. Example shape:

```json
{
  "compositionSchemaVersion": 1,
  "sections": [
    {
      "sectionInstanceId": "section-guid",
      "sortOrder": 10,
      "blocks": [
        {
          "instanceId": "block-instance-guid",
          "assetId": "block-asset-guid",
          "versionId": "block-version-guid",
          "elements": [
            {
              "instanceId": "element-instance-guid",
              "assetId": "element-asset-guid",
              "versionId": "element-version-guid",
              "exportId": "eaos.ui.Button",
              "properties": { "label": "Learn more" }
            }
          ]
        }
      ]
    }
  ]
}
```

This normalized manifest is data-only. It contains no executable component path. `exportId` is checked against the runtime's static allowlist. It provides deterministic rendering even if a future Block version is published.

### 7.4 Draft composition versus published revision

- Draft authoring state may store references to currently published canonical versions.
- Before a revision is approved/published, server resolves all references and produces the normalized manifest.
- The manifest and canonical version pins are persisted in `ContentSnapshotJson`.
- PublishedWebsiteSnapshot points to that exact revision.
- Public runtime renders the revision manifest, never mutable current Section/Block records.
- A newer catalogue version never silently upgrades an existing published website.

---

## 8. Cross-database reference architecture

### 8.1 Database ownership

| Data | Database | Schema/owner |
|---|---|---|
| Canonical Element/Block asset and version | SaaSManagementDB | Existing `saas.AdminExperienceAsset`, `saas.AdminExperienceVersion` |
| Canonical dependency references | SaaSManagementDB | Version document and validated reference records/index |
| Website/Page/Section | Tenant Studio DB | `studio` |
| Block/Element placement and overrides | Tenant Studio DB | `studio` composition/revision payload |
| ContentRevision and published pointer | Tenant Studio DB | `studio` |
| Cross-tenant published-reference inventory | SaaSManagementDB | New platform-owned reference index/projection |

Never add a SQL foreign key from a tenant database to SaaSManagementDB. Never assume cross-database transaction support or a distributed transaction.

### 8.2 Request-time validation

Recommended flow:

1. Authenticate and authorize the actor through existing EAOS identity/Host boundary.
2. Resolve the tenant and application instance through the existing trusted tenant resolver.
3. Validate website/page/section ownership against the tenant database.
4. Send the proposed Block/Element references and property values to a platform catalogue validation service.
5. Resolve exact immutable VersionIds, scope, status, compatibility and checksums.
6. Validate Block dependency closure and Element property schemas.
7. Return a bounded, signed/opaque or otherwise integrity-protected validation result containing resolved version IDs/checksums and an expiry/validation token if required.
8. Persist the draft composition in the tenant database.
9. Before approval/publication, repeat validation and generate the normalized revision manifest.
10. Publish the revision and update the tenant published pointer only after all validation succeeds.

Do not keep a tenant SQL transaction open while making network/platform catalogue calls. Use a two-phase application workflow with revalidation and optimistic concurrency.

### 8.3 Failure semantics

Fail closed for new compositions/publications when:
- SaaSManagementDB is unavailable.
- Version ID cannot be resolved.
- Version is not Published or is Retired.
- Application/owner scope does not allow use.
- Runtime compatibility fails.
- Block dependency is missing, invalid or retired.
- Property validation fails.
- Validation token/checksum is stale.
- Cross-database reference index is unhealthy where required for retirement guarantees.

Existing published pages should continue rendering from their immutable manifest and pinned version resources during a temporary catalogue outage, subject to runtime's locally deployed static export compatibility and immutable document availability. Public runtime must not require a live catalogue round-trip for every page request.

### 8.4 Cache behavior

- Cache immutable published canonical version documents by VersionId and checksum.
- Never cache mutable draft documents as public runtime assets.
- Cache keys include VersionId, checksum and runtime compatibility identity.
- Published website cache keys include PublishedWebsiteSnapshot/RevisionId.
- Publication pointer update invalidates or changes the page's published cache key.
- Do not use AssetKey or semantic version alone as cache identity.
- Retired version content may remain readable for audit/reference verification; retirement blocks new use and is only allowed when no active published references remain.

---

## 9. Cross-tenant published-reference tracking and retirement

### 9.1 Why a platform reference index is required

Tenant databases are physically separate. The SaaSManagementDB cannot enforce a relational foreign key to every tenant's ContentRevision. Retirement must not rely on a manually maintained count or a single cross-database SQL query.

Use a platform-owned **published reference registry/projection** in SaaSManagementDB. This registry records the canonical versions referenced by each active published revision, with tenant and application instance identity.

The registry is a reference index, not the source of truth for website content. Tenant published revisions remain authoritative.

### 9.2 Reference record identity

Proposed record fields:
- ReferenceRecordId.
- TenantId.
- ApplicationInstanceId.
- WebsiteId.
- PageId.
- PublishedSnapshotId.
- RevisionId.
- AssetType (Block/Element).
- AssetId.
- VersionId.
- ReferenceRole (DirectBlock, ExpandedElement, BlockDependency).
- ManifestChecksum.
- PublishedAtUtc.
- RegistryState (Active, Releasing, Released, ReconciliationRequired).
- Source event/idempotency key.
- Created/updated timestamps.

Unique/idempotency key should include application instance, PublishedSnapshotId, VersionId and ReferenceRole (and instance identity if multiple occurrences must be tracked). A separate aggregate distinct-version view can optimize retirement checks.

### 9.3 Publish protocol — safe ordering

A cross-database transaction cannot atomically update tenant publication and platform reference registry. Use a durable outbox and conservative state machine.

**Recommended publication protocol:**

1. Tenant Host validates the candidate revision and resolves exact canonical dependencies.
2. Tenant transaction persists:
   - Approved revision.
   - Pending publication intent/outbox record with revision ID, snapshot ID, manifest checksum and full reference set.
   - No public pointer change yet.
3. Platform reference service idempotently registers the new revision's references as **Pending/Reserved**. Pending references block retirement.
4. Tenant transaction verifies the pending intent and atomically updates PublishedWebsiteSnapshot to the new revision; marks local outbox event as committed.
5. Platform registry marks new references Active and old published snapshot references Releasing/Released only after the tenant publication pointer is confirmed.
6. Reconciliation worker repairs interrupted steps by comparing tenant authoritative PublishedWebsiteSnapshot and revision manifests against registry records.
7. Any uncertainty leaves references in Pending/ReconciliationRequired and blocks retirement.

This ordering prioritizes preventing premature retirement. It may temporarily retain extra references after a failed publication, which is safe and can be reconciled.

### 9.4 Retirement protocol

A version can be retired only when:
- It is Deprecated.
- No active published reference exists.
- No pending/reserved publication references exist.
- No unresolved/reconciliation-required reference records exist.
- The reference registry has completed a successful reconciliation within the defined freshness window.
- Canonical dependency rules also permit retirement (e.g. a BlockVersion must account for its Element dependencies).

Retirement should:
1. Acquire a per-VersionId retirement lease/serialization token in SaaSManagementDB.
2. Block new reference reservations for the target version.
3. Check active, pending and unresolved references.
4. If any exist, reject retirement with a conflict and actionable reference summary (without exposing tenant data to unauthorized callers).
5. If none exist and reconciliation is fresh, transition to Retired and append audit event.
6. Release lease.

All publish/reference registration paths must honor the retirement lease. If reference index is stale/unavailable, retirement is denied.

### 9.5 Reconciliation

A background reconciliation process must:
- Enumerate known Studio application instances from authoritative platform instance inventory.
- Resolve each tenant database only through existing trusted Host tenant database access/provisioning boundaries.
- Read current PublishedWebsiteSnapshot pointers and referenced ContentRevision manifests.
- Recompute distinct canonical version references.
- Upsert missing registry records.
- Mark stale registry records for release only after confirming absence from authoritative published pointers.
- Record scan watermark, per-instance completion and failures.
- Keep retirement disabled if any eligible instance has not been reconciled or cannot be inspected.

The reference registry is a safety mechanism. It cannot claim global completeness if any tenant DB was skipped or inaccessible.

### 9.6 Dependency reference closure

BlockVersion pins ElementVersion dependencies. Retirement must account for:
- Published website directly referencing a BlockVersion.
- Published website normalized manifest referencing expanded ElementVersions.
- Published BlockVersion depending on an ElementVersion, even before tenant website use, if policy requires dependency integrity.

Recommended initial policy:
- A BlockVersion cannot be published if any dependency is not Published.
- ElementVersion deprecation is allowed but retirement is blocked while any non-retired BlockVersion depends on it or any published website revision references it.
- BlockVersion retirement is blocked while any published website revision references it.
- A new BlockVersion is required to update dependency pins.

This preserves reproducible Block versions and prevents breaking published Blocks.

---

## 10. API and service boundary proposal

No endpoint is implemented by this design. The following is a proposed responsibility split.

### 10.1 Platform catalogue API (SaaSManagement.Host)

Canonical asset authoring and lifecycle:
- Create/list/get Element and Block assets.
- Create/update draft versions.
- Submit/validate/publish.
- Read immutable published version documents.
- Deprecate/retire with reference guard.
- Validate a proposed set of tenant composition references.
- Register/release published references through authenticated Host-to-Host service identity.
- Query reference status for authorized catalogue administrators/auditors.

Reuse existing Admin Experience API/service, authorization and persistence patterns. Keep tenant-facing catalogue selection read-only.

### 10.2 Tenant Studio Host API (EAOS.Host)

Tenant composition:
- Add/update/remove Block instances within a Section.
- Update approved Element instance property overrides where allowed by Block slots.
- Create content revisions.
- Validate and publish revision.
- Read website/page/revision and published pointer under the existing tenant boundary.

Existing Studio endpoints remain the tenant API owner. Platform catalogue authoring must not be added to tenant routes.

### 10.3 Public website runtime

Separate public runtime boundary to be discovered/designed:
- Resolve incoming verified host to an application instance and website.
- Read published pointer and exact revision snapshot from tenant database.
- Validate snapshot integrity and compatibility.
- Render normalized manifest through static allowlisted exports and adapters.
- Never render draft content.
- Never accept a component import path from tenant content.
- Return safe fallback/diagnostic behavior without exposing tenant internals.

The public renderer and host/domain resolver were not verified in the inspected source tree. This document does not claim they exist.

---

## 11. Backward compatibility and migration

### 11.1 Existing data

Existing Section content and CompositionJson payloads must remain readable. Do not reinterpret legacy fields as Block or Element identifiers.

### 11.2 Versioned payload reader

Introduce a versioned composition reader:
- Missing `compositionSchemaVersion` means legacy schema version 0.
- Version 0 reads current SectionContentJson and VisualTreatment/InteractionPreset CompositionJson exactly as today.
- Version 1 reads typed Block instance and Element instance references.
- Unknown future versions fail safely with a controlled unsupported-composition response.
- A migration to version 1 is explicit and revision-producing; never silently mutate published historical revisions.

### 11.3 Additive platform migration

Extend the existing Admin Experience asset type constraints to allow Element and Block. Preserve all existing rows and checksums. No parallel tables are recommended for the first implementation because existing generic asset/version rows already model lifecycle and typed document storage.

If dedicated typed relational dependency tables are added, they must be additive and serve integrity/query optimization, while canonical version documents remain immutable.

### 11.4 Tenant migration

Add only the minimum schema needed for:
- Composition schema version if not embedded in JSON.
- Durable publication outbox/idempotency record.
- Optional normalized reference metadata if query/performance requires it.

Avoid a premature full relational Element/Block graph schema when versioned JSON snapshots are sufficient for rendering and audit.

### 11.5 No destructive conversion

- Do not delete or rewrite existing sections.
- Do not auto-convert legacy JSON.
- Do not change current Theme/Template/VisualTreatment contracts.
- Do not change Form/List/Navigation/Entity Workspace engines.
- Do not change DataTable or Lookup.
- Do not introduce an unapproved UI framework, renderer or component registry.

---

## 12. Security, governance and operational constraints

- Only authorized EAOS employees can author canonical assets.
- Author, Reviewer and Publisher separation follows approved OR-11.2; exact role-to-permission mapping must use verified existing SMP identity claims and must not be guessed.
- Authors cannot publish their own submission.
- Tenant users can compose only published, application-scoped Block/Element versions.
- Server validates all tenant-supplied references and property values.
- Catalogue documents are data only.
- Static export allowlist is maintained in source.
- Runtime does not execute catalogue-authored content.
- All authoring, validation, publication, deprecation, retirement and reference lifecycle events are audited.
- Cross-tenant reference APIs reveal no unauthorized tenant identifiers or content.
- Reference registration is authenticated, idempotent and replay-safe.
- Use tenant boundary resolution already owned by EAOS.Host; never accept a connection string or database name from a client.
- Enforce payload size/depth/count limits and bounded rendering complexity.

---

## 13. Test strategy and acceptance criteria

### 13.1 Catalogue domain and persistence
- Element and Block are accepted as new asset types.
- Existing Template/Theme/VisualTreatment tests and persisted data remain compatible.
- Published versions are immutable.
- VersionId identity and checksum remain stable.
- Element schema rejects unknown/executable/unsafe properties.
- Block schema rejects invalid dependency graphs, unresolved Element versions and unsupported nesting.
- Application scope and runtime compatibility are enforced.

### 13.2 Tenant composition
- Multiple Block instances may reference the same BlockVersion with distinct properties.
- Element instance identity is distinct from canonical Element identity.
- Slot constraints and property overrides are validated.
- Cross-tenant/cross-website ownership is rejected.
- Revision manifest captures exact pinned Block/Element VersionIds.
- Legacy composition payloads continue to read unchanged.

### 13.3 Cross-database consistency
- Publication reservation is idempotent.
- A pending reference blocks retirement.
- Failed tenant publication leaves conservative pending references.
- Reconciliation repairs interrupted publication steps.
- Failed/incomplete tenant scans block retirement.
- Retirement lease serializes against new reference reservations.
- A version with active, pending or unresolved references cannot retire.
- Released references do not block retirement after authoritative pointer confirmation.

### 13.4 Public runtime
- Only published pointer/revision is rendered.
- Runtime renders exact manifest and pinned version IDs.
- No dynamic imports or arbitrary executable data.
- Catalogue outage does not break rendering of already validated immutable manifests where runtime assets are available.
- Unknown schema/runtime compatibility fails safely.
- Publishing a new version does not change existing website output.

### 13.5 Existing regressions
- Studio website/page/revision API tests.
- Studio domain and persistence tests.
- Admin Experience catalogue, validator, storage and identity tests.
- Host tenant isolation tests.
- Element public export boundary tests.
- DataTable and Lookup compatibility tests.
- Form/List/Navigation/Entity Workspace ownership tests.

No tests/builds were run in this documentation-only stage.

---

## 14. Implementation sequence proposed

1. **Stage 2.14 — Element/Block Catalogue Contract and Validator Specification**
   - Exact typed document contracts and schema allowlist.
   - Asset type extension points and lifecycle behavior.
   - Static export registry and compatibility policy.
2. **Stage 2.15 — Tenant Composition and Revision Manifest Specification**
   - Version 0/1 payload schemas.
   - Block instance and Element override semantics.
   - Normalized published render manifest.
3. **Stage 2.16 — Cross-Database Reference Registry and Publication Protocol Specification**
   - Platform reference records.
   - Tenant outbox and idempotent registration.
   - Reconciliation and retirement lease.
4. **Stage 2.17 — API, Authorization and Public Runtime Integration Specification**
   - Platform and tenant API ownership.
   - Service-to-service identity.
   - Public host resolution and renderer contract.
5. **Stage 2.18 — Implementation Task Breakdown and stop gates**
   - Ordered implementation tasks, files, migrations, tests and acceptance criteria.
   - No code until explicitly authorized.

These are proposed stages, not existing implementation commitments. Owner can approve/reorder or combine them.

---

## 15. Decisions and unresolved gates

The following directions are recommended within the approved architecture:

| Item | Recommendation | Reason |
|---|---|---|
| Block ownership | Platform-owned canonical Block asset; tenant-owned Block instances | Reuse and governance |
| Nested Blocks | Support multiple levels in v1 with strict depth, cycle and expansion constraints | Reusable composition without unbounded recursion |
| Version pin | Immutable VersionId | Deterministic render |
| Composition storage | Versioned JSON with normalized immutable revision manifest | Compatible with current snapshot architecture |
| Cross-DB consistency | Tenant outbox + platform reference registry + reconciliation | No distributed transaction |
| Retirement | Deny when registry stale, incomplete or any pending/active reference exists | Fail-safe |
| Public render | Static export allowlist and immutable revision manifest | No arbitrary execution |

Owner confirmation status:
1. **OR-13.1A — Approved:** Platform-owned canonical Block definitions; tenant-owned Block instances and permitted overrides.
2. **OR-13.1B — Approved:** Multi-level nested Blocks in v1 with bounded depth, cycle prevention, typed slots, exact immutable version pins and transitive dependency validation.
3. **OR-13.2 — Approved:** Server-generated normalized render manifest embedded in the immutable ContentRevision snapshot, with exact transitive Block/Element version pins.
4. **OR-13.3 — Approved:** Platform reference registry and mandatory reservation protocol in SaaSManagementDB, tenant transactional outbox, idempotent at-least-once full-state events and periodic authoritative reconciliation.
5. **OR-13.4 — Approved:** Fail-closed retirement; stale, incomplete, unreachable, restored-but-unreconciled tenant inventory or unresolved events/reservations block retirement. Retirement is permitted only after complete fresh evidence proves no active published reference remains.

The publication reservation protocol is mandatory: reservation creation and retirement-gate acquisition must serialize for every exact VersionId, and multi-version reservations must be atomic. The former no-nested-Blocks recommendation is superseded by Owner Decision Record EAOS-DRUCHI-ELEMENTS-OWNER-DECISION-003. OR-13.2 through OR-13.4 are recorded in Owner Decision Record EAOS-DRUCHI-ELEMENTS-STAGE-2-16-OWNER-DECISION-RECORD. The five Stage 2.11 decisions remain binding.

---

## 16. Completion record

- Verified branch head before work: `9818df804dc38bf27d9ebf3a921171478a0fcaa8`.
- Re-inspected existing Admin Experience models, service, validator, persistence configuration and Host API.
- Re-inspected Studio tenant composition and publication architecture through Stage 2.12 evidence.
- Defined canonical ownership, Block/Element versioning, tenant instance identity, pinned references and normalized manifest.
- Defined cross-database publication/reference/retirement safety protocol.
- Defined backward compatibility, API ownership, security and test acceptance criteria.
- Source changes: none.
- Tests/builds: not run.

**Stage 2.13 outcome:** The target architecture and OR-13.1A/B through OR-13.4 decisions are approved. Implementation authorization was granted on 2026-12-24; execution is tracked in Stage 2.18.
