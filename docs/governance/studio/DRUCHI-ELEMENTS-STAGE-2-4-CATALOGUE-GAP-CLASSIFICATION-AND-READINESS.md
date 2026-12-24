# DruChi Elements — Stage 2.4 Catalogue Gap Classification and Implementation Readiness

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-4  
**Version:** 1.0  
**Status:** Classification baseline completed; no implementation authorization implied  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `0afdd836eebdd53d1accfb536530c0e829077609`  
**Scope:** Documentation-only classification and implementation readiness

## 1. Purpose

This stage consolidates the Stage 2.1 catalogue reconciliation, Stage 2.2 source/test verification, and Stage 2.3 metadata/export-binding verification into an actionable disposition model.

The source catalogue contains 34 sections and 1,849 lines. Its names are not treated as a one-to-one list of React components. Each entry must be classified by responsibility and mapped to existing canonical implementation before any new element is proposed.

This stage does not authorize source, test, dependency, configuration, API, engine or persistence changes.

## 2. Governing architecture

- `@eaos/ui` remains the canonical public DruChi Elements package.
- Studio catalogue records describe approved elements and declarative configurations; they must not become a second component library, renderer, registry or state engine.
- Runtime bindings may resolve only to explicitly allowlisted public root exports from `@eaos/ui`.
- Visual Treatment owns appearance recipes; interaction presets own reusable interaction/motion recipes.
- Blocks & Sections owns finished website/page compositions.
- Navigation, List View, Form View and Entity Workspace retain their existing engine responsibilities.
- DataTable remains the canonical shared table implementation.
- No arbitrary source imports, HTML, CSS or JavaScript may be supplied by catalogue records.
- FileUpload/Media must remain storage-provider independent. Backblaze B2 is the initial planned provider behind an isolated adapter; changing provider must not require unrelated frontend/backend rewrites.

## 3. Classification model

| Classification | Meaning | Permitted response |
|---|---|---|
| Existing public element | A matching renderable public `@eaos/ui` export is confirmed | Catalogue the existing export; no duplicate implementation |
| Existing element — extension candidate | A canonical element exists but a specific required capability is not yet confirmed | Verify exact gap; consider backward-compatible props/variants/slots |
| Composition | A reusable combination of existing elements | Document composition or compound element only if reusable semantics justify it |
| Visual Treatment | Appearance recipe such as surface, gradient, border, glow or decorative pattern | Reference existing treatment capabilities; no component solely for styling |
| Interaction preset | Reusable motion/interaction behavior | Reference existing preset capability; no parallel interaction engine |
| Engine-owned | Behavior belongs to Navigation, List View, Form View, Entity Workspace or another engine | Keep behavior in owner engine; elements supply presentation only |
| Blocks & Sections | Finished page/website composition | Keep in separate Blocks & Sections catalogue |
| Builder-only | Design-time editing/inspection tool, not a reusable published runtime element | Keep in Studio authoring surface |
| Gap — verify | No sufficient public-export evidence; internal implementations may exist | Inspect source and dependencies before proposing new work |
| Not an element | Type, hook, token, metadata, helper or contract rather than a renderable component | Do not list as a renderable catalogue element |

A gap classification is not automatic implementation approval. Each proposed change still requires scope approval.

## 4. Existing public foundation — reuse first

The following root exports were confirmed from `src/shared/frontend/ui/src/index.ts`:

| Public export | Primary responsibility | Disposition |
|---|---|---|
| Button | Actions and button presentation | Existing public element; extend only for proven gaps |
| Input, Textarea | Text entry | Existing public elements; preserve value and binding contracts |
| Select, Lookup | Selection and searchable lookup | Existing public elements; Lookup remains canonical |
| Checkbox, RadioGroup, Switch | Boolean and choice controls | Existing public elements; extend existing controls first |
| Slider | Range/value input | Existing public element; tooltip may be composition |
| DatePicker, DateRangePicker, TimePicker | Date/time input | Existing public elements; specialized scheduling is not implied |
| FileUpload | Local file selection | Existing public element; not a storage/upload service |
| Label, Description, ErrorMessage, RequiredIndicator | Field semantics and feedback | Existing public elements |
| Form, FormField, FieldGroup, FieldArray, FormSection, FormWizard | Form composition | Existing public elements; form lifecycle/state ownership stays with Form View/Form Engine |
| DataTable | Structured tabular data | Existing canonical table; preserve full behavior |
| ThemeProvider, useTheme, useFormState | Context/hooks | Not standalone renderable elements |

The public export inventory is authoritative for current package-level availability. Internal source files are not public merely because they export symbols locally.

## 5. Catalogue gap classification

### 5.1 Reuse existing public exports

These catalogue concepts should map to current exports rather than new implementations:

- Standard buttons, semantic action buttons and basic icon-leading button composition → Button.
- Text entry, multiline entry and basic floating-label candidates → Input/Textarea, subject to verified presentation needs.
- Select, searchable select, autocomplete and combobox concepts → Select/Lookup only where their semantics match; preserve the single canonical Lookup.
- Checkbox, radio, toggle and basic range input → Checkbox/RadioGroup/Switch/Slider.
- Date, date-range and time entry → existing date/time exports.
- Field labels, descriptions, required markers and validation messages → existing feedback exports.
- Form groups, sections, arrays and wizard composition → existing form exports.
- Tabular collections → DataTable, not a second table.

### 5.2 Extension candidates — exact gap verification required

| Candidate area | Canonical base | Verification required before extension |
|---|---|---|
| Button shape/size/icon slots | Button | Confirm exact visual/API gap and ensure semantic actions/loading/accessibility remain unchanged |
| Slider value tooltip | Slider | Verify tooltip/overlay availability, keyboard and touch behavior; avoid a second slider |
| Floating/adorned/masked/OTP inputs | Input | Establish generic control contract versus domain-specific formatting; preserve string and FieldBinding semantics |
| Filter chips/tags | Lookup, Select, DataTable composition | Determine whether reusable presentation atom is missing; filter/query state remains with consumer/engine |
| Rating and metric display | Text/display primitives | Confirm public display primitives and neutral data contract before adding |
| Cards, tiles and surfaces | Existing layout/treatment foundations | Inspect internal primitives and treatment integration before public export |
| Status, badge, alert, progress, skeleton | Existing feedback and async state contracts | Verify current internal implementations and avoid duplicating engine-owned async state |
| Dialog, tooltip, accordion/disclosure, tabs | Existing overlay/navigation/form foundations | Verify exact source/export status and full accessibility contract before public exposure |
| Avatar/logo/media display | Existing identity/media ownership | Verify Identity UI Kit and media subsystem ownership; avoid duplicates |
| Tree/list/virtualized collections | List View/DataTable | Establish measured need and engine boundary; do not introduce parallel collection state |

### 5.3 Verify before declaring missing

The following catalogue families are not confirmed as complete public `@eaos/ui` families by the inspected root export:

- Icon/symbol wrapper and icon picker.
- Charts and analytical visualization.
- Map/location controls.
- Rich text/code editing and specialized editors.
- Media gallery, image cropper, video player, lightbox and media attribution.
- General-purpose card/surface family.
- Full feedback family such as Badge/Alert/Toast/Progress/Skeleton.
- General-purpose tabs/accordion/disclosure and public Dialog/Tooltip contracts.
- Identity display elements such as Avatar where not already owned by the Identity UI Kit.

These are **verification gaps**, not proof that no implementation exists elsewhere. Inspect existing packages and ownership before proposing any new public export.

### 5.4 Treatments and interaction presets — not new elements by default

Examples include shimmer/beam, magnetic CTA, gradient text, highlighter text, glassmorphic surface, gradient border, spotlight hover, glow/orb, dot/grid decoration, animated counter, typewriter/reveal, marquee, animated connector and scroll progress treatment.

Disposition:
- Reuse Button/Text/Surface/Card or other canonical semantic element where applicable.
- Represent visual styling in Visual Treatment.
- Represent behavior/motion in the existing interaction preset capability.
- Provide reduced-motion and accessible static fallbacks where animation is involved.
- Do not create a component per visual reference.

### 5.5 Compositions and separate catalogues

- Floating action dock, copy-to-clipboard pill, bento tile, browser frame, avatar stack, before/after media comparison and inline input/action group are composition candidates.
- A composition becomes a public compound element only when it has stable reusable semantics and cannot be expressed cleanly with existing slots/children.
- Hero, pricing, testimonial, footer, feature grid, marketing section and other finished website sections belong to Blocks & Sections, not atomic DruChi Elements.
- Builder inspector, property panel and authoring-only editing tools belong to Studio builder surfaces, not the published runtime element catalogue.

## 6. Engine-owned responsibilities — protected

| Owner | Responsibilities that must remain there | Elements may provide |
|---|---|---|
| Navigation Engine | Route resolution, navigation model, access filtering and navigation behavior | Menu, breadcrumb and navigation presentation atoms |
| List View Engine | Metadata-driven list data flow, query/action orchestration and list lifecycle | DataTable and filter/status/empty-state presentation |
| Form View / Form Engine | Form lifecycle, metadata resolution, hydration and validation orchestration | Controls, labels, field composition and error presentation |
| Entity Workspace | Workspace lifecycle, presentation resolution, adapters, state and shell | Shared presentational elements within existing workspace UI |
| Theme/design tokens | Token definitions, resolution and theme context | Token consumption through existing public contracts |
| Visual Treatment | Treatment definitions, validation, rendering and persistence | Element-compatible treatment references |
| Identity UI Kit | Identity-specific UI ownership | Reuse through its approved public boundary; no duplicate identity primitives |

Any integration must preserve current engine APIs and behavior. No engine rewrite or parallel state manager is included in the element gap list.

## 7. FileUpload/Media — dedicated storage portability classification

### 7.1 Current verified boundary

The current `FileUpload` is a local selection control. It accepts `File` values, supports single/multiple selection, binding, removal and clearing, and deliberately does not upload, store or delete remote media.

### 7.2 Target boundary

```text
DruChi Elements FileUpload / Media UI
  ├── Selection and validation feedback
  ├── Preview and upload progress presentation
  └── Provider-neutral media service contract
        └── Storage adapter
              └── Backblaze B2 (initial provider)
```

The UI must not depend on Backblaze SDK types or provider-specific object keys. Credentials and privileged storage operations remain server-side. Provider-specific behavior is isolated behind the media adapter and normalized service contract.

### 7.3 Replacement requirement

If the provider changes, replace/configure the storage adapter and perform any required media migration. Do not require unrelated frontend components, consuming applications, engines or backend services to be rewritten. The public FileUpload/Media contract and stable media identifiers remain provider-neutral.

### 7.4 Readiness status

No Backblaze adapter, upload API, media service contract or media persistence implementation was verified in the inspected source. This is a separately scoped future integration, not an existing capability and not part of this docs-only stage. Before implementation, inspect the existing media policy and backend ownership and define authorization, validation, access, deletion and migration semantics.

## 8. Metadata and runtime binding readiness

Stage 2.3 found:
- The Studio compliance matrix is descriptive audit data, not a persisted runtime element registry.
- `catalogueModelApi.ts` is for plugin/model authoring and is not the DruChi Elements catalogue API.
- DTS-177 describes future metadata but remains a draft and does not prove an implemented registry.
- `@eaos/ui` root exports are the current public component boundary.

Readiness requirements for a future catalogue binding increment:
1. Stable element ID and exact public export identifier.
2. Explicit allowlist mapping from catalogue ID to known public export.
3. Type-only exports and helper constants excluded from renderable items.
4. Versioned, catalog-safe property schema with defaults and constraints.
5. Declared supported variants, sizes, slots and child constraints.
6. Theme/treatment compatibility and responsive/accessibility descriptors.
7. Validation at authoring and render boundaries.
8. No arbitrary module paths, dynamic imports, HTML, CSS or JavaScript from catalogue data.

Use DTS-177 and existing metadata mechanisms as the starting point. Do not create a parallel registry, renderer or plugin catalogue shortcut.

## 9. DataTable and existing test protection

DataTable is not a gap candidate for replacement. It is the canonical implementation and must retain current capabilities, including client/server modes, filtering/search, sorting, pagination, selection, column visibility/order/sizing, grouping/customization/resizing where supported, toolbar and row actions, loading/error/empty states, density, responsive behavior and Visual Treatment integration.

Any future change touching DataTable or List View integration requires relevant regression coverage for:
- Search/filter behavior, including the historical character-deletion regression.
- Controlled/uncontrolled compatibility.
- Client/server semantics.
- Sorting, pagination and selection.
- Column behavior where supported.
- Toolbar and row actions.
- Loading/error/empty states.
- Density, responsiveness and treatment.
- Existing List View integration.

Do not introduce virtualization dependencies without measured need and explicit approval.

Relevant test sources were inventoried in Stage 2.2. This stage did not run tests and does not assert pass status.

## 10. Prioritized readiness queue

This is a proposed sequencing for owner review, not implementation authorization.

| Priority | Work item | Why it comes first | Gate |
|---|---|---|---|
| P0 | Confirm canonical catalogue metadata/export binding approach | Avoid a parallel registry and unsafe import resolution | Owner approval of existing DTS-177-compatible minimal contract |
| P1 | Complete exact item-to-export/owner mapping for unresolved catalogue candidates | Distinguish true gaps from internal/existing implementations | Source evidence and public export verification |
| P1 | Verify media policy and define provider-neutral FileUpload/Media service boundary | Prevent Backblaze coupling from spreading across frontend/backend | Existing policy and backend ownership review |
| P2 | Verify internal overlay, feedback, card, identity and media primitives | Avoid duplicate components and public API exposure | Source/test inspection per family |
| P2 | Map Section 34 references to element/treatment/interaction/composition | Avoid one-component-per-reference overbuilding | Existing treatment/preset source inspection |
| P3 | Propose only proven missing elements and backward-compatible extensions | Establish smallest useful implementation batch | Individual owner approval and test plan |

## 11. Explicit non-goals

This stage does not authorize:
- Source code or test changes.
- New public exports or component APIs.
- New catalogue registry, renderer or persistence model.
- Reuse of plugin catalogue APIs for UI element metadata without approval.
- Backblaze SDK integration or media endpoint/schema implementation.
- Changes to EAOS Core, backend architecture, application engines or shared shell.
- DataTable replacement, simplification or virtualization dependency.
- New dependencies, migrations or runtime configuration.
- New branches.

## 12. Conclusion

**Classification outcome: existing foundation confirmed; catalogue contains a mixture of reusable public elements, extension candidates, compositions, treatments, interaction presets, engine-owned features, builder-only capabilities and verification gaps.**

The implementation-ready posture is to reuse existing public exports first, verify internal implementations and ownership before declaring missing elements, and approve only narrowly scoped changes. The FileUpload/Media storage integration must be independently provider-neutral, with Backblaze B2 as the initial adapter and future provider replacement isolated to that adapter boundary.

## 13. Change record

Documentation only. No source code, tests, public exports, API endpoints, persistence models, migrations, dependencies, configuration, engine behavior or runtime behavior were changed. No tests or builds were executed.
