# EAOS Phase 6G.4 — Tenant Schema Version Ledger and Host Reader Integration

## Tenant database ledger

Each tenant database now receives an additive platform-owned table, `platform.PluginSchemaVersion`, with one row per plugin:
- `PluginId` (primary key)
- `SchemaVersion` (semantic tenant schema version)
- `MigrationWatermark` (highest successful plugin migration execution order)
- `UpdatedAtUtc`

The table is created idempotently by `TenantSqlDatabase.EnsurePlatform`. Existing databases are not assigned an inferred schema version. A missing row remains unknown.

## Atomic watermark updates

Trusted versioned migration contributions supply their declared tenant schema version. After each migration script is confirmed successful (including a previously successful ledger entry revalidated against the exact trusted provider), the Host records the schema version and the maximum successful execution order for that plugin in a serializable transaction. Failed migration history prevents the watermark from advancing.

Schema version and plugin release version remain independent. The ledger stores the schema version from `PluginTenantSchemaCompatibility.SchemaVersion`, never `PluginVersion`.

## Host reader

`HostPluginTenantSchemaStateReader` resolves the durable plugin installation record to its application instance and asks `OnboardingService` to read the state from that instance's tenant database. The reader checks installation/plugin identity and cancellation. It does not infer or synthesize state.

The compatibility resolver, preflight and operation-preflight service are registered in Host dependency injection.

## Existing tenant databases

No automatic backfill is performed from historical release-version fields. When the currently trusted migration provider revalidates a successful migration script during normal tenant preparation, the Host can establish the corresponding declared schema watermark. If no trusted successful migration exists, preflight remains blocked until a controlled reconciliation/migration supplies an authoritative state.

## Validation

Tests cover installation-to-instance reader resolution and plugin identity mismatch, plus the Phase 6G.3 compatibility preflight fixture correction. Build/test results are tracked by the Phase 6G workflow.
