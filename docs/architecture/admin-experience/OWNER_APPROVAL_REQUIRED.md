# Owner Approval Register: Admin Experience

D-01 to D-10 are owner-approved, as recommended. They are not requested again. The authorization does not permit production migration, commits, pushes, deployments, or unapproved protected-shell or design-system changes.

Implementation status and evidence for each decision are in `AdminExperienceApprovedDecisionsImplementationReport.md`.

## Approved decisions

| Id | Decision (approved as recommended) | Status |
|---|---|---|
| D-01 | Production identity comes from authenticated SMP operator claims through the existing identity pipeline. The configured actor map is development only. Missing configuration denies access. | Implemented; unit/API tested; live-verified against real EAOS.Host SMP sessions |
| D-02 | New tenant permission `admin-experience.customize`. Not implied by `access.role.manage`. | Implemented and tested |
| D-03 | Tenants without a selection follow the application default. Explicit selections stay pinned. | Implemented and tested |
| D-04 | Separation of duties is on in production. Development follows configuration. | Implemented and tested |
| D-05 | Do not change shell geometry. 200 versus 264 is a separate protected-shell task. | Deferred by approved decision (separate task) |
| D-06 | Theme selection (`allowTenantThemeSelection`) and customization (`allowTenantThemeCustomization`) are separate flags. | Implemented and tested |
| D-07 | Per-user overrides use the Host user-preference mechanism if suitable. Otherwise defer. The Host has no suitable mechanism. | Deferred by approved decision |
| D-08 | Literal font sizes are a separate design-system task. | Deferred by approved decision (separate task) |
| D-09 | Apply the migration to the shared development SaaS Management DB after verification. | Applied to development `SaaSManagementDB` after backups; live-verified 2026-12-17 |
| D-10 | Keep `saas.AdminExperienceApplicationPolicy` and the tenant key `admin.experience.selection`. | Implemented and tested |

D-05 and D-08 stay isolated as separate tasks. Their proposals are in section 6 of the implementation report. They touch protected or owner-modified files (`ADMIN_SHELL_GEOMETRY`, `universal-admin-shell.css`, `dialog.tsx`, `button.tsx`) and need a separate approval to start.

## New decisions and actions

These came up while implementing the approved decisions. They are not repeats.

### N-01 Backup before the development migration (owner action) — closed for development

- Status: closed for the shared development database. Migrations `20261217031326_AdminExperienceCatalogue` and `20261217062825_AdminExperienceThemeSelection` are present in `saas.__SaaSManagementMigrations` on both `SaaSManagementDB` and `SaaSManagementDB_LiveVerify`. Columns include `AllowTenantThemeSelection`. Owner DB publishes the four system templates; LiveVerify DB also holds LV exercise assets. Live re-verification 2026-12-17 used isolated hosts (5100/5101/5190) so owner processes on 5000/5088/517x were not stopped.
- Remaining: production migration is still forbidden without a separate owner decision.

### N-06 Tenant AE bearer bridge — closed

- Status: closed. `RequestIdentity.ResolveBearer` accepts the existing EAOS tenant opaque access token from `IdentityAuthenticationService` (local hashed SQL session lookup via `FindAccessSession`). No second login, token format, or identity store. User id comes from the validated session; tenant membership and `admin-experience.customize` still come from access-control.
- Live evidence (2026-12-17, LiveVerify Host 5100 + SPA 5191 → 5100): real login `dev.commerce.silver@example.com` → opaque bearer → AE GET/PUT/upgrade/restore; invalid/unknown/revoked → 401; read-only membership → PUT 403; cross-instance host → 401; spoofing headers/query → 400. Browser journey on `commerce-344ff2e6.commerce.localhost:5191`: Login → Admin experience panel → select Classic Sidebar → Save → refresh (persisted) → Restore application defaults (compact-sidebar). Primary proof used bearer, not `X-EAOS-Development-User`.
- Tests: `AdminExperienceOpaqueIdentityTests` 7/7 (integration, real SQL sessions); Host AE+identity regression 17/17; application AE/entry/authorization vitest 46/46. Theme-builder baseline unchanged (4 failed / 28 passed).
- Affects: `IdentityIntegration.cs` / `RequestIdentity`, `IdentityAuthenticationService.FindAccessSession`, tenant AE client headers in `use-tenant-admin-experience.ts`, WebEntry AE settings surface.

### N-02 SMP role granularity

- Question: SMP identity has only `USER` and `ADMIN` (the approved roles). Every `ADMIN` maps to the catalogue Administrator role, which can draft, submit, validate, publish, retire, and configure. The Reviewer, Publisher, and Auditor roles cannot be assigned to an SMP operator.
- Recommended: keep it for now. Separation of duties still works with two distinct ADMIN operators. Add dedicated SMP roles in a later identity change if the team needs finer duties.
- Alternatives: add SMP roles now (changes identity tables and the approved role set).
- Affects: `smp_identity` roles, `AdminExperienceOperatorRoleMap`.

### N-03 How the four layout templates reach production

- Question: seeding system templates now runs only in the Development environment, as decided. Production starts with an empty catalogue. Who publishes the four layouts there (`classic-sidebar`, `compact-sidebar`, `horizontal-navigation`, `workspace-layout`), and how?
- Recommended: an explicit one-time, audited publication by a production Administrator through the Studio screens, or a reviewed deployment step.
- Until decided, production applications use the platform fallback.

### N-04 Production configuration values

- Needed before the catalogue is usable in production: `AdminExperience:OwnerId`, `AdminExperience:SmpIdentity:HostUrl` (https), and CORS for the Studio origin with the `Authorization` header. The development CORS policy now allows `Authorization`. A production policy is a deployment decision and is not configured here.
- Without them the catalogue stays closed (503 `IDENTITY_NOT_CONFIGURED`).

### N-05 Who receives `admin-experience.customize`

- Question: which tenant roles should hold the new permission by default? Today no role receives it automatically except the development operator. Tenant administrators with only `access.role.manage` can no longer customize.
- Recommended: add it to the tenant administrator role template in the next catalogue change that touches role templates, after the owner's GST changes to `CatalogueSeed.cs` are committed.
- Until then tenant owners assign it through the existing role assignment.
