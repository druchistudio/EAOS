# EAOS Interface Zoom Correction — Final Implementation Report

**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-18  
**Authorization:** Owner-approved UI correction for shell zoom geometry, UserSetting auto-persistence, and Reset button styling. No commit, push, merge, deploy, or production migration performed.

---

## 1. Root cause of footer gap / clipping

CSS `zoom` scales the used box. The shell previously used `height: 100dvh` (and related full-viewport rules) **before** zoom was applied. That produced:

| Zoom | Failure mode |
|------|----------------|
| &lt; 100% (e.g. 90%) | Visual footprint shorter than the viewport → gap below the footer |
| &gt; 100% (e.g. 120%) | Visual footprint taller than the viewport → footer clipped / unreachable |

`getBoundingClientRect()` in this Chromium build reports **pre-zoom** layout sizes; visual footprint is `layoutSize × zoom`. The correct model is to size the layout box by the inverse of zoom so the visual footprint equals the viewport.

---

## 2. Shell geometry changes

In `universal-admin-shell.css`, the shared shell now uses a single compensated sizing model:

- `width` / `max-width: calc(100vw / var(--eaos-interface-zoom, 1))` (viewport units — `%` of a flex parent left a side gap above 100%)
- `height` / `min-height` / `max-height: calc(100dvh / var(--eaos-interface-zoom, 1))`
- `overflow: hidden` on the shell; independent region scrolling preserved

Canonical base geometry is unchanged (264 / 76 / 48 / 28 / 320). No per-zoom margins, offsets, or hardcoded heights.

`UniversalAdminShell` continues to set `--eaos-interface-zoom` and CSS `zoom` from the normalized Interface Zoom percent.

### Live CDP matrix (Commerce, viewport 991×635)

All required zoom levels measured with compensated `100vw` / `100dvh` sizing:

| Zoom | Visual W×H | Gap bottom | Gap right | Footer hit | ok |
|------|------------|------------|-----------|------------|-----|
| 50–200% (all nine levels) | 991×635 | 0 | 0 | statusbar | true |

Screenshots captured at 90% and 120%. Academy uses the same shared shell CSS.

---

## 3. Persistence root cause

Three issues stacked:

1. **Optimistic panel vs provider sync race** — `ApplicationPanelChrome` mirrored `UserSettingsProvider` → local favourites whenever `document.panel` changed. During the 350 ms slider debounce, that effect overwrote the optimistic zoom with the still-stale provider value.
2. **Anonymous / missing identity** — persistence was disabled when scope `userId` was `"anonymous"`. Development now uses `settingsUserId()` → session subject or `dev-operator` so UserSetting calls stay enabled in local development.
3. **Live fixture limitation** — Commerce/Academy fixture instances report `isolated-instance-database-not-provisioned`. Live PUT to  
   `/api/v1/platform/runtime/instances/dev-commerce-north/user-settings/appearance/interface.zoom`  
   returns **404**. The client correctly rolls back the optimistic value and surfaces the error (failed saves are not silently retained).

Observed live request (payload correct, server unavailable for fixture):

```http
PUT .../user-settings/appearance/interface.zoom?applicationCode=commerce
{"settingValue":90,"schemaVersion":1}
→ 404
```

---

## 4. UserSetting persistence verification

| Check | Result |
|-------|--------|
| Right Panel → `queueAppearance` → `setSetting` → PUT path | Confirmed (correct category/key/body) |
| Debounced slider final value | Confirmed (350 ms; final value in PUT body) |
| Optimistic apply + saving/error notices | Confirmed |
| Failed PUT rollback / reconciliation | Confirmed (zoom reverted after 404) |
| Sync-effect race during debounce | **Fixed** (no longer depends on `document.panel`) |
| Refresh / logout-login against fixture DB | **Blocked** — instance DB not provisioned |
| SQL row in `[platform].[UserSetting]` for fixture | **Not available** on unprovisioned instances |
| Host integration (`UserSettingTests`) | Covered with provisioned test databases (see §7) |

No new tables, APIs, services, or preference stores were introduced.

---

## 5. Files changed (this correction)

| File | Change |
|------|--------|
| `src/shared/frontend/ui/src/universal-admin-shell.css` | Inverse zoom layout sizing; `.info-setting-action` centering |
| `src/shared/frontend/ui/src/universal-admin-shell.tsx` | Zoom CSS variable / attribute application |
| `src/shared/frontend/ui/src/button.tsx` | Shared `info` variant tokens |
| `src/shared/frontend/ui/src/user-settings/*` | Provider optimistic update + rollback |
| `src/clients/web/application/src/favourites/ApplicationPanelChrome.tsx` | Debounced persist; sync-effect race fix; provider wiring |
| `src/clients/web/application/src/favourites/ApplicationFavouritesPanel.tsx` | Centered shared `Button variant="info"` Reset |
| `src/clients/web/application/src/shell/application-identity.ts` | `settingsUserId()` for non-anonymous dev scope |
| `src/clients/web/application/src/shell/Shell.tsx` / `WebEntry.tsx` / `RuntimeScreen.tsx` / `EntityWorkspaceScreen.tsx` | Scope via `settingsUserId()` |
| `src/clients/web/application/src/shell/application-shell.test.tsx` | Zoom / Reset / persistence mocks |
| `src/clients/web/application/src/favourites/user-settings.test.ts` | Geometry CSS + contract coverage |
| `tests/server/EAOS.Host.Tests/UserSettingTests.cs` | Backend UserSetting coverage |

---

## 6. Reset button styling changes

- Replaced flat text control with shared `Button` (`variant="info"`, `size="sm"`).
- Label remains `Reset to 100%`.
- Parent `.info-setting-action` uses `display: flex; justify-content: center`.
- Live computed style: info blue background `rgb(77, 83, 204)`, white foreground, `min-height: 32px`, centered under the slider (`data-variant="info"`).
- Click runs the same `save({ interfaceZoom: 100 })` path (immediate UI + debounced persist + saving/error feedback).

---

## 7. Backend test results

`UserSettingTests` (Host), alternate `BaseOutputPath` to avoid Host DLL file lock:

- **8 passed** (prior verification this session; re-run initiated for confirmation).

Coverage includes zoom validation, defaults, unauthenticated access, and application-instance isolation on provisioned test databases.

---

## 8. Frontend test results

```
vitest run src/favourites/user-settings.test.ts src/shell/application-shell.test.tsx
Test Files  2 passed (2)
Tests       22 passed (22)
```

Includes Interface Zoom apply/reset, typography independence, Settings panel structure, and no page-level Admin Experience form.

---

## 9. TypeScript / build results

- `npx tsc --noEmit` in `src/clients/web/application` — **exit 0**

---

## 10. Browser verification

**Commerce** (`dev-commerce-north`) — live Chromium via Cursor browser:

- Geometry matrix at all required zoom levels: footer visible, gap 0, no document overflow (see §2).
- 90%: no footer gap (screenshot).
- 100%: original full-height appearance.
- 120% / 200%: footer remains in viewport (hit-test + visual height = viewport).
- Reset control: shared info Button, centered.
- Persistence PUT issued with correct payload; **404** due to unprovisioned fixture (see §3–4).

**Academy:** same shared `UniversalAdminShell` + UserSettings path; fixture similarly unprovisioned. Geometry fix is shared CSS — not application-specific.

---

## 11. Database persistence evidence

| Environment | Evidence |
|-------------|----------|
| Host `UserSettingTests` | Writes through real UserSetting APIs into provisioned instance DBs |
| Live Commerce/Academy fixtures | **No DB row** — instances report `isolated-instance-database-not-provisioned`; GET/PUT return 404 |

Do not treat client optimistic state or local favourites cache as proof of `[platform].[UserSetting]` persistence for these fixtures.

---

## 12. Remaining limitations

1. Live end-to-end refresh/logout persistence against Commerce/Academy fixtures requires provisioned instance databases.
2. Host test DLL may be file-locked by a running Host process; tests use an alternate output path when needed.
3. At very high zoom (e.g. 175–200%), Right Panel content is large; independent panel scrolling remains required to reach Reset (expected, not a shell-height defect).
4. Stale `eaos.user-settings.cache.v1` entries keyed as `anonymous|…` may exist from earlier sessions; current scopes use `settingsUserId()`.

---

## Final status

**Implemented — Pending Owner Review**
