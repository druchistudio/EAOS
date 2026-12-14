# EAOS-IDENTITY-001 Repository Assessment

**Date:** 2026-12-09  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f6672cefe90da2a97ef45fcf8d0e581330`  
**Result:** Inspection complete. The shared ASP.NET Core Identity host is not present in this repository. The historical host cannot be applied as-is.

The governance specification is already in the repository at `docs/governance/EAOS-Identity-Role-Authorization-and-Shared-Login-Kit.md`. A second copy was not created.

## Existing identity projects and responsibilities

This repository does not contain `EAOS.Identity`, `DruChi.Platform/DruChi.Identity`, or `DruChiIdentityDbContext`.

The active identity implementation is inside `EAOS.Host`:

| Area | Responsibility |
|---|---|
| `OnboardingService.Discovery.cs` | Email/mobile OTP discovery, bearer session, web workspace open |
| `OnboardingService.Authorization.cs` | JSON access file: users, roles, memberships, sessions, permission evaluation |
| `OnboardingService.Identity.cs` | Session start/end for an already authenticated actor |
| `IdentityIntegration.cs` | Optional OIDC JWT validation. Authority and audience are empty |
| `AuthorizationModel.cs` | Deny-by-default permission catalogue and entitlement snapshot |
| `TenantSqlDatabase.cs` | SQL Server application database, `platform` schema, migration history |

`src/shared/frontend/identity-ui-kit` exports only the package name. It has no login component.

The historical host exists only in the reference tree `DruChi EAOS Ref`, not in this solution:

- `DruChi.EAOS.Runtime/src/EAOS.Identity`
- `DruChi.Platform/DruChi.Identity`
- `DruChiIdentityDbContext`

That host depends on `EAOS.Core`, `EAOS.Configuration`, `EAOS.Security`, and `EAOS.Persistence`, which are also absent here.

## ASP.NET Core Identity

Not installed or configured in this repository. No `AddIdentity`, `IdentityDbContext`, or `AspNetUsers` usage was found.

`EAOS.Infrastructure` references `Microsoft.EntityFrameworkCore.SqlServer` 10.0.15 for other persistence. The reference identity host uses `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.12 and Npgsql, not the SQL Server tenant databases used here.

## User and role entities

Active store, `access-control.json` schema version 2:

- `AccessUser`: id, display name, issuer, subject, normalized email, normalized mobile. No username and no password hash.
- `AccessRole`: id, name, tenant, application, instance, permissions.
- `AccessMembership`: user, tenant, application, instance, status, role ids, grants, denials.

Reference entities, not compiled in this solution:

- `DruChiIdentityUser` / `DruChiIdentityRole` extend ASP.NET Core Identity with a `Guid` tenant id.
- Refresh tokens, administrator invitations, business profile, and configuration tables live in the same context.

## Database schema and migrations

Active application databases are SQL Server databases created by `TenantSqlDatabase`. Tables include `platform.MigrationHistory`, `platform.SchemaOwner`, and `platform.AppConfiguration`. There is no identity table and no EF identity migration.

Reference migrations are PostgreSQL EF migrations (`InitialIdentity`, business profile, administrator invitation). ADR-0015 in the reference tree says databases whose history is not `eaos_initial_migration` are refused. Applying those migrations to the current SQL Server databases would target the wrong provider and the wrong migration owner.

## Login and password

The web instance host renders `AccountDiscovery`: email or mobile, then OTP. There is no username/password login endpoint.

OTP codes are 6 digits, stored as SHA-256 of `challengeId:code`, with a 5-minute expiry and 5 attempts. That hash is not a password hash.

The reference `Pbkdf2PasswordHasher` and `EaosIdentitySeeder` are not in this solution. The historical seeder also sets a password from configuration and, on retry, resets a password that does not match. It substitutes mobile `9999999999` when none is supplied. That behavior violates this specification and must not be imported.

No live user has a password. `dev-operator` has null email and mobile. No credential was created during this inspection.

## Tokens and sessions

OTP success returns one raw bearer token in JSON. Only its SHA-256 is stored. Lifetime is 12 hours. `POST /api/v1/platform/onboarding/web/session` requires that bearer, re-resolves the host, and checks membership. Tokens are not placed in query strings.

There is no refresh-token table in the active host. The reference host has `druchi_identity_refresh_tokens` and a `DruChiBearer` scheme. Those are not wired here.

OIDC validation exists and is not configured.

## Authorization and permissions

`AuthorizationEvaluator` denies unauthenticated callers and missing permissions. Membership is instance-scoped. Plugin entitlements are a separate snapshot. The earlier launch-pad review recorded that workspace open checks membership, application, lifecycle, and paid checkout, and does not evaluate every plugin permission.

Existing permission identifiers are unprefixed catalogue ids, including `sales.read`, `sales.order.create`, `inventory.read`, `inventory.adjust`, `purchase.order.create`, `accounts.read`, and `class.read`. The specification examples `commerce.sales.read` and `academic.admissions.manage` are not in `PermissionCatalogue`. Academic permissions that exist are `class.read`, `class.create`, and `class.update`.

## Shared login component

No shared login component exists. `@eaos/ui` provides `Button`, `Input` (`type="password"`), `Label`, and `ErrorMessage`. `Input` has no password-visibility control. Commerce and Academic are one web application selected by host and port. SMP is a separate employee application. None of them has a local username/password login component.

## Missing capabilities

- ASP.NET Core Identity user, role, claim, token, lockout, and MFA stores.
- Username/password login, email confirmation, and password reset.
- Invitation-only initial administrators.
- Baseline roles `SuperAdmin`, `Admin`, and `User` in each application database.
- Commerce and Academic business-role seeds.
- Role-to-permission maps that use the existing permission ids.
- Shared Login Component Kit and its Commerce, Academic, and SMP adapters.
- Web instance host showing that kit instead of email/mobile discovery.

Desktop/Mobile OTP discovery does exist and must stay.

## Migration and compatibility risks

1. **ADR identifiers differ.** In this repository, ADR-0006 is “Desktop shell — Tauri 2” and ADR-0015 is “Local-first persistence — SQLite”. The specification’s ADR-0006 and ADR-0015 are the reference decisions “Application-Owned Identity” and “Platform-Hosted Application Identity”. Those reference documents were inspected. They are not the accepted rows in `docs/architecture/EAOS-ARCHITECTURE-DECISION-REGISTER.md`.
2. **Identifier type.** Reference identity uses `Guid` tenant ids. This host uses string ids such as `tenant-11306bd2` and `commerce-e70f1bdd`.
3. **Database provider.** Reference migrations are PostgreSQL. Live tenant databases are SQL Server under `TenantSqlDatabase`.
4. **Route model.** Reference login routes are `/api/v1/apps/{applicationId}/tenants/{tenantId}/auth/*`. This host resolves the instance from the trusted hostname and must not accept a browser-supplied tenant or database as authority.
5. **Competing stores.** Replacing the JSON access file would remove OTP sessions and memberships. Keeping both without a cutover would create the second identity store the specification forbids.
6. **Historical seeder.** Importing it would invent a mobile number and reset passwords on retry.
7. **Permission names.** Mapping every business role onto the specification’s example permission strings would invent identifiers the backend does not enforce.

## Recommended implementation sequence

Do not copy the reference projects or run their migrations.

1. Owner confirms that the reference ADR-0006/ADR-0015 identity decisions govern this repository even though the local ADR register uses those numbers for other decisions.
2. Add an additive SQL Server identity schema through `TenantSqlDatabase`, using string tenant and instance ids. Use ASP.NET Core Identity’s `PasswordHasher`, user manager, and token providers. Do not add a custom password table or a PostgreSQL migration.
3. Seed baseline roles and two invitation accounts only when trusted onboarding contacts exist. Do not set a password. Do not modify existing JSON users.
4. Seed business roles per application, with permission claims limited to identifiers already in `PermissionCatalogue`. Report Academic permissions that do not exist instead of inventing them.
5. Add the login API on the shared host, authorized by the resolved hostname, and keep OTP endpoints for Desktop/Mobile.
6. Add one Login Component Kit in `@eaos/identity-ui-kit`, built from `@eaos/ui`, and use it from the web instance host. SMP gets the same component with a separate adapter, not a shared user store.
7. Only after that cutover is tested, retire duplicate credential storage. Until then, do not delete `access-control.json`.
