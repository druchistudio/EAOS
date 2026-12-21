# EAOS Phase 6G.2 — Tenant Schema Compatibility Contracts

**Branch:** `feature/EAOS-PLUGIN-UPGRADE-ROLLBACK-PHASE6G-COMPLETION`

## Purpose

A trusted runtime provider being available for an exact plugin version does not prove that its code can safely run against a tenant's existing schema. Phase 6G.2 makes this compatibility declaration explicit and evaluates it before a version transition is permitted.

The declaration is supplied by Host-registered, versioned providers. Package metadata is not an executable or authoritative compatibility source.

## Contract

Each versioned runtime and migration provider declares the same `PluginTenantSchemaCompatibility`:

- **SchemaVersion** — schema level represented by the release after its migrations have been applied.
- **RuntimeCompatibleSchemaVersionRange** — semantic-version range of tenant schemas against which this runtime is declared compatible.
- **MigrationSourceSchemaVersionRange** — semantic-version range of starting tenant schemas from which this release's migration source can upgrade.

The tenant schema version is independent of the plugin release version: a plugin release may leave the schema unchanged. Semantic version ranges use the EAOS Contracts implementation; malformed ranges are rejected. An inverted range is valid syntax but matches no schema version.

## Preflight rules

### Upgrade

An upgrade from tenant schema version S to target release T is eligible only when:

1. The exact target runtime provider is registered.
2. The exact target migration provider is registered.
3. Both providers declare identical compatibility contracts.
4. The target migration provider accepts S in its migration-source range.
5. The target runtime provider accepts the target schema version.

### Rollback

A historical runtime R may be restored only when:

1. The exact historical runtime and migration providers remain registered and trusted.
2. Their compatibility contracts match.
3. The historical runtime's runtime-compatible range includes the tenant's current schema version.

No down migration is implied. If the old runtime does not support the current schema, rollback must stop for operator intervention.

## Registration validation

The Host registry rejects versioned providers with invalid semantic versions, missing compatibility declarations, runtime declarations that do not support their own declared schema, duplicate or empty migration IDs, migration scripts whose declared version differs from the provider version, and conflicting compatibility declarations for the same exact provider identity.

## GST baseline

GST 1.0.0 currently declares schema version 1.0.0, runtime compatibility `=1.0.0`, and migration source compatibility `=1.0.0`. This is intentionally conservative: no forward-schema rollback compatibility is claimed until a later GST release is implemented and tested.

## Scope boundary

This phase supplies declarations and deterministic registry-level evaluators. It does not run upgrade/rollback operations, infer tenant schema state from package files, or execute down migrations. The orchestration layer must supply a schema version grounded in the tenant migration history before calling these evaluators.
