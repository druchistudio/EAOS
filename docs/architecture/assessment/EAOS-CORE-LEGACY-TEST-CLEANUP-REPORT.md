# EAOS Core Legacy Test Cleanup Report

**Status:** Cleanup completed on the working tree (uncommitted)  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae`  
**Date:** 19 December 2026  
**Rule:** No commit, push, merge, deploy, Git reset, or SQL Server database modification.

This cleanup removes legacy and architecture-incompatible tests so the remaining .NET suite is a Core development baseline. Production Core capabilities stay in source. Plugin implementation was not expanded.

---

## 1. Deleted authorized test files

All thirty authorized files are absent from disk.

| # | Path | Tracking at deletion |
|---|---|---|
| 1 | `tests/server/EAOS.Plugins.ProductCatalogue.Tests/ProductCataloguePluginTests.cs` | Untracked working-tree file |
| 2 | `tests/server/EAOS.PluginPlatform.Tests/FirstPartyPluginRegistryTests.cs` | Tracked |
| 3 | `tests/server/EAOS.ModulePlatform.Tests/ApplicationInstanceModuleTests.cs` | Tracked |
| 4 | `tests/server/EAOS.ModulePlatform.Tests/CommerceCapabilityValidationTests.cs` | Tracked |
| 5 | `tests/server/EAOS.Host.Tests/ApplicationAdministratorProvisioningTests.cs` | Tracked |
| 6 | `tests/server/EAOS.Host.Tests/ApplicationLaunchTests.cs` | Tracked |
| 7 | `tests/server/EAOS.Host.Tests/ApplicationPluginSetupTests.cs` | Untracked working-tree file |
| 8 | `tests/server/EAOS.Host.Tests/CatalogueModelStoreTests.cs` | Tracked |
| 9 | `tests/server/EAOS.Host.Tests/CatalogueRuntimeSourceTests.cs` | Tracked |
| 10 | `tests/server/EAOS.Host.Tests/CommerceCatalogueInventoryTests.cs` | Tracked |
| 11 | `tests/server/EAOS.Host.Tests/CommerceOnlyBaselineTests.cs` | Untracked working-tree file |
| 12 | `tests/server/EAOS.Host.Tests/CommerceRuntimeTests.cs` | Tracked |
| 13 | `tests/server/EAOS.Host.Tests/ManagementConsoleTests.cs` | Tracked |
| 14 | `tests/server/EAOS.Host.Tests/OnboardingApiTests.cs` | Tracked |
| 15 | `tests/server/EAOS.Host.Tests/OnboardingServiceTests.cs` | Tracked |
| 16 | `tests/server/EAOS.Host.Tests/PaymentVerificationTests.cs` | Tracked |
| 17 | `tests/server/EAOS.Host.Tests/Phase31HostOwnershipTests.cs` | Untracked working-tree file |
| 18 | `tests/server/EAOS.Host.Tests/Phase32AGenericValidationTests.cs` | Untracked working-tree file |
| 19 | `tests/server/EAOS.Host.Tests/PlatformAuthoringServiceTests.cs` | Tracked |
| 20 | `tests/server/EAOS.Host.Tests/PluginCatalogueTests.cs` | Tracked |
| 21 | `tests/server/EAOS.Host.Tests/PluginHostBoundaryTests.cs` | Untracked working-tree file |
| 22 | `tests/server/EAOS.Host.Tests/ProductCatalogueProvisionTests.cs` | Untracked working-tree file |
| 23 | `tests/server/EAOS.Host.Tests/RuntimeMetadataTests.cs` | Tracked |
| 24 | `tests/server/EAOS.Host.Tests/TenantProvisioningTests.cs` | Tracked |
| 25 | `tests/server/EAOS.Host.Tests/TenantSqlDatabaseTests.cs` | Tracked |
| 26 | `tests/server/EAOS.Host.Tests/UserSettingTests.cs` | Tracked |
| 27 | `tests/server/EAOS.ModulePlatform.Tests/MandatoryCompositionTests.cs` | Untracked working-tree file |
| 28 | `tests/server/EAOS.ModulePlatform.Tests/ModuleDependencyResolverTests.cs` | Tracked |
| 29 | `tests/server/EAOS.ModulePlatform.Tests/ModuleLifecycleTests.cs` | Tracked |
| 30 | `tests/server/EAOS.ModulePlatform.Tests/ModuleRegistryTests.cs` | Tracked |

`TenantProvisioningTests`, `TenantSqlDatabaseTests`, and `UserSettingTests` were removed as authorized legacy tests. The production implementations remain:

- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.cs`
- `src/server/EAOS.Host/PlatformFoundation/UserSettingService.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.UserSetting.cs`
- `src/server/EAOS.Host/PlatformFoundation/UserSettingEndpoints.cs`

---

## 2. Deleted test projects and additional plugin-specific tests

The remaining plugin-specific .NET test projects were removed in full, including dedicated fixtures.

### `tests/server/EAOS.Plugins.ProductCatalogue.Tests`

- `EAOS.Plugins.ProductCatalogue.Tests.csproj`
- `ProductCataloguePluginTests.cs`

### `tests/server/EAOS.Plugins.GST.Tests`

- `EAOS.Plugins.GST.Tests.csproj`
- `GstCalculationTests.cs`
- `GstComplianceTests.cs`
- `GstFixtures.cs`
- `GstPluginDiscoveryTests.cs`
- `GstRegistrationCapabilityTests.cs`
- `GstTaxRuleTests.cs`

### `tests/server/EAOS.PluginPlatform.Tests`

- `EAOS.PluginPlatform.Tests.csproj`
- `FirstPartyPluginRegistryTests.cs`
- `GlobalUsings.cs`

Production `EAOS.PluginPlatform` and `FirstPartyPluginRegistry` remain. Plugin projects still call `FirstPartyPluginRegistry.Register`.

### `tests/server/EAOS.ModulePlatform.Tests`

- `EAOS.ModulePlatform.Tests.csproj`
- `GlobalUsings.cs`
- the six authorized ModulePlatform test files listed in section 1

Production `EAOS.ModulePlatform` remains.

### Additional Host plugin-business tests

These Host tests were outside the thirty-file list. They encoded GST runtime metadata and commerce list-view product behaviour, so they were removed with the plugin-specific cleanup:

- `tests/server/EAOS.Host.Tests/GstRuntimeMetadataTests.cs`
- `tests/server/EAOS.Host.Tests/ListViewEngineTests.cs`

No replacement plugin tests or plugin implementations were created.

---

## 3. PlatformAuthoringApiTests changes

The complete class was inspected. The obsolete HTTP authoring workflow used hard-coded `druchi-commerce` and `druchi-academy` draft files, Product Catalogue composition fixtures, and Academy-versus-Commerce persistence assertions, including:

```csharp
Assert.True(File.Exists(Path.Combine(_directory, "druchi-academy.json")));
Assert.False(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
```

Those assertions encoded the obsolete Academy-versus-Commerce authoring assumption. The following tests were removed rather than rewritten with another hard-coded application name:

- `Http_round_trip_reopens_from_a_new_host_and_previews_structure`
- `Invalid_ownership_returns_ordered_problem_details_and_keeps_the_draft`
- `Missing_draft_is_not_found_and_does_not_replace_another_application`
- `Unreadable_draft_file_is_a_store_failure_and_leaves_the_other_draft`
- `Update_keeps_one_draft_file_and_delete_removes_only_that_draft`

The commerce/academy/product-catalogue fixtures, `RestoreOptionalRequirements`, and authoring CRUD helpers that existed only for those tests were also removed.

The class now keeps only generic Studio CORS and origin-policy tests:

- `Studio_preflight_is_allowed_for_authoring_only`
- `Smp_identity_preflight_allows_the_studio_origin_and_bearer_requests`
- `Studio_authoring_uses_its_own_policy_and_leaves_the_tenant_policy_intact`
- `Missing_authoring_route_stays_readable_to_the_studio_origin`

No new Platform Authoring behaviour was invented. Production authoring remains in `src/server/EAOS.Host/PlatformAuthoring/`.

Related Host test trims that removed plugin-runtime and multi-user commerce authority workflows, while keeping generic evaluator, identity, and signing coverage:

- `AuthorizationTests.cs` — removed commerce authorization isolation across instances and unused provision helpers
- `IdentityIntegrationTests.cs` — removed the two-user online/offline commerce authority test and unused provision helpers

---

## 4. Removed project and solution references

| Item | Action |
|---|---|
| `EAOS.sln` | Removed project entries, configuration mappings, and nested-project rows for `EAOS.PluginPlatform.Tests` `{4046A177-D955-4573-88F5-88378969E8F7}`, `EAOS.ModulePlatform.Tests` `{E4B79E9F-D493-4D3C-93A7-0E960B8BD211}`, and `EAOS.Plugins.GST.Tests` `{1C036759-CD0C-4E16-8869-BEB359636DCC}`. `EAOS.Plugins.ProductCatalogue.Tests` was untracked and was not a committed solution project. Production plugin projects remain in the solution. |
| `tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj` | Current file references only `EAOS.Host`. HEAD already had no plugin test-project references. Remaining tests no longer compile Product Catalogue, GST, Purchase, or PluginPlatform test assemblies. |
| Test packages | `Microsoft.NET.Test.Sdk`, `xunit`, and `xunit.runner.visualstudio` remain required by the five preserved test projects. No unused test package was removed. |
| Host test collection comment | `HostTestCollection.cs` still disables parallelization because remaining Host tests share the isolated control catalogue. |

`dotnet restore EAOS.sln` restored 23 projects. The deleted test projects are absent from that graph.

---

## 5. Preserved generic test projects

| Project | Why it remains |
|---|---|
| `tests/server/EAOS.Host.Tests` | Identity, authorization evaluator, control-plane isolation, admin experience, SMP identity, integration-database lifecycle, and Studio CORS |
| `tests/contracts/EAOS.Contracts.Tests` | Generic metadata, plugin-contract, composition, and geometry contracts. It does not reference a plugin implementation project. |
| `tests/server/EAOS.AppConfiguration.UnitTests` | Application configuration, theme catalogue, and admin-experience validation |
| `tests/integration/EAOS.AppConfiguration.PersistenceTests` | Generic `saas` persistence against the DEV002 fixture database |
| `tests/integration/EAOS.SaaSManagement.ApiTests` | Generic SaaS configuration, admin-experience, and development application-context APIs |

Remaining Host.Tests source files:

- `AdminExperienceOpaqueIdentityTests.cs`
- `AdminExperienceTenantTests.cs`
- `AuthorizationTests.cs`
- `ControlPlaneIsolationTests.cs`
- `ControlPlaneTestIsolation.cs`
- `DevelopmentIdentityProvisionerTests.cs`
- `EAOS.Host.Tests.csproj`
- `HostTestCollection.cs`
- `IdentityApplicationServiceTests.cs`
- `IdentityAuthenticationTests.cs`
- `IdentityBoundaryTests.cs`
- `IdentityIntegrationTests.cs`
- `IdentityProductionConfigurationTests.cs`
- `IntegrationTestDatabaseLifecycleTests.cs`
- `IntegrationTestDatabases.cs`
- `PlatformAuthoringApiTests.cs`
- `SmpAuthorizationTests.cs`
- `SmpIdentityInitializationTests.cs`
- `StaleIntegrationTestCleanup.cs`

Frontend Vitest files under `src/clients` and `src/shared/frontend` were inspected and retained as Shared UI / Studio / engine coverage. They are outside the authorized .NET deletion list. This cleanup did not run Vitest.

---

## 6. Remaining legacy test references

Repository search after deletion found no remaining `.cs`, `.csproj`, or `.sln` match for the removed class names, removed filenames, `druchi-academy.json` / `druchi-commerce.json` file assertions, or the deleted plugin test project names.

### Remaining matches classified and retained

| Location | Match | Classification | Why retained |
|---|---|---|---|
| `tests/contracts/EAOS.Contracts.Tests/*` | `product-catalogue`, `inventory`, `commerce`, `academy`, `druchi-commerce` | Generic contract fixture identifiers | Contract tests validate identity, composition, and metadata rules. They do not load plugin implementation projects or assert Product Catalogue business. |
| `tests/server/EAOS.Host.Tests/AuthorizationTests.cs` | `commerce`, `product-catalogue`, `sales.item-discount` | Signed-snapshot sample payload | The test verifies canonicalization, signature, and tamper rejection. |
| `tests/server/EAOS.Host.Tests/IdentityIntegrationTests.cs` | `commerce`, `product-catalogue`, `product.read` | User-snapshot sample payload | The test verifies key rotation, revocation, and production-key isolation. |
| `tests/server/EAOS.Host.Tests/IdentityAuthenticationTests.cs` | `academy` identity database; `sales.read` permission string | Identity isolation and generic authorization input | Academy is a second application-code boundary. `sales.read` is an evaluator input, not a Sales plugin test. |
| `tests/server/EAOS.Host.Tests/IdentityBoundaryTests.cs` | `academy` identity database | Identity isolation across application codes | Production identity remains application-and-instance scoped. |
| `tests/server/EAOS.Host.Tests/DevelopmentIdentityProvisionerTests.cs` | commerce and academy development identities | Development identity provisioning | The test checks independent administrators and password non-reset across application codes. |
| `tests/server/EAOS.Host.Tests/ControlPlaneIsolationTests.cs` | `commerce-silver` / `commerce-gold`; selected plugin `accounts`; leftover `academy` branch in `Pay` | Current onboarding catalogue fixtures | The tests prove one tenant, many instances, distinct databases, host resolution, and provisioning-mode isolation. |
| `tests/server/EAOS.Host.Tests/AdminExperienceTenantTests.cs` | commerce instances; read through `"academy"` is rejected | Admin-experience application-code isolation | The assertion checks that an instance cannot be read through another application code. |
| `tests/server/EAOS.AppConfiguration.UnitTests/AdminExperienceCatalogueTests.cs` | `academy` / `commerce` publication scopes | Admin-experience application scoping | This is catalogue policy coverage, not Academy product functionality. |
| `tests/server/EAOS.AppConfiguration.UnitTests/AppConfigurationValueRulesTests.cs` | `scopeId: "academy"` | Configuration scope sample | Feature-scope validation sample. |
| `tests/integration/EAOS.SaaSManagement.ApiTests/DevelopmentApplicationContextApiTests.cs` | commerce and academy development catalogue entries | Current development application-context fixture | The test checks that the server catalogue is authoritative and that browser identifiers are rejected. |
| `tests/integration/EAOS.SaaSManagement.ApiTests/AdminExperienceApiTests.cs` | publication scope `commerce` | Admin-experience API scope sample | Generic publish/policy API coverage. |
| `src/clients/web/**/**.test.ts(x)` | `product-catalogue`, commerce dashboard, onboarding plugin names, Studio authoring drafts | Shared UI / Studio / engine fixtures | These tests drive generic shells, list views, and Studio workbench flows with sample identifiers. No Product Catalogue or GST test project remains. |
| `src/clients/web/application/src/runtime/commerce-dashboard.test.tsx` | Commerce dashboard totals | Application runtime UI coverage | Retained as existing application UI coverage. This task did not expand or rewrite it. |
| `docs/**` historical reports and assessments | Deleted class names, deleted test projects, `--validate-phase2-category`, `--validate-phase3-catalogue` | Historical documentation | Source commands and test files are gone. Earlier reports were left unchanged as history. |
| Production `src/server/EAOS.Host` and `src/EAOS.Plugins` | Plugin registration, catalogue, runtime contributions | Production Core and current plugin wiring | Production code was not removed because a deleted test referenced it. |

### Obsolete Phase 2 / Phase 3 validation references

`--validate-phase2-category`, `--validate-phase3-catalogue`, and `--seed-phase2-baseline` are absent from current source. Remaining mentions are in historical assessment reports.

### Persistence and API tests that still name the old EF chain

`AppConfigurationPersistenceTests.Schema_matches_the_migration_model` still looks for a migration ending in `_InitialAppConfiguration`. `AdminExperienceStorageTests` still looks for `%AdminExperienceThemeSelection`. Those names belong to the pre-reset migration chain. The working-tree Core migration is `20261218192933_InitialEaosCore`. These remaining generic tests were not rewritten in this cleanup.

---

## 7. Restore, build, and test results

| Command | Result |
|---|---|
| `dotnet restore EAOS.sln --nologo` | Succeeded. 23 projects. NU1902 / NU1903 vulnerability warnings on existing packages. |
| `dotnet build EAOS.sln --nologo --no-restore` | Succeeded. 0 errors, 5 warnings. |
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --no-build` | Passed: 286 |
| `dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --no-build` | Passed: 178 |
| `dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --no-build` | Passed: 52 |
| `dotnet test tests/integration/EAOS.AppConfiguration.PersistenceTests/EAOS.AppConfiguration.PersistenceTests.csproj --no-build` | Failed: 2. Passed: 5. Total: 7 |
| `dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --no-build` | Failed: 8. Passed: 27. Total: 35 |

Deleted plugin, PluginPlatform, and ModulePlatform test projects were not run.

### Persistence failures

- `History_is_appended_and_cannot_be_revised` — SQL `UPDATE` of history did not raise `SqlException`.
- `Schema_matches_the_migration_model` — applied migrations are `20261218192933_InitialEaosCore`; the test still requires `_InitialAppConfiguration`. The same test also expects `TR_AppConfigurationHistory_AppendOnly`.

### API failures

- `AppConfigurationApiTests.Platform_configuration_supports_etag_conflicts_and_owner_boundary` — history `UPDATE` did not raise `SqlException`.
- `AdminExperienceStorageTests.Policy_storage_keeps_the_dedicated_table_row_version_references_and_append_only_audit` — `TR_AdminExperienceAudit_AppendOnly` count was `0`.
- `AdminExperienceApiTests.Database_blocks_changes_to_a_published_version_and_to_audit_rows` — published-version `UPDATE` did not raise `SqlException`.
- `DevelopmentApplicationContextApiTests` (5 tests) — Host startup could not open `SaaSManagementDB` (`Login failed for user 'Sujan\sujan'`). One of those tests also received a different startup exception message.

Host tests passed while using isolated `EAOSIT*Control` catalogues. This cleanup did not create, rename, or repair `SaaSManagementDB`.

Frontend Vitest suites were not executed.

---

## 8. Unresolved production dependencies

Solution build succeeded. No production project failed because an obsolete plugin test project was removed.

Remaining production and working-tree dependencies that this cleanup did not change:

1. `EAOS.Host` still references the production plugin projects (`GST`, `ProductCatalogue`, `Inventory`, `Purchase`, `Sales`, `CreditCollections`, `Jobwork`, `OnlineOrdering`, `Accounts`, `WarehouseManagement`) through `EAOS.Host.csproj` and `HostPluginRegistration`. That is current Host wiring. No fake Host replacement was introduced.
2. Working-tree `20261218192933_InitialEaosCore` creates `saas` tables and declares triggers on the model snapshot, and the migration `Up` method contains no `CREATE TRIGGER` SQL. Remaining persistence and admin-experience tests therefore observe missing append-only and immutable triggers. Repairing that migration or applying SQL was outside this test-cleanup task.
3. Remaining persistence tests still name the pre-reset migration identifiers `_InitialAppConfiguration` and `AdminExperienceThemeSelection`.
4. `DevelopmentApplicationContextApiTests` starts the tenant Host against the live development catalogue name `SaaSManagementDB`. The current login cannot open that database. This cleanup did not modify SQL Server databases.

---

## 9. Production Core confirmation

No production Core functionality was removed solely to satisfy tests.

Still present after cleanup:

- Tenant provisioning (`OnboardingService`)
- SQL database lifecycle (`TenantSqlDatabase`)
- Identity and authorization
- User settings
- Application configuration
- Platform authoring
- Subscription and entitlement evaluation
- Generic PluginPlatform infrastructure
- Generic metadata and runtime infrastructure
- Shared UI and engines

The cleanup deleted tests, plugin test projects, obsolete Host test references, and solution registrations for those test projects. It did not delete production plugin projects, Host plugin registration, or Core services.
