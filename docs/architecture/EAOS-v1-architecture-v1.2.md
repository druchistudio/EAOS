# EAOS v1.2 — Approved Architecture Updates

**Revision date:** 21 November 2026  
**Status:** Architecture update incorporating the owner's v1.2 requirements and the corrected tenant-level configuration decision.  
**Relationship to v1.1:** This addendum extends the v1.1 approved architecture baseline. It does not silently replace or weaken v1.1 decisions. Where this addendum explicitly corrects an earlier interpretation, this addendum takes precedence.

## 1. v1.2 change summary

This revision adds or clarifies the following architecture requirements:

1. Desktop application interaction model: Single Document Interface (SDI).
2. Application configuration: exactly one logical `AppConfiguration` table in each tenant database, storing both application-scoped and plugin-scoped configuration.
3. Configuration experience: a hierarchical, Visual Studio **Tools → Options**-style settings interface.
4. Theme design: two independent theme designers—Admin Theme Designer and CMS Theme Designer—using a shared token engine with separate token sets.
5. Typography: independent typography settings for Admin and CMS themes, including six selectable base reading sizes (`xs`, `sm`, `md`, `lg`, `xl`, `xxl`) and heading-size settings.
6. Form workflow: after **Save and Continue Editing**, reload the saved record from the current operational data store and continue with its latest concurrency version.
7. Concurrency: explicit optimistic-concurrency handling; never silently overwrite another user's changes or discard unsynchronized local edits.

## 2. Desktop application — Single Document Interface (SDI)

### 2.1 Decision

The EAOS desktop application shall use a **Single Document Interface (SDI)** model. Business documents, forms, reports and other work surfaces open as independent top-level application windows rather than as MDI child windows contained inside one parent document workspace.

Examples include:

- Sales Invoice
- Purchase Invoice
- Customer Ledger
- Product Master
- Stock Report
- Payment Voucher

### 2.2 Window and session model

- The application shell may provide the main navigation and launch surface.
- Each opened work surface is an independent top-level window managed by Tauri 2.
- Each window maintains its own view state, document context, navigation state and unsaved-edit state.
- Windows share the same authenticated user session, tenant context, application-product context and local tenant database.
- Opening another window must not create another tenant database, independent login session or separate synchronization identity.
- The application continues to enforce the v1.1 single-active-user-session rule.
- On logout or session invalidation, all windows belonging to that tenant/application session must be closed or invalidated. A window must not remain usable with stale authorization.
- Window creation and deep-link navigation must validate the requested tenant, product, plugin, document type and document identity against the active session and authorization rules.

### 2.3 Window context

The logical window context shall carry enough information to validate and restore the requested work surface. The context may include:

- `WindowId`
- `TenantId`
- `ProductId`
- `PluginId`, where applicable
- `DocumentType`
- `DocumentId`, where applicable
- authenticated actor/session reference
- navigation and restoration metadata

This is a logical contract, not a finalized physical database schema. Do not treat window context values supplied by a renderer as trusted authorization claims. The host and application services must validate them.

### 2.4 SDI acceptance requirements

- Multiple independent business windows can be opened and used concurrently.
- Each window preserves its own form/report state without corrupting another window's state.
- All windows use the same authorized tenant/product data context.
- Logout, tenant switch, product switch or session expiry invalidates affected windows.
- Closing one window does not unexpectedly terminate unrelated windows unless the user explicitly exits the application.
- Unsaved changes receive the application's defined close/discard confirmation workflow.

## 3. Application Configuration Architecture

### 3.1 Corrected and authoritative decision

**Every tenant database shall contain exactly one logical `AppConfiguration` table for that tenant and application product.**

This is the corrected interpretation and supersedes any earlier wording that could be read as one configuration table shared by all tenants of an application product.

Consequences:

- Each Commerce tenant database has its own `AppConfiguration` table.
- Each Academy tenant database has its own `AppConfiguration` table.
- Other application products follow the same rule.
- Configuration is isolated by the tenant database boundary.
- Application-level and plugin-level settings are stored in that same tenant-local table; do not create a separate configuration table for every plugin.
- Commerce and Academy remain in separate product database boundaries as required by v1.1. They do not share one transactional database or one tenant configuration table.

For Shared Database mode, the shared product database contains the product's tenant-scoped configuration records in its single `AppConfiguration` table. Every query and write must enforce `TenantId`. For Dedicated Database and Client Custom Server modes, the tenant's database contains its own table. Desktop/mobile SQLite mirrors the tenant/product configuration data required for local-first operation; it is not a replacement for the authoritative server-side tenant database.

### 3.2 Configuration scopes

The table supports at least these scopes:

| Scope | Meaning | PluginId |
| --- | --- | --- |
| `Application` | Configuration belonging to the application product as a whole | Null |
| `Plugin` | Configuration belonging to one installed/active plugin in that tenant/product | Required |

A plugin must not write into another plugin's configuration namespace unless an explicitly governed platform capability permits it. Application-scoped settings are managed by the application configuration capability and authorized administrators.

### 3.3 Logical record model

The following is a logical field model for architecture discussion, not a finalized physical schema:

| Field | Purpose |
| --- | --- |
| `Id` | Stable configuration record identity |
| `TenantId` | Tenant ownership and isolation |
| `ConfigurationScope` | `Application` or `Plugin` |
| `PluginId` | Null for application scope; required for plugin scope |
| `CategoryKey` | Hierarchical category identifier |
| `ConfigurationKey` | Stable setting key within its scope |
| `ConfigurationValue` | Serialized setting value |
| `DataType` | Value type, such as string, integer, decimal, boolean, date, JSON or reference |
| `IsEncrypted` | Indicates whether the value is protected as a secret |
| `IsActive` | Whether the setting is active |
| `ModifiedBy` | Actor responsible for the last change |
| `ModifiedOn` | Last modification timestamp |
| `Version` | Concurrency token/version |

The physical schema, indexes, uniqueness constraints, value serialization format, encryption mechanism and migration strategy must be specified in the implementation design before database implementation. The uniqueness rule must prevent duplicate keys within the same tenant, scope, plugin and configuration namespace.

### 3.4 Configuration metadata contract

Plugins declare configuration definitions as metadata. A definition should support:

- Stable key and category path
- Display label and description/help text
- Data type and default value
- Editor type (text, number, toggle, select, multi-select, date, color, secret, reference picker, structured editor, etc.)
- Validation rules, allowed values and range constraints
- Required/optional status
- Secret/encrypted-value designation
- Whether a restart or reload is required
- Whether the setting is tenant-configurable
- Which tenant roles or capabilities may view/change it
- Sensible display order and grouping
- Plugin compatibility/schema version

The plugin metadata describes the setting and its editor; the tenant's `AppConfiguration` table stores the tenant's configured value. A plugin must not create its own competing configuration persistence table for ordinary application settings.

### 3.5 Configuration UI — Tools → Options pattern

The configuration screen shall follow the interaction model of Visual Studio **Tools → Options**:

- Left pane: searchable, nested category tree.
- Right pane: properties for the selected category.
- Categories may contain nested categories to any supported depth.
- Application-level categories and plugin-level categories are presented in one coherent tree, while clearly identifying their ownership.
- The right pane renders the correct editor based on the plugin/application configuration metadata.
- Support validation messages, descriptions, defaults, reset-to-default actions and unsaved-change indication.
- Secret values must be masked and must not be returned to clients in plaintext unless a narrowly authorized workflow explicitly requires it.
- The UI must handle unavailable, disabled, incompatible or uninstalled plugin settings without silently deleting stored values.
- Search should locate settings by category, name, key and description.

Illustrative tree:

```text
Options
├── Application
│   ├── General
│   ├── Regional
│   ├── Printing
│   └── Security
└── Plugins
    ├── Accounts
    │   ├── General
    │   └── Numbering
    ├── Inventory
    │   ├── General
    │   └── Stock Rules
    └── Commerce
        ├── Sales
        └── Pricing
```

The actual category tree is supplied by application and installed plugin metadata; this example is illustrative, not a fixed catalog.

### 3.6 Defaults and effective configuration

The runtime must distinguish declared defaults from tenant-persisted overrides. A proposed resolution order is:

1. Platform-protected defaults and policies
2. Application product defaults
3. Tenant application-scope values
4. Plugin-declared defaults
5. Tenant plugin-scope values

The effective-value resolver must enforce protected platform policies. A tenant or plugin setting cannot weaken or override a protected security, authorization, licensing or data-isolation rule. The final precedence and merge semantics for structured values must be specified before implementation; do not assume deep-merge behavior.

### 3.7 Local-first configuration behavior

Consistent with v1.1:

- Desktop/mobile applications use their provisioned local SQLite database as the operational source while offline.
- The local database contains the tenant's configuration records and metadata needed by installed plugins.
- Local configuration edits are committed locally and included in the established synchronization/outbox mechanism where they are sync-eligible.
- Server-originated configuration changes are pulled and applied using the synchronization and conflict rules.
- A local configuration change must not silently overwrite a newer server change.
- Configuration metadata/schema compatibility is checked during plugin activation, application upgrade and synchronization.
- Control Panel settings remain in the server-only `ControlPanelDB` boundary and are not stored in the tenant `AppConfiguration` table.

## 4. Theme Architecture

### 4.1 Two independent theme designers

EAOS shall provide two separate theme-design experiences:

1. **Admin Theme Designer** — for authenticated administrative/application interfaces.
2. **CMS Theme Designer** — for public-facing websites, storefronts, landing pages and other CMS-rendered experiences.

The designers may reuse a shared token engine, validation engine, preview infrastructure and design-system tooling. They must maintain separate theme configurations and token namespaces. An Admin theme must not implicitly become the CMS theme, or vice versa.

### 4.2 Theme responsibility

**Admin Theme** applies to authenticated application surfaces, including:

- Navigation, menus and toolbars
- Forms and data-entry controls
- Tables, grids and lists
- Dialogs, drawers and popovers
- Dashboards, cards and charts
- Reports and other authenticated work surfaces

**CMS Theme** applies to public-facing surfaces, including:

- Website layouts and page sections
- Public navigation and headers/footers
- Public forms and calls to action
- Product/catalog pages and storefronts
- Landing pages and CMS content blocks

A component must declare which theme context it consumes. A public CMS block must not accidentally inherit Admin theme tokens merely because it reuses a low-level UI primitive.

### 4.3 Token architecture

Theme-aware UI elements, components and blocks must consume design tokens rather than hardcoded presentation values.

Use three conceptual token layers:

1. **Primitive tokens** — raw palette, spacing, typography, radius and elevation values.
2. **Semantic tokens** — intent-based values such as background, foreground, primary, muted, border, destructive and focus.
3. **Component tokens** — component-specific values such as button height, button radius, input border, table row height and card shadow.

Illustrative semantic CSS custom properties:

```css
--color-background
--color-foreground
--color-primary
--color-primary-foreground
--color-card
--color-border
--color-muted
--color-muted-foreground
--color-destructive
--color-focus-ring
--radius-default
--shadow-card
```

Illustrative component tokens:

```css
--button-height
--button-radius
--button-font-size
--input-height
--input-radius
--table-row-height
--card-radius
```

These names are illustrative token contracts. The final canonical token dictionary must be documented and versioned so that components and third-party plugins can depend on stable names.

### 4.4 Theme isolation and application

- Admin and CMS theme values are stored and versioned independently.
- Admin components resolve Admin theme tokens only.
- Public website/CMS components resolve CMS theme tokens only.
- Shared primitives may be reused only when they are theme-context-aware and consume the active theme's semantic tokens.
- Theme changes must be previewable before publishing/applying.
- Theme validation must identify missing tokens, invalid values and incompatible component token requirements.
- Components must provide safe fallbacks for optional tokens without bypassing the token system.
- Plugin and marketplace components must declare token requirements and must not inject global styles that break other plugins or theme contexts.

## 5. Typography and Reading Clarity

### 5.1 Independent typography controls

Both Admin Theme Designer and CMS Theme Designer shall expose typography settings independently. At minimum, each shall support:

- Base reading-size selection: `xxs` `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, `xxxl`
- Heading sizes from H1 through H6
- Font family
- Body and heading font weights
- Line height
- Letter spacing
- Optional minimum readable size
- Live preview across representative controls, paragraphs, headings, forms, tables and navigation

The six base-size choices are intended to improve reading clarity, including for older users. The exact pixel mapping and heading scale are design-system defaults to be finalized and validated in the design specification.

### 5.2 rem-based typography

Typography should use `rem`-based sizing so that text responds consistently to browser zoom and user accessibility settings. However, changing the global `html { font-size }` also changes every `rem`-based layout measurement, including spacing, control dimensions and many Tailwind utility values. That would unintentionally scale the entire layout when the user only requested a reading-size adjustment.

Therefore:

- Keep the browser/root rem baseline under normal browser/user control.
- Implement the selected reading-size option through a typography scale token or multiplier.
- Define body, small text, labels, captions and heading tokens using rem-based expressions multiplied by the selected typography scale.
- Keep spacing, layout dimensions and component geometry on their own design tokens; do not couple them to the reading-size preference unless a separate density/scale feature is intentionally designed.
- Apply separate Admin and CMS typography-scale tokens.

Illustrative implementation:

```css
.admin-theme {
  --admin-type-scale: 1;
  --admin-font-body: calc(1rem * var(--admin-type-scale));
  --admin-font-xs: calc(0.75rem * var(--admin-type-scale));
  --admin-font-sm: calc(0.875rem * var(--admin-type-scale));
  --admin-font-md: calc(1rem * var(--admin-type-scale));
  --admin-font-lg: calc(1.125rem * var(--admin-type-scale));
  --admin-font-xl: calc(1.25rem * var(--admin-type-scale));
  --admin-font-xxl: calc(1.5rem * var(--admin-type-scale));
}

.cms-theme {
  --cms-type-scale: 1;
  --cms-font-body: calc(1rem * var(--cms-type-scale));
}
```

The eight user-facing choices map to documented scale multipliers. A starting mapping may be `xxs = 0.825`, `xs = 0.875`, `sm = 0.9375`, `md = 1`, `lg = 1.125`, `xl = 1.25`, `xxl = 1.375`, `xxxl = 1.1.6` using `md` as the 16px-equivalent baseline when the browser root is 16px. These are proposed defaults, not immutable owner-approved pixel values.

Heading tokens are independently configurable and should be based on the selected typography scale, for example:

```css
--admin-heading-h1: calc(2.25rem * var(--admin-type-scale));
--admin-heading-h2: calc(1.875rem * var(--admin-type-scale));
--admin-heading-h3: calc(1.5rem * var(--admin-type-scale));
--admin-heading-h4: calc(1.25rem * var(--admin-type-scale));
--admin-heading-h5: calc(1.125rem * var(--admin-type-scale));
--admin-heading-h6: calc(1rem * var(--admin-type-scale));
```

### 5.3 Accessibility and responsive validation

- Respect browser zoom and operating-system accessibility settings.
- Do not use fixed heights that clip enlarged text.
- Test dialogs, menus, tables, grids, forms, reports and responsive breakpoints at all six text-size settings.
- Provide wrapping, scrolling or responsive alternatives where enlarged text no longer fits.
- Preserve keyboard navigation, focus visibility and sufficient contrast.
- Do not assume that a larger font setting alone guarantees accessibility; contrast, line height, spacing and interaction targets also matter.

## 6. Save and Continue Editing — Data Freshness Rule

### 6.1 Required behavior

When a form offers **Save and Continue Editing**, the application must reload the saved record from the current operational data store after a successful save and continue editing using the refreshed record and its latest concurrency version.

The purpose is to avoid continuing with a stale in-memory entity/version after a save, which can cause avoidable concurrency failures.

### 6.2 Web application behavior

For server-backed web workflows:

1. Submit the save command with the record's current concurrency token.
2. The server validates authorization and concurrency.
3. The server commits the change transactionally.
4. The server returns the committed identity and current version/token.
5. The client fetches the saved record again from the server using the authorized tenant/product context.
6. The form replaces its baseline entity and concurrency token with the freshly fetched values.
7. The form remains open and may continue editing.

If the post-save fetch fails, the UI must not pretend that it has a fresh record. It should show that the save succeeded but refresh failed, preserve the known committed version, and offer a safe refresh/retry path.

### 6.3 Desktop/mobile local-first behavior

Desktop/mobile follow the v1.1 local-first architecture. The local tenant/product SQLite database is the operational source for ordinary business reads and writes while offline and during normal local-first operation.

Therefore, for desktop/mobile:

1. Commit the save and outbox event atomically in the local SQLite transaction.
2. After commit, reload the saved record from the same local SQLite database.
3. Replace the form's baseline entity and local concurrency/version metadata with the reloaded values.
4. Continue editing against that refreshed local record.
5. Signal the synchronization worker; synchronization proceeds independently under the v1.1 rules.

**Do not fetch the server copy after every local save and overwrite the local form/database.** The server may not yet contain unsynchronized local changes. Doing so could discard local work or mix server and local transaction states, violating the approved local-first design.

If a server pull or synchronization conflict changes the record while the form is open, apply the defined conflict workflow. Preserve unsynchronized local edits and require explicit reconciliation; never silently replace dirty form state.

## 7. Optimistic Concurrency and Conflict Handling

### 7.1 Versioned records

Every mutable entity requiring concurrency protection must have a concurrency mechanism. The logical model includes:

- Entity identity
- Business fields
- Creation actor/time
- Modification actor/time
- Version/concurrency token

The physical token type and implementation are technology-specific and must be selected in the database/API implementation design. A timestamp alone must not be assumed to be a safe concurrency token unless its uniqueness and update semantics are proven.

### 7.2 Server-side rule

- A write includes the version the client last read.
- The server compares it with the current persisted version inside the transaction.
- If the versions match, the server commits the update and advances the version.
- If the versions do not match, the server rejects the stale update with a concurrency conflict.
- The server must not silently apply last-write-wins to ordinary business records.
- The API returns a structured conflict response that identifies the entity and allows the client to fetch current data.

The user-facing conflict message specified in v1.1 remains:

> Data is changed by some user, please fetch new data and edit again

### 7.3 Local-first rule

- Local SQLite writes use a local concurrency/version mechanism.
- The local save and outbox operation are committed in the same SQLite transaction.
- During synchronization, the server validates the operation against the server-side version and authorization policy.
- A stale server version is rejected as a conflict; the local change is preserved for review/re-edit.
- Synchronization identity does not grant business-data permissions.
- The original actor and provenance remain available for audit and server-side authorization.

### 7.4 Form state and user experience

A concurrency-aware form should track:

- Last loaded entity/version
- Dirty/clean state
- Last successful save
- Current save state
- Synchronization state
- Conflict state
- Whether a refresh is required

The UI may expose states such as:

- Saved
- Saved locally
- Waiting to synchronize
- Synchronized
- Conflict detected
- Refresh required

The form must preserve user-entered data when a conflict occurs. It must not automatically discard dirty fields or silently merge conflicting values without a defined merge policy.

### 7.5 Supported actions

Forms may expose Save, Save and Close, Save and Continue Editing, Cancel, Refresh and conflict-resolution actions as appropriate. Each action must have a defined persistence and concurrency contract. A refresh that would discard unsaved edits must request confirmation or provide a safe preservation workflow.

## 8. v1.2 Decision Register — To Be Formalized During Architecture Rebaseline

The following decision topics must be reconciled with the existing ADR numbering and governance process. The identifiers below are topic labels, not permission to create duplicate or conflicting ADR files:

| Topic | Decision |
| --- | --- |
| Desktop UI | SDI window model for desktop application |
| Tenant configuration | Exactly one logical `AppConfiguration` table per tenant database |
| Configuration scopes | Application and Plugin scopes in the same table |
| Configuration UX | Hierarchical Tools → Options-style settings interface |
| Theme designers | Separate Admin and CMS theme designers |
| Theme tokens | Shared token infrastructure; independent Admin/CMS token sets |
| Typography | Separate Admin/CMS typography settings; six reading-size options |
| Typography units | rem-based typography with independent scale tokens; do not unintentionally scale layout |
| Save and Continue Editing | Reload saved record from the current operational store |
| Web concurrency | Server version check and post-save server reload |
| Desktop/mobile concurrency | Local SQLite reload after local commit; background sync separately |
| Conflict handling | Explicit optimistic concurrency; preserve local edits; no silent overwrite |

## 9. Implementation boundaries and items still requiring detailed specifications

This architecture update defines required behavior, but does not authorize immediate application implementation. The following require implementation-level specifications and acceptance tests:

- Tauri 2 SDI window lifecycle, naming, restoration, deep links and secure inter-window communication.
- Exact `AppConfiguration` physical schema, indexes, uniqueness rules, value encoding and migrations.
- Configuration metadata manifest contract, schema versioning and plugin compatibility behavior.
- Configuration secret encryption, key management, masking and rotation.
- Configuration cache/invalidation and synchronization conflict policy.
- Exact Admin and CMS token dictionaries, token versioning and theme persistence/publication lifecycle.
- Theme preview isolation and safe third-party component styling rules.
- Exact six typography-size mappings, heading defaults and visual regression/accessibility test matrix.
- Database-specific concurrency token implementation and API conflict response contract.
- Conflict-resolution UX and behavior for forms with unsaved local changes.
- Behavior when a save succeeds but the subsequent read/reload fails.

Each implementation item must be delivered through the established task governance: unique task ID, specification, acceptance criteria, exact file manifest, tests, actual verification evidence, completion record, implementation register and current-state update. Do not implement multiple tasks at once.

## 10. Precedence and preservation of v1.1

This v1.2 addendum supplements the v1.1 baseline retained below. All v1.1 decisions remain in force unless explicitly refined here. In particular:

- Tauri 2 remains the desktop shell; Tauri 2 with Capacitor remains the mobile direction.
- Separate product database boundaries remain mandatory; Commerce and Academy do not share a transactional database.
- Shared, Dedicated and Client Custom Server tenant database modes remain as defined in v1.1.
- Desktop/mobile remains local-first with SQLite as the operational store.
- Control Panel remains server-only and isolated in `ControlPanelDB`.
- Offline authentication remains local-password.
- Synchronization remains all-tenant replication scope with tenant-device synchronization identity; it does not grant interactive business-data access.
- Subscription expiry remains read-only as defined in v1.1.
- Role/entity permissions and product-specific visibility remain enforced for interactive access and AI reporting.
- The plugin-first modular architecture, semantic reporting layer and safe structured-report execution remain in force.

---

# EAOS v1.1 — Previously Approved Architecture Baseline

The original v1.1 baseline is retained below for traceability. The v1.2 addendum above is authoritative where it clarifies or corrects a point.

# EAOS v1 --- Complete Product and Technical Architecture

**Document:** `EAOS-v1-architecture.md`\
**Version:** 1.1\
**Status:** Consolidated target architecture with owner-confirmed
baseline decisions\
**Purpose:** Authoritative product-level architecture reference for EAOS
greenfield development\
**Scope:** Product vision, plugin platform, products, runtime, metadata,
AI, reporting, subscriptions, marketplace, security, data, deployment
and developer ecosystem

------------------------------------------------------------------------

## Document Status and How to Use This Reference

This document consolidates the EAOS product architecture and the
AI-assisted reporting architecture into one reference. It incorporates
the plugin-first product direction and the owner-confirmed v1.1 baseline
addendum. Where earlier sections conflict with the v1.1 addendum, the
addendum is authoritative.

It describes the **target architecture**, not a claim that the platform
has already been implemented.

Use this document as the common product and architecture reference when
preparing subsystem specifications, architecture decisions,
implementation tasks and Cursor instructions. It does not authorize
implementation by itself.

### Architecture status conventions

- **Established direction:** A product or technology direction
    explicitly selected for EAOS.
- **Target capability:** A capability EAOS is intended to provide; its
    detailed contract may still need a specification.
- **Proposed design:** A recommended design to be reviewed and
    approved through a task or ADR before implementation.
- **Pending decision:** A question that must be resolved before the
    affected implementation begins.

The workspace's existing root `README.md` and engineering governance
remain authoritative for the current physical directory structure until
a dedicated architecture rebaseline task is completed and approved. This
document defines logical architecture boundaries; it does not silently
authorize a new directory tree or new deployable services.

# EAOS v1.1 --- Approved Architecture Baseline Addendum

**Baseline version:** 1.1\
**Status:** Owner-confirmed architecture baseline, pending workspace
rebaseline and formal ADR registration\
**Supersedes:** Conflicting target statements in earlier sections of
this document\
**Effective scope:** Product boundaries, identity isolation, database
ownership, desktop/mobile local-first operation, synchronization,
authorization, subscription expiry, channel partners, referrals, media
storage and quotas

This addendum records the architecture decisions confirmed by the
product owner on 21 November 2026. It is normative for future
architecture specifications. Where an earlier section conflicts with
this addendum, this addendum takes precedence. Unaffected product,
plugin, Studio, AI, semantic reporting, SDK, CLI and Marketplace
direction remains in force.

This is an approved target architecture, not a claim that any capability
has been implemented. It does not authorize code creation or physical
workspace restructuring by itself. The architecture rebaseline task must
reconcile the workspace documents, ADRs, roadmap and authoritative
directory structure before implementation.

## A.1 Architecture invariants

1. Control Panel identity is isolated from all tenant identities and
    tenant business data.
2. Control Panel identity records are stored in `ControlPanelDB`.
3. Tenant identities are stored in the relevant application product's
    tenant database.
4. Each application product has its own database boundary. Products do
    not share transactional databases with one another.
5. Shared database mode means tenants of the same application product
    share that product's database; it does not mean different products
    share a database.
6. Dedicated database mode provisions a separate database for a tenant.
7. Client Custom Server mode uses a client-provided SQL Server or
    PostgreSQL database. A tenant uses one server database provider at a
    time.
8. Control Panel and browser-based Web applications always use server
    databases. They do not use SQLite as an operational business
    database.
9. Supported desktop and mobile applications use a
    tenant/product-specific SQLite database as their primary operational
    database after successful first-time provisioning.
10. A device may host multiple tenants and multiple products. Each
    tenant/product combination has an independent local database. Local
    databases and synchronization state must never be merged across
    tenants or products.
11. Desktop/mobile operation is single-user-at-a-time within an active
    application session. Different users may log in sequentially to the
    same tenant/product installation and use the same tenant database,
    subject to authorization.
12. Logout clears the active user's session and transient secrets. It
    does not delete the local database, business data, other users'
    provisioned authentication records, synchronization queues or
    checkpoints.
13. Synchronization is independent of the currently logged-in user and
    operates using a device/tenant synchronization identity.
14. The approved synchronization dataset is all tenant business data for
    the relevant product/tenant database, not only records belonging to
    the currently logged-in user. User-facing access remains controlled
    by authorization policies.
15. Offline subscription expiry results in read-only access to existing
    local data. Create, update, delete and other write operations are
    blocked after expiry. The server remains authoritative for
    subscription status.
16. The synchronization protocol uses a transactional outbox,
    incremental pull, idempotent operations and optimistic concurrency.
    The server accepts the first valid update against a record version
    and rejects stale submissions.
17. No guaranteed closed-application background synchronization is
    required for v1. Synchronization is automatic while the application
    is running, after saves, on startup, on demand and at configured
    intervals.
18. Partner commission is a 30% commission pool. First-level and
    second-level referral incentives of 10% and 5% are deducted from
    that pool; the partner retains 15% when both levels qualify.
19. Media is accessed through the EAOS API and stored using the selected
    Backblaze integration direction, with tenant/plugin organization and
    subscription-based quotas.
20. The initial deployment architecture remains a modular monolith.
    Logical component boundaries do not automatically become separate
    deployable microservices.

## A.2 Identity and security-domain separation

### A.2.1 Control Panel identity

Control Panel identities are stored in `ControlPanelDB`. They
authenticate only to Control Panel APIs and capabilities. Examples
include EAOS platform administrators, catalog administrators,
subscription administrators, partner managers, finance operators and
support operators.

A Control Panel identity cannot: - authenticate as a tenant user; -
query tenant business entities or tenant reports; - access a tenant's
local SQLite database; - use tenant business APIs under a Control Panel
identity; or - inherit tenant permissions.

Control Panel authorization is independent from tenant RBAC. Control
Panel roles and permissions govern platform administration only.

### A.2.2 Tenant identity

Tenant identities are stored in the relevant application product's
tenant database. Authentication is scoped to the product and tenant
context. A tenant identity cannot authenticate to Control Panel APIs.

In Shared mode, tenant identity records coexist in the product database
with strict tenant scoping. In Dedicated and Client Custom Server modes,
identity records reside in the tenant's dedicated product database.

### A.2.3 Provisioning boundary

Control Panel may initiate tenant lifecycle operations through dedicated
provisioning contracts, including database creation, migration, seeding,
activation, suspension and entitlement updates. This is not
general-purpose access to tenant business data.

Provisioning services must use narrowly scoped service credentials,
explicit tenant/product identifiers, auditable operations and
least-privilege database access. Tenant business APIs remain protected
by tenant identity and tenant authorization.

## A.3 Product database and tenant provisioning model

Each application product has an independent database boundary and
schema/migration lifecycle.

  -----------------------------------------------------------------------
  Provisioning mode                   Normative behavior
  ----------------------------------- -----------------------------------
  Shared                              A database is created for the
                                      application product installation.
                                      Multiple tenants of that same
                                      product share it. Tenant isolation
                                      is enforced in every applicable
                                      data access path.

  Dedicated                           A separate database is provisioned
                                      for the tenant. Product migrations
                                      and seed data are applied to that
                                      database.

Client Custom Server                The client supplies connection
                                      details during provisioning. SQL
                                      Server or PostgreSQL is supported.
                                      A tenant uses one provider, not
                                      both, for its primary transactional
                                      database
  -----------------------------------------------------------------------

Commerce and Academy, for example, have separate product databases even
when they belong to the same customer organization. If one organization
registers both products, it has separate tenant/product contexts and
separate local SQLite databases for those products.

Database provisioning mode is independent of local SQLite. A tenant
whose server database is PostgreSQL or SQL Server can use SQLite locally
on supported desktop/mobile installations.

## A.4 Desktop/mobile local-first runtime

### A.4.1 Operating modes

  -----------------------------------------------------------------------
  Client/mode             Primary business data   SQLite operational
                          source                  database
  ----------------------- ----------------------- -----------------------
  Control Panel           ControlPanelDB through  Not permitted
                          server APIs

  Web application         Product tenant server   Not permitted
                          database through server
                          APIs

  Desktop/mobile, offline Product tenant server   Not used for business
  feature disabled        database through APIs   operations

  Desktop/mobile,         Server for              Being created and
  first-time provisioning authentication and      seeded
                          initialization; no
                          business runtime until  
                          initialization succeeds

  Desktop/mobile,         Tenant/product SQLite   Primary operational
  initialized local-first database                database
  mode

Desktop/mobile, local   Explicit recovery or    Must not silently
  database                unavailable state       create an empty
  invalid/unavailable                             replacement or switch
                                                  unpredictably to server
                                                  transactions
  -----------------------------------------------------------------------

### A.4.2 First installation and first login

On first installation, no tenant/product local database is assumed to
exist. The application connects to the server and authenticates the
tenant user. It checks the tenant's offline setting and the user's role
eligibility. If eligible, it:

1. identifies the exact product and tenant context;
2. creates the separate SQLite database for that tenant/product on the
    device;
3. initializes the complete supported local schema;
4. applies ordered local migrations;
5. seeds required platform, product and plugin metadata;
6. provisions the local-password authentication profile for eligible
    tenant users;
7. performs initial synchronization of the all-tenant dataset for that
    product/tenant;
8. verifies database integrity, tenant/product binding and schema
    version; and
9. commits a durable local provisioning record/flag only after
    successful validation.

The existence flag is not sufficient evidence that the database is
usable. Startup must validate the database file, product and tenant
binding, schema version and integrity metadata.

### A.4.3 Subsequent startup

When a valid local database is provisioned, the desktop/mobile
application opens it as the primary business database and authenticates
the user locally. It does not route ordinary business reads and writes
to the server. The server is accessed through the synchronization
protocol and for explicitly server-only operations.

If the local database is missing, corrupt, incompatible or locked, the
application enters an explicit recovery/unavailable flow. It must not
silently create a blank database, lose pending changes or unpredictably
mix local and server transaction sources.

### A.4.4 Multiple tenants and products on one device

A device can host multiple business firms and products. Each
tenant/product combination has its own SQLite file, local metadata,
outbox, checkpoints, migration history and synchronization identity.

Illustrative example:

``` text
Device
├── Business-A
│   ├── DruChi-Commerce.sqlite
│   └── DruChi-Academy.sqlite
└── Business-B
    └── DruChi-Commerce.sqlite
```

The physical file names and paths are implementation details to be
specified later. The invariant is that tenant/product databases and
synchronization state remain separate and cannot be merged.

### A.4.5 Single-user active session and logout

Only one tenant user is active in a given application session. Multiple
users may use the same installation sequentially. The tenant database is
retained and shared as the local business data store, with authorization
enforced separately for each logged-in user.

On logout: - terminate the active session; - clear access tokens,
transient session secrets and in-memory user state; - close or release
user-scoped resources; and - retain the tenant database, business data,
synchronization outbox, checkpoints, device/tenant sync identity and
other users' provisioned local authentication profiles.

For offline local-password login to work after logout, the device
retains a securely protected password verifier for each provisioned
user. It never stores plaintext passwords. Logout clears the active
session credentials, not the persistent verifier needed to authenticate
that user again.

## A.5 Local authentication and authorization

### A.5.1 Offline authentication

Offline login uses local-password authentication. The password is
verified against a securely salted, computationally expensive password
verifier stored in protected local storage/database. Plaintext passwords
must never be stored.

The first-time online authentication/provisioning process establishes
the local authentication profile. A new device without the user's
provisioned local authentication profile must connect to the server to
authenticate and provision the profile and authorized local data before
offline login is possible.

### A.5.2 Permission model

The entity permission vocabulary is:

- Read (R)
- View (V)
- VisibleInMenu (VIM)
- Create (C)
- Update (U)
- Delete (D)
- Print (P)
- Import (I)
- Export (E)
- Share (S)
- UICustomization (UIC)
- CreateSubviews (CSV)

Permissions can be assigned by role and user. The confirmed precedence
is that role permissions take precedence over user-level permissions.
The detailed merge/deny algorithm must be specified consistently;
user-level settings must not silently bypass a role restriction.

VIM controls navigation visibility only. It is not a security boundary.
The API, local data-access layer, query/report engine and operation
handlers must enforce the corresponding permissions independently.

### A.5.3 Global Access

Global Access is an entity-level action object. It may independently
enable: - Read - Create - Update - Delete - VisibleInMenu

Only explicitly enabled actions apply to the relevant entity. Global
Access does not implicitly grant Print, Import, Export, Share,
UICustomization or CreateSubviews.

### A.5.4 Record ownership and visibility

The universal ownership/assignment business rules are deferred to
application-product model design. The platform supplies authorization
and enforcement capabilities, but each product/plugin defines the
business meaning of owner, assigned user, assigned role, department,
branch, route, class or other scope.

### A.5.5 All-tenant local synchronization versus user access

The approved synchronization dataset is all tenant business data for the
relevant product/tenant database. It includes records created or
modified by different users and is not restricted to the currently
logged-in user.

This is a replication scope, not an authorization grant. Every logged-in
user remains restricted by their roles, entity permissions, Global
Access configuration and product-defined record visibility rules. Local
query execution and UI access must enforce those rules even though the
local database contains the full tenant dataset.

The synchronization identity is not a tenant superuser for interactive
application access. It is a narrowly scoped device/tenant identity used
by the synchronization protocol.

## A.6 Synchronization architecture

### A.6.1 Selected synchronization pattern

The target design uses: - transactional outbox on SQLite; - batched
upload of pending operations; - idempotency keys for safe retries; -
server-side tenant/product and actor validation; - optimistic
concurrency using server record versions; - incremental server-to-local
pull using durable checkpoints; - transactional application of
downloaded changes; - acknowledgements for accepted operations; -
durable conflict records for rejected stale operations; and -
retry/backoff and synchronization diagnostics.

### A.6.2 Local save behavior

A local business save and its outbox operation are committed in the same
SQLite transaction. The UI does not wait for server availability. After
commit, the synchronization worker is signaled to process pending work.
A save does not start an independent full-database sync for every row;
operations are batched.

### A.6.3 Synchronization triggers

Synchronization is triggered: 1. promptly after each successful local
save (through outbox notification and batching); 2. on application
startup; 3. by an explicit user-initiated Sync action; and 4. at
configurable intervals while the application is running.

The recommended initial interval is five minutes while active, with
idle/backoff adjustments. The exact interval is configurable per
product. Network failure uses exponential backoff and jitter. The worker
should respect connectivity, battery-saver and platform scheduling
signals.

### A.6.4 User-independent device/tenant synchronization identity

There is one synchronization identity per device and tenant, scoped to
the relevant application product context. It is independent of the
currently logged-in user. The identity and credentials are protected
using platform-secure storage.

The server validates device registration/status, tenant/product scope,
operation identity, original actor, operation provenance and current
synchronization eligibility. The sync identity cannot be used to
interactively read tenant data or bypass business authorization.

Business operations retain the original user's CreatedBy/ModifiedBy
attribution. Synchronization must not replace the business actor with
the device sync identity.

If a user's role is revoked or changed, pending operations are subject
to server-side policy validation. Possession of a valid device sync
identity does not automatically authorize a previously queued business
operation.

### A.6.5 All-tenant synchronization

The synchronization engine processes the full configured tenant dataset
for the product, independently of which user last logged in. Upload and
pull are tenant/product scoped. A tenant's synchronization must never
read or write another tenant's local database or outbox.

### A.6.6 Conflict policy

The server uses optimistic concurrency. Each local record carries the
server version on which the local edit was based. The server accepts the
first valid update against the current version. A later submission based
on a stale version is rejected.

The user-facing conflict message is:

> Data is changed by some user, please fetch new data and edit again

The rejected local change is retained for review/re-edit. It must not
silently overwrite the server record. Retry handling must be idempotent
and must not duplicate successful operations.

### A.6.7 Closed-application synchronization

Guaranteed synchronization while the application is closed is not a v1
requirement. No always-running service or additional outbox executable
is required for v1. Synchronization runs automatically while the
application is active, after saves, on startup, on demand and at
configured intervals. Native OS background execution may be considered
later as an optional capability after platform-specific validation; no
guarantee of immediate execution is made.

## A.7 Migration, integrity and recovery

Local SQLite migrations are versioned and ordered. The implementation
must use a safe migration strategy with integrity validation and
recoverability.

Required controls: - migration history and schema version; - migration
integrity/checksum validation; - pre-migration backup or equivalent
recoverable snapshot; - transactional migration where supported; -
validation before committing the new version; - restoration or safe
recovery if migration fails; - compatibility checks between application,
plugin metadata and local schema; - no deletion of the only copy of
unsynchronized data; and - explicit recovery state when a supported
migration path is unavailable.

The server product database and local SQLite database have separate
migration execution histories. A matching logical schema release does
not imply that their physical migration histories are identical.

## A.8 Subscription entitlement and expiry in local-first mode

Subscription dates/status are obtained from the server and stored
locally in encrypted form. Encryption keys must be protected by the
operating system's secure credential facilities and must not be stored
beside the encrypted entitlement data.

The application warns the user 15 days before subscription expiry.
Synchronization refreshes entitlement information when online.

After the locally recognized subscription expiry date, the application
enters read-only mode: - existing local data can be viewed subject to
normal permissions; - create, update and delete operations are
blocked; - other write-capable business operations are blocked according
to their write effect; - synchronization may continue for permitted
entitlement refresh and safe pending-operation handling, but must not
use the device to bypass the expired entitlement.

The server remains authoritative for subscription status. The exact
handling of clock tampering, stale entitlement data and pending outbox
operations at expiry must be specified in the entitlement/security
implementation design. This baseline does not invent an offline grace
period.

## A.9 Control Panel, subscriptions and Channel Partner Management

Control Panel remains server-only and uses ControlPanelDB. Its
capabilities include: - application product catalog and product
composition; - plugin catalog and feature definitions; - subscription
plans, add-ons, billing periods and entitlements; - list prices,
discounted prices, discounts and quotations; - tenant registration,
provisioning and lifecycle; - Channel Partner Management; - referral
attribution and incentive ledgers; - commission calculation and
subscription renewal redemption; - licensing and marketplace
administration; - storage quota definitions and usage administration.

### A.9.1 Tenant registration and referral invitations

A tenant may register through a public URL or through an authorized
Channel Partner/Control Panel user.

Two invitation forms are supported: - application-specific invitation:
Application ID plus referring tenant's ReferralCode; opens that
application's registration form; - platform-wide invitation:
ReferralCode only; presents the available application catalog and
requires the invitee to select an application before registration can
proceed.

Registration captures database mode/provider, subscription plan, add-ons
and subscription period. The platform calculates the quotation/invoice
and payment. After successful payment, provisioning creates the tenant,
database, migrations, seed data and initial tenant administrator.
Provisioning must be retry-safe and idempotent.

### A.9.2 Channel Partner structure

Partners are one level below the Company. A Company or Partner may have
any number of downstream tenant levels. The referral relationship is
represented by a unique `ReferralCode` for each tenant and a
`ReferredBy` field on the new tenant containing the referring tenant's
ReferralCode.

EAOS is an enterprise application platform with a partner distribution
channel, not a referral-marketing platform.

### A.9.3 Commission and referral incentives

The commissionable base is the subscription value excluding GST and
before discounts. Incentive redemption does not reduce the
commissionable base.

For partner-attributed sales: - partner commission pool: 30% of the
commissionable base; - first-level referrer incentive: 10% of the same
base, if eligible; - second-level referrer incentive: 5% of the same
base, if eligible; - both referral incentives are deducted from the 30%
partner pool; - when both levels qualify, the partner retains 15%; -
when a referral level is absent, its incentive is not paid and remains
unallocated within the partner pool.

For direct Company sales, no partner commission pool applies. Eligible
referral incentives are calculated according to the applicable referral
depth and funded from Company revenue.

Incentives are credited to tenant incentive ledgers and redeemed as
discounts against future subscription renewals. There are no cash
payouts. Refunds, cancellations and commission reversals are outside the
specified model.

Example for a ₹10,000 subscription value excluding GST and before
discounts: - partner pool: ₹3,000; - first-level referrer: ₹1,000; -
second-level referrer: ₹500; - partner retained: ₹1,500; - Company
revenue: ₹7,000.

A ₹2,000 incentive redeemed against a ₹10,000 renewal produces a ₹8,000
net subscription value before GST, while the commission base remains
₹10,000.

## A.10 Media storage and subscription quotas

Backblaze is the selected storage-provider direction. The EAOS API
mediates media operations; credentials are held in protected server
configuration/secret storage and are never exposed to clients.

Logical media organization is tenant-first and then plugin/CMS-specific:

``` text
Tenant
  ├── Commerce
  ├── CMS
  ├── Academy
  └── Other enabled plugins
```

The exact bucket/key naming scheme is an implementation detail. API
authorization must validate tenant and plugin ownership for every
upload, download, delete and metadata operation.

Subscription plans and add-ons define media quotas. The platform tracks
allocated, used and available storage at tenant level, with attribution
by plugin/CMS where appropriate. Uploads are checked against quota
before acceptance. Usage is reconciled periodically against actual
object storage to detect orphaned objects and accounting drift. Control
Panel and tenant administration provide the appropriate quota and usage
views.

## A.11 Reporting, query and AI authorization

The semantic reporting architecture remains in force and must enforce
the same authorization model as ordinary business operations.

For every entity involved in a query, report, dashboard or AI-generated
report, the engine checks the required Read or Global Access Read
permission and applies product-defined record visibility. Missing
required permission for any participating entity denies execution.

AI generates a typed/structured report specification. EAOS validates it
and compiles a safe query. Arbitrary AI-generated SQL is not executed.
Desktop/mobile reports use the local SQLite dataset when supported; web
reports use the server database. Reports must clearly indicate when
local data may be stale or incomplete because synchronization has not
completed.

## A.12 Architecture decisions confirmed by this baseline

  -------------------------------------------------------------------------
  ID                      Decision                  Status
  ----------------------- ------------------------- -----------------------
  AD-IDENTITY-01          Control Panel identity    Approved
                          stored in ControlPanelDB  
                          and limited to Control
                          Panel operations

  AD-IDENTITY-02          Tenant identity stored in Approved
                          the relevant application  
                          product tenant database

  AD-DATA-01              Each application product  Approved
                          has a separate database
                          boundary

  AD-DATA-02              Shared, Dedicated and     Approved
                          Client Custom Server
                          provisioning modes

  AD-OFFLINE-01           Web and Control Panel are Approved
                          server-only

  AD-OFFLINE-02           Desktop/mobile use        Approved
                          tenant/product-specific
                          SQLite as primary
                          database after
                          provisioning

  AD-OFFLINE-03           Full supported schema     Approved
                          with all-tenant dataset
                          for the product/tenant

  AD-OFFLINE-04           Separate local database   Approved
                          per tenant/product on a
                          device

  AD-OFFLINE-05           One active user session   Approved
                          at a time; logout retains
                          database and business
                          data

  AD-AUTH-01              Offline authentication    Approved
                          uses local-password
                          verification

  AD-SYNC-01              Device/tenant             Approved
                          synchronization identity,
                          independent of logged-in  
                          user

  AD-SYNC-02              Transactional outbox,     Approved target pattern
                          incremental pull,
                          idempotency and
                          optimistic concurrency

  AD-SYNC-03              Synchronization after     Approved
                          saves, startup, manual
                          request and configured
                          intervals

  AD-SYNC-04              Closed-application        Approved
                          background
                          synchronization is not
                          required for v1

  AD-SUB-01               Encrypted local           Approved
                          subscription entitlement  
                          dates and 15-day warning  

  AD-SUB-02               Expired offline           Approved
                          subscription permits
                          read-only access

  AD-PARTNER-01           30% partner commission    Approved
                          pool with 10% and 5%
                          referral incentives
                          deducted from it

  AD-MEDIA-01             Backblaze via API,        Approved
                          tenant/plugin
                          organization and
                          subscription quotas

AD-OWNERSHIP-01         Universal                 Deferred
                          ownership/assignment
                          rules deferred to product
                          model design
  -------------------------------------------------------------------------

These identifiers are architecture-document references. They must be
reconciled with the workspace's existing ADR numbering during the
architecture rebaseline; they are not permission to create conflicting
or duplicate ADR files.

## A.13 Deferred specifications and implementation gates

The following are not blockers to locking the product-level
architecture, but must be specified before the affected implementation
begins:

1. Exact tenant/product local database naming, path, encryption and
    backup/restore contract.
2. Local password verifier algorithm, credential rotation and device
    compromise response.
3. Device/tenant sync credential issuance, rotation, revocation and
    actor authorization.
4. Sync API contracts, cursor/checkpoint semantics, idempotency
    retention and dead-letter handling.
5. Server row-version mechanism and exact conflict response contract.
6. All-tenant dataset table/field exclusions for secrets, server-only
    records and non-replicable data.
7. Offline authorization freshness and revocation behavior for devices
    disconnected for extended periods.
8. Subscription clock-tampering protection and handling of pending
    outbox operations at expiry.
9. Exact safe SQLite migration/backup implementation and recovery UX.
10. Partner attribution edge cases, referral eligibility timing and
    direct Company referral allocation where only one referral level
    exists.
11. Storage quota accounting details, multipart upload handling and
    deletion reconciliation.
12. Shared database tenant-isolation enforcement and custom-server
    connection validation.
13. Physical workspace tree and project boundaries, to be approved by
    the architecture rebaseline task.

No implementation framework, ORM, migration library, synchronization
executable, background service, API route or physical directory should
be invented by this addendum. Those choices require their own
specifications and approval under EAOS engineering governance.

------------------------------------------------------------------------

------------------------------------------------------------------------

# 1. Executive Product Summary

**EAOS (Enterprise Application Operating System)** is a unified,
extensible, metadata-driven and plugin-based enterprise application
development and execution platform.

EAOS enables DruChi, third-party developers, implementation partners,
businesses and AI agents to create, compose, customize, distribute,
subscribe to and operate enterprise applications on a shared platform.

EAOS combines:

- A first-class plugin development and execution platform.
- Product composition from reusable plugins.
- A shared application runtime.
- Versioned metadata and semantic models.
- Reusable business capabilities and domain services.
- Visual application and website development through EAOS Studio.
- AI-assisted application, plugin and report generation.
- A developer SDK and command-line interface.
- A first-party and third-party marketplace.
- Product catalog, subscription, add-on and licensing management.
- Multi-tenant SaaS and tenant-specific plugin entitlements.
- Web, desktop, mobile and offline-first execution.

### Core proposition

**Build a plugin once, compose it into multiple products, distribute it
through the marketplace, and run it for tenants through a shared EAOS
platform.**

EAOS is not one ERP product and is not merely a website builder,
low-code tool, AI assistant or collection of independent applications.
It is the platform on which many products and industry-specific
solutions can be developed and operated.

------------------------------------------------------------------------

# 2. Foundational Architectural Principles

The following principles guide all EAOS subsystems.

1. **Plugin-first development:** Plugins are the primary reusable units
    of business and platform functionality.
2. **Product composition:** A product is a versioned composition of
    compatible plugins, metadata, configuration, UI and branding.
3. **Runtime extensibility:** Permitted plugins can be enabled,
    disabled, installed and upgraded through controlled runtime
    lifecycle operations.
4. **Dependency-aware composition:** Plugin dependencies are declared,
    versioned, validated and resolved before installation, subscription
    or activation.
5. **Metadata-driven execution:** Application structures, UI, forms,
    workflows, reports, rules and semantic definitions use validated,
    versioned metadata wherever practical.
6. **Shared platform foundation:** Products reuse EAOS Core, Runtime,
    security, metadata and infrastructure capabilities.
7. **AI with controlled execution:** AI produces structured,
    inspectable specifications. It does not bypass authorization,
    validation, migrations or deployment controls.
8. **Tenant isolation:** Tenant identity, database routing,
    subscriptions, entitlements and permissions are enforced by the
    platform.
9. **Developer extensibility:** First-party and third-party developers
    use documented SDK contracts and CLI workflows.
10. **Backward compatibility:** Published products, plugins, metadata
    and contracts must have explicit compatibility and upgrade rules.
11. **One UI foundation:** shadcn/ui is the shared component foundation
    for Studio, Control Panel and application administration.
12. **Modular monolith first:** Logical boundaries are established
    without prematurely creating independent microservices. Physical
    service extraction requires an explicit architectural decision.

------------------------------------------------------------------------

# 3. EAOS Product Ecosystem

EAOS consists of logical platform pillars. These are product and
engineering boundaries, not a requirement that each pillar be deployed
as a separate service.

  ---------------------------------------------------------------------
  Pillar                             Responsibility
  ---------------------------------- ----------------------------------
  EAOS Core                          Shared platform services,
                                     identity, tenancy, authorization,
                                     subscription and configuration

  EAOS Runtime                       Load and execute products,
                                     metadata, plugins and business
                                     operations

  EAOS Plugin Platform               Plugin contracts, lifecycle,
                                     dependencies, permissions and
                                     execution

  EAOS Studio                        Visual development and
                                     administration experiences for
                                     building applications

  EAOS AI                            AI providers, agents,
                                     orchestration, generation and
                                     runtime assistance

  EAOS SDK                           Contracts, libraries, extension
                                     points and developer utilities

  EAOS CLI                           Create, validate, test, build,
                                     package and publish plugins and
                                     products

  EAOS Marketplace                   Discover and distribute plugins,
                                     products and other assets

  EAOS Control Panel                 Manage catalog, products, plans,
                                     subscriptions, tenants and
                                     platform operations

EAOS Infrastructure                Database, storage, cache,
                                     messaging, jobs, monitoring and
                                     deployment capabilities
  ---------------------------------------------------------------------

## 3.1 Products built on EAOS

EAOS must support the creation of any number of products, including:

- DruChi Commerce.
- DruChi Academy / Academic Manager.
- DruChi Healthcare.
- DruChi Hospitality.
- DruChi Visitor Management.
- DruChi Trading.
- EAOS CRM.
- EAOS HRMS.
- EAOS Manufacturing.
- EAOS E-Commerce.
- EAOS Business Suite.
- Customer-specific and third-party applications.

A product is not a separate implementation of all its business
functionality. It is a managed composition of plugins and product-level
configuration.

------------------------------------------------------------------------

# 4. Overall Architecture

``` text
BUSINESS REQUIREMENTS / INDUSTRY KNOWLEDGE
                    |
                    v
          EAOS STUDIO + EAOS AI
                    |
        Application / Plugin Modeling
                    |
                    v
          VERSIONED METADATA PLATFORM
                    |
                    v
       PRODUCT COMPOSITION + PLUGIN GRAPH
                    |
                    v
                EAOS RUNTIME
                    |
          +---------+----------+
          |                    |
          v                    v
    PLUGIN EXECUTION      METADATA EXECUTION
          |                    |
          +---------+----------+
                    |
                    v
        BUSINESS OPERATIONS / REPORTING
                    |
                    v
       TENANTS / USERS / DEVICES / CHANNELS

CROSS-CUTTING PLATFORM SERVICES:
Identity | Tenancy | Authorization | Entitlements | Audit
Configuration | Data Access | Storage | Events | Messaging
AI | Semantic Reporting | Monitoring | Synchronization
Marketplace | Subscription | Licensing
```

## 4.1 Architectural layers

1. Business requirements and industry knowledge.
2. AI-assisted application and plugin modeling.
3. Metadata and semantic platform.
4. Product composition and dependency resolution.
5. EAOS Runtime and plugin execution.
6. Reusable business plugins and domain capabilities.
7. Published products and tenant-specific configurations.
8. Web, desktop, mobile and offline users.

Cross-cutting services apply across all layers.

------------------------------------------------------------------------

# 5. Plugin-First Architecture

## 5.1 What is a plugin?

A plugin is a small, independently identifiable, versioned and
installable unit that adds a specific platform or business capability to
EAOS.

A plugin may contain:

- Domain models and business rules.
- Application services and interfaces.
- API endpoints and contracts.
- Metadata definitions.
- UI extensions and components.
- Forms, navigation and dashboard contributions.
- Workflow and rule definitions.
- Events and event handlers.
- Reporting semantic models, metrics and dimensions.
- Permissions and security scopes.
- Database migrations.
- Integration adapters.
- Automated tests.
- Installation, activation, deactivation and upgrade logic.

A plugin must use documented EAOS contracts. It must not directly modify
EAOS Core or depend on undocumented implementation details.

## 5.2 Plugin categories

  Category        Examples
  --------------- ------------------------------------------------------
  Foundation      Identity Plugin Kit, organization capabilities
  Business        Accounts, Catalog, Commerce, Inventory, Payroll, CRM
  Industry        Academy, Healthcare, Hospitality, Visitor Management
  Integration     Payment gateways, Tally, Shopify, external APIs
  Communication   WhatsApp, SMS, email, chat
  Reporting       Specialized reports, analytics and visualizations
  UI              Components, themes, page extensions
  AI              Providers, agents and specialized AI tools
  Productivity    Calendar, tasks and collaboration

## 5.3 Example plugin ecosystem

``` text
EAOS PLUGIN ECOSYSTEM
|
+-- Foundation
|   +-- Identity Plugin Kit
|   +-- Organization Plugin
|
+-- Business
|   +-- Accounts Plugin
|   +-- Catalog Plugin
|   +-- Commerce Plugin
|   +-- E-Commerce Plugin
|   +-- Inventory Plugin
|   +-- Purchase Plugin
|   +-- Route Sales Plugin
|
+-- Industry
|   +-- Academy Plugin
|   +-- Healthcare Plugin
|   +-- Hospitality Plugin
|   +-- Visitor Management Plugin
|
+-- Integrations
    +-- Payments Plugin
    +-- WhatsApp Plugin
    +-- External Connector Plugins
```

This is a conceptual catalog, not an approved physical folder structure.

## 5.4 Plugin manifest

Every plugin must publish a machine-readable manifest. The final schema
will be defined in the Plugin Architecture specification.

The manifest must describe at least:

- Stable plugin ID and display name.
- Publisher / vendor identity.
- Version and release channel.
- Plugin category.
- EAOS platform compatibility.
- Runtime and SDK compatibility.
- Required and optional dependencies, including version ranges.
- Declared capabilities and extension points.
- Permissions and scopes.
- Metadata and semantic model contributions.
- API and event contracts.
- UI contributions.
- Database migration package and migration compatibility.
- Configuration schema.
- License and commercial metadata.
- Package integrity and signature information.

Plugin identifiers must be stable and globally unambiguous. Display
names are not identifiers.

## 5.5 Plugin lifecycle

``` text
Create
  |
Develop
  |
Validate Manifest and Contracts
  |
Run Tests and Security Checks
  |
Resolve Dependencies
  |
Build and Package
  |
Sign / Verify Package
  |
Publish to Marketplace or Private Registry
  |
Discover and Select
  |
Check Compatibility and Entitlements
  |
Install / Register
  |
Apply Approved Migrations
  |
Configure Permissions and Settings
  |
Initialize
  |
Activate
  |
Execute
  |
Upgrade / Disable / Uninstall
```

The runtime must distinguish plugin package availability, tenant
installation, subscription entitlement and runtime activation. These are
separate states.

## 5.6 Runtime enable / disable behavior

- A tenant administrator can enable or disable plugins only when
    authorized.
- The plugin must be entitled by the tenant's subscription or
    explicitly granted through an approved license.
- Required dependencies must be active and compatible before
    activation.
- A plugin cannot be disabled if another active plugin requires it,
    unless dependent plugins are also disabled or a valid replacement is
    selected.
- Deactivation must not delete tenant business data.
- Uninstalling a plugin is a separate, guarded lifecycle operation and
    must include data-retention and migration policies.
- Activation and deactivation must be audited.
- Runtime state changes must be coordinated so that in-flight
    operations are not corrupted.

## 5.7 Plugin dependency resolution

Dependencies form a directed, version-constrained graph.

Example:

``` text
E-Commerce Plugin
       |
       +---- requires Commerce Plugin
                    |
                    +---- requires Catalog Plugin
```

The resolver must:

- Resolve transitive dependencies.
- Validate version ranges and platform compatibility.
- Detect circular dependencies.
- Detect incompatible versions and conflicting capabilities.
- Distinguish required from optional dependencies.
- Determine which dependencies are already installed and entitled.
- Calculate additional subscription requirements.
- Produce an explainable resolution plan before changes are applied.
- Revalidate dependencies during upgrades and activation.

A plugin dependency must not silently trigger a paid subscription. If a
required dependency is not included in the tenant's plan, EAOS must
disclose the required add-on and its price and obtain the required
subscription approval.

## 5.8 Third-party plugin security

Third-party plugins are untrusted extensions until verified and
approved.

EAOS must provide:

- Publisher identity and verification.
- Package integrity checks and signing.
- Permission declarations and least-privilege scopes.
- Compatibility validation.
- Review and marketplace approval policies.
- Controlled access to tenant data and platform services.
- Auditing and revocation.
- Version and vulnerability management.
- Resource and execution limits appropriate to the extension model.

The precise isolation mechanism (in-process contracts, separate process,
worker or another sandbox model) is a pending technical decision. A
plugin must never receive unrestricted access merely because it is
installed.

------------------------------------------------------------------------

# 6. Product Composition Architecture

## 6.1 Product definition

A product is a versioned composition of:

- Product identity, name, branding and configuration.
- Required plugins and compatible version constraints.
- Optional plugins and add-on eligibility.
- Product-level metadata and navigation.
- UI themes and component configuration.
- Default roles, permissions and feature entitlements.
- Product compatibility requirements.
- Product release and upgrade policy.

Product definitions reference plugin identities and versions. They do
not copy plugin business logic.

## 6.2 Product examples

### DruChi Commerce

  ---------------------------------------------------------------------
  Plugin                             Composition
  ---------------------------------- ----------------------------------
  Identity Plugin Kit                Foundation capability

  Accounts Plugin                    Accounting and financial
                                     capabilities

  Catalog Plugin                     Product and catalog capabilities

  Commerce Plugin                    Core commerce operations; depends
                                     on Catalog

  E-Commerce Plugin                  Optional online store; depends on
                                     Catalog and Commerce

Route Sales Plugin                 Optional route and field-sales
                                     capability
  ---------------------------------------------------------------------

### DruChi Academy

  Plugin            Composition
  ----------------- ---------------------------------------
  Accounts Plugin   Shared accounting capability
  Academy Plugin    Academic and institution capabilities

### DruChi Healthcare

  Plugin                Composition
  --------------------- --------------------------------
  Identity Plugin Kit   Foundation capability
  Accounts Plugin       Shared accounting capability
  Healthcare Plugin     Healthcare domain capabilities

### DruChi Hospitality

  Plugin                Composition
  --------------------- ---------------------------------------------
  Identity Plugin Kit   Foundation capability
  Accounts Plugin       Shared accounting capability
  Hospitality Plugin    Hotel, restaurant or hospitality operations

These examples express the intended composition direction. Exact
mandatory plugins and dependencies must be defined in each product
specification.

## 6.3 Product publishing and versioning

A product release must identify:

- Product version.
- Exact plugin versions or accepted version ranges.
- Required and optional plugin declarations.
- Metadata and configuration versions.
- Compatibility requirements.
- Migration requirements.
- Release notes and upgrade path.

A published product version must be reproducible. An update must not
silently replace plugin versions or alter a tenant's active composition.

------------------------------------------------------------------------

# 7. EAOS Control Panel --- Product Catalog and Subscription Management

The Control Panel is the platform administration experience for managing
products, plugins, plans, pricing, discounts, tenants and subscriptions.

## 7.1 Catalog capabilities

The EAOS Catalog section must support:

1. Application Product Catalog --- create and manage products.
2. Plugin Catalog --- register, review, approve and publish plugins.
3. Product Composition --- select required and optional plugins.
4. Feature Catalog --- define features and entitlements.
5. Subscription Plans --- define base plans and plan tiers.
6. Add-on Catalog --- make optional plugins and capabilities
    purchasable.
7. Pricing Periods --- monthly, yearly and configurable n-yearly terms.
8. Actual / List Price --- standard published price.
9. Discounted Price --- offer price calculated from discount rules.
10. Discount Management --- amount, percentage, validity and
    eligibility.
11. Billing and Renewals --- invoicing, renewal, proration policy and
    auto-renewal where supported.
12. Vendor and Revenue Management --- marketplace publisher and
    commercial settlement capabilities.

## 7.2 Subscription model

A subscription may contain:

- A base product plan.
- Plugins included in the base plan.
- Optional paid plugin add-ons.
- Required dependencies of selected add-ons.
- Feature and usage entitlements.
- Pricing period and billing schedule.
- Applicable discounts and taxes.
- Subscription start, renewal and expiry details.

Illustrative example:

``` text
DruChi Commerce Subscription
|
+-- Base Plan
|   +-- Identity Plugin Kit
|   +-- Accounts Plugin
|   +-- Catalog Plugin
|   +-- Commerce Plugin
|
+-- Optional Add-ons
    +-- E-Commerce Plugin
    |      +-- Requires Commerce Plugin
    |      +-- Requires Catalog Plugin
    |
    +-- Route Sales Plugin
```

## 7.3 Pricing model

The pricing model must support:

- Monthly pricing.
- Yearly pricing.
- Configurable n-yearly pricing.
- One-time charges where a product or plugin requires them.
- Standard/list price.
- Discounted/offer price.
- Percentage discounts.
- Fixed-amount discounts.
- Time-limited promotional pricing.
- Eligibility rules and applicable customer/plan conditions.
- Add-on and bundle pricing.
- Currency and tax treatment.
- Effective dates and price history.

The pricing engine must calculate and display the final payable amount
before the user confirms a subscription change.

## 7.4 Dependency-aware subscription flow

``` text
Tenant selects product plan
          |
          v
Tenant selects optional plugins
          |
          v
Resolve all required dependencies
          |
          v
Check plugins already included / entitled
          |
          v
Identify missing required add-ons
          |
          v
Calculate prices, discounts, taxes and billing period
          |
          v
Show complete subscription quotation
          |
          v
Tenant approves and confirms
          |
          v
Create / update subscription and entitlements
          |
          v
Install or activate permitted plugins
```

The dependency resolver and subscription engine must share the same
authoritative dependency and entitlement rules.

## 7.5 Entitlement enforcement

Entitlements may cover:

- Products and plugins.
- Features and modules.
- Users and devices.
- Branches and organizations.
- Storage and API usage.
- AI credits and model usage.
- Reports and scheduled executions.
- Integrations.
- Other metered limits.

Entitlements must be enforced by trusted server-side services. Hiding a
menu or button in the frontend is not sufficient authorization.

------------------------------------------------------------------------

# 8. EAOS SDK and CLI --- Developer Ecosystem

## 8.1 SDK capabilities

The SDK must provide stable, versioned contracts for:

- Plugin manifests and lifecycle.
- Product definitions and composition.
- Business service and domain extension interfaces.
- Metadata schemas and validators.
- UI component and page extension contracts.
- API and event contracts.
- Authentication and authorization helpers.
- Data access and transaction boundaries.
- Workflow, report and semantic model extensions.
- Configuration and localization.
- Testing utilities.
- Package creation and signing.
- Developer documentation and examples.

## 8.2 CLI capabilities

The EAOS CLI must support workflows such as:

``` bash
# Create a plugin project
eaos plugin create RouteSales

# Validate the plugin manifest and contracts
eaos plugin validate

# Resolve plugin dependencies
eaos deps resolve

# Run plugin tests
eaos plugin test

# Build and package a plugin
eaos plugin build
eaos plugin package

# Publish a plugin
eaos plugin publish

# Create a product definition
eaos product create DruChiHospitality

# Validate, package and publish a product
eaos product validate
eaos product package
eaos product publish
```

These commands are illustrative command contracts. Exact command names,
arguments, output formats, authentication and registry behavior must be
specified before implementation.

## 8.3 Developer workflow

``` text
Developer
   |
EAOS CLI / SDK
   |
Create Plugin or Product
   |
Implement Contracts and Metadata
   |
Validate / Test / Security Check
   |
Build and Package
   |
Publish to Private Registry or Marketplace
   |
Product Composer Selects Plugin
   |
Tenant Subscribes
   |
Runtime Resolves and Executes
```

------------------------------------------------------------------------

# 9. EAOS Marketplace

The Marketplace distributes first-party and third-party platform assets.

## 9.1 Distributable assets

- Plugins.
- Complete products and product templates.
- UI components and extensions.
- Page and industry templates.
- Themes.
- Workflow templates.
- Report templates.
- Semantic model packages.
- Integrations and connectors.
- AI agents and tools.
- Developer extensions.

## 9.2 Marketplace capabilities

- Publisher / vendor accounts.
- Plugin and product discovery.
- Search, categories and compatibility filters.
- Version and release-channel management.
- Reviews and ratings.
- Documentation and support links.
- Package integrity and signature verification.
- Approval and moderation workflows.
- Update notifications.
- License and entitlement verification.
- Commercial pricing and subscription.
- Revenue sharing and settlement.
- Deprecation and security advisories.

Marketplace availability does not automatically grant a tenant a license
or activate a plugin.

------------------------------------------------------------------------

# 10. EAOS Metadata Platform

Metadata is the common description layer used by Studio, Runtime,
plugins, products, AI and reporting.

## 10.1 Metadata categories

  ---------------------------------------------------------------------
  Category                           Defines
  ---------------------------------- ----------------------------------
  Product                            Product identity, composition and
                                     configuration

  Plugin                             Plugin identity, version,
                                     dependencies and contributions

  Module                             Functional grouping within a
                                     plugin or product

  Entity                             Business data entities

  Field                              Data types, validation and
                                     attributes

  Relationship                       Entity relationships

  UI                                 Pages, layouts and components

  Form                               Form structures and controls

  Navigation                         Menus and navigation

  Theme                              Branding and visual styles

  Workflow                           Workflow definitions

  Rule                               Business rules

  Report                             Report specifications and layouts

  Dashboard                          Widgets and data sources

  Semantic Model                     Reporting entities, measures,
                                     dimensions and relationships

  Security                           Roles, permissions and policies

  Integration                        External integrations

Localization                       Languages and regional settings
  ---------------------------------------------------------------------

## 10.2 Metadata lifecycle

Every metadata definition should support:

- Stable identifiers.
- Schema validation.
- Versioning.
- Ownership and source plugin.
- Dependency tracking.
- Compatibility rules.
- Draft and published states.
- Approval and publishing.
- Import and export.
- Migration support.
- Runtime caching and invalidation.
- Audit history.

Runtime execution consumes published, validated and compatible metadata.
It must not execute arbitrary AI-generated instructions or unvalidated
definitions.

------------------------------------------------------------------------

# 11. EAOS Runtime Architecture

The runtime loads, resolves and executes published products and their
plugin compositions.

## 11.1 Runtime subsystems

1. Product Loader.
2. Plugin Registry and Resolver.
3. Plugin Lifecycle Manager.
4. Metadata Resolver.
5. UI Rendering Engine.
6. Form Execution Engine.
7. Data Access Engine.
8. Business Logic Execution Engine.
9. Validation Engine.
10. Workflow Engine.
11. Rules Engine.
12. Authorization Engine.
13. Event Processing Engine.
14. API Execution Engine.
15. Reporting Execution Engine.
16. AI Runtime Assistant.
17. Notification Engine.
18. Background Job Engine.
19. Synchronization Engine.
20. Audit and Observability.

## 11.2 Tenant runtime flow

``` text
Incoming Request
      |
Identify Tenant and User
      |
Load Tenant and Product Configuration
      |
Check Product Subscription and Entitlements
      |
Resolve Tenant Plugin Composition
      |
Validate Plugin Dependencies and Compatibility
      |
Load Published Metadata
      |
Authorize Requested Operation
      |
Resolve Tenant Data Source
      |
Execute Plugin / Metadata Operation
      |
Record Audit and Operational Events
      |
Return Result
```

## 11.3 Plugin execution model

The initial architecture is a modular monolith with explicit module and
plugin contracts. The exact execution isolation model for trusted
first-party plugins and untrusted third-party plugins remains a security
architecture decision.

A plugin must not bypass:

- Tenant resolution.
- Authorization.
- Subscription entitlement checks.
- Data access policies.
- Audit requirements.
- Runtime compatibility checks.
- Controlled migrations.

------------------------------------------------------------------------

# 12. EAOS Studio and Shared UI Architecture

EAOS Studio is the design-time environment for creating and maintaining
products, plugins, metadata, websites and business applications.

## 12.1 Studio modules

- Application Studio.
- Plugin Studio.
- Web Studio.
- UI Studio.
- Theme Studio.
- Form Studio.
- Data Studio.
- Workflow Studio.
- Business Rules Studio.
- Report Studio.
- Dashboard Studio.
- Query Studio.
- API Studio.
- Navigation Studio.
- Localization Studio.
- Integration Studio.
- AI Studio.
- Deployment Studio.

## 12.2 Web Studio

The Web Studio foundation is shadcn/ui, with an independently controlled
visual editor.

Capabilities:

- Drag and drop canvas editing.
- Component tree and layer management.
- Section and nested component management.
- Responsive breakpoints and previews.
- Component properties and inline content editing.
- Dynamic data binding.
- Animation and visibility configuration.
- Reusable sections.
- Copy and paste.
- Undo and redo.
- Version history.

## 12.3 Shared UI foundation

**shadcn/ui is the selected primary UI component foundation for EAOS
Studio and administrative interfaces.** It should be used consistently
for Control Panel, plugin administration and product runtime
administration.

Do not introduce PrimeReact as a competing standard component system.

Recommended supporting libraries:

  Area                               Direction
  ---------------------------------- ------------------------------------------
  UI primitives and components       shadcn/ui
  Styling                            Tailwind CSS
  Advanced data tables               TanStack Table composed with shadcn/ui
  Large-list virtualization          TanStack Virtual where required
  Form state                         React Hook Form
  Schema validation                  Zod
  Server data fetching and caching   TanStack Query
  Charts                             Chart.js or an approved charting adapter

The underlying shadcn/ui primitive choice and detailed component
conventions must be recorded in a UI architecture decision before
implementation.

## 12.4 Component system

The component catalog is hierarchical and composable:

``` text
Design System
  +-- Design Tokens
  |    +-- Colors
  |    +-- Typography
  |    +-- Spacing
  |    +-- Radius
  |    +-- Shadows
  +-- Foundations
  +-- Primitive Elements
  +-- UI Components
  +-- Compositions
  +-- Sections
  +-- Page Templates
```

The component system should support industry-specific variants such as
`hero.school`, `hero.college`, `hero.university`, `hero.corporate`,
`hero.sme` and `hero.restaurant`.

New variants must not break existing templates. Studio should expose
only components and variants appropriate to the selected product,
industry and plugin composition.

## 12.5 Theme Studio

Theme capabilities include branding colors, typography, component
styles, radius, spacing, shadows, light/dark themes, responsive
settings, CSS variables, presets and AI-assisted theme generation.

## 12.6 AI Website Builder

AI should understand a business requirement, identify the industry,
select a theme and templates, generate editable page metadata and
content, configure responsive layouts, suggest imagery, generate SEO
metadata and support natural-language refinements.

AI-generated websites must remain editable using the same component
definitions and metadata as manually created pages.

## 12.7 SEO capabilities

Page metadata should support SEO title and description, canonical URL,
OpenGraph, Twitter Cards, GEO metadata, Schema.org JSON-LD, sitemap,
robots directives, breadcrumbs, image alt text and social previews.

------------------------------------------------------------------------

# 13. EAOS Core --- Shared Platform Services

EAOS Core provides capabilities reused by all products and plugins.

  ---------------------------------------------------------------------
  Service                            Responsibilities
  ---------------------------------- ----------------------------------
  Identity Management                Users, authentication and identity
                                     lifecycle

  Organization Management            Organizations, branches and
                                     departments

  Tenant Management                  Tenant lifecycle, isolation and
                                     provisioning

  Authorization                      RBAC, permissions and policies

  Subscription Management            Plans, renewals, billing and
                                     entitlements

  Configuration Management           Global, product, plugin and tenant
                                     configuration

  Metadata Management                Metadata storage, validation and
                                     publishing

  Plugin Management                  Registry, installation, lifecycle
                                     and dependencies

  Product Management                 Product definitions, versions and
                                     composition

  File Management                    File storage and attachments

  Document Management                Document lifecycle and versioning

  Notification Management            Email, SMS, WhatsApp and push

  Scheduler and Background Jobs      Scheduled and asynchronous work

  Integration Management             External connectors

  Event Management                   Platform event distribution

  Localization                       Languages, currencies and regional
                                     formats

  Logging and Monitoring             Diagnostics and operational health

  Cache Management                   Application and metadata caching

  Search Management                  Search and indexing

  License Management                 Feature and usage entitlements

  Marketplace Management             Catalog and distribution

  AI Platform Services               Provider management, orchestration
                                     and usage

Reporting Services                 Semantic registry and report
                                     execution contracts
  ---------------------------------------------------------------------

Infrastructure abstractions should cover database providers, object
storage, cache, messaging, background jobs, document generation,
email/SMS, payment gateways, geolocation, device capabilities and
offline synchronization.

------------------------------------------------------------------------

# 14. AI Platform Architecture

AI is a first-class platform capability. It assists developers and
business users while all execution remains governed by EAOS security and
approval policies.

## 14.1 AI platform components

  ---------------------------------------------------------------------
  Component                          Responsibility
  ---------------------------------- ----------------------------------
  AI Provider Manager                Manage supported model providers

  Model Registry                     Maintain model and deployment
                                     configurations

  Prompt Manager                     Version and manage prompts

  AI Gateway                         Standardized provider access

  Agent Orchestrator                 Coordinate specialized agents

  Context Manager                    Provide authorized product, plugin
                                     and tenant context

  Knowledge Base                     Store documentation and business
                                     knowledge

  Tool Registry                      Register permitted platform tools

  AI Usage Manager                   Track token usage, quotas and
                                     credits

  AI Security Layer                  Enforce data access and approvals

  Evaluation Engine                  Evaluate generated outputs

Audit Service                      Record AI requests and governed
                                     actions
  ---------------------------------------------------------------------

Support multiple AI providers through a common provider abstraction.

## 14.2 AI agent capabilities

Potential specialized agents include:

- AI Architect.
- Requirement Agent.
- Industry Analyzer.
- Database Agent.
- UI Agent.
- Website Agent.
- Workflow Agent.
- Business Rules Agent.
- Report Agent.
- Code Agent.
- Testing Agent.
- Documentation Agent.
- Deployment Agent.
- Business Analyst Agent.

Agents are logical capabilities. They do not need to be separate
services or separately deployed processes.

## 14.3 AI-assisted development lifecycle

``` text
User Requirement
      |
AI Requirement Analysis
      |
Application / Plugin Specification
      |
Architecture and Metadata Generation
      |
Validation and Automated Testing
      |
Visual Review in Studio
      |
Developer / Administrator Approval
      |
Controlled Publishing
      |
Runtime Execution
```

AI must generate structured, inspectable and version-controlled
artifacts. It must not bypass authorization, database migration, plugin
signing, testing or deployment controls.

------------------------------------------------------------------------

# 15. AI-Assisted Runtime Reporting Architecture

## 15.1 Objective

EAOS must allow business users to request reports using natural language
at runtime.

Examples:

- "Show me today's top sales."
- "Show me today's outstanding payments and receivables, cash and bank
    balances."
- "Show me the top-scoring students in this monthly test."
- "Show me sales branch-wise for this month."
- "Compare this month's sales with last month."
- "Show me products with low stock and high sales."
- "Show me customer-wise outstanding balances."

The AI reporting capability must work across any product and its enabled
plugins, provided those plugins publish compatible reporting definitions
and the user is authorized to access the requested data.

## 15.2 Architectural principle: semantic layer

**The semantic layer is a first-class EAOS platform capability.**

The AI system must not need to understand every plugin's private
database schema or generate arbitrary SQL against tenant databases.

Each reporting-capable plugin publishes a semantic model describing its
authorized reporting surface:

- Semantic entities.
- Fields and data types.
- Measures and calculation definitions.
- Dimensions and hierarchies.
- Relationships and join paths.
- Supported filters.
- Time and calendar semantics.
- Aggregation rules.
- Data sensitivity classifications.
- Required permissions.
- Tenant and organization scope.
- Supported drill-down paths.
- Compatibility and semantic model version.

The semantic layer provides a consistent business vocabulary across
plugins.

## 15.3 Semantic model examples

### Sales Plugin

  Definition          Example
  ------------------- ------------------------------------------------------
  Semantic entities   Sales Invoice, Sales Line
  Measures            Gross Sales, Net Sales, Tax, Discount, Invoice Count
  Dimensions          Date, Customer, Product, Branch, Salesperson
  Filters             Date range, status, branch, customer
  Relationships       Invoice to Customer; Invoice to Sales Lines
  Permissions         Sales Summary, Sales Detail, Sales Margin

### Accounts Plugin

  Definition          Example
  ------------------- ----------------------------------------------------
  Semantic entities   Ledger, Voucher, Account
  Measures            Receivables, Payables, Cash Balance, Bank Balance
  Dimensions          Date, Account, Account Group, Branch, Voucher Type
  Filters             Due date, account group, branch, voucher status
  Relationships       Ledger to Voucher to Account
  Permissions         Accounts Summary, Ledger Detail, Financial Reports

### Academy / Examination Plugin

  ---------------------------------------------------------------------
  Definition                         Example
  ---------------------------------- ----------------------------------
  Semantic entities                  Student, Examination, Examination
                                     Result

  Measures                           Total Marks, Percentage, Average,
                                     Rank

  Dimensions                         Student, Class, Section, Subject,
                                     Examination, Academic Year

  Filters                            Examination, month, class,
                                     subject, academic year

  Relationships                      Student to Class; Student to
                                     Examination Result

Permissions                        Examination Summary, Student
                                     Result Detail
  ---------------------------------------------------------------------

These examples illustrate semantic contracts. The exact metric
definitions, formulas and accounting conventions must be supplied and
validated by the owning plugin.

## 15.4 Runtime reporting flow

``` text
User Natural-Language Prompt
            |
            v
AI Intent and Context Interpreter
            |
            v
Resolve Tenant, Product and User Permissions
            |
            v
Discover Enabled Plugins and Semantic Models
            |
            v
Resolve Metrics, Dimensions, Filters and Relationships
            |
            v
Generate Structured Report Specification
            |
            v
Validate Schema, Permissions and Query Plan
            |
            v
Compile to Approved Query / Data Access Operations
            |
            v
Execute with Tenant and Resource Boundaries
            |
            v
Return Data and Report Metadata
            |
            v
Render Table / KPI / Chart / Drill-down
            |
            v
Allow Follow-up, Save, Export or Schedule
```

## 15.5 Structured report specification

AI should produce a typed, schema-validated report specification rather
than executable SQL.

A conceptual specification may include:

``` json
{
  "reportType": "tabular",
  "semanticModels": ["commerce.sales"],
  "measures": ["netSales"],
  "dimensions": ["customer.name"],
  "filters": [
    {
      "field": "invoice.date",
      "operator": "relativePeriod",
      "value": "today"
    }
  ],
  "sort": [
    {
      "field": "netSales",
      "direction": "desc"
    }
  ],
  "limit": 10
}
```

This is an illustrative contract only. The production schema, operators,
type system and validation rules must be defined in the AI Reporting
specification.

The report compiler translates validated specifications into approved
query operations. The query compiler, not the AI model, controls
database access.

## 15.6 Multi-plugin reporting

A report may combine semantic models from multiple plugins.

Example: "Show customer-wise sales and outstanding receivables."

This may require:

- Sales Plugin: customer-wise net sales.
- Accounts Plugin: customer-wise outstanding balance.
- Shared customer identity or a governed relationship contract.

Cross-plugin joins must use explicitly declared, validated relationships
and compatible semantic versions. The AI must not invent join conditions
based on similarly named fields.

If a required plugin is not enabled or the user lacks permission, the
system must explain the limitation rather than bypass it.

## 15.7 Reporting database and metadata design

AI reporting does **not** automatically require a separate transactional
database. It requires additional semantic and report metadata, plus a
governed execution architecture.

Proposed logical entities:

  Entity                     Responsibility
  -------------------------- ---------------------------------------------
  ReportDataSource           Registered data sources and access policies
  SemanticModel              Versioned plugin-owned semantic model
  SemanticEntity             Business entities exposed for reporting
  SemanticField              Fields, data types and descriptions
  SemanticRelationship       Validated relationships and join paths
  MetricDefinition           Measures, formulas and aggregation behavior
  DimensionDefinition        Dimensions, hierarchies and time semantics
  ReportTemplate             Reusable report templates
  ReportDefinition           Saved report specification
  ReportExecution            Execution status, duration and outcome
  ReportExecutionParameter   Applied filters and parameters
  ReportFavorite             User report favorites
  AIReportConversation       Conversation context for reporting
  AIReportRequest            Original prompt and interpreted request
  AIReportResultCache        Optional, policy-controlled cached results
  ReportSchedule             Scheduled report configuration
  ReportDelivery             Delivery history and status

These are logical entities, not a finalized physical schema. Their
placement must be decided explicitly.

### Proposed data placement

**Platform metadata database:**

- Global semantic model registry and plugin references.
- Published schema and compatibility metadata.
- Product and plugin catalog references.
- Platform-level report templates where appropriate.

**Tenant database or tenant-scoped storage:**

- Tenant-specific report definitions and favorites.
- Tenant-specific semantic overrides where permitted.
- Report execution history and parameters where required.
- Tenant-specific schedules and delivery configuration.

**Transactional databases:**

- Original business records remain owned by their business plugins and
    tenant database.
- Reporting reads must respect the owning plugin's data access
    contract and tenant boundary.

**Optional analytical storage:**

A separate read-optimized store, warehouse or materialized reporting
database may be introduced later for large-scale analytics, cross-source
reporting or heavy workloads. It is not a prerequisite for the first
runtime AI reporting capability. Its need, refresh model, consistency
guarantees and cost must be justified by measured requirements.

## 15.8 Report output and interaction

The report renderer should support:

- Tabular reports.
- KPI cards.
- Bar, line, pie and other approved charts.
- Grouping and subtotals.
- Sorting and filtering.
- Drill-down and drill-through.
- Pagination and virtualization.
- PDF, Excel and CSV export.
- Saved reports and favorites.
- Follow-up prompts that refine the current report.
- Scheduled execution and delivery, subject to permission and
    subscription.

## 15.9 Follow-up conversation examples

``` text
User: Show me today's top sales.

User: Group the same report by branch.

User: Show only completed invoices.

User: Compare it with yesterday.

User: Save this report as Daily Branch Sales.
```

The conversation context must preserve the report definition and its
authorized scope. Every refinement must be revalidated.

## 15.10 Security and correctness requirements

- Enforce tenant, organization, branch, row and field permissions.
- Apply the user's authorization at query compilation and execution.
- Do not trust AI-generated filters, joins or calculations without
    validation.
- Prevent arbitrary SQL, arbitrary code and unrestricted database
    access.
- Enforce query timeouts, row limits, concurrency limits and resource
    budgets.
- Audit prompts, generated specifications, execution identity and
    outcomes according to privacy and retention policy.
- Protect sensitive information in prompts, model context, logs and
    cached results.
- Use approved metric definitions for financial and other high-impact
    calculations.
- Clearly identify ambiguous prompts and request clarification when
    necessary.
- Show relevant filters, date ranges and calculation definitions so
    users can verify results.
- Do not present incomplete or stale cached results as current.
- Treat AI output as an interpretation, not as an authoritative
    business calculation.

## 15.11 AI reporting licensing and usage

The subscription and entitlement model may govern:

- Availability of AI reporting.
- Number of report requests.
- AI credit or token consumption.
- Advanced analytics features.
- Cross-plugin reporting.
- Scheduled reports.
- Export formats.
- Historical data ranges.
- Report execution and resource quotas.

Entitlement checks must occur server-side.

------------------------------------------------------------------------

# 16. Data Architecture

EAOS uses platform metadata and tenant business data as distinct logical
data categories.

## 16.1 Platform metadata database

Stores platform-level information such as:

- Tenant registry and tenant configuration.
- Product catalog and product definitions.
- Plugin catalog, versions and dependency metadata.
- Published platform metadata references.
- Subscription plans, pricing and licensing.
- Platform users and roles as applicable.
- Deployment configuration.
- Marketplace and publisher metadata.
- Global semantic model registry.
- Platform configuration.

## 16.2 Tenant transactional databases

Store tenant business and operational data, including:

- Business entities and transactions.
- Accounting entries.
- Inventory movements.
- Customers, suppliers and student/patient/guest records as
    applicable.
- Workflow execution data.
- Tenant-specific application configuration where appropriate.

The established EAOS direction is **a separate database per tenant**.
This is the primary tenant data-isolation model for the initial
architecture.

Dedicated infrastructure or dedicated deployments may be provided for
enterprise customers. Shared-database multi-tenancy is not an assumed
default and requires a separate architecture and security decision
before adoption.

## 16.3 Database provider direction

The platform must support a provider abstraction for:

- SQL Server.
- PostgreSQL.
- SQLite for appropriate local/offline workloads.

The exact provider support matrix, migration strategy and feature parity
must be specified. Do not assume that every plugin or database feature
is portable across every provider without testing.

## 16.4 Metadata-driven data lifecycle

``` text
Create Entity in Data Studio
          |
Generate Entity Metadata
          |
Validate Schema and Relationships
          |
Generate Migration Plan
          |
Review and Approve
          |
Apply Controlled Migration
          |
Publish Metadata Version
          |
Expose through Runtime / Forms / APIs / Reports
```

Metadata must not authorize arbitrary database operations. Schema
changes require controlled migrations, validation, approval,
compatibility checks and rollback planning.

------------------------------------------------------------------------

# 17. Multi-Tenant SaaS Architecture

## 17.1 Tenant request flow

``` text
Incoming Request
      |
Domain / Tenant Identification
      |
Tenant Registry
      |
Tenant Configuration
      |
Subscription and Entitlement Validation
      |
Tenant Database Resolution
      |
Product and Plugin Composition Resolution
      |
Authorization
      |
Runtime Execution
```

## 17.2 Tenant controls

- Tenant isolation.
- Organization and branch hierarchy.
- User-to-tenant assignments.
- Tenant-specific metadata and themes.
- Tenant-specific product and plugin composition.
- Tenant-specific plugin configuration.
- Tenant-specific feature entitlements.
- Database provisioning and migration.
- Backup, restore and tenant migration.
- Tenant lifecycle management.

## 17.3 Deployment models

Target deployment options:

1. **EAOS Cloud:** Hosted multi-tenant platform with the established
    separate-database-per-tenant model.
2. **EAOS Dedicated Cloud:** Dedicated resources or deployment for a
    customer.
3. **EAOS On-Premises:** Customer-managed infrastructure.
4. **EAOS Hybrid:** Cloud management with selected local workloads.

Any alternative tenant data-sharing model must be separately reviewed
and approved.

------------------------------------------------------------------------

# 18. Security and Enterprise Governance

Security must be implemented by the platform and enforced consistently
across products and plugins.

## 18.1 Security capabilities

  Area                Required capability
  ------------------- ---------------------------------------------------
  Authentication      Secure login, MFA and OAuth/OIDC integration
  Authorization       RBAC and policy-based authorization
  Data access         Tenant and organization isolation
  API security        Authentication, rate limiting and validation
  Plugin security     Permission-controlled extension contracts
  Database security   Encryption, access control and isolation
  File security       Access policies and secure URLs
  Secrets             Secure credential and key management
  Deployment          Signed releases and controlled promotion
  AI security         Context access controls and human approvals
  Audit               Traceable administrative, business and AI actions

## 18.2 Authorization hierarchy

``` text
EAOS
  |
  +-- Tenant
       |
       +-- Organization
            |
            +-- Branch
                 |
                 +-- Department
                      |
                      +-- Product
                           |
                           +-- Plugin / Module
                                |
                                +-- Page / Entity / Field
                                     |
                                     +-- Record
                                          |
                                          +-- Action
```

Support permissions at application/product, plugin/module, page, entity,
field, record and action levels.

A user may be permitted to view a summary but not the underlying
transaction details. Reporting and AI must preserve this distinction.

------------------------------------------------------------------------

# 19. Offline-First and Cross-Platform Architecture

## 19.1 Supported channels

  Channel   Technology direction
  --------- ---------------------------------------------------------
  Web       React application and PWA
  Desktop   Tauri 2
  Mobile    Tauri 2 with Capacitor as the selected mobile direction
  Tablet    Responsive application and supported packaged clients

## 19.2 Offline capabilities

- Local database abstraction.
- Offline metadata and plugin capability cache.
- Offline form execution.
- Local transaction storage.
- Background synchronization.
- Conflict detection and resolution.
- Retry queues.
- Sync monitoring.
- Device-specific configuration.
- Version compatibility checks.

SQLite is the local database direction for appropriate offline
workloads. Critical transactions require durable local persistence,
explicit synchronization state and appropriate backup policies. Browser
storage must not be assumed to be a permanent source of truth.

## 19.3 Synchronization flow

``` text
Cloud Platform / Tenant Database
             |
           REST API
             |
     Synchronization Engine
             |
      Device Local Database
             |
       Offline Application
             |
      Local Transaction Queue
             |
        Background Sync
             |
      Conflict Resolution
             |
     Server Acknowledgement
```

Synchronization contracts must define record identity, tenant and device
identity, change tracking, idempotency, conflict policies,
retry/dead-letter handling, acknowledgements, retention and
schema/metadata/plugin compatibility.

AI report execution that requires live server data must clearly indicate
that a device is offline or that its available local data is incomplete.
Offline reporting may only use locally available, authorized and
sufficiently fresh data.

------------------------------------------------------------------------

# 20. Technical Architecture and Technology Baseline

The following reflects the current EAOS technology direction established
in the project discussions and engineering baseline.

  ---------------------------------------------------------------------
  Layer                              Selected direction
  ---------------------------------- ----------------------------------
  Backend                            ASP.NET Core / .NET 10

  Backend language                   C#

  Frontend                           React

  Frontend language                  TypeScript with strict mode for
                                     new application code

  Build tooling                      Vite

  UI foundation                      shadcn/ui

  Styling                            Tailwind CSS

  Primary tenant databases           SQL Server and PostgreSQL

  Local/offline database             SQLite

  Desktop                            Tauri 2

  Mobile                             Tauri 2 with Capacitor

  API style                          Versioned REST

  Reporting                          EAOS reporting architecture
                                     integrating the DruChi Report
                                     Engine where appropriate

  Charts                             Chart.js direction

  Mapping                            MapLibre / OpenLayers direction

  API documentation                  OpenAPI

  Containerization                   Docker direction

CI/CD                              GitHub Actions direction
  ---------------------------------------------------------------------

### 20.1 Architecture and technology constraints

- Do not introduce Vue into EAOS frontend implementation.
- Do not use Electron or .NET MAUI as the EAOS desktop/mobile shell.
- Do not introduce PrimeReact as a competing standard UI library.
- Use shadcn/ui consistently for Studio and administrative interfaces.
- Use TypeScript for new frontend application code.
- Keep a modular monolith as the initial deployment architecture.
- Use logical boundaries and contracts before considering physical
    service extraction.

The exact test frameworks, ORM and migration tooling, logging stack,
messaging provider, cache provider, plugin isolation mechanism and
shadcn/ui primitive choice require their own approved specifications or
ADRs.

------------------------------------------------------------------------

# 21. Deployment and DevOps Architecture

## 21.1 Environments

``` text
Development
    |
Integration Testing
    |
QA / Staging
    |
Production
```

Each product and plugin release should have versioned source, metadata,
plugin dependencies, migrations, configuration, release notes,
compatibility information and rollback procedures.

## 21.2 Logical deployment topology

``` text
                 INTERNET / CLIENTS
                         |
                    Load Balancer
                         |
                  EAOS Application API
                         |
          +--------------+---------------+
          |              |               |
      EAOS Core       EAOS Runtime     EAOS AI
          |              |               |
          +--------------+---------------+
                         |
          +--------------+---------------+
          |              |               |
      Metadata       Plugin Runtime   Background Jobs
      Services       and Engines      / Messaging
          |              |               |
          +--------------+---------------+
                         |
                 Infrastructure Layer
                         |
       SQL Server / PostgreSQL / Object Storage
                         |
                 Cache / Queue / Logs
```

This is a logical view. The first deployment may use fewer processes and
a modular monolith. Do not create an API Gateway, separate AI service or
other independent deployment solely because it appears in a conceptual
diagram. Physical distribution must be justified by scaling, security or
operational requirements and approved through an ADR.

------------------------------------------------------------------------

# 22. Product Examples and Industry Coverage

## 22.1 DruChi Commerce

Target customers include retailers, stockists, distributors, agencies,
supermarkets, grocery stores, food manufacturers, repacking and
processing units, garment and jewellery businesses.

Potential plugin capabilities include:

- Catalog and product options/variants.
- Sales and billing / POS.
- Purchase.
- Inventory and warehouses.
- Accounting and taxation.
- GST, E-Invoice and E-Way Bill.
- Manufacturing and processing.
- Batch and expiry management.
- MRP-based stock.
- Serial number, IMEI and other identity tracking.
- Branch stock transfers.
- Route sales and van stock.
- Delivery tracking.
- E-Commerce.
- Reports and dashboards.

Each capability should be assigned to a plugin or shared platform
service based on clear ownership and dependency rules.

## 22.2 DruChi Academy

Potential plugin capabilities include:

- Admissions.
- Student and parent management.
- Teacher management.
- Attendance.
- Timetable.
- Examination and results.
- Fees.
- Payroll.
- Library.
- Transport.
- Communication.
- Academic reports and dashboards.

## 22.3 DruChi Trading

A specialized product for financial market and cryptocurrency workflows,
including:

- NSE and BSE integrations.
- Cryptocurrency integrations.
- Market data collection.
- Options chain.
- Technical indicators and screening.
- Trading charts.
- Manual trading.
- Portfolio management.
- Backtesting.

Its specialized market-data and trading execution architecture must
remain appropriately isolated from general-purpose ERP business
capabilities while still using EAOS platform contracts where applicable.

## 22.4 Other industry products

EAOS should support healthcare, hospitality, visitor management,
manufacturing, construction, logistics, professional services, retail,
education, distribution and other customer-specific applications through
product composition.

------------------------------------------------------------------------

# 23. AI-Assisted Application Development

AI should support the full application lifecycle:

1. Understand business requirements.
2. Identify industry and business processes.
3. Generate an application or plugin specification.
4. Propose product composition and plugin dependencies.
5. Generate data models and metadata.
6. Generate UI, forms and navigation.
7. Generate workflows and business rules.
8. Generate semantic models and report definitions.
9. Validate compatibility, security and completeness.
10. Present artifacts for human review.
11. Publish through controlled release workflows.
12. Maintain versioned metadata and documentation.

AI must use the same contracts and metadata schemas as manual
development. Generated output must remain inspectable, editable,
testable and version-controlled.

------------------------------------------------------------------------

# 24. Development Roadmap

The roadmap is a capability sequence, not a calendar commitment. Task
specifications and acceptance criteria must be prepared before
implementation.

## Phase 1 --- Architecture and Workspace Rebaseline

- Confirm plugin-first architecture.
- Finalize authoritative workspace structure.
- Define product and plugin boundaries.
- Define architecture governance and ADR process.
- Define initial API and runtime boundaries.

## Phase 2 --- Core Platform Foundation

- Identity and tenant management.
- Organization and branch management.
- Authorization.
- Subscription and entitlement foundation.
- Configuration and audit.
- Database provider and tenant database resolution.
- Metadata registry foundation.

## Phase 3 --- Plugin Framework and Developer Tooling

- Plugin manifest and schemas.
- Plugin SDK contracts.
- Dependency resolver.
- Plugin lifecycle and permission model.
- Package validation and signing.
- CLI create, validate, test, build and package workflows.

## Phase 4 --- Product Composition and Catalog

- Product definition and versioning.
- Product-to-plugin composition.
- Control Panel product catalog.
- Plugin catalog.
- Subscription plans and add-ons.
- Pricing periods and discounts.
- Dependency-aware subscription quotation.
- Entitlement enforcement.

## Phase 5 --- Runtime and Metadata

- Product loader.
- Plugin registry and runtime manager.
- Metadata resolver.
- Data and business execution.
- UI and form rendering.
- Navigation and authorization.
- Controlled migrations and publishing.

## Phase 6 --- Studio Foundation

- Application Studio.
- Plugin Studio.
- Data Studio.
- UI Studio.
- Form Studio.
- Theme Studio.
- Component catalog.
- Visual layout builder.
- Product and plugin publishing experiences.

## Phase 7 --- Reporting and AI Reporting

- Reporting execution contracts.
- Semantic model registry.
- Plugin reporting contribution contracts.
- Metric, dimension and relationship definitions.
- Report specification schema.
- Query compiler and validator.
- Natural-language report interpretation.
- Visualization and drill-down.
- Saved reports, history and scheduling.
- AI usage and entitlement controls.

## Phase 8 --- AI Platform

- AI provider manager and gateway.
- Model registry and prompt management.
- Agent orchestration.
- Requirement and application generation.
- AI testing and evaluation.
- Security, context and audit controls.

## Phase 9 --- Marketplace

- Publisher accounts.
- Plugin and product publishing.
- Review and approval.
- Version distribution.
- Licensing and entitlement verification.
- Commercial settlement and revenue sharing.

## Phase 10 --- Cross-Platform and Offline

- PWA.
- Local database.
- Offline metadata and plugin capability handling.
- Offline transactions.
- Synchronization and conflict resolution.
- Tauri 2 desktop.
- Tauri 2 with Capacitor mobile.
- Device integrations.

## Phase 11 --- Industry Products

- DruChi Commerce.
- DruChi Academy.
- DruChi Healthcare.
- DruChi Hospitality.
- DruChi Visitor Management.
- DruChi Trading.
- Further industry and third-party products.

## Phase 12 --- Enterprise Scale

- Dedicated deployments.
- Horizontal scaling where required.
- Advanced monitoring and observability.
- High availability.
- Disaster recovery.
- Enterprise governance and operational controls.

------------------------------------------------------------------------

# 25. Initial End-to-End Vertical Slices

EAOS should validate the platform through integrated vertical slices
rather than building every subsystem independently.

## 25.1 Plugin and product vertical slice

1. Create a plugin using the CLI.
2. Define its manifest and dependencies.
3. Implement one small capability.
4. Add metadata, permissions and tests.
5. Validate and package the plugin.
6. Register or publish it in a development registry.
7. Create a product definition.
8. Compose the product from compatible plugins.
9. Configure a base plan and one optional add-on.
10. Resolve dependencies and produce a subscription quotation.
11. Activate the product for a test tenant.
12. Load the product and plugin in Runtime.
13. Verify permissions, data access, activation and deactivation.

## 25.2 AI reporting vertical slice

1. A business plugin publishes one semantic model.
2. The semantic model declares one entity, measure, dimension and
    permission.
3. A tenant user enters a natural-language report prompt.
4. AI generates a structured report specification.
5. The system validates the specification and user access.
6. The query compiler generates an approved query plan.
7. The report executes against the tenant's data source.
8. The renderer displays a table and a chart.
9. The user refines the report through a follow-up prompt.
10. The user saves the report definition.
11. Audit and execution history are recorded.

------------------------------------------------------------------------

# 26. Architecture Decisions and Pending Specifications

The following directions are established:

  ---------------------------------------------------------------------
  Area                               Direction
  ---------------------------------- ----------------------------------
  Product philosophy                 Plugin-first enterprise
                                     application platform

  Product model                      Products composed from versioned
                                     plugins

  Architecture                       Metadata-driven modular monolith
                                     initially

  Backend                            ASP.NET Core / .NET 10

  Frontend                           React + TypeScript

  UI foundation                      shadcn/ui

  Styling                            Tailwind CSS

  Tenant data model                  Separate database per tenant as
                                     the initial standard

  Database providers                 SQL Server and PostgreSQL; SQLite
                                     for local/offline workloads

  Runtime                            Metadata plus controlled plugin
                                     extensions

  Plugin ecosystem                   Manifest-based, versioned,
                                     dependency-aware and
                                     permission-controlled

  Developer tooling                  SDK and CLI

  Distribution                       First-party and third-party
                                     Marketplace

  Subscription                       Base plans plus optional plugin
                                     add-ons and dependency resolution

  Pricing                            Monthly, yearly and configurable
                                     n-yearly periods; list and
                                     discounted prices

  AI                                 Provider-independent platform
                                     capability

  AI reporting                       Natural language + semantic
                                     layer + validated report
                                     specification

  Desktop                            Tauri 2

  Mobile                             Tauri 2 with Capacitor

  Offline                            Local persistence plus explicit
                                     synchronization

Deployment                         Modular monolith initially
  ---------------------------------------------------------------------

The following require dedicated specifications or ADRs before affected
implementation:

1. Final physical workspace and project directory structure.
2. Plugin execution isolation and sandboxing model.
3. Plugin package format, signing and trust policy.
4. Dependency version range and conflict-resolution policy.
5. Plugin migration, upgrade, rollback and data-retention behavior.
6. Product composition schema and publishing workflow.
7. Subscription proration, renewal, tax and cancellation rules.
8. Marketplace approval, vendor verification and revenue settlement.
9. API versioning and error contract.
10. ORM, migration tooling and database provider support matrix.
11. Runtime metadata storage and caching strategy.
12. Semantic model schema and cross-plugin relationship contracts.
13. AI report specification schema and query compiler.
14. Reporting history, cache and optional analytical storage strategy.
15. AI model context, data privacy, usage metering and retention.
16. Offline plugin compatibility and synchronization contract.
17. Test frameworks, logging, monitoring and messaging technologies.
18. shadcn/ui primitive choice and shared component implementation
    conventions.

A pending decision must be resolved in the relevant specification or
ADR. It must not be silently assumed by an implementation task.

------------------------------------------------------------------------

# 27. Engineering Governance and Implementation Rules

This architecture is a reference, not permission to create files or
projects outside an approved task.

All implementation must follow the project's engineering governance:

- Read `CURRENT-STATE.md`, `IMPLEMENTATION-REGISTER.md`, the active
    task specification and engineering standards before work.
- Use one unique task ID per implementation unit.
- Implement only one authorized task at a time.
- Define objective, scope, approved decisions, exact file manifest,
    requirements traceability, acceptance criteria and verification
    plan.
- Do not create speculative directories, abstractions, services or
    duplicate implementations.
- Do not change approved architecture without an ADR and required
    approval.
- Do not copy legacy archived implementation into the greenfield
    workspace.
- Do not claim tests, builds or runtime verification passed unless
    actually executed.
- Record exact files changed, tests executed, results, evidence,
    deviations and pending decisions.
- Update task completion, implementation register, current state and
    changelog after each completed task.
- Document public APIs, interfaces, important classes, business rules,
    configuration and meaningful implementation decisions. Avoid
    comments that merely restate every source line.

The user retains final approval of product direction and business
decisions.

------------------------------------------------------------------------

# 28. Final Product Definition

**EAOS --- Enterprise Application Operating System**

A plugin-first, metadata-driven platform for creating, composing,
distributing, subscribing to, extending and operating enterprise
applications.

  ---------------------------------------------------------------------
  Platform capability                Purpose
  ---------------------------------- ----------------------------------
  Core                               Shared platform foundation

  Plugins                            Reusable business and technical
                                     capabilities

  Products                           Versioned compositions of plugins

  Metadata                           Define applications, behavior and
                                     structure

  Runtime                            Load and execute products and
                                     plugins

  Studio                             Visually build and configure
                                     applications

  AI                                 Assist with application
                                     development and runtime operations

  Semantic Layer                     Give AI and reporting a governed
                                     business data vocabulary

  Reporting                          Generate, execute and visualize
                                     reports

  SDK                                Enable third-party and first-party
                                     extension development

  CLI                                Create, validate, package and
                                     publish plugins and products

  Control Panel                      Manage products, catalog, plans,
                                     pricing, tenants and subscriptions

Marketplace                        Distribute plugins, products and
                                     extensions
  ---------------------------------------------------------------------

**Products built on EAOS:** DruChi Commerce, DruChi Academy, DruChi
Healthcare, DruChi Hospitality, DruChi Visitor Management, DruChi
Trading and future industry-specific or customer-specific applications.

The ultimate objective is to make EAOS the common platform on which the
DruChi ecosystem and third-party developers can continuously create and
operate new enterprise products.

------------------------------------------------------------------------

# 29. Reference Architecture Completion Checklist

Before implementation begins, the architecture workstream should confirm
that:

- [ ] Plugin-first architecture is reflected in all relevant subsystem
    specifications.
- [ ] Products are modeled as versioned plugin compositions.
- [ ] Plugin manifests, lifecycle, dependencies and permissions are
    specified.
- [ ] Runtime activation and deactivation behavior is specified.
- [ ] Third-party plugin security and trust boundaries are specified.
- [ ] SDK and CLI contracts are specified.
- [ ] Marketplace publishing and distribution are specified.
- [ ] Control Panel catalog and product composition are specified.
- [ ] Subscription plans, add-ons, dependency pricing and discounts
    are specified.
- [ ] Semantic reporting contracts are specified.
- [ ] AI natural-language reporting and query validation are
    specified.
- [ ] Cross-plugin reporting relationships and authorization are
    specified.
- [ ] Data placement for platform, tenant and reporting metadata is
    specified.
- [ ] Shared shadcn/ui foundation is reflected in Studio and
    administration.
- [ ] Technology baseline is consistent with approved project
    decisions.
- [ ] Workspace structure is reconciled with engineering governance.
- [ ] Pending decisions are tracked and resolved before dependent
    implementation.

**End of EAOS v1 Architecture Reference**
