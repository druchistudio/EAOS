# EAOS-ADMIN-THEME-002 — Admin Theme Runtime Unification

**Task:** EAOS-ADMIN-THEME-002 — Admin Theme Runtime Unification
**Date:** 4 December 2026
**Status:** Implementation Complete — Pending Owner Review

This report does not accept the work. The owner has not accepted it.

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. No reset, clean, stash, restore, revert, branch switch, commit, or push was made. D1–D10, Theme Definition schema version 1, Theme Profile version 1, the six-preset Admin allowlist, `theme.admin`, and `eaos.admin.visualTreatment.v1` were not rewritten.

## 1. Root cause of each reported issue

1. **The shell did not consume a Theme Definition.** Runtime appearance came from `eaos.studio.adminLayout.preferences.v1` (`themeId` light/dark/studio) and from `buildAdminContextOverrides` / `DARK_SURFACE_OVERRIDES` (`#0f1724`, `#1a2433`). Those colors are not the Theme Definition Dark profile.
2. **Saved Visual Treatment painted the shell.** `useAppliedAdminShell` read `eaos.admin.visualTreatment.v1`. The browser document is slot B, preset `midnight-glow`, mode dark, page `#070b14`. That forced a dark shell even when another appearance was selected.
3. **Configuration A and B were shown as the theme choice.** They are treatment slots. The Admin Theme page also asked for an application and a light/dark treatment mode. That page competed with Theme Designer and with Settings.
4. **Theme Designer preview was a separate provider.** Editing Light or Dark changed the draft and the preview only. The Admin Shell never received that profile, so other pages stayed on the previous appearance.
5. **Shell CSS fixed colors and small type.** `admin-layout.css` painted a primary top bar and used small calculated font sizes. `styles.css` still has hardcoded studio colors. Those rules win wherever an `.admin-layout` rule is not more specific.
6. **Typography scale did not reach every consumer.** The scale existed as a preference. Shared Input, Label, and DataTable use `--eaos-font-body` (primary content). Owner decision 5.6.5 item 4 still leaves full role-to-component mapping as Stage 7. Button already uses `button-text`.

## 2. Architecture

Previous resolution, more than one path:

```mermaid
flowchart TD
  prefs["adminLayout.preferences themeId"] --> overrides["DARK_SURFACE_OVERRIDES"]
  treatment["visualTreatment slot A or B"] --> shellPaint["AppliedAdminThemeProvider"]
  designer["Theme Designer draft"] --> preview["Preview provider only"]
  overrides --> shell["Admin shell regions"]
  shellPaint --> shell
  preview --> previewFrame["Preview frame"]
```

Corrected resolution, one runtime path:

```mermaid
flowchart TD
  context["Trusted Studio application context"] --> settings["Settings: theme id and Light / Dark / System"]
  settings --> catalog["In-memory runtime catalog"]
  catalog --> profile["Resolved Theme Profile"]
  system["prefers-color-scheme"] --> profile
  profile --> provider["One Admin ThemeProvider"]
  provider --> shell["Top bar, sidebar, content, info panel, footer"]
  provider --> pages["Admin pages"]
  provider --> elements["DruChi Elements under that root"]
  designer["Theme Designer draft"] --> draftPreview["Isolated preview"]
  treatment["visualTreatment document"] --> stored["Stored, not the appearance selector"]
```

Configuration A and B stay inside the stored treatment document. They are not Light and Dark. The shell no longer reads the active slot. The browser document still contains slot B `midnight-glow` and was not overwritten. `theme.admin` stayed null in this browser.

## 3. Theme Mode and Theme Selection

The existing Info Panel Settings tab now leads with Appearance:

1. Theme Mode: Light, Dark, System.
2. Admin Theme: a select of theme names. There is no application dropdown.

Changing mode writes `appearanceMode` only. Changing the theme writes `themeDefinitionId` only. The catalog has one theme, `EAOS Admin Default` (`eaos-admin-default`), seeded with `withReadableDarkProfile` so Dark is neutral 900 / 800 rather than the factory light clone. The factory itself was not changed. An unknown stored id falls back to that theme.

System follows `prefers-color-scheme` and updates on the media-query change event. Browser verification emulated dark, then light. The shell moved `#0f172a` then `#f5f7fb` while the theme id stayed `eaos-admin-default`.

The preference key remains `eaos.studio.adminLayout.preferences.v1`. The Settings copy states that this browser value is not a server configuration. The write still keeps the legacy `themeId` field. Dark mode in this session stored `themeId` `light` and `appearanceMode` `dark`. Readers must use `appearanceMode`.

## 4. Admin Theme page

The page is no longer a navigation item, a quick action, or a rendered shell section. `AdminThemeScreen.tsx` remains and the treatment-engine tests still mount it. Those tests still use the application dropdown, Configuration A/B, and the treatment save client. The intro now says the editor stores a Visual Treatment document and does not select the runtime theme.

Required treatment behavior that moved: runtime appearance and theme choice now live in Settings. Treatment authoring, slot storage, and the six-preset allowlist stay on the unmounted editor and in the existing store. No stored treatment value was deleted.

## 5. ThemeProvider and the shell

`AdminLayout` mounts one `ThemeProvider` with `context="admin"`, `mode="applied"`, and the resolved profile. It does not pass `contextOverrides` and does not mount `AppliedAdminThemeProvider`. `data-appearance` is the resolved light or dark profile. `data-runtime-mode` is the user's light, dark, or system choice.

Verified computed values:

| Region | Light | Dark | Fixed geometry |
|---|---|---|---|
| Page background | `#f5f7fb` | `#0f172a` | — |
| Top bar | white / `#0f172a` text | `#1e293b` / white | height 48px |
| Sidebar | `#0f172a` | `#1e293b` | width 248px |
| Cards and info panel | white | `#1e293b` | panel width 320px |
| Footer | `#f1f5f9` | `#0f172a` | height 28px |
| Primary | `#2563eb` | `#2563eb` | — |

Light sidebar stays dark because that is the Light profile's sidebar, not a second theme. Dark is not `#0f1724` or `#1a2433`. Primary stayed `#2563eb` while the prototype store still held its own primary. The nested CMS preview on Components remains a separate provider, which is the existing Admin/CMS isolation demo. Admin pages do not each create a provider.

`data-vt-shell` is no longer set. Later CSS for that attribute is unused. `buildAdminContextOverrides` remains in `admin-preferences.ts` and is not on the runtime path.

## 6. Typography

At scale 1.0, page title computed 20px (`page-header-text`, xl, 1.25rem), navigation 16px (`navigation-text`, md, 1rem), footer 14px (`footer-status-text`, sm, 0.875rem). At scale 1.5 those became 30px, 24px, and 21px. Top bar stayed 48px, sidebar 248px, panel 320px, footer 28px, and icon buttons 32px. Button minimum height stayed 36px. Text-driven controls grow with the line box: a navigation row went from 46px to 58px, and the search label clipped inside the fixed 32px search control. That is the type scale inside fixed chrome, not a scale applied to shell dimensions.

`resolveRole` follows `inheritsFrom` to the root role. Default children match their parents, so the published size matches the role's own size key. A child-only size edit does not change the published variable. That resolver was not changed.

| Consumer | Role | CSS variable | Scale 1.0 result |
|---|---|---|---|
| Page title | `page-header-text` | `--eaos-role-page-header-text-size` | 20px, pass |
| Breadcrumb and top bar | `breadcrumb-text` | `--eaos-role-breadcrumb-text-size` | 14px role, pass |
| Sidebar navigation | `navigation-text` | `--eaos-role-navigation-text-size` | 16px, pass |
| Sidebar group and brand | `navigation-group-text` | `--eaos-role-navigation-group-text-size` | 14px role, pass |
| Info panel title | `panel-title-text` | `--eaos-role-panel-title-text-size` | 18px role, pass |
| Info panel tabs | `tab-text` | `--eaos-role-tab-text-size` | 16px computed, pass |
| Section headings | `section-header-text` | `--eaos-role-section-header-text-size` | 18px role, pass |
| Footer | `footer-status-text` | `--eaos-role-footer-status-text-size` | 14px, pass |
| Shell buttons | `button-text` | `--eaos-button-text-size` | 14px, pass |
| Shell form controls | `input-text` | `--eaos-role-input-text-size` | 16px where the shell rule matches, pass |
| Shell tables | `table-header-text`, `table-cell-text` | `--eaos-role-table-header-text-size`, `--eaos-role-table-cell-text-size` | mapped for `.table-panel` and `.preview-entity` |
| Shared Input, Label, DataTable | primary content | `--eaos-font-body` | 16px on Components. Dedicated role ids are not consumed. Recorded limitation |
| Shared Button | `button-text` | `--eaos-button-text-size` | 14px, pass |

## 7. Files created and modified for this correction

Created:

- `src/clients/web/druchi-studio/src/layout/runtime-theme.ts`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/` screenshots
- this report

Modified:

- `src/clients/web/druchi-studio/src/layout/AdminLayout.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminInfoPanel.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout-context.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-preferences.ts`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/layout/admin-layout.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.test.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/AdminThemeScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx`
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`

No .NET file was changed. The design-token factory, dictionary literals, primitive radii, and shell dimensions 48 / 248 / 76 / 320 / 28 were not changed.

## 8. Automated tests

Studio lint is `tsc --noEmit`. It passed before the suite. The production build then ran `tsc -b` successfully.

Studio tests: 30 files, 237 tests passed. One Theme Builder interaction exceeded the 20-second suite budget under load and passed alone in about 3 seconds. That test now has the same 60-second budget as the shell test. After the compliance-matrix wording sync, `druchi-elements-compliance.test.ts` passed (4 tests).

Production build: `tsc -b` and Vite completed. Output `dist/assets/index-DjFStAk2.js` and `dist/assets/index-DjOpPDfV.css`. Vite reported the existing chunk-size warning. No .NET solution build was run because no .NET file changed.

## 9. Browser verification

Studio at `http://127.0.0.1:5173/`.

| Check | Result |
|---|---|
| Settings order: Theme Mode, then Admin Theme | Pass. No application dropdown |
| Light shell, including panel tabs and content | Pass. Background `#f5f7fb` |
| Dark shell | Pass. Background `#0f172a`, surface `#1e293b` |
| Mode does not change the selected theme | Pass. Theme stayed EAOS Admin Default |
| Theme change does not reset mode | Only one catalog theme, so a second theme could not be selected |
| System follows and updates with the preference | Pass, both dark and light emulation |
| Scale 1.0 readable | Pass. Page title 20px, body and navigation 16px |
| Scale 1.5 type changes, shell chrome fixed | Pass. See section 6 for content-sized control growth |
| Scales 0.8, 1.2, and 2.0 | Not each captured. The same variable path produced 1.0 and 1.5 |
| Theme Designer isolation | Pass. Dark preview `#0f172a` while the shell stayed Light `#f5f7fb` |
| Treatment store and `theme.admin` | Midnight Glow remained. `theme.admin` stayed null |
| Dialogs and menus | Not opened. Native selects were used. `.modal` is mapped in shell CSS |

Evidence:

- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/admin-settings-light.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/admin-light-scale-1.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/admin-dark.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/admin-scale-1-5.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/theme-designer-light.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/theme-designer-light-preview.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002/theme-designer-dark-preview.png`

## 10. Remaining limitations

- The runtime catalog is in memory and contains one theme. A second published theme cannot be selected. Session drafts are not in the catalog, which keeps editing from changing the live shell.
- The design-token factory still clones Light into Dark. Runtime Dark is readable only because the Studio catalog seeds `withReadableDarkProfile`.
- Browser preferences are not server persistence. Publish, archive, immutable versions, and tenant isolation remain blocked. AppConfiguration was not used for theme ownership.
- `AdminThemeScreen` is unrouted, not deleted. Configuration A/B and the application dropdown remain on that editor for the treatment tests.
- `styles.css` still hardcodes studio colors. They lose only where `admin-layout.css` is more specific.
- Shared Input, Label, and DataTable still use `--eaos-font-body`. Full per-role component mapping remains the Stage 7 gap from owner decision 5.6.5 item 4.
- `data-vt-shell` CSS and `DARK_SURFACE_OVERRIDES` remain in the repository and are not on the runtime path.
- Dialogs and dropdown menus were not opened in the browser.
- At a larger type scale, auto-height rows grow with the line box and the fixed 32px search control clips its label.

## 11. Governance

D1–D10 are unchanged. Schema version 1 and profile version 1 are unchanged. The treatment registry, six preset ids, and stored documents were preserved. The compliance matrix now records that ThemeProvider publishes every role variable when an appearance is passed, and that shared controls other than Button still use `--eaos-font-body`.

Changelog, current state section 5.6.7, and the implementation register record this task as Implementation Complete — Pending Owner Review.
