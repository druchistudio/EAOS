# EAOS-ADMIN-LAYOUT-001 — Implementation Report

**Status:** Implementation Complete — Pending Owner Review  
**Date:** 3 December 2026  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046` (`dev-003 pahse1`)  
**This report is not owner acceptance.**

No branch switch, commit, push, reset, clean, stash, or discard was performed.

## 1. Existing layout inspected

DruChi Studio is a single React application at `src/clients/web/druchi-studio`. Before this task the shell lived in `App.tsx` and `styles.css`:

- `.app-shell` was a horizontal flex row with `min-height: 100vh`.
- The sidebar was 248px, collapsing to 76px. At 700px it became a 70px icon rail and hid inactive items.
- The top bar was 68px and scrolled away with the page because the document itself scrolled.
- `.content` was capped at `max-width: 1440px` with `padding: 34px 40px 46px`.
- A short footer sat inside `<main>`, so it scrolled with the page.
- There was no right-side panel.

Theme Designer stores six prototype values in `localStorage` key `eaos.studio.themeTokens.prototype.v1`. That store is separate from `ThemeProvider`. The accepted theme system is `@eaos/design-tokens` plus `ThemeProvider` in `@eaos/ui`, with explicit `admin` and `cms` contexts. Canonical values remain primary `#2563eb`, accent `#14b8a6`, surface `#ffffff`, background `#f5f7fb`, and radii `6px`, `12px`, and `16px`. There is no approved dark palette in the token dictionary. `ThemeMode` is `preview` or `applied`, not light or dark.

Typography already has eight approved multipliers in `TYPOGRAPHY_SCALES`. `ThemeProvider` publishes `--eaos-type-scale` and `--eaos-font-body`. Studio chrome used fixed pixel sizes and did not consume that scale.

Navigation is local React state, not React Router. Sections are Overview, App Configuration, Theme Designer, Applications, Plugins, Models, Metadata, Preview, and Components.

`Default Colors.webp` was not present in the repository or the Cursor project assets. Visual reference came from the Admin template and right-side panel images already stored for this workspace. Those images guided structure and spacing. They were not used to replace approved tokens or to copy AdminSuite sample data.

`App.tsx` and `styles.css` were already modified in the working tree before this task. Those existing edits were kept. This task changed the shell markup and the `.content` width and padding rule.

## 2. Architecture

The shell is one flex column that fills the viewport:

1. Top bar, 48px, does not scroll.
2. Workspace row: sidebar, central page, optional Info Panel.
3. Status footer, 28px, does not scroll.

`html`, `body`, and `#root` use `overflow: hidden`. The Admin `ThemeProvider` root is stretched to that height. The central page (`.admin-main`) and the sidebar menu (`.sidebar-scroll`) are the only vertical scrollports. `min-height: 0` lets those regions shrink inside the flex column. The document does not grow with the page.

Desktop Info Panel is a 320px flex sibling, so the central column narrows when it opens. Below 900px the sidebar and the Info Panel become overlays inside the workspace. They do not cover the top bar or the footer.

Shared state lives in `AdminLayout`: sidebar collapsed, compact viewport, mobile drawer, Info Panel open and tab, theme id, and typography id. Quick actions and status items can be registered without changing the panel or footer markup.

## 3. Theme and typography

The shell is wrapped in one `ThemeProvider` with `context="admin"` and `mode="applied"`. Components read the CSS variables that provider already emits. Shell rules use `var(--color-primary)`, `var(--color-accent)`, `var(--color-surface)`, `var(--color-background)`, and `var(--color-input)`.

Available choices:

| Choice | What it changes |
|---|---|
| Light | No color overrides. Canonical Admin tokens. |
| Dark | Context overrides for background, surface, secondary, secondary foreground, and input only. Primary stays `#2563eb`. Accent stays `#14b8a6`. |
| Saved Theme Designer | Applies the four colors already stored by Theme Designer in this browser. |

Dark is a layout appearance. It does not add tokens to the dictionary and does not change DEV-003B.

The six typography labels map onto existing multipliers:

| Label | Scale id | Multiplier |
|---|---|---|
| Extra Small | `xxs` | 0.8 |
| Small | `sm` | 0.95 |
| Medium | `md` | 1 |
| Large | `lg` | 1.1 |
| Extra Large | `xl` | 1.2 |
| Ultra Large | `xxxl` | 1.6 |

`xs` (0.9) and `xxl` (1.4) remain in the contract and are not removed. The scale is passed as the existing `typography.scale` override. Studio chrome multiplies its pixel sizes by `--eaos-type-scale`. DruChi Elements continue to use `--eaos-font-body`. This is not browser zoom and not a CSS transform.

Layout preferences use a second browser key, `eaos.studio.adminLayout.preferences.v1`. Theme Designer keeps its own key. Neither store is server-side, tenant-scoped, or cross-device. The Settings and Info tabs say that directly.

Card radius, control radius, and density are not separate Theme Designer controls. They were not added here. Sidebar collapse remains the existing top-bar control and is also available from Settings.

Admin and CMS stay separate. A nested CMS `ThemeProvider` does not change the shell's Admin root.

## 4. Info Panel

The top-bar control between Notifications and the profile avatar is labeled "Info panel". It toggles the panel. The panel's own close button and Escape also close it. Opening moves focus to the close button. Closing returns focus to the toggle.

Tabs, in order: Quick Actions, Settings, Info. Arrow keys, Home, and End move between tabs.

Quick Actions only navigate to screens that already exist:

- Overview
- App Configuration
- Theme Designer
- Applications
- Plugins
- Components

There is no "New Application" or "Import Data" action, because those would not perform a real create or import. Additional actions can be added with `registerQuickActions`.

The Info tab shows the current page, active theme, active typography, sidebar state, release `0.1.0` from the Studio package, the Development environment label already used by the workspace, and the browser-only persistence note. It does not invent runtime health.

## 5. Footer

`AdminStatusBar` is a flex sibling under the workspace, full width, 28px, with a 2px accent border. Sections are left, middle, and right.

Built-in items, all from existing Studio facts:

- Left: DruChi Studio, current page
- Middle: Development
- Right: browser token-storage note, `v0.1.0`

There is no sync indicator and no "all systems operational" message. `registerStatusItems` can add later items. Below 900px the middle section is hidden and items ellipsize.

## 6. Files

Added:

- `src/clients/web/druchi-studio/src/layout/AdminLayout.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminTopBar.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminSidebar.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminInfoPanel.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminStatusBar.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout-context.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-preferences.ts`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/layout/admin-layout.test.tsx`
- `src/clients/web/druchi-studio/src/layout/node-shim.d.ts`
- `docs/governance/reports/EAOS-ADMIN-LAYOUT-001-IMPLEMENTATION-REPORT.md`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/`

Modified for this task:

- `src/clients/web/druchi-studio/src/App.tsx` — shell now renders `AdminLayout`. Overview, Theme Designer, App Configuration, Components, and the platform workbench stay.
- `src/clients/web/druchi-studio/src/styles.css` — `.content` no longer has `max-width: 1440px`. Padding on that rule is `12px`.
- `src/clients/web/druchi-studio/src/platform/platform-workbench.test.tsx` — the long authoring test timeout was raised from 20s to 40s. Under a full parallel run it reached 21.8s. Alone it still finishes in about 5s.
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`

Not changed: `src/shared/frontend/design-tokens`, `ThemeProvider` (`theme-context.tsx`), Theme Designer field list and its localStorage key, Admin/CMS isolation tests, and accepted DEV-003B token values.

`tsconfig.tsbuildinfo` was already dirty and was refreshed by `tsc -b`.

## 7. Automated tests

Commands were run in `src/clients/web/druchi-studio`.

| Command | Result |
|---|---|
| `pnpm exec tsc --noEmit --pretty false` | Exit 0 |
| `pnpm exec tsc -b --pretty false` then `pnpm exec vite build` | Exit 0. `dist/assets/index-DHtU6r2M.css` 42.10 kB, `dist/assets/index-DJfDfJhq.js` 387.71 kB. Built in 4.36s. |
| `pnpm exec vitest run` | Exit 0. 25 files, 191 tests passed, 0 failed, 0 skipped. Duration 57.96s. |

That suite includes the new layout tests, `App.test.tsx`, Theme Designer persistence through the shell test, `theme-context.test.tsx`, `token-contract.test.ts`, `token-resolver.test.ts`, Button, DataTable, and Forms tests.

Layout tests cover fixed regions, independent scroll containers, full-width content, 12px content padding, no document scroll rule, panel open/close, tab order and keyboard movement, theme and typography application, canonical token values, browser persistence, Admin/CMS separation, footer content, and the compact drawer class.

Studio `lint` is the same `tsc --noEmit` script. It passed with the typecheck above.

An earlier full run, before the workbench timeout change, had 190 passed and 1 timeout: `platform-workbench.test.tsx` "opens the plugin catalogue..." at the existing 20s limit. The same file run alone passed, with that test at 5392ms. After the timeout change, the full suite passed, and that test took 21804ms inside the parallel run.

## 8. Browser verification

Studio was already running at `http://127.0.0.1:5173/` (`pnpm --filter @eaos/druchi-studio dev`). The page was inspected in the IDE browser with device-metrics overrides. Measurements came from `getBoundingClientRect` and computed style.

| Viewport | Result |
|---|---|
| 1920 × 1080 | Document scroll size equals the viewport. Top bar 48 × 1920 at y=0. Sidebar 248 × 1004 starting at y=48. Main content 1672px wide, `max-width: none`, padding 12px. Footer 1920 × 28 at y=1052. Four stat columns (`401.5px` each). Info Panel closed is 0×0. |
| 1920 × 1080, panel open | Main width becomes 1352px. Panel is 320px at x=1600, from y=48 to the footer. Panel does not cover the top bar or footer. |
| 1440 × 900 | Document does not scroll. Top bar 1440 × 48. Sidebar 248 × 824. Main 1192 × 824 and can scroll. Footer 1440 × 28 at y=872. Content padding 12px, max-width none. Sidebar menu can scroll. |
| 1280 × 720, panel open, content and menu scrolled | Main `scrollTop` 240 while the top bar stays at y=0 and the footer bottom stays at 720. Sidebar menu scrolls on its own (`scrollHeight` 453, `clientHeight` 387). Document does not scroll. |
| 390 × 800 | Document does not overflow. Sidebar is `position: absolute` and translated off-screen until Open navigation. Info Panel is `position: absolute`, 320px, and does not cover the top bar. Footer text ellipsizes. |

Theme checks while Dark was selected: `--color-primary` `#2563eb`, `--color-accent` `#14b8a6`, background `#0f1724`, surface `#1a2433`. Computed page, card, and footer backgrounds followed those variables. Top bar stayed primary blue. Ultra Large set `--eaos-type-scale` to `1.6`. Computed sizes: page title 41.6px, body and navigation 19.2px, primary button 19.2px.

Screenshots:

- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/01-default-layout.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/02-scroll-and-footer-1280x720.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/03-settings-tab.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/04-dark-theme.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/05-ultra-large-typography.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/06-mobile-info-panel.png`
- `docs/governance/reports/evidence/EAOS-ADMIN-LAYOUT-001/07-mobile-drawer.png`

The IDE browser surface is narrower than a 1920 window, so a full-frame capture at 1920 tiled the visible portion. Geometry at 1920 was taken from layout measurements, and the saved default screenshot is the single un-tiled view. After verification, layout preferences in that browser were set back to Light, Medium, panel closed, sidebar expanded.

## 9. Known limitations

- Layout theme and typography persistence is browser `localStorage` only.
- Dark is not an approved dictionary theme. It overrides surface colors and keeps canonical primary and accent.
- Theme Designer still edits its own six prototype values. Those colors affect the shell only when "Saved Theme Designer" is selected.
- Card radius, control radius, and density were not added. The Theme Designer radius slider is unchanged.
- Search does not search. Notifications do not open a list. Help & Documentation has no destination. Those controls were already non-functional and were not given fake behavior.
- Quick Actions navigate to existing screens. They do not create an application or plugin by themselves.
- At Ultra Large inside a narrow column, the decorative overview artwork is hidden so it does not cover the text. Very large type in the 248px sidebar wraps and the menu scrolls.
- The Studio release string is the package version `0.1.0`. There is no runtime version endpoint.
- No Tauri shell was exercised. The layout uses normal CSS viewport rules and does not add a desktop or mobile framework.

## 10. Deferred

- Server or tenant persistence for layout preferences.
- A dictionary-backed dark palette.
- Separate card radius, control radius, and density controls.
- A documentation route for the Help control.
- Wiring search and notifications to real features.

## 11. Launch and owner verification

From the repository root:

```powershell
pnpm --filter @eaos/druchi-studio dev
```

Open `http://localhost:5173/`.

1. Confirm the top bar and footer stay put while the overview scrolls.
2. Confirm the sidebar menu scrolls without moving the page, and the DruChi brand and profile stay visible.
3. Confirm the central column uses the width between the sidebar and the right edge, with about 12px of page padding.
4. Open Info panel from the icon between the bell and the avatar. Close it from that icon and from the panel's close icon.
5. Check Quick Actions, Settings, and Info, including keyboard arrows on the tabs.
6. Select Dark, then Light, and confirm the page, cards, panel, and footer change while primary stays blue.
7. Select Extra Large or Ultra Large and confirm titles, navigation, and buttons grow together.
8. Narrow the window below 900px. Navigation should become a drawer. The Info Panel should overlay instead of squeezing the page.
9. Reload and confirm the last theme, type size, and panel state return. They are stored only in this browser.
