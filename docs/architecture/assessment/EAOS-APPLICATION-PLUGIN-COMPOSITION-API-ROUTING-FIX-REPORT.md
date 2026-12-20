# EAOS Application Plugin Composition API Routing Fix Report

**Task:** EAOS — Application Plugin Composition API 404 investigation and fix  
**Date:** 19 December 2026  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae`  
**Rule observed:** No commit, push, merge, deploy, GST source change, owner SQL mutation, migration, or termination of the existing owner `EAOS.Host` / `EAOS.SaaSManagement.Host` processes.

---

## 1. Exact failing request

Studio Application Plugin Composition fails on this request:

| Item | Value |
|---|---|
| Method | `GET` |
| URL | `http://localhost:5000/api/v1/platform/authoring/applications/{applicationId}/available-plugins` |
| Observed application ids | `druchi-commerce`, `druchi-academy` |
| Status | `404` |
| Body | empty |
| Content-Type | none |
| CORS | `Access-Control-Allow-Origin: http://127.0.0.1:5173` was present, so the browser reached EAOS.Host |

The same empty `404` was reproduced:

1. Directly against the owner Host on port 5000.
2. From the running Studio origin `http://127.0.0.1:5173` with `fetch('http://localhost:5000/...')`.

Studio then rendered:

- `NOT_FOUND — EAOS.Host has no matching authoring resource.`
- `Plugin composition catalogue could not be loaded.`

The generic 404 classifier previously hid the empty response. `classifyAuthoringFailure` now reports that EAOS.Host returned HTTP 404 without an authoring problem document when the body is empty. A Host `APPLICATION_NOT_FOUND` problem document still surfaces the server code and detail.

---

## 2. Root cause

The frontend and the current Host source already agree on the route. The process Studio actually calls does not.

Studio Application Add Plugin loads:

```
GET /api/v1/platform/authoring/applications/{draft.applicationId}/available-plugins
```

Current source registers that route in `PlatformAuthoringEndpoints.MapPlatformAuthoring`, and `Program.cs` calls `app.MapPlatformAuthoring(...)` on the EAOS.Host startup path.

The running owner process does not contain that route:

| Evidence | Value |
|---|---|
| Owner process | `EAOS.Host` PID 12492, started 19 December 2026 15:37:58 |
| Executable | `src/server/EAOS.Host/bin/Debug/net10.0/EAOS.Host.exe` |
| Loaded `EAOS.Host.dll` timestamp | 19 December 2026 15:04:13 |
| `available-plugins` UTF-16 string in that DLL | absent |
| Corrected source `PlatformAuthoringEndpoints.cs` timestamp | 19 December 2026 16:24:56 |
| Isolated corrected `EAOS.Host.dll` | contains `available-plugins` |

The owner Host still serves the older authoring routes, which is why Application list, open, and composition succeed while Add Plugin fails:

| Request on owner Host `:5000` | Result |
|---|---|
| `GET /api/v1/platform/authoring/applications` | 200 |
| `GET /api/v1/platform/authoring/applications/druchi-commerce` | 200 |
| `GET /api/v1/platform/authoring/applications/druchi-commerce/composition` | 200, `items: []` |
| `GET /api/v1/platform/authoring/applications/druchi-academy` | 200 |
| `GET /api/v1/platform/authoring/applications/druchi-academy/composition` | 200, `items: []` |
| `GET /api/v1/platform/authoring/plugins` | 200, `items: []` |
| `GET /api/v1/platform/authoring/applications/druchi-commerce/available-plugins` | **404 empty** |
| `GET /api/v1/platform/authoring/applications/druchi-academy/available-plugins` | **404 empty** |

ASP.NET Core returns an empty 404 when no endpoint matches `/applications/{applicationId}/available-plugins`. The older `{applicationId}` template matches only one extra segment, so it does not handle the new path.

This is a stale-binary failure. It is not a Studio-to-SaaSManagement routing mistake, and it is not an application-id mismatch. Frontend ids are `druchi-commerce` and `druchi-academy`, which match the saved drafts.

The owner process was not terminated. Default rebuild of `EAOS.Host` remains blocked while PID 12492 holds the Debug output.

---

## 3. Frontend base URL and proxy findings

Studio does not proxy `/api` through Vite.

| Setting | Finding |
|---|---|
| `src/clients/web/druchi-studio/vite.config.ts` | `server.port` 5173, no `server.proxy` |
| `.env.development` | `VITE_EAOS_ENTRY=studio`; `VITE_EAOS_HOST_URL` unset |
| `.env.local` | `VITE_SAAS_MANAGEMENT_API_URL=http://localhost:5088` only |
| `.env.smp` | `VITE_EAOS_ENTRY=smp` |
| `studioHostConfig()` | `VITE_EAOS_HOST_URL`, otherwise EAOS.Host launchSettings `applicationUrl` |
| EAOS.Host launch profile | `http://localhost:5000` |

Observed request path:

```
Studio 5173 / SMP 5178
  → browser fetch to http://localhost:5000
  → EAOS.Host PID 12492
```

Vite itself is not the authoring API:

| Request | Result |
|---|---|
| `GET http://127.0.0.1:5173/api/v1/platform/authoring/applications/druchi-commerce/available-plugins` | 200 `text/html` SPA shell |
| `GET http://127.0.0.1:5178/api/v1/platform/authoring/applications/druchi-commerce/available-plugins` | 200 `text/html` SPA shell |
| `GET http://127.0.0.1:5088/api/v1/platform/authoring/applications` | 404 |

Studio is calling EAOS.Host, not EAOS.SaaSManagement.Host. The API base URL is correct. The Host listening on that URL is stale.

---

## 4. Route registration on the actual Host startup path

`src/server/EAOS.Host/Program.cs` maps authoring on the same startup path used by Studio:

```
app.MapPlatformAuthoring(studioOrigins.Length > 0 ? studioCorsPolicy : null);
```

`MapPlatformAuthoring` uses group prefix `/api/v1/platform/authoring` and registers:

| Method | Route |
|---|---|
| GET | `/applications` |
| GET | `/applications/{applicationId}` |
| GET | `/applications/{applicationId}/composition` |
| PUT | `/applications/{applicationId}/composition` |
| GET | `/applications/{applicationId}/available-plugins` |
| GET | `/plugins` |
| GET | `/plugins/{pluginId}` |
| GET | `/plugins/{pluginId}/entities` |
| GET | `/applications/{applicationId}/preview` |

No replacement route was added. Available plugins still come from `PluginContributionRegistry` through `RegisteredPluginCatalogue`. Compatibility still comes from contribution `Applications`. GST remains the only registered plugin. Product Catalogue was not restored. Authoring JSON was not restored as a catalogue source. `control.PluginApplication.Requirement` remains the Mandatory/Optional source.

Application workspace also calls:

- `GET /api/v1/platform/management/applications` from `RegisteredCatalogue`
- catalogue model routes only on Models

Those management routes require an SMP session. They are not the available-plugins 404.

---

## 5. Corrections made in this task

Source route registration was already present. This task corrected the remaining integration defects that could be changed without stopping owner processes:

1. `classifyAuthoringFailure` no longer replaces an empty 404 with only `EAOS.Host has no matching authoring resource.`
2. Host regression coverage now asserts the Application composition routes, including `available-plugins`, return success rather than 404.
3. Studio tests assert Add Plugin requests `/applications/{id}/available-plugins` and that an empty 404 surfaces the unmatched-route message.

No GST file was edited. GST hashes remained:

- `Plugin/GstPlugin.cs` `3230F09290D5043F0ECEF403A64244F0044155EFB06FB2DB7B885D367C5A1058`
- `Contributions/GstCatalogueContribution.cs` `2236C17D8CAB997B753497838038A96F0E6495E0F5AE8F3562333AE4F101117F`

`src/EAOS.Plugins/` still contains only `GST`.

---

## 6. HTTP verification

### Isolated corrected Host

An isolated Host was started from `artifacts/plugin-composition-routing-verify/Debug/net10.0` on `http://127.0.0.1:5010`, with `PlatformAuthoring:Directory` pointing at `src/server/EAOS.Host/data/platform-authoring`. Owner PID 12492 was left running on port 5000.

| Check | Result |
|---|---|
| Application list | 200, Commerce and Academy drafts |
| Open Commerce `druchi-commerce` | 200 |
| Commerce composition | 200, `items: []` |
| Open Academy `druchi-academy` | 200 |
| Academy composition | 200, `items: []` |
| Commerce available plugins | 200, GST only |
| Academy available plugins | 200, `items: []` |
| `GET /plugins` | 200, GST only |
| `GET /plugins/gst` | 200 |
| `GET /plugins/gst/entities` | 200, `items: []` |
| Commerce and Academy preview | 200 |
| Product Catalogue in authoring responses | absent |
| `PUT .../druchi-commerce/composition` with `{"items":[]}` | 200, composition remained empty |

The empty PUT kept Commerce composition empty and advanced the Commerce draft revision from 8 to 9. Plugin membership did not change.

The same isolated routes were also called from the Studio origin `http://127.0.0.1:5173`. CORS succeeded. Commerce available plugins returned GST. Academy available plugins returned an empty list.

### Studio API base URL

Studio base URL remains `http://localhost:5000`. Direct probes and browser `fetch` from the Studio origin produced:

| Route | Owner Host `:5000` | Isolated corrected Host `:5010` |
|---|---|---|
| GET applications | 200 | 200 |
| GET Commerce / Academy | 200 | 200 |
| GET composition | 200 empty | 200 empty |
| GET Commerce available-plugins | **404 empty** | **200 GST** |
| GET Academy available-plugins | **404 empty** | **200 empty** |
| GET plugins | 200 empty | 200 GST |

Until the owner Host is restarted onto the corrected binaries, Studio continues to call a process that does not implement `available-plugins`.

---

## 7. Application page rendering

The running Studio Application page could not complete an interactive Add Plugin pass in this session:

- Studio `http://127.0.0.1:5173/applications` loads `RegisteredCatalogue`, which calls `GET /api/v1/platform/management/applications`. Without an SMP bearer token that route returns 401, and the management client redirects to `/`.
- SMP `http://127.0.0.1:5178/applications` stops at the SMP sign-in screen. Credentials were not used.

The failing authoring request itself was verified from the Studio origin against the Studio base URL. After the owner Host restart, Application Add Plugin should call the same available-plugins route that the isolated Host already serves.

Vite had already loaded the updated `platformAuthoringApi.ts`, including the unmatched-404 message.

---

## 8. Build and tests

| Command | Result |
|---|---|
| `dotnet restore EAOS.sln` | Succeeded. NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. |
| `dotnet build EAOS.sln --no-restore` | **Failed.** PID 12492 locked EAOS.Host output. PID 23216 locked EAOS.SaaSManagement.Host output. Processes were not terminated. |
| `dotnet build EAOS.sln --no-restore -o artifacts/plugin-composition-routing-verify/Debug/net10.0` | Succeeded. NETSDK1194 solution-level `-o` warning. 0 errors. |
| Isolated `EAOS.Host.Tests` | Passed: 64, Failed: 0 |
| Isolated Host tests filtered to catalogue/authoring routes | Passed: 16, Failed: 0 |
| Studio `platform-workbench.test.tsx` + `eaosHostConfig.test.ts` | Passed: 40, Failed: 0 |
| Full `@eaos/druchi-studio` suite | 414 passed, 6 failed |

The six full-suite failures were:

- Theme Designer / Theme Builder Dark-mode radio queries (4), previously present.
- `studio-authoring-workspace.test.tsx` timeout (1), previously present.
- `platform-workbench.test.tsx` “requires an entity name and edits that name without changing the code or definition” timed out in the full suite. The same test passed in the dedicated workbench run.

No Core test was deleted or weakened.

No database migrations were run. Owner SQL Server databases were not modified by this task.

---

## 9. Remaining owner action

Restart `EAOS.Host` PID 12492 so port 5000 loads a binary that contains `GET /api/v1/platform/authoring/applications/{id}/available-plugins`. After that restart:

1. Studio Application list, Commerce, Academy, and empty composition continue to succeed.
2. Commerce Add Plugin receives GST.
3. Academy Add Plugin receives an empty compatible catalogue.
4. Product Catalogue does not return.

Until that restart, the running Studio session will keep receiving HTTP 404 from the stale Host even though the current source, isolated Host, and Host tests serve the route.
