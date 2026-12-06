# EAOS-ADMIN-THEME-001 — Stage 2 Increment 1

**Task:** EAOS-ADMIN-THEME-001-S2-I1  
**Date:** 4 December 2026  
**Stage:** Stage 2 — DruChi Elements standardization  
**Status:** Documentation Correction Complete — Pending Owner Review  
**Increment status:** Stage 2 Increment 1 — Implementation Complete, Pending Owner Review

This increment is an inventory, assessment, and test. It does not standardize a component. It does not accept Stage 2. It does not start another increment.

## Repository state

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `608cd1d21f935731c1464775a8e578d8105db046` |
| Expected branch and HEAD | Both match the recorded baseline. |
| Git writes | None. No commit, push, reset, clean, stash, restore, checkout, switch, or revert. |
| Working tree | The pre-existing dirty tree was preserved. This increment added the files listed below and updated living governance status. |

## Public export inventory

The package contract is `src/shared/frontend/ui/package.json`.

| Entry | Target | Matrix |
|---|---|---|
| `.` | `./src/index.ts` | Active inventory |
| `./treatment` | `./src/treatment/index.ts` | Excluded. Stage 2 scope decision 3 leaves treatment integration to Stage 6. |

Runtime value exports come from `import * as ui from "@eaos/ui"`. Type-only exports do not appear there and are not elements.

### Function export rows (25 exports)

The matrix has 25 entries. They match the 25 runtime function exports of `@eaos/ui`.

Rendered components, 23 rows, status Partial:

Button, Input, Textarea, Select, Checkbox, RadioGroup, Switch, DatePicker, TimePicker, DateRangePicker, FileUpload, Label, Description, ErrorMessage, RequiredIndicator, FormField, Form, FieldGroup, FieldArray, FormSection, FormWizard, DataTable, ThemeProvider.

Hook exports, 2 rows, status Not Applicable. These hooks do not render:

`useTheme`, `useFormState`.

Form composition is the rendered public exports FormField, Form, FieldGroup, FieldArray, FormSection, and FormWizard. `useFormState` is the hook those callers use. It is not a rendered composition component. There is no separate private “Form composition” row.

### Beyond the initial list

The initial list did not name these public exports. They are in the matrix: useTheme, useFormState, RequiredIndicator, FormField, Form, FieldGroup, FieldArray, FormSection, FormWizard.

### Non-element value exports

These are package values and are not matrix rows. The test requires this set to match exactly:

`BUTTON_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `DATA_TABLE_COMPATIBILITY`, `DRUCHI_ELEMENTS_PACKAGE`, `FORMS_COMPATIBILITY`.

Navigation and Footer are not exported. Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip are not exported and were not created.

## Matrix

Authoritative Markdown: `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`.

No earlier UI architecture matrix existed. `docs/architecture/ui/` is the new location for this document.

Structured source: `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`. The Markdown is the text produced by `renderComplianceMatrixMarkdown()`. The test fails if the file differs from that text.

Columns: Element, Export, Entry, Source, Semantic colors, Typography, Density, Radius, Elevation, Motion, States, Accessibility, Evidence, Status, Gaps.

Status vocabulary: Compliant, Partial, Non-compliant, Not Applicable, Not Verified.

## Findings

Assessments are source inspection plus existing Studio tests. No row is Compliant. Twenty-three rows are Partial; the two hook exports, `useTheme` and `useFormState`, are classified as Not Applicable.

| Area | Finding |
|---|---|
| Semantic colors | ThemeProvider publishes `color.primary`, `color.primaryForeground`, `color.secondary`, `color.secondaryForeground`, `color.accent`, `color.accentForeground`, `color.accentSubtle`, `color.background`, `color.surface`, `color.input`, and `color.focus` as CSS variables. Button variants use Tailwind color utilities. Text controls use `border-input`, `bg-background`, and `text-inherit`, with the focus ring set from `--color-focus`. DataTable reads `--color-surface`, `--color-input`, and `--color-background`. No element reads a theme-profile semantic object. |
| Typography | Controls use `--eaos-font-body` or a fraction of it. Button sizes use `0.75` or `0.875` of that variable. No component references a Stage 1 role id such as `button-text`, `input-text`, `form-label-text`, `helper-text`, `table-header-text`, or `table-cell-text`. |
| Density | Fixed Tailwind heights, padding, or gaps. No density token. |
| Radius | `rounded-md`, `rounded`, `rounded-full`, or `rounded-sm` as written in each component. Profile radius tokens are not read. Primitive radii 6px, 12px, and 16px were not changed. |
| Elevation | `shadow-sm` appears on Button variants, `textControlClass`, and the FileUpload file input. No profile elevation token is read. |
| Motion | `transition-colors` appears on Button and `textControlClass`. ThemeProvider sets `transition:none` on descendant `button` elements under `prefers-reduced-motion: reduce`. That rule does not cover inputs. No profile motion token is read. |
| States | Only states present in source are marked supported. Unsupported states are recorded as not supported. `pending` and `aria-busy` are not treated as Loading except DataTable’s `loading` prop and Form’s `submitting` busy state. |
| Accessibility | Native elements, labels, `aria-invalid`, `aria-describedby`, `aria-busy`, switch `aria-checked`, table `aria-sort`, and existing Studio tests are recorded. WCAG conformance is not claimed. |

## Gaps that apply across the rendered set

- Named typography roles are not consumed.
- Profile density, radius, elevation, and motion tokens are not consumed.
- The Stage 2 state vocabulary is only partly present. Missing states were not added.
- Contrast is Not Verified on every visual row.
- Browser appearance was not verified in this increment.

## Tests

Added:

- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts`

The test imports the live `@eaos/ui` namespace. Function exports must match the matrix ids with no duplicates and no unknown ids. Non-function value exports must match the five recorded constants. Package entries must be `.` and `./treatment`, and `./treatment` must stay in the excluded list. Required fields must be non-empty. Status values must be in the approved vocabulary. A row that says “Not Verified” or “Not supported” cannot be Compliant. Partial and Non-compliant rows must name a gap. The Markdown file must equal the renderer output.

## Verification

| Command | Result |
|---|---|
| `pnpm --filter @eaos/druchi-studio exec vitest run src/elements/druchi-elements-compliance.test.ts` | Passed. 4 tests. |
| `pnpm --filter @eaos/druchi-studio typecheck` | Passed. |
| `pnpm --filter @eaos/druchi-studio test` | Passed on the completed run: 28 files, 222 tests. |
| `pnpm --filter @eaos/druchi-studio build` | Passed. `tsc -b` and Vite. 2311 modules. |

One earlier full-suite run, started while typecheck was also running, timed out one existing test: `src/App.test.tsx` “keeps Overview and Theme Designer available without AppConfiguration localStorage” at 20000ms. The same test then passed alone in 3225ms. The following full suite passed, including that test at 16009ms. This increment did not change `App.tsx`.

Browser verification was not performed. WCAG conformance was not claimed.

## Files changed by this increment

- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts`
- `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`
- `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-1-REPORT.md`
- `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md` (Stage 2 status and Increment 1 record only)
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-SCOPE-DECISIONS.md` (closing status sentence only)

Pre-existing dirty files, including `@eaos/ui` component sources, `ui/package.json`, `pnpm-lock.yaml`, design-token sources, and Studio theme tests, were not edited for this increment. The Studio build refreshed `tsconfig.tsbuildinfo`, which was already dirty.

## Boundaries

No component behavior, rendered appearance, component API, CSS, semantic-token definition, typography role, `typographyScale`, Theme Definition schema, ThemeProvider resolution, Visual Treatment registry, admin shell, Navigation, Footer, or package manifest was changed.

D1–D10 are unchanged. `@eaos/ui` may depend on `@eaos/design-tokens`. `@eaos/design-tokens` does not import UI treatment modules. The treatment-aware Theme Definition factory remains in `@eaos/ui`. No dependency was added.

## Later runtime verification

These remain Not Verified:

- Contrast of every visual element.
- WCAG conformance.
- Browser appearance of color, radius, elevation, and motion.
- Reduced motion on controls that are not `button` elements. The current rule covers descendant buttons only, and it was not exercised in a browser.

## Recommended next increment

Button consumption of the existing semantic color contract and the existing `button-text` role, limited to states Button already supports.

That increment is not started.

## Documentation correction — 4 December 2026

This section corrects the export count in this report. The matrix and its test were not changed.

### Inspection

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. Both match the baseline.

`src/shared/frontend/ui/package.json` exports `.` to `./src/index.ts` and `./treatment` to `./src/treatment/index.ts`. The main entry’s runtime function exports, as asserted by the compliance test through `import * as ui from "@eaos/ui"`, are the 25 names in the matrix. Five non-function values remain outside the matrix. Type-only exports are not runtime values.

`druchi-elements-compliance-matrix.ts` contains 25 identifiers. Status distribution in that source: 23 Partial, 2 Not Applicable (`useTheme`, `useFormState`), 0 Compliant, 0 Non-compliant, and 0 rows whose status is Not Verified. The Markdown file is the renderer output of that source. The identifiers match the runtime function exports. No inventory mismatch was found, so no matrix entry was added or removed.

### Wording corrected

- `Element rows (27 function exports)` is now `Function export rows (25 exports)`.
- “Twenty-five rendered elements are Partial.” is now “Twenty-three rows are Partial; the two hook exports, `useTheme` and `useFormState`, are classified as Not Applicable.”
- The inventory list now separates the 23 rendered components from the two hook exports.

### Focused test

Command: `pnpm --filter @eaos/druchi-studio test -- druchi-elements-compliance.test.ts`

Result: passed. 1 file, 4 tests.

Recorded counts from the matrix source and that test’s exact inventory match:

| Count | Value |
|---|---|
| Runtime function exports | 25 |
| Matrix entries | 25 |
| Partial | 23 |
| Not Applicable | 2 (`useTheme`, `useFormState`) |
| Compliant | 0 |

This test checks inventory, required fields, status vocabulary, and Markdown equality. It does not verify browser appearance, WCAG contrast, or runtime accessibility.

### Files changed

Only `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-1-REPORT.md`.

### Confirmation

No component, CSS, token, theme, typography, treatment, package manifest, or matrix behavior was changed. D1–D10, the package boundary, and the Stage 2 scope decisions were not changed. Stage 2 Increment 2 was not started. The existing working tree was preserved. No commit, push, reset, clean, stash, or branch switch was made.
