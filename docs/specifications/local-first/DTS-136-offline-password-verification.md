# Document control

| Field | Value |
|---|---|
| Document ID | DTS-136 |
| Title | Offline Password Verification |
| Version | 0.1 |
| Status | Draft — technical and security review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | D — Local-first database, credentials and recovery |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** This is a detailed specification proposal under EAOS architecture v1.2 and Master Plan v1.4. It preserves approved identity, tenant/product and local-first boundaries. Proposed mechanisms and unresolved policies are not approved implementation choices. This document does not authorize repository, code, database, migration, infrastructure or deployment changes.

## 1. Purpose

Define how an already provisioned tenant user may authenticate locally while offline, with explicit limits on freshness, revocation and credential changes.

## 2. Scope and exclusions

Local verifier representation, online-to-offline enrollment/update, offline verification, attempt throttling, account state freshness, password change/reset interaction, credential versioning and offline lockout/recovery. Excludes server-side primary authentication (DTS-116), general session/token design (DTS-122), and device synchronization credentials (DTS-142).

## 3. Normative architecture constraints

- Offline authentication is for tenant desktop/mobile only; SMP remains server-only.
- Offline authentication verifies the tenant user’s local password record within the selected tenant/product database.
- Online authentication and offline verification have distinct trust and freshness semantics.
- ADD-001: offline credential rotation is disabled by default; a tenant may explicitly enable it. Detailed policy is not yet approved.
- Offline authentication cannot guarantee immediate awareness of server-side disablement, password reset, role change or revocation. This limitation must be disclosed and governed by an explicit freshness policy.
- Passwords are never stored in plaintext or reversibly encrypted for verification.

## 4. Requirements

| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS136-FR-001 | Offline login shall be available only for a previously provisioned tenant user and tenant/product context. | Must |
| DTS136-FR-002 | The client shall verify passwords using an approved one-way password-verification scheme and stored verifier parameters. | Must |
| DTS136-FR-003 | Plaintext passwords shall never be persisted, logged, synchronized or included in diagnostics. | Must |
| DTS136-FR-004 | Offline eligibility shall depend on the last trusted online authentication/enrollment state and an approved freshness policy. | Must |
| DTS136-FR-005 | Local verification shall enforce bounded attempts and a documented throttling/lockout policy. | Must |
| DTS136-FR-006 | Local verifier records shall be scoped to the correct tenant, product, user and local database. | Must |
| DTS136-FR-007 | Server-side password reset, account disablement or credential-version change shall be reconciled at the next trusted online contact. | Must |
| DTS136-FR-008 | Offline credential rotation shall remain disabled unless explicitly enabled by the tenant under ADD-001. | Must |
| DTS136-FR-009 | When rotation is enabled, policy shall define trigger, frequency, versioning, grace, offline behavior, recovery and audit before activation. | Must |
| DTS136-FR-010 | A credential update shall not silently invalidate the only usable offline verifier while the device is offline. | Must |
| DTS136-FR-011 | Successful offline authentication shall create only a locally constrained session and shall not imply fresh server authorization. | Must |
| DTS136-FR-012 | The client shall communicate the last successful online validation time and offline limitations where relevant. | Must |

## 5. Proposed design and contracts

### 5.1 Enrollment/update
A local verifier is created or refreshed only after a trusted online authentication or an explicitly authorized credential update. The server remains authoritative for the credential state. The client records a credential version or opaque change marker, the last trusted validation time, the policy version and the local account status snapshot. Do not copy server password hashes unless a reviewed design explicitly requires and secures that representation; local verification material should be purpose-specific.

### 5.2 Verification flow
1. User chooses an already provisioned tenant/product context.
2. Client checks local database identity and account offline-eligibility state.
3. Client checks freshness window, local disable/lock state and attempt limits.
4. Password is verified against the local one-way verifier using approved parameters.
5. On success, issue a local-only session with offline state and last-online-validation metadata.
6. Restrict operations according to offline authorization policy; do not treat local login as proof of current server permissions.
7. On next online contact, reconcile credential/account versions and apply server-authoritative changes.

### 5.3 Freshness and revocation
The system must distinguish (a) password correctness against the last known verifier, (b) account status at last online validation, (c) current server account status, and (d) permission/subscription freshness. An offline client can know only the local snapshot. DTS-149 defines authorization freshness and revocation behavior; this document must not invent its time limits.

### 5.4 Credential change while offline
With rotation disabled, a user changing a password on another device or through a web channel may retain an older local verifier until online reconciliation. The application must make the stale state explicit and apply the approved offline eligibility policy. With rotation enabled, the tenant policy must specify safe overlap and recovery; no client may invent a rotation schedule.

### 5.5 Multiple users
Local verifiers may exist for multiple provisioned users in a tenant/product database, but only one user may be active in the application session at a time. Logout clears the active session and transient secrets, not the other provisioned users’ verifier records.

## 6. Data, consistency and lifecycle considerations

Logical local authentication record: tenant/product context, user reference, verifier algorithm and parameters, verifier value, credential version marker, last trusted online validation time, local lock state, offline eligibility state and policy version. No raw password, reset token, access token or recovery code is persisted. Exact schema and retention are deferred to implementation planning.

## 7. Security and privacy

- Use an approved password hashing/verifier construction with per-record salt and appropriate work factor; exact algorithm and parameters require security approval.
- Protect verifier records with the encrypted database and consider defense-in-depth against offline database theft.
- Use monotonic or trusted time considerations where possible; do not claim device clock alone proves freshness.
- Apply anti-automation throttling that survives ordinary app restarts and cannot be trivially reset by deleting a preference file.
- Prevent user enumeration through login error differences.
- Do not let offline login bypass subscription, authorization, support-access or product-isolation boundaries.
- Ensure credential synchronization never transfers plaintext passwords.

## 8. Failure handling and operations

Record authentication outcome category, attempt counters, policy version and freshness state without logging password input or verifier data. Provide clear recovery when the local account is stale, locked, disabled or requires online validation. Never silently create a new local user profile after verifier failure.

## 9. Testing and verification

Test offline success/failure, wrong tenant/product, unknown user, stale verifier, server-side reset/disablement, clock rollback/forward, attempt throttling across restarts, local database copy, multiple users, logout preservation, rotation disabled, rotation enabled policy simulation, interrupted verifier update and online reconciliation.

## 10. Dependencies

Upstream: DTS-116, DTS-117, DTS-122, ADD-001. Coordination: DTS-134, DTS-135, DTS-137, DTS-142, DTS-149, DTS-150.

## 11. Open decisions

- OD-136-01: Select the local password-verifier algorithm and parameters, subject to security review.
- OD-136-02: Define offline eligibility duration and behavior when freshness expires (block login, restricted mode or other approved behavior).
- OD-136-03: Define offline attempt thresholds, backoff, lockout and administrative recovery.
- OD-136-04: Define exactly which server credential/account events invalidate or suspend local offline login and how quickly online reconciliation applies them.
- OD-136-05: Define whether local verifier records are per device installation or portable through approved backup/restore.
- OD-136-06: Define the complete ADD-001 rotation policy before any tenant can enable it.
- OD-136-07: Define user messaging and supported recovery when an offline user cannot meet freshness requirements.

## 12. Acceptance criteria

- Only provisioned tenant users can authenticate offline in the correct context.
- Passwords are never stored or logged in plaintext.
- Offline sessions are clearly distinct from online sessions and current server authorization.
- Freshness, throttling and reconciliation behavior are explicit.
- ADD-001 default-disabled behavior is preserved.
- Credential changes cannot silently strand offline users or bypass server authority.

## 13. Implementation boundary and approval

No implementation is authorized by this draft. Resolve open decisions, complete cross-document and security review, record owner dispositions, and obtain explicit owner approval before implementation planning can treat this specification as normative. Repository initialization and implementation remain separately gated.

## Owner approval disposition

**Status:** Owner-approved specification baseline. On 22 November 2026 at 03:57:50 UTC, the owner approved all recommended open decisions for Batch D, including the decisions applicable to this specification, without amendment. This approval does not waive the security/platform validation gates in the Batch D decision register and does not authorize implementation.
