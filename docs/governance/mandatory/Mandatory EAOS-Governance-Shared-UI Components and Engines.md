## Mandatory EAOS Governance — Shared UI, Components and Engines

This requirement is mandatory for EAOS-IMPLEMENTATION-012-A and all subsequent EAOS application development.

### 1. Sidebar Navigation and Entity List Routing

When a user clicks an entity in the application's sidebar:

1. Navigate to the corresponding EAOS entity list page.
2. Resolve the entity and its presentation through the existing metadata and routing infrastructure.
3. Render the entity list using the existing EAOS List View Engine.
4. Do not open an entity creation or editing form automatically when navigating to an entity list.
5. The list page must remain an independent list experience.

### 2. Entity List Page

All entity list pages must consume the existing EAOS List View Engine.

Requirements:

- Use the existing shared DataTable implementation for tabular presentation.
- Use the existing responsive List View Engine presentation rules.
- Consume entity metadata for columns, fields, actions, filtering, sorting and other supported list configurations.
- Reuse existing search, pagination and other supported list functionality.
- Do not create application-specific tables or alternative list engines.
- Do not create custom list pages when the existing List View Engine supports the required presentation.

The application frontend must provide entity context, configuration and data integration to the engine rather than implement its own list UI.

### 3. Entity Create, Edit and View Forms

All Create, Edit and View forms must follow the entity metadata presentation settings.

Use the previously approved EAOS entity form presentation architecture and existing Entity Workspace implementation.

Requirements:

- Create, Edit and View must resolve the appropriate entity metadata.
- Respect the metadata-configured form presentation mode.
- Respect the configured form layout and field presentation.
- Reuse the existing Entity Workspace and metadata-driven form rendering infrastructure.
- Preserve the existing workspace behavior, including Save, Save and Close, Save and New, and Cancel where applicable.
- Do not force every entity form into the same presentation mode.
- Do not independently implement Create/Edit/View forms inside DruChi Commerce or any feature application.

The existing metadata settings are authoritative for determining how forms open and are presented.

### 4. Mandatory Shared DruChi Elements and Engines

The application frontend must not independently create UI infrastructure.

It must consume existing shared EAOS capabilities, including:

- DruChi Elements.
- Shared UI components.
- Design tokens.
- Theme contexts and providers.
- List View Engine.
- Entity Workspace.
- Metadata-driven form engine.
- Shared field rendering components.
- Shared navigation and layout infrastructure.
- Existing reusable interaction and presentation components.

Before implementing any UI requirement, inspect the existing shared packages and engines.

#### Canonical DruChi Lookup

EAOS has exactly one canonical Lookup: `@eaos/ui` `Lookup`. Applications and plugins must not implement parallel Lookup controls. Combobox Popover/Command primitives are internal foundation adapters only. Authoritative policy: `docs/architecture/governance/EAOS-Canonical-DruChi-Lookup-Governance.md`.

### 5. Missing Shared Capability — Owner Approval Required

This is a strict governance rule.

If a required shared DruChi Element, component or engine does not exist:

1. Stop implementation of that specific UI capability.
2. Inspect the existing shared packages to confirm that the capability is genuinely missing.
3. Identify the exact requirement.
4. Explain why existing shared components or engines cannot satisfy it.
5. Propose the reusable shared capability required.
6. Identify its proposed package and architectural ownership.
7. Describe its API, responsibilities and intended reuse across applications.
8. Identify affected applications and regression-test requirements.
9. Submit the requirement to the EAOS owner for approval.

Do not silently:

- Create a local application component as a replacement for a missing shared component.
- Duplicate an existing DruChi Element.
- Introduce a second list or form engine.
- Implement application-specific UI infrastructure that belongs in EAOS Core.
- Create a temporary component and treat it as an accepted architecture decision.

**Implementation of a new shared DruChi Element, component or engine requires explicit owner approval.**

After approval, implement it in the appropriate shared EAOS package and consume it from DruChi Commerce.

### 6. Separation of Responsibilities

Maintain the following architectural separation:

**EAOS Core / Shared Packages**

Own reusable UI infrastructure, shared components, engines, metadata-driven rendering, design systems and common interaction patterns.

**DruChi Commerce**

Own Commerce-specific entities, business rules, workflows, APIs, data integration, metadata configuration and application composition.

DruChi Commerce may configure and consume shared UI capabilities but must not independently reimplement them.

### 7. Mandatory Repository Audit

Before implementing Commerce UI:

- Inspect the DruChi Elements package.
- Inspect the existing shared component packages.
- Inspect the List View Engine.
- Inspect the Entity Workspace.
- Inspect the metadata-driven form rendering infrastructure.
- Inspect existing navigation and routing.
- Inspect design-token and theme infrastructure.

Prepare a capability mapping:

| UI Requirement | Existing Shared Capability | Action |
|---|---|---|
| Entity list | List View Engine | Reuse |
| Tabular list | Shared DataTable | Reuse |
| Create form | Entity Workspace / metadata form engine | Reuse |
| Edit form | Entity Workspace / metadata form engine | Reuse |
| View form | Entity Workspace / metadata form engine | Reuse |
| Design system | DruChi Elements | Reuse |
| Missing capability | To be established by audit | Owner approval required |

Update this mapping with actual repository findings. Do not assume a capability exists without verifying its implementation.

### 8. Acceptance Criteria

EAOS-IMPLEMENTATION-012-A cannot be considered complete unless:

1. Sidebar entity navigation opens the corresponding entity list page.
2. Entity list pages use the existing List View Engine.
3. Entity tables use existing shared DataTable functionality.
4. Create, Edit and View use metadata-configured form presentation.
5. Existing Entity Workspace functionality is reused.
6. No duplicate application-specific list or form engines are introduced.
7. No unapproved application-local UI components replace missing shared capabilities.
8. All newly required shared capabilities have explicit owner approval before implementation.
9. Commerce business functionality remains separated from shared UI infrastructure.
10. Existing shared UI packages and other applications pass relevant regression tests.

This governance applies to all future EAOS products and plugins, not only DruChi Commerce.