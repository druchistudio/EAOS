/**
 * Stage 2 Increment 1 inventory. Assessments are source inspection only.
 * This module does not change component behavior.
 */
export const COMPLIANCE_STATUSES = [
  "Compliant",
  "Partial",
  "Non-compliant",
  "Not Applicable",
  "Not Verified"
] as const;

export type ComplianceStatus = (typeof COMPLIANCE_STATUSES)[number];

export interface ComplianceRow {
  readonly id: string;
  readonly element: string;
  readonly entryPoint: "@eaos/ui";
  readonly source: string;
  readonly semanticColors: string;
  readonly typography: string;
  readonly density: string;
  readonly radius: string;
  readonly elevation: string;
  readonly motion: string;
  readonly states: string;
  readonly accessibility: string;
  readonly evidence: string;
  readonly status: ComplianceStatus;
  readonly gaps: string;
}

/** Value exports from `@eaos/ui` that are not rendered elements. */
export const NON_ELEMENT_VALUE_EXPORTS = [
  "BUTTON_COMPATIBILITY",
  "BUTTON_TOKEN_REQUIREMENTS",
  "DATA_TABLE_COMPATIBILITY",
  "DRUCHI_ELEMENTS_PACKAGE",
  "ELEMENT_ADAPTERS",
  "FORMS_COMPATIBILITY"
] as const;

/**
 * Public package entry that is outside this matrix.
 * Stage 2 scope decision 3 leaves treatment integration to Stage 6.
 */
export const EXCLUDED_PACKAGE_EXPORTS = [
  {
    entry: "./treatment",
    reason: "Visual Treatment entry. Stage 6 owns treatment integration. Not a DruChi Element in this increment."
  }
] as const;

const entry = "@eaos/ui" as const;

const tailwindColor =
  "`textControlClass` uses `border-input`, `bg-background`, and `text-inherit`. The focus ring is `--color-focus` through `controlRingStyle`. It does not use `bg-primary` and it does not read profile semantic objects.";

const bodyType =
  "Text uses `input-text` through `--eaos-role-input-text-*`. Size falls back to `--eaos-font-body` when that role is not published. Placeholder text uses `placeholder-text` from the ThemeProvider rule. The component does not multiply the scale.";

const noDensity = "No density token. Spacing and control size are fixed Tailwind classes. Designer density remains Stage 6.";
const tailwindRadius =
  "Tailwind `rounded-md` from `textControlClass`. Profile radius tokens are not read. Primitive radii 6px, 12px, and 16px are unchanged.";
const noElevation = "No profile elevation token. A Tailwind `shadow-sm` is present only where noted in this cell.";
const transitionMotion =
  "`textControlClass` includes `transition-colors`. ThemeProvider's reduced-motion rule sets `transition:none` on descendant `button` elements only, so this control is outside that rule. No profile motion token. Motion authoring remains Stage 9.";

const formEvidence = "Source inspection. Studio tests: `form-controls.test.tsx`, `form-presentation.test.tsx`, `forms-accessibility.test.tsx`.";

export const complianceMatrix: readonly ComplianceRow[] = [
  {
    id: "Button",
    element: "Button",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/button.tsx",
    semanticColors: "Default uses `--color-primary` and `--color-primary-foreground`. Secondary uses `--color-secondary` and `--color-secondary-foreground`. Outline uses `--color-background` and border `--color-input`. Ghost rest fill is transparent and its text is inherited. Success uses `--color-success` and `--color-success-foreground`. Danger uses `--color-danger` and `--color-danger-foreground`. Hover uses the same semantic fill; success and danger mix that fill toward black. Focus ring uses `--color-focus`. No dictionary token exists for a general foreground, surface foreground, muted, or a separate hover color, so those were not added. The profile destructive button is not a public variant.",
    typography: "Text uses the `button-text` variables `--eaos-button-text-size`, weight, line height, letter spacing, transform, and style. An appearance also publishes the role font family. Size `sm`/`md`/`lg` changes min-height and padding only, not the role. Without an appearance, size follows the role `sm` step times `typographyScale`, weight 500, and line height 1.4.",
    density: "No density token. Heights are fixed `min-h-8`, `min-h-9`, and `min-h-10`.",
    radius: "Tailwind `rounded-md`. Profile radius tokens and `button.radius` are not read.",
    elevation: "Tailwind `shadow-sm` on default, secondary, outline, success, and danger. No profile elevation token.",
    motion: "`transition-colors` is present. ThemeProvider sets `transition:none` on descendant buttons when `prefers-reduced-motion: reduce`. No profile motion token. Motion authoring remains Stage 9.",
    states: "Supported: Default, Hover (CSS on the same semantic fill; success and danger mix that fill toward black), Active for success and danger, Focus (`focus-visible` ring and `--color-focus`), Disabled (native `disabled`, opacity, no pointer), Success variant, Danger variant. Not supported as separate states: Selected, Loading, Read-only, Error.",
    accessibility: "Renders a native `button`. Disabled blocks click in the boundary test. Enter and Space activate an enabled button in that test. Focus ring class and `--color-focus` are present. WCAG conformance was not evaluated. Browser verification was not run for this increment.",
    evidence: "Source inspection. Tests: `button-semantic.test.tsx`, `druchi-elements-boundary.test.tsx`, `ButtonPreview.test.tsx`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. No separate general hover token. Selected, Loading, Read-only, and Error are not separate states. Contrast of white on the danger fill is Not Verified."
  },
  {
    id: "Input",
    element: "Input",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/input.tsx",
    semanticColors: tailwindColor,
    typography: bodyType,
    density: noDensity,
    radius: tailwindRadius,
    elevation: "Tailwind `shadow-sm` from `textControlClass`. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus (`focus-visible` ring), Disabled (native), Error (`invalid` / `aria-invalid` outline). Pending sets `aria-busy` and is not a Loading state. Not supported: Hover, Active/Pressed, Selected, Loading, Read-only as its own presentation, Success.",
    accessibility: "Native input. `aria-invalid`, `aria-describedby`, and `aria-busy` are passed through. Focus ring uses `--color-focus`. WCAG conformance was not evaluated.",
    evidence: formEvidence,
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Selected, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "Textarea",
    element: "Textarea",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/textarea.tsx",
    semanticColors: tailwindColor,
    typography: bodyType,
    density: noDensity,
    radius: tailwindRadius,
    elevation: "Tailwind `shadow-sm` from `textControlClass`. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus, Disabled, Error (`invalid` / `aria-invalid`). Pending sets `aria-busy`. Not supported: Hover, Active/Pressed, Selected, Loading, Read-only as its own presentation, Success.",
    accessibility: "Native textarea. Same ARIA and focus-ring behavior as Input. WCAG conformance was not evaluated.",
    evidence: formEvidence,
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Selected, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "Select",
    element: "Select",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/select.tsx",
    semanticColors: tailwindColor,
    typography: bodyType,
    density: noDensity,
    radius: tailwindRadius,
    elevation: "Tailwind `shadow-sm` from `textControlClass`. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus, Disabled, Error (`invalid` / `aria-invalid`). Pending sets `aria-busy`. Native selected option is the control value, not a theme Selected state. Not supported: Hover, Active/Pressed, Loading, Read-only, Success.",
    accessibility: "Native select. Same ARIA and focus-ring behavior as Input. WCAG conformance was not evaluated.",
    evidence: formEvidence,
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "Lookup",
    element: "Lookup",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/lookup.tsx",
    semanticColors: "Trigger uses `textControlClass` and surface tokens. Popover/Command surfaces use `--color-surface`, `--color-foreground`, and `--color-muted-foreground`. Selected option tint mixes `--color-primary`.",
    typography: bodyType,
    density: noDensity,
    radius: "Trigger uses Tailwind `rounded-md`. Popover uses 6px radius aligned with `controlSurfaceStyle`. Profile radius tokens are not read.",
    elevation: "Trigger uses `shadow-sm`. Open panel uses a soft surface shadow. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus, Disabled, Read-only, Error (`invalid` / `aria-invalid`), Pending (`aria-busy`), Selected option highlight. Not supported: Hover as a theme state, Success.",
    accessibility: "Combobox trigger with integrated CommandInput search inside the open Popover. Keyboard selection via cmdk. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio tests: `lookup.test.tsx`. Architecture compliance: `lookup-architecture.test.ts`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Contrast and full WCAG evaluation are Not Verified."
  },
  {
    id: "Checkbox",
    element: "Checkbox",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/checkbox.tsx",
    semanticColors: "Uses `choiceControlClass`: `border-input`, `bg-background`, `text-primary`, `accent-primary`. Focus ring uses `--color-focus`.",
    typography: "The checkbox itself has no text role. Caller-supplied label text is outside this component.",
    density: noDensity,
    radius: "Tailwind `rounded` on a fixed `size-4` box. Profile radius tokens are not read.",
    elevation: "No shadow and no profile elevation token.",
    motion: "No transition class on the checkbox. Reduced-motion handling is not declared on this control.",
    states: "Supported: Default, Focus, Disabled, Selected (native checked), Error (`invalid` / `aria-invalid`). Pending sets `aria-busy`. Not supported: Hover, Active/Pressed, Loading, Read-only, Success.",
    accessibility: "Native checkbox. Invalid and described-by ARIA are set. WCAG conformance was not evaluated.",
    evidence: formEvidence,
    status: "Partial",
    gaps: "No typography role. No profile radius, density, or elevation. Hover, Active/Pressed, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "RadioGroup",
    element: "RadioGroup",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/radio.tsx",
    semanticColors: "Radios use `choiceControlClass` (`border-input`, `bg-background`, `text-primary`, `accent-primary`). Legend uses inherited color.",
    typography: "The legend uses `form-label-text`. Each option label uses `primary-content-text`. The radio glyph has no text role.",
    density: noDensity,
    radius: "Each radio uses `choiceControlClass` (`rounded` on a `size-4` box). Profile radius tokens are not read.",
    elevation: "No shadow and no profile elevation token.",
    motion: "No transition class on the radios.",
    states: "Supported: Default, Focus, Disabled (group or option), Selected (native checked radio), Error (`invalid` / `aria-invalid`). Pending sets `aria-busy` on the group. Not supported: Hover, Active/Pressed, Loading, Read-only, Success.",
    accessibility: "Native radio group with a legend. Per-option disabled is honored. WCAG conformance was not evaluated.",
    evidence: formEvidence,
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "Switch",
    element: "Switch",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/switch.tsx",
    semanticColors: "`switchControlClass` uses `border-input`, `bg-background`, and `checked:bg-primary`. Focus ring uses `--color-focus`.",
    typography: "No text and no typography role. Not applicable to the control glyph.",
    density: "Fixed `h-6 w-11`. No density token.",
    radius: "Tailwind `rounded-full`. Profile radius `full` is not read.",
    elevation: "No shadow and no profile elevation token.",
    motion: "`transition-colors` on the switch. No profile motion token.",
    states: "Supported: Default, Focus, Disabled, Selected (`role=switch`, `aria-checked`), Error (`invalid` / `aria-invalid`). Pending sets `aria-busy`. Not supported: Hover, Active/Pressed, Loading, Read-only, Success.",
    accessibility: "Native checkbox with `role=switch` and `aria-checked`. `form-controls.test.tsx` toggles it with click and Space. WCAG conformance was not evaluated. Browser verification was not run for this increment.",
    evidence: "Source inspection. Studio test: `form-controls.test.tsx`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "Slider",
    element: "Slider",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/slider.tsx",
    semanticColors: "The range uses the inherited foreground. No separate track token is published.",
    typography: "The label and current value use inherited text. The control does not introduce a type scale.",
    density: "The range is full width of its container. No density token.",
    radius: "Native range. Profile radius is not read.",
    elevation: "No shadow and no profile elevation token.",
    motion: "No transition class.",
    states: "Supported: Default, Focus, Disabled is not set by the component, and the current value is exposed with aria-valuenow. Not supported: Hover, Active/Pressed, Loading, Read-only, Error, Success.",
    accessibility: "Native range named by its label, with aria-valuemin, aria-valuemax, aria-valuenow, and aria-valuetext. Arrow keys are the native slider keys. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio settings use it in admin-layout.test.tsx.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Disabled, Hover, Error, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "DatePicker",
    element: "DatePicker",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/date-picker.tsx",
    semanticColors: tailwindColor,
    typography: bodyType,
    density: noDensity,
    radius: tailwindRadius,
    elevation: "Tailwind `shadow-sm` from `textControlClass`. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus, Disabled, Error (`invalid` / `aria-invalid`). Pending sets `aria-busy`. Not supported: Hover, Active/Pressed, Selected, Loading, Read-only, Success.",
    accessibility: "Native date input. Invalid, described-by, and busy ARIA are set. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `date-time-controls.test.tsx`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Selected, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "TimePicker",
    element: "TimePicker",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/time-picker.tsx",
    semanticColors: tailwindColor,
    typography: bodyType,
    density: noDensity,
    radius: tailwindRadius,
    elevation: "Tailwind `shadow-sm` from `textControlClass`. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus, Disabled, Error (`invalid` / `aria-invalid`). Pending sets `aria-busy`. Not supported: Hover, Active/Pressed, Selected, Loading, Read-only, Success.",
    accessibility: "Native time input. Invalid, described-by, and busy ARIA are set. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `date-time-controls.test.tsx`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Selected, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "DateRangePicker",
    element: "DateRangePicker",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/date-range-picker.tsx",
    semanticColors: "Start and end inputs use the shared text-control classes. Labels use `Label`. A reversed range marks the group invalid.",
    typography: "Start and end inputs use `input-text`. Their labels use `form-label-text`. Placeholder text uses `placeholder-text`.",
    density: noDensity,
    radius: tailwindRadius,
    elevation: "Tailwind `shadow-sm` on the inputs. No profile elevation token.",
    motion: transitionMotion,
    states: "Supported: Default, Focus, Disabled, Error (prop, reversed range, or `aria-invalid`). Pending sets `aria-busy`. Not supported: Hover, Active/Pressed, Selected, Loading, Read-only, Success.",
    accessibility: "Two labeled native date inputs. Invalid and described-by are shared. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `date-time-controls.test.tsx`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Selected, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "FileUpload",
    element: "FileUpload",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/file-upload.tsx",
    semanticColors: "Trigger uses `border-input` and `bg-background`. Text color is inherited.",
    typography: "The file input uses `input-text`. The selection status uses `helper-text`. Remove and Clear use `button-text`.",
    density: "Trigger uses fixed `min-h-8`. No density token.",
    radius: "Tailwind `rounded-md` on the trigger. Profile radius tokens are not read.",
    elevation: "The file input uses `textControlClass`, which includes `shadow-sm`. The trigger buttons have no shadow. No profile elevation token is read.",
    motion: "The file input uses `textControlClass`, which includes `transition-colors`. The trigger buttons have no transition class. The ThemeProvider reduced-motion rule covers descendant buttons, including these triggers, and does not cover the file input. No profile motion token.",
    states: "Supported: Default, Focus, Disabled, Error (`invalid` / `aria-invalid`). Pending sets `aria-busy` and does not upload. Not supported: Hover, Active/Pressed, Selected, Loading, Read-only, Success.",
    accessibility: "Native file input. Removal buttons are present. `aria-required`, `aria-invalid`, `aria-describedby`, and a polite status region are set. Keyboard removal is covered by `file-upload.test.tsx`. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `file-upload.test.tsx`.",
    status: "Partial",
    gaps: "No profile radius, density, or elevation. Hover, Active/Pressed, Selected, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "Label",
    element: "Label",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/label.tsx",
    semanticColors: "Color is `text-inherit`. No semantic color token is read.",
    typography: "Text uses `form-label-text` through `--eaos-role-form-label-text-*`. Size falls back to `--eaos-font-body` when that role is not published.",
    density: "Not applicable. A label does not have a density size.",
    radius: "Not applicable. A label does not have a radius.",
    elevation: "Not applicable. A label does not have elevation.",
    motion: "Not applicable. A label does not animate.",
    states: "Supported: Default, Disabled (presentation only: opacity and cursor). `required` shows `RequiredIndicator`. Not supported: Hover, Active/Pressed, Focus, Selected, Loading, Read-only, Error, Success. The associated control owns native disabled and required.",
    accessibility: "Native `label`. `htmlFor` is the caller's responsibility and is covered when tests pass it. Required text is exposed by `RequiredIndicator`. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-presentation.test.tsx`.",
    status: "Partial",
    gaps: "Disabled is presentation only. Contrast is Not Verified."
  },
  {
    id: "Description",
    element: "Description",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/description.tsx",
    semanticColors: "Color is inherited. No semantic color token is read.",
    typography: "Text uses `helper-text` through `--eaos-role-helper-text-*`. Size falls back to `--eaos-font-body` when that role is not published.",
    density: "Not applicable. Description is text, not a sized control.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Not applicable. Description has no interactive state. Callers point at its id with `aria-describedby`.",
    accessibility: "Renders a paragraph with an id. It is not named by itself. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-presentation.test.tsx`.",
    status: "Partial",
    gaps: "Contrast is Not Verified."
  },
  {
    id: "ErrorMessage",
    element: "ErrorMessage",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/error-message.tsx",
    semanticColors: "Color is inherited. No error semantic color token is read.",
    typography: "Validation text uses `helper-text`. The role dictionary has no separate error role, so this is the canonical fallback.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Supported: Error (renders the supplied messages). Not supported: Default as an empty success path, Hover, Active/Pressed, Focus, Selected, Disabled, Loading, Read-only, Success.",
    accessibility: "`aria-live=polite` and `aria-atomic=true`. An outline class is present. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-presentation.test.tsx`.",
    status: "Partial",
    gaps: "No error color token. The role dictionary has no error role, so validation uses `helper-text`. Success is not supported. Contrast is Not Verified."
  },
  {
    id: "RequiredIndicator",
    element: "RequiredIndicator",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/required-indicator.tsx",
    semanticColors: "No color token. The required word is not communicated by color alone.",
    typography: "No typography role. The visible mark is `*` and the word is visually hidden.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Not applicable. The indicator has no interactive state.",
    accessibility: "The asterisk is `aria-hidden`. The word required is in an `sr-only` span. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Used by `label.tsx`. Studio test: `form-presentation.test.tsx`.",
    status: "Partial",
    gaps: "No typography role. Contrast of the visible asterisk is Not Verified."
  },
  {
    id: "FormField",
    element: "FormField",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/form-field.tsx",
    semanticColors: "No color of its own. It composes Label, Description, ErrorMessage, and the caller control.",
    typography: "No role of its own. Child Label uses `form-label-text`, Description uses `helper-text`, and ErrorMessage uses `helper-text`.",
    density: "Not applicable to the layout wrapper.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Supported: Disabled and Error are passed to the control slot (`aria-invalid`, `aria-describedby`, `aria-required`). Not supported on the wrapper: Hover, Active/Pressed, Focus, Selected, Loading, Read-only, Success.",
    accessibility: "Connects the label `htmlFor` to the control id and points `aria-describedby` at description and error. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio tests: `form-presentation.test.tsx`, `forms-accessibility.test.tsx`.",
    status: "Partial",
    gaps: "No direct semantic color. The wrapper has no role of its own. Contrast is Not Verified."
  },
  {
    id: "Form",
    element: "Form",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/form.tsx",
    semanticColors: "No color token. Children supply their own colors.",
    typography: "Not applicable. The form element sets no font.",
    density: "Not applicable. Gap is a fixed `gap-3`.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Supported: Disabled (blocks a new submit; does not disable inner fields), Loading-equivalent submit (`aria-busy` while `form.submitting`). Not supported: Hover, Active/Pressed, Focus, Selected, Read-only, Error, Success.",
    accessibility: "Native form. Submit is prevented and sent through `useFormState.submit`. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-composition.test.tsx`.",
    status: "Partial",
    gaps: "No semantic color. Disabled does not disable inner fields. Error and Success are not form-level states. Contrast is Not Verified."
  },
  {
    id: "FieldGroup",
    element: "FieldGroup",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/field-group.tsx",
    semanticColors: "No color token. Legend color is inherited.",
    typography: "The legend uses `form-label-text`. The description uses `helper-text`.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Supported: Disabled (native fieldset `disabled`). Not supported: Hover, Active/Pressed, Focus, Selected, Loading, Read-only, Error, Success.",
    accessibility: "Native fieldset and legend. Description id is included in `aria-describedby`. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-composition.test.tsx`.",
    status: "Partial",
    gaps: "Error and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "FieldArray",
    element: "FieldArray",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/field-array.tsx",
    semanticColors: "No color token. The wrapper is an unstyled grid. Children render the items.",
    typography: "Not applicable. The wrapper sets no font.",
    density: "Not applicable. Gap is a fixed `gap-2`.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Not supported. Array operations do not render Hover, Focus, Selected, Disabled, Loading, Error, or Success. A non-array value is left unchanged.",
    accessibility: "No list semantics or item keyboard model of its own. Existing tests cover append, remove, and focus when a caller removes the focused item. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio tests: `form-composition.test.tsx`, `forms-accessibility.test.tsx`.",
    status: "Partial",
    gaps: "No semantic color, typography role, or state styling. Accessibility of caller-rendered items is Not Verified here."
  },
  {
    id: "FormSection",
    element: "FormSection",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/form-section.tsx",
    semanticColors: "No color token. Text is inherited.",
    typography: "The heading uses `section-header-text`. The description uses `section-description-text`. `font-semibold` remains only when the role weight is not published.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Not applicable. The section has no interactive state.",
    accessibility: "`section` is `aria-labelledby` the heading. Heading level defaults to 2. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-composition.test.tsx`.",
    status: "Partial",
    gaps: "Contrast is Not Verified."
  },
  {
    id: "FormWizard",
    element: "FormWizard",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/form-wizard.tsx",
    semanticColors: "No semantic color token. Invalid step uses a generic outline.",
    typography: "Step buttons use `navigation-text`. Step status uses `caption-text`. The heading uses `section-header-text` and the description uses `section-description-text`.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Supported: Disabled (step or adjacent step), Error (`invalid` status and outline), Focus (heading `focus:outline`). Selected is represented by `aria-current=step`, not a theme Selected token. Not supported: Hover, Active/Pressed, Loading, Read-only, Success.",
    accessibility: "Progress list exposes `aria-current`. Heading can be focused. Previous and Next are native buttons. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `form-composition.test.tsx`.",
    status: "Partial",
    gaps: "No semantic color. Hover, Active/Pressed, Loading, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "DataTable",
    element: "DataTable",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/data-table.tsx",
    semanticColors: "Cells use `--color-surface` and `--color-input`. Header uses `--color-background`. Retry uses Tailwind `bg-primary` and `text-primary-foreground`. No table semantic object from the theme profile is read.",
    typography: "Headers and sort buttons use `table-header-text`. Cells use `table-cell-text`. The caption and pagination summary use `caption-text`. Pagination and retry buttons use `button-text`. The filter label uses `form-label-text`, the filter input uses `input-text`, and status or alert text uses `helper-text`. The wrapper uses `primary-content-text`.",
    density: "Default cell padding is `px-3 py-2`. `density=\"compact\"` uses `px-3 py-1`. No density token is read from the theme profile.",
    radius: "Sort control uses `rounded-sm`. Retry uses `rounded-md`. Profile radius tokens are not read.",
    elevation: "No profile elevation token.",
    motion: "No table transition. Retry is a button, so the ThemeProvider reduced-motion rule can apply to it.",
    states: "Supported: Default, Focus (sort, selection, retry, pager), Disabled (pager buttons), Selected (row selection and `aria-pressed` page size), Loading (`aria-busy`, `data-loading`), Error (message and retry). Not supported: Hover as a theme row state, Active/Pressed, Read-only, Success.",
    accessibility: "`aria-sort`, selection labels, `aria-busy`, pagination `nav`, and `role=status` for the filter message are present. WCAG conformance was not evaluated. Browser verification was not run for this increment.",
    evidence: "Source inspection. Studio tests: `data-table.test.tsx`, `DataTablePreview.test.tsx`.",
    status: "Partial",
    gaps: "No profile density, radius, or elevation. Hover, Active/Pressed, Read-only, and Success are not supported. Contrast is Not Verified."
  },
  {
    id: "ThemeProvider",
    element: "ThemeProvider",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/theme-context.tsx",
    semanticColors: "Publishes resolved `color.primary`, `color.primaryForeground`, `color.secondary`, `color.secondaryForeground`, `color.accent`, `color.accentForeground`, `color.accentSubtle`, `color.background`, `color.surface`, `color.input`, `color.focus`, `color.success`, `color.successForeground`, `color.danger`, `color.dangerForeground`, `color.foreground`, `color.mutedForeground`, and `color.placeholderForeground` as CSS variables. It does not itself paint a control from the theme profile.",
    typography: "Sets `--eaos-type-scale` and `--eaos-font-body` from `typographyScale` or the primary-content role when an appearance is passed. It publishes `button-text` as `--eaos-button-text-*` and, when an appearance is passed, every Layout Typography role as `--eaos-role-{id}-*`. Without an appearance, each role size is the local body size so a nested provider does not inherit another context's roles. Placeholder text inside the theme root uses `placeholder-text`. Shared controls consume those role variables and fall back to `--eaos-font-body` for size when a role is not published.",
    density: "Not applicable. The provider does not size controls.",
    radius: "Not applicable. The provider does not set radius.",
    elevation: "Not applicable. The provider does not set elevation.",
    motion: "One reduced-motion rule removes transitions from descendant buttons. No profile motion duration is applied.",
    states: "Supported: Error presentation for an invalid scale or failed resolution (`role=alert`, children not rendered). Not supported: Hover, Active/Pressed, Focus, Selected, Disabled, Loading, Read-only, Success.",
    accessibility: "Invalid resolution uses `role=alert`. `useTheme` throws when no provider is present. WCAG conformance was not evaluated.",
    evidence: "Source inspection. Studio test: `theme-context.test.tsx`.",
    status: "Partial",
    gaps: "Does not publish radius, density, or elevation. Contrast is Not Verified."
  },
  {
    id: "useTheme",
    element: "useTheme",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/theme-context.tsx",
    semanticColors: "Not applicable. The hook returns the provider value and does not render.",
    typography: "Not applicable. It exposes `typographyScale` and does not apply a role.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "Not applicable. The hook has no rendered state.",
    accessibility: "Not applicable. It throws if called outside ThemeProvider. That throw is tested. It is not an accessible widget.",
    evidence: "Source inspection. Studio test: `theme-context.test.tsx`.",
    status: "Not Applicable",
    gaps: "None. The hook is not a visual element."
  },
  {
    id: "useFormState",
    element: "useFormState",
    entryPoint: entry,
    source: "src/shared/frontend/ui/src/form-state.ts",
    semanticColors: "Not applicable. The hook stores field state and does not render.",
    typography: "Not applicable.",
    density: "Not applicable.",
    radius: "Not applicable.",
    elevation: "Not applicable.",
    motion: "Not applicable.",
    states: "The hook tracks touched, invalid, pending, and submitting for callers. It does not render Hover, Focus, Selected, Disabled, Loading, Read-only, Error, or Success.",
    accessibility: "Not applicable. Callers pass the returned binding into rendered controls.",
    evidence: "Source inspection. Studio test: `form-state.test.ts`.",
    status: "Not Applicable",
    gaps: "None. The hook is not a visual element."
  }
];

const columns: readonly (keyof ComplianceRow)[] = [
  "element",
  "id",
  "entryPoint",
  "source",
  "semanticColors",
  "typography",
  "density",
  "radius",
  "elevation",
  "motion",
  "states",
  "accessibility",
  "evidence",
  "status",
  "gaps"
];

const headings = [
  "Element",
  "Export",
  "Entry",
  "Source",
  "Semantic colors",
  "Typography",
  "Density",
  "Radius",
  "Elevation",
  "Motion",
  "States",
  "Accessibility",
  "Evidence",
  "Status",
  "Gaps"
];

function cell(value: string): string {
  return value.replaceAll("|", "/").replaceAll("\n", " ");
}

export function renderComplianceMatrixMarkdown(): string {
  const header = [
    "# EAOS DruChi Elements compliance matrix",
    "",
    "**Task:** EAOS-ADMIN-THEME-001-S2-I1",
    "**Date:** 4 December 2026",
    "**Package entry:** `@eaos/ui` (`.`) ",
    "**Status of this document:** Inventory and assessment. No component behavior was changed.",
    "",
    "Assessments come from source inspection and existing Studio tests. Contrast, WCAG conformance, and browser appearance were not verified in this increment. `Not Verified` is recorded inside the cells where that applies. No row is marked Compliant.",
    "",
    "The `./treatment` package export is excluded. Stage 2 scope decision 3 leaves treatment integration to Stage 6.",
    "",
    "Non-element value exports, recorded so the inventory stays complete, are `BUTTON_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `DATA_TABLE_COMPATIBILITY`, `DRUCHI_ELEMENTS_PACKAGE`, and `FORMS_COMPATIBILITY`.",
    "",
    "Initial inventory names that are public exports beyond that first list: `useTheme`, `useFormState`, `RequiredIndicator`, `FormField`, `Form`, `FieldGroup`, `FieldArray`, `FormSection`, and `FormWizard`. Navigation and Footer are excluded. Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip are not exported and were not created.",
    "",
    "**Canonical Lookup governance:** EAOS has exactly one public Lookup (`@eaos/ui` `Lookup`). Combobox Popover/Command primitives are internal foundation adapters only. See `docs/architecture/governance/EAOS-Canonical-DruChi-Lookup-Governance.md`.",
    "",
    `| ${headings.join(" | ")} |`,
    `| ${headings.map(() => "---").join(" | ")} |`,
    ...complianceMatrix.map((row) => `| ${columns.map((key) => cell(row[key])).join(" | ")} |`),
    ""
  ];
  return header.join("\n");
}
