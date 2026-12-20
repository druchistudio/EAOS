# EAOS Plugin Development Phase 3 — Product Catalogue Plugin Validation Report

**Status:** Acceptance criteria met on working tree (uncommitted)  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**Baseline HEAD (start of Phase 2/3 work):** `b0272175bb145a6b0335c51060d0ce84570f8fae`  
**Date:** 19 December 2026  
**Rule:** No commit, push, merge, or deploy.

Continues from Phase 2 Core reset. Proves Commerce-only development seeding, configuration-driven mandatory plugins via Application Plugin Setup (`control.PluginApplication.Requirement` published from Studio composition), and an independent Product Catalogue plugin that owns Category metadata, permissions, navigation, migration, and CRUD through a generic contribution registry — without Product Catalogue business definitions in Host PlatformFoundation.

---

## 1. Git branch and baseline

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` |
| Upstream | `origin/feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` |
| Phase 2 work | Preserved (not reset/stashed/discarded) |
| Reference branch | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE1` (unused) |

---

## 2. Working-tree changes (before → after Phase 3)

**Before Phase 3:** Phase 2 uncommitted cleanup (~41 paths).  
**After Phase 3:** ~75 paths including Product Catalogue project, contribution contracts, Commerce-only seed, Plugin Setup tests, and this report.

---

## 3. Removed application seed records

| Removed from development seed | Still on disk as source projects |
|---|---|
| DruChi Academy (CatalogueSeed apps/plans/plugins/features) | Academy client/source retained |
| DruChi Studio (CatalogueSeed application) | Studio authoring retained |
| CRM / Resort as customer apps | ProductDomains routing keys retained as `registered` |

`ControlPlaneDatabase.EnsureSchema` keeps commerce `active` + customer onboarding; academy/studio/resort/crm are routing keys with onboarding off.

---

## 4. New Commerce-only development baseline

- `CatalogueSeed.Applications` = Commerce only  
- Commerce plans only (silver/gold/diamond/platinum)  
- Commerce plugins only; all seeded `Mandatory = false`  
- `CustomerApplications` returns only commerce  
- Tests: `CommerceOnlyBaselineTests`

Live SMP was cleaned of leftover academy plugin/metadata rows so bind succeeds against the Commerce-only catalogue.

---

## 5. Mandatory plugin configuration implementation

**Authoritative store:** `[control].[PluginApplication].Requirement` (`Mandatory` \| `Optional`).

Not a new parallel “Plugin Setup” table. Extends the existing application↔plugin link.

| Write path | Method |
|---|---|
| Studio composition | `PlatformAuthoringService.SaveComposition` → `CatalogueDatabase.PublishPluginRequirements` → `ReloadBound` |
| Tests / CLI | `CatalogueDatabase.SetPluginRequirement` |

Seed inserts every PluginApplication as `Optional`. No implicit mandatory plugins (including Product Catalogue).

---

## 6. Subscription composition resolution

```
Application Plugin Setup (PluginApplication.Requirement)
  → PlatformCatalogue.Mandatory(applicationCode)
  → OnboardingService.Resolve (MandatoryBaseline roots)
  → ModuleDependencyResolver
  → instance.PluginIds / provision
```

- `PlatformCatalogue.Mandatory` reads Requirement, not `Plugin.Mandatory`.  
- Plan membership (`PlatformPlanPlugin`) is rebuilt from `IncludedFromLevel` only (`LevelIncludes`), not from the old Mandatory flag.  
- Silver with only product-catalogue Mandatory installs **only** product-catalogue.  
- Gold/Diamond still include credit-collections / jobwork via IncludedFromLevel.  
- `CommerceModuleBaseline.Modules` emptied (no hard-coded four-plugin Commerce array).

---

## 7. Product Catalogue plugin project structure

`src/EAOS.Plugins/ProductCatalogue/`

| Area | Path |
|---|---|
| Project | `EAOS.Plugins.ProductCatalogue.csproj` |
| Plugin | `Plugin/ProductCataloguePlugin.cs` |
| Domain | `Domain/Category.cs` |
| Metadata | `Metadata/ProductCatalogueMetadata.cs` |
| Migration | `Persistence/ProductCatalogueCategoryMigration.cs` |
| Migration source | `Migrations/ProductCatalogueMigrationSource.cs` |
| Store | `Persistence/CategoryStore.cs` |
| Handler | `Handlers/CategoryEntityHandler.cs` |
| Permissions | `Permissions/ProductCataloguePermissions.cs` |
| Runtime contribution | `Contributions/ProductCatalogueRuntimeContributionSource.cs` |

Generic contracts: `src/server/EAOS.PluginPlatform/Contributions/`  
(`IPluginTenantMigrationSource`, `IPluginRuntimeContributionSource`, `IPluginPermissionContribution`, `IPluginEntityHandler`, `PluginContributionRegistry`)

---

## 8. Plugin discovery and registration evidence

- Catalogue row `product-catalogue` remains in seed (generic catalogue registration, not Category business fields).  
- `ProductCataloguePlugin.RegisterContributions()` — explicit registration (GST-style; no assembly scan).  
- Called from `Program.cs` before `OnboardingService`, and from catalogue load paths so seed sees contributions.  
- No `if (plugin.Id == "product-catalogue")` in `MigrationsFor`.

---

## 9. Category model and metadata evidence

Fields: `name`, `parentId`, `status` only.

Live validation output:

```
Metadata entity product-catalogue.category route categories menus catalogue,catalogue-categories
```

Persisted via registry → `PluginMetadata` / model/field rows through catalogue seed/ensure path. Not defined in `RuntimePluginMetadata.Create()`.

---

## 10. Category migration and database evidence

| Item | Value |
|---|---|
| Migration id | `20261219010000_ProductCatalogueCategory` |
| Schema | `p_productcatalogue` |
| Table | `Category` only (no Product/Brand/Unit/…) |
| Tenant DB (validation) | `EAOS_commerce_tenantb727f3b1_commerce0865062d` |
| History | Succeeded, plugin `product-catalogue` |
| Runner | `MigrationsFor` → `PluginContributionRegistry` → `TenantSqlDatabase.Apply` |

Re-apply is idempotent (`IF OBJECT_ID IS NULL`). SMP has no Category table.

---

## 11. Permission contribution evidence

Contributed (not Host hard-coded list body):

- `category.read`, `category.create`, `category.update`, `category.delete`

`PermissionCatalogue.Ids` unions platform permits with `PluginContributionRegistry` permissions after `RegisterContributions()`.

---

## 12. Navigation contribution evidence

Plugin metadata menus: `catalogue`, `catalogue-categories` targeting `product-catalogue.category`.  
Existing Navigation/Menu Engine consumes `RuntimeContribution.Menus` — engine not modified.

---

## 13. Category Form and List evidence

Runtime metadata resolve shows entity `product-catalogue.category` with route `categories`.  
Form/List engines unchanged; they render contributed fields. Isolated provision tests round-trip through `RuntimeSave` / list path via `IPluginEntityHandler`.

---

## 14. Category CRUD and tenant-isolation evidence

Validation (`--validate-phase3-catalogue`):

```
Category cat-4c5ed031dcbf saved and updated in SQL. version=2
=== Phase 3 Product Catalogue validation passed ===
```

SQL row in `[p_productcatalogue].[Category]`: Name=Beverages, Status=archived, Version=2.  
Tenant DB naming continues `{Prefix}_{app}_{tenant}_{instance}`; other tenants do not share that catalog. Isolation follows existing instance database boundary (no cross-tenant Category table).

---

## 15. Host boundary compliance evidence

| Check | Result |
|---|---|
| No CatalogueStore / InventoryStore | Deleted (Phase 2) |
| No Category DDL in `TenantMigrationScripts` | Asserted by `PluginHostBoundaryTests` |
| No Host `RuntimePluginMetadata.Catalogue()` | Removed |
| No Host Category permission hard-codes as business ownership | Contributed via registry |
| No hard-coded Commerce mandatory four-plugin array | `CommerceModuleBaseline` empty; seed Mandatory=false |
| No Academy/Studio in CustomerApplications seed | `CommerceOnlyBaselineTests` |
| Migrations generic | Registry by plugin id |
| Protected Form/List/Nav engines | Not redesigned |

Host still has: project reference + `RegisterContributions()` call (explicit registration wiring, same class as GST Host reference — not Category field/DDL ownership).

---

## 16. Protected Core file comparison

Not modified as public engine contracts: Form View, List View, Navigation, Entity Workspace, Lookup, shared UI, Admin Shell, identity/authz evaluator contracts, ModuleLifecycle contracts.

Generic additions: PluginPlatform contribution interfaces/registry; Host maps contributions and delegates entity handlers — infrastructure, not Product Catalogue business tables in PlatformFoundation.

---

## 17. Tests and results

| Command / suite | Result |
|---|---|
| `dotnet test …ProductCatalogue.Tests` | Passed 3/3 |
| Host filter `ProductCatalogue\|ApplicationPluginSetup\|CommerceOnly\|PluginHostBoundary` | Passed 11/11 |
| `dotnet run … --validate-phase3-catalogue` (Development) | Passed (after SMP academy cleanup + plan membership rebuild) |

---

## 18. Remaining gaps and notes

1. **Live SMP hygiene:** Existing databases seeded before Phase 3 needed manual cleanup of academy metadata and stale `PlatformPlanPlugin` rows that still listed inventory/purchase/sales from the old Mandatory-implied inclusion. Fresh empty catalogues seed correctly via `LevelIncludes` (IncludedFromLevel only).  
2. **Explicit RegisterContributions:** Not assembly discovery (not approved). Same registration style as GST. A config-driven plugin list without naming Product Catalogue in Host would be a future generic improvement, not required for acceptance.  
3. **Purchase/Sales Host foundation metadata** still exists in `RuntimePluginMetadata` for remaining commerce plugins — out of Phase 3 Category scope.  
4. Nothing committed.

---

## Acceptance criteria checklist

| # | Criterion | Status |
|---|---|---|
| 1 | Development SMP baseline registers DruChi Commerce only (customer) | PASS |
| 2 | Application Plugin Setup is mandatory SoT | PASS (`PluginApplication.Requirement`) |
| 3 | Plans inherit mandatory set dynamically | PASS |
| 4 | No plugin implicitly mandatory | PASS |
| 5 | Independent Product Catalogue project | PASS |
| 6 | Category via plugin lifecycle/contributions | PASS |
| 7 | Category table via plugin-owned migration | PASS |
| 8 | Permissions + navigation via generic contributions | PASS |
| 9 | Engines consume without redesign | PASS |
| 10 | Category CRUD for test tenant | PASS |
| 11 | Host has no PC business implementation | PASS (registry wiring only) |
| 12 | Protected Core intact | PASS |
