# EAOS database inventory — investigation

Read-only inventory of the development SQL Server. No database was created, dropped, renamed, detached, or altered. `SaaSManagementDB` was not rebuilt. The four tenant databases were not modified. Application Instance rows were not modified. Nothing was committed or pushed.

The question was why SQL Server shows many EAOS databases while SMP → Application Instances shows four completed instances. The screen and the server are counting different things.

## What was counted

The read was taken on 2026-12-10, after 12:17 UTC, against `localhost\SQLEXPRESS2019` (`SUJAN\SQLEXPRESS2019`), SQL Server 15.0 Express. The connection is the same development integrated-security setting used by the hosts. The connection string is not repeated here.

`sys.databases` then contained **18 EAOS-related databases**:

| Group | Count |
|---|---|
| SaaS Management / control plane (`SaaSManagementDB`) | 1 |
| Live Commerce and Academy tenant databases (`EAOS_…`) | 4 |
| Isolated host-test control plane (`EAOSITcf6cee10Control`) | 1 |
| Leftover host-test tenant databases (`EAOSIT…` without `Control`) | 12 |
| **Total** | **18** |

The reported figure of 16 is the same population. This server also hosts unrelated user databases (`DCC_*`, `DruChiStudio_DCC`, `DruChiStudio_DCS`, `SolutionBooks`, `SSLRINDUSTRIES`, and file-path database names). Those are not EAOS application databases, they carry none of the EAOS control, SMP identity, platform, or tenant-identity markers, and they are outside this inventory. One of those file-path databases is `RECOVERY_PENDING`; it was not opened or repaired.

All 18 EAOS-related databases were `ONLINE`. SQL `create_date` below is the server local time. On this machine that is UTC+5:30, so 11:34 local is 06:04 UTC.

No `testhost`, `vstest.console`, or `dotnet test` process was running at the time of the read. The only session on an EAOS database was SQL Server Management Studio connected to `SaaSManagementDB`. The running EAOS hosts do not have these test databases open.

## Why SMP shows four instances

SMP → Application Instances calls `GET /api/v1/platform/management/instances`. That handler is `OnboardingService.ManagementInstances`. It reads `[control].[Instance]` from the catalog resolved by `SaaSManagementConnection`.

The running hosts do not set `ConnectionStrings__SaaSManagementDB`. The resolver then uses `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`, whose catalog is `SaaSManagementDB`. `start-druchi-studio.ps1` starts `EAOS.Host` with the `EAOS.Host` launch profile and does not point the host at an `EAOSIT…Control` database.

`SaaSManagementDB.control.Instance` contains exactly four rows. All four are `ProvisioningState = Completed` and `Status = ready`:

| Instance ID | Tenant ID | Application | Database |
|---|---|---|---|
| `commerce-186bd46b` | `tenant-1de32389` | commerce | `EAOS_commerce_tenant1de32389_commerce186bd46b` |
| `commerce-91a04eb2` | `tenant-dadac49d` | commerce | `EAOS_commerce_tenantdadac49d_commerce91a04eb2` |
| `academy-f7b20fe0` | `tenant-81c77fcd` | academy | `EAOS_academy_tenant81c77fcd_academyf7b20fe0` |
| `academy-ebdfaafd` | `tenant-7714ec69` | academy | `EAOS_academy_tenant7714ec69_academyebdfaafd` |

The matching `[control].[Tenant]` names are Dev Commerce Silver, Dev Commerce Gold, Dev Academy Basic, and Dev Academy Intermediate.

None of the `EAOSIT*` names appear in `SaaSManagementDB.control.Instance`. SMP cannot display them, because the screen lists instance rows in the live control plane, not every database on the SQL Server instance.

The extra instance rows live only inside `EAOSITcf6cee10Control`. That catalog is a test-process copy. The running host never opens it.

## How a database gets its name

Live tenant databases are named by `TenantDatabaseNames.Create` in `src/server/EAOS.Host/PlatformFoundation/TenantDatabaseNames.cs`:

`{prefix}_{applicationCode}_{tenantId}_{instanceId}`

Hyphens are removed. The host configuration `TenantDatabases:NamePrefix` in `src/server/EAOS.Host/appsettings.json` is `EAOS`. Creation is `TenantSqlDatabase.CreateIfMissing` in `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.cs`: `CREATE DATABASE` on `master`, then `SET AUTO_CLOSE OFF`, then platform migrations and the tenant `identity` schema.

Host integration tests use a different prefix, built in each test class as:

`"EAOSIT" + Guid.NewGuid().ToString("N")[..8]`

`DropIntegrationDatabases` refuses any prefix that does not start with `EAOSIT`, then drops `sys.databases` names `LIKE prefix + '%'`. It drops one test class’s prefix. It does not drop every `EAOSIT*` database, and it does not drop `SaaSManagementDB`.

There is no Testcontainers or containerized SQL Server fixture in this repository. The tests use the local Express instance.

`DevelopmentDatabaseCleanup` is an exact-name allow-list of 11 historical development databases from an earlier implementation. None of those names are on the server now. It is not the source of the current leftovers, and it was not run.

## Complete inventory

Schema markers used below, each as present or absent:

- `control.Plugin` and `control.Instance` — control plane
- `smp_identity.AspNetUsers` — SMP identity
- `platform.MigrationHistory` — tenant platform migrations
- `identity.AspNetUsers` — tenant identity

### Control plane and live tenants — retain

| Database | Created (server local) | Category | Instance | Tenant / application | Created by | Referenced by the running application | Disposition |
|---|---|---|---|---|---|---|---|
| `SaaSManagementDB` | 2026-12-10 07:37:57 | SaaS Management Platform and control plane | none — it stores the instance rows | none | Clean rebuild of the development control catalog. Schema is `ControlPlaneDatabase.EnsureSchema` and `CatalogueDatabase.EnsureLoaded`. SMP identity is `TenantSqlDatabase.EnsureSmpIdentity`. | Yes. This is the catalog the hosts resolve. It has `control.Plugin`, `control.Instance`, and `smp_identity`. It has no tenant `platform` or `identity` schema. | Retain. |
| `EAOS_commerce_tenant1de32389_commerce186bd46b` | 2026-12-10 07:40:16 | Commerce tenant instance | `commerce-186bd46b` | `tenant-1de32389` / commerce | `TenantSqlDatabase.CreateIfMissing` during development seeding of Dev Commerce Silver. Name from `TenantDatabaseNames.Create` with prefix `EAOS`. | Yes. The completed instance row points at this name. Markers: platform migrations and tenant identity. No control plane and no SMP identity. | Retain. |
| `EAOS_commerce_tenantdadac49d_commerce91a04eb2` | 2026-12-10 07:40:20 | Commerce tenant instance | `commerce-91a04eb2` | `tenant-dadac49d` / commerce | Same path, Dev Commerce Gold. | Yes. | Retain. |
| `EAOS_academy_tenant81c77fcd_academyf7b20fe0` | 2026-12-10 07:40:24 | Academy tenant instance | `academy-f7b20fe0` | `tenant-81c77fcd` / academy | Same path, Dev Academy Basic. | Yes. | Retain. |
| `EAOS_academy_tenant7714ec69_academyebdfaafd` | 2026-12-10 07:41:51 | Academy tenant instance | `academy-ebdfaafd` | `tenant-7714ec69` / academy | Same path, Dev Academy Intermediate. | Yes. | Retain. |

### Isolated test control plane — eligible for later cleanup

| Database | Created (server local) | Category | Instance | Tenant / application | Created by | Referenced by the running application | Disposition |
|---|---|---|---|---|---|---|---|
| `EAOSITcf6cee10Control` | 2026-12-10 11:34:51 | Integration-test database (control-plane clone) | 20 rows, all test ids; none are the four live instances | 18 test tenants | `ControlPlaneTestIsolation` in the `EAOS.Host.Tests` process. See the dedicated section below. | No. No test host is connected. The running hosts resolve `SaaSManagementDB`. Markers match a control plane: 15 plugins, 20 instances, 18 tenants, `smp_identity` present with 0 users. No tenant platform history and no tenant identity. | Eligible for cleanup later. Not deleted in this investigation. |

### Leftover integration-test tenant databases — eligible for later cleanup

Every database in this table was created between 11:35:14 and 11:36:01 server local time, in the same minute as `EAOSITcf6cee10Control`. The eight-character fragment is a per-test-class `Guid.NewGuid()` prefix. The tenant and instance fragments are also generated at runtime. Those fragments do not appear in source. A specific class cannot be tied to a specific prefix after the fact, because the prefix is random and the process that created it is gone.

They were created by `OnboardingService.Provision` through `TenantSqlDatabase.CreateIfMissing` and `TenantDatabaseNames.Create`, with prefix `EAOSIT` plus eight hex characters. The test projects that do this are in `tests/server/EAOS.Host.Tests`. Classes that own a prefix and call `DropIntegrationDatabases` from `Dispose` include `TenantProvisioningTests`, `OnboardingServiceTests`, `OnboardingApiTests`, `ApplicationLaunchTests`, `ControlPlaneIsolationTests`, `CommerceRuntimeTests`, `RuntimeMetadataTests`, `IdentityIntegrationTests`, `IdentityBoundaryTests`, `IdentityAuthenticationTests`, `IdentityApplicationServiceTests`, `AuthorizationTests`, `SmpIdentityInitializationTests`, `SmpAuthorizationTests`, `DevelopmentIdentityProvisionerTests`, `PaymentVerificationTests`, `CommerceCatalogueInventoryTests`, and `TenantSqlDatabaseTests`.

Two instance ids under one prefix and one tenant match tests that provision two Commerce instances for one tenant, notably `TenantProvisioningTests.One_tenant_gets_independent_databases_and_a_busy_lease_is_retryable`. A Commerce database and an Academy database under one prefix match a class that provisions both applications. That pattern is evidence of origin, not a unique class assignment.

None of these names are in `SaaSManagementDB.control.Instance`. Their instance rows exist only in `EAOSITcf6cee10Control`. No running host references them.

| Database | Created (server local) | Category | Instance in the test control plane | Tenant / application | State of that test row | Schema on disk | Disposition |
|---|---|---|---|---|---|---|---|
| `EAOSIT69dfd0e6_commerce_tenant9af5a2d3_commerce9077e492` | 11:35:14 | Integration-test Commerce tenant | `commerce-9077e492` | `tenant-9af5a2d3` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. |
| `EAOSIT0b7a8a10_commerce_tenant71e9c8b2_commercec56169e3` | 11:35:15 | Integration-test Commerce tenant | `commerce-c56169e3` | `tenant-71e9c8b2` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. |
| `EAOSITabdc3f38_commerce_tenantb027a354_commerce4fa66c1f` | 11:35:16 | Integration-test Commerce tenant | `commerce-4fa66c1f` | `tenant-b027a354` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. Same tenant and prefix as the next row. |
| `EAOSITf3590d1b_commerce_tenant281a5580_commerce11918418` | 11:35:21 | Integration-test Commerce tenant | `commerce-11918418` | `tenant-281a5580` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. Same tenant and prefix as `commerce53810537`. |
| `EAOSIT7654deb4_commerce_tenantb77e7ea0_commerce584c362d` | 11:35:34 | Integration-test Commerce tenant | `commerce-584c362d` | `tenant-b77e7ea0` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. |
| `EAOSITd7db3977_commerce_tenant45fe7ac2_commerce78a78db5` | 11:35:38 | Integration-test Commerce tenant | `commerce-78a78db5` | `tenant-45fe7ac2` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. |
| `EAOSIT69dfd0e6_academy_tenant53cc8607_academye0c83cdb` | 11:35:41 | Integration-test Academy tenant | `academy-e0c83cdb` | `tenant-53cc8607` / academy | Completed | platform + tenant identity | Eligible for later cleanup. Same prefix as `commerce9077e492`. |
| `EAOSITabdc3f38_commerce_tenantb027a354_commercea1f4f028` | 11:35:42 | Integration-test Commerce tenant | `commerce-a1f4f028` | `tenant-b027a354` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. Second instance of the same test tenant. |
| `EAOSITf3590d1b_commerce_tenant281a5580_commerce53810537` | 11:35:44 | Integration-test Commerce tenant | `commerce-53810537` | `tenant-281a5580` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. Second instance of the same test tenant. |
| `EAOSITf71adecc_commerce_tenant205c3235_commerce82226a05` | 11:35:51 | Integration-test Commerce tenant | `commerce-82226a05` | `tenant-205c3235` / commerce | Completed | platform + tenant identity | Eligible for later cleanup. |
| `EAOSIT7654deb4_commerce_tenantb77e7ea0_commercec0e93fe5` | 11:35:57 | Integration-test Commerce tenant | `commerce-c0e93fe5` | `tenant-b77e7ea0` / commerce | `Initializing` at read time | platform + tenant identity already present | Eligible for later cleanup. The row was still `Initializing` when the process died, after the database and its schema had been created. |
| `EAOSITdcf62eba_commerce_tenant3215f94f_commerce6ab39ddb` | 11:36:01 | Integration-test Commerce tenant, interrupted | `commerce-6ab39ddb` | `tenant-3215f94f` / commerce | `DatabaseCreating` | No user tables. Only the built-in `dbo` and database-role schemas. | Eligible for later cleanup. `CREATE DATABASE` committed, then the process died before migrations. |

`EAOSITcf6cee10Control` also contains instance rows whose databases are already gone: `commerce-6a8a024d`, `commerce-73330521`, `commerce-9b0aefcb`, `commerce-f116b339`, and `commerce-fc15eeec`, plus academy rows still `Pending` with an empty database name (`academy-9ca712d9`, `academy-bfb663d5`, `academy-c5f702ce`). Those rows are leftover bookkeeping inside the test control plane. The missing databases were dropped by a test method that calls `DropIntegrationDatabases` itself, or were never created. They are not a second set of live databases.

## `EAOSITcf6cee10Control`

### Which fixture created it

`tests/server/EAOS.Host.Tests/ControlPlaneTestIsolation.cs`.

The class is marked `[ModuleInitializer]`. Its static constructor runs once when the `EAOS.Host.Tests` assembly loads in a test process, before any test class:

```csharp
DatabaseName = "EAOSIT" + Guid.NewGuid().ToString("N")[..8] + "Control";
CatalogueDatabase.IsolateControlDatabase(DatabaseName);
```

`cf6cee10` is that process’s random eight hex characters. The name matches this formula and no other formula in the repository. `CatalogueDatabase.DedicatedConnectionString` can also create `EAOSIT{8hex}Catalogue` and `EAOSIT{8hex}Models` for individual catalogue tests. Those suffixes are not present on the server. The `Control` suffix is only produced by `ControlPlaneTestIsolation`.

`IsolateControlDatabase` in `src/server/EAOS.Host/PlatformFoundation/CatalogueDatabase.cs` then:

1. Opens `master` through `SaaSManagementConnection.Resolve("master")`.
2. Runs `CREATE DATABASE [EAOSITcf6cee10Control]` if it is missing.
3. Sets `AUTO_CLOSE OFF`.
4. Sets the process environment variable `ConnectionStrings__SaaSManagementDB` to that catalog.
5. Runs `ControlPlaneDatabase.EnsureSchema` and `CatalogueDatabase.EnsureLoaded`.

From that moment, every component in that test process that calls `SaaSManagementConnection.Resolve()` uses the isolated catalog. That includes `OnboardingStore`, which constructs `ControlPlaneDatabase` and calls `EnsureSmpIdentity` on the catalog. The 15 plugin rows are the seeded catalogue. The 20 instance rows and 18 tenant rows are what the test methods wrote into this shared clone. SMP identity exists as a schema with zero users.

The environment variable is process-local. It does not change the development JSON file and does not change the already-running EAOS hosts. Those hosts keep using `SaaSManagementDB`.

### Why the name ends in `Control`

The suffix tells the reset guard which catalog a test is allowed to wipe.

`ControlPlaneDatabase.ResetDevelopmentStore` allows only `SaaSManagementDB` or a name matching `^EAOSIT[A-Za-z0-9]+Control$`. Every other catalog is refused. The suffix is how a disposable test control plane is distinguished from a tenant database and from the real SaaS Management database. It is intentional. It is not a tenant, an application code, or an instance id.

### Temporary, and why it is still here

It is a temporary per-process database. It is not seeded as a permanent development catalog.

The only cleanup registered for it is:

```csharp
AppDomain.CurrentDomain.ProcessExit += (_, _) =>
{
    try { CatalogueDatabase.DropControlDatabase(DatabaseName); }
    catch (Exception ex) { Console.Error.WriteLine(ex); }
};
```

`DropControlDatabase` drops that exact name from `master` after `ALTER DATABASE … SET SINGLE_USER WITH ROLLBACK IMMEDIATE`. The handler swallows every exception and writes it to standard error. It does not fail the process, and that error disappears when the process is gone.

`AppDomain.ProcessExit` runs when the test process exits normally. It does not run when the test host is terminated. `DropIntegrationDatabases` in a test class also cannot drop this database, because each class uses a different eight-character prefix. `EAOSITcf6cee10` is the module initializer’s prefix, not a test class prefix.

The database was created at 11:34:51 server local time (06:04:51 UTC). The host-test log that starts at 2026-12-10T06:04:33Z is the matching process. That run failed inside `ApplicationLaunchTests` while `OnboardingStore` was calling `EnsureSmpIdentity` on the shared control catalog: SQL Server reported that index `IX_smp_identity_RecoveryToken_Token` already existed on `RecoveryToken`. Parallel test classes construct `OnboardingService` against the same isolated catalog, so they race to create that index. The run then ended with:

`MSBUILD : error MSB4166: Child node "6" exited prematurely. Shutting down.`

The log records `ended_at: 2026-12-10T06:06:03.441Z`, about 90 seconds after the start and about two seconds after the last leftover database (`EAOSITdcf62eba…` at 11:36:01 local). A child node that exits prematurely is killed. `IDisposable.Dispose` on the in-flight test classes does not run, and `ProcessExit` does not run. Both cleanup paths were skipped.

A second host-test run started at 2026-12-10T06:06:08Z and passed 92 tests. That process had its own `EAOSIT{other}Control` name. It exited normally, so its own control database and its own tenant prefixes were dropped. It does not drop another process’s `EAOSITcf6cee10Control`, and it does not drop tenant databases whose prefix belongs to the crashed process.

That is why this control database is still present, and why the other `EAOSIT*` databases from 11:35–11:36 have the same origin.

### The other `EAOSIT*` databases

They are the tenant databases created by test classes inside that same crashed `EAOS.Host.Tests` process. They are not further control-plane clones. Their names follow `TenantDatabaseNames.Create`, and the ones that finished provisioning contain `platform.MigrationHistory` and `identity.AspNetUsers`.

Their intended cleanup is the test class `Dispose` method calling `DropIntegrationDatabases(prefix)`. Classes that had already finished did drop their databases. Classes that were still provisioning when MSBuild shut the child down left theirs behind. The empty `EAOSITdcf62eba…` database, whose control row is still `DatabaseCreating`, is the one interrupted between `CREATE DATABASE` and the first migration.

They are temporary. They were retained only because the process that owned them was terminated before disposal.

## What is not in this set

- No `EAOSIT*Catalogue` or `EAOSIT*Models` database is present. Those are per-test catalogue copies dropped by `CatalogueDatabase.DropControlDatabase` from the test that opened them.
- No `EAOSIT*_SmpIdentity` database is present. SMP identity for this crashed process was created inside `EAOSITcf6cee10Control`, which is why the index race happened there.
- No unit-test database was found. The host unit and integration tests that touch SQL Server use the `EAOSIT` prefix on this Express instance. They are integration-test databases, not a separate unit-test catalog.
- No current database is unexplained. The 13 `EAOSIT*` databases are one crashed test process. The other five are the live control plane and the four development tenants.

## Recommended disposition

This investigation did not delete anything. The disposition below is a recommendation for a later, explicit cleanup.

| Disposition | Databases |
|---|---|
| Retain | `SaaSManagementDB` and the four `EAOS_commerce_…` / `EAOS_academy_…` databases. They are the live control plane and the four completed Application Instances. |
| Eligible for later cleanup | `EAOSITcf6cee10Control` and the twelve `EAOSIT…` tenant databases listed above. They are orphaned output of one terminated `EAOS.Host.Tests` process. They are not referenced by `SaaSManagementDB.control.Instance` or by a running test host. |
| Leave untouched | Every non-EAOS database on the same SQL Server instance. |

A later cleanup of the `EAOSIT*` names would be a separate decision. It must refuse `SaaSManagementDB` and the four `EAOS_` tenant databases. `DevelopmentDatabaseCleanup` cannot do this job: its allow-list is a different set of historical names.

## Conclusion

SMP displays four instances because it reads the four completed rows in `SaaSManagementDB.control.Instance`. SQL Server shows more databases because a database is not an Application Instance.

Five of the databases are the application itself: one control plane, two Commerce tenants, and two Academy tenants. The other thirteen were created at 11:34–11:36 server local time by a single `EAOS.Host.Tests` process. `ControlPlaneTestIsolation` created `EAOSITcf6cee10Control` so that process would not write the real control plane. The test classes then created tenant databases under their own `EAOSIT` prefixes. MSBuild shut that test child down prematurely (`MSB4166`) after a parallel SMP-identity index failure, so class disposal and the `ProcessExit` drop never ran. A later passing run cleaned only its own databases.

The running hosts still use `SaaSManagementDB`. The test instance rows remain inside the isolated control database, which the SMP screen does not open.
