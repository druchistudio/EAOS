# EAOS Phase 6G.3 — Migration Compatibility Preflight Integration

## Purpose

Phase 6G.3 adds a read-only compatibility gate to the durable plugin version operation journal. The gate runs before staging, migration checkpoint capture, tenant migration, or runtime activation.

## Authoritative tenant schema state

The tenant migration ledger currently stores migration identifiers, plugin release versions, status, schema ownership and execution order. It does not store a semantic tenant schema version. Since plugin release versions and tenant schema versions are independent, the PluginVersion field in platform.MigrationHistory must never be interpreted as a schema version.

The preflight consumes IPluginTenantSchemaStateReader. A Host implementation must read an authoritative, plugin-scoped schema version and migration watermark from the tenant database. Missing, untrusted, malformed, failed, or mismatched state is rejected. A schema version must not be inferred from package metadata or release versions.

## Upgrade preflight

1. Validate that operation and source/target records identify the same installation and plugin.
2. Read authoritative tenant schema version and migration watermark.
3. Require the source version record watermark to equal the observed tenant watermark.
4. Reject failed migration history.
5. Require the source runtime provider to support the observed tenant schema.
6. Require the exact target migration provider to accept the observed schema as a migration starting point.
7. Require the target runtime provider to support the target schema declared by the migration provider.
8. Require runtime and migration compatibility contracts to agree.
9. Only then transition Requested to PreflightPassed.

A rejected preflight transitions Requested to Failed with a stable failure code. It performs no tenant schema mutation.

## Rollback preflight

Rollback does not execute down migrations. It is permitted only when the retained target runtime is explicitly declared compatible with the tenant current schema. If it is not, the operation is rejected and requires a separately designed recovery/migration path.

## Safety and remaining integration boundary

PluginVersionCompatibilityPreflight is read-only. PluginVersionOperationPreflightService persists the decision in the existing operation journal using its concurrency token.

The current Host tenant migration ledger does not yet expose an authoritative semantic schema-version watermark. Consequently, the Host-side IPluginTenantSchemaStateReader adapter and tenant-ledger schema-version persistence must be completed before this gate can be enabled for production operations. Do not wire a reader that guesses from PluginVersion. This phase establishes and tests the fail-closed orchestration boundary; it does not claim upgrade/rollback execution or runtime switching is complete.
