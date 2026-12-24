# DruChi Elements — Stage 2.13 Owner Decision Record

**Decision record:** EAOS-DRUCHI-ELEMENTS-OWNER-DECISION-003  
**Version:** 1.0  
**Decision status:** OR-13.1A and OR-13.1B approved by Owner  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Decision basis:** Stage 2.13 Block/Element composition design, Stage 2.15 tenant composition specification, and explicit Owner confirmation in the Stage 2 discussion  
**Recorded:** 2026-12-24

## 1. Approved decisions

| Decision | Subject | Owner decision |
|---|---|---|
| OR-13.1A | Canonical Block ownership | **Approved:** Canonical Block definitions and immutable versions are platform-owned. Tenant databases own Block placements/instances and only the overrides explicitly allowed by the pinned contract. |
| OR-13.1B | Nested Block composition | **Approved:** Multiple levels of nested Blocks are supported in v1, with strict depth constraints, cycle prevention and bounded expansion. |

## 2. Binding architecture requirements

### 2.1 Ownership and identity
- Canonical Block and Element definitions remain in the existing platform Admin Experience catalogue in SaaSManagementDB.
- Tenant Studio databases store website composition, Block instance identities, placement/order/visibility and permitted tenant overrides.
- A placed Block always pins its immutable `AssetId` and `VersionId`.
- A tenant cannot change canonical child references, slot identity, export/adapter binding, compatibility metadata or any other non-overridable definition field.
- The same Block version may be placed more than once. Each placement has a distinct instance identity and path.

### 2.2 Multi-level nesting
- A Block version may declare slots containing either an Element version or another Block version.
- Nested Block versions may themselves contain nested Blocks, recursively, subject to the enforced depth and expansion limits.
- Every slot declares permitted child asset types and applicable compatibility constraints.
- Every dependency is pinned to an exact immutable version. Floating/latest references are prohibited.
- Required and optional slot semantics are enforced at every level.

### 2.3 Depth, cycles and bounded expansion
- The dependency graph must be acyclic. Direct and indirect cycles are rejected.
- Validation and resolution must track the active traversal path for cycle detection.
- Dependency inventory may deduplicate by exact AssetId/VersionId, but rendering/placement expansion must preserve distinct instance paths.
- Maximum Block nesting depth is configurable per platform policy. Proposed initial default: 8 Block levels; hard platform ceiling: 16. The effective value may be lower but must never exceed the hard ceiling.
- Enforce independent limits for child count, expanded node count, dependency count, traversal work, batch size and manifest bytes.
- Limits must be checked before unbounded recursive expansion or persistence.
- Error responses identify the failing composition path and reference without disclosing cross-tenant catalogue data.

### 2.4 Versioning, validation and rendering
- A published Block version is immutable.
- A change to any child Block/Element dependency requires publishing a new parent Block version with exact new pins.
- Block publication validates the full transitive dependency graph, slot contracts, property defaults, compatibility, scope, checksums, cycle freedom and depth/size limits.
- Tenant revision preparation repeats validation against the exact pinned versions.
- Immutable ContentRevision manifests contain the complete resolved composition tree and dependency closure.
- Public rendering uses the stored immutable manifest and a static source-controlled export/adapter allowlist; it does not recursively query mutable catalogue records at request time.

### 2.5 Retirement
- Direct and transitive references must be represented in the reference inventory.
- A Block version cannot be retired while any active published revision depends on it directly or through another Block.
- Retirement must fail closed when reference inventory completeness or reconciliation status is unknown.

## 3. Decision boundaries

This approval resolves OR-13.1A and OR-13.1B only.

It does **not** approve:
- OR-13.2 — normalized render manifest persisted in immutable ContentRevision;
- OR-13.3 — platform reference registry and tenant outbox/reconciliation protocol;
- OR-13.4 — global stale/incomplete reconciliation as a retirement blocker;
- specific physical tables, API routes, migration design or final numeric limits;
- source-code, schema, test, dependency or runtime implementation.

Those items remain subject to separate Owner decisions and explicit implementation authorization.

## 4. Superseded recommendation

The former Stage 2.13 recommendation to prohibit BlockVersion → BlockVersion nesting in v1 is superseded. The approved v1 model supports multiple nesting levels with the controls in this record.

## 5. Repository controls

- Continue on `EAOS-DruChi-Studio-Stage-2`.
- Do not create a branch.
- This record is documentation-only.
- No EAOS Core, shared UI, shared engine, source, test, database or runtime changes are authorized by this decision record.

**Owner decision:** OR-13.1A and OR-13.1B approved.
