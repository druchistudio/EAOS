# WP-2.1 — DruChi Elements Catalogue Architecture

**Version:** 0.1  
**Status:** Architecture baseline for WP-2 Catalogue Expansion  
**Repository branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Scope:** Visual-first Elements Library catalogue and its descriptive metadata.  
**Out of scope:** EAOS architecture, shared engines, Admin Shell, Visual Treatment infrastructure, tenant/product code, backend APIs, adapter registry, and runtime authorization.

## 1. Purpose

Establish one predictable catalogue model for discovering, inspecting and learning DruChi Elements. The catalogue must describe the actual public `@eaos/ui` surface, distinguish implementation readiness from preview completeness, and support incremental expansion without embedding component behavior or business rules in catalogue metadata.

This is a Studio presentation/catalogue contract. It is not a new component runtime, authorization model, or competing source of truth for public component APIs.

## 2. Repository baseline inspected

The active branch was verified as `EAOS-DruChi-Studio-Elements-Library` at commit `74107e935880eb64146a89e41aaeef287575b0bb`.

Relevant existing sources:

- Catalogue UI: `src/clients/web/druchi-studio/src/elements/DruChiElementsLibrary.tsx`
- Catalogue styling: `src/clients/web/druchi-studio/src/elements/druchi-elements-library.css`
- Public package entry: `src/shared/frontend/ui/src/index.ts`
- Package manifest: `src/shared/frontend/ui/package.json`
- Existing compliance inventory: `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`

The current Studio catalogue is a local, hard-coded list of 18 cards in seven groups. It contains separate status and preview behavior, but those concerns are not yet modeled independently. For example, a card can be marked Planned while a partial preview branch exists. This makes a single status label insufficient.

The public `@eaos/ui` entry point already exports substantially more than the 18 catalogue cards, including form composition primitives, date/time controls, file upload, lookup, slider, and additional table/form types. The catalogue is therefore not a complete inventory of public exports today.

The package entry point—not file presence, internal implementation paths, or a preview stub—is the authoritative boundary for whether a component is publicly consumable.

## 3. Catalogue information architecture

### 3.1 Primary component categories

Use these stable, user-facing categories:

| Category ID | Display name | Includes |
|---|---|---|
| `actions` | Actions | Buttons and controls whose primary purpose is invoking an action |
| `layout-surfaces` | Layout & surfaces | Cards, separators, accordions, containers and disclosure structures |
| `navigation` | Navigation | Tabs, breadcrumbs and navigation structures |
| `forms-inputs` | Forms & inputs | Data-entry controls, labels, field composition and form workflows |
| `data-display` | Data display | Tables, metrics, badges, avatars and read-only data presentation |
| `feedback-status` | Feedback & status | Alerts, progress, skeletons and status messages |
| `overlays-menus` | Overlays & menus | Dialogs, popovers, tooltips, dropdown/context menus and command surfaces |
| `utilities` | Utilities | Supporting primitives such as scroll areas and aspect-ratio helpers |

Category IDs are stable machine identifiers. Display names may be revised without changing IDs. A component has exactly one primary category; tags and capabilities provide cross-category discovery. Do not create duplicate catalogue entries merely to make an item appear in multiple groups.

### 3.2 Non-component library areas

Keep these as separate navigation destinations, not component categories:

- **Foundations:** design tokens, typography, iconography, accessibility and theme guidance.
- **Patterns:** composed, reusable interaction/layout examples built from components.
- **Guidelines:** usage, composition, content and accessibility guidance.
- **Resources:** API references, compatibility notes and migration guidance.

A pattern may reference multiple components but is not itself a component export. A foundation token or hook is not a rendered component and must not be counted as one.

### 3.3 Discovery facets

Support optional facets independently of the primary category:

- Tags/search terms.
- Capability (e.g. selection, disclosure, date entry, validation, pagination).
- Interaction model (static, controlled, uncontrolled, composite).
- Readiness state.
- Preview availability.
- Responsive support.
- Accessibility maturity, when evidence exists.

Search should match public name, description, category, tags, capabilities and export identifier. Facets must not imply capabilities that the public API does not provide.

## 4. Component metadata contract

Create a typed, descriptive catalogue record. The record is presentation metadata and must not execute code, determine permissions, or replace TypeScript component contracts.

Recommended shape:

```ts
type CatalogueReadiness =
  | "available"
  | "in-progress"
  | "planned"
  | "deprecated";

type PreviewReadiness =
  | "interactive"
  | "static"
  | "placeholder"
  | "none";

interface ElementCatalogueEntry {
  id: string;                       // stable kebab-case ID
  name: string;                     // public display name
  description: string;              // concise user-facing purpose
  categoryId: string;               // one primary category
  tags: readonly string[];
  capabilities: readonly string[];

  exportName?: string;              // exact named public export
  packageName: "@eaos/ui";
  publicApiPath?: string;           // package-relative entry, normally "."
  readiness: CatalogueReadiness;
  preview: PreviewReadiness;

  variants?: readonly string[];     // only verified public variants
  sizes?: readonly string[];        // only verified public sizes
  states?: readonly string[];       // states actually supported
  responsive?: "responsive" | "constrained" | "not-applicable" | "not-verified";

  accessibilitySummary?: string;   // evidence-based, not a blanket claim
  themeTokenGroups?: readonly string[];
  usageSnippet?: string;            // illustrative public API usage
  relatedIds?: readonly string[];

  since?: string;                   // package/API version when known
  notes?: string;
}
```

Implementation rules:

1. `id` is stable, unique, lowercase kebab-case and independent of filenames.
2. `exportName` must exactly match a named export from `@eaos/ui`. Do not invent an export for planned work.
3. `readiness` and `preview` are independent. A public component may be available while its interactive preview is still pending.
4. `available` means the component is publicly exported and has a usable supported contract. It does not mean every possible variant or advanced behavior exists.
5. `in-progress` means implementation or public contract work is incomplete; it must not be presented as production-ready.
6. `planned` means no supported public component is currently offered. A static illustration does not change this.
7. `deprecated` means the public API remains temporarily available with explicit migration guidance.
8. Unknown properties are omitted or explicitly marked not verified; never infer them from a component name or visual appearance.
9. Variants, sizes, states and snippets must be checked against the public export contract before being shown as supported.
10. Catalogue metadata must not contain executable component factories, arbitrary import paths, authorization rules, tenant data, or business validation.

## 5. Readiness and preview semantics

The UI must present two distinct signals:

- **Component readiness:** Available / In progress / Planned / Deprecated.
- **Preview fidelity:** Interactive / Static / Placeholder / No preview.

This prevents a preview gap from being mistaken for missing implementation and prevents a placeholder from implying a finished component.

Recommended presentation:
- Available + Interactive: normal component card and live inspector.
- Available + Static: component is usable; preview is illustrative only.
- Available + Placeholder/None: component is usable; preview work remains.
- In progress: clearly identify incomplete API/behavior and do not imply production readiness.
- Planned: show as roadmap/catalogue discovery only; do not generate a usage snippet that looks executable.
- Deprecated: show migration direction and deprecation note; exclude from default browse results unless the user enables deprecated items.

## 6. Initial inventory reconciliation

The first catalogue expansion must reconcile the existing 18 cards against the package exports. This table records the current source-inspection baseline; it is not a claim that every item already has a complete interactive preview.

| Current catalogue item | Primary category | Public export evidence | Reconciliation note |
|---|---|---|---|
| Button | Actions | `Button` | Existing catalogue entry |
| Button Group | Actions | None identified | Planned concept; do not claim export |
| Split Button | Actions | None identified | Planned concept; do not claim export |
| Card | Layout & surfaces | None identified | Preview branch is not export evidence |
| Dialog | Overlays & menus | `Dialog`, `AlertDialog` | Existing entry; split alert-dialog capability only if a distinct public record is useful |
| Accordion | Layout & surfaces | `Accordion` family | Existing entry |
| Tabs | Navigation | `Tabs` family | Existing entry |
| Dropdown Menu | Overlays & menus | `DropdownMenu` family | Existing entry |
| Breadcrumb | Navigation | No named export in package entry | Planned until verified elsewhere through an approved public export |
| Input | Forms & inputs | `Input` | Existing entry |
| Select | Forms & inputs | `Select` | Existing entry |
| Checkbox | Forms & inputs | `Checkbox` | Existing entry |
| Switch | Forms & inputs | `Switch` | Existing entry |
| Data Table | Data display | `DataTable` | Existing entry |
| Stat Card | Data display | No named export | Pattern candidate, not a primitive export |
| Alert | Feedback & status | No standalone `Alert` export identified | Do not conflate with `AlertDialog` |
| Tooltip | Overlays & menus | `Tooltip` | Existing entry |
| Progress | Feedback & status | No named export identified | Planned until public export exists |

Additional public exports to bring into the inventory review include: `DatePicker`, `TimePicker`, `DateRangePicker`, `FileUpload`, `Textarea`, `Lookup`, `RadioGroup`, `Slider`, `Label`, `Description`, `ErrorMessage`, `RequiredIndicator`, `FormField`, `Form`, `FieldGroup`, `FieldArray`, and `FormSection` / `FormWizard`. Their exact catalogue granularity should follow user value and public API semantics, not simply one card per source file. Hooks and type-only exports are not visual components.

## 7. Catalogue organization and source-of-truth rules

- Keep catalogue data separate from the React page rendering and CSS.
- Use one canonical typed metadata collection for component cards, category counts, filtering, inspector headings and status summaries.
- Do not duplicate counts as literals in the UI.
- Keep preview rendering in a separate preview registry keyed by stable catalogue ID. A missing preview must fall back safely to a generic no-preview state.
- Keep usage examples declarative and aligned with public exports; do not dynamically import arbitrary module paths from metadata.
- Keep component implementation and public prop types in `@eaos/ui`. Studio catalogue metadata describes those contracts; it does not redefine them.
- Do not expose internal foundation dependencies (Radix, TanStack, shadcn internals) as consumer-facing catalogue requirements.
- Do not include Visual Treatment presets, theme editor infrastructure, tenant authoring or backend catalogue persistence in this work package.

## 8. Proposed source organization

Within the existing Studio Elements feature boundary:

```text
src/clients/web/druchi-studio/src/elements/
  catalogue/
    categories.ts
    types.ts
    entries.ts
    selectors.ts
  previews/
    registry.tsx
    button.tsx
    ...
  DruChiElementsLibrary.tsx
  druchi-elements-library.css
```

This is a target organization, not a requirement to create empty files. WP-2.2 should first complete the inventory and then move only the necessary catalogue concerns into these modules. Keep the page route and appearance inheritance unchanged.

## 9. Acceptance criteria for WP-2.1

- [x] Active branch and current package/catalogue sources inspected.
- [x] Primary category taxonomy and non-component areas defined.
- [x] Typed descriptive metadata contract defined.
- [x] Implementation readiness separated from preview fidelity.
- [x] Public export boundary and initial catalogue gaps recorded.
- [x] Scope exclusions and source-of-truth rules documented.
- [ ] Owner review of taxonomy/metadata contract, if requested before code expansion.

## 10. Handoff to WP-2.2

WP-2.2 should produce a complete, evidence-based inventory from the current `@eaos/ui` public entry point and reconcile every existing card. It should not add new component implementations yet. It should identify:
- Existing public component exports and their exact export names.
- Type-only exports and non-visual helpers to exclude from component cards.
- Existing preview implementations and fidelity.
- Duplicate/conceptual entries that should become patterns rather than primitives.
- Missing candidate components, clearly marked as planned rather than exported.
- Any public API mismatch that requires a separate component implementation decision.

No backend, engine, Admin Shell, Visual Treatment, or tenant changes are authorized by this catalogue architecture.

## 11. Cross-cutting requirement — schema-driven Content Editor

This requirement governs the Elements catalogue and all subsequent DruChi Studio catalogue, composition and tenant content-editor work. The catalogue must not be designed as a developer-only component gallery. Every supported Element, Block, Section and Page content item must expose an editable, schema-described content contract that can be rendered as a form in the tenant Content Editor without opening the Visual Builder.

### 11.1 Required authoring hierarchy

Preserve the approved authoring hierarchy:

`Elements → Blocks → Sections → Page Templates → Website Templates → Visual Builder → Tenant Content Editor`

The composition/runtime hierarchy remains:

`Website → Page → Section instance → Block instance (including permitted nested Blocks) → Element instance`

These are related but distinct views: the first describes the platform authoring/catalogue lifecycle; the second describes a tenant website's composed content tree.

### 11.2 Form-editable content at every level

The Content Editor must support schema-generated forms for:

- **Element instances:** editable text, labels, descriptions, image/video references, links, icons, accessibility text, and other explicitly declared content properties.
- **Block instances:** editable content fields and media for every nested Element/Block that the Block contract exposes for tenant editing.
- **Section instances:** editable section headings, copy, media, CTA content, and exposed child Block content.
- **Page content:** editable page title, page-level content, SEO metadata, social metadata, and the content of all included Sections and descendant Blocks/Elements.

The exact fields are component-specific and must come from each versioned schema. Do not assume every property is editable. Every property must declare its editor behavior and ownership.

### 11.3 Content schema and editor contract

Each published Element/Block/Section/Page composition contract must provide machine-readable field metadata sufficient to render a form, including as applicable:

- Stable field ID and binding path.
- Label, help text, placeholder and grouping/order.
- Data type and editor control (text, rich text, number, toggle, select, link, image, video, repeatable group, etc.).
- Required/optional status, constraints, length/range and allowed values.
- Default value and empty-state behavior.
- Media constraints and accepted asset types.
- Responsive/content variants only where explicitly exposed for tenant editing.
- Visibility/conditional rules expressed declaratively.
- Localization behavior where supported.
- Read-only/system-managed status and ownership.
- Validation messages and accessible label/description associations.

The editor schema is descriptive and declarative. It must not execute arbitrary JavaScript, JSX, HTML, CSS, expressions, or tenant-supplied code. Dynamic conditions and data bindings must use approved, allowlisted declarative contracts.

### 11.4 Editing boundaries

The tenant Content Editor is for content operations, not design-authoring:

- Tenant users can edit permitted text, rich text, media, links, SEO and other content fields exposed by the schema.
- Tenant users must not need to enter the Visual Builder to perform ordinary content updates.
- Structural composition, layout, element selection, slot structure, visual treatments, responsive design and reusable asset definitions remain governed by the platform/authorized EAOS authoring workflow.
- Tenant overrides are limited to explicitly permitted content/configuration fields. They do not mutate canonical platform definitions or installed immutable versions.
- Read-only, computed, system-owned, protected and non-editable fields must be visibly distinguished and enforced by the server-side contract, not merely hidden by the UI.

### 11.5 Versioning, composition and rendering consistency

- Canonical Element and Block definitions remain platform-owned and versioned; tenant compositions and permitted content overrides remain tenant-owned.
- Tenant composition records pin exact immutable Element/Block versions.
- Blocks may contain permitted nested Blocks, subject to configured maximum depth, cycle prevention, slot/child-type contracts and dependency-tree validation.
- Page/Section/Block/Element content must be validated against the exact pinned schemas before a revision can be saved or published.
- The same normalized content/revision contract must drive the form editor, Studio preview and published website renderer. The form editor must not maintain a parallel content model.
- Published tenant rendering serves only validated published revisions and their exact dependency versions; drafts must not leak into public rendering.
- Content saves and publication follow the approved revision, audit, authorization and publication reservation protocols. The Content Editor does not bypass those lifecycle controls.

### 11.6 Catalogue metadata additions

The catalogue metadata model defined in section 4 must be extended in the implementation inventory with optional references to:

- `contentSchemaRef` and exact schema version.
- `editableContentPaths` (or an equivalent allowlisted field map).
- `tenantEditable` capability.
- `contentEditorGroup` / field grouping metadata.
- `mediaCapabilities` (image/video and constraints).
- `compositionCapabilities` (allowed child types, slots and nesting constraints).

These are references to governed schemas/contracts, not duplicated executable schemas inside the catalogue card. Element/Block/Section/Page types may have different schema contracts; do not force them into a single generic component-prop model.

### 11.7 Required acceptance coverage

The implementation work that delivers the Content Editor must demonstrate:

1. Every supported Element, Block, Section and Page content field is discoverable through its versioned schema.
2. Forms are generated from the schema and expose only permitted editable fields.
3. Editing a parent Block or Section can reach all permitted nested content fields without requiring the Visual Builder.
4. Image and video fields use the approved media library/storage workflow and enforce asset constraints.
5. Validation errors are field-associated, accessible and consistent between save and publish.
6. Draft edits do not mutate canonical definitions, immutable versions or already published revisions.
7. The same saved revision is represented consistently in editor form, preview and published runtime.
8. Unauthorized structural/design fields cannot be changed by manipulating client requests.
9. Nested Block limits, cycle prevention, slot contracts and pinned-version dependency validation remain enforced.
10. Page SEO and metadata fields are editable through the page content form.

This is a mandatory cross-cutting architecture requirement. WP-2 catalogue inventory and expansion must preserve the metadata hooks needed for it, but this amendment does not silently expand WP-2 into backend, runtime, media infrastructure or tenant API implementation. Those require their own authorized work packages and must follow the already approved DruChi Studio architecture.
