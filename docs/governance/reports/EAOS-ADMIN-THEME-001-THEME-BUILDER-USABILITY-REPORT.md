# EAOS-ADMIN-THEME-001 Theme Builder Usability and Light/Dark Rendering Correction

**Task:** EAOS-ADMIN-THEME-001 — Theme Builder usability and Light/Dark rendering correction  
**Date:** 4 December 2026  
**Status:** Implementation requested — pending owner review

This report does not accept the work. Server persistence, publish, archive, and tenant isolation remain unimplemented from EAOS-ADMIN-THEME-COMPLETE-001.

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. No reset, clean, stash, restore, revert, branch switch, commit, or push was made.

## 1. Root causes

1. **Unlabelled, oversized controls.** The builder used shared Input styling (`w-full`, `bg-background`) and fields without a visible label, purpose, or current value. Those controls painted as large blank bars.
2. **Editor contrast followed the draft.** Labels, hints, and inputs could inherit the theme being edited, so a Dark draft made the editor hard to read.
3. **Dark preview stayed light for two separate reasons.** The approved factory still stores Dark as an independent clone of Light, so its semantic background is `#f5f7fb`. The preview also stayed on the System appearance when Dark editing was selected, so the caption could say Dark while the frame still resolved Light.
4. **Preview controls followed the saved Visual Treatment.** Button and Input read the running Admin treatment. The browser store has Midnight Glow on slot B, which painted preview controls as dark glowing bars on both Light and Dark frames.
5. **Two editors were shown together.** Brand Tokens edited `eaos.studio.themeTokens.prototype.v1` beside the Admin Theme Definition editor, with no statement of which store each control wrote.

Light and Dark edits already went through `editAppearance`, which clones the definition and writes only the selected profile. The failure was presentation, preview selection, and the factory Dark clone, not a shared color object.

## 2. Files created and modified

Created:

- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.css`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-001/theme-builder-light.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-001/theme-builder-dark.png`
- this report

Modified for this correction:

- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/theme-edits.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-builder.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/App.test.tsx`

`color.ts` and `contrast.ts` remain the existing helpers. No design-token factory, dictionary literal, ThemeProvider, Button, Input, treatment registry, or .NET file was changed.

## 3. UX changes

The Admin Theme Definition is one editor with ten sections: Theme Overview, Brand Palettes, Semantic Colors, Navigation, Components, Typography, Density and Geometry, Motion and Elevation, Appearance, and Validation and Accessibility. Each section has a heading and a description. Semantic colors and navigation regions are grouped in disclosure sections.

Every setting in those sections has a visible label, a short purpose, a current value, and an input matched to the value. Palette shades show a swatch, color picker, HEX, RGB, HSL, Keep shade, and copy. Semantic and navigation colors show a swatch, the resolved HEX, a picker, a HEX field, and whether the color is a palette shade, a utility, an explicit HEX, or an inherited reference. Invalid HEX shows a hint and is not committed. Locked shades are still kept until the user applies a generated family with overwrite.

Typography scale stays a 0.6–3.0 slider with step 0.1 and the current number in the label. Roles are grouped. The sample uses the selected role's own family, size, weight, line height, spacing, transform, and italic. An inheritance link is named when the role has one.

Studio shell prototype tokens remain available in a collapsed section under the builder. That section still writes only the prototype store. It does not edit the Admin Theme Definition or the theme preview.

## 4. Light/Dark data flow

Edit Light and Edit Dark set the profile the fields mutate and show that profile in the preview. `editAppearance` writes only that profile. The Preview appearance select is Light, Dark, or System. Changing it does not change the editing profile. System reads `prefers-color-scheme` and resolves to Light when `matchMedia` is absent.

The design-token factory is unchanged: its Dark profile remains a clone of Light, which the Stage 1 test still requires. The Theme Builder session draft calls `withReadableDarkProfile` after that clone. That function writes only the Dark profile, using palette references such as neutral 900 (`#0f172a`) and neutral 800 (`#1e293b`). It does not read Light, invert CSS, or use the treatment dark surface map (`#0f1724`, `#1a2433`). Reset and Create use the same seeded draft. An imported definition is kept as imported.

## 5. Preview rendering

The preview is a labelled region under the editor. It paints the resolved profile: page background, top bar, sidebar and selected item, main content, right panel and selected tab, footer, primary and secondary buttons, a form field, a card, a table, and status chips. Text includes primary, muted, and panel copy. Colors come from `resolveThemeColor` on the preview profile.

Preview Button and Input keep their public components. Their inline semantic colors and `boxShadow: none` are applied after the saved treatment so Midnight Glow does not replace the profile. The preview does not write `theme.admin` or `eaos.admin.visualTreatment.v1`.

## 6. Accessibility

The editor surface is scoped under `.admin-theme-editor`. Text is `#172033`, hints are `#3d4d66`, and controls are white with a visible border and focus ring. Those colors do not change when the draft profile changes. Disabled controls stay dimmed. The contrast table is separate: it reports foreground, background, ratio, the 4.5:1 and 3:1 thresholds, pass or fail, and a suggestion for five base pairs. The caption says this is not a WCAG conformance claim. Blocking validation errors and warnings stay in separate lists. `ACTIVE_STEP_UNRESOLVED` remains a warning on the default definition.

## 7. Test and build results

`@eaos/druchi-studio` lint (`tsc --noEmit`) passed. Vitest passed 30 files and 236 tests. Production build passed (`tsc -b` and Vite). No .NET project was changed, so the solution build was not run.

Theme Builder coverage now includes:

- a Light shade edit does not change Dark
- a Dark shade edit does not change the Light shade or the Light preview
- Light and Dark previews expose their own background and foreground
- System follows a stubbed dark `prefers-color-scheme` and leaves Edit Light pressed
- a background HEX edit updates the Light preview and leaves the Dark preview on `#0f172a`
- labels, current values, contrast warnings, clone, and reset stay available
- draft actions do not write `theme.admin`, the treatment store, or the prototype store
- the typography sample uses the selected role
- a malformed import does not replace the draft

`App.test.tsx` still checks that the first prototype color input writes `#112233` into the prototype store and does not write the App Configuration prototype key. Its timeout is 60 seconds because the Theme Designer tree is larger. The test passed in about 8 seconds.

## 8. Browser verification

Studio was exercised at `http://127.0.0.1:5173/` on the Theme Designer page.

Confirmed in the page:

- Primary 500 on Light changed to `#aa3366`, and RGB/HSL updated. Dark Primary 500 stayed `#3b82f6`.
- Light background `#123456` and foreground `#f8fafc` appeared on the preview. Dark stayed `#0f172a` and `#ffffff`.
- Light sidebar background `#334155` appeared on the preview. Dark sidebar stayed `#1e293b`.
- The page-header font family accepted `Georgia, serif`. The sample now uses the selected role after the follow-up fix.
- Preview appearance System, while Edit Light stayed pressed, resolved to Light on this machine and kept the Light colors.
- Edit Dark then Edit Light switched the preview between the two profiles.
- Prototype primary stayed `#2563eb`. `theme.admin` stayed empty. Visual treatment slot B stayed `midnight-glow`.
- Section labels, hints, and values were present in the accessibility tree for both profiles.

Screenshots of the corrected editor and preview:

- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-001/theme-builder-light.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-THEME-001/theme-builder-dark.png`

A later screenshot attempt failed because the Grok Build window was hidden or minimized. The interactive checks above were read from the page after that, and the saved screenshots are the earlier successful captures of the corrected Light and Dark frames.

## 9. Remaining limitations

- The factory Dark profile is still a Light clone. Only the Theme Builder session draft seeds a dark profile. An imported factory-like definition can still preview a light Dark profile, and the preview caption shows that resolved HEX.
- Preview Button and Input still mount inside the shell treatment provider. The inline override covers the resting colors. Hover styles can still flash treatment colors.
- Density, elevation, and motion change the preview. They do not change the running Admin Shell.
- Publish, archive, server persistence, immutable versions, and tenant isolation are not implemented.
- The contrast table covers five pairs. It is not a full WCAG audit.
- The session draft is lost on refresh.
- `resolveRole` still walks to the inheritance root for runtime consumers such as `button-text`. The builder sample shows the selected role's own fields and names the inheritance link.

## 10. Preserved decisions and stores

D1–D10, Theme Definition schema version 1, Theme Profile version 1, independent Light and Dark objects, `@eaos/design-tokens` ownership, `@eaos/ui` ThemeProvider, Visual Treatment schema version 1, the six Admin presets, `theme.admin`, `eaos.admin.visualTreatment.v1`, primitive colors and radii, shell dimensions 48/248/76/320/28, and the typography scale limits are unchanged. No second theme provider or schema was added. Drafts are not written into the active Admin theme. No tenant AppConfiguration record was introduced.
