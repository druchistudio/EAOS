# EAOS-DEV-003C — Repository Inspection

| Field | Value |
|---|---|
| Report | EAOS-DEV-003C repository inspection |
| Increment | EAOS-DEV-003C — Typography, Accessibility and Compatibility |
| Date | 1 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Ahead of origin | 1 commit |
| Inspection mode | Read-only against the existing working tree |
| Implementation | Not started |

## 1. Checkout

`git status -sb` at inspection:

`## feature/EAOS-DEV-003...origin/feature/EAOS-DEV-003 [ahead 1]`

The working tree already contains the uncommitted DEV-003A and DEV-003B source, plus governance documents. This inspection did not reset, stash, clean, discard, switch branches, commit, or push.

Modified at inspection:

- `pnpm-lock.yaml`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`
- `src/shared/frontend/design-tokens/package.json`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `src/shared/frontend/ui/src/index.ts`

Untracked source relevant to this increment:

- `src/clients/web/druchi-studio/src/elements/`
- `src/shared/frontend/design-tokens/src/contract.ts`
- `src/shared/frontend/design-tokens/src/resolve.ts`
- `src/shared/frontend/design-tokens/src/validate.ts`
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/theme-context.tsx`

## 2. Authoritative documents found

| Document | Location | Finding |
|---|---|---|
| Architecture v1.1 and v1.2 | `docs/architecture/EAOS-v1-architecture-v1.1.md`, `docs/architecture/EAOS-v1-architecture-v1.2.md` | Present. Task governance requires a specification, manifest, tests, and register updates. |
| Parent specification v0.3 | `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md` | C is the typography, accessibility, and compatibility increment. Sequence is A → B → C → D → E → F. |
| Increment plan v0.1 | `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md` | C readiness gate is accepted A and B, approval of DTS-181/186, and an exact manifest. |
| DTS-181 | `docs/specifications/druchi-elements/DTS-181-typography-and-accessibility-scale.md` | Present. Version 0.1. Status inside the file: Draft for owner review. |
| DTS-186 | `docs/specifications/druchi-elements/DTS-186-component-accessibility-and-compatibility.md` | Present. Version 0.1. Status inside the file: Draft for owner review. |
| Web Studio compatibility matrix | `docs/specifications/druchi-elements/DEV-003-WEB-STUDIO-COMPATIBILITY-MATRIX.md` | Present. Draft. Responsive ranges and the component compatibility record are specified. Web Studio registries are excluded. |
| DTS-182–185 | `docs/specifications/druchi-elements/DTS-182-185-SPECIFICATION-STATUS.md` | Status note only. Complete DTS-182, DTS-183, DTS-184, and DTS-185 files are not present. |
| DEV-003B implementation | `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md` | Owner accepted 1 December 2026. |

No second copy of DTS-181 or DTS-186 was found. The version lives in the document, not in the filename.

## 3. Package and public API

| Package | Path | Fact |
|---|---|---|
| `@eaos/design-tokens` | `src/shared/frontend/design-tokens` | Version 0.1.0. Contract version `"1"`. React-free. |
| `@eaos/ui` | `src/shared/frontend/ui` | Public value exports are exactly `BUTTON_TOKEN_REQUIREMENTS`, `Button`, `DRUCHI_ELEMENTS_PACKAGE`, `ThemeProvider`, and `useTheme`. |
| `@eaos/druchi-studio` | `src/clients/web/druchi-studio` | The only rendered consumer. |

`src/clients/web/saas-management` and `src/clients/web/application` do not contain an application that can compile against `@eaos/ui`. DTS-186's three-consumer compile criterion cannot be executed for those two boundaries.

The boundary test at `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` pins the five value exports and asserts that the default Button class contains `h-9`.

## 4. Token and theme facts

`tokenDictionary` in `src/shared/frontend/design-tokens/src/contract.ts` contains color and radius tokens plus `button.radius` and `button.focus`. It contains no typography key.

The value model already accepts `number`, `fontFamily`, `fontWeight`, `lineHeight`, and `letterSpacing`. `fontFamily` allows one family name of letters, digits, and spaces. A comma-separated stack does not match `FONT_FAMILY_PATTERN`. `validateTokenInput` rejects `var()`, `calc()`, `url()`, and expression text.

`resolveTheme` in `src/shared/frontend/design-tokens/src/resolve.ts` already renders a number as a string. Precedence, protected primitives, and the ban on deep merge stay as accepted in DEV-003B.

`ThemeProvider` in `src/shared/frontend/ui/src/theme-context.tsx` writes color variables only. `SCALAR_VALUE` accepts a hex color or a `px`/`rem` length. A unitless multiplier such as `1.6` does not pass that filter, so a scale cannot be copied through the current variable loop.

`defaultDesignTokens` remains the flat color and radius object. Theme Designer in `src/clients/web/druchi-studio/src/App.tsx` stores `font: "Inter"` under `eaos.studio.themeTokens.prototype.v1` and paints it only inside its own preview. That store is not the token contract.

`src/clients/web/druchi-studio/src/styles.css` sets a root font stack beginning with Inter. That rule is Studio shell CSS, not a design token.

## 5. Button and accessibility facts

`src/shared/frontend/ui/src/button.tsx` is a native `button`. Public props are `variant` (`default`, `secondary`, `outline`, `ghost`) and `size` (`sm`, `md`, `lg`), plus native button attributes except `size`. Defaults are `variant="default"`, `size="md"`, and `type="button"`.

Classes include `text-sm` or `text-xs`, fixed heights `h-8`, `h-9`, and `h-10`, `whitespace-nowrap`, and `transition-colors`. Focus uses `focus-visible:ring-2`. Disabled uses the native disabled attribute, `pointer-events-none`, and `opacity-50`.

No accessibility contract object, compatibility record, reduced-motion rule, or typography scale is implemented. No `browserslist` file exists. No axe or other accessibility package is installed.

Existing keyboard coverage is the Studio test that tabs to the gallery Default button, plus the accepted physical Tab pass on the Admin and CMS roots.

## 6. Toolchain

Studio scripts in `src/clients/web/druchi-studio/package.json`:

| Script | Command |
|---|---|
| test | `vitest run` |
| typecheck | `tsc --noEmit` |
| lint | `tsc --noEmit` |
| build | `tsc -b && vite build` |

Resolved versions recorded in `pnpm-lock.yaml`, not upgraded by this inspection:

- `react@19.3.1`
- `typescript@7.0.2`
- `tailwindcss@4.3.5`
- `vitest@3.2.7`
- `@testing-library/react@16.3.3`

`@eaos/ui` peers `react` `^19.0.0`. Approved stack remains .NET 10, React + TypeScript, Tauri 2, and Tauri 2 with Capacitor. No Vue, Electron, or .NET MAUI project is part of this increment.

`tsc -b` rewrites the tracked `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. DEV-003B left that file in place after review.

## 7. DTS gaps that block invention

DTS-181 states these items and also says they are not frozen:

- The font-family catalog.
- H1–H6 heading defaults.
- The numeric optional minimum readable size.

DTS-181 also asks for a live preview of headings, paragraphs, labels, buttons, inputs, tables, navigation, and dialogs. The repository has Button. It does not have those other DruChi Elements.

DTS-181's illustrative CSS uses `calc()` and `var()`. The accepted token validator rejects those strings as token values. The scale multiplier can be a number token. The `calc()` expression has to be emitted by the provider as CSS, not stored in the dictionary.

DTS-186 asks every interactive component to carry an accessibility contract, and asks SMP, DruChi Studio, and the tenant application to compile. Only Button and Studio exist.

These gaps are recorded for owner decision. They are not filled with invented values.

## 8. What a safe C slice can touch

A C implementation that stays inside the accepted architecture can:

- Add the eight protected multipliers and one semantic scale token to the existing dictionary.
- Teach the existing provider to emit a scale variable for the active context.
- Consume that variable from Button only after the owner approves the height-class change, because the boundary test pins `h-9`.
- Add Button compatibility metadata only after the owner approves the new public export, because the boundary test pins the export list.
- Show the two contexts in the existing Button Preview.

It must not replace the resolver, add a package, wire Theme Designer storage, or create inputs, tables, dialogs, or Web Studio registries.
