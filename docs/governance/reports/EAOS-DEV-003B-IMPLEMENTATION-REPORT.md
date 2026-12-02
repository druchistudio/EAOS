# EAOS-DEV-003B — Implementation Report

| Field | Value |
|---|---|
| Report | EAOS-DEV-003B implementation |
| Task | EAOS-DEV-003B — Tokens and Theme Context |
| Parent | EAOS-DEV-003 |
| Specification | EAOS-DEV-003B v0.1, DTS-179 v0.1, DTS-180 v0.1 |
| Inspection | PASS — `docs/governance/reports/EAOS-DEV-003B-REPOSITORY-INSPECTION.md` |
| Date | 1 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Commit | Not created |
| Push | Not performed |
| Handoff | Owner accepted 1 December 2026. Sections 1–12 remain the implementation and verification history. Section 13 records closure. |

## 1. Result

| Task | Result |
|---|---|
| B-1 Token contract | PASS |
| B-2 Token resolver | PASS |
| B-3 Admin/CMS providers | PASS |
| B-4 Two-root Button proof | PASS |
| Automated verification | PASS |
| Two-root UI observation | Observed. Owner visual acceptance is still open. |
| Physical Tab focus rings | PASS — see section 12 |
| `tsconfig.tsbuildinfo` review | Recorded — tracked incremental metadata, left unchanged |

B-APP-10 is marked approved in `docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md`. The recommended precedence is what the resolver implements.

## 2. Decisions applied

- Accent is `#14b8a6`. `#e7eefb` is the optional semantic token `color.accentSubtle`.
- `color.background` is the page canvas `#f5f7fb`.
- `color.surface` is the control surface `#ffffff`.
- Primary remains `#2563eb`. Radius steps remain `6px`, `12px`, and `16px`.
- One dictionary, inside the existing `@eaos/design-tokens` package. Contract version is `"1"`, separate from package version `0.1.0`.
- Precedence is platform, then product, then the active context, then a component override only where that token allows it. Primitive tokens are protected. Values replace a whole key. There is no deep merge.
- Admin and CMS are explicit `ThemeProvider` contexts. Missing context throws. It does not borrow the other theme.
- Preview and applied modes use `resolveTheme` with the same rules.
- `button.tsx` and the A-2 `@theme` block were not edited.
- Theme Designer, `eaos.studio.themeTokens.prototype.v1`, App Configuration, and server projects were not edited.

## 3. Manifests

### B-1

| Action | Path |
|---|---|
| Create | `src/shared/frontend/design-tokens/src/contract.ts` |
| Modify | `src/shared/frontend/design-tokens/src/index.ts` |
| Modify | `src/shared/frontend/design-tokens/package.json` |
| Create | `src/clients/web/druchi-studio/src/elements/token-contract.test.ts` |

### B-2

| Action | Path |
|---|---|
| Create | `src/shared/frontend/design-tokens/src/validate.ts` |
| Create | `src/shared/frontend/design-tokens/src/resolve.ts` |
| Modify | `src/shared/frontend/design-tokens/src/index.ts` |
| Create | `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts` |

### B-3 — six files

The boundary test pins the public value exports, and the new workspace dependency has to be recorded in the lockfile. Those two files are required together with the provider, its export, and its test. No seventh source file was added.

| Action | Path |
|---|---|
| Create | `src/shared/frontend/ui/src/theme-context.tsx` |
| Modify | `src/shared/frontend/ui/src/index.ts` |
| Modify | `src/shared/frontend/ui/package.json` |
| Modify | `pnpm-lock.yaml` |
| Modify | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` |
| Create | `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx` |

The lockfile change adds only `@eaos/design-tokens: workspace:*` → `link:../design-tokens` under `src/shared/frontend/ui`. No package was installed or upgraded. A gitignored directory junction at `src/shared/frontend/ui/node_modules/@eaos/design-tokens` points at the existing package so the current machine can resolve it. A later workspace install would create that link from the lockfile.

### B-4

| Action | Path |
|---|---|
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx` |
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx` |

After the first browser check, `theme-context.tsx` and `theme-context.test.tsx` were updated again. Tailwind's universal `--tw-ring-color: initial` stopped the root variable from reaching the button, so both rings used the baked `#2563eb` fallback. The provider now writes one scoped rule, `[data-theme-root="…"] button { --tw-ring-color: <hex> }`, using the already validated focus color. That stayed inside the B-3 file.

Governance files outside the code manifests:

- `docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md`

`src/clients/web/druchi-studio/tsconfig.tsbuildinfo` changed because `tsc -b` ran. Section 12 records that review. The file was left in place.

## 4. Contract

`TOKEN_CONTRACT_VERSION` is `"1"`. `defaultDesignTokens` is unchanged.

Layers present:

- Primitive palette and radius steps. Protected literals.
- Semantic colors and radius aliases. Overridable by product and context, not by a component override.
- `button.radius`, which references `radius.sm` (`6px`) and allows a component override. `button.focus` does not.

`color.background` is the page. `color.surface` is the white control surface. `color.accentSubtle` is optional. Button's required keys are `BUTTON_TOKEN_REQUIREMENTS`.

Accepted literals are hex colors, `px`/`rem` lengths and radii, finite numbers, a plain font-family name, an integer font weight, line height, letter spacing, and a structured shadow. `var()`, `calc()`, `url()`, and expression text are rejected. References are token keys, not strings that are evaluated.

## 5. Resolver

`resolveTheme({ contractVersion, context, mode, productDefaults, contextOverrides, componentOverrides })` returns values, errors, and fallbacks.

- Unsupported version, invalid context, invalid mode, unknown key, protected override, forbidden component override, invalid value, unknown reference, type mismatch, or a cycle returns `ok: false` and an empty value map.
- Optional tokens that the caller did not supply record a platform fallback for the active context only.
- Preview and applied produce the same values for the same input.
- The function never reads the other context, `localStorage`, or the network.

## 6. Provider

`ThemeProvider` requires `context: "admin" | "cms"`. `useTheme()` throws if that provider is absent. The message says the missing provider does not fall back to the other theme.

On success the root element sets the semantic CSS variables, including `--color-background` and `--color-surface`, and its own background is the page color. The focus rule above is scoped to that root's `data-theme-root`. On failure the provider renders an alert and does not render children or foreign colors.

Public `@eaos/ui` value exports are now `BUTTON_TOKEN_REQUIREMENTS`, `Button`, `DRUCHI_ELEMENTS_PACKAGE`, `ThemeProvider`, and `useTheme`. Button props are unchanged.

## 7. Button proof

Components still opens Button Preview. The original variant, size, and state gallery is first and still uses the A-2 preview theme. Below it, Admin and CMS roots render the same public `Button`.

Proof overrides, not a second dictionary:

| Token | Admin | CMS |
|---|---|---|
| primary | `#2563eb` | `#7c3aed` |
| accent | `#14b8a6` | `#c2410c` |
| background | `#f5f7fb` | `#fdf4ff` |
| surface | `#ffffff` | `#fff7ed` |
| focus | `#2563eb` | `#7c3aed` |

The outline button still uses the existing `bg-background` class, so its fill is the page background. The surface chip is separate and stays white in Admin and `#fff7ed` in CMS.

## 8. Verification

| Command | Exit |
|---|---|
| `pnpm --filter @eaos/druchi-studio test` | 0 — 8 files, 37 tests |
| `pnpm --filter @eaos/druchi-studio typecheck` | 0 |
| `pnpm --filter @eaos/druchi-studio lint` | 0 |
| `pnpm --filter @eaos/druchi-studio build` | 0 |
| `git diff --check` | 0 |

Final build output: `dist/assets/index-CItXfaiD.css` and `dist/assets/index-WZlkANol.js`. `dist/` is gitignored. The production CSS still contains the A-2 `:root` theme, including `--color-accent:#e7eefb` and `--color-primary:#2563eb`.

## 9. UI observation

The long-running server on port 5173 had cached a failed resolve from before the workspace link existed. A second Vite process was started without stopping that process. The proof was opened at `http://127.0.0.1:5174/`, then Components.

Observed:

- The gallery Default button is still `rgb(37, 99, 235)` with white text, from the A-2 theme.
- Admin primary is the same blue. CMS primary is `rgb(124, 58, 237)`.
- Admin accent chip is `rgb(20, 184, 166)`. CMS accent chip is `rgb(194, 65, 12)`.
- Admin page is `rgb(245, 247, 251)` and surface is white. CMS page is `rgb(253, 244, 255)` and surface is `rgb(255, 247, 237)`.
- Both buttons are native `button` elements with `data-variant="default"` and the `bg-primary` class.
- Forced `:focus-visible` paints a white 2px offset and a 4px ring. Admin ring is `rgb(37, 99, 235)`. CMS ring is `rgb(124, 58, 237)`.
- Theme Designer still opens and still shows primary `#2563eb`, accent `#14b8a6`, surface `#ffffff`, page `#f5f7fb`, radius 12, and Inter.

The first browser-automation Tab did not move focus and did not set `:focus-visible`. The unit test does observe Tab focus and the `focus-visible:ring-2` class. The painted ring in that earlier pass was produced by forcing the pseudo-class. Section 12 records a later pass that used the operating-system Tab key.

This observation is evidence for review. It is not owner acceptance.

## 10. Limitations

- Button height, corner, and shadow still come from Tailwind utilities. `button.radius` is in the contract and is not written onto `--radius-md`.
- The outline fill follows page background because that is what `bg-background` already reads.
- The focus ring needs the scoped button rule because the Tailwind reset sets `--tw-ring-color: initial` on every element.
- SMP and the tenant application are still README boundaries. Studio is the only rendered consumer.
- No commit and no push.

## 11. Git status

Working tree remains on `feature/EAOS-DEV-003`, ahead of origin by 1 commit. HEAD is still `f78842ed9b35b5e071564c90c1f14cd33d492f44`. DEV-003A-1, DEV-003A-2, and DEV-003B source changes are still present. Nothing was committed or pushed.

Reconfirmed after the section 12 checks. The dirty set is the known A-1, A-2, and B set plus this report:

- Modified: `pnpm-lock.yaml`, `App.test.tsx`, `App.tsx`, `styles.css`, `tsconfig.tsbuildinfo`, design-tokens `package.json` and `index.ts`, ui `package.json` and `index.ts`.
- Untracked: the DEV-003B governance and specification documents, `src/clients/web/druchi-studio/src/elements/`, design-tokens `contract.ts`, `resolve.ts`, and `validate.ts`, and ui `button.tsx` and `theme-context.tsx`.

No application source, dependency, lockfile, or architecture file was edited during this verification.

## 12. Final acceptance verification — 1 December 2026

Verification only. No application source, dependency, lockfile, or architecture file was modified. No commit and no push.

### 12.1 Physical keyboard focus

| Field | Record |
|---|---|
| Browser | Google Chrome on Windows |
| URL | `http://127.0.0.1:5174/` |
| Page | Components → Button Preview |
| Servers | The existing Vite processes were left running. No server was started or stopped. |
| Result | PASS |

Sequence that produced the rings:

1. Opened the existing preview at `http://127.0.0.1:5174/` in system Chrome and clicked Components.
2. Clicked **Count clicks** so the page held keyboard focus, then pressed the operating-system Tab key. Focus moved to **Admin primary**. A close view showed a blue ring in the same blue as that button, with a light inner offset.
3. Pressed Tab again while Chrome still held focus. Focus moved to **Admin outline**. A close view showed the same blue ring.
4. Clicked **Admin outline** to keep the next key inside the page, then pressed Tab. Focus moved to **CMS primary**. A close view showed a violet ring in the same violet as that button.
5. After a focus interruption, returned to the same URL and Components, clicked **CMS primary**, then pressed Tab. Focus moved to **CMS outline**. A close view showed the same violet ring. The pointer was still over CMS primary, so the outline ring was keyboard focus.

Admin rings matched the Admin primary blue (`#2563eb`). CMS rings matched the CMS primary violet (`#7c3aed`). The two rings were visibly different.

Two key presses did not land in the page and were not counted as the result. One Tab reached Cursor because Chrome was not the focused window. One later interaction activated a different Chrome tab. The Studio tab was restored, and the CMS steps above were repeated on `http://127.0.0.1:5174/` before the violet rings were recorded.

### 12.2 `tsconfig.tsbuildinfo`

| Question | Finding |
|---|---|
| Tracked | Yes. `git ls-files` returns `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. |
| Diff | One JSON line against HEAD. `git diff --stat` is 1 insertion and 1 deletion. |
| Version | Stays `7.0.2`. Top-level keys stay `version`, `root`, `packageJsons`, `missingPackageJsons`. |
| Root entries | 10 → 16. Nothing removed. Added `buttonpreview.tsx`, `buttonpreview.test.tsx`, `druchi-elements-boundary.test.tsx`, `theme-context.test.tsx`, `token-contract.test.ts`, and `token-resolver.test.ts`. |
| `packageJsons` | 41 → 43. Added the design-tokens and ui package manifests. Nothing removed. |
| `missingPackageJsons` | 160 → 162. Added the ui `jsx-runtime` paths for `@types/react` and `react`. Nothing removed. |
| Necessary | Only as incremental compile metadata for the program `tsc -b` compiled. The running preview does not read this file. |
| Unrelated changes | None. The added entries are the current Studio elements graph, including the A-2 preview files whose metadata HEAD does not carry, plus the DEV-003B token and theme tests and the two shared package manifests. |
| Action | Left unchanged. Original state was read from HEAD before that decision. No restore, delete, or overwrite. |

## 13. Owner acceptance — 1 December 2026

The owner accepted EAOS-DEV-003B after reviewing this report. This section records that decision. Sections 1–12 are unchanged history.

| Item | Closeout status |
|---|---|
| Task | EAOS-DEV-003B — Tokens and Theme Context. **Complete — owner accepted 2026-12-01.** |
| Specification | DEV-003B Specification v0.1 accepted. |
| DTS | DTS-179 v0.1 and DTS-180 v0.1 accepted for this increment. |
| B-1 Token contract | Accepted and completed. |
| B-2 Token resolver | Accepted and completed. |
| B-3 Admin/CMS providers | Accepted and completed. |
| B-4 Two-root Button proof | Accepted and completed. |
| Automated verification | Accepted. Test, typecheck, lint, and build exited 0, as recorded in section 8. |
| Physical keyboard Tab | PASS. Recorded in section 12.1. |
| `tsconfig.tsbuildinfo` | Review completed. The tracked generated file was preserved. |
| Commit | Not created. |
| Push | Not performed. |

The limitations in section 10 stay non-blocking observations. They are not new implementation tasks and they do not reopen B-1 through B-4.

- Button height, corner, and shadow still come from Tailwind utilities. `button.radius` is in the contract and is not written onto `--radius-md`.
- The outline fill follows page background because that is what `bg-background` already reads.
- The focus ring needs the scoped button rule because the Tailwind reset sets `--tw-ring-color: initial` on every element.
- SMP and the tenant application are still README boundaries. Studio is the only rendered consumer.

Section 9 recorded the earlier forced-pseudo-class observation before the physical Tab pass. The owner accepted the section 12 physical Tab result. That acceptance does not add scope.
