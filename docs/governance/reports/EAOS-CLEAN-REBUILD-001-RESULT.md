# EAOS-CLEAN-REBUILD-001 — Result

Completed 2026-12-10. The development control database was rebuilt. Catalogue, plans, models, and metadata are loaded from `SaaSManagementDB`. Nothing was committed or pushed.

## Database tables and migrations

Control-plane changes are applied by `ControlPlaneDatabase.EnsureSchema` and `CatalogueDatabase`. They are recorded in `saas.__SaaSManagementMigrations` when that table exists.

Applied migration ids:

- `20261122054806_InitialAppConfiguration` (EF)
- `20261205031520_AdminThemeCatalogue` (EF)
- `20261208193000_ControlPlane`
- `20261210120000_PlatformCatalogue`

New or extended control tables:

| Table | Role |
| --- | --- |
| `control.Application` | Added `PublicDomain nvarchar(253) NULL` and `CustomerOnboarding bit` |
| `control.Tenant` | Added `MobileNumber nvarchar(20) NULL` |
| `control.Plugin` | Plugin definition, publisher, version, migration id, price, inclusion level |
| `control.PluginDependency` | Plugin dependency edges |
| `control.PluginApplication` | Which applications may use a plugin |
| `control.PluginFeatureLabel` | Short feature labels stored on the plugin |
| `control.PlatformFeature` | Explicit feature grants and minimum plan level |
| `control.PlatformPlan` | Plan id, display name, level, nullable price |
| `control.PlatformPlanBenefit` | Plan benefit lines |
| `control.PlatformPlanPlugin` | Plugins included in a plan |
| `control.PluginModel` | Entity inventory |
| `control.PluginField` | Field inventory |
| `control.PluginMetadata` | Full runtime contribution document used by the UI engines |

`saas` app-configuration and theme tables were recreated by the existing EF migrations. Tenant databases are still created by `TenantSqlDatabase.CreateIfMissing`. New databases are created with `AUTO_CLOSE OFF`.

Runtime reads plugins, plans, composition, and metadata from these tables. `CatalogueSeed` runs only while `control.Plugin` is empty. It is not consulted on later requests. `PlatformCatalogue` no longer keeps a static list for request handling.

Audit tables and the existing immutability triggers were left in place. The development host sets `PlatformFoundation:AuditEnabled` to false, so management, payment, and authorization audit writes are skipped. Turning that setting on resumes the existing write path. No new audit tables were added.

## Seed counts

| Item | Count |
| --- | --- |
| Plugins | 15 |
| Dependencies | 14 |
| Plugin-to-application rows | 17 |
| Models | 36 |
| Fields | 180 |
| Metadata documents | 7 |
| Feature grants | 11 |
| Plan-plugin rows | 41 |

The seven metadata documents are the contributions that already existed in `RuntimePluginMetadata`. Plugins without their own document still have definition, dependency, and model rows only where that contribution declared entities. The engines read the stored document.

## Applications

| Code | Name | Customer onboarding | Root used for local resolution | PublicDomain |
| --- | --- | --- | --- | --- |
| commerce | DruChi Commerce | yes | commerce.localhost | not set |
| academy | DruChi Academy | yes | academy.localhost | not set |
| studio | DruChi Studio | no | studio.localhost | not set |

Resort and CRM remain registered product roots from `ProductDomains`. They are not customer-onboarding applications.

`PublicDomain` is stored and, when a value is present, host resolution treats that exact hostname as the product root and provisioning also assigns `{instanceCode}.{PublicDomain}`. No approved production hostname is defined in the repository, so the column is null and local testing uses the existing `*.localhost` roots.

Studio has no plugin rows. There is no approved Studio plugin list or public domain. It is a platform application only. The customer application list returns Commerce and Academy.

## Plans and plugin composition

Prices and inclusions below are the previously approved level 1–3 rules under the requested display names. Level 4 has no approved price and no plugin beyond the level-3 set.

| Plan | Price | Included plugins |
| --- | --- | --- |
| commerce-silver / Silver | 49 | product-catalogue, inventory, purchase, sales |
| commerce-gold / Gold | 99 | Silver, plus credit-collections |
| commerce-diamond / Diamond | 149 | Gold, plus jobwork |
| commerce-platinum / Platinum | not approved | same as Diamond |
| academy-basic / Basic | 39 | academic-structure, student-admission, attendance |
| academy-intermediate / Intermediate | 89 | Basic, plus examination and fees |
| academy-advanced / Advanced | 129 | Intermediate, plus timetable |
| academy-premium / Premium | not approved | same as Advanced |

`accounts` remains an optional paid plugin at 30. It is not included in any plan. `fees` depends on it, so Intermediate (and Advanced, once a price exists) cannot be paid until Accounts is approved. That is the existing subscription rule. `warehouse-management` and `online-ordering` stay optional. Online ordering still depends on sales and credit-collections.

Platinum and Premium are stored and are excluded from the customer plan list and from payment. The customer Commerce list verified from the API is Silver 49, Gold 99, and Diamond 149.

## Test tenants

| Organization | Email | Mobile | Plan | Instance | Database |
| --- | --- | --- | --- | --- | --- |
| Dev Commerce Silver | dev.commerce.silver@example.com | +919800000001 | commerce-silver | commerce-186bd46b | EAOS_commerce_tenant1de32389_commerce186bd46b |
| Dev Commerce Gold | dev.commerce.gold@example.com | +919800000002 | commerce-gold | commerce-91a04eb2 | EAOS_commerce_tenantdadac49d_commerce91a04eb2 |
| Dev Academy Basic | dev.academy.basic@example.com | +919800000003 | academy-basic | academy-f7b20fe0 | EAOS_academy_tenant81c77fcd_academyf7b20fe0 |
| Dev Academy Intermediate | dev.academy.intermediate@example.com | +919800000004 | academy-intermediate | academy-ebdfaafd | EAOS_academy_tenant7714ec69_academyebdfaafd |

All four instances are `Completed`. Each database is `ONLINE`, has `AUTO_CLOSE` off, and is a different name. Commerce databases do not contain academy plugin schemas. Academy databases do not contain commerce catalogue schemas.

Installation order stored on the instances:

- Silver: product-catalogue, inventory, purchase, sales
- Gold: those four, then credit-collections
- Basic: academic-structure, student-admission, attendance
- Intermediate: academic-structure, accounts, student-admission, attendance, examination, fees

Every migration row in those four databases is `Succeeded`, including identity store migrations and each installed plugin's ownership and payload migrations. Accounts is installed only on the Intermediate instance, ahead of fees.

Host resolution checked against the running API:

- `commerce.localhost`, `academy.localhost`, and `studio.localhost` resolve as product roots
- each of the four instance hostnames resolves to the tenant and instance in the table above, with availability `available`

Intermediate was seeded by approving the existing Accounts dependency. The payable amount for that plan plus Accounts is 119 (89 + 30).

## Databases removed and kept

Removed only after the names were listed and matched the configured catalog, the two integration-test database names, or the EAOS tenant naming rules. Tenant-shaped databases were dropped only when they contained the `platform` schema and were `ONLINE`.

Removed:

- SaaSManagementDB (then recreated)
- SaaSManagementDB_DEV002_ApiTests
- SaaSManagementDB_DEV002_PersistenceTests
- EAOS_commerce_tenant11306bd2_commercee70f1bdd
- EAOS_commerce_tenant4ea3555a_commerce4a872126
- EAOSIT19f7c52fControl
- EAOSIT1b88cab3_commerce_tenant5fc1567b_commerce5a0b84a1
- EAOSLN48353f59_academy_tenant7e01ae6d_academyddddd7f3
- EAOSLN48353f59_commerce_tenant7e01ae6d_commerceb433fbce
- EAOSLN95886ba0_academy_tenantb1247f6a_academy88a96417
- EAOSLN95886ba0_commerce_tenant2a391fc9_commerceb596b517
- EAOSLN95886ba0_commerce_tenantb1247f6a_commerce40406f32
- EAOSLN95886ba0_commerce_tenantb1247f6a_commercefb87cfd7

Not removed: `DCC_*`, SolutionBooks, `DRUCHI_DCC_DB`, `DruChiStudio_DCC`, `DruChiStudio_DCS`, path-named databases, and the `RECOVERY_PENDING` database. The integration-test databases were recreated by their fixtures during the test run and dropped again afterwards so they are not left as the active target.

Active databases after the run:

- SaaSManagementDB
- the four tenant databases in the table above

`SaaSManagementDB` still has 4 tenants and 4 completed instances after the test run. Host tests use a process-local `EAOSIT…Control` database through `ConnectionStrings__SaaSManagementDB` and drop it when the test process exits.

## Automated tests

| Project | Result |
| --- | --- |
| EAOS.Host.Tests | 85 passed after the reset-guard fix below. The first run had 84 passed and 1 failed. |
| EAOS.ModulePlatform.Tests | 40 passed |
| EAOS.PluginPlatform.Tests | 9 passed |
| EAOS.Contracts.Tests | 286 passed |
| EAOS.AppConfiguration.UnitTests | 42 passed |
| EAOS.SaaSManagement.ApiTests | 11 passed |
| EAOS.AppConfiguration.PersistenceTests | 7 passed |
| application onboarding UI test | 2 passed |

The one host failure was `Development_reset_requires_confirmation_and_writes_a_backup`. The reset guard refused every catalog other than `SaaSManagementDB`, which blocked the new isolated test database. The guard now also allows a catalog named `EAOSIT…Control`. It still refuses any other database, and it still requires the Development environment and the confirmation phrase. The test then passed. No unrelated failing tests were skipped.

Plan ids in host tests now use `commerce-silver`, `commerce-gold`, `commerce-diamond`, `academy-basic`, `academy-intermediate`, and `academy-advanced`. Amounts for the approved tiers are unchanged, including Diamond plus Accounts at 179.

## URLs

| Surface | URL |
| --- | --- |
| EAOS host API | http://localhost:5000 |
| Commerce UI | http://127.0.0.1:5174 |
| Academy UI | http://127.0.0.1:5175 |
| Studio UI | http://127.0.0.1:5173 |
| SMP UI | http://127.0.0.1:5178 |
| SaaS management host | http://localhost:5088 |

Instance hosts for the four tenants:

- http://commerce-186bd46b.commerce.localhost:5000
- http://commerce-91a04eb2.commerce.localhost:5000
- http://academy-f7b20fe0.academy.localhost:5000
- http://academy-ebdfaafd.academy.localhost:5000

The UI dev servers proxy API calls to the host. `commerce.localhost` and `academy.localhost` are the registration roots.

The hosts that were already running were stopped so the rebuild could replace their binaries and drop `SaaSManagementDB`. Start them again before manual testing.

## Login credentials

No development login was created. `DevelopmentIdentity:Enabled` is false. `SaaSManagementDB` has no `smp_identity` schema. Tenant databases have an empty identity schema from provisioning, and registration stores the admin email and mobile number without creating a password. Inventing an SMP user or a password was not part of the approved identity implementation.

## Known blockers

1. Platinum and Premium have no approved price and no approved plugin beyond Diamond and Advanced. They are in the database and are not offered for payment.
2. DruChi Studio has no approved plugin composition and no approved public domain. It is seeded as a platform application with customer onboarding off.
3. No approved production hostname exists for Commerce, Academy, or Studio. `PublicDomain` is null. Local resolution uses `*.localhost`.
4. There is no development username or password to sign in to SMP or a tenant application.
5. Academy Intermediate cannot be purchased until the existing Accounts dependency is approved at 30. The seeded tenant already has that approval. A new Intermediate registration must approve it the same way.

## Manual testing

1. Start the host: `dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj`
2. Start Commerce with `npm run dev` in `src/clients/web/application` (port 5174).
3. Start Academy with `npm run dev:academic` in the same project (port 5175).
4. Start Studio with `npm run dev` in `src/clients/web/druchi-studio` (port 5173). Start SMP with `npm run dev:smp` (port 5178).
5. Open `http://127.0.0.1:5174` and register a new Commerce organization. The form now requires a mobile number with a country code, for example `+919800000099`. Choose Silver or Gold. Do not expect Platinum in the list.
6. Open `http://127.0.0.1:5175` and register an Academy organization. Basic can be paid as offered. Intermediate asks for approval of Accounts before payment.
7. Open one of the four instance hostnames above on port 5000, or through the UI once the dev server is pointed at that host, and confirm the organization name matches the tenant table.
8. Confirm Studio opens as a platform application and does not offer tenant plans.
9. Re-seed the same four tenants without creating duplicates: `dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj -- --seed-development-tenants`
