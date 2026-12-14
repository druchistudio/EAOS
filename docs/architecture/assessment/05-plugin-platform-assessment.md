# 05 — Plugin Platform Assessment

## What a plugin is in this repository

There is no plugin project. `src/plugins/first-party` contains `.gitkeep` only.

Every named plugin is a row in `control.Plugin`, a `ModuleManifest` built by `PlatformCatalogue`, and, for a subset, C# inside `EAOS.Host`.

## Two platforms

### Plugin contracts and registry

| Piece | Path | Behavior |
|---|---|---|
| `PluginManifest` | `src/server/EAOS.Contracts/Plugins/PluginManifestContract.cs` | Identity, dependency version ranges, capabilities, migration version declarations. Does not load or install. |
| `FirstPartyPluginRegistry` | `src/server/EAOS.PluginPlatform` | In-memory. Rejects duplicate identity. Does not replace an earlier version. |
| README exclusions | `EAOS.PluginPlatform/README.md` lines 5–9 | No assembly scanning, executable loading, dependency resolution, installation, lifecycle, persistence, or migration execution. |

Studio authoring builds a `PluginManifest` and registers it on a new `FirstPartyPluginRegistry` to validate a catalogue document (`PlatformAuthoringService`). That registry is not the runtime catalogue.

`EAOS.Host.csproj` references the plugin platform. Onboarding does not call `FirstPartyPluginRegistry`.

Dependency types in the contracts (`DependencyResolutionRequest`, `PluginVersionSelection`, `CapabilityProviderRules`, `DependencyGraph`) are models. The host does not walk them when a customer is provisioned.

Lifecycle vocabulary (`Available`, `Entitled`, `Installed`, `Enabled`, `Disabled`, `FunctionAvailable`) is an enum in the dependency graph contract, not a persisted state machine.

### Module platform (the path onboarding calls)

| Piece | Path | Behavior |
|---|---|---|
| `ModuleManifest` | `EAOS.Contracts` modules | Compatibility, dependencies, database ownership declaration, APIs, events, permissions, entitlements, configuration, UI, offline, license. Comment states it does not replace `PluginManifest`. |
| `ModuleRegistry` | `EAOS.ModulePlatform` | In-memory. No scan or persistence. |
| `ModuleDependencyResolver` | same | Highest version that completes a graph. A priced extra dependency is `PendingCustomerApproval`. Does not charge. |
| `ModuleLifecycle` | same | Install, configure, activate, upgrade, deactivate, uninstall. Records migration ids. Does not execute SQL. `MandatoryBaseline` cannot be deactivated or uninstalled. Uninstall keeps data and migration names. |
| `ApplicationInstanceModules` | `EAOS.ModulePlatform/Instances` | Second in-memory Commerce selector. Not referenced by `EAOS.Host`. Tests use it. Hardcodes `product-catalogue`, `inventory`, `purchase`, `sales`. |

`OnboardingService` constructs `ModuleRegistry` and `ModuleLifecycle` from `PlatformCatalogue.CreateRegistry`. Activation and mandatory protection go through those types. HTTP routes, menus, and SQL stay in the host.

`ModuleLifecycle` is a field of the singleton service. It is empty after a process restart. Durable membership is the instance’s plugin id list in the control plane. Launch and record checks do not use the same source of truth. See architecture report section G.

## Catalogue

Seeded when `control.Plugin` is empty (`CatalogueSeed.cs`). After insert, the catalogue database is the SaaS management catalog (`PlatformCatalogue`).

| Id | Mandatory for | Commercial shape in seed | Depends on | Runtime |
|---|---|---|---|---|
| `product-catalogue` | Commerce | Included | none | Tables and `CatalogueStore` |
| `inventory` | Commerce | Included | product-catalogue | Tables and `InventoryStore` |
| `purchase` | Commerce | Included | inventory | Generic records; receipt and return can post stock |
| `sales` | Commerce | Included | product-catalogue, inventory | Generic records; invoice and return can post stock |
| `credit-collections` | no | Price, included from level 2 | sales | Record kind `collection` only |
| `jobwork` | no | Price, level 3 | inventory | Record kind `job` only |
| `online-ordering` | no | Price, not included by level | sales, credit-collections | Record kind `web-order` only |
| `accounts` | no | Price, ala-carte | none | Foundation screens. Shared by both applications. |
| `academic-structure` | Academy | Included | none | Class entity. Provisioning inserts Grade 1. |
| `student-admission` | Academy | Included | academic-structure | Record validation only |
| `attendance` | Academy | Included | student-admission | Record validation only |
| `examination` | Academy | Price, level 2 | student-admission | Record validation only |
| `fees` | Academy | Price, level 2 | student-admission, accounts | Fee demand appends an accounts ledger-entry |
| `timetable` | Academy | Price, level 3 | academic-structure | Record validation only |
| `warehouse-management` | no | No price in the seed summary | none | Metadata documents in the generic record table |

Prices and levels are seed data in `CatalogueSeed.cs`. They are not a billing provider.

Commerce mandatory set in `ApplicationInstanceModuleModels` matches the approved baseline: product catalogue, inventory, purchase, sales. Enforcement in the host is `plugin.Mandatory` plus `PlatformCatalogue.Mandatory`, which includes a plugin when the flag is true and `Applications` equals that application code. `accounts` and `warehouse-management` are marked for both applications and are not mandatory.

`DeactivatePlugin` rejects a mandatory plugin with `baseline-protected`. There is no separate enabled/disabled flag. Deactivation removes the plugin id.

## Registration, APIs, and services

APIs are not discovered from manifests. `CommerceEndpoints.cs` maps catalogue and inventory routes and calls `Authorize` with a plugin id. Menus exist only for plugins that `RuntimePluginMetadata.Create` lists. Contributions were found for product-catalogue, inventory, purchase, sales, accounts, academic-structure, and warehouse-management. Credit, jobwork, online ordering, admission, attendance, examination, fees, and timetable have no runtime menu contribution.

Generated module manifests pass empty API and event lists (`PlatformCatalogue`).

## Migrations

Migrations that run during provisioning are host methods:

1. Every active plugin gets schema `p_` plus the id with hyphens removed (`TenantDatabaseNames.SchemaForPlugin`).
2. A generic `Record` table is created (`TenantMigrationScripts`).
3. `product-catalogue` also gets Category, Brand, Unit, Attribute, Product, Barcode, Variant.
4. `inventory` also gets Location, StockLot, StockPost, StockMovement, ValuationPosition.

Seed migration ids such as `20261207120200_PurchaseOwnership` name an ownership script. They do not create purchase or sales tables.

`ValidateMigration` refuses a migration whose schema is not the plugin’s own schema. That is the isolation check. It does not stop host C# from calling another store.

`ModuleLifecycle` records migration ids and does not run this SQL. The SQL runs in `OnboardingService` on the request thread. Ordering is the order of that method, not a plugin-supplied graph.

## Cross-plugin access

| Caller | Callee | Evidence |
|---|---|---|
| `InventoryStore` | `CatalogueStore` | Inventory looks up products in the catalogue schema. |
| Goods receipt, sales return | Inventory stock receipt | `OnboardingService.Runtime`, when product, location, and quantity are present. |
| Purchase return, sales invoice | Inventory stock issue | Same method. |
| Fee demand | Accounts `ledger-entry` | `OnboardingService` appends a generic record. |
| Sales and purchase lookups | Catalogue products and inventory locations | `RuntimePluginMetadata` lookup fields. |

The approved rule is that a plugin does not read another plugin’s private tables. The implementation has no plugin process in which to break that rule. The host breaks the equivalent boundary by calling stores directly. Status: **ARCHITECTURAL_VIOLATION** relative to plugin-owned persistence. It is also the only way stock posting works today. Replacing it requires a public catalogue API, not a rewrite of the stock math, unless the owner chooses that split.

## Plugins with catalogue rows and no runtime surface

`credit-collections`, `jobwork`, `online-ordering`, `student-admission`, `attendance`, `examination`, `fees`, and `timetable` can be entitled and can pass record-kind validation. They are not registered as runtime contributions, so the application menu does not list them. Status: **PARTIALLY_IMPLEMENTED**.

## Lifecycle matrix

| Capability | Status | Evidence |
|---|---|---|
| Manifest | PARTIALLY_IMPLEMENTED | Two manifest types. |
| Registry | PARTIALLY_IMPLEMENTED | In-memory. SQL `control.Plugin` is the durable catalogue. |
| Dependency resolution | PARTIALLY_IMPLEMENTED | `ModuleDependencyResolver` on the onboarding path. Contract resolver is unused there. |
| Install | PARTIALLY_IMPLEMENTED | Provisioning creates schema. Module install records state in memory. |
| Uninstall | PARTIALLY_IMPLEMENTED | Module uninstall keeps data. Mandatory baseline cannot be uninstalled. |
| Enable / disable | NOT_IMPLEMENTED | Removal from `PluginIds` is the only switch. |
| Migration execution | PARTIALLY_IMPLEMENTED | Host SQL for two plugins plus a generic record table. |
| Migration history | PARTIALLY_IMPLEMENTED | `platform.MigrationHistory` in the tenant database. |
| Mandatory enforcement | COMPLETED | `baseline-protected` and mandatory inclusion in resolution. |
| Subscription integration | COMPLETED | Activation of a priced plugin that is not included throws `payment-required`. Unauthorized resolution throws `approval-required`. |
| API registration | PARTIALLY_IMPLEMENTED | Hardcoded commerce routes. |
| Service registration | PARTIALLY_IMPLEMENTED | Stores are constructed by the host, not by plugin DI modules. |
| Entity ownership | PARTIALLY_IMPLEMENTED | Schema per plugin. Only two plugins have real tables. |
| Cross-plugin boundary | ARCHITECTURAL_VIOLATION | Direct store and record writes listed above. |

## Tests present, not executed

- `tests/server/EAOS.PluginPlatform.Tests/FirstPartyPluginRegistryTests.cs` — 9 facts.
- `tests/server/EAOS.ModulePlatform.Tests` — 40 facts (registry, lifecycle, dependencies, commerce capability).
- `tests/contracts/EAOS.Contracts.Tests` plugin, dependency, and module manifest tests.
- `tests/server/EAOS.Host.Tests/PluginCatalogueTests.cs` — 5 facts.

These tests prove the in-memory contracts when they pass. They were not run. They do not prove that a plugin assembly can be installed.
