# EAOS-ADMIN-THEME-001 — Stage 2 Increment 2

**Task:** EAOS-ADMIN-THEME-001-S2-I2  
**Date:** 4 December 2026  
**Stage:** Stage 2 — DruChi Elements standardization  
**Increment:** 2 — Button  
**Status:** Implementation Complete — Pending Owner Review

This increment makes the existing Button consume the semantic color variables and the `button-text` role. It does not accept Stage 2. It does not start Increment 3.

## Preflight

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD before and after | `608cd1d21f935731c1464775a8e578d8105db046` |
| Working tree | Already dirty. Those changes were preserved. No reset, clean, stash, restore, checkout, commit, or push. |

Button is exported from `@eaos/ui` as `Button`. Props remain `variant` (`default`, `secondary`, `outline`, `ghost`), `size` (`sm`, `md`, `lg`), native button attributes except `size`, and the existing treatment props. `BUTTON_COMPATIBILITY` and `BUTTON_TOKEN_REQUIREMENTS` were not changed.

Supported states found in the implementation: Default, Hover, Focus-visible, and Disabled. Active/Pressed and Loading are not present. `pending` and `aria-busy` are not Button props.

The semantic dictionary already publishes primary, primary foreground, secondary, secondary foreground, accent, accent foreground, background, surface, input, and focus. It does not publish foreground, surface foreground, muted, or a separate hover color. Those were not invented. The profile’s destructive button is not a public variant and was not added.

The size API set font size to a fraction of `--eaos-font-body`. That conflicted with `button-text`. The public size prop remains. It now changes min-height and padding only.

## Semantic mappings

| Variant | Background | Foreground | Border | Hover |
|---|---|---|---|---|
| default | `--color-primary` | `--color-primary-foreground` | none | `hover:bg-primary/90` on the same primary token |
| secondary | `--color-secondary` | `--color-secondary-foreground` | none | `hover:bg-secondary/80` on the same secondary token |
| outline | `--color-background` | inherited | `--color-input` | `--color-accent` and `--color-accent-foreground` |
| ghost | transparent | inherited | none | `--color-accent` and `--color-accent-foreground` |

Focus uses `--color-focus` through the existing ring style. Admin and CMS still resolve through ThemeProvider. No new theme context was added.

Not mapped, and left for owner review: a rest-state foreground for outline and ghost, muted colors, surface foreground, and a distinct hover token. None of those exist as dictionary tokens.

## Typography

ThemeProvider publishes `--eaos-button-text-size`, `--eaos-button-text-weight`, `--eaos-button-text-line-height`, `--eaos-button-text-letter-spacing`, `--eaos-button-text-transform`, and `--eaos-button-text-style`.

When an appearance is passed, those values come from `resolveRoleStyle` and `resolveRole` for `button-text`, including the role font family. When no appearance is passed, the size is the role’s `sm` step times `typographyScale` (`0.875rem` at scale 1). Weight stays 500, line height stays 1.4, letter spacing stays `0em`, and the font family is inherited. That path does not load a treatment preset.

Button reads those variables for every size. A caller `style` can still override them.

## States

| State | Result |
|---|---|
| Default | Implemented. Semantic fill and foreground above. |
| Hover | Implemented. Same semantic fill or accent. No separate hover token. |
| Focus-visible | Implemented. Existing ring class and `--color-focus`. |
| Disabled | Implemented. Native `disabled`, opacity, and no pointer events. |
| Active/Pressed | Not supported. Not added. |
| Loading | Not supported. Not added. |
| Selected, Read-only, Error, Success | Not supported. Not added. |

## Compatibility

The public name, export, props, variants, sizes, click behavior, disabled behavior, and keyboard activation are unchanged. Existing treatment props still merge after the role style.

## Compliance matrix

The Button row stays **Partial**. Semantic colors and `button-text` are implemented for the tokens that exist. Radius, density, elevation, unsupported states, and contrast remain gaps. Other rows keep their classifications. The ThemeProvider typography cell now records that `button-text` variables are published. Its status stays Partial.

Markdown: `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`, regenerated from the matrix source.

## Files

Changed:

- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx` (Button color assertion only)
- `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`
- `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

Added:

- `src/clients/web/druchi-studio/src/elements/button-semantic.test.tsx`
- `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-2-REPORT.md`

`button.tsx` and `theme-context.tsx` were already modified before this increment. This increment edited them again and did not discard the earlier work.

## Verification

| Command | Result |
|---|---|
| Focused Button, boundary, preview, compliance, and treatment tests | Passed. 5 files, 37 tests. |
| `pnpm --filter @eaos/druchi-studio typecheck` | Passed. |
| `pnpm --filter @eaos/druchi-studio lint` | Passed. The script is `tsc --noEmit`. |
| `pnpm --filter @eaos/druchi-studio test` | Passed. 29 files, 226 tests. |
| `pnpm --filter @eaos/druchi-studio build` | Passed. 2311 modules. |

Browser appearance was not verified. WCAG conformance is not claimed. Contrast remains Not Verified.

## Boundaries

D1–D10, the Stage 1 profile contract, the package-boundary correction, and Stage 2 scope decisions 1–7 are unchanged. No dictionary literal, Theme Definition schema, public Button API, Navigation, Footer, admin shell, D5 component, density setting, or treatment preset was added. Increment 3 was not started.

## Deferred

- Outline and ghost rest text stay inherited until a foreground token exists.
- Hover has no token of its own.
- Radius, density, elevation, and motion settings stay out of this increment.
- Active/Pressed and Loading stay unsupported.
- Full role-to-page mapping remains Stage 7.
