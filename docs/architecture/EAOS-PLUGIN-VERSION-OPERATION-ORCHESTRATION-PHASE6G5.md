# EAOS Phase 6G.5 — Version Operation Orchestration Integration

## Scope

Phase 6G.5 connects version-record creation and version-operation requests to the authoritative tenant schema ledger and compatibility preflight service. It does not execute package code, tenant migrations, runtime activation, or rollback compensation.

## Authoritative version-record creation

`PluginVersionOperationOrchestrationService.RecordVersionAsync` is the application service path for creating a version record.

Before writing a record it:
1. Resolves the existing installation and requires an Installed, Active, or Deactivated state.
2. Resolves the exact Host-registered runtime and migration provider pair for `(PluginId, PluginVersion)`.
3. Reads tenant schema state through `IPluginTenantSchemaStateReader`.
4. Requires authoritative schema state, matching plugin identity, a valid non-negative migration watermark, and no failed migration history.
5. Persists the schema migration watermark in the immutable version record, alongside the exact trusted provider identity.

No watermark is inferred from plugin release version or package metadata. Existing duplicate version identity is treated idempotently only when the immutable watermark agrees; conflicting watermark data is rejected for operator reconciliation.

Endpoint:
- `POST /api/v1/platform/installation/records/{installationId}/versions`
- Body: `{ "state": "Current" }` (or Previous / Retained)
- Trusted provider identity is resolved by Host; it is not accepted from the caller.

## Operation request and preflight

Endpoint:
- `POST /api/v1/platform/installation/records/{installationId}/version-operations`
- Body: `{ "kind": "Upgrade", "sourceVersionRecordId": "...", "targetVersionRecordId": "...", "idempotencyKey": "..." }`

The orchestration service verifies both version records belong to the requested installation and plugin, creates/reuses the durable Requested operation, then invokes `PluginVersionOperationPreflightService`.

Only a successful preflight can transition Requested → PreflightPassed. A rejected preflight transitions Requested → Failed with a stable failure code and recorded detail. Idempotency-key reuse with different intent is rejected by the durable store.

Preflight enforces authoritative tenant schema state, source watermark equality, no failed migration history, exact source runtime compatibility, target migration compatibility for upgrades, and retained target runtime compatibility for rollback without down-migrations.

## Execution boundary

The current Host runtime bridge can install/activate a trusted plugin version using the existing installation pipeline, but the version-operation journal is not yet wired to a safe replacement-installation and runtime-composition transaction. Therefore Phase 6G.5 deliberately stops at PreflightPassed. No API in this phase advances an operation to Staged, CheckpointCaptured, MigrationsApplied, RuntimeSwitched, or Completed.

This avoids falsely reporting an upgrade/rollback as orchestrated when target installation identity, tenant migration checkpointing, and exact per-instance runtime binding are not yet transactionally integrated. Those remain subsequent orchestration work.

## Operational safety

- Unknown schema state, failed migrations, invalid schema versions, missing trusted providers, or watermark drift block version-record creation or preflight.
- Rollback is runtime compatibility only; no automatic down-migration is introduced.
- Operation events and version records remain durable and append-only under existing SQL store protections.
- Caller-supplied provider identities are not trusted.
