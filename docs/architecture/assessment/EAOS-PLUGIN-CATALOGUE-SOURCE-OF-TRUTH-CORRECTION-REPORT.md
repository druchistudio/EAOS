# EAOS Plugin Catalogue Source of Truth Correction Report

**Task:** EAOS Core architecture correction — plugin catalogue source of truth and legacy data cleanup  
**Date:** 19 December 2026  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae` (`EAOS-PLUGIN-DEVELOPMENT-PHASE1-END`)  
**Rule observed:** No commit, push, merge, deploy, GST source change, owner SQL mutation, migration, or termination of the existing owner `EAOS.Host` / `EAOS.SaaSManagement.Host` processes.

---

## 1. Root cause analysis

The Plugin page and the Application Plugin Composition page were reading two different catalogues.

| Surface | Source before correction | Observed result |
|---|---|---|
| Studio Plugin page (`RegisteredCatalogue`) | `GET /api/v1/platform/management/plugins` → SQL `control.Plugin` loaded from registered contributions | GST only |
| Studio Application composition / Add Plugin lookup | `GET /api/v1/platform/authoring/plugins` → `PluginCatalogueStore` JSON under `data/platform-authoring/plugins` | Product Catalogue only |
| Commerce selected plugins | `druchi-commerce.json` draft composition | Product Catalogue marked Mandatory |

`HostPluginRegistration` registers only GST. `CatalogueDatabase` seeds and later inserts missing registered plugins into SQL, and it leaves existing SQL rows in place. Authoring availability never consulted `PluginContributionRegistry`. A leftover `product-catalogue.json` therefore remained a live catalogue even after the Product Catalogue implementation was removed.

Deleting JSON alone was not sufficient. The authoring list, composition validation, Add Plugin lookup, and catalogue load path all had to stop treating unregistered JSON or stale SQL rows as available plugins.

---

## 2. Plugin authoring data flow before correction

```
HostPluginRegistration.RegisterContributions()
  → GstPlugin.RegisterContributions()
  → PluginContributionRegistry
  → CatalogueDatabase.EnsureLoaded()
  → control.Plugin / PluginApplication / PluginMetadata
  → Studio Plugin page (RegisteredCatalogue)

Authoring JSON, independent of registration:
  data/platform-authoring/plugins/*.json
  → PluginCatalogueStore.List()
  → GET /api/v1/platform/authoring/plugins
  → Studio Application Add Plugin lookup

Application drafts:
  data/platform-authoring/{applicationId}.json
  → AuthoringDraftStore
  → GET composition / draft.plugins
  → Selected Plugins
  → PUT composition
  → CatalogueDatabase.PublishPluginRequirements()
  → control.PluginApplication.Requirement
```

Compatibility for composition used the JSON document `supportedApplications`, which declared `druchi-commerce` and `druchi-academy` for Product Catalogue. GST was registered, declared Commerce in `GstCatalogueContribution.Applications`, and was absent from authoring JSON, so it never appeared in Add Plugin.

Frontend Add Plugin rendered the full authoring plugin list. It did not query an application-filtered available catalogue.

---

## 3. Architectural ownership corrections

1. Available plugins are the registered `IPluginCatalogueContribution` descriptors.
2. Authoring JSON cannot introduce an unregistered plugin.
3. Application compatibility uses contribution `Applications`, matched to the draft application id or application code.
4. Composition membership remains an explicit authoring draft list, filtered to registered compatible plugins.
5. Mandatory / Optional display and Plugin Setup continue to use `control.PluginApplication.Requirement`.
6. Catalogue load and model listing omit SQL rows whose plugin implementation is no longer registered. Those SQL rows are not deleted.
7. GST appears because it is registered through the existing generic contribution path. No GST special case was added.

---

## 4. Authoritative plugin catalogue design after correction

```
HostPluginRegistration
  → PluginContributionRegistry.CatalogueContributions()
  → RegisteredPluginCatalogue
       available plugin list
       registration check
       application compatibility
  → GET /api/v1/platform/authoring/plugins
  → GET /api/v1/platform/authoring/applications/{id}/available-plugins
  → composition save validates registration + compatibility
  → PublishPluginRequirements writes control.PluginApplication.Requirement
  → CatalogueDatabase.Load retains only registered plugin ids in the bound snapshot
```

`PluginCatalogueStore` remains as a file store. It is no longer the available-plugin source.

Create / update / delete authoring commands cannot add, rewrite, or remove a registered contribution from the available catalogue.

---

## 5. Application compatibility implementation

`RegisteredPluginCatalogue.SupportsApplication` reads `PluginCatalogueDescriptor.Applications`.

A plugin is compatible when a declared application equals:

- the draft application id, or
- the draft application code, or
- `both`.

Current GST catalogue contribution declares `commerce` only. Therefore:

- Commerce Add Plugin includes GST.
- Academy Add Plugin does not include GST.
- GST is not auto-selected and is not Mandatory unless Application Plugin Setup says so.

`GstPlugin.SupportedApplicationIds` still lists additional applications. That file was not modified. Catalogue availability follows the registered catalogue contribution, which is the existing Host contribution contract.

No application-to-plugin map or hard-coded plugin id array was added.

---

## 6. Deleted JSON files

These files referred to the deleted Product Catalogue implementation:

| File | Reason |
|---|---|
| `src/server/EAOS.Host/data/platform-authoring/plugins/product-catalogue.json` | Stale authoring catalogue record |
| `src/server/EAOS.Host/data/platform-authoring/plugin-entities/product-catalogue.json` | Stale Product Catalogue entity document |
| `src/server/EAOS.Host/bin/Debug/net10.0/data/platform-authoring/plugins/product-catalogue.json` | Runtime copy of the same stale record |
| `src/server/EAOS.Host/bin/Debug/net10.0/data/platform-authoring/plugin-entities/product-catalogue.json` | Runtime copy of the same stale entity document |
| `tests/server/EAOS.Host.Tests/bin/Debug/net10.0/data/platform-authoring/plugins/product-catalogue.json` | Test output copy |
| `tests/server/EAOS.Host.Tests/bin/Debug/net10.0/data/platform-authoring/plugin-entities/product-catalogue.json` | Test output copy |
| `tests/integration/EAOS.SaaSManagement.ApiTests/bin/Debug/net10.0/data/platform-authoring/plugins/product-catalogue.json` | Test output copy |
| `tests/integration/EAOS.SaaSManagement.ApiTests/bin/Debug/net10.0/data/platform-authoring/plugin-entities/product-catalogue.json` | Test output copy |

No `accounts`, `inventory`, `purchase`, `sales`, `online-ordering`, `credit-collections`, `jobwork`, or `warehouse-management` authoring JSON files were present.

Authoring JSON is gitignored (`src/server/EAOS.Host/data/`). The runtime files were still the live Studio source.

---

## 7. Modified JSON files

| File | Change |
|---|---|
| `src/server/EAOS.Host/data/platform-authoring/druchi-commerce.json` | Removed Product Catalogue Mandatory composition and Product Catalogue entities. Application definition retained. Documented here because this rewrote previously saved composition data. |
| Runtime / test copies of `druchi-commerce.json` listed in section 6 directories | Same composition cleanup |

`druchi-academy.json` was already empty and was not rewritten.

This cleanup is required for the current drafts. Read-path filtering also drops unregistered composition entries if a stale draft reappears.

---

## 8. Deleted plugin references removed from production code

| Location | Change |
|---|---|
| `PlatformAuthoringCatalogue` / `PlatformAuthoringService` | Available catalogue and composition validation now use registered contributions |
| `CatalogueDatabase.Load` | Bound catalogue omits unregistered plugin ids |
| `CatalogueModelStore` | Lists and opens only registered plugins |
| `OnboardingService.Runtime.cs` | Removed hard-coded `purchase` / `sales` dashboard sums |
| `OnboardingService.Identity.cs` | Removed `purchase.read` / `purchase.order.create` development fixtures |
| `CatalogueSeed.cs` | Removed Gold / Diamond copy that named deleted Credit & Collections and Jobwork plugins |
| `LaunchScreen.tsx` | Removed Accounts launch form and Accounts record calls |

Deleted plugin ids were not replaced with GST.

---

## 9. Remaining historical references and justification

| Location | Justification |
|---|---|
| Assessment and governance reports under `docs/` | Historical architecture records. Not rewritten except this report and the assessment index. |
| Frontend and contract tests that use `product-catalogue`, `purchase`, `sales`, `accounts` as sample ids | Generic fixtures. They do not load deleted plugin assemblies. |
| `src/shared/frontend/ui/src/navigation.tsx` icon keys for former plugin ids | Shared navigation engine. Protected Core UI was not modified. |
| Tenant leftover files under `src/server/EAOS.Host/data/platform-foundation/databases/**/plugins/*-data` | Instance data from earlier plugins. Not authoring catalogue. Not deleted without owner approval. |
| `GstPlugin.SupportedApplicationIds` includes academy and other codes | GST source is frozen. Availability uses `GstCatalogueContribution.Applications`. |

---

## 10. Stale SQL catalogue records identified but not modified

Read-only inspection of owner `SaaSManagementDB` after correction work:

| Table | Observed rows |
|---|---|
| `control.Plugin` | `gst` only |
| `control.PluginApplication` | `gst` / `commerce` / `Optional` |
| `control.PlatformPlanPlugin` | none |
| `control.PlatformFeature` | none |
| `control.PluginMetadata` | `gst` |
| `control.PluginDependency` | none |
| `control.PluginModel` | `gst` / `gst.registration` |

No deleted-plugin SQL rows were present in the owner catalogue at inspection time. No SQL DELETE, UPDATE, migration, or reset was executed.

If another database still contains deleted plugin ids, owner cleanup can follow this plan after approval:

1. Identify `control.Plugin` ids that are not in the registered contribution set.
2. Review dependent `PluginApplication`, `PlatformPlanPlugin`, `PlatformFeature`, `PluginDependency`, `PluginMetadata`, `PluginModel`, and `PluginField` rows.
3. Review subscription and instance plugin lists before deleting historical entitlement rows.
4. Do not delete GST rows or generic application / plan rows.

Source now hides unregistered SQL plugin ids from the bound catalogue even if such rows exist.

---

## 11. API and frontend behaviour before / after

### Before

- Authoring plugin list: Product Catalogue.
- Commerce composition: Product Catalogue Mandatory.
- Academy composition: empty.
- Add Plugin lookup: Product Catalogue only.
- Plugin page operational catalogue: GST.

### After, isolated host on port 5010 using the corrected build

- `GET /api/v1/platform/authoring/plugins` → GST only.
- Commerce composition → empty.
- Academy composition → empty.
- Commerce available plugins → GST.
- Academy available plugins → empty, because GST catalogue contribution declares Commerce only.
- Product Catalogue absent from every authoring catalogue response.

Studio Application composition now loads `GET .../applications/{id}/available-plugins`. The existing select control was preserved. No new lookup popup was added. Canonical DruChi Lookup was not replaced.

### Running owner host

`EAOS.Host` PID 12492 was left running and still serves the previous binaries. After the JSON cleanup, that old process now returns an empty authoring plugin list and empty Commerce composition. It does not yet project GST from contributions. Restarting that process is an owner action. This task did not terminate it.

Vite Studio can pick up the frontend change independently. The authoritative GST lookup requires the corrected Host process.

---

## 12. Regression tests and exact results

`tests/server/EAOS.Host.Tests/PluginCatalogueSourceOfTruthTests.cs` covers:

1. Only registered plugins appear in the available catalogue.
2. Stale JSON cannot make `product-catalogue` available.
3. Application compatibility is respected.
4. GST cannot be composed into Academy.
5. An already composed plugin is excluded from Add Plugin lookup.
6. Composition publish writes `control.PluginApplication.Requirement`.
7. Mandatory configuration is not hard-coded.
8. Academy remains empty.
9. Product Catalogue cannot reappear from stale JSON.
10. GST appears through generic registration and contribution compatibility.
11. PluginPlatform still resolves registered contributions after a deleted implementation.
12. Plan inclusion still resolves for the registered GST plugin.
13. Isolated SQL insert of a stale `product-catalogue` row does not re-enter the bound catalogue.

| Suite | Result |
|---|---|
| `EAOS.Host.Tests` isolated output | Passed: 63, Failed: 0 |
| `EAOS.Contracts.Tests` | Passed: 286, Failed: 0 |
| `EAOS.AppConfiguration.UnitTests` | Passed: 178, Failed: 0 |
| `EAOS.AppConfiguration.PersistenceTests` | Passed: 7, Failed: 0 |
| `EAOS.SaaSManagement.ApiTests` | Passed: 35, Failed: 0 |
| Studio `platform-workbench.test.tsx` | Passed: 34, Failed: 0 |
| `@eaos/application` tests | Passed: 150, Failed: 0 |
| Full `@eaos/druchi-studio` suite | 414 passed, 5 failed |

The five Studio failures were outside this catalogue correction:

- Theme Designer / Theme Builder Dark-mode radio queries (4).
- `studio-authoring-workspace.test.tsx` timeout in “keeps independent drafts and edits side by side” (1). Models still load `/api/v1/platform/catalogue/plugins`.

No Core test was deleted or weakened to obtain a pass.

---

## 13. Full solution build results

| Command | Result |
|---|---|
| `dotnet restore EAOS.sln` | Succeeded. NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. |
| Local tool restore | No repository `.config/dotnet-tools.json`. |
| `dotnet build EAOS.sln --no-restore` | **Failed.** `EAOS.Host` PID 12492 locked `src/server/EAOS.Host/bin/Debug/net10.0/EAOS.Host.exe`. Process was not terminated. |
| `dotnet build EAOS.sln --no-restore -o artifacts/plugin-catalogue-verify/Debug/net10.0` | Succeeded. NETSDK1194 solution-level `-o` warning. 0 errors. |

The default solution build is not claimed as passed.

No database migrations were run. No databases were created or deleted by this task, except the isolated Host-test catalogue already used by existing Host tests.

---

## 14. GST source-integrity verification

`src/EAOS.Plugins/` contains only `GST`.

SHA-256 hashes at task start and end matched for all 19 GST source files, including:

- `Plugin/GstPlugin.cs` `3230F09290D5043F0ECEF403A64244F0044155EFB06FB2DB7B885D367C5A1058`
- `Contributions/GstCatalogueContribution.cs` `2236C17D8CAB997B753497838038A96F0E6495E0F5AE8F3562333AE4F101117F`

GST was compiled by the isolated solution build. GST source was not edited.

`GstPlugin.cs` remains dirty from earlier uncommitted work. This task preserved those bytes.

---

## 15. Remaining blockers and owner decisions

1. **Restart `EAOS.Host` PID 12492** to load the corrected catalogue. Until then the owner Studio session still talks to the old Host.
2. Default `dotnet build EAOS.sln` remains blocked while that process holds `EAOS.Host.exe`.
3. GST catalogue contribution declares Commerce only. If Academy or other applications should receive GST, that is a GST contribution change and was out of scope.
4. Application composition membership is still stored in authoring drafts. `control.PluginApplication` stores compatibility links and Mandatory / Optional requirements. Optional rows cannot distinguish “composed as optional” from “compatible but not composed.” A catalogue-only membership model would need an owner-approved persistence change.
5. Leftover tenant plugin data directories under `data/platform-foundation` were not deleted.
6. If another environment still has deleted plugin SQL rows, use the remediation plan in section 10. Owner `SaaSManagementDB` currently has only GST catalogue rows.
7. Full Studio suite still has unrelated Theme Designer failures and one Models workspace timeout.

Functional result after the corrected Host is loaded: Plugin catalogue GST only; Commerce and Academy composition empty until explicitly configured; Commerce Add Plugin shows GST; Product Catalogue does not return.
