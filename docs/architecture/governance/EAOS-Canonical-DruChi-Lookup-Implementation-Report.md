# EAOS — Canonical DruChi Lookup Implementation Report

**Status:** Implemented — keyboard/focus correction verified  
**Date:** 2026-12-18  
**Authorization:** Owner-approved. No commit, push, merge, or deploy performed.  
**Related governance:** `docs/architecture/governance/EAOS-Canonical-DruChi-Lookup-Governance.md`

---

## 1. Scope of this report

Covers:

1. Delivery of the single canonical `@eaos/ui` `Lookup` (shadcn/ui Combobox internals).
2. Correction of keyboard / focus behavior to restore standard Combobox interaction.

Out of scope: DataTable search, Lookup architecture redesign, new public Combobox/LookupField exports.

---

## 2. Root cause (keyboard / focus regression)

The Combobox-based Lookup initially overrode Radix Popover open autofocus:

- `PopoverContent` used `onOpenAutoFocus={(event) => event.preventDefault()}`.
- That blocked Radix’s default move of focus into the popover content.
- Combined with extra ARIA / filter state, keyboard users lost the standard path: focus trigger → open → focus `CommandInput` → arrow through options → Enter / Escape.

**Root cause:** custom open autofocus suppression (`preventDefault` on `onOpenAutoFocus`) and non-standard focus/filter handlers, not a missing second input or a Form View contract change.

---

## 3. Exact changes

### 3.1 `src/shared/frontend/ui/src/lookup.tsx`

Aligned with the standard shadcn/ui Combobox composition:

| Change | Detail |
|---|---|
| Removed | `onOpenAutoFocus` + `preventDefault` |
| Removed | Custom focus traps, Tab handlers, and non-standard ARIA (`aria-controls` / `aria-haspopup` extras beyond the trigger’s `role="combobox"` + `aria-expanded`) |
| Removed | Manual `visibleOptions` / forced `shouldFilter={false}` as the default path |
| Restored | `Command shouldFilter={!remoteFilter}` so local filtering matches Combobox when not remote |
| Restored | Controlled `CommandInput` only for search/remote notification; search cleared on close via `onOpenChange` |
| Preserved | Hidden value input, value/binding commit, `clearable`, `chooseAction`, disabled/readonly/invalid/pending |
| Added | Minimal `data-selected` highlight styles for cmdk keyboard selection (presentation only) |

Focus and keyboard remain with Radix Popover + cmdk Command. No Tab / Shift+Tab `preventDefault`.

### 3.2 Foundation adapters (unchanged role)

- `foundation/popover.tsx` — internal Radix Popover; no autofocus override.
- `foundation/command.tsx` — internal cmdk Command family; not publicly exported.

### 3.3 Consumers and architecture

- Form View continues to render `@eaos/ui` `Lookup` (no `LookupField`).
- Metadata `lookup` contract, Choose / List View, auth, and tenant isolation unchanged.
- DataTable search untouched.

### 3.4 Tests

- `lookup.test.tsx` — integrated CommandInput, remote filter, clear/disabled states, **standard keyboard sequence** (Tab order, Enter/Space open, Arrow+Enter commit, Escape close, no external search field).
- `lookup-architecture.test.ts` — single public `Lookup`; foundation isolation; FormView wiring; **forbids** `onOpenAutoFocus`, `preventDefault`, `onKeyDown`, and `tabIndex` in `lookup.tsx` / popover adapter.

---

## 4. Verification results

### 4.1 Automated keyboard sequence (`lookup.test.tsx`)

| Step | Result |
|---|---|
| Tab into Lookup trigger | Focus on `.eaos-lookup-trigger`; focus classes from `textControlClass` present |
| Tab / Shift+Tab across adjacent controls | Natural order: Before → Lookup → After |
| Enter / Space | Popup opens; single `cmdk` search input inside popover |
| Arrow keys + Enter | Option committed via `onValueChange`; popup closes; focus returns to trigger |
| Escape | Popup closes |
| Mouse open / filter / select | Existing tests still pass |
| No external search input | No second search field outside the Combobox popup |

### 4.2 Suites run (2026-12-18)

| Suite | Command | Result |
|---|---|---|
| Studio Lookup + architecture | `pnpm --filter @eaos/druchi-studio test -- src/elements/lookup.test.tsx src/elements/lookup-architecture.test.ts` | Pass (10 tests) |
| Application engines / Form View Lookup | `pnpm --filter @eaos/application test -- src/engines/engines.test.tsx` | Pass (8 tests) |
| Application full unit suite | `pnpm --filter @eaos/application test` | Pass (25 files / 150 tests) |
| Studio forms accessibility + composition | `pnpm --filter @eaos/druchi-studio test -- src/elements/forms-accessibility.test.tsx src/elements/form-composition.test.tsx` | Pass (20 tests) |
| Typecheck Studio | `pnpm --filter @eaos/druchi-studio typecheck` | Pass |
| Typecheck application | `pnpm --filter @eaos/application typecheck` | Pass |

### 4.3 Architecture compliance

- Exactly one public Lookup from `@eaos/ui`.
- No public Combobox / Command / Popover / LookupField / SearchInput.
- FormView imports and renders canonical `Lookup` only.

---

## 5. Residual notes

- Physical OS-level keyboard paint of `:focus-visible` rings is covered by class contract + jsdom focus assertions; not a separate browser capture in this pass.
- Remote lookup filtering still uses `remoteFilter` + `onSearchChange` as before; local cmdk filter remains for static option lists.

---

## 6. Final statement

Canonical Lookup keyboard behavior matches the standard shadcn/ui Combobox pattern: Radix/cmdk own focus and keys; EAOS does not intercept Tab or suppress open autofocus. One Lookup remains; architecture contracts are unchanged.
