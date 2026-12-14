# EAOS-IMPLEMENTATION-019 — Result

Completed 2026-12-10. SMP identity now initializes with the control plane. The existing SMP administrator was left in place. Nothing was committed or pushed, and no tenant database was rebuilt.

## SMP identity schema

`SaaSManagementDB.smp_identity` is the only SMP identity store. Tenant databases keep their own `identity` schema. SMP tables are not in `dbo`.

Tables present after startup:

| Table | Purpose |
| --- | --- |
| `AspNetUsers` | String user ids, password hash, security stamp, lockout, `ChangePasswordAtFirstLogin`, `IsActive` |
| `AspNetRoles` | `Admin` and `User` |
| `AspNetUserRoles` | Role membership |
| `AspNetUserClaims` | User claims |
| `AspNetRoleClaims` | Role claims |
| `AspNetUserLogins` | External login keys, unused by the current username/password flow |
| `AspNetUserTokens` | Identity tokens, unused by the current opaque session flow |
| `AuthenticationSession` | Hashed access, refresh, and restricted sessions |
| `RecoveryToken` | Hashed recovery tokens |
| `SecurityAudit` | Sign-in and password-change outcomes, without secrets |

Primary keys exist for every table. Unique indexes exist for the normalized username, normalized role name, session token hash, and recovery token hash. Email has a non-unique index.

Passwords remain ASP.NET Core Identity `PasswordHasher` hashes. This verification did not read or print a hash.

## Initialization

`OnboardingStore` creates the control schema and then calls the existing `EnsureSmpIdentity` on the configured SaaS management database. That runs when the EAOS host starts. It does not read development credentials and it does not require `--provision-development-identities`.

The SQL creates a missing schema, table, index, or constraint and leaves existing rows alone. A second run does not drop or recreate tables. Parallel startup takes one SQL application lock so two hosts cannot create the same index or role row at the same time.

`--provision-development-identities` is unchanged. It still creates a missing administrator from the process environment and still refuses to replace an existing password hash or first-login flag.

## Existing administrator

Verified in `SaaSManagementDB` before and after a host start that ran the new initialization:

| Check | Result |
| --- | --- |
| Username | `Admin` |
| Account count | 1 |
| Active | yes |
| `ChangePasswordAtFirstLogin` | still required |
| Roles | `Admin` and `User` |
| Password hash | unchanged |

No second SMP administrator was created. The four tenant databases still contain their existing identity users. Their counts were not changed by this work.

## Authentication API

The existing SMP endpoints are the ones in use. No second set was added.

| Action | Endpoint |
| --- | --- |
| Login | `POST /api/v1/platform/identity/smp/login` |
| Change password | `POST /api/v1/platform/identity/smp/change-password` |
| Logout | `POST /api/v1/platform/identity/smp/logout` |
| Session | `GET /api/v1/platform/identity/smp/session` |

Every call opens `SaaSManagementDB.smp_identity`. The client cannot choose a tenant or a database. A missing or non-positive token lifetime still fails closed with `token-configuration-required`. A restricted first-login token cannot call the session or management APIs. Logout revokes the user's SMP sessions. An expired or revoked session is rejected.

## Login Component Kit

SMP still uses `SmpSignIn` and the shared `LoginKit`. There is no separate SMP login form.

The SMP screen now checks `GET /api/v1/platform/identity/smp/session` before opening the dashboard. A stored access token that the server rejects returns to the login screen. A stored restricted token returns to the forced password-change screen. Invalid credentials, a locked account, an inactive account, and a network failure use the shared kit states. Sign-out calls the SMP logout endpoint and clears the local session. The SMP shell has a Sign out action after login. A management response of 401 clears the local session and returns to login.

The password rule shown by the kit is unchanged: at least 6 characters, with one uppercase letter, one lowercase letter, one digit, and one special character. The server remains authoritative.

## Roles and permissions

Management routes under `/api/v1/platform/management` now require a normal SMP access session whose user has the identity `Admin` role. The server then applies the existing permission `platform-management`. The `User` role does not receive that permission. The request headers `X-EAOS-Platform-Actor` and `X-EAOS-Platform-Permission` are no longer accepted as management authority.

The configured platform actor `eaos-admin` still works for in-process management calls, including development seeding.

`platform-management` is the existing management permission constant. It is not one of the tenant `PermissionCatalogue` ids. The identity `Admin` role does not grant `access.membership.manage` or any other tenant permission.

Payment verification is a separate gate. It still requires the header permission `payment-verification` and an actor in `PaymentVerification:Administrators`, whose default is `eaos-admin`. The SMP identity user `Admin` is not in that list, so the Payments screen does not authorize that user. No payment administrator was added and no new permission id was created.

## Isolation

Covered by `SmpAuthorizationTests` and the existing identity boundary tests:

- The SMP password does not authenticate the same username in Commerce.
- A Commerce token is rejected by SMP administration.
- An SMP token is rejected by the Commerce boundary.
- A `User` role session cannot call SMP management.
- A restricted first-login token cannot call SMP management.
- Logout makes the previous SMP token unusable.

## Database verification

`SaaSManagementDB` is online. `smp_identity` exists with the ten tables and the indexes listed above. The administrator row and password hash survived host startup. Each of the four tenant databases still has its `identity` schema and its existing user. No database was dropped or recreated.

## Tests

| Project | Result |
| --- | --- |
| EAOS.Host.Tests | 92 passed, 0 failed, 0 skipped |

The new tests cover fresh and repeated SMP schema initialization, preservation of a password fingerprint, restoration of a dropped claims table, SMP admin versus SMP user authorization, first-login rejection, logout, inactive sign-in, missing token configuration, and SMP versus Commerce token rejection. Test databases use the `EAOSIT` prefix. They do not open the development administrator in `SaaSManagementDB`.

The first full run failed while parallel tests created the same SMP indexes. Initialization now holds one SQL application lock. The suite was run again and passed. No test was skipped.

## Manual testing

The host that was running during this change was stopped so the updated executable could be built. Start it again from a process that already has `IdentityTokens__AccessMinutes` and `IdentityTokens__RefreshMinutes` set to the positive values you chose. Do not put those values, or the password, in source.

1. Start the API: `dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj` with `ASPNETCORE_ENVIRONMENT=Development`.
2. Start SMP: `npm run dev:smp` in `src/clients/web/druchi-studio`.
3. Open http://127.0.0.1:5178.
4. Sign in as `Admin` with the SMP password you already created.
5. The login kit stays on the password-change screen. The dashboard does not open. Enter the current password and a new password that meets the policy.
6. After the change, the SMP dashboard opens.
7. Open Tenants or Plugins. Those management calls are allowed for this `Admin` account. A user who has only the `User` role receives `management-forbidden`.
8. Choose Sign out. The login screen returns, and the previous session no longer opens the dashboard.
9. Sign in with the new password.
10. Open a Commerce or Academy instance URL from the previous identity report and confirm that the SMP session is not accepted there. The tenant email and password are not accepted on the SMP login.

The Payments screen still expects the configured payment actor `eaos-admin`. That is separate from this SMP identity account.

## Remaining blockers

1. The existing administrator must still change the password at first login. That flag was not cleared.
2. Access and refresh lifetimes are still chosen by the host process environment. Sign-in fails closed until they are set.
3. Recovery delivery, lockout thresholds, and a production OTP provider remain unconfigured.
4. The identity `Admin` role does not grant tenant permissions such as `access.membership.manage`.
5. Payment verification does not treat the SMP identity administrator as `eaos-admin`.
