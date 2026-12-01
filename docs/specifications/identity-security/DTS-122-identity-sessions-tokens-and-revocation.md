# Document control

| Field | Value |
|---|---|
| Document ID | DTS-122 |
| Title | Identity Sessions, Tokens and Revocation |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Define the lifecycle and security properties of authenticated sessions, access tokens, refresh mechanisms, device sessions and revocation across SMP and tenant application domains.

## 2. Scope
Session creation, renewal, expiry, logout, revocation, token audience/scope, device binding, concurrent sessions and cache invalidation. Offline local authentication and sync credentials are coordinated with DTS-136 and DTS-142.

## 3. Baseline constraints
- SMP and tenant identity/session domains remain isolated.
- Tenant desktop/mobile is single-active-user-at-a-time per active application session.
- Different users may log in sequentially on the same tenant/product installation.
- Logout clears the active user's session and transient secrets but preserves business data, other provisioned authentication records, sync queues and checkpoints.
- Synchronization is independent of the currently logged-in user and uses a separate device/tenant synchronization identity.
- SDI windows share the same authenticated user session and tenant/product context; logout or invalidation closes/invalidates affected windows.
- Offline subscription expiry is read-only; session policy must not override subscription enforcement.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS122-FR-001 | Sessions and tokens shall be scoped to one identity/security domain. | Must |
| DTS122-FR-002 | Tokens shall have explicit issuer, audience, subject, scope, expiry and integrity protection. | Must |
| DTS122-FR-003 | SMP tokens shall not be accepted by tenant APIs and tenant tokens shall not be accepted by SMP APIs. | Must |
| DTS122-FR-004 | Logout shall invalidate the active session and transient secrets without deleting tenant business data or sync state. | Must |
| DTS122-FR-005 | Session revocation shall prevent further use within an approved revocation freshness target. | Must |
| DTS122-FR-006 | Password/credential change, account disablement, role removal and security events shall trigger appropriate session/token invalidation. | Must |
| DTS122-FR-007 | Refresh credentials shall be protected, rotated or otherwise replay-resistant under the selected token design. | Must |
| DTS122-FR-008 | Desktop/mobile shall enforce one active user session per tenant/product application instance. | Must |
| DTS122-FR-009 | SDI windows shall share session state and be invalidated together on logout, context switch or expiry. | Must |
| DTS122-FR-010 | Device synchronization credentials shall be distinct from interactive user tokens. | Must |
| DTS122-FR-011 | Session/token data shall not be exposed to logs, URLs or untrusted renderer storage. | Must |
| DTS122-FR-012 | Session inspection and revocation shall be permission-controlled and audited. | Must |

## 5. Logical session model
A session record may include session ID, security domain, principal reference, tenant/product context where applicable, device/client reference, issued/last activity/expiry timestamps, authentication strength, revocation state and credential/policy version. This is a logical model, not a final schema.

## 6. Token contract
Every token must be validated for signature/integrity, issuer, audience, expiry, not-before, scope and relevant context. Tokens must not be accepted across security domains. Access-token lifetime, refresh lifetime, key rotation, token format and storage mechanisms are open decisions and must be selected through security review.

## 7. Lifecycle
- Authenticate and establish session.
- Issue scoped access credentials.
- Renew only after revalidation of session and account state.
- Rotate refresh credentials or enforce equivalent replay prevention.
- Revoke on logout, administrative action, security event or expiry.
- Propagate revocation to active windows and API access.
- Retain minimal audit evidence after session secrets are cleared.

## 8. Web versus native clients
Web clients must use a browser-appropriate secure session/token storage strategy. Desktop/mobile must protect local session material using platform-appropriate secure storage where available. Exact storage technology and threat assumptions require approval. Never store long-lived secrets in ordinary renderer local storage without an explicit security assessment.

## 9. Revocation and freshness
Define maximum propagation delay for account disablement, role change, token revocation and tenant suspension. High-risk operations may require live validation. Offline clients cannot be assumed to receive immediate server revocation; offline behavior is governed by DTS-136 and DTS-149 and must fail safely under the approved freshness policy.

## 10. Testing
Test token audience separation, expiry, renewal, refresh replay, logout, multi-window invalidation, role/account revocation, device session exclusivity, SMP/tenant cross-use, offline transitions and sync identity separation.

## 11. Dependencies
- Upstream: DTS-116–118.
- Coordination: DTS-117 context; DTS-121 support access; DTS-123 audit; DTS-136 offline authentication; DTS-142 sync credential; DTS-149 offline authorization.
- Downstream: every authenticated API and client.

## 12. Open decisions
- **OD-122-01:** Select token format and issuer/audience topology.
- **OD-122-02:** Define access/refresh lifetimes and renewal policy.
- **OD-122-03:** Define revocation freshness targets and high-risk live-check requirements.
- **OD-122-04:** Define secure token storage per web, desktop and mobile.
- **OD-122-05:** Define concurrent session policy for web and SMP.
- **OD-122-06:** Define device binding and trusted-device lifecycle.
- **OD-122-07:** Define signing key rotation and emergency key compromise response.

## 13. Acceptance criteria
Sessions are isolated by identity domain, revocable, auditable, correctly shared across SDI windows, and distinct from device synchronization identity.

## 14. Implementation boundary and approval
No token issuer, session table, storage adapter or authentication middleware is authorized. Technical/security/owner review pending.
