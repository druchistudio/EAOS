# EAOS Phase 6G.7.9 — Independent Target Release Artifact Staging

## Objective

Separate the durable identity of a published plugin release artifact from the per-application-instance plugin installation identity. A target release must be verifiably staged while the source installation remains Current and its active-version binding remains unchanged.

## Implemented

### Independent release artifact record

Added `installation.PluginReleaseArtifact` and the `PluginReleaseArtifact` model.

The record stores:
- Artifact ID and registry release ID.
- Plugin ID and semantic release version.
- Package SHA-256 and manifest SHA-256.
- Exact Host-registered trusted runtime/migration provider identity.
- Content-addressed package location, staging timestamp and actor.

The table intentionally has **no InstallationId or ApplicationInstanceId**. Its unique key is (RegistryReleaseId, PackageSha256), so the same immutable release artifact can be staged once and reused by multiple application instances without creating another active installation.

Artifact provenance is append-only. SQL triggers reject updates and deletes. The SQL store treats an exact replay as idempotent and rejects a replay that attempts to associate different immutable metadata with the same release/digest key.

### Staging service

Added `PluginReleaseArtifactStagingService`.

It:
1. Requires a Published registry release and an Active publisher.
2. Revalidates the publisher signing key status, plugin authorization and validity window.
3. Requires the exact release version to have an explicitly registered trusted runtime/migration provider pair.
4. Validates the signed package and matches package digest, manifest digest, plugin ID and version against the immutable registry release.
5. Stores package bytes using the existing content-addressed artifact store.
6. Persists independent release-artifact provenance.

It does **not**:
- Create or mutate `installation.PluginInstallation`.
- Run tenant migrations.
- Activate/deactivate a runtime.
- Change `installation.PluginInstallationVersion`.
- Change `installation.PluginActiveVersionBinding`.
- Load assemblies from the package.

### Host integration

Added `PluginStagedTargetVersionRecordService` to attach a staged global artifact to the existing installation's immutable version ledger. It verifies plugin identity, exact Host provider identity and authoritative tenant schema state, then creates a `Retained` target version record under the existing InstallationId. It never creates a second installation row.

Added authenticated SMP endpoints under `/api/v1/platform/installation`:
- `POST /release-artifacts/{releaseId}/stage` — validate and stage a published release without tenant or runtime mutation.
- `GET /release-artifacts?pluginId={pluginId}` — list staged artifacts, optionally filtered by plugin.
- `GET /release-artifacts/{artifactId}` — retrieve immutable artifact provenance.
- `POST /records/{installationId}/staged-target-versions` — attach a staged artifact to the existing installation's version ledger using request body `{ "artifactId": "..." }`.

- Added checksum-tracked startup migration `202612210001_PluginReleaseArtifact`.
- Embedded the SQL migration in EAOS.Host.
- Registered `IPluginReleaseArtifactStore` and `PluginReleaseArtifactStagingService` in Host DI.

### Validation tests

Added policy and target-resolution tests for valid immutable release identity, invalid digest, invalid semantic version, and trusted-provider identity drift.

## Execution boundary

Phase 6G.7.9 establishes a durable, independent target-artifact staging capability. It does not complete the Phase 6G.6 Host execution adapter. The adapter must later resolve the staged artifact by exact registry release ID and digest, revalidate the recorded provider identity, and stage it for a specific operation without promoting it or changing the active binding.

The existing one-installation-per-(application instance, plugin) constraint remains in place. This phase deliberately avoids creating a second `PluginInstallation` row or weakening that constraint.

## Remaining work before real upgrade execution

1. Implement the Host `IPluginVersionExecutionAdapter` against this independent release artifact store.
2. Ensure operation staging is idempotent and validates target release ID, package digest, plugin/version and trusted provider identity against the immutable target version record.
3. Add operation-specific staging state or linkage without converting the staged release artifact into an active installation.
4. Preserve the authoritative post-migration watermark for subsequent operations while keeping immutable release provenance intact; the current version-record watermark is captured at target-record creation and is not itself advanced by this phase.\n5. Implement target-version migration execution through the exact Host-registered provider and the authoritative tenant schema ledger.
5. Atomically switch the per-instance active binding and promote version records only after migration verification.
6. Validate upgrade interruption/replay, per-instance isolation and rollback compatibility in CI.

## Safety invariant

**Staging is not activation.** A staged release artifact is a globally reusable immutable package reference. Only the later version-operation execution path may change the per-instance Current version and its active runtime binding.
