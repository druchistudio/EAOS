# EAOS Plugin Directory Cleanup Report

**Task:** EAOS-CORE-CLEANUP-PLUGIN-DIRECTORY-RESET  
**Status:** Cleanup completed on the working tree (uncommitted)  
**Date:** 19 December 2026  
**Rule:** No commit, push, merge, deploy, Git reset, or SQL Server database modification.

This cleanup leaves `src/EAOS.Plugins/` with only the GST plugin. GST source was not renamed, redesigned, or rewritten. No new plugin development was started.

---

## 1. Branch and HEAD

| Point | Branch | HEAD | Subject |
|---|---|---|---|
| Task start | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` | `b0272175bb145a6b0335c51060d0ce84570f8fae` | `EAOS-PLUGIN-DEVELOPMENT-PHASE1-END` |
| Task completion | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` | `b0272175bb145a6b0335c51060d0ce84570f8fae` | `EAOS-PLUGIN-DEVELOPMENT-PHASE1-END` |

HEAD did not move. The working tree remains dirty with this cleanup and earlier uncommitted Core work.

---

## 2. Original plugin directory inventory

Immediate children of `src/EAOS.Plugins/` before deletion:

| Directory | Project | Disposition |
|---|---|---|
| `GST/` | `EAOS.Plugins.GST` | Preserved |
| `Accounts/` | `EAOS.Plugins.Accounts` | Deleted |
| `CreditCollections/` | `EAOS.Plugins.CreditCollections` | Deleted |
| `Inventory/` | `EAOS.Plugins.Inventory` | Deleted |
| `Jobwork/` | `EAOS.Plugins.Jobwork` | Deleted |
| `OnlineOrdering/` | `EAOS.Plugins.OnlineOrdering` | Deleted |
| `ProductCatalogue/` | `EAOS.Plugins.ProductCatalogue` | Deleted |
| `Purchase/` | `EAOS.Plugins.Purchase` | Deleted |
| `Sales/` | `EAOS.Plugins.Sales` | Deleted |
| `WarehouseManagement/` | `EAOS.Plugins.WarehouseManagement` | Deleted |

GST was identified by `src/EAOS.Plugins/GST/EAOS.Plugins.GST.csproj`, namespace `EAOS.Plugins.GST`, and the existing GST domain, contribution, persistence, and service files.

No plugin test projects remained under `src/EAOS.Plugins/` or `tests/` at the start of this task. The earlier Core test cleanup had already removed those test projects.

### Pre-deletion references traced

| Area | Finding |
|---|---|
| `EAOS.Host` | `EAOS.Host.csproj` referenced all ten plugin projects. `HostPluginRegistration` called each plugin's `RegisterContributions()`. |
| `EAOS.sln` | All ten plugin projects were registered. Nine non-GST plugins were nested under an `EAOS.Plugins` solution folder. GST was nested under `src/server`. |
| Other production projects | No other `.csproj` referenced the deleted plugin projects. GST referenced only `EAOS.Contracts` and `EAOS.PluginPlatform`. |
| Plugin registration and discovery | Host registration was explicit. Catalogue seed loaded plugin definitions from `PluginContributionRegistry` after Host registration. |
| Catalogue and seed | `CatalogueSeed` stored application and plan rows. Plugin, feature, and migration definitions came from registered contributions. |
| Runtime metadata and contributions | `CatalogueDatabase` mapped registered runtime contributions. `OnboardingService.Runtime` still summed `purchase` and `sales` document plugins for the commerce dashboard. |
| Provisioning and migrations | `OnboardingService` applied `PluginContributionRegistry.MigrationsFor(pluginId)` for installed plugins. |
| Tests | Remaining generic tests used plugin identifiers as contract or snapshot samples. `ControlPlaneIsolationTests` selected the `accounts` plugin during provisioning. No remaining test project referenced a deleted plugin assembly. |
| Scripts and configuration | No remaining `.csproj`, `.sln`, or Host source file referenced a deleted plugin assembly after cleanup. |

---

## 3. Exact directories and files deleted

The nine plugin directories were deleted in full, including any `bin`/`obj` output that was present.

### `src/EAOS.Plugins/Accounts/`

- `EAOS.Plugins.Accounts.csproj`
- `Contributions/AccountsCatalogueContribution.cs`
- `Contributions/AccountsRuntimeContributionSource.cs`
- `Metadata/AccountsRuntimeMetadata.cs`
- `Migrations/AccountsMigrationSource.cs`
- `Permissions/AccountsPermissions.cs`
- `Plugin/AccountsPlugin.cs`

### `src/EAOS.Plugins/CreditCollections/`

- `EAOS.Plugins.CreditCollections.csproj`
- `Contributions/CreditCollectionsCatalogueContribution.cs`
- `Migrations/CreditCollectionsMigrationSource.cs`
- `Plugin/CreditCollectionsPlugin.cs`

### `src/EAOS.Plugins/Inventory/`

- `EAOS.Plugins.Inventory.csproj`
- `Contributions/InventoryCatalogueContribution.cs`
- `Migrations/InventoryMigrationSource.cs`
- `Plugin/InventoryPlugin.cs`

### `src/EAOS.Plugins/Jobwork/`

- `EAOS.Plugins.Jobwork.csproj`
- `Contributions/JobworkCatalogueContribution.cs`
- `Migrations/JobworkMigrationSource.cs`
- `Plugin/JobworkPlugin.cs`

### `src/EAOS.Plugins/OnlineOrdering/`

- `EAOS.Plugins.OnlineOrdering.csproj`
- `Contributions/OnlineOrderingCatalogueContribution.cs`
- `Migrations/OnlineOrderingMigrationSource.cs`
- `Plugin/OnlineOrderingPlugin.cs`

### `src/EAOS.Plugins/ProductCatalogue/`

- `EAOS.Plugins.ProductCatalogue.csproj`
- `Contributions/ProductCatalogueCatalogueContribution.cs`
- `Contributions/ProductCatalogueRuntimeContributionSource.cs`
- `Domain/Category.cs`
- `Handlers/CategoryEntityHandler.cs`
- `Metadata/ProductCatalogueMetadata.cs`
- `Migrations/ProductCatalogueMigrationSource.cs`
- `Permissions/ProductCataloguePermissions.cs`
- `Persistence/CategoryStore.cs`
- `Persistence/ProductCatalogueCategoryMigration.cs`
- `Plugin/ProductCataloguePlugin.cs`

### `src/EAOS.Plugins/Purchase/`

- `EAOS.Plugins.Purchase.csproj`
- `Contributions/PurchaseCatalogueContribution.cs`
- `Contributions/PurchaseRuntimeContributionSource.cs`
- `Metadata/PurchaseRuntimeMetadata.cs`
- `Migrations/PurchaseMigrationSource.cs`
- `Permissions/PurchasePermissions.cs`
- `Plugin/PurchasePlugin.cs`

### `src/EAOS.Plugins/Sales/`

- `EAOS.Plugins.Sales.csproj`
- `Contributions/SalesCatalogueContribution.cs`
- `Contributions/SalesRuntimeContributionSource.cs`
- `Metadata/SalesRuntimeMetadata.cs`
- `Migrations/SalesMigrationSource.cs`
- `Permissions/SalesPermissions.cs`
- `Plugin/SalesPlugin.cs`

### `src/EAOS.Plugins/WarehouseManagement/`

- `EAOS.Plugins.WarehouseManagement.csproj`
- `Contributions/WarehouseManagementCatalogueContribution.cs`
- `Contributions/WarehouseManagementRuntimeContributionSource.cs`
- `Metadata/WarehouseManagementRuntimeMetadata.cs`
- `Migrations/WarehouseManagementMigrationSource.cs`
- `Permissions/WarehouseManagementPermissions.cs`
- `Plugin/WarehouseManagementPlugin.cs`

No other plugin source remained in `src/EAOS.Plugins/`. No deleted plugin was retained under a renamed directory.

Final directory contents:

```text
src/EAOS.Plugins/
└── GST/
```

---

## 4. GST preservation

GST was not modified. SHA-256 hashes of every GST source and project file were identical before and after cleanup.

Preserved GST files:

- `EAOS.Plugins.GST.csproj`
- `Contracts/GstIntegrationContracts.cs`
- `Contributions/GstCatalogueContribution.cs`
- `Contributions/GstMigrationSource.cs`
- `Contributions/GstRuntimeContributionSource.cs`
- `Domain/Compliance/GstComplianceModels.cs`
- `Domain/Registrations/GstRegistrationModels.cs`
- `Domain/Shared/GstFoundation.cs`
- `Domain/Shared/GstVocabulary.cs`
- `Domain/TaxDetermination/GstDeterminationModels.cs`
- `Domain/TaxRules/GstTaxRuleModels.cs`
- `Metadata/GstMetadataCatalogue.cs`
- `Metadata/GstRuntimeMetadata.cs`
- `Permissions/GstPermissions.cs`
- `Persistence/GstRegistrationCapabilityMigration.cs`
- `Persistence/GstSchemaMigration.cs`
- `Plugin/GstPlugin.cs`
- `Services/GstComplianceServices.cs`
- `Services/GstTaxServices.cs`

GST project references remain `EAOS.Contracts` and `EAOS.PluginPlatform`. GST has no project reference to a deleted plugin.

Documented GST relationship, not changed: `GstAccountsPostingFacts` in `GstIntegrationContracts.cs` is a GST-owned tax-fact record described as offered to Accounts. It does not compile against the deleted Accounts project. GST also uses sales-return and purchase-return vocabulary in its own domain enums. Those names were left intact.

`dotnet build src/EAOS.Plugins/GST/EAOS.Plugins.GST.csproj --no-restore` succeeded.

---

## 5. Project references and registrations removed

| Location | Change |
|---|---|
| `src/server/EAOS.Host/EAOS.Host.csproj` | Working-tree file at task start referenced all ten plugin projects. Removed the nine non-GST references. GST reference retained. The committed HEAD file already referenced only GST, so the cleaned working-tree file now matches HEAD. |
| `src/server/EAOS.Host/PlatformFoundation/HostPluginRegistration.cs` | Removed usings and `RegisterContributions()` calls for the nine deleted plugins. GST registration retained. No replacement metadata was added. |
| `EAOS.sln` | Working-tree solution at task start registered all ten plugin projects. Removed the nine deleted plugin projects, their configuration mappings, nested-project rows, and the now-empty plugin solution folders. GST project registration retained. HEAD already contained GST and did not contain the other plugin projects. |

Generic catalogue, migration, permission, and runtime loaders were preserved. After Host registration, they now receive GST contributions only.

`CatalogueDatabase`, `PluginContributionRegistry`, `OnboardingService` plugin migration application, and `AuthorizationModel` permission contribution loading were not deleted.

---

## 6. Generic Core and PluginPlatform infrastructure preserved

The following remain intact:

- EAOS Core production functionality
- `EAOS.PluginPlatform` and generic contribution registry
- Plugin and module contracts
- `EAOS.ModulePlatform` dependency-resolution infrastructure
- Application Plugin Setup and catalogue tables
- Subscription and entitlement evaluation
- Tenant provisioning and SQL database lifecycle source
- Identity and authorization
- Application configuration and platform authoring
- Metadata and runtime infrastructure
- Shared frontend packages and engines
- Universal Admin Shell, Form View Engine, List View Engine, Navigation/Menu Engine, Entity Workspace, Canonical DruChi Lookup, and DruChi Elements

`dotnet build src/server/EAOS.PluginPlatform/EAOS.PluginPlatform.csproj --no-restore` succeeded.

No fake plugin, placeholder project, or fabricated Host plugin metadata was added.

---

## 7. Remaining references to deleted plugins

### Required generic infrastructure

| Location | Match | Why retained |
|---|---|---|
| `tests/contracts/EAOS.Contracts.Tests/*` | `product-catalogue`, `inventory`, `purchase`, `sales` | Generic contract fixtures. They do not load deleted plugin assemblies. |
| `src/shared/authorization/authorization-vectors.json` | `product-catalogue`, `inventory`, `sales.item-discount` | Shared authorization conformance vectors used by the generic evaluator test. |
| `tests/server/EAOS.Host.Tests/AuthorizationTests.cs` | `product-catalogue`, `sales.item-discount` | Signed-snapshot sample payload. |
| `tests/server/EAOS.Host.Tests/IdentityIntegrationTests.cs` | `product-catalogue` | User-snapshot sample payload. |
| `EAOS.PluginPlatform` contribution interfaces | Generic plugin contribution extension points | Required Core infrastructure. |

### Historical documentation

Earlier assessment reports, governance reports, and plugin-development reports still name the deleted plugins, projects, and validation workflows. Those documents were left unchanged as history.

### Unresolved production dependency

| Location | Match | Classification |
|---|---|---|
| `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Runtime.cs` | `SumDocuments(..., "purchase")` and `SumDocuments(..., "sales")` | Host runtime dashboard still names deleted Purchase and Sales plugins. This is leftover Host plugin-business logic. It was not rewritten, because this task forbids introducing replacement Host plugin definitions and forbids architectural decisions on behalf of the owner. |
| `src/server/EAOS.Host/PlatformFoundation/CatalogueSeed.cs` | Plan text mentioning jobwork and credit and collections | Commerce plan seed copy. Plugin membership now comes from registered contributions. The plan rows themselves are Core catalogue seed, not deleted project references. |
| `tests/server/EAOS.Host.Tests/ControlPlaneIsolationTests.cs` | Provisioning selects `accounts` | Remaining generic isolation test still selects a deleted plugin. The test was not rewritten in this cleanup. |
| Frontend Studio, shell, onboarding, and commerce dashboard sources | Sample plugin identifiers and Commerce UI | Shared UI and application runtime. Not deleted plugin projects. |
| Live `SaaSManagementDB` catalogue rows | Previously seeded plugin rows may still exist in SQL Server | Not inspected for mutation. This task did not modify any SQL Server database. A later owner-authorized database review is required before treating the live catalogue as GST-only. |

No remaining `.csproj` or `.sln` reference to a deleted plugin project was found after cleanup.

---

## 8. Restore and build results

| Command | Result |
|---|---|
| `dotnet restore EAOS.sln --nologo` | Succeeded. 14 projects. Existing NU1903 warning on `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. |
| `dotnet build EAOS.sln --nologo --no-restore` | Succeeded. 0 errors, 5 warnings. |

Build output included `EAOS.PluginPlatform`, `EAOS.Plugins.GST`, and `EAOS.Host`.

---

## 9. Generic Core test results

Suites that do not require SQL Server changes:

| Command | Result |
|---|---|
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --no-build` | Passed: 286 |
| `dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --no-build` | Passed: 178 |

Not executed, because they create, migrate, or open SQL Server databases:

- `EAOS.Host.Tests`
- `EAOS.AppConfiguration.PersistenceTests`
- `EAOS.SaaSManagement.ApiTests`

Those suites were left unrun so this cleanup would not modify SQL Server. Frontend Vitest suites were not executed.

---

## 10. GST build and preservation status

- `src/EAOS.Plugins/` contains only `GST`.
- GST source hashes match the pre-deletion inventory.
- GST project built successfully.
- Host still references and registers GST.
- GST was not expanded, refactored, or given replacement dependencies.

---

## 11. Unresolved dependencies or failures

1. Host commerce dashboard code still aggregates `purchase` and `sales` plugin records. Solution build succeeded. Runtime behaviour for those deleted plugins was not redesigned.
2. `ControlPlaneIsolationTests` still selects `accounts`. That suite was not run.
3. Live SQL catalogue content was not changed. Existing development databases may still contain rows for deleted plugins.
4. GST `GstAccountsPostingFacts` remains a GST contract aimed at a future Accounts consumer. No Accounts replacement was created.

No restore or build failure was caused by the deleted plugin projects.

---

## 12. SQL Server confirmation

No SQL Server database was deleted, renamed, backed up, restored, migrated, or otherwise modified. No live migration was applied or generated.

---

## 13. Git and deployment confirmation

No commit, push, merge, or deployment occurred. No `git reset` was run. Unrelated working-tree changes were preserved. Previously completed Core test cleanup was not reverted.
