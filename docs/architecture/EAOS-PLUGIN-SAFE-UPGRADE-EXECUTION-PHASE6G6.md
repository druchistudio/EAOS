# EAOS Phase 6G.6 — Safe Upgrade Execution State Machine

## Implemented execution engine

`PluginVersionUpgradeExecutionService` implements the journaled execution sequence for an approved Upgrade operation:

1. Re-read the authoritative tenant schema ledger and revalidate source runtime and target migration compatibility before staging.
2. Stage the immutable target package through `IPluginVersionExecutionAdapter` without replacing the active installation.
3. Capture and persist a successful pre-migration schema checkpoint.
4. Apply the exact target-version migration batch and persist per-migration checkpoints.
5. Verify the authoritative tenant schema ledger matches the migration adapter's resulting schema version and watermark, contains no failed migrations, and is supported by the target runtime.
6. Switch runtime composition to the exact target version.
7. Atomically transition source Current → Previous and target Previous/Retained → Current, then mark the operation Completed.

## Failure and recovery policy

- Failure before the migration checkpoint is captured transitions the operation to Failed.
- Failure after checkpoint capture transitions to NeedsIntervention. The engine does not run automatic down-migrations.
- A migration batch must publish its final schema ledger state before runtime switching is permitted.
- A target migration watermark lower than the source checkpoint is rejected.
- Runtime/provider identity is rechecked immediately before execution.
- Operation journal and migration checkpoints are persisted using the existing durable version-management store. The executor can resume from Staged, CheckpointCaptured, MigrationsApplied, or RuntimeSwitched; staging, migration application and runtime switching must therefore be idempotent. Version promotion is a single SQL transaction and can be safely replayed if the process stops before the Completed event is recorded.

## Host integration boundary — intentionally fail closed

The repository's current Host application composition is still represented by a single `PlatformCatalogue` manifest per plugin ID. `OnboardingService.ApplySelectedPluginMigrationsFromSmp` and activation resolve the version from that manifest rather than an explicit per-instance version binding. The `ModuleLifecycle` currently rejects an upgrade unless the dependency resolution and registered manifest agree on the target version. Therefore the current Host cannot safely bind a second registered provider version to one tenant instance and atomically switch its runtime.

Consequently, this phase adds the execution engine and adapter contract with deterministic tests, but does not register a fake Host adapter or expose an execution endpoint that would claim to upgrade a tenant while still running the current manifest. `IPluginVersionExecutionAdapter` must be implemented by the Host only after the per-instance exact-version composition binding and side-by-side release staging path are available.

## Required next integration

1. Extend PlatformCatalogue/ModuleRegistry to resolve exact plugin versions side-by-side, without replacing the active manifest globally.
2. Add per-application-instance active-version binding and make runtime composition read that binding.
3. Add a target-artifact staging operation that does not collide with the existing one-installation-per-plugin-per-instance identity.
4. Implement the Host adapter against the exact target provider, existing tenant migration ledger, and runtime binding transaction.
5. Expose the execution endpoint only after those Host capabilities are integrated and validated.

## Validation

Unit tests cover successful journal progression through checkpoint, migrations, runtime switch and version-state promotion, plus migration failure after checkpoint transitioning to NeedsIntervention. GitHub Actions validation is required before considering this phase ready.