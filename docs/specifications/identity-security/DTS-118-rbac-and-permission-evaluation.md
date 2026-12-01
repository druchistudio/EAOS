# Document control

| Field | Value |
|---|---|
| Document ID | DTS-118 |
| Title | RBAC and Permission Evaluation |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Define the role-based access control model and deterministic permission-evaluation contract for SMP and tenant application security domains.

## 2. Scope
Roles, permissions, assignments, inheritance, evaluation outcomes, policy composition, deny behavior and administrative governance. Entity/record/field details are expanded in DTS-119; navigation visibility in DTS-120; employee support access in DTS-121.

## 3. Baseline constraints
- SMP employee permissions and tenant RBAC are separate.
- Authorization hierarchy supports application/product, tenant, organization, branch, department, plugin/module, page, entity, field, record and action levels.
- UI visibility is not a security boundary.
- Reporting and AI must preserve the same authorization distinctions as interactive application access.
- Tenant/product context is resolved before authorization evaluation.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS118-FR-001 | Authorization shall be deny-by-default. | Must |
| DTS118-FR-002 | Permissions shall be evaluated server-side for every protected operation. | Must |
| DTS118-FR-003 | SMP and tenant role/permission namespaces shall remain isolated. | Must |
| DTS118-FR-004 | A role shall group permissions; assigning a role shall not grant permissions outside its defined scope. | Must |
| DTS118-FR-005 | Role assignments shall be scoped to the relevant security domain and, where applicable, tenant/product/organization/branch. | Must |
| DTS118-FR-006 | Permission evaluation shall consider principal status, context, role assignments, explicit policies and resource scope. | Must |
| DTS118-FR-007 | Conflicting grants and denials shall follow one documented deterministic precedence rule. | Must |
| DTS118-FR-008 | Privileged role assignment and permission changes shall be audited. | Must |
| DTS118-FR-009 | Role changes and revocation shall invalidate or refresh relevant authorization caches within an approved freshness window. | Must |
| DTS118-FR-010 | System and service identities shall use explicit least-privilege capabilities rather than broad human roles. | Must |
| DTS118-FR-011 | Permission checks shall be composable and testable independently of UI navigation. | Must |
| DTS118-FR-012 | Tenant-defined roles shall not grant SMP employee permissions. | Must |

## 5. Permission model
A permission should be represented as a stable capability/action against a resource type and scope. Logical dimensions include:
- Security domain
- Subject/principal
- Role or direct policy assignment
- Product/plugin/module
- Resource type
- Action
- Tenant/organization/branch scope
- Optional conditions (record attributes, ownership, state or time constraints)

Exact permission key grammar and storage schema are open decisions. Avoid embedding display labels as permission identifiers.

## 6. Evaluation contract
Inputs:
1. Authenticated principal.
2. Validated execution context (DTS-117).
3. Requested action and resource descriptor.
4. Applicable role assignments and policies.
5. Resource attributes needed for conditional evaluation.

Output:
- `Permit` or `Deny`
- Stable reason category suitable for audit/diagnostics
- Policy/permission version reference
- Obligations such as field masking or audit requirement, if approved

A missing policy, unknown action, stale/invalid context or evaluation error must fail closed. A policy engine outage must not silently grant access.

## 7. Role governance
- Define platform-managed and tenant-managed role categories.
- Restrict who can create, modify, assign and delete roles.
- Protect built-in roles from destructive tenant edits; allow controlled customization only if approved.
- Prevent privilege escalation through role nesting or self-assignment.
- Require separation of duties for high-risk SMP operations.
- Audit before/after role and assignment state.

## 8. Caching and revocation
Permission caches must be scoped by security domain, tenant, principal, context and policy version. Cache invalidation/freshness must be defined with session/token revocation. Sensitive operations may require a live policy check. Offline permission snapshots and freshness are specified in DTS-149.

## 9. Testing
Test deny-by-default, cross-domain role isolation, scope boundaries, conflicting grant/deny, role nesting cycles, self-escalation, revocation, cache invalidation, service identities and failure-closed behavior.

## 10. Dependencies
- Upstream: DTS-116 and DTS-117.
- Coordination: DTS-119–123, DTS-149, DTS-207, DTS-216.
- Downstream: all APIs, entity operations, reports, AI tools and UI capability decisions.

## 11. Open decisions
- **OD-118-01:** Define permission identifier grammar and resource/action taxonomy.
- **OD-118-02:** Define role hierarchy/nesting policy and whether role inheritance is supported.
- **OD-118-03:** Define grant/deny precedence and conditional policy composition.
- **OD-118-04:** Define platform-managed versus tenant-managed role customization.
- **OD-118-05:** Define authorization cache freshness and revocation SLA.
- **OD-118-06:** Select policy evaluation implementation approach; no product/library choice is assumed.
- **OD-118-07:** Define service identity and capability issuance governance.

## 12. Acceptance criteria
The model is deny-by-default, scoped, deterministic, auditable, revocable and consistent across interactive, reporting and AI execution.

## 13. Implementation boundary and approval
No role tables, permission engine, policy library or admin screens are authorized. Technical/security/owner review pending.
