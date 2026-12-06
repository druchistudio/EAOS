# EAOS-ADMIN-THEME-002A — Theme Designer Runtime Theme and Typography Integration

**Task:** EAOS-ADMIN-THEME-002A — Theme Designer Runtime Theme and Typography Integration
**Date:** 4 December 2026
**Status:** Implementation Complete — Pending Owner Review

This report does not accept the work. The owner has not accepted it. EAOS-ADMIN-THEME-003 was not started.

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. No reset, clean, stash, restore, revert, branch switch, commit, or push was made. D1–D10, Theme Definition schema version 1, Theme Profile version 1, the six-preset Admin allowlist, `theme.admin`, `eaos.admin.visualTreatment.v1`, and the prototype token store contract were not rewritten.

## 1. Root cause of Theme Designer runtime theme isolation

The Theme Designer page was already a descendant of the one Admin `ThemeProvider` in `AdminLayout`. It did not mount a second runtime provider, and it did not read Configuration A/B or the Visual Treatment store for appearance.

The editor still looked like a fixed light page because `theme-builder.css` painted the editor chrome with fixed colors:

- Ink `#172033` for text.
- Hint `#3d4d66` for secondary text.
- White `#ffffff` for controls, details, and several surfaces.
- Page-tint `#f5f7fb` for shade rows.

Those rules were more specific than the shared Button and input classes, so toolbar buttons stayed white with dark ink in both Light and Dark. The page heading outside `.admin-theme-editor` already followed the shell. The preview `ThemeProvider` is inside `.admin-theme-preview` only. CSS variables inherit downward, so that provider did not paint the editor. The isolation problem was the fixed editor stylesheet, not a missing provider.

## 2. Root cause of typography scale not reaching the editor

The shell already publishes `--eaos-type-scale` and `--eaos-role-{id}-*` from the resolved runtime profile, with the Settings scale applied once. The Theme Designer stylesheet did not read those variables. It set fixed sizes such as `0.875rem` and `0.8125rem` on headings, labels, hints, and controls. Changing the runtime scale therefore changed other Admin pages and left the editor type unchanged. The draft `#type-scale` control only updated the in-memory draft, which is the correct ownership, but the editor had no path to the runtime scale.

## 3. Files created and modified

Created:

- `src/clients/web/druchi-studio/src/theme-builder/theme-builder-runtime.test.tsx`
- `docs/governance/reports/EAOS-ADMIN-THEME-002A-RUNTIME-INTEGRATION-REPORT.md`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/` screenshots

Modified:

- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.css`
- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`

No second runtime resolver, preference field, token dictionary, or Theme Definition schema was added.

## 4. Provider-tree changes

The runtime path is unchanged:

`Admin Runtime Settings → Runtime Theme Resolver → Resolved Theme Profile → Admin ThemeProvider → Admin Shell and Theme Designer`

`AdminLayout` still mounts one `ThemeProvider` with `context="admin"` and `mode="applied"`. `ThemeBuilder` does not wrap itself in a provider. The only nested `ThemeProvider` remains inside `Preview`, around the preview body, and is a descendant of `.admin-theme-preview`. The editor, toolbar, and prototype section are siblings of that preview, not descendants of it. Tests lock exactly two `[data-theme=admin]` roots when the designer is mounted, and the nested root does not contain `.admin-theme-editor`.

## 5. CSS and semantic token corrections

`.admin-theme-editor` and `.studio-prototype-tokens` now use the variables the shell already publishes:

| Purpose | Variable |
|---|---|
| Editor surface | `--color-surface` |
| Page and grouped shade background | `--color-background` |
| Main text | `--color-foreground` |
| Secondary text, hints, warnings | `--color-muted-foreground` |
| Control border | `--color-border`, falling back to `--color-input` |
| Focus | `--color-focus` |
| Selected navigation | `--color-primary` and `--color-primary-foreground` |
| Hover | `color-mix` of foreground into surface |

`color-scheme` follows `.admin-layout[data-appearance]`. Control min-height stays 36px. Disabled controls use opacity 0.55. Shared Button variants are no longer restyled with a white background, so primary, secondary, outline, and ghost follow the runtime theme. Validation issues use foreground text. The token contract does not publish error, warning, or success CSS variables, so those names were not invented. The preview frame border uses `--color-border`. Preview interior colors stay inline draft colors. Fixed `#172033` and `#3d4d66` are gone. Role sizes are not wrapped in `calc()`.

## 6. Typography role mapping

The Theme Designer chrome reads the already-scaled role variables. It does not apply `typographyScale` again.

| Theme Designer content | Role variable |
|---|---|
| Page title | `page-header-text`, from `.page-heading h1` in `admin-layout.css` |
| Page description | `page-description-text`, from `.page-heading p` |
| Section headings (`h2`, `h3`) | `section-header-text` |
| Section descriptions | `section-description-text` on `.editor-section-copy` |
| Field labels | `form-label-text` |
| Inputs, selects, and HEX fields | `input-text` |
| Helper text, status, and warnings | `helper-text` |
| Section navigation | `tab-text` |
| Toolbar buttons | `button-text`, from the shared Button |
| Validation messages | `helper-text` size, foreground color |
| Prototype summary | `section-header-text` |
| Prototype copy | `secondary-content-text` |
| Prototype fields | `input-text` |
| Typography sample | Draft role metrics and the draft scale, inline. This is the exception |

The draft `#type-scale` control writes the draft profile only. Settings `typographyScale` writes `eaos.studio.adminLayout.preferences.v1` and updates `--eaos-type-scale` on the shell. Browser check: runtime scale 1.5 left the page title at 30px while the draft slider at 1.2 sized the sample at 24px. The preference stayed `typographyScale` 1.5. `theme.admin` stayed null.

## 7. Test results

`src/theme-builder/theme-builder-runtime.test.tsx` covers:

1. Editor CSS uses runtime color and role variables and does not scale a role variable twice.
2. The editor is inside the shell provider. A Dark draft preview stays on `#0f172a` while the Light shell stays on `#f5f7fb`. Publish stays disabled. `theme.admin`, the treatment store, and the prototype primary stay unchanged.
3. A Dark shell at scale 1.5 keeps a Light preview on `#f5f7fb`. Moving the draft scale to 1.2 does not change `--eaos-type-scale`, the form-label size, or the stored preference. Exactly two admin theme roots exist, and the nested one is the preview.

Studio lint is `tsc --noEmit` and passed. The Studio suite passed: 31 files, 240 tests. The existing Theme Builder session tests passed in that suite, including draft preview isolation and the prototype store.

## 8. Typecheck, lint, and production build

From `src/clients/web/druchi-studio` on the final tree:

- Lint (`tsc --noEmit`): passed.
- Test (`vitest run`): 31 files, 240 tests, passed.
- Production build (`tsc -b && vite build`): passed.
  - `dist/assets/index-CRaIH09l.css` — 59.35 kB
  - `dist/assets/index-DaB5EQAe.js` — 518.34 kB
- The existing Vite chunk-size warning remains. No .NET solution build was run.

## 9. Browser verification

Studio at `http://127.0.0.1:5173/`, Theme Designer. Shell geometry stayed 48px top bar and 248px sidebar at every scale.

| Runtime | Draft editing | Draft preview | Editor | Preview |
|---|---|---|---|---|
| Light, scale 1 | Light | Light | Page `#f5f7fb`. Editor surface white, text `#0f172a`. Title 20px, section heading 18px, input 16px, hint 14px. Selected section `#2563eb` with white text. | `#f5f7fb` |
| Light | Dark | Dark | Runtime caption stayed mode light. Shell background stayed `#f5f7fb`. | `#0f172a`, text `#ffffff` |
| Dark, scale 1 | Light | Light | Page `#0f172a`. Editor surface `#1e293b`, text white, hint `#cbd5e1`. | `#f5f7fb` |
| Dark | Dark | Dark | Editor surface and controls stayed dark. Edit Dark selected. | `#0f172a`, text `#ffffff` |

Semantic HEX fields in Dark: value `#2563eb`, surface `#1e293b`, text white. Validation in Dark: "No blocking errors" and the active-step warnings were readable, and the contrast table stayed on the editor surface. The prototype section in Dark used the same surface and white text. Its values stayed Primary `#2563EB`, Accent `#14B8A6`, Surface `#FFFFFF`, Background `#F5F7FB`. `eaos.studio.themeTokens.prototype.v1` was not changed by theme editing. `theme.admin` stayed null. The treatment document remained in `eaos.admin.visualTreatment.v1`.

Runtime scale on the Theme Designer page, Dark shell, shell geometry unchanged:

| Scale | Page title | Section heading | Input | Hint |
|---|---|---|---|---|
| 0.8 | 16px | 14.4px | 12.8px | 11.2px |
| 1.0 | 20px | 18px | 16px | 14px |
| 1.2 | 24px | 21.6px | 19.2px | 16.8px |
| 1.5 | 30px | 27px | 24px | 21px |

Text stayed readable at each scale. After verification, the browser preference was restored to Light at scale 1.0.

## 10. Screenshots

- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-light-draft-light.png` — scale 1.0
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-light-draft-dark.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-dark-draft-light.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-dark-draft-dark.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-scale-1-5.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-dark-semantic-fields.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-dark-validation.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002A/designer-runtime-dark-prototype.png`

## 11. Remaining limitations

- One in-memory runtime theme, `EAOS Admin Default`. No server persistence, publish, archive, or catalogue.
- The design-token factory still clones Light into Dark. The runtime seed still uses the existing readable Dark overlay. That factory was not changed.
- `AdminThemeScreen` stays unrouted for treatment tests. It does not select the runtime theme.
- `styles.css` still contains hardcoded Studio colors. Admin layout and Theme Designer rules win on the designer page.
- Shared Input, Label, and DataTable outside this page still use `--eaos-font-body`. Full role-to-component mapping remains Stage 7.
- Error, warning, and success are not CSS variables. Validation text uses foreground and muted foreground.
- The Dark profile's `input` semantic is still the light border `#d5deea`. Control borders use `--color-border` (`#334155` in Dark) so the chrome follows the runtime border.
- Content-sized line boxes grow with the scale. Shell heights and widths do not.
- The preview's nested ThemeProvider is the one allowed second admin root. It is scoped to the preview.
- Browser preferences are this-browser only. They are not a server save.

## 12. Governance record updates

- `docs/governance/EAOS-CHANGELOG.md` — 4 December 2026 entry for EAOS-ADMIN-THEME-002A.
- `docs/governance/EAOS-CURRENT-STATE.md` — subsection 5.6.8.
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md` — new row in section 9.

Status remains **Implementation Complete — Pending Owner Review**. EAOS-ADMIN-THEME-002 is also still pending owner review. Neither item is accepted.
