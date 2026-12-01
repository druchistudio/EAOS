# Document control

| Field | Value |
|---|---|
| Document ID | DTS-115 |
| Title | Background Jobs and Scheduling |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Specification batch | A — Backend, API and module contracts |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority:** This draft elaborates the approved EAOS architecture and Master Plan v1.2. It does not reverse approved decisions or authorize repository changes, code creation, dependency installation, infrastructure setup, or implementation. Any detail marked **Proposed** or **Open decision** requires owner approval before implementation.


## 1. Purpose

Define a reliable and observable background-work model for EAOS, covering job registration, scheduling, execution context, retries, concurrency, cancellation, persistence, tenant isolation and operational controls.

## 2. Scope

Covers platform and product background jobs, recurring schedules, delayed work, job execution lifecycle, tenant-scoped execution, retry policy, idempotency, cancellation and monitoring. Distributed messaging/queue technology and exact scheduler selection are not finalized here.

## 3. Baseline constraints

- Initial backend deployment is a modular monolith.
- Backend direction is ASP.NET Core / .NET 10.
- Background work is a platform capability and must respect product/module boundaries.
- Tenant/product context must be explicit for tenant-scoped work.
- SMP work must use the SMP security/data boundary.
- Webhook dispatch and synchronization may use background execution, but their domain-specific contracts remain authoritative.
- Exact scheduler, broker, cache and persistence technologies require separate approval.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS115-FR-001 | Every job type shall have a stable identifier, owner module, version and execution contract. | Must |
| DTS115-FR-002 | Jobs shall declare whether they are system-wide, product-scoped, tenant-scoped or device-scoped. | Must |
| DTS115-FR-003 | Tenant-scoped jobs shall carry an explicit validated tenant/product context. | Must |
| DTS115-FR-004 | SMP jobs shall execute under SMP-specific service identity and data access boundaries. | Must |
| DTS115-FR-005 | Job execution shall be durable when the business operation requires recovery after process restart. | Must |
| DTS115-FR-006 | Jobs shall support bounded retries and terminal failure handling. | Must |
| DTS115-FR-007 | Retryable jobs shall be idempotent or use an explicit deduplication/concurrency strategy. | Must |
| DTS115-FR-008 | Job handlers shall support cancellation and bounded execution time. | Must |
| DTS115-FR-009 | The system shall prevent uncontrolled concurrent execution of the same logical job where that would violate correctness. | Must |
| DTS115-FR-010 | Recurring schedules shall define time zone, daylight-saving behavior, missed-run policy and overlap policy. | Must |
| DTS115-FR-011 | Job status and execution history shall be observable and permission-controlled. | Must |
| DTS115-FR-012 | Sensitive job payloads and credentials shall not be written to logs. | Must |
| DTS115-FR-013 | Jobs shall be versioned or otherwise compatible with deployments that may overlap during rollout. | Must |
| DTS115-FR-014 | Operators shall be able to pause, resume, cancel or retry eligible jobs under audited permissions. | Should |
| DTS115-FR-015 | Job registration shall be integrated with module composition and validated at startup. | Must |
| DTS115-FR-016 | A job shall not inherit an HTTP request principal or ambient tenant context after the request ends. | Must |

## 5. Job categories

| Category | Example responsibility | Context |
|---|---|---|
| Platform maintenance | Cleanup, reconciliation, health checks | Platform |
| Tenant business processing | Scheduled tenant operations | Tenant + product |
| Integration delivery | Outbound webhook dispatch | Tenant/product or platform |
| Synchronization | Pending synchronization processing | Tenant + device |
| Subscription lifecycle | Renewal/expiry processing | SMP/platform as defined |
| Media processing | Upload transformation/reconciliation | Tenant/product |
| AI processing | Approved asynchronous AI task | Tenant/product and approved AI context |

Examples describe categories, not a committed feature schedule.

## 6. Proposed job contract

A job definition should declare:
- Stable job type ID and version.
- Owning module.
- Context scope.
- Input schema/version.
- Retry classification and maximum retry policy.
- Idempotency/deduplication key strategy.
- Concurrency/overlap policy.
- Timeout and cancellation behavior.
- Required capabilities/permissions.
- Observability and audit classification.

A job invocation should carry a stable job instance ID, job type/version, explicit context reference, enqueue/scheduled time, correlation/causation identifiers, attempt number and a validated payload reference or payload. Sensitive credentials should be resolved at execution time, not embedded in job payloads.

## 7. Lifecycle model

```text
Created / Scheduled
       |
     Queued
       |
    Claimed
       |
    Running
   /   |    Success Retry  Cancelled
          |
      Retry Wait
          |
       Queued
          |
   Retry limit reached
          |
      Failed / Dead-letter
```

The exact states and transitions must be finalized with the selected persistence/scheduler technology. A job must not be marked successful until its required business effects are durably committed.

## 8. Scheduling semantics

Every recurring schedule must define:
- Time zone (prefer explicit IANA identifier rather than server-local implicit time).
- Daylight-saving transition behavior.
- Whether missed occurrences are skipped, coalesced or replayed.
- Whether overlapping executions are allowed.
- Misfire grace period.
- Schedule change/version behavior.
- Tenant-specific schedule enablement and limits.

Do not assume the server's local time zone. Exact misfire and overlap defaults are OD-115-01.

## 9. Execution and isolation

- Job handlers execute through an explicit application service boundary.
- Tenant-scoped jobs resolve tenant/product context from persisted trusted metadata and revalidate it before execution.
- The job runner must not accept arbitrary tenant IDs from untrusted job payloads without validation.
- Each execution receives a fresh dependency scope.
- SMP jobs use SMP identity and database services only.
- A job must not bypass domain validation or authorization rules.
- Cross-tenant batch jobs require an explicitly privileged system capability, bounded tenant iteration and audit.
- Resource limits should prevent one tenant or job type from exhausting worker capacity.

## 10. Reliability, retries and idempotency

- Classify failures as transient, permanent, cancelled or unknown.
- Retry transient failures with bounded backoff and jitter.
- Do not retry permanent validation or authorization failures without intervention.
- Every retried operation must be idempotent or protected by a durable deduplication mechanism.
- Use leases/claims or equivalent ownership semantics to prevent duplicate concurrent execution.
- Recover abandoned work after worker/process failure.
- Define poison-job handling and controlled replay.
- Coordinate transaction/outbox behavior with DTS-145.

## 11. Concurrency and capacity

Define per-job and per-tenant concurrency limits, global worker capacity, queue priority/fairness, execution timeout and starvation controls. Numeric defaults require workload and scale evidence; this draft does not set arbitrary limits. Long-running jobs should expose progress only through a safe, bounded status model.

## 12. Security and operations

- Job creation, cancellation, retry and inspection require explicit permissions.
- Job payloads are untrusted input and must be schema-validated.
- Never store passwords, access tokens or raw connection secrets in job payloads.
- Audit privileged cross-tenant operations and manual replay.
- Protect operational endpoints and dashboards.
- Record job type/version, instance ID, context scope, duration, attempt, outcome and trace ID.
- Redact tenant-sensitive data from logs.

## 13. Testing

- Job contract and payload schema tests.
- Durable recovery after process restart.
- Retry classification/backoff tests.
- Idempotency and duplicate execution tests.
- Lease expiry and worker crash recovery.
- Tenant and SMP context isolation tests.
- Cancellation and timeout tests.
- Schedule time-zone and daylight-saving tests.
- Misfire and overlap tests.
- Authorization and audit tests.
- Capacity/fairness/load tests.

## 14. Acceptance criteria

1. Job contracts and execution scopes are explicit.
2. Tenant and SMP boundaries are enforced for every execution.
3. Durable work survives supported process failures.
4. Retries cannot create duplicate business effects.
5. Schedule semantics are deterministic across time zones and daylight-saving transitions.
6. Operators can observe and safely manage eligible work.
7. Technology selection is evidence-based and separately approved.

## 15. Dependencies

- Upstream: DTS-110–113.
- Coordination: DTS-114 webhook delivery; DTS-124–133 persistence; DTS-145 outbox/idempotency; DTS-153–160 subscription lifecycle; DTS-229 observability; DTS-232 deployment.
- Downstream: synchronization, media, integration, subscription and AI background workflows.

## 16. Open decisions

- **OD-115-01:** Define default misfire, overlap and missed-run behavior.
- **OD-115-02:** Select scheduler and durable job persistence approach.
- **OD-115-03:** Decide whether workers initially run in the same host process or a separately deployable worker host; preserve modular-monolith logical boundaries.
- **OD-115-04:** Define retry defaults, maximum attempts and dead-letter retention by job class.
- **OD-115-05:** Define fairness, tenant concurrency quotas and priority policy.
- **OD-115-06:** Define job payload storage, encryption and sensitive-data policy.
- **OD-115-07:** Define deployment compatibility and job handler version migration behavior.
- **OD-115-08:** Define which operational controls are available in SMP versus tenant administration.

## 17. Implementation boundary

No scheduler, worker, queue, database schema, hosted service or operational UI is authorized by this draft.

## 18. Owner review

Technical review, reliability review, security review, open-decision resolution, owner approval and baseline status: Pending.
