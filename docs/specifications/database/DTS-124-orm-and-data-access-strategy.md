## Document control

| Field | Value |
|---|---|
| Document ID | DTS-124 |
| Title | ORM and Data Access Strategy |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define the persistence abstraction, ORM usage boundaries and data-access patterns for platform-owned and tenant-owned data.

## 2. Scope and exclusions
ORM selection, entity mapping conventions, query execution boundaries, transactions, repositories/unit-of-work policy and raw SQL use. Excludes provider-specific support decisions (DTS-125), tenant routing (DTS-126), and physical AppConfiguration design (DTS-131).

## 3. Normative architecture constraints
- Each product/tenant database remains within its own data boundary.
- SMP data remains in `SaaSManagementDB`.
- Modular-monolith module boundaries and dependency direction remain enforced.
- Data access must preserve tenant/product context and server-side authorization.
- No generic repository abstraction may erase domain-specific query, transaction or authorization requirements.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS124-FR-001 | The platform shall define explicit data-access boundaries for each module and database ownership domain. | Must |
| DTS124-FR-002 | Persistence mappings shall be explicit, version-controlled and testable. | Must |
| DTS124-FR-003 | Queries shall be parameterized and generated from trusted metadata/code paths. | Must |
| DTS124-FR-004 | Transaction boundaries shall be explicit and scoped to a single transactional database. | Must |
| DTS124-FR-005 | Cross-database workflows shall use explicit orchestration/outbox patterns rather than distributed implicit transactions. | Must |
| DTS124-FR-006 | Raw SQL shall be parameterized, reviewed and covered by tests. | Must |
| DTS124-FR-007 | Data access shall not bypass authorization, tenant routing or audit requirements. | Must |
| DTS124-FR-008 | ORM migrations and runtime schema mutation shall follow DTS-129 governance. | Must |
| DTS124-FR-009 | Provider-specific behavior shall be isolated behind documented capabilities. | Must |

## 5. Proposed design and contracts
### 5.1 Boundary model
Define data-access modules by ownership: SMP platform data, product/tenant business data, local device data and analytical/read-model data. Each module declares its owning database, permitted schemas, transaction scope and allowed dependencies.

### 5.2 ORM decision criteria
Evaluate candidate ORM/data-access approaches against:
- .NET 10 compatibility and support lifecycle.
- Provider coverage required by DTS-125.
- Migration integration and deterministic model snapshots.
- Query translation quality, compiled query options and performance.
- Transaction semantics, concurrency handling and bulk-operation support.
- Observability, diagnostics and testability.
- Security controls for parameterization and tenant filters.

### 5.3 Contract
Every data-access operation must receive a validated execution context from the application boundary. Tenant/product identifiers must not be accepted as authoritative merely because they came from a client request. Query methods must expose domain intent and must not return unbounded data by default.

### 5.4 Repository policy
Use repositories only where they represent meaningful aggregate/domain persistence boundaries. Do not impose one universal generic repository over every table or query. Read-heavy projections may use purpose-built query handlers while writes continue through domain/application rules.

## 6. Data, consistency and lifecycle considerations
Model ownership, transaction scope, concurrency tokens, audit columns and retention requirements must be documented per aggregate. Database-generated values and provider-specific types must be covered by mapping tests.

## 7. Security and privacy
Enforce least-privilege database credentials, parameterized queries, encryption in transit, protected secrets, scoped tenant context and safe diagnostics. Never log credentials, connection strings or sensitive row payloads.

## 8. Failure handling and operations
Define connection pooling, command timeout, cancellation, transient-fault handling, retry boundaries and query telemetry. Retries must not duplicate non-idempotent writes; use idempotency/outbox where required.

## 9. Testing and verification
Unit-test mappings and query handlers; integration-test every supported provider; test tenant boundary isolation, transaction rollback, concurrency conflicts, query plans for critical paths and failure/retry behavior.

## 10. Dependencies
Upstream: architecture v1.2; Batch A request/job contracts. Coordination: DTS-125–133, DTS-127, DTS-129, DTS-133, DTS-141–152. Downstream: all modules and reporting.

## 11. Open decisions
- OD-124-01: Select ORM/data-access technology and supported version after provider and migration evaluation.
- OD-124-02: Decide whether separate read/write persistence paths are required for selected workloads.
- OD-124-03: Define aggregate mapping and repository conventions per module.
- OD-124-04: Define approved raw SQL/stored procedure use and review process.
- OD-124-05: Define standard concurrency strategy and exception translation.

## 12. Acceptance criteria
- The DTS-124 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
