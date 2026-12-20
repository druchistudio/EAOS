# EAOS Plugin Development Phase 3.1 — Host Ownership and Development Database Baseline Report

**Status:** Architectural correction completed on the working tree (uncommitted)  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae`  
**Date:** 19 December 2026  
**Rule:** No commit, push, merge, or deploy.

Phase 3.1 removes residual plugin business ownership from generic EAOS Host infrastructure and removes obsolete development database cleanup, archive, and verification workflows from source. Host now registers plugins, consumes their contributions, resolves dependencies, and executes contributed tenant migrations. Plugin identity, features, permissions, navigation, and migration identifiers live in the owning plugin projects.

---

## 1. Git branch and baseline

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` |
| HEAD | `b0272175bb145a6b0335c51060d0ce84570f8fae` |
| Working tree at Phase 3.1 start | Dirty. Phase 2 and Phase 3 uncommitted work was already present and was preserved. |
| Working tree at Phase 3.1 end | Dirty. Phase 2, Phase 3, and Phase 3.1 changes remain uncommitted. |

Phase 3.1 did not reset, stash, discard, commit, push, merge, or deploy.

---

## 2. Initial and final working-tree status

**Initial (Phase 3.1 start):** dirty working tree on HEAD `b0272175…`, continuing from the Phase 3 Product Catalogue plugin validation tree.

**Final (after Phase 3.1):** dirty working tree. Tracked modifications and deletions versus HEAD, plus untracked plugin projects, contribution contracts, tests, and assessment reports. `git diff --stat HEAD` after implementation reported 63 tracked files changed (`1251 insertions`, `8024 deletions`) before this report file was added.

### Files removed

| Path | Reason |
|---|---|
| `src/server/EAOS.Host/PlatformFoundation/DevelopmentDatabaseCleanup.cs` | Obsolete development database cleanup/allow-list workflow |
| `src/server/EAOS.Host/PlatformFoundation/RuntimePluginMetadata.cs` | Host-owned plugin runtime metadata catalogue |
| Host `DropAuthorizedDevelopmentDatabase` on `TenantSqlDatabase` | Obsolete authorized development database deletion |
| Inherited Phase 2/3 Host stores (`CatalogueStore.cs`, `InventoryStore.cs`, Commerce session/endpoint files) | Already removed in earlier uncommitted phases; still absent |

### Files added (Phase 3.1 ownership)

| Path | Role |
|---|---|
| `src/server/EAOS.PluginPlatform/Contributions/` | Generic catalogue, runtime, permission, migration, handler, and tenant-schema contracts plus `PluginContributionRegistry` |
| `src/server/EAOS.Host/PlatformFoundation/HostPluginRegistration.cs` | Explicit first-party contribution registration |
| `src/server/EAOS.Host/PlatformFoundation/PluginRuntimeContributionMapper.cs` | Generic mapping from plugin runtime contributions to stored runtime documents |
| `src/EAOS.Plugins/Inventory/` | Inventory catalogue identity, features, dependencies, ownership migration |
| `src/EAOS.Plugins/Purchase/` | Purchase catalogue, metadata, permissions, ownership migration |
| `src/EAOS.Plugins/Sales/` | Sales catalogue, features, metadata, permissions, ownership migration |
| `src/EAOS.Plugins/CreditCollections/` | Credit & Collections catalogue, dependencies, ownership migration |
| `src/EAOS.Plugins/Jobwork/` | Jobwork catalogue, dependencies, ownership migration |
| `src/EAOS.Plugins/OnlineOrdering/` | Online Ordering catalogue, dependencies, ownership migration |
| `src/EAOS.Plugins/Accounts/` | Accounts catalogue, metadata, permissions, ownership migration |
| `src/EAOS.Plugins/WarehouseManagement/` | Warehouse Management catalogue, metadata, permissions, ownership migration |
| `src/EAOS.Plugins/ProductCatalogue/Contributions/ProductCatalogueCatalogueContribution.cs` | Product Catalogue identity, features labels, migration id, record kinds |
| `src/EAOS.Plugins/GST/Contributions/` and `GST/Permissions/`, `GST/Metadata/GstRuntimeMetadata.cs` | GST catalogue, runtime, permissions, migrations |
| `tests/server/EAOS.Host.Tests/Phase31HostOwnershipTests.cs` | Host ownership, contribution, mandatory-source, and development-startup source proofs |

### Files modified (Host ownership and tests)

Host catalogue, authorization, onboarding, runtime, tenant SQL, Program startup, Host project references, GST plugin registration, Host tests covering catalogue source, provisioning, migrations, identity, and plugin boundaries. Assessment `README.md` now lists this report.

---

## 3. Plugin-specific Host definitions found and final ownership

| Former Host definition | Classification | Final ownership |
|---|---|---|
| `CatalogueSeed.PluginSeed[] Plugins` for Product Catalogue, Inventory, Purchase, Sales, Credit & Collections, Jobwork, Online Ordering, Accounts, Warehouse Management, GST | Hard-coded Host catalogue | Each plugin `*CatalogueContribution` |
| `CatalogueSeed.FeatureSeed[] Features` | Hard-coded Host feature catalogue | Plugin catalogue `Features` arrays |
| `CatalogueSeed.MigrationId(string id)` plugin-ID switch | Host-owned migration identifiers | Plugin `MigrationId` / contributed `IPluginTenantMigrationSource` scripts |
| `RuntimePluginMetadata` compiled documents | Host-owned entity/navigation metadata | Plugin runtime contribution sources, persisted to `[control].[PluginMetadata]` |
| Commerce plugin permits in `AuthorizationModel` | Host-owned plugin permissions | Plugin `IPluginPermissionContribution` sources |
| Host `TenantMigrationScripts` plugin business DDL | Host-owned plugin schema | Plugin migration sources using `PluginTenantSchema` or plugin-owned SQL |
| GST special-case catalogue/runtime insert | Host plugin-ID branch | GST contribution registration |
| `DevelopmentDatabaseCleanup` allow-list | Obsolete development DB workflow | Removed |

`CatalogueSeed` now contains only Commerce applications and Commerce plans.

---

## 4. Before / after ownership mapping

### Plugin metadata

| Concern | Before | After |
|---|---|---|
| Plugin id, name, description, price, included-from level, dependencies, entitlement, version, publisher | Host `CatalogueSeed.Plugins` | Plugin `IPluginCatalogueContribution.Descriptor` |
| Runtime entities, fields, menus | Host `RuntimePluginMetadata` | Plugin `IPluginRuntimeContributionSource` |
| Persistence | Host seed insert | `CatalogueDatabase` consumes contributions and stores rows in `[control].*` |

### Features

| Concern | Before | After |
|---|---|---|
| Feature id, name, plugin, minimum level, scope | Host `CatalogueSeed.Features` | Plugin descriptor `Features` |
| Catalogue load | Host compiled list | Database rows inserted from contributions; missing contributed features are inserted, existing operator rows are kept |

### Migrations

| Concern | Before | After |
|---|---|---|
| Migration id | Host `MigrationId(string id)` switch | Plugin catalogue `MigrationId` plus `IPluginTenantMigrationSource.Scripts` |
| Script body | Host plugin-specific DDL or generic ownership helper chosen by Host | Plugin source returns `Func<string,string>` schema script |
| Execution | Host plugin-ID branch; only Product Catalogue was registered | `OnboardingService.MigrationsFor` loops `instance.PluginIds` in dependency-resolved installation order and calls `PluginContributionRegistry.MigrationsFor(pluginId)` |
| History | Generic `platform.MigrationHistory` | Unchanged generic history |

Contributed ownership / plugin migration identifiers:

| Plugin | Migration identifiers |
|---|---|
| Product Catalogue | `20261219010000_ProductCatalogueCategory` |
| Inventory | `20261207120100_InventoryOwnership` |
| Purchase | `20261207120200_PurchaseOwnership` |
| Sales | `20261207120300_SalesOwnership` |
| Credit & Collections | `20261207120400_CreditCollectionsOwnership` |
| Jobwork | `20261207120500_JobworkOwnership` |
| Online Ordering | `20261207120600_OnlineOrderingOwnership` |
| Accounts | `20261207120700_AccountsOwnership` |
| Warehouse Management | `20261209120000_WarehouseManagementOwnership` |
| GST | `20261214145800_GstPluginFoundation`, `20261214145801_GstRecordOwnership`, GST registration capability migration |

---

## 5. Database creation workflow audit and obsolete removals

### Target development baseline

- SMP database name: `SaaSManagementDB` (`src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`).
- Development seed `DevelopmentTenantSeed` reuses the configured SMP catalogue and an already provisioned Commerce Silver instance when present.
- Production provisioning still creates one database per application instance. No global one-database limit was added.

### Removed obsolete workflows

- `DevelopmentDatabaseCleanup.cs` and all Host references.
- Authorized development database allow-list and `DropAuthorizedDevelopmentDatabase`.
- Source references that created or named `SaaSManagementDB_LiveVerify`, `SaaSManagementDB_Phase2CoreVerify`, and `SaaSManagementDB_PrePhase2` from Host startup/cleanup code.

### Workflows kept

- Normal tenant database provisioning and isolation (`TenantSqlDatabase.CreateIfMissing` for the application-instance database).
- Isolated Host test catalogs named `EAOSIT*` created by `ControlPlaneTestIsolation` / dedicated catalogue helpers. These are test infrastructure, not development SMP copies.
- Control-plane JSON reset helper `ResetDevelopmentStore` remains as a confirmed development control-store reset that writes a JSON backup file. It does not create verification SMP databases.

### Startup behaviour

Normal Host startup loads the configured SMP catalogue, registers plugin contributions, and does not create verification, archive, backup, or duplicate SMP databases. `Program.cs` contains no `CREATE DATABASE` and no verification database names.

---

## 6. Remaining Host plugin references with justification

Search of `src/server/EAOS.Host` after implementation.

| Reference | Location | Justification |
|---|---|---|
| Explicit plugin type registration | `HostPluginRegistration.cs`, `EAOS.Host.csproj` | Allowed explicit registration. Host wires contribution sources and does not copy plugin business definitions. |
| `"purchase"` / `"sales"` dashboard aggregates | `OnboardingService.Runtime.cs` `RuntimeDashboard` | Public Commerce dashboard contract still exposes `PurchaseCount` / `SalesCount`. Host still names those two plugin ids when summing records. |
| `warehouseId` on metadata documents | `OnboardingService.Runtime.cs` `SaveMetadata` / `ToMetadata` | Generic metadata persistence currently stores a location lookup field named `warehouseId` as `ReferenceId`. |
| Development fixture permissions `purchase.read`, `purchase.order.create`, `class.read` | `OnboardingService.Identity.cs` `BootstrapDevelopmentFixtures` | Development identity fixtures for manual/API testing. Commerce fixtures assign Purchase permissions; Academy fixture assigns `class.read`. |
| `academic-structure` permits `class.read/create/update` and `ReadFor` mapping | `AuthorizationModel.cs` | Stop condition: no Academy plugin project owns these permissions. Academy source and routing roots were preserved. |
| Plan benefit copy mentioning credit/jobwork | `CatalogueSeed.cs` | Application plan marketing text, not plugin identity or mandatory configuration. |
| Named Product Catalogue checks | `DevelopmentPhase2CategoryValidation.cs`, `DevelopmentPhase3CatalogueValidation.cs` | Development CLI validators for the Product Catalogue plugin. They read contribution registries and Plugin Setup; they are not Host catalogue ownership. |
| Plugin schema names `p_productcatalogue`, `p_inventory`, `p_purchase`, `p_sales`, `p_gst` | `DevelopmentPhase2BaselineSeed.cs` | Phase 2 CLI assertion that an empty Commerce provision creates no plugin tables. |
| `CREATE DATABASE` | `TenantSqlDatabase.CreateIfMissing`, `CatalogueDatabase` dedicated/isolated catalogue helpers | Legitimate tenant provisioning and isolated test catalogue creation. Names come from callers, not verification suffixes. |
| Platform migration ids (`platform-identity`, user settings, control plane) | Identity / user setting / control-plane code | Generic platform migrations, not plugin business migrations. |

No remaining Host `PluginSeed[] Plugins`, `FeatureSeed[] Features`, `MigrationId(string id)` switch, `RuntimePluginMetadata`, or plugin-ID migration switch was found.

---

## 7. Tests and verification

### Commands and results

```
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --nologo --verbosity minimal
Passed!  - Failed:     0, Passed:   138, Skipped:     0, Total:   138, Duration: 2 m 36 s - EAOS.Host.Tests.dll (net10.0)
```

```
dotnet test tests/server/EAOS.Plugins.ProductCatalogue.Tests/EAOS.Plugins.ProductCatalogue.Tests.csproj --nologo --verbosity minimal
Passed!  - Failed:     0, Passed:     3, Skipped:     0, Total:     3

dotnet test tests/server/EAOS.Plugins.GST.Tests/EAOS.Plugins.GST.Tests.csproj --nologo --verbosity minimal
Passed!  - Failed:     0, Passed:    29, Skipped:     0, Total:    29

dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo --verbosity minimal
Passed!  - Failed:     0, Passed:     9, Skipped:     0, Total:     9

dotnet test tests/server/EAOS.ModulePlatform.Tests/EAOS.ModulePlatform.Tests.csproj --nologo --verbosity minimal
Passed!  - Failed:     0, Passed:    40, Skipped:     0, Total:    40

dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo --verbosity minimal
Passed!  - Failed:     0, Passed:   286, Skipped:     0, Total:   286
```

### Proof mapping

| Required proof | Evidence |
|---|---|
| 1. Host contains no hard-coded individual plugin feature catalogue | `Phase31HostOwnershipTests.Host_source_contains_no_plugin_catalogue_feature_or_migration_switch`; `CatalogueSeed` has applications and plans only |
| 2. Host contains no plugin-ID-to-migration switch | Same source scan; `OnboardingService.MigrationsFor` uses `PluginContributionRegistry.MigrationsFor` |
| 3. Host does not define individual plugin business metadata | `RuntimePluginMetadata` type absent; runtime documents come from plugin contributions |
| 4. Product Catalogue contributes metadata, features, permissions, navigation, migrations | `Phase31HostOwnershipTests.Product_catalogue_contributes_metadata_features_permissions_navigation_and_migrations` |
| 5. Generic contribution infrastructure consumes plugin contributions | Registry lists the ten Commerce plugins; catalogue seed/ensure reads `CatalogueContributions()` |
| 6. Migration execution remains generic and dependency ordered | Provision stores `InstallationOrder`; migrations run from contributed scripts; Host tests expect contributed ownership migrations and still assert no StockLot/Location/Product business tables |
| 7. Application Plugin Setup remains authoritative for mandatory configuration | `ApplicationPluginSetupTests`; seed inserts `Optional`; `PlatformCatalogue.Mandatory` reads `PluginApplication.Requirement` |
| 8. Subscription resolution introduces no implicit mandatory plugins | Empty selection installs no plugins when all requirements are Optional |
| 9. Normal Host startup creates no verification or archive databases | Source scan of `Program.cs` and Host for LiveVerify / Phase2CoreVerify / PrePhase2 |
| 10. Development startup reuses configured SMP and active development instance | `DevelopmentTenantSeed` prints `already provisioned` and returns; development settings name `SaaSManagementDB` |
| 11. Protected UI engines and plugin lifecycle contracts continue to pass | Host.Tests 138, ModulePlatform.Tests 40, Contracts.Tests 286 |
| 12. Tenant isolation remains intact | `TenantProvisioningTests` independent instance databases; `ControlPlaneIsolationTests` |

Catalogue ensure now inserts missing registered plugins and writes plan membership only when the plugin row is first created. Runtime contribution ensure keeps stored documents that already cover the contribution, so database-owned notes and plan composition edits survive reload.

---

## 8. Full repository search results for plugin-specific leakage

Searches executed after implementation:

- Host `PluginSeed[] Plugins`, `FeatureSeed[] Features`, `MigrationId(string id)`, `switch (pluginId)`, `RuntimePluginMetadata`, `DevelopmentDatabaseCleanup`: no Host source matches.
- Host plugin ids `"product-catalogue"|"inventory"|"purchase"|"sales"|"gst"|"accounts"|"warehouse-management"|"academic-structure"`: remaining matches listed in section 6.
- Host permission/entity tokens `category.*`, `purchase.*`, `sales.*`, `gst.*`, `warehouse.*`, `inventory.*`, `class.*`: remaining matches are validators, development fixtures, dashboard DTO fields, and the Academy stop-condition permits.
- Host schema names `p_productcatalogue|p_inventory|p_purchase|p_sales|p_gst`: remaining matches are Phase 2/3 development CLI validators.
- `SaaSManagementDB_LiveVerify|SaaSManagementDB_Phase2CoreVerify|SaaSManagementDB_PrePhase2|DropAuthorizedDevelopmentDatabase`: no Host source matches. Historical mentions remain in older assessment/admin-experience documents.
- `EAOS.PluginPlatform` plugin business ids: no matches. Contracts are generic.
- Plugin projects under `src/EAOS.Plugins/` own the moved catalogue, feature, permission, navigation, and migration definitions.

---

## 9. Unresolved issues and stop conditions

1. **Academy permission owner is missing.** `academic-structure` `class.*` permits and `PermissionCatalogue.ReadFor("academic-structure")` remain in Host because no Academy plugin project owns them. Academy source and routing roots were preserved. This is a reported stop condition, not a silent Host relocation of Commerce plugin definitions.
2. **Commerce dashboard still names Purchase and Sales plugin ids.** The public dashboard contract still exposes Purchase/Sales counts and amounts. Generic plugin contribution currently has no dashboard-aggregate contract.
3. **Metadata document persistence still maps `warehouseId`.** Warehouse location lookup uses that field name in generic metadata save/present paths.
4. **Phase 2 baseline CLI still asserts an empty plugin-table set.** If a live development SMP still has Product Catalogue configured Mandatory from earlier Phase 3 validation, `--seed-phase2-baseline` would observe plugin tables. This task did not run that CLI and did not modify live databases.
5. **Existing SQL Server databases were left for the owner.** Verification/archive/duplicate databases, if still present on the server from earlier phases, were not deleted, renamed, restored, or backed up.

No other stop condition blocked the Host ownership cleanup. Inventory, Purchase, Sales, Credit & Collections, Jobwork, Online Ordering, Accounts, and Warehouse Management received independent plugin projects so their existing definitions were preserved rather than discarded.

---

## 10. Explicit confirmations

- **No owner SQL Server database was deleted, renamed, restored, backed up, or modified as part of this task.** `SaaSManagementDB` and existing application-instance databases were not opened for cleanup. No database was set to `SINGLE_USER` by this implementation work.
- Host tests create and drop isolated `EAOSIT*` catalogs, including a dedicated test control catalogue, using existing test infrastructure. That isolation does not target `SaaSManagementDB`.
- **No commit, push, merge, or deployment was performed.**
