## Document control

| Field | Value |
|---|---|
| Document ID | DTS-129 |
| Title | Schema Migration Framework |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define a controlled, repeatable and auditable schema migration lifecycle across SMP, tenant databases and local databases.

## 2. Scope and exclusions
Migration authoring, versioning, ordering, locking, compatibility, execution, rollback/forward-fix, tenant fleet orchestration and verification. Excludes seed-data content policy (DTS-130) and local SQLite specifics (DTS-138).

## 3. Normative architecture constraints
- Migrations are version-controlled and deterministic.
- SMP and each product/tenant database have explicit migration ownership and version state.
- Tenant databases may be on different supported schema versions during controlled rollout.
- Migration execution must respect tenant lifecycle, database mode and provider support.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS129-FR-001 | Every schema migration shall have a unique immutable identifier and ordered dependency metadata. | Must |
| DTS129-FR-002 | Migration artifacts shall be version-controlled, reviewed and reproducible. | Must |
| DTS129-FR-003 | The system shall track applied migration state per database boundary. | Must |
| DTS129-FR-004 | Concurrent migration attempts against the same database shall be prevented through a reliable lock. | Must |
| DTS129-FR-005 | Production migrations shall support preflight validation and post-migration verification. | Must |
| DTS129-FR-006 | Destructive changes shall use an approved expand/contract strategy and explicit approval. | Must |
| DTS129-FR-007 | Migration failure shall stop unsafe progression and preserve diagnostic evidence. | Must |
| DTS129-FR-008 | Rollback claims shall be made only where a tested rollback is actually safe; otherwise document forward-fix. | Must |
| DTS129-FR-009 | Tenant fleet rollout shall support bounded batches, pause/resume and failure isolation. | Must |

## 5. Proposed design and contracts
### 5.1 Migration package
Each migration records ID, product/module owner, target database boundary, provider compatibility, preconditions, operations, postconditions, estimated impact, reversibility classification, data transformation strategy and verification query/tests.

### 5.2 Execution phases
Prepare and validate → acquire migration lock → verify source schema/version → execute ordered steps → verify postconditions → record applied version/checksum → release lock → publish outcome.

### 5.3 Expand/contract
For breaking changes, deploy additive schema first, deploy code compatible with old/new forms, backfill, verify, switch reads/writes, and remove obsolete structures only after compatibility window and explicit approval.

### 5.4 Fleet orchestration
A rollout coordinator should select eligible tenant databases, enforce concurrency/rate limits, isolate failures, record per-tenant outcomes and support pause/resume. No migration may run against a tenant whose lifecycle or database state disallows it.

## 6. Data, consistency and lifecycle considerations
Migration history must include immutable ID, checksum, start/end timestamps, runner identity, source/target version, outcome and diagnostic reference. Secrets and business payloads must not be stored in migration logs.

## 7. Security and privacy
Migration runner credentials must be scoped to the target database. Protect migration artifacts and signing/release provenance. Prevent tenant context spoofing and unauthorized production execution.

## 8. Failure handling and operations
Provide preflight reports, duration metrics, lock wait metrics, per-database status, failure reason and drift detection. Avoid automatic unbounded retry of partially applied non-idempotent migrations.

## 9. Testing and verification
Test fresh install, upgrade from every supported prior schema, interrupted execution, lock contention, provider differences, partial tenant fleet failure, checksum drift, backfill verification and expand/contract compatibility.

## 10. Dependencies
Upstream: DTS-124–128. Coordination: DTS-130, DTS-131, DTS-133, DTS-138, DTS-154, DTS-167, DTS-232, DTS-234, DTS-236.

## 11. Open decisions
- OD-129-01: Select migration framework/tooling and artifact format.
- OD-129-02: Define migration ownership granularity (product, module, database boundary).
- OD-129-03: Define tenant fleet rollout concurrency and maintenance-window policy.
- OD-129-04: Define supported rollback versus forward-fix classifications.
- OD-129-05: Define schema compatibility window and minimum supported version.

## 12. Acceptance criteria
- The DTS-129 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
