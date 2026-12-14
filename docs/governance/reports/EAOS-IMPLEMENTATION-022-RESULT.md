# EAOS-IMPLEMENTATION-022 — Result

Completed 11 December 2026. Universal Admin Shell runtime on `feature/EAOS-PRODUCT-001` at HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. Nothing was committed or pushed. No database migration was added. Existing uncommitted work was left in place. No reset, clean, stash, or branch change was run.

`EAOS-IMPLEMENTATION-021` is the previous registered implementation. 020 and 021 were not reused. 011–014 remain unregistered proposals. 015–017 do not appear. 018 and 019 are identity results.

**Status:** Implemented — Pending Owner Review. Not owner-accepted.

An EAOS application is not responsible for implementing its Admin Shell. The EAOS platform provides the Admin Shell, and every application consumes it through the mandatory application runtime contract.

## Architecture before this task

Two frames reached the screen.

| Path | Frame | Menu | Workspace |
| --- | --- | --- | --- |
| Studio and signed-in SMP | `AdminLayout` | `NavigationMenu` accordion in `AdminSidebar` | `.admin-main` |
| Commerce and Academy | `Shell` plus `ApplicationThemeRoot` | `NavigationMenu` tree, placed by `NavigationHostProvider` | `.content` |
| Web entry after sign-in | `RuntimeScreen` with no shell | Inline menu when no host was present | Page content |
| Entity workspace route | `EntityWorkspaceScreen` | None | Dedicated form surface |
| SMP before sign-in | `SmpSignIn` | None | Sign-in form |

The Academic workspace looked about 700px wide on a wide desktop. The shared cause was the application rule at `max-width: 800px` that set `.content` to `min(1080px, calc(100% - 24px))`, together with content that could shrink inside a flex row. The instance chooser card `.workspace-frame` remains `min(720px, 100%)`. That card is the chooser, not the runtime workspace.

`ApiClient.send` builds `new URL(path, baseUrl + "/")`. An empty `VITE_EAOS_HOST_URL` is intentional so Vite can proxy `/api`, but an empty base becomes `"/"` and throws `Failed to construct 'URL': Invalid base URL`. That blocked Commerce and Academy runtime menus in EAOS-IMPLEMENTATION-021.

## Architecture after this task

`UniversalAdminShell` in `src/shared/frontend/ui/src/universal-admin-shell.tsx` is the one frame. It is exported from `@eaos/ui/runtime` and is not added to the main `@eaos/ui` barrel.

`UniversalAdminShell` composes `AdminTopbar`, `AdminSidebar`, `AdminWorkspace`, `AdminRightPanel`, and `AdminFooter` from `src/shared/frontend/ui/src/admin-shell.tsx`. Studio, signed-in SMP, Commerce, and Academy pass identity, breadcrumbs, navigation content, optional panel content, and footer metadata. They do not render a second top bar, sidebar frame, panel frame, or footer. `NavigationMenu` is unchanged and remains the only navigation renderer. Shell geometry lives in `src/shared/frontend/ui/src/universal-admin-shell.css`.

`resolveApplicationRuntime` accepts application code, display name, navigation, routes, permissions, entitlements, layout template, theme, and an optional right panel. Unknown templates become Classic Sidebar. A blank theme becomes `eaos-admin-default`. Empty navigation stays inside the shell. The panel is omitted unless the registration asks for it and the template shows it.

`resolveApiBaseUrl` uses a configured absolute URL when one is present, and the page origin when the configured host is empty.

## Application migration

| Application | Result |
| --- | --- |
| Studio | `AdminLayout` root is `UniversalAdminShell` with `data-application="studio"`. Accordion, theme attributes, drawer, and status bar stay. |
| SMP | The same `AdminLayout`. `VITE_EAOS_ENTRY=smp` sets the application code to `smp` and the name to EAOS SMP. The sign-in page is still outside the shell. |
| Commerce | Authenticated `Shell` mounts the universal shell with `data-application="commerce"`. Tree metadata still comes from `MenuEngine` through `NavigationHostProvider`. |
| Academy | Same shell, Academy product name. |
| Web entry runtime | After a workspace is open, `WebEntry` mounts the same shell and hosts the runtime menu in the sidebar. Sign-in and onboarding stay pre-shell screens. |
| Fixture | `PLATFORM_APPLICATIONS` entry `fixture` has one tree item and no shell component. The registration test renders `UniversalAdminShell` only. |

The entity workspace route still renders `EntityWorkspaceScreen` as the dedicated form surface. It is not a second admin shell.

## Browser measurements

No pixel-diff tool is available. Values are rendered DOM and computed style. Studio local preference was restored to Light, Classic Sidebar, collapsed sidebar, and a closed info panel. Publish layout was not clicked. The server AppConfiguration record was not changed.

Studio at `http://127.0.0.1:5173/`, one `[data-shell="eaos-universal-admin"]`, one `[data-renderer="eaos-navigation"]`:

| Viewport | Top bar | Footer | Sidebar | Main workspace |
| --- | ---: | ---: | --- | --- |
| 1919×910, collapsed | 48 × 1919 | 28 × 1919 | 76 | 1843, `max-width: none`, `min-width: 0`, overflow `auto`. Content 1828. |
| 1919×910, expanded | 48 | 28 | 264 | 1655. WORKSPACE `aria-expanded=true`, PLATFORM `false`. |
| 1919×910, info panel open | 48 | 28 | 264 | 1335. Panel 320. `.info-panel-body` overflow `auto` (scroll height 882, client 708). |
| 1372×906, collapsed | 48 × 1372 | 28 × 1372 | 76 at x=0 | 1296 |
| 768×1024, drawer closed | 48 × 768 | 28 | 264 at x=−277 | 768 |
| 768×1024, drawer open | 48 | 28 | 264 at x=0 | Main stays full width under the drawer. Close navigation returned. |
| 390×844, drawer closed | 48 × 390 | 28 | 264 at x=−277 | 390. No document scroll. |
| 390×844, drawer open | 48 | 28 | 264 at x=0. Overview right edge 252, inside the drawer. | 390 |

Dark appearance on the same shell: `data-appearance="dark"`, background `rgb(15, 23, 42)`, text `rgb(255, 255, 255)`. Light was restored afterward.

The same shell rendered all four templates from the browser preference cache: Classic Sidebar, Compact Sidebar (sidebar 76), Horizontal Navigation (navigation band 1440×168 under the 48px top bar, main full width), and Workspace Layout (sidebar 76, main 1364 on a 1440 viewport). Each view had one shell and one navigation renderer.

Commerce at `http://127.0.0.1:5174/applications/commerce/instances/dev-commerce-north`, viewport 1440×900: one shell, `data-application="commerce"`, Classic Sidebar, top bar 48, sidebar 264 overflow `auto`, main 1176, footer 28. The representative table was 1069 wide inside that workspace. `Invalid base URL` was absent. The runtime route `/app` reached the host and returned “This application instance has not been provisioned.” No runtime menu items were published, so the shared empty-navigation state was shown. At 390×844 the sidebar was off-canvas at x=−277 and the main region was 390.

Academy at `http://127.0.0.1:5175/applications/academy/instances/dev-academy-campus`, 1919×910: one shell, `data-application="academy"`, Classic Sidebar, top bar 48×1919, sidebar 264, main 1655, footer 28. `Invalid base URL` was absent. The theme service and the layout template service could not be reached, so the page kept Classic Sidebar and the empty-navigation state. The instance is recorded as not provisioned.

SMP at `http://127.0.0.1:5178/` is the sign-in page. It contains zero universal shells. A signed-in SMP browser session was not opened. The signed-in branch is the Studio `AdminLayout` measured above, with the SMP application code when `VITE_EAOS_ENTRY` is `smp`.

## Tests and builds

| Check | Result |
| --- | --- |
| `@eaos/application` Vitest | 17 files, 72 tests passed |
| `@eaos/druchi-studio` Vitest | 51 files, 372 tests passed |
| `@eaos/application` `tsc --noEmit` | Passed |
| `@eaos/druchi-studio` `tsc --noEmit` | Passed |
| `@eaos/application` production build | Passed. Chunk size warning above 500 kB. |
| `@eaos/druchi-studio` production build | Passed. Chunk size warning above 500 kB. |

Runtime tests cover page-origin URL resolution, Classic Sidebar and platform-theme defaults, the fixture shell, and the commerce, academy, smp, studio, and fixture registrations. Studio tests require one universal shell on `.admin-layout` plus the existing accordion and geometry checks.

## Shared region standardization

The first implementation mounted one frame and still let Studio and the application shell paint their own top bar, sidebar, and footer. That left two visual shells.

`UniversalAdminShell` now composes the shared regions itself: `AdminTopbar`, `AdminSidebar`, `AdminWorkspace`, `AdminRightPanel`, and `AdminFooter` in `src/shared/frontend/ui/src/admin-shell.tsx`. Applications pass identity, breadcrumbs, workspace label, profile, navigation content, optional panel content, and footer items. They do not supply region markup.

The canonical stylesheet is `src/shared/frontend/ui/src/universal-admin-shell.css`, imported by the shell. Application `styles.css` no longer defines a second top bar, sidebar, footer, or drawer.

At 1919×910, Studio and Commerce both measured top bar 48×1919, sidebar 264 when expanded, main 1655, content padding 12px, footer 28, search control 32×280, and icon buttons 32×32. With the info panel open, Commerce main was 1335 and the panel was 320. Sidebar background `rgb(15, 23, 42)` and footer background `rgb(241, 245, 249)` matched. At 390×844 the Commerce sidebar was off-canvas at x=−277 and the main region was 390.

## Viewport completion

The shell used `height: 100%`. Academy’s theme root did not give that percentage a definite height, so the shell and footer stopped at the content.

`universal-admin-shell.css` now sets the shell to `100vh` with `100dvh` overriding it, and sets `html`, `body`, and `#root` that contain the shell to `height: 100%` and `overflow: hidden`. The workspace, sidebar, and panel fill the space between the 48px top bar and the 28px footer. `.content` stays `height: auto`, so a short page does not stretch its cards.

Measured on 11 December 2026. Document scroll height matched the viewport. Content padding was 12px.

| Surface | Viewport | Shell | Top | Sidebar | Main | Footer |
| --- | --- | --- | --- | --- | --- | --- |
| Academy | 1919×910 | 0–910 | 48×1919 | 264×834, y 48–882 | 1655×834 | 28, y 882–910 |
| Academy | 1372×906 | 0–906 | 48×1372 | 264×830 | 1108×830 | 28, y 878–906 |
| Academy | 768×1024 | 0–1024 | 48×768 | drawer x −277, 264 wide | 768×948 | 28, y 996–1024 |
| Academy | 390×844 | 0–844 | 48×390 | drawer x −277 | 390×768 | 28, y 816–844 |
| Studio, collapsed | 1919×910 | 0–910 | 48×1919 | 76×834 | 1843×834, content height 976 | 28, y 882–910 |
| Studio, panel open | 1919×910 | same | 48 | 76 | 1523 | panel 320×834, y 48–882 |
| Commerce | 1919×910 | 0–910 | — | 264×834 | 1655×834 | 28, y 882–910 |

Academy content inside the main region was 1231px tall while the main client height was 834px, so the page kept its natural height and the main region scrolled. Studio content was 976px against a main client height of 834px.

`ApplicationRuntimeHost` is the registration composer. Studio, Commerce, Academy, and the signed-in web entry render it. The host renders `UniversalAdminShell`. A registration does not import the shell. The conformance test renders every entry in `PLATFORM_APPLICATIONS` through the host.

## Closure pass — 12 December 2026

This pass removed the remaining competing Studio shell rules and re-measured the shared shell. Status remains Implemented — Pending Owner Review. Not owner-accepted. No commit and no push. Branch `feature/EAOS-PRODUCT-001`, HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. The existing dirty working tree was preserved.

### Legacy CSS

Studio `src/clients/web/druchi-studio/src/styles.css` no longer contains `.sidebar`, `.topbar`, `.brand`, `.workspace-switch`, `.nav-label`, `.profile`, `.avatar`, `.breadcrumbs`, `.search-global`, `.main`, or unscoped `.content` shell rules. Page and business styles remain, including `.welcome-card`, `.page-heading`, `.stat-grid`, forms, dialogs, `.icon-btn`, and `.preview-*`. `admin-layout.css` no longer paints shell width, the top bar, the footer, the drawer, layout-template geometry, or dormant `data-vt-shell` shell colors. Navigation typography that those rules owned now lives in `universal-admin-shell.css`.

Application `styles.css` no longer defines `.app-nav` or a `data-vt-shell` top-bar color. `.app-shell.shell` still sets `height: 100dvh` and `overflow: hidden` so the host element can fill the viewport. `.runtime-shell` is the entity-workspace content grid inside `RuntimeScreen`. When the menu is hosted by the shell it becomes a single column (`is-menu-hosted`) and does not render a second sidebar. A search of client stylesheets found no `.sidebar{` or `.topbar{` rules. The only shell stylesheet that owns the top bar, sidebar, workspace frame, right panel, and footer is `src/shared/frontend/ui/src/universal-admin-shell.css`.

Studio `AdminTopBar.tsx`, `AdminSidebar.tsx`, and `AdminStatusBar.tsx` are comments only. No client component still implements those regions.

### Theme and template measurements

Studio at `http://127.0.0.1:5173/`, one shell, one navigation host, Overview current. Document scroll height matched the viewport. Footer sat on the viewport bottom. Browser preferences were restored afterward to light, classic sidebar, sidebar collapsed, info panel closed.

| Template | Appearance | Viewport | Sidebar | Main | Panel | Footer bottom |
| --- | --- | --- | --- | --- | --- | --- |
| Classic Sidebar, expanded | Light | 1919×910 | 264×834 | 1655×834, content 976 | closed | 910 |
| Compact Sidebar, collapsed | Light | 1919×910 | 76 | 1843 | `display: none` | 910 |
| Horizontal Navigation | Light | 1919×910 | band 1919×168, y 48 | 1919×666, y 216 | closed | 910 |
| Workspace Layout, collapsed | Light | 1919×910 | 76 | 1843 | `display: none` | 910 |
| Classic Sidebar, expanded, panel open | Dark | 1919×910 | 264, background `rgb(30, 41, 59)` | 1335 | 320×834, body overflow `auto` | 910 |
| Classic Sidebar, panel open | Dark | 1372×906 | 264 | 788 | 320 | 906 |
| Classic Sidebar, drawer closed | Dark | 768×1024 | x −277, 264 wide | 768×948 | — | 1024 |
| Classic Sidebar, drawer closed | Dark | 390×844 | x −277, 264 wide | 390×768, padding 12px | — | 844 |

Dark shell background was `rgb(15, 23, 42)` and shell text was `rgb(255, 255, 255)`. Light expanded classic used shell background `rgb(245, 247, 251)`. Opening the PLATFORM group closed WORKSPACE, so accordion single-open still holds. The compact and workspace templates hide the right panel in CSS even when the stored panel preference is open.

### Ancestor height chain

Commerce at `http://127.0.0.1:5174/applications/commerce/instances/dev-commerce-north`, 1919×910. `html`, `body`, `#root`, and the runtime host were each 1919×910 with `overflow: hidden`. The runtime host and `UniversalAdminShell` are the same element (`data-runtime-host="eaos-application-runtime"`, `data-application="commerce"`, `data-shell="eaos-universal-admin"`). Shell height 910, top bar 48, sidebar 264, main 1655, main client height 834, content height 1140, footer 28 ending at 910, document scroll height 910. One shell.

Academy at `http://127.0.0.1:5175/applications/academy/instances/dev-academy-campus`, same viewport: one shell, `data-application="academy"`, classic sidebar, top bar 48, sidebar 264, main 1655, content 1231 against main client 834, footer 28 at 910, document scroll height 910, body overflow hidden.

### SMP authentication

`EAOS_DEV_SMP_USERNAME`, `EAOS_DEV_SMP_PASSWORD`, and `EAOS_DEV_TENANT_PASSWORD` are unset in this process. No credentials were invented and no user record was changed. `http://127.0.0.1:5178/` is the sign-in page and contains zero admin shells and zero runtime hosts. The signed-in path remains `ApplicationRuntimeHost` with the `smp` registration. The fixture conformance test covers that registration, including search, notifications, sign-out, and the shared regions. A live sign-in and sign-out transition was not executed.

### Commerce and Academy navigation

`GET http://127.0.0.1:5000/api/v1/development/application-context` still reports `databaseIsolation: isolated-instance-database-not-provisioned` for `dev-commerce-north`, `dev-commerce-south`, and `dev-academy-campus`. Source is `development-fixture`. `businessFunctionalityImplemented` is false. No database was created or modified.

Both instance pages render the shared shell and the shared empty state: “No navigation is published for DruChi Commerce.” and “No navigation is published for DruChi Academy.” There is no second navigation renderer. The page shows the instance isolation string. Academy also shows “The application theme service could not be reached.” and “The layout template service could not be reached.” The published template control still displayed Classic Sidebar. Live tree metadata cannot be shown until an instance reaches provisioning state Completed. The tree contract (initially collapsed, one expanded node, filled right arrow, no arrow on a leaf) is covered by the fixture test “keeps tree navigation collapsed until a node is opened.”

### Fixture and architecture enforcement

`PLATFORM_APPLICATIONS` is commerce, academy, smp, studio, and fixture. The fixture supplies one Home item at `/fixture` and `panel: false`. It does not render a top bar, sidebar, navigation renderer, workspace frame, right panel, or footer. `ApplicationRuntimeHost` does. The test “gives every registration the same shell without an application shell implementation” renders each registration through that host and expects one shell, one sidebar host, one top bar, one main region, and one footer.

### Closure tests and builds

Recorded after the CSS cleanup. Lint in both packages is `tsc --noEmit`.

| Check | Result |
| --- | --- |
| `@eaos/application` Vitest | 17 files, 72 tests passed |
| `@eaos/druchi-studio` Vitest | 51 files, 372 tests passed |
| `@eaos/application` `tsc --noEmit` | Passed |
| `@eaos/druchi-studio` `tsc --noEmit` | Passed |
| `@eaos/application` production build | Passed in 712ms. Chunk size warning above 500 kB. |
| `@eaos/druchi-studio` production build | Passed in 2.41s. CSS 81.09 kB. Chunk size warning above 500 kB. |

These counts were recorded again after the stylesheet cleanup. They match the earlier table in this report. Application CSS is 42.10 kB. No product failure was introduced. Expected authoring-error log lines in the Studio suite are assertions, not failures.

## Layout template correction — 12 December 2026

Selecting a template updated a miniature preview and left `UniversalAdminShell` on the stored preference until Publish. Compact Sidebar did not force a 76px icon rail, so an expanded preference kept a 264px sidebar and clipped labels. Horizontal Navigation restyled the vertical sidebar into a 168px band, still showed brand and profile chrome, clipped children with `max-height: 168px` and `overflow-y: hidden`, and the 900px drawer rule moved that band off-canvas. Browser `localStorage` stored the draft as if it were the published template.

The same shell now applies `shellNavigationPlacement`: `sidebar`, `rail`, or `horizontal`. Compact Sidebar and Workspace Layout render a 76px rail with accessible names and tooltips. Horizontal Navigation hides the vertical chrome and places one `NavigationMenu` in a band under the 48px top bar. Below 900px that band stays on screen and scrolls horizontally. Compact and Workspace keep the right panel out of the flex row; when it is open it overlays so the template controls remain usable. A draft changes the live shell immediately. Publish is the only write to `admin.layout.template`. Revert restores the published value. A failed publish leaves the published value unchanged. Refresh drops an unpublished draft. Unknown, missing, Draft, and Deprecated values still resolve to Classic Sidebar.

Files: `layout-templates.ts`, `navigation.tsx`, `universal-admin-shell.tsx`, `universal-admin-shell.css`, `AdminLayout.tsx`, `AdminInfoPanel.tsx`, `admin-layout-context.tsx`, `admin-preferences.ts`, `use-application-layout.ts`, `Shell.tsx`, and the shell tests.

Browser, Studio at 1919×910, one shell, one navigation renderer. The stored template stayed `classic-sidebar` while the draft was on screen.

| Selection | Placement | Sidebar | Main |
| --- | --- | --- | --- |
| Classic Sidebar, collapsed | sidebar | 76 | — |
| Classic Sidebar, expanded, panel open | sidebar | 264 | 1335 (panel 320 in flow) |
| Compact Sidebar draft | rail | 76 | 1843, panel `position: absolute` |
| Horizontal Navigation draft | horizontal | band 1919×233, y 48, brand hidden | 1919, y 281 |
| Workspace Layout draft | rail | 76 | 1843 |

Horizontal Navigation at 768×1024 and 390×844 stayed `position: static` at x 0, full width, with `overflow-x: auto`. It was not the off-canvas drawer. Commerce at `dev-commerce-north` used the same shell: compact rail 76× main 1843, horizontal band with main starting at y 104, then Revert restored Classic Sidebar. Commerce still has no published menu, so the shared empty state remained.

Publish from the running Studio process returned “Layout publishing needs the SaaS Management API.” The draft stayed on screen and `localStorage` stayed `classic-sidebar`. No AppConfiguration record was written. The client path is covered by tests: a failed save keeps the previous published id, and a successful save updates that id and survives the next read. Instance isolation remains the existing commerce/academy scope test.

Studio preferences were restored to light, Classic Sidebar, sidebar collapsed, info panel closed.

After this correction: `@eaos/application` Vitest 17 files, 73 tests passed; `@eaos/druchi-studio` Vitest 51 files, 373 tests passed. Both `tsc --noEmit` checks passed. Both production builds passed (application in 1.05s, Studio in 983ms). The existing chunk-size warnings remain. Lint in both packages is the TypeScript check.

## Horizontal navigation overlay — 12 December 2026

Opening a Horizontal Navigation group used to grow the navigation band. Each accordion group was a column: the group button plus its expanded child list in normal document flow. The horizontal sidebar height was `auto`, so the open group increased the band and pushed `AdminWorkspace` down. The shell, workspace, and sidebar are `overflow: hidden`, and the horizontal scroller uses `overflow-x: auto`, which also clips the cross axis. There was no existing overlay or portal primitive in the shared UI.

The horizontal bar is now a fixed 48px row under the 48px top bar. `NavigationMenu` still owns the menu data. When its orientation is horizontal it renders the same groups through an overlay branch; vertical accordion and tree rendering are unchanged. An expanded submenu is portaled to `document.body` as `position: fixed` with z-index 80, placed from the trigger’s bounding rectangle, flipped or clamped at the viewport edge, and limited to 360px with internal scrolling. Nested items open beside their parent. The overlay copies the shell’s sidebar color variables so it follows the admin theme. Clicking a parent toggles it, clicking another parent switches, a leaf navigates and closes every level, and outside click, Escape, and route change close the menus. Arrow keys move within a level, ArrowRight opens a nested level, and ArrowLeft or Escape returns focus to the parent trigger.

Browser measurements, Studio draft of Horizontal Navigation, info panel closed. Before this correction the same viewport showed a 1919×233 band and the workspace at y 281.

| Viewport | Bar | Workspace before and after opening WORKSPACE, then PLATFORM | Overlay |
| --- | --- | --- | --- |
| 1919×910 | 48px, y 48, full width | main y 96, 1919×786, scrollTop 40, unchanged | fixed, z-index 80, on `document.body`, not inside the bar or workspace. WORKSPACE at x 12, y 92.5, 280×188. PLATFORM at x 143, y 92.5, 280×232 |
| 768×1024 | 48px, y 48, width 768 | main y 96, 768×900, unchanged | same portal, x 12, y 92.5, 280×188, inside the viewport |
| 390×844 | 48px, y 48, `position: static`, width 390 | main y 96, 390×720, unchanged | WORKSPACE x 12. PLATFORM would extend past the right edge, so it was clamped to x 102, right 382 |

Scrolling the bar by 48px at 1919×910 moved the PLATFORM trigger to x 95 and the overlay to x 95. The overlay is not a child of the horizontal scroller. When a trigger scrolls fully off screen, the overlay clamps to the 8px viewport margin instead of following it outside the window. Escape returned focus to PLATFORM and closed the menu. A click on the workspace closed it. Choosing App Configuration navigated to `/app-configuration` and closed it. Nested flyouts are not present in the Studio menu, which is groups of leaf items. The shell test opens Catalogue and then Stock, keeps three overlays, and records the same workspace rectangle and scroll position.

Classic Sidebar, Compact Sidebar, and Workspace Layout at 1919×910 stayed collapsed 76px rails or sidebars beside a main region of 1843×834 at y 48. None created an overlay. Revert restored Classic Sidebar. `localStorage` stayed the original light, collapsed, classic preference. No layout was published. The Studio process still has no `VITE_SAAS_MANAGEMENT_API_URL`, so live publishing was not run again.

`@eaos/application` Vitest 17 files, 74 tests passed. `@eaos/druchi-studio` Vitest 51 files, 373 tests passed on rerun; one earlier full run failed the existing theme-catalogue draft assertion under load, and that file passed in isolation. Both `tsc --noEmit` checks passed. Production builds passed: application CSS 46.04 kB and JS 534.05 kB in 828ms; Studio CSS 85.01 kB and JS 757.14 kB in 2.38s. The existing chunk-size warnings remain.

## Horizontal right panel position — 12 December 2026

Horizontal Navigation set `.admin-workspace` to `flex-direction: column` so the navigation bar could sit above the page. That same column also contained `AdminRightPanel`, so an open panel was laid out under `AdminWorkspace` instead of beside it.

The workspace for that template is now a grid. The first row is the 48px navigation bar across the full width. The second row is `AdminWorkspace` and `AdminRightPanel` side by side. A closed panel is `display: none`, so its grid column collapses and the workspace uses the full row. An open panel keeps the 320px reference width, the same top and height as the workspace, and its own scroll. Below 900px the existing absolute panel overlay remains; for Horizontal Navigation it starts under the navigation bar rather than covering it.

Browser measurements, Studio draft, panel open unless noted. The stored preference stayed classic and was restored with the panel closed.

| Viewport | Navigation bar | Workspace | Right panel |
| --- | --- | --- | --- |
| 1919×910, panel closed | 48px at y 48 | y 96, 1919×786 | hidden, column width 0 |
| 1919×910, panel open | 48px at y 48 | y 96, 1599×786 | y 96, x 1599, 320×786, no overlap; widths sum to 1919 |
| 768×1024 | 48px at y 48 | y 96, 768×900, full row | absolute overlay, y 96, x 448, 320×900 |
| 390×844 | 48px at y 48 | y 96, 390×720, full row | absolute overlay, y 96, x 70, 320×720 |

At 1919×910 the workspace scroll was 80 and the panel scroll was 45 at the same time. Opening and switching horizontal submenus left both rectangles and both scroll positions unchanged. The top bar stayed 48px and the footer stayed 28px.

Classic Sidebar at 1919×910, panel open, stayed a 76px collapsed sidebar, a static panel at x 1599 (320×834), and a workspace of 1523×834 at y 48. Compact Sidebar and Workspace Layout kept 76px rails and the existing absolute panel. Revert restored Classic Sidebar.

`@eaos/application` Vitest 17 files, 75 tests passed. `@eaos/druchi-studio` Vitest 51 files, 374 tests passed on rerun. One earlier full Studio run failed the existing theme-catalogue draft assertion under load. Both TypeScript checks passed. Production builds passed: application CSS 46.53 kB and JS 534.05 kB; Studio CSS 85.51 kB and JS 757.14 kB in 1.58s. The existing chunk-size warnings remain.

## Limitations

- Commerce and Academy development instances remain unprovisioned. The identity provisioner only targets instances whose provisioning state is Completed, and it requires `EAOS_DEV_SMP_USERNAME`, `EAOS_DEV_SMP_PASSWORD`, and `EAOS_DEV_TENANT_PASSWORD`. Those variables are not set. No database was created, reset, or overwritten. Live navigation metadata and a signed-in SMP browser session are blocked on that environment.
- Sign-in, onboarding, and the entity-workspace form route stay outside the admin shell.
- No pixel-diff comparison was run. Geometry was measured in the browser.
- The 800px list and card breakpoint is unchanged. Danger colors, typography scale, and AppConfiguration schema were not changed.
- The Studio process on port 5173 does not have `VITE_SAAS_MANAGEMENT_API_URL`, so the browser Publish action cannot reach AppConfiguration. The error is shown and the published value is left unchanged. A live publish-and-refresh against a running configuration API was not completed.
- Studio’s registered menu is one level of groups and leaf items, so a nested flyout was not measured in the browser. The shared shell test covers three overlay levels. If a horizontal trigger scrolls completely outside the bar, its overlay stays at the viewport margin rather than tracking the trigger off screen.
