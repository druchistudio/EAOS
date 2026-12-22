# DruChi Studio — Product Specification and Implementation Phases

**Document ID:** DCS-SPEC-001  
**Version:** 0.1  
**Status:** Initial specification baseline — owner review required  
**Parent governance:** `DRUCHI-STUDIO-GOVERNANCE.md`

## 1. Product objective

DruChi Studio enables a tenant to create, publish and maintain a professional public-facing website using reusable templates, pages, sections, blocks, design assets and AI assistance.

It serves two distinct user needs:
- Designers and advanced administrators create and control the website's structure and visual design.
- Business owners and employees maintain everyday website content through a separate Simple Content Editor without needing web-design skills.

## 2. Core capability scope

### 2.1 Website and page management
- Create and manage websites and their page hierarchy.
- Manage navigation, page status, page metadata and URL/slug.
- Support common page types such as Home, About, Products, Product Detail, Services, Service Detail, Industries, Case Studies, Blog, Contact, FAQ and custom pages.
- Provide responsive preview and draft/published states.

### 2.2 Templates and industry composition
- Provide industry-wise website templates, page templates, sections and blocks.
- Templates define a coherent site/page composition, navigation and design direction.
- Pages are assembled from reusable sections; sections contain blocks/elements.
- Industry profiles define appropriate structure, content and conversion patterns.
- Tenant-created variants must not modify the original platform template.

### 2.3 Visual Website Builder
- Provide canvas/page preview, section and layer navigation, insert controls and property inspector.
- Allow authorized designers to arrange pages, sections, blocks and elements.
- Configure responsive behavior, themes, visual treatments and interaction presets.
- Save drafts, preview, maintain revisions and publish through the common publication pipeline.

### 2.4 Simple Content Editor

This is a separate first-class product experience and a core release requirement.

- Page selector followed by section/content selector.
- Generate familiar editing forms from each section's declared content schema.
- Support text, rich text, images, videos, links/buttons and other explicitly declared content fields.
- Show repeating content (for example cards, achievements, menu items, events and product highlights) in searchable, sortable and paginated list/table views where useful.
- Provide guided add/edit operations for individual records.
- Use the authorized tenant Media Library/Picker.
- Permit content changes only; do not expose layout, section composition or design controls.
- Save drafts and use the same preview, revision, approval and publishing workflow as the Visual Builder.

The Simple Content Editor must use the existing EAOS Form engine and Navigation List View engine through their current supported contracts. It must not modify, replace, fork or bypass either engine, and must not introduce parallel engines.

### 2.5 Catalog and design libraries

Provide governed reusable libraries for:
- Fonts
- Themes and design tokens
- UI Elements
- Blocks
- Sections
- Pages
- Design Composition / Industry Profiles
- Website Templates

The Fonts Library should include curated font families (sans-serif, serif, display, monospace and handwriting where suitable), previews, weights/styles, pairing presets, global typography selection and controlled custom WOFF/WOFF2 upload. Google Fonts integration may be used subject to licensing, availability and performance review.

### 2.6 Visual Treatment Library and Interaction Preset Library

These are first-class libraries, not optional styling conveniences. They are required to deliver consistent, reusable and maintainable visual design and behavior across industry templates.

**Visual Treatment Library**
- Provide reusable, versioned treatments for UI Elements, Blocks, Sections and page-level compositions.
- Support typography roles, text and surface colors, backgrounds, borders, corner radii, shadows, spacing, dimensions, alignment, overlays and responsive variants where supported by the target component.
- Resolve values through the approved theme and design-token system. Support semantic variants such as primary, secondary, subtle, outlined, elevated, inverse and emphasis where appropriate, without hard-coding a separate palette per component.
- Support component slots and named treatment targets, with validation against the target component's supported properties.
- Provide previews, search/filter, compatibility validation, versioning and tenant-derived customization.
- Do not permit arbitrary CSS, HTML, script or unsafe style injection into the trusted renderer.

**Interaction Preset Library**
- Provide reusable, versioned declarative behavior presets for supported interaction patterns, such as navigation menus, accordions, tabs, carousels, dialogs, sticky elements, hover/focus/active states and transitions.
- Define supported triggers, states, actions, timing and configuration options using allow-listed interaction primitives.
- Preserve keyboard operation, focus management, semantic state exposure and reduced-motion preferences. Require accessible defaults and validation for each preset.
- Do not permit arbitrary JavaScript or untrusted executable behavior in presets.
- Provide previews, search/filter, target compatibility validation, versioning and tenant-derived customization.

**Composition rules**
- Visual Treatments control appearance; Interaction Presets control behavior. They must remain separate catalog concerns and may be attached independently to compatible elements, blocks or sections.
- Templates and sections may reference stable catalog IDs and exact versions (or an explicitly governed compatible-version policy), not copy embedded ad-hoc style/behavior blobs.
- The Visual Builder exposes these libraries to designers. The Simple Content Editor must not expose design or interaction configuration.
- Renderer and editor preview must resolve the same definitions and produce equivalent output for the same saved page version.

### 2.7 AI-assisted creation
- Accept a website/page/section brief.
- Discover compatible approved templates and catalog entries.
- Prefer reuse, then customization, then composition.
- Generate validated declarative page configuration as the normal output.
- Allow user review, preview and approval before publication.
- Treat generated source code as a later isolated fallback, not the default.

### 2.8 SEO, analytics and publishing
- Page-level SEO title, description, canonical URL and social metadata.
- Sitemap, robots directives and structured-data support where appropriate.
- Publishing workflow for public website delivery, with draft isolation.
- Custom domain and HTTPS support in the hosting/publishing phase.
- Plan integrations for Google Analytics 4 and Google Search Console with tenant authorization and consent considerations.
- Analytics dashboards and conversion reporting can follow the initial publishing release.

## 3. Existing architecture and engine protection

The current EAOS architecture must remain unchanged during DruChi Studio implementation.

The existing **Navigation List View engine** and **Form engine** are established shared capabilities. They must not be modified, replaced, forked or bypassed for Studio. DruChi Studio should integrate through their existing supported APIs, metadata and configuration contracts.

Do not introduce a second navigation/list engine or form engine. If a Studio requirement cannot be met through the current contracts, document the gap and request separate owner approval before proposing any shared-platform change. No implementation phase below authorizes changes to these engines or to EAOS core/shared architecture.

## 4. Logical architecture

DruChi Studio is a React + TypeScript application using EAOS APIs and shared platform capabilities. Web Studio backend capabilities use ASP.NET Core / .NET 10 within the approved EAOS architecture.

Logical modules (not a mandate for separate microservices):
- Website and Page Management
- Template and Catalog Management
- Visual Builder and Page Renderer
- Simple Content Editor
- Content, Revision and Publication
- Theme, Typography and Fonts
- Media integration
- SEO
- AI-assisted composition
- Analytics and external integrations

Use server-side SQL Server persistence. Reuse EAOS identity, authorization, tenant isolation, media and design-token capabilities.

**Offline-First and SQLite are not required for DruChi Studio, website creation, website content editing or public website rendering.** Offline-First remains applicable to operational applications such as Commerce and school/college systems where day-to-day work must continue during connectivity loss. Studio content editing works against server-side content; the public website serves the published version.

## 5. Content and publication model

The Visual Builder and Simple Content Editor must share:
- Canonical page and section content records
- Versioned content schemas
- Draft and published state
- Revision history
- Preview mechanism
- Authorization and audit rules
- Publication pipeline

Expected flow:

`Edit → Save Draft → Preview → (Approval, if configured) → Publish → Live Website`

The public renderer serves the published version only. Draft preview requires an authorized preview mechanism and must not leak into public routes or caches.

## 6. Initial industry coverage

| Industry profile | Composition direction |
|---|---|
| Education | Institutional and editorial |
| Retail / Grocery | Commerce discovery |
| Restaurant / Hospitality | Immersive editorial |
| Distributor / Stockist | Technical B2B catalogue |
| Manufacturing | Engineering and product catalogue |
| Corporate / Professional Services | Typography-led editorial |
| SaaS / Technology | Product-led conversion |

Additional profiles can be introduced after the core catalog and template lifecycle are working.

## 7. Implementation phases

Phases are delivery checkpoints, not commitments to freeze every detailed design now. At the start of each phase, inspect the current repository and reuse existing implementations. Do not duplicate working EAOS or DruChi Elements capabilities. Existing Navigation List View and Form engines are protected and must not be modified in any phase.

| Phase | Scope | Completion evidence |
|---|---|---|
| 0. Current-state assessment | Inspect Studio, DruChi Elements, theme/token, media, tenant APIs, persistence and tests. Record gaps and reuse opportunities. | Owner-readable baseline and prioritized gap list |
| 1. Product foundation and contracts | Define minimal website/page/content identifiers, catalog metadata, schemas, authorization and persistence boundaries. | Validated contracts and persistence foundation |
| 2. Public renderer and page model | Establish declarative page model, trusted renderer, responsive baseline and safe fallbacks. Define resolution contracts for versioned Visual Treatments and Interaction Presets, including safe defaults and compatibility failures. | Representative page renders consistently with validated appearance and behavior definitions |
| 3. Visual Builder MVP | Canvas/preview, section navigation, insert controls, inspector, draft save/load and revision integration. Include designer-facing selection and configuration of compatible Visual Treatments and Interaction Presets using their catalog contracts. | Designer can create, save, reload and preview a page, including treatment and interaction changes |
| 4. Core libraries and composition | UI Element integration; governed Visual Treatment Library and Interaction Preset Library; Blocks/Sections; catalog metadata, validation, preview, versioning and compatibility; initial industry compositions and page templates. | Reusable elements, treatments, presets, blocks and sections compose into distinct sample pages with validated visual and interaction behavior |
| 5. Simple Content Editor | Page/section selectors, schema-generated forms using the existing Form engine, repeating-item lists using the existing Navigation List View engine, and Media Picker. | Non-designer can update content without changing layout; shared engines remain unchanged |
| 6. Fonts and theme libraries | Font catalogue/preview, pairing presets, typography settings and theme selection. Integrate font and theme tokens with Visual Treatments; verify treatment variants across selected themes and font combinations. | Website typography/theme can be configured and rendered consistently without breaking existing treatment definitions |
| 7. Content workflow and publishing | Drafts, revisions, preview, optional approval, publish/unpublish and public delivery. | Published content is live; drafts remain private; restore is verified |
| 8. SEO foundation | Page SEO fields, sitemap, robots, canonical and structured metadata as applicable. | SEO output validated on published pages |
| 9. AI-assisted website creation | Brief intake, catalog discovery, reuse/customize/compose, validated configuration and human approval. | AI produces an editable website/page draft from approved catalog assets |
| 10. Hosting and domains | Production publishing, domain mapping, HTTPS, cache/revalidation and operational controls. | Website accessible on approved domain with verified deployment/rollback |
| 11. Analytics integrations | GA4 and Search Console connection, consent, tenant-scoped reporting and key events. | Verified tenant-scoped integration and reporting |
| 12. Hardening and release | Security, accessibility, responsive, performance, SEO, backup/restore, observability and operational tests. | Production-readiness evidence and owner acceptance |

### Suggested release slices

**First usable release**
- Current-state assessment
- Page model and trusted renderer
- Basic Visual Builder
- Initial reusable blocks/sections and a small industry template set
- Theme/token integration
- Initial Visual Treatment and Interaction Preset catalogs with a small validated set of reusable options
- Draft, preview and revision support

**Essential content-management release**
- Simple Content Editor
- Media Picker
- Publishing workflow
- SEO foundation

**Subsequent releases**
- Full Fonts/Theme libraries and broader template catalog
- AI-assisted site generation
- Custom domains/hosting refinements
- GA4 and Search Console integrations
- Advanced governance and catalog promotion

## 8. Acceptance principles

A phase is complete only when:
- Its scope is implemented in the current repository and branch.
- Tenant isolation and authorization are verified.
- Relevant automated tests pass.
- The user-facing workflow is demonstrated.
- Documentation reflects actual implementation status.
- Deferred items and known limitations are recorded.
- No protected shared engine or EAOS core architecture has been modified.

Do not mark a capability complete merely because its specification or UI mockup exists.

## 9. Explicitly deferred details

To avoid delaying the initial baseline, this document does not freeze:
- Full database table design and API endpoint catalogue
- Every element, block, section or template schema
- Exhaustive Visual Treatment and Interaction Preset catalog contents and all per-component variants
- Complete role/permission matrix
- Exact AI provider, model or prompt design
- Generated-code sandbox technology
- Hosting topology and CDN implementation specifics
- Complete analytics event taxonomy
- Detailed approval workflow variants

These should be specified just before the relevant implementation phase, while preserving the governance boundaries above.
