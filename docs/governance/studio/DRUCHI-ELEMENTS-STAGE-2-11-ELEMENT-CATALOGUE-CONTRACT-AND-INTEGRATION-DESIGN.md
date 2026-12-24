# DruChi Elements — Stage 2.11 Element Catalogue Contract and Integration Design

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-11  
**Version:** 1.0  
**Status:** Proposed contract for Owner review — no implementation authorization implied  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `2f485370f5b925dfe6d1ddd8dd2e84528a24df2f`  
**Parent:** Stage 2.10 — Platform Persistence, API and Authorization Boundary Verification  
**Architecture direction:** Owner-selected Option 2 — Full Runtime Catalogue

## 1. Purpose

Define the element-specific contract and integration boundary for the persistent DruChi Elements runtime catalogue. This stage translates the approved full-runtime direction and the Stage 2.10 platform boundary findings into a design that can be reviewed before implementation.

This document defines:
- Canonical element identity and immutable version contract.
- Safe binding from metadata to the public `@eaos/ui` export boundary.
- Typed property and slot contracts.
- Validation, compatibility and lifecycle rules.
- Proposed platform API operations and authorization.
- Tenant composition references and published revision behavior.
- Preview and published-runtime resolution requirements.
- Migration, test and implementation sequence.

This is a design document only. No source code, tests, schema, migrations, configuration, dependencies or runtime behavior were changed.

## 2. Reconciliation with earlier architecture documents

Stage 2.9 recommended a Studio-owned catalogue hosted by EAOS.Host and left the exact platform persistence owner unresolved. Stage 2.10 subsequently verified that the SaaS Management platform boundary is the best existing fit:

- Canonical persistence: existing SaaSManagementDB through `SaaSManagementDbContext`, using the `saas` schema.
- Catalogue API host: `EAOS.SaaSManagement.Host`.
- Trusted SMP session verification: existing EAOS.Host identity endpoint.
- Tenant website/content APIs and tenant database access: existing EAOS.Host Studio endpoints.
- Tenant website composition persistence: existing Studio tenant database.

**Stage 2.10 supersedes Stage 2.9's provisional Host/persistence placement.** The product ownership remains DruChi Studio / EAOS platform authoring; the hosting boundary is SaaSManagement.Host because it already owns the platform catalogue API and EF context.

The Admin Experience catalogue is the recommended lifecycle, versioning, persistence and authorization pattern. The Element contract is a new typed asset contract; it must not be represented as an existing Template, Theme or VisualTreatment document. Extending the existing Admin Experience asset family with an Element type is the preferred option for detailed implementation assessment, subject to preserving existing asset behavior and Owner approval.

## 3. Design principles and invariants

1. A canonical Element is a reusable presentation contract, not a website Section, Block, Template, Visual Treatment or engine capability.
2. The actual React implementation remains in `@eaos/ui`. Catalogue records contain data only.
3. Every published version binds to one exact, code-owned public export identifier.
4. Persisted metadata never contains a JavaScript import path, module path, URL, source code, HTML, CSS, script, arbitrary SVG or executable expression.
5. Only explicit value exports from the `@eaos/ui` package root can be bound. Subpath exports are not implicitly eligible.
6. Public exports must be reviewed and allowlisted in source code. The runtime never resolves arbitrary names dynamically.
7. Published versions are immutable. A changed contract creates a new version.
8. A tenant website composition pins a specific published Element version; it must not silently float to latest.
9. Preview and published runtime use the same contract validator and export allowlist. Preview may explicitly opt into an authorized draft in an isolated authoring context; published runtime never resolves a draft.
10. Tenant content values are untrusted input and are validated against the pinned version's property schema.
11. Unknown export IDs, unsupported schema versions, invalid properties, missing versions and incompatible runtime contracts fail closed with a controlled diagnostic/fallback.
12. Catalogue authoring is platform staff-only. Tenant Studio permissions govern website content, not canonical catalogue authoring.
13. Existing DataTable, Lookup, Form View, List View, Navigation and Entity Workspace engine boundaries remain unchanged.
14. Visual Treatment and interaction presets remain separate versioned concepts. Element references to them are typed references, not embedded executable behavior.
15. Existing `@eaos/ui` components are reused first. A catalogue entry does not imply a new component or require a source change.

## 4. Element identity and version model

### 4.1 Element identity

An Element is identified by an immutable stable identifier, preferably a UUID, and a human-readable unique key.

Proposed identity fields:

| Field | Type | Rule |
|---|---|---|
| `id` | UUID | Stable identity; never reused |
| `key` | string | Lowercase kebab-case; unique; immutable after first publication |
| `name` | string | Catalogue display name |
| `summary` | string | Short catalogue description |
| `categoryId` | stable category key/ID | Governed category reference |
| `tags` | string[] | Search/discovery metadata |
| `status` | enum | Derived from lifecycle/current published version |
| `createdAtUtc`, `createdBy` | timestamp/string | Audit attribution |
| `updatedAtUtc`, `updatedBy` | timestamp/string | Last draft metadata change |

The key is not a runtime binding. Runtime resolution uses the exact version's `exportId` and source-owned allowlist.

### 4.2 Element version

Every version is immutable after publication.

| Field | Type | Meaning |
|---|---|---|
| `id` | UUID | Version identity |
| `elementId` | UUID | Parent stable Element |
| `version` | SemVer | Published contract version |
| `contractSchemaVersion` | integer | Version of this catalogue document contract |
| `exportId` | string | Exact static allowlist key |
| `propsSchema` | object | Restricted JSON Schema profile for public props |
| `slots` | array | Explicit named child/slot contract, if supported |
| `capabilities` | string[] | Allowlisted declarative capabilities |
| `runtimeCompatibility` | object | Supported renderer/runtime range |
| `uiPackageCompatibility` | object | Supported `@eaos/ui` package contract range |
| `status` | enum | Draft, Validated, Published, Deprecated, Retired |
| `checksum` | string | Hash of canonical immutable contract document |
| `createdAtUtc`, `createdBy` | timestamp/string | Version attribution |
| `publishedAtUtc`, `publishedBy` | timestamp/string | Publication attribution |

The version document should be canonicalized before hashing, using the existing Admin Experience canonical JSON/hash approach where appropriate.

### 4.3 Versioning rules

- **Major:** breaking prop/slot semantics, removed or renamed properties, incompatible default/behavior changes, or export binding change that cannot preserve the prior contract.
- **Minor:** backward-compatible optional properties or supported capabilities added.
- **Patch:** documentation/metadata correction that does not change rendering or validation behavior.
- Published version contents and checksum cannot be edited.
- A new version is a new row/document and requires validation before publication.
- Version identity is the immutable UUID; SemVer is human-readable compatibility information.
- Existing website compositions remain pinned to their exact version until explicitly migrated.

### 4.4 Lifecycle

Proposed lifecycle:

`Draft → Validated → Published → Deprecated → Retired`

Rules:
- Draft can be edited and deleted while not referenced by published content.
- Validation produces a version-specific report and checksum.
- Publication creates an immutable version and audit entry.
- Deprecated versions remain resolvable for existing pinned references while the runtime compatibility and support policy allow; they are unavailable for new selections by default.
- Retired versions cannot be selected for new compositions. Existing published references require an approved migration or a defined compatibility exception; retirement must not silently break a published site.
- A rollback means selecting a previously published version as the new current recommended version; it does not mutate version history.
- Deprecation/retirement and publication require dedicated permissions and audit events.

## 5. Static public export binding contract

### 5.1 Export ID format

Use a stable, source-owned identifier, for example:

`eaos.ui.Button`

This is a logical identifier, not a module path. It must be explicitly mapped by source code to a named root export from `@eaos/ui`.

Proposed static registry shape (illustrative only):

```ts
export const elementBindings = {
  "eaos.ui.Button": {
    component: Button,
    contractSchemaVersion: 1,
    propsContract: buttonPropsContract
  },
  "eaos.ui.Input": {
    component: Input,
    contractSchemaVersion: 1,
    propsContract: inputPropsContract
  }
} as const;
```

The registry imports approved root exports explicitly. It must not call `import(exportId)`, resolve strings into file paths, or read component names from arbitrary persisted metadata.

### 5.2 Eligibility

A public export is eligible only when all are true:
- It is a value export from `src/shared/frontend/ui/src/index.ts`.
- It represents an approved renderable public element, not a type, hook, helper, constant or compatibility object.
- Its public prop contract can be represented by the supported property schema and safe renderer adapter.
- Its accessibility and interaction behavior are owned by the component/engine contract.
- It passes explicit boundary and compatibility tests.
- It is approved for catalogue exposure.

The compliance matrix remains an audit/conformance inventory; it is not the runtime binding registry.

### 5.3 Props adapter

Do not pass arbitrary JSON directly as React props. Each allowlisted binding has a source-owned adapter that:
- Selects allowed props only.
- Validates primitive and structured values.
- Enforces enums, ranges, lengths, required values and safe defaults.
- Drops/rejects unknown properties according to the version contract.
- Excludes event handlers, refs, callbacks, functions, component instances and raw class/style injection unless a specific reviewed adapter contract explicitly permits a narrowly defined safe value.
- Does not allow tenant content to override engine-owned behavior.

### 5.4 No arbitrary executable content

Reject values/keys that attempt to express executable behavior, arbitrary HTML, CSS, URLs as code, event handler names, module references or script payloads. The server-side validator is necessary but not sufficient; the client resolver must validate again at the trust boundary.

## 6. Restricted property schema

### 6.1 Supported schema profile

Use a documented restricted JSON Schema subset, not unrestricted JSON Schema or arbitrary schema keywords.

Initial supported types:
- `string`
- `number`
- `integer`
- `boolean`
- `enum` (string/number/boolean literals)
- `array` of explicitly supported primitive/object schemas, with bounded length
- `object` with declared properties and `additionalProperties: false`

Initial supported constraints:
- `required`
- `default`
- `minLength` / `maxLength`
- `minimum` / `maximum`
- `minItems` / `maxItems`
- `enum`
- `pattern` only for a centrally approved safe pattern set; do not accept arbitrary unbounded regular expressions.
- `description`, `label`, `group`, `order` and safe editor hints for authoring UI.

Reject or defer:
- `$ref` to remote or arbitrary schemas.
- `$dynamicRef`, `$schema` overrides and arbitrary vocabulary.
- executable expressions, computed defaults or conditional scripts.
- arbitrary HTML, CSS, style objects, event handlers or React nodes.
- unrestricted URLs or resource loading.
- unknown schema keywords.

### 6.2 Separation of concerns

The schema defines the safe data contract. The editor hint describes how Studio presents a field. The renderer adapter decides which validated values are passed to the React component. Do not let the schema author choose arbitrary React component names for editors or nested renderers.

### 6.3 Example version document

Illustrative contract only:

```json
{
  "contractSchemaVersion": 1,
  "elementId": "0c00a1f0-5f00-4d9e-9e0e-a1eaa8d6a001",
  "version": "1.0.0",
  "exportId": "eaos.ui.Button",
  "runtimeCompatibility": { "min": "1.0.0", "maxMajor": 1 },
  "uiPackageCompatibility": { "min": "1.0.0", "maxMajor": 1 },
  "propsSchema": {
    "type": "object",
    "additionalProperties": false,
    "properties": {
      "label": { "type": "string", "label": "Button text", "maxLength": 80 },
      "variant": {
        "type": "string",
        "enum": ["default", "secondary", "outline", "ghost", "success", "danger", "info"],
        "default": "default",
        "label": "Appearance"
      },
      "size": {
        "type": "string",
        "enum": ["sm", "md", "lg"],
        "default": "md",
        "label": "Size"
      },
      "disabled": { "type": "boolean", "default": false, "label": "Disabled" }
    },
    "required": ["label"]
  },
  "slots": [],
  "capabilities": []
}
```

This is not an assertion that all listed fields map one-to-one to the current Button API. Before registration, the source adapter and exact component prop types must be verified. In particular, action behavior is engine-owned and must not be persisted as a callback or arbitrary action string.

## 7. Slots and composition boundaries

Atomic Elements may expose explicitly declared slots only where the public component API supports them. A slot contract should specify:
- Stable slot key.
- Allowed content kind (text, approved Element reference, or approved composition reference).
- Cardinality (single/multiple).
- Required/optional.
- Ordering constraints.
- Compatibility constraints.

Do not permit a generic `children` field to carry arbitrary HTML or executable React content.

Blocks and Sections remain Studio composition concepts. They may compose Elements but are not automatically Element catalogue records. Templates remain website-level composition. The catalogue must not absorb the Block/Section/Template lifecycle.

Interaction presets remain separately governed. Element capabilities may declare that an element can participate in a supported interaction contract, but must not implement routing, form submission, data loading, permissions, navigation or business actions inside a persisted element definition.

## 8. Platform persistence design

### 8.1 Owner

Use the existing SaaSManagementDB and `SaaSManagementDbContext`, `saas` schema and EF migration chain. The Admin Experience catalogue is the implementation pattern.

### 8.2 Logical persistence model

Recommended logical entities:

- `Element`: stable identity, key, display metadata and current lifecycle pointers.
- `ElementVersion`: immutable version contract document, checksum, compatibility and lifecycle metadata.
- `ElementAudit`: append-only authoring and lifecycle audit.
- `ElementCategory`: governed categories, unless existing category infrastructure is identified and approved for reuse.

The property schema and slots can initially be stored as canonical JSON within the immutable ElementVersion document. Do not normalize every property into separate relational rows without a concrete query/reporting need. The service must still validate and version the document as a strict contract.

If reusing Admin Experience tables, the type constraint, EF model, migration and tests must explicitly support Element while retaining existing Template/Theme/VisualTreatment behavior. The implementation must decide whether the version document is generalized or whether an Element-specific document column/typed adapter is needed. This design does not pre-approve a particular DDL shape.

### 8.3 Concurrency and immutability

Follow the existing RowVersion/ETag and transactional catalogue pattern:
- Draft writes require the current ETag/If-Match.
- Stale writes return a conflict/precondition response.
- Publication, version insertion and audit insertion are atomic.
- Published contract payload and checksum are immutable.
- Database-level protections should complement service-level checks where feasible.

## 9. Proposed API contract

### 9.1 Host

**Platform catalogue API:** `EAOS.SaaSManagement.Host`

**Tenant website composition API:** existing `EAOS.Host` Studio endpoints.

Do not mix global catalogue authoring routes into the instance-scoped tenant website API.

### 9.2 Proposed routes

The route names below are proposed, not implemented:

| Method | Route | Purpose | Authorization |
|---|---|---|---|
| GET | `/api/v1/elements` | Search/list published elements | CatalogueRead |
| GET | `/api/v1/elements/{elementKey}` | Get element summary/current supported version | CatalogueRead |
| GET | `/api/v1/elements/{elementKey}/versions/{version}` | Get exact published version | CatalogueRead |
| GET | `/api/v1/elements/categories` | List governed categories | CatalogueRead |
| POST | `/api/v1/elements` | Create a draft element | DraftWrite |
| PUT | `/api/v1/elements/{elementKey}/draft` | Update draft contract | DraftWrite + If-Match |
| POST | `/api/v1/elements/{elementKey}/validate` | Validate draft | Validate |
| POST | `/api/v1/elements/{elementKey}/publish` | Publish immutable version | Publish + If-Match |
| POST | `/api/v1/elements/{elementKey}/deprecate` | Deprecate version | Deprecate |
| POST | `/api/v1/elements/{elementKey}/retire` | Retire version | Retire |
| GET | `/api/v1/elements/{elementKey}/audit` | Read audit history | AuditRead |

For batch resolution, use a bounded POST body to avoid URL length limits:

`POST /api/v1/elements/resolve`

Request contains an array of stable `elementId + versionId` pairs and an explicit context (builder preview or publish validation). It returns metadata and validation diagnostics only; it does not return executable code.

Tenant-facing catalogue discovery must filter to published, supported and available versions. Draft visibility is available only to authorized platform authors/reviewers through the authoring API.

### 9.3 Response and error contract

Use the existing SaaSManagement Host Problem Details conventions and correlation IDs. Include stable machine-readable codes such as:
- `ELEMENT_NOT_FOUND`
- `ELEMENT_VERSION_NOT_FOUND`
- `ELEMENT_VERSION_NOT_PUBLISHED`
- `ELEMENT_EXPORT_NOT_ALLOWLISTED`
- `ELEMENT_SCHEMA_UNSUPPORTED`
- `ELEMENT_PROPERTIES_INVALID`
- `ELEMENT_RUNTIME_INCOMPATIBLE`
- `ELEMENT_VERSION_DEPRECATED`
- `ELEMENT_VERSION_RETIRED`
- `ELEMENT_ETAG_MISMATCH`
- `ELEMENT_PERMISSION_DENIED`

Do not return internal source paths, stack traces or arbitrary exception messages to tenant clients.

## 10. Authorization contract

Use the existing Admin Experience trusted SMP identity flow and server-side permission enforcement pattern.

Proposed granular permissions:
- `element-catalogue.read`
- `element-catalogue.draft.write`
- `element-catalogue.validate`
- `element-catalogue.publish`
- `element-catalogue.deprecate`
- `element-catalogue.retire`
- `element-catalogue.audit.read`

Proposed role separation:
- Consumer: read published catalogue.
- Author: create/update drafts and submit for review.
- Reviewer: read drafts and validate.
- Publisher: publish validated versions and manage deprecation/retirement as separately granted.
- Administrator: manage catalogue policy and all approved operations.
- Auditor: read catalogue/audit only.

The actual SMP role claim mapping is an Owner decision. Do not assume the current SMP ADMIN/USER defaults are sufficient. Enforce separation of duties for production publication: author and publisher should be distinct actors unless Owner approves a documented exception. All writes must derive actor identity from trusted server-verified session context.

Tenant users may consume the published catalogue through tenant composition APIs but receive no canonical catalogue authoring permission.

## 11. Tenant website composition contract

### 11.1 Existing boundary

Current `WebsiteSection` contains:
- `SectionType`
- `SchemaId`
- `SchemaVersion`
- `SortOrder`
- `ContentJson`

Current `SectionComposition` contains references for Visual Treatment and Interaction Preset using `CatalogReference(CatalogId, Version)`.

The current Host section endpoint accepts section content and optional treatment/preset IDs and versions. It does not yet expose a typed Element reference in the inspected request contract.

### 11.2 Proposed element instance reference

Add an explicit typed Element instance to the tenant composition contract:

```json
{
  "compositionSchemaVersion": 2,
  "sectionId": "section-guid",
  "elements": [
    {
      "instanceId": "element-instance-guid",
      "elementId": "element-guid",
      "elementVersionId": "published-version-guid",
      "elementVersion": "1.0.0",
      "properties": {
        "label": "Contact us",
        "variant": "default",
        "size": "md",
        "disabled": false
      }
    }
  ],
  "visualTreatment": {
    "catalogId": "treatment-key",
    "version": 1
  },
  "interactionPreset": null
}
```

The exact relationship between Section and Element instances must be decided with the existing Block/Section composition model. The proposed array is illustrative: do not assume a Section directly contains arbitrary Elements if the approved composition model places them inside Blocks.

### 11.3 Reference rules

- `elementId` and `elementVersionId` are canonical references; `elementVersion` is informational.
- The version must exist, be published, be compatible and be allowed for new selection at authoring time.
- Properties are validated against that exact immutable version.
- Tenant DB stores only the stable reference and validated instance values; it does not store canonical executable definitions.
- The tenant save/publish service resolves references against the platform catalogue and verifies tenant application entitlement/availability.
- A tenant cannot submit a different owner, export ID, lifecycle status or schema definition in its composition payload.
- A website revision/published snapshot pins the exact version reference and property values.
- Updating the catalogue does not silently update existing published websites.
- Migration to a newer Element version is an explicit composition edit that creates a new website revision and follows the existing approval/publication workflow.

### 11.4 Migration compatibility

Use an additive migration to introduce typed element references while preserving existing `SectionType`, `SchemaId`, `SchemaVersion`, `ContentJson` and treatment/preset references. Existing sections remain readable. Do not repurpose `SchemaId` as an Element ID or overload `CatalogReference` without a type discriminator.

Before choosing normalized tables versus a JSON composition field, inspect current `studio.WebsiteSection` and `studio.ContentRevision` schema and persistence methods for snapshot semantics. The migration must preserve existing revision and publication behavior.

## 12. Preview and published runtime contract

### 12.1 Shared resolver

Create a source-owned resolver boundary consumed by both Studio preview and published website rendering. Its inputs should be:
- Exact Element version metadata.
- Validated property values.
- Explicit render context.
- Static export registry.

Its output should be a resolved safe render descriptor or a controlled failure diagnostic. The catalogue API must not return a component path for dynamic import.

### 12.2 Preview

- Authoring preview may resolve a draft only after server-side author authorization and successful validation.
- Preview draft resolution must be isolated from public website traffic and tenant published snapshots.
- Preview and production use the same static export map and property adapter.
- Draft preview should clearly identify the draft version/checksum and must not cache it as a public immutable artifact.

### 12.3 Published runtime

- Only Published versions pinned by the published website revision are eligible.
- Resolve against the exact pinned version ID and checksum.
- No fallback to latest version.
- Unknown/unavailable versions fail closed; a safe, non-executable placeholder/error state may be shown and logged.
- Runtime compatibility must be checked against both the renderer contract and the `@eaos/ui` binding contract.
- Cache key must include Element version ID/checksum and runtime/contract version; invalidation must not change pinned content.
- Published snapshot must carry or deterministically retrieve all immutable reference data needed for rendering. The current `PublishedWebsiteSnapshot` is a publication pointer to an approved revision, so the revision snapshot's exact content capture semantics must be verified in implementation before claiming full pinning.
- The public website request host, runtime resolver, cache and CDN behavior remain implementation discovery gates. This stage does not claim that they currently exist.

## 13. Compatibility policy

Compatibility has three dimensions:

1. **Catalogue contract schema** — can the service parse and validate the version document?
2. **Renderer runtime** — can the current renderer interpret the declared element instance contract?
3. **Public UI package binding** — does the deployed `@eaos/ui` version expose the exact allowlisted binding and compatible prop adapter?

A version is resolvable only if all three pass.

Proposed compatibility fields:
- `contractSchemaVersion`
- `rendererCompatibility.min / maxMajor`
- `uiPackageCompatibility.min / maxMajor`

Do not use a single broad version field to imply all three. Unknown major versions fail closed. Minor/patch compatibility follows explicit adapter compatibility tests, not SemVer assumptions alone.

## 14. Validation pipeline

A draft may be published only after all checks pass:

1. JSON document parse, size and depth limits.
2. Contract schema version recognized.
3. Element identity and version/key constraints.
4. Export ID exists in source-owned allowlist.
5. Export is approved and has an adapter contract.
6. Property schema is in the supported restricted subset.
7. Defaults satisfy their own schema.
8. No forbidden executable, HTML/CSS, event-handler or remote resource fields.
9. Slots/capabilities are allowlisted and valid.
10. Runtime/package compatibility declarations are valid.
11. Accessibility and public component contract evidence is recorded.
12. Existing compatibility/non-regression rules pass.
13. Version checksum is computed from canonical contract content.
14. Author/reviewer/publisher policy and separation of duties pass.
15. Audit event is persisted atomically with publication.

Server-side validation is authoritative for catalogue lifecycle. Client-side validation is for authoring feedback and must not replace server enforcement.

## 15. Non-regression requirements

The implementation must preserve:
- All current `@eaos/ui` public root exports and package subpath contracts.
- Canonical Lookup implementation and its architecture boundary.
- DataTable behavior and its compatibility/search fixes.
- Existing Form View lifecycle, validation, hydration and metadata contracts.
- Navigation Engine, List View Engine and Entity Workspace ownership.
- Existing Admin Experience Template, Theme and VisualTreatment records, API behavior, permissions and migrations.
- Existing tenant Studio website/page/section/revision/publish flows.
- Existing Visual Treatment and Interaction Preset references.
- Existing theme and typography ownership; Element schemas must not introduce independent typography systems.
- Static public component binding only; no dynamic import or arbitrary executable content.

## 16. Required tests

No tests were run in this design stage. Implementation must add/extend tests for:

### Contract and schema
- Valid/invalid Element document and restricted schema subset.
- Unsupported keywords and schema versions rejected.
- Defaults and values validated.
- Export ID allowlist and unknown ID rejection.
- Event handler/function/HTML/CSS/remote resource injection rejected.
- Canonical checksum stability.

### Lifecycle and persistence
- Draft create/update with ETag.
- Stale write conflict.
- Validate/publish transitions.
- Published immutability at service and database boundary.
- Atomic publish + audit.
- Deprecation/retirement rules and references.
- Cross-owner isolation.

### Authorization
- Trusted identity required.
- Unconfigured/unavailable identity fails closed.
- Each permission allow/deny.
- Author cannot publish own submission where separation of duties is enabled.
- Tenant actors cannot mutate canonical catalogue.

### Tenant composition
- Exact version reference required.
- Only published compatible versions can be selected for new content.
- Properties validated against pinned version.
- Tenant/application/website ownership enforced.
- Existing sections without Element references remain compatible.
- Revision and publication snapshot preserve pinned references.
- Catalogue update does not mutate an existing published site.

### Runtime
- Preview and published resolver share the static allowlist.
- Draft rejected by public runtime.
- No latest-version fallback.
- Renderer and UI package compatibility.
- Unknown export/version controlled failure.
- Cache key/invalidation behavior preserves version pinning.

### Regression
- Existing Admin Experience API/storage/identity tests.
- Existing Studio tenant and Host authorization tests.
- Existing UI boundary, DataTable, Lookup, Forms and Visual Treatment tests.

## 17. Implementation sequence proposal

| Order | Increment | Scope | Gate |
|---|---|---|---|
| 1 | 2.12-A | Final source discovery: public website renderer, snapshot payload, composition model, exact migrations/test fixtures | No code |
| 2 | 2.12-B | Owner approval of contract schema, export ID registry policy, author/reviewer/publisher role mapping | Explicit decision |
| 3 | 2.13 | Platform Element catalogue model, EF persistence and migration in SaaSManagementDB | Schema review |
| 4 | 2.14 | Catalogue service, validation, lifecycle, ETag, audit and permissions | Unit/API tests |
| 5 | 2.15 | SaaSManagement.Host catalogue API and Studio authoring client | API integration tests |
| 6 | 2.16 | Static export registry and safe prop adapters | UI boundary tests |
| 7 | 2.17 | Tenant composition typed references and additive tenant migration | Tenant persistence tests |
| 8 | 2.18 | Shared preview/published resolver and deterministic version pinning | Runtime integration tests |
| 9 | 2.19 | End-to-end author → validate → publish → compose → preview → publish website verification | Owner acceptance |

The increment numbering above is a proposed execution breakdown, not an assertion that the stages are already approved or implemented.

## 18. Owner decisions required

Before implementation, confirm:

1. **Catalogue persistence/lifecycle reuse:** Approve extending the existing Admin Experience catalogue infrastructure with a typed Element asset kind, or require a separate Element catalogue service in the same SaaSManagementDB/saas boundary.
2. **Authoring permissions:** Confirm which SMP roles map to Element Author, Reviewer, Publisher and Auditor. Confirm production separation of duties.
3. **Element contract scope:** Approve the restricted JSON Schema subset and static `exportId` allowlist model.
4. **Tenant composition structure:** Confirm whether Element instances belong directly to Section composition or must be nested within Block composition.
5. **Retirement policy:** Confirm whether retirement is blocked while any published website revision pins the version, or whether a time-bounded compatibility exception is allowed.

Until these decisions are confirmed, implementation should not create migrations, new API routes or permission mappings.

## 19. Stage 2.11 conclusion

The contract is designed around the verified platform boundary:

- SaaSManagementDB / `SaaSManagementDbContext` owns canonical Element definitions and immutable versions.
- SaaSManagement.Host owns platform catalogue API operations and trusted authoring authorization.
- EAOS.Host continues to own tenant Studio website APIs and tenant database access.
- `@eaos/ui` remains the source of actual React components, exposed only through an explicit static allowlist.
- Tenant website composition pins exact published Element versions and validated property values.
- Preview and published rendering share a safe resolver contract; published websites never resolve drafts or float to latest.

**Stage 2.11 design is complete and ready for Owner review.** No implementation authorization is inferred from this design document.
