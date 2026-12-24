# DruChi Elements — Consolidated Implementation Gap Analysis and Owner Review Plan

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-7  
**Version:** 1.0  
**Status:** Submitted for Owner Review — No implementation authorization granted  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `6320fdd6023d97b29b27d399be4873fbde485a47`  
**Scope:** DruChi Elements catalogue compliance and public component API readiness

## 1. Executive decision

Stages 2.1–2.6 have established the catalogue inventory, reconciled it against the repository, verified selected source and tests, inspected metadata/export boundaries, classified catalogue gaps, mapped catalogue items to source, and inspected non-public foundations.

The evidence does **not** justify building a new component library or promoting every catalogue reference into a standalone component. The recommended direction is:

1. Preserve `@eaos/ui` as the only public reusable element package and its root `index.ts` as the public component boundary.
2. Reuse existing public elements and extend them only where a concrete, evidenced requirement cannot be met through existing props, slots, composition or Visual Treatment.
3. Keep navigation, list, form, entity workspace and notification orchestration behavior in their owning engines/subsystems.
4. Keep Popover and Command internal to canonical Lookup.
5. Treat visual references as variants, compositions, treatments or presets unless a distinct semantic and behavioral contract is demonstrated.
6. Close verification gaps before declaring an element missing.
7. Make implementation conditional on explicit Owner approval of the scope, public API, priority and acceptance criteria in this document.

**No code implementation is authorized by this document.** It is a decision package for Owner review.

## 2. Evidence baseline

The following documents are the evidence baseline for this review:

| Stage | Governance document | Purpose |
|---|---|---|
| 2.1 | `DRUCHI-ELEMENTS-STAGE-2-1-CATALOGUE-RECONCILIATION.md` | Reconciles the 34-section, 1,849-line owner catalogue and visual references |
| 2.2 | `DRUCHI-ELEMENTS-STAGE-2-2-SOURCE-AND-TEST-VERIFICATION.md` | Verifies selected public components, source paths and existing test files |
| 2.3 | `DRUCHI-ELEMENTS-STAGE-2-3-CATALOGUE-METADATA-AND-EXPORT-BINDING.md` | Establishes catalogue metadata versus runtime metadata and safe export binding |
| 2.4 | `DRUCHI-ELEMENTS-STAGE-2-4-CATALOGUE-GAP-CLASSIFICATION-AND-READINESS.md` | Classifies catalogue entries and implementation readiness |
| 2.5 | `DRUCHI-ELEMENTS-STAGE-2-5-DETAILED-ELEMENT-TO-SOURCE-MAPPING.md` | Maps functional families and visual references to exact source/test/engine ownership |
| 2.6 | `DRUCHI-ELEMENTS-STAGE-2-6-INTERNAL-FOUNDATION-VERIFICATION.md` | Inspects Dialog, Navigation, Popover, Command, Surface, icons, StatusBanner and FileUpload |

Evidence interpretation rules:

- A source file proves that implementation code exists, not that it is public, complete, accessible or production-ready.
- A test file proves that tests are authored, not that they pass.
- No tests/builds were run during the docs-only audit stages.
- Absence from a root export does not prove absence from the repository.
- An unresolved verification item must not be labelled a confirmed implementation gap.
- This plan is based on inspected source snapshots at the commits recorded in the preceding stage documents; later repository changes require re-verification before implementation.

## 3. Governing architecture and non-negotiable boundaries

### 3.1 Public component boundary

- `src/shared/frontend/ui/src/index.ts` is the authoritative public root export inventory for `@eaos/ui`.
- Public catalogue metadata may reference only explicitly allowlisted exports from that boundary.
- Catalogue records must not accept arbitrary module paths, package imports, HTML, CSS, JavaScript, executable expressions or runtime component names.
- Internal files and subpath exports must not be treated as public unless explicitly documented and approved.

### 3.2 Ownership boundaries

| Capability | Owner | DruChi Elements responsibility |
|---|---|---|
| Reusable controls and presentation primitives | `@eaos/ui` | Stable, accessible presentation API |
| Navigation resolution and behavior | Navigation Engine | Render through approved presentation contract; do not duplicate routing/authorization |
| Metadata-driven list lifecycle/data/actions | List View Engine | Reusable display controls and supported slots |
| Form lifecycle, metadata, validation and hydration | Form View / Form Engine | Controls and presentation composition; preserve lifecycle contract |
| Workspace lifecycle and state | Entity Workspace | Presentation primitives consumed through existing adapters |
| Visual presets, tokens and treatment rendering | Visual Treatment subsystem | Reuse existing treatment contract; do not create another renderer |
| Media authorization, upload, storage and deletion | Server-side media/application services | Browser selection/presentation only; no security decisions |
| Notification queue, timing and cross-route delivery | Owning application/platform service | Presentation surface only, if a shared contract is approved |

### 3.3 Protected existing capabilities

No implementation proposal may regress:

- Canonical public Lookup; no parallel Combobox, Command, Popover, SearchInput or LookupField public family.
- DataTable behavior and compatibility, including search/filter, client/server semantics, sorting, pagination, selection, column capabilities, toolbar/row actions, loading/error/empty states and existing treatment integration.
- Form View lifecycle, metadata resolution, validation, hydration, FieldBinding and composition contracts.
- Navigation Engine behavior and shell navigation host.
- Visual Treatment definitions, validation, preset separation, token precedence, rendering and persistence.
- Existing public Button/Input/Slider/Date/Time and other verified component contracts.
- Accessibility, keyboard behavior, focus management, responsive behavior and controlled/uncontrolled compatibility.

## 4. Consolidated gap register

Priority definitions:

- **P0 — Boundary/contract blocker:** Must be resolved before any affected public API or catalogue binding can ship.
- **P1 — High value:** Candidate for the first implementation batch after approval.
- **P2 — Follow-up:** Useful but not required to establish the first compliant catalogue increment.
- **V — Verification only:** Evidence is insufficient to call it an implementation gap.
- **N/A — Not a standalone element:** Represent through existing elements, composition, treatment or engine capability.

| ID | Catalogue area | Current evidence | Classification | Priority | Recommended disposition |
|---|---|---|---|---|---|
| G-01 | Public catalogue-to-export binding | Compliance matrix is descriptive; root exports are authoritative | Metadata/binding contract gap | P0 | Define and validate allowlisted export identifiers before runtime use |
| G-02 | Dialog / Modal | Internal Dialog exists; incomplete focus containment and no direct shared component test identified | Existing internal; public readiness gap | P0 | Accessibility and API preflight; do not expose yet |
| G-03 | Popover / Command / Combobox internals | Internal Radix/cmdk adapters are used by Lookup | Internal foundation, not a gap | N/A | Keep internal; preserve canonical Lookup |
| G-04 | Navigation Menu / Tree | Internal navigation presentation exists; Navigation Engine and shell host own behavior/integration | Engine-owned + internal presentation | P0 boundary; no new engine | Specify presentation contract and test evidence; do not duplicate engine |
| G-05 | Card / Panel / Tile | Treatment Surface exists; semantic Card contract not established | Existing treatment + semantic gap-to-verify | V then P2 | Search existing source/usages and requirements before proposing a Card API |
| G-06 | Icons / Icon Picker | Local SVG map and direct Lucide imports; no shared root icon contract verified | Shared API gap-to-verify | V | Decide approved icon package, names, accessibility and tree-shaking contract |
| G-07 | Alert / Status Banner | Studio-private StatusBanner exists and has a focused test | Application-specific existing | P2 | Reuse locally; only generalize with product-neutral requirements |
| G-08 | Toast / Notification | No shared queue/orchestration contract verified | Service and presentation gap-to-verify | V | Inspect existing app/platform notification services before proposing UI |
| G-09 | File Upload | Public FileUpload is selection-only | Existing public element | P1 only if upload workflow is approved | Keep selection API separate from server upload/storage |
| G-10 | Image / Video / Audio preview and gallery | File selection is not media preview or management | Gap-to-verify | V/P2 | Inspect existing media presentation and server services; do not infer storage capability |
| G-11 | Skeleton / Progress / Rating / remaining catalogue families | No complete internal-source verification recorded for every family | Gap-to-verify | V | Perform targeted source and consumer search before classifying |
| G-12 | Visual-reference variants | Many references map to compositions, treatments and presets | Not standalone elements | N/A | Bind to approved composition/treatment metadata, not one component per image |
| G-13 | Blocks & Sections | Website composition concepts belong to Studio content/template domain | Studio builder/content capability | P1 boundary | Keep separate from low-level UI element catalogue |
| G-14 | Test evidence | Existing test files identified but not run in audit | Verification gap | P0 before release | Run targeted tests and record actual outcomes in implementation stage |

### 4.1 Confirmed reusable public elements

The audit verified existing public exports and implementation evidence for these areas; reuse should be the default:

- Button and its supported variants, sizes, semantic actions and treatment integration.
- Input and its supported input types, validation states and FieldBinding integration.
- Slider.
- Form and form composition/control family, including date/time controls and state utilities.
- Canonical Lookup.
- DataTable and its associated supported capabilities.
- FileUpload as a local file-selection control.
- Existing design token and Visual Treatment subsystems through their established entry points.

The catalogue must not create duplicate components merely to give existing capabilities new names.

## 5. Recommended implementation sequence

The sequence below is proposed, not approved. Work must stop at each Owner gate where approval is required.

### Batch A — Catalogue metadata and public export contract (P0)

**Objective:** Make catalogue records safely and unambiguously resolve to supported public elements.

Proposed scope:
- Define a typed, versioned catalogue record contract.
- Record stable catalogue ID, display name, category, public export identifier, supported package/API version, capabilities, allowed composition references and status.
- Validate each public export identifier against a static allowlist derived from `@eaos/ui` root exports.
- Represent aliases and deprecated catalogue names explicitly without creating duplicate runtime components.
- Classify non-elements, treatments, presets, compositions and engine-owned capabilities distinctly.
- Provide deterministic unresolved/unsupported states instead of dynamic imports or fallback execution.

Acceptance criteria:
1. Unknown export identifiers are rejected.
2. No catalogue value can cause arbitrary import, HTML, CSS or JavaScript execution.
3. Every active element record resolves to exactly one approved public export or explicitly approved composition contract.
4. Internal-only foundations cannot be referenced as public elements.
5. Existing catalogue display and authoring workflows remain compatible or have a documented migration.
6. Contract validation has unit tests for valid, unknown, deprecated, duplicate and unsafe records.

**Owner gate A:** Approve the metadata schema, public export binding model and compatibility/migration policy before implementation.

### Batch B — Existing component reuse and conformance verification (P1)

**Objective:** Prove that the catalogue uses existing public elements correctly before creating extensions.

Proposed scope:
- Reconcile catalogue props/variants to actual Button, Input, Slider, Lookup, Form, DataTable, date/time and FileUpload APIs.
- Identify unsupported visual-reference behavior that cannot be composed from existing contracts.
- Verify public export and type contracts.
- Run relevant existing test suites and record baseline results.
- Add only missing tests needed to establish the current contract; no behavior changes unless separately approved.

Acceptance criteria:
1. Every mapped existing component has source and public-export evidence.
2. Catalogue props do not advertise unsupported behavior.
3. Existing tests pass, or failures are recorded with exact baseline and triage.
4. DataTable, Lookup and Form View regression suites remain green.
5. No duplicate public export is introduced.

**Owner gate B:** Approve any proposed extension to an existing public component after the conformance report identifies a specific requirement and compatibility impact.

### Batch C — Dialog accessibility and public API preflight (P0 for Dialog only)

**Objective:** Decide whether the existing internal Dialog can become a supported public component.

Required preflight:
- Define modal semantics and accessible title/description relationships.
- Implement/test focus containment, initial focus, Escape behavior, close controls, focus restoration and nested-dialog behavior.
- Define scroll locking and background interaction policy.
- Define sizes, placement, footer/actions and responsive behavior only if catalogue requirements justify them.
- Verify SSR/client lifecycle and portal behavior.
- Establish whether destructive confirmation is a distinct AlertDialog composition or a Dialog usage pattern.

Acceptance criteria:
1. Keyboard focus remains within an open modal when required by the chosen modal contract.
2. Focus returns to the correct invoker after close, including nested and unmounted-trigger cases.
3. Escape and backdrop behavior are deterministic and configurable only where justified.
4. Accessible name and description are programmatically associated.
5. Screen-reader semantics and keyboard flows are covered by automated tests and manual accessibility review.
6. No existing Studio dialog behavior regresses.

**Owner gate C:** Explicitly approve the public Dialog contract and accessibility acceptance evidence before root export.

### Batch D — Navigation presentation contract (P0 boundary, implementation conditional)

**Objective:** Clarify the boundary between Navigation Engine behavior and reusable navigation presentation.

Proposed scope:
- Document the presentation inputs/outputs consumed from Navigation Engine.
- Keep permission and entitlement enforcement authoritative on the server; UI filtering is display behavior only.
- Preserve current shell navigation host and navigation resolution.
- Verify nested navigation, active route, disabled state, responsive placement, keyboard interaction and focus.
- Decide whether internal navigation presentation should remain internal or be promoted through a narrow supported adapter.

Acceptance criteria:
1. No routing, authorization or entitlement decision moves into a UI primitive.
2. Navigation Engine public contracts remain stable.
3. Shell host continues to mount and unmount navigation deterministically.
4. Keyboard/focus behavior is covered for each supported placement.
5. No duplicate menu/tree engine or second navigation metadata model is introduced.

**Owner gate D:** Approve any public navigation presentation API separately from engine ownership.

### Batch E — Visual composition and icon policy (P2)

**Objective:** Use treatments and compositions rather than proliferating one-off components.

Proposed scope:
- Confirm which catalogue Card/Panel/Tile entries are semantic components versus treatment presets/compositions.
- Reuse Visual Treatment Surface only where its contract matches the required semantic behavior.
- Decide the shared icon contract and package policy before adding a shared wrapper or icon picker.
- Keep bento, glass, gradient, neumorphic, spotlight and similar treatments as constrained preset/composition metadata where possible.

Acceptance criteria:
1. No parallel treatment renderer, token system or preset registry is introduced.
2. A semantic Card API is added only if concrete shared behavior cannot be represented through existing elements/composition.
3. Icon names resolve through an approved static allowlist.
4. Decorative icons are hidden from assistive technology; meaningful icons have accessible labels.
5. Bundle/tree-shaking behavior and unsupported icon names are tested.

**Owner gate E:** Approve semantic Card requirements and icon package/naming contract before implementation.

### Batch F — Feedback and media capabilities (P2, service dependencies)

**Objective:** Separate reusable presentation from application services.

Proposed scope:
- Determine whether StatusBanner is intentionally Studio-private or has a cross-product use case.
- Inspect notification services before designing Toast/Notification presentation or orchestration.
- Inspect existing media preview and server media service capabilities.
- Keep FileUpload selection, upload transport, server validation, persistence, storage-provider adapter, media library and deletion as separate contracts.
- Preserve provider-neutral media storage architecture; Backblaze B2 remains an adapter choice, not a frontend dependency.

Acceptance criteria:
1. Shared feedback components have neutral API and accessibility semantics.
2. Notification orchestration is not embedded in a low-level UI element.
3. FileUpload selection remains usable without a configured storage provider.
4. Upload and delete operations are authorized and validated server-side.
5. Provider credentials never reach browser code.
6. Media preview handles unsupported/unsafe formats without trusting file extension alone.

**Owner gate F:** Approve shared feedback scope and media service integration boundaries before implementation.

### Batch G — Catalogue coverage closure (P1/P2)

**Objective:** Close remaining verification gaps from the full 34-section catalogue and its visual references.

Proposed scope:
- Search exact source and consumer usage for all V-classified families (including Skeleton, Progress, Rating and any catalogue rows not yet supported by direct source evidence).
- Map each to public export, internal source, engine, composition, treatment, builder capability or confirmed gap.
- Update catalogue metadata and source map with evidence.
- Only then create an implementation ticket for a confirmed gap.

Acceptance criteria:
1. Every catalogue row has a final classification.
2. No row is labelled missing without repository-wide targeted verification.
3. Every confirmed gap has a user requirement, proposed contract, owner, priority and testable acceptance criteria.
4. Visual-reference entries are not inflated into standalone component counts.

**Owner gate G:** Approve the final gap list and the implementation backlog order.

## 6. Cross-cutting acceptance requirements

Every approved public element or extension must satisfy the following before release:

### API and compatibility
- Typed TypeScript props and exported types.
- Controlled/uncontrolled behavior documented where applicable.
- Stable callback/value contracts and predictable disabled/loading/invalid states.
- No breaking changes to existing consumers without an approved migration.
- Root export and package documentation updated together.

### Accessibility
- Semantic HTML and correct roles.
- Accessible name, description and error association.
- Keyboard support and visible focus.
- Focus management for overlays and composite controls.
- Appropriate live-region behavior.
- Reduced-motion and contrast considerations where applicable.

### Styling and design system
- Uses established design tokens and existing Visual Treatment integration.
- No hard-coded parallel theme or token system.
- Responsive behavior documented.
- Tailwind prefix and repository styling conventions preserved.
- No arbitrary user-authored CSS or executable style values in catalogue metadata.

### Testing
- Unit tests for public API and state transitions.
- Accessibility and keyboard tests for interactive controls.
- Integration tests for engine/consumer boundaries.
- Regression tests for Lookup, DataTable, Form View and Navigation Engine when affected.
- Build/typecheck/lint evidence recorded with exact commands and outcomes.
- Test files existing before the stage are not represented as passing until executed.

### Security
- No arbitrary module resolution or executable metadata.
- No client-side authorization assumptions.
- No client-exposed storage credentials.
- Validate external URLs and media types at the appropriate server boundary.
- Treat plugin/catalogue metadata as untrusted input.

## 7. Owner review decisions required

The Owner is asked to approve or reject the following decisions. Approval must be explicit; silence or review of this document does not authorize implementation.

| Decision ID | Decision requested | Recommended default |
|---|---|---|
| OR-01 | Adopt root `@eaos/ui` export allowlist as the only public catalogue binding boundary | Approve |
| OR-02 | Implement Batch A metadata/export binding contract first | Approve |
| OR-03 | Keep Popover and Command internal to Lookup | Approve |
| OR-04 | Keep Navigation Engine as behavior owner and require a narrow presentation contract | Approve |
| OR-05 | Require Dialog accessibility preflight before public export | Approve |
| OR-06 | Treat visual-reference styles as treatments/compositions unless semantic behavior proves otherwise | Approve |
| OR-07 | Keep FileUpload selection separate from server media upload/storage | Approve |
| OR-08 | Defer shared Icon, Card, Toast and media-gallery APIs until verification and requirements are complete | Approve |
| OR-09 | Execute implementation in the proposed batches with a stop/review gate between batches | Approve |
| OR-10 | Maintain docs-only restriction until explicit implementation authorization is given | Approve |

### Owner response format

The Owner may respond with:
- **Approve all recommendations** — authorizes preparation of the implementation task breakdown only; it does not automatically authorize source changes.
- **Approve selected decisions** — identify decision IDs.
- **Request changes** — identify decision IDs and required changes.
- **Reject** — identify the rejected recommendation and replacement direction.

A separate explicit instruction is required to begin implementation, including the approved batch and permitted scope.

## 8. Scope controls and exclusions

Until explicit implementation authorization:

- Do not change source code, tests, package exports, dependencies, configuration, build scripts or runtime behavior.
- Do not create new component APIs or public exports.
- Do not create another branch.
- Do not modify EAOS Core/shared engines or their responsibilities.
- Do not alter canonical Lookup or DataTable.
- Do not implement upload/storage services as part of a UI catalogue task.
- Do not treat this plan as approval to implement all catalogue entries.

This document itself is the only intended repository change for Stage 2.7.

## 9. Stage 2.7 completion criteria

Stage 2.7 is complete when:

1. Evidence from Stages 2.1–2.6 is consolidated into a single gap register.
2. Existing public elements, internal foundations, compositions, treatments, engine-owned capabilities and verification gaps are distinguished.
3. Implementation batches have scope, dependencies, priorities and acceptance criteria.
4. Owner approval gates are explicit.
5. No source/runtime changes are made.
6. The document is committed and verified on the existing Stage-2 branch.

## 10. Conclusion

The audit supports a controlled compliance and reuse programme, not a broad component rewrite. The first technically defensible implementation increment is the safe catalogue metadata-to-public-export contract, followed by conformance verification of existing public components. Dialog, Navigation, Card, Icon, Toast and media capabilities require their own evidence and Owner decisions before any public API is introduced.

**Stage 2.7 status:** Submitted for Owner Review.  
**Implementation authorization:** Not granted by this document.  
**Next action:** Owner reviews OR-01 through OR-10 and explicitly authorizes the next scope.
