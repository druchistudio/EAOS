# Document control

| Field | Value |
|---|---|
| Document ID | DTS-135 |
| Title | SQLite Encryption and Key Management |
| Version | 0.1 |
| Status | Draft — technical and security review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | D — Local-first database, credentials and recovery |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** This is a detailed specification proposal under EAOS architecture v1.2 and Master Plan v1.4. It preserves approved identity, tenant/product and local-first boundaries. Proposed mechanisms and unresolved policies are not approved implementation choices. This document does not authorize repository, code, database, migration, infrastructure or deployment changes.

## 1. Purpose

Specify confidentiality and key lifecycle controls for local SQLite databases and associated local backup artifacts.

## 2. Scope and exclusions

Encryption-at-rest requirements, key generation/protection, key derivation or wrapping boundaries, unlock lifecycle, rotation compatibility, backup encryption and key-loss handling. Excludes selection of a specific encryption extension/library and OS secure-storage API until validated and approved.

## 3. Normative architecture constraints

- Local SQLite databases contain tenant business and potentially personal or financial data and must be protected at rest.
- Encryption must be compatible with supported desktop/mobile deployment targets and recovery requirements.
- Passwords are not encryption keys by default; password verification and database key management are separate concerns.
- Key material must not be stored alongside the database in plaintext.
- Offline credential rotation is disabled by default under ADD-001; enabling it requires an explicit tenant policy and must not silently strand offline data.

## 4. Requirements

| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS135-FR-001 | Every production local business database shall be encrypted at rest using an approved, maintained implementation. | Must |
| DTS135-FR-002 | Database encryption keys shall be generated using a cryptographically secure random source. | Must |
| DTS135-FR-003 | Raw database keys shall not be stored in plaintext beside the database or in ordinary application preferences. | Must |
| DTS135-FR-004 | Key protection shall use platform-appropriate secure storage or a reviewed key-wrapping design. | Must |
| DTS135-FR-005 | Key access shall be limited to the active application security boundary and authorized lifecycle operations. | Must |
| DTS135-FR-006 | Backup artifacts shall remain encrypted and shall not weaken source database protection. | Must |
| DTS135-FR-007 | Key rotation shall be atomic or recoverable and shall preserve access to verified data through interruption. | Must |
| DTS135-FR-008 | Key loss or secure-store unavailability shall fail closed and provide a documented recovery path; no plaintext fallback is permitted. | Must |
| DTS135-FR-009 | Key identifiers and versions may be logged, but key material and derivation inputs shall never be logged. | Must |
| DTS135-FR-010 | Encryption implementation and cryptographic parameters shall undergo security review and platform certification before release. | Must |

## 5. Proposed design and contracts

### 5.1 Key hierarchy
Separate the database encryption key from user passwords, access tokens, sync credentials and application signing keys. Evaluate a per-database data-encryption key (DEK) protected by a platform-held key-encryption key (KEK), with a key reference stored in the local registry. This is a proposed pattern, not an approved algorithm or API selection.

### 5.2 Unlock lifecycle
1. Resolve trusted database identity.
2. Request access to the associated protected key reference from the platform security boundary.
3. Verify key metadata/version and database identity.
4. Open the database through the approved encrypted SQLite provider.
5. Keep key material in memory only as long as required by the provider and application lifecycle.
6. Close handles and clear transient key buffers on logout, context switch, lock or process shutdown where technically possible.

### 5.3 Key storage options
Evaluate native secure storage facilities on each supported platform, including device-bound protection, backup/migration behavior, biometric or device-unlock gating, and behavior after reinstall or OS restore. A common abstraction may be used, but platform guarantees must not be represented as identical where they differ.

### 5.4 Rotation
Distinguish encryption-key rotation from user password change and from ADD-001 offline credential rotation. Rotation must support staged metadata, old/new key availability during the operation, atomic completion markers and crash recovery. Do not delete the old key until the new database is verified and a recovery checkpoint exists.

## 6. Data, consistency and lifecycle considerations

Store only non-secret key metadata in the database/registry: key reference ID, algorithm/provider identifier, key version, creation time and rotation state. Do not store raw keys, passwords or recovery secrets in the database. Define whether encrypted backups retain the original DEK envelope or are re-encrypted under a backup-specific key hierarchy.

## 7. Security and privacy

- Use vetted cryptographic libraries and platform APIs; do not implement cryptographic primitives.
- Require authenticated encryption/integrity protection for database pages or an equivalent provider guarantee.
- Protect against key substitution, rollback to obsolete key metadata and cross-tenant key reuse.
- Assess rooted/jailbroken devices, compromised OS accounts, memory disclosure, crash dumps and debug logging.
- Define key backup/recovery without creating a universal platform-held decryption key.
- Apply separation of duties to any administrative recovery mechanism.

## 8. Failure handling and operations

Expose encryption provider/version, key availability, rotation status and failures without revealing secrets. A missing key must produce a recoverable `RecoveryRequired` state, not an attempt to open an unencrypted database. Key-store outages must not trigger plaintext fallback or destructive recreation.

## 9. Testing and verification

Test encryption-at-rest inspection, wrong-key rejection, tampered database, missing/invalid key reference, OS secure-store denial, reinstall/restore behavior, process crash during rotation, low-storage interruption, backup/restore across supported device scenarios, key rollback and cross-context key substitution.

## 10. Dependencies

Upstream: DTS-134, DTS-116, DTS-122, ADD-001, DTS-228. Coordination: DTS-136, DTS-139, DTS-140, DTS-201, DTS-235.

## 11. Open decisions

- OD-135-01: Select and certify the encrypted SQLite implementation/provider for every supported desktop/mobile target.
- OD-135-02: Select platform secure-storage APIs and define fallback behavior where hardware-backed protection is unavailable.
- OD-135-03: Approve cryptographic algorithms, key sizes, page authentication/integrity model and cryptographic policy.
- OD-135-04: Define key recovery, device replacement and reinstall recovery policy.
- OD-135-05: Define encryption-key rotation triggers, overlap window and recovery retention.
- OD-135-06: Define whether backup artifacts use the database DEK envelope or a separate backup-key hierarchy.

## 12. Acceptance criteria

- No local production database can be opened without its protected key.
- Key material is separated from user passwords and ordinary application storage.
- Wrong-key, tamper and key-loss cases fail closed.
- Rotation is interruption-safe and testable.
- Backup confidentiality is maintained.
- Each supported platform's guarantees and limitations are documented.

## 13. Implementation boundary and approval

No implementation is authorized by this draft. Resolve open decisions, complete cross-document and security review, record owner dispositions, and obtain explicit owner approval before implementation planning can treat this specification as normative. Repository initialization and implementation remain separately gated.

## Owner approval disposition

**Status:** Owner-approved specification baseline. On 22 November 2026 at 03:57:50 UTC, the owner approved all recommended open decisions for Batch D, including the decisions applicable to this specification, without amendment. This approval does not waive the security/platform validation gates in the Batch D decision register and does not authorize implementation.
