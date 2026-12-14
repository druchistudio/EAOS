# EAOS-DEV-020 test isolation result

Status: **Implemented — Verified**

## Root cause

`EAOS.Host.Tests` loads `ControlPlaneTestIsolation` once per test process. That initializer creates one `EAOSIT…Control` database and points `ConnectionStrings__SaaSManagementDB` at it so the suite does not write `SaaSManagementDB`. Every test class in that process therefore shares one control-plane clone.

`OnboardingStore` calls `EnsureSmpIdentity` on that catalog. `EnsureIdentitySecurity` then opened a second connection and ran:

```sql
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_smp_identity_RecoveryToken_Token' ...)
    CREATE UNIQUE INDEX IX_smp_identity_RecoveryToken_Token ...
```

The existence check and the create are not atomic. Parallel test classes both saw the index missing and both tried to create it. SQL Server returned “index or statistics with name `IX_smp_identity_RecoveryToken_Token` already exists”. The session applock did not cover the connection that ran the `CREATE INDEX`.

The host-test log for that run then ended with `MSBUILD : error MSB4166: Child node "6" exited prematurely`. A killed test child does not run `IDisposable.Dispose` or `AppDomain.ProcessExit`, so the control database and the tenant databases created by the in-flight classes stayed on the server. A later passing run used a different control-database name and could not drop the previous run’s databases.

## What changed

Parallel tests still share one control database per process, because that is the isolation boundary: one process, one clone, routed through `ConnectionStrings__SaaSManagementDB`. They no longer create its schema concurrently.

- `SchemaInitializationGate` serializes `ControlPlaneDatabase.EnsureSchema` and `EnsureSmpIdentity` for one database inside the process.
- SMP identity DDL, including the recovery-token index, runs on the same connection that holds the exclusive applock.
- `CREATE INDEX` treats SQL errors 1913 and 1911 as “already created” and continues.
- The applock result is read with `SELECT`, not an output parameter.
- `ResetDevelopmentStore` is unchanged: only `SaaSManagementDB` and a name matching `^EAOSIT[A-Za-z0-9]+Control$` can be reset, and only with the existing confirmation phrase and Development environment. `IsolateControlDatabase` now refuses any name that is not `EAOSIT` plus 14 hex characters plus `Control`.

Tenant databases:

- Each test process takes a 6-character run id in `EAOS_INTEGRATION_TEST_RUN`. That variable is process-local. The application host does not set it.
- A class prefix is `EAOSIT` plus the run id plus 8 hex characters. `DropIntegrationDatabases` accepts only that shape, and only when the prefix belongs to the current run. `EAOSIT` alone is refused. A prefix from another run is refused.
- `CreateIfMissing`, `IsolateControlDatabase`, and dedicated catalogue creation record `EAOS_TestRunId`, `EAOS_TestPid`, and `EAOS_TestStartedUtc` on databases whose names start with the current run. Customer names and `SaaSManagementDB` are rejected if a test path tries to mark or isolate them.
- Class disposal and `try/finally` still drop the class prefix. Process exit drops the names this process registered. Both paths skip a database whose ownership does not match, and both preserve a database when a different process is connected. Connections still held by this process are cleared so the run can finish its own cleanup.
- Console lines record the database name and whether it was created, dropped, already absent, or preserved, with the reason.

Stale cleanup is `StaleIntegrationTestCleanup` in the host test assembly. The host does not call it on startup.

- A candidate must match the new `EAOSIT` plus run and class convention. `SaaSManagementDB`, `EAOS_commerce_*`, and `EAOS_academy_*` are not candidates.
- Ownership properties must be readable. A missing property, a database that cannot be opened, or an unknown process state preserves the database.
- The owning process must be dead or reused. The current process, or a live `dotnet` / `testhost` / `vstest.console` process that started before the database, preserves it.
- The database must be older than the lease. The default lease is 2 hours. Callers can pass a different lease.
- Another process’s session preserves the database.
- `Execute(dryRun: true)` is the inspection mode and does not drop. `Execute(dryRun: false)` drops only names that passed every check. Running it again is safe.

`ApiSqlFixture` and `SqlExpressFixture` now drop exactly `SaaSManagementDB_DEV002_ApiTests` and `SaaSManagementDB_DEV002_PersistenceTests` on dispose, unless another process is connected. They do not drop any other database.

## Tests

| Command | Result |
|---|---|
| `dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj` | Passed. 102 passed, 0 failed. |
| `dotnet test tests/server/EAOS.ModulePlatform.Tests/EAOS.ModulePlatform.Tests.csproj` | Passed. 40 passed, 0 failed. |
| `dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj` | Passed. 9 passed, 0 failed. |
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj` | Passed. 286 passed, 0 failed. |
| `dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj` | Passed. 11 passed, 0 failed. |
| `dotnet test tests/integration/EAOS.AppConfiguration.PersistenceTests/EAOS.AppConfiguration.PersistenceTests.csproj` | Passed. 7 passed, 0 failed. |

The host suite includes the new lifecycle tests:

- Eight parallel `EnsureSmpIdentity` calls on one control database complete, and the recovery-token table remains.
- A simulated test failure still drops the database from `finally`.
- A prefix from another run, the bare prefix `EAOSIT`, `SaaSManagementDB`, and `EAOS_commerce_tenant1de32389_commerce186bd46b` are refused. The customer-name reset check throws before a connection is opened.
- Stale cleanup dry-run keeps a new abandoned database inside the 2-hour lease, reports it as `would-drop` when the lease is zero, keeps a database owned by the live test process, and the execute mode drops only the abandoned name. A second execute does not see that name.

One full host run failed a single test: the stale scan opened a tenant database at the moment another parallel test dropped it. Unreadable ownership now preserves the candidate instead of failing the scan. The host suite was run again after that change and passed 102 tests. The other suites were already green and do not use that scan.

After the passing host suite, no `EAOSIT*` database remained. After the API and persistence suites, neither DEV002 database remained. The five protected databases and the four instance rows were unchanged. See `EAOS-DEV-020-CLEANUP-RESULT.md`.

## Source files

- `src/server/EAOS.Host/PlatformFoundation/SchemaInitializationGate.cs`
- `src/server/EAOS.Host/PlatformFoundation/IntegrationTestOwnership.cs`
- `src/server/EAOS.Host/PlatformFoundation/CatalogueDatabase.cs`
- `src/server/EAOS.Host/PlatformFoundation/ControlPlaneDatabase.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.Identity.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.IdentitySecurity.cs`
- `tests/server/EAOS.Host.Tests/ControlPlaneTestIsolation.cs`
- `tests/server/EAOS.Host.Tests/IntegrationTestDatabases.cs`
- `tests/server/EAOS.Host.Tests/StaleIntegrationTestCleanup.cs`
- `tests/server/EAOS.Host.Tests/IntegrationTestDatabaseLifecycleTests.cs`
- Host test classes that allocate an `EAOSIT` prefix now call `IntegrationTestDatabases.NewPrefix()`
- `tests/integration/EAOS.SaaSManagement.ApiTests/ApiSqlFixture.cs`
- `tests/integration/EAOS.AppConfiguration.PersistenceTests/SqlExpressFixture.cs`

## Remaining limitations

Stale cleanup does not run by itself. A test process that is killed still leaves its databases until someone runs `StaleIntegrationTestCleanup.Execute(dryRun: false)` after the lease. Databases created before ownership properties existed are preserved by that command; the 13 historical leftovers were removed by the explicit allow-list in this task, not by the stale command.

A session from another process stops both normal disposal and stale cleanup for that database. The run logs the name and the reason `active-connection`.
