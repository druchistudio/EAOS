# DruChi Elements — Stage 2.8 Batch A Detailed Implementation Task Breakdown

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-8  
**Version:** 1.0  
**Status:** Owner-approved planning deliverable; implementation not yet authorized  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `81bcdee1b23f0d67a435eb46458937e5099b6f46`  
**Parent:** Stage 2.7 Consolidated Implementation Gap Analysis and Owner Review Plan  
**Owner decision:** OR-01 through OR-10 approved; Lucide React selected for the shared icon direction

## 1. Purpose

This document decomposes **Batch A — Catalogue Metadata and Public Export Contract** into implementation-ready tasks, file-level investigation targets, proposed contracts, validation behavior, tests, dependencies, risks and acceptance criteria.

Stage 2.8 is documentation-only. It does not change source code, tests, exports, dependencies, package manifests, configuration or runtime behavior. A separate explicit Owner instruction is required before implementation begins.

Batch A is deliberately limited to the safe catalogue metadata-to-public-export binding contract. It does not implement new UI elements, Dialog, Navigation, Card, Toast, media services, or the shared Lucide Icon component. Lucide React is an approved library direction and is planned as a later separately gated work item under Batch E.

## 2. Verified repository baseline and constraints

### 2.1 Verified source boundary

- Public package root: `src/shared/frontend/ui/src/index.ts`.
- Package identifier constant: `DRUCHI_ELEMENTS_PACKAGE = "@eaos/ui"`.
- Existing Studio compliance inventory: `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`.
- Existing compliance tests: `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts`.
- Existing public component API specification: `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`, status Draft for owner review.
- Existing treatment is a separate `@eaos/ui/treatment` entry and is explicitly excluded from the current element compliance matrix.

### 2.2 Important distinction

The current compliance matrix is descriptive audit metadata. It is not a persisted runtime component registry and must not be silently repurposed as one.

The implementation must first locate and inspect any current Studio catalogue consumer, model schema, persistence boundary and rendering/preview resolver. Batch A must integrate with the existing architecture if one exists. It must not create a competing registry, storage table, catalogue API or renderer merely because the compliance matrix is not runtime metadata.

### 2.3 Non-negotiable constraints

1. Only explicitly approved root exports from `@eaos/ui` are eligible for public element binding.
2. No arbitrary module path, import string, package name, HTML, CSS, JavaScript, expression or SVG payload is executable through metadata.
3. No consumer bypass of the public package boundary.
4. Do not change component implementations or existing component behavior in Batch A.
5. Do not modify EAOS Core, shared engines, Form View, List View, Navigation Engine, Entity Workspace, DataTable or Lookup responsibilities.
6. Do not expose internal Dialog, Navigation, Popover or Command through catalogue bindings.
7. Do not include Visual Treatment definitions or Blocks & Sections as atomic element exports.
8. Do not add dependencies or a new metadata persistence store without a separately reviewed requirement.
9. Preserve compatibility with current catalogue and compliance views; migration must be additive or explicitly versioned.
10. Tests must be executed and results recorded during an authorized implementation stage. Test file presence alone is not pass evidence.

## 3. Proposed target architecture

Batch A should establish a deterministic, non-executable resolution chain:

1. Studio catalogue record stores a stable catalogue element ID and governed public export identifier.
2. A typed catalogue contract validates shape, version, category and status.
3. A static allowlist maps approved export identifiers to known public exports from `@eaos/ui`.
4. A resolver returns a validated resolution result or a structured unsupported/invalid result.
5. Existing Studio authoring/preview consumers use that result through their existing integration boundary.
6. Rendering remains in the existing approved component/preview architecture; metadata cannot select arbitrary source modules.

The exact runtime integration point must be confirmed by source inspection during implementation. Do not invent a new renderer or assume a specific existing registry location.

## 4. Proposed metadata contract

The following is a design proposal, not an existing implemented schema. The implementation owner must align names and versioning with repository conventions before coding.

### 4.1 Element record

A minimal candidate shape:

```ts
type CatalogueElementStatus = "active" | "deprecated" | "preview" | "unsupported";

type CatalogueElementCategory =
  | "input"
  | "action"
  | "data-display"
  | "feedback"
  | "navigation-presentation"
  | "layout"
  | "media"
  | "other";

interface CatalogueElementRecord {
  schemaVersion: 1;
  id: string;                 // Stable catalogue identity
  name: string;               // Display name; not an import path
  description?: string;
  category: CatalogueElementCategory;
  publicExport: string;       // Exact allowlisted export identifier
  status: CatalogueElementStatus;
  aliases?: readonly string[];
  tags?: readonly string[];
}
```

Implementation notes:

- `id` is stable catalogue identity; it must not be derived from mutable display text.
- `name` is presentation-only and never used for module resolution.
- `publicExport` is an identifier matched exactly against a static allowlist. It is not a path and is never passed to `import()`, `require()` or filesystem resolution.
- The category vocabulary must be reconciled with the existing Studio catalogue model rather than replacing it without migration.
- Keep the first version minimal. Do not add arbitrary prop schemas, slot definitions, dynamic render expressions, CSS or executable behavior in this batch.
- Aliases must resolve to one canonical catalogue ID/export; duplicate active records for the same identity must be rejected or explicitly reconciled.
- Deprecated records remain resolvable only if the compatibility policy explicitly permits them; do not silently redirect to a different component.

### 4.2 Separate non-element record kinds

Do not encode every catalogue row as an element. The catalogue needs explicit classification for concepts that are not public components.

Candidate discriminated kinds:

```ts
type CatalogueEntry =
  | { kind: "element"; element: CatalogueElementRecord }
  | { kind: "composition"; id: string; name: string; owner: string }
  | { kind: "visual-treatment"; id: string; name: string; treatmentRef: string }
  | { kind: "interaction-preset"; id: string; name: string; presetRef: string }
  | { kind: "engine-capability"; id: string; name: string; engine: string }
  | { kind: "block-or-section"; id: string; name: string; owner: string }
  | { kind: "not-element"; id: string; name: string; reason: string };
```

This is a classification proposal. Exact kinds and required fields must be aligned with existing Studio catalogue metadata before implementation. In particular, a reference string such as `treatmentRef` must itself resolve through a separately governed allowlist; it is not an arbitrary path.

## 5. Public export allowlist design

### 5.1 Source of truth

The source of truth for public export eligibility is the actual value exports in:

`src/shared/frontend/ui/src/index.ts`

The allowlist must be explicit and reviewed. It must not be generated by blindly exporting every value from the package or scanning arbitrary source files at runtime.

The current root file includes rendered components such as Button, DataTable, Input, Textarea, Select, Lookup, Checkbox, RadioGroup, Switch, Slider, DatePicker, DateRangePicker, TimePicker, FileUpload, Label, Description, ErrorMessage, RequiredIndicator, FormField, Form, FieldGroup, FieldArray, FormSection and FormWizard. It also exports hooks, types and constants. Only approved rendered component exports may be classified as element targets.

### 5.2 Export classification

The implementation must distinguish:

- **Rendered component export:** eligible for allowlist consideration.
- **Type-only export:** never a runtime element target.
- **Hook/provider:** not a standalone catalogue element unless a separately approved composition contract says otherwise.
- **Constant/compatibility contract:** not a rendered element.
- **Internal source:** not eligible.
- **Separate package subpath (e.g. `./treatment`):** excluded from atomic element binding unless separately approved.

### 5.3 Allowlist shape (illustrative)

```ts
interface PublicElementExport {
  readonly exportName: string;
  readonly catalogueId: string;
  readonly status: "approved" | "deprecated";
}

// Illustrative only. The final registry must be derived from
// the reviewed current public export inventory and repository conventions.
const PUBLIC_ELEMENT_EXPORTS = [
  { exportName: "Button", catalogueId: "button", status: "approved" },
  { exportName: "Input", catalogueId: "input", status: "approved" },
] as const;
```

Implementation requirements:

- Exact case-sensitive match.
- Static literal identifiers.
- One canonical mapping per active catalogue ID.
- No dynamic import, eval, Function constructor, path concatenation or package resolution.
- Export allowlist and package root exports must be checked for drift in CI/tests.
- Internal Dialog, Navigation, Popover and Command remain excluded.
- DataTable and Lookup remain their existing canonical exports.

## 6. Runtime resolution contract

Candidate resolver result:

```ts
type CatalogueResolution =
  | { ok: true; catalogueId: string; exportName: string }
  | {
      ok: false;
      code:
        | "invalid-record"
        | "unknown-export"
        | "non-public-export"
        | "deprecated-export"
        | "duplicate-identity"
        | "unsupported-schema-version";
      message: string;
    };
```

Rules:

1. Validate schema and required fields before resolution.
2. Resolve only exact identifiers in the static allowlist.
3. Never fall back to a similarly named export.
4. Never dynamically import a string from metadata.
5. Never accept a source path or package subpath in place of an export identifier.
6. Distinguish an unknown identifier from a known but non-public/internal identifier.
7. Reject unsupported schema versions safely.
8. Reject duplicate active IDs and conflicting aliases deterministically.
9. Treat persisted/remote catalogue metadata as untrusted input.
10. Return structured errors suitable for Studio authoring UI; do not crash the application or fabricate a successful component binding.

The resolver must not enforce user permissions or plugin entitlements. Authorization remains with the existing server/application boundaries.

## 7. Detailed task breakdown

| Task | Description | Candidate files / areas | Dependency | Deliverable |
|---|---|---|---|---|
| A-01 | Repository discovery and integration-point confirmation | Studio catalogue model/API, preview/render consumer, existing model schemas, package workspace | None | Verified integration-point map |
| A-02 | Public export inventory classification | `src/shared/frontend/ui/src/index.ts`, root export tests | A-01 | Reviewed export inventory: component vs type/hook/provider/constant |
| A-03 | Catalogue record schema proposal finalization | Existing catalogue metadata types and persistence contracts | A-01, A-02 | Versioned typed record contract |
| A-04 | Entry-kind classification | Compliance matrix, catalogue model and treatment/block metadata boundaries | A-03 | Explicit element/non-element classification |
| A-05 | Static public export allowlist | New or existing module location selected after A-01 | A-02, A-03 | Typed, static allowlist |
| A-06 | Catalogue record validation | Existing validation conventions and catalogue service | A-03, A-05 | Deterministic validation result |
| A-07 | Safe export resolver | Existing Studio catalogue resolution boundary | A-05, A-06 | Resolver with no dynamic module resolution |
| A-08 | Existing consumer integration | Existing Studio catalogue/preview consumer identified in A-01 | A-07 | Existing flow uses validated resolution |
| A-09 | Compatibility and migration | Existing persisted records/API response shape discovered in A-01 | A-03, A-08 | Additive/versioned compatibility plan and migration if required |
| A-10 | Boundary and drift tests | UI root exports, Studio catalogue tests, architecture tests | A-05–A-09 | Tests preventing unapproved export bindings |
| A-11 | Documentation and catalogue reconciliation | Stage 2 governance documents and DTS-177 draft | A-03–A-10 | Updated API/catalogue contract documentation |
| A-12 | Verification and review gate | Relevant package and Studio test/build commands | A-10, A-11 | Test/build report and Owner review package |

**File-path discipline:** Candidate locations for new modules are intentionally not prescribed until A-01 identifies the current ownership boundary. Do not create a new `registry`, API, database table or renderer before that discovery task.

## 8. Detailed acceptance criteria

### AC-A1 — Public boundary
- Every active element record maps to one exact export identifier in the approved root allowlist.
- No internal source file or unapproved subpath is accepted.
- Type-only exports, hooks and constants cannot be treated as rendered components.

### AC-A2 — Metadata safety
- Unknown fields are handled according to a documented strictness policy.
- Unsafe values such as paths, HTML, CSS, JavaScript and expressions are rejected or treated as inert descriptive text only where allowed.
- No catalogue value is evaluated or executed.

### AC-A3 — Deterministic resolution
- Valid records resolve to exactly one approved export.
- Invalid, unknown, non-public, deprecated and duplicate cases produce stable structured outcomes.
- No fuzzy matching or silent fallback occurs.

### AC-A4 — Compatibility
- Existing catalogue authoring and viewing workflows remain functional.
- Existing persisted metadata is either compatible or migrated through a documented additive/versioned path.
- Existing IDs and consumer references are not silently renamed.

### AC-A5 — Architecture
- No duplicate registry, metadata persistence store, renderer or plugin model is created.
- Existing engines and public component contracts remain unchanged.
- Lookup and DataTable remain canonical and behaviorally unchanged.

### AC-A6 — Tests
- Unit tests cover valid records, invalid shape, unsupported version, unknown export, internal export, type/hook/constant exclusion, duplicate IDs, alias collision and deprecated entries.
- Architecture tests verify that no consumer imports internal foundation modules as public elements.
- A drift test verifies the allowlist against the actual root export inventory.
- Existing relevant tests are executed and results recorded.

### AC-A7 — Operational verification
- TypeScript build/typecheck succeeds for affected packages.
- Relevant Studio tests pass.
- Existing UI and Studio consumer builds remain successful.
- Any baseline failure is recorded with exact command, output and triage; it is not reported as a pass.

## 9. Test plan

Proposed test coverage, subject to existing test conventions:

| Test group | Required cases |
|---|---|
| Schema validation | Required fields, wrong types, empty ID, unsupported schema version, unknown fields |
| Export allowlist | Valid Button/Input/DataTable/Lookup; unknown name; case mismatch; internal Dialog/Popover/Command/Navigation |
| Export kind | Type-only export, hook, provider, constant and component classification |
| Duplicate handling | Duplicate IDs, duplicate export mapping, alias collisions, conflicting status |
| Safe resolver | No dynamic path resolution; deterministic structured error; no fallback |
| Compatibility | Existing catalogue fixtures/records remain readable or migrate as specified |
| Boundary enforcement | Public root export only; no consumer foundation imports |
| Regression | Existing Lookup, DataTable, Form and component boundary tests |

Test commands must be discovered from the current workspace scripts during implementation. Do not invent a command or add a new test framework.

## 10. Dependencies, risks and mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| Compliance matrix mistaken for runtime registry | Duplicate or disconnected catalogue architecture | A-01 confirms actual runtime consumer and persisted model first |
| Public root exports include non-elements | Unsafe or invalid catalogue targets | Explicit export-kind classification |
| Existing catalogue metadata has a different schema | Breaking persisted content or authoring UI | Inspect actual records; additive/versioned migration |
| Dynamic imports are used for convenience | Arbitrary module resolution and supply-chain/security risk | Static allowlist and resolver |
| Internal primitives become accidentally public | API leakage and duplicate component contracts | Negative tests for Dialog/Navigation/Popover/Command |
| New registry duplicates existing metadata | Conflicting sources of truth | Extend the existing owner boundary only after A-01 |
| Batch A expands into new UI implementation | Scope creep and regression | No component behavior or new UI element work in Batch A |
| Icon selection is bundled into Batch A | Unreviewed dependency/API expansion | Lucide React shared Icon API remains a later Batch E task |

## 11. Implementation sequencing and stop gates

1. **A-01 discovery gate:** Stop if the actual catalogue consumer, persistence and resolver ownership are unclear. Report findings before proposing new files.
2. **A-02 export gate:** Stop if the root export inventory and component/type distinctions cannot be made deterministically.
3. **A-03/A-04 contract gate:** Review the schema and classification with Owner before implementation.
4. **A-05/A-07 safety gate:** Verify static allowlist and resolver design; no dynamic resolution permitted.
5. **A-08/A-09 integration gate:** Confirm no duplicate registry/store/renderer and no breaking migration.
6. **A-10 test gate:** Add and execute targeted tests.
7. **A-12 release gate:** Present code diff, tests/builds, compatibility and security evidence to Owner. Do not continue to Batch B without review.

## 12. Out of scope for Batch A

- Implementing Lucide React shared Icon component or icon picker.
- Installing/upgrading dependencies or editing package manifests.
- Dialog accessibility implementation or public export.
- Navigation component/public API changes.
- Card, Badge, Alert, Toast, Tooltip, Tabs, Skeleton, Rating or chart implementations.
- Media upload, storage adapter, gallery or asset management.
- Visual Treatment engine changes or preset creation.
- Blocks & Sections or website template implementation.
- Changes to DataTable, Lookup, Form View, List View, Navigation Engine or Entity Workspace behavior.
- Any EAOS Core or backend changes.

## 13. Owner approval and implementation authorization

The Owner has already approved OR-01 through OR-10 and the Lucide React direction. This document translates Batch A into a task plan; it does not grant source-change permission.

Before implementation, the Owner must explicitly authorize a statement equivalent to:

**“Authorize implementation of Stage 2.8 Batch A tasks A-01 through A-12 within the documented scope and stop gates.”**

If the Owner authorizes only a subset, work must be limited to that subset. If A-01 reveals that the current architecture differs from this plan, stop and return an evidence-based amendment for review before creating new architecture.

## 14. Stage 2.8 completion record

- Branch head verified before work: `81bcdee1b23f0d67a435eb46458937e5099b6f46`.
- Root `@eaos/ui` export inventory inspected.
- Studio compliance matrix inspected and distinguished from runtime registry.
- DTS-177 draft inspected; it remains a draft and does not itself approve the proposed schema.
- Detailed tasks A-01 through A-12 documented.
- Candidate contracts, resolver behavior, acceptance criteria, tests, risks and stop gates documented.
- Source code changed: none.
- Tests/builds run: none.
- Dependencies/configuration/runtime behavior changed: none.

**Stage 2.8 outcome:** Batch A is decomposed into a reviewable implementation plan. The next step is Owner authorization for implementation. No implementation work is authorized by this document.
