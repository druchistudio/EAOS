# EAOS-ADMIN-THEME-003 Typography Compliance Report

Date: 5 December 2026
Status: Implementation Complete — Pending Owner Review
Parent: EAOS-ADMIN-THEME-001
Depends on: EAOS-ADMIN-THEME-002, 002A, 002B, and 002B-R1 — Accepted 5 December 2026
Branch: `feature/EAOS-PRODUCT-001`

This report records implementation. It is not owner acceptance.

## 1. Existing typography architecture

Theme Definition schema version 1 and Theme Profile version 1 are unchanged. One `typographyScale` remains, from 0.6 to 3.0 in steps of 0.1, default 1.0. `resolveRoleStyle` multiplies the resolved role size by that scale. Unitless line height is unchanged. A length line height is multiplied. Weight, family, letter spacing, text transform, and italic are not scaled. Geometry arguments are returned unchanged.

`resolveRole` still walks `inheritsFrom` to the root ancestor. Default children match their parents, so the published size matches the role the component is assigned.

`ThemeProvider` publishes `--eaos-type-scale`, `--eaos-font-body` from `primary-content-text`, `--eaos-button-text-*`, and `--eaos-role-{id}-*` for every Layout Typography role. A provider without an appearance sets each role size to its local body size so a nested Admin or CMS root does not inherit the other context's role variables. There is still one provider implementation and one scale. The draft preview remains the only nested provider on Theme Designer.

## 2. Initial component and page inventory

Before this task, Admin shell and Theme Designer styles already referenced role variables. Shared controls other than Button used `--eaos-font-body`. `styles.css` still carries the legacy pixel sizes. Inside `.admin-layout`, the later role rules win.

| Region | Previous source | Role | Result |
|---|---|---|---|
| Page heading | Role variable already | `page-header-text` | Kept |
| Page description | Role variable already | `page-description-text` | Kept |
| Section heading | Role variable already | `section-header-text` | Kept |
| Section description | Caption rule overrode it | `section-description-text` | Corrected |
| Navigation item | Role variable already | `navigation-text` | Completed the role metrics |
| Navigation group | Role variable already | `navigation-group-text` | Kept |
| Breadcrumb | Role size only | `breadcrumb-text` | Completed the role metrics |
| Tabs | Role variable already | `tab-text` | Completed the role metrics |
| Button | `--eaos-button-text-*` | `button-text` | Kept |
| Form label | Shared Label used body | `form-label-text` | Integrated |
| Input | Shared control used body | `input-text` | Integrated |
| Placeholder | Inherited input type | `placeholder-text` | Integrated |
| Helper text | Shared description used body | `helper-text` | Integrated |
| Table header | DataTable used body | `table-header-text` | Integrated |
| Table cell | DataTable used body | `table-cell-text` | Integrated |
| Badge | Inherited nearby type | `badge-text` | Integrated for status samples |
| Caption | Partial | `caption-text` | Integrated |
| Footer | Role size, fixed 28px box | `footer-status-text` | Size kept; line box tightened |
| Tooltip | No tooltip component | `tooltip-text` | Not rendered |

Checkbox, Switch, and RequiredIndicator do not render a text role. No Badge, Alert, Tooltip, Tabs, Dropdown, or Pagination component exists in `@eaos/ui`. Tabs, breadcrumbs, and pagination that exist in the shell or DataTable were mapped. Deferred D5 components were not created.

## 3. Canonical role mapping

| Component | Role |
|---|---|
| Button, pagination buttons, file actions | `button-text` |
| Input, Textarea, Select, date and time controls, file input | `input-text` |
| Placeholder | `placeholder-text` |
| Label, legends | `form-label-text` |
| Description, validation text, field help | `helper-text` |
| Radio option text, generic body | `primary-content-text` |
| DataTable header and sort button | `table-header-text` |
| DataTable cell | `table-cell-text` |
| DataTable caption and pager summary | `caption-text` |
| Form section and wizard heading | `section-header-text` |
| Form section and wizard description | `section-description-text` |
| Wizard step button | `navigation-text` |
| Wizard step status | `caption-text` |
| Status sample | `badge-text` |
| Shell navigation button | `navigation-text` |
| Shell page title | `page-header-text` |
| Shell page description | `page-description-text` |
| Search prompt | `placeholder-text` |
| Footer | `footer-status-text` |

Validation uses `helper-text` because the role dictionary has no separate error role. `--eaos-font-body` remains the primary-content size and the size fallback when a role variable is absent.

## 4. Files changed

- `src/shared/frontend/ui/src/form-control.ts`
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/shared/frontend/ui/src/input.tsx`
- `src/shared/frontend/ui/src/textarea.tsx`
- `src/shared/frontend/ui/src/select.tsx`
- `src/shared/frontend/ui/src/label.tsx`
- `src/shared/frontend/ui/src/description.tsx`
- `src/shared/frontend/ui/src/error-message.tsx`
- `src/shared/frontend/ui/src/field-group.tsx`
- `src/shared/frontend/ui/src/form-section.tsx`
- `src/shared/frontend/ui/src/form-wizard.tsx`
- `src/shared/frontend/ui/src/radio.tsx`
- `src/shared/frontend/ui/src/file-upload.tsx`
- `src/shared/frontend/ui/src/date-picker.tsx`
- `src/shared/frontend/ui/src/time-picker.tsx`
- `src/shared/frontend/ui/src/date-range-picker.tsx`
- `src/shared/frontend/ui/src/data-table.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.css`
- `src/clients/web/druchi-studio/src/elements/typography-roles.test.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`
- Governance records listed in section 12

Public component props are unchanged. Caller `style` and `className` still override the role style.

## 5. Components integrated

Button was already on `button-text`. This task wired Input, Textarea, Select, DatePicker, TimePicker, DateRangePicker, FileUpload, Label, Description, ErrorMessage, FieldGroup, RadioGroup, FormSection, FormWizard, and DataTable. The Admin shell page, section, navigation, tab, table, form, breadcrumb, search, and footer regions use the same variables. Theme Designer editor chrome, including the action bar, uses the runtime roles. The draft preview uses the draft profile's own provider.

## 6. Generic body typography that remains

`--eaos-font-body` is still published from `primary-content-text`. It is the size fallback for a control whose role variable is missing, and the size used by a provider that has no appearance. Radio option text and the DataTable wrapper use `primary-content-text` because that is the body role, not a second scale.

Checkbox, Switch, RequiredIndicator, Form, and FieldArray do not set a font. The unrouted Visual Treatment screen in `treatment-screen.css` still uses fixed pixel sizes. That screen is outside the runtime theme path and was not restyled. `styles.css` still contains the legacy pixel sizes; `.admin-layout` role rules override them for the Admin pages. The brand mark remains a fixed logo glyph. Native color inputs keep the browser control size.

## 7. Scale verification

Effective size is base size times scale. At scale 1.0, input text is `1rem` and form label text is `0.875rem`. At scale 1.5 those are `1.5rem` and `1.313rem`. At scale 3.0 they are `3rem` and `2.625rem`. The automated test checks 0.8, 1.0, 1.2, 1.5, 2.0, and 3.0 for page header, input, label, button, table header, table cell, tab, and navigation. Unitless line height stays 1.5 or 1.4. A `1.5rem` line height scales. Weight, spacing, and transform do not.

Browser computed styles at scale 1.5, Light:

| Element | Computed | Role variable |
|---|---|---|
| Page heading | 30px, weight 600 | `page-header-text` `1.875rem` |
| Page description | 21.008px, weight 400 | `page-description-text` |
| Navigation | 24px, weight 400, line height 36px | `navigation-text` `1.5rem` |
| Label | 21.008px, weight 500 | `form-label-text` |
| Input | 24px, weight 400, line height 36px | `input-text` |
| Table header | 21.008px, weight 500 | `table-header-text` |
| Table cell | 24px, weight 400 | `table-cell-text` |
| Button | 21.008px, weight 500 | `button-text` |
| Theme name field | 24px | runtime `input-text` |
| Draft preview title | 20px | draft `page-header-text` `1.25rem` |

At scale 1.0 the page heading was 20px and navigation was 16px. At scale 3.0 the page heading was 60px and navigation was 48px. Dark mode at scale 1.5 kept the 30px heading. The page background was `rgb(15, 23, 42)` (`#0f172a`) and the heading was white. Shell width stayed 248px, the top bar 48px, the right panel 320px, and the footer 28px at every measured scale.

The draft preview provider reported scale 1 and page-header `1.25rem` while the shell reported scale 1.5 and page-header `1.875rem`. Two admin theme roots were present on Theme Designer: the shell and the preview. The draft did not change the shell.

## 8. Clipping and overflow corrections

Navigation labels wrap inside the 248px sidebar. Their height grows. The sidebar scrolls when the wrapped list is taller than the viewport. Tab labels wrap inside the fixed panel. Page and section text can wrap. Form controls use `min-height: 36px` and grow with the line box. Their height is not fixed.

The top-bar search stays 32px high. Its prompt uses `placeholder-text` with a unit line height so the line box is the font size. At scale 1.5 the prompt is 21.008px inside the 30px content box, and the control's scroll height equals its client height. At scale 3.0 the prompt is 42px. The 32px box scrolls 43px against a 30px client and clips. The top bar itself is 48px and also clips that line.

The footer stays 28px. Its text uses `footer-status-text` with a unit line height. At scale 1.5 the 21.008px font fits in the 27px content box. At scale 3.0 the font is 42px and the 28px bar clips it.

Those unit line heights are internal fitting inside the approved boxes. They do not change the role definition, the scale, or the box size. The role line height cannot be painted inside those boxes once the font itself is taller than the box.

## 9. Remaining limitations

- Scale 3.0 clips the 32px search, the 48px top bar, and the 28px footer. The boxes were not enlarged.
- The brand mark and native color swatches are not text roles.
- `treatment-screen.css` on the unrouted Visual Treatment screen still uses pixel font sizes.
- `styles.css` still contains legacy pixel sizes underneath the Admin role rules.
- There is no error, alert, tooltip, or dropdown role consumer because those components are not in the package. Tooltip text remains defined and unused.
- Validation text uses `helper-text`.
- Info-panel group labels now follow `caption-text`, including its `none` transform, instead of a hardcoded uppercase treatment.
- No screenshot file was captured. The browser window could not paint a frame. Computed styles from the running Studio page are the browser evidence.

## 10. Automated test results

Studio typecheck is `tsc --noEmit` and passed as part of `tsc -b`. Vitest: 36 files, 262 tests passed. Production build passed:

- `dist/index.html` 0.45 kB, gzip 0.29 kB
- `dist/assets/index-C6UsnG_K.css` 69.44 kB, gzip 13.04 kB
- `dist/assets/index-BYMsi4A8.js` 518.69 kB, gzip 148.97 kB

The existing chunk-size warning remains. No .NET build was run.

The new tests cover role resolution, ancestor inheritance, a missing role, Light and Dark publication, Admin and CMS isolation, the six scales, unchanged non-size metrics, component role variables, the body fallback, and unchanged shell dimensions in CSS.

## 11. Browser evidence

Studio was the running dev server at `http://127.0.0.1:5173/`. Preferences were measured at Light scale 1.0, Light scale 1.5, Light scale 3.0, and Dark scale 1.5, then restored to Light, scale 1, info panel closed, theme `eaos-admin-default`.

Computed styles recorded the role variable and the used font size for the shell, navigation, footer, search, Components form and DataTable, and Theme Designer editor versus preview. Shell geometry stayed 48px, 248px, 320px, and 28px. The search stayed 32px. Dark page background was `#0f172a`.

## 12. Final compliance matrix

| Requirement | Result |
|---|---|
| One role dictionary and one scale | Met |
| Shared controls consume their roles | Met |
| Admin pages use the same contract | Met |
| Scale changes font size only | Met |
| Shell geometry unchanged | Met |
| Clipping corrected or recorded | Met. Scale 3.0 search, top bar, and footer are recorded limits |
| Light and Dark | Met |
| Admin and CMS isolation | Met |
| Draft preview isolation | Met |
| Tests, typecheck, and build | Met |
| Owner acceptance of this task | Not claimed |

EAOS-ADMIN-THEME-002, 002A, 002B, and 002B-R1 are Accepted — 5 December 2026. Their reports were not rewritten. EAOS-ADMIN-THEME-003 is Implementation Complete — Pending Owner Review. No further Admin Theme task was started. No commit or push was made.
