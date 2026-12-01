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
