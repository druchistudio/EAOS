# EAOS SaaS Management Database Startup Migrations

**Branch:** `feature/EAOS-PLATFORM-STARTUP-MIGRATIONS`

## Purpose

EAOS control-plane schema deployment is application-managed. Operators must not need to run the Plugin Registry, Plugin Installation or Plugin Version Management SQL files manually.

## Startup behavior

Before middleware, endpoint mapping or request handling is started, EAOS.Host resolves its configured `SaaSManagementDB` connection and runs `SaaSManagementStartupMigrationRunner`.

The runner:
- Acquires an exclusive SQL Server application lock scoped to the SaaS Management database.
- Creates `eaos.SchemaMigration` when absent.
- Loads the ordered, embedded migration resources shipped in the Host assembly.
- Computes a SHA-256 checksum for each migration.
- Skips already-applied migrations only when the stored checksum matches.
- Executes pending GO-separated SQL batches in a transaction and records the migration ID/checksum.
- Rolls back and prevents Host startup if a migration fails or an applied migration's checksum has changed.
- Releases the application lock with the transaction.

## Migration order

| Migration ID | Embedded source | Target |
|---|---|---|
| `202612200001_PluginRegistry` | `database/registry/PluginRegistry.sql` | `registry` |
| `202612200002_PluginInstallation` | `database/installation/PluginInstallation.sql` | `installation` |
| `202612200003_PluginVersionManagement` | `database/installation/PluginVersionManagement.sql` | `installation` |

The source SQL files are embedded into EAOS.Host at build time. They remain in the repository for review and change control; they are not a manual deployment step.

## Boundaries

This runner targets only the configured SaaSManagementDB. It does not provision tenant databases, execute plugin package SQL, or apply plugin-owned tenant migrations. Tenant plugin migrations continue to run through the trusted plugin installation/runtime pipeline and explicit Application Plugin Setup.

## Deployment and operations

A fresh installation creates the migration history and all three schemas automatically on Host startup. An existing installation receives only migrations absent from its history. A migration failure is a startup failure by design: the Host must not serve registry or installation requests against a partially upgraded control-plane database.

The SQL principal used by EAOS.Host must have permissions to create schemas/tables/indexes/triggers and acquire application locks in SaaSManagementDB. Connection-string secrets remain in deployment configuration and are not stored in source control.

## Verification still required

CI build/test validation does not substitute for an actual SQL Server startup test. Owner-side verification must start EAOS.Host against an empty dedicated SaaS Management test database, verify all expected objects and migration history rows, restart Host to confirm no migration is repeated, and verify a subsequent application version applies only its pending migration.
