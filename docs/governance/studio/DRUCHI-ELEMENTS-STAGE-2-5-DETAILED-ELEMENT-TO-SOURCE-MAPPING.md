# DruChi Elements — Stage 2.5 Detailed Element-to-Source Mapping and Verification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-5  
**Version:** 1.0  
**Status:** Documentation-only source mapping; implementation unchanged  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `225f52c16fc7356f8723be34cbfae19bb40905c5`  
**Catalogue source:** Owner-supplied `ui-elements.md`, 1,849 lines, 34 sections  
**Public package boundary:** `@eaos/ui` root export at `src/shared/frontend/ui/src/index.ts`

## 1. Purpose and verification method

This stage maps the supplied catalogue to the current repository source boundary. It does not authorize implementation.

The source catalogue was retrieved and read directly. It defines 28 functional families, followed by common element states, metadata/composition guidance, hierarchy and scope notes, and 34 named visual-reference items. The inventory is intentionally broader than a first release; catalogue presence is not an implementation requirement by itself.

Verification rules:

1. A public component is considered reusable only when exported from `src/shared/frontend/ui/src/index.ts`.
2. A source file without a root export is an internal implementation, not a public catalogue binding.
3. A test file is evidence of a test suite, not proof that the test passes. No tests or builds were run in this stage.
4. A catalogue label is not assumed to be a distinct React component. It may map to a public element, supported configuration, composition, Visual Treatment, interaction preset, engine capability, Blocks & Sections, or a verified gap.
5. No missing implementation is inferred solely from absence in the root export list. The item remains a gap-to-verify until the relevant internal source and owner are inspected.
6. Catalogue records must resolve to allowlisted public export identifiers. Tenant/model-authored import paths, arbitrary HTML, CSS, JavaScript, or module paths are not accepted as element bindings.

## 2. Verified public element-to-source map

The following are the rendered component exports confirmed in the current root `index.ts`. The listed source paths are exact implementation paths.

| Public export | Exact source | Catalogue families / mapped role | Relevant test evidence found | Mapping status |
|---|---|---|---|---|
| `Button` | `src/shared/frontend/ui/src/button.tsx` | Actions/buttons; action presentation | `button-semantic.test.tsx`, `button-compatibility.test.tsx`, `ButtonPreview.test.tsx`, `druchi-elements-boundary.test.tsx` | Existing; variants/configuration may extend |
| `DataTable` | `src/shared/frontend/ui/src/data-table.tsx` | Data tables; structured collections | `data-table.test.tsx`, `data-table-capabilities.test.tsx`, `data-table-compatibility.test.tsx`, `DataTablePreview.test.tsx` | Existing; protected canonical table |
| `Input` | `src/shared/frontend/ui/src/input.tsx` | Text-entry controls | `form-controls.test.tsx`, `form-presentation.test.tsx`, `FormsPreview.test.tsx` | Existing; extend only on verified contract gap |
| `Textarea` | `src/shared/frontend/ui/src/textarea.tsx` | Multiline text entry | `form-controls.test.tsx`, `form-presentation.test.tsx` | Existing |
| `Select` | `src/shared/frontend/ui/src/select.tsx` | Selection controls | `form-controls.test.tsx`, `form-presentation.test.tsx` | Existing |
| `Lookup` | `src/shared/frontend/ui/src/lookup.tsx` | Searchable entity selection / combobox | `lookup.test.tsx`, `lookup-architecture.test.ts` | Existing; canonical sole public Lookup |
| `Checkbox` | `src/shared/frontend/ui/src/checkbox.tsx` | Checkbox selection | `form-controls.test.tsx` | Existing |
| `RadioGroup` | `src/shared/frontend/ui/src/radio.tsx` | Radio / single-choice selection | `form-controls.test.tsx` | Existing |
| `Switch` | `src/shared/frontend/ui/src/switch.tsx` | Boolean switch/toggle | `form-controls.test.tsx` | Existing |
| `Slider` | `src/shared/frontend/ui/src/slider.tsx` | Slider / range value input | `admin-layout.test.tsx` (Studio use) | Existing; value-tooltip variant not established |
| `DatePicker` | `src/shared/frontend/ui/src/date-picker.tsx` | Date input / calendar picker | `date-time-controls.test.tsx` | Existing |
| `DateRangePicker` | `src/shared/frontend/ui/src/date-range-picker.tsx` | Date-range input | `date-time-controls.test.tsx` | Existing |
| `TimePicker` | `src/shared/frontend/ui/src/time-picker.tsx` | Time input | `date-time-controls.test.tsx` | Existing |
| `FileUpload` | `src/shared/frontend/ui/src/file-upload.tsx` | File/media input and selection | `file-upload.test.tsx` | Existing; selection-only |
| `Label` | `src/shared/frontend/ui/src/label.tsx` | Form label / text role | `form-presentation.test.tsx` | Existing |
| `Description` | `src/shared/frontend/ui/src/description.tsx` | Helper/supporting text | `form-presentation.test.tsx` | Existing |
| `ErrorMessage` | `src/shared/frontend/ui/src/error-message.tsx` | Field error / validation message | `form-presentation.test.tsx` | Existing |
| `RequiredIndicator` | `src/shared/frontend/ui/src/required-indicator.tsx` | Required marker | `form-presentation.test.tsx` | Existing |
| `FormField` | `src/shared/frontend/ui/src/form-field.tsx` | Field composition, label/help/error association | `form-presentation.test.tsx`, `forms-accessibility.test.tsx` | Existing composition |
| `Form` | `src/shared/frontend/ui/src/form.tsx` | Form composition | `form-composition.test.tsx` | Existing composition |
| `FieldGroup` | `src/shared/frontend/ui/src/field-group.tsx` | Fieldset / field grouping | `form-composition.test.tsx` | Existing composition |
| `FieldArray` | `src/shared/frontend/ui/src/field-array.tsx` | Repeatable field array | `form-composition.test.tsx`, `forms-accessibility.test.tsx` | Existing composition |
| `FormSection` | `src/shared/frontend/ui/src/form-section.tsx` | Form section / grouped content | `form-composition.test.tsx` | Existing composition |
| `FormWizard` | `src/shared/frontend/ui/src/form-wizard.tsx` | Multi-step form / wizard | `form-composition.test.tsx` | Existing composition |

The root export also exposes types, compatibility constants, `ThemeProvider`, `useTheme`, and `useFormState`. These are contracts, context providers, hooks, or values—not standalone rendered elements. The `./treatment` entry is a separate Visual Treatment subsystem and is not to be copied into an element registry.

## 3. Catalogue family mapping

This table maps every numbered family in the supplied source catalogue. The family-level disposition applies to the individual catalogue names under that heading unless a specific exception is stated below. “Gap-to-verify” is deliberately not equivalent to “does not exist”.

| Catalogue section | Exact existing binding(s) | Classification of remaining catalogue names | Owning subsystem / source boundary | Priority |
|---|---|---|---|---|
| 1. Foundations and layout primitives | No general layout primitive family is exported from the verified root inventory. Shared design tokens and application/workspace shells exist outside this inventory. | Existing shared foundations or gap-to-verify; page/app/site shells are not automatically standalone elements. | Design tokens, application shell, Entity Workspace; `src/shared/frontend/design-tokens/src/`, `src/shared/frontend/entity-workspace/src/` | P1 |
| 2. Typography and text | `Label`, `Description`, `ErrorMessage`, `RequiredIndicator` | Text roles, editorial primitives and rich-text controls require exact source/export verification; typography settings are configuration/tokens, not elements. | Design tokens and `@eaos/ui`; existing typography role tests | P1 |
| 3. Navigation and wayfinding | No public navigation element binding confirmed in root exports. | Engine-owned navigation behavior; visual atoms and breadcrumb/tab/menu presentations are gap-to-verify. | Navigation Engine; `src/clients/web/application/src/engines/navigation-engine.test.tsx` | P1 |
| 4. Actions and buttons | `Button` | Primary/secondary/tertiary/outline/ghost/destructive/success, icon, compact and full-width names are Button configurations only where actual props support them; split/dropdown/FAB/dock remain compositions or gaps. | `button.tsx`; Button compatibility and semantic tests | P1 |
| 5. Icons, symbols and decorative marks | No complete icon family in root exports. | Icon, symbol, SVG and decorative names are gap-to-verify; do not assume an icon library or add a parallel source. | Existing design-token/theme/icon usage; exact public export not verified | P2 |
| 6. Media and visual content | `FileUpload` covers local file selection only. | Image/video/audio/gallery/lightbox/crop/graphics are gap-to-verify or media compositions; no upload/storage capability is implied by FileUpload. | Media service boundary and presentation elements; no B2 adapter/API confirmed in this audit | P1 |
| 7. Forms and data-entry controls | `Input`, `Textarea`, `Select`, `Lookup`, `Checkbox`, `RadioGroup`, `Switch`, `Slider`, `DatePicker`, `DateRangePicker`, `TimePicker`, `FileUpload`, plus form compositions | Currency/percentage/quantity, OTP/PIN/masked, rich-text/code, tag/token, multi-select/tree/cascading, range slider, recurrence, availability, camera/crop and upload-queue features are gap-to-verify or domain-specific compositions. | `@eaos/ui` controls; Form View/Form Engine retains lifecycle, validation and hydration | P1 |
| 8. Data display and information components | `DataTable`, text/feedback helpers above | KPI, metric, price, stock, rating, identity, address, timeline and other display names are gap-to-verify or product-domain presentation; no generic business policy in shared elements. | `@eaos/ui` for generic presentation; product domains for business formatting/rules | P1 |
| 9. Tables, lists and structured collections | `DataTable` | Table variants/toolbar/rows/cells are DataTable slots/configuration where supported; tree, virtual, infinite, reorderable and specialized tables are not separate implementations unless verified. Lists/collection state remain engine-owned or gap-to-verify. | DataTable source and List View Engine | P1 |
| 10. Cards, tiles and content containers | No public Card/Tile family confirmed in root exports. | Card types, card parts, tiles and panels are compositions or gap-to-verify after internal-source inspection. | `@eaos/ui` if reusable; Blocks & Sections for page compositions | P2 |
| 11. Feedback, status and system messages | `ErrorMessage`; DataTable loading/error/empty behavior is part of its existing contract. | Badge, alert, toast, snackbar, notification, progress and skeleton variants are gap-to-verify; asynchronous orchestration stays with consumers/engines. | Shared presentation plus consuming application state | P1 |
| 12. Overlays, dialogs and disclosure | No Dialog/Popover/Tooltip public root export confirmed. Lookup uses internal foundation Popover/Command. | Dialog/drawer/popover/tooltip/accordion/disclosure names are internal-source verification or gap-to-verify. Do not expose foundation primitives without accessibility and API review. | Existing overlay foundation; public boundary remains `index.ts` | P1 |
| 13. Tabs, steps and stateful navigation | `FormWizard` | Wizard/form steps map to FormWizard; general tabs and navigation steps are engine-owned presentation or gap-to-verify. | FormWizard and Navigation Engine | P2 |
| 14. Search, filtering and discovery | `Lookup`, `Select`, DataTable filtering | Search/filter chips, bars, saved searches and discovery results are compositions or engine-owned behavior; no second search state engine. | Lookup, DataTable, List View Engine | P1 |
| 15. Charts, metrics and analytical visuals | No chart family confirmed in root exports. | Chart types, gauges, heatmaps and analytical visualizations are gap-to-verify. Dependency selection is not authorized by this audit. | Shared presentation candidate; data/query semantics remain consumer-owned | P2 |
| 16. Commerce and transaction elements | No generic commerce family confirmed in root exports. | Product/price/stock/cart/transaction names are domain-specific compositions or gap-to-verify. | Commerce/product domain plus shared neutral presentation | P2 |
| 17. People, identity and social elements | No Avatar/Identity family confirmed in root exports; identity UI Kit is outside this inventory. | Avatar, profile, social proof and people collections require reuse/ownership verification. | Identity UI Kit / application identity boundary | P2 |
| 18. Location, maps and contact | No map/location family confirmed in root exports. | Map, geocoding, directions, contact and location elements are gap-to-verify; provider and authorization behavior are not generic UI responsibilities. | Product/application service integrations plus presentation | P2 |
| 19. Time, scheduling and events | `DatePicker`, `DateRangePicker`, `TimePicker` | Calendar, time-range, recurrence, timezone and availability-slot controls are gap-to-verify; scheduling policy remains outside the primitive. | Existing date/time controls; scheduling domain | P1 |
| 20. Rich interaction and editing tools | No general builder editor family is established by root exports. | Editor/inspector/drag tools are builder-only unless independently reusable at runtime. | DruChi Studio builder; not published element runtime | P2 |
| 21. Website and marketing-specific elements | Atomic text/media/button/control exports above | Finished hero, pricing, testimonial, footer and similar page structures belong to Blocks & Sections, not atomic elements. | Blocks & Sections catalogue | P1 |
| 22. Application and SaaS interface elements | No application shell/navigation family in root exports. | Shells, workspaces, sidebars, dashboards and app launchers are engine/workspace compositions; do not duplicate application shells. | Entity Workspace, Navigation Engine, application shell | P1 |
| 23. Security, privacy and consent elements | No security/consent family confirmed in root exports. | Consent, privacy and security UI are gap-to-verify or identity/product-owned; policy and authorization remain service-owned. | Identity and application security boundaries | P2 |
| 24. Accessibility and assistive elements | Native semantics/ARIA/focus behavior are implemented per existing controls and tests. | Cross-cutting acceptance criteria, not a separate widget catalogue. Each applicable element must meet its own keyboard/name/state contract. | Every element owner; DTS-186 | P0 |
| 25. Responsive and adaptive behavior primitives | Responsive behavior exists within current component/shell implementations; no standalone responsive primitive family confirmed. | Cross-cutting props/tokens/layout rules, not a new responsive engine. | Design tokens, component implementation, shell | P1 |
| 26. Theme, style and design-token controls | `ThemeProvider`, `useTheme` (provider/hook, not element); design tokens package | Theme controls/configuration are Studio/admin tooling; rendered elements consume canonical theme tokens. | `src/shared/frontend/design-tokens/src/`, `theme-context.tsx` | P1 |
| 27. Motion and animation elements | No separate motion component family in root exports; Visual Treatment and interaction foundations exist. | Motion/animation recipes map to Visual Treatments or interaction presets; do not create another animation engine. | `src/shared/frontend/ui/src/treatment/` and existing interaction subsystem | P1 |
| 28. Empty, error and edge-case states | `ErrorMessage`; DataTable empty/loading/error states; form validation states | Other skeleton, offline, permission, not-found and maintenance states are gap-to-verify or application-owned states. | Existing elements plus consuming application/engine | P1 |

## 4. Section 34 — explicit visual-reference item mapping

The 34 named visual-reference items remain individually discoverable. The source list contains 34 items; the mapping below does not treat each name as a new implementation.

| # | Catalogue item | Target / source mapping | Classification | Verification / gap |
|---:|---|---|---|---|
| 1 | Shimmer / beam button | `Button` — `button.tsx`; treatment/interaction subsystem | Variant + treatment/preset | No public beam effect contract confirmed |
| 2 | Pill ghost button | `Button` — `button.tsx` | Variant/configuration | Verify shape/radius support before binding |
| 3 | Icon-leading micro-button | `Button` — `button.tsx` | Composition / Button configuration | Icon slot/API needs exact prop verification |
| 4 | Segmented pill switch | `Switch`, `RadioGroup` | Composition / extension candidate | Existing exports do not by themselves prove segmented multi-option behavior |
| 5 | Floating action dock | Button(s) + layout | Composition | No dedicated public dock export confirmed |
| 6 | Magnetic CTA button | `Button` + interaction preset | Interaction preset | Pointer/magnetic behavior not a Button responsibility |
| 7 | Copy-to-clipboard pill | `Button` | Composition / action preset | Copy feedback and clipboard contract not confirmed |
| 8 | Gradient-clip text | Typography + Visual Treatment | Treatment | No new text component justified |
| 9 | Eyebrow / kicker badge | Text role / Badge candidate | Existing role or gap-to-verify | No Badge public export confirmed |
| 10 | Typewriter / text rotator | Text + interaction preset | Interaction preset | Reduced-motion and accessible static fallback required |
| 11 | Highlighter / marker span | Typography + Visual Treatment | Treatment | No independent element required |
| 12 | Monospace metric / code tag | Typography / semantic display | Variant or composition | No dedicated public code/metric tag export confirmed |
| 13 | Animated metric counter | Metric display + interaction preset | Composition + preset | Metric display itself remains gap-to-verify |
| 14 | Masked line reveal | Text + interaction preset | Interaction preset | No new text primitive required |
| 15 | Glassmorphic panel | Surface + Visual Treatment | Treatment | Reuse existing treatment subsystem |
| 16 | Gradient-border card | Card/surface candidate + treatment | Treatment + composition | Public Card export not confirmed |
| 17 | Spotlight hover card | Card candidate + treatment/preset | Composition + preset | Card and pointer interaction source verification needed |
| 18 | Bento tile | Grid/layout + tile/card candidate | Composition | No bespoke layout engine |
| 19 | Browser / window frame | Media/content composition | Composition / gap-to-verify | No public frame export confirmed |
| 20 | Elevated popover / tooltip | Internal Popover foundation / overlay candidate | Extension or gap-to-verify | Not public root exports; accessibility/API review required |
| 21 | Accordion / collapsible drawer | Disclosure/overlay candidate | Extension or gap-to-verify | Existing source and focus behavior must be verified before public binding |
| 22 | Dot / grid matrix pattern | Visual Treatment | Treatment | Decoration, not semantic UI element |
| 23 | Ambient glow orb | Visual Treatment | Treatment | Decoration, not standalone functional control |
| 24 | Noise / grain overlay | Visual Treatment | Treatment | Decoration recipe |
| 25 | Hairline gradient divider | Divider + Visual Treatment | Composition/treatment | No public Divider export confirmed |
| 26 | Animated beam / connector line | Visual Treatment + interaction preset | Treatment/preset | No new component unless a semantic connector contract is required |
| 27 | Scroll progress hairline | Scroll/reading progress behavior | Interaction/application composition | No public element contract confirmed |
| 28 | Skeleton shimmer block | Loading-state presentation + treatment | State presentation / gap-to-verify | No public Skeleton export confirmed |
| 29 | Overlapping avatar stack | Identity/avatar composition | Composition / identity-owned | Reuse Identity UI Kit after source verification |
| 30 | Monochrome logo tile | Logo/media + surface treatment | Composition/treatment | No public LogoTile export confirmed |
| 31 | Status / live pulse dot | Status indicator candidate + motion preset | Element extension / preset | No public status-dot export confirmed |
| 32 | Five-star rating cluster | Rating display composition | Composition / gap-to-verify | No public Rating export confirmed |
| 33 | Before / after drag handle | Comparison slider/media interaction | Compound element / gap-to-verify | Not equivalent to existing numeric Slider |
| 34 | Infinite marquee track | Repeated content layout + interaction preset | Composition/preset | Reduced-motion and pause/keyboard behavior required |

## 5. Non-element exports and internal foundations

| Item | Exact source / export status | Classification | Rule |
|---|---|---|---|
| `ThemeProvider`, `useTheme` | `src/shared/frontend/ui/src/theme-context.tsx`; exported by root | Provider/hook, not visual element | Preserve canonical theme context |
| `useFormState` | `src/shared/frontend/ui/src/form-state.ts`; exported by root | Hook, not visual element | Preserve form state and validation contract |
| `DruChiElementProps`, `DruChiElementVariant` | Root `index.ts` | Type contracts | Not catalogue runtime records |
| `BUTTON_COMPATIBILITY`, `DATA_TABLE_COMPATIBILITY`, `FORMS_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `DRUCHI_ELEMENTS_PACKAGE` | Root `index.ts` | Constants/contracts | Not rendered elements |
| `Command`, `Popover` foundations | `src/shared/frontend/ui/src/foundation/command.tsx`, `src/shared/frontend/ui/src/foundation/popover.tsx`; consumed internally by Lookup | Internal foundations | Do not expose as competing public Lookup primitives |
| `Dialog` | Source file exists at `src/shared/frontend/ui/src/dialog.tsx`, not in root export list | Internal, not public | Existing implementation requires accessibility verification; no public binding |
| `Navigation` | Source file exists at `src/shared/frontend/ui/src/navigation.tsx`, not in root export list | Internal, not public | Navigation Engine owns behavior; do not expose casually |

## 6. Engine, package and test boundaries

| Boundary | Verified ownership | Required non-regression |
|---|---|---|
| Public component API | `src/shared/frontend/ui/src/index.ts` | Only explicit root exports may be bound by catalogue records |
| DataTable | `data-table.tsx`, `data-table-types.ts`, `data-table-pagination.tsx`, `data-table-compatibility.ts` | Preserve search/filter, controlled/uncontrolled behavior, sorting, pagination, selection, supported column controls, toolbar/actions, loading/error/empty states and existing compatibility |
| Lookup | `lookup.tsx` with internal Command/Popover | Keep one canonical public Lookup; no public duplicate Combobox/Command/Popover/SearchInput/LookupField |
| Forms | Form components and `form-state.ts` | Preserve Form View lifecycle, metadata resolution, validation, hydration and FieldBinding behavior |
| Navigation | Navigation Engine | Elements do not own routing, route resolution or application navigation state |
| List View | List View Engine | Elements do not own metadata-driven data flow, query semantics or list actions |
| Entity Workspace | `src/shared/frontend/entity-workspace/src/` | Preserve workspace lifecycle, adapters, state and shell |
| Visual Treatment | `src/shared/frontend/ui/src/treatment/` | Appearance recipes stay in existing treatment subsystem |
| Design tokens | `src/shared/frontend/design-tokens/src/` | Consume existing tokens; no parallel token/theme engine |

Relevant test files identified in the repository include:

- Button: `button-semantic.test.tsx`, `button-compatibility.test.tsx`, `ButtonPreview.test.tsx`.
- Forms and controls: `form-controls.test.tsx`, `form-presentation.test.tsx`, `form-composition.test.tsx`, `forms-accessibility.test.tsx`, `forms-compatibility.test.tsx`, `form-state.test.ts`, `form-types.test.ts`.
- Lookup: `lookup.test.tsx`, `lookup-architecture.test.ts`.
- Date/time: `date-time-controls.test.tsx`.
- File selection: `file-upload.test.tsx`.
- DataTable: `data-table.test.tsx`, `data-table-capabilities.test.tsx`, `data-table-compatibility.test.tsx`, `data-table-types.test.ts`, `DataTablePreview.test.tsx`.
- Boundary/theme/tokens: `druchi-elements-boundary.test.tsx`, `theme-context.test.tsx`, `theme-definition.test.tsx`, `token-contract.test.ts`, `token-resolver.test.ts`, `typography-roles.test.tsx`.
- Engines/workspace: `src/clients/web/application/src/engines/navigation-engine.test.tsx`, `src/clients/web/application/src/engines/list-view.test.tsx`, and the Entity Workspace source tree.

This is test-location evidence only. No test execution, browser verification, accessibility audit, contrast measurement, or build was performed.

## 7. Verified implementation gaps and unresolved verification

The following are safe statements about this inspected boundary:

1. The root export inventory does not expose a general Card, Badge, Alert, Dialog, Tabs, Dropdown, Tooltip, chart, map, avatar, or icon family.
2. Internal Dialog and Navigation source files exist but are not root-exported.
3. Lookup internally composes Command and Popover; these are not additional public lookup implementations.
4. FileUpload selects/removes/clears local `File` objects. It does not read file contents, create object URLs, upload, persist, or delete remote media.
5. Slider is a native range control; the catalogue's custom range slider with a value tooltip is not established by the public contract inspected.
6. The existing DatePicker/DateRangePicker/TimePicker exports do not establish recurrence, timezone-aware scheduling, availability-slot, or time-range capabilities.
7. A complete public icon, media gallery, video/audio player, chart, map, card, notification, skeleton, and rating family is not established by the root export list.

The following remain **not verified**, not declared missing:

- Internal implementations for the other catalogue families.
- Exact supported Button icon slots, shape/radius and compound action patterns.
- Public API feasibility for cards, overlays, tabs, status/feedback, icons and media presentation.
- Accessibility completeness of Dialog and all non-public foundations.
- Existing media backend/storage adapter and provider implementation.
- Full test pass status and browser behavior.

## 8. Priority and next implementation-readiness order

| Priority | Work item | Entry criteria |
|---|---|---|
| P0 | Accessibility and compatibility verification | Inspect DTS-186 acceptance criteria against existing public controls; test evidence must be executed in an authorized implementation/test stage |
| P1 | Complete existing public-control contract map | Confirm props/variants/slots from exact sources and tests; no new component |
| P1 | Internal-source verification for Dialog, Navigation, surfaces/cards, icons and feedback | Confirm owner, public API suitability and existing tests before classifying as implementation gap |
| P1 | File/media capability boundary | Keep FileUpload selection separate from media upload/storage; verify service and authorization ownership before proposing an adapter |
| P1 | DataTable and Lookup non-regression baseline | Preserve canonical implementations and their current behavior |
| P2 | New shared presentation candidates | Only after source verification proves a real reusable semantic gap and owner approves implementation |
| P2 | Chart/map/commerce/identity specialized families | Confirm domain owner, dependency and provider boundary before any shared UI work |
| P2 | Visual-reference compositions and presets | Bind to existing treatment/interaction systems; do not generate one component per visual reference |

## 9. Scope and change record

- Source catalogue read: owner-supplied `ui-elements.md`, 1,849 lines, 34 sections.
- Repository branch head verified before work: `225f52c16fc7356f8723be34cbfae19bb40905c5`.
- Repository sources inspected: root export inventory, compliance matrix, Button, Input, Slider, Dialog, Navigation, Lookup and FileUpload source paths; earlier stage documents and test paths were reconciled.
- Files changed: this governance document only.
- Source code changed: none.
- Tests/builds run: none.
- Dependencies/configuration/runtime behavior changed: none.

**Stage 2.5 outcome:** the catalogue has an explicit family-level source map and an individual disposition for every Section 34 visual-reference item. The current public exports are bound to exact source paths; unresolved items remain verification gaps rather than invented absences. The next stage should be a focused internal-source verification pass for the highest-priority non-public foundations, not implementation of new elements.
