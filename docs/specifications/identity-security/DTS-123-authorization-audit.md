# Document control

| Field | Value |
|---|---|
| Document ID | DTS-123 |
| Title | Authorization Audit |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Define the audit contract for authentication and authorization events, permission changes, access denials, privileged operations and policy administration.

## 2. Scope
Audit event taxonomy, event content, actor/context attribution, integrity, access control, retention, search and export. Operational telemetry is coordinated with DTS-229; business audit and immutable retention requirements may also be governed by product/legal policies.

## 3. Baseline constraints
- SMP and tenant identity/security domains are isolated.
- Privileged operations and authorization changes must be traceable.
- Employee support access is deny-by-default, time-limited and audited.
- Authorization applies at product/module/page/entity/field/record/action levels.
- Reporting and AI access must preserve authorization distinctions.
- Audit records must not become a mechanism to expose protected business data.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS123-FR-001 | Authentication and authorization decisions shall produce auditable events according to risk classification. | Must |
| DTS123-FR-002 | Role, permission, policy and assignment changes shall record actor, target, before/after state or safe change summary, time and reason. | Must |
| DTS123-FR-003 | Denied privileged access attempts shall be recorded. | Must |
| DTS123-FR-004 | Support-access grants, approvals, activity and revocation shall be attributable to the employee, tenant and case. | Must |
| DTS123-FR-005 | Audit records shall be protected against unauthorized modification and deletion. | Must |
| DTS123-FR-006 | SMP audit and tenant audit storage/access shall preserve their security boundaries. | Must |
| DTS123-FR-007 | Audit event schemas shall be versioned and include stable event/action identifiers. | Must |
| DTS123-FR-008 | Audit records shall avoid passwords, tokens, secrets and unnecessary sensitive payloads. | Must |
| DTS123-FR-009 | Audit search and export shall require explicit permissions and be audited. | Must |
| DTS123-FR-010 | Retention, archival and deletion shall follow approved policy and legal requirements. | Must |
| DTS123-FR-011 | Audit events shall support correlation to request, session, support case and background job where applicable. | Must |
| DTS123-FR-012 | The platform shall distinguish security audit from diagnostic/operational logs. | Must |

## 5. Event categories
- Authentication success/failure, MFA and recovery events.
- Session creation, renewal, logout and revocation.
- Tenant/product context selection and denied context access.
- Role/permission/policy creation, modification, assignment and revocation.
- Entity/record/field/action authorization denials.
- Sensitive data access, export and bulk operations where policy requires.
- Support access request, approval, grant, session activity and revocation.
- Service identity and privileged system action.
- Authorization policy evaluation failure or unavailable dependency.

The final event catalogue and event severity mapping are open decisions.

## 6. Logical audit event
A conceptual event includes:
- Event ID and schema version.
- Occurred-at timestamp.
- Actor type and opaque actor reference.
- Security domain.
- Tenant/product context where applicable.
- Action and target resource type/reference.
- Decision/outcome and stable reason code.
- Request/trace/session/job/support-case references where applicable.
- Source/client/device context at an approved level.
- Change summary or protected before/after reference.
- Integrity metadata.

Do not embed full record contents, credentials or secrets in audit events by default.

## 7. Integrity and access
Audit records should be append-only from application perspective and protected with tamper-evident controls. The exact implementation (immutable storage, hash chaining, signed batches or equivalent) requires approval. Administrative deletion must not be available through ordinary tenant roles. SMP audit administrators must not automatically gain access to tenant audit contents unless separately authorized.

## 8. Retention and privacy
Define retention by event category, security domain and regulatory/business requirement. Support legal hold where required. Minimize personal data and payload content. Define tenant access to their own audit events separately from SMP operator access. Do not invent retention periods.

## 9. Operational behavior
Audit recording for high-risk operations must be durable enough that the operation cannot silently succeed without required audit evidence. Failure behavior (fail closed versus fail open) must be classified by event criticality. Audit pipeline availability, backlog and integrity failures must be monitored.

## 10. Testing
Test event completeness, actor attribution, domain isolation, tamper detection, unauthorized read/export, retention, secret redaction, audit failure behavior, correlation across request/job/session and support access traceability.

## 11. Dependencies
- Upstream: DTS-116–122.
- Coordination: DTS-114 integrations, DTS-115 jobs, DTS-119 entity authorization, DTS-121 support access, DTS-229 observability, DTS-227 security threat model and DTS-228 secrets.
- Downstream: security operations, compliance reporting and support investigations.

## 12. Open decisions
- **OD-123-01:** Define mandatory audit event catalogue and risk tiers.
- **OD-123-02:** Define tamper-evident storage/integrity mechanism.
- **OD-123-03:** Define retention/archival/legal-hold periods by event category.
- **OD-123-04:** Define fail-closed versus fail-open behavior for audit persistence by operation risk.
- **OD-123-05:** Define tenant-visible audit events versus SMP-only security events.
- **OD-123-06:** Define before/after state capture and sensitive-field redaction.
- **OD-123-07:** Define audit query/export permissions and approval requirements.

## 13. Acceptance criteria
Security events are attributable, protected, scoped, searchable by authorized actors and retained under explicit policy without exposing secrets or unauthorized business data.

## 14. Implementation boundary and approval
No audit schema, event pipeline, storage technology or administrative interface is authorized. Technical/security/privacy/owner review pending.
