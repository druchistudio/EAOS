# Admin Experience: Owner-Approved Decisions Implementation Report

Date: 2026-12-17. Branch `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE1`, HEAD `67c49e7`.
Nothing was committed, pushed, merged, tagged, or deployed. No production database or infrastructure was touched.

The owner approved D-01 to D-10 as recommended. The authorization excludes production migration, commits, pushes, deployments, and unapproved protected-shell or design-system changes. This report records what was done under that authorization.

Status words: Implemented and tested, Implemented but not integration-tested, Deferred by approved decision, Blocked by missing infrastructure or safety prerequisite, Pending owner review.

## 1. Decision matrix

| Decision | Approved direction | Implementation status | Evidence | Remaining work |
|---|---|---|---|---|
| D-01 Production SMP identity | Map authenticated SMP operator claims to Admin Experience roles. Server-authoritative. Dev map in development only. Missing config denies access. | Implemented; unit/API tested; **live-verified** against real EAOS.Host SMP login/session (5100) and Studio bearer forward (5190→5101). | Live: ADMIN/USER mapping, 401/503 paths, Actors ignored outside development identity; `AdminExperienceIdentity.cs`, production identity tests. | Production config of `AdminExperience:OwnerId` and `AdminExperience:SmpIdentity:HostUrl` (N-04). SMP role granularity (N-02). |
| D-02 `admin-experience.customize` | New tenant permission in the existing catalogue. Required for every tenant write. Not implied by `access.role.manage`. | Implemented and tested | `AuthorizationModel.cs`, `OnboardingService.AdminExperience.cs`, `AdminExperienceTenantTests.Tenant_writes_need_the_customize_permission_...` (real instance databases). | Owners assign the permission to the tenant roles that should customize. No role gets it automatically. |
| D-03 Default following | A tenant with no selection follows the application default. An explicit selection stays pinned. Explicit upgrade with ETag. | Implemented and tested (behavior already existed, now covered by explicit regression tests) | `AdminExperienceTenantTests.Tenants_without_a_selection_follow_...`, `TenantAdminExperienceTests`. | None. |
| D-04 Separation of duties | On in production. Dev as configured. The same operator cannot bypass it. | Implemented and tested | `AdminExperienceHostOptions.ResolveSeparationOfDuties`, production and development API tests. | Production needs two distinct ADMIN operators. |
| D-05 Shell geometry | Do not change. Record 200 versus 264 as a separate protected-shell task. | Deferred by approved decision | No shell file changed. Task proposal in section 6. | Separate, reviewed shell task. |
| D-06 Theme selection and customization | Separate flags, independent. Safe migration. | Implemented and tested; migration applied on development DBs | `allowTenantThemeSelection` column present; live policy flags gate `capabilities.themeSelection` / `themeCustomization`; Studio Defaults switches verified. | None for development. Production migration still forbidden. |
| D-07 Per-user overrides | Use the Host user-preference mechanism if suitable. Otherwise defer and stop advertising `allowUserOverride`. | Deferred by approved decision | The only Host mechanism is not suitable (section 4). API refuses `true`. UI shows a note. Capability reports false. | A generic per-user preference store, then re-enable. |
| D-08 Typography literals | Separate design-system task. Keep tokens. No protected or owner-modified CSS edits. | Deferred by approved decision | No protected typography file changed. Gate test unchanged. Task proposal in section 6. | Separate design-system task. |
| D-09 Dev DB migration | Apply to the shared development SaaS Management DB only after verification. | Applied and live-verified on development | Both migrations in `saas.__SaaSManagementMigrations` on `SaaSManagementDB` and `SaaSManagementDB_LiveVerify`; four system templates published on owner DB; LiveVerify exercised full catalogue workflow. | Production migration still forbidden without a separate owner decision. |
| D-10 Storage | Keep `saas.AdminExperienceApplicationPolicy`, rowversion, validated references, append-only audit. Tenant selection stays in `[platform].[AppConfiguration]`. | Implemented and tested | `AdminExperienceStorageTests`, `Tenant_selection_stays_in_the_tenant_configuration_under_one_key`. No generic config system added. | None. |

## 2. What changed

### D-01 Identity

Finding that shaped the design: SMP operator sign-in lives in EAOS.Host (opaque session tokens, roles `USER` and `ADMIN`, schema `smp_identity` in SaaSManagementDB). The SaaS Management host had no production authentication, only the development identity accessor. Building a second sign-in in the SaaS host would have been a second identity system. The decision says not to.

What was built, all additive:

- EAOS.Host `GET /api/v1/platform/identity/smp/session` now also returns `roles` (the operator's approved SMP roles). `IdentityAuthenticationService.SmpOperatorRoles` reads them through the existing role check. No table, role, or token format changed.
- SaaS host `AdminExperienceIdentity.cs`:
  - `IAdminExperienceIdentity` with three implementations: `DevelopmentAdminExperienceIdentity` (the existing development accessor plus the configured actor map), `SmpSessionAdminExperienceIdentity` (verifies the bearer token by calling the EAOS Host session endpoint), and `UnconfiguredAdminExperienceIdentity` (denies everything).
  - `AdminExperienceOperatorRoleMap`: `ADMIN` maps to `AdminExperienceAdministrator`, `USER` maps to `AdminExperienceConsumer`. Unknown claims map to nothing. A configured map may only name roles that exist.
  - `AdminExperienceIdentityComposition.Choose`: development identity only when the environment is Development and the development identity is enabled. Otherwise the SMP identity, and only if `AdminExperience:OwnerId` and an `https` (or loopback) `AdminExperience:SmpIdentity:HostUrl` are configured. Anything else denies.
- A route-group endpoint filter resolves the caller before any handler. 401 for no or invalid session, 503 `IDENTITY_NOT_CONFIGURED` when production identity is missing, 503 `IDENTITY_UNAVAILABLE` when the identity service cannot be reached. A body, query string, or header cannot name an actor or role (tested).
- Verified sessions are reused for `CacheSeconds` (default 15) so revocation takes effect within that time.
- `AdminExperience:Actors` is ignored outside development identity and a warning is logged.
- Studio sends the operator's bearer token (`smpAccessToken`, an additive export in `auth/SmpSignIn.tsx`). The development CORS policy now allows the `Authorization` header.

Limit: SMP identity has only `USER` and `ADMIN`. All SMP administrators therefore map to the Administrator role. Reviewer and Publisher granularity needs an SMP role expansion (N-02).

### D-02 Permission

`admin-experience.customize` was added to `PermissionCatalogue.All` (plugin id `access`), directly after the existing entries. The owner's GST permissions and the `gst` read mapping in `AuthorizationModel.cs` are intact. `AdminExperienceCustomizePermission` now names the new permission. Selection, customization, upgrade apply, and restore all require it. Reads still need membership only. The permission is not added to any fixture role. The development operator already receives every catalogue permission, so development stays usable.

### D-04 Separation of duties

`RequireSeparationOfDuties` is now optional. Outside Development it is always on, whatever the configuration says. In Development it follows configuration. Shared business logic has no identity assumption. It compares the submitter's actor id with the publisher's.

### D-06 Theme selection and customization

- New flag `allowTenantThemeSelection` (picking a theme). `allowTenantThemeCustomization` (typography scale, density, colors) is unchanged. Neither grants the other.
- Persistence: column `AllowTenantThemeSelection bit NOT NULL DEFAULT 0` plus a backfill for rows where customization was already allowed, so existing behavior is unchanged.
- Contract: a policy request without the new field keeps the single-flag meaning, so older clients behave as before. A client that sends both gets exactly what it sent.
- Validation: selection needs a default theme or an available theme.
- Runtime: the resolver and the tenant service gate theme choice by selection and overrides by customization. Template and treatment behavior is unchanged.
- Tenant state reports `capabilities.themeSelection` and `capabilities.themeCustomization`.
- UI: Studio Application Defaults has a separate "Tenants may choose a theme" switch. The tenant settings screen gates the theme picker and the customization fields separately.

### D-07 Deferral

`AdminRuntimeContract.UserOverrideSupported` is `false`. The policy API refuses `allowUserOverride: true` (422, field `allowUserOverride`). Stored values read as false. `capabilities.userOverride` is always false. The Studio switch was replaced by a note. The resolver user layer is untouched and still tested, so it will work when a store exists.

### D-10

No change to storage. Regression tests now pin it.

## 3. D-09 Development database: blocked before applying

Verification was read-only (`sqlcmd`, Windows authentication). Nothing was changed in any database.

| Check | Result |
|---|---|
| Active connection string | `appsettings.Development.json`: `Server=localhost\SQLEXPRESS2019;Database=SaaSManagementDB;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True`. No environment variable or user secret overrides it. Launch profile sets `ASPNETCORE_ENVIRONMENT=Development`. |
| Actual server | `SUJAN\SQLEXPRESS2019`, SQL Server 2019 Express (15.0.2000.5), login `Sujan\sujan`. A workstation instance. |
| Database | `SaaSManagementDB`, ONLINE, SIMPLE recovery, created 2026-12-10, owner `Sujan\sujan`. |
| Is it the intended shared development SaaS Management DB? | Consistent with it: it is the database named by the Development configuration, the running dev host (`dotnet run`, started 09:40) uses it, and the instance is local. It holds development data (4 tenants, 4 instances, 90 authentication sessions, 1 SMP user). The same instance also holds unrelated databases (`DCC_*`, `DruChi*`, `SolutionBooks`, `SSLRINDUSTRIES`, and others). Whether it is "shared" with other developers cannot be established from the database. |
| Current recoverable backup | **None.** `msdb.dbo.backupset` has no backup of `SaaSManagementDB`. |
| Migration history | `20261122054806_InitialAppConfiguration`, `20261205031520_AdminThemeCatalogue`, `20261208193000_ControlPlane`, `20261210120000_PlatformCatalogue`. `20261217031326_AdminExperienceCatalogue` and `20261217062825_AdminExperienceThemeSelection` are not applied. (`ControlPlane` and `PlatformCatalogue` are applied by another component that uses the same history table. EF ignores them.) |
| Additive and non-destructive | Yes. Generated SQL (`.runtime/admin-experience/AdminExperience-dev-migration-review.sql`) contains 4 `CREATE TABLE`, indexes, 2 triggers on the new tables, and 1 `ALTER TABLE ... ADD [AllowTenantThemeSelection]`. No `DROP`, `DELETE`, `TRUNCATE`, no reseed. The `Down` method drops only the new objects. |

Result: the backup check failed, so the migration was **not applied**, `PlatformOwnerId` and seeding were not newly configured, and the dev host was not restarted. (`appsettings.Development.json` already contains `DevelopmentIdentity:PlatformOwnerId=platform` and `AdminExperience:SeedSystemTemplates=true` from the earlier phase. They have no effect until the tables exist, because the seeder logs a failure and never stops the host. Seeding now runs only in the Development environment.)

Exact steps to finish D-09:

1. Take a full backup and confirm it is recoverable. For example:
   `BACKUP DATABASE [SaaSManagementDB] TO DISK = N'<backup folder>\SaaSManagementDB_pre_AdminExperience.bak' WITH COPY_ONLY, CHECKSUM, INIT;`
   then `RESTORE VERIFYONLY FROM DISK = N'<same file>' WITH CHECKSUM;` and confirm the row in `msdb.dbo.backupset`.
2. Confirm that `SUJAN\SQLEXPRESS2019` / `SaaSManagementDB` is the database that the team treats as the shared development database.
3. Stop the dev SaaS Management host (it locks its build output).
4. From `src/server`: `dotnet-ef database update --project EAOS.Infrastructure --context SaaSManagementDbContext` (global `dotnet-ef` 10.0.12, because the local tool manifest does not restore here).
5. Start the dev host. The seeder publishes the four layouts (`classic-sidebar`, `compact-sidebar`, `horizontal-navigation`, `workspace-layout`).
6. Verify `GET /api/v1/admin-experience/assets?type=templates` returns them, that `control.*`, `smp_identity.*`, and `saas.AppConfiguration*` row counts are unchanged (4 tenants, 2 AppConfiguration rows), and that a tenant runtime still falls back to the platform fallback when no policy exists.

The same migration chain, including the new column and the backfill, is applied and re-applied (idempotent) in the isolated test database by `ApiSqlFixture` and `Policy_migrations_are_idempotent_and_keep_existing_rows`.

## 4. D-07: why the Host preference mechanism is not suitable

The Host has one user-preference mechanism: `ListPreferenceStore` (`list-preferences.json`, keyed by user, instance, and entity). It is specific to list-view columns (`Validate(RuntimeEntity, ListViewPreference)`), it is a JSON file and not the tenant database, and it has no concurrency token. Storing Admin Experience choices there would bend a list-view store into a second, different subsystem. The decision says not to do that. So the capability is deferred.

Prerequisite for the follow-up: a generic per-user preference store with tenant and user scoping, ETag concurrency, and isolation tests. Then `UserOverrideSupported` can become true, the policy can accept the flag, the tenant state can report it, and the tenant application can pass the user layer to the resolver.

## 5. Tests

| Suite | Before this task | Now | Result |
|---|---|---|---|
| `EAOS.AppConfiguration.UnitTests` | 172 | 178 | all pass |
| `EAOS.SaaSManagement.ApiTests` (real SQL Server, isolated DB) | 22 | 35 | all pass |
| `EAOS.AppConfiguration.PersistenceTests` | 7 | 7 | all pass |
| `EAOS.Host.Tests` | 106 | 109 | all pass |
| `EAOS.Contracts.Tests` | 286 | 286 | all pass |
| `EAOS.ModulePlatform.Tests` | 40 | 40 | all pass |
| `EAOS.PluginPlatform.Tests` | 9 | 9 | all pass |
| `EAOS.Plugins.GST.Tests` | 29 | 29 | all pass |
| Application vitest | 118 | 120 | all pass |
| Studio vitest (`--maxWorkers=2`) | 396 tests, 4 failures | 396 tests, 4 failures | the same 4 pre-existing failures |
| `tsc --noEmit`, Studio and application | clean | clean | clean |

Baseline failures that are not regressions: the 4 Studio theme-builder tests (`theme-builder.test.tsx` x2, `theme-corrections.test.tsx` x1, `theme-workbench.test.tsx` x1), identical to the baseline before any Admin Experience change.

Test builds used `--artifacts-path .runtime/admin-experience/artifacts` because the owner's running dev hosts lock the normal build output. They were not stopped.

New coverage in this task:

- Production identity (SMP session faked): not configured, insecure address, unknown mapped role, missing/unknown/revoked session, session reuse window, unreachable identity service, claim to role mapping, spoofing through body/query/header, no-role operator, separation of duties forced on in production, seeding off outside development, SoD configurable in development, role map defaults.
- Tenant permission: viewer, role manager (`access.role.manage` only), explicit denial, permitted customizer, development operator.
- Default following and pinning, with explicit upgrade and ETag.
- Theme selection and customization in all four combinations, plus legacy request defaults and validation.
- User override deferral at API, capability, and resolver level.
- Storage layout and migration idempotency.
- SMP session roles.

Live browser + Host session verification completed 2026-12-17 (section 9). Vite production builds were not repeated (no build configuration changed; typechecks pass).

## 6. Separate task proposals

### P-1 Protected-shell task: sidebar width (D-05)

Record: the specification states a 264 px expanded sidebar. The repository has `sidebarExpanded: 200` in `ADMIN_SHELL_GEOMETRY` (collapsed 76, topbar 48, footer 28, right panel 320 all match). Proposed task: the owner confirms the value. If 264 is intended, one reviewed change updates `ADMIN_SHELL_GEOMETRY` and `universal-admin-shell.css` together, with the shell snapshot and layout tests updated in the same change. Requires protected-shell approval. Not started.

### P-2 Design-system task: literal font sizes (D-08)

Outstanding literals (they do not follow `typographyScale`; at scale 1.0 they render as today):

- `src/shared/frontend/ui/src/universal-admin-shell.css`: `font-size: 0.875rem` (x2), `16px`, `9px`. This file has uncommitted owner changes.
- `src/shared/frontend/ui/src/dialog.tsx`: `.eaos-dialog-title h2 { font-size: 1rem }`.
- `src/shared/frontend/ui/src/button.tsx`: `--eaos-button-text-*` fallbacks.

Proposed task: after the owner's CSS changes are committed, replace each literal with the matching `--eaos-role-*` token, add a regression test that asserts no literal remains, and keep scale 1.0 pixel-identical. The existing `admin-experience-typography.test.ts` already records the gaps. No file was changed for this.

### P-3 Per-user preference store (D-07 follow-up)

See section 4.

### P-4 SMP role expansion (N-02)

See `OWNER_APPROVAL_REQUIRED.md`.

## 7. Protected files and earlier uncommitted work

Files touched in this task, by timestamp and `git diff`: only Admin Experience files, the three Host identity/permission files listed below, `SaaSManagement.Host/Program.cs`, Studio `AdminExperienceScreens.tsx`, Studio `auth/SmpSignIn.tsx`, the shared `admin-experience` package, and tests.

- No protected file was changed: `UniversalAdminShell`, `resolveApplicationRuntime`, `AdminTopbar`, `AdminSidebar`, `AdminWorkspace`, `AdminRightPanel`, `AdminFooter`, layout ids and geometry, the navigation engine, `ThemeProvider`, canonical tokens, the typography renderer, `@eaos/ui/treatment`, the form engine, List View Engine, shared `DataTable`, DruChi Elements, shared controls, and `universal-admin-shell.css`.
- Owner-modified files edited, additively:
  - `AuthorizationModel.cs`: one added `Permit(...)` and a trailing comma. The owner's three `gst.*` permits and the `"gst" => "gst.read"` mapping are intact (verified in `git diff`).
  - `SmpSignIn.tsx` was not owner-modified. It is now modified by one added export.
- `CatalogueSeed.cs`, `OnboardingService.cs`, and the other owner-modified files were not edited.
- Tracked files modified by the earlier phase and again here (all additive): `SaaSManagement.Host/Program.cs` (registration rewritten for D-01 and D-04), `SaaSManagementDbContextModelSnapshot.cs` (regenerated for the new column, no removed lines), `IdentityAuthenticationService.cs` and `IdentityEndpoints.cs` (roles on the session, 15 lines), `SmpAuthorizationTests.cs` (3 lines).
- Existing test edited: `AdminExperienceApiTests.Catalogue_requires_a_trusted_identity_and_a_role` (my own earlier test). With no identity source at all the catalogue now answers 503 `IDENTITY_NOT_CONFIGURED` and no longer 401.
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` is a tracked generated file that `tsc` rewrites.

## 8. Deviations

- The identity bridge calls the EAOS Host session endpoint. That endpoint gained a `roles` field. The alternative, reading `smp_identity` directly from the SaaS host, would duplicate identity logic.
- Development identity with no actors and no SMP configuration now returns 503 instead of 401, so a missing identity source is visible and never looks like an anonymous request.
- `AdminExperience:SeedSystemTemplates` is ignored outside Development. Production will therefore have no seeded layouts until the owner decides how to publish them (N-03).

## 9. Live development integration verification (2026-12-17)

Re-verified after owner confirmation that catalogue migrations are on development `SaaSManagementDB`. Distinguish **live integration** from unit/mocked suites (ApiTests AdminExperience 24, Host AdminExperience 6, application AE vitest 31, Studio AE screens 5; theme-builder baseline 4 failures unchanged).

| Decision / area | Live result |
|---|---|
| D-01 SMP-session identity | PASS against real EAOS.Host on 5100 (and owner 5000 login); Studio forwards bearer to 5101; ADMIN/USER mapping; 401/503 paths; Actors ignored outside development identity |
| D-02 `admin-experience.customize` | PASS via opaque bearer memberships and prior `X-EAOS-Development-User` matrix: read without customize; write denied for viewer / role-manager; customizer allowed |
| D-03 default-following / pin | PASS: restore → `application-default`; pin → `tenant`; upgrade preview/apply on pinned older theme version |
| D-04 SoD | PASS: Studio SoD alert for same submitter; second admin `lv.liveadmin2` published `lv-browser-check` 1.0.0 (Platform scope) |
| D-06 theme selection vs customization | PASS: policy switches in Studio Defaults; capabilities flip with flags; contrast validation rejects weak primary overrides |
| D-09 migration | PASS on `SaaSManagementDB` and `SaaSManagementDB_LiveVerify`; four system templates on owner DB; LiveVerify holds LV exercise assets |
| D-10 storage keys | PASS: policy table + tenant `admin.experience.selection` AppConfiguration row |
| Studio browser | PASS on 5190 for Templates/Themes/Treatments/Publication/Defaults/Audit; Theme Designer still local-save |
| Runtime | PASS at Host AE resolution; **N-06**: LiveVerify tenant SPA (5191→5100) Login → AE panel → select → save → refresh → restore with opaque bearer |
| N-06 opaque bearer | PASS: `RequestIdentity` validates via `FindAccessSession`; Host opaque tests 7/7; live bearer matrix + SPA journey |
| Outstanding | N-02..N-05; D-07 deferred |

N-06 code: `FindAccessSession`, `TryBindOpaqueTenantAccess`, AE client `Authorization` from `readIdentityAccess`, WebEntry AE settings. No commit/push/deploy. Owner hosts and uncommitted owner changes preserved.
