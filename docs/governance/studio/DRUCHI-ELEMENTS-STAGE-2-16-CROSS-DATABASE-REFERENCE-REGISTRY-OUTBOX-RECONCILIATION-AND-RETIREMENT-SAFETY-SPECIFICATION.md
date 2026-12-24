# DruChi Elements — Stage 2.16 Cross-Database Reference Registry, Outbox, Reconciliation and Retirement Safety Specification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-16  
**Version:** 1.0  
**Status:** Owner-approved architecture; implementation authorized 2026-12-24 and in progress  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Design baseline:** Stage 2.13, Stage 2.14, Stage 2.15 and Owner Decision Record EAOS-DRUCHI-ELEMENTS-OWNER-DECISION-003  
**Scope:** Documentation only; no source, tests, schema, dependency or runtime changes

---

## 1. Purpose

This specification defines a recoverable consistency protocol between:

- SaaSManagementDB, which owns canonical Element/Block assets, immutable versions, lifecycle state and the platform-wide reference inventory; and
- each tenant Studio database, which owns website composition, immutable ContentRevision snapshots, published revision pointers and the transactional outbox.

The protocol must support multi-level nested Blocks approved under OR-13.1B. Reference tracking must cover the complete transitive dependency closure, not only direct Section-to-Block references.

The protocol must handle retries, duplicate/out-of-order events, tenant/platform outages, publication races, stale references, tenant database restore, missed events, incomplete reconciliation and safe retirement without distributed transactions.

This is the governing design specification. Owner implementation authorization was granted on 2026-12-24; implementation execution and verification are tracked in Stage 2.18.

## 2. Governing decisions and Owner gates

| Decision | Subject | Status |
|---|---|---|
| OR-13.1A | Platform-owned canonical Blocks; tenant-owned Block instances and permitted overrides | **Approved** |
| OR-13.1B | Multi-level nested Blocks with strict depth and cycle constraints | **Approved** |
| OR-13.2 | Server-generated normalized manifest embedded in immutable ContentRevision, with exact transitive version pins | **Approved** |
| OR-13.3 | Platform reference registry/reservations + tenant transactional outbox + idempotent at-least-once full-state events + periodic authoritative reconciliation | **Approved** |
| OR-13.4 | Fail-closed retirement until complete, fresh tenant evidence proves no active published references or unresolved operations | **Approved** |

The Owner approved OR-13.2, OR-13.3 and OR-13.4 exactly as specified in this document. The per-VersionId publication reservation protocol is a mandatory protection against publication-versus-retirement races; it is not optional or deferrable.

### 2.1 Approved nesting constraints carried forward

- Canonical Block/Element definitions remain platform-owned.
- Tenant composition references exact immutable AssetId/VersionId pairs.
- Multiple levels of nested Blocks are allowed.
- Direct and indirect cycles are rejected.
- The proposed initial default maximum is 8 Block levels, with a hard platform ceiling of 16; effective policy may be lower.
- Child count, expanded node count, dependency count, traversal work and manifest bytes are independently bounded.
- Repeated placements of one Block version are distinct instances, even when dependency inventory deduplicates the same version.
- The full transitive Block and Element dependency closure is included in publication reference evidence.

## 3. Consistency invariants

The implementation must preserve these invariants:

1. **Tenant transaction authority:** The tenant database is authoritative for which ContentRevision is currently published.
2. **Platform lifecycle authority:** SaaSManagementDB is authoritative for canonical asset/version identity and whether a version is eligible for new references or retirement.
3. **Immutable publication:** A published ContentRevision and its normalized render manifest never change in place.
4. **Exact pins:** Every dependency is identified by AssetId, VersionId, asset type and immutable content checksum. No latest/floating reference is permitted.
5. **Complete closure:** The reference set includes all direct and transitive Block and Element versions reachable from the published manifest.
6. **No distributed transaction:** No correctness claim may depend on an atomic commit spanning SaaSManagementDB and a tenant database.
7. **At-least-once delivery:** Outbox delivery may be duplicated. Consumers must be idempotent.
8. **Ordering protection:** A stale event must never overwrite a newer publication state.
9. **Fail-closed retirement:** Unknown, stale, incomplete or conflicting reference evidence must prevent retirement.
10. **No false release:** References belonging to the previous active revision are not released until the tenant's newer published pointer is confirmed by durable tenant evidence.
11. **Restore awareness:** Restoring a tenant database to an earlier point must invalidate or reconcile platform reference watermarks before retirement is permitted.
12. **Public runtime independence:** Public rendering reads the immutable tenant revision manifest; it does not depend on the platform reference registry being online for every request.

## 4. Logical architecture

### 4.1 Tenant Studio database

The tenant database owns:
- ContentRevision and immutable normalized manifest.
- PublishedWebsiteSnapshot or the existing authoritative publication pointer.
- A tenant outbox written in the same tenant transaction as publication pointer changes.
- A durable per-aggregate sequence/version used to order publication events.
- A reconciliation snapshot/export endpoint or equivalent trusted server-side inventory query.

The outbox records publication state changes. It is not the authority for public rendering; the published pointer and revision are.

### 4.2 SaaSManagementDB

The platform database owns:
- Canonical Element/Block assets and versions.
- Reference reservation records.
- A platform reference registry/projection.
- Event idempotency/deduplication records.
- Tenant/application-instance registration and trusted reconciliation watermarks.
- Reconciliation run state and discrepancy records.
- Retirement gate/lock state and lifecycle audit history.

The platform registry is a safety projection used for lifecycle decisions. It is not a replacement for tenant revision snapshots.

### 4.3 Trusted tenant identity

The platform must derive tenant and application-instance identity from trusted EAOS provisioning/host records and authenticated service-to-service context. Browser-supplied tenant database names, connection strings, tenant IDs or registry source identifiers are never trusted as routing authority.

Each source reference record is scoped by a stable platform-issued tenant/application-instance identity plus WebsiteId, PageId and ContentRevisionId. Do not expose tenant database connection details in registry APIs or events.

## 5. Reference identity and data contracts

The following are logical contracts, not final physical table or column names.

### 5.1 Canonical dependency key

A canonical dependency is uniquely identified by:

- AssetType: Element or Block.
- AssetId: immutable canonical asset ID.
- VersionId: immutable version ID.
- VersionChecksum: checksum of the immutable published version document.

The platform validates that VersionId belongs to AssetId and AssetType. A mismatch is rejected.

### 5.2 Published source identity

A published reference set is scoped by:

- TenantId (platform-issued identity).
- ApplicationInstanceId (platform-issued identity).
- WebsiteId.
- PageId.
- ContentRevisionId.
- Publication generation/aggregate sequence.
- ManifestSchemaVersion.
- ManifestChecksum.

The source identity is stable across retries. A new ContentRevision or publication generation creates a new desired source state.

### 5.3 Complete dependency set

The server-side manifest resolver produces a canonical set of all dependencies reachable from the Section composition:

- Every top-level Block version placed in a Section.
- Every nested Block version recursively referenced by a Block slot.
- Every Element version referenced at any depth.
- Any other canonical version type explicitly added to the governed composition contract.

The set is deduplicated by AssetType + AssetId + VersionId for inventory purposes. The manifest tree retains every placement and instance path. A repeated Block version placed in three positions creates one dependency inventory key but three render-tree placements.

Each dependency entry records the version checksum and, for diagnostic traceability, the parent dependency/slot path(s) through which it is reachable. The registry may store normalized dependency rows plus a source-level manifest checksum; it need not duplicate the complete render manifest.

### 5.4 Reference-set hash

Compute a deterministic ReferenceSetHash over canonical sorted dependency keys and checksums. Canonical ordering is AssetType, AssetId, VersionId. Use one shared canonicalization algorithm and SHA-256 over UTF-8 canonical JSON (subject to implementation verification).

The reference-set hash is distinct from the full manifest checksum:
- ManifestChecksum covers the normalized render payload.
- ReferenceSetHash covers the deduplicated dependency inventory.

## 6. Publication reservation and race-free activation protocol

A simple “check Published status, then write tenant pointer, then asynchronously register references” has a retirement race. This specification therefore requires the Owner-approved mandatory reservation protocol.

### 6.1 Reservation purpose

Before a new revision can become active, the platform must prevent a concurrent retirement operation from closing the referenced versions between validation and tenant pointer activation.

A reservation is a short-lived platform record for a specific publication attempt and exact dependency set. It is not yet an active published reference.

### 6.2 Mandatory approved protocol

**Step A — Prepare immutable revision in tenant DB**
1. Resolve the current draft and expected concurrency token.
2. Resolve exact published Block/Element versions through trusted platform access.
3. Recursively validate slot contracts, owner/application scope, compatibility, checksums, depth, cycle freedom and all expansion limits.
4. Produce the normalized manifest and complete dependency set.
5. Persist a prepared immutable ContentRevision in the tenant database. It is not yet active.
6. Calculate ManifestChecksum and ReferenceSetHash.

**Step B — Acquire platform reference reservation**
1. Send a server-to-server reservation request containing a unique ReservationId/idempotency key, stable source identity, publication generation, manifest checksum, reference-set hash and exact dependency set.
2. In one SaaSManagementDB transaction, validate every version:
   - exact AssetId/VersionId/type/checksum match;
   - version is Published and not Retired;
   - version is not in a retirement-closed state;
   - application/owner scope allows this use;
   - dependency graph and policy evidence are valid.
3. Create reservation rows for the complete dependency set and a reservation header with expiry and state.
4. If any dependency is ineligible, reject the whole reservation. No partial reservation is usable.
5. If the same idempotency key and payload are retried, return the same reservation result. If the key is reused with a different payload/hash, reject it as an idempotency conflict.

**Step C — Activate publication in tenant DB**
1. Re-read/verify the prepared revision and expected draft/pointer concurrency token.
2. In one tenant database transaction:
   - verify the reservation token is valid for the same source identity, revision, generation and ReferenceSetHash;
   - update the authoritative PublishedWebsiteSnapshot/page pointer to the exact new ContentRevision;
   - append a tenant outbox event containing the new complete desired reference set (or an immutable reference-set payload identity and hash);
   - append the prior active revision identity/reference-set hash as the superseded state;
   - advance the source aggregate sequence.
3. Commit all of these operations atomically in the tenant database.
4. If the transaction fails, the old pointer remains active and no activation outbox event exists. The reservation is released or allowed to expire after a bounded grace period.

**Step D — Confirm activation in platform registry**
1. The tenant outbox dispatcher delivers the activation event at least once.
2. The platform validates reservation/source/revision/hash consistency and idempotency.
3. The platform registry atomically marks the new source reference set active, records the accepted aggregate sequence, and marks the reservation consumed.
4. The previous active reference set is marked superseded/released only in the same platform transaction that accepts the new active state.
5. Acknowledgement is recorded and the tenant outbox item is marked delivered/acknowledged only after the platform commit is confirmed.

**Step E — Reconcile**
- Periodic reconciliation compares the platform projection with authoritative tenant published pointers and immutable manifests.
- Any discrepancy makes the affected tenant/application inventory incomplete and blocks retirement of potentially affected versions until repaired.

### 6.3 Publication availability behavior

- If the platform reservation service is unavailable, a new publication requiring canonical dependencies must fail safely; the previous published revision remains active.
- A tenant database must not activate a new canonical dependency revision using an expired, mismatched or absent reservation.
- Public rendering of the previously published revision continues from its immutable manifest.
- A prepared revision may remain as an unpublished candidate for retry or cleanup under retention policy.
- Do not bypass the reservation protocol as an availability workaround.

### 6.4 Reservation expiration and crash recovery

- Reservations have bounded expiry and explicit states: Pending, Consumed, Released, Expired, Rejected.
- Expiry alone must not be treated as proof that no tenant pointer activated. The platform must first check for a corresponding durable tenant outbox event or authoritative reconciliation result.
- A background recovery process queries unresolved reservations and reconciles the source identity against the tenant's current published pointer.
- If the pointer references the reserved revision, promote the reservation to active registry state even if the acknowledgement was lost.
- If the pointer does not reference the revision and no activation event exists, release the reservation after the configured recovery/grace policy.
- Ambiguous tenant unavailability leaves the reservation unresolved and blocks retirement of its dependency versions.

## 7. Tenant transactional outbox

### 7.1 Atomicity boundary

The outbox event must be inserted in the same tenant database transaction as the publication pointer update. This is the key guarantee that the platform can eventually learn the exact state that the tenant database committed.

### 7.2 Logical event envelope

Each event contains:
- EventId: globally unique immutable ID.
- EventType and EventSchemaVersion.
- TenantId and ApplicationInstanceId from trusted server context.
- Source identity: WebsiteId, PageId and ContentRevisionId.
- AggregateSequence: monotonically increasing per publication source.
- ReservationId and idempotency key.
- ManifestChecksum and ReferenceSetHash.
- Complete dependency set or a durable immutable payload reference with checksum.
- Previous revision/generation metadata.
- OccurredAtUtc and correlation/trace ID.

Events must not contain database names, connection strings, credentials, secrets or arbitrary client-provided tenant routing values.

### 7.3 Event types

Minimum logical event types:
- `PublishedRevisionActivated`: the tenant pointer now targets the specified revision.
- `PublishedRevisionReplaced`: a new revision replaced a prior active revision; may be represented as activation with previous-state metadata.
- `PublishedRevisionRemoved`: the source no longer has a published revision.
- `ReferenceSetReconciled`: a tenant confirms an authoritative current-state snapshot for a source or inventory generation.
- `TenantDatabaseRestored`: a restore/point-in-time recovery invalidates prior event watermarks and requires full reconciliation.

The design may simplify event types, but the semantics must remain explicit and versioned.

### 7.4 Delivery and idempotency

- Dispatch with at-least-once delivery.
- Use EventId for event deduplication.
- Use source identity + AggregateSequence to reject stale/out-of-order state transitions.
- A duplicate EventId with identical payload is a no-op success.
- A duplicate EventId with a different payload is a security/integrity conflict and is quarantined.
- An event with a sequence lower than the latest accepted sequence is ignored as stale and recorded.
- A sequence gap is not silently accepted as proof of completeness; mark the source/tenant reconciliation state as degraded and schedule authoritative reconciliation.
- Retry transient failures with exponential backoff and jitter, bounded maximum delay, dead-letter/quarantine after policy threshold and operator-visible diagnostics.
- Do not delete undelivered outbox events merely because the retry threshold was reached.
- Acknowledgement is persisted only after the platform transaction commits.

### 7.5 Outbox retention

Retain undelivered events until confirmed or explicitly reconciled. Delivered event retention must satisfy audit, replay, disaster recovery and reconciliation requirements. Retention/archival must preserve event identity, sequence and payload hash; do not remove the only evidence needed to repair a platform registry gap.

## 8. Platform reference registry

### 8.1 Logical records

The platform registry should model at least:

**ReferenceReservation**
- ReservationId, idempotency key, source identity, publication generation.
- ReferenceSetHash and ManifestChecksum.
- State, created/expiry/consumed timestamps.
- Exact reserved dependency set.

**PublishedReferenceSet**
- Stable source identity and accepted AggregateSequence.
- Active ContentRevisionId, ManifestChecksum and ReferenceSetHash.
- State: Active, Superseded, Removed, ReconciliationRequired or Conflict.
- Last accepted event ID and platform processing timestamp.

**PublishedReferenceDependency**
- Reference-set identity.
- AssetType, AssetId, VersionId, VersionChecksum.
- Optional normalized parent/path evidence for dependency diagnostics.
- Active/superseded state inherited from its reference set.

**ProcessedOutboxEvent**
- EventId, payload hash, processing result and processed timestamp.

**TenantReconciliationState**
- TenantId, ApplicationInstanceId.
- Last successful full reconciliation generation/time.
- Highest accepted aggregate sequence/watermark where meaningful.
- Inventory completeness status and discrepancy count.
- Restore/reprovision generation.
- Next due time and last error.

**RetirementGate**
- AssetType, AssetId, VersionId.
- Gate state, lifecycle operation ID, actor, timestamps and audit reason.

These are logical entities. Reuse existing platform persistence conventions and schema ownership; do not create a second catalogue or unrelated identity subsystem.

### 8.2 Registry transaction semantics

When accepting an activation event, one platform transaction must:
1. Validate event schema, tenant/application registration and source identity.
2. Deduplicate EventId and verify payload hash.
3. Validate aggregate sequence and reservation identity.
4. Validate exact dependency set against the reservation and canonical versions.
5. Upsert the active reference-set header and dependency rows.
6. Mark the prior active set superseded only after the new set is accepted.
7. Consume the reservation.
8. Advance the accepted source sequence and tenant watermark as appropriate.
9. Record the processed event.
10. Commit before acknowledging the tenant outbox.

No partial dependency set may be marked active.

### 8.3 Full-state versus delta events

Prefer full desired reference-set events for publication activation because they are naturally idempotent and can repair missing intermediate events. A delta-only event stream is not sufficient as the sole retirement evidence.

For large manifests, an event may reference an immutable tenant-side payload by stable revision identity and checksum, but the platform must fetch it through trusted tenant access and verify the hash before accepting it. Payload availability failures leave the event pending and inventory incomplete.

## 9. Reconciliation protocol

### 9.1 Reconciliation authority

The tenant's current published pointers and immutable revision manifests are authoritative. The platform registry is a projection. Reconciliation repairs the projection from tenant truth; it must never rewrite tenant publication state to match a stale platform record.

### 9.2 Scheduled full reconciliation

For every registered tenant/application instance:
1. Obtain a trusted tenant database access context from EAOS provisioning/host services.
2. Capture a consistent inventory snapshot of all published website/page pointers and their immutable revision manifests.
3. Verify revision identity, manifest checksum, complete dependency closure and source aggregate sequence.
4. Compare the snapshot with the platform registry.
5. Upsert missing/current reference sets and dependencies.
6. Mark stale platform reference sets as superseded/removed only when the tenant snapshot proves they are no longer active.
7. Record the snapshot generation, completion time, counts and checksum.
8. Mark the tenant inventory Complete only if every source was read and verified and no unresolved conflict remains.

A partially completed scan is not a successful reconciliation.

### 9.3 Incremental reconciliation

Outbox events provide low-latency incremental updates. They do not replace periodic full reconciliation. The platform tracks per-tenant/per-source sequence and detects:
- missing sequence values;
- stale or duplicate events;
- outbox delivery lag;
- hash mismatch;
- missing referenced revision;
- reference-set mismatch;
- unexpected active source;
- registry source with no corresponding tenant pointer.

Any material discrepancy marks the inventory as ReconciliationRequired/Incomplete until an authoritative full scan repairs it.

### 9.4 Tenant database restore, clone or reprovision

A point-in-time restore may roll back published pointers and outbox sequence. Therefore:
- Restore/reprovision must increment a platform-issued database generation/epoch through the trusted provisioning workflow.
- All existing tenant outbox watermarks for the prior generation become non-authoritative.
- Platform marks the tenant inventory incomplete and blocks retirement of versions potentially referenced by that tenant.
- A full authoritative reconciliation is mandatory before the tenant returns to Complete status.
- Cloning a tenant database must not clone its platform tenant identity or allow two databases to emit events under the same source identity. A new application-instance identity is required.
- If a restore cannot be positively detected, periodic inventory comparison and heartbeat policy must still make stale tenant evidence fail closed.

### 9.5 Reconciliation freshness

A tenant inventory is retirement-eligible only when:
- its latest full reconciliation completed successfully;
- it is within the configured freshness SLA;
- all outbox events up to the verified tenant watermark are processed or proven superseded by the full snapshot;
- no sequence gaps, restore flags, payload/hash conflicts or unresolved reservations remain;
- the tenant/application instance is active or has a verified terminal decommission inventory.

An offline/unreachable tenant is not assumed to have zero references.

## 10. Safe deprecation and retirement protocol

### 10.1 Lifecycle distinction

- **Deprecated:** no longer offered for new selection under policy; existing published revisions may continue to use it.
- **Retired:** cannot be selected or used by new revisions and is eligible for final retirement only after reference safety is proven.
- Retirement does not delete immutable version evidence required by historical revisions, audit or disaster recovery.

### 10.2 Retirement preflight

Before retiring an Element or Block version, the platform must:
1. Acquire a serialized retirement gate for the exact VersionId (and coordinate the owning AssetId lifecycle).
2. Atomically close creation of new publication reservations that include the version.
3. Wait for or resolve all pre-existing reservations; an unresolved reservation blocks retirement.
4. Require all registered tenant/application inventories to be Complete and within freshness SLA.
5. Require all relevant outbox events to be processed or superseded by verified full reconciliation.
6. Query active PublishedReferenceDependency rows for the exact version.
7. For a Block version, also verify transitive references from every active reference set. The registry should contain the complete closure, so the query does not need to traverse mutable current Block definitions.
8. Confirm no active published revision or unresolved reservation references the version.
9. Record the preflight result and evidence under a lifecycle operation ID.

If any tenant is offline, stale, restored but unreconciled, unregistered unexpectedly, or has an unresolved event/reservation, retirement is denied or remains PendingSafetyCheck. Never interpret missing data as no references.

### 10.3 Retirement commit

If and only if preflight proves safety:
1. Keep the retirement gate closed.
2. In a platform transaction, recheck the gate owner, inventory generation/freshness, active reference count and reservation count.
3. Transition the version to Retired using existing catalogue lifecycle/audit/concurrency rules.
4. Persist the retirement evidence and operation result.
5. Release the operation lock only after the terminal state is durable.

If the final transaction fails, the version remains non-retired and the gate remains recoverable by the same operation or a controlled abort.

### 10.4 Publication versus retirement serialization

Reservation creation and retirement gate acquisition must serialize in SaaSManagementDB for each exact VersionId:
- If reservation wins first, retirement sees a pending reservation and waits/rejects.
- If retirement gate wins first, reservation is rejected.
- No check-then-act gap may allow both operations to succeed.
- Multi-version reservation must be all-or-nothing, with deterministic lock ordering to avoid deadlocks.
- If any dependency is retirement-gated, the whole publication reservation is rejected.

### 10.5 Transitive retirement behavior

A parent Block version pins exact child Block/Element versions. Therefore:
- A child version remains referenced while any active revision's dependency closure includes it, even if no tenant directly placed that child.
- A parent Block version may be retired only when no active revision references that parent version and no pending reservation includes it.
- Retiring a child version is blocked by any active parent Block version dependency that is itself reachable from a published revision.
- Historical, superseded revision references do not block retirement only if policy explicitly defines them as inactive and the immutable revision remains renderable without re-resolving mutable catalogue documents. Audit/restore retention must still be preserved.
- If historical revisions can be republished or rolled back, their dependencies must be re-reserved and revalidated before reactivation; otherwise the system must prohibit reactivation of retired dependencies.

## 11. Publication races and failure matrix

| Scenario | Required outcome |
|---|---|
| Version retirement begins before reservation | Reservation rejected; tenant keeps previous published revision |
| Reservation commits before retirement gate | Retirement waits/denies while reservation is unresolved |
| Tenant pointer transaction fails | No activation outbox event; previous pointer remains active; reservation recovered/released |
| Tenant pointer commits but dispatcher crashes | Durable outbox is retried; registry eventually updated |
| Platform processes event but acknowledgement is lost | Retry is idempotent; no duplicate active references |
| Duplicate event with same EventId/payload | No-op success |
| Duplicate EventId with different payload | Quarantine and mark reconciliation incomplete |
| Older event arrives after newer event | Ignore as stale; reconcile if sequence gap/conflict exists |
| Event sequence gap | Mark source incomplete; full reconciliation required |
| Platform unavailable during reservation | New publication fails safely |
| Platform unavailable after tenant commit | Outbox remains pending; reservation remains unresolved; retirement blocked |
| Tenant DB unavailable during retirement preflight | Retirement denied/pending |
| Tenant DB restored to earlier point | Invalidate watermark; full reconciliation required |
| Manifest or dependency checksum mismatch | Reject event/publication and mark inventory incomplete |
| Nested Block cycle or depth overflow | Reject Block publication/revision preparation before reservation |
| One transitive dependency is retirement-gated | Reject entire reservation |
| Registry update partially fails | Platform transaction rolls back; do not acknowledge event |
| Reconciliation scan is partial | Inventory remains incomplete; no retirement |
| Tenant decommissioned | Require verified final empty/reference inventory and terminal decommission evidence before removing it from global completeness obligations |

## 12. Concurrency, idempotency and locking

- Use optimistic concurrency for tenant draft/revision and publication pointer updates.
- Use unique constraints for EventId, idempotency key, source identity + AggregateSequence and reservation dependency identity.
- Use a platform serialization mechanism per canonical VersionId for reservation-vs-retirement operations.
- For a reservation containing multiple dependencies, lock in deterministic AssetType/AssetId/VersionId order.
- Registry projection updates must be transactional and replay-safe.
- Every operation carries a correlation ID and immutable operation ID.
- Retry only transient failures. Validation, scope, checksum and lifecycle conflicts are terminal until the underlying state changes.
- Avoid distributed locks and distributed transactions. The platform reservation/retirement gate is the single serialization authority for canonical version eligibility.
- Use bounded leases and recovery state for abandoned operations; never expire an unresolved reservation into an assumed release without checking tenant truth.

## 13. Security and authorization

- Tenant APIs cannot create or mutate platform reference registry records directly.
- Only authenticated EAOS service identities may reserve references, submit outbox events or run reconciliation.
- Tenant identity and application instance are validated against platform registration.
- No tenant database identifiers, connection strings, secrets or internal registry routing details are returned to clients.
- Prevent one tenant from submitting events for another tenant or application instance.
- Verify payload hashes and exact canonical version ownership before accepting references.
- Enforce payload size, dependency count, depth, request rate and batch limits.
- Audit reservation, activation, reconciliation, discrepancy repair, retirement denial and retirement success.
- Do not leak whether an unauthorized caller's referenced asset exists in another scope.

## 14. Observability and operations

Required metrics/alerts:
- oldest pending tenant outbox age;
- outbox retry and dead-letter counts;
- pending/expired/unresolved reservations;
- registry processing lag;
- tenant inventory freshness and last successful full reconciliation;
- tenants in Incomplete/ReconciliationRequired state;
- sequence gaps and stale events;
- manifest/reference-set checksum mismatches;
- active reference count per canonical version;
- retirement attempts denied and reason;
- reconciliation duration, source count and dependency count;
- tenant restore/reprovision generation changes.

Provide operator workflows to:
- inspect an event and its payload hash;
- replay a safe idempotent event;
- trigger full tenant reconciliation;
- inspect a reservation and recover/abort it based on authoritative tenant state;
- inspect all direct/transitive active references to a version;
- review retirement preflight evidence;
- repair registry projections without editing tenant publication truth.

Manual override must not bypass incomplete reference evidence. Any exceptional override requires a separately approved disaster-recovery policy and auditable two-person authorization.

## 15. Testing and acceptance criteria

No tests or builds were run for this documentation stage. Implementation must include at least:

### 15.1 Reservation and retirement race tests
- Reservation and retirement attempted concurrently for the same version; exactly one obtains the serialization gate.
- Multi-dependency reservation fails atomically if any one dependency is gated or ineligible.
- Repeated reservation request with same idempotency key/payload returns the same reservation.
- Same idempotency key with changed dependency set is rejected.
- Expired reservation with tenant pointer already committed is recovered as active, not released.
- Unresolved reservation blocks retirement.

### 15.2 Outbox and event tests
- Tenant pointer and outbox event commit atomically.
- Tenant transaction rollback leaves neither new pointer nor activation event.
- Duplicate delivery is idempotent.
- Duplicate EventId with different payload is quarantined.
- Out-of-order event cannot overwrite newer source state.
- Sequence gap marks reconciliation incomplete.
- Lost acknowledgement followed by retry does not double-count references.
- Full desired-state event repairs missed intermediate activation events.

### 15.3 Reconciliation tests
- Full reconciliation repairs missing registry rows.
- Full reconciliation removes stale active rows only when tenant snapshot proves they are inactive.
- Partial scan never marks tenant Complete.
- Tenant outage/stale heartbeat blocks retirement.
- Tenant restore invalidates prior watermark and requires full reconciliation.
- Tenant clone cannot reuse the original platform application-instance identity.
- ReferenceSetHash and ManifestChecksum mismatches fail closed.

### 15.4 Nested dependency tests
- Three or more nested Block levels produce complete dependency closure.
- Direct and indirect cycles are rejected.
- Maximum configured depth accepted; one level beyond rejected.
- Repeated same Block version in sibling branches retains distinct placement paths but deduplicates registry dependency identity.
- Child Block/Element version retirement is blocked by transitive active references.
- A changed child pin requires a new immutable parent Block version.

### 15.5 Publication and rendering tests
- Previous published revision remains active when reservation or activation fails.
- Public renderer remains available from the old immutable manifest during platform outage.
- New published pointer never becomes active without a matching reservation and transactional outbox record.
- Public rendering does not query registry or latest catalogue version for ordinary page reads.
- Reconciliation repairs registry state without changing tenant published pointers.

### 15.6 Security and resilience tests
- Cross-tenant forged source identity rejected.
- Browser-supplied tenant database identifier ignored/rejected.
- Payload/dependency/depth limits enforced before expansion.
- Platform transaction failure produces no acknowledgement.
- Retry/backoff and dead-letter recovery preserve durable event evidence.
- No cross-database SQL foreign key or distributed transaction introduced.

## 16. Open implementation decisions

Before implementation, the following must be finalized:
- Physical SQL schema and index strategy for reservations, registry, dependency rows, event ledger and reconciliation state.
- Tenant outbox storage and dispatcher ownership.
- Service-to-service authentication and trusted tenant access mechanism.
- Exact source aggregate sequence scope (Website/Page or another existing publication aggregate).
- Reservation TTL, recovery grace period, retry/backoff and reconciliation freshness SLA.
- Full-state event payload sizing and immutable payload retrieval strategy.
- Tenant restore/reprovision generation integration with existing provisioning.
- Treatment of unpublish, delete, domain detach and tenant decommission.
- Historical revision rollback/reactivation policy.
- Final depth, node, dependency, payload and batch limits after profiling.
- Retention and archival period for outbox and audit evidence.

These decisions must reuse existing EAOS provisioning, identity, database-access, audit and platform persistence boundaries. Do not create a second tenant-resolution or catalogue subsystem.

## 17. Owner-approved decisions

### OR-13.2 — Immutable revision manifest — APPROVED
The normalized, server-generated render manifest is embedded in the immutable ContentRevision snapshot for v1. It contains exact direct and transitive Block/Element AssetId/VersionId pins and the deterministic expanded composition required for rendering. The manifest is generated and validated server-side; it is data-only and does not introduce executable catalogue content. The revision and manifest are committed within the tenant database transaction.

### OR-13.3 — Reference registry, reservations and transactional outbox — APPROVED
SaaSManagementDB owns the platform-wide reference registry and per-VersionId publication reservation/retirement serialization authority. Each tenant Studio database owns a transactional outbox written atomically with its publication pointer transition. The dispatcher delivers at-least-once full-state events; platform processing is idempotent and sequence-aware. Periodic authoritative full reconciliation repairs the registry projection from tenant published pointers and immutable manifests. No distributed transaction is introduced.

**Mandatory race protection:** A publication must reserve every exact VersionId in its complete transitive dependency closure before the tenant published pointer can become active. Reservation acquisition and retirement-gate acquisition serialize in SaaSManagementDB for each exact VersionId. If reservation wins, retirement must wait or fail while it remains unresolved; if retirement gate wins, publication reservation is rejected. Multi-version reservations are all-or-nothing and use deterministic lock ordering. The reservation must remain unresolved until publication outcome is authoritatively activated or safely released/recovered. This protocol is mandatory for every publication and cannot be bypassed by an outbox retry or reconciliation shortcut.

### OR-13.4 — Fail-closed retirement safety — APPROVED
Retirement is denied or remains PendingSafetyCheck whenever any registered tenant/application inventory is stale, incomplete, unreachable, restored but unreconciled, or has unresolved events/reservations; whenever freshness, sequence, checksum or source completeness cannot be proven; or whenever an active published reference exists in the direct or transitive dependency closure. Retirement is permitted only after complete fresh authoritative evidence proves no active published revision or unresolved reservation references the exact version. Missing data is never interpreted as zero references.

These approvals settle OR-13.2, OR-13.3 and OR-13.4. Physical schema/index design, operational SLA values, retry/lease timings and final bounded payload/dependency limits remain implementation design details; they do not weaken or make optional the approved reservation, reconciliation or fail-closed requirements.

## 18. Implementation boundary and completion record

- This document defines the Owner-approved consistency protocol. The Owner separately authorized implementation on 2026-12-24; see Stage 2.18.
- No source code, tests, SQL schema, migrations, dependencies, APIs or runtime behavior were changed.
- No tests/builds were run.
- No new branch was created.
- The design preserves separate tenant/platform database transaction boundaries.
- The design includes transitive multi-level Block dependencies under approved OR-13.1B.
- OR-13.2, OR-13.3 and OR-13.4 are Owner-approved and formally recorded; separate implementation authorization was granted on 2026-12-24.
- The publication reservation protocol is mandatory and retained as the serialization barrier against publication-versus-retirement races.
- Implementation is in progress under Stage 2.18 and remains incomplete pending verification and Owner review.

**Stage 2.16 outcome:** Cross-database reference registry, transactional outbox, mandatory publication reservations, authoritative reconciliation and fail-closed retirement safety approved by Owner. Implementation authorization was granted on 2026-12-24; execution is tracked in Stage 2.18.
