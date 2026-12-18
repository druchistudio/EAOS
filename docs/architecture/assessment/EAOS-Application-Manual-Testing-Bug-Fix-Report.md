# EAOS — Application Manual Testing Bug Fix Report

**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-18  
**Priority:** Critical  
**Authorization:** Owner-directed investigation and fix. No commit, push, merge, or deploy performed.

---

## 1. Executive summary

Seven manual-testing defects in authentication, Shared DataTable search, and Lookup/Dropdown were traced to concrete integration bugs—not architecture gaps. Fixes stay inside existing Login Kit, runtime API client, Shared DataTable, Form View, and List View Engine contracts. Shared DruChi Elements `Input` and `Select` remain the search/dropdown controls. No new Input, SearchInput, DataTable, Login Kit, or authentication system was introduced.

---

## 2. Reported bugs

| # | Area | Symptom |
|---|---|---|
| 1 | Authentication | Sign Out does not return to Home/Login |
| 2 | Authentication | Expired session has no OK/Cancel popup or return navigation |
| 3 | Shared DataTable | Search input deletes typed characters |
| 4 | Lookup Choose | Newly created products missing from Choose List View |
| 5 | Lookup | Newly created items missing from Lookup/Dropdown results |
| 6 | Dropdown | Typing/filtering unavailable |
| 7 | Lookup Choose | Choose always shows `Sign in is required` |

---

## 3. Confirmed root causes

### Bug 1 — Sign Out navigation

`signOutApplication` cleared tokens and called `navigate("/")`, but `WebEntry` kept `authenticated` / `workspace` in React state. On an instance host the login surface is gated by `!workspace`; with workspace still set, the signed-in shell remained mounted. When already on `/`, history push was also a no-op.

### Bug 2 — Session expiry popup and return

No HTTP interceptor or single-flight session-expiry UI existed. Runtime 401s became inline `RuntimeApiError`s. Refresh tokens were stored and never used. There was no return-path capture or safe redirect after re-login.

### Bug 3 — DataTable search deleting characters

Shared DataTable already used DruChi Elements `Input`. Characters disappeared when a controlled `globalFilter` was frozen (notably Choose pick list: `search=""` + `onSearch={() => undefined}`). React restored the unchanged prop after each keystroke. Unrelated card lists also used a raw `<input>` for search.

### Bugs 4 and 5 — New items missing

Choose list stored a one-shot `rows` snapshot. Create-from-Choose did not refresh that snapshot. `ensureLookup(createdEntityId, …)` walked the **created** entity’s own first lookup field (for products: category), so product options never refreshed.

### Bug 6 — Searchable dropdown

Lookup UI was a native `<select>` with no filter input. Field `searchable` was unused for lookups. Choose list search was wired to a no-op.

### Bug 7 — Choose `Sign in is required`

`requestIdentity()` picked the **first** `sessionStorage` key matching `eaos.identity.access:*`, not the current host key from `readIdentityAccess()`. A stale other-host bearer suppressed the development identity header and failed server `Resolve` / `Normalize` with `Sign in is required.` Lookup failures were swallowed; Choose surfaced the 401.

---

## 4. Shared causes

| Cluster | Bugs | Shared mechanism |
|---|---|---|
| Auth identity attachment | 7 (and latent 2) | Wrong sessionStorage key selection for bearer |
| Auth surface state | 1, 2 | `WebEntry` authenticated/workspace lifecycle |
| Stale lookup/list snapshots | 4, 5 | Missing refresh after create; wrong `ensureLookup` target |
| Controlled search wiring | 3, 6 | Frozen `globalFilter` / no lookup filter Input |

---

## 5. Exact changes implemented

### Authentication

- `WebEntry` clears `workspace`, `authenticated`, `restricted`, and shell menu on Sign Out before navigating home.
- Added `sessionExpiry.ts`: single-flight notify/dismiss, safe return-path store/validate/take.
- `runtimeRequest` retries once via existing `POST /identity/refresh`, then opens one session-expired dialog.
- Dialog OK captures return path, clears identity session, resets entry state, navigates to `/`.
- Dialog Cancel dismisses only (no redirect, no retry).
- After login, `takeReturnPath()` restores a validated internal route (path + query + hash).
- Browser/memory history preserve search/hash on push.
- Studio management 401 redirect is single-flight.

### Identity headers (Bug 7)

- `api.ts` `requestIdentity()` uses host-scoped `readIdentityAccess()` only.
- `ApplicationPanelChrome` headers use the same host-scoped reader.

### DataTable search (Bug 3)

- Controlled `globalFilter` keeps a local draft; prop syncs only on external prop changes.
- Card list search uses shared `Input` instead of raw HTML input.
- Choose pick list owns search state and filters rows via `applyListQuery`.

### Lookup / Choose (Bugs 4–6)

- `LookupField`: shared `Input` (type search) + shared `Select`, case-insensitive filter, selected option retained.
- Pick popup updates rows after create (optimistic upsert + re-query).
- `ensureLookup` refreshes every parent field whose `lookupEntityId` matches the saved entity.
- Runtime `save` / `command` refresh lookup options and bump list `reloadKey`.

---

## 6. Files modified and justification

| File | Why |
|---|---|
| `src/clients/web/application/src/entry/WebEntry.tsx` | Sign-out state reset; session-expired dialog; return after login |
| `src/clients/web/application/src/entry/sessionExpiry.ts` | New single-flight expiry + safe return path helpers |
| `src/clients/web/application/src/entry/discoveryApi.ts` | `readIdentityRefresh`, `refreshIdentitySession` |
| `src/clients/web/application/src/engines/api.ts` | Host-scoped bearer; refresh retry; expiry notify |
| `src/clients/web/application/src/router/history.ts` | Preserve query/hash on navigate |
| `src/clients/web/application/src/favourites/ApplicationPanelChrome.tsx` | Host-scoped identity headers |
| `src/clients/web/application/src/engines/FormView.tsx` | Pick search; lookup filter; create refresh |
| `src/clients/web/application/src/runtime/RuntimeScreen.tsx` | Correct `ensureLookup`; refresh on save |
| `src/clients/web/application/src/engines/MenuList.tsx` | Card search uses shared `Input` |
| `src/shared/frontend/ui/src/data-table.tsx` | Controlled search draft |
| `src/clients/web/druchi-studio/src/management/ManagementConsole.tsx` | Single-flight SMP 401 redirect |
| Tests listed in §15 | Regression coverage |

---

## 7. Authentication flow before / after

**Before Sign Out:** clear tokens → `navigate("/")` → `WebEntry` still has `workspace` → shell stays.

**After Sign Out:** clear tokens → clear `workspace`/`authenticated` → `navigate("/")` → LoginKit on instance host.

**Before expiry:** 401 → inline error; refresh unused; no dialog; no return path.

**After expiry:** 401 → try refresh once → on failure one dialog → OK saves return path and login → success restores validated route.

---

## 8. Session expiry and return navigation

- Message: “Your session has expired. Please sign in again to continue.”
- Actions: OK / Cancel
- Concurrent 401s share one dialog (`notifySessionExpired` no-ops when open)
- Return path rejects `//…`, `https://…`, backslashes, and control characters
- Tokens are not placed in query strings
- Tenant/SMP boundaries unchanged (host-scoped keys; SMP still uses `eaos.smp.*`)

---

## 9. DataTable search diagnosis and correction

Diagnosis: controlled `globalFilter=""` with no parent echo restored empty value after each keystroke. Shared `Input` contract was correct.

Correction:

1. DataTable controlled draft (survives frozen parents and loading rerenders).
2. FormView pick list maintains and applies search.
3. Card toolbar uses shared `Input`.

Confirmation: toolbar search still renders `@eaos/ui` `Input` (no raw search input in DataTable; card path now also uses `Input`).

---

## 10. Lookup/Choose authentication and navigation

Choose remains an in-form pick popup (not a separate Entity Workspace route). It calls `services.query` → `loadRecords` through the same authenticated `runtimeRequest` path. Host-scoped bearer (or development header when no host token) is attached. Failures still surface on the form; they are no longer caused by a wrong-host token.

---

## 11. Lookup refresh and cache behavior

Lookups remain React state keyed by lookup entity id. After create/save:

- Options for that entity id are reloaded via existing `loadLookups`.
- Choose rows are upserted and re-queried.
- List view reload key increments after save/command.

No new global cache layer.

---

## 12. Dropdown search and shared reuse

- Typing: DruChi Elements `Input` (`type="search"`).
- Selection: DruChi Elements `Select`.
- Filtering: case-insensitive label/id match; clear restores full option set; selected value retained if filtered out of the visible list.
- No new Combobox/SearchInput component; no raw HTML search input for lookup/DataTable/card search.

---

## 13. Regression tests added

| File | Coverage |
|---|---|
| `src/clients/web/application/src/entry/session-expiry.test.ts` | Single-flight dialog; auth codes; safe/unsafe return paths |
| `src/clients/web/application/src/entry/sign-out-navigation.test.tsx` | Sign out clears session and navigates `/` |
| `src/clients/web/application/src/engines/api-identity.test.ts` | Host-scoped bearer; development fallback; concurrent 401 → one notify |
| `src/clients/web/application/src/engines/engines.test.tsx` | Lookup Input filter; Choose list search; ensureLookup after create |
| `src/clients/web/druchi-studio/src/elements/data-table.test.tsx` | Frozen controlled filter keeps characters; external clear syncs |

---

## 14. Test results

| Suite | Result |
|---|---|
| `application` session-expiry / api-identity / sign-out / engines | 18 passed |
| `application` list-view + application-shell | passed (existing suite) |
| `druchi-studio` data-table.test.tsx | 23 passed |

---

## 15. TypeScript / build results

| Package | Command | Result |
|---|---|---|
| `@eaos/application` | `npm run typecheck` | passed |
| `@eaos/druchi-studio` | `npm run typecheck` | passed |

Full production Vite builds were not run in this pass.

---

## 16. Cross-application impact

| Consumer | Impact |
|---|---|
| DruChi Commerce / Academy (`WebEntry` + runtime) | All seven fixes |
| Shared `@eaos/ui` DataTable | Controlled search draft for every consumer |
| DruChi Studio Elements demos/tests | DataTable regression coverage |
| Studio SMP management | Single-flight 401 redirect only |
| Entity Workspace package | Unchanged contracts; FormView/Runtime remain the lookup hosts |

---

## 17. Tenant and identity-boundary security verification

- Host-scoped `eaos.identity.access:<host>` only; no cross-host bearer reuse.
- Development header used only when no host access token is present.
- Return paths validated as internal application paths only.
- Refresh uses existing identity refresh endpoint and stored refresh token.
- No credentials in query strings.
- SMP tokens (`eaos.smp.*`) remain separate from tenant identity keys.
- Authorization/permission checks were not disabled.

---

## 18. Architecture-preservation confirmation

Preserved:

- EAOS Core / plugin boundaries
- Shared Login Kit
- Identity and Authorization model
- Entity Workspace, List View Engine, Shared DataTable
- Lookup/Dropdown metadata contracts
- Public APIs of DruChi Elements `Input` / `Select` (no contract changes)

Not introduced:

- New Input/SearchInput/DataTable/auth system
- Raw HTML search inputs for DataTable / card / lookup search
- Bypass of authentication for Choose

---

## 19. Remaining issues and limitations

1. **Manual verification still required** on a live instance host for Sign Out, expiry OK/Cancel, Choose, and create-then-reopen lookup.
2. **Non-lookup form fields** still use native inputs/textarea where they already did; only lookup/select/search paths were switched to shared Elements where required by this defect set.
3. **Choose list** still loads the first 100 records per query (existing runtime page-size ceiling); search filters that page client-side in the pick popup.
4. **Studio non-SMP** entry still omits `onSignOut` (pre-existing); SMP gate login remains in-place rather than a separate URL.
5. **Date fields** continue to use native `type="date"` because shared `Input` does not expose a date type (DatePicker remains available elsewhere).

---

## 20. Summary table

| Bug | Root cause | Fix implemented | Regression test | Status |
|---|---|---|---|---|
| Sign Out navigation | `WebEntry` kept workspace after token clear | Clear auth surface then navigate `/` | `sign-out-navigation.test.tsx` | Fixed (pending owner review) |
| Expired session popup and return | No expiry UI / return path / refresh use | Single-flight dialog + refresh retry + safe return | `session-expiry.test.ts`, `api-identity.test.ts` | Fixed (pending owner review) |
| Shared DataTable search deleting characters | Frozen controlled `globalFilter` restored empty value | Controlled draft in DataTable; pick search wired; card uses `Input` | `data-table.test.tsx` | Fixed (pending owner review) |
| New products missing from Choose List View | Frozen pick `rows`; no refresh after create | Upsert + re-query pick rows | `engines.test.tsx` | Fixed (pending owner review) |
| New items missing from Lookup | `ensureLookup` refreshed wrong catalogue | Refresh by lookup entity id; save triggers refresh | `engines.test.tsx` | Fixed (pending owner review) |
| Searchable dropdown | Native select with no filter Input | Shared `Input` + `Select` filter | `engines.test.tsx` | Fixed (pending owner review) |
| Choose authentication error | Wrong-host bearer from first matching key | Host-scoped `readIdentityAccess()` | `api-identity.test.ts` | Fixed (pending owner review) |

---

## 21. Delivery checklist

- Modified files: see §6
- Test results: see §14
- Build/typecheck: application + studio typecheck passed
- Security verification: see §17
- Architecture preservation: see §18
- Shared DruChi Elements `Input` reuse: confirmed for DataTable toolbar, card search, and lookup filter
- Report path: `docs/architecture/assessment/EAOS-Application-Manual-Testing-Bug-Fix-Report.md`
- Outstanding manual verification: live Sign Out, session expiry OK/Cancel + return, Choose, create→lookup visibility
- **No commit / push / merge / deploy** performed
