# 12 — Proposed Features and Enhancements

Proposals only. Nothing in this document is implemented by the assessment. Nothing is owner-approved. Temporary ids are `FEAT-*`. Roadmap tasks that implement them use `GAP-*` in [13-prioritized-development-roadmap.md](13-prioritized-development-roadmap.md).

## A. Essential platform capabilities

### FEAT-001 — Single principal for login and API authorization

- Business purpose: a user who signs in with the shared login kit can call the application APIs.
- Technical purpose: remove the split between SQL `AuthenticationSession` and `access-control.json`.
- Existing related implementation: both stacks already exist (`IdentityAuthenticationService`, `RequestIdentity`).
- Why: commerce and runtime ignore the session the login kit obtains.
- Proposed architecture: keep the per-instance `identity` schema and SMP `smp_identity` schema. Teach `DemandInstance` to accept the opaque access secret for the resolved host boundary. Retire JSON membership or make it a projection of SQL users.
- Dependencies: GAP-001 payment actor should use the same SMP session.
- Database changes expected: optional migration of JSON users into `AspNetUsers`. Session table already exists.
- API changes expected: runtime and commerce routes read `Authorization: Bearer`.
- Frontend changes expected: application runtime sends the identity access token it already stores.
- Backward compatibility: discovery sessions need a defined sunset. OIDC remains for external issuers when authority is configured.
- Security implications: reduces forged-header and split-brain risk if payment routes move with it.
- Priority: P0.
- Acceptance criteria: a SQL access token from instance login authorizes `product.read` on that instance and is rejected on another instance and on SMP routes. A SQL token is rejected when `ChangePasswordAtFirstLogin` is set.

### FEAT-002 — Authenticated onboarding and authoring

- Business purpose: only a known operator can create tenants, verify payments, or edit platform metadata.
- Technical purpose: attach the SMP identity session to payment, management-adjacent onboarding, and authoring routes.
- Existing related implementation: `RequireSmpAdministrator` already used by management routes.
- Why: ISS-001, ISS-002, and ISS-003.
- Proposed architecture: reuse `RequireSmpAdministrator` for payment and authoring. Public routes limited to discovery and login. Tenant self-registration, if it remains, gets its own reviewed threat model.
- Dependencies: FEAT-001 for a consistent token format.
- Database changes expected: none if SMP users already exist.
- API changes expected: 401 when the SMP session is missing.
- Frontend changes expected: Studio payment and authoring screens send the SMP bearer they already can obtain from `SmpSignIn`.
- Backward compatibility: development CLI seed remains environment-gated.
- Security implications: removes header trust.
- Priority: P0.
- Acceptance criteria: `X-EAOS-Platform-Permission: payment-verification` without a bearer returns 401 or 403. A non-admin SMP user cannot verify a payment. An SMP admin can.

### FEAT-003 — Durable module lifecycle

- Business purpose: restarting the host does not change which plugins a customer can open.
- Technical purpose: persist `ModuleLifecycle` transitions in `control.InstancePlugin` and read that table on launch.
- Existing related implementation: `InstancePlugin` rows and in-memory `ModuleLifecycle`.
- Why: the two stores diverge after restart.
- Proposed architecture: one writer. Launch, record checks, and deactivate all read `InstancePlugin`.
- Dependencies: none beyond the control-plane tables that already exist.
- Database changes expected: columns for lifecycle state if the current row is only an id.
- API changes expected: launch response matches record authorization after a process restart.
- Frontend changes expected: none if the runtime document is already filtered by plugin ids.
- Backward compatibility: existing `PluginIds` remain the source until backfilled.
- Security implications: low. Avoids accidental exposure of a plugin that was deactivated only in memory.
- Priority: P1.
- Acceptance criteria: deactivate a non-mandatory plugin, restart the process, and both launch and record APIs deny it.

## B. Metadata Engine enhancements

### FEAT-004 — One metadata document for authoring and runtime

- Business purpose: a field added in Studio appears on the application form.
- Technical purpose: stop writing `EntityPayload` JSON that `RuntimeEntity` does not read.
- Existing related implementation: `PluginEntityStore` and `control.PluginMetadata`.
- Why: two stacks. See metadata report.
- Proposed architecture: extend `RuntimeEntity` (the model the screen already renders) with the contract fields that are still missing, or project `EntityPayload` into `RuntimeEntity` on save. Do not start a third model in `EAOS.Metadata` until that projection exists. The empty project can remain a reserved boundary.
- Dependencies: numeric policy decision (FEAT-005).
- Database changes expected: `PluginMetadata` JSON shape version.
- API changes expected: authoring save refreshes the runtime document.
- Frontend changes expected: Studio authoring posts the runtime shape or a projector does it server-side.
- Backward compatibility: version the JSON. Old contributions keep rendering.
- Security implications: authoring must require FEAT-002 before this is exposed.
- Priority: P1.
- Acceptance criteria: adding a text field in Studio and rebinding shows it on the application form for that plugin. Lookup and select remain refused until FEAT-006.

### FEAT-005 — Numeric policy decision for money fields

- Business purpose: MRP, price, and tax rounding match the approved rule or a documented exception.
- Technical purpose: choose contract defaults (precision 38, scale 6) or keep `decimal(18, 2)` for currency on purpose.
- Existing related implementation: `NumericFieldPolicy.DefaultScale = 6`, runtime `Decimal` 18/2, SQL `decimal(18, 2)`.
- Why: the baseline and the commerce schema disagree.
- Proposed architecture: owner decision. If scale 6 is required for money, add a tenant migration that widens columns and updates `RuntimePluginMetadata`. If currency stays at scale 2, record that as an approved exception and keep scale 6 for non-currency decimals.
- Dependencies: owner decision.
- Database changes expected: only if the owner chooses scale 6 for existing money columns.
- API changes expected: validation limits follow the decision.
- Frontend changes expected: decimal input scale follows the field.
- Backward compatibility: widening scale is backward compatible for stored values. Narrowing is not.
- Security implications: none.
- Priority: P1.
- Acceptance criteria: a written decision, and one test that a product price round-trips at the chosen scale.

### FEAT-006 — Lookup and relationship execution

- Business purpose: purchase and sales documents reference real products and locations with integrity.
- Technical purpose: foreign keys or an enforced lookup service, plus relationship metadata that the form already understands.
- Existing related implementation: runtime lookup endpoint and contract `RelationshipPayload` that does not execute.
- Why: documents store ids in JSON without FKs.
- Proposed architecture: keep lookup as a runtime field. Add FKs for catalogue and inventory first. Generic `Record` links stay weak until those plugins own tables (FEAT-009).
- Dependencies: FEAT-004 if authors must define lookups. Catalogue tables already exist.
- Database changes expected: FKs on `Product`, `Barcode`, `Variant`, `StockLot`, `StockMovement`.
- API changes expected: delete behavior defined per relationship (restrict is the safe default).
- Frontend changes expected: lookup control already exists.
- Backward compatibility: adding FKs fails if orphan rows exist. Clean orphans first.
- Security implications: lookup queries must stay inside the instance database.
- Priority: P1.
- Acceptance criteria: a barcode row cannot reference a missing product. A cross-instance product id is rejected.

## C. Shared engine enhancements

### FEAT-007 — Server-side list queries

- Business purpose: catalogues remain usable as product counts grow.
- Technical purpose: push filter, sort, and page into SQL for catalogue and inventory. Keep `RuntimeListEngine` as the contract for generic `Record` rows until those are queried with `JSON_VALUE` or moved to tables.
- Existing related implementation: `RuntimeListEngine` in-memory page.
- Why: the engine loads every row.
- Proposed architecture: same API query string. Store-specific executors behind the engine.
- Dependencies: none.
- Database changes expected: indexes on filtered columns after query plans exist.
- API changes expected: response shape unchanged.
- Frontend changes expected: none if the server page is already what `ListViewEngine` renders.
- Backward compatibility: page size clamp 1–100 stays.
- Security implications: filters must remain parameterized.
- Priority: P2.
- Acceptance criteria: a catalogue list with a filter issues a SQL predicate. The 800px card layout is unchanged.

### FEAT-008 — Shared admin shell decision

- Business purpose: Studio and the application feel like one platform.
- Technical purpose: either document Studio’s 900px shell as intentional or fold it into the application shell and shared dialog.
- Existing related implementation: `Shell.tsx`, `AdminLayout.tsx`, `@eaos/ui` without a Dialog export.
- Why: duplicated chrome and two breakpoints.
- Proposed architecture: add a shared dialog to `@eaos/ui` only if more than one app needs it. Do not rewrite Studio layout until the owner confirms the breakpoint.
- Dependencies: owner decision on `tw-` prefix (styling) before a large class rewrite.
- Database changes expected: none.
- API changes expected: none.
- Frontend changes expected: dialog primitive, then replace inline `role="dialog"` copies.
- Backward compatibility: visual change needs a screenshot review.
- Security implications: none.
- Priority: P2.
- Acceptance criteria: one dialog component used by workspace close and destructive confirm. Breakpoint decision recorded.

## D. Plugin platform enhancements

### FEAT-009 — Plugin-owned schema for purchase and sales

- Business purpose: purchase and sales documents survive as queryable business data.
- Technical purpose: tables in `p_purchase` and `p_sales`, written by host services that already post stock, without pretending a plugin assembly exists until FEAT-010.
- Existing related implementation: generic `Record`, stock posting in `OnboardingService.Runtime`.
- Why: mandatory plugins do not own tables.
- Proposed architecture: keep stock posting. Add document tables. Stop storing those kinds only as JSON payload. Cross-plugin stock calls go through inventory methods that already exist, not through catalogue table types from purchase code. `InventoryStore`’s direct `CatalogueStore` use becomes a catalogue query method with a narrow interface.
- Dependencies: FEAT-006 for FKs.
- Database changes expected: new tables and a backfill from `Record` where the payload shape is known.
- API changes expected: runtime save for those kinds writes the new tables.
- Frontend changes expected: none if fields stay on `RuntimeEntity`.
- Backward compatibility: read old `Record` rows until backfill completes.
- Security implications: schema check `ValidateMigration` must still refuse cross-schema DDL.
- Priority: P3.
- Acceptance criteria: a goods receipt row exists in `p_purchase` and a stock movement exists in `p_inventory`. Purchase code does not reference `p_productcatalogue` table names.

### FEAT-010 — First-party plugin assembly slot

- Business purpose: a plugin can ship entities and migrations without editing `Program.cs`.
- Technical purpose: fill `src/plugins/first-party` only after FEAT-009 shows the boundary. The current registry cannot load assemblies (`EAOS.PluginPlatform` README).
- Existing related implementation: `FirstPartyPluginRegistry` in-memory validation.
- Why: the approved model says plugins own APIs and migrations. Doing this first would rewrite working catalogue code without a consumer.
- Proposed architecture: one plugin project for a new optional plugin, not a move of catalogue, until the owner approves the move. Host composition root still references the project explicitly (no scanning required).
- Dependencies: FEAT-003, FEAT-009.
- Database changes expected: migration class lives in the plugin project and is invoked by the existing provisioner.
- API changes expected: endpoint group registered from the plugin.
- Frontend changes expected: runtime contribution registered from the plugin metadata type.
- Backward compatibility: catalogue stays in the host until a later approved move.
- Security implications: no dynamic assembly load from tenant input.
- Priority: P4.
- Acceptance criteria: a sample optional plugin enables, migrates its own schema, and is invisible to other schemas’ DDL.

## E. Security and governance

### FEAT-011 — Identity operations that the schema already names

- Business purpose: lockout, recovery email, and a real decision on two-factor.
- Technical purpose: configure lockout keys, implement `IPasswordRecoveryDelivery` or keep it refused in production (already refused when named), and either implement OTP delivery or drop the discovery OTP from the UI.
- Existing related implementation: columns, `IdentityProductionConfiguration`, `UnconfiguredPasswordRecovery`.
- Why: the schema implies controls the login path does not perform.
- Proposed architecture: do not add ASP.NET Identity unless the owner rejects `PasswordHasher` as sufficient (open decision). Wire the controls that already have tables.
- Dependencies: secret store for SMTP or SMS. Not present in the repo.
- Database changes expected: none for lockout. Recovery tokens already exist.
- API changes expected: forgot-password either sends or the UI stops offering it.
- Frontend changes expected: `LoginKit` copy matches the real delivery behavior.
- Backward compatibility: production still fails closed if a provider name is set and the implementation is missing.
- Security implications: recovery tokens must stay hashed (they are).
- Priority: P0 for lockout configuration; P1 for delivery.
- Acceptance criteria: five failed sign-ins lock the user when the keys are set. Forgot-password does not claim that a message was sent when delivery is unconfigured.

### FEAT-012 — Tailwind prefix decision

- Business purpose: keep the approved visual contract or update it for Tailwind v4.
- Technical purpose: either introduce the `tw-` prefix across `@eaos/ui` and both apps, or record that unprefixed Tailwind v4 utilities replace that rule.
- Existing related implementation: `@import "tailwindcss"`, unprefixed classes in `button.tsx`.
- Why: the baseline and the code disagree. A mechanical prefix rewrite is large and should not start without a decision.
- Proposed architecture: owner decision. No rewrite in this proposal’s implementation until then.
- Dependencies: owner decision.
- Database changes expected: none.
- API changes expected: none.
- Frontend changes expected: only after the decision.
- Backward compatibility: prefix changes break any external HTML that copied class names.
- Security implications: none.
- Priority: P2.
- Acceptance criteria: a one-page decision in governance, and either a prefix lint or an amended baseline.

## F. Application-specific requirements

### FEAT-013 — Academy menus for entitled plugins

- Business purpose: admission, attendance, fees, and timetable are visible when the plan includes them.
- Technical purpose: add `RuntimePluginMetadata` contributions for plugins that already have record kinds.
- Existing related implementation: record validation in `OnboardingService`, class entity contribution, shell disclaimer.
- Why: entitlement can include a plugin that has no screen.
- Proposed architecture: one contribution per plugin using the existing form and list engines. Do not build an academy-specific list.
- Dependencies: FEAT-001 so the screens are actually authorized.
- Database changes expected: none until a plugin needs columns beyond `Record`.
- API changes expected: runtime document includes the new menus.
- Frontend changes expected: none beyond what the engines already render.
- Backward compatibility: tenants without the plugin see no menu.
- Security implications: each menu carries the existing permission and level check.
- Priority: P3.
- Acceptance criteria: an Intermediate academy instance shows the examination menu and a Basic instance does not. The shell disclaimer is updated only when the workflow is real.

### FEAT-014 — Commerce tax and promotions decision

- Business purpose: GST settings, promotions, and loyalty are either scheduled or explicitly deferred.
- Technical purpose: avoid more foundation commands that throw.
- Existing related implementation: `hsn`, `taxClass`, zero tax line, discount commands that throw.
- Why: the names exist and the workflows do not.
- Proposed architecture: owner selects the first document (tax settings or a real discount rule). Implement that rule in the sales invoice path that already stores a discount amount. Leave loyalty unimplemented until a program id exists.
- Dependencies: FEAT-005 if tax money uses a different scale.
- Database changes expected: tax component columns or a small tax table. Unknown until the owner picks the rule.
- API changes expected: invoice save computes tax instead of a zero line.
- Frontend changes expected: fields already on the product and invoice if the metadata lists them.
- Backward compatibility: old invoices keep a zero tax line.
- Security implications: none beyond the normal instance boundary.
- Priority: P3.
- Acceptance criteria: the owner-selected rule is covered by a host test. Commands that remain incomplete stay hidden by entitlement rather than throwing after the user clicks.

## Classification index

| Id | Class | Priority |
|---|---|---|
| FEAT-001 | A / E | P0 |
| FEAT-002 | A / E | P0 |
| FEAT-003 | A / D | P1 |
| FEAT-004 | B | P1 |
| FEAT-005 | B | P1 |
| FEAT-006 | B / C | P1 |
| FEAT-007 | C | P2 |
| FEAT-008 | C | P2 |
| FEAT-009 | D / F | P3 |
| FEAT-010 | D | P4 |
| FEAT-011 | E | P0 / P1 |
| FEAT-012 | E | P2 |
| FEAT-013 | F | P3 |
| FEAT-014 | F | P3 |
