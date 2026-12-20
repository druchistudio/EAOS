# EAOS Phase 6G — Plugin Upgrade, Rollback and Version Management

**Branch:** `feature/EAOS-PLUGIN-UPGRADE-ROLLBACK-PHASE6G`
**Base:** Phase 6F validated commit `3d3fa5bf3d0314992c4e8012b64ef57137381934`
**Scope:** Version history, upgrade/rollback orchestration contracts, durable operation journal, preflight and recovery rules.

## 1. Why Phase 6G is required

Phase 6F deliberately enforces one installation record per plugin/application instance and rejects a different package digest. That is safe for first installation but cannot represent a release transition. Phase 6G adds a version ledger and operation journal without weakening the Phase 6F trust boundary.

This phase does not introduce package-driven assembly loading. Only exact versions registered by the trusted Host can execute.

## 2. Version model

A plugin/application instance has one **active runtime version** at a time, but can retain multiple immutable version records:

- **Current** — version selected as the active runtime version.
- **Previous** — the immediately preceding version retained as a rollback candidate.
- **Retained** — another installed version retained for audit/recovery.
- **Retired** — retained metadata only; not eligible for activation.

A version record binds the plugin ID, semantic version, registry release ID, package SHA-256, trusted provider identity, installation ID and tenant migration watermark. The package digest and release identity are immutable. Re-publishing a version with different bytes is not an upgrade; it is a registry conflict.

The existing `PluginInstallation` row remains the stable per-plugin/per-instance anchor. Version rows are children of that anchor. This removes the Phase 6F one-row-per-version conflict without weakening its unique anchor.

## 3. Upgrade operation

An upgrade is an explicit SMP administrator operation with a durable operation ID and idempotency key. Its phases are:

1. **Preflight** — validate current installation state, target release Published status, active publisher/key, package digest/signature, application compatibility, explicit Plugin Setup, dependencies, exact trusted Host provider, and migration compatibility.
2. **Stage** — retain target package by digest and create immutable target version record.
3. **Capture checkpoint** — record current version, release/digest, migration watermark, and recovery metadata before any tenant mutation.
4. **Apply migrations** — invoke only Host-registered migration sources through the existing dependency-resolved tenant migration pipeline. Record each migration result and watermark.
5. **Switch runtime** — use the existing ModuleLifecycle/explicit trusted runtime provider to switch to the exact target version.
6. **Commit** — atomically mark target Current, prior Current Previous, and operation Completed.

The runtime switch must not be attempted until migration work has completed successfully. A failed pre-switch migration leaves the old runtime version current. Partial migration outcomes remain journaled and are not erased.

## 4. Rollback semantics

Rollback is a new audited operation referencing the target historical version and the upgrade operation being reversed. It is **not** deletion or reversal of audit history.

- Rollback is allowed only to a retained version with the same plugin ID and application instance.
- Publisher/key trust and the historical release's current authorization are revalidated. Revoked releases are not silently reactivated.
- The exact historical trusted Host provider must still be registered.
- Tenant schema compatibility must be proven by plugin-declared compatibility metadata and the Host migration history.
- Down migrations are never run automatically. Destructive schema downgrade is prohibited by default.
- If the target version cannot safely run against the current schema, the operation stops in NeedsIntervention. It must not claim rollback success.
- If runtime switching fails after a schema change, the operation records the failure and invokes only an explicitly supported compensating runtime switch. Otherwise it remains NeedsIntervention for owner/operator recovery.

Rollback therefore means restoring a trusted runtime version while preserving forward-compatible tenant schema. It does not promise database time-travel.

## 5. Concurrency and idempotency

A per-(ApplicationInstanceId, PluginId) operation lease prevents concurrent upgrade/rollback/deactivate operations. Every state transition uses an expected version/state and optimistic concurrency token. Repeated requests with the same idempotency key return the existing operation; a different key cannot start while an operation is non-terminal.

All operation events and migration checkpoints are append-only. State tables are mutable projections; the event journal is the audit source. A terminal failure can be retried only through a new operation after preflight, not by rewriting prior events.

## 6. Failure matrix

| Failure point | Required behavior |
|---|---|
| Preflight / package validation | No tenant mutation; operation Failed |
| Artifact staging | Old runtime remains current; retry only with same digest |
| Checkpoint capture | No migration or runtime switch |
| Migration failure | Old runtime remains current; persist per-migration outcomes; no automatic down migration |
| Runtime switch failure | Keep old version if switch was atomic; otherwise NeedsIntervention and explicit compensation |
| Commit failure after switch | Reconcile runtime against durable journal before accepting another operation |
| Rollback compatibility failure | NeedsIntervention; do not execute destructive downgrade |

## 7. Existing EAOS integration boundaries

- Registry: Phase 6C `IPluginRegistryStore`, published release, publisher and key trust.
- Package: Phase 6B signature, manifest, archive and digest validator.
- Installation: Phase 6E/6F content-addressed private package store and per-instance installation anchor.
- Composition: explicit Application Plugin Setup and existing dependency resolver.
- Migration: Host-registered `IPluginTenantMigrationSource` and existing `PrepareDatabase → MigrationsFor → TenantSqlDatabase.Apply` pipeline.
- Runtime: exact trusted Host registration and existing ModuleLifecycle; no dynamic package assembly loading.
- SMP: existing authenticated administrator session; actor derived from verified session.

## 8. Host provider capability gate

Phase 6F currently resolves one Host catalogue version per plugin. A true side-by-side upgrade requires the Host to expose exact-version provider capabilities for both current and target versions. Until that capability exists, the upgrade service must reject the operation with `runtime-version-not-available`. It must never infer compatibility from package contents or silently substitute the current Host version.

The Phase 6G contract intentionally separates orchestration from this provider capability. A future implementation can support multiple trusted in-process versions without changing registry trust or tenant ownership.

## 9. Database additions

`database/installation/PluginVersionManagement.sql` adds:

- `PluginInstallationVersion` — immutable version/release/digest ledger.
- `PluginVersionOperation` — mutable operation projection and concurrency token.
- `PluginVersionOperationEvent` — append-only lifecycle journal.
- `PluginVersionMigrationCheckpoint` — append-only migration outcomes and watermark.

The SQL source is embedded in EAOS.Host and applied automatically by the SaaS Management startup migration runner after the Plugin Installation migration. Operators do not run this script manually. No tenant schema is changed by the control-plane startup migration.

## 10. Phase 6G acceptance boundary

This phase establishes the durable model, transition rules, failure semantics, and testable contracts. It does not activate upgrades until exact-version trusted runtime providers and tenant migration compatibility declarations are implemented and verified. No tenant schema is downgraded, no package content is executed, and no installed plugin is automatically changed.

Owner-side SQL Server startup verification and browser verification remain required. No PR, merge, or production deployment is included.
