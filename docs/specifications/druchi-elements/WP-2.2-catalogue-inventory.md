# WP-2.2 — DruChi Elements catalogue inventory and reconciliation

**Status:** Source inventory completed; no component implementation or UI migration performed.  
**Branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Baseline HEAD inspected:** `d5aedc29311ac87f6493fcd597357fceac9a7f71`  
**Inventory sources:** `@eaos/ui` package manifest and root entry point, Studio Elements Library page, and existing compliance matrix.

## 1. Purpose and boundaries

This work package establishes the evidence-based inventory required before expanding the Elements Library. It reconciles:

1. Named visual component exports from the `@eaos/ui` root entry point.
2. Existing Studio catalogue cards.
3. Existing preview implementations and their fidelity to the package API.
4. Non-visual public exports and other package entry points.
5. Metadata needed to connect catalogue entries to the approved schema-driven Content Editor.

This is an inventory and reconciliation artifact. It does not implement components, move source files, change the Studio route, change the catalogue UI, alter shared engines, modify Admin Shell or Visual Treatment infrastructure, or implement backend/content-editor services.

The package manifest's root export (`.` → `src/index.ts`) and the named exports in that file are the authoritative evidence for root-level `@eaos/ui` component availability. A preview branch, local mock, internal source file, or component concept is not evidence of a public package export.

## 2. Root package export inventory

### 2.1 Visual component candidates

The following 30 component roots/families are named visual exports from `@eaos/ui`. Family members are listed in the export column but should not automatically become separate top-level cards.

| Stable catalogue ID | Display name | Exact public export(s) | Primary category | Inventory decision |
|---|---|---|---|---|
| `button` | Button | `Button` | Actions | Existing card; retain |
| `data-table` | Data Table | `DataTable` | Data display | Existing card; retain |
| `input` | Input | `Input` | Forms & inputs | Existing card; retain |
| `date-picker` | Date Picker | `DatePicker` | Forms & inputs | Add to catalogue inventory |
| `time-picker` | Time Picker | `TimePicker` | Forms & inputs | Add to catalogue inventory |
| `date-range-picker` | Date Range Picker | `DateRangePicker` | Forms & inputs | Add to catalogue inventory |
| `file-upload` | File Upload | `FileUpload` | Forms & inputs | Add; media-related control, not a media storage service |
| `textarea` | Textarea | `Textarea` | Forms & inputs | Add to catalogue inventory |
| `select` | Select | `Select` | Forms & inputs | Existing card; retain |
| `lookup` | Lookup | `Lookup` | Forms & inputs | Add; preserve canonical Lookup governance |
| `checkbox` | Checkbox | `Checkbox` | Forms & inputs | Existing card; retain |
| `radio-group` | Radio Group | `RadioGroup` | Forms & inputs | Add to catalogue inventory |
| `switch` | Switch | `Switch` | Forms & inputs | Existing card; retain |
| `slider` | Slider | `Slider` | Forms & inputs | Add to catalogue inventory |
| `label` | Label | `Label` | Forms & inputs | Add; supporting form primitive |
| `description` | Description | `Description` | Forms & inputs | Add; supporting form primitive |
| `error-message` | Error Message | `ErrorMessage` | Feedback & status | Add; supporting validation primitive |
| `required-indicator` | Required Indicator | `RequiredIndicator` | Forms & inputs | Add; supporting form primitive |
| `form-field` | Form Field | `FormField` | Forms & inputs | Add; composite field primitive |
| `form` | Form | `Form` | Forms & inputs | Add; form composition primitive |
| `field-group` | Field Group | `FieldGroup` | Forms & inputs | Add; form composition primitive |
| `field-array` | Field Array | `FieldArray` | Forms & inputs | Add; repeatable field composition primitive |
| `form-section` | Form Section | `FormSection` | Forms & inputs | Add; form composition primitive |
| `form-wizard` | Form Wizard | `FormWizard` | Forms & inputs | Add; multi-step form composition primitive |
| `dialog` | Dialog | `Dialog` | Overlays & menus | Existing card; retain and recategorize |
| `alert-dialog` | Alert Dialog | `AlertDialog` | Overlays & menus | Add as a distinct public component |
| `tooltip` | Tooltip | `Tooltip` | Overlays & menus | Existing card; retain and recategorize |
| `dropdown-menu` | Dropdown Menu | `DropdownMenu`, `DropdownMenuItem` | Overlays & menus | Existing card; retain and recategorize |
| `tabs` | Tabs | `Tabs`, `TabsList`, `TabsTrigger`, `TabsContent` | Navigation | Existing card; retain |
| `accordion` | Accordion | `Accordion`, `AccordionItem`, `AccordionTrigger`, `AccordionContent` | Layout & surfaces | Existing card; retain |

**Important:** Export presence is verified, but it is not a blanket production-readiness, accessibility-conformance, theme-compliance, or preview-fidelity certification. The existing compliance matrix records partial assessments and unverified areas. Keep component readiness separate from preview fidelity and from design-system compliance.

### 2.2 Root exports that are not component cards

| Export(s) | Classification | Catalogue treatment |
|---|---|---|
| `ThemeProvider` | Runtime/theme provider | Supporting runtime infrastructure; not a visual component card |
| `useTheme` | React hook | Exclude from visual component count |
| `useFormState` | React hook | Exclude from visual component count |
| `ELEMENT_ADAPTERS`, `getElementAdapter` | Adapter registry/accessor | Exclude from visual component count; do not expand adapter scope in this work package |
| `DRUCHI_ELEMENTS_PACKAGE` | Package metadata constant | Exclude |
| `BUTTON_COMPATIBILITY`, `DATA_TABLE_COMPATIBILITY`, `FORMS_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS` | Compatibility/token metadata constants | Exclude |

The root entry point also exports type-only contracts. These are not visual elements and must not inflate the catalogue count:

- Adapter: `ElementAdapterDefinition`.
- Component props/value types: `ButtonProps`, `InputProps`, `InputType`, `DatePickerProps`, `TimePickerProps`, `DateRangePickerProps`, `DateRangeValue`, `FileUploadMultipleProps`, `FileUploadProps`, `FileUploadSingleProps`, `FileUploadValue`, `TextareaProps`, `SelectProps`, `LookupOption`, `LookupProps`, `CheckboxProps`, `RadioGroupProps`, `RadioOption`, `SwitchProps`, `SliderProps`, `LabelProps`, `DescriptionProps`, `ErrorMessageContent`, `ErrorMessageProps`, `RequiredIndicatorProps`, `FormFieldControlProps`, `FormFieldProps`, `FormProps`, `FieldGroupProps`, `FieldArrayApi`, `FieldArrayProps`, `FormSectionProps`, `FormWizardApi`, `FormWizardProps`, `FormWizardStatus`, `FormWizardStep`, `ThemeContextValue`.
- Data table contracts: `DataTableAlign`, `DataTableCellContext`, `DataTableColumn`, `DataTableError`, `DataTableFilterOption`, `DataTableFilterVariant`, `DataTableFooterContext`, `DataTableHeaderContext`, `DataTableMode`, `DataTablePaginationState`, `DataTableProps`, `DataTableRowSelectionState`, `DataTableSort`, `DataTableSortingState`.
- Form validation/state contracts: `AsyncValidationResult`, `FieldIssue`, `FieldPath`, `FieldState`, `FieldValidationResult`, `FormState`, `ValidateForm`, `ServerFieldIssues`, `SyncValidateField`, `ValidateField`, `ValidationContext`, `ValidationMode`, `ValidationResult`, `FieldBinding`, `UseFormStateOptions`, `UseFormStateResult`.
- Primitive prop contracts: `DialogProps`, `AlertDialogProps`, `TooltipProps`, `DropdownMenuProps`, `DropdownMenuItemProps`, `TabsProps`, `TabsListProps`, `TabsTriggerProps`, `TabsContentProps`, `AccordionProps`, `AccordionItemProps`.

A future automated inventory may parse the package entry point, but it must preserve the distinction between value exports, type-only exports, hooks, providers, constants and rendered components.

## 3. Existing 18-card catalogue reconciliation

| Existing card | Root export evidence | Decision |
|---|---|---|
| Button | `Button` | Retain |
| Button Group | None | Planned concept only; do not imply a public component |
| Split Button | None | Planned concept only; do not imply a public component |
| Card | None | Not a root component export; treat as a pattern candidate unless a separately approved public component is introduced |
| Dialog | `Dialog` | Retain; category is Overlays & menus |
| Accordion | `Accordion` family | Retain |
| Tabs | `Tabs` family | Retain |
| Dropdown Menu | `DropdownMenu` family | Retain; category is Overlays & menus |
| Breadcrumb | None | Planned concept only; not a verified root export |
| Input | `Input` | Retain |
| Select | `Select` | Retain |
| Checkbox | `Checkbox` | Retain |
| Switch | `Switch` | Retain |
| Data Table | `DataTable` | Retain |
| Stat Card | None | Pattern candidate, not a verified primitive export |
| Alert | No standalone `Alert` export | Do not conflate with `AlertDialog`; concept remains planned |
| Tooltip | `Tooltip` | Retain; category is Overlays & menus |
| Progress | None | Planned concept only; not a verified root export |

Reconciliation result: 11 of the existing 18 cards have matching root visual component exports. Seven cards are concepts/pattern candidates without a matching root component export. The existing catalogue's seven-category taxonomy must be aligned with the eight-category taxonomy in WP-2.1; in particular, Dialog, Dropdown Menu and Tooltip belong in Overlays & menus.

## 4. Preview implementation audit

The current page contains ten explicit preview switch branches:

| Existing card ID | Preview implementation found | Fidelity assessment |
|---|---|---|
| `button` | Uses imported `@eaos/ui` Button variants | Package-backed preview; variant claims still require prop-contract verification |
| `dialog` | Locally authored static dialog markup and a local status toast | Illustrative mock; does not render exported `Dialog` |
| `tabs` | Locally authored buttons and state | Illustrative interaction; does not render exported Tabs family |
| `accordion` | Locally authored disclosure markup | Illustrative interaction; does not render exported Accordion family |
| `checkbox` | Native HTML checkbox and local label | Native-control illustration; does not render exported Checkbox |
| `input` | Native HTML input | Native-control illustration; does not render exported Input |
| `select` | Native HTML select | Native-control illustration; does not render exported Select |
| `switch` | Native checkbox with changing label | Conceptual illustration; does not render exported Switch |
| `data-table` | Locally authored static HTML grid | Static illustration; does not render exported DataTable |
| `card` | Locally authored metric card | Pattern illustration; no matching root Card export |

All other cards use the generic “mapped / preview later” placeholder branch. A non-placeholder local interaction must not be labeled as a package-backed live preview unless it actually renders the corresponding `@eaos/ui` export. A future preview registry should record fidelity independently: interactive package-backed, static package-backed, illustrative mock, placeholder, or none.

## 5. Other package entry points — keep separate from root component catalogue

The package manifest exposes additional subpaths. These are public package surfaces, but they are not automatically root `@eaos/ui` element cards.

| Package subpath | Source entry | Inventory treatment |
|---|---|---|
| `@eaos/ui/navigation` | `src/navigation.tsx` | Exposes `NavigationMenu` plus navigation data/context types and helper functions. Existing governance/compliance inventory excludes Navigation from this Elements increment; retain that boundary pending separate authorization. |
| `@eaos/ui/pagination` | `src/data-table-pagination.tsx` | Exposes `PaginationBar` and pagination helpers/types. Treat as a supporting data-table/navigation capability, not a root export. |
| `@eaos/ui/layout` | `src/layout-templates.ts` | Admin layout template registry/configuration API, not an Elements Library component. |
| `@eaos/ui/runtime` | `src/runtime.ts` | Application runtime, Admin Shell, and user-settings APIs; outside this catalogue work package. |
| `@eaos/ui/treatment` | `src/treatment/index.ts` | Visual Treatment surface; Stage 6 owns treatment integration. Do not absorb into this catalogue increment. |
| `@eaos/ui/admin-experience` | `src/admin-experience/index.ts` | Separate Admin Experience API surface; not part of root component inventory. |
| `@eaos/ui/user-settings` | `src/user-settings/index.ts` | User-settings API surface; not part of root component inventory. |

Do not modify or reclassify Navigation, Admin Shell, Visual Treatment, runtime or tenant infrastructure under the authority of this inventory.

## 6. Content Editor metadata requirements

The approved schema-driven Content Editor requirement applies to Elements and to the higher-level Block, Section and Page composition contracts. Catalogue metadata is a reference/discovery layer; it must not duplicate executable schemas or pretend that ordinary React props are a content schema.

For every supported Element catalogue record, preserve optional references or capabilities for:

| Metadata | Purpose |
|---|---|
| `contentSchemaRef` | Stable reference to the governed content schema for this element/version |
| `contentSchemaVersion` | Exact schema version used to validate and edit content |
| `editableContentPaths` | Allowlisted content binding paths exposed to the form editor |
| `tenantEditable` | Explicit capability indicating whether tenant content editing is permitted |
| `contentEditorGroup` | Group/order metadata for generated form presentation |
| `mediaCapabilities` | Supported image/video reference types and declared constraints |
| `compositionCapabilities` | Permitted slots/children, accepted child types, cardinality and nested composition constraints |

The schema referenced by this metadata must define, as applicable, stable field IDs and binding paths, labels/help/placeholders, control types, validation constraints, defaults, visibility rules, localization, media restrictions, ownership/read-only state, and accessible error associations.

The same versioned content contract must be used by the tenant Content Editor, Studio preview and published runtime. Content schema references must pin to the exact compatible version. Tenant editing is limited to explicitly permitted content/configuration paths; structural design fields remain protected and enforced server-side.

The catalogue inventory does not create or persist these schemas, build the form renderer, implement media storage, or alter publication/runtime services. Those require their own authorized work packages and must preserve the approved revision, immutable-version, authorization and publication-reservation protocols.

### Higher-level catalogue families

The Elements Library inventory is not authorization to flatten all authoring concepts into generic component cards. Keep the approved authoring hierarchy distinct:

`Elements → Blocks → Sections → Page Templates → Website Templates → Visual Builder → Tenant Content Editor`

The website composition hierarchy remains:

`Website → Page → Section instance → Block instance (including permitted nested Blocks) → Element instance`

Blocks, Sections, Page Templates and Website Templates require their own catalogue metadata and versioned composition/content contracts. Element component props are not a substitute for those contracts.

## 7. Implementation implications for the next increment

Before changing the catalogue UI, the implementation should:

1. Establish one canonical typed inventory with stable IDs and exact `exportName` references.
2. Represent compound public families (Tabs, Accordion, Dropdown Menu) as one top-level catalogue item with family exports recorded.
3. Distinguish root public components from patterns, planned concepts, hooks, providers, helpers and subpath-only APIs.
4. Separate component implementation readiness, design-system compliance, content-schema readiness and preview fidelity.
5. Replace literal category counts and status totals with values derived from the canonical inventory.
6. Use a separate preview registry; previews must import the actual public package export when claiming package-backed fidelity.
7. Include schema reference/capability metadata without embedding executable schemas in cards.
8. Preserve current route, appearance inheritance, Admin Shell and all explicit scope exclusions.

No new component implementation is authorized by this inventory. Any missing public component, adapter behavior, treatment integration, backend schema, runtime resolver, or tenant API requires a separate decision/work package.

## 8. Acceptance checklist

- [x] Verified the active branch and baseline HEAD before inspection.
- [x] Inspected the `@eaos/ui` root entry point and package export map.
- [x] Enumerated root visual component exports separately from hooks, providers, constants and types.
- [x] Reconciled all 18 existing cards against exact root export evidence.
- [x] Audited every explicit preview branch and identified package-backed versus illustrative implementations.
- [x] Recorded public subpath surfaces without folding unrelated shell/runtime/treatment APIs into the root catalogue.
- [x] Preserved schema-driven Content Editor metadata requirements for all authoring levels.
- [x] Kept component implementation, backend, engine, Admin Shell, Visual Treatment and tenant work outside scope.
- [ ] Catalogue UI/data migration and preview registry implementation — separate follow-on authorization.
- [ ] Component-by-component interactive preview and readiness verification — separate follow-on implementation.
- [ ] Content schema registry and tenant Content Editor implementation — separate work packages.

## 9. Source references inspected

- `src/shared/frontend/ui/package.json`
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/src/navigation.tsx`
- `src/shared/frontend/ui/src/data-table-pagination.tsx`
- `src/shared/frontend/ui/src/layout-templates.ts`
- `src/shared/frontend/ui/src/runtime.ts`
- `src/clients/web/druchi-studio/src/elements/DruChiElementsLibrary.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `docs/specifications/druchi-elements/WP-2.1-catalogue-architecture.md`
