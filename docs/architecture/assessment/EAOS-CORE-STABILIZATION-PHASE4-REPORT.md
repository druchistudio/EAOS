# EAOS Core Baseline Stabilization — Phase 4 Report

**Task ID:** EAOS-CORE-STABILIZATION-004  
**Status:** Partially complete. Core migration, persistence tests, API isolation, and remaining generic suites passed. Solution build of the default output path was blocked by a running owner host. Commerce dashboard plugin references were left unchanged pending an owner architecture decision.  
**Date:** 19 December 2026  
**Rule observed:** No commit, push, merge, deploy, Git reset, GST source change, or owner SQL Server database modification.

---

## 1. Branch and HEAD

| Point | Branch | HEAD | Subject |
|---|---|---|---|
| Task start | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` | `b0272175bb145a6b0335c51060d0ce84570f8fae` | `EAOS-PLUGIN-DEVELOPMENT-PHASE1-END` |
| Task completion | `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2` | `b0272175bb145a6b0335c51060d0ce84570f8fae` | `EAOS-PLUGIN-DEVELOPMENT-PHASE1-END` |

HEAD did not move.

---

## 2. Initial working-tree state

The working tree was already dirty from earlier uncommitted Core, plugin, and test cleanup. This task preserved that work.

Recorded `git status --short` at start included:

- Modified solution, Host, ModulePlatform, GST `Plugin/GstPlugin.cs`, Host tests, and assessment README.
- Deleted Host commerce stores/endpoints, old EF migrations `InitialAppConfiguration` through `AdminExperienceThemeSelection`, many Host tests, and the ModulePlatform / PluginPlatform / GST test projects.
- Untracked `InitialEaosCore` migration files, GST contribution sources, `HostPluginRegistration.cs`, plugin-platform contributions, prior assessment reports, `HostTestCollection.cs`, and `.git.zip`.

`src/EAOS.Plugins/` already contained only `GST`.

Inspected reports:

- `docs/architecture/assessment/EAOS-CORE-LEGACY-TEST-CLEANUP-REPORT.md`
- `docs/architecture/assessment/EAOS-PLUGIN-DIRECTORY-CLEANUP-REPORT.md`

---

## 3. Migration issues identified

Current working-tree chain at inspection:

| Migration | Role |
|---|---|
| `20261218192933_InitialEaosCore` | Untracked initial Core migration. Creates `saas` tables, indexes, checks, and foreign keys. |
| Snapshot / Designer | Declared five model triggers. |
| `InitialEaosCore.Up` | Contained no `CREATE TRIGGER` SQL. |
| `InitialEaosCore.Down` | Dropped tables only. |

EF model configurations that declare the triggers:

| Table | Configuration | Trigger |
|---|---|---|
| `saas.AppConfigurationHistory` | `AppConfigurationHistoryEntryConfiguration` | `TR_AppConfigurationHistory_AppendOnly` |
| `saas.ThemeAudit` | `ThemeAuditConfiguration` | `TR_ThemeAudit_AppendOnly` |
| `saas.ThemeVersion` | `ThemeVersionConfiguration` | `TR_ThemeVersion_ImmutablePublished` |
| `saas.AdminExperienceAudit` | `AdminExperienceAuditConfiguration` | `TR_AdminExperienceAudit_AppendOnly` |
| `saas.AdminExperienceVersion` | `AdminExperienceVersionConfiguration` | `TR_AdminExperienceVersion_Immutable` |

The committed HEAD chain previously created those triggers in `InitialAppConfiguration`, `AdminThemeCatalogue`, and `AdminExperienceCatalogue`. The Phase 2 squash to `InitialEaosCore` kept the snapshot declarations and omitted the SQL.

Phase 2 reported that `InitialEaosCore` was applied to a development `SaaSManagementDB`. This task did not open that database. Because an already-applied migration is not re-run, editing `InitialEaosCore` alone would not install triggers on a database that already recorded that migration id.

---

## 4. Trigger definitions and tables covered

SQL definitions were restored from the previous committed migrations and match the current model intent.

| Trigger | Table | Behaviour |
|---|---|---|
| `TR_AppConfigurationHistory_AppendOnly` | `saas.AppConfigurationHistory` | `AFTER UPDATE, DELETE` raises 50001, `AppConfiguration history is append-only.` |
| `TR_ThemeAudit_AppendOnly` | `saas.ThemeAudit` | `AFTER UPDATE, DELETE` raises 50002, `Theme audit is append-only.` |
| `TR_ThemeVersion_ImmutablePublished` | `saas.ThemeVersion` | Blocks payload/identity changes and deletes of Published/Archived rows; Published may move only to Archived. |
| `TR_AdminExperienceAudit_AppendOnly` | `saas.AdminExperienceAudit` | `AFTER UPDATE, DELETE` raises 50002, `Admin Experience audit is append-only.` |
| `TR_AdminExperienceVersion_Immutable` | `saas.AdminExperienceVersion` | Blocks content changes and deletes of Published/Deprecated/Retired rows. Published may move to Deprecated or Retired. Deprecated may move to Retired. Retired stays Retired. |

---

## 5. Migration changes made

1. `20261218192933_InitialEaosCore` `Up` now creates the five triggers after the indexes.
2. `InitialEaosCore` `Down` drops those triggers first, then drops tables in dependency order.
3. Additive migration `20261219120000_CoreDatabaseProtections` creates each trigger only when `OBJECT_ID(..., 'TR')` is null. Fresh databases receive the triggers from `InitialEaosCore`; the additive migration then becomes a no-op. Databases that already applied the incomplete `InitialEaosCore` receive the missing triggers when this additive migration is applied.

This task did not apply either migration to `SaaSManagementDB` or any other owner database. Isolated test fixtures applied the chain to databases they created.

Proposed owner follow-up, not executed here:

- After owner authorization, apply `20261219120000_CoreDatabaseProtections` to development or production catalogues that already contain `20261218192933_InitialEaosCore` without the triggers.

---

## 6. Persistence-test changes

`AppConfigurationPersistenceTests.Schema_matches_the_migration_model` now validates:

- Defined and applied migrations are exactly `20261218192933_InitialEaosCore` and `20261219120000_CoreDatabaseProtections`.
- The ten current `saas` tables.
- `AppConfiguration.RowVersion` and `ConfigurationKey`.
- Unique identity index, history foreign key, platform-owner and history-operation checks.
- Admin Experience unique asset index and version foreign key.
- All five triggers and the history / Admin Experience trigger definitions.
- EF model trigger declarations.

Append-only assertions in `History_is_appended_and_cannot_be_revised` were not weakened.

`SqlExpressFixture` allowed-table list now includes the Admin Experience tables created by the current Core chain.

`AdminExperienceStorageTests.Policy_storage_keeps_the_dedicated_table_row_version_references_and_append_only_audit` now:

- Requires migration ids `20261218192933_InitialEaosCore` and `20261219120000_CoreDatabaseProtections`.
- Inserts an audit row.
- Asserts `UPDATE` and `DELETE` raise SQL 50002 / append-only.
- Re-reads the original detail.

`Platform_configuration_supports_etag_conflicts_and_owner_boundary` and `Database_blocks_changes_to_a_published_version_and_to_audit_rows` were left intact. They passed after the triggers were installed.

---

## 7. API integration-test isolation changes

`DevelopmentApplicationContextApiTests` starts the tenant Host. Host startup constructs `OnboardingService`, which calls `CatalogueDatabase.EnsureLoaded()`. That path resolves `ConnectionStrings__SaaSManagementDB`, then the SaaS Management development settings file, whose catalogue is `SaaSManagementDB`. The tests were outside the `SaaSApi` collection, so they never received the isolated API fixture connection.

The same Host startup path is shared by the five tests that start the tenant Host. `Forbidden_configuration_keys_and_crossed_firms_are_rejected` does not start the Host.

Isolation added:

- `ApplicationContextSqlFixture` creates only `SaaSManagementDB_DEV002_AppContextTests` on `SQLEXPRESS2019` Express.
- The fixture refuses `SaaSManagementDB`.
- The tests set the process connection to that isolated catalogue before Host startup.
- Dispose drops only that fixture database.
- Production Host connection resolution was not changed.
- Production authentication and authorization were not changed.
- No fake application-context response was introduced.

The production-environment refusal test also sets `DevelopmentIdentity__Enabled=false` for the duration of that test so a leftover identity flag from earlier API tests cannot hide the application-context guard.

---

## 8. Commerce dashboard dependency assessment

`OnboardingService.RuntimeDashboard` still sums generic records for plugin ids `purchase` and `sales`. `RuntimeScreen` renders `CommerceDashboard` only when `applicationCode === "commerce"`. The dashboard cards are Products, Stock value, Low stock, Purchases, and Sales.

This is Commerce business dashboard logic left in Host after the Purchase and Sales plugin implementations were deleted. It is not generic platform functionality, and it is not a project reference to a deleted assembly.

The dashboard cannot remain generic without an owner decision on whether Host should keep Commerce counters, return an empty generic dashboard, or wait for replacement plugin contributions. This task did not rewrite that Host path and did not insert replacement business logic.

---

## 9. `ControlPlaneIsolationTests` assessment

The isolation test previously selected deleted plugin id `accounts`. After GST-only registration, `Quote` rejects an unknown plugin with `unknown-plugin`. That selection was an obsolete fixture, not a remaining Accounts implementation.

The test now selects the remaining optional catalogue plugin `gst` on one Commerce instance and leaves the second instance without that selection. The generic assertions for one tenant, two instances, distinct databases, host resolution, custom-domain verification, and suspension remain. The suite passed: 52 Host tests.

---

## 10. Remaining plugin-related references

Source-level leftovers. Live catalogue rows were not inspected or changed.

| Location | Reference | Disposition |
|---|---|---|
| `OnboardingService.Runtime.cs` | `purchase`, `sales` | Documented. Owner architecture decision required. |
| `CommerceDashboard.tsx` and commerce dashboard tests | Purchases / Sales cards | Application UI for the Commerce dashboard contract. Not rewritten. |
| `OnboardingService.Identity.cs` `BootstrapDevelopmentFixtures` | `purchase.read`, `purchase.order.create` | Development identity fixtures. Not changed. |
| `CatalogueSeed.cs` | Gold “credit and collections”; Diamond “jobwork” | Plan copy only. Live catalogue rows were not updated. |
| GST `GstIntegrationContracts.cs` | Accounts posting vocabulary | GST-owned. GST was not modified. |
| Contracts / authorization tests | `product-catalogue`, `sales.item-discount`, similar samples | Generic fixtures. |
| `ControlPlaneIsolationTests` | `accounts` remains only as a negative assertion | Deleted plugin id is no longer selected. |

Later owner-approved catalogue cleanup, not performed here, may need to review live `SaaSManagementDB` rows for deleted plugin ids, stale plan-plugin membership, and development seed data. This task did not delete, reseed, or rewrite those rows.

---

## 11. Restore and build results

| Command | Result |
|---|---|
| `dotnet restore EAOS.sln` | Succeeded. Existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. |
| `dotnet build EAOS.sln --no-restore` | Failed. `EAOS.SaaSManagement.Host` output DLLs were locked by running process `EAOS.SaaSManagement.Host` PID 32544, started 19 December 2026 01:17:14. The process was not stopped. |
| Isolated `EAOS.SaaSManagement.Host` build to a separate output folder | Succeeded. Used only so API tests could load the new migration assembly. |
| `dotnet build src/EAOS.Plugins/GST/EAOS.Plugins.GST.csproj --no-restore` | Succeeded. GST source was not edited. |
| `dotnet build src/server/EAOS.PluginPlatform/EAOS.PluginPlatform.csproj --no-restore` | Succeeded. |

All projects except the locked default `EAOS.SaaSManagement.Host` output compiled. A clean `EAOS.sln` build still requires that running host to be stopped by the owner.

---

## 12. Test suite results

| Suite | Result |
|---|---|
| `EAOS.Contracts.Tests` | Passed: 286 |
| `EAOS.AppConfiguration.UnitTests` | Passed: 178 |
| `EAOS.Host.Tests` | Passed: 52 |
| `EAOS.AppConfiguration.PersistenceTests` | Passed: 7 |
| `EAOS.SaaSManagement.ApiTests` | Passed: 35. Executed from an isolated build output because the default SaaS host output was locked. |
| Reported persistence tests, re-run | `History_is_appended_and_cannot_be_revised` and `Schema_matches_the_migration_model` passed. |
| Reported API tests, re-run | ETag/append-only, published-version/audit immutability, policy storage, and all Development application-context tests passed. |

Isolated databases used and cleaned by existing or added test infrastructure:

- `SaaSManagementDB_DEV002_PersistenceTests`
- `SaaSManagementDB_DEV002_ApiTests`
- `SaaSManagementDB_DEV002_AppContextTests`
- Host `EAOSIT*Control` catalogues

Frontend Vitest suites were not part of the required sequence and were not run.

---

## 13. GST source hash comparison

SHA-256 hashes at Phase 4 start and completion were identical. This task did not modify GST.

| File | SHA-256 |
|---|---|
| `EAOS.Plugins.GST.csproj` | `F764A3F9E7C6AFC0E777423E386E630BCF3DEB01AD47356AF14B3FAB709CB253` |
| `Contracts/GstIntegrationContracts.cs` | `CC0504CA4728A4E5314EECD7707E60C153DE2149EEB28CF0B750B9F451B93373` |
| `Contributions/GstCatalogueContribution.cs` | `2236C17D8CAB997B753497838038A96F0E6495E0F5AE8F3562333AE4F101117F` |
| `Contributions/GstMigrationSource.cs` | `68F7A72653F551DFFC40EBCB855EC09A3F9B07D2CAD50A03A1428B8C893B8372` |
| `Contributions/GstRuntimeContributionSource.cs` | `DFB9002ED78B64918075058C38622828834EBEF150976ECEC276B1A383C6FED9` |
| `Domain/Compliance/GstComplianceModels.cs` | `4041AFF72C7862776DFC3C68832B2E90B5610B0BA4C566EF1B9F4F9A23E2073E` |
| `Domain/Registrations/GstRegistrationModels.cs` | `20D15688738043A4E73D475EC0ED2E57980925478347C351D39567443CD42F6C` |
| `Domain/Shared/GstFoundation.cs` | `011B278C22238497CBCB006B9439C6AE970652AA55778A57C1F5430A71C6925F` |
| `Domain/Shared/GstVocabulary.cs` | `711842DEA6829AF9DE8D1904221AD592834641F77DFF098C7D0AA9381A958814` |
| `Domain/TaxDetermination/GstDeterminationModels.cs` | `EF0BA36143BA20AE2E6E25C55AE04D2B54B4E5905BC51FA0AFF28566D2B3B265` |
| `Domain/TaxRules/GstTaxRuleModels.cs` | `56C9AAC9DC2C9C33D80DCC6FC52A7C6BA112E97E4F779FB4C1168CEF7DDBC288` |
| `Metadata/GstMetadataCatalogue.cs` | `AA48AD7D55A9D5C00CD992484F517307F51CE5A91EF54EC823789624F1B32D13` |
| `Metadata/GstRuntimeMetadata.cs` | `4D6E1E6D4BB0EDE5B4B5D88C429DE0396C710A4AE57E6814BF4454A842A102A0` |
| `Permissions/GstPermissions.cs` | `5C28291DC0FABCC5C10387A7B40367F868C2ED6E8B4304D4F2257071E0A98301` |
| `Persistence/GstRegistrationCapabilityMigration.cs` | `5AFE4444210DD920B06451C2FDE36FAAFCFEFC5EFF550FD53069166547D24C16` |
| `Persistence/GstSchemaMigration.cs` | `025A63EFDF1CA0872F890A627FD11F1672C6EA91A6064CAB921C2D029C1C2BA3` |
| `Plugin/GstPlugin.cs` | `3230F09290D5043F0ECEF403A64244F0044155EFB06FB2DB7B885D367C5A1058` |
| `Services/GstComplianceServices.cs` | `C32E0CD57CD167CD47D40FB83A6DAAA02A4DC67BCD62E4217D568F78B780BBE3` |
| `Services/GstTaxServices.cs` | `41814471FE3190EC8AD0553C54469E137CC0B9701512136974A4B7DBDB8122EB` |

`src/EAOS.Plugins/` still contains only `GST`.

---

## 14. PluginPlatform remains generic

`EAOS.PluginPlatform` has no reference to GST or any deleted plugin implementation. Host registration remains `GstPlugin.RegisterContributions()` only. No plugin was registered, restored, or integrated in this task.

---

## 15. SQL Server owner databases

No owner SQL Server database was opened for mutation. `SaaSManagementDB` was not migrated, seeded, renamed, backed up, restored, or dropped. Test infrastructure created and dropped only the isolated catalogues named in section 12.

The running `EAOS.SaaSManagement.Host` process was left running. This task did not inspect or change the database that process may be using.

---

## 16. Remaining blockers requiring owner decisions

1. **Solution build lock.** Stop the running `EAOS.SaaSManagement.Host` PID 32544, then rerun `dotnet build EAOS.sln --no-restore`.
2. **Additive trigger migration on existing catalogues.** Authorize applying `20261219120000_CoreDatabaseProtections` to any development or production database that already recorded `20261218192933_InitialEaosCore` without the five triggers.
3. **Commerce dashboard.** Decide whether Host `RuntimeDashboard` may keep Commerce purchase/sales counters, must become generic, or must wait for plugin-owned dashboard contributions.
4. **Development identity fixtures.** `purchase.read` / `purchase.order.create` remain in Host development bootstrap. Changing them needs an owner decision because they are authorization fixtures, not a compile dependency.
5. **Live catalogue rows.** Deleted plugin rows, if still present in `SaaSManagementDB`, need a separate owner-authorized catalogue review. This task did not touch them.
6. **Plan copy.** `CatalogueSeed` still mentions credit/collections and jobwork. Live plan rows were not rewritten.

---

## 17. Git and deployment confirmation

No commit, push, merge, or deployment occurred. No `git reset` was run. Unrelated uncommitted work from earlier tasks was preserved.
