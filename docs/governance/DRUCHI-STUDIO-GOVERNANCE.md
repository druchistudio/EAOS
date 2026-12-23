# DruChi Studio Governance

**Document ID:** DCS-GOV-001  
**Version:** 0.1  
**Status:** Initial governance baseline — owner review required  
**Scope:** DruChi Studio website creation and management capabilities on EAOS

## 1. Purpose

This document establishes concise product and engineering governance for DruChi Studio. It defines boundaries, ownership and lifecycle rules without attempting to freeze detailed API, database or UI designs prematurely.

DruChi Studio is the application. **Web Studio** is its website creation and management capability.

## 2. Architecture authority and boundaries

### 2.1 Existing engine and architecture protection

The current EAOS architecture and existing shared engines are protected dependencies. DruChi Studio must integrate with them; it must not redesign, replace, fork, bypass or modify them as part of Studio implementation.

In particular:
- Existing Navigation List View and Form engines must not be touched or modified.
- Studio must consume their existing supported contracts and configuration mechanisms.
- Do not create parallel navigation/list or form engines to work around an implementation gap.
- Do not change shared engine behavior, APIs, contracts, persistence or core/shared code for a Studio-only requirement.
- If an existing capability appears insufficient, first adapt the Studio integration within the supported contract. Escalate any unavoidable platform change for separate, explicit owner approval before implementation.

This protection applies to all implementation phases and overrides any roadmap wording that could be interpreted as permission to modify shared engines.

- EAOS remains the governing platform. This document does not amend the approved EAOS architecture.
- Backend: ASP.NET Core / .NET 10. Frontend: React + TypeScript.
- SQL Server remains the server-side database baseline.
- DruChi Elements is the shared component library. Web Studio consumes its public contracts; it must not create a competing component library or depend directly on internal UI-library implementation details.
- Reuse EAOS identity, tenant context, authorization, media, theme/token and persistence capabilities where applicable.
- Web Studio capabilities should initially be modular application capabilities within the EAOS modular-monolith boundary, not independently deployed services by default.
- Do not modify EAOS core/shared code merely to implement a Studio feature. Any required platform change needs separate justification and approval.

## 3. Offline-First boundary

Offline-First is **not required** for DruChi Studio, website creation, website content editing or public website rendering.

Offline-First with local SQLite is intended for operational back-office workflows where connectivity interruptions must not stop day-to-day work, such as Commerce POS/inventory and school/college operations. It is an application-specific capability, not a universal EAOS requirement.

Website content editing uses server-side content and publication workflows. Editors should work with the current server state and be able to distinguish drafts from published content. Public visitors receive the published version. Do not add SQLite or offline synchronization to Studio unless a separately approved requirement establishes a real need.

## 4. Product experiences and user roles

### Visual Website Builder
For designers and authorized advanced administrators. It controls page structure, layout, sections, blocks, element selection, visual treatments, responsive composition and interaction settings.

### Simple Content Editor
For business owners and employees who are comfortable with everyday computer and data-entry applications but are not web designers. It must be a separate, approachable editing experience—not a reduced visual builder.

Expected workflow:
1. Select a website page.
2. Select an editable section or content group.
3. Edit schema-defined fields using familiar forms.
4. Manage repeating records using searchable, sortable and paginated list/table views where appropriate.
5. Select or upload media through the authorized Media Library/Picker.
6. Save a draft, preview and submit/publish according to permissions.

Content editors must not need to open the Visual Website Builder and must not be able to change locked layout or design structure.

### Roles
Support permission separation for at least:
- Website Designer / Advanced Administrator
- Content Manager
- Content Editor

Exact role names and permission matrices can be finalized during implementation. Tenant authorization remains authoritative.

## 5. Canonical content and publishing

- The Visual Builder and Simple Content Editor must use the same canonical page/content records, schema definitions, revision model and publication pipeline.
- Do not create a parallel content store for the Simple Content Editor.
- Draft content must not become public until published.
- Publishing updates the live website to the approved published version.
- Preserve revision history and provide a safe path to preview and restore earlier revisions.
- Public rendering must not expose draft or unauthorized tenant content.
- Preview and publishing operations must enforce tenant isolation and authorization.

## 6. Composition and catalog governance

Use the composition hierarchy:

**UI Elements → Blocks → Sections → Pages → Website Templates**

Maintain clear catalog responsibilities:
- UI Elements: atomic visual/functional components, primarily from DruChi Elements.
- **Visual Treatments:** versioned, reusable appearance configurations for elements, blocks, sections and pages. They may define token-backed typography roles, colors, surfaces/backgrounds, borders, radii, shadows, spacing, sizing, alignment, overlays and responsive variants. Treatments must reference approved design tokens and supported component slots rather than inject arbitrary CSS or executable code. They must support preview, validation, compatibility checks and controlled tenant derivation.
- **Interaction Presets:** versioned, reusable, declarative behavior configurations such as navigation/menu behavior, accordions, tabs, carousels, dialogs, sticky behavior, hover/focus/active states and transitions. Presets must use approved interaction primitives, support keyboard and assistive-technology behavior, respect reduced-motion preferences, and must not execute arbitrary JavaScript.
- Blocks and Sections: reusable content/composition structures.
- Design Composition Library: industry profiles, page archetypes and composition patterns.
- Page and Website Templates: reusable page/site arrangements and navigation/content starting points.

Catalog entries—including Visual Treatments and Interaction Presets—require stable identifiers, ownership/scope, version and compatibility information, schema validation, preview metadata and lifecycle state. Visual Treatments and Interaction Presets are separate catalogs: appearance must not be encoded as interaction behavior, and behavior must not be hidden inside styling definitions. Both must be composable with approved UI Elements, Blocks and Sections and must declare supported targets/slots and responsive or state variants where applicable. Tenant customizations must be derivatives; they must not silently mutate platform-owned originals. Published versions should be immutable. Changes create new versions.

AI should normally reuse, customize or compose approved catalog entries and produce validated declarative configuration. Generated source code is a controlled fallback only; it must be isolated, validated and approved before use. Untrusted generated code must never execute in the trusted Studio or public renderer.

## 7. Industry templates and reuse

Industry profiles must represent meaningful differences in page composition, content model and conversion goals—not merely a different color palette. Initial profile coverage should include:
- Education / institutional
- Retail and grocery / commerce discovery
- Restaurant and hospitality / immersive editorial
- Distributor and stockist / technical B2B catalogue
- Manufacturing / engineering and product catalogue
- Corporate and professional services / typography-led editorial
- SaaS and technology / product-led conversion

Non-profit/community, portfolio, healthcare informational, events and membership patterns may be added as catalog capacity and compliance needs are established.

A shared renderer should serve all industries. Avoid separate industry-specific renderers.

## 8. Media, fonts, themes and design system

- Visual Treatments must resolve through the approved theme/design-token system and expose controlled variants for supported component slots, responsive breakpoints and interaction states. Do not permit arbitrary CSS, style injection or unvalidated values in trusted rendering.
- Interaction Presets must be declarative and allow-listed. They must define trigger, behavior, state transitions and accessibility expectations; they must not contain executable scripts. Keyboard operation, focus management, semantic state announcements and reduced-motion behavior are required where relevant.
- The Visual Builder must let authorized designers select and configure these catalog entries through supported controls. The public renderer must resolve the same versioned definitions so editor preview and published output remain consistent.
- Use the shared EAOS Media Service and tenant-authorized Media Library. Do not build a competing Studio-only media platform.
- Public website media and private business documents must retain their appropriate access classification.
- Media references in page content should use stable file identities, not provider-specific storage paths.
- Fonts Library should support curated families, previews, weights/styles, pairing presets and approved custom font uploads. Font loading must include suitable fallbacks and performance controls.
- Theme and typography settings should integrate with EAOS design tokens and existing theme ownership.
- Keep Admin themes and public website/CMS themes distinct.
- The existing typography scale is `xxs`, `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, `xxxl`; retain the established scale rather than inventing a parallel one.

## 9. Quality, security and accessibility

- Validate tenant isolation, authorization, input schemas, media permissions and publication state.
- Use a trusted renderer with safe defaults and graceful fallback for missing or incompatible catalog entries.
- Treat WCAG 2.2 AA as the target accessibility baseline, subject to verification.
- Test responsive behavior, keyboard access, focus, contrast, reduced motion and published-runtime parity.
- Validate performance and SEO output before production release.
- Keep audit records for important content, design and publishing actions.

## 10. Change control and status language

Every capability must be labelled accurately as one of:
- Approved requirement
- Proposed / awaiting owner approval
- Implemented
- Tested
- Owner-verified
- Deferred

A design proposal is not implementation evidence. A passing test is not automatically owner acceptance. Detailed contracts and schemas should be finalized only when their implementation phase requires them.

## 11. Tenant database migration governance

- Studio-owned content schema changes are versioned SQL migrations owned by the `EAOS.DruChi.Studio` module.
- Studio migrations execute only against the tenant application database resolved by trusted EAOS Host instance state. They must never create Studio website/content tables in the SMP/control-plane database.
- EAOS.Host applies pending Studio migrations to existing ready tenant application instances during startup, before accepting requests. Tenant provisioning also applies pending migrations when creating or preparing a tenant database after startup.
- Migration execution must be transactional, concurrency-safe, idempotent, and recorded in a tenant-local migration history with a content checksum. An applied migration must not be edited; schema changes require a new migration.
- A migration failure must be visible and must not be silently marked as applied. A missing tenant database must not be recreated by the Studio migration runner.

## 12. Related specification

See `DRUCHI-STUDIO-SPECIFICATION.md` for the concise product scope and staged implementation plan.


## 13. Public product and tenant website routing — locked

### 13.1 Separate public experiences

DruChi Studio has two distinct public-facing website responsibilities:

- The DruChi Studio product landing page belongs to the Studio application. It is served from the Studio product root and does not resolve or depend on a tenant website.
- A tenant's public website belongs to that tenant's application instance. It is served on the tenant's verified custom domain when configured; otherwise it is served through the EAOS-managed application subdomain assigned to that application instance.

The Studio product landing page must never render a tenant website selected in the admin portal. Admin routes are a separate authenticated experience.

### 13.2 Tenant host selection

For tenant website requests, EAOS Host is the single authority for host resolution:

1. A verified custom domain assigned to the application instance is used when present.
2. Otherwise, the EAOS-managed subdomain associated with the tenant application instance is used. Its hostname is derived/registered by EAOS platform lifecycle and identifies the application instance; the request must not supply a tenant database name or connection string.
3. Unknown, ambiguous, unverified, suspended or not-ready hosts must be rejected by the existing EAOS host-resolution policy.

The existing `OnboardingService.ResolveRequest` and `OnboardingService.ResolveHost` are authoritative. Studio must call/reuse these services and must not implement a parallel host parser, domain registry, tenant lookup, application-instance resolver or database selector.

### 13.3 Ownership boundaries

- EAOS Core / Host owns product-domain routing, managed subdomain assignment, custom-domain verification, request-host normalization, tenant and application-instance resolution, lifecycle checks, and trusted tenant database selection.
- EAOS DruChi Studio owns website/page/content models, content revisions, publication pointers, public page data retrieval and website rendering.
- Studio public rendering reads only the tenant database selected by the trusted EAOS resolution result.
- Only the current published revision referenced by the publication pointer is eligible for public output. Draft, in-review, rejected, superseded and archived content must not be exposed.
- Public read endpoints must not accept arbitrary tenant IDs, database names or connection strings as authority. A public endpoint may accept a route/page slug, but tenant identity comes from the resolved request host.
- No Studio implementation may duplicate or fork an EAOS Core capability. If an EAOS capability is missing, first inspect and extend the existing owner module under its established contracts; do not create a Studio-side substitute. Any change to EAOS Core requires separate impact review and approval when it changes a locked platform contract.

### 13.4 Canonical route intent

| Request | Expected experience |
|---|---|
| DruChi Studio product root | Public DruChi Studio landing page |
| DruChi Studio `/admin/*` | Authenticated Studio administration |
| Tenant verified custom domain | Tenant's published website |
| Tenant EAOS-managed application subdomain | Same tenant's published website |
| Unknown/unverified tenant host | Host-resolution error; never a fallback to another tenant |

This section is a locked architecture decision and takes precedence over earlier proposals to use an admin-selected tenant website as the Studio root or localhost landing page.
