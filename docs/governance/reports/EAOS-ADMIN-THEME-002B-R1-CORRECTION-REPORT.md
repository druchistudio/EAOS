# EAOS-ADMIN-THEME-002B-R1 — Theme Designer corrections

**Task:** EAOS-ADMIN-THEME-002B-R1 — Theme Designer Cleanup and Final Acceptance Corrections
**Parent:** EAOS-ADMIN-THEME-002B
**Status:** Implementation Complete — Pending Owner Review
**This is not owner acceptance.**

The parent workbench report is unchanged. Branch `feature/EAOS-PRODUCT-001`. No reset, clean, stash, restore, revert, branch switch, commit, or push was made.

## 1. Studio prototype section removal

Theme Designer now renders only `ThemeBuilder`. The Studio shell prototype section is gone: heading, explanatory text, Primary, Accent, Surface, and Page background editors, corner radius, font family, and Reset to defaults. The `leading` injection point and the prototype-only CSS were removed, so the section cannot be attached from the page.

`App` still reads `eaos.studio.themeTokens.prototype.v1` once and passes those tokens into `AdminLayout`. That keeps the legacy studio slot available to `buildAdminContextOverrides`. Theme Designer has no setter for that store, and `App` no longer writes the key on load or on edit.

## 2. Prototype storage preserved

Opening Theme Designer, renaming the draft, and changing a palette shade left the existing prototype JSON byte-for-byte unchanged in the browser. The stored value during verification was:

`{"primary":"#2563eb","accent":"#14b8a6","surface":"#ffffff","background":"#f5f7fb","radius":"12","font":"Inter"}`

`theme.admin` stayed null. The shell was not restyled from the prototype store. No prototype contract or design-token package was deleted.

## 3. Status color defaults and contrast

These values are the factory defaults for the EAOS Admin theme only. An edited or imported definition keeps its own semantic colors. Reset is the explicit action that restores the factory.

| Status | Background | Foreground | Contrast | Border |
| --- | --- | --- | --- | --- |
| Success | `#117335` | `#ffffff` | 5.95:1 | `#549a6e` |
| Warning | `#fbbf24` | `#000000` | 12.58:1 | `#b58a1a` |
| Error / Danger | `#fb0404` | `#000000` | 5.12:1 | `#b50303` |
| Info | `#4d53cc` | `#ffffff` | 6.13:1 | `#7f83da` |

Foreground is the better of white and black using the existing relative-luminance calculator. Every pair is at least 4.5:1 on that calculator. That is not a WCAG conformance claim. The border is a 0.28 linear sRGB mix of the background toward the chosen foreground (`STATUS_BORDER_MIX`). The same fields are used: `successBackground` through `infoBorder`. Schema version 1 is unchanged. Light and Dark factory profiles both receive these colors because the factory still clones Light into Dark. `withReadableDarkProfile` does not replace them.

Live Light and Dark previews showed the same four badge pairs. The Dark editor inputs stayed on dark surfaces with light text.

## 4. Exact palette generation algorithm

`generateShadeFamily` was not retuned. It remains 8-bit sRGB channel interpolation. There is no HSL, HSV, OKLCH, or Lab conversion.

1. Trim and lowercase the input. Accept only `#` plus six hex digits. Anything else returns null.
2. Read red, green, and blue as integers 0–255. Do not decode gamma.
3. Lighten with `round(channel + (255 - channel) * amount)`.
4. Darken with `round(channel + (0 - channel) * amount)`.
5. Amounts, in `SHADE_MIX`: 50 = 0.92 white, 100 = 0.84 white, 200 = 0.68 white, 300 = 0.48 white, 400 = 0.24 white, 500 = 0 (exact base), 600 = 0.12 black, 700 = 0.28 black, 800 = 0.46 black, 900 = 0.64 black.
6. Write lowercase `#rrggbb`.
7. `Math.round` each channel, then clamp to 0–255.
8. An invalid base returns null. The shade field keeps the typed draft locally and does not write the stored palette.
9. `applyShadeFamily` keeps a locked shade unless overwrite is checked.
10. After apply, semantic colors that reference a palette shade resolve through `resolveThemeColor`. Explicit hex semantic colors are not rewritten.

Highlight remains palette id `custom`.

Locked output for base `#336699`:

`50 #eff3f7`, `100 #dee7ef`, `200 #becede`, `300 #95afca`, `400 #648bb1`, `500 #336699`, `600 #2d5a87`, `700 #25496e`, `800 #1c3753`, `900 #122537`.

## 5. Palette regression results

Automated tests lock that output, identical repeats, uppercase and whitespace normalization, valid hex for all ten shades, lighter-to-darker order, invalid rejection, one-family updates, locked shade 200, semantic primary resolving to the new shade 600, and an explicit `#123456` background staying put.

In the Studio app, Primary 500 `#336699` proposed that family. Locked shade 200 stayed `#bfdbfe`. After Apply, Primary 600 became `#2d5a87` and the preview Save button became `rgb(45, 90, 135)`. Secondary `#8b5cf6`, Accent `#14b8a6`, Neutral `#64748b`, and Highlight `#f97316` stayed unchanged until a separate Accent edit. Accent 500 `#aa3366` then regenerated only Accent. The shell background stayed `#f5f7fb` during the Light edit, and shell `--color-primary` stayed `#2563eb`.

## 6. Theme deletion safeguards

Implemented for the in-memory catalogue:

- Delete asks for confirmation. Cancel leaves the theme selected. The live confirm text was `Delete New admin theme? This removes the session draft only.`
- The last theme cannot be deleted. The visible reason is `Keep at least one theme definition. The last theme cannot be deleted.`
- `ownerType: "tenant"` cannot be deleted. The visible reason is `Tenant-owned themes cannot be deleted in this session.`
- `eaos-admin-default` cannot be deleted while another draft exists, because it is the session and runtime fallback. The visible reason is `The EAOS Admin default theme is the session fallback and cannot be deleted.`
- A theme id that Settings currently selects is also blocked, with a separate reason, when that id is not the fallback.
- Import and delete set a session operation guard so a nested call cannot delete while that call is on the stack.
- After a confirmed delete, the editor selects `eaos-admin-default` when it remains, otherwise the first remaining theme. The browser returned to EAOS Admin Default and Delete became disabled again.

There is no reference graph. This task does not claim protection from application assignments, published theme references, theme-family links, or other platform-owned dependencies. A future persistent catalogue must reject deletion while any of those references exist.

## 7. Browser verification

Studio at `http://127.0.0.1:5173/`, view `873d51`.

- No prototype section, no empty prototype block, and the 36/64 workbench remained: editor `295.906px`, preview `526.094px`, both `overflow: auto`. Editor scroll moved to 220 while the preview stayed at 0.
- Status colors and ratios were visible in Light and Dark. Preview badges used the four reference backgrounds.
- Primary regeneration and the Accent-only follow-up behaved as recorded above.
- Deletion confirmation, last-theme block, fallback block, and selection of the remaining default were exercised. Tenant ownership was exercised by the Theme Designer correction test, which imports a tenant-owned definition into the same Delete control.
- Light draft primary changed the preview button and did not change shell `--color-primary`. Dark mode switched both the shell and the draft profile, which is the existing Settings behavior. The Dark editor showed the unedited Dark accent `#14b8a6`, not the Light accent `#aa3366`.

Screenshots:

- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B-R1/r1-workbench-no-prototype.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B-R1/r1-status-colors-light.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B-R1/r1-primary-proposal.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B-R1/r1-status-colors-dark.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B-R1/r1-delete-fallback.png`

The browser preference was restored to Light, typography scale 1, and the info panel closed.

## 8. Files changed

- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-preferences.ts`
- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.css`
- `src/clients/web/druchi-studio/src/theme-builder/color.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-delete.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-delete.test.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-palette.test.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-corrections.test.tsx`
- `src/shared/frontend/design-tokens/src/theme-profile.ts`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/reports/EAOS-ADMIN-THEME-002B-R1-CORRECTION-REPORT.md`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-002B-R1/`

## 9. Build and test results

Studio lint (`tsc --noEmit`) passed. Studio tests passed: 35 files, 255 tests. Production build passed:

- `dist/assets/index-DsjL9Cr4.css` — 60.63 kB, gzip 12.34 kB
- `dist/assets/index-DETXMAjZ.js` — 517.10 kB, gzip 148.48 kB

The existing Vite chunk-size warning remains. No .NET build was run.

## 10. Remaining limitations

- Save, clone, and delete remain in the browser session. There is no server catalogue, publish, archive, or tenant theme store.
- The factory still clones the Light profile into Dark and then applies `withReadableDarkProfile` for the editor and runtime seed. Status colors are shared by that clone.
- Highlight is still palette id `custom`.
- Deletion has no persistent reference graph. The future protections in section 6 are documentation only.
- Shared controls outside this page still use `--eaos-font-body` where Stage 7 has not mapped each role.
- The preview column is narrow enough that the later status badges sit at the edge of the sample row. Their computed colors were measured directly.
- EAOS-ADMIN-THEME-002, 002A, 002B, and this correction remain pending owner review.

**Final status:** Implementation Complete — Pending Owner Review. Not accepted.
