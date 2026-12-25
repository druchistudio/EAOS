# WP-2.7 — Elements Library Browser QA and Clean Final CI

**Status:** Automated Chromium and axe-core verification complete on GitHub Actions.  
**Branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Verification commit:** `4f0995a36a29c77cb4d9ed88fbef095bab0dfd67`  
**GitHub Actions run:** [DruChi Studio Elements Library Validation #29](https://github.com/druchistudio/EAOS/actions/runs/51791088738)  
**Implementation CI fix commit:** `ac01d390f59b2346d57295bd8b5e6a83f7e80d95`

The verification commit above is the documentation commit that first recorded this evidence and passed the full workflow. A later SHA-only documentation refresh, if present on the branch, must also pass the same workflow before WP-2.7 is treated as complete.

This document records automated browser QA for the in-Studio Elements Library. It is not a WCAG conformance certification and does not include manual screen-reader testing.

## 1. Scope

Work remained on the existing branch `EAOS-DruChi-Studio-Elements-Library` and was limited to the DruChi Studio Elements Library browser QA workflow, script, and this documentation.

Covered:
- `/admin/components` rendering in Chromium.
- All 37 catalogue entries and their previews.
- Light and dark preview appearance.
- Dialog, AlertDialog, Tabs, Accordion and Dropdown Menu interactions.
- Keyboard focus on catalogue cards.
- Responsive overflow at 1440, 768, 390 and 360 pixels.
- axe-core WCAG 2.1 A/AA automated scan of the default library state.

Out of scope:
- EAOS architecture, shared engines, Admin Shell, Visual Treatment infrastructure, tenant code and backend APIs.
- Manual assistive-technology review.
- Cross-browser certification outside Chromium.

## 2. Commands and checks

Local verification used the existing workspace scripts:

| Check | Command | Result |
|---|---|---|
| TypeScript | `pnpm --filter @eaos/druchi-studio typecheck` | Exit code 0 |
| Unit tests | `pnpm --filter @eaos/druchi-studio test` | Exit code 0; 13 files, 77 tests passed |
| Production build | `pnpm --filter @eaos/druchi-studio build` | Exit code 0 |
| Browser QA tools | `npm install --prefix <temp>/elements-browser-qa --no-save playwright@1.56.1 axe-core@4.10.3` then Playwright Chromium install | Exit code 0 |
| Chromium + axe | `node src/clients/web/druchi-studio/scripts/elements-library-browser-qa.mjs` | Exit code 0; process exited after cleanup |

GitHub Actions run `51791088738` executed the workflow equivalents against documentation commit `4f0995a36a29c77cb4d9ed88fbef095bab0dfd67`. The preceding clean implementation run was [`51790422337`](https://github.com/druchistudio/EAOS/actions/runs/51790422337) on `ac01d390f59b2346d57295bd8b5e6a83f7e80d95`.

- `pnpm install --frozen-lockfile`
- `pnpm --filter @eaos/druchi-studio typecheck`
- `pnpm --filter @eaos/druchi-studio test` — 13 files passed, 77 tests passed, 0 failed
- `pnpm --filter @eaos/druchi-studio build`
- Chromium visual and accessibility QA
- Browser evidence artifact upload

Every required workflow step concluded `success`. Workflow conclusion: `success`.

## 3. Browser coverage

The Chromium suite verified:

1. Authenticated `/admin/components` rendered the Elements Library heading and 37 catalogue cards.
2. Each of the 37 cards was selected and produced a non-empty preview.
3. Dark preview applied the inspector `dark` class and `--color-background: #111d2e`; Light restored the default preview.
4. Dialog opened and dismissed with Escape.
5. AlertDialog opened and closed through Confirm.
6. Tabs switched to the Activity panel.
7. Accordion disclosure collapsed its content.
8. Dropdown Menu opened from the summary trigger and applied the Edit action.
9. Keyboard focus reached catalogue cards.
10. No horizontal overflow at 1440×1000, 768×1024, 390×844 and 360×800.
11. No uncaught page errors or console errors.

Viewports tested: **1440**, **768**, **390** and **360** pixels.

## 4. Accessibility scan

axe-core `4.10.3` scanned `.de-library` in the default rendered state after reload: Button selected, light preview, 1440px viewport.

Rule scope: `wcag2a`, `wcag2aa`, `wcag21a`, `wcag21aa`.

Failure threshold: any `serious` or `critical` violation fails the suite. Rules were not disabled or weakened.

Run `51791088738` result:
- 12 rules passed
- 0 violations
- 1 incomplete result
- Serious/critical findings: none

The incomplete result is recorded as an automated limitation. It is not treated as a passed manual check.

## 5. Defects discovered and corrected

Earlier browser runs on this branch identified and corrected:
- Nested interactive controls in the dropdown preview trigger.
- Color-contrast findings in the library chrome and preview surfaces.

Those defects were already committed before this clean CI pass and were not reintroduced.

The remaining CI failure on the latest pre-fix HEAD was not an application assertion failure. Run [51776346465](https://github.com/druchistudio/EAOS/actions/runs/51776346465) completed every browser check, including axe-core, then the Node process stayed alive because the Vite/pnpm process tree was not fully stopped. GitHub Actions cancelled the job after the 20-minute timeout.

Corrected in `ac01d390f59b2346d57295bd8b5e6a83f7e80d95` and re-verified on `4f0995a36a29c77cb4d9ed88fbef095bab0dfd67`:
- Kill the Vite/pnpm process tree and wait for exit.
- Bound server readiness, navigation, interaction, axe and shutdown timeouts.
- Reload the default library state before the axe scan and assert that default state.
- Preserve axe violation ID, impact, selector, HTML and failure summary without serializing the full axe result object.
- Record the actual axe pass count.

## 6. Evidence artifact

Run `51791088738` uploaded artifact `druchi-elements-library-browser-qa` (artifact ID `17850288296`):

- `desktop.png`, `tablet.png`, `mobile.png`, `small-mobile.png`
- `browser-qa-summary.json`
- `axe-accessibility-report.json`

Artifact URL: https://github.com/druchistudio/EAOS/actions/runs/51791088738/artifacts/17850288296

## 7. Limitations

- Automated axe-core checks are not a WCAG 2.1 A/AA conformance certification.
- No manual keyboard-only audit, screen-reader session, or assistive-technology certification was performed.
- Browser coverage is Chromium only.
- The axe scan covers the default library state, not every open overlay, selected preview, dark theme, or responsive viewport.
- One axe rule returned `incomplete` and was not manually resolved in this work package.
- GitHub Actions reported a Node.js 20 deprecation warning for `actions/checkout@v4`, `actions/setup-node@v4`, `actions/upload-artifact@v4` and `pnpm/action-setup@v4`. The runner forced those actions onto Node.js 24. This warning did not fail the workflow.
- The production build reported a chunk-size warning for a JavaScript bundle larger than 500 kB. The build still succeeded.

## 8. Scope confirmation

This work package did not change Admin Shell architecture, shared engines, Visual Treatment infrastructure, tenant runtime, backend APIs, or unrelated modules. The CI hang was corrected in the dedicated browser QA script and workflow.
