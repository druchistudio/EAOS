# Document control

| Field | Value |
|---|---|
| Document ID | DTS-121 |
| Title | Employee Support-Access Security |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Define the exceptional, tightly controlled process by which an SMP employee may be granted temporary access to a tenant environment for support, without merging SMP and tenant identities or granting standing access to tenant business data.

## 2. Scope
Support-access request, tenant consent/authorization, purpose limitation, approval, time-bound access, session isolation, audit, revocation and evidence. This does not define general SMP employee permissions or tenant RBAC.

## 3. Normative constraints
- SMP employee identity is separate from tenant identity.
- Employee support access is deny-by-default, audited and time-limited.
- SMP employee credentials are never reused as tenant credentials.
- Support access does not create a tenant user or merge identity domains.
- Access must be scoped to a tenant and permitted support purpose.
- The tenant's normal authorization and record/field restrictions remain in force unless an explicitly approved break-glass scope says otherwise.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS121-FR-001 | No SMP employee shall access tenant business data by virtue of SMP role alone. | Must |
| DTS121-FR-002 | Every support session shall have an explicit tenant, purpose, scope, requester, approver and expiry. | Must |
| DTS121-FR-003 | Support access shall require tenant-authorized consent or an explicitly approved emergency exception workflow. | Must |
| DTS121-FR-004 | Support sessions shall use a distinct, auditable support-access context, not employee credentials as tenant credentials. | Must |
| DTS121-FR-005 | Access shall be least-privilege and limited to approved capabilities, entities, records and actions. | Must |
| DTS121-FR-006 | Read-only access shall be the default; write access requires explicit elevated approval and justification. | Must |
| DTS121-FR-007 | Support access shall expire automatically and be revocable immediately. | Must |
| DTS121-FR-008 | All access, queries, exports, mutations, approvals and revocations shall be audited. | Must |
| DTS121-FR-009 | Support activity shall be attributable to the named employee and support case. | Must |
| DTS121-FR-010 | Support access shall not bypass tenant authorization, data masking or sensitive-field restrictions unless the emergency scope explicitly and narrowly authorizes an exception. | Must |
| DTS121-FR-011 | Bulk export, credential access, secret reveal and destructive operations shall be denied by default. | Must |
| DTS121-FR-012 | The system shall prevent support sessions from persisting after expiry, employee disablement or tenant revocation. | Must |

## 5. Support access lifecycle
1. Employee opens a support case and selects the tenant and support purpose.
2. System verifies employee eligibility and separation-of-duties rules.
3. Tenant-authorized approver receives a clear scope and expiry request.
4. Approval creates a short-lived support grant with immutable scope.
5. Employee enters a dedicated support session; tenant access is visibly identified as support mode.
6. All actions are attributed to the employee, support grant and case.
7. Grant expires or is revoked; active sessions and derived tokens are invalidated.
8. Audit evidence is retained according to approved policy.

## 6. Emergency/break-glass
Emergency access, if supported, must be a separate explicitly approved workflow with documented criteria, dual control where appropriate, short expiry, immediate alerting and mandatory post-event review. This specification does not assume that emergency access is already approved or define who may invoke it.

## 7. Session isolation and user experience
- Support mode must be visually unmistakable.
- Prevent accidental use of the employee's ordinary SMP session against tenant APIs.
- No shared browser storage or token audience may blur SMP and tenant contexts.
- Tenant switching requires a new support grant or explicitly approved scope.
- Support window closure, logout, expiry or revocation must terminate the support context.
- Support session must not silently become an ordinary tenant user session.

## 8. Audit requirements
Record employee identity, tenant, case, purpose, approver, requested/granted scope, timestamps, source context, session ID, actions, affected resource references, denied attempts, exports, mutations and revocation reason. Audit logs must be tamper-evident and access-controlled. Sensitive payloads should be minimized.

## 9. Testing
Test default denial, missing consent, scope escalation, expiry, immediate revocation, employee disablement, support token isolation, audit completeness, export restrictions, emergency workflow and session termination.

## 10. Dependencies
- Upstream: DTS-116–118, DTS-122–123.
- Coordination: SMP lifecycle/provisioning (DTS-153–160), secrets (DTS-228), observability (DTS-229).
- Downstream: SMP support tooling and controlled tenant support experience.

## 11. Open decisions
- **OD-121-01:** Define tenant consent model and authorized approver roles.
- **OD-121-02:** Define maximum support grant duration and renewal requirements.
- **OD-121-03:** Decide whether emergency/break-glass access is permitted and under what criteria.
- **OD-121-04:** Define default read-only scope and separately approvable write capabilities.
- **OD-121-05:** Define dual-control requirements for sensitive support operations.
- **OD-121-06:** Define audit retention, tamper-evidence and tenant visibility of support activity.
- **OD-121-07:** Define whether screen/session recording is required, optional or prohibited.

## 12. Acceptance criteria
No standing employee access; explicit tenant authorization; time-limited scoped grant; full attribution; immediate revocation; no identity-domain merging.

## 13. Implementation boundary and approval
No impersonation, support token, break-glass endpoint or support UI is authorized. Security and owner review pending.
