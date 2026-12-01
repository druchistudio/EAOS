# Document control

| Field | Value |
|---|---|
| Document ID | DTS-110 |
| Title | Backend Composition and Module Registration |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Specification batch | A — Backend, API and module contracts |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan v1.2. It does not reverse approved decisions or authorize repository changes, code creation, dependency installation, infrastructure setup, or implementation. Any detail marked **Proposed** or **Open decision** requires owner approval before implementation.


## 1. Purpose

Define how the EAOS server-side application is composed from platform capabilities and product modules, how modules are discovered and registered, and how dependency boundaries are enforced within the approved modular-monolith deployment model.

## 2. Scope

**In scope**
- Host composition and startup responsibilities.
- Logical module boundaries and registration lifecycle.
- Module descriptors, dependencies and capability registration.
- Startup validation, ordering, failure behavior and diagnostics.
- Separation of platform kernel, runtime, product modules and SaaS Management Platform (SMP).

**Out of scope**
- Physical project scaffolding and exact source files.
- Plugin package format, signing, sandboxing and third-party execution (DTS-161–169).
- Product metadata schema and publishing lifecycle (DTS-170–176).
- ORM, database provider and migration implementation (DTS-124–133).
- Deployment topology and CI/CD implementation (DTS-232–236).

## 3. Authority and baseline constraints

1. EAOS is a plugin-first, metadata-driven enterprise application platform.
2. Initial backend deployment is a modular monolith. Logical modules do not imply separate services or independently deployed processes.
3. Backend direction is ASP.NET Core / .NET 10.
4. The approved repository baseline defines one root .NET solution and explicit backend project boundaries.
5. SMP is a separate application/security boundary. Its data and identity must remain isolated from tenant product data and identity.
6. Product plugins are separate from the platform kernel/runtime. First-party compiled plugin modules are the initial direction; third-party plugin execution is governed by the plugin specifications.
7. Do not invent exact package versions, project paths beyond the approved repository structure, or unapproved module implementation details.

## 4. Terminology

- **Host:** Executable application entry point that configures the process and composes modules.
- **Platform kernel:** Cross-product foundational capabilities and contracts.
- **Runtime:** Executes metadata-driven product behavior and coordinates registered capabilities.
- **Module:** A bounded logical capability with explicit contracts, dependencies and registration.
- **Product module:** A capability belonging to a product domain, not a new deployable service by default.
- **Module descriptor:** Declarative identity and compatibility information used during composition.

## 5. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS110-FR-001 | The server shall start through an explicit host composition process. | Must |
| DTS110-FR-002 | Module registration shall be explicit and deterministic; assembly scanning must not silently activate arbitrary modules. | Must |
| DTS110-FR-003 | Each module shall declare a stable module identifier, version, ownership/boundary, required dependencies and provided capabilities. | Must |
| DTS110-FR-004 | Composition shall validate missing dependencies, incompatible versions, duplicate identifiers and dependency cycles before the application accepts traffic. | Must |
| DTS110-FR-005 | Modules shall depend on approved contracts rather than reaching into another module's internal implementation. | Must |
| DTS110-FR-006 | The platform shall distinguish platform services, product-domain modules, runtime services and SMP services. | Must |
| DTS110-FR-007 | SMP composition shall preserve its separate application and security boundary. | Must |
| DTS110-FR-008 | Startup diagnostics shall identify the module and validation stage responsible for a composition failure without exposing secrets. | Must |
| DTS110-FR-009 | Module initialization shall be idempotent within a single host startup attempt where practical; repeated registration shall be rejected or safely deduplicated by a defined rule. | Must |
| DTS110-FR-010 | Module registration shall not itself grant tenant, user, plugin or data permissions. | Must |
| DTS110-FR-011 | Module lifecycle shall support orderly startup and shutdown with bounded cancellation and cleanup. | Should |
| DTS110-FR-012 | The composition model shall support test hosts that register only the modules required by a test. | Should |

## 6. Logical composition model

```text
Process / Host
  ├─ Host configuration and environment
  ├─ Cross-cutting infrastructure adapters
  ├─ Platform contracts and kernel capabilities
  ├─ EAOS runtime
  ├─ Product-domain module set
  └─ API / background-work entry points

Separate host boundary:
SMP Host
  ├─ SMP application services
  ├─ SMP employee identity/security
  └─ SaaSManagementDB access
```

This is a logical model, not a final process count or physical project diagram. The approved architecture requires SMP's separate security boundary; whether it uses a distinct process/deployment unit in every environment must be reconciled with the approved host topology before implementation.

## 7. Proposed module descriptor

The following is a conceptual contract, not a finalized serialized schema:

| Property | Meaning |
|---|---|
| `moduleId` | Stable, globally unique module identity |
| `displayName` | Human-readable name |
| `moduleVersion` | Module contract/version |
| `minimumPlatformVersion` | Minimum compatible platform contract |
| `dependencies` | Required module IDs and accepted version ranges |
| `capabilities` | Explicit service/endpoint/job contributions |
| `owner` | Platform, product or plugin ownership |
| `lifecycle` | Startup and shutdown participation |
| `configurationSchema` | Reference to validated configuration contract |

The exact schema, version-range grammar and compatibility policy are open decisions coordinated with plugin and product-composition specifications.

## 8. Composition lifecycle

1. Load host-level configuration and environment.
2. Construct the approved module catalog for that host.
3. Validate identifiers, versions, dependencies and boundary constraints.
4. Build a deterministic dependency graph.
5. Register contracts and infrastructure adapters.
6. Invoke module configuration/registration hooks in dependency order.
7. Validate required capabilities and route/job registrations.
8. Complete host startup and begin accepting requests.
9. On shutdown, stop accepting new work, cancel/drain supported work, and invoke module shutdown in reverse dependency order.

A failed mandatory validation prevents the host from becoming ready. The system must not continue in a partially composed state unless an explicitly approved optional-module policy permits it.

## 9. Dependency and boundary rules

- Dependencies flow inward toward stable contracts; modules must not reference another module's private persistence or implementation types.
- Shared contracts must not become a dumping ground for domain logic.
- Product-specific behavior belongs to its product boundary.
- Runtime orchestration must not bypass module contracts.
- No module may switch tenant context or security principal implicitly.
- Cross-module calls must preserve the active tenant/product context and authorization requirements.
- SMP services must not be registered into tenant application composition in a way that merges their identity or data boundary.

## 10. Configuration and secrets

Configuration must be validated at startup according to its owning subsystem. Secret values must be obtained through the approved secrets mechanism and must never be included in descriptors, diagnostics, health output or exception text. Exact configuration layering and secret-provider design are coordinated with DTS-131–132 and DTS-228.

## 11. Failure model

| Condition | Required behavior |
|---|---|
| Duplicate module ID | Fail composition with actionable diagnostic |
| Missing required dependency | Fail composition |
| Dependency cycle | Fail composition and report cycle |
| Unsupported module/platform version | Fail composition unless an approved optional compatibility policy applies |
| Optional capability unavailable | Mark capability unavailable; do not advertise it as active |
| Module initialization failure | Abort readiness; perform bounded cleanup |
| Shutdown timeout | Record failure and continue controlled process termination |

## 12. Observability

Record structured events for composition start, validation, module registration, initialization, readiness, shutdown and failure. Include correlation/trace identifiers and module IDs. Do not log secrets, credentials, connection strings or tenant data. Metrics should include composition duration, module initialization duration and failure counts.

## 13. Testing and verification

- Unit tests for descriptor validation and dependency graph ordering.
- Tests for missing dependencies, cycles, duplicates and incompatible versions.
- Contract tests proving modules consume public contracts only.
- Host-composition tests for valid and invalid module sets.
- Boundary tests proving SMP and tenant composition do not share identity/data services.
- Startup/shutdown tests including cancellation and initialization failure.
- Architecture tests for prohibited dependency direction.

## 14. Acceptance criteria

1. A deterministic composition contract is documented.
2. All mandatory validation failures prevent readiness.
3. Module boundaries and dependency direction are testable.
4. SMP isolation is preserved.
5. No unapproved service extraction or arbitrary plugin execution is introduced.
6. Open decisions below are resolved or explicitly deferred with owner approval.

## 15. Dependencies

- Upstream: approved architecture v1.2; REPO-001–REPO-024.
- Coordination: DTS-111, DTS-113, DTS-114, DTS-115.
- Downstream: product composition/runtime (DTS-170–176), plugin lifecycle (DTS-161–169), deployment topology (DTS-232).

## 16. Open decisions requiring owner/technical approval

- **OD-110-01:** Confirm host/process topology for tenant application host and SMP host across deployment environments.
- **OD-110-02:** Approve the module descriptor schema and version compatibility grammar.
- **OD-110-03:** Define which module capabilities are mandatory versus optional at startup.
- **OD-110-04:** Approve the exact module lifecycle hook contract and shutdown timeout policy.
- **OD-110-05:** Confirm whether module registration is entirely code-defined initially or may also be metadata-driven; third-party dynamic loading remains governed by plugin specifications.

## 17. Implementation boundary

This document specifies behavior only. It does not authorize creating hosts, projects, interfaces, module registries, package references or source files.

## 18. Owner review

| Review item | Status |
|---|---|
| Technical review | Pending |
| Security/boundary review | Pending |
| Owner decision on open items | Pending |
| Owner approval | Pending |
| Baseline status | Not baselined |
