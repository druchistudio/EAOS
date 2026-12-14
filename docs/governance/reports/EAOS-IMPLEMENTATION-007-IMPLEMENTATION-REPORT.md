# EAOS-IMPLEMENTATION-007 Implementation Report

The plugin governance copy is `docs/governance/plugins/report/EAOS-IMPLEMENTATION-007-Report.md`.

**Date:** 8 December 2026  
**Status:** Implemented — pending owner review. Not owner-accepted.  
**Identity provider:** Implemented, awaiting external configuration. This is not production-ready identity.  
**COM-003A through COM-003F:** unchanged.  
**EAOS-IMPLEMENTATION-006 status:** unchanged. It remains implemented and pending owner review.

## 1. Identity provider abstraction

Fully implemented in `IdentityIntegration.cs`.

- `IIdentityProvider` is `OidcIdentityProvider`.
- `IIdentityTokenValidator` is `OidcIdentityTokenValidator`.
- `IAuthenticatedUserContext` is implemented by `AccessActor`.
- `IApplicationMembershipResolver` and `IUserSessionService` are implemented by `OnboardingService`.

The subject is the token `sub` claim. Email, display name, and `preferred_username` are not the security identity. Signature, issuer, audience, expiry, and not-before checks use `JwtSecurityTokenHandler` and `ConfigurationManager<OpenIdConnectConfiguration>`. Those checks are not hand-rolled.

The authorization-code token endpoint exchange is not implemented. `oidcPkce.ts` builds the authorize URL with PKCE S256 and the logout URL. No client secret is included.

## 2. Production authentication configuration

Implemented, awaiting an identity provider.

Set `Identity` in host configuration:

- `Authority`: issuer URL.
- `Audience`: API audience.
- `ClientId`: public PKCE client id. This is not the API audience and is not a secret.
- `RequireHttpsMetadata`: true.
- `ClockSkewSeconds`: 120.

Leave these empty until the provider exists. A production request then returns 401 `IdentityProviderNotConfigured` or `Unauthenticated`. Do not invent an issuer, client secret, or signing credential.

Signing keys, separate from the identity provider:

- `EAOS_ENTITLEMENT_SIGNING_KEY_PKCS8` and `EAOS_ENTITLEMENT_KEY_ID`, or
- Windows DPAPI file `entitlement-signing-ring.protected` for the current user.

`EntitlementSigner.ForProduction` ignores `entitlement-signing-key.json`.

## 3. Development authentication restrictions

Fully implemented.

`X-EAOS-Development-User` is accepted only when `DevelopmentIdentity` is enabled. Production returns 401 `DevelopmentIdentityRejected`. The value must be a subject of 3–64 ASCII letters, digits, or hyphens. It cannot contain `@`, spaces, commas, roles, permissions, a tenant, an application, or a subscription. An empty header stays unauthenticated. In-process development calls with a null actor still resolve to `dev-operator` so existing service tests keep working. HTTP does not.

The Vite development client sends `VITE_EAOS_DEVELOPMENT_USER`, or `dev-operator` when that setting is omitted. A production build does not send the header. A bearer token in `sessionStorage` key `eaos.session.access-token` is sent instead of the development header.

Explicit fixtures, assigned only by `POST /api/v1/platform/access/instances/{instanceId}/development/fixtures` in Development: `dev-operator`, `reader`, `editor`, `denied`, `academic`, and `access-admin`.

The development application-context payload still reports `productionAuthentication` as `not-implemented`. That payload is the development catalogue. It is not the identity provider.

## 4. User identity and membership persistence

Fully implemented in `access-control.json` schema 2, beside `control-plane.json`. This is not a tenant business database and not a process-local dictionary.

Each membership has an id, issuer, subject, EAOS user id, tenant, application product, instance, status, roles, grants, denials, revision, and timestamps. Statuses are Invited, Active, Suspended, Revoked, and Expired. A missing membership for the routed instance returns 404. Suspended, revoked, expired, and invited memberships return 403. A Commerce membership does not grant Academic access.

Loading an older access file rewrites it to schema 2. No tenant SQL migration was added. No tenant database was reset.

## 5. Role and permission administration

Fully implemented as APIs under `/api/v1/platform/access`. No administrative UI was added.

Administrative permissions, added after the existing catalogue ids: `access.role.manage`, `access.role.assign`, `access.permission.grant`, `access.membership.manage`, and `access.audit.read`.

An administrator must already hold every permission being assigned. Otherwise the result is 403 `AuthorityExceeded`. There is no production superuser bypass. `AssignAccess` remains a development bootstrap and returns 403 `DevelopmentIdentityRejected` in production.

## 6. Effective permission resolution

Fully implemented. The shared order is:

1. Unauthenticated user is denied.
2. Inactive or missing membership is denied.
3. An explicit user denial overrides role grants.
4. Role grants combine.
5. User grants add permissions.
6. A missing permission is denied.
7. Plugin and feature entitlement checks stay independent.

## 7. Backend authorization integration

Fully implemented. Runtime, commerce, and access endpoints resolve the actor on the server. Forbidden client authority headers and query keys return 400 `untrusted-authority`. Results are 401 for missing authentication, 403 for an authenticated denial, and 404 when confirming the instance would disclose it. Problem responses carry the stable code.

## 8. User-specific signed snapshot

Fully implemented as schema 2 of the existing entitlement snapshot. Schema 1 canonical bytes are unchanged.

Schema 2 binds issuer, subject, EAOS user id, membership id, membership revision, membership status, tenant, application, instance, entitlement revision, permission revision, effective permissions, denials, and role ids. A snapshot is not proof of current online membership. Online calls resolve the current server state. Synchronization does not install the presented permission list. It issues the current server snapshot.

## 9. Signing-key storage and rotation

Fully implemented for development and for the production storage boundary.

Development uses `entitlement-signing-key.json` and a key ring. Production uses the environment variables or Windows DPAPI. Non-Windows production without those variables throws. Rotate retires the active key and creates the next id. Retired keys still verify. Revoked and unknown keys do not. The public verification response lists key id, public key, and status. Private key material is not returned.

## 10. Offline authentication and user binding

Partially implemented.

`OfflineUserSession` binds the active user. Sign-out removes the active-user marker and does not delete the other user's queue or records. Switching users cannot read the previous user's queue. Web storage is `unprotected`, so offline writes are denied even inside the valid window. A signed snapshot still cannot authorize a different user.

Tauri and Android stores report `unavailable` and refuse writes. Those shells remain README boundaries.

## 11. Offline permission evaluation

Fully implemented in the shared TypeScript evaluator and the C# evaluator. Both consume `authorization-vectors.json`. An active plugin does not grant a permission. Grace allows `read` only when the policy is `read-only`. Writes and administrative operations are denied during grace. Expiry does not delete stored business data.

Commerce remains 72 hours and 24 hours read-only grace. Academic remains 48 hours and 12 hours, then deny.

## 12. Local data and queued command ownership

Fully implemented. A queued command keeps tenant, application, instance, EAOS user id, membership id, permission revision, timestamp, operation id, and payload. Replay checks the current server authorization. A command owned by another user returns `CommandOwnerMismatch` and is preserved. A duplicate operation id returns `DuplicateCommand` and is preserved. A permission removed after the command was queued returns the current denial and keeps the payload. `GET .../commands/rejected` returns that user's rejected commands.

## 13. Synchronization and revocation

Fully implemented.

Online suspension and permission changes apply on the next server request. Offline, the last valid snapshot remains usable only inside its signed window and grace. Synchronization rejects a bad signature and a snapshot bound to another user, tenant, application, or instance. A newer accepted revision returns `StaleAuthorization` together with a newly issued current snapshot. The older snapshot is not installed.

## 14. Web and PWA

Partially implemented. Not verified in a browser against a running host.

The development client sends an explicit subject. PKCE authorize and logout URLs can be built. Snapshot verification and user-scoped snapshot storage are implemented. Browser storage is unprotected, so offline writes stay disabled. The code-for-token exchange and a live provider redirect are not implemented.

## 15. Tauri desktop

Not implemented as a verified shell. `createTauriSessionStore` documents the missing platform credential store and does not persist secrets.

## 16. Android and Capacitor

Not implemented as a verified shell. `createAndroidSessionStore` documents the missing device credential store and does not persist secrets.

## 17. Database and control-plane migrations

No tenant SQL migration. No tenant database reset. `access-control.json` moves to schema 2 when loaded. Existing permission ids, plan prices, plugin composition, and manual payment verification were not replaced.

## 18. Files created and modified

Created:

- `src/server/EAOS.Host/PlatformFoundation/IdentityIntegration.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Identity.cs`
- `src/server/EAOS.Host/PlatformFoundation/AccessEndpoints.cs`
- `tests/server/EAOS.Host.Tests/IdentityIntegrationTests.cs`
- `src/clients/web/application/src/engines/offlineSession.ts`
- `src/clients/web/application/src/engines/platformStorage.ts`
- `src/clients/web/application/src/engines/oidcPkce.ts`
- this report

Extended:

- `AuthorizationModel.cs`, `OnboardingService.cs`, `OnboardingService.Authorization.cs`, `RuntimeEndpoints.cs`, `CommerceEndpoints.cs`, `Program.cs`, `EAOS.Host.csproj`
- `appsettings.json`, `appsettings.Development.json`
- `src/shared/authorization/authorization-vectors.json`
- `tests/server/EAOS.Host.Tests/AuthorizationTests.cs`
- `src/clients/web/application/src/engines/authorization.ts`, `authorization.test.ts`, `api.ts`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/README.md`, `.env.example`, `src/vite-env.d.ts`

## 19. Automated test and type-check results

8 December 2026, serial host run:

`Passed! Failed: 0, Passed: 57, Skipped: 0, Total: 57, Duration: 1 m 35 s`

`@eaos/application`: 8 files passed, 28 tests passed. `tsc --noEmit` passed.

An earlier application run failed four tests at the 5000 ms timeout while the host suite was building. The same tests passed when run after that build finished. That failure is not recorded as a product defect.

## 20. Remaining security gaps and external dependencies

- No issuer, audience, or client id is configured. Development tests do not make this production identity.
- The browser does not exchange an authorization code for tokens.
- Web local storage can be edited on the machine. Offline writes are denied for that reason. A copied snapshot still fails user-binding checks for a different user.
- Tauri and Android have no secure-storage implementation and were not verified.
- The tenant runtime screen was not exercised in a browser against a provisioned host during this closeout.
- Non-Windows production signing requires the two environment variables. Windows can create a DPAPI key on first production use. That key must be backed up by the operator. It is not the development JSON key.

## 21. Demonstration

1. Run the host in Development. Provision a Commerce instance through the existing manual payment path, or use the identity integration test `Two_users_keep_separate_online_and_offline_authority`.
2. Call `POST /api/v1/platform/access/instances/{instanceId}/development/fixtures?applicationCode=commerce` with header `X-EAOS-Development-User: dev-operator`.
3. Request `GET /api/v1/platform/runtime/instances/{instanceId}/entitlement?applicationCode=commerce` once as `reader` and once as `editor`. The reader snapshot contains `product.read` and not `product.update`. The membership ids differ. Changing `eaosUserId` without resigning fails verification.
4. Replay a command whose `eaosUserId` is `reader` while authenticated as `editor`. The outcome is `CommandOwnerMismatch`, and the payload remains in the rejected list.
5. Remove `product.read` from the reader with the permissions API, then replay the reader's queued read. The outcome is `PermissionDenied`, and the payload remains.
6. Suspend the reader membership. The next runtime metadata call returns 403 `MembershipSuspended`. The last signed snapshot can still evaluate offline as Available until its own expiry, because offline state is the signed snapshot rather than the live membership.
7. Send `X-EAOS-Development-User` to a host with development identity disabled. The result is 401 `DevelopmentIdentityRejected`. Send `X-EAOS-Roles` or `X-EAOS-Permissions`. The result is 400 `untrusted-authority`.
