# DruChi Elements — Stage 2.17 Implementation Design and Readiness Plan

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-17  
**Version:** 1.0  
**Status:** Implementation blueprint; WP-1 catalogue contracts and validators implemented in part; remaining work tracked in Stage 2.18  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified baseline:** `b583a5561fd2eb57c60209cbf8e1e922670c9558`  
**Governing architecture:** Stage 2.13, Stage 2.15, Stage 2.16 and Owner Decision Records 003/004  
**Scope:** Documentation only; no source, tests, schema, dependency or runtime changes

---

## 1. Purpose

Stage 2.17 converts the Owner-approved Stage 2.13–2.16 architecture into an implementation-ready sequence, physical persistence proposal, service contracts, transaction boundaries, security model, operational policies and acceptance gates.

It is specifically designed to implement:

- Platform-owned canonical Element and Block assets using the existing Admin Experience catalogue in SaaSManagementDB.
- Tenant-owned website composition and immutable ContentRevision snapshots.
- Multi-level nested Blocks with exact immutable dependency pins, cycle prevention and bounded expansion.
- A normalized server-generated render manifest embedded in each immutable ContentRevision.
- A platform reference registry and mandatory per-VersionId publication reservations.
- Tenant transactional outbox, idempotent at-least-once full-state delivery and authoritative reconciliation.
- Fail-closed retirement based on complete, fresh evidence.

This document does not itself grant implementation authorization or change the approved architecture. The Owner separately authorized implementation on 2026-12-24. Its physical names and endpoint shapes are proposals to be reconciled against the exact current code.

## 2. Binding decisions

The following are settled and must not be reopened as implementation conveniences:

| Decision | Binding rule |
|---|---|
| OR-13.1A | Canonical Block definitions/versions are platform-owned; tenant Block placements and permitted overrides are tenant-owned. |
| OR-13.1B | Multiple nested Block levels are supported, with strict configurable depth, cycle, expansion and payload bounds. |
| OR-13.2 | The normalized server-generated render manifest is embedded in immutable ContentRevision. |
| OR-13.3 | SaaSManagementDB owns the reference registry and reservation/retirement serialization authority; each tenant DB owns its transactional outbox; delivery is idempotent and at least once; authoritative reconciliation is mandatory. |
| OR-13.4 | Retirement fails closed whenever evidence is stale, incomplete, unavailable, restored-but-unreconciled, conflicting or has unresolved reservations/events. |

### 2.1 Mandatory publication-versus-retirement barrier

Every publication must reserve every exact VersionId in its complete transitive dependency closure before the tenant published pointer can become active.

Reservation acquisition and retirement-gate acquisition must serialize in SaaSManagementDB for each exact VersionId. Multi-version reservations are all-or-nothing and use deterministic lock ordering. A reservation remains unresolved until the publication outcome is authoritatively activated or safely released/recovered.

No outbox retry, reconciliation shortcut, administrative UI action or availability fallback may bypass this barrier.

## 3. Verified baseline and implementation boundaries

Stage 2.13 and Stage 2.15 record these existing patterns:

- SaaSManagementDB already has the Admin Experience asset/version catalogue, lifecycle, compatibility, checksum, scope, audit and concurrency patterns. Element and Block must extend this infrastructure; do not create a parallel catalogue or separate Element/Block database.
- Studio tenant persistence already includes WebsiteContent, ContentRevision and PublishedWebsiteSnapshot. Existing Section content and legacy revision JSON must remain readable.
- A first-class Block persistence model and the complete reference/outbox implementation were not verified in the design baseline; do not assume they exist.
- Public UI composition must remain bound to source-controlled, statically allowlisted `@eaos/ui` root exports and typed adapters.
- No tenant-to-platform database foreign keys, distributed transactions, arbitrary executable catalogue payloads or browser-supplied tenant database routing values are permitted.

Before each implementation work package, inspect the current Stage 2 branch files and reuse the actual DbContext, schema, migration, authorization, tenant database access, audit and API conventions. If code differs from the documented baseline, update this design and obtain review before changing unrelated abstractions.

### 3.2 WP-0 repository preflight — verified findings

The following files were inspected on `EAOS-DruChi-Studio-Stage-2`. These are repository facts, not assumptions:

| Area | Verified current implementation | Required Stage 2.17 implication |
|---|---|---|
| Platform asset types | `AdminExperienceModels.cs` currently defines only Template, Theme and VisualTreatment; its valid-type list and URL-segment mapping are explicit. | Add Element and Block to the same catalogue type system and all corresponding mappings. |
| Platform schema | `AdminExperienceEntityConfiguration.cs` maps `saas.AdminExperienceAsset` and `saas.AdminExperienceVersion`; the asset-type check constraint lists only the three current types. The version table has an immutability trigger and rowversion concurrency. | Use additive SaaSManagementDB migrations and preserve the existing immutable-version and concurrency mechanisms. |
| Platform lifecycle | `AdminExperienceCatalogueService.PublishAsync` revalidates then persists Published state through `IAdminExperienceStore`. `RetireOrDeprecateAsync` currently performs the retirement transition without a reference-reservation or active-reference preflight. | The reference gate must be integrated into the same platform transaction that serializes reservation and retirement. A separate check before `CommitAsync` would leave a race. |
| Tenant revision domain | `ContentRevision.cs` currently stores the immutable `ContentSnapshotJson`, state, revision identity and audit metadata; no separate normalized manifest/checksum/reference-set fields were verified. | Extend the existing revision snapshot contract additively; preserve existing constructors/read paths and legacy JSON. |
| Tenant publication | `StudioTenantDatabaseAccess.PublishRevision` opens the tenant DB through trusted `OnboardingService` resolution, begins a Serializable transaction, loads the revision and calls `StudioTenantStore.Publish`. | This is the current publication orchestration seam for prepare/reserve/activate. It must acquire a platform reservation before the tenant transaction activates the pointer. |
| Tenant pointer transaction | `StudioTenantStore.Publish` updates revision state and the page's `PublishedWebsiteSnapshot` pointer in the caller's transaction. It currently writes no outbox event. | Add the outbox insert and source sequence update to this same transaction; do not move pointer truth into SaaSManagementDB. |
| Tenant schema migrations | `StudioTenantMigrationRunner.cs` applies embedded SQL migrations with SHA-256 checksum verification, a migration history table, Serializable transactions and a transaction-owned `sp_getapplock`. | Add new immutable embedded SQL migration resources and update the migration registry. The existing transaction-scoped application-lock pattern is a proven local convention; validate its suitability for per-VersionId serialization in SaaSManagementDB. |
| Tenant database identity | `StudioTenantDatabaseAccess.Open` calls `OnboardingService.Authorize` and `ResolveStudioTenantDatabase`; its documentation states that tenant identity comes from trusted EAOS instance state, not request payloads. | Reuse this trusted resolution boundary for dispatcher/reconciliation access; do not introduce client-controlled connection routing. |
| Host startup | `EAOS.Host/Program.cs` registers `StudioTenantDatabaseAccess` and calls `ApplyStudioTenantMigrationsAtStartup`. No outbox dispatcher or reconciliation worker registration was found in this Program.cs inspection. | Confirm whether a separate worker host exists before choosing a hosting location. Do not add a competing scheduler/framework by default. |

#### 3.2.1 Current publication flow and critical gap

The current tenant flow is:

`StudioEndpoints → StudioTenantDatabaseAccess.PublishRevision → StudioTenantStore.Publish`

The tenant database transaction is already Serializable and atomically updates the revision state and published pointer. Stage 2.16 requires this operation to become a coordinated protocol:

`prepare immutable revision → acquire platform reservation → tenant pointer + sequence + outbox commit → platform consumes reservation`

The platform lifecycle flow is currently:

`AdminExperienceEndpoints → AdminExperienceCatalogueService.RetireAsync → IAdminExperienceStore.CommitAsync`

It must become:

`retirement gate acquisition + active reservation/reference preflight + lifecycle transition`

with the reservation and retirement gate sharing the same per-VersionId serialization primitive and transactional authority.

#### 3.2.2 WP-0 remains partially open

The following source mapping is not yet verified and must be completed before WP-1/WP-3 implementation:

- Concrete `IAdminExperienceStore` implementation and the exact transaction boundary used by `CommitAsync`.
- SaaSManagementDB DbContext/store registration and the exact additive migration owner for the reference-registry tables.
- Existing service-to-service authentication mechanism and service identity/audience conventions.
- Whether a separate worker process/host exists outside `EAOS.Host/Program.cs`.
- Existing restore, clone, reprovision and decommission generation hooks.
- Exact source sequence scope and authoritative public-renderer revision read path.

Do not infer these details or create new infrastructure until the corresponding source paths are inspected.

### 3.1 Protected boundaries

Do not modify unrelated EAOS Core/shared components, shared UI controls, DataTable, Lookup, Form/List/Navigation/Entity Workspace engines, application shells or unrelated products. Only narrowly scoped integration changes explicitly required by this feature may be proposed, and any shared-code change requires separate justification and approval.

## 4. Proposed physical persistence model

The names below are logical proposals, not final migration names. Reconcile them with existing naming and schema conventions before implementation.

### 4.1 SaaSManagementDB — existing catalogue

Extend the existing Admin Experience catalogue in its current schema and DbContext:

- Add Element and Block asset types to the existing asset type enum/constraint and routing.
- Keep canonical documents, immutable versions, checksums, lifecycle, compatibility, scope, audit and concurrency in the existing asset/version model.
- Add dedicated typed Element and Block validators and dependency-graph validation to the existing catalogue service boundary.
- Do not create a second catalogue service, lifecycle engine, DbContext or database.

### 4.2 SaaSManagementDB — reference safety records

Proposed logical records:

| Logical record | Purpose | Key uniqueness / invariant |
|---|---|---|
| `StudioReferenceReservation` | One publication attempt and its exact complete dependency set | Unique ReservationId and idempotency key within trusted source scope |
| `StudioReferenceReservationDependency` | Exact versions held by a reservation | Unique ReservationId + AssetType + AssetId + VersionId |
| `StudioPublishedReferenceSet` | Latest accepted desired publication state for a tenant source | Unique tenant/application/source identity; sequence is monotonic within its source |
| `StudioPublishedReferenceDependency` | Deduplicated direct/transitive active dependency inventory | Unique reference-set identity + AssetType + AssetId + VersionId |
| `StudioProcessedOutboxEvent` | Event deduplication and payload-integrity evidence | Unique EventId; persist payload hash |
| `StudioTenantReferenceInventory` | Tenant generation, freshness, completeness and watermark | Unique TenantId + ApplicationInstanceId + database generation |
| `StudioReconciliationRun` | Full-scan lifecycle, evidence and discrepancy counts | Unique run ID; incomplete runs never mark inventory complete |
| `StudioRetirementOperation` | Retirement gate ownership, preflight and final evidence | Unique operation ID; exact VersionId scope |

Use existing platform tenant/application-instance registration and audit infrastructure. Do not duplicate tenant identity or introduce a second tenant-resolution subsystem.

Recommended constraints and indexes:

- Unique idempotency key for a reservation within the stable publication source scope.
- Unique EventId in the processed-event ledger.
- Unique source identity + accepted aggregate sequence for accepted publication state transitions.
- Unique dependency key within each reservation/reference set.
- Foreign keys only within SaaSManagementDB and only to records owned by the same platform database/schema boundary.
- Index VersionId + active/reservation state for retirement preflight.
- Index TenantId + ApplicationInstanceId + inventory state/freshness for global retirement eligibility.
- Index source identity + aggregate sequence for event ordering and reconciliation.
- Persist payload hashes and immutable operation IDs for replay/audit.

### 4.3 Tenant Studio database — composition and publication

Reuse the existing Studio tenant DbContext/schema and existing Website/Page/Section/ContentRevision/PublishedWebsiteSnapshot aggregates.

Proposed logical records or extensions:

| Record | Responsibility |
|---|---|
| Existing Section composition payload | Ordered Block instance placements and validated tenant overrides |
| Existing ContentRevision | Immutable revision snapshot plus normalized render manifest and manifest metadata |
| Existing PublishedWebsiteSnapshot/pointer | Authoritative active revision pointer and publication generation |
| `StudioPublicationOutbox` | Durable event envelope written in the same transaction as pointer changes |
| `StudioPublicationOutboxPayload` (optional) | Large immutable full-state dependency payload when it should not be duplicated in the event row |

The outbox may be implemented as a table or as a module-owned equivalent, but its atomicity requirement is fixed: publication pointer, publication generation/sequence and outbox event must commit or roll back together in one tenant database transaction.

Do not persist platform reference registry rows in the tenant DB. Do not persist tenant publication truth in SaaSManagementDB.

### 4.4 Manifest persistence

The immutable ContentRevision must contain:

- ManifestSchemaVersion.
- ManifestChecksum.
- ReferenceSetHash.
- Fully normalized, data-only render tree.
- Exact Element and Block AssetId/VersionId pins and immutable version checksums.
- Deterministic expanded nested Block composition, retaining each placement/instance path.
- Resolved safe property values after canonical defaults and permitted tenant overrides.
- Runtime/export identifiers only from the source-controlled allowlist.
- Any compatibility metadata required to render the immutable revision.

Manifest and reference-set checksums are distinct. ManifestChecksum covers the complete normalized render payload. ReferenceSetHash covers the sorted, deduplicated dependency inventory.

The manifest is generated by trusted server-side resolution and is never accepted as authoritative client input. It is immutable after ContentRevision creation.

## 5. Transaction and concurrency design

### 5.1 Canonical version serialization

Reservation and retirement must use the same serialization primitive in SaaSManagementDB.

Recommended implementation candidate: transaction-scoped exclusive SQL Server application locks keyed by exact VersionId, acquired in deterministic AssetType/AssetId/VersionId order. This is a proposal to validate against the repository's SQL Server conventions and operational constraints. A row-lock-based equivalent is acceptable only if it proves the same mutual exclusion, atomicity and recovery semantics.

Required properties:

1. Reservation transaction acquires all dependency locks before checking lifecycle and inserting the reservation header/dependency rows.
2. Retirement transaction acquires the same VersionId lock before closing new reservations and recording its gate.
3. Lock acquisition and reservation/gate persistence occur in one SaaSManagementDB transaction.
4. Multi-version reservations acquire locks in one canonical order and roll back completely if any dependency is ineligible.
5. Locks are transaction-scoped; no process-local mutex or distributed cache lock is sufficient.
6. The database uniqueness constraints remain the final duplicate/idempotency defense.
7. A lock timeout or SQL failure rejects the operation safely; it never permits a bypass.

The implementation must prove the two possible outcomes under concurrency: reservation wins and retirement is blocked, or retirement wins and reservation is rejected. Both operations must never succeed concurrently for the same VersionId.

### 5.2 Publication workflow

1. Tenant server loads the draft and its concurrency token.
2. Server resolves exact canonical versions and recursively validates the complete graph, slots, scopes, checksums, compatibility, depth, cycles, property overrides and expansion bounds.
3. Server creates the normalized manifest, dependency set, checksums and immutable prepared ContentRevision in the tenant DB. It is not yet published.
4. Server calls the platform reservation service using a stable idempotency key and exact dependency set.
5. Platform atomically reserves every VersionId or rejects the entire request.
6. Tenant server rechecks the expected publication pointer/draft concurrency token and reservation binding.
7. In one tenant transaction, activate the exact ContentRevision pointer, advance the source sequence/generation and insert the complete-state outbox event.
8. Outbox dispatcher delivers the event at least once.
9. Platform atomically validates event/reservation/hash/sequence, activates the new reference set, consumes the reservation and supersedes the old reference set.
10. Platform acknowledgement is persisted by the tenant dispatcher only after platform commit confirmation.
11. Reconciliation independently verifies the platform projection against authoritative tenant pointers/manifests.

If the reservation service is unavailable, publication fails safely and the previous published revision remains active. Public rendering of the previous immutable revision continues.

### 5.3 Reservation state machine

Allowed logical states:

- Pending — complete dependency set reserved; publication outcome not yet authoritative.
- Consumed — matching tenant publication activation was accepted.
- Released — authoritative tenant evidence proves the candidate did not activate.
- Expired — expiry threshold elapsed, but expiry alone does not release the safety hold.
- Rejected — reservation was not created because validation, scope, lifecycle, hash or idempotency checks failed.

Expiry is a recovery trigger, not proof of non-publication. An expired reservation remains retirement-blocking until the platform verifies the tenant pointer/outbox state or completes authoritative reconciliation.

### 5.4 Publication reference-set state

Allowed logical states:

- Active — latest accepted published pointer state.
- Superseded — replaced by a newer accepted publication state.
- Removed — tenant source is authoritatively unpublished/deleted.
- ReconciliationRequired — evidence is incomplete, stale or inconsistent.
- Conflict — identity, sequence, payload or checksum conflict requires investigation.

Only Active sets contribute active dependency references. Superseded/Removed history remains auditable and may be retained according to policy. Re-activating a historical revision requires a new reservation of its exact dependencies.

## 6. API and service boundaries

These are logical contracts; final route names and hosting locations must follow the existing EAOS API conventions.

### 6.1 Platform reference service — SaaSManagementDB authority

The service belongs with the existing SaaS Management/Admin Experience platform boundary, not in a tenant business controller.

| Operation | Logical purpose | Security / behavior |
|---|---|---|
| Reserve publication dependencies | Atomically validate and reserve complete VersionId set | Service-to-service only; idempotent; all-or-nothing |
| Confirm publication event | Accept outbox event and consume reservation | Service-to-service only; idempotent; sequence-aware |
| Release/recover reservation | Resolve abandoned attempt using authoritative tenant evidence | Internal recovery worker only |
| Query reservation status | Verify reservation binding/state for activation recovery | Authenticated tenant service identity; no cross-tenant disclosure |
| Submit reconciliation snapshot | Accept signed/trusted full-state inventory | Reconciliation service identity; generation/watermark validated |
| Retirement preflight | Evaluate all active refs, reservations and inventory completeness | Authorized platform lifecycle service; fail-closed |
| Commit retirement | Recheck and commit lifecycle transition while gate remains held | Same operation/gate owner; auditable |

The service must not expose arbitrary tenant registry mutation endpoints to browser clients.

### 6.2 Tenant Studio service

Tenant application boundary owns:

- Composition save and validation.
- Revision preparation and immutable manifest generation.
- Publication orchestration.
- Tenant transactional outbox insertion.
- Authoritative published pointer and manifest read for trusted reconciliation.
- Public rendering from immutable ContentRevision only.

The tenant controller must not write platform reference tables directly or accept tenant database names/connection strings from request bodies.

### 6.3 Outbox dispatcher

A background worker owned by the appropriate EAOS host/worker boundary:

- Reads pending tenant outbox records using trusted tenant/application-instance resolution.
- Claims work with lease/concurrency protection.
- Delivers at least once.
- Retries transient failures with exponential backoff and jitter.
- Persists acknowledgement only after platform commit confirmation.
- Preserves undelivered records through restart and retry exhaustion.
- Moves poison/conflicting events to a quarantined state without deleting evidence.
- Emits metrics and correlation IDs.

The exact host/worker placement must be selected after inspecting the current EAOS hosting model. Do not introduce a second scheduler/worker framework if an existing one fits.

### 6.4 Reconciliation worker

The reconciliation worker must:

- Enumerate registered tenant/application instances from trusted platform records.
- Read authoritative published pointers and immutable manifest dependency sets through authenticated server-to-server access.
- Bind every scan to a platform-issued tenant database generation.
- Produce a complete inventory snapshot and deterministic checksum.
- Compare it to the platform registry.
- Repair only the platform projection, never tenant publication truth.
- Mark inventory Complete only after the entire scan, watermark checks and discrepancy repair succeed.
- Keep inventory Incomplete/ReconciliationRequired on timeout, partial scan, hash mismatch, sequence gap or restore uncertainty.

## 7. Service authentication and tenant trust

Implementation must reuse the existing EAOS service identity and tenant database access infrastructure.

Mandatory controls:

- Authenticate service-to-service calls with a non-user service identity and audience/scope restricted to the reference service.
- Derive TenantId and ApplicationInstanceId from trusted EAOS provisioning/host registration and authenticated service context.
- Do not trust tenant identity, database name, connection string, application-instance ID or source ownership supplied by a browser.
- Bind each reservation/event to the authenticated tenant/application instance and the exact website/page/revision source.
- Validate application scope and asset owner scope at every dependency edge.
- Reject cross-tenant event/source spoofing without disclosing whether another tenant's assets exist.
- Apply request size, dependency count, batch, depth and rate limits before expensive expansion or persistence.
- Audit reservation, activation, release, conflict, reconciliation, repair and retirement operations.

A tenant-facing API must never receive credentials or internal connection-routing information from the client.

## 8. Ordering, idempotency and recovery rules

- EventId is globally unique and immutable.
- Idempotency key is stable for a publication attempt and bound to a payload hash.
- Same key + same hash returns the original result.
- Same key + different hash is a hard integrity conflict.
- Source aggregate sequence is monotonically increasing within a documented source scope.
- Duplicate event with same EventId/hash is a no-op success.
- Duplicate EventId with changed hash is quarantined.
- Older sequence cannot overwrite newer accepted state.
- Sequence gaps mark the source/tenant incomplete until authoritative reconciliation.
- Full-state events describe the complete desired reference set, not only a delta.
- Event payloads may carry the complete set or an immutable payload locator with checksum; the locator must resolve through trusted tenant access and be durable for replay.
- Acknowledgement occurs only after the platform transaction commits.
- Undelivered events are not deleted after retry exhaustion.
- A tenant restore increments a platform-issued database generation; prior watermarks become non-authoritative.
- Tenant clones receive a new ApplicationInstanceId; two databases must never emit under the same platform source identity.
- Recovery must inspect tenant pointer truth before releasing an unresolved reservation.

## 9. Reconciliation and retirement policy

### 9.1 Inventory completeness

A tenant inventory is eligible for retirement evaluation only when:

- The latest full reconciliation succeeded.
- The inventory is within configured freshness SLA.
- The database generation matches the trusted platform registration.
- All events up to the verified watermark are processed or superseded by the authoritative snapshot.
- No unresolved reservation, sequence gap, restore flag, payload conflict or checksum discrepancy remains.
- The tenant is active or has verified terminal decommission evidence.

An unreachable tenant is unknown, not empty.

### 9.2 Retirement algorithm

1. Create a unique retirement operation and acquire the exact VersionId serialization gate.
2. Close new reservations for the version while holding the gate.
3. Resolve or wait for all reservations created before the gate; unresolved reservations block.
4. Require every registered tenant/application inventory that could reference the version to be Complete and fresh.
5. Require no unprocessed relevant event or unresolved discrepancy.
6. Query active direct and transitive dependency rows for the exact VersionId.
7. If any active reference exists, deny retirement and retain audit evidence.
8. If any evidence is unknown, deny or leave PendingSafetyCheck.
9. In the final platform transaction, while still holding the gate, recheck inventory generation/freshness, active dependency count and reservation count.
10. Transition the existing catalogue version lifecycle to Retired using the existing lifecycle/audit/concurrency path.
11. Persist immutable preflight evidence and terminal operation result before releasing the gate.

The same VersionId lock must be used by publication reservation and retirement. No check-then-act gap is permitted.

### 9.3 Operational values

The following values must be configurable and validated through load/failure testing before production:

- Reservation TTL and recovery grace period.
- Outbox retry base/max delay and quarantine threshold.
- Inventory freshness SLA and reconciliation interval.
- Maximum event payload bytes and dependency count.
- Maximum batch size and per-tenant concurrency.
- Manifest bytes, expanded nodes, child count and traversal work.
- Retention/archival periods for events and audit evidence.

Do not hard-code an operational value that can cause stale inventory to be treated as complete. Expiry, retry exhaustion or a missed heartbeat must never release a reservation or enable retirement by themselves.

## 10. Implementation work packages

Implementation should be sequenced so that each package has a stable contract and independently testable invariants.

### WP-0 — Repository and contract preflight

- Reinspect current Stage 2 branch and confirm clean baseline/working tree.
- Map the actual SaaSManagementDB Admin Experience DbContext, entity configuration, migrations, service, endpoints, authorization and audit path.
- Map actual tenant Studio DbContext, migration ownership, ContentRevision, PublishedWebsiteSnapshot, tenant resolver and worker hosting.
- Confirm exact service identity and service-to-service authentication pattern.
- Confirm existing tenant provisioning/restore/clone generation hooks.
- Produce a file-level impact list and verify protected shared-code boundaries.
- Stop and revise this design if current code materially differs.

**Exit:** reviewed source map, no unapproved changes, physical names confirmed.

### WP-1 — Platform catalogue Element/Block support

- Extend existing Admin Experience asset types and validators.
- Add Element/Block typed document validation.
- Validate exact child version references, owner/application scope, compatibility and checksums.
- Add complete nested dependency graph validation, cycle detection and configured bounds.
- Preserve immutable published version semantics and existing asset types.
- Add catalogue tests and migration/model tests.

**Exit:** platform catalogue can safely publish immutable Element/Block versions and returns deterministic dependency closure.

### WP-2 — Tenant composition and immutable manifest

- Add tenant Block instance composition contract without duplicating canonical child definitions.
- Preserve legacy Section JSON and published revision behavior.
- Add server-side composition resolver and normalized manifest generation.
- Embed manifest, checksums and complete dependency closure in immutable ContentRevision.
- Enforce exact version pins, override allowlists, typed slots, cycles and expansion bounds.
- Add renderer compatibility tests; public renderer reads the snapshot only.

**Exit:** tenant can prepare a deterministic immutable revision; it cannot activate a new canonical dependency revision without reservation.

### WP-3 — Platform reservation and retirement serialization

- Add reference reservation, dependency and retirement operation persistence.
- Implement shared per-VersionId transaction-scoped serialization.
- Implement all-or-nothing multi-version reservation and idempotency.
- Integrate retirement preflight and final lifecycle commit with the same serialization primitive.
- Add concurrency/race tests before any outbox integration is enabled.

**Exit:** race tests prove exactly one of reservation or retirement gate wins for each exact version.

### WP-4 — Tenant transactional outbox and platform event ingestion

- Add tenant outbox persistence and atomic pointer/event transaction.
- Add full-state event contract and immutable payload retrieval.
- Implement dispatcher, lease/retry/quarantine and platform idempotent ingestion.
- Consume reservation and activate registry state atomically.
- Preserve unresolved reservations across tenant/platform outages and process restarts.

**Exit:** committed tenant publication state is eventually reflected in the registry; failures do not create false release or false zero references.

### WP-5 — Authoritative reconciliation and restore safety

- Add tenant full-inventory snapshot access through trusted server-side routing.
- Add platform reconciliation state, generations, watermarks and discrepancy repair.
- Integrate restore, clone, reprovision and decommission lifecycle.
- Add periodic reconciliation and operator-triggered recovery.
- Keep retirement blocked until every relevant inventory is complete and fresh.

**Exit:** reconciliation can recover missing, duplicate, stale and out-of-order event conditions without mutating tenant publication truth.

### WP-6 — Operations, security and end-to-end acceptance

- Add metrics, alerts, audit views and controlled recovery workflows.
- Complete authorization and cross-tenant isolation tests.
- Run failure injection for platform/tenant outages, lost acknowledgements, process crashes, restore and partial scans.
- Verify no shared UI/engine changes or distributed transaction assumptions.
- Execute end-to-end publish, replace, unpublish, restore, reconcile and retire scenarios.

**Exit:** all Stage 2.16 invariants and acceptance criteria pass in the supported test environment.

## 11. Required test suites and release gates

No tests were run for this documentation stage. Implementation must include:

### 11.1 Catalogue and graph validation
- Element/Block schema and restricted-property validation.
- Exact AssetId/VersionId/type/checksum matching.
- Owner/application scope and compatibility validation.
- Direct and indirect cycle rejection.
- Maximum configured depth accepted; one beyond rejected.
- Expanded node, dependency, payload and traversal bounds enforced.
- Repeated Block version placements preserve distinct instance paths.
- Parent Block version changes when any pinned child dependency changes.

### 11.2 Manifest and tenant transaction
- Manifest deterministic across identical input.
- ManifestChecksum and ReferenceSetHash independently verified.
- Immutable ContentRevision manifest cannot be changed after creation.
- Invalid overrides and unknown properties rejected with path-specific errors.
- Legacy revisions continue rendering unchanged.
- Tenant pointer and outbox event commit atomically.
- Failed publication leaves prior pointer active.
- Public rendering does not query latest catalogue versions or reference registry.

### 11.3 Reservation/retirement race
- Concurrent reserve and retire on one VersionId: exactly one gate winner.
- Multi-version reservation all-or-nothing.
- Deterministic lock order under overlapping dependency sets.
- Lock timeout/deadlock/transaction failure fails safely.
- Same idempotency key/hash returns same reservation.
- Same key/different hash rejected.
- Pending/expired/unresolved reservation blocks retirement.
- Pointer committed but acknowledgement lost recovers reservation as active.
- Retirement gate acquired first rejects new reservation.

### 11.4 Outbox and registry
- Duplicate delivery is idempotent.
- EventId payload mismatch quarantined.
- Out-of-order event cannot overwrite newer state.
- Sequence gap marks inventory incomplete.
- Full-state event repairs missed intermediate events.
- Platform transaction rollback prevents acknowledgement.
- Retry exhaustion preserves event evidence.
- Old reference set is released only when new active set is accepted atomically.

### 11.5 Reconciliation and restore
- Partial scan never marks inventory Complete.
- Full scan repairs missing and stale registry projection rows.
- Tenant outage/stale inventory blocks retirement.
- Restore invalidates old generation/watermark.
- Clone requires a new ApplicationInstanceId.
- Hash mismatch and source mismatch fail closed.
- Reconciliation repairs platform projection without changing tenant pointer.

### 11.6 Security and boundary
- Browser cannot choose tenant database or platform source identity.
- Cross-tenant forged reservation/event rejected.
- Only service identities can reserve, ingest and reconcile.
- No direct tenant writes to platform registry.
- No cross-database foreign keys or distributed transactions.
- No arbitrary imports, scripts, HTML/JS execution or unapproved UI exports.
- No unauthorized changes to shared EAOS UI/engines.

### 11.7 Release gate

No production enablement until:
- All mandatory race tests pass against SQL Server.
- Tenant publication remains safe through platform outage and restart.
- Full reconciliation and restore generation are proven.
- Retirement fails closed under every incomplete-evidence scenario.
- Security, audit, observability and rollback/recovery procedures are reviewed.
- A feature flag or staged rollout plan prevents unverified tenants from publishing new Block-based revisions.

## 12. Rollout and compatibility strategy

- Deploy additive platform schema/catalogue support before enabling new authoring.
- Deploy tenant schema additions additively; do not rewrite legacy content/revision JSON.
- Deploy platform reservation API before tenant publication activation depends on it.
- Deploy outbox dispatcher and event ingestion before enabling new Block-based publication.
- Run a baseline full reconciliation for registered tenant application instances before allowing retirement decisions based on the new registry.
- Keep retirement fail-closed until every registered tenant has a complete initial inventory.
- Enable Block-based publication behind a controlled feature gate.
- Existing published pages continue to render from their existing immutable revision snapshots.
- Rollback must not delete manifests, outbox events, reservations or registry evidence. Disable new publication safely while preserving existing public rendering.

## 13. Open implementation decisions for review

These items require engineering verification and/or Owner review before implementation; none weakens the approved invariants:

1. Confirm physical table/schema names and whether any existing audit/event/outbox infrastructure can be reused.
2. Confirm exact source aggregate sequence scope (website publication vs page publication) from current tenant publication model.
3. Confirm the SQL Server serialization primitive (transaction-scoped application locks vs equivalent row-lock protocol) with concurrency tests.
4. Confirm service-to-service authentication and trusted tenant DB access path.
5. Confirm worker hosting boundary and tenant outbox polling strategy.
6. Confirm event payload inline-vs-immutable-reference threshold.
7. Set reservation TTL/recovery grace, retry/backoff and reconciliation freshness SLA.
8. Set manifest/dependency/event/batch bounds through profiling; preserve approved nesting support.
9. Confirm restore/clone/decommission hooks and generation ownership.
10. Confirm whether unpublish/delete/domain detach require distinct events or share a full-state desired-state event.
11. Confirm historical revision reactivation policy: re-reserve exact dependencies before activation; never reactivate retired versions without explicit lifecycle policy.
12. Confirm retention/archival periods and operator access controls.

## 14. Completion record

- Stage 2.17 is a proposed implementation design/readiness plan.
- Stage 2.16 Owner-approved architecture remains binding.
- Mandatory per-VersionId publication reservation and retirement serialization is retained.
- No source code, tests, SQL schema, migrations, dependencies, APIs or runtime behavior were changed in this stage.
- No tests/builds were run.
- No branch was created.
- Owner implementation authorization was granted on 2026-12-24. WP-1 has started; implementation remains incomplete.

**Stage 2.17 outcome:** Implementation sequence, logical persistence model, service boundaries, transaction/concurrency protocol, operational requirements and acceptance gates documented. Source implementation is tracked in Stage 2.18.