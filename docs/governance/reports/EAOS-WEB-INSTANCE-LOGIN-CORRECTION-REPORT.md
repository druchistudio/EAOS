# EAOS Web Instance Login Correction

**Date:** 2026-12-09  
**Focused result:** Blocked — username/password authentication does not exist  
**Original launch-pad status:** Implemented — Pending Owner Review  
**Implementation performed:** None. No login page, identity service, password store, or session system was added.

This report does not mark the launch-pad implementation owner-accepted and does not claim production readiness.

## 1. Root cause of the incorrect screen

`WebEntry` treats every resolved instance host as the installed-client discovery flow. After `resolveHost` returns `kind: "instance"`, and before a session token exists, it renders `AccountDiscovery`:

- Heading: Welcome to {product}
- Instruction: enter a registered email address or mobile number
- Continue, which calls `POST /api/v1/platform/onboarding/discovery` and then OTP verification

That flow is the Desktop/Mobile first-launch path. The web client reuses it, including the web client ids `druchi-commerce-web` and `druchi-academic-web`. The hostname has already identified the instance, so this screen is the wrong web entry.

Root hosts still render `OnboardingScreen`. Invalid hosts still render “Address not available”. Those paths were not changed.

## 2. Existing authentication capability discovered

Username/password authentication is not implemented.

| Capability | What exists |
|---|---|
| Local username | Not stored. `AccessUser` has `Id`, `DisplayName`, `Issuer`, `Subject`, `EmailNormalized`, and `MobileNormalized`. |
| Password hash and verification | Not present. No password field, verifier, or password KDF anywhere under `src`. |
| Login endpoint | Not present. Web authentication endpoints are `POST /discovery`, `POST /discovery/verify`, and `POST /web/session`. |
| Identity proof that does exist | Email/mobile OTP. The code is a 6-digit value, stored as SHA-256 of `challengeId:code`, expiring in 5 minutes, with 5 attempts. Unknown contacts receive the same acknowledgement and no challenge. |
| External identity | `IdentityIntegration` can validate an OIDC JWT when `Identity:Authority` and `Identity:Audience` are set. Both are empty in `appsettings.json` and `appsettings.Development.json`. This is not a username/password login. |
| Session | After OTP success, a raw bearer token is returned once in JSON. Only its SHA-256 is stored. Lifetime is 12 hours. The token is not placed in a query string. |
| Membership | `OpenWeb` requires an already authenticated actor, re-resolves the host on the server, and calls `AuthorizeWorkspace`. That checks user id, tenant, application code, active membership, lifecycle, and paid checkout. A client-supplied instance id is not the authorization input for this web open. |
| Rate limit | Discovery allows 5 starts and 5 failures per contact per 15 minutes. There is no password-failure limiter because there is no password login. |
| Shared login UI | `@eaos/identity-ui-kit` exports only the package name. `@eaos/ui` `Input` accepts `type="password"` and has no visibility toggle. `Button`, `Label`, and `ErrorMessage` exist. No shared login screen exists. |
| Development credentials | The live access file used by the host has `dev-operator` with null email and mobile, and no password. No credential was created for this task. |

`POST /web/session` cannot be the web login. It returns 401 `Unauthenticated` unless a bearer token already exists.

## 3. Files inspected

- `docs/governance/mandatory/EAOS-application-launch-steps.md` (web steps 1–11; Desktop/Mobile OTP steps)
- `docs/governance/mandatory/EAOS-Application-Launch-Pad-Architecture-Alignment.md`
- `src/clients/web/application/src/entry/WebEntry.tsx`
- `src/clients/web/application/src/entry/AccountDiscovery.tsx`
- `src/clients/web/application/src/entry/InstalledEntry.tsx`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Discovery.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Authorization.cs`
- `src/server/EAOS.Host/PlatformFoundation/IdentityIntegration.cs`
- `src/server/EAOS.Host/appsettings.json`
- `src/server/EAOS.Host/appsettings.Development.json`
- `src/shared/frontend/identity-ui-kit/src/index.ts`
- `src/shared/frontend/ui/src/input.tsx`

## 4. Files changed and reasons

| File | Reason |
|---|---|
| `docs/governance/reports/EAOS-WEB-INSTANCE-LOGIN-CORRECTION-REPORT.md` | Records the blocker and the proposed contract. |

No application source, test, control-plane record, or user record was modified. Building a login form without a credential verifier would be a second authentication system.

## 5. Proposed API contract

Owner approval is required before this is implemented. It reuses host resolution, membership authorization, and the existing session token. It does not add a second session system.

`POST /api/v1/platform/onboarding/web/login`

Request JSON:

```json
{ "username": "string", "password": "string" }
```

The instance comes only from the trusted request host (`Host`, or `X-Forwarded-Host` when the caller is a configured trusted proxy). The body must not carry an instance id, tenant id, application code, or database name.

Server behavior:

1. Resolve the host with the existing `ResolveRequest` path.
2. If the host is a product root, return the existing product-root rejection and do not check credentials.
3. If the host is unknown, malformed, unverified, ambiguous, suspended, or not ready, return the existing host error and do not check credentials.
4. Normalize the username. Look up one identity record. Compare the password with a password KDF verifier (not the SHA-256 helper used for OTP and session tokens).
5. Unknown username and wrong password return the same 401 problem, for example code `invalid-credentials` and detail `The username or password is not valid.` Do not say which part failed.
6. Apply a failed-attempt limit equivalent to the existing discovery limit: 5 failures per username per 15 minutes, then 429 `attempt-limit`.
7. After the credential matches, call the existing `AuthorizeWorkspace` for the server-resolved application and instance. Missing membership, another application, or another instance returns 403 `MembershipDenied` or `application-mismatch`. Suspended or unpaid state keeps the existing workspace availability rejection.
8. On success, issue the existing session token: raw token once in the JSON body, SHA-256 stored, 12-hour expiry, no query-string token. The following `POST /web/session` continues to re-resolve the host and re-check membership, so the browser cannot substitute another instance.
9. The response must not include a database name or connection string.

Credential storage, if approved later, belongs on the existing access identity record: a unique username and a password-hash field. It must not be a new identity service or a second user table.

Desktop and Mobile continue to use `POST /discovery` and `POST /discovery/verify`. Those routes stay limited to the installed-client ids.

## 6. Authentication and authorization test results

Not run. There is no username/password operation to test. Existing membership checks inside `OpenWeb` remain in `ApplicationLaunchTests` and were not modified.

## 7. Root-host regression results

Not re-run. `WebEntry` and host classification were not changed. The previous verification still stands: `localhost:5174`, `127.0.0.1:5174`, `localhost:5175`, and `127.0.0.1:5175` show product registration.

## 8. Invalid-subdomain regression results

Not re-run. Invalid-host handling was not changed. The previous verification still stands for `north-retail.localhost:5174`, `unknown.localhost:5175`, and a malformed host: “Address not available”, with no registration and no sign-in.

## 9. Desktop/Mobile discovery regression results

Not re-run. `InstalledEntry`, `AccountDiscovery`, and the OTP endpoints were not changed. `entry.test.tsx` still covers email/mobile discovery for the installed-client flow.

## 10. Browser verification evidence

No new browser login attempt was made. A password form cannot be authenticated, and no user record was given a password. The current source still mounts `AccountDiscovery` for a valid instance host, which is the screen previously observed at `http://commerce-e70f1bdd.localhost:5174/` and `http://academy-313d334c.localhost:5175/`.

## 11. Remaining limitations

- Web instance hosts still show email/mobile discovery until an approved username/password capability exists.
- OIDC validation exists only as a token validator and is not configured.
- Password visibility is not part of the shared `Input`.
- Native shells, production OTP delivery, and TLS remain separate unverified items.
- Plugin and permission checks beyond active membership and paid checkout remain the gap already recorded for `OpenWorkspace`.

## 12. Git status and commit status

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `943de9f6672cefe90da2a97ef45fcf8d0e581330` |
| Commit | None created. Nothing was staged, pushed, or merged. |

The only file added by this task is this report. Existing uncommitted work was left in place.

## Acceptance

Criteria 3, 4, 5, 7, 8, and 9 are not met because the required authentication capability is missing. The correction is not **Verified — Ready for Owner Review**. The launch-pad implementation remains **Implemented — Pending Owner Review**.
