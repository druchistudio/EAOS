# EAOS Implementation Phases and Roadmap

**Version:** 1.0 consolidated roadmap  
**Date:** 2 December 2026  
**Project:** EAOS Initial Working Project v0.1

## 1. Roadmap principles

- This roadmap describes sequencing and outcomes; it is not blanket
  implementation authorization.
- One bounded task at a time.
- Every implementation task requires a task specification, exact file
  manifest and required owner authorization.
- Preserve current uncommitted DEV-003 work.
- Deliver visible, working application behavior; avoid placeholder-only
  milestones.
- Reuse DruChi Elements and shared platform infrastructure.
- Do not duplicate metadata, validation, permission or projection
  engines in plugins.
- P001-C, P001-G and P001-H have mandatory model/feature review gates
  before implementation.

## 2. Historical phases

| Phase | Name                              | Current position                                                                           |
|-------|-----------------------------------|--------------------------------------------------------------------------------------------|
| 1     | Architecture Freeze               | Baseline established; architecture v1.2 and approved decision records govern               |
| 2     | Repository and Project Foundation | Initial foundation established; DEV-001/002 complete, DEV-003 parent still open            |
| 3     | EAOS Core Foundation              | Planned; to be delivered through bounded tasks                                             |
| 4     | EAOS Engines                      | Planned; metadata, validation and Projection capabilities are core reusable infrastructure |
| 5     | Studio and Applications           | Ongoing product direction; P001 is the next concrete application milestone                 |

## 3. Current DEV-003 closure boundary

EAOS-DEV-003 parent remains open and in progress. Child A, B, C, D and F
are accepted/closed as recorded in the implementation register; E was
closed with no implementation required. Deferred A requirements remain
outstanding. Parent reconciliation and owner acceptance must be
separately completed.

Do not start full-width layout as part of DEV-003. It requires a
separate approved task and specification.

## 4. EAOS-PRODUCT-001

**Milestone title:** Working EAOS Application Shell + DruChi Commerce
POS Vertical Slice.

**Objective:** Build a launchable tenant application shell and a real
Commerce demonstration backed by persistent application-instance data
and real services.

### P001-A — EAOS Application Shell and Instance Context

**Objective:** Provide the first usable tenant-facing application shell.

Scope: - Create a launchable tenant web app under the existing approved
target `src/clients/web/application`. - Application launcher with
Commerce and Academy entries; Studio remains a separate link to the
existing Studio origin. - Application selection and
firm/application-instance selection. - Consistent context hierarchy:
Tenant → Application → Business/Firm → Application Instance. -
Application routing and shell navigation. - Reuse `@eaos/ui`, canonical
design tokens and `ThemeProvider`. - Development-only server-configured
identity and instance context. - Never accept browser-supplied
tenant/instance/database identifiers as authoritative. - Keep Studio on
port 5173; tenant app target port 5174, subject to current repo
verification.

Exclusions: - No Commerce database provisioning. - No plugin migration
engine. - No subscription billing. - No POS implementation. - No
production authentication claim.

Acceptance: - Tenant web app launches independently. - Launcher renders
available application entries with accurate availability. - Selecting
Commerce opens a real Commerce route shell, not a static fake
transaction. - Firm/application instance context is visible and
consistent. - Server rejects untrusted context identifiers. - Studio
remains independently launchable. - Build/typecheck/tests and browser
review pass.

### P001-B — Application Composition and Plugin Foundation

**Objective:** Define and implement the minimal reusable
application/plugin composition contracts required by later product
increments.

Scope: - Application definition and application-instance contracts. -
Plugin manifest and explicit registration. - Mandatory/optional plugin
declarations. - Plugin dependencies and capability requirements. -
Instance-specific plugin composition. - Plugin-owned
entity/service/API/mapping/migration declarations. - Metadata contracts
for entities, fields, relationships, UI definitions and validation. -
Reusable validation contract and execution boundary. - Projection
metadata contract: parent entity reference, selected parent/child
fields, defaults, list/form UI configuration and inherited permission
reference. - Metadata schema versioning and validation strategy. -
Application-specific entitlement key/label model; avoid global
display-name assumptions.

Exclusions: - No Marketplace. - No third-party plugin loader. - No
speculative dynamic assembly loader. - No full workflow engine; workflow
definitions remain optional. - No full Projection Designer unless
separately tasked after contracts are established.

Acceptance: - Contracts are explicit, versioned and testable. - Plugin
composition is deterministic. - Mandatory/optional semantics are
unambiguous. - Metadata and validation contracts are reusable by more
than one plugin. - Projection contracts cannot introduce independent
persistence or override parent permissions. - No unrelated project
restructuring.

### P001-C — Product Catalogue (design review before implementation)

Deliver a complete owner-review package before coding: - ERD and entity
boundaries. - Field-level specification and constraints. - Product
classification/category, SKU, barcode, units/conversions,
variants/specifications, MRP/multiple prices, tax classification,
serial/batch tracking and dynamic attributes. - API/DTO contracts. -
Validation, calculation and lookup metadata. - Metadata-driven
list/form/detail UI. - Parent/child relationships and Projection
examples. - Plugin dependencies and entitlement requirements. -
Acceptance criteria and test scenarios.

Only after explicit owner approval may a bounded implementation task be
prepared and authorized.

### P001-D — Instance Database Provisioning and Migration

Objective: - Provision one isolated operational database per
tenant/application instance. - Resolve connection/context only from
authorized server-side identity/grants. - Apply mandatory plugin
migrations at provisioning. - Apply optional plugin migrations only when
installed. - Keep plugin migration history isolated per instance. -
Record partial migration failures and support forward repair/recovery. -
Keep application-instance schema and migration compatibility explicit.

Acceptance must include isolation tests across two instances of the same
application and across different applications.

### P001-E — Subscription and Entitlement Foundation

Objective: - Application-specific subscription plans. -
Application-specific entitlement identifiers and display titles. -
Instance-specific entitlement evaluation. -
Plugin/report/custom-function/feature/usage-limit entitlement checks. -
Server-side enforcement. - Separate Available, Entitled, Installed,
Enabled and Function Available states. - Clear add-on price/dependency
disclosure before confirmation. - Do not finalize commercial
allocation/pricing rules without owner approval.

### P001-F — Optional Plugin Installation and Dependency Resolution

Objective: - Resolve recursive plugin/capability dependencies. - Check
entitlement before install/enable. - Prevent disabling mandatory plugins
or dependencies required by enabled plugins. - Apply plugin-owned
migrations per instance. - Preserve data on disable/uninstall. - Do not
automatically downgrade migrations. - Retain schema/data by default. -
Support explicit authorized purge workflow separately.

### P001-G — Inventory, Procurement, Distribution & Manufacturing (design review before implementation)

Must include: 1. Inventory balances and ledger. 2. Purchase/procurement,
receipts and returns. 3. Wholesale/distributor B2B sales. 4. Route
sales. 5. Stock adjustments (increase/decrease). 6. Stock movement
between branches, warehouses and godowns. 7. Manufacturing/processing.
8. Re-processing.

Proposed plugin boundaries for owner review: - Inventory Management. -
Purchase Management. - Sales Management. - Route Sales. - Stock
Transfer. - Manufacturing & Processing. - Re-Processing.

Review package must include: - ERD, entities, fields, keys and
constraints. - Stock ledger invariants, balance calculations and
immutability. - Adjustment reasons, authorization and approvals. -
Transfer lifecycle: draft, dispatch, in-transit, receive,
shortage/damage, cancel. - Negative-stock policy and stock reservation
behavior. - Units/conversions and costing/valuation. - Purchase/supplier
lifecycle and returns. - B2B sales lifecycle, returns and
credit/collection boundary. - Route/van stock as a location,
salesperson, route, field order, collection and reconciliation. -
Manufacturing BOM/recipe, raw material consumption, yield, waste and
by-products. - Re-processing source batch, rework, conversion, recovery
and repacking traceability. - APIs, DTOs, validations, metadata/UI,
dependencies, entitlements, acceptance criteria and tests.

The plugin boundaries and business rules remain proposals until owner
approval.

### P001-H — POS, Sales, Payments and Invoicing (design review before implementation)

Review package must include: - ERD and field specifications. - Sales
domain boundary shared with P001-G; no duplicate conflicting sales
records. - POS terminal/session lifecycle. - Cart and product
selection. - Server-side pricing, tax and discount calculation. -
Payment and cash tender persistence. - Sale, payment, invoice and
inventory deduction transaction strategy. - Invoice/receipt number
allocation and rendering. - Returns, cancellations, reversals and
refunds. - Daybook and sales reporting. - API/DTO contracts, validation,
permissions, UI, dependencies, entitlements, acceptance criteria and
test scenarios.

Only after explicit owner approval may implementation begin.

### P001-I — Reporting and End-to-End Integration

Objective: - Verify the Commerce vertical slice end-to-end. -
Sales/daybook, inventory and operational reports. - Individual instance
reporting. - Consolidated reporting across selected/all authorized
instances of the same application only. - Preserve instance identity and
source provenance. - Enforce user permissions and subscription
entitlements. - Cross-application reporting is excluded. - A
tenant-isolated asynchronous read model is a candidate architecture; its
design must be separately specified and approved before implementation.

## 5. Recommended sequencing and dependencies

``` text
P001-A Application Shell + Instance Context
                |
                v
P001-B Application Composition + Plugin + Metadata Contracts
                |
        +-------+---------+
        |                 |
        v                 v
P001-C Catalogue      P001-D Instance DB
   [DESIGN GATE]             |
        |                    v
        +--------------> P001-E Entitlements
                              |
                              v
                       P001-F Plugin Lifecycle
                              |
                 +------------+------------+
                 |                         |
                 v                         v
       P001-G Inventory/Procurement   P001-H POS/Sales
           [DESIGN GATE]                 [DESIGN GATE]
                 |                         |
                 +------------+------------+
                              |
                              v
                       P001-I Reporting
```

The exact dependency graph and parallelism must be confirmed in each
task specification. This diagram is a planning view, not permission to
implement multiple tasks concurrently.

## 6. Future platform phases after P001

The following areas remain part of the broader EAOS roadmap and require
separate task decomposition: - Identity, access and tenant management. -
Application catalogue and SaaS Management Platform. - Metadata Registry
and reusable Metadata Engine. - Validation and expression/calculation
infrastructure. - Projection Designer and runtime renderer, including
AI-assisted generation. - Rules engine where required. - Query and
reporting engines. - Theme engine and DruChi Elements expansion. -
Studio application/plugin configuration and visual builders. - CLI/SDK
and third-party developer workflow. - Marketplace distribution, approval
and billing. - Desktop and mobile shells and offline synchronization
completion.

Do not force a monolithic phase to implement every engine before the
first usable application. Build the minimum reusable infrastructure
required by the approved product increment, while keeping shared
contracts reusable and avoiding plugin-specific duplication.

## 7. Deferred Admin Theme dependencies

Recorded by EAOS-ADMIN-THEME-005. These are platform dependencies. They do not block the completed global Admin Theme catalogue.

- Trusted tenant execution context is required before tenant-owned themes, tenant clones, or cross-tenant isolation can be implemented. Browser-supplied tenant identifiers stay rejected.
- Production identity and authorization must replace the development platform execution context through `IPlatformExecutionContextAccessor`. Development identity stays Development-only. No parallel authentication system is part of the Admin Theme workstream.

## 8. Milestone acceptance principle

A milestone is accepted based on working behavior, data persistence,
authorization, verification evidence and owner review—not merely the
existence of documentation, projects, routes or placeholder screens.
