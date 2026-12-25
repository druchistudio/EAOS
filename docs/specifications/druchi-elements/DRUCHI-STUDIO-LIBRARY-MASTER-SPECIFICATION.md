# DruChi Studio Library — Master Specification

**Document ID:** DCS-LIB-MASTER-001  
**Version:** 1.0  
**Status:** Master product and implementation specification — owner review  
**Repository:** `druchistudio/EAOS`  
**Prepared on branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Baseline commit:** `291e681f2dcceb14d3db6d7aafd5bed03d820880`  
**Related work:** Elements Library WP-2.9; DruChi Studio Governance DCS-GOV-001; Stage 2.13–2.18 composition and publication specifications  
**Scope:** Unified Studio library product model, UX, catalogue responsibilities, dependency rules, lifecycle, implementation sequence and acceptance criteria

---

## 1. Purpose

Establish one coherent **DruChi Studio Library** for discovering, authoring, validating, previewing, versioning and reusing the assets that compose tenant websites.

The Library contains five primary composition catalogues:

1. Elements
2. Blocks
3. Sections
4. Page Templates
5. Website Templates

It also exposes supporting design and behavior resources—Foundations, Patterns, Guidelines, API Reference, Fonts, Themes, Visual Treatments and Interaction Presets—without confusing those resources with the five primary composition asset types.

This specification consolidates the existing Elements Library baseline with the approved DruChi Studio composition and lifecycle architecture. It is a product/library specification, not evidence that every catalogue, backend service, runtime adapter or editor is already implemented.

## 2. Product outcomes

The Library must allow authorized EAOS platform employees to:

- Discover and inspect reusable website composition assets.
- Create and maintain canonical platform-owned assets.
- Compose higher-level assets from lower-level, version-pinned dependencies.
- Preview assets at desktop, tablet and mobile viewports.
- Validate schemas, compatibility, dependency graphs and accessibility requirements before publication.
- Publish immutable versions and safely deprecate or retire old versions.
- Assemble coherent industry-specific Website Templates.
- Give tenant designers a governed set of compatible assets to compose websites without exposing platform authoring privileges.

Tenant users must not be expected to design components or author executable UI code. The eventual tenant workflow selects a Website Template, creates a tenant-owned website composition, and edits permitted content through the separate Simple Content Editor.

## 3. Governing architecture and non-negotiable boundaries

### 3.1 Composition hierarchy

The canonical hierarchy is:

`Website → Page → Section → Block instance → (nested Block instances and/or Element instances)`

The five catalogue types have distinct responsibilities:

| Type | Responsibility | Typical contents |
|---|---|---|
| Element | Atomic approved UI component contract | Button, heading, image, input, icon, link |
| Block | Reusable content/composition unit | Hero content, feature card, testimonial card, CTA, product highlight |
| Section | Page-level composition region made from Blocks | Header, hero, features, services, testimonials, pricing, footer |
| Page Template | Complete reusable page structure made from Sections | Home, About, Product Detail, Contact, Blog Listing |
| Website Template | Multi-page website starting package | Industry site structure, navigation, page templates, site defaults |

A higher-level asset may compose lower-level assets only through declared, typed contracts and exact immutable version references.

### 3.2 Ownership

- Canonical reusable definitions and published versions are platform-owned.
- Tenant website/page/section placements, content values and explicitly permitted overrides are tenant-owned.
- A tenant can create a derivative composition; it cannot mutate the platform-owned original.
- Source-controlled adapters determine which public `@eaos/ui` exports can render. A catalogue document cannot introduce an arbitrary import path or executable component.
- Platform authoring permissions and tenant composition permissions are separate authorization domains.

### 3.3 Existing infrastructure

Reuse the existing EAOS Admin Experience catalogue and lifecycle infrastructure for canonical assets where the approved Stage 2 design specifies it. Do not create a parallel catalogue database, identity system, lifecycle engine or renderer.

Reuse existing tenant Studio Website/Page/Section/ContentRevision and publication boundaries. Do not introduce cross-database foreign keys or distributed transactions.

The approved Stage 2.13–2.18 designs govern exact Element/Block contracts, nested dependency validation, immutable revision manifests, reference reservations, tenant outbox delivery, reconciliation and retirement safety. Those designs remain authoritative for their detailed contracts. This master specification does not replace them.

### 3.4 Protected systems

No library work package implicitly authorizes changes to:

- EAOS Core or shared architecture.
- Shared Admin Shell or existing navigation/list/form engines.
- Visual Treatment infrastructure or theme engine.
- Existing component behavior in `@eaos/ui`.
- Tenant host resolution, tenant provisioning or unrelated tenant runtime.
- Existing public website renderer or publication infrastructure.

If a requirement cannot be met through current supported contracts, document the gap and request explicit owner approval before changing a protected system.

### 3.5 Technology and implementation constraints

- Backend: ASP.NET Core / .NET 10.
- Frontend: React + TypeScript.
- Shared components: public `@eaos/ui` contracts.
- Tailwind CSS v4 utility prefix: `tw:` in any new Tailwind component source/configuration.
- Server persistence: existing SQL Server platform/tenant database boundaries.
- DruChi Studio website authoring and content editing are server-first; Offline-First/SQLite is not required.
- All visible UI text must use the registered EAOS Semantic Typography system. Do not add arbitrary font-size values or unregistered text roles.

## 4. Library information architecture

The Library is one dedicated Studio workspace, with consistent navigation, catalogue cards, search/filter behavior, details, preview and lifecycle indicators.

Recommended navigation:

| Navigation group | Destination | Classification |
|---|---|---|
| **Composition** | Elements | Primary catalogue |
|  | Blocks | Primary catalogue |
|  | Sections | Primary catalogue |
|  | Page Templates | Primary catalogue |
|  | Website Templates | Primary catalogue |
| **Design System** | Foundations | Reference destination |
|  | Fonts | Supporting catalogue |
|  | Themes | Supporting catalogue |
|  | Visual Treatments | Supporting catalogue |
|  | Interaction Presets | Supporting catalogue |
| **Resources** | Patterns | Curated composition examples |
|  | Usage Guidelines | Documentation |
|  | API Reference | Technical documentation |

Patterns are examples of good composition and usage. They are not a sixth composition asset type and must not be presented as a public component export unless a separately governed asset exists.

Foundations, Guidelines and API Reference are reference destinations, not versioned website-composition assets. Fonts, Themes, Visual Treatments and Interaction Presets remain separate supporting catalogues with their own contracts and governance.

### 4.1 Shared catalogue experience

All five primary catalogues should use a common interaction model:

- Catalogue title, concise purpose and create action (only for authorized platform authors).
- Search across name, description, key and approved tags.
- Filters appropriate to the asset type: category, industry, use case, status, compatibility, author and tags.
- Sort by name, recently updated, publication date and usage where reliable usage data exists.
- Card/list view where it improves scanning.
- Visual preview with desktop/tablet/mobile viewport controls.
- Details/inspector with summary, exact version, lifecycle state, dependencies, compatibility, usage and change history.
- Clear empty, loading, validation, deprecated, retired and incompatible states.
- Keyboard-operable navigation and controls; responsive behavior; inherited light/dark appearance.
- No dead controls or unsupported capabilities presented as available.

The shared experience must not erase differences in the underlying asset type. Each catalogue supplies its own typed metadata, editor, preview and validation summary.

### 4.2 Asset detail view

Every primary asset detail view should expose:

1. Overview: name, description, category, tags, owner, stable key and asset type.
2. Preview: rendered example and supported viewport sizes.
3. Configuration: human-readable schema-driven property/slot summary.
4. Composition: child assets and exact pinned versions, where applicable.
5. Dependencies: direct and transitive dependency information.
6. Compatibility: runtime, adapter, schema and package compatibility.
7. Versions: immutable published versions, draft version and version history.
8. Lifecycle: Draft, Submitted, Validated, Published, Deprecated or Retired, as applicable.
9. Validation: blocking errors, warnings and validation evidence.
10. Usage: references from published compositions only where authoritative usage data is available.

Never invent props, variants, export availability, usage counts, compatibility or publication state. Distinguish verified, planned, unavailable and not-yet-verified information.

## 5. Primary catalogue contracts and responsibilities

### 5.1 Elements Library

**Purpose:** Describe atomic, allow-listed UI component contracts that can be used in website composition.

Required catalogue information:

- Stable AssetId and AssetKey; immutable VersionId for each version.
- Display name, description, category, tags and preview metadata.
- Exact public export identifier and source-owned adapter identifier.
- Compatibility metadata and typed property schema.
- Supported slots only when the adapter actually exposes them.
- Required/optional properties, defaults, constraints and permitted tenant-editable fields.
- Accessibility semantics and content requirements.
- Responsive behavior only where supported by the component/adapter.
- Exact source/package compatibility.

Rules:

- Element definitions contain data, not React code, JSX, HTML, scripts, CSS or arbitrary expressions.
- Only explicit `@eaos/ui` root exports with reviewed adapters are eligible.
- A public package export does not automatically mean it is approved for website rendering.
- Admin-only controls and engine-integrated controls must not be exposed to public websites without explicit approval and an appropriate adapter.
- Semantic typography roles and approved design tokens govern text appearance.
- The existing 37-entry visual catalogue is the current Elements Library presentation baseline. Its inventory and readiness distinctions must be retained until individually reviewed.

### 5.2 Blocks Library

**Purpose:** Define reusable content/composition units that combine Elements and other permitted Blocks. Blocks must support industry-targeted variants—for example, a Retail Product Highlight, a Manufacturing Product Specification panel and an Education Course Highlight. These variants may share underlying Elements while differing in fields, slot composition, information hierarchy, actions and responsive behavior.

Examples: Hero Content, Image with Text, Feature Card, Testimonial Card, Pricing Card, FAQ Item, Statistics, Product Highlight, CTA.

A Block version declares:

- Stable identity and immutable version.
- Display metadata, category, tags and compatibility.
- Typed, ordered slots with stable slot IDs.
- Allowed child asset types and exact child AssetId/VersionId references.
- Required/optional slot rules and min/max cardinality.
- Approved layout/composition data.
- Property/content schema, defaults and constraints.
- Explicitly tenant-overridable properties.
- Responsive behavior and supported visual treatment/interaction references, where the contract allows them.
- Validation and preview metadata.

Rules:

- Multi-level nested Block composition is supported in v1.
- Direct and indirect cycles are rejected.
- Enforce the approved configurable maximum depth, hard ceiling, child count, expanded node count, dependency count, traversal work and manifest size limits.
- The approved Stage 2.16 starting policy is default depth 8 and hard ceiling 16; effective configured policy may be lower.
- Every child dependency pins an exact immutable VersionId.
- Repeated use of the same Block version in separate placements is valid and produces distinct instance identities.
- Canonical child structure is owned by the Block definition; tenant instances do not maintain a competing editable child-definition tree.
- Tenant overrides are partial, schema-validated and limited to explicitly overridable properties.
- Unknown properties, arbitrary children and dependency rewiring are rejected.

### 5.3 Sections Library

**Purpose:** Define reusable page-level regions composed from Blocks, with their own content, layout and responsive contract. Sections must support industry-targeted variants—for example, a Retail Product Discovery section, an Education Course Catalogue, a Hospitality Room Showcase and a Manufacturing Industries/Capabilities section.

Examples: Site Header, Hero Section, Features, Services, Product Showcase, Gallery, Testimonials, Pricing, FAQ, Contact and Footer.

A Section version declares:

- Stable identity and immutable version.
- Display metadata, category, governed industry profile applicability, use-case identifiers and compatibility.
- Ordered Block placements/slots and their exact version pins.
- Section-level content schema and defaults.
- Required/optional composition rules.
- Supported section-level Visual Treatment and Interaction Preset references, using the separately governed contracts.
- Responsive layout constraints and preview metadata.
- Tenant-editable content fields versus locked structural fields.
- Validation rules and accessibility expectations.

Rules:

- A Section is a page-level composition boundary, not a synonym for Block.
- Sections compose Blocks; they do not duplicate or redefine the internals of canonical Blocks.
- Tenant content editors may edit only fields explicitly declared content-editable. Layout, slot contracts and design structure remain protected.
- Section composition must be validated against the exact pinned Block versions.
- Existing legacy Section content and revision formats must remain readable during migration.

### 5.4 Page Templates Library

**Purpose:** Define a complete page starting point assembled from ordered Sections. Page Templates must support industry-specific page archetypes and variants—for example, a Retail Product Detail page, an Education Admissions page, a Healthcare Doctor/Appointment page and a Manufacturing Product/RFQ page.

Examples: Home, About, Contact, Product Listing, Product Detail, Service Listing, Service Detail, Blog Listing, Blog Detail, FAQ, Campaign Landing and custom pages.

A Page Template version declares:

- Stable identity and immutable version.
- Display metadata, page archetype, governed industry profile applicability, use-case identifiers and compatibility.
- Page-level metadata/SEO defaults and content schema.
- Ordered Section placements with exact Section AssetId/VersionId pins.
- Required and optional Sections; permitted repeated placements.
- Navigation/page-role hints where supported by the Website Template contract.
- Responsive and preview metadata.
- Explicitly editable content fields and protected structure.
- Dependency closure and validation metadata.

Rules:

- A Page Template is a reusable page composition, not a published tenant Page.
- Page instances created from a template belong to the tenant.
- The tenant can edit permitted content and approved composition choices without mutating the platform template.
- All Section dependencies must be compatible and pinned to exact versions.
- Page-level SEO fields are defaults/schema, not a promise that every SEO integration is already implemented.

### 5.5 Website Templates Library

**Purpose:** Package a coherent multi-page website starting point for an industry or business use case. Website Templates must provide industry-specific multi-page structures, navigation, page archetypes, content models and conversion journeys—not just alternate skins.

A Website Template version declares:

- Stable identity and immutable version.
- Primary governed industry profile, any additional validated profile applicability, business goals, target audience, description, use-case identifiers and preview imagery.
- Included Page Template dependencies with exact version pins.
- Site navigation and page hierarchy.
- Shared header/footer and site-wide Section choices, where supported.
- Theme, font, Visual Treatment and Interaction Preset references through their own governed catalogues.
- Site-wide content/settings schema and defaults.
- Required media/content placeholders and setup instructions.
- Responsive behavior, compatibility and full dependency closure.
- Validation evidence and lifecycle state.

Initial industry coverage uses the eight governed Studio profiles: Retail/Grocery, Education, Hospitality, Distributor/Stockist, Manufacturing, Corporate/Professional Services, SaaS/Technology and Non-profit/Community. Each profile supports multiple composition variants and page archetypes. Restaurant-specific experiences are represented within the Hospitality profile unless a separately governed profile is introduced. Additional verticals require their own content, conversion and compliance review; a palette change alone does not constitute an industry variant.

**Tenant installation/selection workflow:**

1. Tenant user browses compatible, Published Website Templates.
2. Tenant selects a template and reviews its included pages, features and required setup.
3. The platform validates compatibility and resolves the complete pinned dependency graph.
4. A tenant-owned Website and Page/Section composition is provisioned from the selected immutable template version.
5. Tenant-specific content and allowed settings are initialized without modifying canonical platform assets.
6. Tenant user edits content through the Simple Content Editor or authorized designer uses the Visual Builder.
7. Draft preview, revision and publication follow the existing Studio workflow.

The exact clone/instantiate persistence algorithm belongs to its implementation work package and must be reconciled with the current tenant composition and revision contracts. Do not implement a second website/content store.

## 5.6 Industry profiles and variant system

Industry specialization is a first-class classification and composition dimension for **Blocks, Sections, Page Templates and Website Templates**. It must be represented in catalogue metadata and validated composition contracts, not implemented as informal tags alone.

### 5.6.1 Industry profile registry

Use the established eight initial industry profiles:

1. Retail / Grocery — commerce discovery, product/category browsing, offers and purchase or enquiry journeys.
2. Education — institutional information, courses, admissions, faculty and student enquiries.
3. Hospitality — accommodation, facilities, experiences, galleries and booking journeys.
4. Distributor / Stockist — technical B2B catalogues, brands, territories, availability and quotation enquiries.
5. Manufacturing — engineering/product catalogues, specifications, industries served, certifications and RFQ journeys.
6. Corporate / Professional Services — services, expertise, people, case studies, credibility and consultation enquiries.
7. SaaS / Technology — product-led storytelling, features, integrations, pricing, demos and trials.
8. Non-profit / Community — mission, programmes, impact stories, beneficiaries, events, donations and volunteer engagement.

Industry profiles are governed identifiers with descriptions, business goals, content vocabulary, common page archetypes, common section/block needs and conversion goals. They are composition profiles, not fixed designs. Each profile supports multiple distinct templates and page archetypes.

### 5.6.2 Variant classification on each composition asset

Blocks, Sections, Page Templates and Website Templates must carry structured industry applicability metadata:

- `industryProfileIds`: one or more governed profile IDs the asset is designed for.
- `variantKey`: stable key identifying the variant within its canonical asset family.
- `variantLabel`: human-readable industry/use-case label.
- `variantKind`: `industry-specific`, `cross-industry` or `general-purpose`.
- `useCases`: governed business/use-case identifiers, not arbitrary executable behavior.
- `audience` and `businessGoals`: descriptive metadata where relevant.
- `contentSchema`: type-specific schema and terminology for the variant.
- `compositionContract`: ordered slots/children and exact immutable dependency references.
- `responsiveContract`: supported layout transformations and constraints.
- `compatibility`: runtime, schema and adapter compatibility.

The physical schema and exact field names must be reconciled with the existing Admin Experience asset document contracts before implementation. This logical contract does not authorize an independent metadata database or a parallel catalogue.

### 5.6.3 Variant identity, inheritance and reuse

- A variant is a separately identifiable, versioned canonical asset definition under the existing catalogue lifecycle; it is not a tenant override and not a mutable theme setting.
- A variant may share Elements and Blocks with other variants by referencing exact published versions.
- A cross-industry asset may declare applicability to multiple profiles when its content model and composition are genuinely suitable for each.
- Do not duplicate an asset solely to change colors, typography or surface styling; use the approved Theme and Visual Treatment systems for appearance-only differences.
- Create a distinct industry variant when information architecture, content schema, slot composition, terminology, interaction, conversion objective or responsive behavior materially differs.
- Do not use an inheritance/override chain that makes the resolved composition ambiguous. Any future base/derived asset mechanism must be explicitly specified, cycle-safe, version-pinned and deterministic. Until then, reuse is through explicit child dependencies and shared schemas/contracts, not implicit inheritance.
- Published variant versions are immutable and all dependencies are pinned by exact VersionId.
- Industry compatibility is not a substitute for technical runtime compatibility or permission checks.

### 5.6.4 Expected cross-library examples

| Industry | Block variant examples | Section variant examples | Page Template examples | Website Template examples |
|---|---|---|---|---|
| Retail / Grocery | Product Card, Offer Banner, Category Tile, Brand Highlight | Product Discovery, Categories, Offers, Best Sellers | Home, Category Listing, Product Detail, Store/Contact | Grocery/Retail storefront and catalogue |
| Education | Course Card, Faculty Profile, Admission CTA, Campus Highlight | Courses, Admissions, Faculty, Campus Life | Home, Courses, Admissions, Faculty, Contact | School, College or Training Institution |
| Hospitality | Room Card, Facility Highlight, Experience Card, Booking CTA | Rooms, Facilities, Gallery, Experiences | Home, Rooms, Facilities, Gallery, Booking | Hotel/Resort or Hospitality property |
| Distributor / Stockist | Brand Card, Technical Product Card, Territory Contact, RFQ CTA | Brands, Product Catalogue, Industries Served, Enquiry | Home, Brands, Product Catalogue, Product Detail, Enquiry | Distributor/Stockist B2B catalogue |
| Manufacturing | Specification Panel, Industry Application, Certification, RFQ CTA | Products, Industries, Capabilities, Certifications | Home, Products, Industries, About, Enquiry | Manufacturer/Engineering company |
| Corporate / Professional | Service Card, Team Profile, Case Study, Consultation CTA | Services, Expertise, Team, Case Studies | Home, Services, About, Team, Contact | Professional Services / Corporate |
| SaaS / Technology | Feature Card, Integration Logo, Pricing Tier, Demo CTA | Features, Integrations, Pricing, Customer Proof | Home, Product, Integrations, Pricing, Demo | SaaS Product Marketing |
| Non-profit / Community | Impact Metric, Programme Card, Beneficiary Story, Donation CTA | Mission, Programmes, Impact, Events, Get Involved | Home, About, Programmes, Impact, Donate | NGO / Community Organization |

These are examples of the required breadth, not a frozen list of every asset. Each industry may have multiple variants for different business models, audiences and conversion strategies.

### 5.6.5 Industry-aware discovery and validation

- Catalogue filters must support industry profile, use case, asset type, status and compatibility.
- Asset detail views must show the intended industry profiles and explain cross-industry applicability.
- Composition validation must check that selected variants are appropriate for the target Website Template/Page Template industry profile. A cross-industry/general-purpose asset is allowed when its declared contract supports the target context.
- Incompatible industry composition must produce a clear validation issue; the system must not silently substitute a different variant.
- A Website Template must declare its primary industry profile and may declare additional supported profiles only when the included pages, sections, blocks and content schemas have been validated for them.
- A Page Template must declare the profiles it supports; Section and Block variants must be compatible with those profiles or explicitly cross-industry/general-purpose.
- The UI may recommend compatible variants, but the server-side validator remains authoritative.

## 6. Supporting libraries and reference destinations

These are part of the wider Studio Library experience but are not substitutes for the five primary composition catalogues.

### 6.1 Foundations

A source-grounded reference destination for:

- Semantic color roles and design tokens.
- Semantic typography roles and base sizing.
- Spacing, sizing and layout tokens where they exist.
- Iconography conventions.
- Light/dark theme behavior.
- Accessibility foundations and responsive guidance.

Show actual implemented tokens separately from recommendations or planned foundations. Do not invent values or claim contrast compliance without evidence.

### 6.2 Patterns

Curated examples of composed UI and website experiences. Each pattern must identify:

- Purpose and appropriate use.
- Constituent public Elements/Blocks/Sections, where applicable.
- Interaction behavior.
- Responsive considerations.
- Accessibility considerations.
- Whether it is a verified reusable asset or an illustrative example.

A pattern is not automatically a new component export or a published Block.

### 6.3 Usage Guidelines

Document verified practices for:

- Selecting and composing Elements, Blocks and Sections.
- Designing page hierarchy and Website Templates.
- Form labels, help text and validation.
- Navigation, keyboard and interaction behavior.
- Responsive layout and content length.
- Typography, media and theme usage.
- Accessibility and publishing readiness.

Guidance must reflect actual APIs and approved standards; avoid unverified blanket guarantees.

### 6.4 API Reference

Generate or maintain the API Reference from verified public source contracts:

- Exact `@eaos/ui` public exports and subpath boundaries.
- Verified props, types, events and defaults.
- Element adapter identifiers and supported property schemas.
- Block/Section/Page/Website Template schema versions and contract references.
- Runtime compatibility and migration notes.

Clearly distinguish package exports, component types, hooks, providers, constants, internal modules and planned concepts. Never infer website-rendering eligibility from a root export alone.

### 6.5 Fonts, Themes, Visual Treatments and Interaction Presets

These supporting catalogues retain their own governance and contracts:

- Fonts: approved families, weights, styles, licensing, preview, fallbacks and loading/performance constraints.
- Themes: token-backed theme definitions and compatibility.
- Visual Treatments: token-backed appearance configurations, not arbitrary CSS.
- Interaction Presets: declarative allow-listed behavior, not executable JavaScript.

Composition assets may reference these only through exact, validated references permitted by their respective contracts. This master specification does not authorize changes to their existing infrastructure.

## 7. Shared metadata, versioning and lifecycle

### 7.1 Common metadata

Every canonical primary asset should expose, using the existing catalogue's actual fields where available:

- AssetId, AssetType, AssetKey and OwnerId.
- Name, description, category and tags.
- Immutable VersionId and semantic version.
- Document schema version.
- Runtime/package/adapter compatibility.
- Canonical document checksum.
- Lifecycle status and audit metadata.
- Dependency references and validation evidence.

Do not add redundant physical columns or duplicate catalogue infrastructure solely to match this logical list. Reconcile the logical contract with existing Admin Experience models and the approved Stage 2 specifications.

### 7.2 Lifecycle

Use the existing governed catalogue lifecycle:

`Draft → Submitted → Validated → Published → Deprecated → Retired`

The exact allowed transitions and separation-of-duties rules remain owned by the existing Admin Experience lifecycle service.

- Published versions are immutable.
- Editing a published asset creates a new draft version.
- New composition may select only compatible Published versions.
- Deprecated versions may remain pinned by existing published tenant revisions where policy permits; they are not selected for new composition unless an explicit compatibility policy permits it.
- Retired versions cannot be newly selected.
- Retirement must be blocked by active published references, pending publication reservations, stale/incomplete reconciliation or unresolved outbox evidence.
- Reference-aware retirement and publication reservations follow the approved Stage 2.16 protocol; no UI or API shortcut may bypass it.

### 7.3 Dependency graph

Dependency resolution must be deterministic and server-authoritative.

- Validate asset type, owner, exact AssetId/VersionId association, Published status and compatibility.
- Validate direct and transitive dependencies.
- Reject cycles and depth/size/resource-limit violations.
- Compute a deterministic dependency closure and canonical checksum.
- Keep placement identity in the render tree even when inventory deduplicates identical dependency versions.
- The UI displays dependencies and compatibility; it does not perform authoritative validation.

## 8. Preview and rendering requirements

The library must provide useful previews without introducing a second renderer.

- Preview uses the same source-owned allow-listed adapters and supported rendering contracts as the governed Studio runtime.
- Preview must identify whether it is package-backed, adapter-backed, static/illustrative or unavailable.
- Desktop/tablet/mobile previews must use the same composition data with explicit viewport dimensions.
- Light/dark preview follows the existing appearance inheritance and theme contracts.
- Preview data must be safe, deterministic and representative; no untrusted executable payload.
- Missing or incompatible dependencies show an explicit validation/fallback state, not a silently substituted latest version.
- Published runtime reads the immutable ContentRevision and normalized manifest; it must not resolve mutable latest catalogue state on every public request.

## 9. Authoring and permission model

Separate platform catalogue authoring from tenant website composition.

| Capability | EAOS platform library author | Tenant website designer | Tenant content editor |
|---|---:|---:|---:|
| Create/edit canonical asset drafts | Yes | No | No |
| Validate and publish canonical versions | Governed permission | No | No |
| Browse compatible published assets | Yes | Yes | Read-only as needed |
| Compose tenant website using approved assets | Preview/test only | Yes | No |
| Change tenant composition/layout | No tenant authority implied | Yes, within permissions | No |
| Edit schema-approved content values | No tenant authority implied | Yes | Yes |
| Change canonical dependencies or adapter binding | Governed platform permission | No | No |
| Publish tenant website | Separate tenant permission | As authorized | As authorized |

Exact role names and authorization policies remain owned by EAOS identity and tenant authorization. UI visibility is not an authorization boundary.

## 10. Tenant content editing boundary

The Simple Content Editor is a separate product experience from the Visual Builder.

- It consumes the same validated content schema and canonical tenant content/revision records.
- It presents schema-generated forms for editable text, rich text, links, images, videos, repeating records and other explicitly supported field types.
- It uses the existing EAOS Form and Navigation List View engines through supported contracts; do not fork or modify them.
- It does not expose Block/Section slot structure, layout, arbitrary style, treatment selection, adapter configuration or executable code.
- It saves drafts and uses the same preview, revision, authorization and publication pipeline as the Visual Builder.
- Media selection uses the existing tenant-authorized Media Library/Picker and stable media identities.

## 11. Quality, security and accessibility

Every asset type requires a type-specific validation profile in addition to common catalogue validation.

Required checks include:

- Strict schema and unknown-property rejection.
- Exact immutable dependency references.
- Owner/scope and runtime compatibility.
- Graph cycle/depth/expanded-node limits.
- Canonical checksum and deterministic manifest generation.
- Safe content and media references.
- No arbitrary code, HTML, script, import path, CSS injection or executable expressions.
- Accessibility semantics and content requirements for supported components.
- Responsive preview and published-renderer parity.
- Tenant isolation and permission checks.
- Lifecycle, concurrency and retirement race protection.
- Auditability and safe rollback/revision restoration.

Accessibility target remains WCAG 2.2 AA as a target subject to automated and manual verification; a passing automated scan is not certification.

## 12. Implementation roadmap and dependency gates

The work is sequenced so lower-level contracts are stable before higher-level templates depend on them.

| Work package | Deliverable | Depends on | Boundary |
|---|---|---|---|
| WP-2.9 | Complete Elements Library destinations: Foundations, Patterns, Guidelines, API Reference, navigation | Approved Elements presentation baseline | Dedicated frontend workspace only |
| WP-3.0 | Blocks Library UX and source-grounded catalogue integration | Element contracts and verified adapters | Library presentation/integration; backend changes only under existing Stage 2 authorization |
| WP-3.1 | Sections Library | Published Block contracts and preview | Library presentation/integration |
| WP-3.2 | Page Templates Library | Published Section contracts | Library presentation/integration |
| WP-3.3 | Website Templates Library and tenant selection/instantiation design | Page Templates, themes and website lifecycle contracts | Platform/tenant changes require applicable authorization and implementation plan |
| WP-3.4 | Library-to-Visual-Builder integration | Stable published asset contracts | No shared engine changes without explicit approval |
| WP-3.5 | Simple Content Editor integration | Validated content schemas and canonical revision workflow | Existing Form/List engines and tenant authorization preserved |

### 12.1 Required execution gates

Before each package:

1. Verify the current branch and HEAD; do not create or switch branches without explicit instruction.
2. Inspect the current implementation and governing specifications.
3. Produce a source-to-requirement inventory and identify missing contracts.
4. Confirm whether the package is presentation-only or requires platform/tenant backend work.
5. Obtain separate owner authorization where protected architecture, backend, registry, Visual Treatment, tenant runtime or shared engine boundaries are implicated.
6. Implement in small, reviewable commits on the authorized branch.
7. Add tests at the contract, UI, integration and browser layers appropriate to scope.
8. Report exact files, commits, tests, CI result and limitations.

### 12.2 WP-2.9 relationship

The existing `WP-2.9-library-areas-navigation.md` remains the detailed scope for the four Elements Library reference destinations. This master specification supplies the broader target architecture and subsequent library roadmap; it does not silently expand WP-2.9 into Blocks/Sections/Templates backend or runtime implementation.

## 13. Acceptance criteria for the complete Library

The complete Studio Library is accepted only when:

1. All five primary catalogues are discoverable through one consistent workspace.
2. Each catalogue has its own accurate type-specific schema, authoring, preview and validation behavior.
3. Elements are atomic allow-listed UI contracts; Blocks are reusable nested compositions; Sections are page-level regions; Page Templates compose Sections; Website Templates package multiple pages.
4. Blocks, Sections, Page Templates and Website Templates expose governed industry profiles and versioned industry-specific/cross-industry variants.
5. Industry variants materially adapt composition, content schema, terminology, information hierarchy, interaction or conversion goals where required; they are not merely color/theme duplicates.
6. Industry compatibility is validated across Website Template → Page Template → Section → Block → Element dependencies, with no silent variant substitution.
7. All published dependencies are exact immutable version references.
8. Dependency validation is deterministic, bounded, cycle-safe and server-authoritative.
9. Published versions are immutable and lifecycle transitions reuse the existing catalogue service.
10. Publication reservations, outbox, reconciliation and fail-closed retirement protections remain enforced.
11. Tenant installation creates tenant-owned composition without modifying canonical platform assets.
12. Preview and published output resolve the same validated definitions and revision manifest.
13. The Simple Content Editor edits permitted content only and shares the canonical revision/publishing pipeline.
14. Platform authoring and tenant permissions are enforced server-side.
15. Accessibility, responsive, security, performance and tenant-isolation evidence is recorded.
16. All five catalogues distinguish implemented, planned, unavailable and not-yet-verified capabilities accurately.
17. No protected EAOS architecture, shared engine, Admin Shell or Visual Treatment infrastructure is changed without separate approval.

## 14. Explicit non-goals

This master specification does not:

- Authorize immediate implementation of every listed work package.
- Claim that all five catalogues or their backend contracts already exist.
- Define new physical database tables or API routes without source reconciliation.
- Replace Stage 2.13–2.18 contracts or the existing Admin Experience catalogue.
- Authorize arbitrary HTML, CSS, JavaScript, JSX or generated executable components.
- Turn Patterns or Foundations into additional composition asset types.
- Change tenant hosting, domain resolution, media infrastructure or public website routing.
- Change shared EAOS engines or the Admin Shell.
- Treat a visual preview as proof of runtime compatibility or publication readiness.

## 15. Owner review requested

Please review and approve the following as the governing Studio Library direction:

- The five distinct primary catalogues and their responsibilities.
- The common Library navigation and shared catalogue experience.
- Supporting libraries and reference destinations.
- Exact-version composition and lifecycle rules.
- The staged implementation order WP-2.9 through WP-3.5.
- The explicit protection of existing EAOS architecture and shared engines.

Approval of this master specification establishes the product direction. Each work package still requires its own scope and implementation authorization wherever it crosses protected backend, runtime, registry, Visual Treatment or tenant boundaries.
