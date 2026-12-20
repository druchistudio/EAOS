# EAOS Phase 6F — Trusted Runtime Provider Integration and SMP Installation Management

**Branch:** `feature/EAOS-PLUGIN-RUNTIME-SMP-PHASE6F`  
**Base:** Phase 6E validated commit `34027e4085f91bae304931c40274136f41a3c4b4`  
**Status:** Implementation complete; CI validation passed.

## 1. Objective

Phase 6F connects the Phase 6E installation lifecycle to existing trusted EAOS runtime services and exposes installation operations in SMP.

It does not create a second plugin execution engine. It uses:

- `HostPluginRegistration` for explicit first-party contribution registration.
- `PluginContributionRegistry` for trusted in-process runtime contribution sources.
- `PlatformCatalogue` and the existing `ModuleRegistry` for trusted Host plugin manifests.
- `OnboardingService` and its existing `ModuleLifecycle` for composition activation/deactivation.
- `TenantSqlDatabase.Apply` and existing `PluginContributionRegistry.MigrationsFor` for plugin-owned tenant migration scripts.

A package's DLLs, SQL files or other artifacts are never loaded or executed from the package directory.

## 2. Trusted runtime provider rule

A plugin is eligible for runtime operations only when all of the following are true:

1. The plugin ID and exact version exist in the Host's loaded platform catalogue.
2. The existing Host `ModuleRegistry` contains the matching module manifest.
3. The existing `PluginContributionRegistry` contains a runtime contribution source for the plugin.
4. The target application instance's Application Plugin Setup already selects the plugin.
5. The resolved application composition authorizes the plugin before tenant migrations are applied.
6. The registry release, publisher and signing key are revalidated before both installation and activation.
7. The signed package identity and digests match the immutable registry release.
8. The package declares support for the target application.
9. Every package dependency is selected in the target instance and its declared semantic-version range matches the Host-registered dependency version.

This is explicit trusted in-process registration, not package-driven assembly discovery. A publisher cannot add executable code by uploading a package.

## 3. Runtime bridge

Added `OnboardingPluginInstallationBridge`, which implements the Phase 6E composition and runtime gate interfaces.

The bridge delegates to the existing OnboardingService:

| Installation operation | Existing EAOS mechanism |
|---|---|
| Composition selection | `ManagementInstance` and stored instance Plugin Setup |
| Dependency version validation | EAOS `SemanticVersionRange` contract |
| Tenant migrations | `PrepareDatabase` → `MigrationsFor` → `TenantSqlDatabase.Apply` |
| Runtime activation | Existing `ModuleLifecycle` via `Activate` |
| Runtime deactivation | Existing `ModuleLifecycle.Deactivate` and optional Plugin Setup removal |

Tenant migrations are sourced only from Host-registered `IPluginTenantMigrationSource` implementations. The existing migration history uses `Succeeded` as its successful status and makes repeat execution idempotent.

The migration operation may apply pending migrations for the complete selected instance composition, in the existing dependency-resolver order. It does not execute package-supplied migration artifacts.

## 4. Authenticated SMP API

Base route: `/api/v1/platform/installation`

Every endpoint validates the existing SMP bearer session through `IdentityAuthenticationService.RequireSmpAdministrator`. The audit actor is the verified session user ID; caller-supplied actor or role headers are not trusted.

| Method | Route | Operation |
|---|---|---|
| GET | `/records?instanceId=` | List installation records |
| GET | `/records/{installationId}` | Read installation record |
| GET | `/records/{installationId}/events` | Read append-only lifecycle events |
| POST | `/releases/{releaseId}/stage` | Verify and stage a published release for an explicitly selected instance |
| POST | `/records/{installationId}/install` | Run trusted Host tenant migration pipeline |
| POST | `/records/{installationId}/activate` | Activate through existing Host ModuleLifecycle |
| POST | `/records/{installationId}/deactivate` | Deactivate through existing Host ModuleLifecycle |

SMP installation routes use the existing Studio CORS policy. No client database name, connection string or tenant database selector is accepted.

## 5. SMP administration workspace

Added **Plugin Installation** to the SMP-only navigation.

The workspace:

- Lists ready application instances using the existing management API.
- Lists published registry releases.
- Stages a release for a selected application instance.
- Displays installation records and states.
- Provides Install, Activate and Deactivate actions according to state.
- Uses the existing SMP bearer token and the configured EAOS Host URL.
- Displays API validation failures without pretending that an operation succeeded.

The workspace is separate from the Plugin Registry publisher/release administration screen.

## 6. Storage and configuration

The Host registers:

- `SqlPluginInstallationStore` using the existing SaaS Management connection.
- `FilePluginInstallationArtifactStore` using a private package directory.
- `PluginInstallationService` and the trusted OnboardingService bridge.

Optional setting:

~~~json
{
  "PlatformInstallation": {
    "PackageDirectory": "D:\\EAOSData\\plugin-packages"
  }
}
~~~

If omitted, the default is `<content-root>/data/plugin-packages`. Host startup rejects a configured path inside the web root. The directory must remain service-owned and non-public.

The Phase 6E `database/installation/PluginInstallation.sql` schema still requires explicit deployment to SaaSManagementDB. Host startup does not run it.

## 7. Recovery and lifecycle behavior

- Registry release status, publisher status and signing-key validity are rechecked before install and activation; a subsequently deprecated/revoked release or suspended publisher cannot progress.
- Failed install attempts are recorded as `Failed` with a stable failure code and bounded detail.
- A failed installation can be retried only with the same immutable package digest.
- Activation is idempotent through the existing ModuleLifecycle. A failed activation from Installed is recorded as Failed.
- Deactivation removes an optional plugin from the instance's selected Plugin Setup after checking mandatory-plugin and dependent-plugin constraints. The record remains retained as Deactivated.
- Reactivation requires the plugin to be selected again in Application Plugin Setup before the activation action is accepted.
- A different package version for the same plugin/instance is rejected; upgrade and rollback remain deferred.

## 8. Security boundaries

- No dynamic assembly loading, reflection scanning, package extraction or execution.
- No publisher-supplied SQL execution.
- No bypass of Application Plugin Setup.
- No bypass of the existing module dependency resolver or entitlement authorization during Host activation.
- No tenant database name or connection string is accepted from SMP.
- No automatic registry or installation schema deployment.
- No changes to the canonical authoring/runtime metadata stores, Core/shared UI engines or GST business implementation.

## 9. Validation

The Phase 6F workflow validates:

- Full solution Release build.
- Phase 6B package tests.
- Phase 6C registry tests.
- Phase 6E installation tests.
- Focused Plugin Registry and Plugin Installation SMP console tests.
- DruChi Studio/SMP production build.

Owner-side SQL Server validation and browser verification against deployed registry/installation schemas remain separate.

## 10. CI evidence

Validated by [EAOS Phase 6F CI run #11](https://github.com/druchistudio/EAOS/actions/runs/50650011094):

- Full solution Release build: succeeded.
- Phase 6B package tests: 10 passed.
- Phase 6C registry tests: 7 passed.
- Phase 6E installation tests: 5 passed.
- SMP Plugin Registry and Plugin Installation console tests: 2 passed.
- DruChi Studio/SMP production build: succeeded.
- Failed or skipped tests: 0.

## 11. Acceptance checklist

- [x] Bridge to existing Host module registry and explicit PluginContributionRegistry.
- [x] Require exact Host plugin ID/version and registered runtime contribution source.
- [x] Enforce explicit Application Plugin Setup selection.
- [x] Enforce package dependency version ranges against selected Host-registered dependencies.
- [x] Reuse existing dependency resolver and ModuleLifecycle for activation.
- [x] Reuse existing tenant migration history and idempotent migration pipeline.
- [x] Authenticated SMP installation API.
- [x] Verified SMP session user recorded as actor.
- [x] SMP-only Plugin Installation workspace.
- [x] Private package directory configuration with web-root guard.
- [x] Failure recording and same-digest retry.
- [x] Final CI validation passed (run 50650011094).
- [ ] Owner-side schema deployment and browser verification.

## 12. Next phase

The next phase should focus on installation operations beyond the initial one-version-per-instance lifecycle: safe upgrades, rollback, multi-version coexistence and recovery orchestration. Dynamic third-party code loading remains out of scope until an isolated execution model is separately designed and approved.
