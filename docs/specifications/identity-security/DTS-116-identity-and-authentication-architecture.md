# Document control

| Field | Value |
|---|---|
| Document ID | DTS-116 |
| Title | Identity and Authentication Architecture |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Define the identity domains and authentication architecture for SMP employees and tenant application users across web, desktop and mobile channels.

## 2. Scope
Identity ownership, account lifecycle, authentication factors, credential verification, identity-provider integration boundaries, account recovery, enrollment and authentication flows. Session/token lifecycle is detailed in DTS-122; offline password verification in DTS-136; support access in DTS-121.

## 3. Normative architecture invariants
1. SMP employee identity is isolated from every tenant identity and tenant business database.
2. SMP employee identity records reside in the dedicated `SaaSManagementDB`.
3. Tenant identities reside in the relevant application product's tenant database.
4. Each application product has its own database boundary; products do not share transactional databases.
5. SMP is server-only. Tenant desktop/mobile clients use tenant/product-specific local SQLite after successful provisioning; browser applications use server databases.
6. A device may host multiple tenants/products, but each tenant/product has isolated local storage and synchronization state.
7. Desktop/mobile is single-active-user-at-a-time per active application session. Different users may log in sequentially to the same installation.
8. Logout clears active session and transient secrets but does not delete tenant business data, other provisioned user authentication records, sync queues or checkpoints.
9. Offline authentication is local-password verification under the approved v1.1 baseline; offline credential rotation is disabled by default unless a tenant explicitly enables it under ADD-001.
10. Shared `identity-ui-kit` is a UI-only shared package. It does not merge identity stores, authentication APIs, sessions, tokens or authorization.

## 4. Identity domains

| Domain | Principal | Identity store | Permitted destination |
|---|---|---|---|
| SMP | DruChi Technology employee | `SaaSManagementDB` | SMP only |
| Tenant application | Tenant user | Relevant product/tenant database | Authorized tenant/product application |
| Device synchronization | Device/tenant sync identity | Governed by sync specifications | Synchronization protocol only; not interactive login |

An employee identity is not a tenant identity. A tenant user does not thereby gain SMP access. No automatic identity federation or cross-domain credential acceptance is implied.

## 5. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS116-FR-001 | The platform shall maintain separate SMP and tenant identity domains. | Must |
| DTS116-FR-002 | Authentication shall establish a principal only for the identity domain that verified it. | Must |
| DTS116-FR-003 | SMP credentials shall not authenticate to tenant applications, and tenant credentials shall not authenticate to SMP. | Must |
| DTS116-FR-004 | Tenant authentication shall resolve the target tenant and product before accessing tenant identity records. | Must |
| DTS116-FR-005 | Authentication shall support secure password verification and the approved MFA/OAuth/OIDC capabilities where configured. | Must |
| DTS116-FR-006 | Account status, lockout, recovery and credential-change events shall be enforced by the owning identity domain. | Must |
| DTS116-FR-007 | Authentication responses shall not disclose whether a particular account exists. | Must |
| DTS116-FR-008 | Credential material shall be stored using approved one-way password hashing and secret/key handling standards. | Must |
| DTS116-FR-009 | The shared `identity-ui-kit` shall contain presentation components only and shall call domain-specific authentication clients. | Must |
| DTS116-FR-010 | Desktop/mobile local authentication records shall remain scoped to a tenant/product local database and device security boundary. | Must |
| DTS116-FR-011 | Online authentication and local offline password verification shall have explicitly distinct trust and freshness semantics. | Must |
| DTS116-FR-012 | Identity lifecycle operations shall be audited. | Must |
| DTS116-FR-013 | Account linking across domains shall not be inferred from matching email addresses or usernames. | Must |

## 6. Authentication flows

### 6.1 SMP employee
1. Employee opens the SMP application.
2. SMP authentication endpoint verifies credentials/factors against the SMP identity domain.
3. SMP-specific session is issued.
4. SMP authorization policies determine permitted administrative operations.
5. Tenant business access is denied by default; support access requires the separate workflow in DTS-121.

### 6.2 Tenant web
1. Client identifies the requested tenant/product through an approved routing/discovery mechanism.
2. Server validates the tenant/product context.
3. Credentials are verified against that tenant/product identity domain.
4. A tenant-scoped authenticated session is established.
5. Authorization is evaluated for each protected operation.

### 6.3 Tenant desktop/mobile
1. First-time provisioning establishes the tenant/product local database and authentication material under the provisioning specifications.
2. Online authentication establishes the active user session.
3. Offline login, when permitted, verifies the local password using the local authentication record and approved offline policy.
4. Only one user is active at a time in the tenant/product application session.
5. Logout invalidates the active session and transient secrets without deleting business data or other provisioned user records.

## 7. Credential and account lifecycle
The owning identity domain governs invitation/registration, verification, activation, password change/reset, MFA enrollment/recovery, disablement, lockout, deletion/retention and audit. SMP employee onboarding is not tenant registration. Tenant registration and initial admin invitation are governed by SMP/provisioning specifications.

Password hashing algorithm/work factor, MFA methods, lockout thresholds, password policy and external identity-provider allowlist remain explicit security decisions; do not invent numeric policy values here.

## 8. Security requirements
- Use secure transport for network authentication.
- Apply rate limiting and abuse detection to authentication/recovery endpoints.
- Use generic authentication failure messages.
- Protect password reset and MFA recovery against account takeover.
- Never log passwords, recovery codes, access tokens or raw authentication payloads.
- Bind credentials and sessions to the correct identity domain, tenant and product.
- Do not trust client-side identity-domain or tenant selectors without server validation.
- Keep employee support access separate and deny-by-default.
- Ensure offline authentication does not silently bypass account disablement/revocation freshness policy; exact offline behavior is DTS-136 and DTS-149.

## 9. Testing
Test cross-domain credential rejection, tenant/product routing, account enumeration resistance, password verification, MFA and recovery flows, lockout/rate controls, local offline login, logout preservation behavior, identity UI package boundary, and audit events.

## 10. Dependencies
- Upstream: architecture v1.2, DEC-001–DEC-018, ADD-001, ADD-002.
- Coordination: DTS-117–123, DTS-134–140, DTS-141–152, DTS-153–160.
- Downstream: all authenticated APIs and clients.

## 11. Open decisions
- **OD-116-01:** Confirm supported MFA methods and whether MFA is mandatory for all SMP employee roles.
- **OD-116-02:** Define tenant password policy, lockout thresholds and account recovery controls.
- **OD-116-03:** Define supported external identity providers/protocols and tenant configuration policy.
- **OD-116-04:** Define account deletion, anonymization and retention rules.
- **OD-116-05:** Define how tenant identity discovery works without leaking tenant/account existence.
- **OD-116-06:** Finalize identity UI kit package path/exports and ensure UI-only dependency boundary.
- **OD-116-07:** Reconcile online account disablement with offline authentication freshness and local account state.

## 12. Acceptance criteria
Identity domains and storage boundaries are unambiguous; cross-domain authentication is rejected; channel flows align with local-first rules; credential lifecycle is auditable; shared UI does not merge identity; unresolved policies are tracked.

## 13. Implementation boundary and approval
No identity tables, authentication endpoints, credential algorithms, UI components or provider integrations are authorized by this draft. Technical review, security review and owner approval are pending.
