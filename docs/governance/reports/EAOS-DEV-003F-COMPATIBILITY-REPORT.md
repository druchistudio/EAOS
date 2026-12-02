# EAOS-DEV-003F — Forms compatibility and verification

| Field | Value |
|---|---|
| Task | F-11 Forms compatibility and full verification |
| Parent | EAOS-DEV-003F |
| Status | Verification complete. Not owner-accepted. |
| Date | 1 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Authorization | `docs/governance/EAOS-DEV-003EF-OWNER-AUTHORIZATION-RECORD-v0.1.md` |

This report records the public forms surface implemented in F-1 through F-10 and verified in F-11. It does not accept the increment. DTS-185 is still unwritten. The owner authorization waived further DTS-185 approval for this increment only.

## 1. Increments

| Increment | Delivered surface |
|---|---|
| F-1 | Type-only field and form contracts in `form-types.ts` |
| F-2 | `useFormState`, synchronous validation, reset, and submit |
| F-3 | Asynchronous validation, pending and validating state, and stale-result protection |
| F-4 | Input, Textarea, Select, Checkbox, RadioGroup, and Switch |
| F-5 | Label, Description, ErrorMessage, RequiredIndicator, and FormField |
| F-6 | Form, FieldGroup, FieldArray, FormSection, and FormWizard |
| F-7 | DatePicker, TimePicker, and DateRangePicker |
| F-8 | FileUpload |
| F-9 | Accessibility checks and the file `required` correction |
| F-10 | Studio Forms Preview under separate Admin and CMS theme roots |
| F-11 | `FORMS_COMPATIBILITY` and this verification record |

The increment names above match the task sequence whose source is now in `@eaos/ui` and the Studio tests. Source files are not labeled with those task ids.

## 2. Files changed by F-11

| Action | Path |
|---|---|
| Created | `src/shared/frontend/ui/src/forms-compatibility.ts` |
| Created | `src/clients/web/druchi-studio/src/elements/forms-compatibility.test.tsx` |
| Created | `docs/governance/reports/EAOS-DEV-003F-COMPATIBILITY-REPORT.md` |
| Modified | `src/shared/frontend/ui/src/index.ts` |
| Modified | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` |
| Modified | `src/clients/web/druchi-studio/src/elements/form-types.test.ts` |
| Modified | `src/clients/web/druchi-studio/src/elements/data-table-types.test.ts` |

`index.ts` was already dirty before F-11. The F-11 edit adds the `FORMS_COMPATIBILITY` export. No component implementation, ThemeProvider, Button, DataTable, design-token, package manifest, or lockfile file was edited for F-11. Owner approval history was not rewritten. The implementation register still contains its earlier “not started” authorization text.

## 3. Public runtime exports

`Object.keys` of `@eaos/ui`, sorted, after F-11:

`BUTTON_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `Button`, `Checkbox`, `DATA_TABLE_COMPATIBILITY`, `DRUCHI_ELEMENTS_PACKAGE`, `DataTable`, `DatePicker`, `DateRangePicker`, `Description`, `ErrorMessage`, `FORMS_COMPATIBILITY`, `FieldArray`, `FieldGroup`, `FileUpload`, `Form`, `FormField`, `FormSection`, `FormWizard`, `Input`, `Label`, `RadioGroup`, `RequiredIndicator`, `Select`, `Switch`, `Textarea`, `ThemeProvider`, `TimePicker`, `useFormState`, `useTheme`.

Forms runtime names are exact: `useFormState`, `Form`, `FieldGroup`, `FieldArray`, `FormSection`, `FormWizard`, `Input`, `Textarea`, `Select`, `Checkbox`, `RadioGroup`, `Switch`, `Label`, `Description`, `ErrorMessage`, `RequiredIndicator`, `FormField`, `DatePicker`, `TimePicker`, `DateRangePicker`, `FileUpload`.

The package entry is `src/shared/frontend/ui/src/index.ts`. `package.json` sets `main`, `types`, and `exports["."]` to that file. There is one export name per symbol. The boundary, form-type, and DataTable type tests assert this key list.

These module helpers are not on the package entry: `errorMessages`, `composeClassNames`, `textFromBinding`, `booleanFromBinding`, `joinIds`, `ariaInvalid`, `isMarkedInvalid`, `textControlClass`, `choiceControlClass`, `switchControlClass`, `controlRingStyle`, `selectedFiles`, `selectedRange`, and `rangeReversed`.

## 4. Type-only exports

These are `export type` or exported interfaces and do not appear in `Object.keys`:

| Group | Names |
|---|---|
| Shared element | `DruChiElementVariant`, `DruChiElementProps` |
| Button and theme | `ButtonProps`, `ThemeContextValue` |
| DataTable | `DataTableCellContext`, `DataTableColumn`, `DataTableError`, `DataTableFooterContext`, `DataTableHeaderContext`, `DataTableMode`, `DataTablePaginationState`, `DataTableProps`, `DataTableRowSelectionState`, `DataTableSort`, `DataTableSortingState` |
| Form state | `FieldPath`, `FieldIssue`, `FieldState`, `FormState`, `ValidationMode`, `ValidationResult`, `AsyncValidationResult`, `FieldValidationResult`, `ValidationContext`, `ValidateField`, `SyncValidateField`, `ValidateForm`, `ServerFieldIssues`, `FieldBinding`, `UseFormStateOptions`, `UseFormStateResult` |
| Controls | `InputProps`, `InputType`, `TextareaProps`, `SelectProps`, `CheckboxProps`, `RadioGroupProps`, `RadioOption`, `SwitchProps` |
| Presentation | `LabelProps`, `DescriptionProps`, `ErrorMessageContent`, `ErrorMessageProps`, `RequiredIndicatorProps`, `FormFieldControlProps`, `FormFieldProps` |
| Composition | `FormProps`, `FieldGroupProps`, `FieldArrayApi`, `FieldArrayProps`, `FormSectionProps`, `FormWizardApi`, `FormWizardProps`, `FormWizardStatus`, `FormWizardStep` |
| Date, time, file | `DatePickerProps`, `TimePickerProps`, `DateRangePickerProps`, `DateRangeValue`, `FileUploadProps`, `FileUploadSingleProps`, `FileUploadMultipleProps`, `FileUploadValue` |

`InputType` is `text`, `email`, `password`, `number`, `tel`, `url`, or `search`. Date and time inputs are separate components. `ValidationMode` is `change`, `blur`, or `submit`. `FieldBinding` is `name`, `value`, `onValueChange`, and `onBlur`.

## 5. Compatibility metadata

`BUTTON_COMPATIBILITY` and `DATA_TABLE_COMPATIBILITY` are static records on the public entry. The forms surface is the same kind of package contract, so F-11 adds `FORMS_COMPATIBILITY`.

The record states compatibility version `1`, package version `0.1.0`, React peer `^19.0.0`, and the versions actually used by the Studio suite: React `19.3.1` and TypeScript `7.0.2`. It does not claim other React or TypeScript versions. It names `useFormState` as the only form runtime, lists the public form components, and records controlled-value rules, `FieldBinding`, native elements, Admin and CMS contexts, token contract `1`, and the limitations in section 11.

No Vue, Electron, or .NET MAUI consumer exists in this repository, and none is claimed.

## 6. Form-state and validation

Repository tests, not prior chat reports, establish the following:

- `useFormState` copies initial values and does not write back into the caller object (`form-state.test.ts`).
- Submit mode validates on submit and then revalidates a field that already has an issue. Change mode validates on change. Blur mode validates on blur (`form-state.test.ts`).
- A later validation run replaces an earlier one. Reset, unregister, and unmount drop an in-flight result even when the validator ignores `AbortSignal` (`form-state.test.ts`).
- Submit waits for the current async result, calls `onSubmit` only when that result is valid, and rejects with the callback error without storing it as a field issue (`form-state.test.ts`, `form-composition.test.tsx`).
- `FieldArray` moves issues and touched state with an item and does not apply an in-flight result for a removed item (`form-composition.test.tsx`).
- `FormWizard` calls `validateFields` before moving forward. Its Previous and Next buttons are `type="button"`. The navigation test shows values remain and submit is not called while moving between steps (`form-wizard.tsx`, `form-composition.test.tsx`).
- Date and time values stay native strings. A reversed range stays in entered order and is invalid when both dates are present and `start > end` (`date-range-picker.tsx`, `date-time-controls.test.tsx`).
- `FileUpload` selects, clears, and removes files in the browser test environment. It does not upload. `required` sets `aria-required` and does not set the native `required` attribute. The form validator requires the file (`file-upload.tsx`, `file-upload.test.tsx`).
- `FormField` connects the label, description, and error to the control (`form-presentation.test.tsx`, `file-upload.test.tsx`).

The Studio preview uses the same public runtime. It is demo state only. It is not evidence of server persistence.

## 7. Theme compatibility

Form control modules do not call `useTheme`. Focus uses `var(--color-focus, currentColor)` from `controlRingStyle`. Invalid state uses `aria-invalid` and an outline, not a separate error color.

Admin and CMS checks in the control, presentation, composition, date, file, and Forms Preview suites render separate `ThemeProvider` roots. The preview shows Admin primary `#2563eb` and CMS primary `#7c3aed`. Behavior in the CMS column matches the Admin column in `FormsPreview.test.tsx`.

F-11 did not change ThemeProvider or design tokens.

## 8. Accessibility evidence

| Evidence | What it covers |
|---|---|
| Vitest, jsdom, and Testing Library | DOM roles, names, `aria-invalid`, `aria-required`, `aria-busy`, descriptions, and error regions |
| `user-event` keyboard simulation | Tab through named text, select, and checkbox controls; Space on a checkbox; Enter on wizard Next |
| F-10 browser pass on `http://127.0.0.1:5173/` | Forms Preview rendered in Components. Typing `A` marked the Admin given name invalid. Empty Admin submit showed “Checking code”, then “Submission blocked” with the email, code, and domain messages. CMS stayed “Not submitted”. F-11 did not repeat this pass. |
| Not done | Real-browser keyboard behavior for native select, date, and time; screen-reader announcements; computed focus contrast; operating-system file dialog; WCAG conformance |

`forms-accessibility.test.tsx` records that removing the focused caller-rendered FieldArray button leaves `document.activeElement` as `document.body`. Focus management is not complete.

## 9. Consumers

The only repository consumer of `@eaos/ui` form components is `@eaos/druchi-studio`. `App.tsx` renders `FormsPreview` on the Components page. `FormsPreview.tsx` imports the public components from `@eaos/ui` and does not import `src/shared/frontend/ui/src`. No other application, API client, or server package consumes the forms API.

## 10. Verification commands

| Command | Result |
|---|---|
| Focused form suites, `vitest run --no-file-parallelism` on the 12 form, boundary, and compatibility files | Exit 0. 12 files, 119 tests. Duration 82.17s. Started 22:09:59. |
| `pnpm --filter @eaos/druchi-studio exec vitest run --no-file-parallelism` | Exit 0. 23 files, 176 tests. Duration 164.55s. Started 22:11:35. |
| `pnpm --filter @eaos/druchi-studio typecheck` | Exit 0. The script is `tsc --noEmit`. |
| `pnpm --filter @eaos/druchi-studio lint` | Exit 0. The script is `tsc --noEmit`. |
| `git diff --check` | Exit 0. CRLF warnings on already dirty tracked files only. |
| Production build | Not run. |

`@eaos/ui` has no build script. The Studio build script is `tsc -b && vite build`. The D-8 report records that `tsc -b` rewrites `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. F-11 leaves that file unchanged, so the build was not run. Timeouts and workers were not changed.

## 11. Dependencies and limitations

No dependency, peer dependency, or package manifest changed in F-11. `@eaos/ui` depends on `@eaos/design-tokens` and `@tanstack/react-table` `9.3.1`. Its React peer is `^19.0.0`. Forms code does not import TanStack. The Studio workspace used for these commands has React `19.3.1` and TypeScript `7.0.2`.

`src/clients/web/druchi-studio/tsconfig.tsbuildinfo` remains 28,371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`.

Known limits:

- No upload, calendar popup, or third-party form library.
- No API persistence. `ServerFieldIssues` is an application-supplied type.
- Required files are application validation, not native constraint validation.
- FieldArray removal of a focused caller control leaves focus on `document.body`.
- Wizard progress buttons do not add `focus-visible:ring-2`. The step heading uses a focus outline.
- Screen-reader output, computed contrast, the operating-system file dialog, and real-browser keyboard behavior for native select, date, and time are unverified.
- Governance registers were not updated and still describe DEV-003F as not started. That text is the pre-implementation authorization record.

## 12. Acceptance recommendation

The repository evidence supports recommending DEV-003F for owner acceptance as the forms and validation increment, with the limitations in section 11 left open. This report does not record that acceptance. DEV-003E was not started.
