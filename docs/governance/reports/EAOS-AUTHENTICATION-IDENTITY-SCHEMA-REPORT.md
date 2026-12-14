# EAOS Authentication — Identity Schema

**Date:** 2026-12-09  
**Slice:** Foundational identity schema  
**Status:** Implemented — Pending Verification  
**Not accepted.** Login, password policy, tokens, recovery, and business roles were not part of this approval.

## 1. What was implemented

Each application instance receives an additive ASP.NET Core Identity table set in its own SQL Server database, schema `identity`. SMP identity uses a different schema, `smp_identity`, and that script refuses a tenant application database. A tenant script refuses the SMP database.

User ids are strings of the form `user-` plus 16 hexadecimal characters. Tenant ids and instance ids remain the existing strings and are columns on the tenant `AspNetUsers` row. They are not converted to GUIDs. The SMP user table has no tenant or instance columns.

Password hashes are produced and checked with `PasswordHasher<IdentityUser>`. No password complexity, length, or lockout threshold was configured. `LockoutEnabled` is stored as false. No role rows, invitation accounts, login route, or login component were added.

Provisioning calls `EnsureTenantIdentity` after `EnsurePlatform` and before plugin migrations, including when an existing instance is upgraded. The migration id is `20261209185000_IdentityStore`. A second call does not insert another history row and does not change an existing password, because this slice never writes a password during provisioning.

The live `SaaSManagementDB` was not modified. SMP schema creation runs only when that method is called for `SaaSManagementDB` or for an isolated database whose name ends in `_SmpIdentity`.

## 2. Tables

Both schemas contain the standard Identity string-key tables: `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, and `AspNetRoleClaims`.

Tenant `AspNetUsers` also has `TenantId nvarchar(64)` and `InstanceId nvarchar(64)`. Verification requires both columns to match the boundary that opened that database. A copied username or the same `user-` id in another database does not satisfy that check.

Username uniqueness is the Identity unique index on `NormalizedUserName` inside that schema. It does not extend across databases.

## 3. Files

- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.Identity.cs` — schema, hash, and verify.
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.cs` — class is now partial.
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs` — provisioning calls the tenant ensure.
- `tests/server/EAOS.Host.Tests/IdentityBoundaryTests.cs` — provisioning and isolation tests.

No existing credential file was edited. No database was dropped except the `EAOSIT` databases created by the tests.

## 4. Tests

Release configuration, so the running Debug host was not locked.

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~IdentityBoundaryTests" --nologo
Passed! Failed: 0, Passed: 2, Skipped: 0, Total: 2, Duration: 11 s
```

The isolation test uses one username and one string user id in Commerce instance A, Commerce instance B, Academic, and an SMP test database. Commerce A's password verifies only against Commerce A and only with Commerce A's tenant and instance ids. The other three boundaries reject it. Each boundary still verifies its own password.

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~TenantSqlDatabaseTests|FullyQualifiedName~TenantProvisioningTests|FullyQualifiedName~ApplicationLaunchTests" --nologo
Passed! Failed: 0, Passed: 10, Skipped: 0, Total: 10, Duration: 17 s
```

The pre-existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 remains.

## 5. Security controls in this slice

- One database per instance, selected by the existing name allocator.
- Verification SQL is bound to that database, schema, tenant id, and instance id.
- SMP and tenant schemas cannot be created in each other's databases.
- Passwords are hashed before insert. The tests do not assert on the hash text, and provisioning does not write one.
- Failed verification and a missing user both return false from the verifier.

## 6. Limits

- There is no login API and no shared login component.
- No password policy, lockout enforcement, email confirmation, reset delivery, MFA, or refresh token.
- No `ChangePasswordAtFirstLogin` column.
- No roles were seeded.
- SMP tables are not applied to the live control-plane database until `EnsureSmpIdentity` is called for it.
- Existing OTP users in `access-control.json` were not copied and were not given passwords.
- Native shells were not tested.

## 7. Git

Branch `feature/EAOS-PRODUCT-001`. HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. No commit or push.

## 8. Next owner decision

The next slice still needs approval for the Login Component Kit, the authentication route contract, password policy numbers, and token rules. Those were not started.
