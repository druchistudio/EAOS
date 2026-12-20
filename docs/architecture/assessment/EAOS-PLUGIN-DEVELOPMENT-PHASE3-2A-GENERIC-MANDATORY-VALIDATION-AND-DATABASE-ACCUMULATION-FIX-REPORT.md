# EAOS Plugin Development Phase 3.2A — Generic Mandatory Validation and Database Accumulation Fix Report

**Status:** Correction completed on the working tree (uncommitted)  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae`  
**Date:** 19 December 2026  
**Rule:** No commit, push, merge, or deploy.

Phase 3.2A removes residual live Phase 2 / Phase 3 validation that hard-coded mandatory plugins, mutated Application Plugin Setup, and provisioned persistent development tenants. Mandatory composition now comes only from Application Plugin Setup, and architectural proofs run in isolated automated tests.

Phase 2, Phase 3, and Phase 3.1 plugin projects, Host contribution wiring, and earlier uncommitted work remain in the tree. The plugin-directory freeze and plugin-test deletion briefs that arrived with this task were not applied: those directories still exist, Host registration still depends on them, and Phase 3.2A requires Product Catalogue and GST tests to remain runnable.

---

## 1. Root cause

`DevelopmentPhase3CatalogueValidation` treated Product Catalogue as the only Mandatory Commerce plugin and required Inventory to stay Optional. It called `CatalogueDatabase.SetPluginRequirement` against the live development catalogue, then reset Product Catalogue to Optional in `finally`. The same live path registered a tenant, quoted, paid, verified payment, and provisioned an application-instance database.

`DevelopmentPhase2BaselineSeed` and `DevelopmentPhase2CategoryValidation` likewise mutated live catalogue state and, for the baseline seed, provisioned a real Commerce instance solely for architectural validation.

Those workflows violated two platform rules:

1. Application Plugin Setup (`control.PluginApplication.Requirement`) is the only mandatory-plugin source.
2. Normal development startup and validation must not create extra tenants or application-instance databases.

---

## 2. Files removed, modified, and added

### Removed

| Path | Reason |
|---|---|
| `src/server/EAOS.Host/PlatformFoundation/DevelopmentPhase3CatalogueValidation.cs` | Live Phase 3 validator with hard-coded mandatory assumptions, Plugin Setup mutation, and tenant provisioning |
| `src/server/EAOS.Host/PlatformFoundation/DevelopmentPhase2CategoryValidation.cs` | Live Phase 2 Category validator against the development Commerce instance |
| `src/server/EAOS.Host/PlatformFoundation/DevelopmentPhase2BaselineSeed.cs` | Live Phase 2 baseline seed that restored requirements and provisioned a tenant |

### Modified

| Path | Change |
|---|---|
| `src/server/EAOS.Host/Program.cs` | Removed `--seed-phase2-baseline`, `--validate-phase2-category`, and `--validate-phase3-catalogue`. Retained opt-in `--seed-development-tenants`, `--provision-development-identities`, and `--remediate-application-administrators`. Startup still ends at `app.Run()`. |
| `src/server/EAOS.Host/PlatformFoundation/CatalogueDatabase.cs` | `SetPluginRequirement` and `RestoreOptionalRequirements` now refuse any catalogue that is not an isolated `EAOSIT*` integration-test database. Studio `PublishPluginRequirements` remains the operator write path. |
| `src/server/EAOS.Host/PlatformFoundation/TenantDatabaseOptions.cs` | When the process catalogue is an isolated `EAOSIT*Control` database, SMP identity uses that same catalogue so Host tests do not open `SaaSManagementDB`. |
| `tests/server/EAOS.Host.Tests/ApplicationPluginSetupTests.cs` | Isolated Plugin Setup proofs for zero, one, and multiple Mandatory plugins, optional selection, unknown configuration, and cleanup. |
| `tests/server/EAOS.Host.Tests/ProductCatalogueProvisionTests.cs` | Category migration and CRUD derive installed plugins from isolated Plugin Setup. |
| `tests/server/EAOS.Plugins.ProductCatalogue.Tests/ProductCataloguePluginTests.cs` | Category navigation, permissions, and descriptor checks. The descriptor has no Mandatory field. |
| `docs/architecture/assessment/README.md` | Linked this report. |

### Added

| Path | Purpose |
|---|---|
| `tests/server/EAOS.ModulePlatform.Tests/MandatoryCompositionTests.cs` | Generic mandatory composition with synthetic module ids `alpha` / `beta` / `gamma` / `delta` |
| `tests/server/EAOS.Host.Tests/Phase32AGenericValidationTests.cs` | Confirms live validators and CLI flags are gone, Host tests use an isolated catalogue, startup does not provision tenants, and Plugin Setup test mutations refuse `SaaSManagementDB` |
| `docs/architecture/assessment/EAOS-PLUGIN-DEVELOPMENT-PHASE3-2A-GENERIC-MANDATORY-VALIDATION-AND-DATABASE-ACCUMULATION-FIX-REPORT.md` | This report |

GST plugin source was not modified in this task.

---

## 3. Hard-coded assumptions removed

The live validator assumptions removed with `DevelopmentPhase3CatalogueValidation`:

- Inventory must remain Optional.
- Product Catalogue must be the only Mandatory Commerce plugin.
- Commerce must have exactly one Mandatory plugin.
- Product Catalogue must be Mandatory for Phase 3 validation.

Generic Host composition still:

1. Reads `control.PluginApplication.Requirement`.
2. Resolves every Mandatory plugin through `PlatformCatalogue.Mandatory`.
3. Combines those plugins with plan entitlements and the selected Optional plugins.
4. Resolves dependencies through `ModuleDependencyResolver`.
5. Provisions the resolved composition.

`control.Plugin.Mandatory` is still stored and is seeded as `false`. `PlatformCatalogue` documents that this flag is not the composition source. `CommerceModuleBaseline.Modules` remains empty.

---

## 4. Validation workflows removed or relocated

| Previous live workflow | Disposition |
|---|---|
| `--validate-phase3-catalogue` | Removed. Generic composition is covered by `MandatoryCompositionTests` and `ApplicationPluginSetupTests`. |
| `--validate-phase2-category` | Removed. Category contribution, metadata, permissions, navigation, and migration stay in `EAOS.Plugins.ProductCatalogue.Tests`. Isolated Host SQL CRUD stays in `ProductCatalogueProvisionTests`. |
| `--seed-phase2-baseline` | Removed. `--seed-development-tenants` remains an explicit Development CLI and reuses an already provisioned Commerce instance. |
| Host startup / Phase 2 / Phase 3 / Phase 3.1 validation creating tenants | Startup still calls `app.Run()` with no tenant registration. |

Product Catalogue Category SQL persistence remains in Host tests because `EAOS.Plugins.ProductCatalogue.Tests` has no Host or SQL fixture. Those Host tests restore and mutate Plugin Setup only on the isolated `EAOSIT*Control` catalogue and drop databases created under the test prefix.

---

## 5. Database creation behaviour

**Before Phase 3.2A**

- `--validate-phase3-catalogue` mutated live Application Plugin Setup, registered a tenant, and provisioned a persistent application-instance database.
- `--seed-phase2-baseline` could register and provision a Commerce tenant for architectural checks.
- `--validate-phase2-category` read and wrote the live Commerce Category model.

**After Phase 3.2A**

- Normal Host startup does not register tenants or provision instances.
- The removed CLI flags no longer exist.
- `--seed-development-tenants` remains opt-in, Development-only, and reuses an existing Commerce instance when one is already provisioned.
- Automated Host tests isolate to `EAOSIT*` catalogues and instance databases and drop those databases in teardown.
- `SetPluginRequirement` and `RestoreOptionalRequirements` throw if the catalogue is `SaaSManagementDB` or another protected name.
- Production provisioning still supports multiple tenants and instances. No global one-database restriction was added.
- Existing owner databases were not deleted, renamed, backed up, restored, or set to `SINGLE_USER`. Manual cleanup of databases created by earlier workflows remains an owner action.

---

## 6. Test results

| Command | Result |
|---|---|
| `dotnet restore EAOS.sln` | Succeeded |
| `dotnet build EAOS.sln --no-restore` | Succeeded. 0 errors. Existing package and analyzer warnings only. |
| `EAOS.Host.Tests` | Passed: 146 |
| `EAOS.PluginPlatform.Tests` | Passed: 9 |
| `EAOS.ModulePlatform.Tests` | Passed: 46 |
| `EAOS.Plugins.ProductCatalogue.Tests` | Passed: 3 |
| `EAOS.Plugins.GST.Tests` | Passed: 29 |
| `EAOS.Contracts.Tests` | Passed: 286 |

Proofs added or retained for the Phase 3.2A regression list:

1. Zero, one, and multiple Mandatory plugins: `MandatoryCompositionTests`, `ApplicationPluginSetupTests`.
2. Generic resolution does not privilege a plugin id: synthetic `alpha` / `beta` swap test; Host resolve path reads `PlatformCatalogue.Mandatory`.
3. Validation no longer mutates Application Plugin Setup: live validators and CLI flags are gone; test mutations refuse `SaaSManagementDB`.
4. Normal development startup does not provision tenants: `Program.cs` source assertions.
5. Normal validation does not create persistent application-instance databases: live validation commands removed.
6. Test-created databases are isolated and cleaned up: `EAOSIT*` catalogue assertions and existing `DropIntegrationDatabases` teardown.
7. Product Catalogue Category validation: plugin tests plus isolated Host CRUD.
8. Tenant isolation and migration behaviour: existing `ControlPlaneIsolationTests`, `ProductCatalogueProvisionTests`, and Host provisioning tests.

---

## 7. Repository-wide search

Search terms included `product-catalogue` as a mandatory plugin, Inventory Optional assumptions, mandatory-array length checks, plugin-specific mandatory messages, `SetPluginRequirement`, live tenant registration in validation utilities, and the removed CLI flags.

| Match | Classification | Action |
|---|---|---|
| `PlatformCatalogue.Mandatory` / `IsMandatory` in Host onboarding and management | Generic platform implementation. Reads Application Plugin Setup. | Retained |
| `OnboardingService.Resolve` combining Mandatory plugins, plan inclusions, and selection | Generic platform implementation | Retained |
| `CatalogueDatabase.PublishPluginRequirements` from Studio composition | Generic platform implementation. Operator write path. | Retained |
| `CatalogueDatabase.SetPluginRequirement` definition | Isolated test helper. Refuses non-`EAOSIT*` catalogues. | Retained for tests |
| `SetPluginRequirement` in `ApplicationPluginSetupTests` and `ProductCatalogueProvisionTests` | Isolated test fixture. Uses `EAOSIT*` catalogue. | Retained |
| `product-catalogue` in Product Catalogue plugin source | Legitimate plugin-owned definition | Retained |
| `product-catalogue` as a dependency in Inventory and Sales contributions | Legitimate plugin-owned definition | Retained |
| `product-catalogue` / `inventory` / `purchase` in Host and ModulePlatform tests | Isolated test fixtures using current Commerce plugin ids | Retained. Generic composition tests use synthetic ids. |
| `CompositionMembershipOrigin.Mandatory` with `product-catalogue` in `EAOS.Contracts.Tests` | Isolated contract fixture | Retained |
| `control.Plugin.Mandatory` column and `PluginSeed.Mandatory` | Catalogue storage. Seed writes `false`. Not the composition source. | Retained |
| `--seed-phase2-baseline`, `--validate-phase2-category`, `--validate-phase3-catalogue` in Phase 2 / Phase 3 / Phase 3.1 assessment reports | Historical documentation of earlier workflows | Retained as history. Source commands are gone. |
| `--seed-development-tenants` in `Program.cs` | Legitimate opt-in development seed | Retained |
| `DevelopmentTenantSeed.RegisterTenant` / `Provision` | Legitimate opt-in development seed. Reuses an existing instance. | Retained |
| Onboarding API `RegisterTenant` / `Provision` | Generic production provisioning | Retained |
| `Inventory must stay Optional` / `only mandatory Commerce plugin` in Host source | Obsolete development workflow | No remaining source match |
| Live `RegisterTenant` / `Provision` in Phase 2 / Phase 3 validators | Obsolete development workflow | Files removed |

No remaining Host source match requires Product Catalogue to be the only Mandatory plugin or Inventory to remain Optional.

---

## 8. Remaining exceptions

1. Plugin projects under `src/EAOS.Plugins` other than GST are still present. Host registration still references them. Phase 3.2A preserved Phase 3.1 plugin ownership.
2. `EAOS.Plugins.ProductCatalogue.Tests` and `EAOS.Plugins.GST.Tests` remain. Dedicated plugin test projects for the other plugins were already absent.
3. Host tests still use Commerce plugin ids as isolated fixtures. Generic mandatory proofs live in `MandatoryCompositionTests`.
4. `ModuleDependencyResolverTests` still uses Commerce plugin ids as generic module names. That suite is existing platform coverage and does not write Plugin Setup.
5. `--seed-development-tenants` can create a Commerce tenant when none exists. It runs only when the operator passes the flag.
6. Historical assessment reports still describe the removed CLI commands.
7. Owner SQL Server databases created by earlier live validation were not cleaned up in this task.
8. `src/EAOS.Plugins/GST/Plugin/GstPlugin.cs` shows as modified in the working tree from earlier uncommitted work. This task did not edit GST source.

---

## 9. Confirmations

- No owner SQL Server database was modified, deleted, renamed, backed up, restored, or set to `SINGLE_USER`.
- Host tests used isolated `EAOSIT*` catalogues and dropped those test databases.
- No commit, push, merge, or deployment occurred.
- The working tree was not reset. Unrelated uncommitted Phase 2, Phase 3, and Phase 3.1 work remains.
