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
