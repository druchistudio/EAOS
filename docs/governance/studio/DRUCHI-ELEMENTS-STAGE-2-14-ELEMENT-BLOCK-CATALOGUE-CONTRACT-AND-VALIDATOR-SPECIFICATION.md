# DruChi Elements — Stage 2.14 Element/Block Catalogue Contract and Validator Specification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-14  
**Version:** 1.0  
**Status:** Design specification; Owner review required before implementation  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `7def5d67662e8248259dbfece26bd4db41266b75`  
**Governing decisions:** OR-11.1 through OR-11.5 — all Option A approved  
**Scope:** Documentation only; no source, tests, schema, dependency or runtime changes

---

## 1. Purpose

This specification defines the canonical document contracts and server-side validation rules for two distinct Admin Experience catalogue asset types:

- **Element** — a governed, atomic component definition bound to one source-controlled public `@eaos/ui` export.
- **Block** — a governed, reusable composition definition containing ordered Element slots and pinned Element versions.

The specification extends the existing Admin Experience catalogue. It does not introduce a parallel catalogue, database, lifecycle, identity system or renderer.

It defines:
1. Canonical Element and Block document shapes.
2. Restricted property-schema profile.
3. Static export-binding registry contract.
4. Block child/dependency and slot contract.
5. Validation stages, issue codes and deterministic outcomes.
6. Compatibility, versioning and publication preconditions.
7. Security/resource limits and negative test matrix.
8. Exact source extension points and non-regression constraints.

This document does not authorize implementation. OR-13.1 through OR-13.4 from Stage 2.13 remain Owner review gates; this stage specifies the contracts without claiming those additional decisions are approved.

## 2. Verified repository baseline

Branch head verified before work: `7def5d67662e8248259dbfece26bd4db41266b75`.

Inspected current source:
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceModels.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs`
- `src/server/EAOS.Infrastructure/AdminExperience/AdminExperienceEntityConfiguration.cs`
- `src/server/EAOS.SaaSManagement.Host/AdminExperience/AdminExperienceApi.cs`
- `src/shared/frontend/ui/src/index.ts`

Inspected governance:
- `docs/governance/studio/DRUCHI-ELEMENTS-STAGE-2-11-OWNER-DECISION-RECORD.md`
- `docs/governance/studio/DRUCHI-ELEMENTS-STAGE-2-13-BLOCK-ELEMENT-COMPOSITION-AND-CROSS-DATABASE-REFERENCE-DESIGN.md`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`

### 2.1 Existing catalogue facts

The current catalogue:
- Defines Template, Theme and VisualTreatment in `AdminExperienceAssetTypes`.
- Persists generic asset and version rows in `saas.AdminExperienceAsset` and `saas.AdminExperienceVersion`.
- Stores version documents as JSON, checksums, compatibility, references, scope and lifecycle state.
- Has server-side `AdminExperienceDocumentValidator.Validate(...)` dispatching by asset type.
- Has a shared lifecycle/service, ETag concurrency, immutable published-version handling, audit and separation-of-duties option.
- Uses a database check constraint that currently permits only Template, Theme and VisualTreatment.
- Uses schema version 1 in the existing Admin Experience version-row constraint. This is the Admin Experience version schema baseline, not a reason to overload the Element/Block document's own schema version.

The current implementation does **not** yet define Element or Block asset types or their typed validators.

### 2.2 Public UI export facts

The current `src/shared/frontend/ui/src/index.ts` root export explicitly exports, among others:
- Button, Input, Textarea, Select, Lookup, Checkbox, RadioGroup, Switch, Slider.
- DatePicker, TimePicker, DateRangePicker, FileUpload.
- Form, FormField, FieldGroup, FieldArray, FormSection and FormWizard.
- DataTable and related public types.

The existence of a public export does not automatically approve it for website rendering. Some exports are admin/application controls or engine-integrated controls. Website eligibility requires an explicit source-owned binding entry and a reviewed property adapter.

The root export is the only allowed component resolution boundary. Do not resolve arbitrary source paths or internal module paths.

### 2.3 Existing validator behavior to preserve

The current validator:
- Limits JSON documents to 262,144 UTF-8 bytes and parses with a maximum JSON depth of 48.
- Canonicalizes JSON by ordinally sorting object keys and computes SHA-256 checksums.
- Performs executable/remote-content scanning.
- Uses strict asset-type-specific validation for Template, Theme and VisualTreatment.
- Preserves ThemeDefinitionValidator integration and canonical typography restrictions.

These existing contracts remain unchanged. Element/Block validation must be additive and must not weaken current checks.

## 3. Catalogue asset model and identity

Element and Block are new values in the existing `AdminExperienceAssetTypes` contract.

### 3.1 Asset identity

Each Element or Block uses the existing generic asset identity:
- `AssetId`: immutable GUID.
- `OwnerId`: existing catalogue owner scope.
- `AssetType`: exact ordinal value `Element` or `Block`.
- `AssetKey`: stable lower-case key, 3–64 characters, matching the current asset-key rule.
- `Name`: 1–80 characters.
- `Description`: 1–280 characters.

Asset keys are unique within OwnerId and AssetType. A Block and Element may share a key because their asset types differ. Tenant compositions must use immutable AssetId/VersionId, not names or keys, as durable references.

### 3.2 Version identity

Use existing `AdminAssetVersionRow` identity and lifecycle:
- `VersionId` (row Id) is immutable and is the authoritative pin.
- `AssetId` identifies the parent asset.
- Semantic version is display/compatibility metadata, not a durable foreign identity.
- `SchemaVersion` remains the existing Admin Experience persistence schema field.
- The document's `schemaVersion` is the typed Element/Block contract version.
- `RuntimeMin` and `RuntimeMaxMajor` use the existing compatibility fields.
- `Checksum` is calculated from canonical JSON.
- `ReferencesJson` records validated canonical dependencies in the existing reference mechanism, subject to the reference-shape rules below.

Published, Deprecated and Retired versions remain immutable under the existing lifecycle. Element/Block document changes require a new draft version.

## 4. Common document envelope

Element and Block documents use a strict JSON object envelope. The following fields are common:

| Field | Type | Required | Rule |
|---|---|---:|---|
| schemaVersion | integer | yes | Initially exactly 1 |
| kind | string | yes | Exactly `Element` or `Block`; must match asset type |
| display | object | yes | Catalogue display metadata |
| compatibility | object | yes | Runtime and package compatibility |
| properties / children | type-specific | yes | Element property contract or Block composition contract |

Unknown top-level properties are rejected. Property names are case-sensitive and compared ordinally. Duplicate JSON object property names must be rejected before semantic validation; they must not be resolved by first-wins/last-wins behavior.

The generic Admin Experience version-row schema version and typed document `schemaVersion` are separate version axes. Do not silently change the generic row constraint to track each typed document revision.

### 4.1 Display metadata

`display` is:
- `name`: required, 1–80 characters after trim.
- `category`: required, 1–64 characters; category must be selected from the governed category registry at publication time.
- `description`: optional in document, maximum 280 characters; the existing asset-level description remains the catalogue summary.
- `tags`: optional array of 0–12 strings; each 1–32 characters; unique after ordinal-ignore-case normalization.

Display metadata is non-executable and must not control authorization, export resolution or runtime behavior.

### 4.2 Compatibility metadata

`compatibility`:
- `uiPackage`: exactly `@eaos/ui` for Element definitions.
- `runtimeMin`: semantic version string, must agree with the existing version-row RuntimeMin value.
- `runtimeMaxMajor`: non-negative integer, must agree with the existing RuntimeMaxMajor value.
- `adapterContractVersion`: positive integer, initially 1.

The server must parse semantic versions using the existing governed version parser or a shared strict parser. Do not compare version strings lexicographically. Reject malformed versions, prerelease/build syntax unless explicitly supported by the existing runtime compatibility policy, and ranges where maximum major is lower than the minimum major.

A Block's compatibility range must be a subset of the compatible range of every referenced Element and must be supported by the host renderer.

## 5. Element document contract

An Element represents one atomic UI component contract. It is not an arbitrary React component definition and does not contain implementation code.

### 5.1 Element v1 shape

Conceptual example:

```json
{
  "schemaVersion": 1,
  "kind": "Element",
  "display": {
    "name": "Action Button",
    "category": "Actions",
    "description": "A button with a governed action binding.",
    "tags": ["primary-action"]
  },
  "compatibility": {
    "uiPackage": "@eaos/ui",
    "runtimeMin": "1.0.0",
    "runtimeMaxMajor": 1,
    "adapterContractVersion": 1
  },
  "binding": {
    "exportId": "eaos.ui.Button",
    "adapterId": "eaos.ui.Button@1"
  },
  "properties": {
    "type": "object",
    "additionalProperties": false,
    "properties": {
      "label": {
        "type": "string",
        "minLength": 1,
        "maxLength": 80
      },
      "variant": {
        "type": "string",
        "enum": ["default", "secondary", "outline", "ghost", "success", "danger", "info"]
      }
    },
    "required": ["label"]
  },
  "slots": []
}
```

This example illustrates the envelope only. The Button binding is not automatically approved for public website rendering; the exact binding must exist in the source registry. The schema must match the adapter's actual accepted properties, not merely the component's complete TypeScript props.

### 5.2 Binding contract

`binding` has exactly:
- `exportId`: stable EAOS-owned identifier, not a JavaScript module path.
- `adapterId`: stable source-owned adapter identifier including contract major/version.

The catalogue cannot specify:
- Import path or module specifier.
- Export property name outside the allowlist.
- JSX, HTML, CSS, SVG or markup.
- JavaScript, TypeScript, expression, script or callback.
- Dynamic import or runtime package name.
- Arbitrary event name or handler.

The server resolves `exportId` against a source-owned registry. It must reject unknown or disabled entries. The adapterId must exactly match the registry's current adapter contract. The registry is deployed code, not catalogue data.

### 5.3 Element properties

`properties` is a restricted JSON Schema profile describing authorable instance values. It must be an object schema with:
- `type: "object"`.
- `additionalProperties: false`.
- `properties` object.
- `required` array containing only declared property names.
- Explicit bounded defaults only where the adapter defines deterministic default semantics.

A property schema must be a subset of the source adapter's accepted property contract. It may narrow an adapter contract but may not widen it.

A schema cannot make a non-public prop authorable merely because the underlying React component happens to accept it.

### 5.4 Element slots

Element v1 `slots` must be an empty array. Elements are atomic in this release. Composition belongs to Block. If future compound Elements are needed, they require a new document schema version and an explicit compatibility decision.

## 6. Restricted property-schema profile

The v1 profile is deliberately smaller than full JSON Schema. It must be implemented by a deterministic local validator; do not enable arbitrary schema resolution or remote references.

### 6.1 Allowed schema keywords

| Keyword | Allowed form |
|---|---|
| type | object, array, string, number, integer, boolean; null only for an explicitly nullable adapter property |
| properties | object of named property schemas |
| required | unique array of declared property names |
| items | one schema object; tuple schemas are not allowed |
| enum | non-empty scalar array with unique values |
| const | one scalar value |
| default | scalar or bounded JSON value that validates against its schema |
| minimum / maximum | finite numeric bounds |
| minLength / maxLength | non-negative integer bounds |
| minItems / maxItems | non-negative integer bounds |
| pattern | bounded, pre-reviewed regular expression only |
| additionalProperties | exactly false for object schemas |

All other keywords are rejected, including:
- `$schema`, `$id`, `$ref`, `$defs`, `definitions`.
- `$dynamicRef`, `$dynamicAnchor`, `$recursiveRef`.
- `allOf`, `anyOf`, `oneOf`, `not`, `if`, `then`, `else`.
- `patternProperties`, `propertyNames`, `unevaluatedProperties`.
- `contentEncoding`, `contentMediaType`, `format` unless a future explicit allowlist is approved.
- Unknown extension keywords.

### 6.2 Schema constraints

- Maximum schema depth: 12.
- Maximum properties per object: 64.
- Maximum array item count at runtime: 100 unless adapter declares a lower cap.
- Maximum property name: 64 characters.
- Maximum string value: 4,096 characters unless adapter declares a lower cap.
- Maximum enum values: 100.
- Maximum enum scalar string length: 128.
- Maximum pattern length: 128 characters.
- Regex must be compiled with a bounded timeout and reviewed for catastrophic backtracking; reject patterns unsupported by the selected safe regex mode.
- Numeric values must be finite; reject NaN/infinity representations and out-of-range values.
- `minimum` must not exceed `maximum`; `minLength` must not exceed `maxLength`; `minItems` must not exceed `maxItems`.
- `required` entries must be unique and exist in `properties`.
- Enum values must match the declared type and be unique.
- Default values must validate against the same schema and must not override a required value with null.
- Object properties are closed; unknown input properties are rejected, not silently stripped.

### 6.3 Runtime property values

Validate instance values:
1. At draft save, for immediate author feedback.
2. At submission/validation, against the exact Element version schema and adapter.
3. At publication, after dependency and compatibility revalidation.
4. At runtime boundary, as defense in depth.

Runtime validation must not execute schema-authored code. Invalid values cause a controlled render error/fallback for that Element instance; they must not crash the full page or expose internal stack traces.

## 7. Source-owned static export and adapter registry

### 7.1 Registry responsibilities

A source-owned registry entry contains:
- Stable `exportId`.
- Exact root-export symbol and package identity.
- Adapter ID and adapter contract version.
- Eligibility state: enabled/disabled.
- Supported runtime compatibility.
- Accepted property schema or typed validation implementation.
- Safe property projection/normalization.
- Accessibility requirements.
- Event/action mapping contract.
- Supported responsive behavior.
- Error fallback behavior.
- Tests proving binding and contract compatibility.

### 7.2 Registry invariants

- Every enabled exportId resolves to one statically imported public root export.
- No dynamic module resolution is permitted.
- An export is not website-eligible by default.
- Internal exports, hooks, engines, providers and helper functions cannot be registered as renderable Elements.
- An export's full TypeScript props are not automatically authorable.
- Adapter output must be a bounded props object assembled from validated data and trusted runtime context.
- Adapter cannot infer or grant authorization.
- DataTable, Lookup and form/engine-integrated controls remain protected from accidental generic rendering. Their inclusion requires explicit subsystem integration approval and tests.
- Registry changes are source changes and require the relevant code implementation authorization; catalogue authors cannot alter registry behavior.

### 7.3 Initial export eligibility

No component is approved solely by appearing in `src/shared/frontend/ui/src/index.ts`. A future implementation task must build a reviewed registry inventory and classify each export:
- Eligible for public website composition.
- Eligible only inside an approved Block/engine integration.
- Admin/application-only; not website-renderable.
- Not a component (type, hook, token, helper, compatibility constant).

This specification does not declare Button, Input, DataTable, Lookup or any other current export globally eligible.

## 8. Block document contract

A Block is a reusable composition definition, not a React component and not a tenant instance. Its canonical version document defines ordered Element slots and pinned Element versions.

### 8.1 Block v1 shape

Conceptual example:

```json
{
  "schemaVersion": 1,
  "kind": "Block",
  "display": {
    "name": "Call to Action",
    "category": "Marketing",
    "description": "A heading, supporting text and one action."
  },
  "compatibility": {
    "runtimeMin": "1.0.0",
    "runtimeMaxMajor": 1,
    "adapterContractVersion": 1
  },
  "layout": {
    "kind": "stack",
    "gapToken": "space-4",
    "alignment": "stretch",
    "responsive": {
      "small": "stack",
      "medium": "stack",
      "large": "row"
    }
  },
  "children": [
    {
      "slotId": "heading",
      "order": 10,
      "element": {
        "assetId": "11111111-1111-1111-1111-111111111111",
        "versionId": "22222222-2222-2222-2222-222222222222"
      },
      "required": true,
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
      "required": true,
      "propertyDefaults": {
        "label": "Contact us"
      }
    }
  ]
}
```

GUIDs are illustrative. A real Block version must refer to exact Element VersionIds. The `assetId` and `versionId` pair must resolve to the same asset and that asset must have type Element.

### 8.2 Block v1 top-level contract

Allowed fields only:
- `schemaVersion`, `kind`, `display`, `compatibility`, `layout`, `children`.

### 8.3 Layout contract

Layout is structured data, not CSS. V1 supports only a source-owned finite registry of layout kinds and tokens.

Proposed v1 layout vocabulary:
- `kind`: `stack`, `row`, `grid`.
- `gapToken`: one registered design spacing token.
- `alignment`: `start`, `center`, `end`, `stretch`.
- `responsive`: optional map of registered breakpoint names to supported layout kinds.

The registry must be sourced from the canonical design-token package and approved composition renderer. This document does not assert that the above complete renderer/layout registry already exists. Until it is implemented and verified, the Block validator must reject unregistered values rather than accept arbitrary strings.

No raw width/height, CSS property, arbitrary class, style object, media query or breakpoint expression is allowed.

### 8.4 Child contract

Each child entry has exactly:
- `slotId`: unique within Block, 1–64 characters, stable lower-case identifier.
- `order`: integer 0–100,000; unique order is recommended; ties are rejected for deterministic ordering.
- `element.assetId`: canonical Element asset GUID.
- `element.versionId`: exact immutable Element version GUID.
- `required`: boolean.
- `propertyDefaults`: object validated against the exact Element version property schema.

Children must be ordered by `order` and then normalized deterministically. Duplicate slotId, duplicate child instance identity (if an instance identity is present in a future schema), duplicate order, repeated Element reference where not explicitly allowed, and unresolved Element references are validation errors.

V1 Block definition does not include tenant-specific instance IDs or tenant override values. Those belong to the tenant composition contract in Stage 2.15.

### 8.5 Nesting rule

Block v1 children can reference only Element versions. A Block cannot reference another Block. Reject Block-to-Block, Template, Theme or VisualTreatment references in `children`.

This is the proposed first-release bounded graph rule from Stage 2.13 and remains subject to OR-13.1 Owner confirmation.

## 9. Cross-version dependency validation

Block validation requires a catalogue resolver capable of loading referenced versions by immutable VersionId under the same trusted OwnerId context.

For every child:
1. Version exists.
2. Version's parent asset exists.
3. Parent asset type is exactly Element.
4. Version belongs to the same OwnerId unless an explicit cross-owner sharing policy is later approved.
5. Version is Published for Block submission/publication.
6. Version is not Retired.
7. Element document checksum matches the stored checksum.
8. Element document validates under the current supported contract.
9. Element binding exists and is enabled in the source registry.
10. Block runtime compatibility is within the Element and adapter compatibility intersection.
11. `propertyDefaults` validate against that exact Element version's property schema.
12. The child slot ID is unique and order deterministic.

A Block draft may be saved with unresolved references only if the authoring UX explicitly supports an incomplete draft state. Such a draft must remain unvalidated and cannot be submitted or published. Do not persist a false successful validation result.

### 9.1 Reference snapshot

For each resolved dependency, the validator returns a normalized dependency record:
- AssetType = Element.
- AssetId.
- VersionId.
- Version checksum.
- ExportId and adapterId.
- SlotId and order.
- Runtime compatibility intersection.

The catalogue service persists the canonical dependency references in the existing version reference mechanism. The exact JSON representation must be stable, sorted and idempotent. Do not store only mutable AssetKey values.

### 9.2 Dependency drift

A published Block pins exact Element VersionIds. Publishing a newer Element version does not update the Block. To change an Element dependency, create a new Block draft/version and validate it again.

Deprecating an Element does not mutate an already-published Block dependency. Retirement must account for Block dependencies and published website references, as Stage 2.13 specifies. Reference registry mechanics are specified in Stage 2.16, not implemented here.

## 10. Validation pipeline

Validation is layered and deterministic. Each stage returns structured issues with JSON Pointer-like paths, stable codes, message and severity. The existing `AdminExperienceIssue` shape may be reused.

### Stage A — Transport and JSON parsing
- Enforce existing 262,144-byte document limit unless a stricter per-type limit is set.
- Enforce parser maximum depth.
- Reject malformed JSON, non-object root, duplicate property names and invalid UTF-8.
- Do not normalize or write the document if parsing fails.

### Stage B — Common envelope
- Asset type is known and equals document kind.
- schemaVersion is exactly 1.
- Top-level keys are allowlisted.
- Display and compatibility fields are valid.
- Required fields are present and correctly typed.
- Strings are trimmed/normalized only under explicit field rules.

### Stage C — Generic safety
- Reuse executable/remote-content scanning as defense in depth.
- Reject HTML/CSS/script/event-handler content and remote URLs in fields where not explicitly permitted.
- Reject raw markup and style-like keys.
- Reject typography overrides; typography remains governed by canonical EAOS tokens and roles.
- Reject unknown object properties rather than silently ignore them.

### Stage D — Element schema/binding
- Validate restricted JSON Schema profile.
- Resolve exportId and adapterId in static registry.
- Verify adapter property schema subset and compatibility.
- Verify slot list empty for Element v1.

### Stage E — Block composition/dependencies
- Validate layout registry and responsive vocabulary.
- Validate child count and unique slot/order.
- Resolve each Element VersionId and verify AssetId/type/OwnerId.
- Validate Element status, checksum, compatibility and property defaults.
- Reject nested Blocks and unsupported reference types.

### Stage F — Publication readiness
- Re-run validation against current immutable dependencies.
- Require all references to be Published and non-Retired.
- Require all registry bindings enabled.
- Require current adapter compatibility and scope.
- Require reviewer validation checksum to match current canonical document checksum.
- Require existing Author/Reviewer/Publisher separation-of-duties checks.
- Emit a deterministic normalized document, dependency list and checksum.

### 10.1 Validation result

A successful result includes:
- `ok: true`.
- No error-severity issues.
- Normalized canonical document.
- Document checksum.
- Resolved dependency records for Block.
- Registry/adapter contract versions used.
- Compatibility result.

A failed result includes `ok: false`, stable issues and no publishable normalized document.

Warnings may be returned for non-blocking catalogue quality guidance, but a warning must never substitute for a missing dependency, unsupported export or failed safety rule.

## 11. Stable validation issue codes

The following codes are proposed stable API/test contracts. Implementations must not expose exception text as an issue code.

| Code | Meaning |
|---|---|
| `ASSET_TYPE` | Unknown asset type or kind mismatch |
| `SCHEMA_VERSION` | Unsupported typed document schema |
| `UNKNOWN_PROPERTY` | Unknown top-level or nested contract property |
| `REQUIRED` | Required field absent |
| `INVALID_TYPE` | JSON value type mismatch |
| `DUPLICATE_PROPERTY` | Duplicate JSON object key |
| `DISPLAY_NAME` | Invalid display name |
| `CATEGORY_UNKNOWN` | Category not in governed registry |
| `COMPATIBILITY_VERSION` | Invalid runtime version/range |
| `EXPORT_UNKNOWN` | exportId not in static allowlist |
| `EXPORT_DISABLED` | Binding exists but is not enabled |
| `ADAPTER_MISMATCH` | adapterId does not match registered contract |
| `PROPERTY_SCHEMA_KEYWORD` | Unsupported schema keyword |
| `PROPERTY_SCHEMA_INVALID` | Invalid restricted property schema |
| `PROPERTY_VALUE_INVALID` | Property default/instance value fails schema |
| `ELEMENT_SLOTS_UNSUPPORTED` | Element v1 contains slots |
| `BLOCK_LAYOUT_UNKNOWN` | Layout kind/token/breakpoint not registered |
| `BLOCK_CHILD_LIMIT` | Block child count exceeds limit |
| `BLOCK_SLOT_DUPLICATE` | Duplicate slot ID |
| `BLOCK_ORDER_DUPLICATE` | Duplicate child order |
| `BLOCK_NESTING_UNSUPPORTED` | Block references another Block |
| `REFERENCE_NOT_FOUND` | Referenced version cannot be resolved |
| `REFERENCE_TYPE` | Reference resolves to wrong asset type |
| `REFERENCE_OWNER` | Reference crosses unauthorized owner scope |
| `REFERENCE_NOT_PUBLISHED` | Dependency is not Published |
| `REFERENCE_RETIRED` | Dependency is Retired |
| `REFERENCE_CHECKSUM` | Stored and resolved checksum differ |
| `RUNTIME_INCOMPATIBLE` | Runtime/adapter compatibility intersection is empty |
| `EXECUTABLE_CONTENT` | Executable/remote content is present |
| `TYPOGRAPHY_PROPERTY_FORBIDDEN` | Asset attempts to redefine canonical typography |
| `DOCUMENT_LIMIT` | Document or nested payload exceeds limits |
| `VALIDATION_STALE` | Validated checksum/dependency snapshot is stale |

Paths should identify exact JSON locations, e.g. `children[1].element.versionId`. Do not return tenant secrets, connection details or internal exception data.

## 12. Limits and denial-of-service controls

Proposed per-type limits (all subject to implementation profiling):

| Limit | Element | Block |
|---|---:|---:|
| Document UTF-8 bytes | 64 KB | 128 KB |
| JSON depth | 16 | 16 |
| Property schema depth | 12 | N/A |
| Properties per Element | 64 | N/A |
| Slots/children | 0 | 64 |
| Display tags | 12 | 12 |
| String property value | 4,096 chars | 4,096 chars |
| Validation issues returned | 200 | 200 |

The existing 256 KB common parser cap remains the outer safety limit. Per-type caps are stricter. Implementation must count UTF-8 bytes, not UTF-16 character count. Enforce limits before expensive recursive validation or dependency fan-out.

Do not make unbounded remote calls while validating a Block. Resolve all dependency IDs in a bounded batch where supported, cap resolver work and apply cancellation/timeouts. Catalogue validation must not accept client-supplied connection strings or database identifiers.

## 13. Lifecycle and publication integration

Reuse existing Admin Experience lifecycle and authorization:
- DraftWrite for create/update draft.
- Submit/review/validate capabilities already defined by the current permission model.
- Publish only after validation and separation-of-duties checks.
- Deprecate/retire only through separately authorized lifecycle operations.

Element/Block validators are pure validation/domain services. They do not grant permissions or perform lifecycle transitions.

Required publication conditions:
- Canonical document is valid and checksum is current.
- All referenced dependencies resolve and are Published.
- Binding and adapter are enabled.
- Compatibility is satisfied.
- Scope is valid and existing publish policy permits it.
- Reviewer/Publisher separation-of-duties requirements pass.
- No stale validation result is reused after document/dependency/registry changes.

Existing published document immutability, audit, ETag and concurrency behavior must remain intact.

## 14. Existing Admin Experience extension points

Implementation, when authorized, should extend these existing locations rather than create a parallel subsystem:

| Existing location | Required extension |
|---|---|
| `AdminExperienceModels.cs` | Add Element/Block asset type constants and exact URL segment mappings |
| `AdminExperienceDocumentValidator.cs` | Dispatch to dedicated Element and Block validators; preserve existing validators |
| `AdminExperienceCatalogueService.cs` | Resolve Block dependencies and persist canonical dependency references; preserve lifecycle |
| `AdminExperienceApi.cs` | Reuse existing asset/version API routing; expose no unvalidated bypass |
| `AdminExperienceEntityConfiguration.cs` | Add Element/Block to asset type constraint; retain existing version constraints |
| Existing migration/model snapshot | Add only required additive constraint/metadata changes |
| Existing Admin Experience tests | Add typed validator, lifecycle, dependency and API coverage |

Potential dedicated validator types (names are proposals, not existing verified files):
- `ElementDefinitionValidator`
- `BlockDefinitionValidator`
- `RestrictedPropertySchemaValidator`
- `IAdminElementBindingRegistry`
- `IAdminExperienceDependencyResolver`

Do not change current Template, Theme or VisualTreatment document schemas. Do not change shared UI exports, DataTable, Lookup, Form/List/Navigation/Entity Workspace engines or Studio runtime in this stage.

## 15. Required test matrix

Tests must be added and run only under a subsequent implementation authorization. This specification does not claim test execution.

### 15.1 Element positive cases
- Valid Element v1 envelope.
- Each explicitly registered export/adapter pair.
- Valid bounded property schema.
- Optional properties and valid defaults.
- Enum and numeric/string boundaries.
- Canonical checksum stable across object-key ordering.

### 15.2 Element negative cases
- AssetType/kind mismatch.
- Unknown top-level, binding or property-schema keyword.
- Missing required metadata.
- Duplicate JSON keys.
- Unsupported schema version.
- Remote `$ref`, `$dynamicRef`, `oneOf`, `patternProperties`.
- `additionalProperties: true`.
- Invalid required names, duplicate enum values or inverted bounds.
- Unsupported export, disabled export, adapter mismatch.
- Element slots non-empty.
- Executable strings, markup, CSS, script, event-handler fields, remote URL.
- Oversized document, excessive depth, regex timeout.

### 15.3 Block positive cases
- Valid Block with one or more eligible Element versions.
- Stable child order and unique slots.
- Valid property defaults for each exact Element version.
- Valid registered layout tokens and breakpoints.
- Dependency compatibility intersection is non-empty.
- Canonical dependency references sorted and stable.

### 15.4 Block negative cases
- Wrong reference asset type.
- Missing, Draft, Submitted, ValidationFailed, Deprecated (for new publication) or Retired dependency.
- Cross-owner dependency without explicit policy.
- AssetId does not match VersionId parent.
- Invalid or stale checksum.
- Unknown/disabled Element binding.
- Invalid property defaults.
- Duplicate slot/order.
- Empty or excessive children where required.
- Nested Block.
- Unknown layout token, raw CSS/style or arbitrary breakpoint.
- Runtime compatibility mismatch.
- Resolver timeout, partial dependency result or dependency count overflow.

### 15.5 Non-regression
- Existing Template/Theme/VisualTreatment validation tests unchanged and passing.
- Existing catalogue lifecycle, ETag, audit and separation-of-duties tests.
- Existing storage/API/production identity tests.
- Existing public export boundary tests.
- DataTable and Lookup compatibility tests.
- No migration modifies existing asset documents or checksums.

## 16. Unresolved design gates

The following require Owner confirmation or a later design stage:
1. OR-13.1 — Platform-owned Block definitions and no nested Blocks in first release.
2. OR-13.2 — Normalized render manifest stored in immutable ContentRevision snapshot.
3. OR-13.3 — Platform reference registry plus tenant outbox/reconciliation.
4. OR-13.4 — Retirement blocked while global reconciliation is stale/incomplete.
5. Exact website-renderable export registry inventory and category registry.
6. Final layout token/breakpoint registry and renderer capabilities.
7. Final numeric limits after implementation profiling.

This specification recommends the Stage 2.13 directions but does not mark them Owner-approved. The existing OR-11.1 through OR-11.5 approvals remain binding.

## 17. Completion record

- Verified branch head before work: `7def5d67662e8248259dbfece26bd4db41266b75`.
- Inspected existing Admin Experience models, validator, catalogue service, EF configuration and API boundary.
- Inspected current `@eaos/ui` root exports.
- Defined Element v1 and Block v1 document contracts.
- Defined restricted property-schema profile, static export/adapter registry contract and dependency validation.
- Defined validation pipeline, stable issue codes, resource limits and test matrix.
- No source, tests, schema, dependency or runtime changes.
- Tests/builds not run.

**Stage 2.14 outcome:** Element and Block catalogue contracts and validation requirements are specified. Implementation remains gated by explicit Owner authorization and the outstanding decisions listed above.
