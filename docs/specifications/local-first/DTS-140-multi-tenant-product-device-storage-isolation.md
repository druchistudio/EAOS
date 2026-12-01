# Document control

| Field | Value |
|---|---|
| Document ID | DTS-140 |
| Title | Multi-Tenant and Product Device Storage Isolation |
| Version | 0.1 |
| Status | Draft — technical and security review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | D — Local-first database, credentials and recovery |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** This is a detailed specification proposal under EAOS architecture v1.2 and Master Plan v1.4. It preserves approved identity, tenant/product and local-first boundaries. Proposed mechanisms and unresolved policies are not approved implementation choices. This document does not authorize repository, code, database, migration, infrastructure or deployment changes.

## 1. Purpose

Define end-to-end isolation guarantees for multiple tenant and product datasets hosted on the same desktop/mobile installation.

## 2. Scope and exclusions

Storage partitioning, context binding, cache and file isolation, concurrent window/process access, device identity association, backup/export separation and isolation verification. Excludes server-side tenant isolation (DTS-127), tenant database routing (DTS-126) and sync protocol details (Batch E).

## 3. Normative architecture constraints

- Local storage is isolated per tenant/product/device.
- Commerce and Academy transactional data do not share a database.
- SMP identity and data are isolated from tenant identity and data.
- One device may host multiple tenant/product contexts, but no implicit cross-context data access is allowed.
- Tenant/product context is resolved from trusted provisioning metadata; UI selection is not itself authorization.
- Shared frontend packages and common shell code do not weaken data or identity boundaries.

## 4. Requirements

| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS140-FR-001 | Every tenant/product context shall have a distinct local database and context identity. | Must |
| DTS140-FR-002 | No tenant/product context shall read or write another context’s local database, files, caches or queues. | Must |
| DTS140-FR-003 | All data-access services shall require an explicit validated context binding. | Must |
| DTS140-FR-004 | Cache keys, file references, search indexes and background jobs shall include tenant/product scope. | Must |
| DTS140-FR-005 | Context switching shall close prior database handles and invalidate context-bound state before activation. | Must |
| DTS140-FR-006 | Local database, encryption key and backup identity shall be bound to the same tenant/product context. | Must |
| DTS140-FR-007 | Cross-context exports/imports shall require explicit authorized transfer workflows and validation. | Must |
| DTS140-FR-008 | SMP identity, tokens and data shall never be stored or accepted as tenant local identity material. | Must |
| DTS140-FR-009 | Automated isolation tests shall cover direct data access, caches, files, windows, jobs and restore paths. | Must |
| DTS140-FR-010 | Isolation violations shall fail closed and generate security-relevant audit/diagnostic events. | Must |

## 5. Proposed design and contracts

### 5.1 Context envelope
Every request reaching local data services must carry a validated immutable context envelope containing tenant ID, product ID, local database ID, device installation ID and active session/user reference where user authorization is relevant. Services must derive the envelope from trusted context resolution, not accept arbitrary IDs from UI payloads.

### 5.2 Isolation layers
Enforce isolation at multiple layers: registry-to-file mapping; database identity marker; encryption-key reference; repository/data-access context; cache and search namespace; file/media namespace; background job envelope; window/session context; backup manifest; and synchronization queue identity. No single UI-level filter is sufficient.

### 5.3 Context switching
A switch is a controlled lifecycle transition: stop new operations, settle or safely persist in-flight work, close prior handles, invalidate caches and subscriptions, clear context-bound memory, resolve the new context, verify database/key identity, then activate. If any cleanup or validation fails, do not activate the new context.

### 5.4 Cross-context operations
Cross-tenant or cross-product data movement is not an ordinary query. If a business workflow requires import/export, it must be a separately authorized transfer with explicit source and destination, preview, mapping, audit and validation. No implicit join or shared transactional store is permitted.

## 6. Data, consistency and lifecycle considerations

All persistent and transient artifacts must be classifiable by tenant/product scope: SQLite files, WAL/SHM sidecars, journals, attachments, thumbnails, exports, print queues, temporary files, caches, logs, search indexes, sync queues and backup artifacts. Device-global settings may exist only when they contain no tenant business or identity data.

## 7. Security and privacy

- Apply deny-by-default context validation at data service boundaries.
- Prevent IDOR-style context substitution and confused-deputy behavior in background workers.
- Ensure logs/telemetry do not leak cross-tenant business content.
- Bind encryption and backup metadata to tenant/product identity.
- Validate context on deep links, notifications, file-open handlers and native capability calls.
- Ensure all windows share the intended active context and cannot retain stale handles after switching.
- Treat support diagnostics/export as privileged data access with audit and scope constraints.

## 8. Failure handling and operations

Provide context-safe diagnostics for attempted mismatch, stale handle, cache namespace collision, background job context loss and cross-context file access. Isolation incidents should stop the affected operation and quarantine suspect artifacts where appropriate. Do not automatically retry under a different context.

## 9. Testing and verification

Run adversarial tests with two tenants and two products on one device; deliberately swap IDs; reuse cache keys; invoke background jobs with stale context; switch while windows are open; use deep links and notifications; restore wrong-context backups; copy files; exercise attachments/exports/print queues; and verify SMP/tenant identity rejection.

## 10. Dependencies

Upstream: architecture v1.2, DTS-116–123, DTS-126–127, DTS-134. Coordination: DTS-135–139, DTS-141–152, DTS-196–202, DTS-227, DTS-230.

## 11. Open decisions

- OD-140-01: Define whether multiple tenant/product contexts may be active in separate processes or only sequentially within one app instance.
- OD-140-02: Define the canonical context-envelope contract shared by UI, native shell, data services and background workers.
- OD-140-03: Define tenant/product namespace rules for media, exports, logs, temporary files and search indexes.
- OD-140-04: Define approved cross-context import/export roles, audit fields and validation workflow.
- OD-140-05: Define whether any device-global preferences are permitted and enumerate their allowed data classes.

## 12. Acceptance criteria

- Every local artifact and operation is scoped to a validated tenant/product context.
- No cross-tenant, cross-product or SMP/tenant access path exists through ordinary local operations.
- Context switch invalidates all prior context-bound state.
- Isolation is tested across databases, caches, files, windows, background work and restore.
- Cross-context transfer is explicit, authorized and auditable.

## 13. Implementation boundary and approval

No implementation is authorized by this draft. Resolve open decisions, complete cross-document and security review, record owner dispositions, and obtain explicit owner approval before implementation planning can treat this specification as normative. Repository initialization and implementation remain separately gated.

## Owner approval disposition

**Status:** Owner-approved specification baseline. On 22 November 2026 at 03:57:50 UTC, the owner approved all recommended open decisions for Batch D, including the decisions applicable to this specification, without amendment. This approval does not waive the security/platform validation gates in the Batch D decision register and does not authorize implementation.
