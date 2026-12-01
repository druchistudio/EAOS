# EAOS-DEV-002 implementation log

| Field | Value |
|---|---|
| Increment | SaaS Management AppConfiguration persistence |
| Date | 22 November 2026 |
| Task status | Persistence increment complete. EAOS-DEV-002 is not complete. |

## Requirements and decisions

- Platform-owned AppConfiguration is stored in `SaaSManagementDB` through EF Core 10.0.15 and the SQL Server provider.
- The existing `EAOS.Contracts` taxonomy and `EAOS.SaaSManagement` validation library were kept. `EnsurePersistable` was added so the store rejects a write that bypasses JSON parsing without putting the rejected value in the exception message.
- Owner id comes from `ActorMetadata`, which the store checks as a stable server identifier. The write model has no owner or tenant field.
- `OwnerType` is always `Platform` in this database. A check constraint rejects tenant and product rows.
- History is a dedicated append-only table because no shared audit facility exists.
- Environment-specific and deployment secret settings are not written. `EnvironmentKey` is the empty uniqueness sentinel.
- No authentication, secret vault, HTTP API, or DruChi Studio change was made in this increment.

## Files

Created:

- `src/server/EAOS.Infrastructure/AppConfiguration/AppConfigurationEntities.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/AppConfigurationEntityConfiguration.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementDbContext.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementDbContextFactory.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementConnection.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/EfAppConfigurationStore.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/20261122054806_InitialAppConfiguration.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/20261122054806_InitialAppConfiguration.Designer.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/SaaSManagementDbContextModelSnapshot.cs`
- `src/server/EAOS.SaaSManagement.Host/appsettings.json`
- `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`
- `tests/server/EAOS.AppConfiguration.UnitTests/`
- `tests/integration/EAOS.AppConfiguration.PersistenceTests/`
- `dotnet-tools.json` with local `dotnet-ef` 10.0.15
- `docs/database/app-configuration-schema.md`

Modified:

- `src/server/EAOS.Infrastructure/EAOS.Infrastructure.csproj`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationValueRules.cs`
- `EAOS.sln`

`EAOS.Contracts` and `EAOS.SaaSManagement` were already present and are now solution members. The host programs were not changed. DruChi Studio still uses `localStorage`.

## Migration and database

| Item | Value |
|---|---|
| Migration | `20261122054806_InitialAppConfiguration` |
| History table | `saas.__SaaSManagementMigrations` |
| Target | `SaaSManagementDB` on `localhost\SQLEXPRESS2019` |
| Engine | Express Edition (64-bit), product version 15.0.2000.5, server `SUJAN\SQLEXPRESS2019` |
| Connection | Windows authentication from `appsettings.Development.json`. No password is stored. |

Before `database update`, `DB_ID(N'SaaSManagementDB')` was absent. The update created the database and applied the migration. It did not drop or reset an existing database.

`dotnet tool run dotnet-ef database update --project src/server/EAOS.Infrastructure/EAOS.Infrastructure.csproj --context SaaSManagementDbContext`

```text
Applying migration '20261122054806_InitialAppConfiguration'.
Done.
```

Catalog check on `SaaSManagementDB` showed `saas.AppConfiguration`, `saas.AppConfigurationHistory`, unique index `UX_AppConfiguration_Identity` with `is_unique = 1` across the six identity columns, `RowVersion` type `timestamp`, trigger `TR_AppConfigurationHistory_AppendOnly`, foreign key `FK_AppConfigurationHistory_AppConfiguration`, the five check constraints, and migration id `20261122054806_InitialAppConfiguration`.

Integration tests migrated a separate database, `SaaSManagementDB_DEV002_PersistenceTests`, and did not delete it. `SaaSManagementDB` was not dropped.

## Tests and builds

```text
dotnet build EAOS.sln --nologo
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:01.61
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo --no-build
Passed!  - Failed:     0, Passed:    26, Skipped:     0, Total:    26, Duration: 503 ms
```

The first integration run passed 6 tests and failed `Schema_matches_the_migration_model` because `is_unique` came back as the bit string `True`. The assertion now casts that column to `int`. The rerun passed:

```text
dotnet test tests/integration/EAOS.AppConfiguration.PersistenceTests/EAOS.AppConfiguration.PersistenceTests.csproj --nologo
Passed!  - Failed:     0, Passed:     7, Skipped:     0, Total:     7, Duration: 1 s
```

Those SQL Server tests covered duplicate identity rejection, distinct owner/scope/case keys, direct unique-index violations (`2601`/`2627`), typed value and schema-version round trips, secret-reference storage without plaintext or history disclosure, rowversion changes, stale updates, `DbUpdateConcurrencyException`, history append, `SaveChanges` rejection of history edits, trigger rejection of `UPDATE` and `DELETE`, migration/catalog consistency, and rejection of a tenant-owned row.

## Outstanding work

- Versioned AppConfiguration API, Problem Details, and development-identity host wiring.
- Tenant and product routes returning `501` until trusted context and tenant database routing exist.
- DruChi Studio replacement of `localStorage`.
- Theme Designer was not changed and was not rechecked in a browser.
- SQL Server 2025 Express is the current mainstream release. This machine verified SQL Server 2019 Express, which is in extended support.

## Next handoff

Implement the SaaS Management `/api/v1/app-configurations` routes on top of `EfAppConfigurationStore`, then connect DruChi Studio. Do not put tenant configuration in `SaaSManagementDB`.

---

# API and trusted Development context increment

| Field | Value |
|---|---|
| Increment | SaaS Management AppConfiguration HTTP API and Development-only platform identity |
| Date | 22 November 2026 |
| Task status | API increment complete. EAOS-DEV-002 is not complete. DruChi Studio still uses `localStorage`. |

The persistence section above is unchanged. This increment did not replace the EF model or migration `20261122054806_InitialAppConfiguration`.

## Requirements and decisions

- Application operations live in `AppConfigurationService`. Route handlers map outcomes to HTTP and do not contain persistence rules.
- `IPlatformExecutionContextAccessor` is the replaceable identity boundary. `DevelopmentIdentityRegistration.CreateAccessor` returns an unauthenticated accessor when `DevelopmentIdentity:Enabled` is false, and throws when that switch is true outside Development.
- `appsettings.json` keeps the switch false. `appsettings.Development.json` is the explicit local enablement: actor `dev-platform-administrator`, platform owner `platform`.
- Owner id is taken from that server context through `ActorMetadata`. Request `ownerId`, `ownerType`, and `tenantId` are not authority.
- List paging was added to the existing store. Default page size is 50 and the maximum is 100. Search is limited to 100 characters and does not read values or secret references. Sort is configuration key, then id.
- ETags remain quoted base64 of the SQL Server `rowversion`. Missing `If-Match` is 428. A malformed ETag is 400 `INVALID_PRECONDITION`. `DbUpdateConcurrencyException` stays a stale store result and becomes 412. History is written only after the current-row save succeeds, inside the same transaction.
- Errors use the existing `AppConfigurationErrorCodes` and `application/problem+json`. The unhandled handler logs the exception type and trace id only.
- An empty SaaS Management connection string registers `UnconfiguredAppConfigurationStore`. Authenticated calls then fail as a generic 500 instead of opening an unknown database. Disabled identity still returns 401 before the store is used.
- `EAOS.Host` returns 501 `FEATURE_NOT_ENABLED` for every method under `/api/v1/app-configurations`. It does not reference Infrastructure and does not write tenant rows.
- No production OIDC/SAML, secret vault, tenant routing, frontend, or Theme Designer change was made.

## Files created

- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationService.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/UnconfiguredAppConfigurationStore.cs`
- `src/server/EAOS.SaaSManagement.Host/AppConfiguration/AppConfigurationApi.cs`
- `src/server/EAOS.SaaSManagement.Host/AppConfiguration/HttpRequestCorrelationContext.cs`
- `tests/server/EAOS.AppConfiguration.UnitTests/AppConfigurationServiceTests.cs`
- `tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj`
- `tests/integration/EAOS.SaaSManagement.ApiTests/AssemblyInfo.cs`
- `tests/integration/EAOS.SaaSManagement.ApiTests/ApiSqlFixture.cs`
- `tests/integration/EAOS.SaaSManagement.ApiTests/AppConfigurationApiTests.cs`
- `docs/api/app-configuration-v1.md`

## Files modified

- `src/server/EAOS.Contracts/AppConfiguration/AppConfigurationContracts.cs`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationModels.cs`
- `src/server/EAOS.SaaSManagement/EAOS.SaaSManagement.csproj`
- `src/server/EAOS.Infrastructure/AppConfiguration/EfAppConfigurationStore.cs`
- `src/server/EAOS.SaaSManagement.Host/Program.cs`
- `src/server/EAOS.SaaSManagement.Host/EAOS.SaaSManagement.Host.csproj`
- `src/server/EAOS.SaaSManagement.Host/appsettings.json`
- `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`
- `src/server/EAOS.Host/Program.cs`
- `src/server/EAOS.Host/EAOS.Host.csproj`
- `src/server/EAOS.Host/appsettings.json`
- `EAOS.sln`
- `docs/database/app-configuration-schema.md`

## API routes

SaaS Management host:

- `GET /api/v1/app-configurations`
- `GET /api/v1/app-configurations/{id}`
- `POST /api/v1/app-configurations`
- `PUT /api/v1/app-configurations/{id}`
- `POST /api/v1/app-configurations/{id}/deprecate`

`EAOS.Host` maps `/api/v1/app-configurations` and `/api/v1/app-configurations/{**path}` to 501.

## Identity behavior

Development identity activates only when `IHostEnvironment.IsDevelopment()` is true and `DevelopmentIdentity:Enabled` is true. The non-Development host test starts with the switch forced on and fails before serving traffic. The disabled Development host returns 401. Identifiers are checked with `DevelopmentIdentityPolicy.IsStableIdentifier` at registration. No credential, token, or connection string is written to the log.

## Database interaction

The API uses the existing `EfAppConfigurationStore`, `SaaSManagementDB` schema `saas`, and migration `20261122054806_InitialAppConfiguration`. The host does not migrate on startup. API integration tests migrate only `SaaSManagementDB_DEV002_ApiTests` on `localhost\SQLEXPRESS2019` after confirming Express edition, and they do not drop that database or `SaaSManagementDB`.

Create, update, and deprecate still insert the current row and the history row in one transaction. Failed concurrent updates leave the history count unchanged for that attempt. History `SaveChanges` and the append-only trigger still reject update and delete.

## Tests and builds

```text
dotnet build EAOS.sln --nologo
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:02.07
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo --no-build
Passed!  - Failed:     0, Passed:    35, Skipped:     0, Total:    35, Duration: 355 ms
```

The 35 tests include the previous 26 value-rule tests plus service tests for create, validation, duplicate identity, trusted owner, list paging, update, deprecation, invalid scope, secret plaintext rejection, secret redaction, immutable identity, missing identity, tenant capability, and the Development identity switch.

```text
dotnet test tests/integration/EAOS.AppConfiguration.PersistenceTests/EAOS.AppConfiguration.PersistenceTests.csproj --nologo --no-build
Passed!  - Failed:     0, Passed:     7, Skipped:     0, Total:     7, Duration: 1 s
```

The first API run passed 3 tests and failed 2 assertions in the test code: `Location` was a relative URI, and a null secret `value` is omitted by the camelCase serializer. The assertions were corrected. The rerun passed:

```text
dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo
Passed!  - Failed:     0, Passed:     5, Skipped:     0, Total:     5, Duration: 2 s
```

Those five SQL Server API tests covered disabled identity and non-Development startup refusal, create/read/update/deprecate, 409, 428, 412, 404, client owner spoofing, correlation id, one-winner concurrent update with a single update history row, secret redaction, validation Problem Details, bounded list filtering, tenant 501 on both hosts, and append-only history.

## Security limitations

- The Development identity is a local configuration switch, not authentication. It must not be described or deployed as production access control.
- 403 is unused. This increment has either no identity (401) or one platform administrator. Cross-owner reads are 404.
- No secret vault is implemented. The API stores an opaque reference and must not receive plaintext.
- Tenant and product configuration remain unavailable until trusted tenant context and tenant database routing exist.
- SQL Server 2025 Express is the current mainstream release. Verification used the installed SQL Server 2019 Express instance, which is in extended support.

## Remaining work

- Connect DruChi Studio to this API and remove its AppConfiguration `localStorage` use.
- Theme Designer persistence was not changed.
- Production authentication and authorization.
- Tenant context, tenant database routing, and tenant/product configuration.
- Secret vault infrastructure.

## Handoff

The next task is the DruChi Studio AppConfiguration client. It should call `/api/v1/app-configurations` on the SaaS Management host, send `If-Match` on update and deprecate, and keep treating tenant and product configuration as unavailable. Do not add tenant rows to `SaaSManagementDB`.

# Frontend increment

| Field | Value |
|---|---|
| Increment | DruChi Studio AppConfiguration client |
| Date | 22 November 2026 |
| Task status | Frontend increment complete. All three EAOS-DEV-002 increments are ready for acceptance review. |

## What changed

DruChi Studio now reads and writes platform AppConfiguration through the SaaS Management API. The five hard-coded sample records and the `eaos.studio.appConfiguration.prototype.v1` cache were removed. On startup the shell deletes that obsolete key if a previous prototype session left it behind; it does not read the value. `eaos.studio.themeTokens.prototype.v1` and the Theme Designer function are unchanged.

The shared API client gained generic Problem Details parsing, correlation ids, cancellation, and ETag/`If-Match` headers. The default `fetch` is bound to `globalThis` because Chrome rejects an unbound `window.fetch` with `TypeError: Illegal invocation`. AppConfiguration routes stay in the Studio service.

`VITE_SAAS_MANAGEMENT_API_URL` points local development at `http://localhost:5088`. The Development host CORS policy allows `http://localhost:5173` and `http://127.0.0.1:5173` without credentials or a wildcard. Production does not register that policy. No owner or tenant id is configured in the browser.

## Verification

```text
pnpm --filter @eaos/druchi-studio test
Test Files  3 passed (3)
Tests  13 passed (13)
```

```text
pnpm --filter @eaos/druchi-studio typecheck
tsc --noEmit
exit 0
```

```text
pnpm --filter @eaos/druchi-studio build
dist/assets/index-Dt2ZuG5x.js   264.06 kB
exit 0
```

```text
dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo
Passed!  - Failed: 0, Passed: 5, Skipped: 0, Total: 5
```

The API suite was rerun after the Development CORS registration. The EF model and migration were not changed.

Browser verification against `http://localhost:5088` and `http://localhost:5173` created `studio.theme.mode`, updated its value from `dark` to `light`, and deprecated it. Overview then showed that record. The configuration screen showed it as Deprecated, with product and tenant unavailable and no Delete action. Theme Designer still rendered. The theme localStorage key remained, and the AppConfiguration localStorage key was absent. The deprecated verification row remains in `SaaSManagementDB`.

## Still out of scope

Production authentication, tenant database routing, tenant and product configuration writes, a secret vault, and Theme Designer server persistence. Secret references can be displayed and deprecated, not created or edited, because the UI must not collect or invent a secret token. The detailed record is `docs/implementation/EAOS-DEV-002-frontend-integration.md`.

