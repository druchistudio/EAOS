# EAOS-IMPLEMENTATION-023 — Application Instance Membership & Provisioning Authorization Fix

**Task ID:** EAOS-IMPLEMENTATION-023  
**Date:** 2026-12-18  
**Final status:** Implemented — Pending Owner Live Review  
**Git:** No commit or push was performed.

---

## A. Executive Summary

| Item | Detail |
|---|---|
| Original error | `This user has no membership for the application.` (`MembershipDenied`) after successful password login on `http://commerce-186bd46b.localhost:5174/` |
| Root cause | Application provisioning created the tenant database and `identity` schema, but never created an `access-control.json` membership whose `UserId` matched the SQL `AspNetUsers.Id`. Opaque login binds `AccessActor.UserId` to the SQL user id; `DemandInstance` then rejected the actor because that id was absent from the access file. |
| Implemented correction | Idempotent initial-administrator provisioning now creates/reuses the tenant identity account and an Active application membership with catalogue permissions. Existing email-as-username accounts are reused without rename or password reset. `commerce-186bd46b` was remediated safely. |
| Final status | Implemented — Pending Owner Live Review |

---

## B. Root Cause Analysis

### Exact error source

Primary throw site for the reported browser failure after opaque login:

- Class: `OnboardingService`
- Method: `DemandInstance` in `OnboardingService.Authorization.cs`
- Condition: authenticated actor whose `UserId` is missing from `access-control.json` users
- HTTP: 404 `MembershipDenied`
- Message: `This user has no membership for the application.`

Related throw sites with the same message:

| Location | Condition |
|---|---|
| `OnboardingService.Profile` | Access-file user missing |
| `OnboardingService.EffectiveAccess` | Membership missing for user/instance |
| `OnboardingService.AuthorizeWorkspace` | Membership missing or inactive |
| `AuthorizationEvaluator.MembershipDecision` | Stored status literally `Unknown` |

### Failing authorization condition

1. Host `commerce-186bd46b.localhost:5174` resolved correctly to instance `commerce-186bd46b`, tenant `tenant-1de32389`, application `commerce`.
2. Password login validated against `EAOS_commerce_tenant1de32389_commerce186bd46b.identity.AspNetUsers`.
3. Opaque bearer bound `AccessActor.UserId = user-8580d8a77fd84ecc`.
4. Runtime metadata called `DemandInstance`.
5. `access-control.json` contained only `dev-operator` memberships for that instance.
6. SQL `Admin` role was not consulted by application membership authorization (by design).

### Defect origin

Provisioning gap, not hostname resolution and not plugin entitlement:

- `PrepareDatabase` / `ProvisionHoldingLock` created the database and identity schema.
- Roles `Admin` / `User` were seeded with no users.
- `--provision-development-identities` could create a SQL administrator, but used the email as username and never wrote application membership.
- Login succeeded; membership authorization failed.

---

## C. Architecture Changes

### Provisioning

- After successful database preparation and plugin activation, provisioning calls `EnsureInitialApplicationAdministratorLocked`.
- Ready-instance reprovision and `Launch` also call the same ensure path (idempotent remediation).

### Administrator identity

- New shared helpers:
  - `ApplicationAdministratorIdentity` — username `Admin`, issuer `eaos-identity`, password env resolution
  - `TenantSqlDatabase.EnsureInitialTenantAdministrator` — create/reuse logic
- New accounts: `UserName = Admin`, `Email = registered AdminEmail`, SQL role `Admin` (+ baseline `User`), `ChangePasswordAtFirstLogin = true` on create.
- Existing accounts matched by username `Admin` or registered email are reused. Username is never silently renamed. Password is never reset.

### Membership

- Access-file user id equals the SQL identity user id (required for opaque login).
- Active membership with role `role-application-admin-{instanceId}` holding the full `PermissionCatalogue`.
- Existing Active memberships are preserved; inactive memberships are not silently reactivated.

### Authorization

- No weakening of `DemandInstance`.
- No SMP/application identity equivalence.
- Failure was fixed by supplying the missing membership record with the correct SQL user id.

### Tenant/application resolution

- Unchanged. Existing hostname / forwarded-host / port rewrite behavior retained.

---

## D. Initial Administrator Implementation

| Property | Behavior |
|---|---|
| Username | `Admin` for newly created accounts |
| Email | Registered tenant `AdminEmail` |
| Role (SQL) | `Admin` and baseline `User` |
| Role (application membership) | Application administrator role with catalogue permissions |
| Identity scope | Per-instance tenant database schema `identity` |
| Membership | Active `AccessMembership` for the instance |
| Idempotency | Re-run preserves identity, password, and existing membership status |
| Password | From `EAOS_INITIAL_ADMIN_PASSWORD` or `EAOS_DEV_TENANT_PASSWORD` when creating a new account; never overwritten on reuse |
| Existing email-username accounts | Reused as-is; membership created against their SQL id |

`DevelopmentIdentityProvisioner` now targets username `Admin` with email stored separately, and optionally ensures memberships when an `OnboardingService` is supplied.

CLI additions:

- `--provision-development-identities` also ensures memberships.
- `--remediate-application-administrators` runs the ensure path for completed Commerce/Academy instances without recreating databases.

---

## E. Files Changed

### Added

| File | Purpose |
|---|---|
| `src/server/EAOS.Host/PlatformFoundation/ApplicationAdministratorIdentity.cs` | Constants and password resolution for the initial administrator |
| `src/server/EAOS.Host/PlatformFoundation/OnboardingService.AdministratorProvisioning.cs` | Idempotent identity + membership ensure API |
| `tests/server/EAOS.Host.Tests/ApplicationAdministratorProvisioningTests.cs` | Provisioning, authorization, isolation, and remediation tests |
| `docs/architecture/identity/EAOS-IMPLEMENTATION-023-Application-Instance-Membership-Provisioning-Authorization-Fix.md` | This report |

### Modified

| File | Purpose |
|---|---|
| `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.IdentityUsers.cs` | `EnsureInitialTenantAdministrator`, `FindIdentityUserByEmail` |
| `src/server/EAOS.Host/PlatformFoundation/DevelopmentIdentityProvisioner.cs` | Username `Admin`; membership ensure integration |
| `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs` | Call ensure after provision / launch |
| `src/server/EAOS.Host/Program.cs` | Membership wiring for identity provisioner; remediation CLI |
| `tests/server/EAOS.Host.Tests/DevelopmentIdentityProvisionerTests.cs` | Assert `Admin` username with separate email |

---

## F. Database Changes

- No schema migrations were added.
- No destructive SQL was executed.
- Remediation wrote only access-control membership/user/role records and assigned existing SQL `Admin`/`User` roles when needed.
- Existing `AspNetUsers` rows, password hashes, usernames, and tenant data were preserved.

---

## G. Testing Results

### Automated tests executed

| Suite | Result |
|---|---|
| `ApplicationAdministratorProvisioningTests` (4) | Passed |
| `DevelopmentIdentityProvisionerTests` (3) | Passed |
| `TenantProvisioningTests` + `AuthorizationTests` + `ApplicationLaunchTests` (11) | Passed |

Total in this run: **18 passed, 0 failed**.

Covered behaviors:

- New provision creates username `Admin`, email separate, membership Active
- Reprovision preserves password and membership
- Cross-instance isolation (Commerce A / Commerce B / Academic A)
- Missing membership denied
- Suspended membership denied and not silently reactivated
- Email-as-username legacy account reused without rename

### Live Commerce validation

| Check | Result |
|---|---|
| Host resolve `commerce-186bd46b.localhost:5174` | Resolved to `commerce-186bd46b` / `tenant-1de32389` / `commerce` / available |
| Membership for SQL user `user-8580d8a77fd84ecc` | Active membership created |
| Runtime metadata authorized for that user | HTTP 200; plugins include `product-catalogue`, `inventory`, `purchase`, `sales` |
| Unknown user | HTTP 404 `MembershipDenied` |
| Password login with documented initial password | Failed (`invalid-credentials`) — account already completed first-login password change (`ChangePasswordAtFirstLogin = 0`); current password is not known to this session and was not reset |

Live authorization for the remediated principal was validated against the running host using the development identity subject equal to the SQL user id (same id opaque login would bind). Full browser password login remains pending owner credentials.

---

## H. Existing Instance Remediation — `commerce-186bd46b`

### Before

| Area | State |
|---|---|
| Tenant | `tenant-1de32389`, `dev.commerce.silver@example.com`, active |
| Instance | `commerce-186bd46b`, ready / Completed |
| Database | `EAOS_commerce_tenant1de32389_commerce186bd46b` |
| Identity user | `user-8580d8a77fd84ecc`, username = email, roles Admin+User, password already changed |
| Application membership | Missing for that user (only `dev-operator`) |
| Mandatory plugins | Installed (`product-catalogue`, `inventory`, `purchase`, `sales`) |

### After

| Area | State |
|---|---|
| Identity user | Unchanged (email username preserved, password preserved) |
| Access user | Added `user-8580d8a77fd84ecc` with issuer `eaos-identity` |
| Membership | `membership-application-admin-commerce-186bd46b`, Active |
| Application admin role | `role-application-admin-commerce-186bd46b` with catalogue permissions |
| Plugins / tenant data | Intact |

Remediation command:

```text
dotnet run --project src/server/EAOS.Host -- --remediate-application-administrators
```

Also remediated in the same run: `commerce-91a04eb2`, `academy-ebdfaafd`, `academy-f7b20fe0`.

---

## I. Remaining Issues

1. **Owner password login for `commerce-186bd46b`** — the stored password was already changed from the initial development password. No password was reset. Owner must sign in with the current password, or use the existing recovery flow if configured.
2. **Legacy username shape** — remediated instances keep email-as-username where that was already provisioned. Only newly created administrators use username `Admin`.
3. **Password source for brand-new provision without env vars** — identity creation still requires `EAOS_INITIAL_ADMIN_PASSWORD` or `EAOS_DEV_TENANT_PASSWORD` (or a later `--provision-development-identities` run). Membership is created as soon as the identity exists. A production invitation/recovery delivery path for unknown initial passwords remains a follow-up if required outside development credentials.
4. **`*.localhost` DNS from some shells** — `commerce-186bd46b.localhost` did not resolve in PowerShell on this machine; validation used `127.0.0.1` with `X-Forwarded-Host`. Browser environments that resolve `*.localhost` are unaffected.

---

## J. Final Status

**Implemented — Pending Owner Live Review**

Definition-of-done checklist:

- [x] Root cause identified
- [x] New administrator username is `Admin`
- [x] Registered email stored separately
- [x] Username uniqueness within instance identity scope
- [x] Provisioning creates administrator membership
- [x] Reprovisioning idempotent
- [x] Existing identities/memberships preserved
- [x] Application identity isolation maintained
- [x] SMP and application identity remain separated
- [x] Membership authorization works for remediated Commerce user
- [x] Cross-instance access prevented (automated tests)
- [x] Existing Commerce instance safely remediated
- [x] Commerce mandatory plugins remain installed/enabled
- [x] Relevant automated tests passed
- [x] Implementation report created
- [x] No Git commit or push
