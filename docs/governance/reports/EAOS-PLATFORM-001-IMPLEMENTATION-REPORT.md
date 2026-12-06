# EAOS-PLATFORM-001 Implementation Report

**Task:** EAOS-PLATFORM-001 — DruChi Studio Platform Workbench Foundation and Authoring Vertical Slice  
**Blueprint:** `docs/architecture/EAOS-Platform-Development-Blueprint.md` (EAOS-PLATFORM-BLUEPRINT-001, Section 12)  
**Date:** 3 December 2026  
**Status:** Implementation Complete — Pending Owner Review  
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD before and after:** `608cd1d21f935731c1464775a8e578d8105db046` (`608cd1d`, `dev-003 pahse1`)

No commit and no push were made. The branch was not switched. The next platform phase was not started. This report does not accept the implementation.

## 1. Authorization and scope

The task was authorized to implement the first authoring vertical slice in the existing DruChi Studio and `EAOS.Host`. The slice creates an application definition, adds one explicitly registered plugin, defines a plugin-owned entity and fields with the accepted metadata contracts, saves the draft through EAOS platform APIs, reopens it, and displays a design-time preview.

Trusted ownership and namespace checks stay on the server. Diagnostics are deterministic. Studio navigation covers Applications, Plugins, Models, Metadata, and Preview. Only this slice is functional.

Not implemented: Metadata Engines, calculation execution, production business transactions, dynamic plugin loading, a third-party marketplace, production tenant provisioning, and P001-B-05. Accepted B-04 decisions were not changed.

## 2. Preflight

| Check | Result |
|---|---|
| Repository | `D:\GitHub\EAOS\DruChi-EAOS` |
| Branch | `feature/EAOS-PRODUCT-001`, tracking `origin/feature/EAOS-PRODUCT-001` |
| HEAD | `608cd1d21f935731c1464775a8e578d8105db046` |
| Working tree | Already dirty before this task. That work was preserved. |
| Git mutations | None. No reset, clean, stash, discard, revert, branch switch, commit, or push. |

The preflight working tree already included modifications to `EAOS.sln`, `README.md`, the three governance files, `package.json`, `pnpm-lock.yaml`, the tenant application README, `EAOS.Contracts/README.md`, `EAOS.Host/Program.cs`, `EAOS.Host/appsettings.json`, and the PluginPlatform project file and README, plus untracked blueprint, specification, contract, tenant-application, and test paths. This task added to some of those files. It did not revert the earlier content.

## 3. Architecture mapping

| Blueprint need | Repository reuse |
|---|---|
| Studio workbench | Existing `src/clients/web/druchi-studio` section state, CSS, and DruChi Elements. No second application, router, theme system, or UI library. |
| Platform API and persistence | `EAOS.Host`. Drafts are written by the host, not by browser `localStorage`. |
| Application and plugin identity | `EAOS.Contracts.Identity` (`ApplicationDefinition`, `PluginIdentity`, stable identifiers, semantic versions and ranges). |
| Explicit registration | `EAOS.PluginPlatform.Registration.FirstPartyPluginRegistry` and `PluginManifest` / `PluginManifestRules`. The registry stays in memory. This slice does not make it persistent and does not scan assemblies. |
| Entity and field validation | `MetadataSchemaValidator`, `MetadataDiagnosticCode`, `PluginMetadataNamespace.Derive`, and `NumericFieldDeclaration`. Decimal defaults remain precision 38, scale 6, and `AwayFromZero`. |
| API errors | Existing `ProblemDetailsDocument` and `FieldError`. |
| SaaS configuration | Unchanged. `SaaSManagementDB` is not the authoring store. Tenant CORS for port 5174 was not widened. |

No repository conflict blocked reuse of an accepted contract. No accepted contract was edited.

Persistence is a development JSON file store: one file per application id, document kind `eaos.platform.authoring.draft`, document schema 1, lifecycle `Draft`. The default directory is `{EAOS.Host content root}/data/platform-authoring`. `PlatformAuthoring:Directory` overrides it. Writes use a temporary file and `File.Move` with overwrite. `src/server/EAOS.Host/data/` is gitignored. This is not a new database.

The same application id may exist at different versions in the identity contract. This slice stores one draft per application id and rejects a second create. A successful create is revision 1, plugin registration is revision 2, and a successful entity save is revision 3. A rejected command does not write a file and does not increment the revision.

## 4. API and data contract

Base path: `/api/v1/platform/authoring`. JSON is camelCase and property names are case-insensitive.

| Method and path | Success | Failure |
|---|---|---|
| `POST /applications` | 201 `AuthoringDraftDocument` | 400 `AUTHORING_REJECTED` |
| `GET /applications` | 200 `{ items }` | — |
| `GET /applications/{applicationId}` | 200 draft | 404 `APPLICATION_NOT_FOUND` |
| `POST /applications/{applicationId}/plugins` | 200 updated draft | 400 or 404 |
| `POST /applications/{applicationId}/entities` | 200 updated draft | 400 or 404 |
| `GET /applications/{applicationId}/preview` | 200 `AuthoringPreviewDocument` | 404 |

Problem bodies use `type` `urn:eaos:problem:{code}`, `code`, `title`, `detail`, and `errors` as `{ field, code, message }`. Rejected authoring also returns `diagnostics` as `{ code, scopeIdentity, path, message, severity }`. Severity is `Error`. Ordering follows the metadata validator: code, scope, path, message, ordinal. An application id that is not a stable identifier, or a missing draft, returns 404 `APPLICATION_NOT_FOUND`.

The preview document is:

- `label`: `Design-time preview`
- `metadataExecution`: `false`
- `notice`: `This preview shows the saved application, plugin, entity, and field structure. It does not execute calculations or business transactions.`
- `definition`: the saved draft

Ownership rules enforced through the accepted validator:

- An omitted entity namespace is stored as `PluginMetadataNamespace.Derive(pluginId)`, which equals the trusted plugin id.
- A supplied namespace that is not that derived namespace is `InvalidReference`.
- An unregistered plugin id, or an `owningPluginId` that is not the trusted plugin, is `InvalidOwnership`.
- Any assigned `browserSuppliedPluginId` is `InvalidOwnership`, including when the value equals the owner. The message identifies it as browser-supplied.
- A plugin cannot publish an entity it does not own.
- Decimal fields persist the approved numeric defaults. `Float` or `Double` marked financial, and calculated plus read-only, are `InvalidCombination`.
- Connection-string material in a description is rejected and is not written.

Studio CORS is separate from the tenant policy. In Development, `Cors:StudioOrigins` allows `http://localhost:5173` and `http://127.0.0.1:5173` for `/api/v1/platform/authoring` only, methods `GET`, `POST`, and `OPTIONS`. Authoring preflight is answered with 204 before the tenant CORS middleware. `/health` does not receive a Studio allow-origin header. The tenant policy still logs a mismatch for a Studio origin on the actual authoring request. The response still carries `Access-Control-Allow-Origin` from the Studio middleware.

## 5. Studio behavior

`VITE_EAOS_HOST_URL` points at `EAOS.Host` (example `http://localhost:5000`). `VITE_SAAS_MANAGEMENT_API_URL` remains the separate SaaS host. Copy `src/clients/web/druchi-studio/.env.example` to `.env`, or set the variable before `pnpm --filter @eaos/druchi-studio dev`. `.env` is gitignored.

Navigation: Applications, Plugins, Models, Metadata, Preview, and the existing Components entry. Overview, App Configuration, and Theme Designer remain. The previous Data Models and Access Control buttons, which only returned to Overview, were replaced by this navigation.

Functional behavior in this slice:

- Applications creates and lists drafts, then reopens one.
- Plugins registers one explicit plugin onto the open draft. Requirement is Mandatory or Optional. Default version and range in the form are `1.0.0` and `^1.0.0`. Default publisher is `druchi`.
- Models defines one plugin-owned entity and its fields. The field subset is Text, Integer, Decimal, Boolean, Date, DateTime, and Identifier. Required and nullable are independent. Decimal defaults are applied on the server. Spatial is not authored here. An optional "Server ownership checks" group can send a browser-supplied plugin id or a namespace override; leaving both blank is the valid path.
- Metadata inspects the saved owner, derived namespace, schema, and field types. It does not execute them.
- Preview loads the server preview and labels it design-time.

Dependencies, capabilities, and migrations are explicit empty lists for a later phase. The shared API client still says "The SaaS Management API could not be reached" for a network failure. The workbench remaps that failure to "EAOS.Host could not be reached."

## 6. Files changed by this task

Added:

- `src/server/EAOS.Host/PlatformAuthoring/AuthoringModels.cs`
- `src/server/EAOS.Host/PlatformAuthoring/AuthoringDraftStore.cs`
- `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringService.cs`
- `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringEndpoints.cs`
- `tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj`
- `tests/server/EAOS.Host.Tests/PlatformAuthoringServiceTests.cs`
- `tests/server/EAOS.Host.Tests/PlatformAuthoringApiTests.cs`
- `src/clients/web/druchi-studio/src/platform/platformAuthoringApi.ts`
- `src/clients/web/druchi-studio/src/platform/PlatformWorkbench.tsx`
- `src/clients/web/druchi-studio/src/platform/platform-workbench.test.tsx`
- `docs/governance/reports/EAOS-PLATFORM-001-IMPLEMENTATION-REPORT.md`

Edited:

- `src/server/EAOS.Host/EAOS.Host.csproj` — project reference to `EAOS.PluginPlatform`
- `src/server/EAOS.Host/Program.cs` — authoring services, JSON options, and Studio CORS before the tenant policy
- `src/server/EAOS.Host/appsettings.json` — empty `PlatformAuthoring:Directory`, which selects the default directory
- `src/server/EAOS.Host/appsettings.Development.json` — `Cors:StudioOrigins` for ports 5173
- `.gitignore` — `src/server/EAOS.Host/data/`
- `EAOS.sln` — `EAOS.Host.Tests` nested under the existing `tests/server` folder. A duplicate `EAOS.Host` solution entry created by `dotnet sln add` was removed. The original host project remains.
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/src/vite-env.d.ts`
- `src/clients/web/druchi-studio/vite.config.ts` — test host URL and `testTimeout` 20000
- `src/clients/web/druchi-studio/.env.example`
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` — updated by `tsc -b`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

`Program.cs`, `appsettings.json`, `EAOS.sln`, and the three governance files already had uncommitted changes. Those earlier changes were kept.

Not modified: `EAOS.Contracts`, `EAOS.PluginPlatform` registration code, accepted B-04 reports, App Configuration, and Theme Designer behavior.

## 7. Verification

Commands were executed and completed. Counts below are from those runs, not from compilation alone.

| Command | Result |
|---|---|
| `dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --nologo --verbosity minimal` | Exit 0. Passed 9, Failed 0, Skipped 0, Duration 1 s. This run includes the Studio preflight test. |
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo --verbosity minimal` | Exit 0. Passed 266, Failed 0, Skipped 0, Duration 885 ms. Contract projects were not modified by this task. |
| `dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo --verbosity minimal` | Exit 0. Passed 9, Failed 0, Skipped 0, Duration 201 ms. Registration code was not modified by this task. |
| `dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo --verbosity minimal` | Exit 0. Passed 11, Failed 0, Skipped 0, Duration 6 s. Run after the Studio CORS change. |
| `dotnet build EAOS.sln --nologo` | Exit 0. 0 Warning(s), 0 Error(s), Time Elapsed 00:00:13.65. Run after the CORS change, with `EAOS.Host` stopped so the output was not locked. |
| `pnpm --filter @eaos/druchi-studio test` | Exit 0. Test Files 24 passed. Tests 178 passed. Duration 41.21 s. This run is before the one-line host network message. It was not repeated after that line. |
| `pnpm --filter @eaos/druchi-studio typecheck` | Exit 0 after the network-message change. |
| `pnpm --filter @eaos/druchi-studio lint` | Exit 0 after the network-message change. The script is `tsc --noEmit`. |
| `pnpm --filter @eaos/druchi-studio build` | Exit 0 after the network-message change. Vite built in 1.21 s. Assets: `dist/assets/index-DHEIek73.css`, `dist/assets/index-C_xF4GaB.js`. |

`EAOS.AppConfiguration.UnitTests` and `EAOS.AppConfiguration.PersistenceTests` were compiled by the solution build. They were not executed in this task.

Host tests cover the full create, register, entity, reopen, and preview path, including Decimal 38/6/`AwayFromZero` and namespace equal to the plugin id. They also cover a browser-supplied plugin id that matches the owner, a foreign namespace, an unregistered plugin, a foreign owning plugin, financial Float, calculated plus read-only, a duplicate application id, connection material in a description, and a plugin range that does not include the application version. Rejected commands leave the previous revision in place. The API test uses two `WebApplicationFactory` instances over one directory, checks ordered `InvalidOwnership` then `InvalidReference` problem JSON, and checks that Studio preflight is allowed only on the authoring path.

Studio tests cover navigation, a mocked save/reopen/preview, the absence of `localStorage` key `eaos.studio.platformAuthoring.v1`, and an ownership diagnostic that does not mark the entity saved. `testTimeout` is 20000 because the full suite under parallel load exceeded the 5000 ms default for existing App and Forms tests. Those tests passed when run alone.

Live checks, after the CORS ordering fix:

- `OPTIONS http://localhost:5000/api/v1/platform/authoring/applications` with `Origin: http://localhost:5173` returned 204 and `Access-Control-Allow-Origin: http://localhost:5173`.
- Host log for the live draft: `POST /applications` 201, `POST /applications/druchi-commerce/plugins` 200, `POST /applications/druchi-commerce/entities` 200, `GET .../preview` 200.
- The preview body was label `Design-time preview`, `metadataExecution` false, entity `product`, namespace `product-catalogue`, fields `name` and `price`.
- Studio at `http://localhost:5173/` listed `DruChi Commerce` / `druchi-commerce`. Selecting it and opening Preview showed `Design-time preview`, `DruChi Commerce · 1.0.0 · revision 3`, `Metadata execution is off`, `Mandatory · product-catalogue · 1.0.0`, entity `product`, namespace `product-catalogue`, and the notice that calculations and business transactions are not executed.
- A typed Save from the Applications form was not completed in the browser. The first attempt failed because the tenant CORS middleware consumed the preflight. That ordering is fixed and covered by the API test. The browser check that succeeded is reopen and preview of the draft saved through the API.

The verification draft remains at `src/server/EAOS.Host/data/platform-authoring/druchi-commerce.json`. That directory is gitignored. Delete the file to start the review from an empty list.

## 8. Known limitations

- Lifecycle is Draft only. There is no validated revision or immutable published package.
- One draft file per application id. A second version of the same id is rejected.
- Registration is explicit and in memory for the request. There is no dynamic loading and no marketplace.
- Preview does not execute calculations or business transactions.
- The Models form does not author Spatial, relationships, dependencies, capabilities, or migrations.
- The tenant CORS policy logs "policy execution failed" for Studio-origin authoring requests that continue into `UseCors`. The response still includes the Studio allow-origin header. Preflight does not reach that policy.
- The shared API client network sentence still names the SaaS Management API. Only the workbench remaps it.
- The full Studio test suite was not re-run after the one-line network message. Lint, typecheck, and the production build were.
- App Configuration unit and persistence tests were not re-run.
- No offline mode, SQL authoring store, or production tenant behavior is claimed.

## 9. Launch

| Surface | URL |
|---|---|
| DruChi Studio | `http://localhost:5173/` |
| EAOS.Host | `http://localhost:5000/` |
| Health | `http://localhost:5000/health` |
| Authoring API | `http://localhost:5000/api/v1/platform/authoring` |

At the close of this task, `EAOS.Host` was running in Development on `http://localhost:5000` with content root `src/server/EAOS.Host`, and Studio was running on `http://localhost:5173/` with `VITE_EAOS_HOST_URL=http://localhost:5000`.

Restart commands, from the repository root:

```powershell
dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj --launch-profile EAOS.Host
$env:VITE_EAOS_HOST_URL="http://localhost:5000"
pnpm --filter @eaos/druchi-studio dev
```

## 10. Owner-review procedure

1. Confirm the branch is still `feature/EAOS-PRODUCT-001` and HEAD is `608cd1d21f935731c1464775a8e578d8105db046`. Confirm no commit was created for this task.
2. Start `EAOS.Host` and DruChi Studio with the commands in section 9 if they are not already running. Open `http://localhost:5173/`.
3. Open Applications. If the verification draft is still present, it appears as DruChi Commerce. Delete `src/server/EAOS.Host/data/platform-authoring/druchi-commerce.json` and reload if you want to create the draft yourself.
4. Save an application definition. Use a stable id such as `druchi-commerce`, code `commerce`, name `DruChi Commerce`, version `1.0.0`, and metadata namespace `commerce`. Confirm the saved draft appears without using browser local storage as the source.
5. Open Plugins and register `product-catalogue` as Mandatory, publisher `druchi`, version `1.0.0`, range `^1.0.0`. Confirm the draft revision advances.
6. Open Models. Define entity `product` owned by `product-catalogue`, with a Text field `name` and a Decimal field `price`. Leave the ownership-check fields blank. Confirm the save succeeds and the stored namespace is `product-catalogue`.
7. Open Metadata and confirm the owner, namespace, and field types are shown as inspection only.
8. Open Preview. Confirm the label is Design-time preview, metadata execution is off, and the notice says calculations and business transactions are not executed.
9. Stop the host, start it again, and reopen the same application id. Confirm the plugin, entity, fields, and revision are still there.
10. Optional rejection check: on Models, set the browser-supplied plugin id to `product-catalogue` or set the namespace override to `inventory`. Confirm the draft is not saved and the diagnostic is `InvalidOwnership` or `InvalidReference`.
11. Do not treat this review as acceptance of Metadata Engines, calculation execution, published packages, dynamic plugins, or P001-B-05.

Stop here. The next platform phase is not started.
