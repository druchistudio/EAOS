# EAOS-DB-AUDIT-001 report

Read-only audit of the development `SaaSManagementDB`. No database, tenant, or instance was created, dropped, renamed, or updated. No migration was run. No JSON store was reset or imported. The branch and working tree were left in place apart from this report and `docs/database/SaaSManagementDB-Structure.md`. Nothing was committed or pushed.

The physical schema, with every user table and every column, is in `docs/database/SaaSManagementDB-Structure.md`.

## Inspection identity

| Item | Value |
|---|---|
| Catalog read | 2026-12-10T00:43:01Z |
| Later reads | Same session, still read-only |
| Server | `SUJAN\SQLEXPRESS2019` |
| Engine | SQL Server 15.0.2000.5 RTM, Express Edition (64-bit) |
| Database | `SaaSManagementDB`, id 35, ONLINE, SIMPLE recovery, 80 MB |
| Collation | `SQL_Latin1_General_CP1_CI_AS` |
| Connection used | Integrated security to `localhost\SQLEXPRESS2019`, database `SaaSManagementDB`, encrypt and trust-server-certificate on |
| Why that connection | `ConnectionStrings__SaaSManagementDB` was unset at process, user, and machine scope. `SaaSManagementConnection` then reads `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`. |
| Credentials | Not printed. That development entry has no SQL password. |

`EAOS.Host` does not store its own connection string. It calls the same resolver, so both the host API and the SaaS Management API use this server and this database when the environment variable is unset and the development file is the one on disk. `EAOS.SaaSManagement.Host/appsettings.json` leaves the connection empty. The Development file is what supplies it.

## Registered mobile number

Tenant registration does not collect or store a mobile number.

| Step | What exists |
|---|---|
| Screen | `OnboardingScreen` posts `{ organizationName, adminEmail }` to `POST /api/v1/platform/onboarding/tenants`. The fields are organization name and admin email. |
| Request | `RegisterTenantRequest` has `OrganizationName` and `AdminEmail` only. |
| Validation | `OnboardingService.RegisterTenant` checks name length and a simple email shape. It does not accept a phone. |
| Model | `StoredTenant` has `Id`, `OrganizationName`, `AdminEmail`, `Status`, `RegisteredAtUtc`. |
| SQL | `[control].[Tenant]` columns are `StoreId`, `Id`, `OrganizationName`, `AdminEmail`, `Status`, `RegisteredAtUtc`. |
| Write | Insert lists those columns. A later status change saves the store again with the same columns. There is no update path that could write a mobile. |
| Read | `ManagementTenantSummary` exposes id, name, email, and status. The SMP tenant list shows email, not a phone. |

`AdminEmail` is `nvarchar(200) NOT NULL`, no default, unique per store with `StoreId`, not encrypted, and not stored in a separate normalized column. The application trims it and compares it case-insensitively.

A mobile number exists only on other objects:

- `access-control.json` user property `mobileNormalized`, written by `GrantVerifiedAccess`, not by `RegisterTenant`. The host file `src/server/EAOS.Host/data/platform-foundation/access-control.json` has one user. `mobileNormalized` and `emailNormalized` are both empty. Normalization, when a value is present, keeps a leading `+` and 8 to 15 digits.
- `identity.AspNetUsers.PhoneNumber`, created by `EnsureTenantIdentity` in an instance database. That table was not present in `SaaSManagementDB` or in the nine EAOS databases opened below. `CreateIdentityUser` does not write `PhoneNumber`. `UpdateIdentityProfile` can overwrite it, including clearing it. Those methods are not the tenant registration path.

The login label "Email address or mobile number" is workspace discovery. It looks up an existing user. It does not register a tenant and it does not insert a mobile.

## Tenant and instance counts

The figure 179 is not the tenant count. `[control].[Tenant]` has **226** rows. A count of 179 does occur twice in `[control].[InstancePlugin]`: plugin id `purchase`, and plugin id `sales`.

| Measure | Count |
|---|---|
| Tenants | 226 |
| Stores (`control.Setting`, one row per foundation directory) | 176 |
| Stores that have at least one tenant | 176 |
| Tenant applications | 230 |
| Application instances | 232 |
| Completed | 211 |
| Failed | 4 |
| RecoveryRequired | 16 |
| Pending | 1 |
| DatabaseCreating, Migrating, Initializing | 0 |
| Instances with no database name | 1 |
| Completed whose assigned database is missing | 208 |
| Completed whose database exists and was opened | 3 |
| Existing but not opened, among assigned databases | 0 |
| RecoveryRequired whose database is missing | 16 |
| Failed whose database is missing | 4 |
| Assigned names that exist and are inaccessible | 0 |
| Databases present with no instance row (`EAOSLN…`) | 6 |
| Duplicate database names | 0 |
| Duplicate hostnames | 0 |
| Completed instances with no verified hostname | 0 |

Tenant status: 202 active, 17 registered, 7 suspended. Registration dates: 181 on 2026-12-08, 40 on 2026-12-09, 5 null. 225 admin emails end in `@example.com`. One does not: organization `DruChi Demo`. The address was not copied into this report.

Organization names are dominated by fixture names: North Trading 25, Http Trading 14, Import Trading 12, Other Campus 12, Parallel Trading 12, Two Shops 12, Campus Academy 11, South Trading 10. These rows are control-plane stores left behind in the shared development catalog.

### Configured development store

`src/server/EAOS.Host/data/platform-foundation` hashes to store `cp3cc21848e0873ec9c979`. That store is the one the host process uses. It is not 179 tenants. It contains:

| Organization | Application | Instance | State | Database | Physical |
|---|---|---|---|---|---|
| Browser Commerce | | none | tenant registered | | no instance |
| Live North | commerce | commerce-e70f1bdd | Completed / Verified / ready | `EAOS_commerce_tenant11306bd2_commercee70f1bdd` | ONLINE, opened |
| Live North | academy | academy-313d334c | Completed / Verified / ready | `EAOS_academy_tenant11306bd2_academy313d334c` | missing |
| Payment Academic Demo | academy | academy-9d37b041 | RecoveryRequired / Unavailable | `EAOS_academy_tenant869359a8_academy9d37b041` | missing, no subdomain row |
| Campus Academy | academy | academy-aa1e554c | RecoveryRequired / Unavailable | `EAOS_academy_tenante88f2865_academyaa1e554c` | missing, no subdomain row |
| North Trading | commerce | commerce-b02a9969 | RecoveryRequired / Unavailable | `EAOS_commerce_tenantb7834f88_commerceb02a9969` | missing, no subdomain row |
| Payment Commerce Demo | commerce | commerce-01f9ac84 | RecoveryRequired / NameAssigned | `EAOS_commerce_tenant577feefb_commerce01f9ac84` | missing, no subdomain row |
| DruChi Demo | commerce | commerce-e6da282b | Pending / NameAssigned, instance status ready | no name | no database |

`Unavailable` is what `GET /api/v1/platform/management/databases` writes. `Verified` plus the missing-database error is what `PrepareDatabase` writes. Live North academy is still `Completed`. A later database-list call for this store has not run since that academy database disappeared. This audit did not call that endpoint, because the call would change the row.

### The three databases that exist for a Completed instance

Each opened in 96–195 ms. Each has `platform.MigrationHistory`, `platform.SchemaOwner`, and `platform.AppConfiguration`. None has an `identity` schema.

| Instance | Organization | Database | Open | Succeeded migrations | Plugin schemas |
|---|---|---|---|---|---|
| commerce-e70f1bdd | Live North | `EAOS_commerce_tenant11306bd2_commercee70f1bdd` | yes | 6 | product catalogue, inventory, purchase, sales |
| commerce-4a872126 | North Retail 012A | `EAOS_commerce_tenant4ea3555a_commerce4a872126` | yes | 12 | those four, plus warehouse management |
| commerce-5a0b84a1 | Profile Trading | `EAOSIT1b88cab3_commerce_tenant5fc1567b_commerce5a0b84a1` | yes | 6 | product catalogue, inventory, purchase, sales |

North Retail 012A belongs to store `cpc67e66b77dcabf6138ec`, directory `.runtime/impl012-build/data/platform-foundation`. Profile Trading belongs to store `cp8bb976e27198d2f15833`. That directory is not among the `platform-foundation` folders currently in the repo. Its `ConnectionProfileId` is `profile-f425f3c2`, and `control.ConnectionProfile` has no rows. Provisioning does not open SQL Server through that id. There is no per-instance server column. All three databases are on `SUJAN\SQLEXPRESS2019`.

`ProvisioningStartedAtUtc` is the last in-progress stamp. The Completed save does not set a completion time. There is no updated-at column.

- Live North commerce: 2026-12-08T14:41:58Z, hostname `commerce-e70f1bdd.commerce.localhost`, verified subdomain.
- North Retail 012A: 2026-12-09T00:32:19Z, hostname `commerce-4a872126.commerce.localhost`, verified subdomain.
- Profile Trading: 2026-12-08T14:37:59Z, hostname `commerce-5a0b84a1.commerce.localhost`, verified subdomain.

### Orphan databases

Six databases match `EAOSLN%`, are ONLINE, and are named by no instance. The prefix is not in the source tree. Each opened. Each has platform migration history and application schemas (commerce plugins, or academic structure, attendance, and admission). One also has credit-collections. None has `identity`. They were not dropped and not attached to a new instance.

## Why Completed survives a missing database

`ProvisioningState` is a column. Nothing at process start compares it with `sys.databases`.

`PrepareDatabase` sets `RecoveryRequired`, writes `The registered application database is missing. It was not recreated.`, saves, and throws `409 recovery-required` when the state is already `Completed` and `Exists` returns false. `CreateIfMissing` is not called on that path. `RetryProvisioning` refuses both `Completed` and `RecoveryRequired`.

That check runs only when something calls `PrepareDatabase`: provision, launch, plugin activation, ready, or commerce open. `Launch` does not catch the exception, so the saved `RecoveryRequired` remains.

The other check is `ManagementDatabases`, and its only production caller is `GET /api/v1/platform/management/databases`. It loads **one** store, the foundation directory of that process. It does not scan the other 175 stores. For each `Completed` row it calls `Exists`. If that returns false it sets `RecoveryRequired` and `DatabaseAvailability = Unavailable`, then saves once. It never creates a database. If `Exists` throws `SqlException`, including a timeout, the method ends before `Save`, so the rows stay `Completed`.

`ResolveHost` and workspace discovery do not call `Exists`. A verified hostname for a `Completed` instance still resolves as available after the database is gone.

Test dispose explains the bulk of the 208 rows. `DropIntegrationDatabases` drops every database with that test's `EAOSIT…` prefix. `DeleteStore` is called only from `ControlPlaneIsolationTests`, `IdentityBoundaryTests`, and `ApplicationLaunchTests`. The other host tests drop the database and leave the control-plane rows. Those rows were already `Completed`. Nothing launches them again, so they never move to `RecoveryRequired`.

The same shape exists inside the real host store: Live North academy is `Completed` and its database is absent. That one is not explained by a temp-directory test that forgot `DeleteStore`. It means this store's database-list reconciliation has not run since that database disappeared. The three `Unavailable` rows in the same store show that the list reconciliation did run at an earlier time, for instances that were then `Completed` and missing.

A missing database must become `RecoveryRequired` and must not be recreated. The code does that when `PrepareDatabase` or the database-list endpoint runs and `Exists` returns false. It did not run for the 208 rows. This audit did not run it either.

Every one of the 208 still has a verified subdomain hostname. Hostname presence is not a database check.

The full list is Appendix A. Columns the schema does not have are stated there rather than invented: no completion timestamp, no server name, no separate active flag.

## SQL Server timeout

Three `Failed` instance rows store this text in `ProvisioningError`, truncated at 500 characters:

`Connection Timeout Expired. The timeout period elapsed during the post-login phase. The connection could have timed out while waiting for server to complete the login process and respond; Or it could have timed out while attempting to create multiple active connections.`

| Organization | Instance | Database name now | Physical |
|---|---|---|---|
| Commerce 88b51b | commerce-48bfe418 | `EAOSIT6eb4ae05_commerce_tenantdfb7e634_commerce48bfe418` | missing |
| commerce 6749c7 | commerce-6700db8f | `EAOSIT2fc7493c_commerce_tenant48309daf_commerce6700db8f` | missing |
| commerce 22ac28 | commerce-dd7bd9e5 | `EAOSIT2ee7aa2d_commerce_tenant7f2437eb_commercedd7bd9e5` | missing |

A fourth failure is a deadlock: `Transaction (Process ID 51) was deadlocked on lock resources with another process and has been chosen as the deadlock victim.` Instance `commerce-68093f31`, database also missing now.

The reported phase timings fit the driver default, not a login or TLS failure:

| Phase | Reported | Reading |
|---|---|---|
| Pre-login | 25 ms | Network and instance discovery were fast. |
| Handshake | 158 ms | TLS was not the stall. |
| Login initialization | 0 ms | |
| Authentication | 1 ms | Integrated security completed. |
| Post-login | 14,048 ms | The session did not finish initializing before the budget ran out. |

The development connection string does not set `Connect Timeout`, `Pooling`, `Max Pool Size`, or `Connect Retry Count`. `SqlConnectionStringBuilder` applies Connect Timeout 15 seconds, pooling on, max pool size 100, min pool size 0. 14,048 ms of post-login inside a 15-second budget is the post-login failure mode. It is not the pool-wait message (`timeout period elapsed prior to obtaining a connection from the pool`).

Evidence on this instance at inspection:

- SQL Server started 2026-12-01 04:18:50. The audit connection to `SaaSManagementDB` opened in 56–79 ms because the database was already open.
- All 43 user databases have `AUTO_CLOSE ON`. `model`, `master`, `msdb`, and `tempdb` do not. `CREATE DATABASE` in `TenantSqlDatabase.CreateIfMissing` does not turn auto-close off, and every `EAOS…` database created on 8–9 December also has it on. The next connection to a closed database does the database open during post-login.
- One user database is `RECOVERY_PENDING`: `D:\SBDATA\ASK\NT\SBDATA-23-24\NAGENDRATRADINGCO256.MDF`. It was not opened. A database stuck in recovery shares the instance with provisioning.
- The instance also holds many databases that are not EAOS databases, including one of about 3.6 GB, all with auto-close on. They were not opened and their names are not listed here.
- No server or database trigger exists, so a login trigger is not the cause.
- User sessions at inspection: 11. SQL committed memory: about 349 MB of about 15.8 GB physical. `RESOURCE_SEMAPHORE` has accumulated about 150 seconds across 12 waits since startup. That is memory-grant waiting over nine days, not a current exhausted grant. `PAGEIOLATCH_SH` and `ASYNC_IO_COMPLETION` have accumulated substantial IO wait since startup.
- `TenantSqlDatabase.Open` treats SQL error `-2` (client timeout) as transient and retries while `attempt < RetryLimit`. The configured limit is 3, so a timeout is tried again. The failed `SqlConnection` is not disposed in that catch. Control-plane `Open` does not retry. Command timeout is 30 seconds on tenant commands and 60 seconds on control-plane commands. Those are command timeouts, not the connect timeout that produced this message.
- Host and SaaS Management both target this instance and `SaaSManagementDB` under the configuration above. Tenant work then changes the catalog. Concurrent provision calls in one host process take one lock. A second process waits on an application lock. Tests still run many processes against one Express instance, which matches the stored deadlock.

A timeout during `Provision` is caught and saved as `Failed`, with status left at `provisioning`. That is what the three rows show. It does not save `Completed`.

A timeout during `Exists` on `Launch` or on `GET /databases` does not enter the missing-database branch, because that branch requires `Exists` to return false. The exception leaves the previous `Completed` value in place. So a failed connection check can preserve a stale `Completed` row. It does not create that row. The 208 missing `Completed` rows have a null `ProvisioningError`. They are the drop-without-reconcile case, not the stored timeout text.

Raising the connect timeout is not supported as the first change. The budget is already long enough for a healthy open of these 16 MB EAOS databases (they opened in about 0.1–0.2 s while warm). The failure mode is post-login work on an instance with auto-close, a recovery-pending database, and other large databases.

## Plugin persistence

There is no plugin catalogue table.

### Global catalogue

Authoritative data for onboarding and the SMP plugin screen is the compiled `PlatformCatalogue.Plugins` list: product-catalogue, inventory, purchase, sales, credit-collections, jobwork, online-ordering, accounts, academic-structure, student-admission, attendance, examination, fees, timetable, warehouse-management.

| Item | Where it lives |
|---|---|
| Id, name, description, features, application, mandatory, dependencies, price | `PluginSeed` in source |
| Version | Literal `1.0.0` in `Manifest` and in the management summary |
| Publisher | Literal `druchi` |
| Compatibility | Literal `^1.0.0` |
| Permissions and entitlements | Built in memory on the manifest |
| Publication | No record. The management status string is the literal `registered` |
| `ModuleRegistry` | In-memory. It does not load SQL or JSON. |
| `ModuleDependencyResolver` | In-memory function over that registry |
| `ModuleLifecycle` | In-memory. Activation is lost on process restart. After restart, `InstancePlugin` still means selected; active is false until `Activate` runs again. |
| Authoring JSON | A second catalogue under the authoring directory. Onboarding does not read it. No plugin JSON is committed. |

That split is an architectural gap. This audit does not add a `Plugins` table.

### Per-instance selection

`[control].[InstancePlugin]` stores `StoreId`, `InstanceId`, `Position`, and `PluginId` only. 1,072 rows.

`[control].[CheckoutPlugin]` stores the same idea plus `Kind` (`selected` or `approved`). 158 rows. `approved` is an id list, not an approval record.

Invoice lines snapshot a plugin amount at quote time. They are not the catalogue.

### Runtime and tenant schema

Tenant databases that still exist record applied migrations in `platform.MigrationHistory` and schema ownership in `platform.SchemaOwner`. That is execution history for one database, not the global catalogue.

## ApplicationDomain and production hosts

`[control].[ApplicationDomain]` has five rows, all `DomainType = root`, `VerificationState = verified`:

| Hostname | Application |
|---|---|
| academy.localhost | academy |
| commerce.localhost | commerce |
| crm.localhost | crm |
| resort.localhost | resort |
| studio.localhost | studio |

`control.Application.RootDomain` has the same five names. `EnsureSchema` inserts them from `ProductDomains` and never updates them. `ResolveHost` does not read either table. It uses `ProductDomains` in code, then `[control].[InstanceDomain]`.

`[control].[InstanceDomain]` has 227 rows. All 227 hostnames end in `.localhost`. All are `subdomain`, `verified`, and have a null token. None is `druchi-commerce.com`, `druchi-academic.com`, or a custom domain. There is no normalized-hostname column. `ProductDomains.Normalize` lower-cases and strips a port before the value is stored. There is no activation timestamp. Verified is the only active signal.

The five instances without a verified subdomain are the non-completed rows in the host store listed above.

Production names `druchi-commerce.com` and `druchi-academic.com` were not found in C# or JSON configuration. They appear in governance and implementation documents. CORS and the Vite dev server use localhost ports. `PlatformFoundation:TrustedProxies` is empty in `appsettings.json` and is `127.0.0.1` and `::1` in Development. No DNS zone or reverse-proxy site for those product domains is in the repo.

Instance hostnames that do exist look like `{instanceId}.commerce.localhost` and `{instanceId}.academy.localhost`, because `InstanceCode` is set to the instance id. They are not `{instance-code}.druchi-commerce.com`.

## What the tests prove

No test in `tests/` is a browser test. None targets only a fake SQL Server. Host tests that need SQL use the development Express instance.

| Area | What the tests actually hit | Class |
|---|---|---|
| Tenant registration | `RegisterTenant` and `POST /tenants` with name and email. Control-plane rows go to live `SaaSManagementDB` under a store id hashed from a temp directory. | Live catalog for the control plane. Not a mobile test. |
| Instance database create and `Completed` | `TenantProvisioningTests`, `OnboardingServiceTests`, `OnboardingApiTests`, `ControlPlaneIsolationTests` create `EAOSIT…` databases and then most of them only drop those databases. | Isolated tenant database, live control-plane catalog. |
| Missing database | `Missing_completed_database_requires_recovery_and_filesystem_rows_import_once` drops the `EAOSIT` databases and asserts `Launch` throws `recovery-required`. It does not read back `ProvisioningState`. | Live SQL behavior for that call. It does not prove the flag is what an operator later sees, and it does not call `ManagementDatabases`. |
| Discovery of `RecoveryRequired` | `ApplicationLaunchTests` writes the flag itself, then expects discovery to honor it. The database is still there. Discovery does not call `Exists`. | Unit-style state flag on a real store. A `Completed` row with a missing database still looks openable. |
| Hostname | `ControlPlaneIsolationTests` and `ApplicationLaunchTests` resolve `*.localhost` and custom-domain confirmation through the real store. | Live control plane. Not DNS and not `druchi-commerce.com`. |
| Plugin catalogue | `PluginCatalogueTests` reads and writes JSON in a temp directory. | File test. No `Plugins` table. |
| App configuration | `SaaSManagementDB_DEV002_PersistenceTests` and `SaaSManagementDB_DEV002_ApiTests` on the same Express instance. They are not the live catalog, and the fixtures do not drop those databases. | Isolated catalog. |
| Connection timeout | No test sets a short connect timeout or asserts error `-2`. | Not covered. |
| SMP identity on the live database | Identity tests use `EAOSIT…_SmpIdentity` and drop it. | Live `SaaSManagementDB` was not given `smp_identity`. |

Passing tests prove that a provision call can create an `EAOSIT` database, mark a control-plane row `Completed`, and that `Launch` after a drop throws `recovery-required`. They do not prove the live catalog is free of `Completed` rows whose databases are gone. Several tests are how those rows were left behind.

`ManagementConsoleTests` constructs `OnboardingService` against the live resolver and does not call `DeleteStore`.

## Confirmed facts

- The development database is `SaaSManagementDB` on `SUJAN\SQLEXPRESS2019`.
- It has 30 user tables and 263 columns, in schemas `control` and `saas` only.
- Tenant contact storage is `AdminEmail nvarchar(200) NOT NULL`. No mobile column exists, and registration does not send one.
- 226 tenants, 232 instances, 211 `Completed`, 208 of those databases missing, 3 opened successfully, 16 `RecoveryRequired` all missing, 4 `Failed` all missing.
- `RecoveryRequired` is not automatic. It runs on `PrepareDatabase` or on the one-store database-list endpoint, and only when `Exists` returns false.
- The missing-database path does not create a database.
- Three failed provisions stored the post-login timeout. Auto-close is on for every user database. One database on the instance is `RECOVERY_PENDING`.
- Plugin catalogue data is source code plus memory. Instance selection is `control.InstancePlugin`.
- Product roots in the database and in `ProductDomains` are `*.localhost`.
- `smp_identity` is absent. The opened tenant databases also have no `identity` schema. Their provisioning stamps are before the identity migration id `20261209185000_IdentityStore` on the commerce rows that were dated, and no later launch has applied it. That last causal link is the code's date constant compared with `ProvisioningStartedAtUtc`, not a migration log inside those databases.

## Unresolved

- Who deleted Live North's academy database, and when. The catalog shows it missing. It does not show a drop statement.
- Which process created the six `EAOSLN…` databases. The prefix is not in the current tree.
- How DruChi Demo has instance status `ready` while provisioning is `Pending` and the database name is null. The current success path sets `ready` and `Completed` together.
- The single non-`example.com` admin email for DruChi Demo. It was not recorded.
- Whether a host process has `ConnectionStrings__SaaSManagementDB` in its own environment. This audit's process did not. A running host was not inspected.
- DNS for `druchi-commerce.com` and `druchi-academic.com`. They are not in the repo. DNS was not queried.

## Recommended task sequence

These are proposals. This audit did not apply them.

1. Stop host tests from leaving rows in `SaaSManagementDB`. Give them a private catalog, or call `DeleteStore` in every dispose that calls `DropIntegrationDatabases`. Add a test that reloads the store and asserts `RecoveryRequired` after a drop, and a test that discovery does not treat a missing database as available.
2. With the owner watching, reconcile only store `cp3cc21848e0873ec9c979`. The expected result is Live North academy moving to `RecoveryRequired` and no `CREATE DATABASE`. Do not run that against all 176 stores until the owner decides which stores are fixtures.
3. Decide, separately, whether the 208 fixture rows and the six `EAOSLN` databases should be removed. Removal is a data change and is out of this audit. Do not recreate the missing databases.
4. On the Express instance, turn `AUTO_CLOSE` off for `SaaSManagementDB` and for EAOS application databases, and make `CreateIfMissing` set it off. Investigate the `RECOVERY_PENDING` database before changing it. Do not start by raising the 15-second connect timeout.
5. Dispose the `SqlConnection` when `Open` retries a timeout, and do not treat a timeout during `Exists` as success. A timeout on the database-list check should not leave `Completed` looking healthy; it also must not create a database.
6. Add `smp_identity` only through the existing `EnsureSmpIdentity` path when the owner wants SMP login in this database. Backfill tenant `identity` only by launching or migrating instances the owner names. The three healthy databases do not have it.
7. Design a durable plugin catalogue as its own task if SMP must survive a process restart with version, publisher, and publication. Do not treat `PlatformCatalogue` as that store.
8. Put `druchi-commerce.com` and `druchi-academic.com` into configuration only when DNS, TLS, and `TrustedProxies` are part of the same change. The database seed will not follow a code change by itself, because `EnsureSchema` does not update existing root rows.

## Appendix A. Completed instances whose database is missing

208 rows. For every row: provisioning mode `AutomaticDatabase`, state `Completed`, availability `Verified`, instance status `ready`, connection profile empty, assigned database missing, database not accessible, platform migration history not applicable because the database is absent, hostname verification `verified`. There is no separate activation column. Server is the shared Express instance; the row does not store a server name. `StartedUtc` is `ProvisioningStartedAtUtc`, not a completion time.

| Tenant | Organization | Application | Instance | Code | Database | StartedUtc | Hostname |
|---|---|---|---|---|---|---|---|
| tenant-c4df249b | Parallel Trading | commerce | commerce-8e69fc7a | commerce-8e69fc7a | EAOSIT1c1d2275_commerce_tenantc4df249b_commerce8e69fc7a | 2026-12-08T14:37:11.8221087+00:00 | commerce-8e69fc7a.commerce.localhost |
| tenant-84d05c7b | Runtime 1352a3 | commerce | commerce-668bad93 | commerce-668bad93 | EAOSITd32cbb13_commerce_tenant84d05c7b_commerce668bad93 | 2026-12-08T14:37:11.8465359+00:00 | commerce-668bad93.commerce.localhost |
| tenant-30d28a75 | commerce 8e7f8a | commerce | commerce-0903d4b8 | commerce-0903d4b8 | EAOSITb3ab3db6_commerce_tenant30d28a75_commerce0903d4b8 | 2026-12-08T14:37:11.9593824+00:00 | commerce-0903d4b8.commerce.localhost |
| tenant-645e2564 | South Trading | commerce | commerce-c18c0b72 | commerce-c18c0b72 | EAOSITcd7b4fc2_commerce_tenant645e2564_commercec18c0b72 | 2026-12-08T14:37:13.8790473+00:00 | commerce-c18c0b72.commerce.localhost |
| tenant-284355cc | commerce 22b0f5 | commerce | commerce-790841ae | commerce-790841ae | EAOSITfdd997c8_commerce_tenant284355cc_commerce790841ae | 2026-12-08T14:37:15.8713644+00:00 | commerce-790841ae.commerce.localhost |
| tenant-97df590c | Http Trading | commerce | commerce-b0d081af | commerce-b0d081af | EAOSIT30e8c433_commerce_tenant97df590c_commerceb0d081af | 2026-12-08T14:37:15.9784730+00:00 | commerce-b0d081af.commerce.localhost |
| tenant-02d834db | North Trading | commerce | commerce-19f94cca | commerce-19f94cca | EAOSITe7ca69a0_commerce_tenant02d834db_commerce19f94cca | 2026-12-08T14:37:16.1753051+00:00 | commerce-19f94cca.commerce.localhost |
| tenant-34378b9b | HTTP Trading | commerce | commerce-1a925d44 | commerce-1a925d44 | EAOSITa7639272_commerce_tenant34378b9b_commerce1a925d44 | 2026-12-08T14:37:17.6512811+00:00 | commerce-1a925d44.commerce.localhost |
| tenant-274369d4 | academy 4d22e1 | academy | academy-777881cc | academy-777881cc | EAOSITb3ab3db6_academy_tenant274369d4_academy777881cc | 2026-12-08T14:37:18.6785571+00:00 | academy-777881cc.academy.localhost |
| tenant-02d834db | North Trading | academy | academy-a03eec89 | academy-a03eec89 | EAOSITe7ca69a0_academy_tenant02d834db_academya03eec89 | 2026-12-08T14:37:29.7743635+00:00 | academy-a03eec89.academy.localhost |
| tenant-1c306369 | Two Shops | commerce | commerce-d7776cf9 | commerce-d7776cf9 | EAOSIT2b7d3b37_commerce_tenant1c306369_commerced7776cf9 | 2026-12-08T14:37:31.7063874+00:00 | commerce-d7776cf9.commerce.localhost |
| tenant-30f0d6a3 | commerce-starter 0a516a | commerce | commerce-bc25408f | commerce-bc25408f | EAOSITa5cbfeff_commerce_tenant30f0d6a3_commercebc25408f | 2026-12-08T14:37:31.7528253+00:00 | commerce-bc25408f.commerce.localhost |
| tenant-cc0eaf3e | North Trading | commerce | commerce-fe623f21 | commerce-fe623f21 | EAOSITc95efe09_commerce_tenantcc0eaf3e_commercefe623f21 | 2026-12-08T14:37:47.7152406+00:00 | commerce-fe623f21.commerce.localhost |
| tenant-fd4bf54c | Other Campus | academy | academy-87e5c931 | academy-87e5c931 | EAOSIT2b7d3b37_academy_tenantfd4bf54c_academy87e5c931 | 2026-12-08T14:37:53.1093793+00:00 | academy-87e5c931.academy.localhost |
| tenant-592783c8 | commerce-starter 5d82dc | commerce | commerce-312826a2 | commerce-312826a2 | EAOSIT2bd7f3c4_commerce_tenant592783c8_commerce312826a2 | 2026-12-08T14:37:53.2771985+00:00 | commerce-312826a2.commerce.localhost |
| tenant-6d2a4a81 | North Campus | academy | academy-610ae2d7 | academy-610ae2d7 | EAOSITc95efe09_academy_tenant6d2a4a81_academy610ae2d7 | 2026-12-08T14:37:58.2247382+00:00 | academy-610ae2d7.academy.localhost |
| tenant-1c306369 | Two Shops | commerce | commerce-67a3124c | commerce-67a3124c | EAOSIT2b7d3b37_commerce_tenant1c306369_commerce67a3124c | 2026-12-08T14:38:10.2506727+00:00 | commerce-67a3124c.commerce.localhost |
| tenant-0f624087 | commerce-starter b986b6 | commerce | commerce-f12dbee5 | commerce-f12dbee5 | EAOSIT4c12f0e3_commerce_tenant0f624087_commercef12dbee5 | 2026-12-08T14:38:16.6839906+00:00 | commerce-f12dbee5.commerce.localhost |
| tenant-0a3c1587 | commerce-starter 255755 | commerce | commerce-2295af27 | commerce-2295af27 | EAOSIT4c12f0e3_commerce_tenant0a3c1587_commerce2295af27 | 2026-12-08T14:38:18.6834525+00:00 | commerce-2295af27.commerce.localhost |
| tenant-44b4324b | academy-campus 441ac2 | academy | academy-b515e331 | academy-b515e331 | EAOSIT4c12f0e3_academy_tenant44b4324b_academyb515e331 | 2026-12-08T14:38:19.7334082+00:00 | academy-b515e331.academy.localhost |
| tenant-48af425a | commerce-starter 8c62ae | commerce | commerce-bc4dcc2c | commerce-bc4dcc2c | EAOSIT7479b5bf_commerce_tenant48af425a_commercebc4dcc2c | 2026-12-08T14:38:22.1195902+00:00 | commerce-bc4dcc2c.commerce.localhost |
| tenant-5304be38 | Parallel Trading | commerce | commerce-0bea590c | commerce-0bea590c | EAOSITb42789e0_commerce_tenant5304be38_commerce0bea590c | 2026-12-08T14:39:53.1384222+00:00 | commerce-0bea590c.commerce.localhost |
| tenant-b9cba5ad | Runtime af2478 | commerce | commerce-fb468b05 | commerce-fb468b05 | EAOSITdcc7864e_commerce_tenantb9cba5ad_commercefb468b05 | 2026-12-08T14:39:53.6017049+00:00 | commerce-fb468b05.commerce.localhost |
| tenant-59c10227 | Http Trading | commerce | commerce-44af6fdf | commerce-44af6fdf | EAOSIT3c345b69_commerce_tenant59c10227_commerce44af6fdf | 2026-12-08T14:39:57.6197824+00:00 | commerce-44af6fdf.commerce.localhost |
| tenant-46ff4eed | commerce fd8913 | commerce | commerce-2593f026 | commerce-2593f026 | EAOSIT4d0a35da_commerce_tenant46ff4eed_commerce2593f026 | 2026-12-08T14:39:58.6371305+00:00 | commerce-2593f026.commerce.localhost |
| tenant-7e4bab68 | commerce 615906 | commerce | commerce-f9f201ce | commerce-f9f201ce | EAOSIT9b085779_commerce_tenant7e4bab68_commercef9f201ce | 2026-12-08T14:39:59.1254490+00:00 | commerce-f9f201ce.commerce.localhost |
| tenant-d24592d4 | North Trading | commerce | commerce-a6aac731 | commerce-a6aac731 | EAOSIT5cae6ae2_commerce_tenantd24592d4_commercea6aac731 | 2026-12-08T14:40:00.3215212+00:00 | commerce-a6aac731.commerce.localhost |
| tenant-37093d10 | HTTP Trading | commerce | commerce-4bf94747 | commerce-4bf94747 | EAOSIT9151a3e3_commerce_tenant37093d10_commerce4bf94747 | 2026-12-08T14:40:00.7304684+00:00 | commerce-4bf94747.commerce.localhost |
| tenant-f9f059c8 | South Trading | commerce | commerce-004bc31c | commerce-004bc31c | EAOSIT198c132f_commerce_tenantf9f059c8_commerce004bc31c | 2026-12-08T14:40:00.8023063+00:00 | commerce-004bc31c.commerce.localhost |
| tenant-3dfb6137 | academy 85103a | academy | academy-d51e4067 | academy-d51e4067 | EAOSIT9b085779_academy_tenant3dfb6137_academyd51e4067 | 2026-12-08T14:40:05.8594788+00:00 | academy-d51e4067.academy.localhost |
| tenant-1aad3456 | commerce-starter ab96b3 | commerce | commerce-5faf10c0 | commerce-5faf10c0 | EAOSIT27844ea2_commerce_tenant1aad3456_commerce5faf10c0 | 2026-12-08T14:40:06.2254468+00:00 | commerce-5faf10c0.commerce.localhost |
| tenant-d24592d4 | North Trading | academy | academy-a9d8a5c3 | academy-a9d8a5c3 | EAOSIT5cae6ae2_academy_tenantd24592d4_academya9d8a5c3 | 2026-12-08T14:40:06.8253689+00:00 | academy-a9d8a5c3.academy.localhost |
| tenant-5f32a619 | Two Shops | commerce | commerce-da6953b4 | commerce-da6953b4 | EAOSIT11eddd65_commerce_tenant5f32a619_commerceda6953b4 | 2026-12-08T14:40:07.1013509+00:00 | commerce-da6953b4.commerce.localhost |
| tenant-873e112f | commerce-starter 35fc73 | commerce | commerce-e59b3909 | commerce-e59b3909 | EAOSIT07b5619a_commerce_tenant873e112f_commercee59b3909 | 2026-12-08T14:40:09.0318548+00:00 | commerce-e59b3909.commerce.localhost |
| tenant-d3836d05 | North Trading | commerce | commerce-8708089e | commerce-8708089e | EAOSIT443ef7b6_commerce_tenantd3836d05_commerce8708089e | 2026-12-08T14:40:09.9199572+00:00 | commerce-8708089e.commerce.localhost |
| tenant-4d21d873 | Other Campus | academy | academy-6c4164f9 | academy-6c4164f9 | EAOSIT11eddd65_academy_tenant4d21d873_academy6c4164f9 | 2026-12-08T14:40:10.0524155+00:00 | academy-6c4164f9.academy.localhost |
| tenant-7709c4d6 | commerce-starter cf4676 | commerce | commerce-c1d3b707 | commerce-c1d3b707 | EAOSITb50501df_commerce_tenant7709c4d6_commercec1d3b707 | 2026-12-08T14:40:11.4591497+00:00 | commerce-c1d3b707.commerce.localhost |
| tenant-5f32a619 | Two Shops | commerce | commerce-aee2c0de | commerce-aee2c0de | EAOSIT11eddd65_commerce_tenant5f32a619_commerceaee2c0de | 2026-12-08T14:40:11.7154837+00:00 | commerce-aee2c0de.commerce.localhost |
| tenant-7c678790 | North Campus | academy | academy-9ad47b2b | academy-9ad47b2b | EAOSIT443ef7b6_academy_tenant7c678790_academy9ad47b2b | 2026-12-08T14:40:11.9169273+00:00 | academy-9ad47b2b.academy.localhost |
| tenant-e2f1b7ed | commerce-starter a73662 | commerce | commerce-17ba5477 | commerce-17ba5477 | EAOSIT668ab322_commerce_tenante2f1b7ed_commerce17ba5477 | 2026-12-08T14:40:14.5060165+00:00 | commerce-17ba5477.commerce.localhost |
| tenant-a0741469 | commerce-starter 0e6d8d | commerce | commerce-f8f14a7e | commerce-f8f14a7e | EAOSIT668ab322_commerce_tenanta0741469_commercef8f14a7e | 2026-12-08T14:40:16.1802728+00:00 | commerce-f8f14a7e.commerce.localhost |
| tenant-49020d85 | academy-campus 4cb77e | academy | academy-8644efe6 | academy-8644efe6 | EAOSIT668ab322_academy_tenant49020d85_academy8644efe6 | 2026-12-08T14:40:17.5717811+00:00 | academy-8644efe6.academy.localhost |
| tenant-41c7d535 | commerce-starter b91b8e | commerce | commerce-cb7abd5d | commerce-cb7abd5d | EAOSIT6cd1ea01_commerce_tenant41c7d535_commercecb7abd5d | 2026-12-08T14:40:20.8077628+00:00 | commerce-cb7abd5d.commerce.localhost |
| tenant-11306bd2 | Live North | academy | academy-313d334c | academy-313d334c | EAOS_academy_tenant11306bd2_academy313d334c | 2026-12-08T14:41:59.4507406+00:00 | academy-313d334c.academy.localhost |
| tenant-6805d1d5 | Parallel Trading | commerce | commerce-a55a78d9 | commerce-a55a78d9 | EAOSITbffb97eb_commerce_tenant6805d1d5_commercea55a78d9 | 2026-12-08T14:51:55.0600817+00:00 | commerce-a55a78d9.commerce.localhost |
| tenant-c7b3de6f | Runtime ff32ce | commerce | commerce-5afcac00 | commerce-5afcac00 | EAOSIT9bab4dae_commerce_tenantc7b3de6f_commerce5afcac00 | 2026-12-08T14:51:55.2848131+00:00 | commerce-5afcac00.commerce.localhost |
| tenant-b524f710 | commerce f3df43 | commerce | commerce-45856000 | commerce-45856000 | EAOSIT21230566_commerce_tenantb524f710_commerce45856000 | 2026-12-08T14:51:55.3321881+00:00 | commerce-45856000.commerce.localhost |
| tenant-60e28240 | commerce e4438b | commerce | commerce-67faa9dd | commerce-67faa9dd | EAOSIT80585d79_commerce_tenant60e28240_commerce67faa9dd | 2026-12-08T14:51:55.8361234+00:00 | commerce-67faa9dd.commerce.localhost |
| tenant-3c7d688e | North Trading | commerce | commerce-050bccfb | commerce-050bccfb | EAOSIT7d8ec85a_commerce_tenant3c7d688e_commerce050bccfb | 2026-12-08T14:51:56.9428074+00:00 | commerce-050bccfb.commerce.localhost |
| tenant-f70bb358 | Http Trading | commerce | commerce-029534f1 | commerce-029534f1 | EAOSITb7f1cf08_commerce_tenantf70bb358_commerce029534f1 | 2026-12-08T14:51:57.3778667+00:00 | commerce-029534f1.commerce.localhost |
| tenant-4b102d9b | HTTP Trading | commerce | commerce-18406189 | commerce-18406189 | EAOSIT00216fd4_commerce_tenant4b102d9b_commerce18406189 | 2026-12-08T14:51:58.1814834+00:00 | commerce-18406189.commerce.localhost |
| tenant-05f75f8e | South Trading | commerce | commerce-db45b0d0 | commerce-db45b0d0 | EAOSITd0509236_commerce_tenant05f75f8e_commercedb45b0d0 | 2026-12-08T14:51:58.5864404+00:00 | commerce-db45b0d0.commerce.localhost |
| tenant-77bb65d5 | academy 0c8d70 | academy | academy-8094d92f | academy-8094d92f | EAOSIT21230566_academy_tenant77bb65d5_academy8094d92f | 2026-12-08T14:52:03.9265354+00:00 | academy-8094d92f.academy.localhost |
| tenant-3c7d688e | North Trading | academy | academy-c0dce02e | academy-c0dce02e | EAOSIT7d8ec85a_academy_tenant3c7d688e_academyc0dce02e | 2026-12-08T14:52:04.0668608+00:00 | academy-c0dce02e.academy.localhost |
| tenant-c2800272 | commerce-starter 74b5db | commerce | commerce-4daa1967 | commerce-4daa1967 | EAOSIT9ad7f59d_commerce_tenantc2800272_commerce4daa1967 | 2026-12-08T14:52:04.7434087+00:00 | commerce-4daa1967.commerce.localhost |
| tenant-5b0d0067 | Two Shops | commerce | commerce-051c37f8 | commerce-051c37f8 | EAOSIT433b3d1e_commerce_tenant5b0d0067_commerce051c37f8 | 2026-12-08T14:52:06.5781083+00:00 | commerce-051c37f8.commerce.localhost |
| tenant-b1a0455f | North Trading | commerce | commerce-9f514502 | commerce-9f514502 | EAOSIT8f5cc6d5_commerce_tenantb1a0455f_commerce9f514502 | 2026-12-08T14:52:06.8785336+00:00 | commerce-9f514502.commerce.localhost |
| tenant-37c04573 | commerce-starter a33ed2 | commerce | commerce-1110206f | commerce-1110206f | EAOSIT09e904da_commerce_tenant37c04573_commerce1110206f | 2026-12-08T14:52:07.9171730+00:00 | commerce-1110206f.commerce.localhost |
| tenant-8d6f04b7 | Other Campus | academy | academy-b61d02a1 | academy-b61d02a1 | EAOSIT433b3d1e_academy_tenant8d6f04b7_academyb61d02a1 | 2026-12-08T14:52:08.3738969+00:00 | academy-b61d02a1.academy.localhost |
| tenant-e130e3c1 | North Campus | academy | academy-f2b40035 | academy-f2b40035 | EAOSIT8f5cc6d5_academy_tenante130e3c1_academyf2b40035 | 2026-12-08T14:52:08.6850119+00:00 | academy-f2b40035.academy.localhost |
| tenant-5b0d0067 | Two Shops | commerce | commerce-a59baf7c | commerce-a59baf7c | EAOSIT433b3d1e_commerce_tenant5b0d0067_commercea59baf7c | 2026-12-08T14:52:10.1522433+00:00 | commerce-a59baf7c.commerce.localhost |
| tenant-418ade8e | commerce-starter 69855a | commerce | commerce-99bceb91 | commerce-99bceb91 | EAOSIT7f2c1ca9_commerce_tenant418ade8e_commerce99bceb91 | 2026-12-08T14:52:10.2308737+00:00 | commerce-99bceb91.commerce.localhost |
| tenant-93c1ad22 | commerce-starter 4ea766 | commerce | commerce-d4b90225 | commerce-d4b90225 | EAOSIT26141670_commerce_tenant93c1ad22_commerced4b90225 | 2026-12-08T14:52:11.8987401+00:00 | commerce-d4b90225.commerce.localhost |
| tenant-477f0694 | commerce-starter b9a967 | commerce | commerce-d6ed1f1b | commerce-d6ed1f1b | EAOSIT26141670_commerce_tenant477f0694_commerced6ed1f1b | 2026-12-08T14:52:12.8598771+00:00 | commerce-d6ed1f1b.commerce.localhost |
| tenant-8f55b595 | academy-campus 010df8 | academy | academy-265f5431 | academy-265f5431 | EAOSIT26141670_academy_tenant8f55b595_academy265f5431 | 2026-12-08T14:52:13.7795233+00:00 | academy-265f5431.academy.localhost |
| tenant-49f897ce | commerce-starter dea15f | commerce | commerce-f4b5d1b2 | commerce-f4b5d1b2 | EAOSIT5e72c0d8_commerce_tenant49f897ce_commercef4b5d1b2 | 2026-12-08T14:52:15.7910773+00:00 | commerce-f4b5d1b2.commerce.localhost |
| tenant-6c53bbc9 | Runtime e77ebc | commerce | commerce-c2d09195 | commerce-c2d09195 | EAOSIT9ccfcb63_commerce_tenant6c53bbc9_commercec2d09195 | 2026-12-08T16:25:28.9951611+00:00 | commerce-c2d09195.commerce.localhost |
| tenant-8cdf6987 | commerce 05d6f8 | commerce | commerce-2c54d443 | commerce-2c54d443 | EAOSIT699b6b32_commerce_tenant8cdf6987_commerce2c54d443 | 2026-12-08T16:25:29.0365996+00:00 | commerce-2c54d443.commerce.localhost |
| tenant-d6b750b2 | academy 9193b9 | academy | academy-5d525a58 | academy-5d525a58 | EAOSIT699b6b32_academy_tenantd6b750b2_academy5d525a58 | 2026-12-08T16:25:29.9766826+00:00 | academy-5d525a58.academy.localhost |
| tenant-9bcc5178 | Runtime 0658a9 | commerce | commerce-abeff48e | commerce-abeff48e | EAOSITf88b8f70_commerce_tenant9bcc5178_commerceabeff48e | 2026-12-08T16:27:20.0981876+00:00 | commerce-abeff48e.commerce.localhost |
| tenant-43b61b9a | commerce cda259 | commerce | commerce-ede12a99 | commerce-ede12a99 | EAOSITc0185f8c_commerce_tenant43b61b9a_commerceede12a99 | 2026-12-08T16:27:21.6070231+00:00 | commerce-ede12a99.commerce.localhost |
| tenant-196cdacc | commerce 98b0d2 | commerce | commerce-f0683011 | commerce-f0683011 | EAOSITa59ef8a2_commerce_tenant196cdacc_commercef0683011 | 2026-12-08T16:27:22.5426304+00:00 | commerce-f0683011.commerce.localhost |
| tenant-eb0fcbec | North Trading | commerce | commerce-096b2327 | commerce-096b2327 | EAOSITd548935b_commerce_tenanteb0fcbec_commerce096b2327 | 2026-12-08T16:27:23.7822204+00:00 | commerce-096b2327.commerce.localhost |
| tenant-9a6507e3 | Parallel Trading | commerce | commerce-fdf0807d | commerce-fdf0807d | EAOSITe328c99b_commerce_tenant9a6507e3_commercefdf0807d | 2026-12-08T16:27:23.8206361+00:00 | commerce-fdf0807d.commerce.localhost |
| tenant-7de44a31 | Http Trading | commerce | commerce-f1ceda70 | commerce-f1ceda70 | EAOSIT035b3a94_commerce_tenant7de44a31_commercef1ceda70 | 2026-12-08T16:27:28.6647396+00:00 | commerce-f1ceda70.commerce.localhost |
| tenant-2eb918cd | HTTP Trading | commerce | commerce-014d6f8a | commerce-014d6f8a | EAOSITa53082fa_commerce_tenant2eb918cd_commerce014d6f8a | 2026-12-08T16:27:29.4046910+00:00 | commerce-014d6f8a.commerce.localhost |
| tenant-27a98d6e | South Trading | commerce | commerce-22a1bfc7 | commerce-22a1bfc7 | EAOSIT34225b65_commerce_tenant27a98d6e_commerce22a1bfc7 | 2026-12-08T16:27:30.0069935+00:00 | commerce-22a1bfc7.commerce.localhost |
| tenant-da3c28f7 | academy 2beb8a | academy | academy-04e3aacf | academy-04e3aacf | EAOSITa59ef8a2_academy_tenantda3c28f7_academy04e3aacf | 2026-12-08T16:27:30.4918565+00:00 | academy-04e3aacf.academy.localhost |
| tenant-eb0fcbec | North Trading | academy | academy-4c995073 | academy-4c995073 | EAOSITd548935b_academy_tenanteb0fcbec_academy4c995073 | 2026-12-08T16:27:31.9253970+00:00 | academy-4c995073.academy.localhost |
| tenant-738712c0 | commerce-starter 317f72 | commerce | commerce-9f022f68 | commerce-9f022f68 | EAOSITd6ba9d1b_commerce_tenant738712c0_commerce9f022f68 | 2026-12-08T16:27:35.0522030+00:00 | commerce-9f022f68.commerce.localhost |
| tenant-e55ce2f7 | Two Shops | commerce | commerce-ded3bdf9 | commerce-ded3bdf9 | EAOSIT35c006ba_commerce_tenante55ce2f7_commerceded3bdf9 | 2026-12-08T16:27:35.6306700+00:00 | commerce-ded3bdf9.commerce.localhost |
| tenant-9fb29fb2 | North Trading | commerce | commerce-5c42ff50 | commerce-5c42ff50 | EAOSITd96c000b_commerce_tenant9fb29fb2_commerce5c42ff50 | 2026-12-08T16:27:37.3299673+00:00 | commerce-5c42ff50.commerce.localhost |
| tenant-555e1a65 | commerce-starter c6a731 | commerce | commerce-cafa0e71 | commerce-cafa0e71 | EAOSITd13e3776_commerce_tenant555e1a65_commercecafa0e71 | 2026-12-08T16:27:38.2077739+00:00 | commerce-cafa0e71.commerce.localhost |
| tenant-4e20d5a9 | Other Campus | academy | academy-e52cf566 | academy-e52cf566 | EAOSIT35c006ba_academy_tenant4e20d5a9_academye52cf566 | 2026-12-08T16:27:39.0735856+00:00 | academy-e52cf566.academy.localhost |
| tenant-494b5f37 | North Campus | academy | academy-f491aa84 | academy-f491aa84 | EAOSITd96c000b_academy_tenant494b5f37_academyf491aa84 | 2026-12-08T16:27:39.8002465+00:00 | academy-f491aa84.academy.localhost |
| tenant-e55ce2f7 | Two Shops | commerce | commerce-a2b215a0 | commerce-a2b215a0 | EAOSIT35c006ba_commerce_tenante55ce2f7_commercea2b215a0 | 2026-12-08T16:27:40.9988758+00:00 | commerce-a2b215a0.commerce.localhost |
| tenant-26cd944c | commerce-starter 965763 | commerce | commerce-2cb05a1c | commerce-2cb05a1c | EAOSIT846ab88b_commerce_tenant26cd944c_commerce2cb05a1c | 2026-12-08T16:27:42.3818428+00:00 | commerce-2cb05a1c.commerce.localhost |
| tenant-a520a9cf | commerce-starter 5cd45d | commerce | commerce-c13ad940 | commerce-c13ad940 | EAOSIT39b836e6_commerce_tenanta520a9cf_commercec13ad940 | 2026-12-08T16:27:45.3120716+00:00 | commerce-c13ad940.commerce.localhost |
| tenant-aacabc13 | commerce-starter e9bf90 | commerce | commerce-48e55c61 | commerce-48e55c61 | EAOSIT39b836e6_commerce_tenantaacabc13_commerce48e55c61 | 2026-12-08T16:27:46.6994925+00:00 | commerce-48e55c61.commerce.localhost |
| tenant-f060c35d | academy-campus f9ffb2 | academy | academy-2f6d2a9e | academy-2f6d2a9e | EAOSIT39b836e6_academy_tenantf060c35d_academy2f6d2a9e | 2026-12-08T16:27:47.9071348+00:00 | academy-2f6d2a9e.academy.localhost |
| tenant-32b546a3 | commerce-starter be2a1f | commerce | commerce-57bc95e9 | commerce-57bc95e9 | EAOSIT8864c3ca_commerce_tenant32b546a3_commerce57bc95e9 | 2026-12-08T16:27:50.7519798+00:00 | commerce-57bc95e9.commerce.localhost |
| tenant-18da65ab | Runtime 98d678 | commerce | commerce-48042e25 | commerce-48042e25 | EAOSIT3d70eaa6_commerce_tenant18da65ab_commerce48042e25 | 2026-12-08T17:12:27.4935093+00:00 | commerce-48042e25.commerce.localhost |
| tenant-045a6043 | Parallel Trading | commerce | commerce-72b2ffcb | commerce-72b2ffcb | EAOSIT383b58a7_commerce_tenant045a6043_commerce72b2ffcb | 2026-12-08T17:12:46.5626927+00:00 | commerce-72b2ffcb.commerce.localhost |
| tenant-c54385ce | commerce 17ab33 | commerce | commerce-1353e6a2 | commerce-1353e6a2 | EAOSIT35ae7138_commerce_tenantc54385ce_commerce1353e6a2 | 2026-12-08T17:13:02.8998794+00:00 | commerce-1353e6a2.commerce.localhost |
| tenant-56621f18 | commerce ff9f17 | commerce | commerce-44024ce1 | commerce-44024ce1 | EAOSIT4885bcd4_commerce_tenant56621f18_commerce44024ce1 | 2026-12-08T17:13:02.9260998+00:00 | commerce-44024ce1.commerce.localhost |
| tenant-7cf9afb5 | HTTP Trading | commerce | commerce-761f5d4d | commerce-761f5d4d | EAOSIT1f2ad445_commerce_tenant7cf9afb5_commerce761f5d4d | 2026-12-08T17:13:04.4269884+00:00 | commerce-761f5d4d.commerce.localhost |
| tenant-bcd53c65 | South Trading | commerce | commerce-aa844b42 | commerce-aa844b42 | EAOSIT4b32c0c5_commerce_tenantbcd53c65_commerceaa844b42 | 2026-12-08T17:13:07.8646897+00:00 | commerce-aa844b42.commerce.localhost |
| tenant-a2b11190 | Http Trading | commerce | commerce-1140f177 | commerce-1140f177 | EAOSITb6a5c8f0_commerce_tenanta2b11190_commerce1140f177 | 2026-12-08T17:13:08.4475452+00:00 | commerce-1140f177.commerce.localhost |
| tenant-d25ec693 | North Trading | commerce | commerce-0a151205 | commerce-0a151205 | EAOSITbe1c9ee0_commerce_tenantd25ec693_commerce0a151205 | 2026-12-08T17:13:08.6595851+00:00 | commerce-0a151205.commerce.localhost |
| tenant-e070fc61 | academy c41072 | academy | academy-563f0067 | academy-563f0067 | EAOSIT4885bcd4_academy_tenante070fc61_academy563f0067 | 2026-12-08T17:13:15.7369243+00:00 | academy-563f0067.academy.localhost |
| tenant-d25ec693 | North Trading | academy | academy-fe2effa4 | academy-fe2effa4 | EAOSITbe1c9ee0_academy_tenantd25ec693_academyfe2effa4 | 2026-12-08T17:13:19.1255559+00:00 | academy-fe2effa4.academy.localhost |
| tenant-77f3cf58 | commerce-starter cf0351 | commerce | commerce-1880a475 | commerce-1880a475 | EAOSIT4fcaec02_commerce_tenant77f3cf58_commerce1880a475 | 2026-12-08T17:13:20.2446650+00:00 | commerce-1880a475.commerce.localhost |
| tenant-27a16f5c | Two Shops | commerce | commerce-99072fbe | commerce-99072fbe | EAOSIT26e68ffc_commerce_tenant27a16f5c_commerce99072fbe | 2026-12-08T17:13:20.7314972+00:00 | commerce-99072fbe.commerce.localhost |
| tenant-387ad2f2 | North Trading | commerce | commerce-26961b57 | commerce-26961b57 | EAOSITb122b49e_commerce_tenant387ad2f2_commerce26961b57 | 2026-12-08T17:13:20.8779332+00:00 | commerce-26961b57.commerce.localhost |
| tenant-d5df63d7 | North Campus | academy | academy-e223001e | academy-e223001e | EAOSITb122b49e_academy_tenantd5df63d7_academye223001e | 2026-12-08T17:13:23.2419951+00:00 | academy-e223001e.academy.localhost |
| tenant-4de54414 | commerce-starter 9ea9e2 | commerce | commerce-8d77d3a3 | commerce-8d77d3a3 | EAOSIT799f7ef9_commerce_tenant4de54414_commerce8d77d3a3 | 2026-12-08T17:13:23.2917467+00:00 | commerce-8d77d3a3.commerce.localhost |
| tenant-6d1e0795 | Other Campus | academy | academy-e5bc4fef | academy-e5bc4fef | EAOSIT26e68ffc_academy_tenant6d1e0795_academye5bc4fef | 2026-12-08T17:13:24.0777195+00:00 | academy-e5bc4fef.academy.localhost |
| tenant-27a16f5c | Two Shops | commerce | commerce-59250c5d | commerce-59250c5d | EAOSIT26e68ffc_commerce_tenant27a16f5c_commerce59250c5d | 2026-12-08T17:13:26.0291236+00:00 | commerce-59250c5d.commerce.localhost |
| tenant-c874d6c0 | commerce-starter d2a8a6 | commerce | commerce-57407c8f | commerce-57407c8f | EAOSIT278afcda_commerce_tenantc874d6c0_commerce57407c8f | 2026-12-08T17:13:26.5365547+00:00 | commerce-57407c8f.commerce.localhost |
| tenant-4cd37806 | commerce-starter 346489 | commerce | commerce-60c0f62d | commerce-60c0f62d | EAOSITcf1abb3e_commerce_tenant4cd37806_commerce60c0f62d | 2026-12-08T17:13:28.3174719+00:00 | commerce-60c0f62d.commerce.localhost |
| tenant-1b2aa4b6 | commerce-starter b2b1fa | commerce | commerce-3a6203ab | commerce-3a6203ab | EAOSITcf1abb3e_commerce_tenant1b2aa4b6_commerce3a6203ab | 2026-12-08T17:13:29.5681000+00:00 | commerce-3a6203ab.commerce.localhost |
| tenant-7ac85f31 | academy-campus 225cdf | academy | academy-bbfc0698 | academy-bbfc0698 | EAOSITcf1abb3e_academy_tenant7ac85f31_academybbfc0698 | 2026-12-08T17:13:30.5262312+00:00 | academy-bbfc0698.academy.localhost |
| tenant-c2e1ef32 | commerce-starter 793d5a | commerce | commerce-4cc15208 | commerce-4cc15208 | EAOSITcf27bc3b_commerce_tenantc2e1ef32_commerce4cc15208 | 2026-12-08T17:13:32.7537556+00:00 | commerce-4cc15208.commerce.localhost |
| tenant-3c2c28d8 | Runtime 7fa3da | commerce | commerce-1d8e38a5 | commerce-1d8e38a5 | EAOSIT37d48550_commerce_tenant3c2c28d8_commerce1d8e38a5 | 2026-12-08T19:42:42.1002254+00:00 | commerce-1d8e38a5.commerce.localhost |
| tenant-a20e97e3 | Runtime 2acc79 | commerce | commerce-370f23f1 | commerce-370f23f1 | EAOSIT9714503b_commerce_tenanta20e97e3_commerce370f23f1 | 2026-12-08T19:43:06.8173558+00:00 | commerce-370f23f1.commerce.localhost |
| tenant-02e78b20 | Commerce e1105e | commerce | commerce-1e81be84 | commerce-1e81be84 | EAOSIT7deec835_commerce_tenant02e78b20_commerce1e81be84 | 2026-12-08T19:44:55.7818376+00:00 | commerce-1e81be84.commerce.localhost |
| tenant-ef4768fd | Runtime 55edea | commerce | commerce-be9e5a14 | commerce-be9e5a14 | EAOSIT00a8c15d_commerce_tenantef4768fd_commercebe9e5a14 | 2026-12-08T19:44:55.7818609+00:00 | commerce-be9e5a14.commerce.localhost |
| tenant-c9bdb720 | Commerce 53e7b1 | commerce | commerce-4718e698 | commerce-4718e698 | EAOSIT9dcba7cf_commerce_tenantc9bdb720_commerce4718e698 | 2026-12-08T19:46:17.5561407+00:00 | commerce-4718e698.commerce.localhost |
| tenant-b6da7020 | Runtime 074752 | commerce | commerce-ed5b0aa2 | commerce-ed5b0aa2 | EAOSIT7798d5c4_commerce_tenantb6da7020_commerceed5b0aa2 | 2026-12-08T19:46:17.5997126+00:00 | commerce-ed5b0aa2.commerce.localhost |
| tenant-c9bdb720 | Commerce 53e7b1 | academy | academy-6e8ef3f8 | academy-6e8ef3f8 | EAOSIT9dcba7cf_academy_tenantc9bdb720_academy6e8ef3f8 | 2026-12-08T19:46:22.4301578+00:00 | academy-6e8ef3f8.academy.localhost |
| tenant-e0a314fe | Parallel Trading | commerce | commerce-4a072442 | commerce-4a072442 | EAOSITf5af8a09_commerce_tenante0a314fe_commerce4a072442 | 2026-12-08T19:50:44.4960777+00:00 | commerce-4a072442.commerce.localhost |
| tenant-94900faa | commerce-starter a7600c | commerce | commerce-c8dcda96 | commerce-c8dcda96 | EAOSIT9cd058e9_commerce_tenant94900faa_commercec8dcda96 | 2026-12-08T19:51:19.6539476+00:00 | commerce-c8dcda96.commerce.localhost |
| tenant-0f9e5ba8 | HTTP Trading | commerce | commerce-65cca3fe | commerce-65cca3fe | EAOSIT1de5c282_commerce_tenant0f9e5ba8_commerce65cca3fe | 2026-12-08T19:51:33.8725011+00:00 | commerce-65cca3fe.commerce.localhost |
| tenant-e805ca0e | North Trading | commerce | commerce-e5460f2c | commerce-e5460f2c | EAOSITa375c9a9_commerce_tenante805ca0e_commercee5460f2c | 2026-12-08T19:51:45.7460189+00:00 | commerce-e5460f2c.commerce.localhost |
| tenant-8a7a57d5 | commerce-starter d7fda9 | commerce | commerce-afd515d8 | commerce-afd515d8 | EAOSITa7383f72_commerce_tenant8a7a57d5_commerceafd515d8 | 2026-12-08T19:51:52.1228696+00:00 | commerce-afd515d8.commerce.localhost |
| tenant-76e5523f | Two Shops | commerce | commerce-aa0fd308 | commerce-aa0fd308 | EAOSITa5e37bc9_commerce_tenant76e5523f_commerceaa0fd308 | 2026-12-08T19:51:52.1624637+00:00 | commerce-aa0fd308.commerce.localhost |
| tenant-e805ca0e | North Trading | academy | academy-ccfedab7 | academy-ccfedab7 | EAOSITa375c9a9_academy_tenante805ca0e_academyccfedab7 | 2026-12-08T19:51:52.6648091+00:00 | academy-ccfedab7.academy.localhost |
| tenant-5a827727 | North Trading | commerce | commerce-0245612c | commerce-0245612c | EAOSIT59d06880_commerce_tenant5a827727_commerce0245612c | 2026-12-08T19:51:54.2348716+00:00 | commerce-0245612c.commerce.localhost |
| tenant-2904a7b6 | Other Campus | academy | academy-1541b51c | academy-1541b51c | EAOSITa5e37bc9_academy_tenant2904a7b6_academy1541b51c | 2026-12-08T19:51:59.6110310+00:00 | academy-1541b51c.academy.localhost |
| tenant-f927e7d1 | commerce-starter 7c741e | commerce | commerce-63f0ae88 | commerce-63f0ae88 | EAOSITa4bc3754_commerce_tenantf927e7d1_commerce63f0ae88 | 2026-12-08T19:52:00.8730385+00:00 | commerce-63f0ae88.commerce.localhost |
| tenant-07597da0 | North Campus | academy | academy-ee9b42a0 | academy-ee9b42a0 | EAOSIT59d06880_academy_tenant07597da0_academyee9b42a0 | 2026-12-08T19:52:01.3242204+00:00 | academy-ee9b42a0.academy.localhost |
| tenant-76e5523f | Two Shops | commerce | commerce-033dde6f | commerce-033dde6f | EAOSITa5e37bc9_commerce_tenant76e5523f_commerce033dde6f | 2026-12-08T19:52:02.4496416+00:00 | commerce-033dde6f.commerce.localhost |
| tenant-b2cf9335 | commerce-starter 0116e0 | commerce | commerce-3e6f1715 | commerce-3e6f1715 | EAOSITf4a6e197_commerce_tenantb2cf9335_commerce3e6f1715 | 2026-12-08T19:52:03.7787782+00:00 | commerce-3e6f1715.commerce.localhost |
| tenant-cd2929be | commerce-starter 6cc4e3 | commerce | commerce-6a4462fb | commerce-6a4462fb | EAOSITf4a6e197_commerce_tenantcd2929be_commerce6a4462fb | 2026-12-08T19:52:05.2407074+00:00 | commerce-6a4462fb.commerce.localhost |
| tenant-b16797a4 | academy-campus 114f31 | academy | academy-969d961c | academy-969d961c | EAOSITf4a6e197_academy_tenantb16797a4_academy969d961c | 2026-12-08T19:52:06.6985020+00:00 | academy-969d961c.academy.localhost |
| tenant-ce9c5540 | commerce-starter 5b017b | commerce | commerce-a4fd1122 | commerce-a4fd1122 | EAOSITf872bbbf_commerce_tenantce9c5540_commercea4fd1122 | 2026-12-08T19:52:09.8016651+00:00 | commerce-a4fd1122.commerce.localhost |
| tenant-30e324ca | Runtime 38c5e8 | commerce | commerce-4f75dd96 | commerce-4f75dd96 | EAOSIT7b7feb9d_commerce_tenant30e324ca_commerce4f75dd96 | 2026-12-08T19:53:33.2539128+00:00 | commerce-4f75dd96.commerce.localhost |
| tenant-94b8be73 | commerce f2c06b | commerce | commerce-4711e1ff | commerce-4711e1ff | EAOSITe6a926c0_commerce_tenant94b8be73_commerce4711e1ff | 2026-12-08T19:53:39.4639036+00:00 | commerce-4711e1ff.commerce.localhost |
| tenant-8cb20d2a | academy 7e892c | academy | academy-068ef884 | academy-068ef884 | EAOSITe6a926c0_academy_tenant8cb20d2a_academy068ef884 | 2026-12-08T19:53:40.8861562+00:00 | academy-068ef884.academy.localhost |
| tenant-4787c0da | Http Trading | commerce | commerce-681996a8 | commerce-681996a8 | EAOSITed59a10b_commerce_tenant4787c0da_commerce681996a8 | 2026-12-08T19:53:49.0259930+00:00 | commerce-681996a8.commerce.localhost |
| tenant-6444d2aa | Commerce c4d02f | commerce | commerce-d934ceb7 | commerce-d934ceb7 | EAOSITec58cbd3_commerce_tenant6444d2aa_commerced934ceb7 | 2026-12-08T19:53:52.9441254+00:00 | commerce-d934ceb7.commerce.localhost |
| tenant-6444d2aa | Commerce c4d02f | academy | academy-04a19228 | academy-04a19228 | EAOSITec58cbd3_academy_tenant6444d2aa_academy04a19228 | 2026-12-08T19:53:56.1089118+00:00 | academy-04a19228.academy.localhost |
| tenant-f7e83886 | commerce f39b74 | commerce | commerce-6daf8a61 | commerce-6daf8a61 | EAOSITa667e0a1_commerce_tenantf7e83886_commerce6daf8a61 | 2026-12-08T19:54:05.8513771+00:00 | commerce-6daf8a61.commerce.localhost |
| tenant-8bf37d4e | South Trading | commerce | commerce-69d3eca7 | commerce-69d3eca7 | EAOSIT273cf0c7_commerce_tenant8bf37d4e_commerce69d3eca7 | 2026-12-08T19:54:15.7847703+00:00 | commerce-69d3eca7.commerce.localhost |
| tenant-0a29538d | Commerce c31ef3 | commerce | commerce-302204df | commerce-302204df | EAOSIT0ae98f9a_commerce_tenant0a29538d_commerce302204df | 2026-12-08T19:55:20.6800888+00:00 | commerce-302204df.commerce.localhost |
| tenant-0a29538d | Commerce c31ef3 | academy | academy-32b6c9a9 | academy-32b6c9a9 | EAOSIT0ae98f9a_academy_tenant0a29538d_academy32b6c9a9 | 2026-12-08T19:55:27.9195927+00:00 | academy-32b6c9a9.academy.localhost |
| tenant-550e897d | South Trading | commerce | commerce-5fdecd1d | commerce-5fdecd1d | EAOSIT3916319a_commerce_tenant550e897d_commerce5fdecd1d | 2026-12-08T19:55:42.3474416+00:00 | commerce-5fdecd1d.commerce.localhost |
| tenant-e9d47b92 | Http Trading | commerce | commerce-13ac57fe | commerce-13ac57fe | EAOSIT5934ce30_commerce_tenante9d47b92_commerce13ac57fe | 2026-12-08T19:55:53.8169015+00:00 | commerce-13ac57fe.commerce.localhost |
| tenant-9a0033e7 | commerce-starter 2b6c14 | commerce | commerce-3ba4e0d3 | commerce-3ba4e0d3 | EAOSITf6f25da3_commerce_tenant9a0033e7_commerce3ba4e0d3 | 2026-12-08T19:55:57.3310847+00:00 | commerce-3ba4e0d3.commerce.localhost |
| tenant-ce29a214 | commerce-starter fc1f38 | commerce | commerce-427321dd | commerce-427321dd | EAOSITa394bbf2_commerce_tenantce29a214_commerce427321dd | 2026-12-08T19:55:59.7343702+00:00 | commerce-427321dd.commerce.localhost |
| tenant-0ae7f53b | commerce-starter 3de1db | commerce | commerce-738ccdc8 | commerce-738ccdc8 | EAOSITcc157d65_commerce_tenant0ae7f53b_commerce738ccdc8 | 2026-12-08T19:56:02.4441460+00:00 | commerce-738ccdc8.commerce.localhost |
| tenant-a1d95df2 | commerce-starter 780da6 | commerce | commerce-e54833ae | commerce-e54833ae | EAOSIT2703e950_commerce_tenanta1d95df2_commercee54833ae | 2026-12-08T19:56:04.7800915+00:00 | commerce-e54833ae.commerce.localhost |
| tenant-d4476fc4 | commerce-starter 968abd | commerce | commerce-6abf3177 | commerce-6abf3177 | EAOSIT2703e950_commerce_tenantd4476fc4_commerce6abf3177 | 2026-12-08T19:56:05.9801910+00:00 | commerce-6abf3177.commerce.localhost |
| tenant-6c69c817 | academy-campus 834206 | academy | academy-0bd50289 | academy-0bd50289 | EAOSIT2703e950_academy_tenant6c69c817_academy0bd50289 | 2026-12-08T19:56:07.4144928+00:00 | academy-0bd50289.academy.localhost |
| tenant-32fc6cb1 | commerce-starter 8ea93a | commerce | commerce-15420275 | commerce-15420275 | EAOSITc19d604d_commerce_tenant32fc6cb1_commerce15420275 | 2026-12-08T19:56:10.2601218+00:00 | commerce-15420275.commerce.localhost |
| tenant-404136c9 | Parallel Trading | commerce | commerce-2410065a | commerce-2410065a | EAOSITa55d6d7a_commerce_tenant404136c9_commerce2410065a | 2026-12-08T19:56:13.7837400+00:00 | commerce-2410065a.commerce.localhost |
| tenant-34f96fb5 | Two Shops | commerce | commerce-31a6274f | commerce-31a6274f | EAOSITbff0abd1_commerce_tenant34f96fb5_commerce31a6274f | 2026-12-08T19:56:16.4400588+00:00 | commerce-31a6274f.commerce.localhost |
| tenant-c1d81e4c | Other Campus | academy | academy-47f6d615 | academy-47f6d615 | EAOSITbff0abd1_academy_tenantc1d81e4c_academy47f6d615 | 2026-12-08T19:56:17.6525728+00:00 | academy-47f6d615.academy.localhost |
| tenant-34f96fb5 | Two Shops | commerce | commerce-31c327d7 | commerce-31c327d7 | EAOSITbff0abd1_commerce_tenant34f96fb5_commerce31c327d7 | 2026-12-08T19:56:18.2607665+00:00 | commerce-31c327d7.commerce.localhost |
| tenant-44b5d67d | HTTP Trading | commerce | commerce-4d4a5da4 | commerce-4d4a5da4 | EAOSIT4dba2d59_commerce_tenant44b5d67d_commerce4d4a5da4 | 2026-12-08T19:56:26.6806374+00:00 | commerce-4d4a5da4.commerce.localhost |
| tenant-b9666c65 | North Trading | commerce | commerce-d60ca190 | commerce-d60ca190 | EAOSIT55c64499_commerce_tenantb9666c65_commerced60ca190 | 2026-12-08T19:56:29.5007119+00:00 | commerce-d60ca190.commerce.localhost |
| tenant-31172eac | North Campus | academy | academy-3a04cad7 | academy-3a04cad7 | EAOSIT55c64499_academy_tenant31172eac_academy3a04cad7 | 2026-12-08T19:56:30.5114775+00:00 | academy-3a04cad7.academy.localhost |
| tenant-c4cef2aa | Runtime 688f46 | commerce | commerce-5884c30f | commerce-5884c30f | EAOSIT2759d16a_commerce_tenantc4cef2aa_commerce5884c30f | 2026-12-08T19:56:32.8464844+00:00 | commerce-5884c30f.commerce.localhost |
| tenant-f093a381 | commerce 514316 | commerce | commerce-b3b80182 | commerce-b3b80182 | EAOSIT28b2e889_commerce_tenantf093a381_commerceb3b80182 | 2026-12-08T19:56:36.3703753+00:00 | commerce-b3b80182.commerce.localhost |
| tenant-a297c774 | academy 083ac1 | academy | academy-8abfe10f | academy-8abfe10f | EAOSIT28b2e889_academy_tenanta297c774_academy8abfe10f | 2026-12-08T19:56:37.4943316+00:00 | academy-8abfe10f.academy.localhost |
| tenant-81f4d756 | North Trading | commerce | commerce-d884689a | commerce-d884689a | EAOSIT3295a580_commerce_tenant81f4d756_commerced884689a | 2026-12-08T19:56:41.8671270+00:00 | commerce-d884689a.commerce.localhost |
| tenant-81f4d756 | North Trading | academy | academy-2affc930 | academy-2affc930 | EAOSIT3295a580_academy_tenant81f4d756_academy2affc930 | 2026-12-08T19:56:43.2388006+00:00 | academy-2affc930.academy.localhost |
| tenant-fe8b5074 | commerce c2e14a | commerce | commerce-bf23def1 | commerce-bf23def1 | EAOSIT17541c35_commerce_tenantfe8b5074_commercebf23def1 | 2026-12-08T19:56:46.2032611+00:00 | commerce-bf23def1.commerce.localhost |
| tenant-519fdfc4 | commerce 427c3b | commerce | commerce-75e28f46 | commerce-75e28f46 | EAOSIT28e3ec37_commerce_tenant519fdfc4_commerce75e28f46 | 2026-12-09T04:09:22.5852895+00:00 | commerce-75e28f46.commerce.localhost |
| tenant-921f8381 | commerce 28eb37 | commerce | commerce-cb0cff88 | commerce-cb0cff88 | EAOSITe7c55c93_commerce_tenant921f8381_commercecb0cff88 | 2026-12-09T04:09:23.5647789+00:00 | commerce-cb0cff88.commerce.localhost |
| tenant-77ef0863 | North Trading | commerce | commerce-9c56d618 | commerce-9c56d618 | EAOSIT67bba2aa_commerce_tenant77ef0863_commerce9c56d618 | 2026-12-09T04:09:25.0360077+00:00 | commerce-9c56d618.commerce.localhost |
| tenant-3c010edd | academy e78d55 | academy | academy-a1622782 | academy-a1622782 | EAOSIT28e3ec37_academy_tenant3c010edd_academya1622782 | 2026-12-09T04:09:25.5532493+00:00 | academy-a1622782.academy.localhost |
| tenant-afd6ee3c | South Trading | commerce | commerce-8d5048ec | commerce-8d5048ec | EAOSIT76a2c88d_commerce_tenantafd6ee3c_commerce8d5048ec | 2026-12-09T04:09:26.0815841+00:00 | commerce-8d5048ec.commerce.localhost |
| tenant-77ef0863 | North Trading | academy | academy-c4711d00 | academy-c4711d00 | EAOSIT67bba2aa_academy_tenant77ef0863_academyc4711d00 | 2026-12-09T04:09:27.8473367+00:00 | academy-c4711d00.academy.localhost |
| tenant-9a63ace9 | commerce d6fda8 | commerce | commerce-3ea5c2de | commerce-3ea5c2de | EAOSITd39f0d9c_commerce_tenant9a63ace9_commerce3ea5c2de | 2026-12-09T12:35:12.9635267+00:00 | commerce-3ea5c2de.commerce.localhost |
| tenant-fa8da1a2 | commerce 76e10a | commerce | commerce-6bbf392d | commerce-6bbf392d | EAOSIT86b91731_commerce_tenantfa8da1a2_commerce6bbf392d | 2026-12-09T12:35:13.1943704+00:00 | commerce-6bbf392d.commerce.localhost |
| tenant-dd52fc77 | North Trading | commerce | commerce-140551cf | commerce-140551cf | EAOSIT5eeb37b5_commerce_tenantdd52fc77_commerce140551cf | 2026-12-09T12:35:13.3415084+00:00 | commerce-140551cf.commerce.localhost |
| tenant-23e46ce8 | South Trading | commerce | commerce-567e93d7 | commerce-567e93d7 | EAOSITe6c92813_commerce_tenant23e46ce8_commerce567e93d7 | 2026-12-09T12:35:13.7623950+00:00 | commerce-567e93d7.commerce.localhost |
| tenant-898b2a56 | academy eb8d2b | academy | academy-d53456f5 | academy-d53456f5 | EAOSITd39f0d9c_academy_tenant898b2a56_academyd53456f5 | 2026-12-09T12:35:14.7834918+00:00 | academy-d53456f5.academy.localhost |
| tenant-dd52fc77 | North Trading | academy | academy-1e32087a | academy-1e32087a | EAOSIT5eeb37b5_academy_tenantdd52fc77_academy1e32087a | 2026-12-09T12:35:15.5334924+00:00 | academy-1e32087a.academy.localhost |
| tenant-8ba3d3d4 | commerce f9daa3 | commerce | commerce-cdbba674 | commerce-cdbba674 | EAOSITf406a42f_commerce_tenant8ba3d3d4_commercecdbba674 | 2026-12-09T13:05:41.0293173+00:00 | commerce-cdbba674.commerce.localhost |
| tenant-935d7597 | South Trading | commerce | commerce-ea6df855 | commerce-ea6df855 | EAOSITcb3f0234_commerce_tenant935d7597_commerceea6df855 | 2026-12-09T13:05:41.2155558+00:00 | commerce-ea6df855.commerce.localhost |
| tenant-be5af2d5 | commerce 1cda7e | commerce | commerce-0b79fdf8 | commerce-0b79fdf8 | EAOSIT4fe52bf0_commerce_tenantbe5af2d5_commerce0b79fdf8 | 2026-12-09T13:05:41.5984850+00:00 | commerce-0b79fdf8.commerce.localhost |
| tenant-a12e0985 | North Trading | commerce | commerce-a1110654 | commerce-a1110654 | EAOSITc0cb716b_commerce_tenanta12e0985_commercea1110654 | 2026-12-09T13:05:42.1402270+00:00 | commerce-a1110654.commerce.localhost |
| tenant-3691f9c1 | academy 9920b8 | academy | academy-d6c542fb | academy-d6c542fb | EAOSITf406a42f_academy_tenant3691f9c1_academyd6c542fb | 2026-12-09T13:05:51.3891301+00:00 | academy-d6c542fb.academy.localhost |
| tenant-a12e0985 | North Trading | academy | academy-0358ced4 | academy-0358ced4 | EAOSITc0cb716b_academy_tenanta12e0985_academy0358ced4 | 2026-12-09T13:05:56.4481536+00:00 | academy-0358ced4.academy.localhost |
| tenant-e0366d8c | Parallel Trading | commerce | commerce-9d5420d7 | commerce-9d5420d7 | EAOSITe583d809_commerce_tenante0366d8c_commerce9d5420d7 | 2026-12-09T15:27:22.5277705+00:00 | commerce-9d5420d7.commerce.localhost |
| tenant-c4368a04 | Two Shops | commerce | commerce-5dba6c81 | commerce-5dba6c81 | EAOSIT13b96885_commerce_tenantc4368a04_commerce5dba6c81 | 2026-12-09T15:27:26.6892585+00:00 | commerce-5dba6c81.commerce.localhost |
| tenant-02c27c72 | Other Campus | academy | academy-7720cc53 | academy-7720cc53 | EAOSIT13b96885_academy_tenant02c27c72_academy7720cc53 | 2026-12-09T15:27:28.1748229+00:00 | academy-7720cc53.academy.localhost |
| tenant-c4368a04 | Two Shops | commerce | commerce-49981fc1 | commerce-49981fc1 | EAOSIT13b96885_commerce_tenantc4368a04_commerce49981fc1 | 2026-12-09T15:27:28.7976879+00:00 | commerce-49981fc1.commerce.localhost |
| tenant-d73a60ba | Parallel Trading | commerce | commerce-7e52c770 | commerce-7e52c770 | EAOSIT656ddfae_commerce_tenantd73a60ba_commerce7e52c770 | 2026-12-09T15:40:36.8871561+00:00 | commerce-7e52c770.commerce.localhost |
| tenant-4b8f43c8 | Two Shops | commerce | commerce-fa90f99b | commerce-fa90f99b | EAOSIT97bf5556_commerce_tenant4b8f43c8_commercefa90f99b | 2026-12-09T15:40:46.2303876+00:00 | commerce-fa90f99b.commerce.localhost |
| tenant-81dabd3a | Other Campus | academy | academy-f7191152 | academy-f7191152 | EAOSIT97bf5556_academy_tenant81dabd3a_academyf7191152 | 2026-12-09T15:40:49.6102702+00:00 | academy-f7191152.academy.localhost |
| tenant-4b8f43c8 | Two Shops | commerce | commerce-7807887d | commerce-7807887d | EAOSIT97bf5556_commerce_tenant4b8f43c8_commerce7807887d | 2026-12-09T15:40:50.8487575+00:00 | commerce-7807887d.commerce.localhost |
| tenant-96622fd0 | Parallel Trading | commerce | commerce-205c2427 | commerce-205c2427 | EAOSIT01c1013a_commerce_tenant96622fd0_commerce205c2427 | 2026-12-09T15:42:07.9114993+00:00 | commerce-205c2427.commerce.localhost |
| tenant-c4e6d0bf | Two Shops | commerce | commerce-07705385 | commerce-07705385 | EAOSITf4ae7db8_commerce_tenantc4e6d0bf_commerce07705385 | 2026-12-09T15:42:24.7048382+00:00 | commerce-07705385.commerce.localhost |
| tenant-4bddf668 | Other Campus | academy | academy-9fe032cf | academy-9fe032cf | EAOSITf4ae7db8_academy_tenant4bddf668_academy9fe032cf | 2026-12-09T15:42:30.9808722+00:00 | academy-9fe032cf.academy.localhost |
| tenant-c4e6d0bf | Two Shops | commerce | commerce-f6244efe | commerce-f6244efe | EAOSITf4ae7db8_commerce_tenantc4e6d0bf_commercef6244efe | 2026-12-09T15:42:35.8227642+00:00 | commerce-f6244efe.commerce.localhost |
| tenant-b9126204 | commerce 9df218 | commerce | commerce-f1900907 | commerce-f1900907 | EAOSIT92dde27b_commerce_tenantb9126204_commercef1900907 | 2026-12-09T16:27:09.3847093+00:00 | commerce-f1900907.commerce.localhost |
| tenant-a8b9a364 | Parallel Trading | commerce | commerce-b904d93d | commerce-b904d93d | EAOSIT9e97aa87_commerce_tenanta8b9a364_commerceb904d93d | 2026-12-09T16:27:10.5206302+00:00 | commerce-b904d93d.commerce.localhost |
| tenant-ceb3d12e | Two Shops | commerce | commerce-5ed52c14 | commerce-5ed52c14 | EAOSIT8617a6c3_commerce_tenantceb3d12e_commerce5ed52c14 | 2026-12-09T16:27:20.6875942+00:00 | commerce-5ed52c14.commerce.localhost |
| tenant-99a323bd | Other Campus | academy | academy-5fc1e575 | academy-5fc1e575 | EAOSIT8617a6c3_academy_tenant99a323bd_academy5fc1e575 | 2026-12-09T16:27:24.4469632+00:00 | academy-5fc1e575.academy.localhost |
| tenant-ceb3d12e | Two Shops | commerce | commerce-7828e2d1 | commerce-7828e2d1 | EAOSIT8617a6c3_commerce_tenantceb3d12e_commerce7828e2d1 | 2026-12-09T16:27:26.3634167+00:00 | commerce-7828e2d1.commerce.localhost |
| tenant-db882c80 | Parallel Trading | commerce | commerce-d37fec2a | commerce-d37fec2a | EAOSITf89fe149_commerce_tenantdb882c80_commerced37fec2a | 2026-12-09T17:03:51.1377178+00:00 | commerce-d37fec2a.commerce.localhost |
| tenant-4b43b958 | commerce 784f9a | commerce | commerce-2eea9973 | commerce-2eea9973 | EAOSITd912e518_commerce_tenant4b43b958_commerce2eea9973 | 2026-12-09T17:03:51.9385517+00:00 | commerce-2eea9973.commerce.localhost |
| tenant-3e377fce | Two Shops | commerce | commerce-92bddfe1 | commerce-92bddfe1 | EAOSIT7c97e0bf_commerce_tenant3e377fce_commerce92bddfe1 | 2026-12-09T17:04:12.5751219+00:00 | commerce-92bddfe1.commerce.localhost |
| tenant-d3786770 | Other Campus | academy | academy-2d1f53fe | academy-2d1f53fe | EAOSIT7c97e0bf_academy_tenantd3786770_academy2d1f53fe | 2026-12-09T17:04:18.4699582+00:00 | academy-2d1f53fe.academy.localhost |
| tenant-3e377fce | Two Shops | commerce | commerce-d6a243b5 | commerce-d6a243b5 | EAOSIT7c97e0bf_commerce_tenant3e377fce_commerced6a243b5 | 2026-12-09T17:04:24.5034335+00:00 | commerce-d6a243b5.commerce.localhost |

## Appendix B. Instances that are not Completed-and-missing

These are the 24 instances that are not in Appendix A: 3 Completed with an online database, 16 RecoveryRequired, 4 Failed, and 1 Pending.

| Tenant | Organization | Application | Instance | State | Availability | Database | Physical | Profile | StartedUtc | Hostname | Host |
|---|---|---|---|---|---|---|---|---|---|---|---|
| tenant-11306bd2 | Live North | commerce | commerce-e70f1bdd | Completed | Verified | EAOS_commerce_tenant11306bd2_commercee70f1bdd | ONLINE | — | 2026-12-08T14:41:58.5794212+00:00 | commerce-e70f1bdd.commerce.localhost | verified |
| tenant-4ea3555a | North Retail 012A | commerce | commerce-4a872126 | Completed | Verified | EAOS_commerce_tenant4ea3555a_commerce4a872126 | ONLINE | — | 2026-12-09T00:32:19.5775792+00:00 | commerce-4a872126.commerce.localhost | verified |
| tenant-5fc1567b | Profile Trading | commerce | commerce-5a0b84a1 | Completed | Verified | EAOSIT1b88cab3_commerce_tenant5fc1567b_commerce5a0b84a1 | ONLINE | profile-f425f3c2 | 2026-12-08T14:37:59.1086649+00:00 | commerce-5a0b84a1.commerce.localhost | verified |
| tenant-7f2437eb | commerce 22ac28 | commerce | commerce-dd7bd9e5 | Failed | Verified | EAOSIT2ee7aa2d_commerce_tenant7f2437eb_commercedd7bd9e5 | missing | — | 2026-12-08T19:51:10.7691399+00:00 | commerce-dd7bd9e5.commerce.localhost | verified |
| tenant-48309daf | commerce 6749c7 | commerce | commerce-6700db8f | Failed | Verified | EAOSIT2fc7493c_commerce_tenant48309daf_commerce6700db8f | missing | — | 2026-12-08T19:50:58.3494693+00:00 | commerce-6700db8f.commerce.localhost | verified |
| tenant-dfb7e634 | Commerce 88b51b | commerce | commerce-48bfe418 | Failed | Verified | EAOSIT6eb4ae05_commerce_tenantdfb7e634_commerce48bfe418 | missing | — | 2026-12-08T19:50:53.1597042+00:00 | commerce-48bfe418.commerce.localhost | verified |
| tenant-4bbb5c30 | commerce-starter 42fb2c | commerce | commerce-68093f31 | Failed | Verified | EAOSIT8cf68c30_commerce_tenant4bbb5c30_commerce68093f31 | missing | — | 2026-12-08T14:38:01.1015141+00:00 | commerce-68093f31.commerce.localhost | verified |
| tenant-ef4f7f53 | DruChi Demo | commerce | commerce-e6da282b | Pending | NameAssigned | — | no-name | — | — | — | none |
| tenant-e88f2865 | Campus Academy | academy | academy-aa1e554c | RecoveryRequired | Unavailable | EAOS_academy_tenante88f2865_academyaa1e554c | missing | — | 2026-12-07T15:11:24.9335287+00:00 | — | none |
| tenant-061a1323 | Import Trading | commerce | commerce-01b596ea | RecoveryRequired | Verified | EAOSIT53946933_commerce_tenant061a1323_commerce01b596ea | missing | — | 2026-12-08T19:52:05.3086486+00:00 | commerce-01b596ea.commerce.localhost | verified |
| tenant-7747ed75 | Import Trading | commerce | commerce-1097f5f2 | RecoveryRequired | Verified | EAOSIT695a8da5_commerce_tenant7747ed75_commerce1097f5f2 | missing | — | 2026-12-09T15:27:30.0426151+00:00 | commerce-1097f5f2.commerce.localhost | verified |
| tenant-797027b4 | Import Trading | commerce | commerce-13adf9fc | RecoveryRequired | Verified | EAOSIT2022620c_commerce_tenant797027b4_commerce13adf9fc | missing | — | 2026-12-09T17:04:29.6940830+00:00 | commerce-13adf9fc.commerce.localhost | verified |
| tenant-9dd789ba | Import Trading | commerce | commerce-2107c6b8 | RecoveryRequired | Verified | EAOSIT3cf0f3f8_commerce_tenant9dd789ba_commerce2107c6b8 | missing | — | 2026-12-08T14:52:11.7626043+00:00 | commerce-2107c6b8.commerce.localhost | verified |
| tenant-e4b09e79 | Import Trading | commerce | commerce-3cdf8030 | RecoveryRequired | Verified | EAOSITd0c5a4db_commerce_tenante4b09e79_commerce3cdf8030 | missing | — | 2026-12-08T14:40:14.3568309+00:00 | commerce-3cdf8030.commerce.localhost | verified |
| tenant-cf8ddbbc | Import Trading | commerce | commerce-623ae5d1 | RecoveryRequired | Verified | EAOSITf40be0c3_commerce_tenantcf8ddbbc_commerce623ae5d1 | missing | — | 2026-12-08T16:27:44.2021262+00:00 | commerce-623ae5d1.commerce.localhost | verified |
| tenant-2433d69e | Import Trading | commerce | commerce-97fa48ae | RecoveryRequired | Verified | EAOSIT8fa4e811_commerce_tenant2433d69e_commerce97fa48ae | missing | — | 2026-12-09T15:42:40.5064559+00:00 | commerce-97fa48ae.commerce.localhost | verified |
| tenant-ea69cabf | Import Trading | commerce | commerce-9a8df42a | RecoveryRequired | Verified | EAOSIT76b4cfce_commerce_tenantea69cabf_commerce9a8df42a | missing | — | 2026-12-08T19:56:21.3935607+00:00 | commerce-9a8df42a.commerce.localhost | verified |
| tenant-c2fe9046 | Import Trading | commerce | commerce-cba7cdc3 | RecoveryRequired | Verified | EAOSITbd691153_commerce_tenantc2fe9046_commercecba7cdc3 | missing | — | 2026-12-08T17:13:27.9884437+00:00 | commerce-cba7cdc3.commerce.localhost | verified |
| tenant-22734d53 | Import Trading | commerce | commerce-ec900f9a | RecoveryRequired | Verified | EAOSITef73a283_commerce_tenant22734d53_commerceec900f9a | missing | — | 2026-12-09T15:40:53.6314555+00:00 | commerce-ec900f9a.commerce.localhost | verified |
| tenant-22500484 | Import Trading | commerce | commerce-ef7039aa | RecoveryRequired | Verified | EAOSIT11bbac02_commerce_tenant22500484_commerceef7039aa | missing | — | 2026-12-09T16:27:29.7238406+00:00 | commerce-ef7039aa.commerce.localhost | verified |
| tenant-813928ae | Import Trading | commerce | commerce-fb3b23b6 | RecoveryRequired | Verified | EAOSIT0416194c_commerce_tenant813928ae_commercefb3b23b6 | missing | — | 2026-12-08T14:38:16.8047454+00:00 | commerce-fb3b23b6.commerce.localhost | verified |
| tenant-b7834f88 | North Trading | commerce | commerce-b02a9969 | RecoveryRequired | Unavailable | EAOS_commerce_tenantb7834f88_commerceb02a9969 | missing | — | 2026-12-07T15:11:24.1971193+00:00 | — | none |
| tenant-869359a8 | Payment Academic Demo | academy | academy-9d37b041 | RecoveryRequired | Unavailable | EAOS_academy_tenant869359a8_academy9d37b041 | missing | — | 2026-12-07T15:45:45.8910495+00:00 | — | none |
| tenant-577feefb | Payment Commerce Demo | commerce | commerce-01f9ac84 | RecoveryRequired | NameAssigned | EAOS_commerce_tenant577feefb_commerce01f9ac84 | missing | — | 2026-12-07T15:43:32.9709564+00:00 | — | none |
