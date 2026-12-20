# EAOS Phase 6D — Authenticated Plugin Registry API and SMP Administration

**Branch:** feature/EAOS-PLUGIN-REGISTRY-API-PHASE6D  
**Base:** Phase 6C final CI-validated commit d349c7d2383258ff94c0f7ccd90c329cef9deca6  
**Purpose:** Expose the Phase 6C publisher trust and release registry through authenticated EAOS Host APIs and an SMP administration workspace.

## 1. Authentication and authorization

All endpoints in `/api/v1/platform/registry` call the existing SMP identity service's `RequireSmpAdministrator` gate. That method validates the opaque bearer access token against the SMP identity database and requires the existing `ADMIN` role.

- No caller-supplied actor ID, role, permission header or publisher identity is trusted.
- The actor recorded in registry audit events is taken from the verified SMP identity session.
- No new identity store, password system, role or token format is introduced.
- Non-admin authenticated users receive 403; missing, invalid, expired or revoked sessions receive the existing identity errors.
- Registry API CORS is restricted to configured Studio/SMP origins and uses the existing Studio CORS policy.
- The browser sends the existing SMP bearer token. It does not send identity claims as authority.

## 2. API surface

Base route: `/api/v1/platform/registry`

| Method | Route | Operation |
|---|---|---|
| GET | `/releases?pluginId=` | List release summaries |
| GET | `/releases/{releaseId}` | Read release metadata, never package bytes |
| GET | `/releases/{releaseId}/download` | Download published/deprecated package |
| POST | `/packages` | Submit raw `.eaospkg` bytes for Phase 6B validation |
| POST | `/publishers` | Register publisher |
| GET | `/publishers/{publisherId}` | Read publisher status |
| PUT | `/publishers/{publisherId}/status` | Suspend/reactivate publisher |
| GET | `/publishers/{publisherId}/keys` | List enrolled public-key metadata |
| POST | `/publishers/{publisherId}/keys` | Enroll public key and plugin scope |
| POST | `/publishers/{publisherId}/keys/{keyId}/revoke` | Revoke a key |
| POST | `/releases/{releaseId}/publish` | Publish draft release |
| POST | `/releases/{releaseId}/deprecate` | Deprecate published release |
| POST | `/releases/{releaseId}/revoke` | Revoke release |
| GET | `/audit?subjectId=` | Read registry audit history |

Package upload uses the request body directly, with a 256 MiB application-level cap and Kestrel request-body limit set before reading. The Phase 6B package validator remains the authority for archive, manifest, artifact digest and signature verification. Package upload does not publish the release.

Duplicate key identity, package digest and plugin/version conflicts are returned as conflict responses. Package validation failures return a structured problem response.

## 3. SMP administration workspace

The DruChi Studio application now includes a **Plugin Registry** section in the SMP navigation (not the Studio-only entry point). The workspace provides:

- Publisher registration, lookup, suspension and reactivation.
- Public-key enrollment with algorithm and comma-separated plugin scope.
- Enrolled key listing and key revocation.
- Signed package selection and submission.
- Release listing, publish, deprecate, revoke and download actions.
- Status/error feedback and busy-state handling.

The screen uses the existing SMP sign-in session token and existing Studio host configuration. It does not create a separate login, store private keys, or add client-side authorization claims.

## 4. Runtime and installation boundary

Phase 6D only exposes the registry. It does not:
- install packages or load plugin assemblies;
- execute package code or tenant migrations;
- mutate Application Plugin Setup or application composition;
- activate/deactivate runtime plugins;
- provision tenant databases;
- modify canonical metadata tables or the runtime contribution catalogue.

A published release remains a registry artifact, not an installation instruction. Any future installation pipeline must independently verify registry release state, package digest, publisher trust, compatibility and installation authorization before execution.

## 5. Files changed

- `src/server/EAOS.Host/PlatformFoundation/PluginRegistryEndpoints.cs`
- `src/server/EAOS.Host/Program.cs`
- `src/server/EAOS.Host/EAOS.Host.csproj`
- `src/clients/web/druchi-studio/src/management/PluginRegistryConsole.tsx`
- `src/clients/web/druchi-studio/src/management/plugin-registry-console.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/routing/studioRoutes.ts`
- `src/clients/web/druchi-studio/src/routing/entryPoints.ts`
- `src/clients/web/druchi-studio/src/styles.css`
- `.github/workflows/eaos-phase6d-registry-admin-validation.yml`

## 6. Validation and deployment

The Phase 6D workflow runs .NET restore/build, package tests, registry tests, the focused SMP registry console test and the Studio production build. The full Host test project is not run in Linux CI because its test collection initializer requires a SQL Server Express instance; owner-side SQL-backed Host verification remains separate. A full Studio test-suite attempt also exposed four existing Theme Builder test failures (the tests cannot find the Dark radio option); the new Plugin Registry console test passed in that run and is isolated in the Phase 6D workflow.

The Phase 6C SQL schema must already be deployed explicitly before registry endpoints can read/write durable registry records. This phase does not execute that SQL script or seed publisher records. No production database, tenant or application instance was changed by the implementation.

## 7. Acceptance checklist

- [x] SMP bearer-session verification using existing identity service.
- [x] Existing SMP ADMIN role required for every registry endpoint.
- [x] Verified session user used as registry audit actor.
- [x] Publisher and public-key management endpoints.
- [x] Package upload and release lifecycle endpoints.
- [x] Authenticated release download.
- [x] Bounded package request body.
- [x] SMP-only Plugin Registry navigation entry.
- [x] Registry administration workspace.
- [x] Frontend test added for authenticated SMP route and release loading.
- [x] Phase 6D CI build/test workflow passed (run 50646848740).
- [ ] Owner-side browser verification against a deployed Phase 6C registry schema.

## 8. CI evidence

Validated by [EAOS Phase 6D CI run #9](https://github.com/druchistudio/EAOS/actions/runs/50646848740):

- Full solution Release build: succeeded.
- Phase 6B package tests: 10 passed.
- Phase 6C registry tests: 7 passed.
- Focused SMP Plugin Registry console test: 1 passed.
- DruChi Studio/SMP production build: succeeded.
- Restore, pnpm installation and all workflow steps: succeeded.

The complete Studio frontend suite was also attempted during an earlier validation run and reported four failures in existing Theme Builder tests related to the missing accessible `Dark` radio option; the new Plugin Registry console test passed. The Phase 6D workflow isolates the new console test and still builds the entire Studio application. The Host test project is excluded from Linux CI because its fixture initializes a SQL Server Express database; that suite requires owner-side SQL Express validation.

## 9. Next phase

Phase 6E should cover publisher-facing onboarding and release submission, API rate/abuse controls, operational telemetry, and registry storage scaling. It must not combine package publication with installation or runtime activation.
