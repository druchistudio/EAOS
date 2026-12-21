# EAOS Plugin Registration and Installation Governance

**Document ID:** EAOS-GOV-PLUGIN-REGISTRATION-INSTALLATION  
**Version:** 1.0  
**Status:** Canonical governance baseline — owner review required  
**Scope:** Plugin identity, registration, installation, application-instance composition, version management, upgrade, runtime rollback, and operational controls  
**Applies to:** EAOS platform services, SaaS Management Platform (SMP), application hosts, first-party plugins, and approved third-party/private plugins

---

## 1. Purpose

This document defines the governing rules for registering and installing plugins in EAOS. It establishes the authoritative lifecycle boundaries, ownership rules, trust requirements, application-instance isolation, versioning policy, and safe upgrade/rollback behaviour.

It consolidates the governance intent of the earlier plugin manifest, registry, dependency resolver, lifecycle, and application-instance integration specifications with the implementation decisions established during the Plugin Registration and Installation workstream, including Phases 6A–6G.

This document governs the platform. It does not prescribe plugin-specific business functionality, nor does it authorize a marketplace, billing engine, plugin SDK expansion, or additional implementation phases.

## 2. Governance authority and precedence

1. This document is the consolidated governance baseline for Plugin Registration and Installation.
2. Plugin-specific contracts and implementation documents remain technical references, provided they do not contradict this governance baseline.
3. The phase implementation records describe how a capability was implemented and validated; they do not independently override governance.
4. Earlier proposals are historical where they conflict with later owner-approved architecture decisions or this document.
5. A change to an invariant in this document requires explicit owner approval and a corresponding document revision.
6. An implementation must report a missing or contradictory contract rather than silently inventing a competing architecture.

### 2.1 Superseded historical assumptions

The earlier plugin architecture proposal listed Product, Inventory, Purchase, and Sales as mandatory plugins. That proposal is not the current source of truth. Mandatory plugins must be derived exclusively from the explicit Plugin Setup for the relevant application definition/instance. The platform must not hard-code mandatory plugin IDs or silently add plugins during validation, provisioning, or runtime composition.

The older COM-003E document also contains historical baseline wording. Its mandatory-plugin examples must be interpreted subject to the current rule above.

## 3. Core architectural principles

- **Explicit composition:** The application’s Plugin Setup is the authoritative declaration of the plugins selected/required for that application. No implicit mandatory-plugin catalogue is permitted.
- **Application-instance scope:** Installation, activation, active version binding, and plugin composition are scoped to an application instance.
- **Plugin ownership:** A plugin owns its entities, services, APIs, persistence mappings, and database migrations.
- **Isolation:** A plugin must not directly read or write another plugin’s private tables. Cross-plugin interaction uses approved public APIs or domain events.
- **Exact version identity:** Runtime and migration execution must resolve the exact registered version/provider identity, not a floating or inferred version.
- **Fail closed:** Invalid, untrusted, incompatible, incomplete, or ambiguous registration/installation state must not be activated.
- **No hidden side effects:** Validation and dependency resolution are read-only. They must not register, install, provision, activate, mutate Plugin Setup, or charge for plugins.
- **Auditable state:** Lifecycle transitions and version operations must be persisted and recoverable according to their authoritative stores.

## 4. Plugin identity and registration

### 4.1 Stable identity

Each plugin must have a stable, globally unique PluginId. A version is identified by the pair:

`(PluginId, SemanticVersion)`

The registry must reject duplicate registrations of the same PluginId and version. Multiple versions of one PluginId may coexist when publisher, category, ownership, and compatibility invariants remain consistent.

PluginId must not be conflated with publisher identity, package identity, database schema identity, application-instance identity, or an internal database row ID.

### 4.2 Publisher and ownership invariants

Every registered plugin version must declare a publisher identity. Across versions of the same PluginId, publisher identity and the plugin’s declared ownership boundaries must remain consistent. A transfer or change of publisher/ownership is a governed identity change; it must not be smuggled in as an ordinary version registration.

The registry must reject conflicting publisher, category, or database schema ownership declarations across versions unless an explicit approved migration/governance mechanism exists.

### 4.3 Manifest contract

A plugin registration must be backed by a validated manifest/contract. At minimum, the manifest describes the plugin identity, name, semantic version, publisher, category, description, dependencies and version constraints, EAOS compatibility, database ownership/migrations, public APIs, events, permissions, entitlements, configuration contract, UI contribution, and declared operational capabilities where applicable.

Manifest validation must reject malformed or incomplete required fields, invalid semantic versions, invalid dependency declarations, incompatible platform constraints, duplicate/ambiguous identifiers, and declarations that violate ownership or security policy.

The registry stores validated registration facts. It is not the dependency resolver, installer, runtime activator, subscription authority, or package execution environment.

## 5. Package provenance and trust

1. A package must be associated with an immutable release identity and a verified content digest.
2. Staged package content must be revalidated against its recorded digest before execution or installation.
3. Runtime and migration providers must be explicitly registered with the Host for the exact plugin version and must match the immutable provider identity recorded for that version.
4. A matching PluginId or version string alone is not sufficient proof of provider identity.
5. The Host must not dynamically load arbitrary assemblies or resolve providers from untrusted package paths as an implicit fallback.
6. Missing, mismatched, or untrusted provider identities cause the operation to fail closed.
7. Publisher authentication, package signing, and distribution authorization must be enforced by the applicable platform trust mechanisms. This document does not define a new cryptographic protocol or signing infrastructure.

## 6. Registry governance

The plugin registry is the authoritative catalogue of registered plugin identities and versions.

It must support:
- registration of validated plugin manifests;
- retrieval by exact PluginId and semantic version;
- discovery of registered versions;
- coexistence of permitted versions;
- deterministic conflict detection and actionable validation errors.

Registry registration does not mean that a plugin is selected, installed, configured, activated, or entitled for any application instance. These are separate lifecycle decisions.

The registry must not mutate application Plugin Setup as a side effect of registration or discovery.

## 7. Metadata ownership and runtime contributions

EAOS distinguishes authoring definitions from runtime plugin contributions. These stores are not interchangeable:

- `control.PluginMetadataDefinition` is canonical authoring metadata. It describes the metadata definition maintained by the platform/authoring workflow.
- `control.PluginMetadata` contains runtime plugin contribution records used by the existing runtime metadata model.

A plugin’s authoring definition is not itself proof that the plugin is installed or active in an application instance. Runtime contribution records must be associated with the correct plugin and lifecycle context and must not be treated as a substitute for the canonical authoring definition.

Plugins must contribute metadata through approved contracts. A plugin must not require edits to EAOS Core/shared UI code merely to register its own entity metadata. Shared metadata engines and components remain platform-owned; plugin-specific metadata remains plugin-owned.

## 8. Dependency resolution and Plugin Setup

### 8.1 Source of truth

The explicit Plugin Setup associated with the application is the sole authority for the intended plugin composition. Installation and runtime composition must use that setup and its resolved dependency graph.

The system must not:
- hard-code mandatory plugin IDs in Host code, validators, provisioning, or runtime composition;
- silently add missing plugins to Plugin Setup;
- provision extra development databases or mutate setup during live validation;
- infer customer approval for optional or paid dependencies.

### 8.2 Resolver responsibilities

Dependency resolution must be deterministic and read-only. It must:
- resolve declared dependency ranges against registered versions;
- detect missing, incompatible, and circular dependencies;
- produce a valid dependency/installation order;
- identify dependencies requiring explicit approval or entitlement;
- return actionable resolution errors and pending-approval outcomes.

A successful resolution result is not an installation or activation authorization by itself. The lifecycle must validate that the result is current and authorized before acting on it.

### 8.3 Approval and entitlement

A paid or otherwise approval-gated dependency must remain pending until the required explicit approval and entitlement are established. The platform must never silently activate or charge for such a dependency.

## 9. Installation lifecycle

The lifecycle is application-instance scoped. The governing conceptual stages are:

1. **Register:** Record a validated plugin version in the registry.
2. **Select:** Include the plugin in the application’s explicit Plugin Setup, subject to the application’s governance and authorization.
3. **Resolve:** Validate dependency and compatibility constraints without side effects.
4. **Install:** Execute an authorized installation plan and provision only the resources owned by the plugin.
5. **Configure:** Validate and persist configuration using the approved configuration contracts.
6. **Activate:** Make the plugin available to the application instance after provider, dependency, entitlement, permission, and compatibility checks.
7. **Deactivate:** Disable functionality while preserving plugin data.
8. **Upgrade:** Move the application instance to a registered compatible version through the governed version operation.
9. **Uninstall:** Permit controlled removal only when dependency, data-retention, and ownership rules allow it.

These stages are distinct. Registration does not install; installation does not automatically imply activation; deactivation does not delete data.

Lifecycle transitions must be validated, application-instance isolated, auditable, and atomic where the underlying persistence contract supports atomicity. Invalid transitions must be rejected with actionable errors.

## 10. Database and migration ownership

1. Each plugin owns its database schema objects, mappings, and migrations.
2. Provisioning executes plugin migrations in dependency-resolver installation order.
3. A plugin migration may modify only the schema objects owned by that plugin, except for explicitly governed platform integration contracts.
4. Plugins must not directly modify another plugin’s private tables.
5. The application instance uses its assigned tenant database; plugin installation must not create an unrelated database or cross tenant boundaries.
6. The tenant schema version ledger is authoritative for the applied plugin schema watermark.
7. The schema watermark may advance only after the corresponding migration batch has completed successfully and the result has been verified.
8. Migration failure or schema drift must block promotion/activation when compatibility cannot be proven.
9. A logical schema-ledger checkpoint is not a physical SQL Server backup and must never be represented as one.

## 11. Version registration, retention, and active binding

Multiple registered versions may coexist. Registration of a new version must not implicitly replace the version active in any application instance.

For each application instance, the active plugin version binding is explicit and must reference an exact registered version. Version records and active bindings have distinct purposes:

- Version records preserve immutable facts about a registered/released version and its provenance.
- The per-instance active binding identifies which exact version is selected for runtime use.
- The tenant schema watermark records the schema state actually applied to that instance.

Retention of a previous version is required where that version is intended to be a rollback target. A retained version must remain identifiable and its trusted Host provider must remain available for any operation that depends on it.

Promotion must update version states, the active runtime binding, and the active schema watermark atomically in the authoritative version store. A partially applied promotion must not be reported as successful.

## 12. Upgrade governance

An upgrade is an explicit, journaled operation against one application instance. It must:

1. identify the exact source and target plugin versions;
2. verify immutable target package identity and digest;
3. resolve exact Host-registered runtime and migration providers;
4. validate application Plugin Setup and dependency composition;
5. preflight platform, plugin, and tenant schema compatibility;
6. execute only plugin-owned migrations through the approved migration pipeline;
7. publish the schema watermark only after successful migration completion;
8. promote the target version and active binding atomically;
9. verify promoted state before recording terminal success.

Retries must be idempotent. Recovery must inspect authoritative persisted state and resume or complete journaling without reapplying completed work unsafely. Schema drift, migration failure, provider mismatch, or unverifiable promotion must fail closed and may require operator intervention.

Upgrade execution must not bypass the lifecycle, registry, dependency resolver, tenant schema ledger, or Host provider identity checks.

## 13. Rollback governance

### 13.1 Runtime-only rollback

The governed rollback implemented in Phase 6G.10 is **runtime-only**. It promotes a retained prior runtime version only when that runtime explicitly supports the tenant schema that currently exists.

Rollback must validate:
- the operation is an authorized rollback in a permitted preflight or resumable compensation state;
- the source is the current version and the target is a retained prior version;
- the authoritative tenant schema is readable and has no failed migration state;
- the retained target runtime supports the current schema;
- exact trusted Host provider identities match immutable version provenance;
- the target remains valid for the application instance’s explicit Plugin Setup and dependency composition;
- the active schema watermark matches authoritative schema state.

Promotion must atomically update version states and the active runtime binding while preserving the authoritative current schema watermark. The operation is marked rolled back only after promoted state has been verified.

### 13.2 No automatic down-migrations

Runtime rollback must not execute tenant down-migrations. A previous runtime that cannot support the current schema is not a valid rollback target and must be rejected before promotion.

Schema reversal, destructive restoration, and physical database recovery are separate operational capabilities and are not implied by this rollback contract.

### 13.3 Recovery

If promotion has not committed, a retry may revalidate and continue. If promotion committed but the terminal journal event was not written, recovery may recognize the already-promoted authoritative state, revalidate it, and complete the journal. If promotion cannot be verified, the operation must remain non-successful and require intervention.

## 14. Runtime composition and activation

The Host is the runtime enforcement boundary. It must compose only the plugins selected by the application’s explicit Plugin Setup and the validated dependency result.

Before activation or composition, the Host must validate:
- exact plugin version and trusted provider identity;
- compatibility with the platform and tenant schema;
- dependency availability and ordering;
- application-instance selection and entitlement/permission requirements;
- required runtime contracts.

A plugin absent from Plugin Setup must not become active merely because it is registered or its provider is present in the Host. Validation must be observational and must not rewrite Plugin Setup.

## 15. Security, authorization, and audit

- SMP endpoints that mutate registration, installation, version, upgrade, or rollback state must require authenticated and appropriately authorized callers.
- Authorization must use the established EAOS authorization model; this document does not introduce a parallel permission system.
- Application-instance and tenant boundaries must be enforced server-side, not trusted from client-supplied identifiers alone.
- Operations must validate ownership and current state before mutation.
- Immutable version provenance and package digests must be preserved.
- Lifecycle/version operations must have durable operation identity and journal state sufficient for safe retry and investigation.
- Secrets and credentials must not be stored in plugin manifests or emitted in logs.
- Errors must provide actionable diagnostic context without disclosing secrets or cross-tenant information.

## 16. SMP and API boundary

SMP is the administrative control plane for authorized plugin registration and application-instance installation/version operations. APIs must call the governing application services and must not duplicate lifecycle, dependency, compatibility, or promotion rules in controllers.

The current version-operation execution surface includes:

- Upgrade execution: `POST /api/v1/platform/installation/version-operations/{operationId}/execute`
- Runtime rollback: `POST /api/v1/platform/installation/version-operations/{operationId}/rollback`

These routes are implementation references; authorization, validation, and service-level invariants remain authoritative regardless of transport or route changes.

## 17. Failure handling and operational acceptance

The platform must distinguish validation rejection, operation failure, resumable state, successful completion, and intervention-required state. It must never convert an unknown or partially verified outcome into success.

Before owner acceptance of a deployment, operators must verify in the connected development environment:
- the existing and fresh SMP databases apply the required startup migrations;
- the target tenant database is the intended test database;
- plugin registration and installation APIs operate against SQL Server;
- an upgrade completes against a real tenant database with expected schema ledger and active binding;
- runtime-only rollback succeeds only where the retained runtime supports the current schema;
- failure and retry paths preserve operation journal and authoritative version state.

A successful GitHub build or unit-test workflow is evidence of code/build validation, not proof of live SQL Server integration. The Phase 6G.9/6G.10 closure record explicitly preserves this boundary.

## 18. Explicit non-goals

This governance document does not authorize or define:
- a new plugin development phase beyond the Plugin Registration and Installation workstream;
- a complete plugin marketplace or public distribution business;
- a new billing/checkout engine;
- automatic schema down-migration or destructive rollback;
- dynamic loading of arbitrary plugin assemblies;
- hard-coded mandatory plugin lists;
- cross-plugin private-table access;
- branch-level plugin licensing or branch-specific plugin activation;
- replacement of established EAOS identity, authorization, entitlement, configuration, or persistence architecture.

## 19. Governance acceptance criteria

The Plugin Registration and Installation capability conforms to this governance baseline when:

- plugin identity and version registration are unique, validated, and auditable;
- publisher and ownership invariants are enforced across versions;
- package digest and exact Host provider provenance are verified;
- registration is distinct from selection, installation, and activation;
- application Plugin Setup is the sole source of intended plugin composition;
- dependency resolution is deterministic and read-only;
- lifecycle operations are application-instance scoped and enforce authorization, dependencies, permissions, and entitlements;
- plugin database ownership and migration boundaries are enforced;
- active version binding and tenant schema watermark remain consistent;
- upgrades are journaled, idempotent, and fail closed on incompatibility;
- runtime rollback is schema-compatible, runtime-only, and never performs down-migrations;
- recovery never reports unverified state as success;
- automated tests and live SQL Server operational checks are reported separately.

## 20. Related technical records

The following documents provide historical specifications or implementation detail and should be read subject to this governance baseline:

- [EAOS-COM-002 — Plugin Manifest and Contract Specification](4.%20EAOS-COM-002%20%E2%80%93%20Plugin-Manifest-and-Contract-Specification.md)
- [EAOS-COM-003B — Plugin Registry Implementation](7.%20EAOS-COM-003B-Plugin-Registry-Implementation.md)
- [EAOS-COM-003C — Plugin Dependency Resolver](8.%20EAOS-COM-003C-Plugin-Dependency-Resolver.md)
- [EAOS-COM-003D — Plugin Lifecycle Implementation](9.%20EAOS-COM-003D-Plugin-Lifecycle-Implementation.md)
- [EAOS-COM-003E — Application Instance Integration](10.%20EAOS-COM-003E-Application-Instance-Integration.md)
- [Phase 6G.9 and 6G.10 Closure Record](../../architecture/EAOS-PLUGIN-REGISTRATION-INSTALLATION-PHASE6G9-G10-CLOSURE.md)

---

**Governance note:** This document consolidates the current architectural rules for Plugin Registration and Installation. Owner review is required before treating Version 1.0 as formally approved governance.
