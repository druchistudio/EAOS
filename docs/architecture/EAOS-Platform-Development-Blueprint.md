# EAOS Platform Development Blueprint

**Document ID:** EAOS-PLATFORM-BLUEPRINT-001\
**Version:** 1.0\
**Date:** 3 December 2026\
**Status:** Proposed platform baseline; first development task
authorized\
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`

## 1. Executive decision

EAOS must first provide a platform through which its owner and
developers can create and configure application products, plugins,
business models and metadata, and inspect the resulting application
definitions and previews. Only after representative application
definitions have been created and accepted should EAOS implement the
full Metadata Engines.

**DruChi Studio is the visual authoring environment for EAOS.** Extend
the existing Studio; do not create a second, disconnected designer
application. EAOS platform services and contracts provide the
authoritative capabilities behind it.

The governing sequence is:

1.  Build the EAOS Platform Development capabilities in DruChi Studio
    and EAOS platform services.
2.  Use them to define real DruChi Commerce and DruChi Academy
    applications and plugins.
3.  Review and accept the actual application definitions, models,
    metadata and design-time previews.
4.  Implement the shared client and server Metadata Engines against
    those accepted definitions.
5.  Integrate the engines with application runtime, persistence, offline
    operation and synchronization.

**EAOS-PLATFORM-001**, defined in Section 12, is authorized to start by
the user's instruction accompanying this blueprint.

## 2. Governing architecture and decisions

This blueprint carries forward established EAOS decisions; it does not
reopen them.

### 2.1 Technology baseline

  -----------------------------------------------------------------------
  Area                                Governing decision
  ----------------------------------- -----------------------------------
  Backend                             ASP.NET Core / .NET 10

  Frontend                            React + TypeScript

  Desktop shell                       Tauri 2

  Mobile shell                        Tauri 2 with Capacitor

  Database                            SQL Server / SQL Server Express

  Frontend workspace                  pnpm

  Architecture                        Modular monolith

  Development environment             DruChi Studio

  UI foundation                       DruChi Elements and approved EAOS
                                      design tokens

  Offline local storage               SQLite, following the established
                                      EAOS offline-first architecture

  Repository                          One EAOS monorepo
  -----------------------------------------------------------------------


### 2.2 Product, tenant and application-instance boundaries

-   EAOS hosts multiple application products, including DruChi Commerce
    and DruChi Academy.
-   A tenant may subscribe to multiple applications and multiple
    instances of an application.
-   One firm owns one application instance.
-   Each application instance has isolated server-side data, plugin
    composition, configuration, metadata customization and migration
    state.
-   Do not introduce cross-instance operational data access.
-   Cross-application consolidated reporting remains excluded.
-   Same-application, multi-instance consolidated reporting may be
    considered later without weakening instance isolation.
-   Keep application product definitions, subscriptions, tenant, firm
    and application-instance identities distinct.

### 2.3 Plugin boundaries

-   Plugins own their entities, business services, APIs, database
    mappings, migrations and business metadata.
-   Applications compose plugins.
-   A plugin must not access another plugin's private tables directly.
-   First-party plugins remain in the EAOS monorepo for this delivery
    stage.
-   Independent third-party plugin repositories and marketplace
    distribution are later capabilities.
-   Use explicit first-party registration; do not build a premature
    dynamic loader.
-   Preserve the approved lifecycle distinctions: Available, Entitled,
    Installed, Enabled, Disabled and Function Available.
-   Disabling a plugin must not delete data or schema. Re-enabling
    preserves data. Migrations are forward-only. Purge is a separate
    explicit process.
-   Dependency resolution must detect missing dependencies, incompatible
    versions, conflicts, cycles and ambiguous capability providers. No
    silent provider ranking or partial activation.

### 2.4 Metadata boundaries

-   The Metadata Engine is reusable EAOS infrastructure.
-   Plugins own business metadata definitions; EAOS owns shared metadata
    contracts, validation and execution infrastructure.
-   Metadata definitions must not be hardcoded into the Metadata Engine.
-   Metadata authoring and registration must exist before full execution
    engines are implemented.
-   Client and server Metadata Engines must implement the same approved
    execution semantics.
-   Ordinary locally executable calculations, validations and metadata
    behavior must not require server round-trips.
-   Offline operation must continue using locally available compatible
    metadata and local data during extended disconnection.
-   Server validation and authorization remain authoritative.
    Client-side validation and permission-aware UI do not grant server
    privileges.
-   Metadata expressions must never be arbitrary JavaScript or C#
    execution.

### 2.5 Existing accepted work to reuse

-   EAOS architecture baseline v1.2.
-   EAOS-DEV-003B design tokens and theme contexts.
-   EAOS-PRODUCT-001A tenant application shell and development
    application context.
-   P001-B-01 semantic version contracts.
-   P001-B-02 plugin manifest and first-party registration contracts.
-   P001-B-03 dependency and instance-composition contracts.
-   P001-B-04 metadata definition and schema-validation contracts,
    including approved numeric and spatial policies.

P001-B-04 implementation acceptance is recorded as 3 December 2026. D6
and D8 remain Deferred. B-04 acceptance does not authorize Metadata
Engine implementation and does not close the P001-B parent milestone.

Do not recreate or silently alter accepted contracts. If a genuine
incompatibility is discovered, document evidence and raise a focused
change proposal.

## 3. Platform purpose and users

DruChi Studio becomes the visual development workbench for creating and
maintaining EAOS application products.

It must support: - Platform owner / product architect: creates
applications, controls composition and reviews outputs. - Plugin
developer: creates plugins and owns plugin models and metadata. -
Application designer: composes plugins and configures navigation,
experience and settings. - Model designer: defines entities, fields,
relationships and database intent. - Metadata designer: defines
validation, calculations, presentation, permissions and metadata
behavior. - UI designer: designs forms, lists, details, dashboards and
reports using DruChi Elements. - Reviewer / tester: validates
definitions, previews output and records acceptance.

Role and permission enforcement uses EAOS authorization contracts.
Studio is not an independent authorization authority.

## 4. Target platform architecture

### 4.1 DruChi Studio --- visual authoring environment

Provide these work areas: - Application Workbench - Plugin Workbench -
Model Designer - Metadata Designer - UI / Experience Designer -
Validation and Diagnostics - Application Preview - Version and
Publishing controls - Development and testing tools

Studio is an authoring client. It calls supported EAOS platform APIs and
must not directly manipulate private plugin tables or bypass platform
validation.

### 4.2 EAOS platform services --- authoritative management capabilities

Services own and enforce: - Application product definitions and
versions. - Plugin identities, manifests, versions and registration. -
Application-to-plugin composition. - Model and metadata definition
identity and ownership. - Definition validation and normalization using
accepted B-04 contracts. - Draft, review and published definition
lifecycle. - Definition versioning and compatibility checks. - Package
generation and distribution contracts. - Authorization, audit and change
history. - Application-instance provisioning integration in a later
phase.

Use existing modular-monolith boundaries and contracts. Do not create a
second plugin registry, identity system, metadata schema or
configuration system.

### 4.3 Application runtime --- consumer of published definitions

The application runtime consumes approved, versioned application and
plugin definitions. It is not the authoring environment.

The full Metadata Engines are a later delivery stage. Until then, the
platform must provide useful design-time previews and structural
validation without pretending a production metadata execution engine
exists.

### 4.4 Logical architecture

``` text
DruChi Studio
  ├── Application Workbench
  ├── Plugin Workbench
  ├── Model Designer
  ├── Metadata Designer
  ├── UI / Experience Designer
  ├── Validation & Diagnostics
  └── Application Preview
          |
          | authenticated platform APIs
          v
EAOS Platform Services
  ├── Application Catalogue & Definition
  ├── Plugin Catalogue & Registration
  ├── Composition & Dependency Contracts
  ├── Model Definition Management
  ├── Metadata Definition Management
  ├── Validation & Normalization
  ├── Versioning & Compatibility
  ├── Draft / Review / Publish Lifecycle
  └── Audit & Authorization
          |
          v
Versioned Application / Plugin Definition Packages
          |
          v
EAOS Application Runtime
  ├── Application instance
  ├── Plugin composition
  ├── Client Metadata Engine (later)
  ├── Server Metadata Engine (later)
  ├── Local SQLite and offline operation
  └── Server persistence and synchronization
```

## 5. Functional capability blueprint

### 5.1 Application Workbench

Support: - Create, edit, view and version application product
definitions. - Stable application identity, code, name, description and
version. - Industry/category and product-level settings. - Branding and
theme references. - Navigation and module organization. - Plugin
composition using registered plugins. - Mandatory baseline plugin
declarations. - Dependency and capability diagnostics. - Compatibility
and supported-platform declarations. - Definition validation. - Draft,
review and publish lifecycle. - Application preview using selected
plugin definitions.

An application product definition is not a tenant's application
instance.

### 5.2 Plugin Workbench

Support: - Create and maintain first-party plugin definitions. - Stable
plugin identity and ownership. - Name, code, description, category and
version. - Manifest authoring using accepted B-02 contracts. -
Dependencies and semantic version ranges using accepted B-01/B-03
contracts. - Declared and required capabilities. - Database migration
requirements. - Owned entity/model declarations. - Metadata definition
ownership and namespace. - API and service capability declarations. -
Application compatibility. - Plugin version history and validation. -
Explicit registration; no assembly scanning or executable loading in
this phase. - Dependency and composition preview before activation.

Plugin definitions remain independently owned and reusable across
compatible applications. Applications compose plugins; they do not take
ownership of plugin-private definitions.

### 5.3 Model Designer

Support visual definition of: - Entity identity, name, code and
description. - Field identity, name, type and description. - Required
and nullable declarations as independent properties. - Default-value
declarations. - Primary identity and key intent. - Unique and other
supported constraints. - Index declarations. - Relationships and
cardinality. - Relationship ownership and parent/child declarations. -
Delete and update behavior. - Reference targets with owner and namespace
identity. - Database mapping intent and migration requirements. - Model
validation and relationship visualization. - Plugin ownership
boundaries.

Use accepted B-04 contracts; do not create a parallel model type system.

### 5.4 Metadata Designer

Provide visual authoring for: - Stable metadata definition, entity,
field and relationship identities. - Plugin-owned metadata namespace. -
Closed field type catalogue approved in B-04. - Decimal, Float and
Double declarations and approved defaults. - Explicit precision, scale
and rounding policy. - Financial field restrictions for Float and
Double. - Date, Time and UTC DateTime semantics. - Spatial declaration
using the approved initial EPSG:4326 profile. - Relationship
declarations and target references. - Required, nullable, default and
read-only declarations. - Calculated-field declarations. - Validation
declarations. - Presentation allow-list: display label, format hint,
display hint, visibility and presentation hint. - Permissions and UI
customization boundaries. - Definition version and target compatibility
information. - Validation results with stable diagnostic codes and
actionable locations.

The designer authors declarations; it does not execute production
calculations. Design-time previews may show illustrative or
fixture-driven values, clearly distinguished from runtime evaluation.

### 5.5 UI / Experience Designer

Support: - Forms and field layouts. - Lists and DataTable
configurations. - Detail views. - Lookup and relationship controls. -
Sections, tabs, groups and responsive layouts. - Visibility and
presentation conditions subject to approved metadata contracts. -
Dashboards and report layouts. - Navigation and menu composition. -
Theme and design-token references. - Accessibility and keyboard
interaction. - Preview across supported viewport sizes.

Use shared DruChi Elements and design tokens. Do not introduce a
competing component library or duplicate theme system.

### 5.6 Validation, diagnostics and testing

Provide: - Immediate editor feedback where possible. - Authoritative
backend validation. - Deterministic diagnostics and ordering. -
Cross-reference and ownership validation. - Duplicate identity
detection. - Version and compatibility validation. - Dependency and
cycle diagnostics. - Definition completeness checks. - Model and
relationship integrity checks. - Preview/test fixtures. - Regression
tests for generated definitions. - Exportable validation results and
review evidence.

Use accepted B-04 diagnostic codes and failure mapping. Do not invent
alternative codes for existing conditions.

### 5.7 Application Preview

Before publishing, the owner must inspect: - Application navigation and
module composition. - Plugin-provided entities and fields. - Forms,
lists and detail layouts. - Field labels, formatting and visibility. -
Relationship controls. - Validation behavior supported by design-time
preview. - Calculation declarations and fixture-based expected
results. - Responsive behavior and theme. - Definition and compatibility
diagnostics.

Clearly label unsupported execution behavior. Do not claim to prove
production calculation, offline or persistence behavior before the
Metadata Engines and runtime integration exist.

### 5.8 Definition lifecycle and publishing

Use:

`Draft → Validated → Owner Review → Approved → Published`

-   Drafts are editable.
-   Validation must complete before approval.
-   Published versions are immutable artifacts.
-   Changes create a new version or draft revision.
-   A published package identifies application/plugin owner, version,
    metadata version and compatibility requirements.
-   Rollback means selecting a previously published compatible version,
    not mutating historical artifacts.
-   Runtime deployment and tenant-instance upgrade are later integration
    capabilities.
-   No destructive schema downgrade or implicit data deletion.

## 6. Definition ownership, storage and packaging

### 6.1 Source ownership

-   Plugin business models and business metadata are owned by the
    plugin.
-   Application definitions own application-level composition,
    navigation, branding and application configuration.
-   Platform-level definitions own platform capabilities and catalogues.
-   Tenant/application-instance customizations are separate overlays and
    cannot redefine plugin ownership or bypass protected metadata
    boundaries.
-   A plugin cannot publish definitions for another plugin's entities.

### 6.2 Authoring and published artifacts

Distinguish: 1. **Authoring draft:** mutable working definition used by
DruChi Studio. 2. **Validated definition:** draft that passes platform
validation. 3. **Published package:** immutable, versioned artifact
consumed by runtime distribution. 4. **Instance customization:**
separately stored instance-scoped customization that follows approved
extension rules.

Studio authors through authenticated EAOS platform APIs. Do not treat
browser state or localStorage as authoritative. Use established
persistence patterns and inspect the repository before selecting
implementation details.

### 6.3 Package content

A published application/plugin definition package should carry, as
applicable: - Stable owner identity and namespace. - Application or
plugin identity and version. - Definition schema/version information. -
Entity, field and relationship declarations. - Metadata declarations. -
UI/experience declarations. - Dependencies and capabilities. - Database
migration requirements. - Compatibility requirements. - Package
integrity/version information.

Never include secrets, database connection strings or tenant-private
operational data in definition packages.

### 6.4 Versioning and compatibility

-   Reuse accepted SemanticVersion and SemanticVersionRange contracts.
-   Keep plugin version, metadata schema compatibility and database
    migration version distinct.
-   Keep instance composition version distinct from plugin version.
-   Do not silently change a published definition.
-   Do not infer compatibility solely from a higher version number.
-   Client/server runtime compatibility will be specified and enforced
    before Metadata Engine deployment.

## 7. Reference applications and acceptance fixtures

The platform must be demonstrated with real application definitions, not
only synthetic unit-test objects.

### 7.1 DruChi Commerce

Use Commerce as the primary reference because it exercises products,
inventory, purchasing, sales, accounting, pricing, tax, promotions and
offline transactions.

Mandatory baseline composition remains: - Product Catalogue -
Inventory - Purchase - Sales

Additional plugins such as Accounting and Loyalty can be added through
plugin composition. Do not silently make optional plugins mandatory.

Representative models, authored in staged increments: - Product, Brand,
Category, Unit. - Warehouse, Stock Item, Stock Movement. - Supplier,
Purchase Order, Purchase Invoice. - Customer, Sales Order, Sales
Invoice. - Tax and pricing declarations with correct plugin ownership.

Definitions must exercise Decimal financial values, non-monetary numeric
values, relationships, validations and calculated fields.

### 7.2 DruChi Academy

Use Academy as the second application to demonstrate reuse rather than
Commerce-specific design.

Representative definitions may include: - Student, Guardian. - Academic
Year, Class / Section, Subject. - Enrollment, Attendance. - Fee
structure and fee transaction.

These are planned examples, not claims that the definitions already
exist.

### 7.3 Acceptance fixture principle

At least one complete owner-reviewed vertical slice must include: -
Application definition. - Plugin composition. - Plugin-owned model. -
Entity, fields and relationships. - Metadata declarations. -
Form/list/detail presentation. - Validation diagnostics. - Preview. -
Save, reopen and version behavior.

The same accepted definition must later be used for client/server
Metadata Engine conformance tests. Do not replace it with hand-crafted
test-only definitions.

## 8. Development phases and deliverables

The following is the complete recommended delivery plan. It is ordered
to produce visible, reviewable outcomes and avoid repeated
architecture-approval rounds.

### Phase 0 --- Baseline reconciliation and implementation governance

**Purpose:** Align platform work with accepted EAOS decisions and the
actual repository.

Deliverables: - Inspect branch, HEAD, working tree and existing project
structure. - Preserve all existing modified and untracked work. - Map
DruChi Studio, Host, Contracts, PluginPlatform, Metadata and UI
capabilities. - Identify reusable APIs, services, contracts and tests. -
Record the platform workstream in current state, implementation register
and changelog. - Create one implementation plan and task breakdown for
the platform milestone.

Exit criteria: - No duplicate architecture or contract. - Existing
accepted work and in-progress changes preserved. - Repository paths,
namespaces and integration points evidenced.

### Phase 1 --- Platform Workbench foundation (first authorized task)

**Purpose:** Establish the integrated Studio workbench and a functioning
end-to-end authoring foundation.

Deliverables: - DruChi Studio workbench navigation and workspace
structure. - Application, Plugin, Model and Metadata work areas. -
Shared API-client and error/diagnostic handling using existing
packages. - Platform API integration using established backend
conventions. - Draft definition lifecycle foundation. - Initial
Application → Plugin → Entity → Field authoring vertical slice. - Save,
reopen and inspect the authored definition. - Initial design-time
preview of authored entity and field structure. - Tests and owner-review
instructions.

Exit criteria: - Owner can create an application definition in Studio. -
Owner can add/register a plugin definition using explicit
registration. - Owner can define at least one plugin-owned entity and
fields. - Owner can save, reopen and preview the definition. - Ownership
and identity are validated by platform services. - No Metadata Engine
execution is claimed or implemented.

### Phase 2 --- Application Designer

Deliverables: - Application catalogue and definition management. -
Application identity, version, category, branding and settings. -
Navigation and module composition. - Plugin composition view. -
Mandatory plugin declarations. - Dependency/capability preview using
accepted B-02/B-03 contracts. - Application validation and draft/review
lifecycle.

Exit criteria: - Application can be composed from registered plugins. -
Dependency and compatibility problems are visible before publication. -
Application definition ownership is enforced.

### Phase 3 --- Plugin Designer and Plugin Workbench

Deliverables: - First-party plugin creation and editing. - Manifest
editor using accepted contracts. - Plugin version and dependency
declarations. - Capability declarations and database migration
requirements. - Plugin-owned entity/model and metadata organization. -
Explicit registration and deterministic diagnostics. - Plugin validation
and version history.

Exit criteria: - Plugin can be authored and registered without assembly
scanning or executable loading. - Manifest conforms to accepted
contracts. - Plugin ownership and dependency rules are enforced.

### Phase 4 --- Model Designer

Deliverables: - Entity and field designer. - Relationship designer and
visual relationship map. - Type, nullability, required, default,
constraint and index declarations. - Ownership and target-reference
authoring. - Database mapping/migration intent. - Model validation and
diagnostics. - Definition import/export where supported by the package
format.

Exit criteria: - Plugin can define a meaningful business model using
accepted B-04 contracts. - Cross-plugin references and ownership
violations are detected. - Definitions can be saved, reopened and
versioned.

### Phase 5 --- Metadata Designer

Deliverables: - Complete visual authoring for B-04 metadata contracts. -
Numeric policy editor with approved defaults and overrides. - Financial
field restrictions. - Date/time and spatial declaration controls. -
Relationship and reference declarations. - Calculated-field declarations
(authoring only). - Validation declarations. - Presentation allow-list
editor. - Definition version and target compatibility editor. -
Deterministic diagnostics.

Exit criteria: - Metadata can be authored without manually constructing
test objects. - Definitions pass authoritative platform validation. -
Invalid declarations display approved diagnostic codes and locations. -
No production calculation execution is claimed.

### Phase 6 --- UI / Experience Designer

Deliverables: - Form, list, detail, dashboard and report design
surfaces. - DruChi Elements integration. - Theme and design-token
integration. - Responsive and accessibility previews. - Relationship and
lookup presentation. - Metadata-driven preview rendering. - Reusable
layout definitions and versioning.

Exit criteria: - Owner can visually configure and inspect representative
application screens. - Shared design tokens and DruChi Elements are used
consistently. - UI definitions remain separate from plugin business
ownership and runtime execution.

### Phase 7 --- Validation, diagnostics and design-time testing

Deliverables: - End-to-end application/plugin/model/metadata
validation. - Cross-reference and dependency diagnostics. -
Deterministic validation output. - Fixture-driven preview and
expected-value checks. - Regression suite for serialization, versioning
and compatibility. - Review evidence and acceptance report.

Exit criteria: - Invalid definitions are identified before
publication. - Saved definitions can be reopened and validated
deterministically. - Design-time fixture results are distinguished from
production runtime execution.

### Phase 8 --- Definition packaging, versioning and publishing

Deliverables: - Immutable versioned application/plugin definition
packages. - Package manifest and integrity checks. - Definition
export/import as approved. - Published-version catalogue. -
Compatibility declarations. - Review/approval/publish lifecycle. - Audit
history. - Safe revision and rollback selection.

Exit criteria: - Published artifacts are immutable and reproducible. -
Package ownership and versions are explicit. - No tenant secrets or
operational records are packaged. - Runtime deployment remains separate
from definition authoring.

### Phase 9 --- Reference application authoring and owner acceptance

Deliverables: - DruChi Commerce application definition created using the
platform. - Mandatory baseline plugin composition. - Representative
Commerce plugin models and metadata. - DruChi Academy application
definition demonstrating reuse. - Representative Academy models and
metadata. - Forms, lists, details and application previews. - Owner
review and acceptance evidence. - Frozen accepted definition fixtures
for engine development.

Exit criteria: - Owner confirms authored application structure and
preview match requirements. - Plugin boundaries and model ownership are
correct. - Definitions are representative enough to test Metadata
Engines. - Missing business requirements are recorded before engine
implementation.

### Phase 10 --- Shared Metadata Execution Specification

**Begins only after Phase 9 acceptance.**

Deliverables: - Shared execution semantics for client and server. -
Supported expression language and operators. - Type coercion and numeric
semantics. - Dependency graph and evaluation order. - Cycle detection
and error behavior. - Manual override lifecycle. - Validation execution
semantics. - Determinism and security rules. - Runtime and metadata
package compatibility. - Cross-runtime conformance vectors based on
accepted Commerce and Academy definitions.

Exit criteria: - One normative specification governs both runtimes. -
Specification includes executable conformance examples. - Arbitrary code
execution is prohibited. - Execution behavior is reviewed as part of the
established milestone process, not through approval of every minor task.

### Phase 11 --- Client Metadata Engine

Deliverables: - TypeScript client runtime. - Metadata package loading
and compatibility checks. - Deterministic calculation and validation
execution. - Dependency tracking and recalculation. - Manual override
and invalidation lifecycle. - Decimal implementation using approved
BigInteger coefficient/scale semantics. - Local metadata cache. -
Integration with local SQLite-backed application operation. - Shared
conformance tests.

Exit criteria: - Ordinary locally executable metadata behavior requires
no server round-trip. - Application remains functional during extended
disconnection using compatible local metadata and local data. - Results
match normative conformance tests.

### Phase 12 --- Server Metadata Engine

Deliverables: - .NET server runtime. - Same metadata semantics as client
runtime. - Authoritative validation and calculation execution. -
Server-side authorization enforcement. - Persistence integration. -
Compatibility checks and deterministic diagnostics. - Shared conformance
tests.

Exit criteria: - Server results match approved client/server conformance
tests. - Server independently validates untrusted client submissions. -
Client results are never trusted as authorization decisions.

### Phase 13 --- Offline synchronization and reconciliation

Deliverables: - Versioned metadata package synchronization. - Local
change tracking and durable pending operations. - Metadata-version and
calculation-context tracking where required. - Server acknowledgement
and retry handling. - Conflict detection and explicit resolution
policies. - Upgrade behavior for clients offline during metadata
changes. - Idempotency and duplicate submission protection. -
Auditability and recovery tests.

Exit criteria: - Client operates offline for extended periods using
compatible local definitions. - Reconnection does not silently overwrite
accepted business changes. - Incompatible metadata upgrades are handled
explicitly. - Synchronization is recoverable and testable.

### Phase 14 --- Full application runtime integration and production readiness

Deliverables: - Integration with application shell and plugin
composition. - Forms, lists, details and business operations using
metadata. - Local and server persistence. - Authorization and
entitlement integration. - Offline-first operation. -
Application-instance isolation. - Performance, security, upgrade and
recovery tests. - Production deployment and operational documentation.

Exit criteria: - Reference applications operate end-to-end. - Client and
server behavior conforms to the shared specification. - Offline and
reconnect scenarios pass acceptance tests. - Tenant and
application-instance isolation is preserved.

## 9. Milestone dependencies and sequencing rules

``` text
Phase 0
  |
Phase 1
  |
Phases 2–8: Application / Plugin / Model / Metadata / UI authoring
  |
Phase 9: Commerce + Academy definitions accepted
  |
Phase 10: Shared execution specification
  |
Phase 11: Client Metadata Engine
  |
Phase 12: Server Metadata Engine
  |
Phase 13: Offline synchronization
  |
Phase 14: Full runtime integration
```

Phases 2--8 may be delivered in coordinated increments where
dependencies permit, but do not skip authoring and validation
foundations.

Rules: - Do not implement full Metadata Engines before reference
definitions are accepted. - Do not create Commerce business metadata
inside EAOS infrastructure projects. - Do not duplicate B-04
contracts. - Do not create a second theme, UI component or
plugin-registration system. - Do not start third-party dynamic plugin
loading in this milestone. - Do not claim design-time preview is the
production runtime. - Do not weaken offline-first, tenant isolation or
application-instance isolation. - Do not begin a later phase merely
because earlier code exists; satisfy its exit criteria. - Keep task
verification and owner acceptance distinct. - Group related work into
phase-level plans and coherent reviewable increments; do not ask the
owner to approve every file or minor subtask.

## 10. Cross-cutting engineering and governance requirements

### 10.1 Repository safety

Every Cursor task must: - Confirm repository path, current branch and
HEAD before changes. - Inspect the working tree and preserve all
modified/untracked work. - Never reset, clean, stash, discard, revert,
overwrite unrelated work, switch branches, commit or push unless
explicitly authorized. - Reuse actual repository paths, namespaces,
project conventions and APIs. - Avoid speculative project
restructuring. - Report all changed files and why they changed.

### 10.2 Verification

For each implementation increment: - Run focused tests. - Run relevant
project test suites. - Run broader regression suites when scope
warrants. - Build the solution. - Run applicable typecheck, lint and
frontend build. - Exercise UI and API where applicable. - Record exact
commands, exit codes, counts and durations. - Distinguish tests run from
tests merely compiled. - Distinguish Cursor-reported evidence from
independent owner review. - Never claim persistence, offline, browser or
runtime verification unless actually performed.

### 10.3 Documentation and traceability

Keep these authoritative records aligned: - `EAOS-CURRENT-STATE.md` -
`EAOS-IMPLEMENTATION-REGISTER.md` - `EAOS-CHANGELOG.md` - Platform
milestone/task specifications and implementation reports

Record decisions, scope, APIs/contracts, data model, files changed,
tests, limitations, outstanding issues and handoff status. Preserve
historical reports; append corrections rather than rewriting historical
evidence.

### 10.4 Lifecycle

Use the established governance lifecycle:

`Proposed → Specified → Owner Approved → Authorized → Implementing → Verification → Owner Review → Accepted/Closed`

This blueprint authorizes the first task only. Later implementation
increments follow the phase plan and normal verification/acceptance
process; the owner is not asked to approve every low-level subtask.

## 11. Consolidated owner approval points

These are the strategic choices that merit explicit owner confirmation.
Recommended options are provided to avoid repeated design rounds.

  ----------------------------------------------------------------------------
                     \# Approval point   Recommended option  Reason
  --------------------- ---------------- ------------------- -----------------
                      1 Development      **Extend DruChi     Reuses Studio and
                        environment      Studio** as the     avoids a
                                         single visual EAOS  disconnected
                                         development         designer.
                                         workbench           

                      2 Metadata         **Plugin-owned      Preserves plugin
                        ownership        business metadata;  boundaries and
                                         EAOS-owned shared   reuse; consistent
                                         contracts and       with accepted
                                         engines**           architecture.

                      3 Authoring        **Mutable drafts,   Supports safe
                        lifecycle        validated revisions review,
                                         and immutable       reproducibility
                                         published           and offline
                                         packages**          distribution.

                      4 Definition       **Studio authors    Prevents
                        source of truth  through EAOS APIs;  browser-local
                                         platform services   state becoming
                                         persist drafts;     authoritative.
                                         published artifacts 
                                         are versioned       
                                         packages**          

                      5 Reference        **Commerce first,   Commerce
                        applications     Academy second**    exercises
                                                             financial,
                                                             inventory and
                                                             offline behavior;
                                                             Academy
                                                             demonstrates
                                                             reuse.

                      6 Metadata runtime **One normative     Fits the approved
                                         execution           stack and enables
                                         specification with  offline execution
                                         TypeScript client   and conformance.
                                         and .NET server     
                                         implementations**   

                      7 First-party      **Explicit          Consistent with
                        plugin loading   registration only;  accepted B-02 and
                                         defer dynamic       current platform
                                         loading and         maturity.
                                         third-party runtime 
                                         loading**           

                      8 First task scope **Application →     Produces a
                                         Plugin → Entity →   visible, testable
                                         Fields →            result without
                                         save/reopen →       prematurely
                                         preview**           implementing the
                                                             engines.
  ----------------------------------------------------------------------------

**Recommended decision:** Approve all eight recommended options as the
platform baseline. They preserve the existing EAOS architecture and
require no new technology-stack decision. If no option is changed,
proceed using these defaults rather than reopening each point in
separate approval rounds.

## 12. First development task --- authorized

### EAOS-PLATFORM-001: DruChi Studio Platform Workbench Foundation and Authoring Vertical Slice

**Status:** Authorized to Start\
**Authorization date:** 3 December 2026\
**Parent:** EAOS Platform Development milestone\
**Execution agent:** Cursor\
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`

### 12.1 Objective

Deliver the first working EAOS development-platform slice inside DruChi
Studio. The owner must be able to create an application definition,
compose it with an explicitly registered plugin, define a plugin-owned
entity and fields, save the draft, reopen it and inspect a design-time
preview.

This is an implementation task, not another architecture-only or
documentation-only task.

### 12.2 Required scope

1.  Perform repository and working-tree preflight.
2.  Inspect existing DruChi Studio, EAOS.Host, Contracts,
    PluginPlatform, Metadata, UI packages and relevant tests.
3.  Reuse accepted application-context, plugin manifest, registration,
    semantic-version, metadata identity and validation contracts.
4.  Establish Studio workbench navigation and workspace areas for
    Applications, Plugins, Models, Metadata and Preview.
5.  Implement the first usable Application Definition authoring flow.
6.  Implement the first usable Plugin Definition authoring/registration
    flow using explicit first-party registration.
7.  Implement a first Entity and Field authoring flow using accepted
    B-04 contracts.
8.  Enforce trusted plugin ownership and metadata namespace rules
    through platform services.
9.  Save and reopen the authored draft through supported EAOS APIs and
    the established persistence approach.
10. Provide a design-time preview showing application, plugin, entity
    and field structure.
11. Provide validation diagnostics and useful error handling.
12. Add focused automated tests and update authoritative governance
    records.
13. Provide exact launch instructions, URLs/ports, test results,
    changed-file list and owner-review steps.

### 12.3 Explicit non-goals

Do not implement: - Production client or server Metadata Engine. -
Calculation expression execution. - Full metadata-driven production
forms or business transactions. - Production tenant provisioning or
production tenant resolution. - Dynamic plugin assembly loading. -
Third-party plugin marketplace. - Unapproved new database or persistence
architecture. - Replacement for existing AppConfiguration or Theme
systems. - Changes to accepted B-01 through B-04 contracts unless a
concrete defect is demonstrated and separately documented. - P001-B-05
implementation.

### 12.4 Acceptance criteria

The task is complete for owner review when: - DruChi Studio launches
using the existing supported development setup. - The new workbench is
navigable and uses existing DruChi Elements and approved design
tokens. - A user can create and save an application definition. - A user
can add an explicitly registered plugin to the application. - A plugin
can own an entity definition. - A user can define fields using B-04 type
and identity contracts. - Invalid ownership or namespace declarations
are rejected with approved diagnostics. - The saved definition can be
reopened without loss or identity drift. - A design-time preview
accurately displays the saved definition. - Tests cover creation,
validation, persistence/reopen, registration and preview data. -
Relevant tests and solution/frontend builds pass, or pre-existing
failures are clearly evidenced and isolated. - Working tree is
preserved; no unauthorized Git operations occur. - Current state,
implementation register and changelog agree on task status. - Cursor
supplies an owner-review handoff with launch and verification
instructions.

### 12.5 Cursor execution brief

> Implement **EAOS-PLATFORM-001: DruChi Studio Platform Workbench
> Foundation and Authoring Vertical Slice** in
> `D:\GitHub\EAOS\DruChi-EAOS`, following
> `EAOS-PLATFORM-BLUEPRINT-001.md`.
>
> This task is authorized. Start with a read-only preflight: confirm
> repository path, branch, HEAD, modified files and untracked files.
> Preserve the entire existing working tree. Do not reset, clean, stash,
> discard, revert, overwrite unrelated work, switch branches, commit or
> push.
>
> Inspect the actual repository before choosing paths, namespaces or
> APIs. Reuse existing DruChi Studio, EAOS.Host, Contracts,
> PluginPlatform, Metadata, DruChi Elements, API client and accepted
> P001-B-01 through B-04 contracts. Do not create duplicate contracts,
> registries, configuration systems, theme systems or UI libraries.
>
> Implement a working end-to-end authoring vertical slice: create an
> application definition; add an explicitly registered plugin; define a
> plugin-owned entity and fields using accepted metadata contracts; save
> the draft through supported EAOS platform APIs and persistence; reopen
> it; and display a design-time preview. Enforce trusted ownership and
> namespace validation on the server. Provide deterministic diagnostics
> and automated tests.
>
> Establish Studio workbench navigation for Applications, Plugins,
> Models, Metadata and Preview, but keep this task's fully functional
> scope to the first vertical slice. Other work areas may be identified
> as subsequent phase capabilities; do not present nonfunctional
> placeholders as completed features.
>
> Do not implement Metadata Engines, calculation execution, production
> business transactions, dynamic plugin loading, third-party
> marketplace, production tenant provisioning or P001-B-05. Do not alter
> accepted B-04 decisions. If a real repository conflict prevents reuse
> of an accepted contract, stop that specific change, document evidence
> and propose the smallest correction rather than silently changing
> architecture.
>
> Run focused tests, relevant project suites, solution build, frontend
> typecheck/lint/build and applicable UI/API checks. Report exact
> commands, exit codes, test counts and limitations. Do not claim a test
> ran if it was only compiled.
>
> Update `EAOS-CURRENT-STATE.md`, `EAOS-IMPLEMENTATION-REGISTER.md`,
> `EAOS-CHANGELOG.md` and the task implementation report consistently.
> Preserve historical reports. Finish with exact changed files, API/data
> contracts, test evidence, known limitations, launch URLs/ports and a
> step-by-step owner-review procedure.
>
> Stop at **Implementation Complete --- Pending Owner Review**. Do not
> begin the next task or phase automatically.

### 12.6 Required handoff

Cursor must return: - Preflight evidence. - Architecture/repository
mapping. - Implementation summary. - Changed-file list. - API and
persistence contracts. - Test/build/typecheck/lint results. - Known
limitations. - Exact launch instructions and URLs. - Owner-review
walkthrough. - Updated governance records. - Confirmation that no
unauthorized Git operation occurred.

## 13. Definition of platform success

The EAOS Platform Development milestone is successful when the owner can
use DruChi Studio to create and maintain real application products and
plugins, define their business models and metadata, design their user
experience, validate definitions, preview the generated application and
publish immutable versioned definitions.

The following must be demonstrable before Metadata Engines are
authorized: 1. A Commerce application assembled from its plugins. 2.
Plugin-owned Commerce models and metadata. 3. An Academy application
demonstrating platform reuse. 4. Real relationships, numeric policies,
validations and calculated-field declarations. 5. Forms, lists and
detail previews. 6. Definition save/reopen/version behavior. 7. Clear
validation diagnostics and owner acceptance of resulting definitions.

The Metadata Engines then implement a known, accepted platform contract
rather than speculative infrastructure.

## 14. Final governing principle

**Create the platform first. Define real applications, plugins, models
and metadata through that platform. Let the owner inspect and accept the
resulting application definitions. Then implement the client and server
Metadata Engines against those real definitions, with offline-first
operation and cross-runtime conformance as mandatory requirements.**

This is the governing recommendation for the EAOS Platform Development
workstream. The first task is authorized as specified in Section 12;
subsequent phases remain subject to their dependencies and acceptance
criteria.
