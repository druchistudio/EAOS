# DruChi Elements — Stage 2.1 Catalogue Reconciliation

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-1  
**Version:** 1.0  
**Status:** Reconciliation baseline — source implementation not changed  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `cf41c20663a3dbe150487a83427f93b9231724e6`  
**Source catalogue:** owner-supplied `ui-elements.md` (34 sections; 1,849 lines)  
**Implementation boundary:** Extend the existing DruChi Elements package (`@eaos/ui`). Do not create a parallel UI library, element registry, renderer, or state engine.

## 1. Purpose and governing decision

This increment reconciles the source catalogue with the existing repository implementation. It is not a greenfield component design.

The governing relationship is:

- **DruChi Elements / `@eaos/ui`:** canonical React component implementations and stable public component APIs.
- **Studio element catalogue:** discoverable descriptions and declarative configuration for approved DruChi Elements exports. It does not implement or render a competing component system.
- **Visual Treatment:** existing shared treatment subsystem remains the owner of appearance recipes.
- **Interaction presets:** behavior and motion recipes remain separate from element semantics.
- **Blocks & Sections:** finished compositions remain in their separate catalogue.
- **Application engines:** Navigation, List View, Form View and Entity Workspace retain their current responsibilities and consume DruChi Elements through existing public contracts.

No new component package, metadata registry, renderer, engine, or dependency is proposed by this document.

## 2. Confirmed current public package surface

Source inspected: `src/shared/frontend/ui/src/index.ts`.

| Public export | Implementation source | Catalogue coverage / role |
|---|---|---|
| `Button` | `src/shared/frontend/ui/src/button.tsx` | Actions; button types and action presentation |
| `DataTable` | `src/shared/frontend/ui/src/data-table.tsx` | Data tables and structured collections |
| `Input` | `src/shared/frontend/ui/src/input.tsx` | Text-entry controls |
| `Textarea` | `src/shared/frontend/ui/src/textarea.tsx` | Multiline text entry |
| `Select` | `src/shared/frontend/ui/src/select.tsx` | Selection controls |
| `Lookup` | `src/shared/frontend/ui/src/lookup.tsx` | Canonical searchable/combobox lookup |
| `Checkbox` | `src/shared/frontend/ui/src/checkbox.tsx` | Boolean selection |
| `RadioGroup` | `src/shared/frontend/ui/src/radio.tsx` | Single-choice selection |
| `Switch` | `src/shared/frontend/ui/src/switch.tsx` | Boolean/toggle selection |
| `Slider` | `src/shared/frontend/ui/src/slider.tsx` | Range/value input |
| `DatePicker` | `src/shared/frontend/ui/src/date-picker.tsx` | Date input |
| `DateRangePicker` | `src/shared/frontend/ui/src/date-range-picker.tsx` | Date-range input |
| `TimePicker` | `src/shared/frontend/ui/src/time-picker.tsx` | Time input |
| `FileUpload` | `src/shared/frontend/ui/src/file-upload.tsx` | File/media input |
| `Label` | `src/shared/frontend/ui/src/label.tsx` | Form label |
| `Description` | `src/shared/frontend/ui/src/description.tsx` | Supporting/helper text |
| `ErrorMessage` | `src/shared/frontend/ui/src/error-message.tsx` | Validation and error feedback |
| `RequiredIndicator` | `src/shared/frontend/ui/src/required-indicator.tsx` | Required-field marker |
| `FormField` | `src/shared/frontend/ui/src/form-field.tsx` | Field composition |
| `Form` | `src/shared/frontend/ui/src/form.tsx` | Form composition |
| `FieldGroup` | `src/shared/frontend/ui/src/field-group.tsx` | Field grouping |
| `FieldArray` | `src/shared/frontend/ui/src/field-array.tsx` | Repeatable/dynamic field composition |
| `FormSection` | `src/shared/frontend/ui/src/form-section.tsx` | Form section composition |
| `FormWizard` | `src/shared/frontend/ui/src/form-wizard.tsx` | Multi-step form composition |
| `ThemeProvider`, `useTheme` | `src/shared/frontend/ui/src/theme-context.tsx` | Theme context; not standalone catalogue elements |
| `useFormState` | `src/shared/frontend/ui/src/form-state.ts` | Form state hook; not a rendered element |

The root export also exposes types and compatibility/token constants. Those are contracts, not rendered elements. The existing treatment entry is separate and must not be copied into a second element registry.

**Canonical Lookup rule:** retain the existing `Lookup` public component and its current Combobox-based architecture. Do not add a second Lookup, Autocomplete or Combobox implementation that competes for the same semantic role. Catalogue names such as Autocomplete, Searchable Select and Combobox should be expressed as supported Lookup/Select configurations only where their behavior genuinely matches; otherwise record a capability gap for review.

## 3. Section-level reconciliation

Status terms:
- **Existing foundation:** matching public component or shared system is confirmed.
- **Extend existing:** first evaluate compatible props, variants, slots or composition on an existing export.
- **Engine-owned:** behavior remains in the existing application engine; elements may provide presentation.
- **Treatment/preset:** belongs to the existing Visual Treatment or interaction-preset capability, not a parallel component.
- **Separate catalogue:** belongs to Blocks & Sections or builder-only tooling.
- **Gap to verify:** no sufficient implementation evidence in the inspected public export surface; do not treat as proof that no internal implementation exists.

| Source section | Existing mapping | Required disposition |
|---|---|---|
| 1. Foundations and layout primitives | Existing shells, layout styles and shared design tokens exist outside the public element exports. | Inventory the existing layout primitives and expose only reusable, approved DruChi Elements APIs. Do not create a second layout engine or shell. |
| 2. Typography and text | `Label`, `Description`, `ErrorMessage`, `RequiredIndicator`; typography roles and design tokens exist. | Extend existing typography/text exports only for verified semantic gaps. Text roles and treatment recipes remain separate from arbitrary style controls. |
| 3. Navigation and wayfinding | Navigation Engine and existing application navigation implementation own behavior. | Engine-owned. Catalogue may describe compatible navigation presentation atoms; do not implement routing, menu state or navigation resolution again. |
| 4. Actions and buttons | `Button` and its compatibility/token contracts. | Extend `Button` with backward-compatible variants/slots where appropriate. Split/dropdown/FAB patterns require evidence before becoming compound elements. |
| 5. Icons, symbols and decorative marks | No complete icon family established in the public `@eaos/ui` root export. | Verify current icon dependency and approved icon usage before adding a public wrapper. Do not introduce an independent icon source or picker. |
| 6. Media and visual content | `FileUpload`; media-related application capabilities may exist outside `@eaos/ui`. | Verify existing media primitives and ownership. Add missing presentation controls to the same package only where required; media storage/authorization remain outside UI elements. |
| 7. Forms and data-entry controls | `Input`, `Textarea`, `Select`, canonical `Lookup`, `Checkbox`, `RadioGroup`, `Switch`, `Slider`, date/time controls, `FileUpload`, form composition exports. | Strong existing foundation. Extend these controls before considering a new control. Verify rich-text/code/OTP/masked/range/recurrence/camera/cropper gaps individually. Preserve Form View Engine and form-state ownership. |
| 8. Data display and information components | `DataTable`, text/feedback helpers; other data display primitives not fully established in root exports. | Map display atoms and add only missing reusable elements. Business formatting and domain policy remain in consuming products. |
| 9. Tables, lists and structured collections | `DataTable`; existing List View Engine; table tests and contracts. | Keep DataTable canonical. Add presentation-only composition/slots through its existing contract. List/tree/virtual collections require separate gap evidence; no second table or list state engine. |
| 10. Cards, tiles and content containers | Existing layout/surface/treatment foundations; complete public card family not established by root exports. | Verify existing internal card/surface primitives, then extend/export through `@eaos/ui` if needed. Card variants should reuse one semantic base where practical. |
| 11. Feedback, status and system messages | `ErrorMessage`, form validation contracts, DataTable loading/error/empty states. | Verify Badge/Alert/Toast/Progress/Skeleton/Status exports. Add missing primitives to the existing package; do not duplicate engine-owned async state. |
| 12. Overlays, dialogs and disclosure | Internal overlay foundations and existing Dialog evidence are present in repository history/source inventory; public root export coverage is not fully established. | Verify exact public export and source status. Extend existing overlay primitives; do not create parallel overlay/focus management. |
| 13. Tabs, steps and stateful navigation | `FormWizard`; navigation engine owns application navigation. | FormWizard remains canonical for form workflow. General tabs/stepper atoms are gap candidates after checking existing implementations. |
| 14. Search, filtering and discovery | `Lookup`, `Select`, DataTable global/column filtering; List View owns collection behavior. | Add presentation atoms such as filter chip only where absent. Search/filter state and query semantics remain with existing consumer/engine contracts. |
| 15. Charts, metrics and analytical visuals | No complete chart family confirmed in `@eaos/ui` root exports. | Gap to verify. Do not add charting dependencies until requirements, accessibility and bundle/performance impact are reviewed. |
| 16. Commerce and transaction elements | No generic commerce element family confirmed in root exports. | Verify actual reusable presentation needs. Keep prices/stock/transaction rules in product domains; shared elements must remain business-policy neutral. |
| 17. People, identity and social elements | Identity UI Kit exists outside the root element export inventory. | Inspect existing identity ownership before reuse/export. Avoid duplicate Avatar/Identity components. |
| 18. Location, maps and contact | No complete map/location family confirmed in root exports. | Gap to verify. Map providers, geocoding and location authorization must not be embedded in generic elements. |
| 19. Time, scheduling and events | `DatePicker`, `DateRangePicker`, `TimePicker`. | Extend existing date/time primitives for verified missing variants. Calendar/scheduling/availability workflows need separate ownership review. |
| 20. Rich interaction and editing tools | Builder/inspector tools are not equivalent to published runtime elements. | Builder-only capabilities stay outside the runtime element catalogue unless a control is also a genuine reusable UI element. |
| 21. Website and marketing-specific elements | Source catalogue explicitly distinguishes finished page compositions from atomic elements. | Website sections and marketing compositions belong in Blocks & Sections. Reuse atomic DruChi Elements; do not create hero/pricing/footer as atomic elements. |
| 22. Application and SaaS interface elements | Application shells, engines and Entity Workspace own workspace/navigation behavior. | Engine-owned. Add only shared presentational atoms to `@eaos/ui`; preserve shell geometry and engine contracts. |
| 23. Security, privacy and consent elements | Login/Identity UI Kit exists outside the root export inventory. | Verify existing identity/security components and policy boundaries. UI elements render state; authorization and consent policy remain with owning services. |
| 24. Accessibility and assistive elements | Accessibility behavior is implemented across native controls, ARIA, focus handling and tests. | Cross-cutting acceptance criteria for every applicable element, not a separate visual component library. Add missing semantics to existing controls. |
| 25. Responsive and adaptive behavior primitives | Responsive styles exist in component/shell implementations. | Cross-cutting behavior. Reuse existing responsive patterns and tokens; avoid a parallel responsive engine. |
| 26. Theme, style and design-token controls | `@eaos/design-tokens`, ThemeProvider and theme context. | Preserve canonical design-token/theme ownership. Elements consume the existing token contract; no new token engine. |
| 27. Motion and animation elements | Visual Treatment and interaction preset foundations exist. | Appearance and behavior recipes stay in their existing systems. Elements declare supported capabilities; no parallel animation engine. |
| 28. Empty, error and edge-case states | `ErrorMessage`; DataTable loading/error/empty inputs; form validation states. | Extend shared reusable states and existing component slots. Do not move data loading or retry orchestration into presentation atoms. |
| 29. Common element state model | State support is currently component-specific and reflected in existing tests/specs. | Define a consistent documentation/metadata description of states without forcing irrelevant states onto every element or creating a second runtime state manager. |
| 30. Component metadata schema | DTS-177 defines public API and future catalogue metadata direction; `index.ts` is the explicit public export surface. | Reconcile and extend the existing DTS-177/public export mechanism. No parallel registry or schema. |
| 31. Composition rules | Existing React composition and component props/children; engine-specific composition contracts. | Document safe composition constraints against existing components. Do not introduce a new renderer or arbitrary import path. |
| 32. Catalogue hierarchy | Existing public exports and Studio previews/tests. | Organize the Studio catalogue around existing export identifiers and semantic categories. Catalogue records must resolve to trusted exports. |
| 33. Elements versus Blocks & Sections | Source explicitly separates atomic/compound controls from finished page sections. | Preserve this separation. No page sections in DruChi Elements. |
| 34. Named visual-reference elements | Button, text/form primitives, DataTable, treatment and overlay foundations cover some candidates. | Map each named item to a variant, composition, treatment, interaction preset or true missing element; see Section 5. |

## 4. Existing engines and ownership boundaries

This reconciliation does not authorize engine changes.

| System | Evidence path(s) | Protected responsibility | DruChi Elements integration rule |
|---|---|---|---|
| Navigation Engine | `src/clients/web/application/src/engines/navigation-engine.test.tsx` | Navigation/routing behavior and resolution. The test path proves a suite exists, not implementation completeness. | Consume presentational navigation elements only through existing contracts. |
| List View Engine | `src/clients/web/application/src/engines/list-view.test.tsx`; Studio management List View tests under `src/clients/web/druchi-studio/src/management/` | Metadata-driven list behavior, data flow and actions. | Continue using existing DataTable and shared controls; do not move query/state behavior into new elements. |
| Form View / Form Engine | Existing form engine and application form tests; shared control/form source under `src/shared/frontend/ui/src/`. | Form lifecycle, metadata resolution, validation orchestration and data hydration. | Add/extend controls and form composition in `@eaos/ui`; do not add another form state store or validation engine. |
| Entity Workspace | `src/shared/frontend/entity-workspace/src/index.ts`; `presentation/`, `adapters/`, `workspace/`, `service/`, `ui/shell.tsx` | Workspace lifecycle, presentation resolution, adapters, identity, state and shell. | Consume shared elements inside existing workspace UI. Do not absorb workspace lifecycle into elements. |
| Theme/design tokens | `src/shared/frontend/design-tokens/src/`; `src/shared/frontend/ui/src/theme-context.tsx` | Token contracts, resolution and theme context. | Elements consume the canonical token/theme APIs. |
| Visual Treatment | `src/shared/frontend/ui/src/treatment/` | Treatment types, validation, presets, rendering and persistence. | Catalogue references existing treatment identifiers; no second style/treatment registry. |

**Evidence limitation:** the Navigation and List View test paths were confirmed. This increment does not claim a complete mapping of every engine implementation entry point or all dependency edges. That requires a dedicated source-level inspection before any adapter proposal.

## 5. Section 34 visual-reference disposition

These names must remain discoverable in the catalogue, but they do not imply one new React component per name.

| Visual reference | Canonical target | Disposition |
|---|---|---|
| Shimmer / beam button | Button + treatment/interaction preset | Extend Button only if a semantic/API gap is confirmed; effect belongs to existing systems. |
| Pill ghost button | Button variant/shape | Existing Button extension candidate. |
| Icon-leading micro-button | Button composition | Button slot/prop or documented composition. |
| Segmented pill switch | Switch/selection control | Verify Switch/RadioGroup behavior; extend existing control if needed. |
| Floating action dock | Compound action/navigation composition | New compound candidate only after checking existing shell/action primitives. |
| Magnetic CTA button | Button + interaction preset | No new Button engine; interaction preset owns pointer behavior. |
| Copy-to-clipboard pill | Button/action composition | Reuse Button; add a small compound element only if copy feedback contract is missing. |
| Gradient-clip text | Typography + Visual Treatment | Treatment recipe; not a separate text engine. |
| Eyebrow / kicker badge | Text/Badge | Reuse text role or existing Badge if present; verify public export. |
| Typewriter / text rotator | Text + interaction preset | Motion/interaction recipe with accessibility/reduced-motion fallback. |
| Highlighter / marker span | Text + Visual Treatment | Text treatment. |
| Monospace metric / code tag | Typography/data display | Text variant or semantic display atom. |
| Animated metric counter | Metric display + interaction preset | Verify metric display first; animation is preset behavior. |
| Masked line reveal | Text + interaction preset | Motion recipe, not a new text component. |
| Glassmorphic panel | Surface + Visual Treatment | Reuse existing surface/treatment system. |
| Gradient-border card | Card + Visual Treatment | Extend existing Card/surface when confirmed. |
| Spotlight hover card | Card + pointer interaction/treatment | Compound composition candidate; verify existing card and interaction support. |
| Bento tile | Layout/card composition | Reuse layout and card primitives; no bespoke layout engine. |
| Browser / window frame | Compound display element | Candidate shared display composition if current source has no equivalent. |
| Elevated popover / tooltip | Existing overlay primitive + treatment | Verify public export and existing overlay implementation; no duplicate overlay. |
| Accordion / collapsible drawer | Existing disclosure/overlay primitive | Verify source/export; extend existing disclosure component. |
| Dot / grid matrix pattern | Visual Treatment | Decoration treatment, not an element runtime. |
| Ambient glow orb | Visual Treatment | Decoration treatment. |
| Noise / grain overlay | Visual Treatment | Decoration/effect treatment. |
| Hairline gradient divider | Divider + Visual Treatment | Reuse divider and border treatment. |
| Animated beam / connector line | Visual Treatment + interaction preset | Decoration/motion recipe. |
| Scroll progress hairline | Scroll-linked interaction/presentation | Verify existing scroll capability; do not add a global scroll engine inside Elements. |
| Skeleton shimmer block | Loading state + motion preset | Reusable state element; shimmer is treatment/motion. |
| Overlapping avatar stack | Avatar compound | Verify identity UI Kit first; do not duplicate Avatar. |
| Monochrome logo tile | Logo/media + treatment | Reuse media and surface primitives. |
| Status / live pulse dot | Status indicator + interaction preset | Reuse/add a semantic status atom; pulse remains optional motion. |
| Five-star rating cluster | Rating display | Candidate shared display atom after verifying existing identity/commerce displays. |
| Before / after drag handle | Media comparison compound | Candidate compound element; keyboard-accessible alternative required. |
| Infinite marquee track | Layout + interaction preset | Preset/composition with reduced-motion behavior. |
| Inline input + button group | Input + Button composition | Reuse existing Input and Button. |
| Floating-label input | Input presentation variant | Extend existing Input; no parallel input. |
| Custom range slider with value tooltip | Slider + Tooltip composition | Extend existing Slider and existing overlay primitive. |
| Keyboard shortcut keycap | Typography/display atom | Reusable text atom if absent. |
| Breadcrumb trail | Navigation presentation | Navigation Engine remains owner; use compatible presentation element. |
| Dismissible filter tag/chip | Filter/selection atom | Reuse/add one semantic filter chip; List View retains filter state. |

## 6. DataTable — non-regression baseline

The current DataTable implementation is the canonical table implementation. Its source and public contracts must not be replaced by a simpler table or duplicated by a new element family.

Confirmed source/test inventory includes:

- `src/shared/frontend/ui/src/data-table.tsx`
- `src/shared/frontend/ui/src/data-table-types.ts`
- `src/shared/frontend/ui/src/data-table-pagination.tsx`
- `src/shared/frontend/ui/src/data-table-compatibility.ts`
- `src/clients/web/druchi-studio/src/elements/data-table.test.tsx`
- `src/clients/web/druchi-studio/src/elements/data-table-capabilities.test.tsx`
- `src/clients/web/druchi-studio/src/elements/data-table-compatibility.test.tsx`
- `src/clients/web/druchi-studio/src/elements/data-table-types.test.ts`
- `src/clients/web/application/src/engines/list-view.test.tsx`

The current public types/source include client/server modes; controlled/uncontrolled sorting, filtering and pagination; row selection; column visibility/order/sizing; optional multi-sort/grouping/customization/resizing; toolbar/title/row actions; loading/error/empty states; density; treatment integration; and responsive/sticky behavior.

DTS-182 and DTS-183 are historical specifications with an earlier required slice and optional/deferred classifications. Current source has evolved beyond that initial minimum. Future work must reconcile the current source and tests with DTS-182/183 rather than reverting current capabilities to the older minimum.

### Protected behaviors

- Search/filter behavior, including the historical search-character deletion regression.
- Client/server data semantics.
- Controlled/uncontrolled API compatibility.
- Sorting and pagination.
- Selection and selection persistence across page changes.
- Column visibility/order/sizing and grouping where supported.
- Toolbar, title and row actions.
- Loading, error and empty states.
- Density, responsive behavior and treatment integration.
- Existing compatibility and type contracts.

**Permitted integration:** a presentation atom or slot may be added around the existing DataTable contract. It must not own a second table state model, query manager or data-fetching layer. No virtualization dependency is authorized without measured evidence and separate approval.

## 7. Specification reconciliation

| Specification | Existing purpose | Stage 2.1 treatment |
|---|---|---|
| DTS-177 — Public Component API | Public exports, typed props, ownership, compatibility, theme/accessibility and future catalogue integration. | Use as the canonical component API baseline; catalogue metadata must resolve to its public export contract. |
| DTS-178 — shadcn/Radix adapter strategy | Internal foundation strategy and public abstraction boundary. | Keep foundation-specific implementation details behind DruChi Elements. |
| DTS-179 — Design tokens and Theme Engine | Canonical design-token/theme contracts. | Reuse existing package and ThemeProvider; no duplicate token system. |
| DTS-180 — Admin/CMS theme isolation | Theme-context boundaries. | Preserve separation; element catalogue must not collapse theme contexts. |
| DTS-181 — Typography and accessibility scale | Typography/accessibility conventions. | Reconcile text roles and accessibility criteria with actual component consumption. |
| DTS-182 — DataTable API | Original public DataTable API contract. | Preserve compatibility; compare current public types/source before any extension. |
| DTS-183 — Advanced DataTable behavior | Required/optional/deferred advanced table behavior. | Treat current implementation as the preservation baseline; do not roll back to its initial minimum. |
| DTS-186 — Component accessibility and compatibility | Cross-component accessibility and compatibility requirements. | Use as cross-cutting acceptance criteria and verify evidence; do not claim conformance from source presence alone. |

## 8. Catalogue metadata rule

The source catalogue requires stable IDs, display metadata, public export identifiers, version/renderer compatibility, prop schema/defaults, variants/sizes/states/slots, allowed child types/cardinality, responsive behavior, tokens/treatments, interaction presets, accessibility contract, inspector hints, preview, dependencies and lifecycle status.

DTS-177 is the existing design baseline. Stage 2 must **extend the existing metadata mechanism only if a concrete missing field is confirmed**. Do not create a second registry.

A catalogue item must resolve to an allowlisted DruChi Elements public export. Saved page/catalogue data must not supply arbitrary module paths, source imports, HTML, CSS or JavaScript. Metadata must describe the existing component contract; it must not become an alternate rendering implementation.

## 9. Verified gaps and implementation candidates

The following are candidates for the next implementation planning increment, not authorization to implement all of them at once:

1. **Catalogue-to-export binding:** verify and extend the existing Studio catalogue metadata so an item points to a trusted `@eaos/ui` export.
2. **Public surface inventory:** confirm the current public exports for Badge, Card/Surface, Dialog/Popover/Tooltip, Tabs, Accordion, Avatar, icons, progress and skeleton before proposing new components.
3. **Button/Input/Slider variants:** assess section 34 candidates against existing public props and tests; prefer additive variants/composition.
4. **Reusable feedback/status atoms:** verify missing Badge/Alert/Toast/Progress/Skeleton exports and existing application-owned equivalents.
5. **Media presentation gaps:** inspect current shared media components before adding image/video/gallery/comparison elements.
6. **Charts and domain-neutral data displays:** perform a dependency/ownership assessment before any chart package or metric element is proposed.
7. **Accessibility/state contract:** document and test relevant states per component; do not force irrelevant states onto components.

No candidate should be implemented until its exact current source, public API, consumers and tests have been inspected.

## 10. Acceptance criteria for Stage 2.1

- [x] Original source catalogue identified and its 34-section scope confirmed.
- [x] Current `@eaos/ui` root exports inspected.
- [x] Existing component-to-catalogue mapping recorded.
- [x] Engine ownership and non-regression boundaries recorded.
- [x] Section 34 visual references classified as variants, compositions, treatments, presets or candidates.
- [x] DataTable preservation contract recorded against current source/test inventory.
- [x] Existing DTS-177–186 specification relationships recorded.
- [ ] Every detailed catalogue sub-item has been verified against source and tests. This requires further source-level mapping and is not claimed complete by this increment.
- [ ] Full Navigation/List View/Form engine implementation dependency map has been established. This is not claimed complete by this increment.

## 11. Next increment

**Stage 2.2 — Existing Element Source and Test Verification**

Inspect the actual implementation and tests for each candidate group, starting with the existing public components and their variants:

1. Button and action patterns.
2. Text/typography and feedback primitives.
3. Input, selection, date/time and upload controls.
4. Surface/card/overlay/disclosure primitives.
5. Existing icon/media/identity components.
6. DataTable/List View presentation integrations.

For each group, produce a precise decision: **reuse as-is**, **extend existing component**, **compose existing components**, **map to Visual Treatment/interaction preset**, **engine-owned**, **Blocks & Sections**, or **verified missing element**.

Only after this source/test verification should the first code-change batch be selected. All implementation remains inside the existing DruChi Elements package and must preserve engine contracts and DataTable behavior.

## 12. Change record

This increment changes documentation only. It does not change component source, public exports, tests, engines, tokens, treatment code, dependencies, configuration, migrations or runtime behavior.
