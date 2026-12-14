# EAOS Authentication Implementation Design

**Date:** 2026-12-09  
**Status:** Foundational schema approved and implemented. Later slices remain unapproved.  
**Baseline:** `docs/governance/reports/EAOS-AUTHENTICATION-IMPLEMENTATION-BASELINE.md`  
**Authority:** `docs/governance/EAOS-Authentication-Governance.md`

## Owner approval — 9 December 2026

The owner approved only this slice:

- Additive SQL Server identity schema in each application-instance database.
- Separate SMP identity storage.
- ASP.NET Core Identity with string user ids.
- Existing string tenant and application-instance ids preserved.
- Integration with the existing provisioning and migration path.
- Automated tests that a password verified in one instance fails in another boundary.

Still not approved, and not implemented in this slice: login UI, password policy values, token and signing-key configuration, recovery providers, business-role catalogues, and any cross-boundary identity link. `SuperAdmin` remains an undecided role. `ChangePasswordAtFirstLogin` is not in this schema.

The implemented shape is an additive `identity` schema in the instance SQL Server database and a separate `smp_identity` schema that can be applied only to `SaaSManagementDB` or an isolated SMP test database. User ids are strings beginning with `user-`. Tenant and instance ids stay strings on the tenant user row. Passwords are hashed with ASP.NET Core Identity `PasswordHasher<IdentityUser>`. No password length or lockout policy is configured. Evidence: `docs/governance/reports/EAOS-AUTHENTICATION-IDENTITY-SCHEMA-REPORT.md`.

Every item in section 19 of the governance document remains an owner decision. This design states the repository-aligned proposal and stops where a value would otherwise be invented.

## A. Identity boundaries

### Proposal

Each application instance already has one SQL Server database selected by `TenantSqlDatabase` from the control-plane assignment. The identity tables for that instance live only in that database. The server opens that database after `ResolveHost` returns the instance. The login request does not carry a tenant id, instance id, or database name.

SMP identity tables live only in `SaaSManagementDB`, the database DEC-003 already assigns to SMP employees. An SMP request never opens a tenant application database for credentials. A tenant request never opens `SaaSManagementDB` for credentials.

The same person who needs both boundaries receives two user rows in two databases. Equal email, mobile, username, or user id values are not a join key.

### How cross-boundary access is refused

| Layer | Control |
|---|---|
| Database | Credentials are physically in the instance database or in `SaaSManagementDB`, not in a shared user table. |
| Service | The store factory receives the database name from the trusted resolution result. It has no method that searches other databases. |
| Authentication | Password verification runs against that one store. A miss returns the same generic failure as a wrong password. |
| Token | The server stores the application code and instance id with the session. A later request rejects the token when the trusted host resolves to a different application or instance. SMP tokens carry an SMP boundary marker and fail that comparison on a tenant host. |
| Authorization | Roles and permission grants are read from the same database as the user. Another boundary's role row is never loaded. |

Host failure (`unknown-host`, `invalid-host`, `suspended-host`, `ambiguous-host`, not ready) stops before any identity store is opened.

### Owner decision still required

Confirm that tenant-application credentials move from `access-control.json` into the instance SQL Server database, and that SMP credentials are added to `SaaSManagementDB`. Until that is approved, the current JSON file remains the only user store and must not be deleted.

OTP discovery for Desktop/Mobile stays. After OTP success, membership is still checked against the selected instance. OTP does not become a second password hash.

## B. ASP.NET Core Identity integration

### Proposal

Use ASP.NET Core Identity's `PasswordHasher`, `UserManager`, `RoleManager`, `SignInManager`, lockout, security stamp, and token providers. Do not add a custom password table or a second hasher.

Host the stores with EF Core SQL Server, which this repository already references, or with the existing T-SQL migration owner if EF migrations would bypass `platform.MigrationHistory`. The preferred owner is `TenantSqlDatabase.EnsurePlatform`, extended with an additive `identity` schema, because that is the current provisioning mechanism. `UserManager` still performs hashing and verification.

One `DbContext` type may exist in source. Each request creates it with the connection string of exactly one already resolved database. A single context instance must not be reused across databases.

### Proposed user model

| Field | Rule |
|---|---|
| User id | String. Distinct from tenant id and instance id. Proposed shape `user-` plus a random suffix, matching current string ids. |
| Tenant id | String. Copied from the resolved instance for audit. Not a lookup key across databases. |
| Instance id | String. Same treatment. |
| Username | Unique inside that database only. Format is unapproved. |
| Email and mobile | Optional normalized values. Not a cross-database key. |
| Password hash | ASP.NET Core Identity hash only. |
| `ChangePasswordAtFirstLogin` | `bit NOT NULL` default 0. |
| Lockout and security stamp | Identity's built-in fields. |
| Roles | `Admin` and `User` only, until a `SuperAdmin` role is explicitly approved. |

Role ids and permission ids stay separate. Permission ids are the existing `PermissionCatalogue` values, stored as role claims. No new permission id is introduced.

### Password policy and lockout

Not specified. The governance document forbids choosing length, complexity, lockout count, and lockout duration as an implementation guess. ASP.NET Core Identity's library defaults must not be treated as an owner-approved policy. Implementation of login waits for those numbers.

### Recovery and email confirmation

No email or SMS provider is configured. Password recovery and email confirmation cannot send a message until a provider is approved. Invitation records may be stored without a delivered message. They must not contain a plaintext password.

### Session invalidation

A password change or security-stamp update rejects previously issued session tokens for that user in that database. The current bearer store in `access-control.json` is not extended into a global session list.

### Migrations

Additive `CREATE TABLE` only, recorded in `platform.MigrationHistory`. No drop, no rewrite of `platform.AppConfiguration`, and no conversion of existing string ids. Existing JSON users are not copied and their absent passwords are not reset.

Rollback of a failed first migration is dropping only the new `identity` tables when `MigrationHistory` shows that migration as failed and no application data has been written. That recovery step itself needs owner approval before it is coded, because dropping tables is destructive even when the tables are new.

## C. Shared Login Component Kit

### Missing capability

`@eaos/identity-ui-kit` does not contain a login component. `@eaos/ui` `Input` has no password-visibility control. Section 5.5 of the authentication governance document and the shared-UI rule both require owner approval before this kit is created. No application-local form will be added meanwhile.

### Proposed ownership

Package: `@eaos/identity-ui-kit`.  
It may depend on `@eaos/ui` and design tokens. It must not call Commerce, Academic, or SMP URLs and must not read a database.

### Proposed public API

```ts
type LoginBranding = {
  productName: string;
  logoUrl?: string;
  title: string;
  helpUrl?: string;
  legalUrl?: string;
};

type LoginClient = {
  signIn(username: string, password: string): Promise<LoginResult>;
  requestReset(username: string): Promise<void>;
  resetPassword(token: string, password: string): Promise<void>;
  changePassword(currentPassword: string, nextPassword: string): Promise<LoginResult>;
  signOut(): Promise<void>;
};

type LoginResult =
  | { status: "authenticated" }
  | { status: "password-change-required" }
  | { status: "rejected" }
  | { status: "locked" };
```

`LoginResult` carries no token in the component's public model. The adapter stores the session outside the kit. The kit renders login, visibility toggle, validation, generic failure, loading, forgot password, reset, change password, forced change, session expired, and sign out. Product names and links come from `LoginBranding`.

Password visibility is part of this kit, not a one-off button in Commerce. If it requires a change to shared `Input`, that change is a shared-element approval, not an application fork.

Web, Desktop, and Mobile shells may mount the same component. Native shell integration is not claimed until those shells exist. They are README stubs today.

## D. Authentication and session contracts

These routes are a proposal. Section 14 of the governance document says they are not approved. They are not to be coded from this design alone.

Trusted context comes from the existing host resolution for web, and from the installed-client id plus the server-revalidated instance for Desktop/Mobile.

| Proposed operation | Boundary | Result |
|---|---|---|
| Username/password sign-in | Resolved web instance, or SMP's own host | Generic rejection, lockout, `password-change-required`, or a normal session. |
| Change password | Restricted session only | Clears the flag only after the new password is accepted, then rotates the session. |
| Sign out | Either session state | Revokes that session. |
| Forgot / reset password | Same boundary | No account enumeration. No send until a provider exists. |
| Existing OTP discovery | Installed client only | Unchanged. Not used as the web instance login. |

A product root does not call sign-in. An unresolved host does not call sign-in.

The normal session is bound to application code and instance id. Protected APIs compare that binding with the trusted request context. A restricted session is accepted only by change-password, security-feedback, and sign-out operations.

Token lifetime, signing key, and refresh-token rules are unapproved. The current 12-hour bearer is not silently reused as the new policy.

## E. Authorization

Roles `Admin` and `User` are the only mandatory names. `Super Admin` is the label of an initial user account. A `SuperAdmin` role is not created unless the owner approves it and its permission set.

`User` receives no elevated `access.*` permissions. `Admin` receives the existing access-administration permissions already in the catalogue: `access.role.manage`, `access.role.assign`, `access.permission.grant`, `access.membership.manage`, and `access.audit.read`. Business permissions are not granted to `Admin` by this design, because those maps are unapproved.

Commerce and Academic role-name lists in the governance document stay candidates. They are not seeded.

Permission checks stay in `AuthorizationEvaluator`. A role claim from another database is never an input. Subscription and plugin entitlements stay a separate check, as they are today.

Direct user-permission grants already exist on membership rows. They remain boundary-local.

## F. Forced password change

`ChangePasswordAtFirstLogin` defaults to false on the user row.

1. An authorized caller in the same boundary may set it. The permission is the existing `access.membership.manage`. An unauthenticated or restricted caller cannot set it.
2. Sign-in verifies the password in that boundary.
3. When the flag is true, the response state is `password-change-required`. The issued credential is marked restricted and is not a normal session.
4. Middleware rejects that credential on every protected route, including sync and background operations that take a user session.
5. Change-password verifies the current password, applies the approved policy, writes a new hash, sets the flag to false, and revokes the restricted credential.
6. A failed change leaves the flag true and does not issue a normal session.
7. Only a later normal sign-in, after the other membership and entitlement checks, opens the application.
8. Audit records the flag change and the completion with user id, application, and instance. They do not record the password, hash, or token.
9. Another boundary's user row is a different row. The flag is not copied.

Offline clients block protected local use when the last reconciled security state says the flag is true. If the client cannot prove the flag is false, protected offline use stays blocked. The exact cache format is part of the unapproved offline decision.

## G. Migration and recovery

Order inside the existing provisioning transaction for one instance database:

1. Resolve the instance and its assigned database. Stop if the host or lifecycle check fails.
2. Run the current platform migration.
3. Apply the additive identity migration.
4. Insert `Admin` and `User` if those role names are absent.
5. If trusted onboarding contacts for the two initial accounts are present, insert invitation users with no password hash and with the flag false until a password exists. If contacts are absent, record a pending provisioning diagnostic and do not invent addresses.
6. Do not assign business roles.
7. Mark the identity migration succeeded only after steps 3 and 4 commit.

Retry inserts roles by name and users by the stored invitation key. It never replaces a password hash.

SMP uses the same table script against `SaaSManagementDB` only, with no tenant instance id. SMP seeding contacts are a separate owner input. Tenant contacts are not copied.

## Blocking decisions before any code

1. Approve this database ownership: instance SQL Server database for tenant applications, `SaaSManagementDB` for SMP.
2. Approve the string user id shape.
3. Approve username uniqueness rules.
4. Approve password policy and lockout numbers.
5. Approve session lifetime, signing-key ownership, and refresh tokens.
6. Approve the route and DTO contract, or name the existing route family to extend.
7. Approve creation of the Login Component Kit in `@eaos/identity-ui-kit`.
8. Decide whether a `SuperAdmin` role exists.
9. Approve any business-role catalogue and the permission ids it may use.
10. Approve recovery delivery, or accept that reset cannot send a message yet.

Independent work that does not need these decisions is limited to the baseline and this design. OTP, host resolution, registration, and the permission catalogue stay as they are.
