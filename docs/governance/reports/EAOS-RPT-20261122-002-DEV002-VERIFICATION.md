# EAOS-DEV-002 independent verification

| Field | Value |
|---|---|
| Report ID | EAOS-RPT-20261122-002 |
| Parent report | EAOS-RPT-20261122-001 (`docs/governance/reports/EAOS-RPT-20261122-001.md`) |
| Task | EAOS-DEV-002 |
| Date | 22 November 2026 |
| Activity | Owner-requested independent verification |
| Mode | Verification only. No application source, tests, or governance registers were changed. |
| Overall result | PASS WITH NON-BLOCKING FINDINGS |
| Recommended decision | Accept EAOS-DEV-002, then update the current-state, implementation register, and changelog. |

## 1. Environment

| Item | Observed |
|---|---|
| Repository | `D:\GitHub\EAOS\DruChi-EAOS` |
| .NET SDK | 10.0.401, from the build log |
| SQL Server | Express Edition (64-bit), product version 15.0.2000.5, server `SUJAN\SQLEXPRESS2019` |
| Database inspected | `SaaSManagementDB` only, read-only |
| SaaS Management API | `http://localhost:5088`, started for this review with `dotnet run --no-build` |
| Tenant host | `http://localhost:5000`, already running as `EAOS.Host` process 39060 |
| DruChi Studio | `http://localhost:5173`, already running through `pnpm dev` |

## 2. Source inspected

Compared with `docs/implementation/EAOS-DEV-002-implementation-log.md`, `docs/implementation/EAOS-DEV-002-frontend-integration.md`, `docs/api/app-configuration-v1.md`, and `docs/database/app-configuration-schema.md`.

Inspected:

- `src/server/EAOS.Contracts/AppConfiguration/AppConfigurationContracts.cs`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationService.cs`
- `src/server/EAOS.SaaSManagement.Host/Program.cs`
- `src/server/EAOS.SaaSManagement.Host/AppConfiguration/AppConfigurationApi.cs`
- `src/server/EAOS.Host/Program.cs`
- `tests/integration/EAOS.SaaSManagement.ApiTests/AppConfigurationApiTests.cs`
- `tests/server/EAOS.AppConfiguration.UnitTests/AppConfigurationServiceTests.cs`
- `tests/integration/EAOS.AppConfiguration.PersistenceTests/AppConfigurationPersistenceTests.cs`
- `src/shared/frontend/api-client/src/index.ts`
- `src/clients/web/druchi-studio/src/services/appConfigurationApi.ts`
- `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/main.tsx`

No functional mismatch was found between those sources and the API or schema documents. The governance files named in section 11 are older than the implementation and were left unchanged.

`Program.cs` for both hosts has no `Database.Migrate` or `EnsureCreated` call.

## 3. Commands and fresh results

| Command | Exit | Result |
|---|---|---|
| `dotnet build EAOS.sln --nologo` | 1 | FAIL before a completed solution build. `EAOS.Host` process 39060 locked `EAOS.Contracts.dll`. 10 warnings, 2 errors, 47.91 s. The other projects in that build, including the SaaS Management host, unit tests, and persistence tests, compiled. |
| `dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo` | 0 | Passed 35, failed 0, skipped 0. Duration 200 ms. |
| `dotnet test tests/integration/EAOS.AppConfiguration.PersistenceTests/EAOS.AppConfiguration.PersistenceTests.csproj --nologo` | 0 | Passed 7, failed 0, skipped 0. Duration 2 s. |
| `dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo` | 1 | FAIL before any test ran. Same file lock on `EAOS.Host` process 39060. |
| `pnpm --filter @eaos/druchi-studio test` | 0 | 3 files, 13 tests passed, 0 failed. |
| `pnpm --filter @eaos/druchi-studio typecheck` | 0 | `tsc --noEmit` completed. |
| `pnpm --filter @eaos/druchi-studio build` | 0 | `dist/assets/index-Dt2ZuG5x.js` 264.06 kB. Built in 599 ms. |

Follow-up, not a substitute for the failed mandated API command:

`dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo --no-build`

Exit 0. Passed 5, failed 0, skipped 0. Duration 1 s. This executed the API test assembly already present on disk. Source was not changed during this review.

## 4. Database evidence

Read-only `sqlcmd` against `localhost\SQLEXPRESS2019`, database `SaaSManagementDB`.

| Check | Evidence | Result |
|---|---|---|
| Database exists | Queries ran against `SaaSManagementDB` | PASS |
| Tables | `saas.AppConfiguration`, `saas.AppConfigurationHistory`, `saas.__SaaSManagementMigrations` | PASS |
| Migration | `20261122054806_InitialAppConfiguration` | PASS |
| Unique identity | `UX_AppConfiguration_Identity`, `is_unique = 1` | PASS |
| Primary key | `PK_AppConfiguration` | PASS |
| Check constraints | `CK_AppConfiguration_PlatformOwner`, `CK_AppConfiguration_Scope`, `CK_AppConfiguration_SecretShape`, `CK_AppConfiguration_Taxonomy`, `CK_AppConfigurationHistory_Operation` | PASS |
| RowVersion | Column `RowVersion`, type `timestamp` | PASS |
| Append-only trigger | `TR_AppConfigurationHistory_AppendOnly` on `AppConfigurationHistory` | PASS |
| Rows readable | Three configuration keys, all `Deprecated`, and 10 history rows | PASS |
| Deprecation does not delete | `verify.rpt002.api` remained after status became `Deprecated`. History contains `Created`, `Updated`, and `Deprecated`. | PASS |

No database was dropped or migrated by this review.

Records present after verification:

| Key | Status |
|---|---|
| `studio.theme.mode` | Deprecated. Present before this review. |
| `verify.rpt002.api` | Deprecated. Created and deprecated by this review. |
| `verify.rpt002.studio` | Deprecated. Created, updated, and deprecated through Studio. |

`verify.rpt002.api` is stored with `OwnerId = platform`, not the `ownerId` value sent in the request body. Its secret column is empty. History values are `one`, then `two`, then the deprecated current value `two`.

## 5. API endpoint matrix

Live calls used `http://localhost:5088` unless noted. Status codes below were returned during this review.

| Check | Evidence | Result |
|---|---|---|
| POST create | 201, `Location: /api/v1/app-configurations/d5eaffc8-b186-490f-8ddf-1b360f755e7d`, ETag `"AAAAAAAAJxE="` | PASS |
| GET by id | 200 for that id, value `one` | PASS |
| GET list | 200 from Studio and from `search=verify.rpt002.studio` | PASS |
| PUT with valid If-Match | 200, value `two`, new ETag `"AAAAAAAAJxM="` | PASS |
| PUT without If-Match | 428 `PRECONDITION_REQUIRED` | PASS |
| Malformed If-Match | 400 `INVALID_PRECONDITION` | PASS |
| Stale If-Match | 412 `STALE_ROW_VERSION` | PASS |
| Duplicate identity | 409 `CONFIGURATION_KEY_CONFLICT` | PASS |
| Unknown id | 404 `CONFIGURATION_NOT_FOUND` | PASS |
| Validation problem | 400 `REQUEST_VALIDATION_FAILED`, field `key`, code `KEY_INVALID` | PASS |
| Owner spoofing | Request sent `ownerId` `browser-should-not-own`. Stored owner is `platform`. Response has `ownerType` `Platform` and no `ownerId`. | PASS |
| Deprecate with If-Match | 200, status `Deprecated`, row still readable | PASS |
| Tenant query on SaaS host | 501 `FEATURE_NOT_ENABLED` for `ownerType=Tenant&tenantId=browser-tenant` | PASS |
| `EAOS.Host` configuration route | Live `GET http://localhost:5000/api/v1/app-configurations` returned 501 `FEATURE_NOT_ENABLED` | PASS |
| Concurrent one-winner update | Covered by the executed API test `Concurrent_update_keeps_one_history_row_and_rejects_the_loser`. Not repeated against `SaaSManagementDB`. | PASS |
| Failed duplicate does not add history | Duplicate POST returned 409. Final history count is 10, which matches the successful create, update, and deprecate operations for the three rows. | PASS |
| Secret token omitted | Covered by the executed API test `Secret_reference_is_not_returned_and_validation_uses_problem_details`. No secret row was created in `SaaSManagementDB` during this review. | PASS |
| Disabled Development identity returns 401 | Covered by executed API test `Development_identity_is_rejected_until_explicitly_enabled` and unit test `Development_identity_is_disabled_unless_explicitly_enabled_in_development`. The running host was not reconfigured. | PASS |
| Identity enabled outside Development refuses startup | Same executed API test throws before serving when environment is not Development and the switch is on. `DevelopmentIdentityPolicy.EnsureSafe` throws `InvalidOperationException` in source. | PASS |

## 6. Studio browser matrix

Browser tab `http://localhost:5173/` was exercised against the running API. Screenshots were observed in the review session and were not saved into the repository.

| Check | Observation | Result |
|---|---|---|
| List loads from API | App Configuration showed `studio.theme.mode` and `verify.rpt002.api`, both Deprecated, "2 of 2 settings", before the Studio record was added. | PASS |
| Search | Search `verify.rpt002.api` left only that row. | PASS |
| Status filter | Status `Deprecated` showed both deprecated rows. Clear filters restored All statuses. | PASS |
| Pagination | Previous and Next were disabled on "Page 1 of 1". A second page was not created. The screen test sends page parameters and passed in this review. | PASS |
| Create | Studio created `verify.rpt002.studio`, label "RPT-002 Studio check", value `alpha`. API read returned that active row. | PASS |
| Detail | The selected panel showed the label and key. | PASS |
| Update with If-Match | Edit changed `alpha` to `beta`. Notice "Configuration updated." API then returned value `beta` and ETag `"AAAAAAAAJxY="`. | PASS |
| Stale ETag | With the edit form holding draft `gamma`, a direct PUT changed the server value to `server`. The next Studio save showed "changed elsewhere", left `gamma` in the field, disabled Save, and offered Reload. | PASS |
| Deprecation confirmation | Dialog named "Deprecate RPT-002 Studio check" and said the record is not deleted. Confirming produced "Configuration deprecated." | PASS |
| Deprecated row remains | The row stayed in the list. SQL status is `Deprecated`. | PASS |
| No Delete action | No button text contained "delete". | PASS |
| Tenant and product unavailable | Both unavailable reasons were visible. | PASS |
| No secret plaintext | No `secretref:` text was visible. | PASS |
| Overview | Configuration keys showed 2 before the Studio create, with detail "Platform configuration". | PASS |
| Theme Designer | Heading, "DruChi Commerce" preview, and four color inputs rendered. | PASS |
| AppConfiguration localStorage and sample records | Source removes `eaos.studio.appConfiguration.prototype.v1` without reading it and writes only `eaos.studio.themeTokens.prototype.v1`. The shell test passed. The screen did not show the old sample "DruChi Commerce" configuration row. Browser storage was not read again in this session. | PASS |
| Induced API failure banner | Not provoked in the browser. The screen tests for network, 401, and 501 passed. | NOT VERIFIED in the browser. PASS in the executed screen tests. |

## 7. Security boundary

| Check | Result |
|---|---|
| Browser owner id is not authority | PASS. Live create stored `platform`. |
| Browser tenant id is not authority | PASS. Tenant query returned 501. |
| Development identity is not production authentication | PASS. It is a Development host switch. |
| Development identity cannot be enabled outside Development | PASS. Source guard and executed tests. |
| Secret plaintext is not returned | PASS. Executed API test. No secret row added to the user database. |
| Secret material is not in history for the rows inspected | PASS. `verify.rpt002.api` history contains the ordinary string values only. |
| Tenant and product writes are not enabled | PASS. |
| History update through the supported test path is rejected | PASS. The executed API test attempts an EF change and a SQL update and expects the append-only failure. |
| Host does not migrate on startup | PASS. No migrate call in either host `Program.cs`. |

## 8. StrictMode cancellation

`src/clients/web/druchi-studio/src/main.tsx` wraps the application in `React.StrictMode`. In development, React runs the list effect, aborts it on cleanup, and runs it again.

This review's SaaS host log shows that behavior:

- `GET /api/v1/app-configurations?status=All&page=1&pageSize=4` finished HTTP 499.
- The following same request finished HTTP 200.

The screen treats an aborted signal as cancellation and does not show that failure. Overview rendered the API count rather than an error. The same 499-then-200 sequence occurred for the configuration list.

No "Operation cancelled by user" exception was written in this host log. The exception handler in `EAOS.SaaSManagement.Host/Program.cs` still logs any exception that reaches it as an unhandled failure and would return 500 if the response were still writable. That path did not fire for the 499 requests observed here.

Production React does not double-invoke effects, so this extra request is a development behavior. A real navigation away from the page can still abort a request.

Classification: non-blocking. Recommendation: if a later change touches the host, log client cancellation separately from unexpected failures. Do not change it before acceptance.

## 9. Findings

| Item | Class | Detail |
|---|---|---|
| Solution build and mandated API test rebuild | Non-blocking verification limit | Both failed because the already running `EAOS.Host` process 39060 locked its output DLL. This is not an application defect. The API tests were then executed with `--no-build` and passed 5. |
| StrictMode first request | Non-blocking | Development abort returns HTTP 499. The UI keeps the successful second response. |
| Duplicate-key log noise | Non-blocking | The expected 409 still logs an EF `DbUpdateException` at fail level before the problem response. The client received 409 `CONFIGURATION_KEY_CONFLICT`. |
| Governance files are stale | Informational | `EAOS-CURRENT-STATE.md`, `EAOS-IMPLEMENTATION-REGISTER.md`, and `EAOS-CHANGELOG.md` still describe the prototype. This review did not update them. |
| Verification rows remain | Informational | `verify.rpt002.api` and `verify.rpt002.studio` are deprecated rows in local `SaaSManagementDB`. They were not physically deleted. |

No product defect required a stop before the rest of the verification. No source was changed.

## 10. Criterion summary

| Area | Result |
|---|---|
| Contracts, validation, store, migration, service, and API | PASS |
| Development identity guard | PASS |
| Tenant and product unavailable | PASS |
| Problem Details | PASS |
| ETag and If-Match | PASS |
| Append-only history | PASS |
| Frontend client, screen, and Theme Designer persistence | PASS |
| Unit tests | PASS |
| Persistence tests | PASS |
| Mandated API test command | FAIL to start, because of the file lock |
| Executed API test assembly | PASS |
| Frontend tests, typecheck, and production build | PASS |
| Database inspection | PASS |
| Live API routes | PASS |
| Studio browser flow | PASS |
| Induced browser API-failure banner | NOT VERIFIED |
| SQL Server 2025 | OUT OF SCOPE |
| Production authentication, tenant routing, secret vault, full-width layout, EAOS-DEV-003 | OUT OF SCOPE |

## 11. Recommended owner decision

Accept EAOS-DEV-002. The delivered persistence, API, and Studio behavior matched the task documents under fresh execution, with the non-blocking findings above.

After acceptance, update only:

- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

Do not start EAOS-DEV-003 or the full-width layout until each has an approved specification and file manifest.
