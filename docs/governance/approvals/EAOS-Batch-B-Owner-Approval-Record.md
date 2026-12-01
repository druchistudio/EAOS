# EAOS Batch B — Owner Approval Record

| Field | Value |
|---|---|
| Record ID | EAOS-BATCH-B-OWNER-APPROVAL-001 |
| Batch | B — Identity, authentication and authorization |
| Specifications | DTS-116 through DTS-123 |
| Approved by | EAOS owner |
| Approval timestamp | 22 November 2026, 03:19:47 UTC |
| Approved scope | Batch B specification set, subject to the qualifications below |
| Specification baseline | Draft v0.1 accepted as the owner-approved planning baseline |
| Implementation authorization | **Not granted** |

## 1. Owner decision

The EAOS owner explicitly approved Batch B and directed the work to proceed to the next specification batch.

This approval applies to the Batch B document set:
- DTS-116 — Identity and authentication architecture
- DTS-117 — Tenant and product context resolution
- DTS-118 — RBAC and permission evaluation
- DTS-119 — Entity and record-level authorization
- DTS-120 — Global Access and menu visibility
- DTS-121 — Employee support-access security
- DTS-122 — Identity sessions, tokens and revocation
- DTS-123 — Authorization audit

## 2. Qualification and interpretation

Owner approval establishes the Batch B specifications as the approved planning baseline. It does **not** convert unresolved technical, security, privacy or operational questions into approved implementation decisions.

The open decisions recorded in the individual DTS documents and `BATCH-B-REVIEW-REPORT.md` remain open. They must be resolved through explicit decision records or formally deferred with an owner-approved disposition before implementation of affected capabilities.

The Batch B review report is an initial document-level consistency review, not a security certification, penetration test, architecture conformance test or runtime verification.

## 3. Conditions retained

1. SMP employee identity remains isolated from tenant identity and tenant business data.
2. SMP identity records remain owned by `SaaSManagementDB`.
3. Tenant identities remain owned by the relevant product/tenant database.
4. Tenant/product context is server-trusted and validated before protected access.
5. Authorization remains deny-by-default and is evaluated server-side.
6. Menu visibility is not an authorization control.
7. Employee support access remains deny-by-default, scoped, time-limited and audited.
8. Interactive user sessions remain distinct from device/tenant synchronization identity.
9. The shared `identity-ui-kit` remains presentation-only; identity stores, APIs, sessions, tokens and authorization domains remain separate.
10. Existing approved architecture decisions and the v1.2 Master Plan remain authoritative.

## 4. Outstanding decision groups

The following topics remain tracked in Batch B:
- Authentication factors, MFA, password/lockout and account recovery policy.
- Tenant/product discovery and context invalidation.
- Permission key grammar, role inheritance and grant/deny precedence.
- Record-policy expression and field/query/export authorization.
- Exact behavior and scope of Global Access.
- Support-access consent, approval, expiry and emergency-access controls.
- Token format, storage, lifetimes, revocation freshness and key rotation.
- Authorization audit event catalogue, integrity, retention and failure behavior.

These items must be carried into the decision register and reconciled with dependent specifications, especially Batches C, D, E, F and O.

## 5. Next step authorized

Proceed with preparation of **Batch C — Database, ORM and Migration Architecture (DTS-124–DTS-133)** as specification drafts, using the approved architecture v1.2, the Master Plan v1.2 and the approved Batch A and Batch B planning baselines.

Batch C drafting is documentation work only. Its drafts must identify open decisions and must not silently select unresolved database providers, ORM behavior, migration tooling, topology, security controls or operational policies.

## 6. Explicitly not authorized

This approval does not authorize:
- Repository initialization or restructuring.
- Source-code implementation or scaffolding.
- Dependency installation or toolchain setup.
- Database creation, schema deployment or migration execution.
- Cloud resources, hosting, CI/CD or infrastructure provisioning.
- Cursor implementation tasks or code-generation execution.

A separate explicit owner authorization is required before any of these activities.

## 7. Approval status

**Batch B: OWNER-APPROVED — planning/specification baseline, with open decisions retained.**

**Batch C: drafting authorized.**

**Repository and implementation: NOT AUTHORIZED.**


## Consolidated decision approval update — 22 November 2026, 03:42:37 UTC

The owner additionally approved all recommended open decisions for Batch B in the consolidated A/B/C decision register, with the sole global exception that the initial supported database edition is SQL Server Express. See `EAOS-Batch-A-B-C-Owner-Approval-Record.md`. The implementation authorization boundary remains unchanged.
