# EAOS-VISUAL-TREATMENT-001 — Implementation Report

**Status:** Implementation Complete — Pending Owner Review  
**Date:** 4 December 2026  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046` (`dev-003 pahse1`)  
**This report is not owner acceptance.**

No branch switch, commit, push, reset, clean, stash, or discard was performed. Existing uncommitted work was left in place.

## 1. What was implemented

DruChi Studio and Admin Theme Designer now share one typed visual-treatment schema and one runtime renderer. Studio can select a gallery element, apply a preset, edit the treatment, see the card update, save a custom preset, and apply that preset to another element. Admin Theme Designer can choose an approved preset for Configuration A or B, preview it on a representative admin dashboard, switch light and dark, and save that theme in this browser. The two stores do not write each other, and neither writes the Theme Designer token store or the admin layout preference store.

CSS is generated from validated numbers and colors. The inspector does not accept a CSS string, a URL, or an expression. Existing Button, DataTable, Input, and Select components keep their previous DOM when no treatment is supplied.

## 2. Files changed

Shared engine, new:

- `src/shared/frontend/ui/src/treatment/types.ts`
- `src/shared/frontend/ui/src/treatment/color.ts`
- `src/shared/frontend/ui/src/treatment/defaults.ts`
- `src/shared/frontend/ui/src/treatment/validate.ts`
- `src/shared/frontend/ui/src/treatment/render.ts`
- `src/shared/frontend/ui/src/treatment/presets.ts`
- `src/shared/frontend/ui/src/treatment/permissions.ts`
- `src/shared/frontend/ui/src/treatment/persistence.ts`
- `src/shared/frontend/ui/src/treatment/host.tsx`
- `src/shared/frontend/ui/src/treatment/surface.tsx`
- `src/shared/frontend/ui/src/treatment/index.ts`

Studio screens, new:

- `src/clients/web/druchi-studio/src/visual-treatment/treatment-screen.css`
- `src/clients/web/druchi-studio/src/visual-treatment/money.ts`
- `src/clients/web/druchi-studio/src/visual-treatment/AnalyticsCard.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/TreatmentInspector.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/StudioTreatmentScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/AdminThemeScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx`

Existing files, modified:

- `src/shared/frontend/ui/package.json` — added the `./treatment` subpath export.
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/data-table.tsx`
- `src/shared/frontend/ui/src/data-table-types.ts`
- `src/shared/frontend/ui/src/input.tsx`
- `src/shared/frontend/ui/src/select.tsx`
- `src/clients/web/druchi-studio/src/App.tsx` — added Visual Studio and Admin Theme navigation.

The `@eaos/ui` public barrel was not given new runtime exports. `@eaos/design-tokens` was not changed. No server project was changed.

## 3. Public API

The treatment engine is imported from `@eaos/ui/treatment`. The main `@eaos/ui` export list is unchanged.

Button, DataTable, Input, and Select accept optional `treatment`, `treatmentMode`, `treatmentViewport`, and `treatmentPage`. When `treatment` is absent or invalid, those components render the previous tree and do not add `data-vt` or a treatment style tag.

`Surface` renders a treated `div`, `button`, or `section`. `renderTreatment` returns CSS variables for one scope. `validateTreatment` returns a cleaned definition or issues. `readTreatmentDocument` and `writeTreatmentDocument` persist schema version 1.

## 4. Treatment presets

Studio catalogue, twelve presets: `glass-neon`, `aurora`, `frosted-glass`, `soft-neumorphic`, `inset-neumorphic`, `gradient-pro`, `midnight-glow`, `minimal-elevation`, `crystal`, `aurora-mesh`, `enterprise-minimal`, `soft-light`.

The gallery shows ten of those plus a Reuse target that starts as `enterprise-minimal`.

Admin may select: `enterprise-minimal`, `soft-light`, `minimal-elevation`, `frosted-glass`, `midnight-glow`, `gradient-pro`. The admin inspector does not offer mesh, arbitrary glow authoring, neumorphism, or decoration controls. An approved preset may still carry the glow or lift that belongs to that preset.

## 5. Studio integration

Visual Studio is a page in the existing admin shell, under the Admin `ThemeProvider`. The gallery cards use one sample, `₹12,48,600`. Selecting a card loads it in the inspector. Surface, border, shadow, glow, decoration, and interaction edits update that card. Undo and redo cover a gesture. A named preset is stored on the studio document and can be applied to the Reuse target. Light, dark, compact, regular, and wide change how the same definition is resolved.

## 6. Admin Theme Designer integration

Admin Theme is a separate page. It previews a dashboard with the existing Button, DataTable, Input, and Select, plus treated surfaces for the sidebar, panels, and chart. Configuration A starts as Enterprise Minimal. Configuration B starts as Midnight Glow. Page background is a validated color on the preview canvas. It is not written into the shell theme tokens. The dialog control opens a treated surface. It is not a focus-trap modal. Escape closes it.

## 7. Persistence

| Store | Key |
| --- | --- |
| Studio treatments | `eaos.studio.visualTreatment.v1` |
| Admin theme | `eaos.admin.visualTreatment.v1` |
| Theme Designer tokens, unchanged | `eaos.studio.themeTokens.prototype.v1` |
| Admin layout preferences, unchanged | `eaos.studio.adminLayout.preferences.v1` |

Schema version is 1. A document with another version, or with the wrong context, is replaced by that context's default. A studio document does not keep admin settings. An admin document does not keep studio elements. The structured definition is stored. Serialized CSS is not the source of truth.

In the running browser, Save theme wrote the admin key with schema 1, context `admin`, active slot B, mode `dark`, preset `midnight-glow` on slot B, and `enterprise-minimal` on slot A. The studio key, the theme-token key, and the layout key were still present and were not replaced by that save.

## 8. Tests and build results

Executed and passed during this implementation:

- `@eaos/druchi-studio` Vitest: 26 files, 201 tests passed. This includes the new treatment tests and the existing DEV-003, layout, and platform tests.
- `@eaos/application` Vitest: 4 files, 15 tests passed.
- `pnpm typecheck` passed.
- `pnpm lint` passed.
- `pnpm build` passed for the application and studio production builds.

Not executed: .NET tests. This task did not change server code, and the root package has no test script that runs them.

Visual behavior verified in the running Studio at `http://127.0.0.1:5173/`: gallery, live inspector opacity change, dark gallery, Admin Theme Designer in light Enterprise Minimal, and the same dashboard in dark Midnight Glow after switching to Configuration B. The shell token colors did not change when the admin preview changed.

## 9. Browser launch

```powershell
pnpm --filter @eaos/druchi-studio dev
```

Open `http://127.0.0.1:5173/`. Vite is configured with `strictPort` on 5173. During this verification the server was already running, so a second start did not bind. Use Visual Studio and Admin Theme in the sidebar.

## 10. Screenshot locations

Captured from the running application at `http://127.0.0.1:5173/` and stored in `docs/governance/reports/evidence/EAOS-VISUAL-TREATMENT-001/`. These files replace the earlier captures, which were clipped by the narrow browser preview. Each image is the full layout width, so the gallery, inspector, and dashboard are not cut off at the right edge:

| File | What it shows |
| --- | --- |
| `01-treatment-preset-gallery.png` | Visual Studio gallery |
| `02-glass-neon-light.png` | Glass Neon on the light canvas, with DruChi Studio |
| `02-glass-neon-dark.png` | Glass Neon, Aurora, Frosted Glass, and Gradient Pro in dark mode |
| `03-gradient-glow-and-neumorphic.png` | Frosted Glass, Soft Neumorphic, Inset Neumorphic, Gradient Pro, and Midnight Glow |
| `05-live-treatment-inspector.png` | Inspector on Glass Neon: glass surface, opacity 0.62, blur 16px |
| `06-admin-theme-designer-light.png` | Light admin dashboard, Configuration A |
| `06-admin-theme-controls.png` | Dashboard form, Enterprise Minimal controls, and the restricted inspector |
| `08-admin-dashboard-dark.png` | Dark Configuration B dashboard, Midnight Glow |

## 11. Known limitations

- Light Glass Neon is pale. The dark-glass fill is covered by a light highlight and orb, so the neon rim is faint on the light canvas. Dark mode shows the border and glow clearly.
- The admin dialog is a preview surface. It does not trap focus.
- Admin treatment does not restyle the Studio shell. Shell colors stay on the Admin `ThemeProvider` tokens.
- Form and table capabilities remove blur, glow, mesh, and gradient borders that those components cannot render, and they report a warning.
- Noise is a fixed SVG data URI, not a user-supplied URL.
- Persistence is this browser only. There is no backend API.
- Theme Designer brand tokens remain a separate prototype store.

## 12. Remaining work

Owner review of the running UI. This report does not mark the work accepted. No commit or push was made.
