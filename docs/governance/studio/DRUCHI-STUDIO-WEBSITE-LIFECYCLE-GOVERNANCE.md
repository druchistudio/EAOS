# DruChi Studio Website Lifecycle Governance

**Status:** Adopted architecture
**Scope:** EAOS website authoring, tenant website selection, content editing, publishing and public delivery
**Applies to:** DruChi Studio and all EAOS application instances that opt into website capabilities

## 1. Governing principles

1. Website design assets are centrally authored and governed by authorised EAOS employees.
2. Tenants do not create or edit shared blocks, sections, page templates or website templates.
3. Tenant onboarding and application provisioning remain the common EAOS process. Website setup is not a second tenant-provisioning flow.
4. A tenant selects a published website template eligible for the current application and subscription.
5. Tenant content customisations are stored independently from immutable published template versions.
6. Public website delivery resolves the host through EAOS Core and serves only published content from the trusted tenant database.
7. DruChi Studio's own public website follows the same lifecycle. Its existing static landing page is a temporary fallback only.

## 2. Ownership boundaries

### EAOS-authorised employee

- Create and maintain reusable blocks.
- Compose sections from approved blocks.
- Create page templates from approved sections.
- Create website templates from page templates.
- Version, review and publish catalogue assets.
- Set application eligibility and subscription availability.
- Manage platform-level domain policies and publication governance.

### Tenant administrator

- Complete standard EAOS onboarding and sign in to the provisioned application instance.
- Browse templates available to that application and subscription.
- Select a website template and create a tenant website instance from it.
- Edit permitted tenant content and media.
- Preview changes, create revisions and publish approved revisions.
- Configure a subdomain or request/complete public-domain verification.

Tenant-facing APIs derive tenant and application-instance identity from authenticated request context. They must not accept a tenant database name, connection string, arbitrary tenant ID or arbitrary instance ID as authority from the browser.

## 3. Lifecycle

1. EAOS provisions tenant, subscription, application instance and tenant database using the standard onboarding workflow.
2. EAOS employees publish reusable catalogue assets and application-eligible website templates.
3. Tenant administrator selects a published website template.
4. Studio creates a tenant website instance referencing an immutable template version and materialises the tenant's editable content baseline.
5. Tenant edits content only; template structure and shared definitions remain centrally governed.
6. Studio stores content revisions and publication pointers in the tenant application database.
7. Domain resolution maps the incoming host to a trusted tenant/application instance through EAOS Core.
8. Public runtime retrieves and renders only the currently published revision.

## 4. Catalogue hierarchy and immutability

Block → Section → Page Template → Website Template

Every published catalogue version is immutable. Editing a published asset creates a new draft/version. Existing tenant websites remain pinned to the version they selected unless an explicit, governed template-upgrade operation is performed.

A website template declares stable identity and version, display metadata and preview media, eligible application codes, subscription/feature eligibility, included page templates and route definitions, content schema and editable content slots, and required blocks, sections, visual treatments and interaction presets.

## 5. Tenant data boundaries

- Shared catalogue definitions and published template versions are platform-owned.
- Tenant website instances, content values, media references, revisions and publication pointers are tenant-owned.
- Tenant content changes never write to shared catalogue records.
- Public runtime reads only from the tenant database resolved by EAOS Core.
- Public requests cannot access drafts or unpublished revisions.

## 6. DruChi Studio product website

The DruChi Studio public site is an EAOS-owned application instance, not a special hard-coded website system. During builder development, the static landing page may remain as a temporary fallback. Once the website builder and catalogue are available, an authorised EAOS employee selects a published website template, edits content and publishes it. The public root then resolves and renders the published Studio website through the same runtime used by other applications.

## 7. Required implementation work

1. Platform catalogue persistence, APIs and employee-only authoring for blocks, sections, page templates and website templates.
2. Immutable catalogue versioning, validation, review/publication and application/subscription eligibility.
3. Authenticated tenant template discovery and template selection, deriving instance scope from the session.
4. Tenant website instance creation from a selected template version.
5. Content editor, media handling, preview, revision history and publication workflow.
6. Domain/subdomain registration, ownership verification and host-to-instance resolution through EAOS Core.
7. Public rendering of published snapshots and a controlled fallback for the Studio product site.
8. Integration tests for authorization, tenant isolation, template immutability, publication and host resolution.

## 8. Prohibited shortcuts

- Do not expose manual tenant/instance ID or application-code fields in tenant website screens.
- Do not allow tenant users to create shared design assets.
- Do not create a separate tenant onboarding process for DruChi Studio websites.
- Do not let public runtime infer tenant databases from untrusted host strings or request payloads.
- Do not serve draft content.
- Do not mutate a published template version in place.
- Do not permanently retain the static Studio landing page as a separate publishing path.

## 9. Current implementation status

The manual website/instance/page creation screen has been replaced with a lifecycle workspace that documents the correct ownership and process. This is a UI correction, not completion of the catalogue, template selection, tenant content editor, domain routing or public rendering APIs. Those backend and workflow capabilities remain explicit implementation work and must not be represented as complete until implemented and tested.