# DruChi Elements Catalogue Compliance Audit

**Document:** EAOS-DRUCHI-ELEMENTS-CATALOGUE-COMPLIANCE-AUDIT  
**Version:** 0.1 — evidence-based preliminary audit  
**Audit date:** 24 December 2026  
**Repository:** `druchistudio/EAOS`  
**Branch inspected:** `EAOS-DruChi-Studio-Stage-1`  
**Inspected head:** `e695b635e3221c84b9c92d6b0b7f2d5c36ad8d1c`  
**Scope:** Documentation-only; no source-code, engine, architecture, dependency, or runtime changes  
**Authority:** Owner-approved audit-extend / docs-only instruction

## 1. Executive result

The repository already contains a substantial DruChi Elements foundation in `src/shared/frontend/ui` (`@eaos/ui`), a separate design-token package, theme infrastructure, typography roles, a Visual Treatment subsystem, treatment presets, form composition primitives, a DataTable, and Studio tests and previews.

The implementation is **not yet demonstrated to cover the complete 34-section `ui-elements.md` catalogue**. The correct conclusion is not that every unlocated item is absent: the catalogue contains many items that are variants, composition recipes, browser capabilities, accessibility contracts, engine features, or application-domain patterns rather than standalone React exports. Those require classification before any implementation decision.

The existing architecture is to remain unchanged. In particular:
- DruChi Elements remains the shared component library and may be extended through compatible public contracts.
- Existing Navigation, List View, Form and other engines remain authoritative and unchanged in responsibility and behavior.
- Existing optimized Shared DataTable behavior is protected.
- Existing theme, design-token and Visual Treatment systems remain in place.
- Studio catalogue metadata must not become a competing renderer, component API, or engine.

This audit is an inventory and gap-analysis baseline, not implementation authorization.

## 2. Evidence and limitations

### 2.1 Source catalogue

The supplied `ui-elements.md` is a 1,849-line catalogue containing:
- Sections 1–28: functional element families.
- Section 29: common element state model.
- Section 30: recommended component metadata schema.
- Section 31: visual-builder composition rules.
- Section 32: suggested catalogue hierarchy.
- Section 33: explicit separation of elements from blocks and sections.
- Section 34: named visual-reference elements and compound variants.

The source document explicitly says the catalogue contains atomic elements and reusable compound controls, not finished page sections. It directs appearance recipes to the Visual Treatment guide and behavior/motion recipes to the Interaction Presets guide. Therefore the audit does not count every bullet as a requirement for a unique React component.

### 2.2 Repository evidence inspected

The following repository areas were inspected on the branch/head stated above:

- `src/shared/frontend/ui/src/index.ts` — public exports.
- `src/shared/frontend/ui/src/button.tsx`.
- `src/shared/frontend/ui/src/data-table.tsx`.
- `src/shared/frontend/ui/src/data-table-types.ts`.
- `src/shared/frontend/ui/src/data-table-pagination.tsx`.
- `src/shared/frontend/ui/src/data-table-compatibility.ts`.
- Form controls and composition files under `src/shared/frontend/ui/src/`.
- `src/shared/frontend/ui/src/treatment/` including presets, types, validation, rendering and persistence.
- `src/shared/frontend/design-tokens/src/`.
- `src/shared/frontend/entity-workspace/src/`.
- Studio element previews and tests under `src/clients/web/druchi-studio/src/elements/`.
- Existing DruChi Elements specifications DTS-177 through DTS-186 and the compliance matrix.
- Application engine test paths including `src/clients/web/application/src/engines/list-view.test.tsx` and `navigation-engine.test.tsx`.

This was a source and documentation inspection through the repository connector. No local build, runtime, browser, accessibility scanner, performance benchmark, or complete test suite was run as part of this audit. A test filename is evidence of test intent, not proof that all behavior passes.

## 3. Existing architecture and public surface

### 3.1 Public UI package

The `@eaos/ui` root export currently exposes (among other public types and compatibility constants):

- Button.
- DataTable and its public DataTable types.
- Input, Textarea, Select, Lookup.
- Checkbox, RadioGroup, Switch, Slider.
- DatePicker, DateRangePicker, TimePicker.
- FileUpload.
- Label, Description, ErrorMessage, RequiredIndicator.
- Form, FormField, FieldGroup, FieldArray, FormSection, FormWizard.
- ThemeProvider, useTheme and useFormState.

The package also contains internal foundation adapters such as Popover and Command. Their presence in the source tree does not make them public component exports. The canonical Lookup governance remains applicable: do not create a second public Lookup or expose foundation-specific adapters as competing public controls.

### 3.2 Design tokens, theme and typography

The repository has a dedicated `src/shared/frontend/design-tokens` package with contracts, definitions, profile and resolution/validation code. The UI package has ThemeProvider and theme context. Typography role infrastructure exists under `admin-experience/typography.ts` and related shared files.

The older compliance matrix documents concrete gaps in some component-level consumption: profile density, radius and elevation are not uniformly consumed; component motion and reduced-motion handling are not uniform; and contrast/WCAG conformance was not established by that assessment. These are audit findings to revalidate, not automatic permission to alter token contracts.

### 3.3 Visual Treatment

A shared treatment subsystem exists under `src/shared/frontend/ui/src/treatment/`, including:
- Definitions and types.
- Defaults and validation.
- Presets.
- Rendering/host integration.
- Applied Admin treatment integration.
- Persistence and permissions.
- Application theme integration.

The presets source includes named treatments such as Glass Neon, Aurora, Frosted Glass, Soft Neumorphic, Inset Neumorphic, Gradient Pro, Midnight Glow, Minimal Elevation and Crystal (and additional presets). This proves a treatment foundation and preset catalogue exist; it does not prove every visual reference in `ui-elements.md` has a supported implementation or that every element can consume every treatment.

### 3.4 Existing engines

The application repository contains Navigation Engine and List View Engine test suites. Entity Workspace has its own shared package, presentation resolution, policies, adapters, lifecycle and shell. Form composition and validation primitives are in `@eaos/ui`; engine-level form behavior must remain in its existing owner.

The current inspection did not establish a complete source-file map for every engine implementation. The follow-up detailed audit should map engine entry points and dependency edges before proposing any adapter. No engine implementation is in scope for modification.

## 4. DataTable — protected implementation baseline

The current DataTable is not a basic table placeholder. Source inspection confirms:
- TanStack Table headless integration.
- Client and server modes.
- Global filtering and column filtering feature wiring.
- Sorting and filtered/sorted row models.
- Controlled/uncontrolled sorting, global-filter and pagination state in public types.
- Row selection state and callbacks.
- Column visibility, order and sizing state contracts.
- Optional multi-sort, grouping, column customization and resizing contracts.
- Toolbar and title action slots and row actions.
- Loading, error and empty state inputs.
- Regular and compact density.
- Treatment integration.
- Responsive toolbar/filter behavior and sticky headers in the table styling.
- Dedicated pagination component and pagination helpers.

The source also contains test suites for DataTable capabilities, compatibility, types and behavior. The DTS-182 and DTS-183 documents define the earlier accepted API/behavior baseline; the current source has additional optional contracts beyond the original required slice. The audit must reconcile these specifications, current code and tests rather than rolling back to the earlier minimum.

### DataTable preservation rule

No catalogue work may:
- Replace DataTable with a generic table or a new third-party table.
- Remove or simplify its optimized implementation.
- Remove current search, filtering, sorting, pagination, selection, column customization, density, toolbar, row-action or treatment behavior.
- Change its public API incompatibly.
- Move table state or query responsibilities into a new visual component.
- Remove or weaken regression tests.

New table-related elements (for example table toolbar, sort indicator, filter chip, density selector, column chooser, bulk action bar, empty/loading states) must be composed around or consumed by the existing DataTable contract. They must not duplicate the table engine.

Before any future DataTable change, record the exact current behavior and relevant tests, add/adjust compatibility tests, and demonstrate no regression. Virtualization remains a separate evidence-led topic; no virtualizer or dependency is authorized by this audit.

## 5. 34-section catalogue compliance matrix

Status meanings:
- **Implemented evidence:** a matching implementation was found in the inspected source.
- **Partial:** some matching capability exists, but the full section is not demonstrated.
- **Not established:** no sufficient evidence found in the inspected surface; this is not a definitive claim of absence.
- **Cross-cutting:** primarily a contract, engine, design-system or builder responsibility, not a standalone component family.
- **Separate catalogue:** intentionally belongs to Blocks & Sections or another registry, not atomic UI Elements.

| Section | Subject | Preliminary status | Evidence / gap to resolve |
|---:|---|---|---|
| 1 | Foundations and layout primitives | Partial | Layout templates and admin shells exist; full atomic layout, sizing, responsive and surface primitive inventory is not established. |
| 2 | Typography and text | Partial | Typography roles and text helpers exist; editorial/rich-text elements and complete text treatment catalogue are not established. |
| 3 | Navigation and wayfinding | Partial / engine-owned | Navigation engine and shared navigation source exist; full menu variants, mega-menu, mobile drawer and navigation element contracts require mapping. Preserve Navigation Engine. |
| 4 | Actions and buttons | Partial | Button exists with default/secondary/outline/ghost/success/danger/info type evidence; split, dropdown, sticky, magnetic and other action variants need classification and evidence. |
| 5 | Icons, symbols and decorative marks | Not established | No complete public icon/symbol catalogue or picker evidence established. Check existing icon dependencies and consumers before proposing additions. |
| 6 | Media and visual content | Partial | FileUpload and media-related foundations exist; image/video/audio players, galleries, cropper, lightbox, attribution and media fallbacks need audit. |
| 7 | Forms and data-entry controls | Partial | Strong control and composition foundation exists; rich text/code/OTP, advanced selection, recurrence, range, camera and upload variants need evidence. Preserve Form Engine and validation ownership. |
| 8 | Data display and information components | Partial | DataTable and text/field helpers exist; metrics, key-value, price, trend, identity and data-freshness displays are not fully inventoried. |
| 9 | Tables, lists and structured collections | Partial / engine-owned | DataTable is substantial and protected; list/tree/virtual collection and collection toolbar atoms need mapping. Preserve List View Engine and DataTable behavior. |
| 10 | Cards, tiles and content containers | Partial | Surface/treatment and layout foundations exist; public card family and compound card variants need confirmation. |
| 11 | Feedback, status and system messages | Partial | ErrorMessage and table/form state contracts exist; complete Badge/Alert/Toast/Snackbar/progress/skeleton/status family is not established. |
| 12 | Overlays, dialogs and disclosure | Partial | Dialog and internal Popover/Command foundations exist; public export status and complete drawer/sheet/context menu/accordion/lightbox family need confirmation. |
| 13 | Tabs, steps and stateful navigation | Partial | FormWizard exists; general Tabs, tab variants and standalone stepper family need confirmation. |
| 14 | Search, filtering and discovery | Partial | Lookup and DataTable search/filter capabilities exist; global/site search, faceted filters, saved searches and discovery patterns need mapping. |
| 15 | Charts, metrics and analytical visuals | Not established | No complete shared chart/analytical visual family established in the inspected UI package. |
| 16 | Commerce and transaction elements | Not established | No shared commerce presentation family established. Keep commerce business logic and transaction policy out of generic UI elements. |
| 17 | People, identity and social elements | Partial | Identity UI Kit exists outside the element package; avatar/social/picker elements and reuse boundaries need inspection. |
| 18 | Location, maps and contact | Not established | No complete shared map/location/contact component family established. |
| 19 | Time, scheduling and events | Partial | Date/time controls exist; calendar/schedule/availability/booking/event patterns need further evidence. |
| 20 | Rich interaction and editing tools | Not established / separate responsibility | Some controls and shell infrastructure exist; builder canvas, inspector and editing tools must be audited separately from public runtime elements. |
| 21 | Website and marketing-specific elements | Not established / separate catalogue | Marketing compositions should be assembled from atomic elements and registered in Blocks & Sections where appropriate. |
| 22 | Application and SaaS interface elements | Partial / engine-owned | Admin shell, user settings and entity workspace foundations exist; complete app/SaaS atoms need mapping. Preserve application engines. |
| 23 | Security, privacy and consent elements | Partial | Identity/Login Kit exists; MFA/session/consent/privacy components require evidence and should remain policy-neutral. |
| 24 | Accessibility and assistive elements | Cross-cutting / partial | Accessibility helpers and tests exist; full keyboard, focus, live-region, reduced-motion, captions and WCAG evidence is not established. |
| 25 | Responsive and adaptive behavior primitives | Partial / cross-cutting | Responsive styles and layout behavior exist; a complete declarative responsive capability contract is not established. |
| 26 | Theme, style and design-token controls | Partial / cross-cutting | Design-token and theme systems exist; full token categories and component consumption are uneven per prior compliance evidence. |
| 27 | Motion and animation elements | Partial / cross-cutting | Treatment interaction presets and CSS transitions exist; a governed interaction preset catalogue, lifecycle and reduced-motion coverage are not established by source inventory alone. |
| 28 | Empty, error and edge-case states | Partial / cross-cutting | ErrorMessage and DataTable loading/error/empty contracts exist; complete reusable state catalogue is not established. |
| 29 | Element state model | Partial / cross-cutting | Individual controls implement different subsets; no evidence of a uniform, metadata-declared state contract for every applicable element. |
| 30 | Recommended component metadata schema | Not established as a complete registry | DTS-177 describes metadata principles, but a complete live registry with the supplied schema fields and validation is not established. |
| 31 | Composition rules for the visual builder | Partial / future builder contract | Existing UI composition exists; catalogue nesting, slot cardinality, allowed-child constraints and safe renderer composition need formal verification. |
| 32 | Suggested catalogue hierarchy | Not established | Public exports exist, but a complete searchable/category-based Studio element catalogue is not established. |
| 33 | Elements versus blocks and sections | Architecture requirement / separate catalogue | The source explicitly separates atomic/compound elements from finished sections. Keep Blocks & Sections in a separate catalogue. |
| 34 | Additional explicit visual-reference elements | Partial / not mapped item-by-item | Some can map to existing Button, treatment, Popover, Form and DataTable capabilities; no complete item-level mapping exists yet. |

## 6. Section 34 named visual-reference elements

These entries must be audited as semantic variants, compound elements, treatment recipes or interaction presets—not automatically as 34 new React components.

| Named reference | Likely existing owner / classification | Audit result |
|---|---|---|
| Shimmer / beam button | Button + interaction/treatment | Mapping required |
| Pill ghost button | Button variant/shape | Mapping required |
| Icon-leading micro-button | Button composition | Mapping required |
| Segmented pill switch | Selection control | Mapping required |
| Floating action dock | Compound action/navigation element | Not established |
| Magnetic CTA button | Interaction preset + Button | Not established |
| Copy-to-clipboard pill | Action compound | Not established |
| Gradient-clip text | Typography treatment | Mapping required |
| Eyebrow / kicker badge | Text/Badge variant | Mapping required |
| Typewriter / text rotator | Text + motion | Not established |
| Highlighter / marker span | Text treatment | Mapping required |
| Monospace metric / code tag | Text/data display | Mapping required |
| Animated metric counter | Metric + interaction preset | Not established |
| Masked line reveal | Text + motion | Not established |
| Glassmorphic panel | Surface + Visual Treatment | Treatment foundation exists; element mapping required |
| Gradient-border card | Card + border treatment | Treatment foundation exists; mapping required |
| Spotlight hover card | Card + pointer interaction/treatment | Not established |
| Bento tile | Layout/card composition | Mapping required |
| Browser / window frame | Compound display element | Not established |
| Elevated popover / tooltip | Overlay + treatment | Partial; public export and treatment mapping required |
| Accordion / collapsible drawer | Disclosure/overlay | Not established as complete public family |
| Dot / grid matrix pattern | Decorative treatment | Mapping required |
| Ambient glow orb | Decoration treatment | Mapping required |
| Noise / grain overlay | Surface/effect treatment | Not established |
| Hairline gradient divider | Divider + border treatment | Mapping required |
| Animated beam / connector line | Decoration + motion | Not established |
| Scroll progress hairline | Scroll-linked interaction | Not established |
| Skeleton shimmer block | Loading state + motion | Not established as complete family |
| Overlapping avatar stack | Avatar compound | Not established |
| Monochrome logo tile | Logo/media treatment | Not established |
| Status / live pulse dot | Status indicator + motion | Not established |
| Five-star rating cluster | Rating display | Not established |
| Before / after drag handle | Media comparison compound | Not established |
| Infinite marquee track | Motion/layout compound | Not established |
| Inline input + button group | Form composition | Existing primitives; composition mapping required |
| Floating-label input | Input presentation variant | Mapping required |
| Custom range slider with value tooltip | Slider + tooltip composition | Mapping required |
| Keyboard shortcut keycap | Text/display atom | Not established |
| Breadcrumb trail | Navigation | Mapping required |
| Dismissible filter tag / chip | Filter/selection atom | Mapping required |

## 7. Component metadata assessment

The supplied section 30 schema is a suitable requirements checklist. DTS-177 already requires stable component IDs, public export identifiers, category, variants/sizes, theme tokens, responsive descriptors, accessibility notes and a catalog-safe property schema.

The audit has not established that the complete section 30 contract is implemented as a validated, versioned registry. The following must be checked before designing any extension:

1. Whether a canonical component metadata type already exists elsewhere in the repository.
2. Whether public export identifiers resolve through an allowlisted renderer registry.
3. Whether prop schemas/defaults are validated at authoring and render boundaries.
4. Whether slots, child cardinality and allowed-child constraints are represented.
5. Whether data-binding, responsive, visibility, animation, theme and treatment compatibility are described.
6. Whether lifecycle/version/minimum-renderer compatibility is governed.
7. Whether previews and documentation are discoverable without importing arbitrary source paths.

Recommendation: reuse the existing DTS-177 direction and existing metadata mechanisms where they fit. Do not create a second schema or permit tenant/AI-supplied source imports, arbitrary HTML, CSS or JavaScript.

## 8. Engine and optimized behavior preservation contract

The following are protected consumers/engines. This audit does not authorize changes to their architecture, responsibilities, APIs or runtime behavior.

| Existing engine/system | Preservation requirement | Permitted future integration |
|---|---|---|
| Navigation Engine | Keep routing, navigation model, resolution and behavior unchanged | Consume compatible navigation atoms for presentation |
| List View Engine | Keep metadata-driven list behavior, data flow and actions unchanged | Consume DataTable, list, filter, badge and empty-state elements through existing contracts |
| Form Engine / entity workspace | Keep form lifecycle, metadata resolution, validation orchestration and workspace behavior unchanged | Consume field/control/feedback elements through existing adapters |
| Shared DataTable | Preserve all existing API and optimized behavior | Add presentation atoms/slots only through backward-compatible integration |
| Theme / Design Tokens | Keep canonical package and resolution ownership | Add missing tokens only after a separately approved compatibility design |
| Visual Treatment | Keep treatment ownership, validation, rendering and persistence | Map more element kinds and treatment recipes through existing contracts |
| Application runtime / shells | Keep existing host/runtime responsibilities | Consume elements without replacing shell or engine logic |

A proposed element must not silently take over responsibilities currently owned by an engine. For example, a generic TableToolbar atom may render controls, but it must not become a second search/sort/pagination state manager alongside DataTable or List View.

## 9. DataTable regression protection

Before any future source change touching DataTable or its consumers, the implementation plan must include:

- Capture of the existing public API and current source behavior.
- Existing DataTable test suite and relevant List View integration tests.
- Search input regression coverage (including the prior character-deletion issue).
- Controlled/uncontrolled state compatibility.
- Client/server mode behavior.
- Sorting, filtering, pagination and selection.
- Column visibility/order/sizing and grouping where currently supported.
- Row and toolbar action composition.
- Loading/error/empty states.
- Density, responsive behavior and treatment compatibility.
- No unauthorized virtualization dependency or behavioral change.

Acceptance requires existing behavior to remain available and tests to pass. If a test is absent for a protected behavior, add a regression test in a separately approved implementation increment before changing the relevant code.

## 10. Findings and recommended work order

### Audit findings

1. A meaningful shared element foundation exists; this is not a greenfield component library.
2. The complete a-la-carte catalogue is broader than the current public export surface.
3. Many catalogue bullets should be represented as variants, compositions, metadata capabilities, engine-owned behavior or treatment/interaction recipes rather than separate components.
4. Component metadata and a Studio-discoverable registry are not yet proven complete.
5. The current compliance matrix is a useful historical baseline but is not a complete current catalogue audit; it predates some files now present (for example Dialog and the current DataTable implementation).
6. The DataTable source has advanced capabilities beyond the earlier minimal required slice. The current implementation and current tests must be treated as the preservation baseline.
7. Existing engines must consume elements; they must not be rewritten to fit a new catalogue.

### Recommended next audit tasks (documentation only)

1. Produce an exact source-to-catalogue mapping for each named element and variant, including public export, implementation file, test evidence and owner.
2. Map all Navigation, List View, Form and Entity Workspace engine entry points and dependencies; record their existing contracts.
3. Reconcile DTS-177, DTS-179, DTS-181, DTS-182, DTS-183 and DTS-186 with current code and the attached catalogue.
4. Inspect the full DataTable test suite and record current protected behavior; compare it with List View integration.
5. Inspect treatment types/presets and interaction implementation to map section 34 and sections 26–27 accurately.
6. Define which entries are public atomic elements, compound elements, engine-owned features, builder-only tools, treatments, interaction presets, or Blocks & Sections.
7. Produce a prioritized gap list with exact candidate files and compatibility/test impact. Do not edit those source files.

## 11. Change classification for later owner review

No source changes are proposed or authorized in this audit. The likely future work categories are:

- **Metadata/registry:** only if the existing canonical mechanism cannot represent required catalog fields.
- **Missing public elements:** add through `@eaos/ui` with typed contracts and tests, reusing existing foundations.
- **Existing element extensions:** backward-compatible variants/props only where a real gap is confirmed.
- **Treatment/interaction mappings:** use existing engines and registries; do not create parallel engines.
- **Engine adapters:** only minimal, backward-compatible consumption changes, with engine behavior unchanged.
- **Accessibility/state gaps:** prioritize measurable conformance and regression evidence; do not claim WCAG compliance without verification.
- **Builder-only capabilities:** keep separate from published website runtime elements and existing application engines.

Every implementation item must have a separate approval before source changes. No branch creation is proposed.

## 12. Explicit non-goals and prohibitions

This audit does not authorize:
- Replacing or redesigning Navigation, List View, Form, Entity Workspace or other existing engines.
- Replacing, simplifying or regressing Shared DataTable.
- Replacing the design-token, theme or Visual Treatment engines.
- Introducing a second component library, metadata registry or renderer.
- Changing EAOS Core, application runtime boundaries or backend architecture.
- Changing existing component APIs incompatibly.
- Adding dependencies, including a virtualization library, without evidence and approval.
- Implementing the Website Template Catalogue or website authoring features.
- Editing source code, tests, configuration, dependencies or migrations.

## 13. Audit conclusion

**Conclusion: Foundation present; full catalogue coverage not yet proven; targeted documentation reconciliation required.**

The next safe step is to finish the item-level mapping and engine/DataTable preservation evidence as documentation only. Once that report is complete, the owner can approve or reject each proposed gap independently. Existing finalized architecture, engines and optimized code remain unchanged.
