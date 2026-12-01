## Document control

| Field | Value |
|---|---|
| Document ID | DTS-130 |
| Title | Provisioning and Seed Data Lifecycle |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Specify database creation/attachment, schema initialization, reference data and tenant-specific seed lifecycle.

## 2. Scope and exclusions
Provisioning stages, idempotency, seed classification, tenant customization, retry/recovery and lifecycle transitions. Excludes tenant registration and subscription policy (Batch F), migration mechanics (DTS-129) and routing (DTS-126).

## 3. Normative architecture constraints
- Provisioning follows the approved SMP tenant lifecycle and payment/entitlement gate.
- Tenant DB modes are Shared, Dedicated and Client Custom Server.
- Provisioning must not mix tenant/product data or identity domains.
- Provisioning is repeatable and recoverable without duplicate seed records.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS130-FR-001 | Provisioning shall be represented as an explicit state machine with durable stage outcomes. | Must |
| DTS130-FR-002 | Every provisioning stage shall be idempotent or have a documented compensation strategy. | Must |
| DTS130-FR-003 | Provisioning shall verify provider support, routing registration and schema compatibility before activation. | Must |
| DTS130-FR-004 | Seed data shall be classified as platform, product, tenant-default or tenant-customizable. | Must |
| DTS130-FR-005 | Re-running provisioning shall not duplicate or overwrite tenant-owned data. | Must |
| DTS130-FR-006 | Tenant activation shall occur only after required schema, seed, admin invitation and validation stages succeed. | Must |
| DTS130-FR-007 | Provisioning failures shall be resumable or safely compensatable and auditable. | Must |

## 5. Proposed design and contracts
### 5.1 Provisioning stages
Requested → entitlement/payment gate → database target allocation/validation → database creation or attachment → schema migration to target → platform/product seed → tenant defaults → routing registration → initial tenant admin invitation/verification → smoke validation → Ready/Active.

### 5.2 Seed taxonomy
- Platform reference data: controlled by platform release.
- Product reference data: controlled by product release.
- Tenant defaults: instantiated per tenant and thereafter tenant-owned.
- Tenant custom data: never overwritten by a routine seed refresh.

### 5.3 Idempotency
Use stable natural/business keys or explicit seed identifiers. Track seed package version and per-item application state. A seed update must declare whether it is additive, corrective, or requires a tenant-visible migration.

### 5.4 Recovery
A failed stage must expose safe retry, resume or compensating action. Do not delete a database automatically after a late-stage failure if tenant data or user activity may already exist.

## 6. Data, consistency and lifecycle considerations
Persist provisioning operation ID, tenant/product, stage, target logical database ID, schema version, seed package versions, timestamps, retry count and result. Do not put secrets or full connection strings in the operation record.

## 7. Security and privacy
Only authorized provisioning services may create/attach database targets. Prevent tenant-ID substitution, duplicate tenant allocation and seed package tampering. Keep initial admin invitation secrets short-lived and single-use under identity policy.

## 8. Failure handling and operations
Expose stage duration, backlog, retries, failed stage, drift and stuck operations. Provide operator-safe resume/cancel controls with audit.

## 9. Testing and verification
Test duplicate requests, retries after every stage, partial failure, concurrent provisioning, tenant customization preservation, schema mismatch, entitlement revoked mid-flow and custom-server validation failure.

## 10. Dependencies
Upstream: DEC-001–018, DTS-126, DTS-129, Batch F. Coordination: DTS-131–132, DTS-153–160, DTS-228–236.

## 11. Open decisions
- OD-130-01: Define provisioning orchestrator ownership and durable state store.
- OD-130-02: Define exact seed data ownership/versioning rules for each product.
- OD-130-03: Decide compensation and cleanup policy for each provisioning stage.
- OD-130-04: Define whether shared-mode provisioning allocates logical schema/tenant partition or another approved structure.

## 12. Acceptance criteria
- The DTS-130 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
