## Document control

| Field | Value |
|---|---|
| Document ID | DTS-133 |
| Title | Database Backup and Restore |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define backup, restore, retention, verification and recovery objectives for SMP and tenant database boundaries.

## 2. Scope and exclusions
Backup classes, schedules, retention, encryption, restore workflows, tenant-level recovery and disaster recovery testing. Excludes detailed infrastructure topology (DTS-232) and overall business continuity governance (DTS-235).

## 3. Normative architecture constraints
- SMP and tenant database backups remain logically isolated.
- Shared-mode restore must not unintentionally overwrite or expose other tenants' data.
- Client Custom Server backup responsibility must be explicit and contractually communicated.
- Restore operations require authorization, audit and post-restore validation.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS133-FR-001 | Each database mode shall have a documented backup responsibility and recovery model. | Must |
| DTS133-FR-002 | Backups shall be encrypted in transit and at rest using approved key management. | Must |
| DTS133-FR-003 | Backup integrity and restorability shall be verified periodically. | Must |
| DTS133-FR-004 | Restore shall be authorized, scoped, auditable and validated before service resumes. | Must |
| DTS133-FR-005 | Recovery objectives (RPO/RTO) shall be defined per service and data class. | Must |
| DTS133-FR-006 | Shared-mode recovery shall preserve tenant isolation and define tenant-specific recovery options. | Must |
| DTS133-FR-007 | Backup retention and deletion shall follow approved legal, contractual and privacy policy. | Must |
| DTS133-FR-008 | Backup failures and missed recovery objectives shall alert responsible operators. | Must |

## 5. Proposed design and contracts
### 5.1 Backup classes
Evaluate full, differential/incremental, transaction-log/point-in-time and logical export approaches per provider and database mode. Define backup consistency guarantees and encryption/key dependencies.

### 5.2 Restore scenarios
Specify whole SMP restore, dedicated tenant restore, shared database point-in-time restore, tenant-level logical recovery, accidental deletion recovery, corruption recovery and regional disaster recovery.

### 5.3 Shared database challenge
A physical point-in-time restore may affect multiple tenants. Define a tested tenant extraction/replay strategy or explicitly document that only broader database recovery is supported for a given scenario. Never promise per-tenant restore without proof.

### 5.4 Client Custom Server
Document tenant responsibility, required backup evidence and the limits of platform-managed recovery. If the platform has no access to backup infrastructure, state that clearly in the tenant agreement and operational UI.

## 6. Data, consistency and lifecycle considerations
Define backup catalogue metadata, source database identity, provider/version, backup timestamp, consistency marker, encryption key reference, retention expiry, integrity result and restore test record.

## 7. Security and privacy
Restrict backup access to authorized roles and services. Encrypt backup artifacts and protect keys separately. Ensure restored environments do not accidentally re-enable production integrations, outbound webhooks or scheduled jobs.

## 8. Failure handling and operations
Monitor backup completion, age, size anomalies, integrity, restore-test success, storage consumption and RPO/RTO breaches. Maintain immutable audit records for restore approvals and execution.

## 9. Testing and verification
Perform scheduled restore drills for each supported provider/mode; test point-in-time recovery, shared tenant extraction, encryption key loss scenarios, corrupted backup detection, retention deletion and post-restore isolation.

## 10. Dependencies
Upstream: DTS-125–129, DTS-228. Coordination: DTS-232, DTS-235, DTS-236, Batch F lifecycle and contractual policy.

## 11. Open decisions
- OD-133-01: Define RPO/RTO by data class and subscription/service tier.
- OD-133-02: Define backup schedule, retention and immutable-copy policy.
- OD-133-03: Determine supported tenant-level restore for Shared mode.
- OD-133-04: Define Client Custom Server backup verification and responsibility contract.
- OD-133-05: Define restore approval roles, emergency process and post-restore checklist.

## 12. Acceptance criteria
- The DTS-133 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
