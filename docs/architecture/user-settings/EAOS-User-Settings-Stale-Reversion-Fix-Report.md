# EAOS User Settings — Stale Value Reversion Fix

**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-18  
**Priority:** Critical  
**Authorization:** Owner-approved. No commit, push, merge, deploy, or production migration performed.

---

## 1. Exact root cause

Three defects in `UserSettingsProvider` (and its panel sync) combined to produce flicker and failed persistence UX:

1. **Hydration / `refresh()` overwrote dirty optimistic values**  
   `getAll()` completion called `setSettings(serverSettings)` unconditionally. A user edit to Typography `0.9` could be replaced by the in-flight hydration payload still carrying `1.0`. The same class of bug applied after a successful PUT cleared “pending” while a slower `getAll` still finished with the pre-edit snapshot.

2. **No per-setting generation / request ordering**  
   `setSetting` closed over stale `settings`, applied every PUT response with `upsertLocal(saved)`, and on failure rolled UI back to a stale `existing`. Older responses could overwrite newer local edits. Concurrent PUTs for the same key were not serialized.

3. **Dual source of truth + silent rollback in the Right Panel chrome**  
   UI read from the favourites `document.panel` while the provider was updated separately. Failed persists called `updatePanel(scope, before)`, forcing the control back to the pre-edit value and causing visible flicker—especially on unprovisioned fixtures returning 404.

A secondary contributor: the HTTP client was created in `useEffect`, so the first `setSetting` could run with `clientRef === null`, clear pending, and leave the next hydration free to reapply `1.0`.

---

## 2. Files modified

| File | Role |
|------|------|
| `src/shared/frontend/ui/src/user-settings/provider.tsx` | Central lifecycle: dirty/saving/error, generations, serialized writes, safe hydration merge, debounce option |
| `src/shared/frontend/ui/src/user-settings/store.ts` | Coerce numeric typography values from JSON |
| `src/shared/frontend/ui/src/user-settings/index.ts` | Export new types |
| `src/shared/frontend/ui/src/runtime.ts` | Re-export new types |
| `src/clients/web/application/src/favourites/ApplicationPanelChrome.tsx` | Provider as live source; dirty-aware sync; provider-owned debounce; no silent panel rollback |
| `src/clients/web/application/src/favourites/user-settings-provider.lifecycle.test.tsx` | **Added** — hydration, race, debounce, refresh, error tests |

No new tables, APIs, providers, or preference stores.

---

## 3. Provider lifecycle correction

Conceptual per-setting states: `clean` → `dirty` → `saving` → (`saved`/`clean` | `error`).

On `setSetting`:

1. Bump per-key epoch + generation.
2. Mark dirty and upsert optimistic value immediately (UI + scoped cache).
3. Optionally debounce the PUT (`persistDelayMs`).
4. Persist through a **per-key serial chain** that always writes the tip value.
5. Ignore superseded responses for UI application; carry forward `rowVersion` when a newer edit is waiting.
6. On failure of the **latest** generation: keep the attempted value, set `error` status, surface `error` — do **not** silently restore baseline.

Exposed helpers: `isDirty()`, `getMutationStatus()`.

---

## 4. Request ordering / concurrency solution

- **Per-setting generation numbers** — older completions never overwrite newer local state.
- **Serialized write chain per setting key** — prevents lost updates when overlapping PUTs would otherwise commit out of order.
- **Debounced persist** (`persistDelayMs`) — sliders update UI immediately; only the final value is sent after the delay; superseded debounce timers resolve without hanging.

---

## 5. Hydration and cache reconciliation

- `refresh()` / initial `getAll()` merge via `mergeSettings`, which **skips**:
  - keys with pending mutations, and
  - keys whose epoch changed after the hydration request started (covers “PUT succeeded, then late getAll returns 1.0”).
- Cache broadcast listener ignores self-writes (`writingRef`) and uses the same merge rules.
- Scope change clears pending maps and reloads that scope only.

---

## 6. API persistence results

| Check | Result |
|-------|--------|
| Correct endpoint `…/appearance/typography` | Confirmed (live PUT) |
| Payload `{"settingValue":0.9,"schemaVersion":1}` | Confirmed |
| Host `UserSettingTests` | **8 passed** |
| Live Commerce fixture PUT | **404** — `isolated-instance-database-not-provisioned` |

---

## 7. SQL database verification

**Not available** on the running Commerce/Academy fixture instances (unprovisioned). Persistence correctness is covered by Host `UserSettingTests` against provisioned test databases. Live SQL row verification requires provisioned instance DBs.

---

## 8. Typography test results

Lifecycle suite:

- Edit during hydration keeps `0.9` (does not snap back to `1.0`).
- Rapid `1.0 → 0.9 → 0.8 → 1.1` ends at `1.1`.
- In-flight older PUT completing after newer edits leaves UI at `1.1`.
- Debounced slider sends only final `1.1`.
- Failed PUT retains `0.9` with `error` status.

---

## 9. Interface Zoom test results

- Overlapping `100 → 90 → 125 → 150` keeps UI at `150`; final PUT is `150`.
- Existing shell geometry / Reset-to-100% behavior preserved (application-shell tests passed).

---

## 10. Race-condition test results

`user-settings-provider.lifecycle.test.tsx`: **7 passed**.

---

## 11. Browser flicker verification

Commerce (`dev-commerce-north`), live Chromium:

- Typography changed `1 → 0.9`.
- Sampled every 100 ms for 800 ms: marker and slider remained `0.9` (no reversion to `1`).
- PUT issued with `settingValue: 0.9` (404 from unprovisioned instance).
- Error path no longer forces the control back to `1.0`.

Academy shares the same provider; fixture similarly unprovisioned.

---

## 12. TypeScript / build results

- `npx tsc --noEmit` (application) — **exit 0**

---

## 13. Regression test results

| Suite | Result |
|-------|--------|
| `user-settings-provider.lifecycle.test.tsx` | 7 passed |
| `user-settings.test.ts` | 6 passed |
| `application-shell.test.tsx` | 16 passed |
| `UserSettingTests` (Host) | 8 passed |

---

## 14. Remaining limitations

1. Live refresh / logout-login / SQL proof against Commerce/Academy still requires **provisioned** instance databases.
2. On persistence failure the UI keeps the attempted value with an error (no silent revert). A later successful edit or explicit refresh (when not dirty) reconciles with the server.
3. Running Host process may lock the default test output path; tests use an alternate `BaseOutputPath` when needed.

---

## Final status

**Implemented — Pending Owner Review**
