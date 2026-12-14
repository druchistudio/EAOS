# 06 — Database and Provisioning Assessment

No database connection was opened. Every table below is a `CREATE TABLE` string or an EF migration in the repository. A live catalog may differ if it was migrated by an older build. `docs/database/SaaSManagementDB-Structure.md` is a past read dated 10 December 2026 and is documentation-only.

## Databases the source knows

| Database | How it is named | Owner in source | Purpose |
|---|---|---|---|
| `SaaSManagementDB` | Connection catalog, or the default SMP identity name | Control plane + EF `saas` + `smp_identity` | Tenants, catalogue, SMP users, app configuration, themes |
| `EAOS_{application}_{tenant}_{instance}` | `TenantDatabaseNames.Create` | `TenantSqlDatabase` | One catalog per application instance |
| `{instanceId}.sqlite` | `LocalInstanceDatabase` | Host type, tests only on the request path | Device sync tables |
| `SaaSManagementDB_DEV002_PersistenceTests` | `SqlExpressFixture` | Persistence tests, if run | Isolated persistence tests |
| `SaaSManagementDB_DEV002_ApiTests` | `ApiSqlFixture` | API tests, if run | Isolated API tests |
| Names starting `EAOSIT` and ending `_SmpIdentity` or `Control` | `IsSmpIdentityDatabaseName` | Integration tests | Treated as SMP identity catalogs |

`TenantDatabaseOptions.SmpIdentityDatabase` is not set by `From()`, so SMP identity targets the name `SaaSManagementDB` unless a test passes another name. Tenant provisioning refuses SMP identity names.

## Connection resolution

`SaaSManagementConnection.Resolve` (`src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementConnection.cs`):

1. Environment variable `ConnectionStrings__SaaSManagementDB`.
2. Else `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`.
3. Optional catalog override. An empty catalog throws.

Tenant open (`TenantSqlDatabase` master connection): use `TenantDatabases:ConnectionString` when set; otherwise the SaaS management connection, then replace `InitialCatalog` with the instance database name.

Committed host appsettings do not set `TenantDatabases:ConnectionString`. Resolution therefore depends on the environment variable or the SaaS Development file. That file uses Windows integrated security and contains no password. The string is not copied into this report.

`control.ConnectionProfile` stores a secret reference (`ControlPlaneDatabase`), not a connection string. Provisioning does not open that reference.

## Control-plane schema `control`

Defined by `ControlPlaneDatabase` schema SQL. Tables:

`Application`, `ApplicationDomain`, `Setting`, `Tenant`, `TenantApplication`, `Checkout`, `CheckoutPlugin`, `Instance`, `InstancePlugin`, `InstanceDomain`, `PaymentMethod`, `Invoice`, `InvoiceLine`, `Payment`, `PaymentSubmission`, `PaymentAudit`, `PlanRevision`, `PlanBenefit`, `PlanFeature`, `CustomPlan`, `CustomPlanBenefit`, `ManagementAudit`, `ConnectionProfile`.

Foreign keys present in that script include ApplicationDomain→Application, TenantApplication→Tenant, Checkout→Tenant, CheckoutPlugin→Checkout, Instance→TenantApplication, InstancePlugin→Instance, InstanceDomain→Instance, Invoice→Tenant, InvoiceLine→Invoice, Payment→Tenant, PaymentSubmission→Payment, PlanBenefit→PlanRevision, PlanFeature→PlanRevision, CustomPlanBenefit→CustomPlan.

Columns that look like references and have no foreign key in the script include `TenantApplication.ApplicationCode`, checkout plan and payment identifiers, `CheckoutPlugin.PluginId`, instance plan, checkout, firm, and connection profile, `InstancePlugin.PluginId`, invoice checkout and settled payment, payment invoice, method, and checkout, `PaymentAudit.PaymentId`, and `CustomPlan.ApplicationCode`.

## Catalogue schema `control` (same catalog)

`CatalogueDatabase.EnsureCatalogueSchema`: `Plugin`, `PluginDependency`, `PluginApplication`, `PluginFeatureLabel`, `PlatformFeature`, `PlatformPlan`, `PlatformPlanBenefit`, `PlatformPlanPlugin`, `PluginModel`, `PluginField`, `PluginMetadata`.

These reference each other and `control.Application`. `PlatformFeature.ApplicationCode` has no foreign key to `Application`. `PluginMetadata` holds the runtime JSON document.

`control.PlanBenefit` and `control.PlatformPlanBenefit` are different tables.

## EF schema `saas` (SaaSManagementDB only)

Migrations under `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/`:

| Migration | Objects |
|---|---|
| `20261122054806_InitialAppConfiguration` | `saas.AppConfiguration`, `saas.AppConfigurationHistory`. History FK to configuration. |
| `20261205031520_AdminThemeCatalogue` | `saas.ThemeDefinition`, `ThemeVersion` (FK), `ThemeAssignment` (FKs), `ThemeAudit` (no FK). Triggers `TR_ThemeAudit_AppendOnly`, `TR_ThemeVersion_ImmutablePublished`. |

Provider package: `Microsoft.EntityFrameworkCore.SqlServer` 10.0.15.

There is no EF migration class for the `control` schema. Documentation `SaaSManagementDB-Structure.md` says the host inserts a marker `20261208193000_ControlPlane`. That marker is not an EF class in the repository. Confidence in the marker: **LOW** (documentation-only). Confidence that `control` is created by C# SQL: **HIGH**.

## Tenant schema `platform`

`TenantSqlDatabase.EnsurePlatform`: `MigrationHistory`, `SchemaOwner`, `AppConfiguration`. No foreign keys.

`platform.AppConfiguration` is not `saas.AppConfiguration`. The tenant table is a shorter shape, unique on `ConfigurationKey` only. The SaaS table carries owner, scope, environment, secret reference, and rowversion.

## Tenant schema `identity` and `smp_identity`

`TenantSqlDatabase.Identity.cs`.

Tenant schema `identity` includes `TenantId` and `InstanceId`. SMP schema `smp_identity` does not.

Tables: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`. Link tables declare foreign keys with `ON DELETE CASCADE`.

`TenantSqlDatabase.IdentitySecurity.cs`: `AuthenticationSession`, `RecoveryToken`, `SecurityAudit`. `UserId` columns have no foreign key to `AspNetUsers`.

User ids are strings `user-` plus 16 hex characters, `nvarchar(450)`. Role rows created by the script are `USER` and `ADMIN`.

Username uniqueness is an index on `NormalizedUserName` per schema, which matches one database per instance.

## Plugin schemas

`TenantMigrationScripts.cs`.

Generic `Record` for each plugin schema: id, kind, payload, links, version. `LinkedRecordId` has no foreign key.

Product catalogue: `Category`, `Brand`, `Unit`, `Attribute`, `Product`, `Barcode`, `Variant`. Unique indexes. No foreign key on `Category.ParentId`, `Product.CategoryId`, `Product.BrandId`, `Product.UnitId`, `Barcode.ProductId`, or `Variant.ProductId`.

Inventory: `Location`, `StockLot`, `StockPost`, `StockMovement`, `ValuationPosition`. No foreign key from lot or movement to product, variant, or location.

Money columns in these scripts are `decimal(18, 2)` or `decimal(18, 4)`, not `decimal(38, 6)`.

## SQLite

`LocalInstanceDatabase` (`LocalInstanceDatabase.cs`):

- File `{directory}/{instanceId}.sqlite`.
- Tables `local_binding`, `sync_cursor`, `pending_command`, `conflict`, `local_meta`.
- `local_binding` has no primary key in the script that was inspected.
- No foreign keys.
- Comments state that secrets are not stored.
- `DesktopWindowRegistry` in the same area is an in-memory dictionary, not SQLite.

The host pipeline does not construct this type. The browser client does not open this file. Tenant and device isolation for SQLite is therefore implemented as a server type and tested from `ControlPlaneIsolationTests`, and it is not the offline database the web client uses.

`createTauriSessionStore` and `createAndroidSessionStore` refuse writes.

## Provisioning behavior

| Concern | Source behavior |
|---|---|
| Create | `CREATE DATABASE` when mode is `AutomaticDatabase` and the catalog is missing. |
| Reuse | If the catalog exists, creation is skipped and schema ensure runs. |
| Refuse | `PreCreatedDatabase` does not create. SMP identity names are refused for tenants. |
| Order | Platform schema, identity schema, then plugin scripts in the order coded in `OnboardingService`. |
| Failure | Exception surfaces as `OnboardingException` or an unhandled error. `RecoveryRequired` when a completed instance later has no database. No compensating transaction across `CREATE DATABASE` and later schema batches was identified. SQL Server commits `CREATE DATABASE` independently of a surrounding transaction. |
| Upgrade | `Ensure*` methods are idempotent scripts in source. There is no versioned tenant migrator beyond `platform.MigrationHistory` rows written by those scripts. |
| Transactions | Per-command SQL. Not a single distributed transaction from checkout to ready instance. |

`ProvisionFailuresRemaining` can throw on purpose in tests. It is not production compensation logic.

## Naming and ownership

| Issue | Status |
|---|---|
| Two `AppConfiguration` tables | Different schemas and shapes. Confusing name. |
| Plugin business tables only for catalogue and inventory | Purchase, sales, academy, and accounts do not own tables. |
| Identity table names `AspNet*` | Suggests ASP.NET Identity. The host does not register that stack. |
| Control-plane identifiers without FKs | Orphan rows are possible if writers disagree. Writers are all in `EAOS.Host`, which reduces the chance and does not enforce it. |
| Cross-tenant SQL | Instance data is in a separate catalog. Identity commands filter `TenantId` and `InstanceId`. A bug in name generation would be the cross-tenant risk. The client cannot pass the catalog name. |
| Cross-plugin SQL | Schema check on migration text. No FK across schemas. In-process store calls ignore the schema boundary. |

## Indexes

Identity scripts create unique indexes on normalized user name and role name. Catalogue and inventory scripts create unique indexes called out in `TenantMigrationScripts` (including a filtered unique index for serial values). Control-plane uniqueness was not fully enumerated beyond primary keys and the foreign keys listed above. A claim that every lookup column is indexed would be unsupported. Status of “missing indexes” for reporting queries: **NEEDS_VERIFICATION** against a live plan, because this audit did not inspect query plans.

## What was not verified

- That `CREATE DATABASE` succeeds on the developer SQL Server instance.
- That the live `SaaSManagementDB` matches these scripts.
- Recovery after a failure halfway through plugin scripts.
- SQLite behavior on a device.
