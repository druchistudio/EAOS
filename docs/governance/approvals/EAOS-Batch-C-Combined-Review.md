# EAOS Batch C — Combined Specification Review


# Batch C — Database, ORM and Migration Architecture

**Batch:** C  
**Specification range:** DTS-124–DTS-133  
**Version:** 0.1  
**Status:** Owner-approved; implementation/certification details remain  
**Baseline:** EAOS architecture v1.2 and Master Plan v1.2  
**Implementation authorization:** Not granted

## Specification index

| ID | Specification |
|---|---|
| DTS-124 | ORM and Data Access Strategy |
| DTS-125 | Database Provider Support Matrix |
| DTS-126 | Tenant Database Routing |
| DTS-127 | Shared Database Tenant Isolation |
| DTS-128 | Custom Server Connection Validation |
| DTS-129 | Schema Migration Framework |
| DTS-130 | Provisioning and Seed Data Lifecycle |
| DTS-131 | AppConfiguration Physical Schema |
| DTS-132 | Configuration Serialization and Effective-Value Resolution |
| DTS-133 | Database Backup and Restore |

## Review sequence
1. Review ownership and provider boundaries (DTS-124–125).
2. Review tenant routing and isolation (DTS-126–128).
3. Review migration and provisioning lifecycle (DTS-129–130).
4. Review configuration persistence and resolution (DTS-131–132).
5. Review backup and restore guarantees (DTS-133).
6. Reconcile all open decisions and dependencies before owner approval.

## Batch-level invariants
- SMP data remains isolated in `SaaSManagementDB`.
- Product/tenant database ownership and the Shared, Dedicated and Client Custom Server modes are preserved.
- Client-supplied tenant/product context and connection details are not authoritative.
- Shared mode must provide enforceable tenant isolation across all query paths.
- Migrations and provisioning must be repeatable, auditable and failure-aware.
- Configuration values are typed, scoped and validated; secrets are referenced through protected secret handling.
- Backup/restore claims must match tested recovery capabilities.

## Review limitations
This is a document-level draft set. No database provider, ORM, migration framework, schema, backup service, database, source code or infrastructure has been selected or created by this batch.



---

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


---

## Document control

| Field | Value |
|---|---|
| Document ID | DTS-125 |
| Title | Database Provider Support Matrix |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Establish the official database provider support matrix, capability tiers and validation policy.

## 2. Scope and exclusions
Supported relational providers, versions, feature tiers and compatibility testing. Excludes tenant routing (DTS-126), shared-schema isolation design (DTS-127) and client custom-server onboarding flow (DTS-128).

## 3. Normative architecture constraints
- Provider choice must respect database-per-tenant and SMP isolation requirements.
- Shared, Dedicated and Client Custom Server modes remain distinct deployment/data modes.
- Provider support must be evidence-based; do not claim compatibility without automated tests.
- Product database boundaries remain isolated.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS125-FR-001 | The platform shall publish an explicit provider and version support matrix. | Must |
| DTS125-FR-002 | Each provider shall have a defined capability and limitation profile. | Must |
| DTS125-FR-003 | A provider shall not be marked supported until migrations, transactions, data types and critical queries pass its test suite. | Must |
| DTS125-FR-004 | Unsupported provider/version combinations shall fail preflight validation with actionable errors. | Must |
| DTS125-FR-005 | Provider upgrades shall follow a compatibility and deprecation policy. | Must |
| DTS125-FR-006 | Product modules shall not depend on provider-specific behavior without an explicit capability contract. | Must |

## 5. Approved design and contracts
### 5.1 Support tiers
Propose three statuses: **Supported** (CI-tested and production eligible), **Conditionally supported** (documented constraints and approved deployment scenarios), and **Unsupported** (not provisionable).

### 5.2 Evaluation dimensions
For each candidate record engine/version, .NET provider package, ORM provider, transaction/isolation behavior, JSON support, indexing, full-text/search capability, migration behavior, backup/restore integration, connection pooling, licensing and operational support.

### 5.3 Matrix format
The maintained matrix shall include: provider; tested versions; support tier; supported tenant modes; required extensions; known limitations; migration path; backup/restore path; CI test coverage; minimum patch policy; end-of-support date.

### 5.4 Owner-approved initial provider/edition

**Owner decision (22 November 2026, 03:42:37 UTC):** Microsoft SQL Server Express is the initial supported database edition for EAOS. SQL Server Express is an edition of Microsoft SQL Server; the provider remains the SQL Server provider.

The initial supported tier shall target SQL Server Express. The exact major version and servicing level must be selected against Microsoft's then-current support lifecycle during implementation planning.

Express-specific constraints are mandatory design inputs:
- Document and enforce database-size and resource limits for the selected Express release.
- Do not assume feature parity with higher SQL Server editions.
- Do not depend on SQL Server Agent; scheduling remains in the EAOS application/worker-host layer.
- Test migrations, transactions, concurrency, performance, backup/restore and operational behavior on Express itself.
- Define capacity alerts, provisioning safeguards and an upgrade path before production rollout.
- Shared, Dedicated and Client Custom Server modes may use Express only where the actual topology and workload pass certification. Higher SQL Server editions are not included in the initial support promise unless separately approved and tested.
- No other database engine is added to the initial Supported tier by this decision.

### 5.5 Support certification gates

A specific SQL Server Express release may be marked Supported only after:
1. ORM/provider and migration compatibility tests pass.
2. Tenant isolation tests pass for Shared mode.
3. Provisioning and routing tests pass for Shared, Dedicated and any claimed custom-server topology.
4. Capacity, concurrency and representative workload tests pass within Express limits.
5. Backup/restore and recovery tests pass on Express.
6. Monitoring, alert thresholds, operational runbooks and upgrade/migration path are documented.

## 6. Data, consistency and lifecycle considerations
Schema portability must be tested using actual migrations and representative data. Provider-specific types and collation behavior require explicit mapping and compatibility tests.

## 7. Security and privacy
Validate TLS, authentication mode, least-privilege roles, encryption at rest responsibility, audit support and secret rotation for each provider. Client-managed infrastructure must pass the same security baseline.

## 8. Failure handling and operations
Provider support must include backup/restore verification, monitoring, patch lifecycle, connection saturation behavior and operational runbooks.

## 9. Testing and verification
Run provider contract tests, migration round trips, transaction/concurrency suites, collation/precision tests, backup restore drills and performance baselines on each supported version.

## 10. Dependencies
Upstream: architecture v1.2 and hosting modes. Coordination: DTS-124, DTS-126, DTS-128, DTS-129, DTS-133, DTS-232, DTS-235, DTS-236.

## 11. Open decisions
- OD-125-01: **RESOLVED — OWNER APPROVED:** SQL Server Express is the initial supported database edition. Exact major version/servicing level remains a release-planning and certification item.
- OD-125-02: **PARTIALLY RESOLVED:** Express is the initial edition. Each of Shared, Dedicated and Client Custom Server modes must pass topology-specific certification before being advertised as supported.
- OD-125-03: Define minimum patch and end-of-support policy for the selected Express release.
- OD-125-04: Decide whether provider-specific capabilities are optional, mandatory or product-gated.
- OD-125-05: Define Express capacity alert thresholds, tenant/database sizing guidance and upgrade path before production rollout.

## 12. Acceptance criteria
- The DTS-125 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Owner approval and implementation boundary

The owner approved Batch C and the recommended decisions on 22 November 2026 at 03:42:37 UTC, with the initial database edition changed to SQL Server Express. See `EAOS-Batch-A-B-C-Owner-Approval-Record.md`.

The decision to use SQL Server Express is approved. Exact release selection, Express capacity thresholds, topology certification and support lifecycle parameters remain engineering validation items.

No code, database, schema, migration, infrastructure or deployment change is authorized by this specification approval.


---

## Document control

| Field | Value |
|---|---|
| Document ID | DTS-126 |
| Title | Tenant Database Routing |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Specify safe resolution and routing from a validated tenant/product context to the correct database connection.

## 2. Scope and exclusions
Server-side tenant/product resolution, connection lookup, pooling, cache invalidation and failure behavior. Excludes the shared-database isolation mechanism (DTS-127) and custom server connection validation (DTS-128).

## 3. Normative architecture constraints
- SMP uses `SaaSManagementDB` and does not route into tenant business data by default.
- Tenant/product database modes are Shared, Dedicated and Client Custom Server.
- A tenant/product may have separate databases per product; no implicit cross-product database sharing.
- Client-supplied database names, connection strings or routing keys are never trusted.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS126-FR-001 | The server shall resolve database routing from authenticated, validated tenant/product context. | Must |
| DTS126-FR-002 | The routing registry shall map a tenant/product/database purpose to an approved logical database target. | Must |
| DTS126-FR-003 | Clients shall never supply authoritative connection strings or physical database identifiers. | Must |
| DTS126-FR-004 | Routing shall enforce product and tenant isolation before opening a connection. | Must |
| DTS126-FR-005 | Connection pools shall be bounded and partitioned to prevent cross-tenant context leakage. | Must |
| DTS126-FR-006 | Routing cache entries shall support versioning, invalidation and emergency disablement. | Must |
| DTS126-FR-007 | Missing, suspended or inconsistent routing records shall fail closed. | Must |
| DTS126-FR-008 | Routing decisions and administrative changes shall be auditable without exposing secrets. | Must |

## 5. Proposed design and contracts
### 5.1 Resolution sequence
1. Authenticate in the correct identity domain.
2. Resolve tenant/product context using trusted server-side records.
3. Validate tenant lifecycle and entitlement gates.
4. Resolve database mode and logical database purpose.
5. Retrieve protected connection material from the approved secret/configuration boundary.
6. Validate routing record status/version.
7. Open a connection using the selected provider and scoped pool.
8. Apply database-level and application-level isolation controls.

### 5.2 Logical routing key
Proposed logical key: `(TenantId, ProductId, DatabasePurpose, Environment)`. The key is internal and does not expose physical names to clients.

### 5.3 Pooling and cache
Pools must not be keyed only by a user-controlled tenant label. Pool identity must include a stable, server-managed target identity and credential/configuration version. Routing changes must invalidate or drain affected pools.

### 5.4 Failure behavior
Unknown tenant, invalid product entitlement, suspended tenant, missing mapping, disabled database, failed credential retrieval or provider mismatch must fail closed and produce a correlated operational event.

## 6. Data, consistency and lifecycle considerations
Maintain a routing registry with stable logical IDs, provider identifier, mode, secret reference, schema compatibility state, health state and configuration version. Physical credentials are stored outside ordinary application configuration.

## 7. Security and privacy
Prevent IDOR-style tenant switching, connection-string injection, SSRF through database endpoints, secret leakage and cross-tenant pool reuse. Custom endpoint validation is governed by DTS-128.

## 8. Failure handling and operations
Expose routing latency, pool exhaustion, connection failures, stale cache, health status and tenant-safe correlation IDs. Avoid tenant-sensitive values in metric labels.

## 9. Testing and verification
Test forged tenant/product context, concurrent tenants on reused workers, pool isolation, routing changes, stale-cache invalidation, disabled targets, secret rotation and outage behavior.

## 10. Dependencies
Upstream: DTS-117, DTS-118, DTS-121, DEC-001–DEC-018. Coordination: DTS-125, DTS-127, DTS-128, DTS-130, DTS-133, DTS-154, DTS-232.

## 11. Open decisions
- OD-126-01: Define authoritative routing registry ownership and storage.
- OD-126-02: Decide routing cache TTL and event-driven invalidation mechanism.
- OD-126-03: Define pool partitioning, limits and drain behavior.
- OD-126-04: Define health-check frequency and failover policy.
- OD-126-05: Define database-purpose taxonomy and read/write endpoint support.

## 12. Acceptance criteria
- The DTS-126 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.


---

## Document control

| Field | Value |
|---|---|
| Document ID | DTS-127 |
| Title | Shared Database Tenant Isolation |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define the data-isolation contract for tenants whose logical data is hosted in a shared physical database.

## 2. Scope and exclusions
Tenant discriminator strategy, query enforcement, uniqueness, indexes, row-level security evaluation, background jobs and test requirements. Excludes routing mechanics (DTS-126) and database provider matrix (DTS-125).

## 3. Normative architecture constraints
- Shared mode must not weaken logical tenant isolation.
- Authorization and tenant context are server-trusted.
- Product data remains isolated from SMP identity/management data.
- Background jobs and reporting must preserve the same tenant boundary as interactive APIs.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS127-FR-001 | Every tenant-owned row in shared mode shall have an immutable tenant ownership key or an equivalent enforceable isolation mechanism. | Must |
| DTS127-FR-002 | Every query path shall apply tenant isolation, including raw SQL, jobs, exports and reports. | Must |
| DTS127-FR-003 | Tenant-owned uniqueness constraints shall include tenant scope where required. | Must |
| DTS127-FR-004 | Cross-tenant access shall be denied by default and tested automatically. | Must |
| DTS127-FR-005 | Data access shall not permit clients to override tenant ownership fields. | Must |
| DTS127-FR-006 | Administrative cross-tenant operations shall use explicit privileged workflows with audit. | Must |
| DTS127-FR-007 | Shared-mode schema changes shall preserve isolation during rolling deployment and migration. | Must |

## 5. Proposed design and contracts
### 5.1 Isolation layers
Evaluate a defense-in-depth combination of:
- Mandatory tenant context in application query execution.
- ORM query filters or equivalent scoped query APIs.
- Database constraints and indexes including tenant ownership.
- Optional provider-native row-level security where supported and verified.
- Separate database roles/permissions where feasible.

No single ORM filter is sufficient as the sole security boundary.

### 5.2 Write ownership
Tenant ownership is assigned by trusted server-side context during creation. Update operations cannot move a row between tenants by changing its tenant key. Bulk import, synchronization, jobs and administrative tools must use the same enforcement contract.

### 5.3 Cross-tenant administration
Any cross-tenant reporting or support workflow requires explicit authorization, narrow purpose, auditable scope and controlled output. It must not be exposed as a general-purpose bypass.

### 5.4 Migration compatibility
Migration scripts must account for tenant ownership columns, backfill verification, indexes, constraints and application versions that may overlap during deployment.

## 6. Data, consistency and lifecycle considerations
Tenant keys must be non-null for tenant-owned data. Define uniqueness and foreign-key scope to prevent references across tenants. Shared lookup/reference data must be explicitly classified as global, product-level or tenant-owned.

## 7. Security and privacy
Threat model includes missing filters, filter bypass, raw SQL, joins, nested child tables, exports, counts, search indexes, cache keys, background tasks and synchronization. Database-level controls must be assessed per provider.

## 8. Failure handling and operations
Alert on missing tenant context, attempted ownership mutation, isolation guard failures and anomalous privileged cross-tenant access. Do not log full business records.

## 9. Testing and verification
Automated negative tests must attempt cross-tenant reads/writes for every persistence path. Include child relationships, aggregates, pagination counts, search, exports, scheduled jobs, sync and raw SQL.

## 10. Dependencies
Upstream: DTS-117–123 and DTS-124. Coordination: DTS-125, DTS-126, DTS-129, DTS-141–152, DTS-203–211, DTS-227.

## 11. Open decisions
- OD-127-01: Choose mandatory isolation layers for each supported provider.
- OD-127-02: Decide whether provider-native row-level security is mandatory, optional or unsupported.
- OD-127-03: Define global/shared reference-data classification and ownership.
- OD-127-04: Define cross-tenant operational reporting approval and audit requirements.

## 12. Acceptance criteria
- The DTS-127 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.


---

## Document control

| Field | Value |
|---|---|
| Document ID | DTS-128 |
| Title | Custom Server Connection Validation |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define the secure onboarding, validation and ongoing health process for a tenant-selected client-managed database server.

## 2. Scope and exclusions
Endpoint and credential validation, network reachability, provider compatibility, least privilege, encryption, secret storage, revalidation and revocation. Excludes tenant routing (DTS-126) and backup responsibility allocation (DTS-133).

## 3. Normative architecture constraints
- Client Custom Server is an approved tenant database mode, not permission to bypass platform controls.
- Physical endpoints and credentials are treated as untrusted input.
- Tenant/product context and subscription entitlement must be validated before registration.
- Secrets are never stored in plaintext application metadata or returned to clients.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS128-FR-001 | Custom server registration shall require an authorized tenant administrator workflow. | Must |
| DTS128-FR-002 | The platform shall validate provider/version, connectivity, TLS and required database permissions before activation. | Must |
| DTS128-FR-003 | Endpoint validation shall prevent access to prohibited network ranges and metadata services. | Must |
| DTS128-FR-004 | Credentials shall be stored in an approved secret store and referenced indirectly. | Must |
| DTS128-FR-005 | Validation shall use least-privilege checks and shall not create unnecessary privileged accounts. | Must |
| DTS128-FR-006 | Connection configuration shall be revalidated after material changes and on defined health events. | Must |
| DTS128-FR-007 | Revoked or failed configurations shall be disabled safely and audited. | Must |

## 5. Proposed design and contracts
### 5.1 Registration workflow
1. Verify administrator authorization and tenant entitlement.
2. Accept provider and endpoint details through a protected channel.
3. Normalize and validate host, port, database identifier and TLS requirements.
4. Apply network egress policy and block prohibited destinations.
5. Retrieve credentials through a one-time protected flow.
6. Test authentication, required permissions, schema compatibility and transaction behavior.
7. Store secrets in the approved secret boundary; persist only secret references and non-sensitive metadata.
8. Mark the configuration Pending, Validated, Active, Degraded or Revoked.

### 5.2 Network safety
Validation must defend against SSRF, DNS rebinding, redirect abuse, IPv4/IPv6 alternate representations, private/link-local/reserved ranges and changes between validation and connection. The exact network policy requires security review.

### 5.3 Ownership and responsibility
The tenant owns server availability, infrastructure patching and backup unless a separate service agreement states otherwise. EAOS still enforces application-level access, supported schema and secure credential handling.

## 6. Data, consistency and lifecycle considerations
Store provider, logical endpoint identity, database identifier, TLS mode, validation timestamp, compatibility state, secret reference and configuration version. Do not persist raw credentials in tenant metadata.

## 7. Security and privacy
Require TLS with certificate validation according to the approved policy. Prevent DNS rebinding and egress to internal control planes. Limit database permissions to required schemas/operations.

## 8. Failure handling and operations
Record validation result, latency, failure category and last successful connection. Provide safe remediation guidance without echoing secrets or internal network details.

## 9. Testing and verification
Test SSRF and DNS rebinding cases, IPv6 edge cases, credential rotation, revoked secrets, insufficient permissions, provider mismatch, TLS failure and network outage.

## 10. Dependencies
Upstream: DTS-125–126, DTS-228. Coordination: DTS-129, DTS-133, DTS-232, DTS-235.

## 11. Open decisions
- OD-128-01: Define allowed network destination policy and private-network exception process.
- OD-128-02: Select secret store and credential rotation workflow.
- OD-128-03: Define required DB permissions for each supported provider.
- OD-128-04: Clarify support boundary and service responsibility for tenant-managed backups.

## 12. Acceptance criteria
- The DTS-128 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.


---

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


---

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


---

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


---

## Document control

| Field | Value |
|---|---|
| Document ID | DTS-132 |
| Title | Configuration Serialization and Effective-Value Resolution |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define canonical serialization, validation, precedence and runtime resolution for platform/product/tenant configuration.

## 2. Scope and exclusions
Value serialization, type validation, defaults, inheritance/override precedence, cache invalidation and compatibility. Excludes physical schema (DTS-131) and secrets management (DTS-228).

## 3. Normative architecture constraints
- Configuration ownership and scope are explicit.
- Tenant overrides cannot change protected platform security invariants.
- Configuration must be validated against a declared schema/version.
- Sensitive values are resolved through secret references and never emitted to ordinary clients/logs.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS132-FR-001 | Every configuration key shall declare a value type and schema/version contract. | Must |
| DTS132-FR-002 | Serialization shall be deterministic and safely parseable. | Must |
| DTS132-FR-003 | Effective-value resolution shall use a documented precedence model. | Must |
| DTS132-FR-004 | Protected settings shall not be overridden by a lower-trust scope. | Must |
| DTS132-FR-005 | Invalid or incompatible values shall fail validation with a safe diagnostic. | Must |
| DTS132-FR-006 | Configuration cache entries shall be invalidated when source versions change. | Must |
| DTS132-FR-007 | Secret references shall be resolved only by authorized server-side components. | Must |
| DTS132-FR-008 | Configuration schema evolution shall support explicit version conversion or rejection. | Must |

## 5. Proposed design and contracts
### 5.1 Resolution model
Proposed candidate layers: platform defaults → product defaults → tenant configuration → explicitly authorized runtime override. The precedence order and which keys may be overridden must be approved per configuration class; it is not universally assumed by this draft.

### 5.2 Typed contract
Each key declares stable key, owner/scope, type, schema version, default policy, allowed override scopes, validation constraints, sensitivity classification and compatibility policy.

### 5.3 Serialization
Select a canonical format and rules for numbers, dates/times, decimals, null, arrays, objects, Unicode and unknown fields. Parsing must enforce size/depth limits and reject unsafe polymorphic type activation.

### 5.4 Cache behavior
Cache keys include full ownership scope and configuration version. Invalidation must be reliable across application instances; stale security-sensitive configuration must fail closed or use a bounded freshness policy approved by security.

## 6. Data, consistency and lifecycle considerations
Persist schema version and serialization format. Define migration/conversion for old values. Distinguish absent, explicit null, empty and defaulted values.

## 7. Security and privacy
Prevent configuration injection, unsafe deserialization, secret disclosure, privilege escalation through tenant override and cross-tenant cache contamination.

## 8. Failure handling and operations
Expose invalid-key counts, parse failures, stale-cache age, resolution latency and secret resolution errors. Do not include sensitive values in telemetry.

## 9. Testing and verification
Test deterministic serialization, malformed payloads, precedence, forbidden overrides, schema conversion, cache invalidation across nodes, tenant cache isolation and secret redaction.

## 10. Dependencies
Upstream: DTS-131. Coordination: DTS-116–123, DTS-228, DTS-229, DTS-236, DTS-237–239.

## 11. Open decisions
- OD-132-01: Approve precedence and override policy by configuration category.
- OD-132-02: Select canonical serialization format and compatibility rules.
- OD-132-03: Define cache invalidation transport and maximum staleness.
- OD-132-04: Define behavior for invalid values: reject update, fallback to default or disable feature.

## 12. Acceptance criteria
- The DTS-132 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.


---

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


---

# Batch C — Initial Consistency and Review Report

**Report ID:** EAOS-BATCH-C-REVIEW-001  
**Scope:** DTS-124–DTS-133  
**Status:** Owner-approved specification baseline; not technical certification  
**Date:** 22 November 2026

## 1. Outcome
Ten Batch C specification drafts and an index have been prepared. They cover data access, provider support, tenant routing/isolation, custom-server validation, migrations, provisioning/seeding, configuration persistence/resolution and backup/restore.

## 2. Cross-document consistency checks

| Check | Result |
|---|---|
| SMP and tenant data ownership boundaries retained | Pass |
| Shared, Dedicated and Client Custom Server modes represented | Pass |
| Client-supplied routing and connection details treated as untrusted | Pass |
| Shared-mode isolation covers queries, jobs, reports and exports | Pass |
| Provider support requires evidence-based compatibility testing | Pass |
| Migration lifecycle includes locking, preflight, verification and failure isolation | Pass |
| Provisioning and seed operations are designed for idempotency | Pass |
| Configuration physical schema separated from effective-value resolution | Pass |
| Secret values excluded from ordinary configuration storage | Pass |
| Backup/restore recognizes shared-mode tenant recovery complexity | Pass |
| Unresolved choices are recorded instead of silently selected | Pass |

## 3. Important unresolved decisions
1. Initial supported database engines and versions.
2. ORM/data-access technology and provider-specific capability policy.
3. Authoritative tenant routing registry, cache invalidation and pool partitioning.
4. Mandatory shared-mode isolation layers and use of provider-native controls.
5. Custom-server network egress policy, secret storage and required DB permissions.
6. Migration tooling, tenant fleet rollout controls and compatibility windows.
7. Provisioning orchestrator, seed ownership and compensation policy.
8. Exact `AppConfiguration` ownership/scope schema and audit-history storage.
9. Configuration serialization, precedence and cache staleness.
10. RPO/RTO, retention, shared-mode tenant-level restore and custom-server responsibility.

## 4. Dependencies requiring reconciliation
- Batch A: request pipeline, API contracts, jobs and idempotency.
- Batch B: tenant/product context, authorization, support access and audit.
- Batch D/E: local SQLite schema/migrations, offline storage and synchronization.
- Batch F: tenant lifecycle, subscription gates and provisioning.
- Batch G/H: plugin schema migrations and metadata lifecycle.
- Batch L: reporting read paths and tenant isolation.
- Batch O: secrets, observability, deployment, backup/DR and release governance.

## 5. Limitations
No provider, ORM, migration framework, schema, database, backup service, source code or infrastructure has been selected or created. No build, migration, restore drill, penetration test or runtime isolation test was performed.

## 6. Owner approval and remaining engineering validation
The owner approved Batch C and the recommended decisions on 22 November 2026 at 03:42:37 UTC, with SQL Server Express replacing the recommended initial SQL Server edition. EF Core is approved as the default ORM.

Remaining validation items include exact Express release selection, edition-specific capacity limits, supported topology certification, migration/backup/restore testing, capacity alerts and upgrade path. Owner approval is not runtime certification or implementation authorization.
