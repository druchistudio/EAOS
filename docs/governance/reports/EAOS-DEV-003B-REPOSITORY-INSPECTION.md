# EAOS-DEV-003B — Repository Inspection

**Task:** EAOS-DEV-003B — Tokens and Theme Context  
**Parent:** EAOS-DEV-003 — DruChi Elements  
**Inspection date:** 1 December 2026  
**Execution mode:** Read-only inspection. Implementation was not performed.

**Inspection status:** PASS  
**Git preflight:** PASS  
**Unexpected source changes:** NO  
**Repository files modified by the inspection:** NO  
**Packages installed:** NO  
**Git state changed by the inspection:** NO  
**Implementation readiness:** NOT AUTHORIZED — report only

The owner directed this inspection by instructing the agent to follow `docs/tasks/DEV-003B-REPOSITORY-INSPECTION-PROMPT.md`. The approval register checkboxes for B-APP-01 through B-APP-21 are still unchecked. This report does not mark them approved and does not authorize implementation.

## 1. Git preflight

| Check | Result |
|---|---|
| Root | `D:/GitHub/EAOS/DruChi-EAOS` |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Tracking | Ahead of `origin/feature/EAOS-DEV-003` by 1 commit (`f78842e` message: `dev-003 start`) |
| Staged changes | None |
| `git diff --stat` | 6 files, 48 insertions, 4 deletions |

Working tree after `git status --short --branch`:

```text
## feature/EAOS-DEV-003...origin/feature/EAOS-DEV-003 [ahead 1]
 M pnpm-lock.yaml
 M src/clients/web/druchi-studio/src/App.test.tsx
 M src/clients/web/druchi-studio/src/App.tsx
 M src/clients/web/druchi-studio/src/styles.css
 M src/shared/frontend/ui/package.json
 M src/shared/frontend/ui/src/index.ts
?? docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md
?? docs/governance/reports/EAOS-DEV-003A-2-REPOSITORY-INSPECTION.md
?? docs/governance/reports/EAOS-RPT-20261201-001-DEV003A-2.md
?? docs/specifications/druchi-elements/DTS-179-design-tokens-and-theme-engine-v0.1.md
?? docs/specifications/druchi-elements/DTS-180-admin-and-cms-theme-isolation-v0.1.md
?? docs/tasks/DEV-003B-REPOSITORY-INSPECTION-PROMPT.md
?? docs/tasks/EAOS-DEV-003B-SPECIFICATION-v0.1.md
?? docs/tasks/README-DEV-003B-PACKAGE-v0.1.md.md
?? src/clients/web/druchi-studio/src/elements/
?? src/shared/frontend/ui/src/button.tsx
```

`src/clients/web/druchi-studio/src/elements/` contains:

- `ButtonPreview.tsx`
- `ButtonPreview.test.tsx`
- `druchi-elements-boundary.test.tsx`

Comparison with `EAOS-RPT-20261201-001` section 13: the six modified paths and the A-1/A-2 untracked source paths match that report. The diffs are the A-1 UI package/lockfile change and the A-2 Studio preview change. No further source edit is present.

The six extra untracked documents are the DEV-003B specification package this inspection was told to read. They are governance inputs, not a mutation of A-1/A-2 code. Inspection continued on that basis.

Ignored build output from the A-2 build is still present and was only read: `src/clients/web/druchi-studio/dist/assets/index-3f7l-xTK.css` and `index-DvfgNg4F.js`. `dist/` is gitignored. `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` is tracked and clean.

No test, typecheck, lint, or build command was run. No package was installed. No git command changed HEAD, the index, or the working tree.

## 2. Files inspected

Governance and specification:

- `docs/tasks/DEV-003B-REPOSITORY-INSPECTION-PROMPT.md`
- `docs/tasks/EAOS-DEV-003B-SPECIFICATION-v0.1.md`
- `docs/tasks/README-DEV-003B-PACKAGE-v0.1.md.md`
- `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md`
- `docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/reports/EAOS-DEV-003A-2-REPOSITORY-INSPECTION.md`
- `docs/governance/reports/EAOS-RPT-20261201-001-DEV003A-2.md`
- `docs/specifications/druchi-elements/DTS-179-design-tokens-and-theme-engine-v0.1.md`
- `docs/specifications/druchi-elements/DTS-179-design-tokens-and-theme-engine.md`
- `docs/specifications/druchi-elements/DTS-180-admin-and-cms-theme-isolation-v0.1.md`
- `docs/specifications/druchi-elements/DTS-180-admin-and-cms-theme-isolation.md`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`
- `docs/architecture/EAOS-ARCHITECTURE-BASELINE-FULL.md` (theme section)
- `docs/architecture/EAOS-ARCHITECTURE-DECISION-REGISTER.md` (TECH-022, REPO-015, P-015)

Workspace and packages:

- `package.json`
- `pnpm-workspace.yaml`
- `pnpm-lock.yaml` (importer sections and Tailwind 4.3.5 entries)
- `.gitignore`
- `src/shared/frontend/design-tokens/package.json`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/api-client/package.json`
- `src/shared/frontend/auth-client/package.json`
- `src/shared/frontend/auth-client/src/index.ts`
- `src/shared/frontend/identity-ui-kit/package.json`
- `src/shared/frontend/identity-ui-kit/src/index.ts`
- `src/shared/frontend/utilities/package.json`
- `src/shared/frontend/utilities/src/index.ts`

Studio, consumers, and generated CSS:

- `src/clients/web/druchi-studio/package.json`
- `src/clients/web/druchi-studio/vite.config.ts`
- `src/clients/web/druchi-studio/tsconfig.json`
- `src/clients/web/druchi-studio/src/main.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/src/test/setup.ts`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx`
- Existing `dist/assets/index-3f7l-xTK.css` (read; not rebuilt)

Placeholders confirmed by directory listing and README or `.gitkeep` only:

- `src/clients/web/saas-management/README.md`
- `src/clients/web/application/README.md`
- `src/clients/desktop/tauri-shell/README.md`
- `src/clients/mobile/tauri-capacitor-shell/README.md`
- `tests/architecture/.gitkeep`
- `tests/clients/.gitkeep`
- `tests/contracts/.gitkeep`
- `tests/end-to-end/.gitkeep`

Server test projects under `tests/server` and `tests/integration` are AppConfiguration tests. They do not reference design tokens or theme context. They were not executed.

## 3. Package graph and consumers

Root package `eaos` `0.1.0`. Scripts: `dev`, `build` (`pnpm -r build`), `typecheck` (`pnpm -r typecheck`), `lint` (`pnpm -r lint`). There is no root test script.

`pnpm-workspace.yaml` includes `src/clients/web/*` and `src/shared/frontend/*`.

| Package | Path | Scripts | Runtime surface |
|---|---|---|---|
| `@eaos/design-tokens` `0.1.0` | `src/shared/frontend/design-tokens` | None | `defaultDesignTokens`, type `DesignTokens`. No `exports` field. `main` and `types` point at `src/index.ts`. |
| `@eaos/ui` `0.1.0` | `src/shared/frontend/ui` | None | `exports["."]` is `./src/index.ts`. Peer `react` `^19.0.0`. Dev `@types/react` `^19.0.0`. No TypeScript config. |
| `@eaos/api-client` | `src/shared/frontend/api-client` | None | Used by Studio App Configuration. |
| `@eaos/auth-client` | `src/shared/frontend/auth-client` | None | Audience types only. |
| `@eaos/identity-ui-kit` | `src/shared/frontend/identity-ui-kit` | None | Package-name constant only. |
| `@eaos/utilities` | `src/shared/frontend/utilities` | None | `isNonEmpty`. |
| `@eaos/druchi-studio` `0.1.0` | `src/clients/web/druchi-studio` | `dev`, `build`, `typecheck`, `lint`, `test` | The only workspace application with source. |

TECH-022 and REPO-015 place DruChi Elements in `src/shared/frontend/ui/` and design tokens in `src/shared/frontend/design-tokens/`. DTS-177 records the same token path. `@eaos/design-tokens` is the approved owner. The module is a flat object, so the token engine still has to be added inside that package. A second token package is not justified.

`@eaos/ui` consumers, by import:

- `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx`

`@eaos/design-tokens` is a `workspace:*` dependency of `@eaos/druchi-studio` and a lockfile link. No TypeScript or CSS file imports it.

SMP (`src/clients/web/saas-management`) and the tenant application (`src/clients/web/application`) are README boundaries only. They are not workspace packages and do not consume either library. Desktop and mobile shells are the same kind of placeholder. `tests/architecture` has no test runner and no test file.

The only frontend test runner is Studio Vitest 3, jsdom, `@testing-library/react` and `@testing-library/user-event`, configured in `vite.config.ts` with `src/test/setup.ts`. The A-1 boundary test lives in Studio because `@eaos/ui` has no test script. Token tests have to follow that pattern unless the owner separately approves a devDependency and script on the shared package.

Exact Studio commands:

- `pnpm --filter @eaos/druchi-studio test` — `vitest run`
- `pnpm --filter @eaos/druchi-studio typecheck` — `tsc --noEmit`
- `pnpm --filter @eaos/druchi-studio lint` — `tsc --noEmit`
- `pnpm --filter @eaos/druchi-studio build` — `tsc -b && vite build`

`build` rewrites the tracked file `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. The proposed token tasks do not need `build`. Shared packages declare no `typecheck` script, so Studio `tsc --noEmit` checks token files only when Studio source imports them.

There is no `tailwind.config.js`, no PostCSS config, and no ESLint config. Tailwind is `tailwindcss@4.3.5` with `@tailwindcss/vite@4.3.5`, both recorded in `pnpm-lock.yaml`. Vite calls `tailwindcss()` with no options.

## 4. Token inventory

`src/shared/frontend/design-tokens/src/index.ts` is the entire token implementation:

```ts
export const defaultDesignTokens = {
  color: {
    primary: "#2563eb",
    accent: "#14b8a6",
    surface: "#ffffff",
    background: "#f5f7fb"
  },
  radius: { sm: "6px", md: "12px", lg: "16px" }
} as const;
```

There is no layer field, no contract version, no required/optional flag, no Admin namespace, no CMS namespace, no reference syntax, no validator, no resolver, no CSS file, and no generated token CSS. Package version `0.1.0` is the npm package version, not a separate token-contract version.

A second literal with the same four colors, plus `radius: "12"` and `font: "Inter"`, lives in `App.tsx` as `defaultTokens`. It is not imported from `@eaos/design-tokens`.

A third set lives in the DEV-003A-2 `@theme` block in `styles.css`. Its own comment says it is Studio-preview-only styling, not the token contract, not a resolver, and not an Admin or CMS context.

Button does not read either object. It emits Tailwind class names. Those names are not a token dictionary.

| Key | Layer in code | Type in code | Owner / path | Consumers | Collision / deprecation | Recommendation |
|---|---|---|---|---|---|---|
| `color.primary` `#2563eb` | Unlayered | 6-digit hex | `@eaos/design-tokens` `src/index.ts` | None | Same hex in Theme Designer `primary` and A-2 `--color-primary`. Button `bg-primary` reads the CSS variable, not this object. | Keep the object unchanged. Candidate platform default for a semantic primary. Do not retarget the existing export. |
| `color.accent` `#14b8a6` | Unlayered | 6-digit hex | same | None | Theme Designer `accent` matches `#14b8a6`. A-2 `--color-accent` is `#e7eefb`. Button hover uses the CSS variable. | Conflict. Do not copy the A-2 accent into the dictionary. Owner chooses the canonical accent before the dictionary is frozen. |
| `color.surface` `#ffffff` | Unlayered | 6-digit hex | same | None | Stored by Theme Designer and not applied to the preview tree. No `--color-surface` utility. A-2 `--color-background` is this same white. | Leave on the legacy object. Not a Button requirement. |
| `color.background` `#f5f7fb` | Unlayered | 6-digit hex | same | None | Theme Designer page canvas matches `#f5f7fb`. Button `bg-background` and A-2 `--color-background` are `#ffffff`. The word "background" already means two different surfaces. | Conflict. Dictionary must distinguish page canvas from the Button fill. Do not overload one key. |
| `radius.sm` `6px`, `radius.md` `12px`, `radius.lg` `16px` | Unlayered | `<number>px` string | same | None | Tailwind `.rounded-md` is `var(--radius-md)` and the built CSS sets `--radius-md: .375rem` (6px), which matches `radius.sm`, not `radius.md`. Theme Designer stores one unitless radius `"12"` and paints it as inline pixels on its own preview buttons. | Do not alias `radius.md` to Tailwind `--radius-md`. |
| Theme Designer `font` `Inter` | Prototype field | Select label | `App.tsx` `defaultTokens` | Theme Designer inline `fontFamily` only | Studio `:root` also sets a font stack that starts with Inter. Not a design-token export. | Leave in the prototype. Out of the Button slice. Typography remains DEV-003C. |
| A-2 `--color-primary` `#2563eb` | Tailwind `@theme` on `:root,:host` | CSS color | `styles.css` | Generated `.bg-primary` | Agrees with `color.primary`. Global, so every unscoped element inherits it. | Retain for the A-2 preview. Do not treat it as the canonical dictionary. |
| A-2 `--color-primary-foreground` `#ffffff` | same | CSS color | `styles.css` | `.text-primary-foreground` | Absent from `@eaos/design-tokens`. | Required by current Button. Add to the proposed dictionary as semantic. |
| A-2 `--color-secondary` `#e8eef6` | same | CSS color | `styles.css` | `.bg-secondary` | Absent from both token objects. | Required by current Button. Proposed semantic. Preview value only until the owner freezes it. |
| A-2 `--color-secondary-foreground` `#243044` | same | CSS color | `styles.css` | `.text-secondary-foreground` | Absent from both token objects. | Same as secondary. |
| A-2 `--color-accent` `#e7eefb` | same | CSS color | `styles.css` | `.hover:bg-accent` | Disagrees with `color.accent` `#14b8a6`. | Do not promote this hex to the canonical accent without an owner decision. |
| A-2 `--color-accent-foreground` `#1e3a5f` | same | CSS color | `styles.css` | `.hover:text-accent-foreground` | Absent from `@eaos/design-tokens`. | Required by current Button once accent is chosen. |
| A-2 `--color-background` `#ffffff` | same | CSS color | `styles.css` | `.bg-background` | Disagrees with token/Theme Designer background `#f5f7fb`. Matches `color.surface`. | Name the Button fill separately from the page canvas before freeze. |
| A-2 `--color-input` `#d5deea` | same | CSS color | `styles.css` | `.border-input` | Absent from both token objects. | Required by outline Button. Proposed semantic. |
| A-2 `--default-ring-color` `#2563eb` | `@theme` input | Compiled away | `styles.css` | Focus ring fallback | Not present as a variable in `index-3f7l-xTK.css`. The rule is `var(--tw-ring-color,#2563eb)`. | Canonical name should be a semantic focus color. The provider can also set `--tw-ring-color` so the existing rule follows the active root. |
| Button `h-8` / `h-9` / `h-10` | Tailwind spacing utilities | `calc(var(--spacing) * n)` | `button.tsx` | Studio preview | Not `defaultDesignTokens`. Not `--button-height`. A-2 measured 32 / 36 / 40px. | Leave the classes in place for the first slice. |
| Button `rounded-md` | Tailwind radius utility | `var(--radius-md)` = `.375rem` | `button.tsx` | Studio preview | Not token `radius.md` (12px). | Leave the class. Do not retarget `--radius-md` to 12px inside the A-2 block. |
| Button `shadow-sm` | Tailwind shadow utility | Literal shadow using `--tw-shadow-color` | `button.tsx` | Studio preview | No shadow token exists. DTS examples include `--shadow-card`. | Structured shadow can wait. Arbitrary CSS strings stay disallowed. |
| DTS examples `--color-foreground`, `--color-card`, `--color-border`, `--color-muted`, `--color-muted-foreground`, `--color-destructive`, `--radius-default`, `--shadow-card`, `--button-height`, `--button-radius`, `--button-font-size`, `--input-*`, `--table-row-height`, `--card-radius` | Specified examples, not code | — | DTS-179 | No code consumer | Would be new keys. Button does not read them. | Keep them out of the required Button set. They are not a frozen dictionary. |

Proposed Button-required semantic keys, for owner freeze before any contract file is written:

- primary color, primary foreground, secondary color, secondary foreground, accent color, accent foreground, button fill (the value behind `bg-background`), input border, focus ring.

Proposed optional legacy keys, same context only, with no cross-context fallback:

- page canvas, surface, radius sm/md/lg, as carried by `defaultDesignTokens`.

No code defines protected platform constraints, deprecation status, or a reference syntax. Existing values are hex literals and `px` strings only.

## 5. Admin and CMS theme inventory

| Implementation | Classification | Evidence |
|---|---|---|
| `ThemeDesigner` in `App.tsx` | Local-only preview prototype | One component. Fields: `primary`, `accent`, `surface`, `background`, `radius`, `font`. Preview is inline style on `.preview-app` and on two native preview buttons. `surface` is edited and stored and is not read by the preview JSX. Save runs `flashSaved` only. |
| `eaos.studio.themeTokens.prototype.v1` | Local-only persistence | `useState(readTokens)` plus `localStorage.setItem` on every change. Invalid JSON falls back to `defaultTokens`. There is no draft-versus-applied split: the edit is the stored value. |
| Admin theme context | Absent | No `admin` identifier, provider, namespace, or second designer. |
| CMS theme context | Absent | No `cms` identifier, provider, namespace, or second designer. |
| React context / provider / hook | Absent | No `createContext` in `src`. |
| Global active-theme singleton | Absent | Theme state is component state in `App`. |
| URL or hostname theme inference | Absent | Section state is `useState`, not a router. |
| A-2 `@theme` block | Temporary Studio preview | Comment in `styles.css`. Values land on `:root,:host` in the built CSS. One global namespace. |
| `@eaos/design-tokens` | Unused platform default object | No Admin/CMS split and no importer. |
| Theme persistence API, database, SMP, provisioning | Absent from this surface | No theme endpoint in the inspected Studio theme path. App Configuration uses a different key, `eaos.studio.appConfiguration.prototype.v1`, which startup removes, and the SaaS Management API. That path is out of scope. |

The architecture's two designers are not implemented. One prototype serves the Studio screen labeled Theme Designer. It does not theme `Button`.

## 6. Button compatibility

Public exports from `@eaos/ui`: value `Button`, value `DRUCHI_ELEMENTS_PACKAGE`, types `ButtonProps`, `DruChiElementProps`, `DruChiElementVariant`.

`druchi-elements-boundary.test.tsx` locks the runtime value keys to exactly `Button` and `DRUCHI_ELEMENTS_PACKAGE`. Any new runtime export fails that test until the expectation is updated in the same change.

`Button` props: native button attributes except `size`, plus `variant` (`default` \| `secondary` \| `outline` \| `ghost`, default `default`) and `size` (`sm` \| `md` \| `lg`, default `md`). `className` is appended. There is no `tailwind-merge`. Defaults include `type="button"`, `data-variant`, and `data-size`.

Color classes and the built CSS:

| Class | Generated rule in `index-3f7l-xTK.css` |
|---|---|
| `bg-primary` | `background-color: var(--color-primary)` |
| `text-primary-foreground` | `color: var(--color-primary-foreground)` |
| `bg-secondary` | `background-color: var(--color-secondary)` |
| `text-secondary-foreground` | `color: var(--color-secondary-foreground)` |
| `border-input` | `border-color: var(--color-input)` |
| `bg-background` | `background-color: var(--color-background)` |
| `hover:bg-accent` | `background-color: var(--color-accent)` |
| `hover:text-accent-foreground` | `color: var(--color-accent-foreground)` |
| `hover:bg-primary/90` | Fallback `#2563ebe6`. With `color-mix`, `color-mix(in oklab, var(--color-primary) 90%, transparent)`. |
| `hover:bg-secondary/80` | Fallback `#e8eef6cc`. With `color-mix`, `color-mix(in oklab, var(--color-secondary) 80%, transparent)`. |
| `focus-visible:ring-2` | `var(--tw-ring-color, #2563eb)` |
| `rounded-md` | `var(--radius-md)` with default `.375rem` |
| `h-8` / `h-9` / `h-10` | `calc(var(--spacing) * 8/9/10)` |
| `shadow-sm` | Literal Tailwind shadow |

A context root that sets the `--color-*` variables changes Button color without a public prop change, because the utilities call `var()`. The provider must write the full resolved set. An omitted variable inherits `:root`, and `:root` currently holds the A-2 preview theme. That inheritance would leak the Studio preview into a context that left a token unset.

The focus ring follows `--tw-ring-color` when that variable is set on the same root. It does not follow `--color-primary`. Height, radius, and shadow stay on Tailwind defaults unless `button.tsx` changes. Those class changes are a later decision. They are not required to prove two color contexts.

`ButtonPreview` can host two provider roots on the existing Components screen. SMP and the tenant app cannot render Button until those applications exist. Studio can.

No other DruChi Elements component exists. Button remains the first integration target.

## 7. Tailwind and CSS

Entry is the first line of `styles.css`: `@import "tailwindcss"`. The A-2 lines add `@source "../../../../shared/frontend/ui/src"` and one `@theme` block. Scanning includes `src/shared/frontend/ui/src`. Importing `Button` does not by itself scan that file; the `@source` directive does.

Semantic utilities already emit `var(--color-…)`. Multiple DOM roots can carry different copies of those variables. `@theme` itself is global. It defines the utility once and the default value on `:root,:host`. It cannot represent two namespaces.

`@eaos/ui` is outside Studio's `tsconfig` `include`, which is `"src"`. Studio still typechecks imported modules. Token sources become part of that check when a Studio test imports them.

No shared Tailwind preset exists. `identity-ui-kit` has no CSS.

## 8. B-APP feasibility

Register checkboxes are unchecked. The rows below judge the recommended option against the checkout. They do not change the recommendation.

| ID | Repository evidence | Feasibility | Conflict for owner review |
|---|---|---|---|
| B-APP-01 | DTS-179/180 are drafts. Button is the only component. Token package is a flat object. | Feasible as an extension of the existing packages. | None in code. Register not checked. |
| B-APP-02 | A-1 and A-2 are uncommitted on this branch. No DEV-003C implementation. `EAOS-IMPLEMENTATION-REGISTER.md` still says EAOS-DEV-003 is planned and not authorized. The A-2 report says the owner still needs to accept the visual preview. | Inspection can finish. Implementation stays blocked. | "DEV-003A accepted" is not recorded in the implementation register. |
| B-APP-03 | This inspection is that read-only pass. | Done. | The register file was not edited, so its checkbox remains clear. |
| B-APP-04 | Prompt and register both withhold implementation. | Holds. | None. |
| B-APP-05 | Architecture baseline requires primitive, semantic, and component layers. Code has an unlayered object. | Feasible by adding a dictionary beside `defaultDesignTokens`. | Do not reclassify the current object in place. Button geometry is still Tailwind, so component-layer height/radius/shadow have no consumer yet. |
| B-APP-06 | Package `@eaos/design-tokens` exists at the approved path. | Extend it. A second package is unnecessary. | The package has no `exports` field, no scripts, and no React dependency. Keep the engine free of React. |
| B-APP-07 | No canonical dictionary exists. Button's real dependencies are the CSS variables in section 4. | Freeze only after the owner accepts the key table in section 4, including the accent and background conflicts. | Keys are not frozen by this report. |
| B-APP-08 | Current values are hex and `px` only. No expression language. | Feasible in TypeScript: hex color, `px`/`rem` length, finite number, font-family string, integer font weight, structured shadow. Reject raw CSS and unknown units. | Shadow and font weight have no current token to copy. |
| B-APP-09 | Package versions are both `0.1.0`. Button has no compatibility metadata. | A token-contract constant can be independent of `package.json`. | Metadata exported from `@eaos/ui` changes the pinned runtime export list. |
| B-APP-10 | No resolver and no merge. Theme Designer replaces the whole local object. | The recommended four-step order can be implemented as explicit inputs. Nothing in code contradicts it. | The register says this order is a new owner decision. It is not checked. Encode it only after that approval. Protected constraints have no representation yet. |
| B-APP-11 | No required/optional flags and no fallback function. | Feasible inside one context. | CSS inheritance from the A-2 `:root` acts as an accidental fallback. The provider has to set every resolved variable. |
| B-APP-12 | No provider. | Add one explicit provider in `@eaos/ui`, calling the pure resolver. Do not reuse Theme Designer state. | `design-tokens` should stay React-free. The provider is new; there is no compliant provider to reuse. |
| B-APP-13 | One global `@theme` namespace. No Admin/CMS maps. | Separate resolver maps, same semantic variable names, each written on its own root. | `:root` already publishes those names. Scoping works only when each root writes a complete set. |
| B-APP-14 | Button has no theme prop. Classes already use `var(--color-*)`. | Same Button can render in both contexts with no public prop change. | Height, radius, and shadow do not follow a context token unless `button.tsx` changes. First slice should leave `button.tsx` unchanged. |
| B-APP-15 | Studio is one tree and can hold two roots. | Inner provider wins for React context. Inner root wins for CSS when it writes the full variable set. | The alternative, one context per application, would block the Studio coexistence proof. The recommended option fits this checkout. |
| B-APP-16 | Theme Designer has no preview/applied split. | One resolver function can take either input and return the same output for the same input. | Do not connect it to Theme Designer save or `localStorage`. |
| B-APP-17 | `button.tsx` is the only component. | Button only. | None. |
| B-APP-18 | A-2 block is marked temporary and disagrees on accent and background. | Retain it, unchanged, through the first implementation tasks. | Adapting or removing it is a later manifest. Silent removal would uncolor any Button outside a provider. Do not copy disagreeing A-2 hex values into the dictionary. |
| B-APP-19 | Theme storage is the browser key above. No theme API was found. | Feasible by not touching those files. | None if the manifests below are followed. |
| B-APP-20 | React 19, TypeScript, Vitest, and Tailwind 4.3.5 are already present. | No new package. | Adding Vitest to `@eaos/design-tokens` would be a new devDependency and a lockfile change. Not proposed. |
| B-APP-21 | Boundary test pins exact runtime exports. `ui` does not depend on `design-tokens` yet. | Tasks B-1, B-2, and B-4 are within five files. | Task B-3 is six files. See section 10. Implementation of B-3 needs an explicit size exception. |

## 9. Proposed sequence

Implementation is not authorized. The sequence assumes the owner freezes the section 4 keys, approves B-APP-10's recommended precedence, and accepts the B-3 file-count exception before that task starts.

Preserve `defaultDesignTokens` and its type. Preserve `button.tsx` through B-4. Preserve Theme Designer, its storage key, App Configuration, server projects, and the A-2 `@theme` block.

### B-1 — Token contract

Purpose: add a versioned dictionary beside the legacy object. Record layer, type, required/optional status, and supported contexts for the frozen keys. Export the contract version as its own constant.

Depends on: owner acceptance of the key table. No dependency on B-APP-10.

| Action | Path |
|---|---|
| Create | `src/shared/frontend/design-tokens/src/contract.ts` |
| Modify | `src/shared/frontend/design-tokens/src/index.ts` |
| Modify | `src/shared/frontend/design-tokens/package.json` |
| Create | `src/clients/web/druchi-studio/src/elements/token-contract.test.ts` |

`package.json` gains an `exports` map for `"."` pointing at `src/index.ts`, matching `@eaos/ui`. No dependency change and no lockfile change.

Do not touch: `button.tsx`, `ui` sources, `pnpm-lock.yaml`, `styles.css`, `App.tsx`, `App.test.tsx`, `ButtonPreview.tsx`, Theme Designer, server projects.

Tests: contract version is present and distinct from a component API field; required Button keys exist for `admin` and `cms`; legacy `defaultDesignTokens` still exports the current shape; unknown keys are not part of the required set.

Commands:

- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`

Generated-file risk: none. Do not run `build`.

Public API: additive exports from `@eaos/design-tokens`. No current importer, so no consumer break. `@eaos/ui` is unchanged.

### B-2 — Validation and resolver

Purpose: pure functions. Validate typed values. Resolve references inside the active context. Fail missing required tokens. Apply a documented same-context fallback for optional tokens. Reject cycles, unknown references, and unsupported versions. Accept preview and applied inputs through the same function. Emit no CSS and read no storage.

Depends on: B-1 and an explicit owner approval of B-APP-10. Until that approval, do not encode a precedence order.

| Action | Path |
|---|---|
| Create | `src/shared/frontend/design-tokens/src/validate.ts` |
| Create | `src/shared/frontend/design-tokens/src/resolve.ts` |
| Modify | `src/shared/frontend/design-tokens/src/index.ts` |
| Create | `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts` |

Do not touch: the B-1 exclusions, plus `contract.ts` except for types already exported.

Tests: valid and invalid colors and lengths; missing required token; optional fallback stays on the supplied context; Admin values absent from a CMS result; CMS values absent from an Admin result; unknown key; reference cycle; preview and applied parity for the same input.

Commands: the same two Studio commands. No `build`. No new dependency.

Public API: additive exports from `@eaos/design-tokens`. No React types.

### B-3 — Explicit theme context

Purpose: one React provider and hook in `@eaos/ui`. The provider calls the resolver and writes the full resolved CSS variables on its own element. It sets `--tw-ring-color` from the semantic focus token so the existing ring rule follows that root. No module-level theme singleton, no `localStorage`, no URL inference.

This task is six files. The boundary test fails if a runtime export is added without updating it, and the new workspace dependency changes the lockfile. Splitting those files leaves either a red test or a provider that Studio cannot import from `@eaos/ui`.

| Action | Path |
|---|---|
| Create | `src/shared/frontend/ui/src/theme-context.tsx` |
| Modify | `src/shared/frontend/ui/src/index.ts` |
| Modify | `src/shared/frontend/ui/package.json` |
| Modify | `pnpm-lock.yaml` |
| Modify | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` |
| Create | `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx` |

`package.json` adds `"@eaos/design-tokens": "workspace:*"`. The lockfile change is that workspace link only.

Do not touch: `button.tsx`, `styles.css`, `App.tsx`, `ButtonPreview.tsx`, `design-tokens` internals except through the public import, Theme Designer, server projects.

Tests: provider exports from `@eaos/ui`; two roots keep different primary values; a nested provider wins; a missing required token does not read the other context; the root style contains the focus variable; Button's public props are unchanged. Update the boundary expectation in this same task so the existing export assertion matches the new value exports.

Commands:

- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`

Generated-file risk: lockfile only, from the workspace link. Do not run `build`. Inline variables do not require a Tailwind rebuild.

Public API: new runtime exports from `@eaos/ui`. Button props unchanged. This is the public context boundary.

### B-4 — Button under both contexts

Purpose: prove the existing `Button` inside two explicit roots on the Components screen. No new component and no Button prop changes.

Depends on: B-3.

| Action | Path |
|---|---|
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx` |
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx` |

Do not touch: `button.tsx`, `styles.css`, `App.tsx`, `App.test.tsx`, token package, lockfile, Theme Designer.

Tests: both roots render the public Button; data attributes stay on the existing variants and sizes; computed color inputs differ by context; disabled and click behavior from A-2 remain.

Commands: the same two Studio commands. Browser check after implementation authorization: `pnpm --filter @eaos/druchi-studio dev`, open the existing Studio origin, choose Components, and confirm the two roots. That command was not run during this inspection.

The A-2 `@theme` block still colors any Button that is not under a provider. Leave it in place.

### Later task, not part of the first authorization

Adapt or remove the A-2 `@theme` block only after B-4 is accepted. That change is `styles.css` plus whatever tests observe the unscoped colors. It needs its own manifest. Recommendation until then: retain the block verbatim.

Component geometry tokens (`--button-height`, `--button-radius`, shadow) need a `button.tsx` change if the owner wants them to follow context. That is outside B-1 through B-4.

## 10. Test and verification plan

Use `pnpm --filter @eaos/druchi-studio test` and `pnpm --filter @eaos/druchi-studio typecheck`. `lint` repeats `typecheck`. Do not add a test framework.

| Case | Where it runs |
|---|---|
| Dictionary and contract version | B-1 `token-contract.test.ts` |
| Value validation, bad units, unknown keys | B-2 `token-resolver.test.ts` |
| Reference resolution and cycles | B-2 |
| Missing required token is an error | B-2 |
| Optional fallback stays in the active context | B-2 |
| Admin and CMS isolation, no cross-fallback | B-2 for data; B-3 for DOM roots |
| Multiple roots and nested provider | B-3 |
| Preview and applied parity | B-2 |
| Button under both contexts, public props unchanged | B-4 and the existing boundary test |
| Public import boundary | Existing `druchi-elements-boundary.test.tsx`, updated in B-3 |
| A-2 shell path | Existing `App.test.tsx`, unmodified |

No result in this report is a test run. A-2's earlier pass is historical evidence only.

`build` remains available after a CSS change and will dirty `tsconfig.tsbuildinfo`. Restore that file if a later task runs `build` and the build info is not part of the manifest. B-1 through B-4 should not run it.

## 11. Risks, conflicts, and open decisions

1. Accent `#14b8a6` versus A-2 `#e7eefb`, and background `#f5f7fb` versus Button fill `#ffffff`, need an owner choice before B-1 freezes keys.
2. B-APP-10 precedence is recommended and unchecked. B-2 waits for that approval.
3. The implementation register does not record DEV-003A acceptance. A-1/A-2 code is present and must stay as it is.
4. B-3 exceeds five files because the export list is pinned and the lockfile must record the workspace link.
5. `:root` A-2 variables leak into any context root that sets a partial variable set.
6. Hover opacity follows the context variable when `color-mix` applies. The non-`color-mix` fallbacks are baked hex values from the A-2 theme.
7. The focus ring follows `--tw-ring-color`, a Tailwind variable, with baked fallback `#2563eb`.
8. Button height, radius, and shadow are Tailwind utilities. They are outside the first context slice while `button.tsx` stays unchanged.
9. `defaultDesignTokens` has no importer today. Changing its shape would still be a public break. Leave the shape alone.
10. Theme Designer remains a local prototype with immediate `localStorage` writes. It is not the resolver and must not be wired to one in this increment.
11. SMP and the tenant application cannot be called consumers. Only Studio can render Button.
12. Token tests run through Studio because that is the only frontend test script. Shared packages have no typecheck script of their own.

## 12. Confirmation

The inspection created no source file and did not edit the existing documents it read. This report is the inspection record, written after the read-only pass, at the path required by the inspection prompt.

No package was installed. No formatter, generator, test, typecheck, lint, or build was run. No git commit, push, stash, reset, clean, checkout, rebase, merge, or discard was performed. DEV-003C was not started. Theme Designer persistence, App Configuration, server code, SMP, provisioning, and Web Studio were not changed.

Implementation waits for a separate owner authorization.
