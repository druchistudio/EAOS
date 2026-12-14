# EAOS Authentication — Identity Application Services

**Date:** 2026-12-09  
**Status:** Verified — Ready for Owner Review  
**Not accepted.**

## 1. Implementation summary

Identity administration now goes through one platform service, `IdentityApplicationService`, in `EAOS.Host`. Commerce, Academic, and SMP do not have their own identity implementations. The service opens only the database selected for the trusted boundary. It does not issue sessions or tokens, and it does not add a login route or a login screen.

Production password creation and change stay disabled. The host registers `IdentityPasswordGate.NotConfigured`. Automated tests use a separate gate that only rejects a blank password. That gate is not a password policy.

## 2. Existing identity schema reused

The schema report matches the code that was inspected. There is no EF `DbContext` and no `AspNetUsers` entity class. Tables are created with T-SQL in `TenantSqlDatabase`, schema `identity` for an instance database and schema `smp_identity` for SMP. User ids are strings. Tenant and instance ids are the existing strings. `PasswordHasher<IdentityUser>` was already used.

The report and the tables did not contain `ChangePasswordAtFirstLogin` or an active flag. Those two columns were added. Password hashes were not rewritten.

Application id is carried on the trusted scope. It was not copied onto the user row, because the database is already one application instance.

## 3. Identity boundary resolution

`IdentityBoundaryResolver` builds the tenant database name with `TenantDatabaseNames.Create` from the server prefix, application code, tenant id, and instance id. It does not accept a database name or connection string. The database must already exist and already contain `identity.AspNetUsers`. Otherwise the call fails closed.

`OpenTenant` allows only `commerce` and `academy`. `smp` and a missing instance are rejected. `OpenSmp` allows only `SaaSManagementDB` or a server-configured `EAOSIT…_SmpIdentity` database, and only when `smp_identity.AspNetUsers` exists.

The resolver does not store the last scope. Each operation receives the scope for that call and opens its own SQL connection. Tenant methods reject an SMP scope. SMP methods reject a tenant scope.

## 4. User model changes

Additive migration `20261209211000_IdentityAccountState` adds:

| Column | Type | Default |
|---|---|---|
| `ChangePasswordAtFirstLogin` | `bit NOT NULL` | `0` |
| `IsActive` | `bit NOT NULL` | `1` |

The same columns are included in the create-table script for a new database, and added with `COL_LENGTH` checks for a database that already has the first identity migration. SMP receives the same columns through its own idempotent script. It does not use the tenant migration history table.

`IdentityUserAccount` returns the user id, username, email, phone, active flag, forced-change flag, application code, and, for a tenant, the tenant and instance ids. It has no password hash.

## 5. Application service interfaces

Registered in `Program.cs` as scoped services, each constructed for that scope from the server database options:

- `IdentityBoundaryResolver`
- `IdentityApplicationService` with `IdentityPasswordGate.NotConfigured`

Tenant operations: create, find by id, find by username, username availability, update email and phone, activate, deactivate.

SMP operations: create, find by username, verify password.

There is one service implementation. The tenant and SMP methods are guards over it, not Commerce or Academic copies.

## 6. Password management

Initial password, change, and administrator reset all go through `PasswordHasher<IdentityUser>`. Verification uses the same hasher and the boundary's database, schema, and tenant/instance columns.

A wrong current password does not change the hash. A successful change replaces the hash and rotates the security stamp. The service DTO never includes the hash. A direct column comparison confirms the plaintext password is not stored.

Administrator reset is `ResetTenantPassword`. It is not an HTTP endpoint and it does not send email or SMS.

Until an approved policy is configured, create, change, and reset throw `password-policy-required`.

## 7. ChangePasswordAtFirstLogin

The column defaults to false. An administrator with `access.membership.manage` can set or clear it. A caller without that permission is rejected.

`ChangeTenantPassword` clears the flag only in the same `UPDATE` that stores the new hash. A failed verification rolls the transaction back and leaves the flag set. The flag on the same string user id in another instance is unchanged.

No normal session is issued after the change.

## 8. Administrative authorization

Create, profile update, activation, password reset, and forced-change configuration call `AuthorizationEvaluator` for the existing permission `access.membership.manage`.

No new permission id was added. The catalogue has no separate ids for password reset or forced password change, so those operations use the membership permission and the difference is the service method. Role assignment was not added. A `SuperAdmin` role was not created.

An administrator is still limited to the scope passed into the call. A user id that exists only in another database is not found.

## 9. Database migrations

| Migration | Where |
|---|---|
| `20261209185000_IdentityStore` | Unchanged first identity schema. |
| `20261209211000_IdentityAccountState` | Adds the two account columns in the tenant database and records platform migration history. |

Both are additive. Provisioning still calls `EnsureTenantIdentity`, which now applies the account-state migration when the first migration is already recorded. Existing password hashes are not selected or updated by either migration.

The live `SaaSManagementDB` was not modified.

## 10. Files created and modified

- `src/server/EAOS.Host/PlatformFoundation/IdentityApplicationService.cs` — resolver, service, and password gate.
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.IdentityUsers.cs` — boundary-scoped user SQL.
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.Identity.cs` — account-state columns.
- `src/server/EAOS.Host/PlatformFoundation/TenantDatabaseOptions.cs` — optional server SMP database name.
- `src/server/EAOS.Host/Program.cs` — scoped registration.
- `tests/server/EAOS.Host.Tests/IdentityApplicationServiceTests.cs` — service tests.

## 11. Automated tests

Release configuration.

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~IdentityApplicationServiceTests|FullyQualifiedName~IdentityBoundaryTests|FullyQualifiedName~TenantSqlDatabaseTests|FullyQualifiedName~TenantProvisioningTests|FullyQualifiedName~ApplicationLaunchTests" --nologo
Passed! Failed: 0, Passed: 14, Skipped: 0, Total: 14, Duration: 52 s
```

That run includes the two new service tests, the two existing identity-boundary tests, and the requested tenant SQL, provisioning, and application-launch tests. No existing test was removed or weakened.

The pre-existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 remains.

## 12. Cross-boundary security verification

The service tests created the same username and the same string user id in Commerce A, Commerce B, and an SMP test database.

- Lookup in A returned A's email, not B's.
- A's password verified only in A.
- B and SMP rejected A's password and still verified their own.
- A profile change and a deactivation in A did not change B.
- The forced-change flag set in A stayed false in B.
- A tenant create against the SMP scope was rejected, and an SMP create against the Commerce scope was rejected.
- A missing application, an unknown application, and a missing database failed closed.
- Parallel creates on two instances did not exchange users.

## 13. Known limitations

- No login UI, login endpoint, JWT, refresh token, or signing key.
- No password policy is approved, so production create, change, and reset are disabled.
- No email or SMS recovery.
- No business-role catalogue and no `SuperAdmin` role.
- OTP discovery and product-root registration were not changed.
- SMP tables are still not applied to the live control-plane database until `EnsureSmpIdentity` is called for it.
- Lockout thresholds remain unset. `LockoutEnabled` stays false.

## 14. Unresolved owner decisions

- Approve password policy values before production password create, change, or reset is enabled.
- Decide whether password reset and forced password change need permission ids other than `access.membership.manage`.
- Approve the login route and the shared Login Component Kit in a later task.
- Decide whether a `SuperAdmin` role exists.

## 15. Git

Branch `feature/EAOS-PRODUCT-001`. HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. No commit or push. Existing uncommitted work was left in place.
