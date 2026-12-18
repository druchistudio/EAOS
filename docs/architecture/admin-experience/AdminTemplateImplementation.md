# EAOS Admin Template Implementation Plan

**Document:** `AdminTemplateImplementation.md`\
**Version:** 1.0\
**Status:** Proposed implementation baseline\
**Governing document:** `AdminTemplateGovernance.md` v1.0\
**Date:** 17 December 2026

------------------------------------------------------------------------

## 1. Objective

Implement server-backed governance and runtime consumption for Admin
Templates, Admin Themes, and Visual Treatments across EAOS.

The target workflow is:

1.  An authorized designer creates or edits an asset in DruChi Studio.
2.  Studio saves the draft to the EAOS platform server.
3.  The platform validates and versions the asset.
4.  An authorized SMP publisher publishes an immutable version.
5.  SMP configures application defaults and availability policies.
6.  A tenant administrator selects and customizes permitted assets.
7.  Tenant configuration is saved in the tenant's application-instance
    boundary.
8.  Browser clients cache immutable assets and effective configuration.
9.  The Universal Admin Shell resolves and renders the effective Admin
    Experience.

This is an implementation plan, not a statement that these capabilities
are already complete.


## Non-negotiable existing-runtime preservation contract

**This initiative must not change the existing Admin Shell, its rendering engines, or their established behavior.** It is an additive governance, persistence, distribution, and configuration initiative.

The following are protected and must be treated as stable dependencies:

- `UniversalAdminShell` and its current region composition and shell geometry.
- `resolveApplicationRuntime` and its current runtime contract, except for strictly additive optional configuration inputs that are backward-compatible.
- Existing Admin layout templates, their identifiers, layout behavior, responsive behavior, and navigation placement.
- `NavigationMenu` and the existing navigation/menu engine.
- Existing shared AdminTopbar, AdminSidebar, AdminWorkspace, AdminRightPanel, and AdminFooter components.
- Existing ThemeProvider, canonical design tokens, typography contracts, and theme resolution behavior.
- Existing `@eaos/ui/treatment` schema, renderer, registry, and registered preset identities.
- Existing metadata-driven form and list engines, shared DataTable, DruChi Elements, and all shared controls.
- Existing application routes, permissions, and current rendering behavior.

### Prohibited changes within this initiative

- Do not replace, rewrite, refactor, re-style, or re-implement the Universal Admin Shell.
- Do not change shell dimensions, region structure, scrolling behavior, navigation rendering, or existing layout template behavior.
- Do not introduce a second shell, layout engine, navigation engine, theme provider, token system, treatment renderer, or form/list/table engine.
- Do not move rendering responsibilities into the catalogue, SMP, or Studio persistence layer.
- Do not make published asset documents executable or allow them to inject arbitrary runtime code, CSS, or markup.
- Do not alter existing template or treatment IDs to fit the new catalogue model.
- Do not change existing rendering output merely because an asset is now server-persisted.

### Permitted additive integration

- Add server APIs and persistence for drafts, immutable versions, validation, publication, and catalogue discovery.
- Add SMP screens using existing shared UI and list/form engines.
- Add Studio save/load/submit integration using existing authoring experiences and shared controls.
- Add application and tenant configuration records using existing AppConfiguration and tenant persistence boundaries.
- Add a backward-compatible configuration-resolution adapter that supplies the already-supported template/theme/treatment configuration to the existing runtime.
- Add cache and synchronization logic outside the rendering engines.
- Add diagnostics and compatibility validation without changing rendering semantics.

### Required change-control procedure

Before modifying any protected runtime file:

1. Demonstrate that the required feature cannot be implemented through an external API, adapter, configuration contract, or additive extension.
2. Identify the exact file, symbol, and behavior that would need modification.
3. Document the reason, compatibility impact, regression tests, and rollback plan.
4. Obtain explicit owner approval for that specific protected-runtime change.

Without that approval, protected runtime files and behavior are out of scope. A task must not opportunistically refactor or clean up these components.

### Regression gate

Capture baseline behavior before implementation. At minimum, compare before/after behavior for:

- Shell geometry and fixed region dimensions.
- Viewport sizing and document-scroll locking.
- Sidebar expanded/collapsed behavior.
- Classic Sidebar, Compact Sidebar, and Horizontal Navigation behavior.
- Navigation tree expand/collapse and submenu overlay behavior.
- Workspace and Right Panel positioning and scrolling.
- ThemeProvider and canonical token application.
- Existing Visual Treatment presets and renderer output.
- Metadata-driven forms, lists, tables, and shared controls.
- Commerce, Academy, Studio, and SMP application rendering.

Any unexplained regression blocks release. New persistence or governance functionality is not justification for changing existing rendering behavior.


## 2. Scope

### Included

-   Server persistence for template, theme, and treatment drafts.
-   Versioned platform catalogue.
-   Validation and publication workflow.
-   SMP global catalogue management.
-   Application defaults and availability policy.
-   Tenant Admin Experience selection and customization.
-   Browser cache and synchronization.
-   Shared runtime resolution and fallback.
-   Audit, authorization, migration, and automated tests.

### Excluded

-   Replacing Universal Admin Shell.
-   Creating new form/list/table/navigation engines.
-   Replacing the current Visual Treatment schema or renderer.
-   Rewriting ThemeProvider or canonical design tokens.
-   Embedding arbitrary code or scripts in assets.
-   Reworking unrelated product workflows.


## Typography implementation requirements — mandatory

Typography consistency is a first-class acceptance requirement for this implementation. Do not treat it as a visual polish task or defer it to individual application teams.

### Existing system inspection

Before implementation, inspect and document:

- Canonical typography tokens and their definitions.
- Existing font-family stacks and font-loading strategy.
- Semantic typography roles used by shared components.
- Theme Definition typography fields.
- Existing `typographyScale` implementation and validation.
- ThemeProvider application of typography tokens.
- Any existing component-level or template-level font-size overrides.

Use the exact token names and contracts found in the repository. Do not invent a parallel token set.

### Required behavior

1. Every shared Admin component must consume canonical semantic typography tokens.
2. Every Admin Template must use the same typography system; templates control layout, not type scale.
3. Every application using the shared Admin runtime must render the same semantic role consistently.
4. Themes may configure only typography properties supported by the existing Theme Definition schema.
5. Preserve the approved single `typographyScale` multiplier: minimum `0.6`, maximum `3.0`, step `0.1`, default `1.0`.
6. Apply the multiplier consistently to canonical base sizes; do not add independent scales for headings, forms, tables, navigation, or individual templates.
7. Density modes may adjust spacing and component dimensions, but must not change font-size tokens.
8. Tenant overrides must pass the same schema validation and policy constraints.
9. At `typographyScale = 1.0`, existing typography output must remain unchanged.
10. Any missing semantic token must be reported as a design-system gap. Do not modify canonical typography tokens as part of this feature without explicit owner approval.

### Typography regression tests

Add or extend tests to verify:

- Scale validation rejects values below `0.6`, above `3.0`, or outside 0.1 increments.
- Default scale is `1.0`.
- Same semantic role resolves consistently across all supported templates.
- Same semantic role resolves consistently across target applications.
- Density changes do not alter font-size tokens.
- Theme and tenant customization cannot inject unsupported typography properties.
- Existing font families, weights, line heights, and letter spacing remain unchanged at default settings.
- Responsive layout does not introduce unapproved typography overrides.

Include typography results in the implementation report and regression evidence.


## 3. Repository-first implementation rules

**Implementation boundary:** Treat all existing shell and rendering engines as protected, unchanged dependencies. This project adds governance and configuration around them; it is not an Admin Shell or rendering-engine redesign. Any proposed change to a protected runtime component requires a separate, explicit owner approval before code changes.

Before implementation, inspect the repository and record the actual
paths, contracts, and tests for:

1.  `UniversalAdminShell` and `resolveApplicationRuntime`.
2.  Admin layout template registry and `admin.layout.template` client.
3.  ThemeProvider, Theme Definition schema, and `theme.admin`
    AppConfiguration integration.
4.  `@eaos/ui/treatment` schema, renderer, registry, and current preset
    IDs.
5.  DruChi Studio Admin Template/Theme/Treatment authoring screens and
    stores.
6.  SMP navigation, application configuration screens, authorization
    model, and API patterns.
7.  Platform database registration, persistence conventions, migration
    history, and tenant provisioning.
8.  Tenant AppConfiguration APIs and database boundaries.
9.  Audit infrastructure and permission conventions.

Record a baseline inventory before changing code. Identify what is
implemented, what is browser-only, and what is missing. Do not assume
proposed aggregate names or table names are already present.

### 3.1 Protected existing contracts

The implementation must preserve:

-   ASP.NET Core / .NET 10 backend.
-   React + TypeScript frontend.
-   SQL Server and existing per-tenant application database boundaries.
-   Existing AppConfiguration architecture.
-   Universal Admin Shell as the only Admin Shell.
-   Existing shared forms, lists, tables, navigation, and DruChi
    Elements.
-   Existing ThemeProvider and canonical design tokens.
-   Existing Visual Treatment schema and renderer.
-   Existing template identifiers and registered treatment preset
    identities.
-   Existing tenant string IDs and authorization conventions.

Use additive migrations and backward-compatible API changes wherever
possible.

## 4. Target architecture

``` text
DruChi Studio
  ├── Admin Template Designer
  ├── Admin Theme Designer
  └── Visual Treatment Designer
          |
          | authenticated draft APIs
          v
EAOS Platform Catalogue (server-authoritative)
  ├── Asset metadata and immutable versions
  ├── Draft documents
  ├── Validation results
  ├── Publication records and scope
  └── Audit history
          |
          +--------------------+
          |                    |
          v                    v
EAOS SMP                 Application runtime
  ├── Catalogue           ├── Application defaults
  ├── Publication         ├── Tenant policy
  ├── App defaults        └── Effective resolution
  └── Availability                 |
          |                        v
          |                 Universal Admin Shell
          |                        |
          v                        v
Tenant Admin Experience      Shared ThemeProvider
  ├── Selection               Shared Treatment renderer
  ├── Customization           Shared navigation/layout
  └── Upgrade/restore
          |
          v
Tenant application-instance DB/config

Browser cache (IndexedDB/HTTP cache) is a non-authoritative cache
for published immutable assets and effective configuration.
```

The diagram is logical. Physical service, project, database, schema, and
table placement must follow repository inspection.

## 5. Recommended implementation workstreams

The following workstream IDs are proposed for planning. Register them in
the repository's task system before execution if the project uses a
formal task registry.

  ---------------------------------------------------------------------------
  Proposed ID                 Workstream              Main outcome
  --------------------------- ----------------------- -----------------------
  EAOS-ADMIN-EXPERIENCE-001   Repository audit and    Verified implementation
                              contracts               inventory and API/data
                                                      design

  EAOS-ADMIN-EXPERIENCE-002   Platform catalogue      Server-backed drafts
                              persistence             and immutable asset
                                                      versions

  EAOS-ADMIN-EXPERIENCE-003   Validation and          Validated, auditable
                              publication             publication lifecycle

  EAOS-ADMIN-EXPERIENCE-004   Studio integration      Studio saves/loads
                                                      server drafts and
                                                      previews versions

  EAOS-ADMIN-EXPERIENCE-005   SMP catalogue           Global catalogue,
                              management              publication, and
                                                      lifecycle UI

  EAOS-ADMIN-EXPERIENCE-006   Application defaults    Per-application
                              and policy              defaults and permitted
                                                      asset policies

  EAOS-ADMIN-EXPERIENCE-007   Tenant Admin Experience Tenant selection,
                                                      customization, upgrade,
                                                      and restore

  EAOS-ADMIN-EXPERIENCE-008   Browser cache and sync  Version-aware cache and
                                                      offline fallback

  EAOS-ADMIN-EXPERIENCE-009   Runtime resolution      Deterministic effective
                                                      configuration in shared
                                                      shell

  EAOS-ADMIN-EXPERIENCE-010   End-to-end verification Security,
                                                      compatibility,
                                                      isolation, and
                                                      regression evidence
  ---------------------------------------------------------------------------

Dependencies: 001 precedes all work. 002 precedes 003 and 004. 003
precedes 005 and 006. 006 precedes 007. 008 and 009 can proceed after
API contracts are stable. 010 validates the integrated result.

## 6. Workstream 001 --- Repository audit and contracts

### Tasks

-   Locate current Studio authoring models, stores, and screens.
-   Identify current browser storage keys and document formats.
-   Inspect the current Theme Definition schema and its implementation
    stage.
-   Inspect the current Visual Treatment schema, renderer, registry, and
    preset IDs.
-   Inspect layout template registry and runtime resolver.
-   Trace `theme.admin` through AppConfiguration API and application
    runtime.
-   Trace `admin.layout.template` to establish whether it is local,
    user-scoped, or server-backed.
-   Identify platform/SMP database and tenant database configuration
    boundaries.
-   Identify API conventions, authorization, audit, and migration
    patterns.
-   Produce a mapping from current contracts to the target server-backed
    model.

### Deliverables

-   Repository inventory with exact paths.
-   Existing-vs-missing capability matrix.
-   API and persistence design.
-   Compatibility and migration plan.
-   Test baseline.

### Exit criteria

No physical schema or public API is created until ownership and existing
contracts are verified.

## 7. Workstream 002 --- Platform catalogue persistence

### Logical asset model

The following are logical concepts, not mandated table names:

-   `AdminExperienceAsset`: stable asset identity, type, owner, name,
    description, tags.
-   `AdminExperienceAssetVersion`: immutable version document, version
    number, schema version, compatibility, checksum, creation metadata.
-   `AdminExperienceDraft`: mutable working document and concurrency
    metadata.
-   `AdminExperiencePublication`: published version, publication scope,
    lifecycle state, publisher and timestamp.
-   `AdminExperienceValidation`: validation run, result, diagnostics,
    validator version.
-   `AdminExperienceAuditEvent`: actor, action, target, scope, time,
    result.

Asset types: `Template`, `Theme`, `VisualTreatment`.

The repository may use separate aggregates/tables per asset type if that
fits existing conventions. Avoid excessive generic abstraction if
current EAOS persistence patterns favor explicit entities.

### Persistence requirements

-   Store authoritative records in EAOS platform/SMP-owned persistence.
-   Do not store global catalogue records in Commerce/Academy business
    databases.
-   Use additive migrations.
-   Use existing platform database registration and migration
    conventions.
-   Support create, read, update-draft, list, version history, and draft
    deletion where policy permits.
-   Published versions cannot be updated or physically deleted.
-   Apply optimistic concurrency to drafts.
-   Persist structured documents as validated JSON or the repository's
    established document representation.
-   Store checksums for immutable version integrity.
-   Enforce server-side scope and authorization.

### API shape (logical)

Use repository naming and routing conventions. The following operations
are required, but these paths are illustrative:

  Operation             Purpose
  --------------------- -----------------------------------------------
  Create asset draft    Create a new asset identity and initial draft
  Get draft             Retrieve editable draft
  Update draft          Save draft with concurrency token
  List my drafts        Retrieve drafts visible to the author
  Validate draft        Run server-side validators
  Submit draft          Submit for review/publication
  Get asset versions    Retrieve version history
  Get published asset   Retrieve exact immutable version
  Search catalogue      Retrieve published assets visible to caller

Do not expose an API that lets a client set `Published` directly through
a generic update.

### Exit criteria

A draft created through an authenticated API can be retrieved after a
new session/device, and published versions are immutable.

## 8. Workstream 003 --- Validation and publication

### Validation pipeline

Implement server-side validators for:

1.  Document schema and schema version.
2.  Asset type and required metadata.
3.  Unique stable identifiers and version references.
4.  Template layout/region compatibility.
5.  Theme token, typography, and value constraints.
6.  Visual Treatment schema and registered preset compatibility.
7.  Referenced asset/version existence.
8.  Shell/runtime compatibility.
9.  Responsive and accessibility constraints where measurable.
10. Unsafe properties and executable payload rejection.

Validators must reuse existing schemas and registries. Do not introduce
a second definition of the same contract.

### Publication flow

``` text
Draft
  -> Submit
  -> Validate
      -> Failure: return diagnostics to draft
      -> Success: eligible for authorized publication
  -> Publish immutable version
  -> Assign publication scope
  -> Catalogue discovery
```

-   Publishing requires a specific permission.
-   Publication must be atomic.
-   Publication creates immutable version metadata and an audit event.
-   Publication scope is explicit.
-   Deprecation and retirement are separate lifecycle actions.
-   Publication does not change application defaults.

### Exit criteria

An invalid document cannot be published; a valid authorized publication
becomes discoverable only within its assigned scope.

## 9. Workstream 004 --- DruChi Studio integration

### Required behavior

-   Replace authoritative browser-only draft persistence with
    server-backed draft APIs.
-   Keep browser cache for responsiveness and offline preview only.
-   Load drafts from server on open.
-   Save drafts with concurrency handling.
-   Show save state and server errors using existing shared UI
    components.
-   Support draft creation, editing, preview, and submit.
-   Show validation diagnostics at the relevant property/path.
-   Display asset ID, draft state, and version metadata where
    appropriate.
-   Do not add a separate shell or duplicate form components.

### Migration behavior

-   Preserve existing browser keys during initial rollout.
-   On first use, detect existing local-only drafts/configurations.
-   Provide a controlled import/migration path for authorized users.
-   Do not silently publish imported data.
-   Do not overwrite server drafts with stale browser cache.
-   Record successful import and conflict outcomes.

### Exit criteria

Template, theme, and treatment drafts survive browser closure and can be
opened by the same authorized author on another browser/device.

## 10. Workstream 005 --- SMP catalogue management

Add a governed Admin Experience management area to SMP using existing
navigation and shared list/form engines.

Suggested sections:

-   Admin Templates.
-   Admin Themes.
-   Visual Treatments.
-   Publication Queue.
-   Version History.
-   Application Defaults.
-   Availability Policies.
-   Audit History.

### Required operations

-   Search/filter catalogue.
-   Inspect asset metadata and preview.
-   Review validation results.
-   Publish eligible versions.
-   Deprecate or retire versions with required safeguards.
-   Inspect publication scope and usage/assignment references.
-   View audit history.
-   Prevent deletion of published versions.

SMP is the control plane for governance; it must not duplicate the
Studio authoring renderer or the application runtime.

### Exit criteria

An authorized SMP publisher can review and publish an eligible draft and
can see the exact published version and its scope.

## 11. Workstream 006 --- Application defaults and availability

### Configuration

For each application, configure:

-   Default template ID/version.
-   Default theme ID/version.
-   Allowed template IDs/version ranges.
-   Allowed theme IDs/version ranges.
-   Tenant template selection policy.
-   Tenant theme customization policy.
-   Tenant treatment customization policy.
-   User override policy.

Use the existing AppConfiguration architecture and correct ownership
scope. Confirm whether each setting belongs to platform/application
configuration or an application-instance configuration before
implementing.

Do not store user preferences as application defaults. Do not store
tenant overrides in the global catalogue.

### Validation

-   Defaults must reference published and compatible versions.
-   An asset must be within the application's availability scope.
-   A policy cannot enable a capability that the asset schema/runtime
    does not support.
-   Changing a default must not mutate tenant overrides.
-   A default change must be auditable.

### Exit criteria

SMP can assign independent template and theme defaults for each
application and control which alternatives tenants can select.

## 12. Workstream 007 --- Tenant Admin Experience

Add an Admin Experience section to tenant Admin Settings, rendered
through the existing Universal Admin Shell and shared form/list
components.

### Tenant capabilities

Subject to policy:

-   View current effective template/theme.
-   Browse permitted published templates and themes.
-   Preview before applying.
-   Select a permitted template.
-   Select a permitted theme.
-   Customize allowed theme and treatment properties.
-   Save tenant configuration to the tenant application-instance
    boundary.
-   Restore application default.
-   Inspect source asset/version and available upgrades.
-   Preview and explicitly apply an upgrade.

### Data isolation

Tenant configuration must be stored in the tenant's own
application-instance DB/configuration scope. Do not put tenant overrides
in platform catalogue tables. Every request must enforce tenant and
application identity server-side.

### Override model

Persist:

-   Tenant/application identity using existing string IDs and
    established keys.
-   Selected template asset/version.
-   Selected theme asset/version.
-   Source Visual Treatment asset/version where applicable.
-   Allowed override document.
-   Configuration revision/concurrency token.
-   Updated-by and updated-at metadata.

Use existing AppConfiguration and tenant configuration patterns rather
than creating a parallel configuration service.

### Upgrade and restore

-   New global versions are offered as upgrades; they do not silently
    replace current tenant selections.
-   Preview migration/reconciliation before applying.
-   Preserve compatible tenant overrides.
-   Report unsupported/conflicting override fields.
-   Restore to the current application default through an explicit
    action.
-   Audit selection, customization, upgrade, and restore.

### Exit criteria

Two tenants can choose different permitted templates/themes and
customize them independently without affecting each other or the global
catalogue.

## 13. Workstream 008 --- Browser cache and synchronization

### Cache design

Use IndexedDB for structured asset and effective configuration
documents. Use HTTP caching or Cache Storage for immutable resources
such as preview assets. Keep localStorage limited to small
preferences/cache metadata.

Cache keys must include appropriate scope and immutable identity, such
as:

-   Asset type.
-   Asset ID.
-   Version ID.
-   Application scope.
-   Tenant scope where applicable.

### Synchronization

-   Server responses include version/ETag or equivalent revision
    metadata.
-   Immutable published versions can be cached long-term.
-   Mutable drafts use revalidation and concurrency tokens.
-   Effective configuration is revalidated on sign-in,
    tenant/application switch, and configured refresh points.
-   Offline mode uses the last known valid configuration.
-   Tenant-specific cache entries are cleared or isolated on tenant
    switch/sign-out as appropriate.
-   Cache failure must not be treated as a server save success.

### Exit criteria

A client can load a previously cached valid Admin Experience offline and
revalidate/synchronize it when online without confusing cached data with
authoritative server state.

## 14. Workstream 009 --- Runtime resolution

Extend the existing runtime resolver rather than creating a new shell.

### Resolution inputs

-   Platform fallback.
-   Application default configuration.
-   Tenant selection and overrides.
-   User preferences if enabled.
-   Asset/version compatibility.
-   Current shell/runtime capabilities.

### Resolution order

1.  Platform fallback.
2.  Application default.
3.  Tenant selection and overrides, when allowed.
4.  User preference, when enabled.
5.  Compatibility normalization and fallback.

### Runtime behavior

-   Resolve template and theme independently.
-   Resolve theme's Visual Treatment reference by exact immutable
    version.
-   Pass the effective template to the existing
    `resolveApplicationRuntime`/Universal Admin Shell contract.
-   Pass theme/treatment configuration to existing
    ThemeProvider/treatment renderer.
-   Do not reimplement navigation or shell geometry.
-   If an asset is missing/incompatible, select the nearest valid
    governed fallback and emit diagnostics.
-   Never apply unvalidated arbitrary properties.

### Exit criteria

Commerce, Academy, and other registered applications render distinct
permitted Admin Experiences through the same Universal Admin Shell
without app-specific shell code.

## 15. Workstream 010 --- Verification and test strategy

### Backend tests

-   Draft create/read/update.
-   Cross-user draft authorization.
-   Optimistic concurrency conflict.
-   Schema validation.
-   Invalid publication rejection.
-   Publish permission enforcement.
-   Published version immutability.
-   Publication scope filtering.
-   Deprecation/retirement safeguards.
-   Audit event creation.
-   Application default validation.
-   Tenant/application scope enforcement.
-   Tenant isolation.
-   Upgrade conflict handling.
-   Restore behavior.

### Frontend tests

-   Studio draft load/save and conflict display.
-   Preview uses the selected draft/version.
-   Validation diagnostics are visible and actionable.
-   SMP publication and default assignment.
-   Tenant permitted asset discovery.
-   Tenant customization and restore.
-   Browser cache hit/miss/revalidation.
-   Offline fallback.
-   Tenant switch cache isolation.
-   Runtime fallback for missing/incompatible assets.

### End-to-end scenarios

1.  Author creates a template in Studio and saves it.
2.  Author closes the browser and reopens the draft in a new session.
3.  Author creates a theme referencing a specific Visual Treatment
    version.
4.  SMP reviews and publishes all required assets.
5.  SMP assigns a default template and theme to Commerce.
6.  SMP enables an alternative template/theme for selected tenants.
7.  Tenant A selects the alternative template and customizes its theme.
8.  Tenant B retains the application default.
9.  Tenant A's configuration remains isolated from Tenant B.
10. A new global theme version is published.
11. Tenant A sees the upgrade but remains on its pinned version until
    explicit action.
12. Tenant A previews and applies the upgrade; compatible overrides are
    retained or conflicts are reported.
13. Commerce and Academy render through the same Universal Admin Shell.
14. Existing layout/theme/treatment behavior continues to work during
    migration.

### Regression tests

Explicitly verify existing:

-   `admin.layout.template` behavior.
-   `theme.admin` AppConfiguration loading.
-   ThemeProvider and canonical tokens.
-   Existing Visual Treatment presets and renderer.
-   Classic Sidebar, Compact Sidebar, Horizontal Navigation, and other
    registered layouts.
-   Shared forms, lists, tables, navigation, and shell geometry.

## 16. Recommended delivery sequence

  -----------------------------------------------------------------------
  Phase                   Deliverable             Depends on
  ----------------------- ----------------------- -----------------------
  0                       Repository audit and    None
                          approved contracts      

  1                       Platform catalogue      Phase 0
                          persistence and draft   
                          APIs                    

  2                       Validation, immutable   Phase 1
                          versions, publication   
                          APIs                    

  3                       Studio server-backed    Phase 1--2
                          authoring               

  4                       SMP catalogue and       Phase 2
                          publication UI          

  5                       Application defaults    Phase 2--4
                          and availability policy 

  6                       Tenant Admin Experience Phase 5
                          and tenant persistence  

  7                       Browser cache and       Stable APIs
                          synchronization         

  8                       Runtime resolution      Phase 5--7
                          integration             

  9                       Full integration,       All phases
                          security, regression    
                          and acceptance          
  -----------------------------------------------------------------------

Deliver in vertical slices where practical. Each phase must leave the
existing application runtime operational.

## 17. Deployment and migration strategy

1.  Deploy additive platform catalogue schema and APIs first.
2.  Deploy server-backed Studio drafts while retaining existing browser
    stores as migration sources.
3.  Enable publication only after validation and authorization are
    tested.
4.  Deploy SMP catalogue management.
5.  Configure application defaults with safe fallbacks.
6.  Enable tenant selection/customization behind policy flags.
7.  Enable cache synchronization.
8.  Enable the new runtime resolution path by application, with rollback
    capability.
9.  Remove obsolete browser-only authoritative behavior only after
    migration evidence and owner approval.

Do not run destructive reseeds or delete existing configuration data. Do
not rename current storage keys as a shortcut. Any migration must be
additive, idempotent, and recoverable.

## 18. Rollback and failure handling

-   Catalogue schema changes must be additive and have a documented
    rollback/forward-fix strategy.
-   A failed publication must not expose a partially published version.
-   A failed tenant update must leave the previous valid configuration
    active.
-   A missing or invalid asset must fall back to a valid default.
-   A cache outage must not affect server authority.
-   Feature flags should allow disabling new authoring, tenant
    customization, or new resolution independently.
-   Existing `theme.admin` and layout selection paths must remain
    available until the new path is verified.

## 19. Definition of done

In addition to the functional criteria below, the implementation must demonstrate that the protected Admin Shell and rendering engines retain their baseline behavior. No shell redesign, renderer replacement, engine duplication, or unapproved protected-runtime modification is permitted.

The overall implementation is complete only when:

-   Studio drafts are server-persisted.
-   Published asset versions are immutable, validated, scoped, and
    auditable.
-   SMP governs catalogue lifecycle, application defaults, and
    availability.
-   Tenant selection/customization is server-persisted and isolated.
-   Tenant upgrades are explicit and preserve customization safely.
-   Browser cache is version-aware and non-authoritative.
-   Runtime resolution is deterministic and uses existing shared
    engines.
-   Commerce, Academy, and other target applications pass end-to-end and
    regression tests.
-   Documentation, migrations, permissions, audit events, and
    operational diagnostics are complete.
-   Owner review and acceptance are recorded separately from
    implementation completion.

## 20. Implementation constraints and open decisions

The following must be resolved by repository inspection, not guessed:

-   Exact platform database and schema ownership.
-   Exact physical aggregate/table names.
-   Whether asset documents are stored as JSON columns, normalized
    records, or the established EAOS document format.
-   Existing authorization permission names and role assignments.
-   Existing AppConfiguration scopes for application defaults.
-   Exact tenant configuration storage/API for tenant overrides.
-   Exact existing Visual Treatment IDs and schema version.
-   Exact Admin Template IDs and layout runtime contract.
-   Whether a review/approval queue is required or direct SMP
    publication is sufficient for the first release.
-   Browser cache library and existing offline synchronization
    conventions.

Any new design must be additive and compatible with the governance
document. Record deviations explicitly and obtain owner approval for
governance-level changes.


## Typography consistency regression gate

Typography is part of the protected shared design-system contract. Before and after implementation, compare computed typography at the default scale across all supported Admin Templates and target applications. The implementation must not alter existing typography output at scale `1.0`. Any required change to canonical typography tokens or rendering semantics must be reported separately for owner approval.
