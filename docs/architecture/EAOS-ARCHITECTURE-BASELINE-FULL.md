# EAOS Architecture Baseline

**Baseline label:** EAOS v1.2 consolidated rebaseline  
**Status:** DEC-001–DEC-018, REPO-001–REPO-024, and TECH-001–TECH-022 owner-approved; detailed subsystem specifications and technical validation gates remain  
**Source documents:** `EAOS-v1-architecture-v1.1.md`; `EAOS-v1-architecture-v1.2.md`  
**Repository:** New greenfield repository  
**Owner approval:** DEC-001 through DEC-018 approved on 21 November 2026 at 19:34:34 UTC
**Implementation status:** Target architecture only; not an implementation claim
**Physical repository structure:** Owner-approved REPO-001 through REPO-024; workspace remains uninitialized
**Technical direction:** TECH-001 through TECH-022 approved on 21 November 2026; exact compatible tool versions and detailed implementation designs remain to be documented


## Owner-approved rebaseline decisions (21 November 2026)

The owner explicitly approved all 18 decisions in `EAOS-OWNER-APPROVAL-DECISION-GUIDE.md` (DEC-001 through DEC-018). The approvals establish the following governing positions:

- The former Control Panel is named **EAOS SaaS Management Platform (SMP)**.
- SMP is operated by DruChi Technology employees and is a distinct employee-only platform surface.
- SMP employee identity and persistence are isolated from tenant identity and tenant product databases. The approved SMP database name is `SaaSManagementDB`.
- SMP has a distinct web application/API security surface; initial deployment may remain within the modular monolith.
- Tenant registration, assisted registration, provisioning, lifecycle, initial tenant administrator, database modes, and payment/trial policy follow the approved DEC-005 through DEC-009 and DEC-018 positions.
- Web, desktop, and mobile tenant startup follow the approved DEC-010 through DEC-012 positions. Desktop uses Tauri 2; mobile follows Tauri 2 with Capacitor. Local-first SQLite is conditional on product/tenant eligibility and successful online provisioning.
- Tenant/product switching, first-login onboarding, versioned product/plugin updates, suspension/expiry/reactivation, and audited employee support access follow DEC-013 through DEC-017.

These approvals do not approve the physical repository layout, pin the toolchain, or authorize workspace scaffolding. Those remain separate gates.

## 1. Architecture authority and interpretation

This document consolidates the v1.1 architecture and v1.2 approved updates. The v1.2 addendum extends v1.1 and takes precedence only where it explicitly clarifies or corrects a point. All unaffected v1.1 decisions remain in force.

Architecture statements retain these statuses:

- **Approved direction:** Explicitly selected architecture decision.
- **Target capability:** Required product capability whose detailed contracts may still need specification.
- **Proposed design:** Candidate implementation approach requiring review and approval.
- **Pending decision:** Must be resolved before the affected implementation begins.

A target capability is not evidence that it has been implemented. A logical architecture boundary does not imply a separate deployable service.

## 2. Product definition

EAOS (Enterprise Application Operating System) is a plugin-first, metadata-driven platform for creating, composing, distributing, subscribing to, and operating enterprise applications.

Its core proposition is: build a plugin once, compose it into compatible products, distribute it through the marketplace, and operate it for tenants through a shared platform.

EAOS is not a single ERP product, website builder, low-code tool, AI assistant, or collection of unrelated applications. It is the platform on which multiple first-party and third-party enterprise products can be developed and operated.

### 2.1 Product ecosystem

Logical pillars:

1. EAOS Core — shared platform services.
2. EAOS Runtime — loads and executes products, plugins, metadata, and business operations.
3. EAOS Plugin Platform — plugin contracts, lifecycle, dependencies, permissions, and execution.
4. DruChi Studio — visual application and website development experiences.
5. EAOS AI — provider management, agents, orchestration, generation, and runtime assistance.
6. EAOS SDK — contracts, libraries, extension points, and developer utilities.
7. EAOS CLI — create, validate, test, build, package, and publish workflows.
8. EAOS Marketplace — discovery and distribution of plugins, products, and assets.
9. EAOS SaaS Management Platform — catalog, tenant, subscription, partner, and platform operations.
10. EAOS Infrastructure — persistence, storage, cache, messaging, jobs, observability, and deployment capabilities.

These are logical boundaries. The initial deployment architecture is a modular monolith; service extraction requires a separate architecture decision.

### 2.2 Example products

- DruChi Commerce
- DruChi Academy / Academic Manager
- DruChi Healthcare
- DruChi Hospitality
- DruChi Visitor Management
- DruChi Trading
- EAOS CRM
- EAOS HRMS
- EAOS Manufacturing
- EAOS E-Commerce
- EAOS Business Suite
- Customer-specific and third-party applications

A product is a versioned composition of compatible plugins, metadata, configuration, UI, and branding.

## 3. Foundational architecture principles

1. Plugin-first development.
2. Product composition from compatible, versioned plugins.
3. Runtime extensibility through controlled lifecycle operations.
4. Dependency-aware plugin composition.
5. Metadata-driven application structures, UI, forms, workflows, reports, rules, and semantic definitions.
6. Shared platform foundation across products.
7. AI-generated artifacts remain structured, inspectable, authorized, validated, and reviewable.
8. Tenant isolation is enforced by identity, database routing, subscription, entitlement, and authorization boundaries.
9. First-party and third-party extensibility through documented SDK contracts and CLI workflows.
10. Explicit backward-compatibility and upgrade rules for published products, plugins, metadata, and contracts.
11. One EAOS-owned, library-independent UI system: DruChi Elements.
12. Third-party component foundations are replaceable implementation details behind DruChi Elements contracts.
13. Modular monolith first; no premature microservice decomposition.

## 4. Logical architecture layers

### 4.1 Experience and client layer

- Web application clients.
- Desktop application shell using Tauri 2.
- Mobile application direction using Tauri 2 with Capacitor.
- DruChi Studio experiences.
- EAOS SaaS Management Platform experience.
- Product-specific application experiences.

Frontend baseline: React + TypeScript and Tailwind CSS. All applications consume the EAOS-owned DruChi Elements API; shadcn/ui is the initial implementation foundation behind that boundary, not an application-level dependency.

### 4.2 Application and platform API layer

ASP.NET Core APIs expose authenticated application, platform, SaaS Management Platform, provisioning, synchronization, and integration contracts. SaaS Management Platform and tenant application security domains remain separate.

### 4.3 Core platform services

Target service capabilities include:

- Identity and authentication.
- Organization and tenant management.
- Authorization and RBAC.
- Subscription, licensing, plans, add-ons, and entitlements.
- Product and plugin catalog.
- Configuration and metadata.
- Files and documents.
- Notifications: email, SMS, WhatsApp, and push.
- Scheduler and background jobs.
- Integrations and events.
- Localization.
- Logging, monitoring, and audit.
- Cache and search.
- Marketplace.
- AI platform and reporting capabilities.

The exact module boundaries, contracts, and dependency graph require subsystem specifications.

### 4.4 Runtime and plugin execution

Target runtime subsystems include product loading, plugin registry/resolution/lifecycle, metadata resolution, UI rendering, forms, data access, business logic, validation, workflows, rules, authorization, event processing, API execution, reporting, AI runtime assistance, notifications, background jobs, synchronization, audit, and observability.

Plugin manifests, dependencies, permissions, compatibility, package validation, signing, installation, activation, upgrade, disablement, and removal require explicit contracts.

### 4.5 DruChi Studio

Target Studio modules include Application, Plugin, Web, UI, Theme, Form, Data, Workflow, Business Rules, Report, Dashboard, Query, API, Navigation, Localization, Integration, AI, and Deployment Studios.

Web Studio target capabilities include drag-and-drop editing, component tree/layers, nested sections, responsive preview, properties, dynamic data binding, animation/visibility controls, reusable sections, copy/paste, undo/redo, history, AI website generation, and SEO metadata (GEO, OpenGraph, Twitter Card, Schema.org JSON-LD).

## 5. DruChi Elements UI architecture

DruChi Elements is the EAOS-owned, library-independent React component system shared by the SaaS Management Platform, DruChi Studio, and tenant application clients. It is a first-class platform capability, not merely a folder of reusable components.

### 5.1 Ownership and responsibilities

- Own the public component API, component contracts, shared types, accessibility expectations, interaction behavior, and compatibility policy.
- Own design tokens, semantic tokens, theme integration, branding boundaries, icon conventions, and component variants.
- Provide consistent primitives and composed components for forms, data presentation, navigation, feedback, layout, and overlays.
- Provide stable metadata/contracts that DruChi Studio can later use for component catalog discovery, properties, variants, and visual-builder configuration.
- Keep application-specific business rules and product workflows out of generic Elements components.

### 5.2 Initial foundation and replaceability

- shadcn/ui is the initial source-code component foundation; Radix UI primitives may be used where appropriate; Tailwind CSS is the styling utility foundation.
- Third-party components are adapted or wrapped inside DruChi Elements. Application code must not import shadcn/ui implementation paths or foundation-specific components directly.
- Applications import from the approved DruChi Elements package entry points and use EAOS-owned props/types/contracts.
- Foundation-specific dependencies, styling assumptions, and implementation details remain internal to DruChi Elements.
- Replacing the foundation requires an impact assessment, adapter/implementation migration, visual and behavioral regression tests, accessibility verification, and explicit change approval. Do not promise zero migration effort or automatic drop-in compatibility.

### 5.3 Logical component domains

- Core and primitives
- Composed components
- Forms and field composition
- Data presentation (tables, grids, pagination, filtering)
- Navigation
- Feedback and notifications
- Layout and responsive composition
- Overlays and interaction surfaces
- Icons and design-token/theme integration

### 5.4 Package placement

The approved shared frontend package boundary remains `src/shared/frontend/ui/` for DruChi Elements and `src/shared/frontend/design-tokens/` for design tokens and theme foundations. Internal folders and exports are specified in the DruChi Elements technical design; the repository root layout is unchanged.

### 5.5 Prohibited coupling

- No direct shadcn/ui imports from SMP, DruChi Studio, tenant applications, or product plugins.
- No foundation-specific component types in public application contracts.
- No global styling leakage across applications or theme contexts.
- No generic component that embeds tenant/product business authorization or business rules.

## 7. Technology baseline

| Concern | Baseline |
|---|---|
| Backend | ASP.NET Core / .NET 10 |
| Frontend | React + TypeScript |
| Shared UI system | DruChi Elements (EAOS-owned abstraction and component API) |
| Initial UI implementation foundation | shadcn/ui, adapted behind DruChi Elements |
| Styling | Tailwind CSS |
| Desktop shell | Tauri 2 |
| Desktop interaction | SDI (v1.2) |
| Mobile direction | Tauri 2 with Capacitor |
| Server databases | SQL Server and PostgreSQL |
| Local operational database | SQLite for supported local-first desktop/mobile |
| Initial deployment | Modular monolith |
| Media storage direction | Backblaze integration through EAOS API |

The precise versions of React, Node.js, package manager, .NET SDK patch, Tauri, Capacitor, database engines, and build tools must be pinned in a toolchain ADR before project scaffolding.

## 7. Security domains and identity isolation

### 6.1 SaaS Management Platform

- SaaS Management Platform identities are stored in `SaaSManagementDB`.
- They authenticate only to SaaS Management Platform APIs and capabilities.
- SaaS Management Platform authorization is independent of tenant RBAC.
- SaaS Management Platform identities cannot authenticate as tenant users, query tenant business data, use tenant business APIs, or inherit tenant permissions.
- Provisioning is performed through narrowly scoped, auditable service contracts and least-privilege credentials.

### 6.2 Tenant application identities

- Tenant identities reside in the relevant application product's tenant database.
- Authentication is scoped to product and tenant context.
- Tenant identities cannot authenticate to SaaS Management Platform APIs.
- Tenant RBAC and product-specific authorization govern interactive access.

### 6.3 Authorization vocabulary

Entity permission vocabulary:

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

Role permissions take precedence over user-level permissions. The exact merge/deny algorithm remains a required specification; user-level settings must not bypass role restrictions. `VisibleInMenu` is navigation visibility only, never a security boundary.

Global Access may independently enable Read, Create, Update, Delete, and VisibleInMenu. It does not implicitly grant other permissions.

Product/plugin model design defines the business meaning of record ownership, assignment, branch, department, route, class, and other visibility scopes.

## 8. Product database and tenant deployment model

Each application product has an independent database boundary and schema/migration lifecycle. Products do not share transactional databases.

| Mode | Required behavior |
|---|---|
| Shared | Tenants of the same product share that product database; every applicable data path enforces `TenantId`. |
| Dedicated | A separate database is provisioned for a tenant. |
| Client Custom Server | Client supplies SQL Server or PostgreSQL; one primary server provider per tenant. |

Commerce and Academy must remain separate product database boundaries even for the same customer organization.

SaaS Management Platform and browser-based Web applications use server databases; SQLite is not their operational business database.

## 9. Desktop/mobile local-first operation

Supported desktop/mobile clients use a tenant/product-specific SQLite database as the primary operational database after successful provisioning.

A device may host multiple tenants and products. Every tenant/product combination has independent local database, metadata, outbox, checkpoints, migration history, and synchronization identity. These boundaries must never be merged.

### 8.1 Provisioning

First-time provisioning requires online authentication and eligibility checks, exact tenant/product identification, SQLite creation, schema initialization, ordered migrations, required metadata seeding, eligible local authentication profile provisioning, initial all-tenant synchronization, and integrity/binding/schema validation. The durable provisioned flag is committed only after successful validation.

### 8.2 Startup and recovery

A valid provisioned local database is the primary operational store. Ordinary business reads/writes do not route to the server. If the local database is missing, corrupt, incompatible, or locked, the client enters an explicit recovery/unavailable flow. It must not silently create an empty replacement, lose pending changes, or mix transaction sources.

### 8.3 Session and logout

Only one tenant user is active in an application session. Users may log in sequentially to the same installation. Logout clears active session secrets and user-scoped in-memory state but retains local business data, outbox, checkpoints, sync identity, and other provisioned users' local authentication profiles. Plaintext passwords are never stored; offline login uses a protected, salted, computationally expensive verifier.

## 10. Synchronization

The approved target uses:

- Transactional outbox committed atomically with the local business save.
- Batched uploads.
- Idempotency keys.
- Server-side tenant/product, actor, device, and operation validation.
- Optimistic concurrency against server record versions.
- Incremental pull with durable checkpoints.
- Transactional application of downloaded changes.
- Acknowledgements for accepted operations.
- Durable conflict records for stale/rejected operations.
- Retry/backoff and diagnostics.

Synchronization identity is independent of the active user and scoped to device/tenant/product. It is not an interactive tenant superuser. Business actor attribution remains the original user's identity.

The replication dataset is all tenant business data for the relevant product/tenant database; user-facing access remains governed by authorization and product visibility rules.

Triggers: after successful saves (batched), application startup, explicit user action, and configurable intervals while running. The recommended initial active interval is five minutes, configurable per product, with backoff and jitter. Guaranteed closed-application background synchronization is not a v1 requirement.

The server accepts a valid update only against the current record version. A stale update is rejected; the local change is retained for review/re-edit and must not silently overwrite the server record.

## 11. Subscription expiry

The server is authoritative for subscription status. The local-first policy includes a warning 15 days before expiry. After offline subscription expiry, existing local data is read-only: create, update, delete, and other write operations are blocked.

Exact clock-tampering policy, grace behavior, signed entitlement format, and recovery after renewal require detailed security and licensing specifications if not fully defined in the source baseline.

## 12. SaaS Management Platform and commercial operations

Target capabilities include product/plugin catalog, plans and add-ons, pricing/discounts/quotations, tenant registration and provisioning/lifecycle, subscriptions, licensing, Channel Partner Management, referral invitations, commission, and storage quotas.

Approved partner commission rule: 30% commission pool; first-level and second-level referral incentives of 10% and 5% are deducted from that pool; partner retains 15% when both referral levels qualify.

## 13. Media storage

Media is accessed through the EAOS API and stored using the selected Backblaze integration direction, organized by tenant/plugin and governed by subscription-based quotas. Exact bucket strategy, object key scheme, access policy, lifecycle, signed URL behavior, and provider abstraction require a detailed storage specification.

## 14. Configuration — v1.2

Every tenant database contains exactly one logical `AppConfiguration` table for that tenant and product. It stores both application-scope and plugin-scope settings. It is not one global table shared across tenants and is not one table per plugin.

Scopes:
- `Application`: `PluginId` is null.
- `Plugin`: `PluginId` is required.

The logical field model includes `Id`, `TenantId`, `ConfigurationScope`, `PluginId`, `CategoryKey`, `ConfigurationKey`, `ConfigurationValue`, `DataType`, `IsEncrypted`, `IsActive`, `ModifiedBy`, `ModifiedOn`, and `Version`. This is not a finalized physical schema.

Plugin configuration definitions are metadata; tenant values are stored in the shared tenant-local table. Plugins must not create competing ordinary configuration persistence tables.

The UI follows a hierarchical Visual Studio Tools → Options interaction: searchable nested category tree, selected-category property pane, metadata-driven editors, validation, descriptions, defaults, reset, unsaved state, secret masking, and safe behavior for unavailable/incompatible plugins.

Effective configuration must protect platform security, authorization, licensing, and data-isolation policies. Final precedence and structured merge semantics remain pending.

## 15. Themes and typography — v1.2

Two independent designers:
- Admin Theme Designer for authenticated application surfaces.
- CMS Theme Designer for public-facing websites, storefronts, landing pages, and CMS blocks.

They may share token infrastructure, validation, preview, and design tooling, but retain independent configurations and token namespaces.

Conceptual token layers: primitive, semantic, and component tokens. Components declare their theme context and consume the correct token set. Third-party components must not inject global styles that break other components or theme contexts.

Admin and CMS typography settings are independent. Each supports base reading sizes `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, H1-H6, font family, weights, line height, letter spacing, optional minimum readable size, and live preview.

Typography uses rem-based scale tokens. Changing root `html` font size must not unintentionally scale layout geometry. Spacing and component geometry use independent tokens. Exact multipliers and heading mappings are design-system defaults requiring final validation.

## 16. Desktop SDI — v1.2

Business documents, forms, reports, and other work surfaces open as independent top-level Tauri 2 windows, not MDI child windows. Windows share the same authenticated session, tenant/product context, local database, and synchronization identity.

Each window maintains its own view, document, navigation, and unsaved-edit state. Host/application services validate tenant, product, plugin, document type, and document identity; renderer-supplied context is not trusted authorization. Logout, tenant/product switch, and session expiry invalidate affected windows.

## 17. Form save freshness and concurrency — v1.2

After **Save and Continue Editing**, reload the saved record from the current operational store and continue with the refreshed record and latest concurrency version.

- Web: reload from the server after successful commit.
- Desktop/mobile local-first: reload from local SQLite after local commit; background synchronization remains separate.

Use explicit optimistic concurrency. Never silently overwrite another user's newer changes or discard unsynchronized local edits. Conflict workflows must preserve local edits and offer supported actions such as fetch latest, compare, reapply/re-edit, or cancel. The exact API conflict response and UX contract remain to be specified.

## 18. AI platform and AI-assisted development

Target components include provider manager, model registry, prompt manager, gateway, agent orchestrator, authorized context manager, knowledge base, tool registry, usage quotas/credits, security/approvals, evaluation, and audit.

AI supports requirements-to-application/plugin generation, metadata/data models, UI/forms/navigation, workflows/rules, semantic reports, validation/review/test/publish. AI produces structured artifacts and cannot bypass authorization, validation, migrations, approval, or deployment controls.

## 19. Semantic reporting and query execution

Reporting uses a semantic layer with entities, metrics, dimensions, relationships, plugin reporting contracts, and validated report specifications. Natural-language requests are translated to typed report specifications, validated against authorization and semantic metadata, and compiled through a safe query compiler. AI must not execute arbitrary SQL.

Target capabilities include tables/charts, grouping, pivot, drill-down, saved reports/history/scheduling, and multi-plugin reporting where authorized. Desktop/mobile reporting uses SQLite; web reporting uses the server tenant database. Stale/incomplete synchronization state must be visible where relevant.

## 19. Studio, SDK, CLI, and Marketplace

DruChi Studio is the visual development and administration environment. SDK and CLI provide documented extension and developer workflows: create, validate, test, build, package, publish plugins and products. Marketplace supports first-party and third-party discovery/distribution, review/approval, version distribution, licensing, and entitlement checks.

Plugin sandboxing/execution isolation, package signing/trust, vendor verification, marketplace settlement, and extension compatibility need explicit specifications and decisions before affected implementation.

## 20. Deployment and infrastructure

Initial deployment remains a modular monolith. Target infrastructure capabilities include SQL Server/PostgreSQL providers, SQLite local runtime, Backblaze media storage through EAOS API, cache, messaging, background jobs, document generation, email/SMS, payment gateways, geolocation/device capabilities, synchronization, logging, monitoring, and deployment automation.

Do not create separate microservices merely because a logical module exists. Extraction requires an ADR supported by operational and scaling evidence.

## 21. Required implementation gates

The following are not finalized physical contracts and must not be guessed during coding:

- Physical repository/project structure and deployable boundaries.
- Exact .NET/Node/React/Tauri/Capacitor toolchain versions and package manager.
- Plugin manifest schema, dependency/version resolution, signing, sandboxing, lifecycle, and compatibility.
- Product definition/package schema and publishing lifecycle.
- Metadata schema/versioning/migration/rollback contract.
- Physical database schemas, provider abstraction, migration ownership, and tenant routing.
- Shared-mode tenant isolation enforcement strategy and tests.
- Authentication protocols, token/session lifetimes, MFA, account recovery, key management, and local verifier protection.
- Exact RBAC merge/deny algorithm and record-level visibility contract.
- Sync wire protocol, cursor semantics, tombstones, deletes, ordering, batching limits, retry policy, conflict API, and schema compatibility.
- Subscription signed entitlement format, offline clock policy, grace period, and renewal recovery.
- AppConfiguration physical schema, unique indexes, serialization, secret encryption, key rotation, cache invalidation, and structured-value precedence.
- Canonical theme token dictionaries, persistence/publication lifecycle, and typography scale mappings.
- Tauri SDI window lifecycle, secure inter-window communication, restoration, and deep links.
- Exact concurrency token per provider and API conflict response shape.
- Storage provider abstraction, object key policy, quotas, retention, and access control.
- Semantic model contract, query compiler safety boundary, and report execution limits.
- Plugin isolation and third-party extension security model.
- Marketplace review, publisher trust, licensing, and settlement.
- CI/CD, environment strategy, secrets management, backup, disaster recovery, and observability SLOs.

## 22. Architecture change control

Any change to an approved invariant requires:
1. A unique ADR.
2. Impact analysis across products, clients, databases, APIs, plugins, synchronization, security, and migration.
3. Explicit owner approval.
4. Updates to this baseline and dependent specifications.
5. A migration/compatibility plan before implementation.

No Cursor task may independently reinterpret or replace an approved architecture decision.


## Physical repository structure approval

The owner approved REPO-001 through REPO-024 on 21 November 2026 at 19:51:12 UTC. The approved monorepo organization, project ownership, dependency principles, and remaining pre-scaffold gates are recorded in `governance/EAOS-REPOSITORY-STRUCTURE-PROPOSAL.md`.

The Studio product name is **DruChi Studio**, not DruChi Studio. EAOS remains the platform name. Approval of the repository structure does not authorize repository initialization or implementation.
