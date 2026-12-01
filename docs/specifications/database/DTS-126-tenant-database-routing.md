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
