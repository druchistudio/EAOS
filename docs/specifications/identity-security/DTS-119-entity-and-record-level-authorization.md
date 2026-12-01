# Document control

| Field | Value |
|---|---|
| Document ID | DTS-119 |
| Title | Entity and Record-Level Authorization |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Specify authorization at entity, field, record and action levels, including how data access and mutation enforce permissions independently of presentation-layer visibility.

## 2. Scope
Entity operations, field read/write rules, record scope filters, ownership/organization constraints, relationship traversal, bulk operations and authorization-aware data projection. Reporting-specific enforcement is coordinated with DTS-203–211.

## 3. Baseline constraints
The architecture requires authorization at application/product, plugin/module, page, entity, field, record and action levels. A user may see a summary but not underlying transaction details. The same restrictions apply to reports and AI. Entity Projections (DTS-237–239) must inherit parent entity permissions and cannot elevate access.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS119-FR-001 | Every entity operation shall declare the entity and action being requested. | Must |
| DTS119-FR-002 | Entity-level permission shall be checked before protected entity operations. | Must |
| DTS119-FR-003 | Record-level policies shall restrict which records a principal may read, create, update, delete, approve or otherwise act upon. | Must |
| DTS119-FR-004 | Field-level policy shall control visibility and mutability independently. | Must |
| DTS119-FR-005 | Unauthorized fields shall not be returned merely because the client requested them. | Must |
| DTS119-FR-006 | Unauthorized input fields shall be rejected or safely excluded according to an explicit contract; silent privilege escalation is prohibited. | Must |
| DTS119-FR-007 | Relationship traversal and child collections shall enforce authorization on related entities and records. | Must |
| DTS119-FR-008 | Bulk operations shall evaluate authorization for every affected record or a proven equivalent scoped policy. | Must |
| DTS119-FR-009 | Authorization filters shall be applied before pagination/aggregation where required to prevent count and existence leakage. | Must |
| DTS119-FR-010 | Authorization shall be enforced in application/domain/data-access boundaries, not only in UI or API controllers. | Must |
| DTS119-FR-011 | Projection views shall not create independent permissions or bypass parent-entity authorization. | Must |
| DTS119-FR-012 | Authorization decisions and privileged overrides shall be auditable. | Must |

## 5. Authorization dimensions
- **Entity:** access to a type of business object.
- **Action:** read, create, update, delete, approve, post, export or domain-specific command.
- **Field:** view, edit, mask, omit or accept value.
- **Record:** access based on tenant, organization, branch, ownership, assignment, status or other approved attributes.
- **Relationship:** access to child/parent/related records under their own policies.

This taxonomy is conceptual. Exact operation vocabulary must be standardized by entity metadata and domain contracts.

## 6. Evaluation sequence
1. Resolve principal and tenant/product context.
2. Evaluate product/module capability.
3. Evaluate entity/action permission.
4. Apply record-scope predicate before retrieval or mutation.
5. Evaluate field-level read/write permissions.
6. Evaluate relationship and child-record policies.
7. Execute domain operation with authorized data only.
8. Audit sensitive decisions and changes.

For updates, authorization must be evaluated against both the existing record and the proposed state where policy depends on state/ownership/organization. A client must not move a record into a scope it cannot administer.

## 7. Data access and query constraints
- Authorization filters must be composed with query predicates safely.
- Do not fetch all tenant records and filter only in the UI.
- Counts, aggregates, exports, lookups and autocomplete must honor the same scope.
- Avoid side channels through error differences, timing or pagination totals.
- Dynamic query/report systems must use the authorization-aware semantic/data-access contract.
- Cache keys must include the relevant security context and policy version.

## 8. Field behavior
Define field actions separately: read, write, filter, sort, group, aggregate, export and search. Permission to display a field does not automatically authorize filtering or aggregation on it. Masking rules must be deterministic and must not leak the original value through derived outputs.

## 9. Create/update semantics
Creation must validate that supplied parent/child relationships are within authorized scope. Update must prevent over-posting and mass assignment. Delete/soft-delete and state-transition operations require explicit action permissions. Domain validation remains authoritative and is not replaced by authorization checks.

## 10. Testing
Test record-scope isolation, field over-posting, child relationship access, bulk partial authorization, unauthorized counts, sorting/filtering leakage, projection inheritance, report/AI consistency and concurrent policy revocation.

## 11. Dependencies
- Upstream: DTS-116–118.
- Coordination: DTS-120 menu visibility; DTS-123 audit; DTS-124–133 data access; DTS-170–176 metadata; DTS-203–211 reporting; DTS-237–239 projections.
- Downstream: entity APIs, forms, lists, reports, exports, AI tools.

## 12. Open decisions
- **OD-119-01:** Define standard entity action vocabulary and metadata representation.
- **OD-119-02:** Define record-scope policy language and supported attributes.
- **OD-119-03:** Define unauthorized input-field behavior (reject versus ignore) by operation class.
- **OD-119-04:** Define whether field permission includes filter/sort/group/export as independent capabilities.
- **OD-119-05:** Define authorization behavior for aggregates, counts, search and lookup endpoints.
- **OD-119-06:** Define policy behavior for record ownership/organization changes.
- **OD-119-07:** Define safe partial success semantics for bulk operations.

## 13. Acceptance criteria
Authorization is enforced across entity, field, record, action and relationship paths; no UI-only enforcement; no count/aggregate leakage; projection and reporting paths preserve parent policies.

## 14. Implementation boundary and approval
No entity policy schema, query filter, interceptor or authorization code is authorized. Technical/security/owner review pending.
