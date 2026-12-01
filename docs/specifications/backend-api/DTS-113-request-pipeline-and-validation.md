# Document control

| Field | Value |
|---|---|
| Document ID | DTS-113 |
| Title | Request Pipeline and Validation |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Specification batch | A — Backend, API and module contracts |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan v1.2. It does not reverse approved decisions or authorize repository changes, code creation, dependency installation, infrastructure setup, or implementation. Any detail marked **Proposed** or **Open decision** requires owner approval before implementation.


## 1. Purpose

Define the ordered server request-processing pipeline and validation responsibilities for EAOS APIs, ensuring consistent context resolution, authentication, authorization, input validation, execution, error handling and observability.

## 2. Scope

Covers HTTP request lifecycle, middleware/filter responsibilities, tenant/product context, authentication/authorization integration points, input validation, exception translation, request limits and cancellation. Detailed identity protocols and permission evaluation belong to DTS-116–123.

## 3. Baseline constraints

- ASP.NET Core / .NET 10 backend direction.
- Versioned REST APIs and OpenAPI.
- Modular monolith initially.
- SMP is a separate security boundary from tenant applications.
- Tenant/product context and authorization must be enforced server-side.
- Entity, record and field-level authorization are required by the broader architecture.
- API error shape is owned by DTS-112.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS113-FR-001 | The request pipeline shall have a documented and deterministic execution order. | Must |
| DTS113-FR-002 | Correlation/trace context shall be established early enough to cover failures in later stages. | Must |
| DTS113-FR-003 | Request size, content type, parsing and protocol constraints shall be enforced before business execution. | Must |
| DTS113-FR-004 | Authentication shall establish a trusted principal before protected authorization decisions. | Must |
| DTS113-FR-005 | Tenant/product context shall be resolved and validated from trusted server-side context; client claims alone shall not grant context. | Must |
| DTS113-FR-006 | Authorization shall be evaluated before protected data or business operations are performed. | Must |
| DTS113-FR-007 | Input validation shall be separate from authorization and domain/business-rule validation. | Must |
| DTS113-FR-008 | Domain invariants shall be enforced by the owning domain operation even if equivalent client-side validation exists. | Must |
| DTS113-FR-009 | Exceptions shall be translated into the standard error contract without leaking internals. | Must |
| DTS113-FR-010 | Cancellation and request deadlines shall propagate to downstream operations where supported. | Must |
| DTS113-FR-011 | The pipeline shall support idempotency enforcement for operations whose contracts require it. | Must |
| DTS113-FR-012 | Sensitive request/response fields shall be redacted from logs and diagnostics. | Must |
| DTS113-FR-013 | The pipeline shall support API rate/abuse controls according to host and operation policy. | Should |
| DTS113-FR-014 | SMP requests shall use SMP-specific authentication, context and authorization services. | Must |
| DTS113-FR-015 | Pipeline behavior shall be testable without requiring a production database or external services. | Should |

## 5. Proposed logical pipeline

The following order is a proposed baseline for technical review. Framework-specific ordering must be validated against the selected hosting and authentication design.

```text
Inbound request
  1. Trusted proxy / transport validation
  2. Request correlation and tracing
  3. Global request limits and content-type checks
  4. Exception boundary
  5. Routing and API version selection
  6. Authentication
  7. Tenant/product or SMP context resolution
  8. Authorization
  9. Endpoint-level request binding and structural validation
 10. Idempotency / concurrency preconditions where required
 11. Application/domain operation
 12. Response mapping and serialization
 13. Audit and telemetry completion
Outbound response
```

The precise placement of exception handling, routing, rate limiting, authentication and endpoint filters is a framework-level design item. Do not treat the diagram as a final middleware registration sequence until validated.

## 6. Validation layers

| Layer | Responsibility | Authority |
|---|---|---|
| Transport/protocol | Size, content type, encoding, malformed payload | API boundary |
| Structural | Required members, types, ranges, format, collection limits | Request contract |
| Authorization | Whether caller may perform operation/access resource | Security policy |
| Domain | Business invariants and state transitions | Owning domain |
| Persistence/concurrency | Uniqueness, referential integrity, concurrency | Data/domain boundary |

Client validation is a usability aid only. It cannot replace server validation or authorization. Validation rules must not be duplicated with conflicting semantics across layers.

## 7. Context resolution

- Resolve the security domain first: SMP or tenant application host.
- Resolve tenant and product context using trusted identity/session and routing information.
- Validate that the authenticated principal is permitted to enter the resolved context.
- Bind context to the request scope and make it immutable for the request lifetime.
- Reject ambiguous, missing or contradictory context.
- Never allow a request to change tenant context midway through a business operation.
- Background jobs must establish their own explicit execution context; they must not inherit an ambient HTTP principal.

The exact claims, headers, host mapping and tenant resolution algorithm are specified in DTS-117 and must be reconciled here.

## 8. Authorization placement

Authorization must be checked before protected data is loaded where possible, and rechecked at the owning operation boundary where required to prevent bypass through internal calls. Resource/record authorization must not be inferred from menu visibility or route obscurity. Field-level restrictions must be applied to both input binding and output projection.

## 9. Idempotency and concurrency

Operations that may be retried by clients, webhooks or background processes must declare whether they are idempotent. For non-idempotent commands requiring retry safety, the contract must define an idempotency key scope, retention, request fingerprint, replay behavior and concurrency policy. Exact storage and expiry are open and coordinated with DTS-114, DTS-145 and database specifications.

Optimistic concurrency behavior and response mapping must be aligned with the data-access and API contracts before implementation.

## 10. Exception handling

- Translate known protocol, validation, authorization, conflict and domain exceptions to approved error codes.
- Treat unknown exceptions as internal failures.
- Preserve the original exception in protected telemetry.
- Never return raw exception messages to clients.
- Avoid swallowing cancellation.
- Do not retry non-idempotent operations automatically unless the operation contract explicitly permits it.

## 11. Request limits and abuse controls

Define configurable limits for body size, collection size, execution duration and request rate. Values must be based on workload analysis and approved product/API policy; this draft does not invent numeric limits. Limits must be observable and return the standard error model.

## 12. Audit and observability

Security-sensitive decisions and state-changing operations must produce audit events according to the audit specifications. Operational logs should include trace ID, operation ID, host/security domain, outcome and duration while minimizing personal/business data. Do not log request bodies by default.

## 13. Testing

- Pipeline ordering tests.
- Authentication-before-authorization tests.
- Tenant/product context spoofing and ambiguity tests.
- SMP/tenant boundary tests.
- Structural/domain validation separation tests.
- Field-level input/output authorization tests.
- Cancellation and timeout propagation tests.
- Error translation and redaction tests.
- Idempotency and replay tests.
- Rate/size-limit tests.

## 14. Acceptance criteria

1. The pipeline order and responsibilities are approved.
2. Tenant/product context cannot be spoofed or switched within a request.
3. Authorization precedes protected operations.
4. Domain invariants remain enforced by owning domain logic.
5. Errors conform to DTS-112.
6. Security and operational telemetry is safe and traceable.

## 15. Dependencies

- Upstream: DTS-110, DTS-111, DTS-112.
- Hard coordination: DTS-116–123 for identity/context/authorization.
- Coordination: DTS-114 webhooks, DTS-145 idempotency/outbox, DTS-229 observability.
- Downstream: all API endpoint and application service specifications.

## 16. Open decisions

- **OD-113-01:** Approve exact pipeline ordering and framework extension points.
- **OD-113-02:** Define trusted proxy and forwarded-header policy.
- **OD-113-03:** Define default request/body/collection/time limits by API class.
- **OD-113-04:** Define idempotency key policy and which operation categories require it.
- **OD-113-05:** Define concurrency precondition conventions and their error mapping.
- **OD-113-06:** Confirm how validation rules are represented/shared between metadata-driven forms and domain validation without making metadata the sole authority for business invariants.

## 17. Implementation boundary

This specification does not authorize middleware, filters, validators, endpoint handlers, policies or source-code creation.

## 18. Owner review

Technical review, security review, cross-specification reconciliation, open-decision resolution, owner approval and baseline status: Pending.
