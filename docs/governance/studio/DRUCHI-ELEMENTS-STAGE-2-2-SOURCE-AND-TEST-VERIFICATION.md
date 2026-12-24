# DruChi Elements — Stage 2.2 Existing Source and Test Verification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-2  
**Version:** 1.0  
**Status:** Source inspection completed for the reviewed candidate groups; no implementation authorization implied  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `bf0da957a558e30616436d40a086139cc24ffaab`  
**Scope:** Source and test inventory; documentation-only

## 1. Purpose

Stage 2.2 verifies the current implementation for selected DruChi Elements catalogue candidates. It answers:

1. Does an implementation already exist?
2. Is it publicly exported from `@eaos/ui`?
3. What behavior and composition contract does it expose?
4. What test evidence exists?
5. Should the catalogue reuse it, extend it, compose it, or keep it outside the public element surface?

This is source inspection only. No tests, builds, browser checks, accessibility scanners or performance benchmarks were run during this increment. A test file being present is not evidence that it currently passes.

## 2. Confirmed source inventory

The current `src/shared/frontend/ui/src/index.ts` is the authoritative public root export list inspected for this increment.

### 2.1 Public exports confirmed

- Actions: `Button`.
- Data: `DataTable` and its public types.
- Text entry: `Input`, `Textarea`.
- Selection: `Select`, `Lookup`, `Checkbox`, `RadioGroup`, `Switch`.
- Range: `Slider`.
- Date/time: `DatePicker`, `DateRangePicker`, `TimePicker`.
- Media input: `FileUpload`.
- Form composition: `Form`, `FormField`, `FieldGroup`, `FieldArray`, `FormSection`, `FormWizard`.
- Field feedback/support: `Label`, `Description`, `ErrorMessage`, `RequiredIndicator`.
- Context/hooks: `ThemeProvider`, `useTheme`, `useFormState`.

The full mapping and source paths are recorded in Stage 2.1. This section adds details and gaps discovered by reading source files.

### 2.2 Implemented source but not exported from the public root

| Source | Observed export | Current public status | Decision |
|---|---|---|---|
| `src/shared/frontend/ui/src/dialog.tsx` | `Dialog`, `DialogProps` | Not exported by `src/index.ts` | Keep internal until the dialog contract, accessibility behavior and consumer need are verified. Do not add a root export solely because a file exists. |
| `src/shared/frontend/ui/src/navigation.tsx` | Navigation metadata/helpers and `NavigationMenu` | Not exported by `src/index.ts` | Treat as existing navigation implementation/engine integration. Do not expose or redesign as part of a generic catalogue batch without owner and engine review. |
| `src/shared/frontend/ui/src/foundation/popover.tsx` | Internal Popover adapter | Not public | Keep internal. |
| `src/shared/frontend/ui/src/foundation/command.tsx` | Internal Command adapter | Not public | Keep internal. |

This distinction is important: a source file with exported symbols is not automatically part of the stable `@eaos/ui` public contract.

## 3. Component-by-component findings

### 3.1 Button and action patterns

**Source:** `src/shared/frontend/ui/src/button.tsx`

Confirmed API/behavior from source:
- Native `button` semantics and native button attributes.
- Variants: default, secondary, outline, ghost, success, danger, info.
- Sizes: sm, md, lg.
- Semantic action mapping: save, save-and-close, save-and-new, close, cancel, delete, add, edit, secondary.
- Loading prop.
- Existing Visual Treatment integration and applied admin treatment support.
- Existing accessible-name handling for icon-only content is present in the implementation.

**Existing tests:** `ButtonPreview.test.tsx`, `button-semantic.test.tsx`, and shared boundary tests are present in the repository inventory. `ButtonPreview.test.tsx` covers public variants/sizes, disabled behavior, click behavior, keyboard focus and separate admin/CMS theme roots.

**Decision:** **Reuse existing Button.** Section 34 entries such as pill ghost, icon-leading micro-button, shimmer/beam, magnetic CTA and gradient treatment must first be represented as compatible Button props/compositions and existing treatment/interaction recipes. No separate Button implementation is justified by the catalogue name alone.

**Potential follow-up verification:** confirm exact public behavior for icon-only labels, loading/disabled interaction, treatment fallback and reduced-motion behavior in the current test suite. Do not change existing action color mappings or button semantics without separate review.

### 3.2 Input and text-entry patterns

**Source:** `src/shared/frontend/ui/src/input.tsx`

Confirmed API/behavior:
- Native input element.
- Types: text, email, password, number, tel, url, search.
- String value contract, including for `type="number"`; numeric conversion is not performed by the control.
- Controlled value and `onValueChange`.
- Existing `FieldBinding` integration.
- Invalid, described-by, pending and success presentation inputs.
- Existing Visual Treatment integration.
- Read-only is passed through via native input props and marked in the rendered data attribute.

**Decision:** **Reuse existing Input.** Floating-label, leading/trailing adornment, copyable field, masked/OTP/PIN and specialized currency/percentage controls are not automatically new components. First determine whether a small additive Input API or a composed field is appropriate. Specialized parsing/formatting and validation remain outside the primitive unless explicitly part of a generic control contract.

**Regression constraints:** preserve string value semantics, FieldBinding behavior, existing form hydration behavior and controlled/uncontrolled expectations. Do not create a second form-state mechanism.

### 3.3 Slider

**Source:** `src/shared/frontend/ui/src/slider.tsx`

Confirmed API/behavior:
- Native range input.
- Required label, value, min, max, step and onValueChange.
- Displays a numeric output with one decimal place.
- Uses `useId` for a generated accessible input ID when an ID is not supplied.
- No treatment props or variant/size contract is visible in the inspected source.

**Decision:** **Extend existing Slider only if approved use cases require it.** The Section 34 custom slider with value tooltip should first be considered as a composition of the existing Slider, an output and an existing overlay/tooltip capability. Do not add a second slider or a separate value-scale engine.

**Candidate verification:** confirm behavior for integer precision, invalid/out-of-range values, keyboard operation, disabled state and theme/treatment expectations. These are inspection questions, not asserted defects.

### 3.4 Dialog and overlay foundations

**Source:** `src/shared/frontend/ui/src/dialog.tsx`

Confirmed:
- A shared Dialog component exists in source but is not root-exported.
- Uses a portal to `document.body`.
- Exposes open, title, onClose and children.
- Handles Escape and backdrop click.
- Captures the previously active element and restores focus on cleanup.
- Attempts to copy theme tokens from an existing admin shell or DataTable source node.
- The inspected implementation does not show a full focus-trap implementation. It places focus on the first matching enabled input/select/textarea/button when opened.

**Decision:** **Keep as internal pending overlay accessibility verification.** Do not expose it as a complete generic Dialog contract or claim WCAG modal-dialog conformance from the existence of Escape and focus restoration alone. Verify focus containment, no-focusable-child behavior, accessible title/description semantics, nested overlays, scroll locking, mobile behavior and screen-reader behavior before public export.

**Related foundation:** Popover and Command adapters are intentionally internal and are used by canonical Lookup. Do not export these internals as a competing public Combobox/Popover/Command family.

### 3.5 Navigation implementation

**Source:** `src/shared/frontend/ui/src/navigation.tsx`

Confirmed:
- Navigation metadata types include ID, label, path, description, icon/iconName, badge, tooltip, ordering, visibility, permission, entitlement, disabled, external, active, match and child items.
- Navigation groups and access contracts exist.
- Helpers for active-state calculation and access filtering exist.
- `NavigationMenu` implementation exists.
- The module is not exported from the `@eaos/ui` root entry inspected.

**Decision:** **Engine-owned / existing implementation.** Navigation menu and routing behavior are not a new generic element implementation task. The catalogue may describe the visual navigation elements supported by the current navigation contract, but no second navigation state, access-filtering or route-resolution implementation is authorized.

### 3.6 Lookup, Select and canonical combobox behavior

**Sources:** `lookup.tsx`, `select.tsx`, internal `foundation/popover.tsx` and `foundation/command.tsx`.

Confirmed:
- `Lookup` is the sole public Lookup component.
- Lookup composes internal Popover and Command adapters.
- Architecture tests assert that `Combobox`, `Command`, `CommandInput`, `Popover`, `LookupField` and `SearchInput` are not exported as separate public controls.
- The FormView engine uses the canonical `Lookup` rather than a duplicate LookupField.
- Radix Popover and cmdk dependencies are isolated within `@eaos/ui`, not duplicated in the application or Studio clients.

**Decision:** **Reuse canonical Lookup; preserve its single-source architecture.** Catalogue entries named Autocomplete, Combobox and Searchable Select must map to Lookup only where the existing API semantics fit. Do not create another combobox implementation or expose the internal adapters.

**Tests present:** `lookup-architecture.test.ts` and `lookup.test.tsx`.

### 3.7 Form and date/time controls

**Public sources:** `form.tsx`, `form-field.tsx`, `field-group.tsx`, `field-array.tsx`, `form-section.tsx`, `form-wizard.tsx`, `date-picker.tsx`, `date-range-picker.tsx`, `time-picker.tsx`, `form-state.ts`.

Confirmed:
- Form composition and field-state hooks are separate public exports.
- FormWizard exposes step/status contracts and uses the existing form state contract.
- Date, date range and time controls are already public.
- Form accessibility test source covers native control tab order, checkbox Space activation, date/time native input behavior, wizard focus and validation behavior, and error-region lifecycle.

**Decision:** **Reuse existing controls and composition.** Recurrence, timezone-aware scheduling, availability slot selection, calendar range and specialized input types remain candidate gaps only after their exact business-neutral contract is defined. Keep metadata-driven Form View and form hydration/validation orchestration in their existing owners.

### 3.8 File/media input

**Source:** `src/shared/frontend/ui/src/file-upload.tsx`

Confirmed:
- Single and multiple file modes are represented in the public type contract.
- Public export includes FileUpload and its associated types.

**Decision:** **Reuse FileUpload for file selection.** Image cropper, media gallery, video player, lightbox and media attribution are not established by this file. Verify existing media capability and ownership before proposing public media elements. Storage, upload authorization and tenant media policy remain outside the generic control.

### 3.9 DataTable

**Sources:** `data-table.tsx`, `data-table-types.ts`, `data-table-pagination.tsx`, `data-table-compatibility.ts`.

**Decision:** **Preserve current DataTable as canonical.** No changes are proposed in this stage. Continue the Stage 2.1 protection rules. Any table toolbar, filter chip, result count, density selector or column chooser integration must be tested against the current DataTable public contract and must not create a parallel state manager.

## 4. Test evidence inventory

The following test files were confirmed in the repository tree or fetched directly:

| Area | Test evidence | What it covers / limitation |
|---|---|---|
| Button | `ButtonPreview.test.tsx`, `button-semantic.test.tsx`, boundary tests | Preview variants/sizes, disabled/click, keyboard focus and theme-root behavior. Test presence is not a current pass result. |
| Forms | `forms-accessibility.test.tsx`, form control/presentation tests | Native control keyboard behavior, wizard focus, validation and error region lifecycle. |
| Lookup | `lookup.test.tsx`, `lookup-architecture.test.ts` | Canonical public export and internal foundation boundary; Lookup behavior tests also exist. |
| DataTable | `data-table.test.tsx`, `data-table-capabilities.test.tsx`, `data-table-compatibility.test.tsx`, `data-table-types.test.ts` | Existing table behavior, types and compatibility coverage. No execution performed in this increment. |
| Navigation | `src/clients/web/application/src/engines/navigation-engine.test.tsx` | Navigation engine test suite exists. Full implementation-to-test mapping is not completed here. |
| List View | `src/clients/web/application/src/engines/list-view.test.tsx` and Studio management List View tests | List View tests exist. Full dependency graph is not completed here. |
| Entity Workspace | `src/shared/frontend/entity-workspace/src/` test files | Workspace lifecycle/presentation tests exist; not rerun. |
| Visual Treatment | `src/shared/frontend/ui/src/treatment/` and Studio treatment tests | Existing subsystem and test files exist; no treatment behavior changed. |

## 5. Candidate disposition after source verification

| Candidate | Decision | Reason |
|---|---|---|
| New Button component | Reject | Existing Button is public and already has variants, sizes, semantic actions, loading and treatment integration. |
| Button visual variants | Reuse/extend | Treat as compatible variants, compositions or treatments. |
| New Input component for floating label | Reject | Existing Input is public and supports native input types, bindings, state presentation and treatment. |
| Slider with tooltip | Compose/extend existing | Existing native Slider is public; verify tooltip composition and value contract. |
| New Combobox/Autocomplete | Reject | Canonical Lookup architecture explicitly prohibits competing public controls. |
| New Popover/Command exports | Reject | Existing foundation adapters are internal by design. |
| Public Dialog export | Defer | Source exists but accessibility and consumer contract require verification. |
| New Navigation Engine | Reject | Existing navigation implementation and engine tests exist; engine responsibility is protected. |
| Generic form engine | Reject | Existing Form/FormWizard/useFormState and Form View ownership must be preserved. |
| New DataTable engine | Reject | Existing DataTable is canonical and protected. |
| Media gallery/video/image family | Verify before proposing | FileUpload does not establish the full media presentation family; inspect existing media capability first. |
| Badge/Alert/Toast/Progress/Skeleton family | Verify before proposing | Not established in the inspected root export list; check for internal/application equivalents before adding. |
| Cards/surfaces | Verify before proposing | Treatment Surface exists; do not mistake visual treatment for a complete Card API. |
| Icons | Verify before proposing | No complete icon family was confirmed in the inspected root export list. |
| Charts | Verify before proposing | No chart family confirmed; dependency and accessibility assessment required. |

## 6. Risks and unresolved verification

1. **Public export versus source existence:** Dialog and Navigation source files exist but are not public root exports. Their presence must not be represented as stable public element availability.
2. **Overlay accessibility:** Dialog focus behavior needs a complete modal accessibility review before public exposure.
3. **Catalogue overreach:** Many Section 34 entries are treatment/preset/composition recipes, not independent elements.
4. **Canonical Lookup:** No duplicate Lookup/Combobox implementation or public foundation adapter should be introduced.
5. **DataTable regressions:** No table simplification, replacement or state duplication is permitted.
6. **Engine ownership:** Navigation, List View, Form View and Entity Workspace responsibilities remain unchanged.
7. **Test status:** No test or build was run for this documentation increment. No passing status is asserted.
8. **Coverage completeness:** This is a targeted source verification, not yet a line-by-line audit of all 1,849 catalogue lines.

## 7. Recommended first implementation batch — not yet authorized

Based on the inspected source, the safest first code batch is not a batch of new controls. It should be a **catalogue metadata/public-export alignment batch**:

- Map already-public exports to stable catalogue IDs.
- Record each item’s exact public export identifier and package path as a trusted allowlisted reference.
- Mark internal source-only implementations such as Dialog and Navigation as internal/not-catalogue-public until separately approved.
- Map visual variants to existing props/treatment/preset identifiers.
- Do not change public component props, implementation, engine behavior or DataTable.
- Add/adjust metadata validation only if the current mechanism demonstrably lacks a required contract field; extend the existing DTS-177 mechanism rather than create another registry.

Before this batch is authorized, inspect the current Studio catalogue metadata implementation and its tests to establish the exact persistence/validation path and confirm that the change is documentation/metadata-only.

## 8. Next increment

**Stage 2.3 — Studio Catalogue Metadata and Export Binding Verification**

Inspect the current catalogue implementation, metadata types, persistence and validation. Produce:
- exact metadata source paths and ownership;
- current catalogue item identity and export resolution behavior;
- existing validation and tests;
- mismatch list between the public `@eaos/ui` exports and Studio catalogue;
- minimal additive metadata corrections, if any.

No component implementation should start until this mapping is complete and reviewed.

## 9. Change record

Documentation only. No source code, public exports, tests, engine implementation, tokens, treatments, dependencies, configuration, migrations or runtime behavior were changed. No tests or builds were executed.
