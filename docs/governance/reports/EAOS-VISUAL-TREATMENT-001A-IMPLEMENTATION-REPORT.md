# EAOS-VISUAL-TREATMENT-001A — Implementation Report

**Status:** Implementation Complete — Pending Owner Review  
**Date:** 4 December 2026  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046` (`dev-003 pahse1`)  
**This report is not owner acceptance.**

No branch switch, commit, push, reset, clean, stash, or discard was performed. Existing uncommitted work was left in place. This remediation extends EAOS-VISUAL-TREATMENT-001. It does not replace that report.

## 1. Defects fixed

Glass Neon on a light page kept its glass fill, cyan-to-violet gradient border, and cyan glow, and the heading, metric, supporting text, and icons are readable. Two defects were involved. The light patch raises the dark glass opacity to 0.9 and reduces the white highlight and orb. Separately, a solid color followed by `padding-box` is not a valid CSS background image, so the browser dropped the whole background and the white text sat on the light canvas. The fill is now emitted as `linear-gradient(rgba(11, 18, 32, 0.9), rgba(11, 18, 32, 0.9)) padding-box`. Dark Glass Neon keeps the same glass, border, and a stronger cyan glow at opacity 0.78.

Treated DataTable rows no longer use the default white surface class. Header, body, hover, selected, search, and pagination colors come from the treatment text and fallback background. In the running dark Midnight Glow dashboard the body cells painted `#0b1020` with text `#f8fafc`. The light Enterprise Minimal table stays light. An untreated table still uses the previous white surface class. Sorting, filtering, selection, pagination, and the public DataTable props are unchanged.

The saved admin theme is applied to the DruChi Studio admin shell. Page background, sidebar, active navigation, top bar, content, cards, panels, and the status bar use the treatment variables. `--color-primary` stayed `#2563eb`. With no admin document stored, the shell keeps its previous appearance. The Admin Theme Designer and the shell read the same `eaos.admin.visualTreatment.v1` document.

The admin preview dialog is a modal. It has `role="dialog"`, `aria-modal="true"`, and an accessible name. Opening it moves focus to Close, marks the page `inert`, and keeps later focus inside the dialog. Escape closes it and returns focus to Open dialog. That keyboard path is covered by the Studio test. The running capture shows the dialog open, named "Record receipt", with Close focused and the page inert.

## 2. Files changed

New:

- `src/shared/frontend/ui/src/treatment/applied-admin.tsx`

Modified:

- `src/shared/frontend/ui/src/treatment/render.ts`
- `src/shared/frontend/ui/src/treatment/presets.ts`
- `src/shared/frontend/ui/src/treatment/persistence.ts`
- `src/shared/frontend/ui/src/treatment/index.ts`
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/data-table.tsx`
- `src/shared/frontend/ui/src/input.tsx`
- `src/shared/frontend/ui/src/select.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminLayout.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/visual-treatment/AdminThemeScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-screen.css`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx`

`@eaos/design-tokens` was not changed. The `@eaos/ui` public barrel was not given new runtime exports. No server project was changed. The tenant application client was not changed.

## 3. Admin shell behavior

Precedence for Button, Input, Select, and DataTable is: an explicit `treatment` prop, then an admin component override for that kind, then the active application treatment, then no treatment. The shell paints only when `eaos.admin.visualTreatment.v1` exists. Invalid JSON or a document that is not schema version 1 is replaced by the admin default before it is applied. A failed render leaves the shell on the canonical theme.

The shell scope is the active slot's panel override, or the slot treatment when there is no panel override. CSS variables are written on `.admin-layout[data-vt-shell]`. They do not replace the ThemeProvider token variables. Changing the admin theme does not write `eaos.studio.visualTreatment.v1`, `eaos.studio.themeTokens.prototype.v1`, or `eaos.studio.adminLayout.preferences.v1`.

In the running Studio, Configuration A / Enterprise Minimal / light set the shell to `admin-enterprise-minimal` with page `#f5f7fb`. Configuration B / Midnight Glow / dark set the shell to `admin-midnight-glow` with page `#070b14`. The Overview page then showed that same shell. The Theme Designer token key was still present.

The tenant application at port 5174 does not use the admin ThemeProvider. It was not restyled. That remains the boundary of this integration.

## 4. Persistence

| Store | Key | Written by this theme |
| --- | --- | --- |
| Studio treatments | `eaos.studio.visualTreatment.v1` | No |
| Admin theme | `eaos.admin.visualTreatment.v1` | Yes |
| Theme Designer tokens | `eaos.studio.themeTokens.prototype.v1` | No |
| Admin layout preferences | `eaos.studio.adminLayout.preferences.v1` | No |

Schema version remains 1. Saving from Admin Theme Designer writes the admin key and dispatches `eaos-admin-treatment-change`, which the shell listens for. A reload reads the same key. There is no AppConfiguration field, API, or database table for visual treatments. AppConfiguration remains a separate store. Browser persistence is the implemented behavior. Server persistence is still a production requirement and was not invented here.

## 5. Tests and build results

Executed and passed after the final renderer fix:

- `@eaos/druchi-studio` Vitest: 26 files, 207 tests passed.
- `@eaos/application` Vitest: 4 files, 15 tests passed.
- `pnpm typecheck` passed.
- `pnpm lint` passed.
- `pnpm build` passed. Application production build and Studio production build both completed.

Not executed: .NET tests. This remediation did not change server code.

The new or extended Studio tests cover light and dark Glass Neon output, treated versus untreated DataTable cells, shell application and token isolation, missing and invalid admin documents, and dialog focus, Tab containment, Escape, and focus return. The screenshots below are the visual check. The unit tests do not by themselves establish the painted result.

## 6. Browser launch

The Studio dev server was already running:

```powershell
pnpm dev
```

That command runs `pnpm --filter @eaos/druchi-studio dev`. Vite is `strictPort` on 5173. This verification used `http://localhost:5173/`. `http://127.0.0.1:5173/` is the same server. Visual Studio and Admin Theme are in the sidebar. Overview shows the actual admin shell.

## 7. Screenshot locations

Captured from the running Studio and stored in `docs/governance/reports/evidence/EAOS-VISUAL-TREATMENT-001A/`. Each image is 1560 pixels wide, which is the full laid-out width. Taller pages are stitched from viewport slices. The earlier EAOS-VISUAL-TREATMENT-001 images are not evidence for this remediation.

| File | Size | What it shows |
| --- | --- | --- |
| `01-glass-neon-light.png` | 1560×1077 | Visual Studio gallery. Glass Neon is dark glass with white text, a cyan-to-violet border, and a cyan glow on the light canvas. |
| `02-glass-neon-dark.png` | 1560×1077 | The same gallery in dark mode. |
| `03-admin-dashboard-light.png` | 1560×1177 | Admin Theme Designer, Configuration A, Enterprise Minimal, light. Includes the dashboard, form, buttons, and table. |
| `04-admin-dashboard-dark.png` | 1560×1177 | Configuration B, Midnight Glow, dark. The shell and dashboard use that theme. |
| `05-admin-shell-light.png` | 1560×963 | Overview with the saved light Enterprise Minimal theme on the real admin shell. |
| `06-admin-shell-dark.png` | 1560×963 | Overview with the saved dark Midnight Glow theme on the real admin shell. |
| `07-datatable-light.png` | 1560×900 | Light Enterprise Minimal DataTable, fully inside the frame. |
| `08-datatable-dark.png` | 1560×900 | Dark Midnight Glow DataTable. Body rows are dark, not white. |
| `09-accessible-dialog.png` | 1560×900 | Record receipt dialog open. Close has focus and the page behind it is inert. |

## 8. Known limitations

- Noise is still a fixed SVG data URI.
- Form and table capabilities still remove blur, glow, mesh, and gradient borders those components cannot render, and they report a warning.
- The dialog is a focus-trapped preview modal. It is not a window-manager dialog library.
- Persistence is this browser only.
- The tenant application shell is outside the admin theme.
- Theme Designer brand tokens remain a separate prototype store.

## 9. Remaining work

Owner review of the running UI. This report does not mark the work accepted. No commit or push was made. A production persistence API for visual treatments is not part of this remediation.
