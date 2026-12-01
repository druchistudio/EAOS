# Document control

| Field | Value |
|---|---|
| Document ID | DTS-112 |
| Title | API Response and Error Model |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Specification batch | A — Backend, API and module contracts |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan v1.2. It does not reverse approved decisions or authorize repository changes, code creation, dependency installation, infrastructure setup, or implementation. Any detail marked **Proposed** or **Open decision** requires owner approval before implementation.


## 1. Purpose

Define a predictable, secure and machine-readable response and error model for EAOS APIs so clients can handle success, validation failures, authorization failures, conflicts, throttling and unexpected failures consistently.

## 2. Scope

Covers success response conventions, error envelope, validation details, correlation identifiers, HTTP status mapping, localization boundaries and information disclosure. Request validation execution is DTS-113; API versioning is DTS-111.

## 3. Baseline constraints

- APIs use versioned REST.
- OpenAPI is the API documentation direction.
- API contracts must remain independent of persistence entities.
- SMP and tenant APIs have separate security boundaries.
- Errors must not leak secrets, stack traces, SQL text, internal topology or inaccessible tenant data.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS112-FR-001 | API errors shall use a consistent machine-readable envelope. | Must |
| DTS112-FR-002 | Every error shall include a stable application error code independent of localized display text. | Must |
| DTS112-FR-003 | Responses shall include a trace/correlation identifier suitable for support diagnostics. | Must |
| DTS112-FR-004 | Validation errors shall identify affected fields using stable contract field paths where safe. | Must |
| DTS112-FR-005 | Error responses shall not expose stack traces, SQL, secrets, internal hostnames or raw exception messages. | Must |
| DTS112-FR-006 | HTTP status codes shall reflect the protocol-level outcome; application codes provide additional specificity. | Must |
| DTS112-FR-007 | Clients shall be able to distinguish authentication, authorization, validation, not-found, conflict, rate-limit and server failures. | Must |
| DTS112-FR-008 | Unexpected errors shall be logged server-side with trace linkage and returned as a generic safe response. | Must |
| DTS112-FR-009 | A batch operation shall report per-item outcomes only where the endpoint contract explicitly defines partial success. | Must |
| DTS112-FR-010 | Error payload schemas shall be documented in OpenAPI and versioned compatibly. | Must |
| DTS112-FR-011 | Client-facing messages may be localized without changing stable error codes. | Should |
| DTS112-FR-012 | Error payloads shall avoid disclosing the existence of records outside the caller's authorization scope. | Must |

## 5. Proposed error envelope

**Proposed contract for review:**

```json
{
  "type": "about:blank",
  "title": "Request validation failed",
  "status": 400,
  "code": "REQUEST_VALIDATION_FAILED",
  "detail": "One or more fields are invalid.",
  "traceId": "00-...",
  "instance": "/api/v1/resource",
  "errors": [
    {
      "field": "name",
      "code": "REQUIRED",
      "message": "Name is required."
    }
  ]
}
```

This example is illustrative only. The final contract must decide whether to align directly with Problem Details for HTTP APIs and which extension members are mandatory. That decision is OD-112-01.

Rules:
- `code` is stable and non-localized.
- `title` and `detail` are safe presentation text, not debugging output.
- `traceId` links the client response to server telemetry.
- `errors` is present only for structured field/operation validation details.
- Do not include raw exception class names or internal stack information.

## 6. HTTP status mapping

| Scenario | Expected status | Notes |
|---|---:|---|
| Successful retrieval | 200 | Response body according to contract |
| Successful creation | 201 | Include resource location where applicable |
| Successful operation with no body | 204 | No response body |
| Malformed request syntax | 400 | Parsing/shape failure |
| Unauthenticated request | 401 | Authentication required/invalid |
| Authenticated but unauthorized | 403 | Or 404 where concealment policy requires |
| Resource unavailable/not visible | 404 | Avoid cross-tenant existence disclosure |
| Method unsupported | 405 | Include protocol-appropriate metadata |
| State/concurrency conflict | 409 | Include safe conflict code |
| Unsupported media type | 415 | Content type mismatch |
| Semantic validation failure | 422 or 400 | **Open decision:** choose one consistent convention |
| Rate limit exceeded | 429 | Include retry guidance when safe |
| Unexpected server failure | 500 | Generic client message; detailed server log |
| Temporarily unavailable | 503 | Retry guidance only when operation semantics permit |

The exact mapping between malformed and semantic validation failures must be finalized consistently with DTS-113 and documented in the API contract.

## 7. Success response conventions

- Return the resource representation requested by the endpoint contract.
- Do not wrap every response in a generic `data` envelope unless an approved API-wide decision requires it.
- Avoid inconsistent response shapes for equivalent operations.
- Use explicit DTOs with stable names and documented nullability.
- Use a consistent pagination envelope for paged collections once approved by DTS-111.
- A successful command that has no representation may return 204.
- Do not return internal database identifiers or fields unless the public contract requires them.

The generic-envelope decision is OD-112-02.

## 8. Validation error structure

Validation output should support:
- Field path.
- Stable validation code.
- Safe human-readable message.
- Optional rejected-value metadata only when it is non-sensitive and useful.

Never echo passwords, tokens, secrets, payment credentials or other sensitive values. For nested collections, field paths must identify the item location without relying on unstable display labels.

## 9. Correlation and diagnostics

- Accept or create a trace identifier according to the approved tracing standard.
- Return a safe trace identifier in both success/error responses only if the owner approves a uniform response header/body policy.
- Log exception details only in protected server telemetry.
- Ensure trace identifiers cannot be used to access logs without authorization.
- Do not put personal or tenant-sensitive data in trace identifiers.

## 10. Localization

Stable codes and field paths are protocol elements. Display messages may be localized by clients or server resource catalogs. Localization must not change code semantics. Locale negotiation and fallback behavior are OD-112-03.

## 11. Security and privacy

- Error text is treated as untrusted output and encoded by clients.
- Avoid reflecting arbitrary request content.
- Do not reveal inaccessible object existence, ownership or tenant membership.
- Redact secrets from logs and error context.
- Ensure errors from SMP and tenant APIs do not cross security domains.

## 12. Testing

- Contract/schema tests for every error class.
- Tests ensuring no stack trace or secret is returned.
- Tests for stable error codes.
- Validation field-path tests for nested objects.
- Cross-tenant resource concealment tests.
- Trace correlation tests.
- Localization tests for unchanged codes.
- Compatibility tests across supported API versions.

## 13. Acceptance criteria

1. Error envelope and stable error-code catalogue are approved.
2. HTTP status mapping is consistent and documented.
3. Validation errors are safe and actionable.
4. Unexpected failures expose no internal details.
5. Trace identifiers connect client errors to protected diagnostics.
6. OpenAPI contracts describe all standard responses.

## 14. Dependencies

- Upstream: DTS-111 API versioning and contract governance.
- Coordination: DTS-113 request pipeline/validation; DTS-116–123 identity and authorization; DTS-229 observability.
- Downstream: all API clients and integrations.

## 15. Open decisions

- **OD-112-01:** Confirm Problem Details alignment and final mandatory/optional members.
- **OD-112-02:** Decide whether success responses use direct resource bodies or a uniform envelope.
- **OD-112-03:** Define locale negotiation and fallback behavior.
- **OD-112-04:** Choose 400 versus 422 for semantic validation failures.
- **OD-112-05:** Define trace identifier propagation/response convention and standard headers.
- **OD-112-06:** Approve stable application error-code ownership and catalogue governance.

## 16. Implementation boundary

No middleware, response wrapper, error catalogue, DTO or localization resource is authorized by this draft.

## 17. Owner review

Technical review, API-consumer review, security review, open-decision resolution, owner approval and baseline status: Pending.
