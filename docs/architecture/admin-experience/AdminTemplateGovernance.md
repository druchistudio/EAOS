# EAOS Admin Template Governance

**Document:** `AdminTemplateGovernance.md`\
**Version:** 1.0\
**Status:** Proposed baseline for repository adoption\
**Scope:** EAOS Admin Templates, Admin Themes, and Visual Treatments\
**Date:** 17 December 2026

------------------------------------------------------------------------

## 1. Purpose

This document defines the governance rules for authoring, storing,
validating, publishing, distributing, configuring, customizing, and
retiring Admin Experience assets across EAOS.

It establishes a single platform-governed catalogue for:

-   **Admin Templates** --- structural arrangements of the shared EAOS
    Admin Shell.
-   **Admin Themes** --- semantic visual configuration applied by the
    shared theme system.
-   **Visual Treatments** --- reusable visual presentation presets
    rendered by the existing shared treatment engine.

The objective is to let DruChi Studio create and edit these assets, let
EAOS SMP govern and distribute published assets, and let applications
and tenants select or customize permitted assets without creating
separate shell or design-system implementations.

This document defines target governance. It does not claim that the full
catalogue, publishing workflow, tenant customization, or server
persistence lifecycle is already implemented.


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



## Typography consistency contract

**EAOS Admin typography is a shared platform-wide system.** The same semantic text role must use the same typography tokens and sizing rules across Admin Templates, applications, and tenants. A layout template must never introduce its own independent font-size system.

### Canonical typography ownership

- EAOS Core owns the canonical typography tokens, semantic type roles, font metrics, and typography resolution contract.
- All Admin Templates and applications consume the same shared typography tokens.
- Themes may select only typography options supported by the existing Theme Definition and theme system.
- A template may arrange, position, or group content, but it must not redefine font family, font size, font weight, line height, or letter spacing.
- Visual Treatments may use typography only through the existing treatment schema and renderer, and may not bypass canonical typography tokens.
- Application-specific or tenant-specific typography overrides are permitted only where the existing theme contract explicitly supports them and must remain within platform-approved constraints.

### Semantic typography roles

Use the repository's existing typography token names and semantic roles. At minimum, ensure consistent treatment of:

- Page title.
- Section heading.
- Subsection heading.
- Card/panel heading.
- Body text.
- Secondary/helper text.
- Form label and input text.
- Button and action text.
- Table header and table cell text.
- Navigation item and submenu text.
- Badge/status text.
- Caption and metadata text.

Do not introduce duplicate token names if equivalent canonical tokens already exist. If a required semantic role is missing, document the gap and propose an additive token mapping; do not silently change the existing token contract.

### Typography scale

Preserve the existing approved Theme Definition decision:

- One global `typographyScale` multiplier.
- Minimum: `0.6`.
- Maximum: `3.0`.
- Increment: `0.1`.
- Default: `1.0`.

The multiplier applies consistently to the canonical base typography scale. Do not introduce separate per-template, per-application, per-component, or per-breakpoint font-size multipliers.

Do not replace this decision with an eight-option scale or a second independent scaling mechanism.

### Font family and metrics

- Use the existing EAOS font-family tokens and approved font loading/fallback strategy.
- Do not hardcode different font families in individual templates or application screens.
- Use canonical font-weight, line-height, and letter-spacing tokens for each semantic role.
- Theme-level font-family selection, if supported, must use an approved/validated font stack and preserve reliable fallback behavior.
- Do not load arbitrary remote fonts or inject font-face declarations through published asset documents.

### Separation of typography from layout density

Density controls spacing and component dimensions; it must not independently redefine font sizes.

- Compact, Comfortable, and Spacious density modes must use the same semantic font-size tokens.
- Templates must not shrink or enlarge text to fit their layout.
- Responsive layouts must preserve semantic hierarchy and readable text; responsive behavior must not introduce arbitrary per-breakpoint font-size overrides.
- If content does not fit, use supported wrapping, scrolling, or layout behavior rather than silently reducing typography.

### Allowed customization

A theme may expose only the typography customization supported by the canonical Theme Definition contract, including the approved global `typographyScale` and any existing approved font-family options.

Tenant customization must be constrained by the same schema and policy. Tenants cannot define independent sizes for individual shared components or alter the canonical typography token registry.

### Prohibited typography changes

- Per-template font-size systems.
- Per-application duplicate typography scales.
- Arbitrary inline font-size declarations in shared components.
- Independent scaling for headings, tables, navigation, or forms.
- Density-driven font-size changes.
- Visual Treatment overrides that bypass canonical tokens.
- Unreviewed changes to canonical font sizes or token meanings.

Any required change to the canonical typography system is a separate EAOS Core design-system change and requires explicit owner approval. It is not part of Admin Template governance implementation.

### Typography acceptance criteria

- The same semantic role resolves to the same canonical token across all Admin Templates.
- The same semantic role is consistent across Commerce, Academy, Studio, SMP, and other applications using the shared Admin runtime.
- `typographyScale` is the single global multiplier and enforces the approved range, increment, and default.
- Density changes spacing without changing font-size tokens.
- Theme and tenant customization cannot bypass the canonical token contract.
- Existing typography rendering remains unchanged at the default scale (`1.0`).
- Regression tests verify computed typography for page titles, headings, body text, form controls, tables, navigation, buttons, captions, and metadata across supported templates.


## 2. Governing principles

1.  **EAOS owns the platform catalogue.** Published assets are
    platform-governed resources, not records owned by an individual
    application.
2.  **Server is authoritative.** Browser storage is a cache and offline
    aid only. It is never the source of truth for drafts, publication,
    defaults, or tenant customization.
3.  **One shared runtime.** All applications render through the existing
    Universal Admin Shell and shared design-system/runtime components.
4.  **Reuse existing engines.** Reuse the existing navigation, layout,
    theme, typography, metadata-driven form, list, table, and Visual
    Treatment capabilities. Do not create duplicate engines or
    replacement shared controls.
5.  **Separate structure from appearance.** A template controls layout
    composition; a theme controls semantic visual settings; a Visual
    Treatment supplies a reusable presentation preset. They have
    independent identities and lifecycle.
6.  **Immutable published versions.** Editing a published asset creates
    a new draft/version. A published version is never modified in place.
7.  **Explicit assignment and upgrade.** Publishing does not
    automatically make an asset the default for every application or
    silently upgrade existing tenants.
8.  **Tenant isolation.** A tenant can customize only within platform
    and application policy. One tenant cannot read or modify another
    tenant's customization.
9.  **Stable identity.** Assets and versions use stable identifiers.
    Names and display labels are not identifiers.
10. **Compatibility is enforced.** An asset must declare compatible
    shell/runtime and schema versions and pass validation before
    publication.
11. **Auditable governance.** Create, edit, validate, publish, assign,
    unpublish/deprecate, tenant apply, customize, upgrade, and restore
    operations are attributable and auditable.
12. **Backward compatibility.** Existing application configuration keys
    and current shared runtime contracts are extended additively; do not
    break existing consumers.

## 3. Asset definitions and boundaries

### 3.1 Admin Template

An Admin Template defines the arrangement and behavior of supported
Universal Admin Shell regions, including:

-   Navigation mode and placement.
-   Sidebar presentation and supported expanded/collapsed behavior.
-   Workspace and optional right-panel composition.
-   Supported responsive behavior and region visibility.
-   Template-specific layout metadata consumed by the existing shell.

A template must not embed a separate application shell, duplicate
navigation rendering, or own business workflow components.

The existing supported layout types (including Classic Sidebar, Compact
Sidebar, Horizontal Navigation, and any additional types already
registered in the repository) remain authoritative. This document does
not authorize inventing parallel layout engines or changing established
shell geometry.

### 3.2 Admin Theme

An Admin Theme defines semantic visual configuration consumed by the
existing theme provider and token system, including supported colors,
typography settings, density, radius, elevation, focus and interaction
states, and light/dark behavior.

Theme configuration must use the canonical EAOS design-token and theme
contracts. It must not create a second token vocabulary or bypass the
shared ThemeProvider.

### 3.3 Visual Treatment

A Visual Treatment is a reusable visual preset interpreted by the
existing `@eaos/ui/treatment` schema and renderer.

-   Preserve the existing treatment schema, renderer, and registered
    preset identities.
-   Do not recreate, rename, or fork the existing treatment engine.
-   A Theme may reference a Visual Treatment by stable ID and immutable
    version.
-   A Theme may supply supported overrides only where the existing
    schema permits them.
-   A template may recommend a theme, but must not force a theme or
    merge template structure with theme appearance.

### 3.4 Explicit non-goals

This governance does not authorize:

-   Application-specific Admin Shell implementations.
-   Duplicate shared forms, lists, tables, navigation, dialogs, buttons,
    or inputs.
-   Tenant editing of platform-published versions in place.
-   Browser localStorage as authoritative persistence.
-   A new configuration service that duplicates AppConfiguration.
-   Direct access by one plugin to another plugin's private tables.
-   Arbitrary executable JavaScript, CSS, HTML, or scripts embedded in
    published assets.
-   Unreviewed runtime code injection.

## 4. Ownership and responsibilities

  -----------------------------------------------------------------------
  Area                    Owner                   Responsibility
  ----------------------- ----------------------- -----------------------
  Shared Admin Shell and  EAOS Core               Runtime contracts,
  layout runtime                                  supported regions,
                                                  compatibility,
                                                  rendering

  Design tokens and       EAOS Core               Canonical tokens, theme
  ThemeProvider                                   resolution, shared
                                                  rendering

  Visual Treatment        EAOS Core shared UI     Schema, renderer,
  schema/renderer                                 registered preset
                                                  compatibility

  Authoring experience    DruChi Studio           Create/edit drafts,
                                                  preview, validation
                                                  feedback, submit for
                                                  publication

  Global catalogue and    EAOS platform/SMP       Server persistence,
  lifecycle                                       versioning, validation,
                                                  publication, access

  Global administration   EAOS SMP                Catalogue
                                                  administration,
                                                  application defaults,
                                                  tenant availability and
                                                  policy

  Application defaults    SMP / application       Select published
                          configuration           compatible defaults for
                          governance              an application

  Tenant customization    Tenant Admin Experience Tenant-owned overrides
                                                  within policy

  Application runtime     Each application        Resolve effective
                          through shared runtime  configuration and
                                                  render through
                                                  Universal Admin Shell
  -----------------------------------------------------------------------

DruChi Studio is an authoring client; it does not own the authoritative
catalogue. SMP is the governance and management interface; it does not
implement a separate rendering engine.

## 5. Authoring and lifecycle governance

### 5.1 Lifecycle

An asset version follows this lifecycle:

1.  **Draft** --- editable server-side working version.
2.  **Submitted** --- author has submitted the draft for
    validation/review.
3.  **Validation Failed** --- one or more required checks failed; draft
    remains editable.
4.  **Validated** --- all automated validation checks passed.
5.  **Published** --- immutable and available according to publication
    scope and policy.
6.  **Deprecated** --- remains resolvable for existing assignments, but
    is not offered for new assignments unless explicitly permitted.
7.  **Retired** --- unavailable for new assignments and upgrades;
    retained for audit and historical resolution.

The implementation may combine Submitted and Validated if the
repository's authorization workflow requires a simpler lifecycle, but it
must preserve explicit validation and publication gates.

### 5.2 Draft rules

-   Drafts are persisted to the platform server.
-   Drafts survive browser closure, sign-out, and authoring-device
    changes, subject to authorization.
-   Drafts are not visible to tenants or application users.
-   Draft editing uses optimistic concurrency or equivalent conflict
    detection.
-   A draft must record its base version when created from an existing
    asset.
-   Saving a draft does not publish it.

### 5.3 Publication rules

-   Only authorized SMP roles may publish.
-   Publication requires successful schema, reference, compatibility,
    security, and accessibility validation.
-   Published versions are immutable.
-   Publication creates an auditable event and records publisher and
    timestamp.
-   Publication scope must be explicit: platform-wide availability,
    selected applications, or a restricted audience.
-   Publication and default assignment are separate actions.
-   A published version can be deprecated or retired, but not silently
    edited or deleted.
-   Retiring an asset must not break existing tenant assignments; a
    supported replacement or fallback must be defined first.

### 5.4 Versioning

-   Every asset has a stable `AssetId`.
-   Every immutable revision has a stable `VersionId` and human-readable
    semantic version.
-   Version numbers are unique within an asset.
-   Published references pin both `AssetId` and `VersionId` (or
    equivalent immutable version key).
-   A change to a published asset creates a new version.
-   A version's referenced Visual Treatment version must also be
    immutable and resolvable.
-   Runtime/schema compatibility ranges must be explicit.
-   Version comparison and upgrade are explicit operations.

Recommended versioning convention:

-   **Major:** breaking schema or runtime contract change.
-   **Minor:** backward-compatible capability or configuration addition.
-   **Patch:** compatible correction that does not change the public
    contract.

The platform may enforce stricter rules where required by the actual
schema.

## 6. Catalogue visibility and distribution

The platform catalogue is the authoritative source for all global Admin
Template, Admin Theme, and Visual Treatment assets.

-   Store catalogue data in EAOS platform/SMP-owned persistence, not in
    Commerce, Academy, or other application business tables.
-   Reuse the existing platform database and persistence conventions
    after repository inspection; do not assume a physical database or
    table name in advance.
-   Catalogue queries must be permission- and publication-scope-aware.
-   Tenant clients may discover only published assets available to their
    application/tenant.
-   Drafts and validation diagnostics are restricted to authorized
    authors and administrators.
-   Assets should be distributed as validated, versioned data documents,
    not executable code.
-   The catalogue must expose immutable version metadata, compatibility,
    publication scope, preview metadata, and lifecycle state.

## 7. Application defaults and availability policy

SMP administrators configure Admin Experience policy per application.

For each application, the platform must be able to configure:

-   Default Admin Template (asset and version).
-   Default Admin Theme (asset and version).
-   Available alternative templates and themes.
-   Whether tenant-level template selection is allowed.
-   Whether tenant-level theme customization is allowed.
-   Whether tenant-level Visual Treatment customization is allowed.
-   Whether individual-user overrides are allowed.
-   Any compatibility or feature restrictions.

Rules:

-   Defaults must reference published, compatible versions.
-   An application default is not the same as a user's current
    preference.
-   A published asset is not automatically an application default.
-   A tenant may choose only from the application's permitted asset set.
-   Changing an application default affects new/default resolution but
    must not silently overwrite an existing tenant override.
-   If an application default is removed or deprecated, SMP must require
    a replacement or retain a valid fallback.

Application defaults must use the existing AppConfiguration architecture
and its established ownership/scope conventions. Confirm the exact
platform/application configuration boundary in the repository before
adding storage. Do not create a parallel configuration subsystem.

## 8. Tenant customization governance

### 8.1 Tenant capabilities

The tenant Admin Experience interface may allow a tenant administrator
to:

-   Select a permitted published Admin Template.
-   Select a permitted published Admin Theme.
-   Customize supported theme properties.
-   Customize supported Visual Treatment properties.
-   Preview changes before applying.
-   Restore the application default.
-   Review source asset/version and available upgrades.

All capabilities are controlled by application policy and authorization.

### 8.2 Customization model

Tenant customization is an isolated override/derived configuration that
references its source published asset and version.

-   It does not mutate the global asset.
-   It does not create a globally published asset.
-   It is stored within the tenant's application-instance boundary,
    using existing tenant configuration/AppConfiguration patterns.
-   It records source asset/version, tenant override version, author,
    and timestamps.
-   It may override only fields explicitly allowed by the schema and
    policy.
-   It must not allow arbitrary code, unsafe CSS injection, or
    shell/runtime contract changes.
-   One tenant's changes must never affect another tenant.

### 8.3 Upgrade behavior

When a new global version is published:

-   Existing tenants remain on their currently pinned version unless
    policy explicitly requires otherwise for a security or compatibility
    reason.
-   The platform exposes an upgrade notification or available-version
    indicator.
-   A tenant may preview and explicitly upgrade.
-   The upgrade process must reconcile tenant overrides against the new
    schema and report conflicts.
-   The tenant may retain a compatible customization, migrate it, or
    restore the application default.
-   No silent overwrite of tenant customizations is permitted.

A security-critical retirement may require forced migration, but it must
be an explicit, audited administrative action with a documented
fallback.

## 9. Configuration resolution and precedence

The effective Admin Experience is resolved in this order, with each
layer applied only when permitted by policy:

1.  EAOS platform fallback.
2.  Application default.
3.  Tenant Admin Experience selection and overrides.
4.  Individual-user preference, if enabled.
5.  Runtime compatibility and safety normalization.

The result is one effective configuration consumed by the Universal
Admin Shell and shared theme/treatment engines.

Important distinctions:

-   Platform fallback is not an application default.
-   Tenant customization is not a new global asset.
-   User preference is not tenant configuration.
-   The selected template and selected theme remain independent.
-   A theme's Visual Treatment reference is resolved by stable
    ID/version.
-   Invalid or incompatible configuration must fall back to the nearest
    valid governed default and emit diagnostics; it must not crash the
    shell.

## 10. Persistence and browser caching

### 10.1 Server authority

The server is authoritative for:

-   Draft assets.
-   Published catalogue assets and versions.
-   Publication and lifecycle metadata.
-   Application defaults and availability policy.
-   Tenant Admin Experience configuration and customization.
-   Audit history.

Use existing platform and tenant persistence boundaries. Physical
schemas and table names are implementation decisions subject to
repository inspection.

### 10.2 Browser cache

Browser storage is an optimization only.

Recommended approach:

-   IndexedDB for cached asset/configuration documents.
-   HTTP cache or Cache Storage for immutable assets and preview
    resources.
-   localStorage only for small preferences or cache metadata where
    appropriate.
-   ETag or version-based revalidation.
-   Immutable cache keys incorporating asset and version identity.
-   Cache invalidation/revalidation when the server indicates a newer
    version.
-   Offline use of the last known valid configuration, subject to
    expiration and policy.
-   Never treat a browser-only draft or local cache mutation as a
    published or authoritative change.

The cache must be scoped to the authenticated user, tenant, and
application as appropriate. Sensitive tenant configuration must not leak
across sign-in or tenant switching.

## 11. Security, authorization, and audit

Enforce authorization on the server, not only in the UI.

Required permission categories (map to the repository's actual
authorization naming conventions):

-   Catalogue read.
-   Draft create/update.
-   Submit for validation.
-   Validate.
-   Publish.
-   Deprecate/retire.
-   Configure application defaults.
-   Configure tenant availability/policy.
-   Read tenant Admin Experience.
-   Update tenant Admin Experience.
-   Apply/upgrade/restore tenant configuration.

Security requirements:

-   Validate all documents server-side against allow-listed schemas.
-   Reject executable payloads and unsupported properties.
-   Enforce tenant and application scope on every read/write.
-   Apply optimistic concurrency to mutable drafts/configuration.
-   Audit actor, action, asset/version, scope, timestamp, and outcome.
-   Avoid logging secrets or unnecessary tenant-sensitive values.
-   Validate asset references and compatibility before publication and
    runtime application.

## 12. Validation requirements

A publishable asset must pass applicable checks:

1.  Schema validity and supported schema version.
2.  Stable identity and version metadata.
3.  Referenced asset existence and immutable version resolution.
4.  Runtime and shell compatibility.
5.  Supported layout regions and layout constraints.
6.  Theme token and typography validity.
7.  Visual Treatment schema compatibility.
8.  Responsive behavior and minimum viewport behavior.
9.  Accessibility checks, including contrast and focus visibility where
    measurable.
10. Security checks against executable or unsafe payloads.
11. Required preview metadata and display name.
12. No duplicate or unsupported configuration keys.

Validation errors must be actionable and associated with a field/path
where possible.

## 13. Compatibility and fallback

-   The Universal Admin Shell remains the only Admin Shell renderer.
-   Existing supported layout templates remain supported unless
    deliberately deprecated through a versioned compatibility plan.
-   Existing canonical design tokens and ThemeProvider contracts remain
    authoritative.
-   Existing Visual Treatment schema and renderer remain authoritative.
-   Older tenant configurations must remain readable through supported
    migrations/adapters.
-   Unknown template/theme/treatment versions must not cause runtime
    failure.
-   Fallback must be deterministic and observable through diagnostics.
-   Do not silently reinterpret an unknown property.

## 14. Governance roles

Suggested role separation (map to existing EAOS roles and permission
model):

  -----------------------------------------------------------------------
  Role                                Allowed operations
  ----------------------------------- -----------------------------------
  Studio Author                       Create and edit authorized drafts;
                                      preview; submit

  Design Reviewer                     Review and request changes;
                                      validate where authorized

  SMP Publisher                       Publish, deprecate, retire

  SMP Application Administrator       Configure application defaults and
                                      availability

  Tenant Administrator                Select and customize permitted
                                      tenant Admin Experience

  End User                            Use effective Admin Experience;
                                      update personal preference only if
                                      enabled

  Platform Auditor                    Read lifecycle and audit history
  -----------------------------------------------------------------------

A single user may hold multiple roles where policy allows. The server
must enforce the effective permission set.

## 15. Migration and coexistence with current implementation

The implementation must preserve current EAOS capabilities:

-   Universal Admin Shell and its existing layout templates.
-   Existing `admin.layout.template` behavior, while distinguishing
    local/user selection from application defaults.
-   Existing `theme.admin` application configuration usage.
-   Existing ThemeProvider and canonical design-token contracts.
-   Existing `@eaos/ui/treatment` schema and renderer.
-   Existing Visual Treatment preset identities and current browser
    stores until a controlled migration is designed.

Do not delete or rename existing browser keys as part of initial server
persistence work. Introduce server-backed persistence and cache
synchronization additively. Define migration/precedence behavior for
existing local selections before changing runtime resolution.

Current browser persistence is not equivalent to server persistence. The
migration must make server data authoritative while preserving a safe
transition for existing users.

## 16. Operational requirements

-   Publication and configuration endpoints must be observable and
    auditable.
-   Catalogue APIs should support pagination, filtering, and version
    retrieval.
-   Cache responses should provide ETag or equivalent version metadata.
-   Runtime resolution should expose non-sensitive diagnostics for
    selected IDs/versions and fallback reasons.
-   Failed publish/upgrade operations must be atomic or recoverable.
-   Backup and restore procedures must cover platform catalogue and
    tenant configuration.
-   Published asset deletion should be prohibited; retirement is the
    supported lifecycle operation.

## 17. Acceptance criteria

Governance is implemented when:

1.  Studio-created drafts are persisted on the server.
2.  Drafts survive browser/device changes for authorized users.
3.  Drafts are not exposed to tenants before publication.
4.  Validation gates publication.
5.  Published versions are immutable and auditable.
6.  SMP can discover and manage published assets.
7.  SMP can assign application defaults independently from publication.
8.  SMP can control which assets and customization capabilities are
    available to each application/tenant.
9.  Tenants can select only permitted published assets.
10. Tenant customization is server-persisted and isolated.
11. Tenant customizations are not overwritten by global publication.
12. Browser cache revalidates against server versions and supports safe
    offline fallback.
13. Effective configuration resolves deterministically.
14. All applications render through the same Universal Admin Shell and
    existing shared engines.
15. Existing AppConfiguration, theme, layout, and treatment contracts
    remain compatible or have a documented migration.

## 18. Implementation decision gates

Before creating physical tables or APIs, implementation must inspect and
document:

-   Existing platform/SMP database and persistence ownership.
-   Existing AppConfiguration scopes and APIs.
-   Existing tenant configuration persistence.
-   Existing authorization/permission naming and role model.
-   Existing Visual Treatment schema, registry, renderer, and preset
    IDs.
-   Existing Theme Definition schema and ThemeProvider contracts.
-   Existing Admin layout template identifiers and runtime resolver.
-   Existing audit and migration conventions.

The implementation must extend the actual repository contracts. The
illustrative entity names in the implementation plan are not mandatory
physical table names.

## 19. Change control

Changes to this governance require an explicit version update and
review. A change that affects published schema compatibility, tenant
isolation, default resolution, or immutable version behavior is a
governance-level change and must not be introduced as an incidental
implementation detail.
