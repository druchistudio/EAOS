# EAOS-RPT-DEV-004-WORKSPACE-UX-CORRECTION

**Task:** EAOS-DEV-004 — Workspace UX Correction  
**Date:** 6 December 2026  
**Status:** Submitted for owner review. Not owner-accepted.  
**Branch:** uncommitted work preserved. No commit and no push.

## 1. Initial defect analysis

The shared `WorkspaceShell` rendered workspace metadata above the entity fields: the title "Entity workspace", Close workspace, a tab strip, the breadcrumb `Workspace / {title}`, an operation caption (`create` or `edit`), the information-bar identity string, and the caption "Primary actions stay available." Save actions sat above the form. The form region had no `min-height: 0` or `overflow: auto`, so a long form grew the page instead of scrolling inside the viewport. Studio entity type used hardcoded sizes in `styles.css` (about 10–13px) that overrode the role tokens when the workspace route was outside `AdminLayout`. Button variants were only `default`, `secondary`, `outline`, and `ghost`. Save used the primary fill and Cancel used ghost or a secondary class. "Create and Add Another" mutated the same form record instead of closing it and opening a fresh create.

## 2. Shared layout changes

`WorkspaceShell` no longer paints the workspace title, breadcrumb, tab strip, operation caption, or information-bar text in the form body. Presentation metadata is not deleted. `data-information-bar` stays on the form host when the metadata mode is not hidden, without the entity-id string. Multiple forms stay independent through `EntityWorkspaceManager`. When more than the empty state is open, `WorkspaceSwitcher` is the visible control. It has no "Open forms" or "Tab Bar" caption. Close workspace remains a shell control outside the scrolling form, separate from Cancel and from Close on the current form.

## 3. Scrolling implementation

The workspace is a flex column with `min-height: 0` and `overflow: hidden`. Fill, fullscreen, and maximized layouts use `height: 100dvh`. `.eaos-forms` is `flex: 1`, `min-height: 0`, and `overflow: auto`. The action footer is a sibling after that region, so it is not inside the scrollport. Bottom padding on the footer includes `env(safe-area-inset-bottom)`. No per-form fixed height was added.

## 4. Typography token corrections

The dedicated `/models/workspace` route is wrapped in `ThemeProvider` with the same admin appearance the studio shell already stores. Form labels, inputs, section headings, table text, helper text, and alerts inside `.eaos-form-host` use the existing `--eaos-role-*` variables. The global type scale was not changed. Hardcoded sizes in the studio stylesheet lose to these host rules. Admin was measured live. CMS uses the same token keys; a CMS page was not opened in the browser.

## 5. Footer implementation

`EntityFormToolbar` is the shared footer (`eaos-action-footer`, `role="toolbar"`). It renders Save, Save and Close, Save and New (create only), and Cancel. The authoring form no longer has its own Save Entity and Cancel row. Field dialogs remain popups.

## 6. Action lifecycle

- Save calls the existing save pipeline, clears dirty state, publishes `record.saved`, and leaves the form open.
- Save and Close saves, then removes only that form. A failed save throws before removal and the error stays on the form.
- Save and New validates and saves. On failure the current create form and its values remain. On success it publishes the saved event, removes that form, and opens a new create in the same workspace. The new form keeps the owning plugin id and does not copy the previous draft fields. It does not open another browser tab or native window. Edit does not show this action.
- Cancel and the form Close control close only the current form and use the existing unsaved-changes dialog.
- Close workspace still uses `requestCloseWorkspace` and does not run when one form is closed.

## 7. Shared button contract

`DruChiElementVariant` adds `success` and `danger`. They read `--color-success` / `--color-success-foreground` and `--color-danger` / `--color-danger-foreground`. Canonical values are `#117335` and `#fb0404`, both with white foreground, taken from the existing theme-profile status colours. Hover and active mix that fill toward black. Disabled stays the shared opacity contract. Primary, secondary, outline, and ghost are unchanged. The profile `destructive` token is still not a public variant.

Migrated to this contract: workspace footer and unsaved-change dialogs, field Save/Cancel, application and plugin save/cancel, configuration save/cancel, theme save actions, and the tenant sample Save button. Buttons that are not save or cancel actions were left on their existing variants.

## 8. Files created and modified

Created:

- `src/shared/frontend/entity-workspace/src/workspace-ux.test.tsx`
- `docs/implementation/EAOS-DEV-004/EAOS-RPT-DEV-004-WORKSPACE-UX-CORRECTION.md`

Modified, shared:

- `src/shared/frontend/entity-workspace/src/ui/shell.tsx`
- `src/shared/frontend/entity-workspace/src/workspace/manager.ts`
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/shared/frontend/design-tokens/src/contract.ts`
- `src/shared/frontend/design-tokens/src/theme-profile.ts`
- `src/shared/frontend/design-tokens/src/theme-definition.ts`

Modified, Studio and tenant hosts:

- `src/clients/web/druchi-studio/src/platform/StudioAuthoringWorkspace.tsx`
- `src/clients/web/druchi-studio/src/platform/StudioAuthoringWorkspaceRoute.tsx`
- `src/clients/web/druchi-studio/src/platform/EntityAuthoring.tsx`
- `src/clients/web/druchi-studio/src/platform/PlatformWorkbench.tsx`
- `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/AdminThemeScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/StudioTreatmentScreen.tsx`
- `src/clients/web/application/src/shell/ThemeWorkspace.tsx`

Tests and docs listed in the governance records were updated with these results.

## 9. Automated test results

| Suite | Result | Notes |
|---|---|---|
| `@eaos/entity-workspace` | 22 passed | Includes scroll structure, footer variants, Save and New success, and Save and New failure. jsdom does not measure a real viewport. |
| `@eaos/druchi-studio` full run | 339 passed, 1 failed | The failure was the compliance-matrix snapshot after a documentation appendix. |
| Compliance matrix re-run | 4 passed | The matrix source and markdown now match. |
| `@eaos/application` alone | 18 passed | Two tests timed out at 5s when this suite ran beside Studio. The workspace assertion passed in that parallel run. Isolated rerun passed. |
| Studio, entity-workspace, and application typecheck | Passed | |
| Studio and application production builds | Passed | |

Field popup tests in the platform workbench still pass, including the re-run of the local field-edit test after Cancel moved to the footer.

## 10. Platform verification

Live browser, 6 December 2026, `http://127.0.0.1:5173/models` then the existing tab `http://127.0.0.1:5173/models/workspace`. New Entity opened in that named workspace tab. Chrome DevTools measurements:

- Form region `overflow: auto`, client height 761, scroll height 1300.
- Footer is not inside the form region. Footer top equals the form region bottom (845). Viewport height 906. After `scrollTop` 539 the design preview ends at 821, above the footer, and the footer stays at the viewport bottom.
- Save background `rgb(17, 115, 53)`, foreground white, variant `success`. Cancel background `rgb(251, 4, 4)`, foreground white, variant `danger`.
- Admin theme. `--color-success` is `#117335`. `--color-danger` is `#fb0404`.
- Label size 16px. Section heading 18px.
- No breadcrumb, tab list, "Entity workspace" text, operation caption, or "Primary actions stay available."

A screenshot was not captured because the Grok Build window was minimized and could not paint a frame. These figures come from the live page, not from jsdom. Tauri and Capacitor were not launched. A physical mobile safe area was not measured. A CMS-themed page was not opened; both contexts are in the token dictionary and the button tests render Admin and CMS providers.

## 11. Acceptance matrix

| ID | Result | Evidence |
|---|---|---|
| WUX-001 | Pass | Live page has no "Entity workspace" text. The region name remains for accessibility. |
| WUX-002 | Pass | Close workspace is a shell control outside the form body, not a form field. |
| WUX-003 | Pass | No tab-bar description and no tab strip in the form. |
| WUX-004 | Pass | No breadcrumb in the live page or in the shell tests. |
| WUX-005 | Pass | The authoring form no longer repeats "New Entity" as a heading. |
| WUX-006 | Pass | The operation caption is not rendered. |
| WUX-007 | Pass | Live form scrolls (1300 inside 761). |
| WUX-008 | Pass | Footer stayed at the viewport bottom after scrolling. |
| WUX-009 | Pass | Preview bottom 821, footer top 845. |
| WUX-010 | Partial | Safe-area padding is in the shared CSS. No device inset was measured. |
| WUX-011 | Pass | Host rules use the existing role variables. |
| WUX-012 | Pass | Live label 16px, heading 18px. |
| WUX-013 | Partial | Admin measured live. CMS uses the same published tokens. A CMS page was not opened. |
| WUX-014 | Pass | Live footer has all four actions on create. |
| WUX-015 | Pass | Caption is Save and New. |
| WUX-016 | Pass | Existing save test leaves the form open. |
| WUX-017 | Pass | Save and Close removes only the saved form. |
| WUX-018 | Pass | `workspace-ux` test replaces the draft and keeps values when save fails. |
| WUX-019 | Pass | Dirty Cancel still opens the unsaved dialog. |
| WUX-020 | Pass | Form Close uses the same dirty confirmation and does not close the workspace. |
| WUX-021 | Pass | Live Save fill `#117335`, white text. |
| WUX-022 | Pass | Live Cancel fill `#fb0404`, white text. |
| WUX-023 | Pass | Variants are on the shared Button and documented in DTS-177 and DTS-179. |
| WUX-024 | Pass | New Entity arrived in the existing `/models/workspace` tab. |
| WUX-025 | Pass | Shell and Studio tests keep the other form when one closes. |
| WUX-026 | Pass | Add Field dialog still opens and saves in the workbench test. |
| WUX-027 | Pass | Entity-workspace 22 passed. Studio authoring tests passed inside the full run. |
| WUX-028 | Pass | Studio 339 passed plus the matrix re-run. Application 18 passed alone. |
| WUX-029 | Pass | Typechecks and both production builds passed. |
| WUX-030 | Pass | This report and the governance records. Not owner-accepted. |

## 12. Outstanding issues

- White text on `#fb0404` was required by this task. Relative-luminance contrast for that pair was not certified.
- Mobile safe-area, Tauri SDI, and Capacitor were not exercised on a device or native shell.
- CMS theme resolution was not opened in a browser.
- A screenshot frame could not be captured while the Grok Build window was minimized. The measurements above are from the live document.
- The visible form switcher replaces the tab strip. Keyboard arrow movement between tabs was removed with the tab strip. The select remains keyboard operable.
