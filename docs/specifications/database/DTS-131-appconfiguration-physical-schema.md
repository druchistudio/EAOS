## Document control

| Field | Value |
|---|---|
| Document ID | DTS-131 |
| Title | AppConfiguration Physical Schema |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define the physical persistence schema for the `AppConfiguration` capability across the approved database boundaries.

## 2. Scope and exclusions
Configuration records, ownership, keys, value representation, versioning, scope, constraints and indexing. Excludes effective-value resolution and serialization rules (DTS-132).

## 3. Normative architecture constraints
- Configuration data is scoped to its owning platform, product or tenant boundary.
- SMP configuration remains isolated from tenant business configuration.
- Sensitive values must be stored as protected secret references, not ordinary plaintext configuration values.
- Configuration must be versioned and auditable.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS131-FR-001 | The physical schema shall represent configuration ownership and scope explicitly. | Must |
| DTS131-FR-002 | Configuration keys shall be unique within their declared owner and scope. | Must |
| DTS131-FR-003 | Records shall support value type, schema/version metadata and lifecycle status. | Must |
| DTS131-FR-004 | Sensitive configuration shall reference protected secret material rather than store plaintext secrets. | Must |
| DTS131-FR-005 | Configuration changes shall be auditable and concurrency-safe. | Must |
| DTS131-FR-006 | The schema shall support deprecation and migration of configuration keys. | Must |
| DTS131-FR-007 | Physical schema shall not encode authorization decisions as unvalidated client-controlled values. | Must |

## 5. Proposed design and contracts
### 5.1 Candidate logical fields
The schema design should evaluate: configuration ID; owner type; owner ID; product/module scope; environment scope where applicable; configuration key; value type; serialized value or secret reference; schema version; status; effective-from/effective-to if required; row version; created/updated metadata.

### 5.2 Constraints
Define unique constraints around owner/scope/key. Define indexes for effective lookup and administrative listing. Use foreign keys where ownership tables and database boundary permit. Avoid polymorphic references that cannot be integrity-checked without a documented rationale.

### 5.3 Storage rules
Separate ordinary configuration from secrets. Establish maximum value sizes and supported primitive/structured value types. Keep configuration values independent of UI-only metadata unless the owning feature explicitly requires that relationship.

## 6. Data, consistency and lifecycle considerations
Physical schema must support optimistic concurrency, audit history or immutable change events, key deprecation and safe migration. Decide whether history is in-row, append-only or external audit store.

## 7. Security and privacy
Tenant ownership must be enforced in all reads/writes. Secret values must not be queryable through ordinary configuration APIs. Validate type and size before persistence.

## 8. Failure handling and operations
Provide indexes for common effective-value lookup and administrative filtering. Monitor malformed values, stale versions and configuration resolution failures.

## 9. Testing and verification
Test unique scope keys, tenant isolation, concurrency conflicts, schema evolution, secret-reference handling, large values and migration of deprecated keys.

## 10. Dependencies
Upstream: architecture v1.2, DTS-124–127. Coordination: DTS-132, DTS-228, DTS-229, DTS-236.

## 11. Open decisions
- OD-131-01: Confirm exact owner/scope taxonomy and key uniqueness model.
- OD-131-02: Decide whether configuration history is stored in the same DB or a separate audit facility.
- OD-131-03: Define supported value types, size limits and structured-value format.
- OD-131-04: Confirm whether environment scope is persisted per record or handled by deployment configuration.

## 12. Acceptance criteria
- The DTS-131 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
