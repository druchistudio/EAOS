# EAOS Phase 6E — Plugin Installation and Runtime Activation Architecture

**Branch:** `feature/EAOS-PLUGIN-INSTALLATION-PHASE6E`  
**Base:** Phase 6D final CI-validated commit `d5dd48fc716e1e5da9d8562b8133900c73324022`  
**Status:** Foundational installation lifecycle and architecture implemented; CI validation passed.

## 1. Objective

Phase 6E defines the controlled transition from a published registry release to a staged, installed and active plugin for one application instance.

It deliberately preserves these boundaries:

- Registry publication does not install a plugin.
- Package validation does not authorize installation.
- Installation does not authorize runtime activation.
- A package archive is data until a trusted runtime provider has been explicitly registered.
- Application Plugin Setup remains the only source of the plugin composition selected for an application instance.

## 2. Installation pipeline

~~~text
Published Registry Release
        |
        v
Revalidate package + publisher trust + digest
        |
        v
Check application compatibility
        |
        v
Check explicit Application Plugin Setup
        |
        v
Resolve required plugin dependencies
        |
        v
Persist package in immutable content-addressed store
        |
        v
Create Staged installation record
        |
        v
Check explicitly registered runtime provider
        |
        v
Apply tenant migrations through existing trusted provider
        |
        v
Installed
        |
        v
Activate through trusted provider
        |
        v
Active
~~~

No stage extracts executable assemblies into a web root or invokes package-supplied code.

## 3. Trust and compatibility checks

Before staging, `PluginInstallationService`:

1. Loads the exact registry release by immutable release ID.
2. Requires the release status to be `Published`.
3. Requires the publisher to be Active.
4. Requires the release signing key to be Active, within its validity window and authorized for the release plugin ID.
5. Re-runs Phase 6B package validation using the currently enrolled registry public key.
6. Compares package digest, manifest digest, plugin ID and version against the immutable registry release record.
7. Confirms that the package declares support for the target application code.
8. Confirms that the plugin is selected in that application instance's explicit Plugin Setup.
9. Confirms every declared dependency is satisfied in that instance.

A mismatch or failed policy check prevents staging.

## 4. Content-addressed package store

`FilePluginInstallationArtifactStore` stores package bytes by SHA-256 digest:

~~~text
<configured-private-root>/<sha256>.eaospkg
~~~

- The configured root must be a private service-owned directory outside web roots and static-file directories.
- Writes use a temporary file followed by an atomic move.
- Existing content is re-hashed before reuse.
- Reads re-verify the digest.
- Package bytes are not extracted or executed.
- Storage path and package digest are recorded in the installation record.

The SQL registry remains the source of release metadata and publisher trust. The artifact store is the installation pipeline's content-addressed staging area.

## 5. Runtime activation boundary

The new `IPluginRuntimeActivationGate` is intentionally an adapter boundary, not a dynamic loader.

A runtime provider must be explicitly registered by trusted host composition and must:

- Match the plugin ID and exact version.
- Use the existing `PluginContributionRegistry` contribution contracts.
- Apply tenant migrations through the existing tenant migration pipeline in dependency-resolver order.
- Use plugin-owned tenant schemas and existing provisioning safeguards.
- Activate/deactivate runtime contributions through trusted EAOS runtime mechanisms.
- Be idempotent and safe to retry after process interruption.

The package store is not searched for DLLs. No `Assembly.Load`, assembly scanning, reflection-based plugin discovery, or execution of uploaded migration scripts is introduced.

**Important:** the current Host has explicit GST contribution registration and no generic package assembly loader. Therefore a package can be staged, but a plugin without a matching explicitly registered runtime provider cannot be installed or activated. It fails closed with `runtime-provider-unavailable`. This is intentional. A later isolated runtime/loader phase must establish sandboxing, dependency isolation, version coexistence, rollback and supply-chain controls before untrusted third-party executable code can run.

## 6. Installation state machine

| Current state | Allowed next state | Meaning |
|---|---|---|
| Staged | Installed / Failed | Trusted provider completed migrations, or installation failed |
| Installed | Active / Failed | Runtime provider activated, or activation failed |
| Active | Deactivated / Revoked | Runtime provider deactivated, or installation revoked |
| Deactivated | Active / Revoked | Explicit reactivation, or revocation |
| Failed | Staged | Retry state transition, subject to a new orchestration request |

The SQL store uses optimistic state checks under update locks. Installation records are immutable in identity, package digest and package location. State changes append an event. Installation records are not deleted.

One plugin installation record per application instance is enforced. Upgrade, side-by-side versions and rollback are explicitly deferred to a later phase.

## 7. Persistence

Deploy `database/installation/PluginInstallation.sql` explicitly to SaaSManagementDB after the Phase 6C registry schema.

Tables:

- `installation.PluginInstallation` — current installation state and immutable package reference.
- `installation.PluginInstallationEvent` — append-only lifecycle events.

Triggers protect installation identity and event immutability. Host startup does not execute the script automatically.

The content-addressed package root must be configured by deployment infrastructure and included in protected backups. It must not be a browser-accessible directory.

## 8. Implementation components

- `EAOS.PluginInstallation` — installation contracts, service, content-addressed file store and SQL state store.
- `PluginInstallationService.StageAsync` — registry revalidation, composition/dependency policy and staging.
- `InstallAsync` — trusted-provider check and tenant migration handoff.
- `ActivateAsync` / `DeactivateAsync` — separate runtime lifecycle actions.
- `SqlPluginInstallationStore` — durable state and event persistence.
- `InMemoryPluginInstallationStore` — deterministic test adapter.
- `EAOS.PluginInstallation.Tests` — lifecycle transition, duplicate instance/plugin and digest-protected storage tests.

No EAOS Core, shared UI, Navigation/List/Form engines, GST implementation, or existing Plugin Setup schema is modified. No tenant database, SaaSManagementDB deployment or application instance is changed by this phase.

## 9. Operational recovery requirements

The orchestrator must treat each boundary as retryable:

- A package already present under the same digest is verified and reused.
- Migration execution must be idempotent and use the existing migration history.
- State transitions use expected-current-state checks to prevent concurrent activation.
- A failure must be persisted with a stable failure code and bounded diagnostic detail by the host orchestration layer.
- Revoked releases must not be newly staged. Existing installations require an explicit deactivation/revocation workflow; registry revocation alone must not silently execute arbitrary work in tenant databases.

The current foundational service implements release staging, validation, dependency/composition checks, state persistence, and trusted-provider handoff. Host API wiring, deployment-specific storage configuration, and a concrete runtime adapter remain separate integration tasks because the current Host does not expose a generic runtime provider/activation contract.

## 10. Acceptance checklist

- [x] Separate installation project and contracts.
- [x] Revalidate published release and signing trust before staging.
- [x] Compare package and manifest digests with immutable registry release.
- [x] Enforce application compatibility.
- [x] Enforce explicit application-instance Plugin Setup.
- [x] Enforce declared dependency satisfaction through composition adapter.
- [x] Content-addressed package storage with digest verification.
- [x] Installation state machine and append-only lifecycle event model.
- [x] SQL Server persistence schema and store.
- [x] Explicit trusted runtime activation gate; no dynamic assembly loading.
- [x] Separate migration/install and activation operations.
- [x] Unit tests for lifecycle state and artifact integrity.
- [x] CI build/test validation passed (run 50647491646).
- [ ] Owner-side SQL Server schema deployment and storage-root verification.
- [ ] Concrete trusted runtime adapter and Host lifecycle API integration.

## 11. CI evidence

Validated by [EAOS Phase 6E CI run #1](https://github.com/druchistudio/EAOS/actions/runs/50647491646):

- Full solution Release build: succeeded.
- Phase 6B package tests: 10 passed.
- Phase 6C registry tests: 7 passed.
- Phase 6E installation tests: 5 passed.
- Failed or skipped tests: 0.

## 12. Next phase

Phase 6F should implement the concrete trusted runtime-provider integration and authenticated SMP installation operations for explicitly selected application instances. It must first resolve provider registration, migration idempotency, activation atomicity and recovery. Dynamic third-party assembly loading must remain disabled until a separately reviewed isolated execution model is available.
