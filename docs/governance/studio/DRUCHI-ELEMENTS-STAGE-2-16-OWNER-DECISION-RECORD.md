# DruChi Elements — Stage 2.16 Owner Decision Record

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-16-OWNER-DECISION-RECORD  
**Version:** 1.0  
**Status:** Owner-approved  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Governing specification:** `DRUCHI-ELEMENTS-STAGE-2-16-CROSS-DATABASE-REFERENCE-REGISTRY-OUTBOX-RECONCILIATION-AND-RETIREMENT-SAFETY-SPECIFICATION.md`  
**Decision scope:** OR-13.2, OR-13.3 and OR-13.4  
**Implementation status:** Owner separately authorized implementation on 2026-12-24; execution tracked in Stage 2.18

---

## 1. Owner approval

The Owner explicitly approves **OR-13.2, OR-13.3 and OR-13.4 exactly as specified in Stage 2.16**, with the publication reservation protocol retained as a mandatory protection against publication-versus-retirement races.

These decisions are binding architectural constraints for subsequent DruChi Studio design and implementation. This approval settles the three decision gates; it does not itself authorize source-code, database schema, migration, API, UI, dependency or runtime changes.

## 2. OR-13.2 — Immutable revision manifest

**Decision: APPROVED**

- Generate the normalized render manifest on the server.
- Embed the manifest in the immutable tenant `ContentRevision` snapshot for v1.
- Include exact immutable `AssetId` and `VersionId` pins for every direct and transitive Block/Element dependency.
- Store a deterministic, fully expanded, data-only composition sufficient for public rendering without resolving mutable current catalogue definitions.
- Validate the complete dependency closure, slot contracts, compatibility, cycles, depth and bounded expansion before the revision can be published.
- Commit the revision snapshot and its manifest within the tenant database transaction.
- Do not introduce executable catalogue content or arbitrary runtime imports.

## 3. OR-13.3 — Platform reference registry, mandatory reservations and tenant outbox

**Decision: APPROVED**

- SaaSManagementDB owns the platform-wide reference registry and the reservation/retirement serialization authority for each exact canonical `VersionId`.
- Each tenant Studio database owns its transactional outbox.
- The tenant publication pointer transition and corresponding outbox record are committed atomically in the tenant database.
- Outbox delivery is at-least-once. Platform event processing is idempotent, sequence-aware and based on full desired-state reference sets.
- Periodic authoritative full reconciliation derives registry state from tenant published pointers and immutable revision manifests. Incremental events do not replace full reconciliation.
- Keep tenant and platform transaction boundaries separate. Do not introduce distributed transactions or cross-database foreign keys.

### 3.1 Mandatory publication reservation protocol

The reservation protocol is a **mandatory invariant**, not an optional optimization or a later enhancement.

1. Before a tenant published pointer can become active, publication must reserve every exact `VersionId` in the complete transitive dependency closure.
2. Reservation creation and retirement-gate acquisition must serialize in SaaSManagementDB for each exact `VersionId`. No check-then-act gap is permitted.
3. If reservation wins first, retirement waits or is denied while that reservation is unresolved.
4. If retirement gate wins first, the publication reservation is rejected and the tenant retains its previous published revision.
5. Multi-version reservations are all-or-nothing and use deterministic lock ordering.
6. If any dependency is ineligible or retirement-gated, reject the entire reservation.
7. A reservation remains unresolved until publication outcome is authoritatively activated or safely released/recovered from tenant truth. An unresolved reservation blocks retirement.
8. Retries, dispatcher outages, event replay and reconciliation must not bypass or silently expire unresolved reservations.
9. Abandoned or expired reservations require authoritative recovery; they must never be treated as released solely because a lease elapsed.

This serialization protocol prevents publication and retirement from both succeeding against the same immutable version.

## 4. OR-13.4 — Fail-closed retirement safety

**Decision: APPROVED**

Retirement is denied or remains pending whenever any registered tenant/application inventory is:

- stale or outside the configured freshness SLA;
- incomplete or only partially reconciled;
- unreachable or unable to provide authoritative evidence;
- restored/reprovisioned but not fully reconciled under its current generation;
- affected by sequence gaps, checksum/hash mismatches, unresolved events or unresolved reservations; or
- otherwise unable to prove complete source coverage.

Retirement is also denied while any active published revision or its transitive dependency closure references the exact version.

Retirement may proceed only after complete, fresh, authoritative evidence proves that no active published revision and no unresolved reservation references the version, with the retirement gate held through the final platform lifecycle transaction.

**Missing or unavailable evidence must never be interpreted as zero references.** No manual operational override may bypass incomplete reference evidence under this approval.

## 5. Existing decisions retained

- OR-13.1A remains approved: canonical Block definitions are platform-owned; tenant Block instances and permitted overrides are tenant-owned.
- OR-13.1B remains approved: multiple levels of nested Blocks are supported with strict depth, cycle, typed-slot, immutable-version and transitive-dependency constraints.
- The five Stage 2.11 decisions remain binding.
- Existing tenant/platform database boundaries, trusted tenant resolution, immutable published revision behavior and source-controlled rendering allowlists remain in force.

## 6. Details intentionally left to implementation design

The following remain engineering design details and must not weaken the approved invariants:

- physical SQL tables, indexes, constraints and migration sequencing;
- exact API/service boundaries and event DTO versioning;
- service-to-service authentication and trusted tenant database access;
- freshness SLA, retry/backoff, reservation lease and recovery timings;
- final payload, dependency, node, batch and nesting limits after profiling;
- operational dashboards, retention and archival policy; and
- historical revision rollback/reactivation and tenant decommission procedures.

All choices must reuse existing EAOS provisioning, identity, audit, persistence and tenant-access boundaries.

## 7. Implementation boundary

This record approved the architecture. The Owner separately granted implementation authorization on 2026-12-24.

- Stage 2.17 provides the implementation sequence and Stage 2.18 tracks code changes and verification.
- Implementation must preserve all invariants in this decision record and use the current `EAOS-DruChi-Studio-Stage-2` branch.
- The implementation must include deterministic race tests proving that exactly one of reservation or retirement gate acquisition wins for a given version, plus multi-version atomicity and unresolved-reservation recovery tests.
- Approval of the resulting implementation remains with the Owner after reviewing the committed output and test evidence.

---

**Decision outcome:** OR-13.2, OR-13.3 and OR-13.4 approved exactly as specified in Stage 2.16. The publication reservation protocol remains mandatory. Implementation is authorized separately and is in progress under Stage 2.18; final implementation approval remains with the Owner.
