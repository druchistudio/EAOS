# Document control

| Field | Value |
|---|---|
| Document ID | DTS-114 |
| Title | Integration and Webhook Contracts |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Specification batch | A — Backend, API and module contracts |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan v1.2. It does not reverse approved decisions or authorize repository changes, code creation, dependency installation, infrastructure setup, or implementation. Any detail marked **Proposed** or **Open decision** requires owner approval before implementation.


## 1. Purpose

Define the platform-wide contract for external integrations and webhook delivery/ingress, including registration, authentication, payload governance, delivery guarantees, retry safety, idempotency, observability and tenant isolation.

## 2. Scope

Covers outbound webhook subscriptions and delivery, inbound webhook endpoints, external integration adapters, event contract versioning, signing/verification, retries, replay protection and delivery records. Marketplace distribution and integration framework extensibility are coordinated with DTS-226.

## 3. Baseline constraints

- APIs are versioned REST.
- The backend is a modular monolith initially.
- Tenant/product boundaries and authorization are mandatory.
- Webhook and integration processing must not bypass normal domain authorization or audit controls.
- Exact messaging technology, queue provider and secret store are not selected here.
- Integration execution must be isolated from the request lifecycle where asynchronous delivery is required.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS114-FR-001 | Every integration shall declare its owner, tenant/product scope, capabilities and required permissions. | Must |
| DTS114-FR-002 | Webhook event contracts shall have stable identifiers and explicit schema versions. | Must |
| DTS114-FR-003 | Outbound delivery shall use durable delivery intent so transient process failure does not silently lose an accepted event. | Must |
| DTS114-FR-004 | Delivery shall be at-least-once unless a different guarantee is explicitly proven and approved. | Must |
| DTS114-FR-005 | Consumers shall be able to deduplicate deliveries using a stable event/delivery identifier. | Must |
| DTS114-FR-006 | Webhook requests shall be authenticated and integrity-protected using an approved signing/verification scheme. | Must |
| DTS114-FR-007 | Inbound webhook handlers shall verify authenticity, enforce replay controls and validate payload version before domain processing. | Must |
| DTS114-FR-008 | Webhook delivery shall use bounded retries with backoff and a terminal failure/dead-letter state. | Must |
| DTS114-FR-009 | Manual replay/redelivery shall be permission-controlled and audited. | Must |
| DTS114-FR-010 | Delivery logs shall record status and diagnostics without storing secrets or unnecessary payload data. | Must |
| DTS114-FR-011 | Integration credentials shall be tenant-scoped or platform-scoped according to ownership and stored through the approved secrets mechanism. | Must |
| DTS114-FR-012 | An integration shall not access data outside its granted tenant/product and capability scope. | Must |
| DTS114-FR-013 | Payloads shall be minimized and must not include fields the integration is not authorized to receive. | Must |
| DTS114-FR-014 | Delivery ordering guarantees, if any, shall be explicit; consumers must not assume global ordering. | Must |
| DTS114-FR-015 | Endpoint configuration shall support controlled activation, suspension, rotation and revocation. | Must |
| DTS114-FR-016 | Integration failures shall be observable and shall not corrupt the originating business transaction. | Must |

## 5. Event contract

**Proposed conceptual envelope:**

```json
{
  "eventId": "stable-event-id",
  "eventType": "commerce.product.updated",
  "schemaVersion": "1",
  "occurredAt": "2026-11-22T00:00:00Z",
  "tenantContext": {
    "tenantId": "opaque-tenant-id",
    "productId": "commerce"
  },
  "data": {}
}
```

This envelope is illustrative. The final contract must decide which context identifiers are safe/necessary to expose, event ID generation, timestamp semantics, actor information, correlation and causation identifiers, and payload schema ownership. Do not expose internal database keys or sensitive fields by default.

## 6. Outbound delivery lifecycle

1. A domain operation commits successfully.
2. A durable event/delivery intent is recorded atomically with the state change where the selected data architecture supports that guarantee.
3. A dispatcher claims eligible deliveries.
4. The payload is generated from the versioned event contract and authorization-filtered data.
5. The request is signed and sent over TLS.
6. A response is classified as success, retryable failure or terminal failure.
7. Retryable failures are rescheduled with bounded backoff.
8. Exhausted deliveries enter a dead-letter/terminal state.
9. Authorized operators may inspect and replay according to retention and audit policy.

The atomic outbox implementation is coordinated with DTS-145 and DTS-124–133. This specification requires durable delivery intent but does not choose its physical schema or technology.

## 7. Inbound webhook lifecycle

1. Enforce transport and request-size limits.
2. Resolve the configured endpoint/integration identity.
3. Verify signature/authenticity using the active secret/key version.
4. Validate timestamp/nonce or equivalent replay protections.
5. Validate event type and schema version.
6. Deduplicate using provider event ID and endpoint scope.
7. Persist receipt/processing intent.
8. Return the provider-appropriate acknowledgement.
9. Process asynchronously when required.
10. Record completion/failure and make safe retry/reconciliation possible.

The endpoint must not acknowledge successful business processing if the event has not been durably accepted under the approved contract.

## 8. Delivery and retry policy

- Default delivery guarantee: at-least-once.
- Retry only failures classified as transient.
- Use exponential backoff with jitter as a proposed policy; numeric schedule and maximum attempts require approval.
- Respect provider retry guidance where applicable.
- Prevent unbounded retry loops.
- Support pause/resume and endpoint disablement.
- Do not retry authentication/authorization failures indefinitely.
- Ensure replay does not bypass current endpoint status, credentials, tenant scope or permissions.

## 9. Security

- Use TLS for network delivery.
- Use a cryptographic signature with timestamp/replay protection; exact algorithm and canonicalization are open.
- Store secrets outside application configuration files and source control.
- Support secret rotation with overlap only if explicitly designed and approved.
- Redact secrets from logs and UI.
- Restrict endpoint destinations to mitigate server-side request forgery; destination allow/deny rules and DNS/IP revalidation require a security review.
- Protect against replay, duplicate events, oversized payloads and malicious content.
- Enforce tenant/product isolation for subscription management, payload generation and replay.
- Do not allow a tenant-configured endpoint to target internal control-plane or metadata services.

## 10. Data retention and privacy

Define separate retention for event metadata, delivery attempts, payload snapshots and dead-letter records. Minimize payload persistence; encrypt retained payloads if they contain sensitive data. Exact retention periods, deletion behavior and data residency are open and coordinated with security/privacy policy.

## 11. Observability

Track accepted, dispatched, succeeded, retried, failed, dead-lettered and replayed counts; delivery latency; attempt count; endpoint health; and processing age. Provide trace/correlation identifiers. Avoid payload/secret logging by default.

## 12. Testing

- Signature generation and verification.
- Timestamp/nonce replay rejection.
- Duplicate inbound event handling.
- At-least-once duplicate delivery behavior.
- Retry/backoff and terminal failure transitions.
- Outbox durability and process-crash recovery.
- Tenant isolation and payload field filtering.
- SSRF/destination validation.
- Secret rotation and revocation.
- Manual replay authorization and audit.
- Schema-version compatibility.

## 13. Acceptance criteria

1. Event and webhook contracts are versioned.
2. Delivery intent is durable and retryable.
3. Duplicate delivery is safe for consumers.
4. Inbound requests are authenticated and replay-protected.
5. Tenant isolation and payload minimization are enforced.
6. Retry, dead-letter, replay and retention policies are approved.
7. Delivery is observable without leaking secrets or business data.

## 14. Dependencies

- Upstream: DTS-110–113.
- Hard coordination: DTS-145 transactional outbox/idempotency; DTS-228 secrets/key management; DTS-229 observability.
- Coordination: DTS-124–133 data architecture; DTS-216 AI/tool approvals where AI-triggered integrations are involved; DTS-226 integration framework.
- Downstream: partner and external-system integrations.

## 15. Open decisions

- **OD-114-01:** Select webhook signature algorithm, canonical request format and replay window.
- **OD-114-02:** Approve retry schedule, maximum attempts and terminal failure policy.
- **OD-114-03:** Define payload/event metadata fields and tenant identifiers safe for external exposure.
- **OD-114-04:** Define endpoint destination allow/deny policy and SSRF defenses.
- **OD-114-05:** Define event, delivery-attempt and payload retention periods.
- **OD-114-06:** Define ordering guarantees and partitioning key, if any.
- **OD-114-07:** Define credential rotation and overlapping key acceptance behavior.
- **OD-114-08:** Select durable dispatch mechanism only after outbox/data architecture review.

## 16. Implementation boundary

No webhook endpoint, dispatcher, queue, signing library, integration adapter or database schema is authorized by this draft.

## 17. Owner review

Technical review, security/privacy review, data/reliability review, open-decision resolution, owner approval and baseline status: Pending.
