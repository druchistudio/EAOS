# EAOS Batch D — Open Decisions and Recommended Options

**Document:** EAOS-Batch-D-Open-Decisions-Recommended-Options.md  
**Batch:** D — Local-first Database, Credentials and Recovery  
**Specifications:** DTS-134 through DTS-140  
**Prepared:** 22 November 2026  
**Status:** OWNER-APPROVED — all 39 recommended options approved

## 1. Purpose and authority

This document consolidates the 39 open decisions recorded in the Batch D v0.1 specifications and proposes a recommended disposition for each. The recommendations are proposals for owner approval, not existing architecture decisions. They must be reviewed against the approved EAOS Architecture v1.2, Master Plan v1.4, and approved Batch A/B/C decisions.

No recommendation in this document authorizes repository initialization, implementation, dependency installation, database creation, or deployment. Cryptographic algorithms, native secure-storage APIs, encrypted SQLite provider support, and Tauri 2/Capacitor platform feasibility require documented technical and security validation before implementation.

## 2. Summary

| Specification | Decision count | Recommended direction |
|---|---:|---|
| DTS-134 — Local Database Identity and File Layout | 4 | App-private storage, registry-managed opaque IDs, staged generations, governed restore only |
| DTS-135 — SQLite Encryption and Key Management | 6 | Certified encrypted SQLite provider, OS secure storage, envelope key hierarchy, controlled rotation |
| DTS-136 — Offline Password Verification | 7 | Strong local verifier, bounded offline eligibility, throttling, server-authoritative revocation, ADD-001 disabled by default |
| DTS-137 — Local User Profile and Logout Lifecycle | 4 | No cross-user draft exposure, login required after process termination, explicit profile removal |
| DTS-138 — SQLite Migrations and Integrity | 6 | Versioned signed/bundled migrations, pre-migration checkpoint, compatibility gates, integrity checks |
| DTS-139 — Local Backup and Recovery | 7 | Automatic encrypted local backup plus explicit export, no silent cloud backup, restore as a staged validated operation |
| DTS-140 — Tenant/Product Device Storage Isolation | 5 | One active context per app instance, mandatory context envelope, isolated namespaces, audited transfer |
| **Total** | **39** | |

---

## 3. DTS-134 — Local Database Identity and File Layout

### OD-134-01 — OS-specific private storage roots and registry storage

**Recommended option:** Use each operating system's application-private data/support directory through a native storage abstraction. Store the registry in a protected application-private location, separate logically from tenant business database files. Do not use user-visible Downloads/Documents folders for live operational databases. Renderer/UI code must never choose or construct database paths.

**Rationale:** Preserves application ownership, reduces accidental exposure and gives one controlled path-resolution boundary across desktop and mobile. Exact APIs and paths must be validated per supported target.

### OD-134-02 — Multiple local database generations on one device

**Recommended option:** Yes, permit multiple generations for the same tenant/product/device during migration, restore and recovery, but only one generation may be active for writes. Use explicit generation IDs and states such as Active, Staging, Validating, Retired and Quarantined. Retain the previous generation until the new generation passes validation and activation succeeds; apply bounded retention/cleanup policy.

**Rationale:** Supports safe migration and rollback without allowing two writable copies to diverge.

### OD-134-03 — Deprovisioning and secure erasure, including backups

**Recommended option:** Separate logical deprovisioning from physical erasure. Deprovisioning immediately blocks activation and access, revokes local context eligibility, and marks related files for governed cleanup. Secure erasure should use cryptographic erasure by destroying the context's wrapped data-encryption key where feasible, followed by best-effort removal of database, WAL/SHM, temporary files and local backup artifacts. Define retention/legal-hold exceptions and report copies that cannot be erased, including OS-managed backups and user exports. Never claim guaranteed physical erasure on flash storage.

**Rationale:** A realistic, auditable lifecycle that accounts for flash storage and copies outside the live database directory.

### OD-134-04 — Moving a database between devices

**Recommended option:** Do not support direct live-database file copying or device identity cloning. Permit movement only through the authenticated, encrypted, versioned backup/restore workflow in DTS-139. A restored installation receives a new DeviceInstallationId, revalidates tenant/product entitlement and authorization, and re-enrolls sync credentials. Keep the source device independently registered unless explicitly revoked.

**Rationale:** Avoids cloned device identity, copied credentials and conflicting sync state.

---

## 4. DTS-135 — SQLite Encryption and Key Management

### OD-135-01 — Encrypted SQLite implementation/provider

**Recommended option:** Select one encrypted SQLite provider for the initial supported client matrix, subject to a formal proof-of-compatibility and security review. Prefer a maintained provider with a documented encryption design, supported native binaries for every target, .NET integration, migration/backup support, security patch cadence and clear licensing. Do not silently fall back to plaintext SQLite. If a target cannot pass certification, disable local business-data persistence on that target until supported.

**Rationale:** Avoids divergent encryption behavior and accidental plaintext operation. The exact provider must be selected only after target-specific validation.

### OD-135-02 — Platform secure-storage APIs and fallback

**Recommended option:** Use the operating system's application-scoped secure credential/key store on each supported target, requesting hardware-backed protection when available. Store only wrapped key material or key-encryption keys there, never raw database keys in ordinary preferences or files. If secure storage is unavailable or its protection level is below the approved minimum, fail closed for persistent offline business data; do not silently downgrade. Define a separately reviewed recovery route for devices that lack hardware-backed protection.

**Rationale:** Uses platform protections without making unsupported hardware guarantees. Avoids a weak fallback that undermines database encryption.

### OD-135-03 — Algorithms, key sizes and page authentication/integrity

**Recommended option:** Adopt a security-reviewed cryptographic profile using current, widely reviewed authenticated encryption and key-wrapping primitives supported by the selected provider. Require cryptographic integrity/authentication for database pages or equivalent units, authenticated metadata, unique nonces/IVs as required by the selected construction, and versioned key metadata. Set algorithm and key sizes only through a security design review against current standards and provider capabilities; do not hard-code an unreviewed algorithm choice in this approval record.

**Rationale:** The required decision is the security property and governance; exact primitives need a cryptographic review and provider evidence.

### OD-135-04 — Key recovery, device replacement and reinstall

**Recommended option:** Do not escrow raw device-bound database keys in the SaaS Management Platform (SMP). Recover through a new authenticated device enrollment and governed restore flow. Use a tenant-authorized recovery mechanism for backup decryption, based on a separately protected recovery key or tenant-approved recovery secret, with auditable recovery authorization. Reinstall without recoverable key material must require restore/reprovisioning; never derive keys from a password alone or silently recreate an inaccessible key.

**Rationale:** Keeps SMP identity separate from tenant data and limits the impact of server-side compromise.

### OD-135-05 — Encryption-key rotation triggers and overlap

**Recommended option:** Support versioned data-encryption keys (DEKs) and wrapped key-encryption keys (KEKs). Trigger rotation on cryptographic policy change, suspected compromise, device replacement/re-enrollment, or a defined lifecycle interval established by security review. Use a controlled overlap period in which old and new key versions can be read during re-encryption/backup transition; retire the old key only after all required local data and retained backups are migrated or have an explicit expiry/recovery disposition. Rotation must be resumable and auditable.

**Rationale:** Prevents abrupt data loss and supports recovery across backup generations.

### OD-135-06 — Backup key hierarchy

**Recommended option:** Use a distinct backup encryption key hierarchy. A backup must not simply copy the live database DEK or depend solely on a device-bound key. Encrypt each backup with a fresh data key and wrap it using a tenant/device recovery mechanism approved for that backup destination. Bind authenticated metadata to tenant, product, source device, backup ID, schema version and key version.

**Rationale:** A backup should remain recoverable after device loss while remaining isolated from the live database key lifecycle.

---

## 5. DTS-136 — Offline Password Verification

### OD-136-01 — Local password-verifier algorithm and parameters

**Recommended option:** Use a memory-hard password hashing/KDF algorithm supported by a maintained, reviewed implementation (prefer Argon2id where platform support and security review confirm it). Generate a unique random salt per verifier and store algorithm/version/parameters with the verifier. Calibrate parameters to an approved minimum security target on the slowest supported device class. Never store plaintext passwords or a reversible password equivalent. Reassess parameters through security review as hardware changes.

**Rationale:** Provides resistance to offline guessing while allowing versioned parameter upgrades. Final parameters require measured target-device testing.

### OD-136-02 — Offline eligibility duration and expiry behavior

**Recommended option:** Make offline eligibility a server-issued, signed, time-bounded entitlement tied to tenant, user, product and device. Use a configurable policy with a conservative default maximum offline window; initial recommendation: 7 calendar days since the last successful online authentication/authorization refresh, subject to business/security approval. When expired, block privileged and business-data access until online refresh; optionally allow a narrowly defined read-only recovery/status screen that exposes no protected business records. Do not extend the window merely because the device clock is changed.

**Rationale:** Balances intermittent connectivity with revocation and subscription enforcement. The proposed seven-day default is a policy recommendation, not an approved fact.

### OD-136-03 — Failed attempts, backoff, lockout and recovery

**Recommended option:** Apply per-user and per-device throttling with progressive delay, a bounded failure threshold, and a temporary local lockout. Persist attempt state in tamper-resistant/authenticated local metadata and use monotonic time where available. Do not permanently lock the account solely from offline attempts. Recovery requires online reauthentication or an explicitly governed tenant-admin recovery procedure; support staff must not be able to read or reset a user's password.

**Rationale:** Limits local guessing while avoiding an attacker-induced permanent denial of service.

### OD-136-04 — Server events that invalidate offline login

**Recommended option:** Invalidate or suspend offline login on server-confirmed account disablement, password reset/change, credential/session revocation, user removal from tenant, tenant suspension/expiry, product entitlement removal, device revocation, MFA/security reset where policy requires, or explicit administrator revocation. Apply changes at the next successful online reconciliation and within the signed offline eligibility window. A server cannot guarantee immediate offline revocation; document this residual exposure. High-risk revocations should force online-only access at the next opportunity.

**Rationale:** Establishes explicit server authority and honest limits of disconnected devices.

### OD-136-05 — Verifier portability through backup/restore

**Recommended option:** Make offline verifier records device-installation-bound and exclude them from portable user backups by default. A restored/new device must perform online authentication before offline login is enabled. If a narrowly scoped device migration exception is later required, it must use a separate approved transfer protocol and re-enrollment, not raw verifier copying.

**Rationale:** Prevents copied backups from creating additional offline authentication-capable devices.

### OD-136-06 — ADD-001 offline credential rotation policy

**Recommended option:** Keep offline credential rotation disabled by default, consistent with ADD-001. If a tenant opts in, require explicit tenant-level enablement, a server-issued rotation policy, a grace/overlap period, signed rotation state and a recoverable transition. Rotation must not silently invalidate offline authentication. Define trigger, frequency, versioning, missed-rotation behavior, recovery, audit and rollback before enabling the feature for any tenant. Do not make rotation mandatory in the initial release.

**Rationale:** Preserves the already-approved ADD-001 boundary while requiring the missing operational/security details before activation.

### OD-136-07 — User messaging and recovery when freshness expires

**Recommended option:** Warn users before expiry at configurable milestones (recommended: 72 hours and 24 hours remaining, then at expiry). Explain the last successful verification time, why online access is required and which functions remain available. At expiry, block protected business operations and provide a clear reconnect/re-authenticate path. Do not expose account existence or sensitive server security details in error messages.

**Rationale:** Reduces surprise lockout while avoiding security-information leakage.

---

## 6. DTS-137 — Local User Profile and Logout Lifecycle

### OD-137-01 — Draft persistence across logout

**Recommended option:** Do not preserve user-specific drafts across logout by default. Permit explicit save/submit to a user-owned durable draft area only when the business module defines ownership, authorization, retention and audit behavior. On logout or user switch, discard unsaved transient form state and clear clipboard-like state, cached records and authorization decisions. A draft must never become visible to another user merely because it resides in the same tenant database.

**Rationale:** Prevents cross-user data disclosure and ambiguous ownership.

### OD-137-02 — Startup after process termination

**Recommended option:** Require authentication after process termination, app restart or device reboot in the initial release. Do not automatically restore an authenticated user session or reopen sensitive screens. A future bounded secure-session restore may be considered only after a separate threat model and platform secure-storage validation; it must not bypass MFA or server revocation policy.

**Rationale:** Conservative default for a local-first business application with sensitive transactional data.

### OD-137-03 — Profile removal and device deprovisioning

**Recommended option:** Provide distinct actions for Sign out, Remove local profile and Deprovision device/context. Sign out clears session/transient state but preserves permitted user profile and business data. Remove local profile deletes that user's local verifier and user-specific data subject to retention rules. Device/context deprovisioning revokes device eligibility online, blocks local activation, and schedules governed cryptographic erasure/cleanup. Require confirmation and audit high-impact removal actions.

**Rationale:** Avoids conflating logout with deletion of tenant business data or device enrollment.

### OD-137-04 — Retention of preferences, audit metadata and user cache

**Recommended option:** Retain non-sensitive user preferences only while the profile remains provisioned and within tenant policy. Retain security/audit metadata according to the centrally governed retention schedule and protect it from user editing. Clear user-specific business caches on logout; do not treat caches as durable records. On profile removal, delete user preferences and caches unless retention is legally/operationally required, in which case retain only minimized, access-controlled audit evidence.

**Rationale:** Separates convenience data, security evidence and business records into distinct retention classes.

---

## 7. DTS-138 — SQLite Migrations and Integrity

### OD-138-01 — Migration tooling and artifact format

**Recommended option:** Use a versioned, application-controlled migration runner compatible with the selected encrypted SQLite provider. Prefer deterministic SQL migration artifacts plus a small governed migration metadata format, with optional reviewed code-based steps for transformations that cannot be expressed safely in SQL. Each migration has a unique ID, source/target schema version, checksum, compatibility metadata and transaction/recovery strategy. Avoid relying on server-side EF Core migrations for local SQLite schemas.

**Rationale:** Keeps local schema lifecycle explicit and compatible with offline clients and encrypted storage.

### OD-138-02 — Backup/checkpoint before high-risk migrations

**Recommended option:** Require a consistent encrypted backup/checkpoint before destructive, data-rewriting or otherwise high-risk migrations. Use SQLite's supported online backup/checkpoint mechanism through the selected provider; do not copy an actively written database file naively. Verify available storage before starting. Retain the previous generation until post-migration integrity and application checks pass.

**Rationale:** Provides a recoverable pre-migration state without imposing a full backup before every additive migration.

### OD-138-03 — Supported upgrade path and compatibility window

**Recommended option:** Support sequential migrations from the declared minimum supported local schema version to the current version; allow a direct jump only where an explicit tested migration chain exists. Maintain a documented app-version/schema-version compatibility matrix and a minimum supported version window. If a database is older than the supported window, use a governed export/restore or server-assisted upgrade path rather than silently skipping migrations.

**Rationale:** Avoids untested schema jumps and makes support boundaries explicit.

### OD-138-04 — Integrity-check frequency and checks

**Recommended option:** Run lightweight structural/open checks on every database activation; run full SQLite integrity and foreign-key checks after migration/restore and on a configurable periodic schedule or after abnormal shutdown. Also run application invariants for tenant/product identity, required metadata, migration history and critical domain constraints. Quarantine on integrity failure and preserve the original artifact for recovery; do not auto-repair by deleting records.

**Rationale:** Balances startup performance with reliable detection of corruption and logical inconsistency.

### OD-138-05 — Client behind minimum sync-compatible schema

**Recommended option:** Enforce an explicit compatibility gate between app version, local schema version, server sync protocol and required metadata/plugin versions. If the client is behind the minimum sync-compatible schema, pause sync writes and incompatible business writes, preserve local data and show a required-upgrade/recovery state. Permit only safe read-only access if the compatibility contract explicitly allows it. Do not accept partially compatible sync payloads.

**Rationale:** Prevents schema mismatch from corrupting local/server state.

### OD-138-06 — Bundled versus separately delivered migrations

**Recommended option:** Bundle first-party local migrations with the signed application release in the initial release. This gives deterministic app/migration compatibility and reduces artifact trust complexity. Keep the migration manifest/version contract capable of supporting separately delivered signed artifacts in a later release, but do not enable remote migration delivery until signing, compatibility, rollback and offline availability policies are approved.

**Rationale:** Simpler and safer initial operational model.

---

## 8. DTS-139 — Local Backup and Recovery

### OD-139-01 — Backup triggers, frequency and retention

**Recommended option:** Define a baseline independent of subscription tier: automatic local encrypted backup on clean shutdown where practical, before high-risk migration, and after a configurable amount of material change; additionally allow user-initiated backup. Use a bounded rolling retention policy (recommended initial baseline: 7 daily and 4 weekly local recovery points, subject to storage budget). Subscription tiers may add managed backup services or retention, but must not remove a minimum local recoverability safeguard without an explicit product decision. Data-class/legal retention rules override generic retention.

**Rationale:** Ensures basic recovery for all local-first customers while allowing paid service differentiation.

### OD-139-02 — Who can initiate backups

**Recommended option:** Support automatic system backups and user-initiated backups. Tenant administrators may configure policy and trigger an authorized backup where the product role permits. SMP/partner/support staff must not initiate or retrieve tenant data backups by default; any exceptional support workflow requires tenant authorization, time limit and audit. Backup/restore operations must not be available to an ordinary user unless the tenant policy grants it.

**Rationale:** Provides usability while preserving tenant control and support-access boundaries.

### OD-139-03 — Permitted destinations and consent

**Recommended option:** Default automatic backups to application-private local storage. Permit user-initiated encrypted export to a user-selected destination with clear warning that exported copies leave application control. Do not silently use OS cloud backup or managed cloud backup for tenant business data. Any managed cloud destination requires explicit tenant opt-in, documented data residency/retention/security terms and a separate service specification. Exclude live database files from uncontrolled OS backup where platform configuration permits.

**Rationale:** Avoids unexpected data replication and unclear custody of tenant records.

### OD-139-04 — Backup contents and exclusions

**Recommended option:** Include the encrypted tenant/product database and the minimum authenticated metadata needed to validate and restore it. Exclude offline password verifiers, active sessions, access tokens, device-bound secrets and raw encryption keys. Exclude transient caches and UI state. Include sync outbox/inbox state only through a documented consistency protocol with idempotency/replay protection; otherwise require a server reconciliation/rebuild after restore. Include drafts only when they are durable business records with explicit ownership. Keep user preferences optional and separate.

**Rationale:** Restores business data without cloning credentials or replaying unsafe transient state.

### OD-139-05 — Cross-device restore, key recovery and re-enrollment

**Recommended option:** Require authenticated user/tenant authorization, a recoverable backup key path, tenant/product identity validation and a new device enrollment. Assign a new DeviceInstallationId and obtain fresh sync credentials. Do not restore offline verifiers, sessions or device-bound secrets. Reconcile sync state with the server before enabling writes where necessary. If the backup key cannot be recovered, fail safely and explain the supported recovery path; do not bypass encryption.

**Rationale:** Preserves device identity and prevents cloned offline clients.

### OD-139-06 — Retention deletion, secure erasure and backup catalog

**Recommended option:** Maintain a protected backup catalog containing backup ID, context identity, creation time, schema version, key version, integrity result, destination class and retention/expiry status. Delete expired application-managed backups through a governed cleanup process and record outcome. Use cryptographic erasure where keys are exclusively controlled; explain that physical erasure cannot be guaranteed for flash media, OS-managed copies or user exports. Support legal hold/tenant retention overrides with explicit audit.

**Rationale:** Makes retention observable and avoids overclaiming secure deletion.

### OD-139-07 — Schema downgrade during restore

**Recommended option:** Do not downgrade a database schema. Restore the backup into a staging generation, validate its identity/integrity, then migrate forward through the supported migration chain to the current compatible schema before activation. If no valid forward path exists, quarantine the restore and require a supported app version or governed recovery/export process. Never overwrite the current database until staging validation succeeds.

**Rationale:** Avoids destructive reverse migrations and protects the current active data set.

---

## 9. DTS-140 — Multi-Tenant and Product Device Storage Isolation

### OD-140-01 — Multiple active contexts in separate processes

**Recommended option:** Enforce one active tenant/product context per application process/instance in the initial release. Multiple contexts may be provisioned on the device and switched sequentially. Separate concurrent processes/windows for different contexts may be considered later only with isolated process identity, database handles, caches, IPC authorization and background-worker context; do not permit it by default.

**Rationale:** Reduces context leakage and complexity across windows, caches and background tasks.

### OD-140-02 — Canonical context-envelope contract

**Recommended option:** Define a mandatory immutable context envelope created by the trusted host/session layer and propagated explicitly to every API client, repository/data service, native command, background job, event, cache and file operation. Include validated TenantId, ProductId, DeviceInstallationId, UserId/session reference, context generation/version and correlation ID as appropriate. Never accept tenant/product identity from an untrusted renderer payload without host-side validation. Missing, stale or mismatched context must fail closed; do not infer context from global mutable state.

**Rationale:** Provides one enforceable contract for tenant/product scoping across the application boundary.

### OD-140-03 — Namespace rules for media, exports, logs, temporary files and search indexes

**Recommended option:** Namespace every tenant/product-owned artifact using opaque context IDs and separate protected directories or storage namespaces. Apply the same context binding to media, attachments, exports, print queues, temporary files, search indexes, caches and background-job payloads. Logs should use opaque context references and avoid business data/PII; access to diagnostics must be tenant-aware. Device-global storage is limited to explicitly allowlisted non-sensitive platform settings.

**Rationale:** Isolation must cover more than the primary SQLite database.

### OD-140-04 — Cross-context import/export

**Recommended option:** Deny cross-tenant and cross-product transfer by default. Permit only an explicit user-initiated import/export workflow authorized in both source and destination contexts, with source read permission, destination create permission, schema mapping/validation, malware/content checks where relevant, preview/confirmation, audit trail and idempotency. Never share a live database file or reuse source authorization in the destination context. SMP-to-tenant transfer remains prohibited through ordinary local workflows.

**Rationale:** Allows legitimate business data movement without creating an implicit cross-context access path.

### OD-140-05 — Device-global preferences

**Recommended option:** Permit only a small allowlist of non-sensitive device-level preferences, such as accessibility preferences, shell appearance and generic device diagnostics settings. Do not store tenant IDs, user identity, business data, credentials, authorization decisions, tenant-specific connection settings or business caches in the global namespace. Tenant-specific preferences remain within the tenant/product context. Document and review every addition to the allowlist.

**Rationale:** Prevents a global convenience store from becoming a cross-tenant data channel.

---

## 10. Cross-specification consistency requirements

1. The local operational database remains isolated per tenant/product/device; SMP identity and business data remain separate from tenant data.
2. One user logout must not delete tenant business data, other users' records, or durable sync state.
3. Offline verifier records and active sessions are not portable through ordinary backup/restore.
4. ADD-001 remains disabled by default; tenant opt-in is not sufficient until the full rotation policy is specified and validated.
5. Database encryption must not silently downgrade to plaintext on unsupported targets.
6. Restore and migration must use staging generations and must not replace the active database until identity, key, schema and integrity checks pass.
7. Context must be explicit and validated at every boundary; missing or stale context fails closed.
8. No recommendation changes the separate approval gates for repository initialization and implementation.

## 11. Owner approval record

**Owner decision:** APPROVED — all 39 recommended options approved without amendment.

**Approval date/time:** 22 November 2026, 03:57:50 UTC (user message timestamp).

**Approved scope:** OD-134-01 through OD-134-04; OD-135-01 through OD-135-06; OD-136-01 through OD-136-07; OD-137-01 through OD-137-04; OD-138-01 through OD-138-06; OD-139-01 through OD-139-07; and OD-140-01 through OD-140-05.

**Amended decisions:** None.

**Deferred decisions:** None at the owner-decision level. Technical/security validation prerequisites remain outstanding as specified below.

**Required validation before implementation:**
- Certify the encrypted SQLite provider and native binaries on every supported desktop/mobile target; no plaintext fallback.
- Complete cryptographic review of algorithms, key sizes, page authentication/integrity, key wrapping, recovery and rotation.
- Benchmark and approve password-verifier parameters on the slowest supported device class.
- Validate OS secure-storage behavior, reinstall/recovery, hardware-backed availability and failure modes.
- Validate signed offline eligibility, trusted-time/clock-tampering resistance, throttling persistence and server revocation reconciliation.
- Validate backup consistency, restore staging, WAL/SHM/journal handling, key rotation recovery and retention/erasure limitations.
- Validate Tauri 2/Capacitor target capabilities, application lifecycle, process/window isolation and context-envelope propagation.
- Reconcile offline freshness, subscription expiry, sync compatibility, outbox/inbox restoration and authorization with dependent Batch E/K/O specifications before implementation.

**Authority boundary:** This approval accepts the documented design recommendations as the Batch D owner-approved decision baseline. It does not certify cryptographic or platform behavior, waive the listed validation gates, or authorize repository initialization, source-code implementation, dependency installation, database creation, CI/CD configuration or deployment. Those activities remain subject to separate explicit authorization.
