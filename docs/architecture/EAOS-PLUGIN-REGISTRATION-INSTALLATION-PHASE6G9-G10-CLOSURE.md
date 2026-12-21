# EAOS Plugin Registration and Installation — Phase 6G.9 and 6G.10 Closure Record

## Scope

This record closes the implementation work for plugin version upgrade and runtime rollback within Plugin Registration and Installation. It does not expand into plugin authoring, new plugin development, or unrelated EAOS platform work.

## Phase 6G.9 — Upgrade integration and recovery validation

The Phase 6G.8 implementation already provides:
- immutable release artifact staging and exact package digest revalidation;
- exact Host-registered version runtime and migration provider resolution;
- tenant migration execution through the existing plugin-owned schema pipeline;
- authoritative schema-ledger watermark publication after successful migration batches;
- idempotent replay after migration completion and after atomic version promotion;
- atomic promotion of version state, active runtime binding, and active schema watermark;
- fail-closed handling for schema drift and migration failures.

Validation performed in CI on the implementation branch:
- full solution Release build;
- Plugin Packaging tests;
- Plugin Registry tests;
- Plugin Installation tests;
- Host versioned-provider registry tests.

The integration boundary is SQL Server and the real tenant database. A GitHub-hosted unit/build workflow does not prove that an operator's existing or fresh SMP database has applied every startup migration, or that a live tenant upgrade succeeds against that database. Those checks must be performed in the connected development environment before owner acceptance. No claim of live SQL Server integration is made by this document.

## Phase 6G.10 — Safe runtime-only rollback

Added PluginVersionRollbackExecutionService and authenticated SMP endpoint:

POST /api/v1/platform/installation/version-operations/{operationId}/rollback

Rollback contract:
1. The operation must be a Rollback in PreflightPassed or resumable Compensating state.
2. The source must be the Current version; the target must be a retained Previous or Retained version.
3. The authoritative tenant schema must be readable, valid, and free of failed migrations.
4. The retained target runtime must explicitly support the current tenant schema.
5. Exact Host-registered runtime and migration provider identities must still match immutable version provenance.
6. Host validates that the retained version can participate in the application instance's explicit Plugin Setup and dependency composition.
7. The operation enters Compensating, then the SQL version store atomically promotes the retained target to Current, changes the source to Previous, updates the per-instance active runtime binding, and republishes the unchanged authoritative schema watermark.
8. The service verifies all promoted state before recording RolledBack.

**No tenant down-migrations are executed.** Rollback is intentionally runtime-only. If the previous runtime cannot support the current schema, rollback is rejected before promotion. This avoids destructive schema reversal and does not pretend that a logical schema-ledger checkpoint is a physical SQL Server backup.

Recovery:
- If the process stops before atomic promotion, retry revalidates the operation and continues.
- If promotion commits but the RolledBack event is not written, retry detects the already-promoted version states and active watermark and completes the operation journal.
- If promotion cannot be verified, the operation is not silently marked successful; it requires intervention.

## Closure boundary

The implementation work for 6G.9 and 6G.10 is scoped to Plugin Registration and Installation. Owner acceptance still requires the live SQL Server deployment checks described above. This is a validation boundary, not a request to create another phase or broaden the workstream.
