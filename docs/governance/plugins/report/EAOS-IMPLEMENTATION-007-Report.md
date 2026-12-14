# EAOS-IMPLEMENTATION-007 Report

**Task:** Production Identity Integration and Offline User Authorization  
**Date:** 8 December 2026  
**Project:** EAOS — DruChi-EAOS  
**Status:** Implemented — pending owner review. Not owner-accepted.  
**Production identity:** Implemented as a provider boundary. Awaiting an external identity provider. Development tests do not make this production-ready identity.  
**EAOS-IMPLEMENTATION-006:** unchanged. Implemented — pending owner review. Not owner-accepted.  
**COM-003A through COM-003F:** unchanged. No tenant database was reset. No plan price was changed.

## Working functionality

Identity, membership, permissions, subscription entitlements, and offline authorization stay separate.

The availability condition is the same online and offline: active plugin, enabled feature, valid subscription entitlement, satisfied subscription threshold, authenticated user permission, and valid policy.

| Area | Result |
|------|--------|
| Identity provider contracts and OpenID Connect bearer validation | Fully implemented |
| Production issuer, audience, and client id | Implemented, awaiting configuration |
| Authorization-code token exchange in the browser | Not implemented |
| Development subject header restricted to Development | Fully implemented |
| Durable application-instance membership | Fully implemented |
| Role and user permission administration APIs | Fully implemented |
| Server-authoritative request identity | Fully implemented |
| Schema 2 user-specific signed snapshot | Fully implemented |
| Signing-key rotation and production key isolation | Fully implemented |
| Web offline session and snapshot verification | Partially implemented |
| Tauri secure storage | Not implemented |
| Android and Capacitor secure storage | Not implemented |

### Identity

`IIdentityProvider`, `IIdentityTokenValidator`, `IAuthenticatedUserContext`, `IApplicationMembershipResolver`, and `IUserSessionService` are in `src/server/EAOS.Host/PlatformFoundation/IdentityIntegration.cs`.

`OidcIdentityTokenValidator` uses `JwtSecurityTokenHandler`. Signature, issuer, audience, expiry, and not-before are library checks. The security subject is the `sub` claim. Email, display name, and `preferred_username` are not the identity.

`oidcPkce.ts` builds an Authorization Code URL with PKCE S256 and a logout URL. It does not call a token endpoint and it does not contain a client secret.

### Production configuration

Set `Identity` on EAOS.Host:

- `Authority`
- `Audience`
- `ClientId` for the public PKCE client
- `RequireHttpsMetadata` true
- `ClockSkewSeconds` 120

Leave them empty until a provider exists. Production requests then return 401 `IdentityProviderNotConfigured` or `Unauthenticated`.

Signing is separate. Production uses `EAOS_ENTITLEMENT_SIGNING_KEY_PKCS8` and `EAOS_ENTITLEMENT_KEY_ID`, or the Windows DPAPI file `entitlement-signing-ring.protected`. `EntitlementSigner.ForProduction` ignores `entitlement-signing-key.json`.

### Development authentication

`X-EAOS-Development-User` is accepted only when development identity is enabled. Production returns 401 `DevelopmentIdentityRejected`. The value is a subject of 3–64 ASCII letters, digits, or hyphens. It cannot carry roles, permissions, a tenant, an application, or a subscription. An empty HTTP header stays unauthenticated.

The Vite development client sends `VITE_EAOS_DEVELOPMENT_USER`, or `dev-operator` when that setting is omitted. A production build does not send the header. A bearer token stored as `eaos.session.access-token` is sent instead.

Fixtures are assigned only by `POST /api/v1/platform/access/instances/{instanceId}/development/fixtures` in Development: `dev-operator`, `reader`, `editor`, `denied`, `academic`, and `access-admin`.

The development application-context payload still reports `productionAuthentication` as `not-implemented`. That payload is the development catalogue, not the identity provider.

### Membership, roles, and permissions

Records stay in control-plane `access-control.json` schema 2, beside `control-plane.json`. They are not stored in a tenant business database.

A membership has an id, issuer, subject, EAOS user id, tenant, application product, instance, status, roles, grants, denials, revision, and timestamps. Statuses are Invited, Active, Suspended, Revoked, and Expired. A missing membership for the routed instance returns 404. Suspended, revoked, expired, and invited memberships return 403. A Commerce membership does not grant Academic access.

Administrative APIs are under `/api/v1/platform/access`. No administrative UI was added. The added catalogue permissions are `access.role.manage`, `access.role.assign`, `access.permission.grant`, `access.membership.manage`, and `access.audit.read`. An administrator must already hold every permission being assigned. Otherwise the result is 403 `AuthorityExceeded`. There is no production superuser bypass.

Resolution order:

1. An unauthenticated user is denied.
2. An inactive or missing membership is denied.
3. An explicit user denial overrides role grants.
4. Role grants combine.
5. User grants add permissions.
6. A missing permission is denied.
7. Plugin and feature entitlement checks stay independent.

Runtime, commerce, and access endpoints resolve the actor on the server. Client role, permission, tenant, and plan headers return 400 `untrusted-authority`.

### Signed snapshot and keys

Schema 2 extends the existing entitlement snapshot. Schema 1 canonical bytes are unchanged. The snapshot binds issuer, subject, EAOS user id, membership, tenant, application, instance, entitlement revision, and permission revision. It is not proof of current online membership. Synchronization does not install the presented permission list. It issues the current server snapshot.

Development signing uses `entitlement-signing-key.json` and a key ring. Rotate retires the active key. Retired keys still verify. Revoked and unknown keys do not. The public verification response lists key id, public key, and status. Private key material is not returned.

### Offline authorization

The C# and TypeScript evaluators use `src/shared/authorization/authorization-vectors.json`. An active plugin does not grant a permission. Read-only grace allows `read` only. Writes and administrative operations are denied during grace. Expiry does not delete stored business data.

Commerce remains 72 hours with 24 hours read-only grace. Academic remains 48 hours with 12 hours, then deny.

`OfflineUserSession` binds the active user. Sign-out does not delete another user's queue or records. A queued command keeps its owner. Replay uses current server authorization. Another user's command returns `CommandOwnerMismatch` and is preserved. A duplicate operation returns `DuplicateCommand` and is preserved. A permission removed after the command was queued returns the current denial and keeps the payload.

Online suspension applies on the next server request. Offline, the last valid snapshot remains usable only inside its signed window and grace. A newer accepted revision returns `StaleAuthorization` with a newly issued current snapshot.

Browser storage is unprotected, so web offline writes stay disabled. A copied snapshot still fails the user-binding check for a different user. Tauri and Android adapters report unavailable and do not persist secrets. Those shells remain README boundaries.

## Files and subsystems

Created:

- `src/server/EAOS.Host/PlatformFoundation/IdentityIntegration.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Identity.cs`
- `src/server/EAOS.Host/PlatformFoundation/AccessEndpoints.cs`
- `tests/server/EAOS.Host.Tests/IdentityIntegrationTests.cs`
- `src/clients/web/application/src/engines/offlineSession.ts`
- `src/clients/web/application/src/engines/platformStorage.ts`
- `src/clients/web/application/src/engines/oidcPkce.ts`

Extended:

- `AuthorizationModel.cs`, `OnboardingService.cs`, `OnboardingService.Authorization.cs`, `RuntimeEndpoints.cs`, `CommerceEndpoints.cs`, `Program.cs`, `EAOS.Host.csproj`
- `appsettings.json`, `appsettings.Development.json`
- `src/shared/authorization/authorization-vectors.json`
- `tests/server/EAOS.Host.Tests/AuthorizationTests.cs`
- `src/clients/web/application/src/engines/authorization.ts`, `authorization.test.ts`, `api.ts`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/README.md`, `.env.example`, `src/vite-env.d.ts`

Plugin Registry, application-instance composition, Metadata Engine, Menu, List View, Form View, the permission catalogue, the entitlement evaluator, tenant provisioning, and manual payment verification were extended only where identity had to be resolved. They were not replaced.

## Browser demonstration

Not run against a provisioned host. The tenant runtime screen was not clicked through in a browser. Web behavior covered by automated tests is the development subject header, PKCE URL construction, snapshot verification, user-scoped storage, and the existing shell, onboarding, and engine screens.

## Database and migrations

No tenant SQL migration. No tenant database reset. `access-control.json` is rewritten to schema 2 when loaded. Existing permission ids, subscriptions, prices, plugin composition, and manual payment records were kept.

## Tests and builds

8 December 2026.

Serial host run: `Passed! Failed: 0, Passed: 57, Skipped: 0, Total: 57, Duration: 1 m 35 s`.

`@eaos/application`: 8 files passed, 28 tests passed. `tsc --noEmit` passed.

An earlier application run failed four tests at the 5000 ms timeout while the host suite was building. The same tests passed after that build finished.

## Blockers and deviations

- No issuer, audience, or client id is configured.
- The browser does not exchange an authorization code for tokens.
- Web local storage is not treated as secure. Offline writes stay disabled.
- Tauri and Android secure storage are not installed and were not verified.
- Non-Windows production signing requires the two environment variables. Windows can create a DPAPI key on first production use. That key is not the development JSON key.
- The two-user isolation proof is the host test `Two_users_keep_separate_online_and_offline_authority` and the shared authorization vectors, not a live browser session.

## Demonstration

1. Run the host in Development. Provision a Commerce instance through the existing manual payment path.
2. Call `POST /api/v1/platform/access/instances/{instanceId}/development/fixtures?applicationCode=commerce` with `X-EAOS-Development-User: dev-operator`.
3. Request the entitlement once as `reader` and once as `editor`. The reader snapshot contains `product.read` and not `product.update`. The membership ids differ.
4. Replay a reader-owned command as `editor`. The outcome is `CommandOwnerMismatch`, and the payload remains.
5. Remove `product.read` from the reader, then replay. The outcome is `PermissionDenied`, and the payload remains.
6. Suspend the reader. The next online metadata call is 403 `MembershipSuspended`. The last signed snapshot can still allow an offline read until its own expiry.
7. Send the development header to a host with development identity disabled. The result is 401 `DevelopmentIdentityRejected`. Send `X-EAOS-Roles` or `X-EAOS-Permissions`. The result is 400 `untrusted-authority`.
