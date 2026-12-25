# EAOS UI Primitives Browser and Accessibility Report

## 1. Scope and tested commit

This audit covers the six EAOS-owned UI primitives in `src/shared/frontend/ui/src/primitives.tsx`:

- Dialog
- AlertDialog
- Tooltip
- DropdownMenu / DropdownMenuItem
- Tabs
- Accordion

Related files inspected:

- `src/shared/frontend/ui/src/primitives.css`
- `src/shared/frontend/ui/src/index.ts`
- `src/clients/web/application/src/test/primitives.test.tsx`
- `src/clients/web/application/src/test/setup.ts`

Branch: `EAOS-DruChi-Studio-Stage-2`  
Commit at the start of the audit: `376f2e1dbc1b1d52537f09df65bc3f7bf2de513c`  
(`Make dropdown dismissal regression assertion await native toggle`)

The primitives are exported from `@eaos/ui`. They are not registered as Studio Elements. The live application shell does not currently render these six primitives, so browser tests exercised a dedicated harness that mounts the real components.

Status key used below:

- **PASS** — executed and passed
- **FAIL** — executed and failed
- **BLOCKED** — could not execute because of an environment or tooling limitation
- **NOT TESTED** — not attempted

Passing this report does not authorize Studio Element registration.

## 2. Browser automation setup

Playwright was not present in the repository, lockfile, or CI workflows. The workspace uses pnpm (`pnpm-workspace.yaml`) and existing CI jobs run `pnpm install --frozen-lockfile` plus package tests/builds. No Playwright, Cypress, or axe-core packages were installed.

Minimal test-only setup added to `@eaos/application`:

- `@playwright/test` `1.66.1`
- `@axe-core/playwright` `4.14.1`
- `playwright.config.ts`
- `src/clients/web/application/e2e/`
- harness page at `src/clients/web/application/src/test/browser/`
- script: `pnpm --filter @eaos/application test:browser`

Browsers were installed with:

```text
pnpm --filter @eaos/application exec playwright install chromium firefox webkit
```

The lockfile was updated by pnpm. Integrity values were not hand-edited.

Vitest was configured to exclude `**/e2e/**` so Playwright specs are not collected as jsdom unit tests.

The harness is served by the existing application Vite config on `http://127.0.0.1:5176`. It wraps the primitives in the existing `ThemeProvider` and does not change application routing or architecture.

## 3. Browser versions and operating environment

| Item | Value |
|---|---|
| OS | Windows 10.0.26300 |
| Node | v22.22.2 |
| pnpm | 12.4.2 |
| Playwright | 1.66.1 |
| Chromium | 161.0.8219.4 |
| Firefox | 162.0.1 |
| WebKit | 27.2 |
| axe-core Playwright integration | 4.14.1 |

All three requested engines were available and executed in this environment.

## 4. Tests executed and results

### Existing verification

| Command | Result |
|---|---|
| `pnpm --filter @eaos/application test` | **PASS** — 139/139 after regression tests were added (137/137 before) |
| `pnpm --filter @eaos/application typecheck` | **PASS** |
| `pnpm --filter @eaos/application build` | **PASS** |

### Browser suite

Command: `pnpm --filter @eaos/application test:browser`

Final run after fixes: **147 passed** (49 tests × Chromium, Firefox, and WebKit).

| Area | Chromium | Firefox | WebKit |
|---|---|---|---|
| Dialog interaction and focus | PASS | PASS | PASS |
| AlertDialog interaction | PASS | PASS | PASS |
| Tooltip keyboard, hover, description | PASS | PASS | PASS |
| DropdownMenu keyboard and dismissal | PASS | PASS | PASS |
| Tabs keyboard and instance IDs | PASS | PASS | PASS |
| Accordion keyboard and modes | PASS | PASS | PASS |
| axe-core scans | PASS | PASS | PASS |
| Responsive checks at 1440×900, 768×1024, 390×844 | PASS | PASS | PASS |

An earlier Chromium run failed on real defects and on harness selector issues. Those product defects were fixed and the suite was re-run. Selector-only failures were corrected in the tests.

## 5. axe-core violations and remediation

axe-core scans were executed against:

- closed harness
- Dialog open
- AlertDialog open
- Tooltip visible
- DropdownMenu open
- Tabs with Security selected
- Accordion expanded and collapsed
- dark-theme Dialog open

Automated suite rule: fail on unresolved **critical** or **serious** WCAG 2 A/AA and WCAG 2.1 A/AA violations. No such violations were suppressed.

A follow-up Chromium dump of the same states reported:

- violations: none
- incomplete: none

**PASS** for automated axe scans in Chromium, Firefox, and WebKit.

axe-clean results are not proof of full accessibility. Manual screen-reader testing remains outstanding.

## 6. Keyboard navigation results

| Component | Scenario | Chromium | Firefox | WebKit |
|---|---|---|---|---|
| Dialog | Open, Escape, close | PASS | PASS | PASS |
| AlertDialog | Confirm, cancel, Escape, callback count | PASS | PASS | PASS |
| Tooltip | Tab, Shift+Tab, no trap | PASS | PASS | PASS |
| DropdownMenu | Arrows, Home, End, Enter, Space, Escape | PASS | PASS | PASS |
| Tabs | ArrowRight/Left, Home, End, vertical arrows | PASS | PASS | PASS |
| Accordion | Enter, Space, expand, collapse, single/multiple | PASS | PASS | PASS |

Additional executed observations:

- Dropdown arrow navigation skips the disabled Archive item. **PASS**
- Disabled dropdown items do not change selection. **PASS**
- Tabs skip the disabled Billing tab and wrap from the last enabled tab to the first. **PASS**
- Accordion wrapped trigger and nested accordion both expand from the keyboard/pointer path used by the tests. **PASS** after the composition fix.

## 7. Focus management results

| Scenario | Result | Evidence |
|---|---|---|
| Dialog moves focus inside on open | PASS | Initial focused control was the Display name field |
| Dialog Tab / Shift+Tab | PASS | Background trigger could not take focus; native modal cycling briefly focused `BODY`, then returned inside the dialog |
| Dialog restores trigger focus on button close | PASS | All three engines |
| Dialog restores trigger focus on Escape | PASS | Failed first on WebKit; fixed and re-tested |
| Locked Dialog stays open when `onOpenChange` ignores close | PASS | Failed first in Chromium; fixed and re-tested |
| AlertDialog initial focus | PASS | Cancel action (`Keep record`) received focus |
| AlertDialog does not dismiss from backdrop click | PASS | All three engines |
| DropdownMenu focuses first enabled item | PASS | Rename |
| DropdownMenu Escape restores trigger focus | PASS | All three engines |
| Tooltip does not trap focus | PASS | Shift+Tab left the trigger |

Native modal dialog focus containment is browser-owned. Background content was inert: a programmatic focus attempt on `After dialog trigger` did not move focus out of the open dialog.

## 8. Responsive layout results

Executed at desktop 1440×900, tablet 768×1024, and mobile 390×844 in all three engines.

| Check | Result | Notes |
|---|---|---|
| Dialog sizing and overflow | PASS after fix | Before the CSS fix, Chromium mobile dialog width was 402px on a 390px viewport |
| AlertDialog layout and actions | PASS | Cancel and confirm remained visible |
| Tooltip clipping | FAIL / known limitation | See defects and limitations |
| Dropdown positioning | PASS in tested placements | Mobile Actions menu stayed inside the viewport (`left: 45`, `right: 251`) |
| Tabs overflow and usability | PASS | At 390px the Workspace tab list measured `scrollWidth` 334 and `clientWidth` 334 |
| Accordion content overflow | PASS | Expanded content remained reachable |
| Visible focus indicators | PASS | Focused tab outline was present and non-zero |
| Light theme | PASS | Dialog text `rgb(17, 17, 17)` on `rgb(245, 247, 251)` |
| Dark theme | PASS | Dialog text `rgb(248, 250, 252)` on `rgb(15, 23, 36)` using existing ThemeProvider token overrides |

Long dialog content on mobile: width 358px, `x: 16`, `overflow-y: auto`, `scrollHeight` 2451, `clientHeight` 715. Overflowing copy remained reachable.

Touch inspection in Chromium with `hasTouch`: tapping Save draft showed the tooltip; tapping another control hid it. **PASS** for that Chromium touch path. Firefox and WebKit touch were **NOT TESTED**.

## 9. Defects discovered

### D1. Dialog closed even when the owner ignored the close request

- Scenario: open Locked dialog, press Escape
- Result before fix: **FAIL** — dialog disappeared while React `open` remained true
- Root cause: the cancel handler notified `onOpenChange(false)` but did not keep the native dialog open until the owner accepted the close

### D2. Dialog overflowed a 390px viewport

- Scenario: open Preferences at 390×844
- Result before fix: **FAIL** — bounding width 402px, `x: 0`, `box-sizing: content-box`
- Root cause: declared width did not include padding and border

### D3. Accordion ARIA and toggle failed when the trigger was wrapped

- Scenario: `<h3><AccordionTrigger>Wrapped trigger</AccordionTrigger></h3>`
- Result before fix: **FAIL** — `aria-expanded` was missing
- Root cause: `AccordionItem` cloned props only onto direct `AccordionTrigger` / `AccordionContent` children

### D4. WebKit did not restore focus after Escape

- Scenario: click Open preferences, press Escape
- Result before fix: **FAIL** on WebKit — dialog closed, focus moved to `BODY`
- Root cause: WebKit closed the native dialog during cancel; Safari/WebKit also does not always focus a button on click, so the opener was not recorded

### Observed, not treated as a product close-path defect

- AlertDialog confirm did not increment the cancel counter. **PASS**
- Backdrop click did not dismiss Dialog or AlertDialog in the tested browsers. **PASS**

## 10. Fixes and regression tests

All product fixes stayed in `src/shared/frontend/ui`. Public component APIs were preserved.

| Defect | Fix | Regression coverage |
|---|---|---|
| D1 | Dialog cancel now calls `preventDefault()` and asks the owner to close; the dialog stays open if `open` remains true | Browser locked-dialog test; unit test `keeps a controlled dialog open when the owner ignores the close request` |
| D2 | `.eaos-dialog` now uses `box-sizing: border-box`, `max-width`, and `overflow: auto` | Mobile/tablet/desktop dialog viewport tests; overflow dialog reachability test |
| D3 | Accordion trigger/content read item context, so wrapped composition keeps IDs, ARIA, and toggle behavior | Browser wrapped/nested accordion test; unit test `exposes accordion semantics when the trigger is wrapped` |
| D4 | Dialog records the opener from focus/pointer events and restores it after close, including delayed restore for WebKit | WebKit Escape restore test; full three-engine re-run |

After the fixes:

- unit tests **PASS** 139/139
- typecheck **PASS**
- production build **PASS**
- browser suite **PASS** 147/147

## 11. Known limitations

1. Tooltip positioning is CSS-only and not portaled. In an `overflow: hidden` container, focusing Clipped help left the tooltip visually clipped. On a 390px viewport the tooltip box also extended to `x: -64`. This remains unresolved.
2. Dropdown menus are absolutely positioned and are not portaled. A trigger near the viewport edge can clip the menu. The tested placements stayed usable.
3. Native dialog Tab cycling can land on `BODY` for one step before returning to the dialog. Background controls remained inert.
4. ThemeProvider publishes `--color-foreground`, `--color-background`, `--color-danger`, and related tokens. Primitive CSS still falls back for `--color-border`, `--color-ring`, `--color-popover`, and `--color-popover-foreground`, which ThemeProvider does not currently emit.
5. AlertDialog confirm invokes `onConfirm` only. The owner must close the dialog. That matches the current public API.
6. Tooltip content remains in the accessibility tree while visually hidden. That supports `aria-describedby`, but screen-reader announcement timing was not verified.
7. Existing CI workflows do not run the new Playwright suite.
8. Automated axe results do not replace manual accessibility review.
9. These primitives are still not Studio Elements.

## 12. Outstanding manual screen-reader testing

The following were **NOT TESTED**:

- NVDA with Firefox or Chrome on Windows
- JAWS with Chrome or Edge on Windows
- VoiceOver with Safari on macOS
- VoiceOver with Safari on iOS
- TalkBack on Android
- Narrator on Windows
- Screen-reader announcement of Dialog and AlertDialog name/description on open
- Screen-reader announcement of Tooltip description on focus
- Screen-reader menu navigation for DropdownMenu
- Screen-reader tab and accordion state changes
- High-contrast / forced-colors mode
- Browser zoom at 200% and 400%
- Reduced-motion preference beyond the existing tooltip transition rule

## Acceptance summary

| Criterion | Status |
|---|---|
| Existing unit tests pass | PASS — 139/139 |
| TypeScript typecheck passes | PASS |
| Production build passes | PASS |
| Browser interaction tests pass in supported engines | PASS — Chromium, Firefox, WebKit |
| Automated accessibility scans have no unresolved critical or serious violations | PASS |
| Keyboard navigation works as specified | PASS |
| Focus behavior verified in actual browsers | PASS, with the native `BODY` cycling note |
| Responsive checks completed | PASS, with tooltip clipping documented as a remaining limitation |
| Outstanding manual assistive-technology checks documented | PASS — listed in section 12 |

The six primitives are ready for further accessibility review. They are not approved for Studio Element registration.
