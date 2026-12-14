# 07 — Identity and Security Assessment

Source inspection only. Login was not executed against a server. Confidence is **HIGH** for code that was read in this audit (`Program.cs`, `IdentityPasswordPolicy`, `PaymentEndpoints.Actor`) and **MEDIUM** for the rest of the identity path, which was traced through the host sources.

## Stack

The host does not call `AddIdentity`, `UserManager`, `SignInManager`, `AddAuthentication`, or `UseAuthentication`.

Passwords are hashed with `PasswordHasher<IdentityUser>` (`TenantSqlDatabase.IdentityUsers.cs` lines 87, 173, 203, and 280; `TenantSqlDatabase.Identity.cs` lines 119 and 188). Tables use the `AspNet` names. That is the ASP.NET Core password hasher used as a library, not the Identity application stack.

Status against “ASP.NET Core Identity”: **PARTIALLY_IMPLEMENTED**. Owner decision required before treating this as compliant or as a gap to close.

## Boundaries

| Boundary | Schema | Database | Columns | Login route |
|---|---|---|---|---|
| Application instance | `identity` | `EAOS_{app}_{tenant}_{instance}` | `TenantId`, `InstanceId` | `POST /api/v1/platform/identity/login` |
| SMP | `smp_identity` | `SaaSManagementDB` | No tenant columns | `POST /api/v1/platform/identity/smp/login` |

`RequireTenant` and `RequireSmp` reject cross-calls (`IdentityApplicationService`). Tenant identity refuses to open a database whose name is classified as SMP identity.

The same `user-…` string can be inserted in both databases because the inserts are independent. A session row is stored in the boundary that issued it. A token from one boundary does not look up in the other. There is no shared user directory.

Application codes other than `commerce` and `academy` are rejected for tenant identity open.

Runtime and commerce do not use these tables. They use `access-control.json`. See “Two principals” below.

## User ids and roles

- User id: string `user-` plus 16 hex characters, `nvarchar(450)`. Callers may supply an id when it matches that shape.
- Tenant ids remain strings. They are not GUIDs.
- SQL roles created with the schema: `USER` and `ADMIN` only.
- New SQL users receive `USER`.
- SMP management requires SQL role `ADMIN` plus a valid SMP access session (`ManagementEndpoints`, `RequireSmpAdministrator`).
- `RequireManager` also allows the configured payment administrator id `eaos-admin`.

## Password policy

`IdentityPasswordPolicy` (`IdentityApplicationService.cs` lines 8–35):

- Minimum length 6.
- At least one uppercase, one lowercase, one digit, and one other character.
- Enforced on create, change, reset, and recovery completion.
- Login does not re-check the policy.

The shared kit `src/shared/frontend/identity-ui-kit/src/passwordPolicy.ts` uses the same rule and the same sentence. `LoginKit` shows the sentence on sign-in, change, and reset. Change and reset block submit when the rule fails. Sign-in does not block a weak password in the client.

`ChangePasswordAtFirstLogin` is a `bit` column. Sign-in with the flag set returns `password-change-required` and a restricted token (`IdentityAuthenticationService`). `RequireAccess` rejects that token for normal APIs. Development provisioning sets the flag on new administrators.

## Tokens and sessions

| Control | Implementation |
|---|---|
| Access token | 32 random bytes, stored as SHA-256. Not a JWT. |
| Refresh | Opaque secret. Refresh revokes the previous hash and issues a new pair. |
| Logout | Revokes that user’s sessions in the boundary. |
| Lifetimes | `IdentityTokens:AccessMinutes`, `RefreshMinutes`, `RecoveryMinutes`. Absent from committed host appsettings. Sign-in then throws 503 `token-configuration-required`. Production startup calls `IdentityProductionConfiguration.Require` and refuses to start without access and refresh minutes. |
| OIDC | `OidcIdentityTokenValidator` checks issuer, audience, lifetime, and signing keys when `Identity:Authority` and `Identity:Audience` are both set. Both are empty in committed appsettings, so `ValidateBearer` returns null unless a test injects a validator. |

Session management for SQL identity is the `AuthenticationSession` table. Session management for runtime is the JSON file. They are not the same session.

## Controls that are columns or interfaces only

| Control | Status | Evidence |
|---|---|---|
| Email confirmation | NOT_IMPLEMENTED | `EmailConfirmed` inserted as 0. Sign-in does not read it. |
| Two-factor / OTP login | NOT_IMPLEMENTED | `TwoFactorEnabled` inserted as 0. No sign-in branch. `IdentityOtp:Provider` has no implementation. Production refuses to start if a provider name is configured. |
| Discovery OTP | PARTIALLY_IMPLEMENTED | 6-digit code hashed into `access-control.json` for 5 minutes if the contact exists. Response is generic. Nothing sends the code. Rate limit 5 starts and 5 failures. |
| Password reset delivery | NOT_IMPLEMENTED | `UnconfiguredPasswordRecovery` is the registered `IPasswordRecoveryDelivery`. Forgot-password returns the same message and audits `not-configured`. Reset consumes a hashed token if one was stored. |
| Account lockout | PARTIALLY_IMPLEMENTED | Active only when both `IdentityLockout:FailedAttemptLimit` and `DurationMinutes` are set. Neither key is in committed appsettings, so lockout is off. `LockoutEnabled` is inserted as 0. |
| Change password | COMPLETED | Access or restricted token plus current password. |
| Registration | PARTIALLY_IMPLEMENTED | Identity user create exists for provisioning and development provisioner. Public self-registration is the onboarding tenant flow, which is a different store. |

## Authorization on APIs

No ASP.NET Core policy is attached in `Program.cs`.

| Surface | Gate | Gap |
|---|---|---|
| Runtime, commerce, access | `RequestIdentity.Resolve`, then `DemandInstance` | Uses `access-control.json` and `AuthorizationEvaluator`. Does not read `AspNetRoles`. |
| Management | Bearer accepted by `RequireSmpAdministrator` | SMP access session and SQL role `ADMIN`. |
| Payments | `PaymentEndpoints.Actor` lines 40–46 | Header `X-EAOS-Platform-Permission` must equal `payment-verification`. Header `X-EAOS-Platform-Actor` must be in `PaymentVerification:Administrators` (default includes `eaos-admin`). No bearer check. |
| Onboarding register, quote, pay, provision | None | Knowing the checkout id is enough to provision after payment is marked paid. |
| Platform authoring | None | `PlatformAuthoringEndpoints` has no actor check. |
| Entitlement catalogue and verification key | None on the GET routes described | Public read of catalogue metadata. |
| SaaS app configuration | `IPlatformExecutionContextAccessor` | Development identity is a configured actor id, not a password login. Tenant-owned themes return 501. |

Studio CORS allows `X-EAOS-Platform-Actor` and `X-EAOS-Platform-Permission` (`Program.cs` lines 100). Combined with `PaymentEndpoints.Actor`, a browser origin on the studio list can send the payment permission header. Status: **ARCHITECTURAL_VIOLATION** and a security defect. Severity: critical if the host is reachable beyond localhost. Reachability was not tested.

`AuthorizationEvaluator` is a pure function. Vectors in `src/shared/authorization/authorization-vectors.json` do not attach policies to routes. UI checks in `authorization.ts` are not sufficient; the server gate on runtime routes is the one that counts, and it is a different principal than SQL login.

## Two principals

1. SQL login (`/api/v1/platform/identity`) issues an opaque secret stored in `AuthenticationSession`.
2. Runtime `ValidateBearer` calls the OIDC validator only (`OnboardingService.Authorization`). On failure it falls through to the discovery-session hash.

A user who signs in with SQL identity does not thereby become the principal for commerce and runtime APIs. Confidence: **MEDIUM** (traced, not executed). This is the main identity-isolation functional gap: boundaries are isolated from each other, and the application APIs are isolated from both in the sense that they use a third store.

## Production configuration

`IdentityProductionConfiguration.Require` demands token lifetimes outside Development and refuses configured-but-unimplemented signing, email, SMS, recovery, and OTP provider keys. Development skips that check (`Program.cs` lines 12–49).

Committed configuration therefore fails closed for production startup and for development sign-in until token minutes are supplied outside the committed files. That is safer than a silent default. It also means the repository as committed cannot complete a login without external configuration. This was not executed.

`PlatformFoundation:AuditEnabled` is false in committed appsettings. Authorization decisions are then not appended to the audit log. SQL identity audit rows still write on identity operations.

## Security gaps (ordered)

1. Payment verification trusts client headers (`PaymentEndpoints.cs` 40–46).
2. Onboarding mutations and authoring have no authentication.
3. Runtime authorization does not accept the SQL session created by the shared login kit’s instance login, unless a separate discovery or OIDC session exists.
4. Token lifetimes, lockout, recovery delivery, and OTP delivery are unimplemented or unconfigured.
5. Email confirmation and two-factor flags are stored and ignored.
6. `UseExceptionHandler()` on `EAOS.Host` does not log.
7. Correlation id is a header, not a log scope.
8. Connection profiles store a secret reference that provisioning ignores, so all tenants share one server login.
9. Discovery OTP is not delivered, so account discovery cannot complete for a real user with the committed configuration.
10. Development tenant seed and development identity provisioner exist as CLI flags and are refused outside Development.

## Cross-application credentials

A credential does not automatically cross from Commerce to Academy: each instance has its own database and its own `identity` schema. SMP credentials live in another schema and another catalog. The JSON membership file can contain memberships for multiple instances if the writer adds them. That file is the place a single subject could be granted more than one instance. The writer is `OnboardingService` access code. A full enumeration of every membership insert was not re-verified line by line in this write-up. Status of “one JSON user, many instances”: **NEEDS_VERIFICATION** against `OnboardingService.Authorization` membership creation before calling it impossible.

## Tests present, not executed

`IdentityAuthenticationTests.cs` (5), `IdentityApplicationServiceTests.cs` (2), `IdentityBoundaryTests.cs` (2), `IdentityIntegrationTests.cs` (4), `IdentityProductionConfigurationTests.cs` (4), `DevelopmentIdentityProvisionerTests.cs` (3), `SmpIdentityInitializationTests.cs` (2), `SmpAuthorizationTests.cs` (1), `AuthorizationTests.cs` (4), `ControlPlaneIsolationTests.cs` (5). Frontend: `login-kit.test.tsx` (2), `authenticationReconciliation.test.ts` (4), `authorization.test.ts` (4).

Several of the host tests construct SQL fixtures. They were not run because they can create or modify databases.
