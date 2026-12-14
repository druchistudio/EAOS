# EAOS-CLEAN-REBUILD-001 — Implementation report

Inspection date: 2026-12-10. This report records only the mechanisms required to rebuild a database-driven development platform. It does not audit or recover existing tenant rows.

## 1. Database creation and migrations

Control-plane tables live in `SaaSManagementDB`, schema `control`. `ControlPlaneDatabase.EnsureSchema` creates them with embedded SQL when the host or a test constructs `OnboardingStore`. The script is insert-only for missing tables (`IF OBJECT_ID IS NULL`) and does not alter columns that already exist. Application roots are inserted from `ProductDomains` on that same path.

`saas` tables (app configuration and themes) are EF Core migrations in `EAOS.Infrastructure`. `EAOS.SaaSManagement.Host` registers `SaaSManagementDbContext` when the `SaaSManagementDB` connection string is non-empty. Host startup does not call `Database.Migrate()`. Applying those migrations is a separate `dotnet ef database update` against that project.

Tenant application databases are created by `TenantSqlDatabase.CreateIfMissing` (`CREATE DATABASE` on `master`). Naming is `{NamePrefix}_{application}_{tenantId}_{instanceId}` with hyphens removed. The development prefix in `EAOS.Host` `appsettings.json` is `EAOS`. Plugin schema migrations run through the existing module lifecycle into `platform.MigrationHistory`. Identity schema is created by `EnsureTenantIdentity` during provisioning.

The development connection is read by `SaaSManagementConnection.Resolve`: environment variable `ConnectionStrings__SaaSManagementDB` first, otherwise `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`. The catalog name in that file is `SaaSManagementDB` on `localhost\SQLEXPRESS2019`.

## 2. PlatformCatalogue plugins and dependencies

`PlatformCatalogue.cs` is a compiled catalogue. It is not stored in SQL. Before this change the runtime registry, plan inclusion, and feature grants were read from that type.

Applications in the catalogue: `commerce` (DruChi Commerce) and `academy` (previously displayed as DruChi Academic). `studio` exists only as a product root in `ProductDomains` (`studio.localhost`). It has no plugins and no plans.

Commerce plugins, in dependency order used by the module resolver:

| Plugin | Mandatory | Depends on | Included from level | Ala-carte price |
| --- | --- | --- | --- | --- |
| product-catalogue | yes | — | — | — |
| inventory | yes | product-catalogue | — | — |
| purchase | yes | inventory | — | — |
| sales | yes | product-catalogue, inventory | — | — |
| credit-collections | no | sales | 2 | 25 |
| jobwork | no | inventory | 3 | 15 |
| online-ordering | no | sales, credit-collections | — | 20 |
| accounts | no | — | — | 30 |
| warehouse-management | no | — | — | none (not priced) |

Academy plugins:

| Plugin | Mandatory | Depends on | Included from level | Ala-carte price |
| --- | --- | --- | --- | --- |
| academic-structure | yes | — | — | — |
| student-admission | yes | academic-structure | — | — |
| attendance | yes | student-admission | — | — |
| examination | no | student-admission | 2 | 18 |
| fees | no | student-admission, accounts | 2 | 22 |
| timetable | no | academic-structure | 3 | 12 |
| accounts | shared | — | — | 30 |
| warehouse-management | shared | — | — | none |

`accounts` and `warehouse-management` are marked `both`. They are not mandatory for either application. Inclusion is `mandatory for that application` or `numeric level >= IncludedFromLevel`. Feature grants stay on explicit feature rows (discount, valuation, examination, fees, reconciliation). They are not inferred from plan display names.

Approved prices that already exist: commerce level 1 = 49, level 2 = 99, level 3 = 149; academy level 1 = 39, level 2 = 89, level 3 = 129. There is no approved level-4 price and no approved extra plugin for a fourth tier. COM-003G is not part of this catalogue and is not reintroduced.

## 3. Models, metadata, plans, and composition

Runtime UI metadata is `RuntimePluginMetadata.Create()`, assigned to `RuntimeMetadataCatalogue.Contributions` in a static constructor. Engines in `RuntimeUiModel` consume that list. It is not loaded from SQL.

Plans and plan inclusion are the static `PlanSeed` list plus `IsIncluded`. Checkout and instance plugin rows (`control.CheckoutPlugin`, `control.InstancePlugin`) store a tenant's selection. They are not the platform catalogue.

Previous customer-facing plan ids and names:

- commerce-starter / Starter / 49
- commerce-growth / Growth / 99
- commerce-plus / Commerce Plus / 149
- academy-campus / Campus / 39
- academy-institution / Institution / 89
- academy-plus / Campus Plus / 129

## 4. Tenant registration and provisioning

`POST /api/v1/platform/onboarding/tenants` accepts organization name and admin email only. `control.Tenant` has no mobile column. `RegisterTenant` is idempotent on admin email.

Provisioning is synchronous in `OnboardingService.Provision`: quote, payment verification, then `PrepareDatabase` / `CreateIfMissing`, then module installation in dependency order. Instance hostnames are `{instanceCode}.{productRoot}.localhost`. `ResolveHost` uses `ProductDomains` and `control.InstanceDomain`. It does not read a public domain column. `ApplicationDomain` rows are product roots and are not consulted by `ResolveHost`.

## 5. Tests and database configuration

Relevant test projects:

- `tests/server/EAOS.Host.Tests` — onboarding, provisioning, runtime metadata, payments
- `tests/server/EAOS.ModulePlatform.Tests`
- `tests/server/EAOS.PluginPlatform.Tests`
- `tests/server/EAOS.Contracts.Tests`
- `tests/server/EAOS.AppConfiguration.UnitTests`
- `tests/integration/EAOS.SaaSManagement.ApiTests` — database `SaaSManagementDB_DEV002_ApiTests`
- `tests/integration/EAOS.AppConfiguration.PersistenceTests` — database `SaaSManagementDB_DEV002_PersistenceTests`

Host tests construct `OnboardingService`, which calls `SaaSManagementConnection.Resolve()`. Without `ConnectionStrings__SaaSManagementDB`, that is the development `SaaSManagementDB`. Integration fixtures use the `DEV002` names above and do not drop them. Tenant databases created by host tests use an `EAOSIT` plus eight hex prefix and are dropped by those tests that call `DropIntegrationDatabases`.

## 6. Changes that must be preserved

Do not revert unrelated working-tree edits. In particular keep:

- `docs/database/SaaSManagementDB-Structure.md`
- `docs/governance/reports/EAOS-DB-AUDIT-001-REPORT.md`

Do not commit or push. Do not drop databases that are not EAOS control, EAOS tenant, or the two named integration-test databases. `DCC_*`, SolutionBooks, path-named databases, and any database in `RECOVERY_PENDING` are out of scope.

## 7. Decisions this implementation will not invent

- Platinum and Premium have no approved price and no approved plugin beyond the level-3 composition. They are stored and are not offered for payment.
- DruChi Studio has no approved plugin composition and no approved public domain. It is seeded as a platform application with customer onboarding disabled.
- No production public hostname is approved in the repository. `PublicDomain` is stored and used when present. Local development resolution stays on the existing `*.localhost` roots.
- SMP login credentials are not invented. If the approved identity store has no development user, that is reported as a blocker.
- Audit tables and immutability triggers stay. Audit writes on the control plane are off for the development host (`PlatformFoundation:AuditEnabled` false) so the testing phase does not append management, payment, or authorization audit records. The write path remains so auditing can be turned back on.
