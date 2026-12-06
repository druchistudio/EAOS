# EAOS-ADMIN-THEME-001 — Stage 1 Implementation Report

**Task:** EAOS-ADMIN-THEME-001  
**Stage:** 1 — Theme Definition schema and versioned default profile  
**Date:** 4 December 2026  
**Status:** Implementation Complete — Pending Owner Review  
**Specification:** `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md`, Version 1.3  
**Authorization:** `docs/tasks/EAOS-ADMIN-THEME-001-STAGE-1-AUTHORIZATION.md`  
**Decisions:** `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md`, D1–D10 Owner Approved — 4 December 2026. D2's amended `typographyScale` decision is the typography contract used here.

This report records implementation and verification. It does not accept Stage 1, does not accept the Stage 0 inspection, and does not start Stage 2.

## Repository state

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `608cd1d21f935731c1464775a8e578d8105db046` (`608cd1d`, “dev-003 pahse1”) |
| Git writes | None. No commit, push, reset, clean, stash, or branch switch. |
| Working tree | Pre-existing uncommitted work remains. Stage 1 did not discard it. |

## What Stage 1 delivered

The Theme Definition contract lives in `src/shared/frontend/design-tokens/src/theme-definition.ts`. The versioned factory profile lives in `src/shared/frontend/design-tokens/src/theme-profile.ts`.

- Schema version is `1`. Profile version is `1`. Default id is `eaos-admin-default`.
- Identity matches the authorization: name `EAOS Admin Default`, empty description, theme version `1`, owner `eaos` / `eaos`, scope `global`, status `draft`, applicability `admin`, design mode `light`, runtime appearance `system`.
- Light and Dark are both required. Dark is `structuredClone` of the Light profile at factory time. They are independent objects. Dark is not an inversion and is not built from `DARK_SURFACE_OVERRIDES`.
- The default visual treatment is `findPreset("enterprise-minimal")`, checked with `presetSelectionIssue("admin", id)`, cloned, and passed through `validateTreatment`. `schemaVersion` stays `1`. If that preset were missing, the factory would use `defaultTreatment` and emit `TREATMENT_PRESET_UNAVAILABLE`. Creating the factory does not read or write browser storage.
- Profile radius names are `none` `0px`, `xs` `2px`, `sm` `4px`, `md` `6px`, `lg` `12px`, `xl` `16px`, `full` `9999px`. Those names are not the primitive token names. `primitive.radius.sm` remains `6px`, `md` `12px`, and `lg` `16px`.
- `TOKEN_CONTRACT_VERSION` stays `"1"`. No persisted token-contract payload was found that treats `"1"` as a promise that the eight typography primitives exist.
- `resolveTheme` still applies platform dictionary, product defaults, context overrides, then component overrides. An optional `appearance` adds profile color overrides before explicit context overrides, so an explicit override still wins. Without an appearance, color and radius results match the dictionary. `typography.scale` is no longer a token.
- ThemeProvider still requires an explicit `admin` or `cms` context. Invalid resolution still renders the alert and does not render children. `useTheme` still throws when no provider is present. An off-step `typographyScale` uses the same invalid alert.

The admin shell does not pass the default appearance into ThemeProvider. Rendered admin and CMS colors stay on the existing dictionary and the existing layout appearance switcher. The profile is available for a later stage to select. That keeps the factory profile from replacing saved theme documents or the current canonical colors.

## Typography migration

D2 removes the eight-value contract. `TYPOGRAPHY_SCALES`, `primitive.typography.*`, and semantic `typography.scale` are gone. The only scale is `typographyScale`: `0.6`–`3.0`, step `0.1`, default `1.0` (25 values).

Effective font size is the role's base size times the scale. A length line-height is multiplied. A unitless line-height is not. Weight, family, letter-spacing, transform, and italic are not multiplied. `--eaos-font-body` is the Primary Content size (`1rem` times the scale when no profile is passed). `html` and `body` font-size are not set. CSS `zoom` and `transform` are not used.

The Info Panel named scale selector is a number input named “Typography scale”. `ADMIN_TYPOGRAPHY` is removed. The admin shell CSS rule that set `min-height: calc(36px * var(--admin-type-scale))` is now `min-height: 36px`. Remaining `--admin-type-scale` uses are `font-size` and `font` shorthand. Shell dimensions stay 48px, 248px, and 76px.

### Legacy `0.95`

Read-time mapping of `eaos.studio.adminLayout.preferences.v1`:

| Stored id | Scale used | Diagnostic | Written back |
|---|---|---|---|
| `xxs`, `xs`, `md`, `lg`, `xl`, `xxl`, `xxxl` | `0.8`, `0.9`, `1`, `1.1`, `1.2`, `1.4`, `1.6` | none | The original `typographyId` is kept until the user changes the scale. |
| `sm` | `1.0` | `TYPOGRAPHY_SCALE_NOT_ON_STEP` | Not rounded to `1.0` or `0.9`. The stored id stays `sm`. |
| numeric `typographyScale` on a `0.1` step | that number | none | `typographyScale` is stored and `typographyId` is omitted. |

`AdminLayout` still writes preferences on mount. While `legacyTypographyId` is set, that write keeps `typographyId` and does not store a rounded scale.

## Decisions applied in code

- **D1.** Dictionary literals stay: secondary `#e8eef6`, secondary foreground `#243044`, accent foreground `#ffffff`. The profile maps secondary to `#7c3aed` and accent foreground to `#0f172a` only when an appearance is passed to `resolveTheme`.
- **D2.** One numeric scale. No parallel eight-value selector.
- **D3.** Profile `sm` is `4px` and is not `primitive.radius.sm`.
- **D4.** Profile layout records top bar `48px`, sidebar `248px`, collapsed sidebar `76px`, right panel `320px`, footer `28px`. The shell was not resized to `56px` / `256px` / `64px`.
- **D5.** Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip were not added. Button variants in the profile are semantic references only. Destructive maps to the error foreground, white, and the error border. No destructive Button component was added.
- **D6.** Treatment `schemaVersion` stays `1`. No per-preset version and no second catalogue.
- **D7.** Admin treatment choices still go through `presetSelectionIssue`. `glass-neon` fails `TREATMENT_NOT_AUTHORIZED` for admin. Studio allow-all behavior of that function is unchanged. There is no separate CMS allowlist; Stage 1 uses the admin check so the six-id allowlist is not bypassed.
- **D8.** No code path writes `theme.admin`, `eaos.admin.visualTreatment.v1`, or `eaos.studio.visualTreatment.v1`. Saved Midnight Glow documents were not read, replaced, or migrated.
- **D9.** No tenant ownership change and no change to `CK_AppConfiguration_PlatformOwner`.
- **D10.** `DARK_SURFACE_OVERRIDES` remains only in `admin-preferences.ts` for the existing layout switcher. `theme-profile.ts` does not import it. The Dark profile background is `#f5f7fb`, the same Light page color. The switcher is not the Dark theme profile.

## Compatibility choices

- **Top bar control role.** Section 8 names a control typography role that section 10.3 does not list. `TopBarNavigation.controlRole` points at `primary-content-text`. No 26th role was added.
- **Package boundary.** `@eaos/ui` already depends on `@eaos/design-tokens`. Declaring the reverse dependency would cycle the packages. `theme-profile.ts` imports the existing treatment modules by relative path (`../../ui/src/treatment/...`). Those modules do not import design tokens. The calls are still `findPreset`, `presetSelectionIssue`, `cloneTreatment`, `validateTreatment`, and `defaultTreatment`. This is not a second treatment schema.
- **Footer active step.** Footer selected and hover backgrounds are inherit references, so the footer active background is a ref. Validation emits `ACTIVE_STEP_UNRESOLVED`. That code is a warning. The default profile has no blocking errors. Palette selections that can move one shade, such as sidebar primary `700` to `800`, store the next shade and do not warn.
- **Preference key.** `eaos.studio.adminLayout.preferences.v1` still stores layout preferences. It does not store a Theme Definition. The typography field changed from `typographyId` to `typographyScale`, with the legacy id preserved as described above.
- **`buildAdminContextOverrides`.** The typography-id argument is removed. The function no longer emits `typography.scale`.
- **Treatment dark colors inside the clone.** Enterprise Minimal's own treatment configuration includes a dark surface color `#1a2433`. That value travels with the cloned treatment. It is not the profile semantic background and it is not `DARK_SURFACE_OVERRIDES`.

## Files changed for Stage 1

New:

- `src/shared/frontend/design-tokens/src/theme-definition.ts`
- `src/shared/frontend/design-tokens/src/theme-profile.ts`
- `src/clients/web/druchi-studio/src/elements/theme-definition.test.tsx`
- `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-IMPLEMENTATION-REPORT.md`

Updated:

- `src/shared/frontend/design-tokens/src/contract.ts`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/design-tokens/src/resolve.ts`
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-preferences.ts`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/layout/AdminLayout.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout-context.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminInfoPanel.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout.test.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`
- `src/clients/web/druchi-studio/src/elements/token-contract.test.ts`
- `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts`
- `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx`

Governance status updates, appended or status-only:

- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md`
- `docs/tasks/EAOS-ADMIN-THEME-001-STAGE-1-AUTHORIZATION.md` (execution status only; the package body was not rewritten)

The Stage 0 inspection report was not rewritten.

## Protected files

These were not modified by Stage 1:

- `src/shared/frontend/ui/src/treatment/presets.ts`
- `src/shared/frontend/ui/src/treatment/render.ts`
- `src/shared/frontend/ui/src/treatment/persistence.ts`
- `src/shared/frontend/ui/src/treatment/types.ts`
- `src/shared/frontend/ui/src/treatment/permissions.ts`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AdminThemeConfigurationRules.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/AppConfigurationEntityConfiguration.cs`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationService.cs`

No C# file was changed for this stage. `dotnet` tests were not run. Pre-existing uncommitted server files were left as they were.

## Verification

`@eaos/design-tokens` and `@eaos/ui` have no `typecheck` or `lint` script. Studio `tsc --noEmit` typechecks their imported source, including the new theme modules and the relative treatment imports.

| Command | Result |
|---|---|
| `pnpm --filter @eaos/druchi-studio typecheck` | Pass. `tsc --noEmit`, exit 0. Re-run after the missing-role assertion, exit 0. |
| `pnpm --filter @eaos/druchi-studio lint` | Pass. Same `tsc --noEmit` script, exit 0. |
| `pnpm --filter @eaos/druchi-studio test` | Pass. Vitest 3.2.7, 27 files, 218 tests, exit 0. Started 16:49. |
| `pnpm --filter @eaos/druchi-studio exec vitest run src/elements/theme-definition.test.tsx` | Pass. 9 tests, exit 0. Re-run after the missing-role and Light/Dark mutation assertions. Started 16:52. |
| `pnpm --filter @eaos/druchi-studio build` | Pass. `tsc -b && vite build`, exit 0. 2316 modules. `dist/` is gitignored. |

The first full test run in this stage failed two assertions. One still expected `calc(1rem * var(--eaos-type-scale))`. The other rejected `#1a2433` anywhere in the Dark profile, including the cloned treatment's own dark surface. Both assertions were corrected and the suite was re-run to the pass recorded above. The later theme-definition re-run covers the two assertions added after that full run: a missing `button-text` role fails `TYPOGRAPHY_ROLE`, and writing Light primary `500` does not change Dark primary `500`.

Section 9 coverage is in `theme-definition.test.tsx`, `token-contract.test.ts`, `token-resolver.test.ts`, `theme-context.test.tsx`, `admin-layout.test.tsx`, and `ButtonPreview.test.tsx`.

## Known limitations

- No Theme Designer UI, theme persistence, publishing, or tenant isolation.
- No contrast engine. Contrast is not reported as pass or fail.
- Dark seeds are an independent copy of the Light table because Version 1.3 has no distinct Dark color table.
- Legacy `sm` (`0.95`) is not representable on the `0.1` grid and is not rounded.
- Dynamic preset publication does not exist. Admin choices still come from the compiled registry plus the existing allowlist.
- Saved Midnight Glow documents are untouched and unmigrated.
- Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip are not implemented.
- The live admin shell still resolves dictionary colors. It does not yet render the default profile's semantic colors.
- The default profile carries the `ACTIVE_STEP_UNRESOLVED` warning for the footer active background.

## Unresolved

None that block Stage 1 verification. The warning and the unwired live profile are recorded above and are left for a later authorized stage.
