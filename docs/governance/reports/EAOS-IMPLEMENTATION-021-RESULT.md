# EAOS-IMPLEMENTATION-021 — Result

Completed 11 December 2026. Shared Navigation / Menu Engine on `feature/EAOS-PRODUCT-001` at HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. Nothing was committed or pushed. No database migration was added. Existing uncommitted work was left in place.

`EAOS-IMPLEMENTATION-020` is the last registered implementation row. Identifiers 011–014 remain unregistered proposals. 015–017 do not appear. 018 and 019 are identity results and were not reused. 021 is the next unused identifier.

**Status:** Implemented — Pending Owner Review. Not owner-accepted.

## Architecture before this task

Studio and SMP rendered an accordion inside `AdminSidebar`. Commerce and Academy rendered `MenuEngine` as a button list inside the runtime content column. The application shell sidebar only showed the product name. Both paths lived near shared UI, but they were two renderers and two metadata shapes.

| Detail | SMP | Commerce | Academy | Studio |
| --- | --- | --- | --- | --- |
| Shell | Studio `AdminLayout` after sign-in. Before sign-in the page is `SmpSignIn`. | Application `Shell` | Same shell, Academy product name | `AdminLayout` |
| Menu renderer before | `AdminSidebar` accordion | `MenuEngine` button list inside `RuntimeScreen` | Same `MenuEngine` | `AdminSidebar` accordion |
| Metadata | `AdminNavGroup` in Studio `App.tsx`, filtered by `sectionVisible` | `RuntimeMenu` through `composeMenu` | Same runtime metadata | Same groups as SMP, filtered for the Studio entry |
| Active route | `layout.section` | `routeKey === activeRoute` | Same | `layout.section` |
| Expand / collapse | Single-open group in the sidebar | Children always shown | Same | Single-open group |
| Permission filtering | Entry section filter. Not an authorization boundary. | `composeMenu` plus `lockedOutcome`. Server authorization stays authoritative. | Same | Entry section filter |
| Drawer | Studio off-canvas below 900px | Shell nav did not host the menu | Same | Studio off-canvas below 900px |
| Theme | Admin theme variables | `ApplicationThemeRoot` | Same | Admin theme variables |
| Scroll | Sidebar scroll region and main scroll region | Menu scrolled inside the content column | Same | Sidebar scroll region and main scroll region |

## Architecture after this task

One renderer, `NavigationMenu`, lives at `src/shared/frontend/ui/src/navigation.tsx` and is exported as `@eaos/ui/navigation`. It is not added to the main `@eaos/ui` barrel. `MenuEngine` and `AdminSidebar` both call it. Menu items stay in application metadata.

`NavigationItem` carries id, label, path, description, icon, icon name, badge, tooltip, order, visibility, permission, entitlement, disabled, external, active, exact or prefix matching, access outcome, and children. `NavigationGroup` carries the heading and its items. `filterNavigation` hides `visible: false` and missing permission or entitlement, keeps disabled items, and drops empty parents that have no path. `composeMenu` remains the runtime authorization composer. Hiding a menu item does not protect a route or an API.

Accordion mode is the Studio and SMP presentation: one open group, `nav-group`, chevron, `aria-expanded`, `aria-controls`, and `aria-current="page"`. Tree mode is the Commerce and Academy presentation: group rows, indented children, badges, tooltips, and disabled locked items. The shell owns placement. The engine owns interpretation, rendering, selection, expansion, and keyboard movement.

The four layout templates stay on the existing shell attributes. They do not introduce another menu component.

## Application integration

| Application | Integration |
| --- | --- |
| Studio | `AdminSidebar` renders `NavigationMenu` with `accordion`. Brand, workspace switch, Help, and profile stay shell chrome. |
| SMP | After sign-in, `App.tsx` renders the same `AdminLayout` and `AdminSidebar`. Menu groups are still filtered by `sectionVisible` for the SMP entry. |
| Commerce | `MenuEngine` maps `composeMenu` output into `NavigationItem` and renders `NavigationMenu`. `RuntimeScreen` places that menu in the shell nav through `NavigationHostProvider` when the shell is present, and keeps it inline when the shell is absent. |
| Academy | Same shell, same `MenuEngine`, Academy product name. |

Application menu definitions are not hardcoded in `NavigationMenu`.

## Browser measurements

No pixel-diff tool is available. Measurements are rendered DOM and computed style.

Studio at `http://127.0.0.1:5173/`, light appearance, published template `classic-sidebar`, one `[data-renderer="eaos-navigation"]`:

| Viewport | Top bar | Footer | Sidebar | Content padding | Notes |
| --- | ---: | ---: | --- | ---: | --- |
| 1919×910 | 48 | 28 | 264 expanded, 76 collapsed | 12px | Sidebar overflow `auto`, main overflow `auto`. One open group. Selected Overview `aria-current="page"`, 46px tall, 18px icon, background `rgb(29, 78, 216)`, text `rgb(255, 255, 255)`. |
| 1372×906 | — | — | 264, x=0, transform none | — | Same single engine. |
| 768×1024 | — | — | Drawer 264 at x=0 when open | — | Open and Close navigation. Choosing App Configuration closed the drawer and marked that item current. |
| 390×844 | — | — | Drawer 264, item right edge 252 inside the drawer | — | Not clipped. Close navigation returned the toggle to Open navigation. |

Collapsed rail: width 76, Overview `title` and `aria-label` both `Overview`. ArrowDown moved focus from PLATFORM to Applications. The stylesheet contains `.nav-group:focus-visible`. The IDE browser's synthetic key event did not match `:focus-visible`, so the painted outline was not observed.

Commerce at `http://127.0.0.1:5174/applications/commerce/instances/dev-commerce-north`: shell `classic-sidebar`, nav host `eaos-navigation`, nav 264px, top bar 48, footer 28, main overflow `auto`. The development context failed with `Failed to construct 'URL': Invalid base URL`, so runtime menu items were not on the page. That failure was already present before this task. `@eaos/application` menu tests cover the renderer.

Academy at `http://127.0.0.1:5175/applications/academy/instances/dev-academy-campus`: product name DruChi Academy, same shell numbers, same host attribute, same context error, no runtime menu items.

SMP at `http://127.0.0.1:5178/` is the sign-in page. Sign-in with the local development account was rejected as an invalid username or password, so the signed-in SMP shell was not opened in the browser. The signed-in branch renders the Studio `AdminLayout` that was measured above.

Dark appearance was not switched, so the saved Light preference was left unchanged.

## Tests and builds

| Check | Result |
| --- | --- |
| `@eaos/application` Vitest | 16 files, 65 tests passed |
| `@eaos/druchi-studio` Vitest | 51 files, 371 tests passed |
| `@eaos/application` `tsc --noEmit` | Passed |
| `@eaos/druchi-studio` `tsc --noEmit` | Passed |
| `@eaos/application` production build | Passed. Chunk size warning above 500 kB. |
| `@eaos/druchi-studio` production build | Passed. Chunk size warning above 500 kB. |

Shared engine tests cover permission filtering, nested route matching, accordion behavior, runtime menu rendering, sort order, badges, tooltips, disabled and external items, keyboard focus, collapsed labels, and the 900px drawer. Studio tests cover the 264px accordion and one renderer for all four layout templates.

The 800px list breakpoint was not changed. The application shell drawer uses the existing 900px compact breakpoint and does not replace the list rule.

## Files

Created:

- `src/shared/frontend/ui/src/navigation.tsx`
- `src/clients/web/application/src/shell/navigation-host.tsx`
- `src/clients/web/application/src/engines/navigation-engine.test.tsx`
- `docs/governance/reports/EAOS-IMPLEMENTATION-021-RESULT.md`

Modified for this task:

- `src/shared/frontend/ui/package.json`
- `src/clients/web/druchi-studio/src/layout/AdminSidebar.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-layout.test.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts`
- `src/clients/web/application/src/engines/MenuList.tsx`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/src/shell/Shell.tsx`
- `src/clients/web/application/src/shell/application-shell.test.tsx`
- `src/clients/web/application/src/styles.css`

## Tree mode single-node expansion

Tree mode now stores one expanded node id, initially null. Expandable nodes start collapsed. A filled right arrow sits to the left of the icon and label; it becomes a filled down arrow while that node is open. Opening another node replaces the stored id. Opening the same node again clears it. Choosing a route does not expand a node. If navigation data no longer contains the stored id, the id is cleared. Accordion mode is unchanged. Commerce and Academy use this tree. Studio and SMP keep the accordion.

The Commerce and Academy browsers still stop at `Failed to construct 'URL': Invalid base URL`, so the live tree was not exercised there. The shared engine tests cover the expansion rules.

## Remaining limitations

- Commerce and Academy runtime menu items were not seen in the browser because the development context URL is invalid.
- Signed-in SMP was not opened because the development account was rejected.
- Painted `:focus-visible` was not observed through the IDE browser's synthetic keyboard event.
- Dark theme was not switched in the browser.
- No pixel-diff capture exists.
