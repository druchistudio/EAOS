# EAOS Plugin Development Phase 2 — Core Reset and Category Validation Report

**Status:** Completed with mandatory stop conditions (physical table + entity permissions)  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**Baseline HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae` (`EAOS-PLUGIN-DEVELOPMENT-PHASE1-END`)  
**Working tree at start:** Clean  
**Date:** 19 December 2026  
**Rule observed:** No commit, push, merge, or deploy.

This exercise validates the **already approved** EAOS plugin architecture by removing Host-owned Product Catalogue / Inventory business implementations, establishing a clean Core SMP baseline, provisioning one Commerce tenant without plugin business tables, and attempting Category creation through the approved control-plane model lifecycle.

---

## Executive verdict

| Area | Result |
|---|---|
| Host no longer owns Catalogue/Inventory stores, DDL, APIs, metadata, or product/inventory permissions | **PASS** |
| Automatic plugin business migrations disabled (`MigrationsFor` → `[]`) | **PASS** |
| New initial EF Core migration `InitialEaosCore` creates only `saas` Core tables | **PASS** |
| Fresh `SaaSManagementDB` + control/identity + Commerce catalogue | **PASS** |
| One Commerce tenant/instance with Core/platform/identity only — **no** plugin business tables | **PASS** |
| Product Catalogue discovered; Category model/fields persisted via `CatalogueModelStore` | **PASS** (metadata) |
| Entity permissions established by model lifecycle | **STOP** |
| Physical `Category` table via approved model→table provisioning | **STOP** |
| Form/List/Nav fully validated with auth + table | **PARTIAL** (metadata resolves; no menus; no table) |

**Acceptance condition not fully met:** Category metadata can be created without Host business definitions, but the approved runtime **cannot** create the physical Category table or entity permissions from model creation alone. No workaround was implemented in Host.

---

## 1. Git baseline

| Item | Value |
|---|---|
| Required branch (brief) | `EAOS-PLUGIN-DEVELOPMENT-PHASE2` |
| Actual branch | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` |
| HEAD (start) | `b0272175bb145a6b0335c51060d0ce84570f8fae` |
| Upstream | `origin/feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` |
| Pre-existing uncommitted work | None |
| Old reference branch | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE1` (read-only; unused for restore) |

---

## 2. Working-tree changes

### Before

Clean at `b027217`.

### After (uncommitted)

Approximately **34 paths**, net **~−6.6k lines** (Host plugin business removal + EF squash).

**Deleted (Host plugin business):**

- `CatalogueStore.cs`, `InventoryStore.cs`
- `CommerceEndpoints.cs`, `CommerceModels.cs`, `CommerceSession.cs`
- `OnboardingService.Commerce.cs`

**Deleted (old EF migrations):**

- `20261122054806_InitialAppConfiguration.*`
- `20261205031520_AdminThemeCatalogue.*`
- `20261217031326_AdminExperienceCatalogue.*`
- `20261217062825_AdminExperienceThemeSelection.*`

**Added:**

- `Migrations/20261218192933_InitialEaosCore.cs` (+ Designer + regenerated Snapshot)
- `PluginHostBoundaryTests.cs`
- `DevelopmentPhase2BaselineSeed.cs`, `DevelopmentPhase2CategoryValidation.cs`
- This report

**Modified (key):** `OnboardingService.cs` (`MigrationsFor` empty), `TenantMigrationScripts.cs`, `RuntimePluginMetadata.cs`, `AuthorizationModel.cs`, `OnboardingService.Runtime.cs`, Host tests, `Program.cs` (Phase 2 CLI flags).

---

## 3. Files/directories removed vs preserved

### Removed / gutted (plugin-specific)

| Path | Action |
|---|---|
| `PlatformFoundation/CatalogueStore.cs` | Deleted |
| `PlatformFoundation/InventoryStore.cs` | Deleted |
| `PlatformFoundation/Commerce*.cs` (endpoints/models/session) | Deleted |
| `PlatformFoundation/OnboardingService.Commerce.cs` | Deleted |
| `TenantMigrationScripts.CatalogueMaster` / `InventoryLedger` | Removed |
| `RuntimePluginMetadata.Catalogue()` / `Inventory()` | Removed from seed contributions |
| Product/inventory `PermissionCatalogue` permits | Removed |
| Runtime dispatch for `product-catalogue.*` / `inventory.*` | Removed |
| Old EF migration chain (4 migrations) | Replaced by `InitialEaosCore` |

### Preserved (generic EAOS Core / infrastructure)

| Area | Paths |
|---|---|
| Catalogue loader / model API | `CatalogueDatabase`, `CatalogueModelStore`, `CatalogueModelEndpoints` |
| Platform catalogue façade | `PlatformCatalogue`, `CatalogueSeed` (registration rows retained) |
| Control plane | `ControlPlaneDatabase`, `OnboardingStore` |
| Tenant SQL runners | `TenantSqlDatabase*`, `TenantDatabaseNames`, `SchemaInitializationGate` |
| Generic DDL helpers | `TenantMigrationScripts.Ownership`, `RecordPayload` (not auto-run) |
| Runtime engines | Form/List/Nav engines in `RuntimeUiModel` (public contracts unchanged) |
| Identity / authz framework | Identity*, authorization evaluator |
| Module/plugin platforms | `EAOS.ModulePlatform`, `EAOS.PluginPlatform`, GST plugin project |
| User settings / Admin Experience | Unchanged engines |

**Confirmation:** Protected Core engines (Form View, List View, Navigation, Entity Workspace, Lookup, shared UI, Universal Admin Shell) were **not** redesigned or replaced. Only Host-owned catalogue/inventory business bleed and migration history files were removed.

---

## 4. PlatformFoundation cleanup details

| Concern | Before | After |
|---|---|---|
| Physical Category/Product tables | Host `CatalogueMaster` on provision | Not created; `MigrationsFor` returns `[]` |
| Catalogue CRUD | `CatalogueStore` in Host | Deleted |
| Inventory CRUD | `InventoryStore` in Host | Deleted |
| Runtime metadata for catalogue | Hard-coded `RuntimePluginMetadata.Catalogue()` | Not seeded; models added via `CatalogueModelStore` |
| Permissions | `category.manage`, `product.*`, `inventory.*` in Host | Removed from `PermissionCatalogue` |
| Plugin registration rows | `CatalogueSeed` product-catalogue | **Retained** (discovery/subscription) |

---

## 5. Migration cleanup and new Initial Core migration

### Removed

All prior EF files under `EAOS.Infrastructure/AppConfiguration/Migrations/`.

### Added

`20261218192933_InitialEaosCore` — single initial migration from the verified approved `SaaSManagementDbContext` model (AppConfiguration, Themes, Admin Experience). Schema: **`saas` only**. No plugin tables.

### Infrastructure preserved

- `TenantSqlDatabase.Apply` / `Ensure*`
- `ControlPlaneDatabase.EnsureSchema` (`control`)
- `CatalogueDatabase.EnsureLoaded` (catalogue tables + seed)
- `EnsureSmpIdentity` (`smp_identity`)
- EF history table `[saas].[__SaaSManagementMigrations]`

### Verification (empty DB `SaaSManagementDB_Phase2CoreVerify`)

- Applied `InitialEaosCore` successfully
- Tables: only `saas.*` (11 including history)
- Indexes: PKs + existing UX/IX from model configurations
- Plugin tables (`Category`, `Product`, `p_*`): **none**

---

## 6. Core / SMP database ownership inventory (post-reset)

**Server:** `localhost\SQLEXPRESS2019`

| Database | Role | Action taken |
|---|---|---|
| `SaaSManagementDB` | Active SMP (fresh) | Created with Phase2 physical filenames; EF `InitialEaosCore`; EnsureSchema + catalogue seed + SMP identity |
| `SaaSManagementDB_PrePhase2` | Archive of prior SMP | Renamed from old `SaaSManagementDB` (not dropped) |
| `SaaSManagementDB_Phase2CoreVerify` | Migration verify DB | Kept for evidence |
| `EAOS_*` / `EAOSITLV_*` tenant DBs | Prior tenants | Phase C: dropped all `p_*` schemas + plugin migration history; `platform`/`identity` preserved |
| `DCC_*`, `SolutionBooks`, etc. | Unrelated | **Untouched** |

### Fresh `SaaSManagementDB` schemas

| Schema | Owner | Contents |
|---|---|---|
| `saas` | EF `InitialEaosCore` | AppConfiguration*, Theme*, AdminExperience*, `__SaaSManagementMigrations` |
| `control` | `ControlPlaneDatabase` / `CatalogueDatabase` | Application, Tenant, Instance, Plugin*, PlatformPlan*, PluginModel/Field/Metadata, payments… |
| `smp_identity` | `EnsureSmpIdentity` | AspNet*, sessions, recovery, audit |
| `platform` | Ensure on SMP open | MigrationHistory, SchemaOwner, AppConfiguration, UserSetting |

---

## 7. SMP database creation evidence

1. Archived prior SMP → `SaaSManagementDB_PrePhase2`
2. Created empty `SaaSManagementDB` (files `SaaSManagementDB_Phase2.mdf/.ldf`)
3. `dotnet-ef database update` → `20261218192933_InitialEaosCore`
4. Host `--seed-phase2-baseline` constructed `OnboardingService` → `CatalogueDatabase.EnsureLoaded` + identity
5. No plugin business tables in SMP

---

## 8. Commerce application and subscription configuration

| Record type | Evidence |
|---|---|
| Application registration | `[control].[Application]` includes `commerce` / DruChi Commerce (also academy/studio/crm/resort from product roots — seed unchanged) |
| Subscription plans | `commerce-silver` (49), `commerce-gold` (99), `commerce-diamond` (149), `commerce-platinum` (unpriced) |
| Plugin entitlements on Silver | Mandatory composition: `product-catalogue`, `inventory`, `purchase`, `sales` |
| Plugin business tables on register | **None** (auto plugin DDL disabled) |

Phase F note: Catalogue seed still defines Academy and other apps. Operational Phase 2 work registered/used **Commerce only**. Slimming seed to Commerce-only was not done to avoid breaking Academy Host tests that share `CatalogueSeed`.

---

## 9. Test tenant and instance

| Field | Value |
|---|---|
| Tenant ID | `tenant-aac0d083` (string) |
| Organization | Phase2 Commerce Test |
| Admin email | phase2.commerce@example.com |
| Instance ID | `commerce-36f4848f` |
| Plan | `commerce-silver` |
| Database | `EAOS_commerce_tenantaac0d083_commerce36f4848f` |
| Status | `ready` |
| Instance plugins (composition) | inventory, product-catalogue, purchase, sales |
| Plugin schemas/tables | **None** |
| Migration history | Only `platform-identity` + `platform-user-settings` |

CLI: `dotnet run -- --seed-phase2-baseline` (Development).

**Phase H scope note:** Commerce Silver still **installs** mandatory inventory/purchase/sales on the instance (approved subscription composition). They create **no** business tables. Deactivating mandatory plugins is blocked by baseline protection. Full “activate only Product Catalogue” would require an owner-approved plan change.

---

## 10. Product Catalogue registration and activation

| Step | Result | Evidence |
|---|---|---|
| Discovery | PASS | `CatalogueModelStore.ListPlugins` → product-catalogue / commerce |
| Registration | PASS | `[control].[Plugin]` row; seed retained |
| Activation (lifecycle) | PASS (composition) | Instance includes product-catalogue; ModuleLifecycle Activate during provision |
| Business table on activate | PASS (none created) | `MigrationsFor` empty |

There is still **no** `src/EAOS.Plugins/ProductCatalogue` project. Registration remains catalogue-seed based (same pattern as other non-GST plugins). Creating a plugin assembly that needs Host changes to register models is a known gap (GAP-B); Category was introduced via control-plane `CatalogueModelStore` without restoring Host business definitions.

---

## 11. Category model and field metadata evidence

Created via `CatalogueModelStore.Save` (`--validate-phase2-category`):

| Table | Rows |
|---|---|
| `[control].[PluginModel]` | `product-catalogue.category` / Category / `service` / `operational` |
| `[control].[PluginField]` | `name` (text, required), `parentId` (text), `status` (text, required) |
| `[control].[PluginMetadata]` | Document length 2306 for product-catalogue |

Runtime resolve: Category entity present with list columns `name,parentId,status`. **No menus** contributed with the model save.

---

## 12. Entity permission evidence

| Check | Result |
|---|---|
| `category.manage` in Host `PermissionCatalogue` | **Absent** (removed in Phase B) |
| Model save creates permission rows | **No** |
| Approved plugin permission contribution wired for Product Catalogue | **Missing** |

**STOP:** Entity permissions are not established through `CatalogueModelStore` model creation. Do not re-hard-code Category permits in Host.

---

## 13. Category physical table evidence

| Check | Result |
|---|---|
| `EAOS_commerce_tenantaac0d083_commerce36f4848f.[p_productcatalogue].[Category]` | **Does not exist** |
| Model→DDL provisioner in Core | **Does not exist** |
| Host `CatalogueMaster` | **Removed** |
| Plugin migration | **Forbidden** for this exercise; not created |

**STOP:** `CatalogueModelStore.Save` persists control-plane metadata only (`Persistence = "service"`). There is no approved implemented path that provisions a physical table from model creation without either (a) Host hard-coded DDL or (b) plugin-owned migrations (GST pattern). Inventing a third mechanism would redesign Core and was refused.

---

## 14. Form, List, Navigation validation

| Concern | Result |
|---|---|
| List columns from metadata | Present after `RuntimeMetadataCatalogue.Bind` |
| Form fields from metadata | Present |
| Navigation menus | **Empty** for Category (save path does not create menus) |
| Authorization against Category | Cannot fully validate without entity permits |
| CRUD against physical table | Cannot validate — table missing |

Engines themselves were not modified; they consume metadata when present.

---

## 15. Phase I step matrix

| Step | Expected | Actual |
|---|---|---|
| Plugin discovery | Discovered | PASS — catalogue API |
| Plugin registration | Without business tables | PASS |
| Plugin activation | Existing lifecycle | PASS — composition activate; no DDL |
| Model creation | Through runtime | PASS — `CatalogueModelStore.Save` |
| Field creation | Through runtime | PASS |
| Metadata persistence | Correct | PASS — PluginModel/Field/Metadata |
| Permission creation | Through model lifecycle | **STOP** |
| Table provisioning | Through approved mechanism | **STOP** |
| Form View | From metadata | PARTIAL — fields resolve |
| List View | From metadata | PARTIAL — columns resolve |
| Navigation | From menu metadata | FAIL — no menus |
| Authorization | Permission engine | NOT VERIFIED (no permits) |
| Tenant isolation | Category data isolated | NOT VERIFIED (no table/data) |

---

## 16. Tests and results

| Suite | Result |
|---|---|
| `PluginHostBoundaryTests` (4) | Passed — no CatalogueStore/InventoryStore; no CatalogueMaster/InventoryLedger; no product/inventory permits; metadata omits catalogue/inventory entities; seed rows retained |
| Filtered Host tests including `CatalogueModelStoreTests`, `TenantProvisioningTests` | Passed (11 total in combined filter run) |

Compliance intent covered:

1. No Catalogue/Inventory stores in Host  
2. No hard-coded catalogue/inventory business metadata seed  
3. No CatalogueMaster/InventoryLedger DDL  
4. No automatic plugin migrations on provision  
5. Provision does not create plugin business tables  

---

## 17. Unresolved gaps and stop conditions

| ID | Stop condition | Exact boundary | Source |
|---|---|---|---|
| STOP-1 | Approved runtime cannot provision a model's physical table | Model lifecycle ↔ tenant DDL | `CatalogueModelStore.Save` writes control plane only; no Core `ProvisionTable`; Host `CatalogueMaster` removed; plugin migrations disallowed |
| STOP-2 | Entity permissions not established through model lifecycle | Model lifecycle ↔ authorization | Permissions were Host `PermissionCatalogue`; removed; no plugin contribution wire-up for Product Catalogue |
| STOP-3 | No Product Catalogue plugin project | Plugin ownership | Only GST under `src/EAOS.Plugins`; catalogue registration still via Host `CatalogueSeed` |
| STOP-4 | Navigation menus not created by model save | Metadata menus | `CatalogueModelStore` creates entity/fields; menus require separate contribution |
| STOP-5 | “Activate only Product Catalogue” vs Silver mandatory baseline | Subscription composition | Silver installs inventory/purchase/sales; cannot deactivate mandatory without plan redesign |

**Owner decisions required before continuing:**

1. Approve and implement a **model→physical table** Core capability, **or** allow plugin-owned migrations for Product Catalogue (GST pattern), **or** explicitly authorize a temporary Host DDL exception (conflicts with this brief).  
2. Approve plugin-contributed **permission** registration for Product Catalogue (not Host hard-coding).  
3. Approve whether Category menus are authored via model API extension or plugin metadata package.  
4. Approve a Commerce plan that includes only Product Catalogue if strict single-plugin activation is required.

---

## 18. Protected Core architecture confirmation

The following were **not** modified as public contracts / engines:

- Form View Engine, List View Engine, Navigation/Menu Engine  
- Entity Workspace  
- Lookup architecture / canonical DruChi Lookup  
- Shared DruChi Elements and UI components  
- Universal Admin Shell  
- Shared frontend architecture  
- Plugin runtime / lifecycle contracts (`ModuleLifecycle`, `PluginManifest`)  
- Model/field creation **API surface** (`CatalogueModelStore`) — used, not redesigned  
- Identity and authorization **evaluator** framework  
- Approved provisioning orchestration (only plugin DDL auto-apply emptied)

Changes were limited to removing Host-owned plugin business definitions, disabling automatic plugin DDL application, squashing EF Core `saas` migrations into `InitialEaosCore`, and development seed/validation CLI helpers.

---

## Appendix — Commands used

```text
# Fresh SMP EF apply
dotnet-ef database update --project src/server/EAOS.Infrastructure --startup-project src/server/EAOS.Infrastructure --context SaaSManagementDbContext

# Commerce tenant (Development)
dotnet run --project src/server/EAOS.Host -- --seed-phase2-baseline

# Category metadata validation
dotnet run --project src/server/EAOS.Host -- --validate-phase2-category
```

---

## Appendix — Phase C cleanup summary

Dropped `p_*` schemas from 8 EAOS/EAOSITLV tenant databases; cleared plugin rows from `[platform].[MigrationHistory]` and `[platform].[SchemaOwner]`; left `platform` + `identity` intact; did not `DROP DATABASE`; left unrelated DBs intact.
