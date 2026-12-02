# EAOS-DEV-003A-2 — Repository Inspection

**Task:** EAOS-DEV-003A-2 — DruChi Elements Button Visual Preview  
**Parent:** EAOS-DEV-003 — DruChi Elements  
**Increment:** DEV-003A — Public API and Adapter Boundary  
**Inspection date:** 1 December 2026  
**Execution mode:** Read-only inspection. Implementation was not performed.

**Inspection status:** PASS  
**Git preflight:** PASS  
**Unexpected working-tree changes:** NO  
**Repository files modified by the inspection:** NO  
**Implementation readiness:** READY FOR OWNER REVIEW

## Outstanding decisions

1. Approve the temporary preview colors in Studio `styles.css`.
2. Approve reusing the existing Components navigation item.

## Proposed implementation manifest

Create:

- `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`

Modify:

- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/src/App.test.tsx`

## 1. Repository and Git preflight

| Check | Result |
|---|---|
| Root | `D:/GitHub/EAOS/DruChi-EAOS` |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Tracking | Ahead of `origin/feature/EAOS-DEV-003` by 1 commit |
| Working tree | Uncommitted DEV-003A-1 changes only |

Changed paths at inspection time:

- `src/shared/frontend/ui/src/button.tsx` (untracked)
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` (untracked)
- `pnpm-lock.yaml`

No other tracked or untracked changes were present. The A-1 work was left in place. No packages were installed, and the lockfile was not changed by the inspection.

## 2. Studio application structure

There is one React application, `@eaos/druchi-studio`. It has no router.

| Role | Path |
|---|---|
| HTML entry | `src/clients/web/druchi-studio/index.html` |
| React entry | `src/clients/web/druchi-studio/src/main.tsx` |
| Application shell | `src/clients/web/druchi-studio/src/App.tsx` |
| Stylesheet | `src/clients/web/druchi-studio/src/styles.css` |
| Vite and Vitest | `src/clients/web/druchi-studio/vite.config.ts` |
| TypeScript | `src/clients/web/druchi-studio/tsconfig.json` |
| Test setup | `src/clients/web/druchi-studio/src/test/setup.ts` |
| Shell test | `src/clients/web/druchi-studio/src/App.test.tsx` |
| App Configuration | `src/clients/web/druchi-studio/src/app-configuration/` |
| Button boundary test | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` |

`main.tsx` mounts `App` and imports `styles.css`. Screens are selected with `useState`, not URL routes. The section type is `"Overview" | "App Configuration" | "Theme Designer"`.

The sidebar already has a Components item. Its handler sends the user back to Overview. There is no showcase screen and no Storybook.

## 3. Files inspected

- The five A-1 paths listed above
- `src/clients/web/druchi-studio/index.html`
- `src/clients/web/druchi-studio/src/main.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/vite.config.ts`
- `src/clients/web/druchi-studio/package.json`
- `src/clients/web/druchi-studio/node_modules/@tailwindcss/vite/dist/index.mjs`
- `src/clients/web/druchi-studio/dist/assets/index-Bv9rjBLu.css` (existing A-1 build output; the inspection did not rebuild)

## 4. Layout, routing, styling, and tests

The shell is a fixed sidebar, top bar, and content column. Content uses classes such as `page-heading`, `eyebrow`, and `panel`, all defined in `styles.css`. Those classes are hand-written CSS, not Tailwind utilities.

Tailwind 4.3.5 enters only through the first line of `styles.css`:

```css
@import "tailwindcss";
```

Vite uses `@tailwindcss/vite` with no options. There is no `tailwind.config.js`, no `@source`, and no `@theme`.

Vitest runs in jsdom with `src/test/setup.ts`. The shell test clicks Overview, Theme Designer, and App Configuration by accessible name. It does not click Components.

Scripts, unchanged:

- `pnpm --filter @eaos/druchi-studio dev`
- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`
- `pnpm --filter @eaos/druchi-studio lint`
- `pnpm --filter @eaos/druchi-studio build`

`build` is `tsc -b && vite build`. During A-1, `tsc -b` modified the tracked file `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`. That file was clean again at inspection time. A future build can dirty it. `typecheck` is `tsc --noEmit` and did not dirty it during A-1.

No test command was run during this inspection.

## 5. Tailwind source scanning

The Vite plugin compiles `styles.css` with its directory as the compiler base, then scans either Tailwind’s detected project root or, if that root is null, Vite’s root. Vite’s root is `src/clients/web/druchi-studio`. Candidates come from that filesystem scan, not from the import graph. Importing `Button` into Studio does not by itself register `button.tsx` as a Tailwind source.

The existing production CSS confirms the UI package is outside the scan. `dist/assets/index-Bv9rjBLu.css` contains Tailwind preflight and default font and spacing tokens. It does not contain `.bg-primary`, `.h-9`, `.rounded-md`, `--color-primary`, or `primary-foreground`. `button.tsx` already existed when that bundle was produced. Its utility classes were not generated.

## 6. Button styling and semantic colors

`Button` and `ButtonProps` are exported from `@eaos/ui`. Studio application code does not import them. Only the A-1 boundary test does.

The component renders a native `<button>` with `data-variant` and `data-size`. Defaults are `default`, `md`, and `type="button"`. `className` is appended after the component classes. There is no `tailwind-merge`, so a later utility does not reliably override an earlier one.

Classes that need semantic colors, which Studio does not define:

| Classes | Required theme color |
|---|---|
| `bg-primary`, `hover:bg-primary/90` | `--color-primary` |
| `text-primary-foreground` | `--color-primary-foreground` |
| `bg-secondary`, `hover:bg-secondary/80` | `--color-secondary` |
| `text-secondary-foreground` | `--color-secondary-foreground` |
| `border-input` | `--color-input` |
| `bg-background` | `--color-background` |
| `hover:bg-accent`, `hover:text-accent-foreground` | `--color-accent`, `--color-accent-foreground` |

Layout, type, radius, shadow, opacity, and ring utilities (`inline-flex`, `h-8`, `h-9`, `h-10`, `rounded-md`, `shadow-sm`, `disabled:opacity-50`, `focus-visible:ring-2`, `focus-visible:ring-offset-2`) are default Tailwind utilities. They will appear once the file is scanned. They do not need the DEV-003B token engine.

`focus-visible:ring-2` does not set a ring color. Tailwind 4’s default ring can follow the text color, which is weak on the ghost and outline buttons. One preview theme value, `--default-ring-color`, in the same temporary block makes the keyboard ring visible without changing `button.tsx`.

Studio’s `.primary` and `.secondary` rules are separate selectors. `bg-primary` and `bg-secondary` do not match them.

## 7. Recommended preview

Add one screen, reached from the existing Components item. Render the real `Button` from `@eaos/ui`. Do not draw a substitute.

Layout, using the current Studio heading and panel styles:

- **Variants:** default, secondary, outline, ghost, all `md`, each labeled.
- **Sizes:** `sm`, `md`, `lg`, all `default`.
- **States:** an enabled button, a disabled button, and one button whose click increments visible text such as `Clicks: 2`.
- **Keyboard:** the same enabled button is in tab order. Its focus ring is the component’s `focus-visible:ring-2`, not a second outline added by the preview.
- **className:** one button may receive a non-color class such as a margin class, so the variant colors stay visible.

No catalog, no playground, and no Admin or CMS theme switch.

## 8. Proposed manifest

### Create

1. `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`  
   The screen above. It imports `Button` from `@eaos/ui` only.

2. `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`  
   Renders that screen and checks four `data-variant` values, three `data-size` values, disabled click suppression, the visible click count, and Tab focus landing on a button whose class includes `focus-visible:ring-2`.

### Modify

3. `src/clients/web/druchi-studio/src/App.tsx`  
   Add a `Components` section and point the existing Components sidebar button at `ButtonPreview`. Leave Overview, App Configuration, and Theme Designer in place.

4. `src/clients/web/druchi-studio/src/styles.css`  
   After `@import "tailwindcss"`, add:

   `@source "../../../../shared/frontend/ui/src";`

   That path is four levels up from `src/clients/web/druchi-studio/src/styles.css` to `src/shared/frontend/ui/src`.

   In the same file, add one temporary `@theme` block. Suggested literals, taken from the current Studio primary `#2563eb`, not from a new token model:

   - `--color-primary: #2563eb`
   - `--color-primary-foreground: #ffffff`
   - `--color-secondary: #e8eef6`
   - `--color-secondary-foreground: #243044`
   - `--color-accent: #e7eefb`
   - `--color-accent-foreground: #1e3a5f`
   - `--color-background: #ffffff`
   - `--color-input: #d5deea`
   - `--default-ring-color: #2563eb`

   Comment the block as preview-only. It is not the DEV-003B token contract, not a resolver, and not an Admin/CMS context.

5. `src/clients/web/druchi-studio/src/App.test.tsx`  
   Open Components, expect the preview heading, then continue the existing Overview, Theme Designer, and App Configuration path.

### Do not change

`button.tsx`, `index.ts`, `@eaos/ui` `package.json`, `pnpm-lock.yaml`, `vite.config.ts`, `main.tsx`, `design-tokens`, and every server or shell project.

## 9. Purpose of each proposed change

| File | Purpose |
|---|---|
| `ButtonPreview.tsx` | Render the exported `Button` in variant, size, disabled, click, and keyboard examples |
| `ButtonPreview.test.tsx` | Prove the real component, its variants, sizes, disabled behavior, click response, and focus class |
| `App.tsx` | Reach that screen from the existing Components item without adding a router |
| `styles.css` | Include the UI package in Tailwind scanning and supply temporary preview colors |
| `App.test.tsx` | Keep the existing shell flow and cover navigation into the new screen |

## 10. Verification commands

Run these only after implementation is approved:

- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`
- `pnpm --filter @eaos/druchi-studio lint`
- `pnpm --filter @eaos/druchi-studio build`
- After the build, confirm the new CSS file contains `.bg-primary`, `.h-9`, and the generated `focus-visible:ring-2` rule.
- `pnpm --filter @eaos/druchi-studio dev`, then open `http://localhost:5173`, choose Components, and check hover, disabled opacity, Tab focus, and Enter/Space. jsdom cannot show the ring color.

If `build` changes `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`, restore that generated file before review. It is not part of this manifest.

This inspection did not run those commands. `build` can rewrite the tracked TypeScript build info.

## 11. Risks and decisions

1. Approve the temporary `@theme` colors in `styles.css`. Without them, scanned utilities such as `bg-primary` still have no color. This block must stay marked as preview-only so it does not become the DEV-003B token system.
2. Approve reusing the Components sidebar item. It currently returns to Overview. No new navigation label is required.
3. `Button` stays unchanged. Do not add `tailwind-merge` in this task. The preview must not pass a `className` that tries to replace a variant color.
4. Confirm `--default-ring-color` against Tailwind 4.3.5 while editing `styles.css`. If that name does not affect `focus-visible:ring-2`, stop and report it instead of editing `button.tsx` or adding a package.
5. The five-file manifest is the normal maximum. No sixth file is proposed.

## 12. Confirmation

The inspection itself created, edited, formatted, or deleted no repository file. This document was saved afterward, at the owner’s request, as the inspection record. DEV-003A-2 implementation has not started.
