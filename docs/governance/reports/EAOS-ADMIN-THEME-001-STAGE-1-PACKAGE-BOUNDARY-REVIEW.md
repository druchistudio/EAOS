# EAOS-ADMIN-THEME-001 — Stage 1 Package-Boundary Review

**Task:** EAOS-ADMIN-THEME-001  
**Date:** 4 December 2026  
**Status:** Stage 1 Package-Boundary Correction — Implementation Complete, Pending Owner Review  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046`  
**Expected HEAD:** `608cd1d21f935731c1464775a8e578d8105db046` — matches. No restore was required.

This review does not accept Stage 1, does not accept Stage 0, and does not start Stage 2.

## 1. Repository status before editing

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`.

The working tree was already dirty. Files relevant to this review, already present before the correction:

- Modified: `src/shared/frontend/design-tokens/src/contract.ts`, `index.ts`, `resolve.ts`, `src/shared/frontend/ui/src/theme-context.tsx`, and the Studio theme tests updated in Stage 1.
- Untracked: `src/shared/frontend/design-tokens/src/theme-definition.ts`, `theme-profile.ts`, `src/shared/frontend/ui/src/treatment/`, `src/clients/web/druchi-studio/src/elements/theme-definition.test.tsx`.
- `src/shared/frontend/ui/package.json` and `pnpm-lock.yaml` were already modified by earlier uncommitted work. This correction does not edit them.

No reset, clean, stash, checkout, commit, or push was used.

## 2. Package graph before the correction

| Package | Manifest dependencies | Entry |
|---|---|---|
| `@eaos/design-tokens` | none | `src/index.ts` |
| `@eaos/ui` | `@eaos/design-tokens`, `@tanstack/react-table`; React is a peer | `.` → `src/index.ts`; `./treatment` → `src/treatment/index.ts` |

`@eaos/ui` imports `@eaos/design-tokens` from `theme-context.tsx`, `button-compatibility.ts`, `data-table-compatibility.ts`, and `forms-compatibility.ts`.

The treatment modules do not import `@eaos/design-tokens`. Their imports stay inside the treatment folder, plus React in `host.tsx`, `surface.tsx`, and `applied-admin.tsx`.

`theme-profile.ts` nevertheless imported these internal files by relative path:

- `../../ui/src/treatment/defaults` — `cloneTreatment`, `defaultTreatment`
- `../../ui/src/treatment/permissions` — `presetSelectionIssue`
- `../../ui/src/treatment/presets` — `findPreset`
- `../../ui/src/treatment/types` — `TreatmentDefinition` type
- `../../ui/src/treatment/validate` — `validateTreatment`

Those paths bypass the `@eaos/ui/treatment` export map and tie design-tokens source layout to another package's internal files. `presets.ts` also loads and validates the compiled preset catalogue on import. The leaf modules do not import design-tokens, so this was not a runtime cycle. It was still source-level coupling.

## 3. What the profile needs

| Need | Owner |
|---|---|
| `TreatmentDefinition` and `schemaVersion` 1 | `treatment/types.ts` |
| `findPreset` | `treatment/presets.ts` |
| `presetSelectionIssue` and the six-id admin allowlist | `treatment/permissions.ts` |
| `cloneTreatment`, `defaultTreatment` | `treatment/defaults.ts` |
| `validateTreatment` | `treatment/validate.ts` |
| Theme profile identity, palettes, semantics, roles, layout | `design-tokens` |

`validate.ts` depends on `color.ts` and `types.ts`. `presets.ts` depends on `defaults.ts` and `validate.ts`. None of that chain imports design-tokens or React. Rendering, persistence, and React hosts stay in `@eaos/ui` and were not required by the profile factory.

## 4. Options

### Option A — Consume the existing `@eaos/ui` public API

`@eaos/ui/treatment` already exports `findPreset`, `presetSelectionIssue`, `cloneTreatment`, `defaultTreatment`, `validateTreatment`, and `TreatmentDefinition`.

Design-tokens cannot depend on that entry. `@eaos/ui` already depends on `@eaos/design-tokens`. A dependency in the other direction is a package cycle even if only the `./treatment` subpath is imported. Package dependencies are not subpath-scoped.

The treatment barrel also loads the renderer, persistence, and React hosts. Using it from design-tokens would pull UI into the token package.

Option A is not available.

### Option B — New lower-level treatment package

The dependency-free chain (`types`, `color`, `defaults`, `permissions`, `presets`, `validate`) could move to a new workspace package. Design-tokens and `@eaos/ui` would both depend on it, and the renderer would stay in `@eaos/ui`.

That package would have a real responsibility, but it is not proportionate here:

- The architecture baseline keeps the shared frontend boundary at `@eaos/ui` and `@eaos/design-tokens`. A third treatment package is a new architectural package, not a local import fix.
- Adding it changes `pnpm-lock.yaml`, which already contains unrelated uncommitted edits.
- The same functions can be called from `@eaos/ui` without moving the schema or adding a second registry.

Option B was not implemented.

### Option C — Keep the relative imports

The relative imports avoid a manifest cycle and do not duplicate the schema. They remain a bypass of the package export boundary. A safe correction exists on the dependency edge that is already legal, so the exception is not required.

## 5. Chosen correction

The treatment-aware factory now lives in `@eaos/ui`, which already depends on `@eaos/design-tokens` and already owns the treatment functions.

- `assembleDefaultThemeDefinition(visualTreatment)` in `@eaos/design-tokens` builds the approved profile from a supplied reference. It does not select, clone, or validate treatments.
- `createDefaultThemeDefinition()` and `validateDefaultThemeDefinition()` in `src/shared/frontend/ui/src/treatment/theme-profile.ts` call `findPreset`, `presetSelectionIssue`, `cloneTreatment`, `validateTreatment`, and `defaultTreatment`, then call the design-tokens assembler and `validateThemeDefinition`.
- Those two functions are exported from the existing `@eaos/ui/treatment` entry.
- Profile identity, colors, typography, radii, and shell dimensions are unchanged.
- No package manifest dependency was added. No lockfile edit. No second schema or preset catalogue.

### Graph after the correction

| Package | Manifest dependencies | Cross-package source imports |
|---|---|---|
| `@eaos/design-tokens` | none | Does not import `@eaos/ui` or `ui/src/treatment`. |
| `@eaos/ui` | `@eaos/design-tokens`, `@tanstack/react-table` | `treatment/theme-profile.ts` imports `@eaos/design-tokens`. Treatment selection stays inside `@eaos/ui`. |

There is no circular package dependency.

## 6. Files

| File | Change |
|---|---|
| `src/shared/frontend/design-tokens/src/theme-profile.ts` | Removed the five relative treatment imports. The profile assembler now receives a treatment reference. |
| `src/shared/frontend/design-tokens/src/index.ts` | Exports `assembleDefaultThemeDefinition` instead of the treatment-aware factory. |
| `src/shared/frontend/ui/src/treatment/theme-profile.ts` | New. Same Enterprise Minimal selection, clone, validation, and admin allowlist behavior as the Stage 1 factory. |
| `src/shared/frontend/ui/src/treatment/index.ts` | Re-exports the factory and validator. |
| `src/clients/web/druchi-studio/src/elements/theme-definition.test.tsx` | Imports the factory from `@eaos/ui/treatment`. |

No treatment registry, renderer, persistence, storage key, dictionary literal, radius, typography rule, or server file was edited.

`presets.ts`, `render.ts`, `persistence.ts`, `types.ts`, and `permissions.ts` were not modified.

## 7. Verification

`@eaos/design-tokens` and `@eaos/ui` have no typecheck or build script. Studio `tsc` typechecks their imported source.

| Command | Result |
|---|---|
| `pnpm --filter @eaos/druchi-studio typecheck` | Pass. `tsc --noEmit`, exit 0. |
| `pnpm --filter @eaos/druchi-studio test` | Pass. Vitest 3.2.7, 27 files, 218 tests, exit 0. Includes `theme-definition.test.tsx` (9) and `treatment-engine.test.tsx` (18). |
| `pnpm --filter @eaos/druchi-studio build` | Pass. `tsc -b && vite build`, exit 0. 2311 modules. |

The theme-definition tests still cover a valid default profile, dictionary colors without a profile, profile secondary `#7c3aed` and accent foreground `#0f172a`, the 25 scale steps, geometry, Light/Dark independence, `glass-neon` authorization failure, no treatment-storage writes, legacy `sm` `0.95`, and profile `sm` `4px` versus primitive `6px`.

## 8. D1–D10

D1–D10 were not reinterpreted. Dictionary literals, `typographyScale`, primitive radii, shell dimensions, future components, treatment schema version 1, the six-preset allowlist, saved theme documents, tenant ownership, and independent Light/Dark profiles are unchanged.

## 9. Remaining limitations

- Importing `createDefaultThemeDefinition` from `@eaos/ui/treatment` loads the treatment barrel, including the renderer. The factory module itself imports only the contract functions and design-tokens. A separate export subpath was not added.
- The treatment barrel now loads `@eaos/design-tokens` because of the factory. That follows the existing `@eaos/ui` dependency. It does not create a cycle.
- Dark is still an independent copy of Light. Legacy `sm` (`0.95`) is still not rounded. The live admin shell still does not apply the factory profile's semantic colors.
- Designer UI, persistence, publishing, tenant themes, the contrast engine, and the D5 components remain out of scope.

## 10. Recommendation

Accept this package-boundary correction. It is pending owner review. It does not accept Stage 1 or Stage 0, and it does not authorize Stage 2.
