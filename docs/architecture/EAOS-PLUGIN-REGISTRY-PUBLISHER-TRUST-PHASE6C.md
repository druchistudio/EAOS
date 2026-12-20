# EAOS Plugin Package Registry and Publisher Trust — Phase 6C

**Status:** Implementation added; automated validation pending CI execution.  
**Branch:** feature/EAOS-PLUGIN-REGISTRY-PHASE6C  
**Base:** Phase 6B validated branch at 15e52499e6d4fa0131c34406ee9f4014a393d53d

## 1. Purpose and boundary

Phase 6C adds a registry boundary between package construction/verification (Phase 6B) and any future installation or runtime activation. It accepts a package only after the Phase 6B validator has verified its manifest, artifacts, signature and an independently enrolled publisher key.

The registry does not install packages, load assemblies, execute migrations, select application composition, provision tenant databases, grant subscriptions, or change Host/Core/shared UI/runtime engines. It does not change the existing control.PluginMetadataDefinition or control.PluginMetadata stores.

## 2. Components

| Component | Responsibility |
|---|---|
| EAOS.PluginRegistry | Publisher trust, package acceptance, release lifecycle, download authorization and audit |
| SqlPluginRegistryStore | SQL Server durable repository |
| InMemoryPluginRegistryStore | Deterministic test adapter |
| database/registry/PluginRegistry.sql | Explicit, additive SQL Server schema deployment |
| EAOS.PluginRegistry.Tests | Registry trust, release and lifecycle tests |
| CI workflow | Restore, Release build and registry/package tests |

## 3. Publisher trust model

- A publisher must be explicitly registered and Active before a key can be enrolled.
- Key enrollment records the public key only. Private signing keys remain with the publisher and must never be stored in SaaSManagementDB.
- Supported algorithms are Ed25519, ECDSA-P256-SHA256 and RSA-PSS-SHA256. ECDSA keys must be P-256; RSA keys must be at least 3072 bits.
- Every key is bound to publisher ID, immutable key ID, algorithm, activation/expiry interval and an explicit set of authorized plugin IDs. A wildcard authorization is supported only when deliberately enrolled.
- A key ID/algorithm identity cannot be overwritten. Rotation is staged: enroll a new key ID, publish/verify with it, then revoke the old key.
- Revocation is one-way. Suspended publishers cannot submit new releases. Revoked or expired keys cannot validate new submissions.
- Package-contained keys are never trusted. Registry resolution supplies the enrolled key to the Phase 6B validator.

## 4. Release acceptance and lifecycle

1. The registry receives package bytes with a maximum size of 256 MiB.
2. It reads the bounded manifest to identify the plugin, then validates the complete archive using the Phase 6B PluginPackageValidator.
3. Trust resolution checks publisher status, key status, validity window, algorithm and plugin authorization.
4. A valid package is persisted as a Draft release with immutable package bytes, package/manifest digests, plugin identity/version and signing-key provenance.
5. Unique SQL indexes reject duplicate package SHA-256 and duplicate plugin ID/version.
6. A separate authorized registry action publishes the draft. Published releases can be deprecated or revoked; deprecated releases remain downloadable for controlled compatibility, while revoked and draft releases cannot be downloaded.
7. Every publisher/key/release mutation appends an audit record.

Allowed release transitions:

~~~text
Draft -> Published -> Deprecated -> Revoked
                    \-> Revoked
~~~

No reverse transition is permitted. Release identity, package bytes, signature provenance and audit rows are append-only/immutable at the SQL layer.

## 5. SQL persistence

Deploy database/registry/PluginRegistry.sql explicitly to the intended SaaSManagementDB before configuring SqlPluginRegistryStore. The script creates schema registry and these tables:

- registry.Publisher
- registry.PublisherKey
- registry.PluginRelease
- registry.Audit

Package bytes are stored as varbinary(max) in the release row. This keeps the initial registry self-contained and digest-addressable; a later scale phase may introduce object storage while retaining the same repository boundary.

The script is additive/idempotent. It is not automatically executed by Host startup, package verification or registry service construction. No SaaSManagementDB deployment or data mutation was performed as part of this branch implementation.

## 6. Service surface

PluginRegistryService exposes publisher registration/suspension/reactivation, key enrollment/revocation, package submission, release publication/deprecation/revocation, release listing, download and audit retrieval. IPluginRegistryStore is the persistence boundary.

The service expects an authenticated caller identity in the actor argument. Authentication, authorization policy and HTTP endpoints are intentionally not wired into EAOS.Host in this phase. The future registry API must authorize publisher administration, release publication and download independently; callers must not treat a successful package submission as permission to publish or install.

## 7. Security and operational considerations

- Registry validation delegates archive/path/hash/signature enforcement to Phase 6B.
- Package inspection bounds manifest reads before full validator execution.
- Public keys are stored as public material only; private keys are never accepted by registry APIs.
- SQL uniqueness constraints are the concurrency authority for duplicate digest/version rejection.
- SQL triggers prevent release deletion or mutation of package identity/bytes, prevent key-material/scope changes and reactivation of revoked keys, and prevent audit mutation.
- The registry currently stores package bytes in SQL Server. Database backup, access control, encryption at rest and retention remain deployment responsibilities.
- The store is synchronous ADO.NET by design for this first implementation. API-level asynchronous streaming and external object storage are future scaling work.

## 8. Deliberate non-goals

- No Host routes, admin screens, publisher portal, authentication policies or authorization grants.
- No dynamic plugin discovery, assembly loading or code execution.
- No plugin installation, runtime activation, migration execution or tenant provisioning.
- No automatic SQL schema deployment.
- No writes to SaaSManagementDB and no test tenant/application instance creation.
- No changes to EAOS Core, PluginPlatform, shared UI, navigation, list/form engines or GST.

## 9. Acceptance checklist

- [x] Publisher registration and status lifecycle.
- [x] Publisher public-key enrollment with algorithm and plugin scope validation.
- [x] Key validity windows and one-way revocation.
- [x] Phase 6B validator invoked before release persistence.
- [x] Immutable release identity and package bytes.
- [x] Duplicate digest and plugin-version protection.
- [x] Draft/published/deprecated/revoked lifecycle.
- [x] Download restrictions by release status.
- [x] Append-only audit records.
- [x] SQL Server schema and durable repository.
- [x] In-memory test repository and service tests added.
- [ ] CI restore/build/test validation passed.
- [ ] Owner-side Windows/.NET 10 and SQL Server schema deployment verification.

## 10. Next phase

Phase 6D should implement the authenticated registry API and administration UX, with explicit role/permission governance and secure package streaming. It must continue to keep release publication separate from plugin installation and runtime activation.
