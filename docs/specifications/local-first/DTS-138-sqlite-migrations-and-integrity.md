# Document control

| Field | Value |
|---|---|
| Document ID | DTS-138 |
| Title | SQLite Migrations and Integrity |
| Version | 0.1 |
| Status | Draft — technical and security review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | D — Local-first database, credentials and recovery |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** This is a detailed specification proposal under EAOS architecture v1.2 and Master Plan v1.4. It preserves approved identity, tenant/product and local-first boundaries. Proposed mechanisms and unresolved policies are not approved implementation choices. This document does not authorize repository, code, database, migration, infrastructure or deployment changes.

## 1. Purpose

Define schema migration, integrity validation and recovery-safe upgrade behavior for local SQLite databases.

## 2. Scope and exclusions

Local schema versioning, migration packaging, locking, preflight, execution, integrity checks, interrupted migration handling, compatibility and verification. Excludes server database migration orchestration (DTS-129), seed-data lifecycle (DTS-130), and backup/restore workflows (DTS-139).

## 3. Normative architecture constraints

- Local SQLite schema evolution must align with the global migration governance in DTS-129.
- Each database is scoped to one tenant/product/device and has its own schema version state.
- Migrations must work with encrypted SQLite as specified by DTS-135.
- A migration must not change tenant/product identity or merge product data boundaries.
- Offline clients may remain on an older schema; compatibility with synchronization contracts is governed jointly with Batch E.
- No automatic destructive migration or silent database recreation is permitted.

## 4. Requirements

| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS138-FR-001 | Every local database shall record an explicit schema family and applied migration version. | Must |
| DTS138-FR-002 | Local migration artifacts shall be immutable, versioned, checksummed and provider-compatible. | Must |
| DTS138-FR-003 | Only one migration runner may modify a given local database at a time. | Must |
| DTS138-FR-004 | Migrations shall validate source version, preconditions and target compatibility before mutation. | Must |
| DTS138-FR-005 | Migration execution shall be transactional where SQLite and the operation permit it; non-transactional steps shall be explicitly staged and recoverable. | Must |
| DTS138-FR-006 | Interrupted migrations shall be detected and resumed or recovered through a documented deterministic path. | Must |
| DTS138-FR-007 | Integrity checks shall run at defined lifecycle points and after restore or abnormal shutdown where indicated. | Must |
| DTS138-FR-008 | Failed integrity checks shall quarantine the database from ordinary writes until recovery is completed. | Must |
| DTS138-FR-009 | The client shall not silently delete/recreate a database when migration or integrity validation fails. | Must |
| DTS138-FR-010 | Migration outcomes, checksums and diagnostics shall be recorded without exposing business payloads or secrets. | Must |

## 5. Proposed design and contracts

### 5.1 Migration manifest
Each migration should declare immutable ID, product/schema family, source version range, target version, dependencies, checksum, encryption/provider compatibility, preconditions, operations, postconditions, estimated impact, transaction behavior, recovery classification and minimum client version.

### 5.2 Upgrade lifecycle
1. Resolve and validate database identity and encryption key.
2. Acquire an exclusive migration lock.
3. Read migration history and verify checksums.
4. Check source schema, app compatibility, free space and backup/recovery checkpoint requirements.
5. Execute ordered migration steps.
6. Verify postconditions and database integrity.
7. Commit migration history and target version only after successful verification.
8. Release lock and permit normal application access.

### 5.3 Interrupted and non-transactional operations
Prefer transactional DDL/data changes where supported. For operations that cannot be safely enclosed in a transaction, use explicit step markers, idempotent operations and a recovery state machine. A partially applied migration must not be reported as complete. Do not retry non-idempotent steps blindly.

### 5.4 Compatibility and offline devices
The client must know whether its schema and app version can safely use the currently available sync/API contract. Batch E defines sync compatibility. If a required migration cannot run because the device is offline or space is insufficient, the app must present a clear blocked/limited state and preserve the source database.

## 6. Data, consistency and lifecycle considerations

Maintain migration history with migration ID, checksum, source/target versions, started/completed timestamps, outcome, runner version and diagnostic reference. Avoid storing sensitive row values. Integrity checks should distinguish structural corruption, missing encryption key, schema mismatch and application-level invariant failure.

## 7. Security and privacy

- Migration artifacts must be trusted, integrity-checked and released through governed channels.
- Migration execution must run only after correct tenant/product database resolution.
- Prevent migration SQL or data transformations from crossing product boundaries.
- Protect migration locks against stale-owner errors and concurrent app windows.
- Diagnostics must not contain row payloads, passwords, keys or tokens.
- Treat imported/restored databases as untrusted until identity, key, schema and integrity checks pass.

## 8. Failure handling and operations

Expose migration progress, duration, lock wait, source/target version, failure class and recovery state. Provide safe export/backup checkpoint before risky migration where policy requires. If migration fails, preserve the database and provide a supportable recovery path; do not prompt users to delete data as the default remedy.

## 9. Testing and verification

Test fresh database, every supported upgrade path, checksum mismatch, concurrent migration attempts, process kill at each step, low disk, power loss, encrypted database open failure, corrupt pages, missing migration artifact, incompatible app version, post-restore migration and large data migration performance.

## 10. Dependencies

Upstream: DTS-129, DTS-134, DTS-135. Coordination: DTS-139, DTS-141–152, DTS-167, DTS-201, DTS-230, DTS-236.

## 11. Open decisions

- OD-138-01: Select local migration tooling and artifact format compatible with approved encrypted SQLite provider.
- OD-138-02: Define required backup/checkpoint policy before destructive or high-risk migrations.
- OD-138-03: Define supported upgrade path and minimum supported local schema/app version window.
- OD-138-04: Define integrity-check frequency and exact SQLite integrity/foreign-key/application invariant checks.
- OD-138-05: Define online/offline behavior when a client is behind the minimum sync-compatible schema.
- OD-138-06: Define whether migrations are bundled with app releases or delivered as separately signed compatible artifacts.

## 12. Acceptance criteria

- Migration history is versioned and tamper-evident through checksums.
- Concurrent migration is prevented.
- Interrupted migration is recoverable.
- Integrity failures quarantine rather than destroy data.
- App/schema/sync compatibility is checked before writes resume.
- Tests cover crash, low-space, corruption and upgrade paths.

## 13. Implementation boundary and approval

No implementation is authorized by this draft. Resolve open decisions, complete cross-document and security review, record owner dispositions, and obtain explicit owner approval before implementation planning can treat this specification as normative. Repository initialization and implementation remain separately gated.

## Owner approval disposition

**Status:** Owner-approved specification baseline. On 22 November 2026 at 03:57:50 UTC, the owner approved all recommended open decisions for Batch D, including the decisions applicable to this specification, without amendment. This approval does not waive the security/platform validation gates in the Batch D decision register and does not authorize implementation.
