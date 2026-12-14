# EAOS Authentication Implementation Report

**Status:** Implemented — Pending Owner Review  
**Not owner-accepted.**  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f6672cefe90da2a97ef45fcf8d0e581330` (`dev-003 pahse2`)  
**Working tree:** Dirty before this work and still dirty. This implementation was not committed, pushed, staged, reset, or cleaned. Unrelated Studio, metadata, and launch-pad changes remain in the tree.

## Implemented capabilities by phase

### Phase A — Foundation

The existing SQL Server identity store was kept. Tenant identity stays in schema `identity` inside the instance database. SMP identity stays in schema `smp_identity` and is refused in a tenant database. User ids remain strings (`user-…`). Tenant and instance ids remain strings.

`EnsureTenantIdentity` now applies the account-state migration and the session migration even when the original identity-store migration is already recorded. It does not drop or recreate tables and does not reset password hashes.

`ChangePasswordAtFirstLogin` and `IsActive` were already present. Both are enforced by the new authentication service.

### Phase B — Authentication backend

`IdentityPasswordPolicy` is the owner-approved rule: at least 6 characters, one uppercase letter, one lowercase letter, one digit, and one special character. It is enforced on create, change, and administrative reset. The previous production gate that blocked all password creation has been removed.

`IdentityAuthenticationService` signs in only inside the resolved boundary. A valid instance host is required for tenant login. A product root, unknown host, suspended host, or unassigned host does not fall through to another tenant or to registration. The hostname is used only as the control-plane lookup key. The database name is computed by the existing boundary resolver.

Sessions are opaque random values. Only the SHA-256 hash is stored, together with the user security stamp, kind (`access`, `refresh`, or `restricted`), expiry, and boundary. A restricted session is the only session issued when `ChangePasswordAtFirstLogin` is set. It can change the password or sign out. It cannot open a protected session. A successful change updates the hash, clears the flag, and rotates the security stamp in one database transaction, then revokes prior sessions. A failed change leaves the hash and the flag unchanged.

Inactive users cannot sign in. Deactivation revokes sessions in that boundary. A password reset or change also revokes them. Refresh rotates the presented refresh token. Sign-out revokes the user's sessions in that boundary.

Authorization still uses `AuthorizationEvaluator`. Plugin activation, feature entitlement, and permission checks stay independent of the sign-in decision. Administration continues to require the existing permission `access.membership.manage`. Roles seeded in each boundary are `Admin` and `User` only. New accounts receive `User`. No `SuperAdmin` role is created.

### Phase C — Login Component Kit

`@eaos/identity-ui-kit` now exports `LoginKit`. Commerce, Academic, desktop/mobile discovery, and SMP all render that component. Screens and states cover sign-in, change password, forced change, forgot password, reset, OTP verification, disabled, locked, invalid credentials, password change required, session expired, authentication error, and offline. The kit uses `@eaos/ui` `Button`, `Input`, `Label`, and `ErrorMessage`, and it reads the existing button and input design-token variables. Password visibility is a `Button` beside `Input` because `Input` has no visibility toggle.

The same password sentence is shown in the kit. The server remains authoritative.

### Phase D — Application integration

A resolved Commerce or Academic instance host shows username/password sign-in. Product roots still show registration. An unresolved or suspended host still shows “Address not available” and does not offer registration. Desktop and mobile keep email/mobile discovery, but the screen is the shared kit. Workspaces are still hidden until verification succeeds.

SMP has no separate web client. `npm run dev:smp` selects the SMP shell and shows the same kit. Its API is `/api/v1/platform/identity/smp/*`, which opens only the SMP identity boundary.

User administration was not given a new list or form. There is no identity-user entity in the List View Engine or Entity Workspace metadata. `ListTenantUsers` exists as an in-process API, requires `access.membership.manage`, and returns no password hash. A local grid was not added.

### Phase E — Recovery and audit

Forgot-password always returns the same sentence. A recovery token is stored only when both a recovery lifetime and a delivery provider are configured. The registered provider is `UnconfiguredPasswordRecovery`, so production currently stores nothing and sends nothing. Tests use an in-memory sender. Reset consumes the hashed token once, replaces the password, and revokes sessions.

`SecurityAudit` records action and outcome only. Passwords, hashes, OTPs, recovery secrets, and bearer tokens are not written there.

Lockout thresholds were not invented. `LockoutEnabled` remains off. The locked screen is present for a later configured policy.

### Phase F — Offline and installed clients

The browser instance cache and the server SQLite instance file start without an access session. Protected queued work throws until that instance is explicitly set to `access`. A `restricted` or rejected state blocks that instance only. Another instance's queue is left intact. After a verified desktop or mobile workspace open, that instance is marked `access`.

Native Tauri and Capacitor shells were not run. They remain stubs.

### Phase G — Verification

The automated scenarios below passed. Live `SaaSManagementDB` and live tenant databases were not migrated or updated by these tests. Tests create `EAOSIT…` databases and drop them.

## Architecture and changed files

Tenant sign-in resolves the host through the existing control plane, then `IdentityBoundaryResolver.OpenTenant`. SMP sign-in calls `OpenSmp` and never accepts a tenant id from the client. Tokens are looked up only in the database for that scope. The same username and the same string user id can exist in Commerce A, Commerce B, Academic, and SMP with different passwords.

Principal files:

- `src/server/EAOS.Host/PlatformFoundation/IdentityApplicationService.cs`
- `src/server/EAOS.Host/PlatformFoundation/IdentityAuthenticationService.cs`
- `src/server/EAOS.Host/PlatformFoundation/IdentityEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.Identity.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.IdentityUsers.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.IdentitySecurity.cs`
- `src/server/EAOS.Host/PlatformFoundation/LocalInstanceDatabase.cs`
- `src/server/EAOS.Host/Program.cs`
- `src/shared/frontend/identity-ui-kit/src/LoginKit.tsx`
- `src/clients/web/application/src/entry/WebEntry.tsx`
- `src/clients/web/application/src/entry/AccountDiscovery.tsx`
- `src/clients/web/application/src/entry/InstalledEntry.tsx`
- `src/clients/web/application/src/runtime/instanceDatabase.ts`
- `src/clients/web/druchi-studio/src/auth/SmpSignIn.tsx`
- `tests/server/EAOS.Host.Tests/IdentityAuthenticationTests.cs`

## Migrations and provisioning

No identity table was dropped. Existing migrations remain:

- `20261209185000_IdentityStore`
- `20261209211000_IdentityAccountState`

Added, idempotent, and recorded for tenant databases:

- `20261209223000_IdentitySessions`

It adds `AuthenticationSession`, `RecoveryToken`, and `SecurityAudit`, and inserts the `Admin` and `User` role rows when they are missing. SMP uses the same DDL without writing platform migration history. Provisioning still calls `EnsureTenantIdentity` after platform setup. The host does not call `EnsureSmpIdentity` on startup, so the live management database is not altered by launching the API.

## API contracts

Tenant routes are under `/api/v1/platform/identity` and require the request host to resolve to one ready instance:

| Method | Path | Result |
| --- | --- | --- |
| POST | `/login` | `authenticated` with access and refresh tokens, or `password-change-required` with a restricted token |
| POST | `/refresh` | Rotates the refresh token |
| POST | `/logout` | Revokes that user's sessions in this boundary |
| POST | `/change-password` | Requires the current password and a valid access or restricted token |
| POST | `/forgot-password` | Always the same accepted message |
| POST | `/reset-password` | Consumes a recovery token when one was issued |
| GET | `/session` | Requires an access token for this host |

SMP routes are `/smp/login`, `/smp/logout`, `/smp/change-password`, `/smp/forgot-password`, `/smp/reset-password`, and `/smp/session`. They do not take a tenant or instance from the body.

Tokens appear once in the response. They are not written to logs by this code. They are not accepted across boundaries.

## Frontend component inventory

`LoginKit` is the only login screen. Branding supplies the application name and optional help or legal links. It does not contain a Commerce, Academic, or SMP URL.

Consumers:

- Web instance hosts, username and password.
- Installed desktop and mobile clients, OTP discovery.
- SMP shell, username and password against the SMP boundary.

## Identity-boundary verification

`IdentityAuthenticationTests.Credentials_and_sessions_stay_inside_one_identity_boundary` creates the same username and the same user id in Commerce A, Commerce B, Academic, and SMP. The Commerce A password is rejected by the other three. The Commerce A access token is rejected by the other three. The SMP token is rejected by Commerce A. A product-root host is rejected with `instance-required`.

`IdentityBoundaryTests` and `IdentityApplicationServiceTests` still cover password verification and profile isolation across the same boundaries.

## Password-policy verification

Create, change, and reset reject passwords shorter than 6 characters and passwords that omit uppercase, lowercase, a digit, or a special character. The kit shows the same rule and does not submit a noncompliant new password. The server checks again.

## Forced-password-change verification

A flagged user receives only a restricted token. `RequireAccess` returns `password-change-required`. A wrong current password and a noncompliant new password leave the flag set and leave the old password in place. A correct change clears the flag, replaces the password, rejects the restricted token, and issues a normal access token. Offline enqueue throws while the local state is `restricted` or `anonymous`.

## Session and token security

The raw token and the plaintext password are not stored. Lookup uses the hash, the boundary, the expiry, the revoked flag, and the current security stamp. Deactivation, reset, change, and sign-out make the prior token fail. Refresh cannot reuse the previous refresh token. A missing access or refresh lifetime fails closed with `token-configuration-required` and does not change the password.

`RequireAuthorized` still rejects a signed-in user when the plugin is inactive or the permission is absent.

## Offline behavior and limitations

Cached authentication is a state on one instance database, not a copy of the token and not a shared credential. Protected commands require `access` on that instance. `reconcile` updates one instance from a server result of `access`, `restricted`, or `rejected`. The web runtime does not yet call `reconcile` on every API failure. Native shells were not verified.

## Test commands and results

Host, Release, filter `Identity|ApplicationLaunch|ControlPlaneIsolation|TenantSql|TenantProvisioning`:

`dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~Identity|FullyQualifiedName~ApplicationLaunch|FullyQualifiedName~ControlPlaneIsolation|FullyQualifiedName~TenantSql|FullyQualifiedName~TenantProvisioning"`

**Passed 29, Failed 0, Skipped 0.** Duration 32 seconds. The only warning is the pre-existing NU1903 advisory for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. It was not upgraded.

Application client:

`npm test` in `src/clients/web/application`

**14 files passed, 53 tests passed, 0 failed.**

Studio client, before the SMP mode switch in `vite.config.ts`:

`npm test` in `src/clients/web/druchi-studio`

**49 files passed, 356 tests passed, 0 failed.**

After that config change, `npx vitest run src/routing/entryPoints.test.ts` in the studio client passed 1 test.

Application and Studio `tsc --noEmit` both completed with exit code 0.

## Known gaps and unresolved production configuration

These values were not invented:

| Setting | Required configuration | Current behavior |
| --- | --- | --- |
| Access-token lifetime | `IdentityTokens:AccessMinutes` positive integer | Sign-in returns 503 `token-configuration-required` |
| Refresh-token lifetime | `IdentityTokens:RefreshMinutes` positive integer | Same fail-closed response |
| Recovery lifetime | `IdentityTokens:RecoveryMinutes` positive integer | Forgot-password stores no token |
| Signing key and algorithm | Not chosen | Opaque hashed tokens are used so no key was fabricated |
| Recovery, email, and SMS providers | A real `IPasswordRecoveryDelivery` | `UnconfiguredPasswordRecovery` sends nothing |
| Lockout threshold and duration | Not chosen | Lockout stays disabled |
| OTP delivery | Existing discovery path | Unchanged; no new provider |
| Password-reset permission | No approved id beyond `access.membership.manage` | Reset and forced-change administration use that existing permission |
| Identity user administration screen | No entity metadata for the List View Engine or Entity Workspace | No local grid was added |
| SMP management host | Separate from EAOS.Host | Those management APIs are not yet bound to the SMP identity session |
| Native shells | Tauri and Capacitor stubs | Not executed |

An older access token remains valid until expiry unless the user signs out, the password changes, the password is reset, or the account is deactivated. Refresh rotates only the refresh token.

## Security risks and mitigations

The approved minimum length is 6 characters with all four categories. That is weaker than common guidance. It is implemented as approved and is not silently strengthened.

Production sign-in does not issue tokens until lifetimes are configured. No production secret, signing key, or provider credential was added to configuration.

Boundary checks are server-side. A token presented to another instance, application, or SMP is not in that database and is rejected. Frontend visibility does not grant access: `RequireAuthorized` still applies permission, plugin, and entitlement rules.

Audit rows exclude secrets. Recovery stays silent when it is not configured, including for an unknown username.

## Git

Branch `feature/EAOS-PRODUCT-001`. HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. The working tree was already dirty and was left dirty. No commit or push was made.
