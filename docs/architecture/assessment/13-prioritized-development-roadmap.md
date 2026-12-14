# 13 — Prioritized Development Roadmap

Temporary ids (`GAP-*`) are suggestions. They are not EAOS task numbers and they are not owner-approved. Complexity is S/M/L/XL relative to this repository, not a staffing estimate. Each item needs owner approval before implementation.

Do not start these items by rewriting catalogue, inventory, login hashing, or the list engine. Those paths already run.

## P0 — Critical security, tenant isolation, and architecture blockers

### GAP-001 — Payment routes use the SMP session

| Field | Value |
|---|---|
| Title | Replace payment header authorization |
| Scope | `PaymentEndpoints.Actor` and Studio payment screen. Verify, reject, resubmit, and method update require `RequireSmpAdministrator`. Remove trust in `X-EAOS-Platform-Permission`. |
| Reason | ISS-001. A caller can present `payment-verification` and `eaos-admin`. |
| Dependencies | SMP login must be configurable (token minutes). Can ship with development token settings. |
| Acceptance criteria | Header-only request is rejected. SMP `ADMIN` bearer succeeds. Non-admin bearer is rejected. Existing payment state machine is unchanged. |
| Complexity | S |
| Blockers | None in code. Owner must confirm `eaos-admin` is retired. |
| Approval | Required |
| Proposal | FEAT-002 |

### GAP-002 — Authenticate onboarding mutations and authoring

| Field | Value |
|---|---|
| Title | Close unauthenticated write routes |
| Scope | Tenant create, quote, pay, provision, and platform authoring. Public surface reduced to login, discovery (if still desired), and health. |
| Reason | ISS-002 and ISS-003. Combined with GAP-001, provision can create databases. |
| Dependencies | GAP-001 for a single admin principal. |
| Acceptance criteria | Unauthenticated POST returns 401. Provision still requires `Paid`. Authoring GET/POST require an SMP admin. |
| Complexity | M |
| Blockers | Owner decision on whether a customer may still self-register. |
| Approval | Required |
| Proposal | FEAT-002 |

### GAP-003 — One principal for instance APIs

| Field | Value |
|---|---|
| Title | Runtime and commerce accept the SQL access token |
| Scope | `DemandInstance` / `ValidateBearer` accept the opaque session for the host-resolved instance. Reject SMP tokens on tenant routes and tenant tokens on SMP routes. |
| Reason | ISS-004. The shared login kit and the application APIs do not share a session. |
| Dependencies | GAP-002 so authoring is not left open while this lands. Token lifetime keys documented. |
| Acceptance criteria | Instance login token calls catalogue read on that instance only. The same token is rejected for another instance and for payment routes. JSON discovery sessions are either honored for one release or removed in the same change, per owner choice. |
| Complexity | L |
| Blockers | Owner decision on retiring `access-control.json`. |
| Approval | Required |
| Proposal | FEAT-001 |

### GAP-004 — Identity configuration contract

| Field | Value |
|---|---|
| Title | Make token lifetime and lockout explicit |
| Scope | Document required keys. Enable lockout when the owner sets the two existing options. Keep production fail-closed for named providers that have no implementation. Do not pretend email is sent. |
| Reason | ISS-005, ISS-007, ISS-008. Login cannot succeed from committed appsettings. |
| Dependencies | None. |
| Acceptance criteria | A development configuration sample sets access and refresh minutes without committing a secret. Five failures lock the account when lockout keys are set. Forgot-password copy matches `UnconfiguredPasswordRecovery` until a sender exists. |
| Complexity | S |
| Blockers | Owner supplies the minute values and the lockout threshold. |
| Approval | Required |
| Proposal | FEAT-011 |

## P1 — Core platform and metadata completion

### GAP-005 — Durable plugin activation

| Field | Value |
|---|---|
| Title | Read activation from `InstancePlugin` after restart |
| Scope | Remove the restart split between `ModuleLifecycle` and stored plugin ids. |
| Reason | ISS-011. |
| Dependencies | None. |
| Acceptance criteria | Deactivate, restart, and both launch and record APIs agree. Mandatory plugins still cannot be removed. |
| Complexity | M |
| Blockers | None. |
| Approval | Required |
| Proposal | FEAT-003 |

### GAP-006 — Authoring writes the runtime document

| Field | Value |
|---|---|
| Title | Single metadata write path |
| Scope | Studio save updates `control.PluginMetadata` / `RuntimeEntity`. Keep the contract validator as the gate. Do not add code to the empty `EAOS.Metadata` project in this task. |
| Reason | Two metadata stacks. |
| Dependencies | GAP-002. |
| Acceptance criteria | A new text field saved in Studio appears on the application form after rebind. Existing seeded commerce forms still render. |
| Complexity | L |
| Blockers | None. |
| Approval | Required |
| Proposal | FEAT-004 |

### GAP-007 — Numeric scale decision and alignment

| Field | Value |
|---|---|
| Title | Resolve decimal scale 6 versus money scale 2 |
| Scope | Owner decision, then either a documented exception or a migration of money columns and runtime field metadata. |
| Reason | Contract default scale 6 is not what commerce stores. |
| Dependencies | Owner decision. |
| Acceptance criteria | One policy statement and a round-trip test at the chosen scale. |
| Complexity | M if columns change, S if the exception is documented. |
| Blockers | Owner decision. |
| Approval | Required |
| Proposal | FEAT-005 |

### GAP-008 — Catalogue and inventory foreign keys

| Field | Value |
|---|---|
| Title | Enforce product and stock references |
| Scope | FKs for the tables in `TenantMigrationScripts` that already exist. Restrict deletes. |
| Reason | Orphan references. |
| Dependencies | A data check for existing orphans before the constraint. |
| Acceptance criteria | Inserting a barcode for a missing product fails. Current catalogue tests updated only as needed to satisfy the constraint. |
| Complexity | M |
| Blockers | Live databases may contain orphans. This audit did not query them. |
| Approval | Required |
| Proposal | FEAT-006 |

## P2 — Reusable engines

### GAP-009 — SQL-backed list execution for catalogue and inventory

| Field | Value |
|---|---|
| Title | Page catalogue lists in SQL |
| Scope | `RuntimeListEngine` contract unchanged. Catalogue and inventory executors apply filter and page in SQL. |
| Reason | In-memory paging. |
| Dependencies | GAP-008 indexes can follow query shape. |
| Acceptance criteria | Filtered product list does not load every product into memory. Card layout at 800px unchanged. |
| Complexity | L |
| Blockers | None. |
| Approval | Required |
| Proposal | FEAT-007 |

### GAP-010 — Styling and shell decision

| Field | Value |
|---|---|
| Title | Record Tailwind prefix and shell breakpoint decisions |
| Scope | Governance decision. Implementation of `tw-` or of a shared dialog only after the decision. |
| Reason | Baseline `tw-` is not in the code. Studio uses 900px; the list uses 800px. |
| Dependencies | Owner decision. |
| Acceptance criteria | Decision recorded. If prefix is still required, a follow-on task is opened. This roadmap item does not itself rewrite classes. |
| Complexity | S for the decision, XL for a prefix migration. |
| Blockers | Owner decision. |
| Approval | Required |
| Proposal | FEAT-012, FEAT-008 |

### GAP-011 — Operational logging

| Field | Value |
|---|---|
| Title | Log host exceptions and correlation ids |
| Scope | `ILogger` in `EAOS.Host`, exception handler writes a problem document and a log line with the correlation id. No new log sink required. |
| Reason | ISS-010. |
| Dependencies | None. |
| Acceptance criteria | An unhandled exception produces one log line containing the correlation id and a problem response. Authorization audit flag behavior unchanged. |
| Complexity | S |
| Blockers | None. |
| Approval | Required |
| Proposal | Supports FEAT-011 operations. |

## P3 — Application functionality

### GAP-012 — Purchase and sales tables

| Field | Value |
|---|---|
| Title | Persist purchase and sales documents in their schemas |
| Scope | Tables under `p_purchase` and `p_sales`. Keep the existing stock post. Narrow the catalogue lookup behind a method so purchase code does not reference catalogue tables. |
| Reason | Mandatory plugins are generic JSON records. |
| Dependencies | GAP-005, GAP-008. |
| Acceptance criteria | Goods receipt inserts a purchase row and an inventory movement. Purchase sources do not name `p_productcatalogue` tables. |
| Complexity | L |
| Blockers | Owner confirms document fields before new columns multiply. |
| Approval | Required |
| Proposal | FEAT-009 |

### GAP-013 — Academy runtime menus

| Field | Value |
|---|---|
| Title | Surface entitled academy plugins on the existing engines |
| Scope | Runtime contributions for admission, attendance, examination, fees, and timetable. No new list component. |
| Reason | Plugins are entitled and have no menus. Shell says business functionality is absent. |
| Dependencies | GAP-003. |
| Acceptance criteria | Level rules hide examination on Basic and show it on Intermediate. Fee demand behavior stays as it is until a later ledger task. |
| Complexity | M |
| Blockers | Owner confirms which record kinds are allowed to look “done”. |
| Approval | Required |
| Proposal | FEAT-013 |

### GAP-014 — First commerce calculation the owner selects

| Field | Value |
|---|---|
| Title | Implement one of GST or a real discount rule |
| Scope | The sales invoice path. Hide or entitlement-gate commands that still throw. |
| Reason | FEAT-014. Placeholder commands are visible enough to fail. |
| Dependencies | GAP-007 if money scale changes. Owner selects the rule. |
| Acceptance criteria | The selected rule is tested. Incomplete commands are not offered. |
| Complexity | M |
| Blockers | Owner selection. |
| Approval | Required |
| Proposal | FEAT-014 |

## P4 — Advanced platform capabilities

### GAP-015 — Optional plugin project

| Field | Value |
|---|---|
| Title | One explicitly referenced first-party plugin |
| Scope | A new optional plugin under `src/plugins/first-party`, registered by project reference. No assembly scanning. Catalogue stays in the host. |
| Reason | Prove the approved ownership model on a plugin that is not already shipping. |
| Dependencies | GAP-005, GAP-012. |
| Acceptance criteria | Enable, migrate its own schema, and fail a test that attempts to migrate `p_inventory`. |
| Complexity | L |
| Blockers | Owner names the plugin. |
| Approval | Required |
| Proposal | FEAT-010 |

### GAP-016 — Offline device store

| Field | Value |
|---|---|
| Title | Connect a real device database or defer offline commerce |
| Scope | Either wire `LocalInstanceDatabase` to a client that is not an in-memory `Map`, or document that offline sync is deferred and stop presenting replay as a product path. |
| Reason | Manifests say offline is false. The web client does not use SQLite. |
| Dependencies | GAP-003 for the principal that signs queued commands. |
| Acceptance criteria | Owner-visible statement plus either a device round-trip or removal of the replay affordance from the UI. |
| Complexity | XL if implemented, S if deferred in writing. |
| Blockers | Owner decision. Desktop and mobile shells do not exist yet. |
| Approval | Required |
| Proposal | Extends the offline section of the entitlement report. |

### GAP-017 — Desktop and mobile shells

| Field | Value |
|---|---|
| Title | Tauri and Capacitor applications, or an amended baseline |
| Scope | Replace README-only shells, or change the baseline so web is the only client. |
| Reason | Approved baseline names Tauri 2 and Capacitor. The directories contain READMEs. |
| Dependencies | GAP-016 if the shells are the offline store. |
| Acceptance criteria | A shell opens the web UI, or the baseline no longer requires those shells. |
| Complexity | XL |
| Blockers | Owner decision. |
| Approval | Required |

## Suggested sequence

```
GAP-001 → GAP-002 → GAP-004
                 ↘ GAP-003 → GAP-013
GAP-005 → GAP-006 → GAP-008 → GAP-009
GAP-007 (decision) can run beside GAP-001
GAP-010 (decision) can run beside GAP-001
GAP-011 anytime after GAP-001
GAP-012 after GAP-008
GAP-014 after the money decision
GAP-015 after GAP-012
GAP-016 and GAP-017 after an explicit offline decision
```

## First five implementation tasks

These are the first five once the owner approves the set. They are P0.

1. GAP-001 Payment routes use the SMP session.
2. GAP-002 Authenticate onboarding mutations and authoring.
3. GAP-004 Identity configuration contract (token minutes and lockout).
4. GAP-003 One principal for instance APIs.
5. GAP-011 Operational logging, which is P2 in priority but small enough to land immediately after the P0 auth changes so the new denials are diagnosable.

If the owner wants platform consistency before more security work, swap item 5 for GAP-005. The security order above matches the critical issues in [11-open-issues-and-risks.md](11-open-issues-and-risks.md).
