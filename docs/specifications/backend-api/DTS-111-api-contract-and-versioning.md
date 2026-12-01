# Document control

| Field | Value |
|---|---|
| Document ID | DTS-111 |
| Title | API Contract and Versioning |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Specification batch | A — Backend, API and module contracts |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan v1.2. It does not reverse approved decisions or authorize repository changes, code creation, dependency installation, infrastructure setup, or implementation. Any detail marked **Proposed** or **Open decision** requires owner approval before implementation.


## 1. Purpose

Define the external and internal HTTP API contract conventions for EAOS, including versioning, resource semantics, compatibility, documentation and lifecycle management.

## 2. Scope

Includes versioned REST APIs, route/version conventions, request and response contract governance, OpenAPI publication, compatibility rules, deprecation and consumer expectations. Detailed error payloads are owned by DTS-112; request processing and validation are DTS-113; webhook contracts are DTS-114.

## 3. Approved baseline

- API style: versioned REST.
- API documentation direction: OpenAPI.
- Backend: ASP.NET Core / .NET 10.
- One modular-monolith backend initially; API versioning does not imply separate services.
- SMP remains a separate application/security boundary.
- API consumers include web clients, desktop/mobile clients, SDK/CLI, integrations and internal platform modules as applicable.
- Exact API versioning library and package versions are not selected by this specification.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS111-FR-001 | Public APIs shall expose an explicit, discoverable contract version. | Must |
| DTS111-FR-002 | The versioning strategy shall be consistent across products and hosts, with documented exceptions only. | Must |
| DTS111-FR-003 | Breaking changes shall require a new major API contract version or an explicitly approved equivalent version transition. | Must |
| DTS111-FR-004 | Non-breaking additive changes shall preserve existing consumer behavior. | Must |
| DTS111-FR-005 | Every public endpoint shall have an OpenAPI contract generated from the same authoritative API definitions used by the application. | Must |
| DTS111-FR-006 | OpenAPI documents shall identify API version, host/product boundary, authentication expectations and supported operations. | Must |
| DTS111-FR-007 | Internal module contracts shall be distinguished from public client-facing API contracts. | Must |
| DTS111-FR-008 | SMP endpoints shall be separated from tenant application API security and routing boundaries. | Must |
| DTS111-FR-009 | API contracts shall define request/response schemas, required headers, status outcomes, authorization requirements and idempotency behavior where relevant. | Must |
| DTS111-FR-010 | Deprecated APIs shall have an announced lifecycle and migration guidance. | Must |
| DTS111-FR-011 | Unsupported versions shall fail explicitly and observably; they shall not silently route to a different contract. | Must |
| DTS111-FR-012 | Contract changes shall be reviewed for web, desktop, mobile, SDK, CLI and integration compatibility. | Must |
| DTS111-FR-013 | API pagination, filtering, sorting and concurrency semantics shall be consistent where applicable. | Should |
| DTS111-FR-014 | API documentation shall not expose internal-only endpoints or sensitive schema details to unauthorized audiences. | Must |

## 5. Versioning model

**Proposed for review:** Use an explicit major version in the public route namespace (for example, `/api/v1/...`). This is a proposal, not an approved final route template. Header-based or media-type versioning should not be mixed into the same API surface without an approved rationale.

Versioning rules:
- A major version represents a compatibility boundary.
- Adding an optional response field is normally non-breaking only if clients are required to tolerate unknown fields.
- Adding a required request field, changing field meaning/type, removing fields, changing authorization semantics or changing status/error behavior may be breaking.
- Enum expansion can break strict clients; enum compatibility must be explicitly considered.
- A security correction may require immediate behavior change; document it as a security exception with impact analysis.
- API version and application/plugin version are distinct identifiers.

## 6. Contract design conventions

Resource endpoints should use consistent resource naming and HTTP semantics. Use standard HTTP methods and status codes according to operation semantics. Avoid exposing database table names or ORM models as public contracts. Public DTOs are contract types and must not be coupled to persistence entities.

Each operation must document:
- Stable operation identifier.
- HTTP method and route.
- API version.
- Purpose and resource semantics.
- Authentication and authorization requirements.
- Tenant/product context requirements.
- Request schema and validation constraints.
- Success response schema and status.
- Error outcomes by reference to DTS-112.
- Pagination/filter/sort semantics, if supported.
- Idempotency and concurrency behavior, if applicable.
- Rate/usage constraints, if applicable.
- Audit expectations for sensitive operations.

## 7. API host and boundary model

The API contract must distinguish:
- Tenant application APIs.
- SMP employee/administrative APIs.
- Health/readiness/diagnostic endpoints.
- Integration/webhook ingress endpoints.
- Internal-only module communication contracts.

The existence of a route must never be treated as authorization. Tenant/product context must be resolved and validated by the security/context pipeline. Authorization remains enforced server-side for every operation.

## 8. OpenAPI governance

- Generate versioned OpenAPI documents per public API boundary.
- Validate that every exposed operation has an operation ID, summaries, schemas and security declarations.
- Avoid duplicate operation IDs and ambiguous schema names.
- Apply audience filtering to internal or privileged endpoints.
- Publish documentation only through an approved access policy.
- Keep generated contracts reproducible and reviewable.
- Contract diffs must be part of change review.

## 9. Compatibility and deprecation lifecycle

Proposed lifecycle:
1. Active.
2. Deprecated with migration guidance and target retirement policy.
3. Retired/unsupported.

The exact minimum support window, notice period and retirement policy are **Open decision OD-111-01**. Clients must be able to detect unsupported versions and receive a stable error contract.

## 10. Security and privacy

- TLS is required for network APIs outside explicitly approved local loopback scenarios.
- Never trust client-supplied tenant/product identifiers without server-side resolution and authorization.
- Do not expose internal exception details, secrets or sensitive identifiers.
- Enforce request size, content type and operation-specific limits.
- Apply authentication and authorization according to the owning security domain.
- SMP APIs must not accept tenant credentials as SMP employee identity.
- API responses must not reveal whether inaccessible cross-tenant records exist unless explicitly authorized.

## 11. Testing

- OpenAPI schema validation and linting.
- Consumer/provider contract tests.
- Backward-compatibility tests for supported versions.
- Route/version selection tests.
- Authentication and authorization tests for each API boundary.
- Serialization tests for dates, decimals, enums, nullability and paging.
- Negative tests for unsupported versions and malformed requests.
- Security tests for tenant-context spoofing and over-posting.

## 12. Acceptance criteria

1. One versioning convention is approved and applied consistently.
2. Public and internal contracts are distinguishable.
3. OpenAPI documents are complete, versioned and access-controlled.
4. Breaking/non-breaking change rules are documented.
5. Deprecation and retirement policy is approved.
6. SMP and tenant API boundaries remain separate.

## 13. Dependencies

- Upstream: architecture v1.2; repository and technology decisions.
- Coordination: DTS-110, DTS-112, DTS-113, DTS-114, DTS-116–123.
- Downstream: API consumers, SDK/CLI and integrations.

## 14. Open decisions

- **OD-111-01:** API deprecation notice and minimum support windows.
- **OD-111-02:** Confirm route-segment versioning as the standard.
- **OD-111-03:** Define public, partner, tenant-admin and internal OpenAPI audiences and publication access.
- **OD-111-04:** Define standard pagination, filtering, sorting and concurrency conventions or delegate their detailed contracts to shared API standards.
- **OD-111-05:** Select API contract linting and compatibility tooling; exact versions must be validated later.

## 15. Implementation boundary

No routes, controllers, DTOs, OpenAPI files, middleware or packages are to be created under this draft alone.

## 16. Owner review

Technical review, security review, open-decision resolution, owner approval and baseline status: Pending.
