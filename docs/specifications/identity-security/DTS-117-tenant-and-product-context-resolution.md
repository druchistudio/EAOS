# Document control

| Field | Value |
|---|---|
| Document ID | DTS-117 |
| Title | Tenant and Product Context Resolution |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Specify how each request or application operation resolves and validates its tenant, product, organization and active execution context without permitting client-controlled context escalation.

## 2. Scope
Tenant/product discovery, context selection, trusted context binding, validation, context switching and context propagation. Database routing is coordinated with DTS-126; identity authentication with DTS-116; authorization with DTS-118–123.

## 3. Baseline invariants
- Tenant identity is stored in the relevant application product's tenant database.
- Each application product has a separate database boundary.
- Shared, Dedicated and Client Custom Server database modes remain supported as approved.
- A device may host multiple tenants and products; every tenant/product pair has an isolated local database and sync state.
- Desktop/mobile uses one active tenant/product application context at a time unless an explicit approved multi-context window rule applies; v1.2 SDI windows share the same authenticated user, tenant and product context.
- SMP context is distinct and must never be resolved as a tenant context.
- Client-provided tenant/product IDs are selectors or references only, never proof of access.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS117-FR-001 | Every protected operation shall execute within one explicit security domain and validated context. | Must |
| DTS117-FR-002 | Tenant and product context shall be resolved using trusted server-side mappings and authenticated identity. | Must |
| DTS117-FR-003 | A caller shall be verified as a member/authorized principal of the requested tenant and product before context activation. | Must |
| DTS117-FR-004 | Context shall be immutable during a single request/operation execution. | Must |
| DTS117-FR-005 | Ambiguous, missing, stale, suspended or inconsistent context shall fail closed. | Must |
| DTS117-FR-006 | SMP requests shall resolve only SMP employee context and shall not be routed into tenant identity/data services. | Must |
| DTS117-FR-007 | Context switching shall invalidate or revalidate all dependent session, window, cache and authorization state. | Must |
| DTS117-FR-008 | Database routing shall consume validated context, not raw request values. | Must |
| DTS117-FR-009 | Background jobs shall carry explicit validated context and shall not inherit ambient HTTP context. | Must |
| DTS117-FR-010 | Logs and telemetry shall identify context using safe opaque references and avoid unnecessary personal/business data. | Must |
| DTS117-FR-011 | Context resolution shall distinguish tenant, product, organization and branch scope. | Must |
| DTS117-FR-012 | The system shall prevent cross-product context substitution even where a person has access to multiple products. | Must |

## 5. Logical context model
A validated context may include:
- Security domain (`SMP` or `TenantApplication`)
- Tenant ID (tenant domain only)
- Product ID
- Authenticated principal reference
- Organization/branch scope where applicable
- Device/application installation reference for supported clients
- Session reference and context version
- Resolved database routing reference (not a client-editable connection string)
- Context validation timestamp and policy/version reference

This is a logical execution contract, not a proposed persistence table.

## 6. Resolution workflow
1. Identify host/security boundary from trusted host configuration and route.
2. Authenticate in that boundary.
3. Resolve requested tenant/product selector to a registered tenant/product assignment.
4. Verify principal membership, tenant lifecycle and product entitlement.
5. Resolve organization/branch scope and applicable restrictions.
6. Resolve the correct server or local data context through the data-routing contract.
7. Bind the immutable context to the request/operation scope.
8. Evaluate operation authorization.
9. Record context changes and sensitive access decisions where required.

No context should be inferred solely from a URL slug, header, query parameter, local storage value or renderer-supplied payload.

## 7. Switching and multi-window behavior
- Tenant/product switch is an explicit state transition.
- Reauthenticate or revalidate the destination context according to session policy.
- Clear context-bound caches and invalidate stale authorization decisions.
- Close or invalidate SDI windows tied to the previous context as required by v1.2.
- Never reuse one tenant/product local database handle for another tenant/product.
- Switching does not merge data, identity records or synchronization state.

## 8. Failure behavior
Reject invalid or inaccessible contexts with the standard API error model. Do not reveal whether an unrelated tenant, product or user exists. Log the reason category and trace ID in protected telemetry without exposing sensitive identifiers to the caller.

## 9. Testing
Test tenant spoofing, product substitution, suspended tenant, missing membership, stale session, organization/branch scope, SMP/tenant cross-routing, background job context, SDI context invalidation, and per-tenant/product local storage isolation.

## 10. Dependencies
- Upstream: DTS-110–116.
- Hard coordination: DTS-118–123 authorization; DTS-126 tenant DB routing; DTS-141 device sync identity; DTS-153–154 tenant lifecycle/provisioning.
- Downstream: all tenant-scoped data access, jobs, reporting and UI operations.

## 11. Open decisions
- **OD-117-01:** Define trusted tenant/product discovery and routing inputs for browser and native clients.
- **OD-117-02:** Define context versioning and invalidation propagation.
- **OD-117-03:** Define organization/branch context selection rules and whether multiple scopes may be active.
- **OD-117-04:** Define session behavior when tenant entitlement changes while a session is active.
- **OD-117-05:** Define exact policy for simultaneous SDI windows and context switch behavior.
- **OD-117-06:** Define safe external error distinctions for unknown versus unauthorized tenant/product selectors.

## 12. Acceptance criteria
Context is trusted, validated, immutable per operation, isolated by security domain and tenant/product, and consistently consumed by data routing and authorization.

## 13. Implementation boundary and approval
No tenant resolver, context middleware, routing table or database connection logic is authorized by this draft. Technical/security/owner review pending.
