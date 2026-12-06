# EAOS-ADMIN-THEME-002B — Theme Designer Workbench

**Task:** EAOS-ADMIN-THEME-002B — Theme Designer Workbench Layout and Customization UX
**Date:** 4 December 2026
**Status:** Implementation Complete — Pending Owner Review

This report does not accept the work. The owner has not accepted it.

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. No reset, clean, stash, restore, revert, branch switch, commit, or push was made. D1–D10, schema version 1, profile version 1, the six-preset allowlist, `theme.admin`, and `eaos.admin.visualTreatment.v1` were not rewritten.

## 1. Root causes of the excessive page

The Theme Designer stacked a three-line page heading, a long explanation, a vertical section list, and the preview below the controls. The editor and preview shared one page scroll, so changing a section moved the preview out of view. A second Light/Dark/System control inside the designer competed with Settings Theme Mode.

## 2. Final page layout

The page is a column: compact heading, theme action bar, then a workbench. The workbench uses `minmax(0, 36fr) minmax(0, 64fr)`, so the gap does not push the row past the available width. Measured in the browser, the columns were 296px and 526px, a 36/64 split of the pair. Below 960px the columns stack. The heading and action bar stay outside the panel scrollers. `.theme-designer-page` and the Admin main region use `overflow: hidden` on this page so the panels are the scrollers. Shell dimensions stay 48/248/76/320/28.

## 3. Theme action bar

One wrapping row holds Select theme, Theme name, a compact status label, the definition id, New Theme, Save draft, Clone, Delete, Reset, Import, Export, Publish, and Archive. Publish and Archive stay disabled. Publish’s title says there is no publishing store and the draft stays in the session. Save theme in the heading and Save draft both mark the session draft and say it is not stored on the server.

## 4. Theme name and creation

Editing the name updates `themeName` only. The id stays `eaos-admin-default` until New Theme or Clone. New Theme creates `eaos-admin-new-N` with a new name and version 1. Clone copies the draft under a new id. Delete asks for confirmation, stays disabled when it is the only theme, and does not delete `ownerType` `tenant`. Reset asks for confirmation when the session draft is dirty, then restores default profiles while keeping the id and name.

## 5. Five brand palettes

The editor shows Primary, Secondary, Accent, Neutral, and Highlight. Highlight is the existing `custom` palette id. Stored shade data is not rewritten. If that palette’s display name is neither Custom nor Highlight, the card shows the stored name as well. Selecting a card opens its ten shades: 50, 100, 200, 300, 400, 500, 600, 700, 800, and 900. Each shade has a swatch, color picker, HEX field, and lock.

## 6. Ten-shade regeneration

`generateShadeFamily` mixes shade 500 toward white for 50–400 and toward black for 600–900. Shade 500 stays the exact base. Changing shade 500, or choosing Re-generate Brand Colors, shows the proposed family before Apply. Locked shades stay unless Overwrite kept shades is checked. Other families are not written. Semantic colors that point at a palette shade resolve from the updated shades. Explicit HEX semantic colors are left alone. The 500-on-white and 500-on-black samples are labeled as not a WCAG claim.

## 7. Status colors

Status Colors is its own customization group. It edits the existing semantic fields `successBackground`, `successForeground`, `successBorder`, and the same three fields for warning, error, and info. Each row has a live swatch, color picker, HEX field, and an invalid-hex message. The preview badges use those resolved colors. The factory default status colors were not replaced with the screenshot reference values.

## 8. Customization dropdown

Customize defaults to Brand Palettes and lists Brand Palettes, Status Colors, Semantic Colors, Navigation, Components, Typography, Density and Geometry, Motion and Elevation, and Validation and Accessibility. Only the selected group is mounted. Switching groups keeps the draft, the selected palette, and unsaved edits. Theme overview is not a second copy of the action bar. Status fields are not repeated inside Semantic Colors.

## 9. Light and Dark preview

Settings Theme Mode is the only mode control. Resolved Light edits and previews the draft Light profile. Resolved Dark edits and previews the draft Dark profile. System uses the appearance Admin Layout already resolved. The designer no longer has Edit Light, Edit Dark, or a preview appearance dropdown. The editor chrome follows the runtime theme. The preview is the only nested ThemeProvider and uses the draft profile. `--color-input` now follows `components.inputBorder`. The readable Dark profile sets input background, foreground, and border to neutral 800, white, and neutral 700 so Dark controls do not keep the Light input color.

## 10. Independent scroll

Both panels use `overflow: auto`. In the browser the editor `scrollTop` was set to 240 while the preview stayed at 0. The preview frame remained at its top, showing the draft top bar, while the editor showed Highlight and the lower palette controls.

## 11. Files

Created:

- `src/clients/web/druchi-studio/src/theme-builder/theme-workbench.test.tsx`
- `docs/governance/reports/EAOS-ADMIN-THEME-002B-WORKBENCH-REPORT.md`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B/`

Modified:

- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.css`
- `src/clients/web/druchi-studio/src/theme-builder/theme-edits.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.test.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder-runtime.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/shared/frontend/design-tokens/src/theme-profile.ts`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`

## 12. Automated test and build results

Studio lint (`tsc --noEmit`) passed. Studio tests: 32 files, 246 tests, passed. After the palette cards were changed to wrap with full names, the production build was run again and passed:

- `dist/assets/index-muSvI8ab.css` — 62.05 kB
- `dist/assets/index-Odfq_Fxm.js` — 517.17 kB

The existing chunk-size warning remains. No .NET build was run.

## 13. Browser screenshots

Studio at `http://127.0.0.1:5173/`.

- `workbench-light-layout.png` — compact heading, action bar, and both panels in Light
- `workbench-light-primary.png` — Primary shades
- `workbench-independent-scroll.png` — editor scrolled, preview stayed at the top; Highlight visible
- `workbench-light-status.png` — Secondary, Accent, Neutral, Highlight, and Status Colors
- `workbench-dark-preview.png` — Dark editor and Dark draft preview
- `workbench-dark-typography.png` — Typography group beside the Dark preview
- `workbench-new-theme.png` — new draft `eaos-admin-new-2`

A Light success background of `#117335` painted only the preview badge (`rgb(17, 115, 53)`). The shell stayed Light and `theme.admin` stayed null. Switching Settings to Dark changed the editor and the preview together. Renaming the theme to Harbor left the id `eaos-admin-default`. The browser preference was restored to Light at scale 1.0.

## 14. Remaining limitations

- Save is session-only. There is no server persistence, publish, archive, or catalogue.
- The design-token factory still clones Light into Dark. The runtime and editor seed still apply the readable Dark overlay.
- Highlight is a label for palette id `custom`. The schema was not given a new palette id.
- Status reference colors from the supplied screenshot were not written as new defaults.
- Delete has no theme-reference graph beyond “keep one theme” and the tenant-owner block.
- Shared Input, Label, and DataTable outside this page still use `--eaos-font-body`.
- `styles.css` still has hardcoded Studio colors where a more specific rule does not override them.
- Ten shades scroll horizontally inside the left panel. Family cards wrap so the names stay readable.
- EAOS-ADMIN-THEME-002 and 002A remain pending owner review.

## 15. Governance

Changelog, current state subsection 5.6.9, and the implementation register record this task as Implementation Complete — Pending Owner Review. It is not accepted.
