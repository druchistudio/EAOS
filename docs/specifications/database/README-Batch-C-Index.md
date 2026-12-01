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
