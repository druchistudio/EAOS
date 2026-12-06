# EAOS-PRODUCT-001B — Application Composition and Plugin Foundation

**Specification version:** 1.0  
**Date:** 2 December 2026  
**Status:** Revised specification — submitted for final owner review  
**Milestone:** EAOS-PRODUCT-001  
**Predecessor:** EAOS-PRODUCT-001A — Owner Accepted  
**Implementation authorization:** NOT GRANTED  
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`

---

# 1. Purpose

P001-B establishes the foundation for composing EAOS applications from reusable first-party plugins and defining the metadata contracts required by the reusable EAOS Metadata Engine.

The increment covers:

1. Application definitions and versioning.
2. Application-instance contracts and identity.
3. Plugin manifests and explicit registration.
4. Mandatory and optional plugin declarations.
5. Plugin dependency contracts and recursive dependency resolution.
6. Instance-specific plugin composition and lifecycle.
7. Plugin ownership and database boundaries.
8. Reusable EAOS Metadata Engine contracts.
9. Metadata-driven UI generation.
10. Shared metadata-driven validation.
11. Projection metadata and authorization invariants.
12. Permission and entitlement integration boundaries.
13. DruChi Elements integration.
14. Contract tests, acceptance criteria and implementation sequence.

This specification establishes the contracts and architecture for later application and business-domain increments.

It does not implement Product Catalogue, Inventory, Purchase, Sales, POS, Payments, Invoicing, database provisioning, subscription billing or Marketplace functionality.

# 2. Approved architectural baseline

| Area | Approved technology or direction |
|---|---|
| Backend | ASP.NET Core / .NET 10 |
| Frontend | React + TypeScript |
| Desktop | Tauri 2 |
| Mobile | Tauri 2 with Capacitor |
| Database | SQL Server |
| Architecture | Modular monolith |
| First-party plugins | EAOS monorepo |
| Third-party plugins | Future independent repositories |
| UI foundation | DruChi Elements |
| Design system | Canonical EAOS design tokens |
| Application composition | Explicit first-party registration |
| Metadata | Reusable EAOS infrastructure |
| Validation | Shared metadata-driven validation |
| Workflow | Optional, not mandatory for every entity |
| Cross-application reporting | Excluded |

These decisions are locked for this increment. Do not introduce Vue, Electron or .NET MAUI.

Do not introduce a dynamic plugin loader, Marketplace runtime, arbitrary third-party code execution or speculative microservice architecture.

# 3. Application and application-instance model

## 3.1 Application hierarchy

The application context is:

Tenant → Application → Business/Firm → Application Instance

Approved rules:

- A tenant may subscribe to multiple applications.
- A tenant may have multiple instances of the same application.
- One firm belongs to exactly one application instance.
- Each application instance has its own isolated database.
- Each application instance has independent plugin composition, configuration, metadata customization, entitlement state and migration state.
- Two instances may use the same plugin implementation but never share operational data.
- Cross-application data sharing is prohibited by the operational isolation model.

## 3.2 Application definition

An application definition is a platform-level product definition.

It must support:

| Property | Purpose |
|---|---|
| ApplicationId | Stable immutable identity |
| Code | Unique application code |
| Name | Display name |
| Version | Semantic application definition version |
| Description | Application description |
| MandatoryPlugins | Required baseline plugin declarations |
| OptionalPlugins | Optional plugin declarations |
| SupportedCapabilities | Supported capability declarations |
| MetadataNamespace | Application metadata namespace |
| Status | Application availability |

Application definition versions use Semantic Versioning: Major.Minor.Patch.

Application definition versioning is independent of plugin versioning and application-instance composition versioning.

## 3.3 Application-instance identity

An application instance has an immutable `ApplicationInstanceId`.

It is associated with exactly one:

- Tenant.
- Application.
- Firm.

A firm cannot be assigned to multiple application instances.

An existing application instance must not be repurposed to represent another application or firm. Such a change requires a new application instance.

The logical contract includes:

- ApplicationInstanceId.
- TenantId.
- ApplicationId.
- FirmId.
- InstanceCode.
- InstanceStatus.
- CompositionVersion.
- MetadataVersion.
- ConfigurationVersion.

The server resolves trusted application-instance context. Browser-supplied identifiers are never authoritative.

## 3.4 Instance isolation

All application-instance operations must execute within a validated instance context.

The platform must prevent:

- Access to another instance's database.
- Access to another instance's plugin configuration.
- Access to another instance's metadata customization.
- Access to another instance's entitlement state.
- Cross-instance plugin data access.
- Arbitrary database selection by browser or plugin input.

# 4. Plugin foundation

## 4.1 Plugin ownership

A plugin owns its business-domain implementation, including:

- Business entities.
- Domain services.
- API endpoints.
- Database mappings.
- Metadata declarations.
- Validation declarations.
- Calculations.
- Lookups.
- Reports.
- Custom functions.
- Permission declarations.
- UI contributions.
- Optional workflow definitions.

A plugin must not access another plugin's private tables.

Cross-plugin communication uses published contracts, public services and declared capabilities.

The Metadata Engine is shared EAOS infrastructure. Plugins must not implement competing metadata engines.

## 4.2 First-party plugin strategy

First-party plugins reside in the EAOS monorepo.

P001-B uses explicit first-party registration. Registration must be deterministic, validated and discoverable at startup.

Do not rely on runtime assembly scanning as the only registration mechanism.

Do not load downloadable assemblies or arbitrary third-party plugin code.

Third-party plugin distribution and execution require a separate future Marketplace and CLI specification.

## 4.3 Plugin manifest

Each first-party plugin declares a manifest containing:

| Property | Description |
|---|---|
| PluginId | Stable unique identity |
| Code | Unique plugin code |
| Name | Display name |
| Version | Semantic plugin version |
| Description | Plugin purpose |
| Publisher | Plugin owner |
| SupportedApplications | Compatible applications |
| Dependencies | Required plugin/capability dependencies |
| DeclaredCapabilities | Capabilities provided |
| RequiredCapabilities | Capabilities consumed |
| DatabaseRequirements | Declared persistence requirements |
| MetadataDeclarations | Metadata contributed |
| ValidationDeclarations | Validation declarations |
| PermissionDeclarations | Permission declarations |
| ReportDeclarations | Report definitions |
| FunctionDeclarations | Custom functions |
| UiContributions | Supported UI contributions |
| WorkflowDeclarations | Optional workflows |
| Compatibility | Supported EAOS contract/runtime versions |

The manifest is a declaration contract. It does not execute arbitrary code.

## 4.4 Plugin identity and compatibility

Plugin identity remains stable across releases.

Plugin version uses Semantic Versioning and declares:

- Compatible EAOS contract versions.
- Compatible application versions.
- Required dependency versions.
- Supported metadata schema versions.

Plugin version, application version, metadata version, composition version and migration version are independent.

Version constraints must be checked before activation or upgrade.

A plugin upgrade must not silently change an existing application's composition.

# 5. Mandatory and optional plugin composition

## 5.1 Mandatory plugins

Each application declares its mandatory baseline plugins.

The DruChi Commerce mandatory baseline is:

1. Product Catalogue.
2. Inventory.
3. Purchase.
4. Sales.

Mandatory plugins cannot be disabled while the application instance is active.

This is a composition declaration, not authorization to implement these business plugins within P001-B.

## 5.2 Optional plugins

Optional plugin selection is per application instance.

An optional plugin may be selected only when:

- It is compatible with the application.
- The instance is entitled to use it.
- Required dependencies are available.
- Version constraints are satisfied.
- Required capabilities are available.
- Required configuration prerequisites are satisfied.

Two instances of the same application may have different optional plugin compositions.

## 5.3 Plugin lifecycle states

Keep the following states distinct:

| State | Meaning |
|---|---|
| Available | Plugin exists in the approved catalogue |
| Entitled | Subscription permits use |
| Installed | Instance setup has been applied |
| Enabled | Normal plugin operations are permitted |
| Disabled | Installed, but normal operations are blocked |
| Function Available | A declared function is available under its entitlement and dependency conditions |

Do not collapse these concepts into one Boolean.

## 5.4 Recursive dependency resolution

Dependencies support:

- Plugin-to-plugin dependencies.
- Plugin-to-capability dependencies.
- Recursive dependency resolution.
- Semantic version constraints.
- Compatibility checks.
- Conflict detection.
- Dependency cycle detection.
- Missing dependency reporting.
- Incompatible version reporting.
- Dependency explanation before confirmation.

The resolver must produce a deterministic dependency graph.

The complete graph must be validated before any composition change is applied.

A failed resolution must not leave an application instance partially composed or partially activated.

Already included dependencies must not be billed again. Shared dependencies are charged only once within the applicable billing scope.

The exact billing calculation belongs to P001-E.

Where an optional plugin is offered as a paid add-on, the user must see its price and required dependencies before confirmation. The actual subscription and billing behavior belongs to P001-E and P001-F.

## 5.5 Disable, re-enable and uninstall

Approved rules:

- Disabling a plugin does not delete data.
- Disabling does not drop tables.
- Disabling does not downgrade migrations.
- Normal operational access is blocked while disabled.
- Historical read-only access is permitted only when separately entitled.
- Re-enabling preserves existing data.
- Re-enabling applies necessary forward upgrades only.
- Uninstall retains schema and data by default.
- Permanent purge requires a separate explicit authorization and retention workflow.
- A required dependency cannot be disabled while another enabled plugin requires it unless a valid alternative dependency is supplied.

# 6. Plugin database ownership and migration boundaries

Each plugin owns its database mappings and migration declarations.

Application-instance provisioning and migration orchestration coordinate plugin migrations.

Required rules:

1. Each application instance has independent migration state.
2. Each plugin has independent migration history within that instance.
3. Mandatory plugin migrations are required during instance provisioning.
4. Optional plugin migrations are applied only when that plugin is installed for the instance.
5. Optional migrations are not applied simply because the plugin is available.
6. Disabling a plugin does not reverse migrations.
7. Migration failures preserve execution history and partial-state information.
8. Recovery supports forward repair.
9. Migration history identifies tenant, application, instance, plugin, plugin version, migration version, execution status and history.

P001-B defines the declaration and contract boundary. Database provisioning and migration execution belong to P001-D.

# 7. EAOS Metadata Engine

## 7.1 Purpose

The Metadata Engine is reusable EAOS platform infrastructure.

Plugins declare business metadata. EAOS provides the shared metadata interpretation, validation and UI-generation infrastructure.

Metadata is not implemented separately in each plugin.

## 7.2 Metadata versioning

Keep these versions independent:

1. Metadata schema version.
2. Metadata definition version.
3. Plugin version.
4. Application definition version.
5. Application-instance composition version.
6. Database migration version.

A plugin upgrade must not automatically invalidate instance-specific UI customizations.

Compatibility must be validated explicitly.

## 7.3 Metadata categories

| Category | Purpose |
|---|---|
| Entity | Business entity identity and ownership |
| Field | Type, constraints and presentation hints |
| Relationship | Parent/child and other declared relationships |
| Lookup | Reference data definitions |
| Form | Form layout |
| List/Table | List and table layout |
| Detail | Entity detail presentation |
| Validation | Field, entity and business validation declarations |
| Calculation | Declared calculations |
| Action | Entity and UI actions |
| Permission | Permission requirements |
| Entitlement | Subscription-gated capabilities |
| Report | Report metadata |
| Custom Function | Reusable function declarations |
| Workflow | Optional workflow definitions |
| Projection | UI customization over an existing parent entity |

Metadata uses stable identifiers and explicit versions.

Metadata definitions must be validated before activation. Invalid metadata is rejected as a complete definition; partial activation is prohibited.

## 7.4 Entity metadata

Entity metadata defines:

- Entity identity.
- Owning plugin.
- Metadata schema and definition versions.
- Field definitions.
- Relationship definitions.
- Lookup definitions.
- Validation declarations.
- Calculation declarations.
- Permission references.
- Supported UI presentation declarations.
- Optional workflow association.

A plugin cannot redefine another plugin's private entity.

Cross-plugin references must use declared public contracts.

## 7.5 Field metadata

Field metadata supports:

- Stable field identifier.
- Display label.
- Data type.
- Required/optional status.
- Nullability.
- Default value declaration.
- Length and precision constraints.
- Format and display hints.
- Lookup association.
- Relationship association.
- Validation references.
- Read-only/computed indication.
- Visibility and presentation hints.

Business semantics and visual presentation must remain distinct.

A UI customization cannot change field data types or business semantics.

## 7.6 Relationship metadata

Relationship declarations describe:

- Source entity and field.
- Target entity and field.
- Cardinality.
- Ownership direction.
- Parent/child behavior.
- Delete and update constraints where applicable.
- Lookup eligibility.
- Projection eligibility.

Child fields can be selected in a Projection only through explicitly declared eligible relationships and subject to authorization.

## 7.7 Metadata-driven UI generation

Metadata generation supports common screens:

- List/table.
- Create form.
- Edit form.
- Detail view.
- Search and filter.
- Lookup controls.
- Standard actions.

The renderer uses React and DruChi Elements.

The architecture is hybrid:

- Metadata-driven rendering for common business screens.
- Custom React components for specialized screens such as POS terminals, manufacturing workbenches and specialized dashboards.

Custom screens must use shared metadata, validation, permission and entitlement contracts where applicable.

The UI renderer is not the authority for security or business validation.

## 7.8 Metadata resolution precedence

The approved precedence is:

1. Plugin base metadata.
2. Application-level metadata defaults.
3. Application-instance customizations.
4. Permitted user presentation preferences.

Higher-level customization may override only permitted presentation properties.

Customization must not change:

- Business semantics.
- Field data types.
- Mandatory business validation.
- Authorization.
- Persistence behavior.
- Plugin ownership.

Plugin base metadata remains separate from application-instance customization records.

## 7.9 Customization ownership

Application administrators manage application-instance metadata customizations through UIC, subject to:

- Parent entity permissions.
- Applicable entitlements.
- Tenant and application-instance boundaries.

Ordinary users do not gain customization authority merely by having business-data access.

Individual user presentation preferences are a separate future capability and cannot override security or business metadata.

# 8. Shared metadata-driven validation engine

## 8.1 Purpose

EAOS provides one reusable validation infrastructure.

Plugins declare validation requirements; EAOS interprets and executes them.

Plugins must not create competing validation engines for common metadata-driven validation.

## 8.2 Validation categories

### Field validation

- Required.
- Data type.
- Length.
- Minimum and maximum.
- Numeric precision and scale.
- Format.
- Pattern.
- Allowed values.
- Lookup existence.

### Conditional validation

- Required when another field has a specified value.
- Mutually exclusive fields.
- Dependent field constraints.
- Conditional visibility and requiredness where supported.

### Cross-field validation

- Date ranges.
- Numeric comparisons.
- Related-field consistency.
- Declared field dependencies.

### Entity/business validation

- Business-specific rules.
- Relationship constraints.
- State-dependent rules.
- Duplicate detection where declared.
- Domain service validation.

### Server-side validation

- Authoritative business rules.
- Tenant and application-instance boundaries.
- Authorization and entitlement checks.
- Relationship and reference integrity.
- Concurrency checks.
- Transaction consistency.

## 8.3 Frontend and backend responsibility

Frontend validation provides immediate user feedback.

Backend validation is authoritative.

The server independently validates all business-critical conditions. It must never rely on browser-side validation.

Frontend validation cannot bypass server authorization, entitlement checks or business rules.

## 8.4 Validation result contract

Validation results support:

- Stable error code.
- Field identifier where applicable.
- Human-readable message.
- Validation category.
- Severity.
- Optional localization parameters.
- Optional related-field references.
- Correlation identifier where applicable.

Multiple validation errors can be returned together.

Validation failures must remain distinguishable from authorization failures, entitlement failures, concurrency conflicts and infrastructure errors.

## 8.5 Validation execution boundaries

Distinguish:

- Metadata/schema validation.
- Client-side input validation.
- Server-side entity validation.
- Domain service validation.
- Persistence/database constraint failures.

The server executes validation at the correct business transaction boundary.

# 9. Projection system

## 9.1 Definition

A Projection is a metadata-defined UI view over an existing parent entity.

A Projection is not a new business entity.

It creates no new database table, independent persistence record type or separate data store.

## 9.2 Projection capabilities

A Projection may:

- Select parent entity fields.
- Select eligible fields from declared child-table relationships.
- Define its own name.
- Define its own list/table layout.
- Define its own form layout.
- Define field ordering and presentation.
- Use permitted UI presentation options.
- Reuse parent metadata, validation, calculations, lookups and relationship definitions.

## 9.3 Projection invariants

A Projection must:

1. Reuse parent entity metadata.
2. Reuse parent validation rules.
3. Reuse parent calculations.
4. Reuse parent lookup definitions.
5. Reuse parent relationship definitions.
6. Save through the parent's normal persistence and domain service.
7. Inherit parent entity permissions.
8. Never elevate access.
9. Preserve mandatory parent fields.
10. Require mandatory fields to be selected or supplied through valid defaults.
11. Remain limited to UI customization.
12. Restrict child fields to eligible declared relationships and authorized fields.

A Projection must not:

- Change field data types.
- Change business rules.
- Remove mandatory validation.
- Change persistence behavior.
- Introduce independent entity identity.
- Create an independent database table.
- Bypass parent authorization.
- Expose unauthorized child-table fields.

## 9.4 Projection metadata contract

The Projection definition identifies:

- ProjectionId.
- Projection name.
- Parent entity identifier.
- Owning plugin.
- Metadata version.
- Selected parent fields.
- Selected child relationship fields.
- List/table layout.
- Form layout.
- Valid default declarations.
- Customization ownership and scope.
- Permission requirements.

The Projection definition is validated against parent metadata before activation.

## 9.5 UIC permission

UIC means UI Customization.

UIC grants access to entity Projection/UI customization functionality.

UIC does not grant business-data access.

Projection inherits parent entity permissions and cannot elevate authorization.

CSV (CreateSubviews) is not part of the approved permission catalogue and must not be implemented.

## 9.6 AI-assisted Projection design

An AI-assisted designer may propose a Projection using parent entity and eligible child-table metadata.

AI output is only a proposal.

Generated metadata must pass standard:

- Metadata schema validation.
- Parent relationship validation.
- Mandatory-field validation.
- Authorization validation.
- Entitlement validation.
- Projection invariant validation.

AI-generated metadata cannot bypass checks or directly modify business persistence.

AI integration is not implemented in P001-B.

# 10. Permission and authorization model

## 10.1 Approved permission catalogue

The approved permission catalogue is:

| Permission | Identifier | Purpose |
|---|---|---|
| Read | R | Read entity data |
| VisibleInMenu | VIM | Controls menu visibility only |
| Create | C | Create entity data |
| Update | U | Update entity data |
| Delete | D | Delete entity data |
| Print | P | Print entity data |
| Import | I | Import entity data |
| Export | E | Export entity data |
| Share | S | Share entity data |
| UI Customization | UIC | Access Projection/UI customization functionality |
| GlobalAccess | Object | Authenticated-user operation-level access |
| UnauthorisedAccess | Object | Authenticated and unauthenticated operation-level access |

**Removed permissions:**

- View (V) — same as Read (R); no separate permission.
- CreateSubviews (CSV) — removed from the permission catalogue.

Read and View are not separate concepts in the implementation. Use Read (R).

## 10.2 Role/user permissions

Read, Create, Update, Delete, Print, Import, Export, Share and UIC are assignable through Roles or directly to Users, according to the approved permission model.

Read is granted through Roles or direct User assignment.

VisibleInMenu controls menu visibility only and is never an authorization boundary.

CreatedBy is not Owner.

A null Owner does not automatically grant unrestricted access.

Role permissions take precedence over user-level permissions. The detailed merge/deny algorithm must not be invented beyond this approved rule; it must be explicitly specified before implementation where conflicting assignments affect an operation.

## 10.3 GlobalAccess object

GlobalAccess is an operation-level access configuration object, not a role or user permission assignment.

Its approved structure is:

    GlobalAccess: {
      Read: false,
      Create: false,
      Update: false,
      Delete: false
    }

Semantics:

- GlobalAccess.Read = true: any authenticated/authorised user can read the entity data without requiring an individual Read assignment.
- GlobalAccess.Create = true: any authenticated/authorised user can create entity records.
- GlobalAccess.Update = true: any authenticated/authorised user can update entity records.
- GlobalAccess.Delete = true: any authenticated/authorised user can delete entity records.

GlobalAccess does not bypass tenant boundaries, application-instance boundaries, data isolation, or unrelated authorization requirements.

GlobalAccess does not mean unrestricted access to every tenant or instance.

## 10.4 UnauthorisedAccess object

UnauthorisedAccess is an operation-level access configuration object, not a role or user permission assignment.

Its approved structure is:

    UnauthorisedAccess: {
      Read: false,
      Create: false,
      Update: false,
      Delete: false
    }

Semantics:

- UnauthorisedAccess.Read = true: any user, authenticated or unauthenticated, can read the entity data.
- UnauthorisedAccess.Create = true: the corresponding operation may be performed without authentication.
- UnauthorisedAccess.Update = true: the corresponding operation may be performed without authentication.
- UnauthorisedAccess.Delete = true: the corresponding operation may be performed without authentication.

UnauthorisedAccess is an explicit public-access configuration. It does not automatically make every field or relationship public.

Public access must remain within explicitly approved data projections and must preserve tenant and application-instance boundaries.

All UnauthorisedAccess flags default to false.

Unauthorised Create, Update and Delete require explicit security approval and appropriate anti-abuse, input-validation, rate-limiting and audit controls before activation.

## 10.5 Effective operation evaluation

For Read, the evaluation model is:

**Unauthenticated request:**

1. Check UnauthorisedAccess.Read.
2. If true, allow the explicitly approved public read projection within the correct tenant and application-instance boundary.
3. Otherwise deny.

**Authenticated request:**

1. Check UnauthorisedAccess.Read.
2. If true, allow the explicitly approved read operation within the correct tenant and application-instance boundary.
3. Otherwise check GlobalAccess.Read.
4. If true, allow the operation within the authenticated user's authorized tenant/application-instance context.
5. Otherwise evaluate Read through Role or direct User assignment.
6. If none grants Read, deny.

For Create, Update and Delete, use the corresponding operation flag and the same identity and isolation principles.

GlobalAccess applies to authenticated users. UnauthorisedAccess applies to authenticated and unauthenticated users.

Print, Import, Export and Share continue to use their respective role/user permissions unless a separately approved extension is defined.

Neither GlobalAccess nor UnauthorisedAccess bypasses:

- Tenant isolation.
- Application-instance isolation.
- Data ownership and other mandatory business constraints.
- Server-side validation.
- Transaction consistency.
- Audit requirements.
- Explicit field-level restrictions.

## 10.6 Permission evaluation precedence and safety

The authorization implementation must preserve the distinction between:

- Role/user permissions.
- GlobalAccess operation flags.
- UnauthorisedAccess operation flags.
- UIC customization permission.
- Tenant and application-instance security boundaries.

VIM is only presentation metadata.

UIC does not grant business-data permissions.

Projection inherits the parent entity's permissions.

# 11. Workflow contracts

Workflow definitions are optional.

Not every entity or plugin requires a workflow.

Where declared, workflow metadata may describe:

- Workflow identity and version.
- Applicable entity.
- States.
- Transitions.
- Transition conditions.
- Required permissions.
- Required actions.
- Validation requirements.

The Metadata Engine does not require every entity to declare a workflow.

A full workflow runtime is outside P001-B unless separately authorized.

# 12. DruChi Elements integration

The Metadata Engine integrates with the existing DruChi Elements package.

Metadata-to-component mapping must support existing standard components, including:

- Button.
- Typography.
- Form controls.
- DataTable.
- Lookup controls where supported.
- Standard layout primitives.

The existing canonical design tokens and Admin/CMS theme contexts remain authoritative.

Do not introduce a second design system or duplicate component implementations.

The integration must distinguish:

- Metadata interpretation.
- Component selection.
- Component rendering.
- Validation execution.
- Authorization decisions.

The UI renderer cannot become the authority for security or business validation.

Custom React screens must consume shared EAOS metadata, validation, permission and entitlement contracts where applicable.

# 13. Logical contract boundaries

These are logical contract boundaries. They do not authorize creating every project or file listed here.

| Contract boundary | Responsibility |
|---|---|
| Application Definition | Application identity, version and supported plugins |
| Application Instance | Tenant/application/firm/instance relationship |
| Plugin Manifest | Plugin identity, version and declarations |
| Plugin Registration | Explicit first-party registration |
| Plugin Dependency | Required plugin and capability relationships |
| Plugin Composition | Instance-specific plugin selection and lifecycle |
| Metadata Definition | Entity, field, relationship and UI declarations |
| Metadata Validation | Metadata schema and compatibility checks |
| Validation Definition | Shared validation rule declarations |
| Validation Result | Standardized validation response |
| Projection Definition | Parent entity UI customization |
| Permission Reference | Role/user and operation-level access declarations |
| Capability Definition | Reusable capability contract |
| Workflow Definition | Optional workflow metadata |

These boundaries must remain independently testable and versionable.

# 14. Repository organization and implementation boundaries

The implementation must reuse the existing repository structure and project conventions.

Previously proposed logical locations include:

- `src/server/EAOS.Contracts/`
  - Application and instance contracts.
  - Plugin manifest and composition contracts.
  - Metadata contracts.
  - Validation contracts.
  - Projection contracts.

- `src/server/EAOS.Metadata/`
  - Metadata definition model.
  - Metadata schema validation.
  - Metadata resolution boundary.
  - Projection validation.

- `src/server/EAOS.PluginPlatform/`
  - First-party plugin registration.
  - Plugin dependency contracts.
  - Composition contracts.

- `src/server/EAOS.Core/`
  - Approved shared platform abstractions only.

- `src/clients/web/`
  - Reusable metadata-driven UI integration using existing packages.

These are proposed locations, not verified final file targets.

Before implementation:

1. Inspect the current branch and working tree.
2. Inspect current project files and solution membership.
3. Verify actual namespaces, references, package names and exports.
4. Identify existing contracts that can be reused.
5. Confirm whether previously empty projects have changed.
6. Prepare exact file targets for owner review.
7. Avoid duplicate contracts and duplicate infrastructure.
8. Do not move or rename existing projects without explicit approval.

Preserve existing P001-A and DEV-003 work.

# 15. P001-B exclusions

P001-B does not implement:

- Product Catalogue business entities or screens.
- Inventory business entities or screens.
- Purchase or Sales transactions.
- POS, Payments or Invoicing.
- Instance database provisioning.
- Plugin database migration execution.
- Subscription plans or billing.
- Full entitlement administration.
- Optional plugin installation/uninstall workflows.
- Production authentication.
- Production tenant resolution.
- Third-party plugin loading.
- Marketplace.
- EAOS CLI.
- AI integration for Projection design.
- Full workflow engine.
- Cross-application reporting.
- Cross-instance operational data access.

# 16. Dependencies and later increments

| Later increment | P001-B contribution |
|---|---|
| P001-C Product Catalogue | Entity, field, relationship, validation and UI metadata |
| P001-D Instance Database Provisioning | Application-instance and plugin database requirement contracts |
| P001-E Subscription and Entitlement | Plugin and capability entitlement declarations |
| P001-F Optional Plugin Installation | Plugin manifests, dependencies and composition contracts |
| P001-G Inventory, Procurement, Distribution & Manufacturing | Metadata, validation, permissions and Projection contracts |
| P001-H POS, Sales, Payments and Invoicing | Metadata and specialized UI integration contracts |
| P001-I Reporting | Metadata and authorization declarations |

Cross-application reporting remains excluded.

# 17. Approved design decisions

All decisions below were explicitly approved by the owner on 2 December 2026.

| ID | Approved decision |
|---|---|
| B-DEC-01 | Semantic application definition versioning |
| B-DEC-02 | Immutable application-instance identity |
| B-DEC-03 | Semantic plugin versioning with declared compatibility constraints |
| B-DEC-04 | Recursive dependency resolution with cycles, conflicts and full preview checks |
| B-DEC-05 | Separate Available, Entitled, Installed, Enabled, Disabled and Function Available states |
| B-DEC-06 | Plugin-owned private data and published cross-plugin contracts |
| B-DEC-07 | Independent metadata schema, definition, plugin and application versioning |
| B-DEC-08 | Layered metadata resolution: plugin base → application defaults → instance customization → permitted user presentation preferences |
| B-DEC-09 | Shared frontend/backend metadata-driven validation engine |
| B-DEC-10 | Hybrid metadata-driven common UI and specialized custom React screens |
| B-DEC-11 | UIC for Projection/UI customization; no CSV permission |
| B-DEC-12 | Child Projection fields only through eligible declared relationships and authorization |
| B-DEC-13 | Distinct role/user, GlobalAccess and UnauthorisedAccess evaluation |
| B-DEC-14 | Application administrator owns instance metadata customization through UIC and applicable constraints |
| B-DEC-15 | Optional workflow definitions |
| B-DEC-16 | Reject complete invalid metadata definition; no partial activation |
| B-DEC-17 | Disable plugins without deleting data, tables or migration history |
| B-DEC-18 | Re-enable with preserved data and forward upgrades only |
| B-DEC-19 | Explicit first-party plugin registration |
| B-DEC-20 | Custom React screens consume shared EAOS contracts where applicable |
| B-DEC-21 | Separate plugin base metadata from instance customizations |
| B-DEC-22 | Backend validation is authoritative |
| B-DEC-23 | Projection persistence uses parent entity services and persistence |
| B-DEC-24 | Unauthorised writes default to false and require explicit security approval |

Permission catalogue decisions:

- Remove View (V); Read (R) is the only read permission.
- Remove CreateSubviews (CSV).
- GlobalAccess and UnauthorisedAccess are operation-level configuration objects.
- GlobalAccess applies to authenticated/authorised users.
- UnauthorisedAccess applies to authenticated and unauthenticated users.
- Tenant and application-instance isolation always applies.

# 18. Verification and testing requirements

## 18.1 Application and instance contracts

Test:

- Stable and unique application identifiers.
- Semantic application version compatibility.
- Instance association with exactly one tenant, application and firm.
- Firm cannot be assigned to multiple application instances.
- Cross-application instance references are rejected.
- Instance-specific composition does not leak across instances.

## 18.2 Plugin manifests and registration

Test:

- Required manifest fields.
- Duplicate plugin identities.
- Invalid semantic versions.
- Unsupported application declarations.
- Invalid capability declarations.
- Compatibility validation.
- Deterministic explicit registration.

## 18.3 Dependency resolution

Test:

- Direct dependencies.
- Recursive dependencies.
- Missing dependencies.
- Incompatible versions.
- Dependency cycles.
- Conflicting dependencies.
- Shared dependencies resolved once.
- Invalid compositions rejected before mutation.
- No partial activation following failed resolution.

## 18.4 Metadata Engine

Test:

- Valid and invalid entity metadata.
- Duplicate entity and field identifiers.
- Relationship references.
- Metadata schema and definition compatibility.
- Plugin ownership boundaries.
- Metadata resolution precedence.
- Invalid metadata rejected without partial activation.

## 18.5 Validation engine

Test:

- Field validation.
- Conditional validation.
- Cross-field validation.
- Entity-level validation.
- Multiple validation errors.
- Standard validation result format.
- Backend validation remains authoritative.

## 18.6 Projections

Test:

- Valid parent entity reference.
- Parent field eligibility.
- Child field relationship eligibility.
- Mandatory-field preservation.
- Parent validation reuse.
- Parent permission inheritance.
- No authorization elevation.
- No changes to field semantics or persistence.
- Invalid Projection metadata rejected.

## 18.7 Authorization

Test:

- Read through role assignment.
- Read through direct user assignment.
- GlobalAccess.Read for authenticated users without individual Read assignment.
- UnauthorisedAccess.Read for authenticated users.
- UnauthorisedAccess.Read for unauthenticated users.
- GlobalAccess does not authorize unauthenticated users.
- Operation-specific Create, Update and Delete access.
- Unauthorised writes disabled by default.
- Tenant and instance boundaries remain enforced.
- VIM does not authorize operations.
- UIC does not grant business-data access.
- Projection cannot elevate parent permissions.
- Removed V and CSV identifiers are not exposed as separate permissions.

The detailed role/user merge and deny behavior must be tested against its separately approved contract and must not be guessed.

## 18.8 UI integration

Test:

- Metadata-driven standard forms.
- Metadata-driven lists and tables.
- Supported DruChi Elements component mapping.
- Custom React screen integration.
- Canonical design-token and theme compatibility.
- UI cannot bypass server validation or authorization.

## 18.9 Regression

Verify:

- P001-A behavior remains intact.
- DruChi Studio behavior remains intact.
- Existing DEV-003 work remains preserved.
- No approved architecture decision is silently changed.

# 19. Acceptance criteria

P001-B can be submitted for owner acceptance only when:

1. Application and instance contracts are implemented and tested.
2. Plugin manifest contracts are implemented and tested.
3. Explicit first-party registration is demonstrated.
4. Mandatory and optional composition is represented.
5. Recursive dependency resolution is implemented and tested.
6. Instance-specific composition isolation is demonstrated.
7. Metadata definition contracts are implemented.
8. Metadata schema validation is implemented.
9. Metadata versioning and resolution precedence are tested.
10. Shared validation contracts are implemented and tested.
11. Projection contracts enforce approved invariants.
12. The approved permission model is implemented and tested.
13. DruChi Elements integration is demonstrated with a metadata-driven example.
14. No duplicate UI, token or validation system is introduced.
15. P001-A and DEV-003 work remain intact.
16. Required tests, typechecks, linting and builds pass, or exceptions are explicitly documented.
17. Governance records and implementation report are updated.
18. Verification claims are supported by executed evidence.
19. The owner reviews the implementation report and explicitly accepts the increment.

# 20. Proposed implementation breakdown

The following sequence is proposed for implementation after final specification approval and explicit authorization.

| Task | Scope |
|---|---|
| P001-B-01 | Application, instance and plugin identity contracts |
| P001-B-02 | Plugin manifest and explicit first-party registration |
| P001-B-03 | Dependency and instance-composition contracts |
| P001-B-04 | Metadata definition and schema-validation contracts |
| P001-B-05 | Shared validation contracts and initial execution boundary |
| P001-B-06 | Projection metadata and invariant validation |
| P001-B-07 | Permission contract and authorization evaluation proof |
| P001-B-08 | DruChi Elements metadata integration proof |
| P001-B-09 | Integration, regression, documentation and acceptance report |

Implementation should proceed in small, independently verifiable increments.

Exact file targets and task sequencing must be reconciled against the current repository before implementation.

Do not combine all tasks into one large implementation prompt.

# 21. Governance and authorization

Current status:

- P001-A: Owner accepted.
- P001-B recommendations B-DEC-01 through B-DEC-24: Owner approved.
- P001-B specification v1.0: Submitted for final owner review.
- P001-B implementation: NOT AUTHORIZED.
- P001-C: Design review required.
- P001-G: Design review required.
- P001-H: Design review required.

Required lifecycle:

`Proposed → Specified → Owner Approved → Authorized → Implementing → Verification → Owner Review → Accepted/Closed`

Approval of the 24 decisions is not implementation authorization.

P001-B implementation may begin only after the owner explicitly approves the final specification and separately authorizes implementation.

No branch changes, commits, pushes or unrelated implementation work are authorized by this specification.

---

# 22. Final owner review

The following have already been approved:

- All 24 B-DEC decisions.
- Updated permission catalogue.
- Removal of View (V).
- Removal of CreateSubviews (CSV).
- GlobalAccess and UnauthorisedAccess object semantics.
- Projection permission inheritance.
- Metadata Engine and shared validation direction.

The final owner review is to confirm that this consolidated specification accurately records those decisions and is suitable for implementation.

**Specification version:** 1.0  
**Final owner approval:** Pending  
**Implementation authorization:** Pending  
**Implementation status:** Not started.
