# Document control

| Field | Value |
|---|---|
| Document ID | DTS-139 |
| Title | Local Backup and Recovery |
| Version | 0.1 |
| Status | Draft — technical and security review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | D — Local-first database, credentials and recovery |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** This is a detailed specification proposal under EAOS architecture v1.2 and Master Plan v1.4. It preserves approved identity, tenant/product and local-first boundaries. Proposed mechanisms and unresolved policies are not approved implementation choices. This document does not authorize repository, code, database, migration, infrastructure or deployment changes.

## 1. Purpose

Specify local backup, restore, device replacement and data-recovery behavior for tenant/product SQLite databases.

## 2. Scope and exclusions

Backup scope, consistency, encryption, retention, restore validation, device migration/replacement, corruption recovery and backup catalog metadata. Excludes server-side backup policy (DTS-133) and enterprise disaster recovery governance (DTS-235).

## 3. Normative architecture constraints

- Each backup must preserve tenant/product identity and must not be attachable to a different context without an explicit authorized restore/migration workflow.
- Backup files remain encrypted and keys are handled under DTS-135.
- Logout does not delete backup artifacts or business data.
- Local backup does not replace server backup obligations or synchronization.
- A backup is not considered valid solely because a file exists; integrity and restorability must be verified.
- Backup/restore must not bypass tenant lifecycle, subscription or authorization policy.

## 4. Requirements

| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS139-FR-001 | The client shall support a documented backup method for eligible local tenant/product databases. | Must |
| DTS139-FR-002 | Backups shall be transactionally consistent or created from a safe database snapshot/checkpoint mechanism. | Must |
| DTS139-FR-003 | Backup artifacts shall be encrypted and bound to source tenant/product/database identity. | Must |
| DTS139-FR-004 | Backup metadata shall include schema version, app compatibility, creation time, source identity marker and encryption-key reference metadata. | Must |
| DTS139-FR-005 | Restore shall validate identity, integrity, key availability, schema compatibility and target context before activation. | Must |
| DTS139-FR-006 | Restore shall not overwrite an existing database without explicit confirmation, authorization and a recoverable pre-restore checkpoint. | Must |
| DTS139-FR-007 | The system shall distinguish same-device recovery, device replacement and cross-device transfer. | Must |
| DTS139-FR-008 | Backup retention, export destination and deletion shall follow approved policy and user consent. | Must |
| DTS139-FR-009 | Corrupt or unverifiable backups shall be rejected or quarantined without replacing the current database. | Must |
| DTS139-FR-010 | Backup and restore events shall be auditable and observable without logging sensitive contents or keys. | Must |

## 5. Proposed design and contracts

### 5.1 Backup unit
The logical backup unit is one tenant/product local database plus the minimum metadata required to validate and recover it. Whether user verifier records, local preferences, sync queues and checkpoints are included must be explicit per data class. Sync queues must not be duplicated in a way that causes repeated business operations after restore; Batch E idempotency rules govern replay safety.

### 5.2 Backup flow
1. Validate database identity and current lifecycle state.
2. Quiesce writes or use a provider-supported consistent snapshot/backup mechanism.
3. Produce encrypted backup artifact and manifest.
4. Verify artifact integrity and readable metadata.
5. Record backup catalog metadata and retention state.
6. Resume writes and report completion.

### 5.3 Restore flow
1. Select backup and target context.
2. Verify source identity, user authorization and tenant/product compatibility.
3. Resolve required key material and decrypt only within the trusted storage boundary.
4. Restore to a staging location, never directly over the active database.
5. Run integrity, schema, identity and compatibility checks.
6. Reconcile sync state under Batch E rules and check account/subscription freshness.
7. Obtain explicit confirmation for replacement, preserve pre-restore checkpoint, then atomically activate the restored database.

### 5.4 Device replacement
A restored database on a new device must be registered as a new device-local instance. Device-bound credentials and key material may not be portable. Re-provision or reauthorize the new device as required; do not copy device identity or sync credentials blindly.

## 6. Data, consistency and lifecycle considerations

Manifest should include backup ID, source local database ID, tenant/product identity marker, device origin reference, schema family/version, app compatibility range, creation timestamp, encryption/key metadata reference, integrity result, included data classes and format version. Avoid raw passwords, access tokens and secret material. Define treatment of sync outbox/inbox, user verifiers, cached permissions and transient drafts separately.

## 7. Security and privacy

- Encrypt backups at rest and in transit when exported or transferred.
- Require explicit user/administrator authorization for export and restore.
- Prevent backup path traversal and unsafe archive extraction.
- Validate signatures/checksums and protect against backup substitution or rollback.
- Do not expose tenant data in shared OS backup locations without an approved policy.
- Do not create a universal recovery key or bypass platform key protection.
- After restore, require appropriate reauthentication and refresh server-controlled authorization/subscription state.

## 8. Failure handling and operations

Track last successful backup, age, size, integrity result, restore-test outcome and failure reason. Alert or warn when policy-defined backup age is exceeded. Provide clear outcomes for insufficient storage, missing keys, corrupt artifacts and unsupported schema. Preserve original database until restored staging copy passes all checks.

## 9. Testing and verification

Test active-write backup consistency, crash during backup, interrupted restore, corrupt/tampered artifact, wrong tenant/product, missing key, key rotation, older schema, new-device restore, duplicate sync operations, low disk, retention deletion and restore after app upgrade.

## 10. Dependencies

Upstream: DTS-133, DTS-134, DTS-135, DTS-138. Coordination: DTS-141–152, DTS-228, DTS-232, DTS-235, DTS-236.

## 11. Open decisions

- OD-139-01: Define backup triggers, frequency and retention by subscription/service tier and data class.
- OD-139-02: Decide whether backups are automatic, user-initiated, administrator-initiated or a combination.
- OD-139-03: Define permitted destinations (application-private, OS backup, user export, managed cloud) and consent requirements.
- OD-139-04: Define inclusion/exclusion of local profiles, offline verifiers, sync queues, checkpoints, drafts and cached metadata.
- OD-139-05: Define cross-device restore/key recovery and device re-enrollment requirements.
- OD-139-06: Define retention deletion, secure-erasure expectations and backup catalog behavior.
- OD-139-07: Define whether restore may downgrade schema and the required migration path.

## 12. Acceptance criteria

- Backup is consistent, encrypted and bound to source context.
- Restore validates before activation and never destroys the current database prematurely.
- New-device restore establishes a new device identity and does not clone credentials blindly.
- Sync replay risks are handled with Batch E idempotency.
- Backup retention and destination policy are explicit.
- Corrupt or wrong-context backup cannot become active.

## 13. Implementation boundary and approval

No implementation is authorized by this draft. Resolve open decisions, complete cross-document and security review, record owner dispositions, and obtain explicit owner approval before implementation planning can treat this specification as normative. Repository initialization and implementation remain separately gated.

## Owner approval disposition

**Status:** Owner-approved specification baseline. On 22 November 2026 at 03:57:50 UTC, the owner approved all recommended open decisions for Batch D, including the decisions applicable to this specification, without amendment. This approval does not waive the security/platform validation gates in the Batch D decision register and does not authorize implementation.
