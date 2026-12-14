# EAOS Plugin Implementation Governance

**File:** `EAOS-Plugin-implemetation.md`\
**Status:** Owner-directed governing implementation baseline\
**Scope:** EAOS Core, application products, first-party and third-party
plugins\
**Authority:** Owner-approved EAOS Modular Plugin & Subscription
Architecture v0.5

------------------------------------------------------------------------

## 1. Purpose and governing objective

EAOS is a multi-application operating platform. Applications are
composed from independently governed plugins. Plugins own business
capabilities and their definitions. EAOS Core provides reusable engines
that discover, validate, compose and render those definitions.

The mandatory implementation chain is:

**Plugin → Models → Metadata → Application Composition → Subscription →
Tenant Provisioning → Application Runtime → Core UI Engines**

The target is working software. A tenant must be able to subscribe to an
application, provision it, launch it and use metadata-generated menus,
lists and forms.

Do not implement application-specific screens or navigation as
substitutes for the core metadata-driven engines.

## 2. Authority and precedence

Apply this precedence:

1.  Owner-approved EAOS architecture and explicit owner decisions.
2.  This governing implementation standard.
3.  Accepted task specifications and implementation contracts.
4.  Existing accepted repository implementation.
5.  New implementation proposals.

This document does not revoke accepted work.

-   Preserve accepted COM-003A through COM-003F.
-   Do not reopen or redesign the accepted Module Manifest, Registry,
    Dependency Resolver, Lifecycle or Application Instance integration
    without explicit authorization.
-   Do not reintroduce unapproved COM-003G.
-   Preserve existing subscription, manual payment verification and SQL
    Server provisioning workflows while aligning them with this
    standard.
-   Do not silently change locked technology or architectural decisions.

Where the repository differs from this standard, inspect and report the
difference, then implement the smallest safe correction. Do not describe
a deviation as compliant.

## 3. Core architecture principles

### 3.1 Plugins own business capabilities

Plugin and Module are synonymous terms in EAOS.

Each plugin owns:

-   Business models and entity definitions.
-   Field and relationship definitions.
-   Entity metadata.
-   Menu, list and form presentation metadata.
-   Business rules and server-side validation.
-   Business services and APIs.
-   Database mappings, schema ownership and migrations.
-   Seed and initialization logic.
-   Events and integration contracts.
-   Plugin permissions and feature entitlement declarations.
-   Tests for its owned behavior.

A plugin may depend on public contracts exposed by another plugin. It
must not directly read or write another plugin's private tables.

### 3.2 EAOS Core owns reusable engines

EAOS Core owns generic platform capabilities, including:

-   Plugin discovery and registration integration.
-   Metadata catalogue and metadata resolution.
-   Model/entity metadata contracts.
-   Menu Engine.
-   List View Engine.
-   Form View Engine.
-   Shared field components and field-type registry.
-   Validation contract and common validation execution.
-   Application composition and runtime resolution.
-   Tenant and application-instance context.
-   Authorization and subscription entitlement enforcement.
-   Database provisioning orchestration and migration coordination.
-   Shared workspace, routing and presentation infrastructure.

Core engines must not contain Product, Purchase, Sales, Inventory,
Student, Admission or other application-specific business definitions.

### 3.3 Applications compose plugins

An application product defines its identity, version, mandatory plugin
set, optional/eligible plugin catalogue, compatibility constraints,
application-specific subscription plans and level sequence, defaults,
initialization and runtime entry point.

An application does not duplicate plugin-owned models or UI definitions.

### 3.4 Metadata drives the user interface

Menu Engine, List View Engine and Form View Engine consume plugin
metadata and produce runtime visual objects.

Application-specific UI must not be hard-coded into the application
shell when that behavior belongs in metadata.

Specialized plugin visual components are permitted only through a
governed extension contract hosted by the relevant Core Engine. They
must not bypass metadata resolution, authorization, tenant context or
entitlement enforcement.

------------------------------------------------------------------------

## 4. Required plugin implementation structure

The repository may use its established project and folder naming
conventions. This is a logical ownership structure, not a requirement to
create duplicate projects or directories.

``` text
Plugin
├── Manifest
├── Models
│   ├── Entities
│   ├── ValueObjects
│   ├── Relationships
│   └── Contracts
├── Metadata
│   ├── EntityDefinitions
│   ├── FieldDefinitions
│   ├── RelationshipDefinitions
│   ├── MenuDefinitions
│   ├── ListPresentations
│   ├── FormPresentations
│   ├── Actions
│   └── ValidationDefinitions
├── Application
│   ├── Commands
│   ├── Queries
│   ├── Services
│   └── Validators
├── API
├── Persistence
│   ├── Mappings
│   ├── Migrations
│   └── Seed
├── Permissions
├── Entitlements
├── Events
└── Tests
```

### 4.1 Manifest

A manifest declares stable identity, name, version, publisher, category,
compatibility, dependencies, schema ownership, migrations, API/event
declarations, permissions, entitlements, configuration, UI/metadata
declarations, offline capability and pricing/licensing information as
supported by the accepted manifest contract.

Do not invent a second manifest format. Extend the accepted contract
only through an explicitly compatible evolution.

### 4.2 Models

Models describe business data and domain relationships, not presentation
layout or UI styling.

Model definitions and mappings must cover, as applicable:

-   Stable entity identity.
-   Property identity and type.
-   Nullability and required semantics.
-   Numeric precision and scale.
-   Maximum lengths and supported formats.
-   Relationships and cardinality.
-   Identity and concurrency/version fields.
-   Ownership and lifecycle behavior.
-   Persistence mapping and schema ownership.

### 4.3 Metadata

Metadata describes entities and how Core Engines interpret them. It is
versioned, validated and discoverable at runtime.

At minimum it covers:

-   Entity identity and plugin ownership.
-   Field identity, type and behavior.
-   Relationship definitions.
-   Menu/navigation entries.
-   List presentation.
-   Form presentation.
-   Available entity actions.
-   Validation declarations.
-   Permission and entitlement references.
-   Localization/display labels where supported.
-   Metadata version and compatibility.

Metadata must refer to real model properties and registered services.
Invalid or unresolved references must be detected during registration,
composition or provisioning rather than silently ignored.

------------------------------------------------------------------------

## 5. Model and metadata governance

### 5.1 Stable identities

Entity IDs, field IDs, relationship IDs, menu IDs and action IDs must be
stable and machine-readable. Display labels are not identifiers.
Renaming a label must not break data, metadata references or
integrations.

### 5.2 Field metadata

Field definitions should support the applicable properties from the
shared contract:

-   Field ID and property binding.
-   Display label and description.
-   Data type and field component type.
-   Required/optional.
-   Default value.
-   Maximum/minimum length.
-   Numeric precision and decimal scale.
-   Minimum/maximum values.
-   Format and pattern.
-   Read-only, hidden and computed behavior.
-   Lookup/relationship source.
-   Conditional visibility and applicability.
-   Validation rule references.
-   Create/edit/view behavior.
-   Search, sort and filter capability.
-   Sensitivity and masking where applicable.

Use the existing Metadata Engine contract. Do not introduce a competing
field metadata system inside individual applications.

### 5.3 Relationship metadata

Define related entity, cardinality, binding, selection behavior and
deletion/update semantics. Runtime access must enforce plugin ownership
and authorization.

A UI lookup is not a substitute for server-side relationship validation
or database integrity.

### 5.4 Presentation metadata

Presentation metadata is separate from business model definitions. It
may define form groups, sections, tabs and columns; field ordering and
width; list columns; default sorting; search/filter configuration;
row/entity actions; menu hierarchy, icon and ordering.

Presentation metadata must not redefine business types or weaken
validation.

### 5.5 Metadata validation

Before activation, validate unique IDs, entity/field references,
supported field types and presentation properties, relationship targets,
registered action/service references, permission and entitlement
references, compatibility and metadata version, and schema ownership.

Invalid metadata must produce actionable diagnostics and must not be
partially activated.

------------------------------------------------------------------------

## 6. Core UI Engines

The following are mandatory shared EAOS capabilities, not separate
application-specific implementations.

### 6.1 Menu Engine

The Menu Engine resolves menu metadata from the active application
composition. It must:

-   Discover menus from active plugins.
-   Build hierarchy and ordering.
-   Resolve labels, icons and routes.
-   Apply application context.
-   Check plugin activation.
-   Apply feature entitlements and user permissions.
-   Hide or disable inaccessible items according to common UX policy.
-   Resolve deep links consistently with menu visibility.
-   Avoid duplicate menu entries.
-   Support localization and responsive presentation as available.

The backend must independently protect the target operation. Hiding a
menu item is not authorization.

### 6.2 List View Engine

The List View Engine generates entity lists from list and entity
metadata. It must support, as applicable:

-   Metadata-defined columns and formatting.
-   Default sorting.
-   Search and filtering.
-   Paging or supported data-loading strategy.
-   Row selection.
-   Row actions and bulk actions.
-   Create, view and edit navigation.
-   Loading, empty and error states.
-   Permission and entitlement-aware actions.
-   Server-side query validation and authorization.

The engine must not let client metadata construct arbitrary SQL or
bypass plugin services. Queries resolve through authorized entity/query
services.

### 6.3 Form View Engine

The Form View Engine generates Create, Edit and View experiences from
entity and form presentation metadata. It must support:

-   Create, Edit and read-only View modes.
-   Field component resolution by registered field type.
-   Metadata-defined groups, sections, tabs and layout.
-   Defaults and initial values.
-   Relationship/lookup controls.
-   Conditional fields where supported.
-   Field-level validation feedback.
-   Form-level errors.
-   Save, Save and Close, Save and New, Cancel where appropriate.
-   Dirty-state and unsaved-change protection.
-   Loading and submission states.
-   Optimistic concurrency/version handling.
-   Permission and entitlement-aware fields/actions.
-   Server error mapping to stable field IDs.

Create, Edit and View share the entity definition and renderer, with
mode-specific behavior. Separate hand-coded forms are not the default
architecture.

### 6.4 Field component registry

Core maintains a registry mapping metadata field types to reusable
components: text, multiline text, number, decimal, date, date-time,
boolean, select, lookup, barcode, image reference and other supported
types.

Plugins may register specialized field components only through a
governed extension point. A plugin-specific component must not create a
second form engine.

### 6.5 Workspace integration

Engines integrate with the established Entity Workspace and platform
navigation conventions. Do not create a new popup or standalone form
system when the existing workspace is the approved presentation surface.

------------------------------------------------------------------------

## 7. Validation architecture

Validation is layered. Frontend validation improves usability; backend
validation is authoritative.

### 7.1 Metadata-declared validation

Metadata may declare generic rules such as required, type, length,
numeric precision/scale, minimum/maximum, pattern/format, collection
cardinality, relationship requiredness and conditional applicability.

The same language-neutral rule semantics and stable rule identifiers
should be understood by frontend and backend validation runtimes.

### 7.2 Frontend validation

The frontend validation engine resolves applicable metadata rules,
validates before submission and at appropriate interaction points,
displays field-level and form-level messages, prevents obviously invalid
submissions, preserves user input after errors and never treats client
validation as security enforcement.

### 7.3 Backend validation

The backend independently enforces request shape, metadata constraints,
business/domain rules, relationship eligibility, tenant/application
boundaries, plugin activation, user permissions, subscription
entitlements, concurrency/version checks and database integrity.

Database constraints remain necessary for uniqueness and referential
integrity. Metadata validation does not replace database integrity.

### 7.4 Business validation

Rules dependent on persisted state or business context belong in plugin
services/domain logic. Examples include stock availability, document
posting rules, invoice settlement and accounting period restrictions.

Do not express all business behavior as generic field metadata.

### 7.5 Error contract

Use a consistent structured error response with a stable error code,
human-readable summary, optional field error collection keyed by stable
field ID, safe details and a correlation/diagnostic identifier where
supported.

Frontend engines map field errors to controls and retain form state. Do
not reduce all validation failures to a single alert string.

------------------------------------------------------------------------

## 8. Application composition

An application product declares mandatory and optional plugins.

### 8.1 Mandatory Commerce plugins

The approved Commerce mandatory baseline is:

1.  Product Catalogue.
2.  Inventory.
3.  Purchase.
4.  Sales.

Accounts is a common reusable plugin. Its mandatory/optional status must
follow the approved Commerce application composition and subscription
decisions; do not silently change it.

### 8.2 Optional plugins

Optional plugins are selected according to compatibility, subscription
eligibility, dependencies and customer choice.

Industry profiles, where implemented, are recommendations or
preconfigured compositions. They do not restrict cross-industry plugin
selection.

### 8.3 Dependency resolution

Use the accepted Module Registry and Dependency Resolver.

-   Resolve compatible versions deterministically.
-   Respect mandatory plugins.
-   Report missing, incompatible and conflicting dependencies.
-   Do not silently activate or charge for paid dependencies.
-   Obtain explicit customer approval for chargeable dependencies.
-   Preserve the accepted install order.
-   Do not implement a parallel resolver.

### 8.4 Composition result

The resolved composition identifies application/version, selected plugin
IDs/versions, mandatory/optional status, dependencies and resolution
order, required migrations, metadata contributions, menu/list/form
contributions, permissions and entitlements, and required customer
approvals.

The same resolved composition drives subscription review, provisioning
and runtime activation.

------------------------------------------------------------------------

## 9. Subscription and feature entitlements

### 9.1 Application-specific plans

Each application owns its subscription plans, pricing and numeric level
sequence. Commerce levels cannot be compared with Academic levels.

Customer-facing screens display plan names, descriptions and benefits.
Internal numeric levels must never appear in customer-facing screens,
invoices, reports, notifications or upgrade prompts.

### 9.2 Included and additional plugins

Distinguish plugins included in the selected plan, eligible additional
plugins, chargeable plugins and required dependencies. Do not
double-charge a plugin already included in the selected plan.

### 9.3 Feature-level entitlements

A capability may declare an optional minimum subscription level.

-   If omitted, it is available at every subscription level, subject to
    plugin activation, feature state and user permission.
-   If specified, the application's internal subscription level must
    meet the minimum.
-   Do not create a separate plugin for every small feature.

Entitlements may apply to navigation, pages, sections, fields,
buttons/actions, commands, workflows, reports, report parameters,
projections and other declared capability scopes.

### 9.4 Enforcement

Frontend and backend enforce the same entitlement semantics. Backend
enforcement is authoritative. The client must not provide its own
authoritative subscription level or grants.

Use the approved signed, versioned, application-instance-bound offline
entitlement snapshot for offline evaluation. Keep the private signing
key server-side. Respect configured validity/grace policy and fail
safely when policy compatibility cannot be established.

Plugin activation, subscription entitlement and user permission are
separate checks.

------------------------------------------------------------------------

## 10. Tenant registration, payment and provisioning

The target customer journey is:

1.  Register tenant.
2.  Select application.
3.  Select application-specific plan.
4.  Select eligible additional plugins.
5.  Resolve dependencies.
6.  Explicitly approve chargeable dependencies.
7.  Review server-calculated invoice.
8.  Submit payment using the currently enabled manual payment workflow.
9.  Authorized administrator verifies payment.
10. Settle invoice idempotently.
11. Provision the application-instance SQL Server database.
12. Execute plugin migrations in dependency-resolver order.
13. Initialize application AppConfiguration.
14. Execute plugin-owned initialization and seed operations.
15. Persist plugin activation and composition.
16. Mark application ready and allow launch.

Do not add an external payment gateway unless separately authorized.
Manual payment verification remains the current method.

### 10.1 Database isolation

Each tenant/application instance has its own SQL Server database.
Resolve database identity from trusted stored application-instance
context, never from a client-supplied database name.

Each plugin owns its schemas and migrations. Shared plugin identity does
not mean shared tenant records or shared application-instance databases.

### 10.2 Provisioning safety

Provisioning must be persistent, idempotent, recoverable and protected
against concurrent workers. Do not activate or launch an application
before required migrations and initialization complete.

Do not automatically recreate a completed database that has disappeared.
Preserve the established RecoveryRequired behavior.

------------------------------------------------------------------------

## 11. Runtime behavior

When an application launches, EAOS must:

1.  Resolve trusted tenant and application-instance context.
2.  Load persisted application composition.
3.  Resolve active plugin versions.
4.  Load compatible metadata contributions.
5.  Validate and merge metadata deterministically.
6.  Resolve menu contributions through Menu Engine.
7.  Resolve entity lists through List View Engine.
8.  Resolve entity forms through Form View Engine.
9.  Apply subscription entitlements.
10. Apply user permissions.
11. Route data operations through plugin-owned services and APIs.
12. Enforce the same boundaries on backend requests.

Metadata is scoped to the active application instance. Commerce metadata
must not leak into Academic runtime, and vice versa, except that a
compatible shared plugin contributes its own metadata independently to
each application instance.

------------------------------------------------------------------------

## 12. Commerce plugin ownership baseline

### 12.1 Product Catalogue

Owns Product, product category/subcategory, brand, unit of measure,
product attributes/values, product variants, product
identifiers/barcodes and product-level tax classification/catalogue
pricing fields.

Its metadata generates Product menus, lists and Create/Edit/View forms.

Inventory owns stock lots and balances; Product Catalogue must not own
inventory ledger tables.

### 12.2 Inventory

Owns inventory locations/warehouses, stock lots/batches, stock
movements, stock balances/projections, valuation positions/records,
adjustments, transfers, reconciliation documents and serialized stock
lifecycle when implemented.

Inventory references Product Catalogue through public entity/service
contracts. It must not write Product Catalogue private tables.

### 12.3 Purchase

Owns purchase-facing supplier records where not owned by a common party
capability, purchase orders, goods receipts, purchase invoices, purchase
returns/debit notes and purchase document workflows.

Purchase posts stock receipts through Inventory's public service/API. It
must not maintain a parallel stock balance.

### 12.4 Sales

Owns sales orders/quotations, sales invoices, sales returns/credit
notes, sales document workflows and sales-specific pricing/discount
application where governed by its capabilities.

Sales posts stock issues/returns through Inventory's public service/API.
It must not directly mutate Inventory private tables.

### 12.5 Accounts

Owns ledgers and account groups, vouchers/journals, receipts and
payments, ledger postings/balances, outstanding/ageing capabilities
where enabled, accounting periods and posting controls.

Accounts is one reusable plugin identity. Each application instance has
independent activation, configuration, schema/data and ledger records.
Do not share ledger rows between Commerce and Academic databases.

Party/customer/supplier master ownership must be explicitly defined
through the approved shared capability or application contracts. Do not
duplicate or conflate entities merely because multiple plugins reference
them.

------------------------------------------------------------------------

## 13. Academic application reuse

DruChi Academic uses the same EAOS Core engines.

Academic plugins own their models and metadata, for example Academic
Structure, Student/Admission, Attendance, Examination, Fees and
Timetable as the application scope is approved and implemented.

Accounts may be reused with one stable plugin identity, but activation,
subscription entitlement, configuration and records remain independent
per application instance.

Do not hard-code Academic menus/forms into a separate rendering
framework.

------------------------------------------------------------------------

## 14. Migration of existing non-metadata-driven Commerce implementation

Existing working business code is valuable and must be preserved where
possible. Bring it behind the correct plugin ownership and
metadata-driven UI architecture.

### 14.1 Preserve

Preserve and reuse Product Catalogue APIs and business rules, SQL Server
Product Catalogue schema/data, Inventory ledger/stock lots/movement
posting/valuation, migration history, manual payment verification,
subscription/dependency behavior, SQL Server tenant/application
provisioning and accepted COM-003A--F.

### 14.2 Replace or realign

The following are transitional deviations, not the target:

-   Hand-written ProductForm.
-   Hard-coded product list layout.
-   Hard-coded Commerce navigation for metadata-owned entities.
-   Duplicated application-specific Create/Edit/View renderers.
-   Frontend-only validation without metadata alignment.
-   Form-level-only API error presentation where field errors are
    available.

Replace these incrementally with Core Engines consuming plugin metadata.
Preserve underlying business services and database ownership.

### 14.3 Migration strategy

1.  Inventory current entity/model/API/schema.
2.  Define plugin-owned model and metadata.
3.  Validate metadata against real entity and service contracts.
4.  Render list using List View Engine.
5.  Render Create/Edit/View using Form View Engine.
6.  Render navigation using Menu Engine.
7.  Map existing API error codes to stable metadata field IDs.
8.  Add concurrency/version handling.
9.  Compare old and new behavior using regression tests.
10. Remove transitional hand-written screens only after the
    metadata-driven path is verified.

Do not rewrite working business persistence merely to fit the UI engine.

------------------------------------------------------------------------

## 15. Required first end-to-end Commerce demonstration

The first architecture-aligned demonstration is:

1.  Verify the five Commerce plugin definitions and ownership
    boundaries.
2.  Create their models and metadata.
3.  Ensure Menu, List View and Form View Engines are operational.
4.  Compose DruChi Commerce with mandatory and optional plugins.
5.  Configure Commerce subscription plans.
6.  Register a fresh tenant.
7.  Select DruChi Commerce and a plan.
8.  Review plugin composition and chargeable dependencies.
9.  Complete manual payment submission and administrator verification.
10. Provision a real SQL Server application-instance database.
11. Execute selected plugin migrations and metadata initialization.
12. Launch DruChi Commerce.
13. Verify sidebar menus are generated from metadata.
14. Open Product list and verify columns/actions are generated from list
    metadata.
15. Create, edit and view a product using Form View Engine.
16. Verify field validation and backend error mapping.
17. Verify Inventory list/forms use the same Core Engines.
18. Verify plugin activation, tenant isolation and application-instance
    database resolution.

The same engines must then be reused by Purchase, Sales, Accounts and
DruChi Academic.

------------------------------------------------------------------------

## 16. Testing and quality requirements

Every plugin includes tests for its models, metadata, business services,
APIs, persistence, migration ownership, permissions and entitlements as
applicable.

Core Engine tests cover:

-   Metadata resolution and validation.
-   Duplicate and invalid metadata handling.
-   Menu composition and access filtering.
-   List columns, sorting, filtering and actions.
-   Form Create/Edit/View modes.
-   Field component resolution.
-   Frontend/backend validation parity.
-   Field-level API error mapping.
-   Permission and entitlement enforcement.
-   Tenant/application-instance isolation.
-   Metadata version compatibility.

Integrated tests verify application composition, mandatory/optional
plugin resolution, paid dependency approval, subscription selection,
manual payment verification, SQL Server provisioning and migrations,
runtime metadata resolution, metadata-generated menu/list/form, correct
business API routing, plugin schema ownership and tenant/application
isolation.

Do not report mocked tests as proof of SQL Server integration. Run real
SQL Server integration tests where supported. Preserve existing
regression suites and fix regressions before marking implementation
complete.

------------------------------------------------------------------------

## 17. Security and authorization boundaries

Every operation must consider these independent dimensions:

1.  Tenant/application-instance context.
2.  Plugin activation.
3.  Subscription/feature entitlement.
4.  User permission.
5.  Business-state validity.

Passing one check does not imply passing another.

The backend independently enforces all applicable checks. UI visibility
is not authorization.

Never trust client-supplied tenant IDs, database names, subscription
levels, plugin grants, payment status or permission claims unless
validated through trusted server context.

------------------------------------------------------------------------

## 18. Implementation governance

### 18.1 Work from the repository

Before changing a subsystem, inspect its actual implementation and reuse
accepted infrastructure. Do not infer architecture from names or
documents alone.

### 18.2 Implement working vertical slices

Prefer complete, demonstrable slices over broad unfinished scaffolding.
A vertical slice includes metadata, engine rendering, API/service
integration, persistence and tests.

### 18.3 Do not bypass Core Engines

A new plugin entity uses common Menu/List/Form engines for standard
navigation, lists and entity forms. A hand-written application-specific
screen is not an acceptable substitute.

### 18.4 Do not over-document

Keep implementation notes and status updates concise. This file defines
the standard; do not create repetitive architecture documents or
repeated acceptance roundups.

### 18.5 Preserve accepted work

Do not reopen accepted tasks without evidence of a concrete defect and
explicit owner direction. Integrate existing work through adapters or
compatible extensions where possible.

### 18.6 Report concrete outcomes

For each task, report working functionality, important files/subsystems
changed, browser demonstration results, database/migration results,
tests/builds, concrete blockers and deviations from this standard.

Do not claim completion based only on scaffolding, mock data,
screenshots or unit tests.

------------------------------------------------------------------------

## 19. Prohibited implementation patterns

Unless explicitly approved as a specialized extension, do not:

-   Hard-code plugin-specific menus in an application shell.
-   Hand-code standard entity list views separately in each plugin.
-   Hand-code standard Create/Edit/View forms separately in each plugin.
-   Put business entity definitions inside Core UI Engines.
-   Put application-specific business rules inside generic renderers.
-   Let one plugin access another plugin's private tables.
-   Use client-supplied database names or subscription levels as
    authority.
-   Treat plugin activation as user permission.
-   Treat subscription entitlement as plugin activation.
-   Treat frontend validation as backend security.
-   Automatically activate or charge paid dependencies.
-   Duplicate common plugins under different identities for different
    applications.
-   Share tenant/application-instance business records because a plugin
    identity is reusable.
-   Replace SQL-backed business workflows with filesystem fixtures as
    the production path.
-   Introduce a parallel form, menu, metadata or dependency framework.

------------------------------------------------------------------------

## 20. Immediate implementation priority

Correct the architectural foundation before adding more Commerce
business modules.

Recommended order:

1.  Repository architecture gap assessment against this standard.
2.  Verify and align five Commerce plugin boundaries and manifests.
3.  Define/complete models and metadata for each plugin.
4.  Complete reusable Menu Engine.
5.  Complete reusable List View Engine.
6.  Complete reusable Form View Engine and field component registry.
7.  Integrate Product Catalogue with all three engines.
8.  Integrate Inventory with all three engines.
9.  Compose Commerce with mandatory/optional plugin definitions.
10. Configure application-specific subscription plans.
11. Demonstrate fresh tenant registration, manual payment verification,
    SQL provisioning and application launch.
12. Verify metadata-generated sidebar, list and Create/Edit/View forms.
13. Implement Purchase, Sales and Accounts through the same
    architecture.
14. Apply the same engines to DruChi Academic.

The first implementation task must not rewrite the entire repository.
Inspect and map first, then make the smallest safe corrections needed
for the first end-to-end architecture-aligned demonstration.

------------------------------------------------------------------------

## 21. Definition of done

EAOS plugin architecture is correctly implemented when:

-   Plugins own their models, metadata, services, APIs and schemas.
-   Applications compose compatible plugins without duplicating
    definitions.
-   Subscription plans control plugin and feature entitlements.
-   Tenant/application databases are provisioned and isolated.
-   Runtime discovers the active composition and metadata.
-   Menu Engine generates navigation from metadata.
-   List View Engine generates entity lists from metadata.
-   Form View Engine generates Create/Edit/View forms from metadata.
-   Frontend and backend enforce compatible validation semantics.
-   Backend independently enforces authorization, entitlements and
    business rules.
-   Commerce and Academic reuse the same Core Engines.
-   Shared plugin identity does not compromise tenant/application data
    isolation.
-   A fresh tenant can subscribe, provision, launch and use the
    metadata-driven application.
-   Existing accepted platform functionality remains intact.

**Final governing rule:** Plugins define business capabilities and
metadata. EAOS Core Engines interpret metadata and render the
application. Applications compose plugins. Subscription governs
entitlement. Provisioning establishes the isolated runtime.
