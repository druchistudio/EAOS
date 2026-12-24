# DruChi Elements — Stage 2.15 Tenant Composition and Revision Manifest Specification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-15  
**Version:** 1.0  
**Status:** OR-13.1A/B and OR-13.2 through OR-13.4 Owner-approved architecture; implementation authorized 2026-12-24 and in progress  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `dac51dd7ac81982fa9d302ede6eecaebd90d0e84`  
**Governing decisions:** OR-11.1 through OR-11.5 and OR-13.1A/B through OR-13.4 approved  
**Related design:** Stage 2.13 and Stage 2.14  
**Scope:** Documentation only; no source, tests, schema, dependency or runtime changes

---

## 1. Purpose

This specification defines how a tenant Studio database represents website composition using platform-owned, versioned Block and Element catalogue assets, and how the platform resolves that editable composition into an immutable revision manifest for publication and public rendering.

The governed hierarchy is:

`Website → Page → Section → Block instance → (nested Block instances at multiple levels and/or Element instances)`

The contract must:
- Keep canonical Element and Block definitions in the existing platform Admin Experience catalogue in SaaSManagementDB.
- Keep tenant-owned website/page/section composition and instance overrides in the tenant Studio database.
- Pin exact immutable Block and Element versions.
- Preserve existing section content and revision compatibility.
- Resolve platform-owned definitions without cross-database foreign keys or distributed transactions.
- Persist a deterministic, data-only render manifest in the immutable content revision.
- Ensure public rendering reads the published revision snapshot, not mutable authoring records or latest catalogue versions.
- Provide reference evidence for safe deprecation and retirement.
- Keep rendering restricted to source-controlled, statically allowlisted `@eaos/ui` exports.

This document specifies the data contract and workflow. Implementation authorization is recorded separately and was granted on 2026-12-24; execution is tracked in Stage 2.18.

## 2. Verified baseline and constraints

The Stage 2.13 and 2.14 designs establish the following baseline:

### 2.1 Platform-owned canonical catalogue
- Canonical Element and Block definitions are platform-owned assets in the existing Admin Experience catalogue.
- The existing catalogue provides asset/version identity, semantic version, schema/runtime compatibility, checksum, lifecycle, scope, audit and concurrency patterns.
- Tenant references use immutable `AssetId` and `VersionId`; names and keys are display/lookup values only.
- Published catalogue versions are immutable.
- Element and Block definitions contain data only and are validated by typed validators.
- Element binding is resolved through a source-owned static export/adapter registry.

### 2.2 Tenant Studio records
The inspected Studio domain includes WebsiteContent, ContentRevision and PublishedWebsiteSnapshot. Section records hold section type/schema/version/order/content JSON, and SectionComposition currently holds optional VisualTreatment and InteractionPreset references. A first-class Block persistence model was not verified in the Stage 2.13 baseline.

Accordingly, this specification introduces a proposed tenant composition contract. It does not claim the tenant Block/Element persistence model or manifest resolver is implemented.

### 2.3 Boundary constraints
- No tenant database foreign key to SaaSManagementDB.
- No client-supplied database identifiers or connection strings.
- No distributed transaction assumption.
- No arbitrary import path, HTML, CSS, JSX, script, event handler or executable expression in tenant composition or manifest.
- No direct changes to shared UI components, DataTable, Lookup, Form/List/Navigation/Entity Workspace engines or unrelated EAOS Core contracts.
- Existing legacy section/revision JSON must remain readable.
- Existing published revisions must remain renderable from their stored snapshot, without requiring mutable catalogue records to be re-resolved for ordinary page rendering.

## 3. Ownership and persistence

| Concern | Owner | Persistence location |
|---|---|---|
| Element definition/version | EAOS platform | SaaSManagementDB, existing Admin Experience catalogue |
| Block definition/version | EAOS platform | SaaSManagementDB, existing Admin Experience catalogue |
| Static export/adapter registry | EAOS source code | Source-controlled registry, deployed with runtime |
| Website, Page, Section | Tenant | Tenant Studio database |
| Block instance placement | Tenant | Tenant Studio database |
| Instance property overrides | Tenant | Tenant Studio database |
| Draft composition state | Tenant | Tenant Studio database |
| ContentRevision and immutable manifest | Tenant | Tenant Studio database |
| Published page-to-revision pointer | Tenant | Tenant Studio database |
| Cross-tenant version-reference inventory | Platform | Platform-owned reference registry/projection, designed in Stage 2.16 |

A tenant owns the placement and values of a Block instance, not the canonical Block definition. A tenant cannot edit a published platform Element/Block version in place.

## 4. Composition model

### 4.1 Entity relationships

- Website owns Pages.
- Page owns ordered Sections.
- Section owns ordered Block instances.
- Block instance references one exact published Block version.
- Block definition version declares ordered typed slots containing exact Element or nested Block version dependencies.
- Nested Block composition supports multiple levels in v1, subject to bounded depth and complete cycle detection.
- Element instance values are tenant-specific values associated with a declared Block slot and exact Element version.
- VisualTreatment and InteractionPreset references remain separately governed Section-level references unless a later approved contract explicitly allows them at Block/Element level.

The tenant composition must distinguish definition identity from placed instance identity. The same Block definition may be placed multiple times on a page with different instance properties and different instance IDs.

### 4.2 Canonical source of child structure

The canonical Block version owns:
- Slot IDs, ordering and allowed child asset types.
- Pinned Element or nested Block AssetId/VersionId pairs.
- The recursive child Block slot contracts, resolved by exact immutable versions.
- Required/optional slot semantics.
- Element property defaults.
- Approved layout structure and responsive composition data.

The tenant Block instance owns only:
- A unique instance ID.
- The exact Block AssetId/VersionId selected by the author.
- Tenant override values allowed by the Block/Element contract.
- Supported visibility/placement settings.
- Tenant-defined order within its Section.

The tenant does not duplicate the canonical Block's child definition as a second editable child list. The server recursively expands the Block definition and its pinned nested Block definitions during manifest resolution. This avoids two conflicting sources of child structure. Each placement receives a distinct instance path/identity; repeated use of one Block version in different slots is valid.

### 4.3 Instance override rules

Tenant overrides are partial values, not a replacement definition:
- An override may set only properties declared tenant-overridable by the exact Element version/Block contract.
- An override must validate against the exact pinned Element property schema.
- Unknown properties are rejected.
- A tenant cannot override `exportId`, `adapterId`, AssetId, VersionId, compatibility, schema version or canonical slot identity.
- A tenant cannot add an unregistered child, remove a required child, change a slot's Element version or rewire a Block dependency.
- Optional slot visibility/removal is allowed only if the canonical Block slot contract explicitly permits it.
- Defaults are applied deterministically: adapter/runtime defaults, then canonical Element defaults, then Block slot defaults, then permitted tenant overrides. The exact precedence must be implemented once in the resolver and recorded in tests.
- Null is not equivalent to omission unless the property schema explicitly permits null.

If an override is invalid, the composition save or revision validation fails with a path-specific issue. The system must not silently discard invalid properties.

## 5. Tenant composition document contract

### 5.1 Versioned envelope

New Block-based Section content uses an explicit composition envelope. Legacy Section content without this marker remains on its existing legacy interpretation path.

Proposed v1 shape:

```json
{
  "compositionSchemaVersion": 1,
  "blocks": [
    {
      "instanceId": "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa",
      "assetId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb",
      "versionId": "cccccccc-cccc-cccc-cccc-cccccccccccc",
      "sortOrder": 10,
      "overrides": {
        "heading": {
          "text": "Welcome to our store"
        }
      },
      "visibility": {
        "enabled": true
      }
    }
  ]
}
```

GUIDs are illustrative. A real composition record must use valid GUID values resolved against the current tenant and platform catalogue context.

### 5.2 Section composition fields

| Field | Type | Required | Contract |
|---|---|---:|---|
| compositionSchemaVersion | integer | yes | Exactly 1 for this contract |
| blocks | array | yes | Ordered Block instance records |
| instanceId | GUID | yes | Unique within the owning website/page composition scope |
| assetId | GUID | yes | Canonical Block AssetId |
| versionId | GUID | yes | Exact immutable Block VersionId |
| sortOrder | integer | yes | Bounded non-negative integer, unique within Section |
| overrides | object | no | Slot-keyed, schema-validated partial values |
| visibility.enabled | boolean | no | Defaults to true; only visibility, not authorization |

Unknown fields are rejected. If a property is omitted, its contract default applies. The server normalizes order deterministically and rejects duplicate instance IDs and duplicate sortOrder values in the same Section.

### 5.3 Override object

The `overrides` object is keyed by canonical Block slotId. Each slot override is validated against that slot's exact pinned child version. For an Element child it contains permitted Element properties; for a nested Block child it contains only the explicitly declared tenant-overridable properties/slot overrides exposed by that nested Block contract. It cannot rewire child AssetId/VersionId references.

Example:

```json
{
  "overrides": {
    "heading": {
      "text": "Welcome"
    },
    "action": {
      "label": "Shop now"
    }
  }
}
```

Rules:
- Slot keys must exist in the pinned Block version.
- Property keys must exist in the pinned Element version's restricted property schema.
- Values are validated after merging canonical defaults and tenant overrides.
- No tenant value can change a slot's Element reference.
- Slot override order is irrelevant and canonicalized by the resolver.
- The API must return structured validation errors with paths such as `blocks[0].overrides.heading.text`.

### 5.4 Optional direct Element placements

V1 does not permit direct Element placement as a sibling of Block instances inside Section composition. Element instances are defined through Block slots. This keeps the approved hierarchy unambiguous and prevents a second composition mechanism. Any future direct Element placement requires a new composition schema version and Owner approval.

## 6. Legacy section compatibility and migration

### 6.1 Compatibility principle

Existing Section content JSON and published ContentRevision snapshots must continue to work unchanged. Introducing compositionSchemaVersion must not reinterpret legacy JSON as Block composition.

### 6.2 Read behavior

- If the new composition marker is present and supported, use the v1 composition resolver.
- If the marker is absent, use the existing legacy Section content interpretation.
- If the marker is present but unsupported, return a controlled unsupported-schema error; do not fall back to legacy parsing.
- If a legacy payload happens to contain a property named `blocks` but has no composition marker, it remains legacy content.
- Existing SectionComposition VisualTreatment/InteractionPreset behavior is preserved unless explicitly migrated through a separate reviewed process.

### 6.3 Write behavior

- New authoring UI writes the v1 envelope only for Block-based composition.
- Editing a legacy section must not silently rewrite it to v1.
- Explicit conversion from legacy content to Block composition is a deliberate authoring operation that creates a new draft revision.
- Conversion must preserve the old published revision and provide a preview/validation step before publication.
- No destructive bulk migration is included in this specification.

### 6.4 Data migration

The preferred implementation is additive:
- Add a composition contract version discriminator or use the JSON envelope marker.
- Add dedicated tenant persistence only if the existing domain/persistence pattern requires it.
- Preserve existing columns and payloads.
- Do not add cross-database foreign keys.
- Do not rewrite historical ContentRevision snapshots.
- Any migration must be reversible or safely additive and must include tenant backup/restore and migration tests.

Whether Block instances are stored in normalized tenant tables or embedded in Section content JSON is an implementation decision to be made against current Studio persistence patterns. The wire contract above is authoritative; the physical storage choice must not change its semantics.

## 7. Revision snapshot and render manifest

### 7.1 Revision boundary

A ContentRevision is the immutable publication boundary. It must capture enough resolved data to render the exact approved page state without depending on mutable draft records or a future "latest" catalogue lookup.

The revision snapshot contains:
- Existing page/section content and metadata required by the legacy renderer.
- Composition schema version.
- Ordered Section and Block instance identities at every nesting level.
- Exact canonical Block and Element version pins, including the complete transitive dependency closure.
- Validated, resolved Element properties.
- Static exportId and adapter contract identifiers.
- Required compatibility and accessibility metadata.
- VisualTreatment/InteractionPreset pins where applicable under existing contracts.
- Manifest format/version and deterministic checksum.

The public renderer consumes the stored revision manifest. It must not resolve a Block key to the latest version on every request.

### 7.2 Proposed manifest envelope

```json
{
  "manifestSchemaVersion": 1,
  "websiteId": "website-guid",
  "pageId": "page-guid",
  "contentRevisionId": "revision-guid",
  "generatedAtUtc": "2026-12-24T00:00:00Z",
  "runtimeCompatibility": {
    "runtimeMin": "1.0.0",
    "runtimeMaxMajor": 1
  },
  "sections": [
    {
      "sectionInstanceId": "section-guid",
      "sectionType": "content",
      "sortOrder": 10,
      "legacyContent": null,
      "blocks": [
        {
          "instanceId": "block-instance-guid",
          "assetId": "block-asset-guid",
          "versionId": "block-version-guid",
          "versionChecksum": "SHA256-HEX",
          "sortOrder": 10,
          "layout": {
            "kind": "stack",
            "gapToken": "space-4"
          },
          "elements": [
            {
              "instanceId": "element-instance-guid",
              "slotId": "heading",
              "assetId": "element-asset-guid",
              "versionId": "element-version-guid",
              "versionChecksum": "SHA256-HEX",
              "exportId": "eaos.ui.Heading",
              "adapterId": "eaos.ui.Heading@1",
              "adapterContractVersion": 1,
              "properties": {
                "text": "Welcome to our store"
              },
              "accessibility": {
                "role": "heading",
                "level": 1
              }
            }
          ]
        }
      ]
    }
  ],
  "dependencies": [
    {
      "assetType": "Block",
      "assetId": "block-asset-guid",
      "versionId": "block-version-guid",
      "checksum": "SHA256-HEX"
    },
    {
      "assetType": "Element",
      "assetId": "element-asset-guid",
      "versionId": "element-version-guid",
      "checksum": "SHA256-HEX"
    }
  ]
}
```

This is a conceptual shape. Field names and optionality must be frozen by the implementation API contract before code is written. The example exportId is illustrative and does not approve that export for rendering.

### 7.3 Manifest data-only rule

The manifest must not contain:
- React component references or import paths.
- JavaScript, TypeScript, JSX or expressions.
- HTML/CSS/SVG or inline style.
- Event handler functions or arbitrary event names.
- Remote script, stylesheet or font references.
- Connection strings, tenant database identifiers or secrets.

It may contain only bounded structured data and stable identifiers resolved by the deployed runtime's static registry.

### 7.4 Manifest determinism

For equivalent source composition and identical pinned catalogue versions, manifest normalization must produce the same canonical payload and checksum, excluding explicitly non-semantic metadata such as generatedAtUtc.

Canonicalization requirements:
- Stable object-key ordering.
- Sections sorted by their persisted order and stable instance ID tie-breaker.
- Blocks sorted by sortOrder and instanceId at each composition level.
- Nested Block children expanded recursively in canonical slot order; Elements sorted by canonical Block child order, then slotId.
- Dependency closure includes every distinct transitive Block and Element version, deduplicated by AssetId/VersionId.
- Dependencies deduplicated and sorted by asset type, AssetId and VersionId.
- No reliance on database row return order.
- Explicit null/omitted semantics.
- Stable numeric and string serialization.
- Checksum computed over canonical manifest content excluding the checksum field itself and excluding non-semantic generated timestamp fields.

The implementation must define whether the checksum is SHA-256 over UTF-8 canonical JSON (recommended) and use one shared implementation. Never compute different checksums in API, worker and runtime code for the same manifest.

### 7.5 Snapshot persistence

The normalized manifest is stored as part of the immutable ContentRevision snapshot, or in an immutable manifest payload referenced by the revision with a checksum and immutable identity. The preferred v1 approach is to embed it in the revision snapshot to keep publication atomic within the tenant database.

If storage-size profiling requires a separate immutable payload, it must be created in the same tenant-database transaction as the revision and referenced by immutable ID/checksum. Do not put manifest payloads in an external store without an approved durability and restore design.

## 8. Draft-to-publication workflow

### 8.1 Authoring save

1. Authenticate actor and resolve tenant/application context through trusted EAOS services.
2. Load the tenant Website/Page/Section draft.
3. Parse and validate the tenant composition envelope.
4. Resolve referenced Block versions from the platform catalogue using trusted server-side platform access.
5. Recursively resolve every pinned nested Block and Element dependency; detect cycles using the active traversal path and enforce depth/node/dependency limits.
6. Validate asset type, OwnerId/scope, version status, checksums, runtime compatibility, binding registry status and property overrides.
7. Persist tenant draft composition with concurrency protection.
8. Return structured issues or the saved draft/ETag.

A draft may be incomplete only if the authoring workflow explicitly supports incomplete drafts. An incomplete draft cannot be approved for publication.

### 8.2 Revision preparation

1. Start from a consistent tenant draft state and expected ETag/row version.
2. Read all Section composition and legacy content.
3. Resolve canonical Block and Element versions in bounded batches.
4. Revalidate dependencies and tenant overrides.
5. Produce deterministic normalized manifest.
6. Validate all export/adapter bindings against the current deployed registry.
7. Validate runtime compatibility and application scope.
8. Compute manifest and revision checksums.
9. Persist a new immutable ContentRevision containing the snapshot and manifest.
10. Record exact version references for retirement accounting.

The manifest must be generated server-side. A client may request revision preparation but cannot submit an authoritative render manifest as trusted content.

### 8.3 Publication activation

- Publish/activate the new revision using the existing Studio publication workflow and tenant database concurrency model.
- Update PublishedWebsiteSnapshot (or its existing equivalent) to point to the exact revision.
- The revision and its manifest must already be durable before the published pointer changes.
- The pointer update is atomic within the tenant database.
- If pointer activation fails, the previous published revision remains active.
- A failed publication must not leave a publicly visible partial manifest.
- Audit the actor, website/page, revision, manifest checksum and outcome.

### 8.4 Public rendering

1. Resolve public website domain/subdomain to the tenant/application using the established host resolver.
2. Resolve the published page revision pointer.
3. Read the immutable ContentRevision snapshot and manifest.
4. Check manifest schema/runtime compatibility.
5. Resolve each exportId through the deployed static registry.
6. Validate manifest checksum/integrity according to the chosen cache policy.
7. Render from the manifest only.
8. Use controlled per-element/per-block fallback behavior for unsupported runtime binding or invalid data.
9. Do not query current catalogue versions to replace the revision's pinned versions.

A missing or invalid published revision must not cause the runtime to render draft data.

## 9. Cross-database consistency and failure handling

### 9.1 No distributed transaction

The platform catalogue and tenant Studio database are separate transaction boundaries. Revision preparation must treat platform reads as a bounded, validated input snapshot and commit the resulting manifest atomically in the tenant database.

A catalogue version cannot be edited after publication, so its document/checksum is stable. Lifecycle status and reference-policy state can change; therefore publication must recheck status and retirement eligibility immediately before activation.

### 9.2 Read snapshot and race handling

Recommended sequence:
- Resolve exact immutable version IDs and checksums.
- Build manifest from the retrieved immutable documents.
- Before activation, recheck that all referenced versions remain eligible for new publication and that the reference-retirement gate has not closed.
- If any dependency changed lifecycle state or policy, abort and require a fresh preparation.
- Never silently substitute a different version.

This sequence alone does not solve the cross-database race between final status check and tenant pointer activation. Stage 2.16 must specify the platform reference registry/reservation and reconciliation protocol. Until that protocol is approved and implemented, publication cannot claim a fully race-free retirement guarantee.

### 9.3 Failure outcomes

| Failure | Required behavior |
|---|---|
| Platform catalogue unavailable | Fail revision preparation; retain current published revision |
| Block/Element not found | Return path-specific reference error; do not publish |
| Dependency not Published | Reject new revision |
| Dependency Retired | Reject new revision |
| Owner/scope mismatch | Reject without revealing cross-tenant existence details |
| Checksum mismatch | Fail closed and audit |
| Export/adapter unavailable | Reject publication or runtime compatibility; never dynamically import |
| Invalid tenant override | Reject save/revision preparation |
| Manifest too large | Reject with bounded error; retain current published revision |
| Tenant DB commit fails | No revision/pointer activation |
| Published pointer update fails | Previous revision remains active |
| Runtime does not support manifest schema | Controlled unavailable/fallback response; never render draft |

No failure path may fall back to a mutable "latest" catalogue version.

## 10. Reference inventory and retirement interaction

Each published revision must provide a complete dependency closure:
- Block AssetId/VersionId/checksum.
- Every Element AssetId/VersionId/checksum expanded from each Block.
- Tenant identifier and application instance identifier in platform-owned reference inventory metadata.
- Website/Page/Section/ContentRevision identity.
- Manifest checksum and publication state.

Tenant revision snapshots are authoritative for rendering. The platform reference registry is the cross-tenant index used for retirement decisions and reconciliation; it is not a replacement for the revision snapshot.

On successful publication:
- A reference-set change is recorded for the new revision.
- The old active revision's references are not released until the new published pointer is confirmed.
- The reference registry must tolerate retries and idempotent replay.
- Deleting/unpublishing a website or replacing a revision must update reference state through the same protocol.
- Stale or incomplete reconciliation must block retirement, consistent with the proposed OR-13.4 direction.

Detailed outbox, acknowledgement, reservation, reconciliation and retirement-lock mechanics belong to Stage 2.16. This document defines the required data evidence and publication boundary, not that protocol's implementation.

## 11. API and authorization contract

The implementation should reuse existing Studio Host/API authorization and trusted tenant resolution. Do not create a separate identity or tenant-resolution mechanism.

Conceptual operations (route names are not fixed by this document):
- Read available published Blocks for an application/tenant policy.
- Read Block version details and permitted Element slot schemas.
- Save tenant composition draft.
- Validate draft composition.
- Prepare a content revision.
- Publish/activate a prepared revision.
- Read public published revision manifest.

Authorization principles:
- Tenant author/editor may modify tenant draft composition according to existing website permissions.
- Tenant publisher/reviewer may approve/publish according to existing Studio roles and policy.
- Tenant users cannot author canonical Element/Block definitions unless separately granted platform catalogue roles.
- Public anonymous website rendering may read only the active published revision.
- Catalogue dependency resolution uses server-held platform credentials/context; tenant callers never receive database credentials.
- APIs must enforce tenant ownership and application instance boundaries on every read/write.
- Return no cross-tenant existence disclosure for unauthorized references.

## 12. Limits and validation requirements

Proposed limits require profiling before implementation:

| Limit | Proposed v1 maximum |
|---|---:|
| Sections per page | 100 |
| Block instances per Section | 64 |
| Total Block instances per page | 500 |
| Element slots per Block definition | 64 |
| Total expanded Element instances per page | 2,000 |
| Override properties per Element instance | 64 |
| Composition JSON bytes per Section | 128 KB |
| Normalized manifest bytes per revision | 2 MB |
| Manifest dependency count | 2,000 |
| JSON depth | 24 |

Enforce limits before dependency fan-out and manifest serialization. Use bounded batch catalogue reads, cancellation and timeouts. Do not allow a tenant to amplify one request into unbounded platform catalogue calls.

Validation must cover:
- Schema version and unknown fields.
- GUID format and parent asset/version consistency.
- Unique instance IDs and deterministic ordering.
- Block version Published/non-Retired state at new publication.
- Recursive Block/Element dependency closure and type at every slot.
- Cycle detection and bounded multi-level nesting depth.
- Owner/application/tenant scope.
- Checksums and compatibility.
- Exact property schemas and permitted override fields.
- Required/optional slots.
- Static export/adapter allowlist.
- Manifest determinism and size.
- Legacy payload routing.
- Concurrency and stale draft detection.

## 13. Testing and acceptance matrix

Tests are required during implementation authorization; no tests were run for this design stage.

### 13.1 Tenant composition tests
- Valid v1 Section composition with one and multiple Block instances, including multiple nested levels.
- Direct and indirect Block dependency cycles are rejected.
- Nesting at the configured maximum depth is accepted; one level beyond the maximum is rejected.
- Repeated use of the same Block version in separate branches is accepted with distinct placement identities.
- Transitive dependency closure is complete and deduplicated.
- Same Block version placed twice with distinct instance IDs and overrides.
- Duplicate instance ID and duplicate sortOrder rejected.
- Unknown Block slot rejected.
- Unknown Element property rejected.
- Invalid property type/range/enum rejected.
- Required slot cannot be removed.
- Optional slot behavior follows canonical definition.
- Tenant cannot change AssetId/VersionId/exportId/adapterId.
- Unsupported composition schema fails closed.
- Legacy Section payload remains on legacy reader path.
- Legacy payload containing a `blocks` property is not misclassified.
- Explicit conversion creates a new draft revision and preserves old published revision.

### 13.2 Manifest tests
- Stable canonical output for equivalent composition input.
- Stable checksum independent of object property insertion order.
- Sections/Blocks/Elements ordered deterministically.
- Dependencies deduplicated and sorted.
- Manifest pins exact versions and checksums.
- No arbitrary component path or executable content can enter manifest.
- Manifest generation is server-side; client-supplied manifest is not trusted.
- Manifest size/depth/count limits enforced.
- Existing legacy revision snapshots remain renderable.

### 13.3 Publication and consistency tests
- Catalogue unavailable: publication preparation fails and old published revision remains active.
- Dependency becomes ineligible before activation: publication aborts.
- Tenant transaction failure: no active pointer change.
- Pointer activation failure: previous revision remains active.
- Retry is idempotent and does not duplicate reference records.
- New revision reference set is not activated before tenant pointer success.
- Retired version cannot be newly referenced.
- Reconciliation incomplete blocks retirement once Stage 2.16 protocol is implemented.
- No cross-database FK or distributed transaction is introduced.

### 13.4 Runtime and security tests
- Public renderer reads only published revision manifest.
- Draft changes do not affect current public output.
- New catalogue version does not alter existing published page.
- Unknown/disabled exportId fails closed.
- Unsupported adapter contract is handled without dynamic import.
- Invalid element data is isolated to controlled fallback.
- Tenant isolation enforced for composition and revision reads.
- Runtime does not leak stack traces, catalogue internals or tenant identifiers.

### 13.5 Non-regression
- Existing Website/Section authoring and content APIs.
- Existing ContentRevision and PublishedWebsiteSnapshot behavior.
- Existing legacy public website rendering.
- Existing VisualTreatment and InteractionPreset composition.
- Existing custom domain/platform subdomain resolution.
- Existing publication/audit/concurrency workflow.

## 14. Open decisions and dependency gates

This specification incorporates the Owner approvals recorded for Stage 2.13 and Stage 2.16:

- **OR-13.1A — APPROVED:** Canonical Block definitions are platform-owned; tenant Block instances and permitted overrides are tenant-owned.
- **OR-13.1B — APPROVED:** Multi-level nested Blocks are supported in v1 with strict bounded depth, cycle prevention, typed slots, exact immutable version pins and transitive dependency validation.
- **OR-13.2 — APPROVED:** Server-generated normalized render manifest is embedded in the immutable ContentRevision snapshot with exact transitive Block/Element version pins.
- **OR-13.3 — APPROVED:** SaaSManagementDB owns the reference registry and mandatory per-VersionId publication reservation protocol; each tenant Studio database owns its transactional outbox. Delivery is at-least-once with idempotent full-state events and periodic authoritative reconciliation.
- **OR-13.4 — APPROVED:** Retirement fails closed whenever any registered tenant inventory is stale, incomplete, unreachable, restored but unreconciled, or has unresolved events/reservations. Retirement requires complete fresh evidence proving no active published reference remains.

Stage 2.15 recommends the following:
- Adopt Section → Block → Element composition with no direct Element siblings in v1.
- Store tenant Block instance identity, exact Block version pin and permitted overrides; do not duplicate canonical child definitions.
- Generate the normalized manifest server-side and persist it in the immutable revision.
- Render published revisions from their stored manifest.
- Require reference reconciliation before retirement can be considered safe.

OR-13.1A and OR-13.1B supersede the former no-nested-Blocks recommendation. OR-13.2 through OR-13.4 are Owner-approved architectural decisions recorded in `DRUCHI-ELEMENTS-STAGE-2-16-OWNER-DECISION-RECORD.md`. The publication reservation protocol is mandatory and must serialize reservation creation against retirement-gate acquisition for each exact VersionId; multi-version reservations are atomic. The exact tenant physical storage (normalized tables vs versioned Section JSON), API route names, final numeric limits and manifest field freeze remain implementation design decisions to resolve before code changes.

## 15. Implementation boundary

When separately authorized, implementation should extend existing Studio tenant domain, persistence, revision and publication paths. It must not:
- Create a second canonical catalogue.
- Put canonical Block/Element definitions in tenant databases.
- Add cross-database SQL foreign keys.
- Treat mutable current catalogue records as a published page's source of truth.
- Change existing published snapshots in place.
- Introduce a second publication pointer or identity model.
- Modify shared UI/engine contracts outside approved scope.
- Implement the Stage 2.16 retirement protocol prematurely.

A follow-on implementation plan must identify exact source files, migrations, API boundaries, test projects and rollback strategy after repository source discovery. Stage 2.15 is a contract specification, not an implementation ticket.

## 16. Completion record

- Verified branch head before work: `dac51dd7ac81982fa9d302ede6eecaebd90d0e84`.
- Used Stage 2.13 ownership/cross-database design and Stage 2.14 Element/Block validator contract as governing inputs.
- Specified tenant composition identity, Block placement, slot override and legacy compatibility rules.
- Updated nested Block composition to support multiple levels with bounded depth and cycle prevention under approved OR-13.1B.
- Specified immutable revision manifest, deterministic normalization and server-side generation.
- Specified draft-to-publication workflow, failure handling and public render behavior.
- Specified reference inventory evidence required for retirement coordination.
- Listed validation limits, acceptance tests and Owner decision gates.
- No source, tests, schema, dependency or runtime changes.
- Tests/builds not run.

**Stage 2.15 outcome:** Tenant composition and revision manifest contracts are specified. OR-13.1A/B and OR-13.2 through OR-13.4 are Owner-approved. Implementation authorization was granted on 2026-12-24; execution is tracked in Stage 2.18.
