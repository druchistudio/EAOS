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
