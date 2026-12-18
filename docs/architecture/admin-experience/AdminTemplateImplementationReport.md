# Admin Experience: Implementation Report

Date: 2026-12-17. Branch: `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE1` (HEAD `67c49e7`).
Nothing was committed, pushed, deployed, reset, cleaned, or stashed.

This report separates implementation completion from owner acceptance. D-01 to D-10 are now owner-approved (see `OWNER_APPROVAL_REQUIRED.md`). Their implementation status, evidence, and the development database result are in `AdminExperienceApprovedDecisionsImplementationReport.md`. Sections 1 to 10 below describe the baseline implementation and are updated where the approved decisions changed it. Items that still await owner review are listed in section 11.

## 1. Workstream status

| # | Workstream | Status | Notes |
|---|---|---|---|
| 0 | Repository audit | Implemented | `AdminTemplateRepositoryAudit.md`. |
| 1 | Platform catalogue persistence | Implemented and tested | EF entities, additive migration, SQL triggers, and an idempotent seed of the four registered layout templates. Verified on real SQL Server in an isolated database. |
| 2 | Versioning and publication | Implemented and tested | Draft, Submitted, Validated (or ValidationFailed), Published, Deprecated, Retired. Immutable published versions. Explicit publication scope. ETag concurrency. |
| 3 | Studio server-backed drafts | Partially implemented | Studio now creates, edits-by-new-version, submits, and deletes drafts on the server (Admin Templates, Admin Themes, Visual Treatments). The documents are entered as JSON. The existing Theme Designer and Visual Studio editors were not rewired to save to the server. |
| 4 | SMP global management screens | Implemented, testing incomplete | Admin Templates, Admin Themes, Visual Treatments with Version History, Publication, Application Defaults and Tenant Availability, Audit History. Tested with stubbed HTTP in vitest. Not exercised in a browser against a running SMP. |
| 5 | Application defaults | Implemented and tested, deviation to confirm | Defaults and availability are stored in `saas.AdminExperienceApplicationPolicy`, not as an AppConfiguration record. See D-10. |
| 6 | Tenant customization | Implemented and tested | Select, customize, preview upgrade, apply upgrade, restore defaults. Stored in the tenant database through the existing `[platform].[AppConfiguration]` table. |
| 7 | Browser cache and offline fallback | Implemented and tested | IndexedDB documents, localStorage metadata only, immutable versioned keys, tenant isolation, network first with stale fallback. Cache Storage is not used. Immutable documents use HTTP caching headers. |
| 8 | Runtime integration | Implemented and tested | Additive hook and settings component, one additive wiring in the application `Shell.tsx`. No protected file changed. |
| 9 | Verification | Implemented | Section 6. |
| - | User-level overrides | Deferred by approved decision (D-07) | The Host has no suitable per-user preference store. The API refuses `allowUserOverride: true`, no capability reports it, and the UI does not offer it. The resolver layer is kept and tested. |
| 10 | Approved decisions D-01 to D-10 | See `AdminExperienceApprovedDecisionsImplementationReport.md` | D-01, D-02, D-03, D-04, D-06, D-10 implemented and tested. D-05, D-07, D-08 deferred by approved decision. D-09 blocked: no backup of the development database. |

No workstream is "Blocked by owner approval" or "Not started".

## 2. Files

### Created

Platform backend:
- `src/server/EAOS.SaaSManagement/AdminExperience/`: `AdminExperienceAuthorization.cs`, `AdminExperienceCatalogueService.cs`, `AdminExperienceDocumentValidator.cs`, `AdminExperienceModels.cs`, `AdminExperienceResolution.cs`, `MemoryAdminExperienceStore.cs`, `TenantAdminExperienceService.cs`, `UnconfiguredAdminExperienceStore.cs`
- `src/server/EAOS.Infrastructure/AdminExperience/`: `AdminExperienceEntityConfiguration.cs`, `EfAdminExperienceStore.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/20261217031326_AdminExperienceCatalogue.cs` and `.Designer.cs`, and (D-06) `20261217062825_AdminExperienceThemeSelection.cs` and `.Designer.cs`
- `src/server/EAOS.SaaSManagement.Host/AdminExperience/`: `AdminExperienceApi.cs`, `AdminExperienceStartup.cs`, and (D-01) `AdminExperienceIdentity.cs`

Tenant backend (EAOS.Host):
- `src/server/EAOS.Host/PlatformFoundation/AdminExperienceEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.AdminExperience.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.AdminExperience.cs`

Frontend:
- `src/shared/frontend/ui/src/admin-experience/`: `api.ts`, `apply.ts`, `cache.ts`, `index.ts`, `types.ts`, `typography.ts`
- `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.tsx`
- `src/clients/web/application/src/admin-experience/`: `use-tenant-admin-experience.ts`, `TenantAdminExperienceSettings.tsx`

Tests:
- `tests/server/EAOS.AppConfiguration.UnitTests/`: `AdminExperienceTestSupport.cs`, `AdminExperienceValidatorTests.cs`, `AdminExperienceCatalogueTests.cs`, `TenantAdminExperienceTests.cs`
- `tests/integration/EAOS.SaaSManagement.ApiTests/AdminExperienceApiTests.cs`, `AdminExperienceProductionIdentityTests.cs`, `AdminExperienceStorageTests.cs`
- `tests/server/EAOS.Host.Tests/AdminExperienceTenantTests.cs`
- `src/clients/web/application/src/admin-experience/admin-experience.test.ts`, `tenant-settings.test.tsx`
- `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.test.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-experience-typography.test.ts`

Documents:
- `docs/architecture/admin-experience/AdminTemplateRepositoryAudit.md`, `OWNER_APPROVAL_REQUIRED.md`, `AdminTemplateImplementationReport.md`

### Modified (additive edits only)

| File | Change |
|---|---|
| `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementDbContext.cs` | 4 `DbSet`s, entity configuration, and the immutability and append-only guard in `SaveChanges`. |
| `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/SaaSManagementDbContextModelSnapshot.cs` | Regenerated by `dotnet ef` for the migration. |
| `src/server/EAOS.SaaSManagement.Host/Program.cs` | Registers and maps the Admin Experience API. Selects the identity source by environment (D-01), resolves separation of duties and seeding by environment (D-04), and allows the `Authorization` header in the development CORS policy. |
| `src/server/EAOS.Host/PlatformFoundation/AuthorizationModel.cs` | D-02: one `Permit("admin-experience.customize", ...)`. The owner's GST permits are intact. |
| `src/server/EAOS.Host/PlatformFoundation/IdentityAuthenticationService.cs`, `IdentityEndpoints.cs` | D-01: the SMP session response now includes the operator's approved roles. |
| `src/clients/web/druchi-studio/src/auth/SmpSignIn.tsx` | D-01: one additive export, `smpAccessToken`. |
| `tests/server/EAOS.Host.Tests/SmpAuthorizationTests.cs` | 3 assertion lines for the SMP session roles. |
| `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json` | `AdminExperience` section: development actors, `PlatformOwnerId` `platform`, and `SeedSystemTemplates` `true`. |
| `src/server/EAOS.Host/Program.cs` | 2 lines: `ConfigureAdminExperience` and `MapPlatformAdminExperience`. |
| `src/shared/frontend/ui/package.json` | One new subpath export, `./admin-experience`. |
| `src/clients/web/application/src/shell/Shell.tsx` | The hook, the governed layout override, the governed treatment document, and the settings panel. Without a governed experience nothing changes. |
| `src/clients/web/druchi-studio/src/App.tsx`, `routing/studioRoutes.ts`, `routing/entryPoints.ts` | Six new sections and the "ADMIN EXPERIENCE" navigation group. |
| `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts` | One expected value: the public entry list now includes `./admin-experience`. This is the only existing test that was edited. It is a list of public package entries and the new entry is intentional. |
| `tests/integration/EAOS.SaaSManagement.ApiTests/ApiSqlFixture.cs` | The 4 new table names added to `AllowedTables`. |
| `tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj` | One `Compile Include` link to the shared test support file. |

## 3. Migration

`20261217031326_AdminExperienceCatalogue` in `saas.__SaaSManagementMigrations`. Additive only. It creates:
- `saas.AdminExperienceAsset`
- `saas.AdminExperienceVersion` (trigger `TR_AdminExperienceVersion_Immutable`, THROW 50003 on change to a published version)
- `saas.AdminExperienceApplicationPolicy`
- `saas.AdminExperienceAudit` (trigger `TR_AdminExperienceAudit_AppendOnly`, THROW 50002)
- check constraints and indexes.

The migration inserts no data. The four registered layout templates (`classic-sidebar`, `compact-sidebar`, `horizontal-navigation`, `workspace-layout`) are published as catalogue entries by the hosted service `AdminExperienceSeeder` when `AdminExperience:SeedSystemTemplates` is `true` (it is `true` in `appsettings.Development.json` only). `SeedSystemTemplatesAsync` adds only entries that are missing and never changes, reseeds, or deletes an existing entry. Seeded templates do not change any application default.

A second additive migration, `20261217062825_AdminExperienceThemeSelection` (D-06), adds `AllowTenantThemeSelection bit NOT NULL DEFAULT 0` to the policy table and sets it to 1 for rows that already allowed theme customization, so existing behavior is unchanged.

Both migrations are applied only to the isolated test database. They are not applied to `SaaSManagementDB` on `SUJAN\SQLEXPRESS2019`: the verification found no backup of that database, so D-09 stopped before applying. See the approved-decisions report, section 3, for the checks and the exact steps.

`AdminExperience:SeedSystemTemplates` now takes effect only in the Development environment.

## 4. API

Platform (SaaS Management API), base `/api/v1/admin-experience`:

| Method | Route |
|---|---|
| GET | `/permissions` |
| GET, POST | `/assets` (GET takes `?type=`) |
| GET | `/drafts` |
| GET | `/assets/{segment}/{key}` |
| POST | `/assets/{segment}/{key}/versions` |
| GET, PUT, DELETE | `/assets/{segment}/{key}/versions/{versionId}` |
| POST | `.../versions/{versionId}/submit`, `/return`, `/validate`, `/publish`, `/deprecate`, `/retire` |
| GET | `/documents/{versionId}` (immutable, long-lived cache headers, ETag, 304) |
| GET | `/applications` |
| GET, PUT | `/applications/{applicationCode}/policy` |
| GET | `/applications/{applicationCode}/catalogue` (ETag, 304) |
| GET | `/audit` |

`segment` is `templates`, `themes`, or `treatments`. Writes need `If-Match`: missing gives 428, stale gives 412, a lifecycle conflict gives 409. Errors use ProblemDetails with field diagnostics.

Tenant (EAOS.Host), base `/api/v1/platform/runtime/instances/{instanceId}/admin-experience`:

| Method | Route |
|---|---|
| GET | `/?applicationCode=` |
| PUT | `/` (If-Match) |
| DELETE | `/` (If-Match, restore defaults) |
| POST | `/upgrade/preview` |
| POST | `/upgrade` (If-Match) |

Responses are `Cache-Control: private, no-store`. An unavailable catalogue gives 503 `CATALOGUE_UNAVAILABLE`.

## 5. Permissions

Platform: `admin-experience.catalogue.read`, `.draft.write`, `.submit`, `.validate`, `.publish`, `.deprecate`, `.retire`, `.defaults.configure`, `.availability.configure`, `.audit.read`. Roles: Consumer, Author, Reviewer, Publisher, Administrator, Auditor.

Platform identity (D-01): in development, the development identity and the `AdminExperience:Actors` map. Everywhere else, the operator's SMP bearer token is verified by the EAOS Host session endpoint. SMP role `ADMIN` maps to Administrator and `USER` maps to Consumer. If production identity is not configured, every request is denied (503). Separation of duties is always on outside development (D-04).

Tenant: reads need instance membership. Writes (selection, customization, upgrade apply, restore) need `admin-experience.customize` (D-02). `access.role.manage` does not imply it.

Policy flags: `allowTenantTemplateSelection`, `allowTenantThemeSelection`, `allowTenantThemeCustomization`, `allowTenantTreatmentCustomization`. Theme selection and theme customization are independent (D-06). `allowUserOverride` is refused until a per-user store exists (D-07).

## 6. Typography

- One canonical system. Nothing new was defined: no font family, size, weight, line height, letter spacing, no `@font-face`, no remote fonts.
- The only tenant-settable typography value is `typographyScale`: min 0.6, max 3.0, step 0.1, default 1.0. It is validated in the client (`validateTypographyScale`), in the server validator, and in the tenant service.
- Theme and tenant overrides are whitelisted by shape. Keys such as `fontFamily`, `fontSize`, `lineHeight`, `letterSpacing`, `roles`, or `heading` are rejected with 422 (server) and a diagnostic (client). Templates, applications, and tenants cannot carry typography.
- Density does not change font-size tokens (tested).

Typography regression gate (`admin-experience-typography.test.ts`, 12 tests, all pass):
1. the default `typographyScale` is 1.0 and the limits are 0.6 to 3.0 in steps of 0.1;
2. values below 0.6, above 3.0, and off the 0.1 step are rejected;
3. a semantic role resolves identically for every registered layout template;
4. a semantic role resolves identically for every target application;
5. density changes layout and never changes a font-size token;
6. the tenant override schema is the typography scale, density, and two colors and nothing else;
7. unsupported fonts and typography properties are rejected;
8. at scale 1.0 the rendered typography equals the canonical definitions (families, weights, line heights, letter spacing);
9. the single multiplier scales every size and changes no family, weight, or spacing;
10. responsive rules add no font-size, font-family, line-height, or letter-spacing override;
11. shared controls read the canonical role tokens;
12. design-system gaps are known and none is new.

Server tests add: scale and shape rejection in the validator and API (`AdminExperienceValidatorTests`, `AdminExperienceApiTests`, `AdminExperienceTenantTests`).

Known pre-existing typography gaps, reported and not changed (D-08): literal `font-size` in `universal-admin-shell.css` (`0.875rem` x2, `16px`, `9px`), `.eaos-dialog-title h2 { font-size: 1rem }` in `dialog.tsx`, and `--eaos-button-text-*` fallbacks in `button.tsx`. These do not follow the scale. Missing semantic roles are reported as gaps and were not defined.

## 7. Shell regression

- No change to `UniversalAdminShell`, `resolveApplicationRuntime`, `AdminTopbar`, `AdminSidebar`, `AdminWorkspace`, `AdminRightPanel`, `AdminFooter`, layout template ids, the navigation engine, `ThemeProvider`, tokens, the treatment schema/renderer/registry/preset ids, the form engine, List View Engine, or the shared `DataTable`.
- A test asserts that the layout ids, `ADMIN_SHELL_GEOMETRY` (`topbarHeight 48`, `sidebarExpanded 200`, `sidebarCollapsed 76`, `footerHeight 28`, `rightPanelReference 320`), and `resolveApplicationRuntime` behavior are unchanged.
- The application shell tests (`application-shell.test.tsx`, `application-theme-runtime.test.tsx`) pass.
- A regression was found and fixed during verification: an unrelated JSON response from a mocked host was treated as a resolved state and crashed the shell. `isUsableAdminState` now treats any incomplete response as "no experience" and the platform fallback applies.
- Geometry discrepancy: the prompt says sidebar 264, the repository has 200. Reported, not changed (D-05).

## 8. Test results

Run on 2026-12-17 after the last change. Logs are in `.runtime/admin-experience/`.

| Suite | Baseline | Now | Result |
|---|---|---|---|
| `EAOS.AppConfiguration.UnitTests` | 42 | 178 | all pass |
| `EAOS.SaaSManagement.ApiTests` (real SQL Server) | 11 | 35 | all pass |
| `EAOS.AppConfiguration.PersistenceTests` | 7 | 7 | all pass |
| `EAOS.Host.Tests` (real per-instance SQL databases) | 103 | 109 | all pass |
| `EAOS.Contracts.Tests` | not recorded | 286 | all pass |
| `EAOS.ModulePlatform.Tests` | not recorded | 40 | all pass |
| `EAOS.PluginPlatform.Tests` | not recorded | 9 | all pass |
| `EAOS.Plugins.GST.Tests` (user's untracked project) | not recorded | 29 | all pass |
| Application vitest | 90 | 120 | all pass (30 new) |
| Studio vitest | 4 failures | 396 tests, 4 failures | the same 4 failures (see below), 17 new tests pass |
| Typecheck: application and Studio (`tsc --noEmit`) | - | - | clean |
| `vite build`: Studio and application | - | - | succeed |

Coverage of the new backend tests: authorization (401/403), lifecycle over HTTP with ETags (428/412/409), immutable published versions at service, EF guard, and SQL trigger levels, append-only audit, concurrent publish with a single winner, 304 handling, tenant isolation between two instances, restart persistence, publication never moving a tenant, upgrade preview and apply, restore defaults, and 503 when the catalogue is missing. A parity test compares the C# contract with the TypeScript types.

### Pre-existing failures (not regressions)

Studio, 4 tests in 3 files, identical to the baseline captured before any change:
- `theme-builder.test.tsx`: "shows the Dark profile in the preview without changing Light" and "updates the Light preview from a color edit and leaves the Dark profile unchanged"
- `theme-corrections.test.tsx`: "shows the default status pair in Light and Dark previews"
- `theme-workbench.test.tsx`: "follows Settings Theme Mode for the editor and the preview"

These were not edited.

### Environment notes

- When the whole Studio suite ran with default parallelism on this machine, 7 further tests timed out at 20 s. They pass when the suite runs with `--maxWorkers=2` and when run alone. The full run with `--maxWorkers=2` has only the 4 failures above. This is machine load, not a code failure.
- The local tool manifest `dotnet-tools.json` fails to restore. The global `dotnet-ef` 10.0.12 was used.

## 9. Live development integration verification (2026-12-17)

This section is **live integration evidence**, not unit or mocked API tests. Distinguishes owner development stack from the isolated LiveVerify stack. Owner hosts on 5000/5088/5173/5178/5174/5175 were left running. Isolated EAOS.Host (5100), SaaS Management Host (5101, SMP-session identity, SoD on, Development CORS for 5190), and Studio Vite (5190 `--mode smp --bypass-lock`) ran under `.runtime/liveverify/` (gitignored).

**Databases**

| Database | Role | Migrations | Published system templates |
|---|---|---|---|
| `SaaSManagementDB` | Owner development (5088) | `20261217031326_AdminExperienceCatalogue`, `20261217062825_AdminExperienceThemeSelection` in `saas.__SaaSManagementMigrations`; `AllowTenantThemeSelection` present | 4: `classic-sidebar`, `compact-sidebar`, `horizontal-navigation`, `workspace-layout` |
| `SaaSManagementDB_LiveVerify` | Isolated live verify (5101) | Same two migrations | 4 system + LV assets used during browser/API exercise |

`AdminExperience:SeedSystemTemplates` resolves only when `IsDevelopment()` (`ResolveSeeding`); Production ignores seeding.

### Phase results

| Phase | Result | Live evidence (not unit/mocked) |
|---|---|---|
| 1 Environment | PASS | Ports: Host 5000/5100, SaaS 5088/5101, Studio 5173/5190, SMP 5178, apps 5174/5175. Owner 5088 catalogue `GET /api/v1/admin-experience/assets?type=template` → 200, 4 keys. Seed Development-only. Logs: seeder + `identity mode: smp-session` / development as configured. |
| 2 Live identity | PASS | Real `POST /api/v1/platform/identity/smp/login` on 5100/5000; session with roles; ADMIN→full catalogue perms, USER→`catalogue.read` only (create denied). Missing/bad/revoked (after cache) → 401. Production SaaS without OwnerId → 503 `IDENTITY_NOT_CONFIGURED`. Actors ignored outside development identity. No second auth system. |
| 3 Studio browser | PASS | Browser on `http://127.0.0.1:5190/`: Templates (7 rows on LiveVerify), Themes (`lv-ocean` 1.1.0), Treatments (`lv-calm`), Publication (open drafts), Application Defaults (commerce policy + availability switches), Audit (55+ append-only rows). Draft `lv-browser-check` create → submit → validate; same-user Publish SoD alert; second admin `lv.liveadmin2` Platform publish → Published; patch draft 1.0.1 created. Footer still: "Theme tokens are stored in this browser" (Theme Designer / Visual Studio remain local-save). |
| 4 Tenant auth | PASS (opaque bearer + membership) | **N-06 closed.** Host 5100 + `commerce-344ff2e6`: real opaque access token from `IdentityAuthenticationService` accepted by AE `RequestIdentity`. Invalid/unknown/revoked → 401; no membership → 404; read-only → GET 200 / PUT 403; `access.role.manage` alone → PUT 403; customize → pin / upgrade preview+apply / restore; cross-instance host → 401; spoofing → 400. Dev-header path preserved for regression only. |
| 5 Runtime | PASS (API + SPA) | Host AE resolution + LiveVerify tenant SPA on `commerce-344ff2e6.commerce.localhost:5191` (proxy → 5100): Login → Admin experience panel → select Classic Sidebar → Save → refresh (persisted) → Restore defaults (`compact-sidebar`). Primary proof is opaque bearer from sessionStorage, not `X-EAOS-Development-User`. |
| 6 Regression | PASS | N-06 Host opaque integration 7/7; Host AE+identity filter 17/17; application AE/entry/authorization vitest 46/46; theme-builder still **4 failed / 28 passed** (baseline, unchanged). |
| 7 Docs | PASS | This report, approved-decisions report, and `OWNER_APPROVAL_REQUIRED.md` updated; N-06 closed. |

### Bugs found and fixed during live verification

1. Shared client `@eaos/ui/admin-experience` used `credentials: "include"`. The SaaS CORS policy does not allow credentials, so the browser blocked every cross-origin catalogue call (`Failed to fetch` with `include`, HTTP 200 with `omit`). Fixed to `credentials: "omit"` (auth is the Bearer header). Regression test added.
2. Studio Version History had no Edit action for open drafts (`Draft` / `ValidationFailed`), so a failed validation could not be corrected in the UI even though `PUT` updateDraft existed. Added EditDraft panel and Edit/Delete for open drafts; ValidationFailed status shows `validationSummary`.

No additional product code changes in the 2026-12-17 re-verification pass after those fixes.

### Remaining blockers / open owner items

1. Theme Designer and Visual Studio editors still save locally (not server-backed). Unchanged claim.
2. N-02 SMP role granularity, N-03 production publication of the four layouts, N-04 production config, N-05 default holders of `admin-experience.customize` remain open.
3. D-07 per-user overrides remain deferred.
4. ~~Opaque tenant AE bearer bridge (N-06).~~ Closed: same opaque tokens validated locally via `FindAccessSession`; membership unchanged; LiveVerify SPA journey passed.
5. Isolated verification uses `SaaSManagementDB_LiveVerify` and LiveVerify hosts (5100 + SPA 5191). Owner `SaaSManagementDB` and owner hosts were not stopped. Cleanup optional; not performed.

## 10. Known limitations and remaining work

1. ~~The SMP and Studio screens have not been exercised in a browser against a running SaaS Management API.~~ Done in section 9 (isolated hosts).
2. The Theme Designer and Visual Studio editors still save locally. They do not yet "save as server draft". Documents are authored as JSON in the new screens. This is the remaining part of Phase 3.
3. No per-user override store. Deferred by approved decision D-07.
4. ~~The migrations have not been applied to the development `SaaSManagementDB`.~~ Applied and live-verified (D-09 / N-01 closed for development). Production migration remains forbidden.
5. Production identity (D-01), the tenant permission (D-02), and the tenant opaque bearer bridge (N-06) are implemented and live-verified. Production configuration values (N-04), SMP role granularity (N-02), the production publication of the four layouts (N-03), and the default holders of `admin-experience.customize` (N-05) are open.
6. Cache Storage (the Cache API) is not used. Immutable documents are cached by HTTP headers, and documents are stored in IndexedDB.
7. The tenant row records the last writer in the existing `CreatedAtUtc` and `CreatedBy` columns of `AppConfiguration`, because that table has no update-audit columns. The change is also written to the existing audit.
8. The legacy per-instance layout choice in `Shell.tsx` (SaaS-backed) remains for instances with no governed template. For an instance with a governed template, the governed layout wins and the legacy choice form is hidden.
9. The Application Defaults screen offers the latest published version of each asset for a default. Pinning an older version needs the API directly.
10. Application codes in the defaults screen start from `commerce` and `academy` and any code that already has a policy.

## 11. Git state

- Branch: `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE1`, HEAD `67c49e7` (GST-Plugin-start).
- The working tree contains the user's earlier uncommitted changes (section 1 of the audit) plus the files in section 2 of this report. Nothing is staged and nothing was committed.
- Generated files (`.runtime/admin-experience/`) are ignored by git.

## 12. Owner review still pending

Implemented, tested, and awaiting owner acceptance: everything in this report. New owner items (N-01 to N-05) are in `OWNER_APPROVAL_REQUIRED.md`. The separate protected-shell task (D-05) and the design-system task (D-08) are not started.
