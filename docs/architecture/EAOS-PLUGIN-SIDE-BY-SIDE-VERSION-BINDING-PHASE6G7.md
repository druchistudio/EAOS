# EAOS Phase 6G.7 — Side-by-Side Plugin Versions and Per-Instance Runtime Binding

## Implemented in this increment

### Version-aware catalogue registration

- `ModuleRegistry` already retains distinct semantic versions for one module ID and resolves by exact `(ModuleId, ModuleVersion)`; this capability is preserved.
- `PluginContributionRegistry.VersionedRuntimeContributions()` exposes only explicitly Host-registered exact-version runtime providers.
- `PlatformCatalogue.CreateRegistry()` now registers a manifest for each exact Host-registered runtime provider version for the plugin. A legacy catalogue manifest is retained only when the plugin has no versioned runtime provider.
- Manifest creation uses the provider's exact version rather than replacing the global plugin seed version.
- No assembly scanning or package assembly loading was introduced.

### Durable per-application-instance binding

Added `installation.PluginActiveVersionBinding`, keyed by `(ApplicationInstanceId, PluginId)`. It points to an immutable `PluginInstallationVersion` record and stores its exact version identity.

The additive startup migration:
- Creates the binding table and foreign keys.
- Enforces at most one `Current` version record per installation.
- Backfills existing bindings from the authoritative Current version ledger.
- Maintains the binding in the same SQL transaction as version-record insert/promotion through a database trigger.
- Rejects binding rows that do not reference a Current version for the same installation, application instance, plugin ID and version.
- Prevents binding deletion.

The version promotion implemented in Phase 6G.6 updates source and target states in one SQL transaction. The trigger updates the per-instance binding as part of that same transaction; an interrupted transaction cannot expose a partially switched binding.

### Runtime identity resolver

Added `IPluginActiveVersionBindingReader`, `SqlPluginActiveVersionBindingStore` and `PluginInstanceRuntimeResolver`.

The resolver:
1. Reads the active binding for the specified application instance and plugin.
2. Resolves the immutable version record and verifies all identity fields agree.
3. Resolves the exact Host-registered runtime/migration provider identity.
4. Fails closed if the binding is absent, inconsistent, or the trusted provider identity has changed.

Unit tests cover exact version selection, missing binding and provider identity drift.

## Remaining integration boundary

This increment does **not** complete the entire Host runtime switch path yet:

- Existing `OnboardingPluginInstallationBridge` and `OnboardingService` activation still use the existing selected-plugin manifest path. The new resolver is registered in DI but has not yet replaced that path throughout the Host runtime composition pipeline.
- The current `PluginInstallationService.StageAsync` still enforces one installation package identity per application-instance/plugin pair. A separate staged-release artifact lifecycle is still required for a target package to coexist with the active package.
- The Host `IPluginVersionExecutionAdapter` is not implemented or registered, and the upgrade execution endpoint remains intentionally unavailable.

Do not mark Phase 6G.7 complete or expose end-to-end upgrade execution until those integration points are wired and validated. The durable binding foundation is in place, but runtime composition must actually consume it before per-instance version isolation is operational.

## Validation required

Run the Phase 6G plugin upgrade/rollback GitHub Actions workflow on this branch. In particular, validate:
- Multiple trusted versions of one plugin register in `ModuleRegistry`.
- Separate application instances resolve different active versions.
- Promotion updates the active binding atomically.
- Interrupted promotion cannot leave a partial binding.
- Provider identity drift and stale/missing bindings fail closed.
- Existing Host, PluginInstallation, PluginPlatform and GST tests pass.

## Next implementation increment

Complete Host runtime composition integration and separate target artifact staging. Then implement the Host execution adapter against the exact target provider, tenant schema ledger, and atomic binding switch. Only after that should the Phase 6G.6 execution service be exposed through a protected Host endpoint.


## Phase 6G.7.8 — Host runtime composition integration

The Host activation path now consumes the durable active-version binding:

- `OnboardingService` receives the SQL-backed `IPluginActiveVersionBindingReader` from Host DI.
- Before lifecycle installation/configuration/activation, the Host rebuilds the module resolution against a per-instance registry view. For each selected plugin with a binding, only that exact registered manifest version is eligible.
- The Host verifies the binding points to the authoritative Current version record and that the exact Host-registered runtime and migration providers still match the recorded trusted provider identity.
- Dependency resolution is rerun against the constrained registry. If a dependency range conflicts with an instance-bound version, activation fails closed instead of silently selecting another version.
- Lifecycle configuration and activation now resolve the manifest using the selected module's exact version. The previous hard-coded `1.0.0` manifest lookup was removed.
- `OnboardingPluginInstallationBridge` uses the per-instance active version for dependency checks, migration preflight, activation and deactivation version checks.

Bindings for plugins outside the requested application composition are ignored for that composition; this allows a retained historical binding for a currently unselected optional plugin without blocking unrelated activation.

### Scope limitation

This integration changes Host runtime composition and activation selection. It does not provide a package-side-by-side staging lifecycle or a transactional Host execution adapter for 6G.6. A target version still cannot be staged alongside an existing installation through the current `PluginInstallationService.StageAsync` uniqueness model. The execution endpoint therefore remains unavailable.
