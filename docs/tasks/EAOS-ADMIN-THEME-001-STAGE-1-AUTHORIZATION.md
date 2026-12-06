# EAOS-ADMIN-THEME-001 — Stage 1 Authorization Package

**Document:** EAOS-ADMIN-THEME-001-STAGE-1-AUTHORIZATION  
**Date:** 4 December 2026  
**Status when written:** Prepared for Owner Authorization — Not Authorized  
**Execution status:** Owner authorized Stage 1 on 4 December 2026. Implementation Complete — Pending Owner Review. Not accepted. Stage 2 has not started. Evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-IMPLEMENTATION-REPORT.md`.  
**Normative specification:** `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md`, Version 1.3  
**Decisions:** `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md` (D1–D10 Owner Approved — 4 December 2026; D2 amended)  
**Stage 0 evidence:** `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-0-INSPECTION-REPORT.md`  
**Repository expected at authorization:** `D:\GitHub\EAOS\DruChi-EAOS`, branch `feature/EAOS-PRODUCT-001`

This document is the implementation prompt. It was not authorization when it was written. The owner authorized Stage 1 on 4 December 2026. Stage 0 is not formally accepted. Stage 2 has not started.

## 0. Execution rules for the authorized implementation

When authorized, the implementer must:

1. Re-read this package, the decision register, and Version 1.3 sections 3, 6–15, and 22 Stage 1.
2. Inspect the current source before editing any file. If source disagrees with this package or with D1–D10, stop and report the conflict. Do not pick a silent alternative.
3. Stay inside Stage 1. Do not start Stages 2–11.
4. Preserve the dirty working tree. Do not switch branches, commit, push, reset, clean, stash, or discard unrelated work.
5. Do not write Theme Definition data into `eaos.studio.visualTreatment.v1`, `eaos.admin.visualTreatment.v1`, `eaos.studio.themeTokens.prototype.v1`, `eaos.studio.adminLayout.preferences.v1`, or AppConfiguration key `theme.admin`.
6. Do not enable tenant AppConfiguration ownership or relax `CK_AppConfiguration_PlatformOwner`.
7. Do not add Card, Dialog, Tabs, Badge, Alert, Dropdown, or Tooltip components in this stage (D5).
8. Update tests that assert the removed eight-value scale in the same change that removes it (D2). Do not leave those tests failing and do not keep the old contract so the tests stay green.

## 1. Stage 1 outcome

Deliver a versioned Theme Definition contract and a deterministic default profile that a later designer, store, and component pass can consume.

The contract extends the DEV-003B token model. It does not replace `resolveTheme` precedence, admin/cms context separation, or ThemeProvider failure behavior.

### 1.1 In scope

- Theme Definition types, schema version, identity, and validation diagnostics.
- Primitive palette model for five palettes of ten shades, plus white and black utilities, as profile data.
- Semantic, navigation, component, radius, layout, motion, and typography role groups required by Version 1.3 sections 6–12 and 15.
- `typographyScale` from `0.6` to `3.0` step `0.1`, default `1.0`, as the only scale contract.
- Removal of `TYPOGRAPHY_SCALES`, `primitive.typography.*`, and semantic `typography.scale`.
- Font-size-only application of the scale, including a migration of current consumers so layout geometry is not scaled.
- Visual Treatment reference: `presetId`, `schemaVersion` `1`, and a `TreatmentDefinition` validated by the existing `validateTreatment`.
- Independent Light and Dark profile objects.
- Versioned default profile, including the D4 shell dimensions and the D1 rule that dictionary literals stay put.
- Tests listed in section 9.

### 1.2 Out of scope

- Theme Designer UI, including the Stage 7 slider as a designer screen.
- Theme CRUD, draft storage, publish, archive, clone, import, and export.
- Tenant ownership and any change to platform-owner storage.
- Palette regeneration and the contrast-impact engine.
- DruChi Elements visual restyling beyond the typography-scale migration required to remove the eight-value contract.
- New Card, Dialog, Tabs, Badge, Alert, Dropdown, or Tooltip components.
- Admin shell redesign. D4 dimensions stay as they are in CSS. Stage 1 records them in the profile and does not resize the shell.
- Runtime migration of saved Midnight Glow / Dark documents.
- A per-preset version field, a second preset catalogue, or a change to the treatment renderer or schema.
- Using `DARK_SURFACE_OVERRIDES` to create Dark semantic values.

## 2. Type ownership

| Type | Owner module | Role |
|---|---|---|
| Existing `TokenDefinition`, `resolveTheme`, `ThemeProvider` | `@eaos/design-tokens` and `@eaos/ui` | Unchanged precedence and context rules |
| `ThemeDefinition`, `ThemeAppearanceProfile`, `TypographyRole`, `VisualTreatmentReference` | new `src/shared/frontend/design-tokens/src/theme-definition.ts` | Authoritative theme document |
| `THEME_PROFILE_VERSION`, `createDefaultThemeDefinition` | new `src/shared/frontend/design-tokens/src/theme-profile.ts` | Versioned defaults |
| `TreatmentDefinition`, `validateTreatment`, `findPreset`, `listPresets`, `presetSelectionIssue` | `@eaos/ui/treatment` | Reused. Not copied |

Export the new types from `src/shared/frontend/design-tokens/src/index.ts`.

`ThemeDefinition` is not a `TreatmentDocument`. The admin document remains two slots, a mode, and an active slot. Do not add a converter that writes one into the other.

### 2.1 Identity and publication metadata

Include these fields so later stages do not invent a second identity. Stage 1 validates them. It does not persist them.

| Field | Rule |
|---|---|
| `schemaVersion` | Positive integer. Initial profile and definition use `1` |
| `themeId` | Stable non-empty identifier. Stage 1 accepts a UUID string or the existing platform identifier shape already used in the repo. Inspect `PlatformIdentifier` before choosing. If neither fits cleanly, stop and report |
| `themeName` | Non-empty trimmed string, maximum 80 characters |
| `description` | String, maximum 280 characters, empty allowed |
| `themeVersion` | Positive integer. A new default starts at `1` |
| `themeFamilyId` | Optional string. Absent is valid. Empty string is invalid |
| `ownerType` | `"eaos"` or `"tenant"` as data on the document only. Stage 1 must not resolve a tenant from the browser and must not store the document |
| `ownerId` | Required non-empty string when present on a document under test. Not taken from browser input by this stage |
| `scope` | `"global"` or `"tenant"` |
| `status` | `"draft"`, `"validated"`, `"published"`, or `"archived"` |
| `applicability` | `"admin"` or `"cms"`. Default `"admin"` |
| `designMode` | `"light"` or `"dark"`. Default for a new definition is `"light"` |
| `runtimeAppearance` | `"light"`, `"dark"`, or `"system"`. Default `"system"` |
| `appearances` | Both `light` and `dark` objects are required. They are stored separately |

Invalid combinations in Stage 1 are schema errors, not authorization decisions. Enforcement of who may publish remains Stage 3 and Stage 10. Still reject an empty `themeId`, an unknown status, and a missing appearance object.

### 2.2 Appearance profile

Each of `appearances.light` and `appearances.dark` contains the same field set:

- Five palettes: `primary`, `secondary`, `accent`, `neutral`, `custom`.
- Each palette: `displayName` and shades `50, 100, 200, 300, 400, 500, 600, 700, 800, 900`.
- Utilities: `white`, `black`.
- Semantic colors from Version 1.3 section 7.
- Navigation groups from section 8, including the right panel container, tab bar, and selected tab as separate groups.
- Component groups from section 9.1–9.9.
- `typographyScale` and the section 10.3 role dictionary.
- Layout, density, elevation, motion, and accessibility fields from sections 11–12 and 15.1.
- `visualTreatment` reference.

A color value is either a palette reference (`palette` + shade key), the utilities `white` or `black`, an explicit `#RRGGBB` where the specification states one, or the explicit inheritance marker `{ "ref": "<semantic-or-role-key>" }`. `null` is invalid. Do not leave a field unset.

Palette shade values are `#RRGGBB` only. Alpha belongs on the overlay/scrim field, not inside the ten-shade arrays.

### 2.3 Semantic and navigation fields

Use Version 1.3 sections 7 and 8 as the field list. Required semantic roles:

- Primary, primary foreground, secondary, secondary foreground, accent, accent foreground, surface, surface foreground, background, foreground.
- Success, warning, error/danger, and info, each with background, foreground, and border.
- Muted background, muted foreground, border, subtle border, ring, disabled foreground, placeholder foreground, overlay/scrim, selection background, selection foreground.

Required navigation surfaces: sidebar, top bar, right panel container, right panel tab bar, right panel selected tab, footer.

Sidebar and top bar include background, foreground, border, divider, icon, muted text, hover background, hover foreground, selected background, selected foreground, selected border color, selected border position (`none`, `all`, `left`, `top`, `right`, `bottom`), thickness, radius, and the typography role names from section 8.

Right panel container, tab bar, and selected tab follow section 8.3, including indicator position (`none`, `bottom`, `top`, `left`, `right`) on the selected tab.

Footer includes background, foreground, muted text, icon, border, and Footer Status Text. Footer selected-border fields use the explicit `inherit` reference. They do not get a selected-menu border of their own.

Navigation states required on every navigation surface: default, hover, active/pressed, focus, selected, disabled. Active/pressed background is “one palette step darker than the selected background” only when that selected background is a palette reference. The step is the next higher shade key, capped at `900`. If the selected background is an explicit color or an inherit reference, do not compute a darkened hex. Record the active background as an explicit reference to the selected background and emit diagnostic `ACTIVE_STEP_UNRESOLVED` as a warning, not as a silent color rewrite.

### 2.4 Component, radius, layout, and motion fields

Include every property in Version 1.3 sections 9.1–9.9 and 15.1.D–F, with these approved amendments:

**Radius vocabulary (D3).** Profile keys and lengths:

| Profile key | Length | Relationship to existing tokens |
|---|---|---|
| `none` | `0px` | New |
| `xs` | `2px` | New |
| `sm` | `4px` | New. Not `primitive.radius.sm` |
| `md` | `6px` | Same length as `primitive.radius.sm`. Do not change that token |
| `lg` | `12px` | Same length as `primitive.radius.md`. Do not change that token |
| `xl` | `16px` | Same length as `primitive.radius.lg`. Do not change that token |
| `full` | `9999px` | New |

**Shell dimensions (D4).** Profile values:

| Field | Value |
|---|---|
| Top bar height | `48px` |
| Sidebar width | `248px` |
| Collapsed sidebar width | `76px` |
| Right panel width | `320px` |
| Footer height | `28px` |
| Standard control, button, and input height | `36px` each, as specified |
| Common content padding | `24px` |

Spacing scale remains `0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 16` on a 4px unit. Density is `compact`, `comfortable`, or `spacious`, default `comfortable`. Elevation is `flat`, `soft`, `raised`, or `floating`, default `soft`. Motion is `reduced`, `snappy`, `smooth`, or `dramatic`, default `smooth`. Durations default to sidebar `200ms`, right panel `200ms`, dropdown `150ms`. Easing default `ease-in-out`. Reduced motion default is `0ms` for nonessential transitions.

Button variants in the profile are primary, secondary, outline, ghost, and destructive, each referencing semantic tokens. Do not add per-instance colors. Do not implement the destructive button component in this stage.

### 2.5 Typography

`typographyScale` is a decimal on the closed set `0.6, 0.7, 0.8, …, 3.0` (25 values). Compare in tenths (`Math.round(value * 10)`) so binary float does not reject `0.6` or `1.1`. Values outside the range, or on a finer step, are errors (`TYPOGRAPHY_SCALE_RANGE`, `TYPOGRAPHY_SCALE_STEP`). Default and reset value is `1.0`.

There is one field. Do not also accept `xxs`, `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, or `xxxl` as scale selectors.

Layout Typography roles are a separate dictionary. Seed every role in section 10.3:

Application Name Text, Page Header Text, Page Description Text, Section Header Text, Section Description Text, Panel Title Text, Primary Content Text, Secondary Content Text, Card Title Text, Card Description Text, Navigation Text, Navigation Group Text, Breadcrumb Text, Tab Text, Button Text, Form Label Text, Input Text, Placeholder Text, Helper Text, Table Header Text, Table Cell Text, Badge Text, Caption Text, Footer Status Text, Tooltip Text.

Each role stores family, size key (`xs`, `sm`, `md`, `lg`, `xl`, `xxl`), weight, line height, letter spacing, transform (`none`, `uppercase`, `lowercase`, `capitalize`), italic, and either explicit values or an explicit `inheritsFrom` role id. Size keys resolve through the versioned dictionary before the scale is applied:

| Key | Base |
|---|---|
| `xs` | `0.75rem` |
| `sm` | `0.875rem` |
| `md` | `1rem` |
| `lg` | `1.125rem` |
| `xl` | `1.25rem` |
| `xxl` | `1.5rem` |

These keys are not the removed scale ids. `sm` as a role size is `0.875rem`. It is not the old `0.95` multiplier.

Default family stack: `Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif`. Default weight `400`, line height `1.5` unitless, letter spacing `0em`, transform `none`, italic `false`, except the role-group overrides in section 15.1.E. A role that the group table does not list alone records `inheritsFrom` for the matching group and still has a resolved base size.

**Effective font size** = role base length × `typographyScale`.

**Line height:** a unitless line height stays unitless and is not multiplied. A line height stored as a length is multiplied by the same scale. Letter spacing is not multiplied. Weight, family, transform, and italic are not multiplied.

Emit the result only as font-size custom properties (and length line-heights). Do not set `html` or `body` `font-size` from the scale. Do not use CSS `zoom` or `transform`. Do not multiply padding, margin, width, height, border width, radius, or icon size by the scale.

`--eaos-font-body` may remain as the resolved Primary Content Text size if existing elements already read it. It must be computed from that role, not from a second scale contract. `--eaos-type-scale` must not be applied to non-font properties. The admin shell rule `min-height: calc(36px * var(--admin-type-scale))` is a D2 violation. The authorized migration removes that multiplication and leaves the underlying `36px` (or the existing pixel height if inspection shows it is not 36px). That is a migration, not permission to resize the shell to the old 56px proposal.

### 2.6 Visual Treatment reference

```text
visualTreatment.presetId
visualTreatment.schemaVersion   // 1
visualTreatment.configuration   // TreatmentDefinition
```

`configuration` must pass the existing `validateTreatment`. Do not define a parallel treatment type.

Default for a new definition:

- Call `findPreset("enterprise-minimal")`.
- If that preset exists and `presetSelectionIssue("admin", "enterprise-minimal")` returns null, clone its `treatment` through the existing clone helper and set `presetId` to `enterprise-minimal` and `schemaVersion` to `1`.
- If it does not, do not reconstruct the preset by hand. Emit `TREATMENT_PRESET_UNAVAILABLE` and use `defaultTreatment` only when that helper is already the registry’s neutral fallback. Inspect `defaults.ts` before using it. If the fallback is ambiguous, stop and report.

Do not hard-code the twelve names. Choices for admin are `listPresets()` filtered by `presetSelectionIssue("admin", id)`. The six-id allowlist stays where it is. Stage 1 does not add presets and does not show the six that the allowlist rejects.

Creating a default definition must not read or write browser storage.

## 3. Default profile

`THEME_PROFILE_VERSION` starts at `1`. `createDefaultThemeDefinition()` returns a fully populated document. Reset of a section returns that section from this factory. The factory does not read localStorage and does not write any existing key.

### 3.1 Dictionary versus profile (D1)

Do not change these dictionary literals:

- `primitive.color.blue` `#2563eb`
- `primitive.color.teal` `#14b8a6`
- `primitive.color.white` `#ffffff`
- `primitive.color.page` `#f5f7fb`
- `color.secondary` `#e8eef6`
- `color.secondaryForeground` `#243044`
- `color.accentForeground` `#ffffff`
- `primitive.radius.sm` `6px`, `primitive.radius.md` `12px`, `primitive.radius.lg` `16px`

The new profile’s semantic section uses the Version 1.3 section 15.1.B mappings, including Secondary → Secondary 600 `#7c3aed`, Secondary Foreground → White, and Accent Foreground → Neutral 900 `#0f172a`. Those values live on the profile. They are applied only when a caller opts into the profile. `resolveTheme` without those profile overrides still resolves the dictionary.

### 3.2 Light profile

Seed `appearances.light` from Version 1.3 section 15.1 A–H, amended only by D3, D4, and D6:

- Palettes exactly as the ten-shade table in section 15.1.A. Custom display name `Custom`. White `#ffffff`. Black `#000000`.
- Semantic mappings as section 15.1.B.
- Navigation as section 15.1.C, including sidebar selected border `left` / `3px` / `0px`, top bar `bottom` / `2px` / `0px`, right-panel selected indicator `bottom` / `2px` / `0px`.
- Components as section 15.1.D, with the radius table in section 2.4 of this package.
- Typography scale `1.0` and the role table in section 15.1.E.
- Layout as section 15.1.F except top bar `48px`, sidebar `248px`, collapsed sidebar `76px`.
- Visual treatment as section 2.6.
- `designMode` `light`, `runtimeAppearance` `system`, applicability `admin`, status `draft`.

### 3.3 Dark profile

Version 1.3 requires independent Light and Dark objects and forbids generating Dark by inverting Light or by applying `DARK_SURFACE_OVERRIDES`. It does not list different Dark seed colors.

Authorized rule until the owner replaces it: `appearances.dark` is a second stored object, populated by copying the already constructed Light profile field-by-field at factory time. After that copy, the two objects share no reference. Later edits to one must not mutate the other. This copy is an initial authored table, not a runtime generator, and it is not `DARK_SURFACE_OVERRIDES`.

If inspection of Version 1.3 finds an explicit Dark value this package missed, use that value and report it. Do not fill gaps from the admin layout dark map.

`designMode` still defaults to `light`. The Dark object exists so it can be edited later without inventing a generator.

## 4. Token contract migration (D2)

Inspect `contract.ts` immediately before editing.

Remove:

- `TYPOGRAPHY_SCALES`
- `TypographyScaleId`
- Every `primitive.typography.*` dictionary entry
- Semantic `typography.scale`
- The eight-value set inside `readNumber`

Do not leave those exports as deprecated aliases.

`readNumber` must not keep the eight-value rule. After removal, the dictionary should have no number tokens that mean a scale. If a number token remains for a non-scale purpose, its validator must not be the old multiplier set. `typographyScale` validation lives on the Theme Definition, not as a recycled `typography.scale` token.

`TOKEN_CONTRACT_VERSION` stays `"1"` unless inspection shows that a persisted payload or an external caller treats version `"1"` as a promise that the eight primitives exist. Stage 0 found no theme-definition payload storing that version. `theme.admin` stores treatment schema version `1`, which is unrelated. In-repo `ThemeProvider` passes the constant. If the implementer finds a stored token-contract version that would reject the new dictionary, stop and report before bumping the constant. If the constant is bumped, update every in-repo caller in the same change. Do not support both versions as two scale contracts.

Protected primitive rules stay for the remaining color and radius primitives.

### 4.1 Consumer migration

| File | Required change when authorized |
|---|---|
| `theme-context.tsx` | Stop consulting `TYPOGRAPHY_SCALES`. Resolve font size from the theme profile’s Primary Content role when a profile is supplied. Without a profile, `--eaos-font-body` is `1rem` (scale `1.0`). Do not scale root font size |
| `admin-preferences.ts` | Remove `ADMIN_TYPOGRAPHY` and `TYPOGRAPHY_SCALES`. Store a numeric `typographyScale` when the preference is written by new code. On read, map old ids whose multipliers sit on the `0.1` grid (`xxs` 0.8, `xs` 0.9, `md` 1, `lg` 1.1, `xl` 1.2, `xxl` 1.4, `xxxl` 1.6) to that number. `sm` is `0.95` and is off-grid: do not round it, do not write the preference file, resolve scale `1.0`, and report diagnostic `TYPOGRAPHY_SCALE_NOT_ON_STEP` |
| `admin-layout.css` | Stop multiplying non-font lengths by the scale. Keep 48px, 248px, and 76px |
| `ButtonPreview.tsx` | Remove the eight-scale gallery. A single proof at `1.0` is enough for this stage. The designer slider is Stage 7 |
| Tests named in D2 | Update expectations to the new contract. Add the tests in section 9 |

The Info Panel must not keep a six-name or eight-name scale selector. Replacing that selector with a numeric preference is part of removing the old contract. Building the Theme Designer slider is not.

Do not overwrite `eaos.studio.adminLayout.preferences.v1` as a data migration in this stage. Read-time mapping only.

## 5. Validation diagnostics

`validateThemeDefinition` returns issues `{ path, code, message }`. Blocking codes fail validation. Warnings do not.

| Code | Level | When |
|---|---|---|
| `SCHEMA_VERSION` | error | Missing or unsupported schema version |
| `IDENTITY` | error | Missing theme id, empty name, or bad version |
| `APPEARANCE_MISSING` | error | Light or Dark object absent |
| `PALETTE_SHADE` | error | Missing shade key or non-`#RRGGBB` value |
| `REFERENCE_UNKNOWN` | error | Palette, semantic, or role reference does not resolve |
| `INHERITANCE_CYCLE` | error | Role or color inheritance cycle |
| `TYPOGRAPHY_SCALE_RANGE` | error | Outside `0.6`–`3.0` |
| `TYPOGRAPHY_SCALE_STEP` | error | Not a `0.1` step |
| `TYPOGRAPHY_ROLE` | error | Missing role or unknown size key |
| `RADIUS_LOCKED` | error | Attempt to redefine `6px`, `12px`, or `16px` primitive tokens |
| `TREATMENT_PRESET_UNAVAILABLE` | error | Default preset missing and no registry fallback |
| `TREATMENT_INVALID` | error | `validateTreatment` failed. Preserve its path and message |
| `TREATMENT_NOT_AUTHORIZED` | error | Admin preset id rejected by `presetSelectionIssue` |
| `ACTIVE_STEP_UNRESOLVED` | warning | Active navigation color cannot move one palette step |
| `TYPOGRAPHY_SCALE_NOT_ON_STEP` | warning | Legacy stored multiplier was not migrated by rounding |

Contrast failures are not Stage 1 diagnostics. Do not report them as pass or fail in this stage.

## 6. Files expected to change when authorized

- `src/shared/frontend/design-tokens/src/contract.ts`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/design-tokens/src/theme-definition.ts` (new)
- `src/shared/frontend/design-tokens/src/theme-profile.ts` (new)
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-preferences.ts`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css` (scale-on-geometry rule only)
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`
- `src/clients/web/druchi-studio/src/elements/token-contract.test.ts`
- `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts`
- `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout.test.tsx`
- New tests under `src/shared/frontend/design-tokens/` or the existing Studio test location used by the token tests. Match the current test runner. Do not add a new test framework.

## 7. Files protected from modification

- `src/shared/frontend/ui/src/treatment/presets.ts`
- `src/shared/frontend/ui/src/treatment/render.ts`
- `src/shared/frontend/ui/src/treatment/persistence.ts`
- `src/shared/frontend/ui/src/treatment/types.ts` (no schema version bump, no preset version field)
- `src/shared/frontend/ui/src/treatment/permissions.ts` (allowlist values stay)
- `src/server/EAOS.SaaSManagement/AppConfiguration/AdminThemeConfigurationRules.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/AppConfigurationEntityConfiguration.cs`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationService.cs`
- Primitive color literals and the three radius lengths in `contract.ts`
- `resolveTheme` precedence order: platform dictionary, product defaults, context overrides, component overrides
- ThemeProvider requirement for an explicit `admin` or `cms` context, and the invalid-theme alert when resolution fails
- Historical reports, including the Stage 0 inspection report

`DARK_SURFACE_OVERRIDES` may remain in `admin-preferences.ts` for the existing layout appearance switcher. The theme profile must not import it. Do not describe that switcher as the Dark theme profile. If removing it is required to stop a second dark generator from being the only dark path, stop and report instead of deleting it inside Stage 1.

## 8. resolveTheme and ThemeProvider

Keep the existing function signatures working for color and radius overrides.

A theme profile is an input beside the dictionary, not a replacement of it. Proposed shape, to be confirmed against the current `ResolveThemeInput` before coding:

- If no profile is passed, resolution matches today’s color and radius results, except `typography.scale` is gone.
- If a profile is passed, semantic colors in the profile are context overrides for the matching existing keys, and new keys are additional resolved values.
- Profile values must not rewrite protected primitives.
- Admin and cms still cannot inherit from each other.
- Failure still returns `ok: false` and ThemeProvider still renders the invalid alert. Do not fall back to the other context.

If adding a profile argument would break current callers, add an optional field on the existing input object rather than a second resolver.

## 9. Tests the authorized work must add or update

Do not claim these passed until they are executed.

1. **Profile completeness.** A new definition has every palette shade, both appearances, every section 10.3 role, and no `null` editable field.
2. **Dictionary lock.** After resolution without a profile, primary is `#2563eb`, accent is `#14b8a6`, surface is `#ffffff`, background is `#f5f7fb`, secondary is `#e8eef6`, secondary foreground is `#243044`, accent foreground is `#ffffff`, radii are `6px`, `12px`, `16px`.
3. **Profile mappings.** With the default profile applied, secondary resolves to `#7c3aed` and accent foreground resolves to `#0f172a`, while a second resolution without the profile still returns the dictionary literals.
4. **Scale.** Accept `0.6`, `1.0`, and `3.0`. Reject `0.5`, `3.1`, `0.95`, and `1.05`. Exactly 25 accepted values.
5. **Geometry.** A fixture element sets font size from the role and sets width, height, padding, border width, and radius from fixed lengths. Changing `typographyScale` from `1.0` to `2.0` changes the font size and a length line-height, and does not change the width, height, padding, border, or radius.
6. **Roles.** Button Text and Form Label Text can differ. Table Header Text and Table Cell Text can differ. Missing role fails validation rather than using an unspecified browser font.
7. **Light and Dark independence.** Mutating the Light primary reference does not change the Dark object. Dark was not produced by `DARK_SURFACE_OVERRIDES`.
8. **ThemeProvider regression.** Explicit `admin` and `cms` still resolve separately. An invalid contract still renders the alert. A missing provider still throws from `useTheme`.
9. **Treatment.** Default preset id is `enterprise-minimal` and `schemaVersion` is `1`. `validateTreatment` accepts the cloned configuration. An admin reference to `glass-neon` fails `TREATMENT_NOT_AUTHORIZED`. Studio allow-all behavior of `presetSelectionIssue` is unchanged.
10. **Storage.** Constructing a default definition in a test with a storage spy does not call `setItem` for `eaos.admin.visualTreatment.v1`, `eaos.studio.visualTreatment.v1`, or `theme.admin`. The test does not write a Midnight Glow document.
11. **Legacy scale read.** Preference id `md` maps to `1.0`. Preference id `sm` does not become `1.0` by rounding away `0.95` without `TYPOGRAPHY_SCALE_NOT_ON_STEP`, and the test does not write the preference back.
12. **Radius names.** Profile `sm` is `4px`. `primitive.radius.sm` remains `6px`.

## 10. Commands to run when authorized

Inspect the repo scripts before running. Expected shape:

- Frontend typecheck for `@eaos/design-tokens`, `@eaos/ui`, and `@eaos/druchi-studio`.
- The Studio unit test command that already runs `token-contract`, `token-resolver`, `theme-context`, and `admin-layout` tests.
- Lint, if the workspace already has a lint script for those packages. Do not add a linter.
- Do not run `dotnet` tests unless a C# file was changed. Stage 1 should not change C# files. If a C# file seems necessary, stop and report.

Record exact commands and counts. Do not claim a test passed unless it was executed.

## 11. Acceptance criteria and known limitations

Stage 1 is complete only when:

- The default profile validates with no blocking errors.
- D1 dictionary literals are unchanged in source.
- The eight-value scale API is gone and no selector still offers it.
- Scale changes font size only, proven by the geometry test.
- Treatment reference uses the existing validator and schema version `1`.
- Light and Dark are independent objects.
- No protected file in section 7 was modified.
- No browser treatment key or `theme.admin` row was written.
- The owner has not been told that Stage 2 has started.

Known limitations that must be stated in the implementation report:

- No designer UI, persistence, publish, or tenant isolation.
- No contrast engine.
- Dark seeds are an independent copy of the Light table because Version 1.3 has no distinct Dark table.
- Legacy `sm` (`0.95`) is not representable and is not rounded.
- Dynamic preset publication does not exist. Admin choices still come from the compiled registry plus the existing allowlist.
- Saved Midnight Glow documents are untouched and unmigrated.
- Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip are still not implemented (D5, later stage).

## 12. Authorization statement

The owner can authorize implementation by sending:

```text
Authorize EAOS-ADMIN-THEME-001 Stage 1 only.

Execute docs/tasks/EAOS-ADMIN-THEME-001-STAGE-1-AUTHORIZATION.md.
Decisions D1–D10 in docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md are binding.
Do not start Stage 2 or any later stage.
Do not commit or push.
```

Anything short of that explicit statement leaves this package unauthorized.
