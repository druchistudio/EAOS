## Document control

| Field | Value |
|---|---|
| Document ID | DTS-132 |
| Title | Configuration Serialization and Effective-Value Resolution |
| Version | 0.1 |
| Status | Draft — technical review required |
| Architecture baseline | EAOS v1.2 |
| Batch | C — Database, ORM and migration architecture |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan. It is a specification proposal, not an implementation instruction. Where a provider, tool, topology, algorithm or policy remains undecided, this document records the decision rather than silently selecting it.

## 1. Purpose
Define canonical serialization, validation, precedence and runtime resolution for platform/product/tenant configuration.

## 2. Scope and exclusions
Value serialization, type validation, defaults, inheritance/override precedence, cache invalidation and compatibility. Excludes physical schema (DTS-131) and secrets management (DTS-228).

## 3. Normative architecture constraints
- Configuration ownership and scope are explicit.
- Tenant overrides cannot change protected platform security invariants.
- Configuration must be validated against a declared schema/version.
- Sensitive values are resolved through secret references and never emitted to ordinary clients/logs.

## 4. Requirements
| Requirement ID | Requirement | Priority |
|---|---|---|
| DTS132-FR-001 | Every configuration key shall declare a value type and schema/version contract. | Must |
| DTS132-FR-002 | Serialization shall be deterministic and safely parseable. | Must |
| DTS132-FR-003 | Effective-value resolution shall use a documented precedence model. | Must |
| DTS132-FR-004 | Protected settings shall not be overridden by a lower-trust scope. | Must |
| DTS132-FR-005 | Invalid or incompatible values shall fail validation with a safe diagnostic. | Must |
| DTS132-FR-006 | Configuration cache entries shall be invalidated when source versions change. | Must |
| DTS132-FR-007 | Secret references shall be resolved only by authorized server-side components. | Must |
| DTS132-FR-008 | Configuration schema evolution shall support explicit version conversion or rejection. | Must |

## 5. Proposed design and contracts
### 5.1 Resolution model
Proposed candidate layers: platform defaults → product defaults → tenant configuration → explicitly authorized runtime override. The precedence order and which keys may be overridden must be approved per configuration class; it is not universally assumed by this draft.

### 5.2 Typed contract
Each key declares stable key, owner/scope, type, schema version, default policy, allowed override scopes, validation constraints, sensitivity classification and compatibility policy.

### 5.3 Serialization
Select a canonical format and rules for numbers, dates/times, decimals, null, arrays, objects, Unicode and unknown fields. Parsing must enforce size/depth limits and reject unsafe polymorphic type activation.

### 5.4 Cache behavior
Cache keys include full ownership scope and configuration version. Invalidation must be reliable across application instances; stale security-sensitive configuration must fail closed or use a bounded freshness policy approved by security.

## 6. Data, consistency and lifecycle considerations
Persist schema version and serialization format. Define migration/conversion for old values. Distinguish absent, explicit null, empty and defaulted values.

## 7. Security and privacy
Prevent configuration injection, unsafe deserialization, secret disclosure, privilege escalation through tenant override and cross-tenant cache contamination.

## 8. Failure handling and operations
Expose invalid-key counts, parse failures, stale-cache age, resolution latency and secret resolution errors. Do not include sensitive values in telemetry.

## 9. Testing and verification
Test deterministic serialization, malformed payloads, precedence, forbidden overrides, schema conversion, cache invalidation across nodes, tenant cache isolation and secret redaction.

## 10. Dependencies
Upstream: DTS-131. Coordination: DTS-116–123, DTS-228, DTS-229, DTS-236, DTS-237–239.

## 11. Open decisions
- OD-132-01: Approve precedence and override policy by configuration category.
- OD-132-02: Select canonical serialization format and compatibility rules.
- OD-132-03: Define cache invalidation transport and maximum staleness.
- OD-132-04: Define behavior for invalid values: reject update, fallback to default or disable feature.

## 12. Acceptance criteria
- The DTS-132 scope and ownership boundaries are explicit.
- Requirements are traceable and testable.
- Contracts and failure/security behavior are documented.
- Provider/tool/policy choices that remain undecided are captured as open decisions.
- Dependencies with adjacent DTS documents are reconciled.
- No implementation authorization is implied.

## 13. Implementation boundary and approval
No code, database, schema, migration, infrastructure or deployment change is authorized by this draft. Resolve the listed decisions, complete cross-document review and obtain the required owner approval before implementation.
