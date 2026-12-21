# EAOS Phase 6G.8 — Host Plugin Version Upgrade Execution Adapter

## Scope

Phase 6G.8 wires the resumable Phase 6G.6 upgrade state machine to Host-owned services. The target package is only an immutable artifact. Executable migrations and runtime providers must be exact-version providers already registered by the Host; package assemblies are never loaded.

## Host adapter

Added `HostPluginVersionExecutionAdapter`, registered as `IPluginVersionExecutionAdapter`.

### StageTargetAsync

- Resolves the exact staged artifact against target version record (registry release ID, plugin ID, semantic version, package digest and trusted provider ID).
- Revalidates that the registry release remains Published, its publisher/key remain trusted, and the exact provider identity has not changed.
- Rehashes the stored package bytes and checks the immutable SHA-256 digest.
- Revalidates that the exact target version is Host-registered and can participate in this application instance's explicit Plugin Setup/dependency composition.
- Does not create a second `PluginInstallation` or change active binding.

### CaptureCheckpointAsync

Captures the authoritative tenant schema version and migration watermark in the durable operation checkpoint journal. For later upgrades, the checkpoint uses the separately persisted active schema watermark associated with the exact Current source version, rather than incorrectly comparing against the source version record's immutable creation-time watermark. The state machine re-reads the tenant ledger and verifies that the durable checkpoint watermark still matches before advancing.

**Checkpoint limitation:** this is a logical schema-ledger checkpoint, not a physical SQL Server backup or database restore point. The current Host configuration does not provide a managed tenant database backup/restore facility. The operation engine therefore never attempts automatic down-migrations or claims that this checkpoint can restore tenant data. A failure after checkpoint capture moves the operation to `NeedsIntervention`.

### ApplyMigrationsAsync

- Resolves the exact `IVersionedPluginTenantMigrationSource` registered by the Host for the target version.
- Runs only that provider's migration scripts against the selected plugin's tenant-owned schema using the existing tenant SQL migration pipeline.
- Reuses the tenant migration history for idempotent replay. The durable source checkpoint watermark, not the immutable version-record watermark, is the replay baseline for subsequent upgrades.
- Advances `platform.PluginSchemaVersion` only through the existing all-scripts-succeeded rule.
- Re-reads and verifies the authoritative schema ledger and target runtime compatibility.
- Persists failed target migration checkpoints when the tenant migration pipeline reports a failure.
- Supports recovery if scripts completed but the process stopped before the operation journal advanced: the adapter recognizes the target schema ledger and replays the idempotent migration batch.

### SwitchRuntimeAsync and promotion

The adapter validates exact target provider identity, target schema compatibility and instance composition. The operation state machine then durably advances to `RuntimeSwitched`.

The final promotion is performed by `IPluginVersionManagementStore.PromoteCurrentVersion(..., schemaVersion, migrationWatermark)`. The SQL implementation changes source/target version states, updates the trigger-maintained per-instance active-version binding, and publishes the active schema watermark in one SQL transaction.

If the process stops after that transaction but before the operation's Completed event, the operation remains resumable at `RuntimeSwitched`. Re-execution verifies the already-promoted source/target states and active watermark, then completes the journal. Failure handling deliberately preserves this resume point when promotion has already committed.

## Immutable provenance vs active schema state

The original `PluginInstallationVersion.MigrationWatermark` remains immutable provenance captured when the version record was created. A target record is created before target migrations and therefore cannot be rewritten after migration.

Added `installation.PluginActiveSchemaWatermark` for mutable operational state:

- InstallationId
- PluginId
- CurrentVersionRecordId
- SchemaVersion
- MigrationWatermark
- UpdatedAt

The table is append/update-only, validates that the referenced version is Current for the same installation and plugin, and is updated in the same transaction as version promotion.

Preflight now:
- Uses the immutable source record watermark when no promoted active watermark exists (initial upgrade).
- After promotion, requires the active watermark to reference the exact Current source version and match the authoritative tenant schema ledger.
- Fails closed if the active watermark is unavailable or inconsistent.

This avoids rewriting immutable version records while allowing subsequent upgrades after the tenant schema has advanced.

## Host API

Added authenticated SMP endpoint:

`POST /api/v1/platform/installation/version-operations/{operationId}/execute`

It invokes the resumable upgrade state machine and returns the operation, journal events and migration checkpoints. It accepts Upgrade operations only. Rollback remains blocked from this execution adapter; no automatic down-migrations are introduced.

## Safety properties

- Exact Host-registered runtime and migration provider identity is required at staging and execution.
- Target package bytes are rehashed before execution.
- Tenant migrations are scoped to the target plugin's owned schema.
- Active binding is not changed during package staging or migration.
- Promotion and active schema watermark publication are atomic.
- Replays are supported before and after migration completion and after atomic promotion.
- Failures after logical checkpoint capture require operator intervention; no automatic down-migration or runtime compensation is attempted.

## Validation

GitHub Actions workflow run **50785177099** completed successfully on the implementation branch:
- .NET restore succeeded.
- Full `EAOS.sln` Release build succeeded.
- Plugin Packaging, Plugin Registry and Plugin Installation test suites succeeded.
- Host versioned-provider registry tests succeeded.

The focused tests cover active schema watermark preflight, execution with a promoted active watermark, and recovery when atomic promotion commits before the Completed journal event.

Still requiring environment-level validation: apply the new control-plane migration against a fresh and an existing SaaS management database, and exercise a real tenant upgrade against SQL Server with a real Host-registered target migration provider. The logical checkpoint is not a physical database backup.
