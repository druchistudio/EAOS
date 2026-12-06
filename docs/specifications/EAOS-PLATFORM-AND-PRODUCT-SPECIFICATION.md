# EAOS Platform and Product Specification

**Version:** 1.0 consolidated reference  
**Date:** 2 December 2026  
**Project:** EAOS Initial Working Project v0.1

## 1. Product definition

EAOS (Enterprise Application Operating System) is a plugin-first,
metadata-driven platform for composing, creating, configuring,
distributing, subscribing to, extending and operating enterprise
applications.

First-party products include DruChi Commerce, DruChi Academy, DruChi
Hospitality, DruChi Studio and future industry applications. Third-party
developers are intended to build independent plugins/products using EAOS
tooling and distribute them through a future Marketplace.

This document consolidates current owner decisions and identifies
proposals that still require detailed task specifications.

## 2. Technology and architecture

- Backend: ASP.NET Core / .NET 10.
- Frontend: React + TypeScript.
- Desktop: Tauri 2.
- Mobile: Tauri 2 with Capacitor.
- Database: SQL Server Express in the current development baseline.
- Architecture: modular monolith.
- First-party plugins: same monorepo.
- Third-party plugins: future independent repositories using EAOS
  CLI/SDK and Marketplace.
- DruChi Elements and canonical design tokens form the reusable UI
  foundation.

Vue, Electron and .NET MAUI are not EAOS technologies.

## 3. Tenant, application, business and instance model

### 3.1 Hierarchy

The consistent user context is:

`Tenant → Application → Business/Firm → Application Instance`

One firm/business is associated with one application instance. A tenant
may have multiple firms and multiple instances of the same application,
and may subscribe to multiple applications.

### 3.2 Isolation

Each tenant/application instance has: - Its own operational database. -
Its own plugin composition and plugin version/migration state. - Its own
configuration and metadata customization scope. - Its own entitlement
state and usage limits. - Its own application context and authorization
boundary.

No business data may be shared between application instances, even when
instances use the same plugin implementation.

Each application has independent migration history/state. The
application instance is the operational context selected by the user.

### 3.3 Web and native clients

- Web APIs resolve authorized tenant/application/instance context
  server-side from authenticated grants.
- Never trust browser-provided tenant IDs, instance IDs, database names
  or connection strings as authority.
- Desktop/mobile local SQLite databases and synchronization state are
  isolated per tenant/application instance.
- Preserve the approved offline-first architecture: local operational
  database, transactional outbox, idempotent sync, server validation,
  checkpoints and explicit conflict handling.
- Cross-application reporting is excluded.

## 4. Application composition

An application is a composition of plugins and platform capabilities.

### 4.1 Plugin ownership

A plugin owns: - Its business entities. - Domain services and business
rules. - API contracts and endpoints. - Database mappings and
migrations. - Metadata declarations. - Validation definitions. -
Entitlement declarations and capability requirements. - Reports/custom
functions where applicable.

Plugins must not directly access another plugin’s private tables.
Inter-plugin integration uses explicit contracts/services/events.

### 4.2 Application composition

- Applications declare mandatory baseline plugins.
- DruChi Commerce mandatory baseline: Product Catalogue, Inventory,
  Purchase and Sales (exact decomposition is subject to the relevant
  design reviews).
- Optional plugins are selected per application instance.
- Mandatory plugins cannot be disabled while the instance is active.
- Optional dependencies resolve recursively.
- Dependencies may be plugins or platform capabilities/functions.
- Dependencies already included in the applicable billing scope are not
  charged again.
- Shared dependencies are charged once within the applicable billing
  scope.

### 4.3 Plugin lifecycle and migrations

- Mandatory plugin migrations apply during instance provisioning.
- Optional plugin migrations apply only when that plugin is installed
  for that instance.
- Each plugin owns its migrations; the application
  provisioning/migration orchestrator executes them.
- Migration history is isolated per application instance and plugin.
- Migration records include tenant, application, instance, plugin
  version, migration version, status and execution history.
- Migration failures record partial state and support forward
  repair/recovery; do not assume all migration sequences can be
  transactionally rolled back.
- Disabling a plugin does not delete data, remove tables or downgrade
  migrations.
- Disabled plugins block normal operational access. Historical read-only
  access may be allowed only when separately entitled.
- Re-enabling preserves data and applies required forward upgrades only.
- Uninstall retains data/schema by default.
- Permanent purge requires separate explicit authorization and retention
  workflow.

### 4.4 Explicit first-party composition

Start with explicit first-party plugin registration/composition. Do not
invent or implement a dynamic plugin loader or Marketplace runtime
before an approved task defines its contracts and security model.

## 5. Subscription and entitlement model

- Each application has its own subscription plans.
- Subscription controls available plugins, reports, custom functions,
  plugin key functions, features and usage limits.
- Entitlement checks are enforced server-side.
- Entitlement names and display titles may differ by application. The
  platform supports application-specific entitlement naming rather than
  forcing one global display vocabulary.
- Keep these states distinct: Available, Entitled, Installed, Enabled
  and Function Available.
- Optional add-on selection may be offered outside the base plan when
  commercially configured. Show price and required dependencies before
  confirmation.
- The exact commercial allocation model for multiple instances is not
  finalized. A plan may include an instance allocation and may support
  independent per-instance subscription. Do not hardcode pricing
  assumptions.

## 6. Reusable EAOS Metadata Engine

The Metadata Engine is reusable EAOS infrastructure shared by all
applications and plugins.

It is not a per-plugin UI generator and not a collection of duplicated
form engines.

### 6.1 Metadata responsibilities

The metadata model should support declarations for: - Applications,
plugins, modules and capabilities. - Entities and fields. - Field types,
constraints, required/optional rules and defaults. - Relationships and
child collections. - Lookup/reference data sources. - Calculations and
expressions. - Validation rules. - List/table definitions. - Form and
detail layouts. - Master-detail presentation. - Actions and operation
metadata. - Permissions and record-scope metadata references. -
Entitlements and feature availability. - Reports and custom functions. -
Optional workflow/state/transition definitions when the business process
requires them. - Projections and their UI metadata.

Metadata must be schema-validated, versioned and scoped to the relevant
application/plugin/instance. Metadata must not allow a plugin to
override another plugin’s private entity contract.

### 6.2 UI generation

The metadata engine renders common entity screens using React and DruChi
Elements: - List/table views. - Create/edit forms. - Detail views. -
Master-detail screens. - Lookup controls. - Search/filter controls. -
Actions and contextual UI.

Use custom React components for specialized experiences such as POS when
metadata-only composition is insufficient. Custom components must still
use shared authorization, validation, metadata contracts and DruChi
Elements where appropriate.

## 7. Reusable validation infrastructure

Validation is part of the shared EAOS metadata/validation
infrastructure.

### 7.1 Validation layers

**Frontend** - Immediate field validation. - Required and type/format
validation. - Conditional field validation. - Cross-field validation
where practical. - Clear field and form error presentation.

**Backend — authoritative** - Revalidate all submitted data. - Enforce
business rules and cross-entity constraints. - Validate relationships
and lookup references. - Enforce permissions, entitlements and instance
scope. - Enforce transaction, concurrency and stock/financial
invariants.

The backend is authoritative. Frontend validation is for user
experience, not security.

### 7.2 Plugin declaration

Plugins declare metadata-driven validation rules and domain-specific
validators through shared contracts. Do not implement a separate
validation engine in each plugin.

## 8. Projections — core EAOS feature

### 8.1 Definition

A Projection is a separately named, metadata-defined UI view over an
existing parent entity. It lets a tenant, business or developer simplify
the list/table and form experience for a particular user group or
business type without changing the underlying business entity.

Example: Product Catalogue may define 60 canonical fields. A Grocery
Product Projection may expose 12 fields; an Electronics Product
Projection may expose 22 fields. Both use the same Product Catalogue
records and parent services.

### 8.2 Projection invariants

1.  Every Projection references an existing parent entity.
2.  It may select parent entity fields and eligible fields from related
    child tables.
3.  It has its own view name and UI metadata.
4.  It may define list/table columns, ordering, grouping, filtering and
    presentation.
5.  It may define form sections, tabs, field placement, visibility and
    read-only presentation.
6.  It reuses parent field definitions, types, constraints, validations,
    calculations, lookup data sources and relationship metadata.
7.  It creates no new entity, table, business record store or
    independent persistence.
8.  It saves through the parent entity’s service/API and parent
    persistence model.
9.  It inherits parent entity permissions; it cannot grant permissions
    the user lacks on the parent.
10. Every mandatory parent field must either be included in the
    Projection or receive a valid default supplied through approved
    metadata/business logic.
11. UI customization is the only allowed customization scope. A
    Projection cannot change business rules, field semantics, validation
    policy, ownership, data relationships or persistence.
12. A hidden field is not exempt from backend validation or
    authorization.
13. Child-table field selection must respect relationship ownership,
    cardinality, authorization and save semantics. Exact nested editing
    behavior is specified per supported relationship type.

### 8.3 Projection metadata sections

| Section                   | Responsibility                                                        |
|---------------------------|-----------------------------------------------------------------------|
| Identity                  | Projection ID, name, description, version and parent entity reference |
| Field selection           | Selected parent and eligible child fields                             |
| Mandatory-field handling  | Included required fields or valid defaults                            |
| List/table design         | Columns, ordering, sorting, filters, grouping and display             |
| Form design               | Sections, tabs, layout, visibility and presentation                   |
| Relationship presentation | Master-detail and child-table UI configuration                        |
| Permission                | Reference to inherited parent entity permissions                      |
| Validation                | References parent validation metadata; no weakening                   |
| Lifecycle                 | Draft, validation, preview, publish and version history               |

### 8.4 AI-assisted Projection creation

EAOS should provide an AI-assisted option to create a Projection from an
existing parent entity.

The AI flow: 1. User selects a parent entity. 2. User describes the
intended view (for example, “Create a simplified grocery product form”).
3. AI analyses available parent and related child metadata. 4. AI
proposes relevant parent fields and eligible child-table fields. 5. User
reviews and changes the selection. 6. EAOS checks mandatory fields,
defaults, relationships, permissions and metadata validity. 7. AI
proposes list/table and form layouts. 8. User previews and tests the
Projection. 9. Authorized user publishes the Projection metadata.

AI may propose metadata only. It cannot create persistence, bypass
authorization, remove mandatory business validation or change the parent
entity’s semantics.

### 8.5 Projection permission

`UIC` (UI Customization) is the entity permission for accessing
Projection/UI customization functionality. UIC does not grant
business-data permissions. A Projection inherits the parent entity’s
permissions.

`CSV` (CreateSubviews) remains a distinct permission identifier in the
existing catalogue. Do not silently merge it with UIC. The exact
division of responsibilities between CSV and UIC should be clarified if
implementation needs both.

## 9. Workflow definitions are optional

Workflow definitions are not mandatory for every plugin or entity. Add
workflow/state/transition metadata only where the domain requires
explicit lifecycle states, approvals or controlled transitions. Simple
CRUD entities must not be forced into workflow infrastructure.

## 10. Application context and shell

The user-facing context selector must support: - Tenant selection. -
Application selection. - Firm/business selection. - Application instance
selection.

P001-A will create a launchable tenant application shell and initial
Commerce route. It must not pretend production authentication or tenant
resolution already exists. A development-only identity/context may be
used only when configured server-side and refused outside Development.

DruChi Studio remains a separate platform design workspace. The tenant
application shell is not Studio and must not embed Studio as the POS
host.

## 11. DruChi Commerce target scope

### 11.1 Initial product demonstration

The target demonstration is a real, persistent end-to-end retail
flow: 1. Open Commerce from the EAOS application shell. 2. List/search
products. 3. Create a product. 4. Receive stock. 5. View inventory
balance/ledger. 6. Open POS. 7. Select products and build cart. 8.
Calculate tax/discount/payable on the server. 9. Accept and persist cash
payment. 10. Persist sale and invoice. 11. Deduct inventory atomically
with sale/payment/invoice. 12. View invoice/receipt. 13. View
sales/daybook report.

No Commerce business tables belong in `SaaSManagementDB`.

### 11.2 Product Catalogue

Product Catalogue is a reusable first-party plugin, not a Commerce-only
feature. It owns product/item master data, services, APIs, mappings,
migrations and metadata. Commerce consumes it. Other products may reuse
the same plugin implementation with isolated records per application
instance.

Product Catalogue must be distinguished from Asset Management. Product
Catalogue defines item/product types; Asset Management tracks individual
physical asset identity, custodian, location, movement, maintenance and
depreciation.

The exact Product Catalogue entity model is not approved until the
P001-C design review.

### 11.3 Inventory, Procurement, Distribution and Manufacturing

P001-G must consider these business capabilities: - Inventory balances
and immutable stock ledger. - Stock adjustment increase/decrease. -
Purchase and procurement. - Supplier receipts and purchase returns. -
B2B/wholesale/distributor sales and returns. - Route sales for
distributors/wholesalers. - Branch/warehouse/godown transfers. -
Manufacturing and processing. - Re-processing, rework, conversion,
recovery and repacking.

Proposed plugin boundaries for review (not final until owner
approves): - Inventory Management. - Purchase Management. - Sales
Management. - Route Sales. - Stock Transfer. - Manufacturing &
Processing. - Re-Processing.

The design must address stock ledger invariants, negative-stock policy,
unit conversion, valuation/costing, transfer lifecycle, route/van stock,
collections/reconciliation, BOM/recipe, yield, waste/by-products and
source-batch traceability.

### 11.4 POS, Sales, Payments and Invoicing

P001-H must define retail POS session/cart, server-side
pricing/tax/discount, cash payment, sale persistence, invoice/receipt,
atomic stock deduction, returns/cancellations and daybook.

P001-G wholesale/route sales and P001-H POS must share coherent Sales
domain contracts and avoid duplicate or conflicting sales entities. The
final boundary is subject to the P001-H review.

## 12. Reporting

- Cross-application reporting is explicitly excluded.
- Consolidated reporting may cover multiple authorized instances of the
  same application only.
- Operational databases remain isolated.
- Any future cross-instance reporting read model must be
  tenant-isolated, permission-aware, preserve source instance identity
  and not become a path for cross-application data sharing.
- An asynchronous event/outbox-fed read model is a candidate design, not
  an implementation decision until its own specification is approved.
- Reporting availability, freshness, source checkpoints and
  partial-source warnings must be specified.

## 13. Out of scope until separately approved

- Third-party Marketplace runtime and publishing.
- General dynamic plugin loader.
- Full production authentication/identity unless separately tasked.
- Full SMP tenant lifecycle and commercial billing implementation.
- Cross-application reporting.
- Full AI autonomous application generation.
- Any new persistence or entity model introduced solely by a Projection.
- Full-width Studio layout unless separately authorized.
