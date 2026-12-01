# Document control

| Field | Value |
|---|---|
| Document ID | DTS-137 |
| Title | Local User Profile and Logout Lifecycle |
| Version | 0.1 |
| Status | Draft — technical and security review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | D — Local-first database, credentials and recovery |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** This is a detailed specification proposal under EAOS architecture v1.2 and Master Plan v1.4. It preserves approved identity, tenant/product and local-first boundaries. Proposed mechanisms and unresolved policies are not approved implementation choices. This document does not authorize repository, code, database, migration, infrastructure or deployment changes.

## 1. Purpose

Specify the local user-profile lifecycle and logout behavior for multi-user, local-first tenant applications.

## 2. Scope and exclusions

Local profile references, active-user selection, session activation/deactivation, logout, user switching, profile retention and cleanup of transient state. Excludes identity account creation and primary authentication (DTS-116), token internals (DTS-122), offline password verification (DTS-136) and sync identity lifecycle (DTS-141–142).

## 3. Normative architecture constraints

- Desktop/mobile tenant application is single-active-user-at-a-time per active application session. Different users may log in sequentially to the same installation.
- Local business data belongs to the tenant/product/device context, not to an individual interactive user.
- Logout clears active session and transient secrets but does not delete tenant business data, other provisioned user authentication records, sync queues or checkpoints.
- Synchronization identity is separate from the interactive user and may continue according to its own policy.
- SMP employee profiles are not stored in tenant local profiles.

## 4. Requirements

| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS137-FR-001 | The application shall maintain at most one active interactive user per tenant/product application session. | Must |
| DTS137-FR-002 | Local user profiles shall reference the owning tenant/product identity domain and shall not create a new business-data boundary. | Must |
| DTS137-FR-003 | Logout shall invalidate the active local session and clear transient authentication material. | Must |
| DTS137-FR-004 | Logout shall preserve tenant business data, other provisioned user records, synchronization queues and checkpoints. | Must |
| DTS137-FR-005 | User switching shall complete logout cleanup before activating another user. | Must |
| DTS137-FR-006 | All open windows and in-memory services shall observe logout and active-user changes. | Must |
| DTS137-FR-007 | User-specific preferences and cached authorization data shall be scoped and invalidated appropriately. | Must |
| DTS137-FR-008 | Profile removal shall be distinct from logout and require an explicit authorized lifecycle operation. | Must |
| DTS137-FR-009 | The UI shall not expose another user’s cached data after logout or user switch. | Must |
| DTS137-FR-010 | Local profile lifecycle events shall be auditable without retaining authentication secrets. | Must |

## 5. Proposed design and contracts

### 5.1 Profile model
A local profile is a tenant identity reference and client-side state container, not an independent identity authority. It may include user reference, display attributes permitted by policy, verifier reference, last-login metadata, local preferences and profile status. Do not store a separate authoritative copy of role/permission policy; cached authorization is subject to DTS-149 freshness.

### 5.2 Logout sequence
1. Stop accepting new user-initiated work for the active session.
2. Resolve or safely preserve in-flight transactions according to transaction boundaries; never discard a committed business transaction.
3. Invalidate the active session and user-bound credentials/tokens.
4. Close or invalidate user-scoped views, windows, caches, subscriptions and background UI tasks.
5. Clear transient secrets and user-sensitive in-memory state.
6. Preserve business data, other local profiles, durable sync queues and sync checkpoints.
7. Return to the tenant/product login or context-selection boundary.

### 5.3 User switching
User switching is a logout followed by a new authentication flow. A new user must not inherit the previous user’s open forms, unsaved drafts, filters, clipboard-like application state, cached records or authorization decisions. Draft preservation, if required, must be explicitly user-owned and access-controlled.

### 5.4 Profile removal
Removing a profile is not the same as deleting the tenant/product database. The platform must define whether only the user’s local verifier/preferences are removed or whether the user is deprovisioned from the device. Server account deletion remains governed by the identity domain. Removal must not erase business data or other users’ profiles.

## 6. Data, consistency and lifecycle considerations

Keep profile metadata separate from tenant business entities. Record minimal lifecycle metadata and avoid duplicating authoritative identity attributes. Session data, transient secrets and local preferences have distinct retention rules. User-specific caches must be tagged with user and context identity so they can be invalidated deterministically.

## 7. Security and privacy

- Enforce session exclusivity across all application windows.
- Clear sensitive rendered data and caches on logout, not merely navigate to a login screen.
- Ensure deep links, notifications and background tasks cannot reopen protected screens under a stale session.
- Keep device sync credentials separate and do not revoke them merely because an interactive user logs out unless a distinct policy requires it.
- Prevent profile switching from changing tenant/product context implicitly.
- Audit login, logout, profile activation/removal and abnormal termination events.

## 8. Failure handling and operations

Handle forced termination, crash recovery and device lock as lifecycle events. On restart, do not restore an authenticated user session unless a separately approved secure-session policy permits it. Recover durable transactions and sync queues without restoring user-visible sensitive screens by default.

## 9. Testing and verification

Test logout with multiple windows, in-flight transaction, open form, cached list/detail, background task, pending sync queue, crash/restart, user switch, profile removal, expired session, device lock and context switch. Verify no previous-user data is visible or actionable.

## 10. Dependencies

Upstream: DTS-116, DTS-117, DTS-122. Coordination: DTS-134, DTS-136, DTS-141–142, DTS-149, DTS-197–198.

## 11. Open decisions

- OD-137-01: Define whether user-specific drafts may persist across logout and under what ownership/access controls.
- OD-137-02: Define startup behavior after process termination: always require login or permit a bounded secure-session restore.
- OD-137-03: Define profile removal semantics and user-visible device deprovisioning flow.
- OD-137-04: Define retention for local preferences, audit metadata and user-specific cached data.

## 12. Acceptance criteria

- Single-active-user behavior is enforced across windows.
- Logout clears session/transient secrets and user-visible caches.
- Business data, other users and sync state are preserved.
- User switching cannot leak data or authorization state.
- Profile removal is explicit and distinct from logout/database deletion.

## 13. Implementation boundary and approval

No implementation is authorized by this draft. Resolve open decisions, complete cross-document and security review, record owner dispositions, and obtain explicit owner approval before implementation planning can treat this specification as normative. Repository initialization and implementation remain separately gated.

## Owner approval disposition

**Status:** Owner-approved specification baseline. On 22 November 2026 at 03:57:50 UTC, the owner approved all recommended open decisions for Batch D, including the decisions applicable to this specification, without amendment. This approval does not waive the security/platform validation gates in the Batch D decision register and does not authorize implementation.
