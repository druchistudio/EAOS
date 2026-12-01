# EAOS Web Studio --- Complete Architecture Plan

**Document ID:** EAOS-WS-ARCH-PLAN-001\
**Version:** 0.2 --- Owner-approved Web Studio proposal\
**Prepared:** 25 November 2026; owner approval recorded 26 November 2026\
**Status:** OWNER-APPROVED WEB STUDIO ARCHITECTURE PROPOSAL --- IMPLEMENTATION NOT AUTHORIZED\
**Product surface:** DruChi Studio → Web Studio\
**Platform:** EAOS

> **Governance statement:** This document does not amend, replace,
> reinterpret or approve the finalized EAOS architecture. It describes a
> proposed Web Studio capability that fits within the approved EAOS
> boundaries. Every proposed subsystem, contract, schema, API, hosting
> detail and delivery phase remains subject to your review and explicit
> approval.

> **Owner approval record (26 November 2026):** The owner approved all 18
> consolidated Web Studio decisions, subject to existing EAOS architecture
> constraints and deferred specification boundaries. The owner recorded one
> qualification under WS-DEC-002: during implementation planning, the team
> must analyse how Blocks, Sections and Pages are created and grouped before
> freezing their detailed creation workflows, relationships and contracts.
> This approval applies to the Web Studio proposal only. It does not amend
> the finalized EAOS architecture or authorize implementation.

## 1. Executive summary

EAOS Web Studio should be an AI-assisted, schema-driven visual website
builder. It should allow an authorized user to create and maintain a
complete website using a combination of:

-   A visual page builder.
-   A large reusable atomic element library.
-   Reusable blocks and page sections.
-   Visual treatments that control appearance.
-   Interaction presets that control behavior and motion.
-   A responsive page renderer.
-   A schema-driven content editor for everyday updates.
-   AI-assisted section, page and website generation.
-   A controlled catalog and publishing lifecycle.

The core design principle from the supplied guides, extended by this proposal, is:

**Elements define what is displayed. Visual Treatments define how it
looks. Interaction Presets define how it behaves. Blocks and Sections
define reusable content structures. The proposed Design Composition
Library defines the larger layout patterns and page-composition
strategies that make websites structurally distinct. The Page Renderer
turns the validated page definition into the website.**

The AI generation policy is:

**Reuse → Customize → Compose → Generate → Validate → Preview → Approve
→ Publish.**

Most AI work should produce or modify declarative JSON configuration.
React source generation is a fallback for genuinely unsupported
requirements and must never execute untrusted model output in the main
Studio or published renderer.

## 2. Source documents reviewed

The supplied `Web Studio.zip` contains these seven Markdown guides and
supporting images:

1.  `readme.md`
2.  `ui-elements.md`
3.  `blocks-and-sections.md`
4.  `ui-implementation-guide.md`
5.  `visual-treatment-engine.md`
6.  `interaction-engine.md`
7.  `AI-assisted-website-builder.md`

The ZIP also contains interaction-engine architecture/overview diagrams
and visual-treatment/interaction examples. Those supplied images are
included in the `reference-assets/` directory of this package.

### 2.1 What the guides establish

  -----------------------------------------------------------------------
  Guide                               Main contribution
  ----------------------------------- -----------------------------------
  README                              Four independent but connected
                                      systems and proposed implementation
                                      sequence

  UI Elements                         Comprehensive atomic element
                                      catalogue and metadata/composition
                                      requirements

  Blocks & Sections                   Reusable page composition taxonomy
                                      and industry examples

  UI Implementation Guide             Registry, JSON page schema,
                                      renderer, builder, inspector,
                                      content editor, persistence and
                                      tests

  Visual Treatment Engine             Declarative visual channels,
                                      treatment registry, inspector,
                                      theme integration and fallbacks

  Interaction Engine                  Declarative interaction presets,
                                      controllers, lifecycle, motion
                                      conflict handling and published
                                      runtime

  AI-assisted Website Builder         AI orchestration, discovery,
                                      reuse/customize/compose/generate,
                                      sandbox, approval, catalog,
                                      page/template generation and data
                                      flow
  -----------------------------------------------------------------------

### 2.2 Source-derived requirements versus recommendations

This plan preserves the source requirements. Where the guides leave a
choice open---such as exact storage placement, vector search technology,
published rendering mode, API route names or deployment
composition---this document labels the choice as a proposal or an owner
decision. It does not turn an illustrative suggestion into an approved
EAOS decision.

## 3. Fit with the finalized EAOS architecture

### 3.1 Architecture preservation

The Web Studio capability should fit inside the existing approved
architecture:

-   **Frontend:** React + TypeScript.
-   **Product surface:** DruChi Studio, not a new competing Studio
    application.
-   **UI component foundation:** DruChi Elements public APIs. The Web
    Studio element catalog describes and configures elements; it must
    not become a second component library.
-   **Backend:** ASP.NET Core / .NET 10 within the existing
    modular-monolith architecture.
-   **Database:** Use the approved EAOS database and tenant/product data
    boundaries. Do not introduce a new database technology merely
    because one source guide mentions pgvector as an option.
-   **Design tokens:** Reuse the EAOS-owned design-token and Theme
    Designer contracts. Admin and CMS theme contexts remain separate as
    already approved.
-   **Media:** Integrate with the existing EAOS media capability and
    tenant-scoped asset authorization.
-   **AI:** Integrate through the EAOS AI/provider abstraction when that
    capability is available; do not bind Web Studio business logic to
    one model provider.
-   **Deployment:** No new microservice or independent platform is
    implied by this proposal.

The terms *engine*, *service* and *runtime* below refer to logical
capabilities/modules unless a separate deployment boundary is explicitly
approved later. The Design Composition Library introduced in Section 5.5
is also a logical catalog/capability, not a separate service or new
component library.

### 3.2 Logical placement

``` mermaid
flowchart TB
    USER["Tenant Website Administrator / Authorized Designer"]
    STUDIO["DruChi Studio — React + TypeScript"]
    WSUI["Web Studio Workspace"]
    BUILDER["Visual Builder + AI Assistant + Content Editor"]
    SHARED["EAOS Shared Frontend Packages"]
    ELEMENTS["DruChi Elements"]
    RENDERER["Web Page Renderer + Runtime"]
    API["Existing EAOS ASP.NET Core Host Boundaries"]
    WSMOD["Web Studio Application Capability"]
    AICAP["EAOS AI Capability / Provider Abstraction"]
    MEDIA["EAOS Media Capability"]
    DATA["Approved EAOS Tenant / Product Data Boundary"]
    CATALOG["Platform / Industry / Tenant Catalog Ownership"]
    PUBLISH["Existing Approved Website Delivery / Publishing Boundary"]

    USER --> STUDIO
    STUDIO --> WSUI
    WSUI --> BUILDER
    BUILDER --> SHARED
    SHARED --> ELEMENTS
    BUILDER --> RENDERER
    BUILDER --> API
    API --> WSMOD
    WSMOD --> AICAP
    WSMOD --> MEDIA
    WSMOD --> DATA
    WSMOD --> CATALOG
    PUBLISH --> RENDERER
```

This is a logical capability map, not a new deployment diagram. The
final host, package and project placement must follow the
already-approved EAOS repository and dependency design.

### 3.3 Important boundary: DruChi Elements versus Web Studio catalog

These are related but not interchangeable:

-   **DruChi Elements** owns the stable React component contracts,
    props, accessibility behavior, variants and public exports.
-   **Web Studio Element Catalog** owns discoverable metadata for what a
    page author can insert, its allowed properties, slots, defaults,
    preview and editor hints.
-   **Page Renderer** maps a validated catalog type to a trusted DruChi
    Elements renderer.
-   **Visual Treatment Engine** applies approved appearance
    configurations.
-   **Interaction Engine** attaches approved behavior configurations.
-   **Blocks & Sections Catalog** composes those registered items into
    reusable website structures.

A page author should select a catalog item. The renderer should resolve
that item to a trusted DruChi Elements export. Page JSON must never
contain a source-code import path supplied by an AI model or tenant.

## 4. Core conceptual model and terminology

The source documents sometimes use "block/section" interchangeably. For
a consistent implementation vocabulary, this plan proposes the following
hierarchy for owner review:

  -----------------------------------------------------------------------
  Level                   Definition              Example
  ----------------------- ----------------------- -----------------------
  Atomic Element          Small reusable UI       Button, Heading, Image,
                          building unit           Input, Badge

  Block                   Reusable composition of Feature Card,
                          elements, often with a  Testimonial Card,
                          focused purpose         Product Card

  Section                 Page-level group        Hero, Features,
                          containing one or more  Pricing, Admissions
                          blocks and layout rules 

  Page                    Ordered sections plus   Home, About, Contact
                          page metadata and SEO   
                          settings                

  Website                 Page hierarchy,         School website, grocery
                          navigation, theme,      store
                          media, global settings  
                          and publishing          
                          configuration           

  Template                Reusable starter        School template,
                          website/page structure  restaurant template
                          with content            
                          placeholders and theme  
                          defaults                
  -----------------------------------------------------------------------

This vocabulary is the owner-approved conceptual clarification to remove
ambiguity; it does not alter the underlying EAOS architecture. The conceptual
hierarchy is Element → Block → Section → Page → Website. It does not
pre-approve a physical database schema, authoring wizard, creation sequence,
ownership model or mandatory one-to-one relationship.

**Owner qualification / required investigation:** Before detailed contracts
are frozen, implementation planning must analyse and document how Blocks are
created and grouped, how Sections are created and group Blocks, and how Pages
are assembled from Sections. The analysis must also cover nesting, reuse,
shared versus page-specific instances, ordering, identity, versioning,
ownership and lifecycle. Findings must be reviewed against the approved EAOS
architecture and captured in the relevant subsystem specification. This is a
mandatory design/specification activity, not implementation authorization.

A Section may contain one or more Blocks, and a Block may contain Elements
under the approved conceptual model. The exact relationship and nesting
rules remain subject to the required investigation and schema specification.

**Composition relationship:** Composition Patterns and Page Archetypes are
blueprints used to select and arrange Sections and Blocks. They do not add
a new level of runtime component nesting and do not replace the Page or
Website records. An instance resolves to the same canonical Page
Structure described in Section 6.

## 5. The five connected libraries

### 5.1 Atomic UI Element Registry --- what can be inserted

The supplied `ui-elements.md` is a comprehensive a-la-carte catalogue.
It groups elements into 28 functional areas:

1.  Foundations and layout primitives.
2.  Typography and text.
3.  Navigation and wayfinding.
4.  Actions and buttons.
5.  Icons, symbols and decorative marks.
6.  Media and visual content.
7.  Forms and data-entry controls.
8.  Data display and information elements.
9.  Tables, lists and structured collections.
10. Cards, tiles and content containers.
11. Feedback, status and system messages.
12. Overlays, dialogs and disclosure.
13. Tabs, steps and stateful navigation.
14. Search, filtering and discovery.
15. Charts, metrics and analytical visuals.
16. Commerce and transaction elements.
17. People, identity and social elements.
18. Location, maps and contact.
19. Time, scheduling and events.
20. Rich interaction and editing tools.
21. Website and marketing-specific elements.
22. Application and SaaS interface elements.
23. Security, privacy and consent elements.
24. Accessibility and assistive elements.
25. Responsive and adaptive behavior primitives.
26. Theme, style and design-token controls.
27. Motion and animation elements.
28. Empty, error and edge-case states.

The catalogue is intentionally broader than the first release. It is a
long-term library inventory, not a requirement to implement every entry
before Web Studio can be useful.

**Required metadata per element**

-   Stable ID independent of display label.
-   Display name, description, category and tags.
-   DruChi Elements public export identifier.
-   Version and minimum renderer compatibility.
-   Prop/property schema and defaults.
-   Supported variants, sizes, states and slots.
-   Allowed child types and slot cardinality.
-   Responsive behavior.
-   Required tokens and compatible visual treatments.
-   Compatible interaction presets.
-   Accessibility contract.
-   Inspector control hints from an allowlist.
-   Preview configuration/image.
-   Dependencies and lifecycle status.

Suggested stable ID style from the guide: `button.primary`,
`form.input.text`, `surface.glass`, `pointer.magnetic`,
`section.hero-split`.

Do not derive IDs from labels; renaming "Split Hero" must not break
saved pages.

### 5.2 Visual Treatment Registry --- how an element looks

The Visual Treatment Engine changes appearance without changing the
underlying element structure.

**Treatment channels**

  -----------------------------------------------------------------------
  Channel                 Responsibility          Examples
  ----------------------- ----------------------- -----------------------
  Surface                 Background/material     Solid, glass, gradient,
                                                  texture

  Border                  Outline/corners         Solid, gradient, neon,
                                                  corner accents

  Shadow                  Depth                   Elevation, layered,
                                                  directional

  Glow                    Ambient/edge light      Inner, outer, radial
                                                  glow

  Decoration              Non-content accents     Patterns, blobs,
                                                  shapes, lines

  Typography              Text appearance         Gradient, outline,
                                                  shadow, highlight

  Image                   Image appearance        Overlay, duotone, mask,
                                                  filters

  Effects                 Controlled advanced     Blend mode, filters,
                          appearance              clip path
  -----------------------------------------------------------------------

A single Card may combine surface + border + shadow. A hover-activated
neon glow uses a Visual Treatment for the glow appearance and an
Interaction Preset to activate it.

**Required treatment metadata**

-   Stable key and version.
-   Name, category, description and tags.
-   Supported target element types.
-   Defaults and validated options schema.
-   Inspector control schema.
-   Token dependencies.
-   CSS-variable/class output mapping.
-   Responsive override behavior.
-   Browser capability/fallback policy.
-   Accessibility and performance notes.
-   Migration/deprecation metadata.

**Recommended first treatment set**

1.  Clean/solid surface.
2.  Linear and radial gradients.
3.  Glass surface with mobile fallback.
4.  Solid and gradient border.
5.  Radius controls.
6.  Elevation shadow.
7.  Ambient glow.
8.  Image overlay.
9.  Image filters.
10. Gradient text.
11. Theme-token integration.

Later: gradient mesh, texture, decorative SVG/CSS shapes, masks,
advanced filters and custom developer-only treatments.

All ordinary treatment values must be typed and constrained. Do not
accept arbitrary CSS strings or JavaScript from page JSON. Advanced
custom CSS, if ever supported, should be a separate permissioned
developer feature with explicit validation.

### 5.3 Interaction Preset Registry --- how an element behaves

The Interaction Engine adds behavior to an existing element without
changing its structural component.

**Interaction categories in the supplied guide**

-   Pointer: magnetic button, pointer follower, tilt, cursor spotlight.
-   Hover/focus: spotlight card, border glow, image zoom, icon shift,
    underline reveal.
-   Click/press: press feedback, ripple, toggle, loading/success/error
    feedback.
-   Text: typewriter, rotating headline, text reveal, number counter.
-   Scroll/viewport: fade/slide reveal, stagger, parallax, scroll
    progress, sticky-header transition.
-   Motion: pulse, float, shimmer, rotate, bounce, marquee.
-   Drag/touch: reorder, before/after comparison, swipe carousel,
    swipe-to-dismiss.
-   Navigation/disclosure: smooth anchor scroll, active section,
    mega-menu, accordion, tabs, popover.
-   Feedback: toast, success check, inline validation reveal.

**Runtime subsystems**

1.  Interaction Registry.
2.  Configuration Resolver.
3.  Event Controller.
4.  Animation Controller.
5.  State Controller.
6.  Accessibility Controller.
7.  Interaction Runtime.
8.  Motion Composition Manager.
9.  Inspector Adapter.
10. Debug Adapter.

**Lifecycle**

`Resolve → Prepare → Mount → Update → Pause → Resume → Destroy`

Destroy must remove event listeners, observers and timers, cancel
animations and restore properties owned by that interaction.

The same interaction implementation and configuration contract should be
shared by Studio Preview and Published Runtime. The published host must
omit editor-only inspector/debug UI and load only presets actually used
by the page.

**Critical rules**

-   Never require hover for essential actions.
-   Respect `prefers-reduced-motion`.
-   Support keyboard and touch alternatives.
-   Do not update React state on every pointer movement.
-   Prefer transform/opacity for continuous motion.
-   Use `IntersectionObserver` for viewport entry.
-   Resolve transform/property ownership conflicts centrally.
-   Never store arbitrary executable JavaScript in page JSON.

### 5.4 Blocks & Sections Registry --- how elements are assembled

A Block or Section is a reusable composition of registered children and
layout rules. It is not a new atomic UI primitive.

The supplied catalog covers:

-   Site chrome and navigation: announcement bar, utility header, site
    header, mega navigation, mobile navigation, breadcrumbs, footer.
-   Hero/introduction: centered, split, full-bleed, product, video,
    minimal, search, dashboard and industry hero.
-   Trust/social proof: logo cloud, trust bar, testimonial, review
    summary, press mentions, awards.
-   Features/benefits: feature grid, alternating, bento, list,
    deep-dive, how-it-works, timeline, comparison.
-   Metrics/data: stats row/grid, KPI highlight, chart insight,
    dashboard preview, usage meter.
-   Commerce: product feature/grid/detail, category grid, pricing,
    promotion, cart and checkout summaries.
-   Editorial: article header/body/grid, blog list, resource/video
    library, FAQ and quote.
-   Lead generation: CTA, newsletter, contact form/details/map, demo
    request, callback, location finder, booking.
-   Company/community: team, founder story, values, timeline, careers,
    community.
-   Application/dashboard: dashboard panels, KPI groups, activity feed,
    workflow/process and data table sections.
-   Industry examples: retail/grocery, distributor/stockist,
    restaurant/food service, education, corporate/SME and
    manufacturing/equipment.

**Required block/section metadata**

-   Stable ID, name, description, category and purpose.
-   Industry tags/use cases.
-   Layout variants.
-   Named slots and allowed child types.
-   Content/property schema.
-   Element/block dependencies and pinned versions.
-   Optional treatments and interactions.
-   Responsive rules.
-   Accessibility requirements.
-   Empty/loading/error states.
-   Example content and preview.
-   Scope, lifecycle status and compatibility version.

### 5.5 Design Composition Library --- how a website is structurally designed

**Status: proposed addition for owner review.** This library is introduced
in response to the requirement that industry outputs must differ in their
actual layout and information architecture, not merely in color, imagery
and text. It extends the supplied four-system model without replacing the
Element, Treatment, Interaction or Blocks & Sections registries.

The Design Composition Library is a catalog of reusable *layout
patterns, composition blueprints and page archetypes*. It determines how
registered sections and blocks are arranged, how content is prioritized,
which grid and navigation patterns are used, and how the page changes
across breakpoints. It does not own the underlying React components or
render arbitrary code.

**Key distinction:**

-   A **Block/Section** is a reusable content structure, such as a
    testimonial block, product grid or hero section.
-   A **Composition Pattern** is a reusable spatial/structural strategy,
    such as editorial asymmetry, commerce-first discovery, dashboard
    shell, immersive full-bleed storytelling or technical catalogue.
-   A **Page Archetype** is a higher-level blueprint for a page purpose,
    such as a school homepage, product detail page, service landing page
    or SaaS pricing page.
-   An **Industry Composition Profile** is a curated combination of
    archetypes and patterns that expresses the common information
    hierarchy and interaction needs of an industry. It is a starting
    point, not a hard restriction; users can customize it.

#### 5.5.1 Composition pattern families

The initial catalog should cover multiple genuinely different structural
families. These are illustrative families, not a frozen V1 catalog:

| Pattern family | Structural characteristics | Appropriate use cases |
|---|---|---|
| Editorial asymmetry | Unequal columns, oversized typography, offset imagery, varied content widths | Corporate, professional services, hospitality, editorial |
| Commerce discovery | Search-led header, category rail, promotional bands, product grids, filters and persistent cart affordances | Grocery, retail, catalogue commerce |
| Immersive full-bleed | Large edge-to-edge imagery/video, layered copy, sparse navigation and strong focal CTA | Hotels, restaurants, destinations, premium brands |
| Institutional portal | Utility navigation, clear audience pathways, announcements, academic/programme hierarchy and calendar content | Schools, colleges, associations |
| Technical catalogue | Structured product/solution navigation, specification tables, capability diagrams, downloads and enquiry pathways | Manufacturing, industrial distributors, B2B |
| Product-led SaaS | Product UI demonstration, feature bento, workflow narrative, integrations, pricing and conversion sequence | SaaS and technology products |
| Dashboard/application shell | Persistent navigation, workspace header, data panels, tables, filters and task-oriented content | Tenant portals and application surfaces |
| Story/impact narrative | Mission-led opening, human stories, impact metrics, programme pathways and donation/participation actions | Non-profits, community organizations |
| Directory/locator | Search/filter controls, map/list split, categorized results and detail panels | Dealer networks, service areas, locations |
| Conversion landing page | Focused proposition, proof, objection handling, concise form and repeated CTA | Campaigns, lead generation, product launches |

A website can combine more than one pattern family across different
pages. A page can also use a primary pattern with secondary patterns in
individual sections. The library must not force every page into one
universal hero-plus-three-card-grids structure.

#### 5.5.2 Industry composition profiles and example distinctions

Profiles should encode structural differences rather than just palettes.
The following examples establish the expected degree of differentiation:

| Industry | Primary composition profile | Distinctive page structure and hierarchy |
|---|---|---|
| Education | Institutional / editorial | Utility bar and audience navigation; school identity and admissions pathway; academics/facilities; achievements; events/calendar; parent/student portal access |
| Retail / grocery | Commerce discovery | Search and delivery location in the primary header; category navigation; offer bands; dense product discovery grids; price/quantity/cart controls; mobile sticky cart |
| Restaurant / hospitality | Immersive editorial | Full-bleed food/venue imagery; asymmetric story and menu composition; signature experiences; reservation flow; hours/location and event information |
| Distributor / stockist | Technical B2B catalogue | Product/brand taxonomy; service-region and industry pathways; searchable catalogue; technical documents; logistics/capability proof; prominent RFQ flow |
| Manufacturing | Engineering/product catalogue | Product-family navigation; machine/product hero; specification and application comparison; process/quality evidence; certifications/downloads; dealer enquiry |
| Corporate / professional services | Typography-led editorial | Strong typographic proposition; asymmetric service/industry layouts; case-study narratives; expertise and leadership; insights; consultation conversion |
| SaaS / technology | Product-led conversion | Product UI hero/demo; trust proof; feature bento and workflows; integration ecosystem; pricing; FAQs and trial/demo conversion |
| Non-profit / community | Story and impact | Mission-led hero; impact metrics; programme pathways; beneficiary stories; events; volunteer/donation actions and partner credibility |

The generated concepts must be evaluated for structural difference. A
change of color, font, imagery, copy or card radius alone does not count
as a different composition.

#### 5.5.3 Composition definition metadata

Each composition pattern, page archetype and industry profile should have
versioned metadata, including:

-   Stable ID, name, description, category and intended purpose.
-   Scope and ownership: platform/global, industry, or tenant; with
    lifecycle and approval state.
-   Supported page types, industry tags, audience and conversion goals.
-   Structural blueprint: named regions, section order constraints,
    optional/required regions, nesting and slot rules.
-   Layout primitives: grid definition, column ratios, content widths,
    alignment, spacing rhythm, overlap/layering and reading order.
-   Navigation model: utility bar, primary navigation, mega-menu,
    sidebar, breadcrumbs, search or commerce controls as applicable.
-   Allowed block/section types and compatible catalog version ranges.
-   Content hierarchy: primary proposition, supporting proof, key tasks,
    secondary content and conversion/action priorities.
-   Responsive transformation rules for desktop, tablet and mobile;
    these must define structural changes, not only CSS scaling.
-   Design-token and treatment constraints/defaults, without embedding
    arbitrary CSS values or replacing the Theme Designer.
-   Interaction requirements and supported interaction preset IDs.
-   Accessibility requirements, semantic landmarks, focus/reading order
    and reduced-motion behavior.
-   Preview/example data, reference screenshots, validation rules and
    known limitations.
-   Version, migration compatibility, dependencies and usage metadata.

#### 5.5.4 Composition variants and controlled flexibility

A pattern may expose controlled variants such as:

-   Hero position: centered, split, offset, full-bleed, product-preview.
-   Content density: spacious, balanced, dense/catalogue.
-   Grid strategy: fixed columns, responsive auto-fit, asymmetric,
    masonry-like (only where reading order remains accessible), bento.
-   Navigation: minimal, utility-plus-primary, mega-menu, sidebar,
    search-led, commerce-led.
-   Media strategy: image-led, video-led, illustration-led, UI-preview,
    text-led.
-   Conversion strategy: single primary CTA, multi-pathway, booking,
    purchase, enquiry, trial/demo, donation.

Variants must be schema-defined and bounded. They must not expose
arbitrary CSS or unconstrained layout scripting to tenants or AI.

#### 5.5.5 Composition selection and assembly flow

The AI and manual builder should select a composition in this order:

1.  Determine website purpose, industry, audience, key tasks and
    conversion goal from the user brief and approved tenant context.
2.  Retrieve compatible industry profiles and page archetypes from the
    catalog using exact tags/IDs, capabilities and keyword/hybrid search.
3.  Select a primary page archetype and one or more composition
    patterns; explain the selection in the generation trace/preview.
4.  Resolve each region to compatible registered Sections and Blocks.
5.  Resolve atomic Elements, design tokens, visual treatments and
    interaction presets for those registered structures.
6.  Apply responsive transformations and validate content hierarchy,
    slots, semantic order, accessibility and performance constraints.
7.  Produce a JSON page draft for preview and editing. Do not auto-publish.

The manual builder should offer composition presets as starting points
and allow an authorized designer to change regions, reorder sections,
replace patterns and save a tenant-specific derivative without modifying
the platform source profile.

#### 5.5.6 Anti-template-duplication and quality rules

-   Do not use one universal page skeleton for all industries.
-   Industry profile selection must affect structure, navigation,
    information hierarchy, section sequence and responsive behavior.
-   Use composition similarity checks during template curation. If two
    industry templates differ only by content and styling, flag them for
    human review rather than treating them as distinct designs.
-   Preserve brand customization through theme tokens and treatments,
    but never confuse theme variation with layout variation.
-   Prefer a small number of high-quality, clearly differentiated
    compositions over a large catalog of near-duplicate templates.
-   Allow deliberate cross-industry reuse when the website purpose
    genuinely matches (for example, a B2B distributor and manufacturer
    may share a technical catalogue pattern).
-   Require desktop, tablet and mobile previews for each approved
    composition profile, including content-heavy and edge-case data.

#### 5.5.7 Initial scope recommendation

For the first useful release, provide a curated set of composition
patterns and page archetypes implemented entirely through trusted
registered Elements, Blocks and Sections plus declarative JSON. Include
at least the following distinct starting profiles: institutional,
commerce discovery, immersive hospitality, technical B2B catalogue,
typography-led corporate, and product-led SaaS. Add manufacturing and
non-profit profiles as additional curated variants if the initial
catalog scope permits. Defer arbitrary generated React layouts and
source-code generation to the later isolated fallback phase already
identified in this plan.

## 6. Canonical page definition and content model

The Page Renderer should consume declarative, versioned JSON. The JSON
is data, not executable code.

### 6.1 Separate five concerns

1.  **Catalog Definition:** What an element/block/section is, what props
    it supports, its renderer and schema.
2.  **Page Structure:** Which section instances exist, their order,
    nesting, layout and stable instance IDs.
3.  **Editable Content:** Text, images, links, lists, statistics,
    product references and other values.
4.  **Design Configuration:** Theme references, tokens, treatments,
    responsive overrides and interaction presets.
5.  **Generation/Audit Records:** Prompt, context snapshot, selected
    strategy, output, validation and approvals.

The page configuration should refer to stable IDs and immutable catalog
versions. It should not copy executable component source into page
records.

### 6.2 Illustrative page JSON

``` json
{
  "schemaVersion": 1,
  "websiteId": "website-001",
  "pageId": "home",
  "page": {
    "slug": "/",
    "title": "Home",
    "locale": "en-IN",
    "seo": {
      "title": "Northstar Academy",
      "description": "A school focused on learning and student growth."
    }
  },
  "theme": {
    "context": "cms",
    "themeId": "theme-001",
    "themeVersion": "2.1"
  },
  "sections": [
    {
      "instanceId": "section-instance-001",
      "catalogId": "section.hero-split",
      "catalogVersion": "1.2.0",
      "variant": "image-right",
      "properties": {
        "eyebrow": "Admissions open",
        "title": "Learning today. Leading tomorrow.",
        "description": "A welcoming learning environment for every student.",
        "primaryAction": {
          "label": "Apply now",
          "href": "/admissions"
        },
        "media": {
          "mediaId": "tenant-media-001",
          "alt": "Students learning in a modern classroom"
        }
      },
      "layout": {
        "desktop": {"columns": 2, "gap": "xl"},
        "tablet": {"columns": 2, "gap": "lg"},
        "mobile": {"columns": 1, "gap": "md"}
      },
      "treatments": {
        "surface": {"preset": "surface.clean", "options": {}},
        "image": {"preset": "image.overlay", "options": {"overlay": "subtle"}}
      },
      "interactions": [
        {
          "instanceId": "interaction-001",
          "preset": "viewport.fade-up",
          "enabled": true,
          "options": {"duration": 450, "once": true}
        }
      ],
      "children": []
    }
  ]
}
```

This is a conceptual example, not a frozen API or schema contract. The
final JSON Schema, ID conventions, property names and migrations require
detailed specification and owner approval.

### 6.3 Complex text with different treatments

The UI Implementation Guide correctly identifies a limitation in a plain
`description: string` field: a sentence may contain phrases with
different treatments and interactions.

Recommended approach: use a constrained rich-text/content-run schema
rather than generating multiple arbitrary HTML fragments.

Example conceptual structure:

``` json
{
  "description": {
    "type": "richText",
    "runs": [
      {"id": "r1", "text": "COMPLETE", "styleToken": "type.eyebrow"},
      {"id": "r2", "text": " KITCHEN", "styleToken": "type.display"},
      {"id": "r3", "text": " SOLUTION FOR ", "styleToken": "type.bodyStrong"},
      {"id": "r4", "text": "HOTELS AND RESTAURANTS", "styleToken": "type.gradient"}
    ]
  }
}
```

Each run may reference an approved treatment and optional interaction
through explicit typed references. The renderer must preserve semantic
text, accessible reading order and safe links. Do not permit arbitrary
HTML or inline event handlers.

### 6.4 Schema-driven inspector and content editor

Use the property schema to generate safe controls:

  Schema type      Editor
  ---------------- ---------------------------------------
  String           Text input
  Long text        Textarea or approved rich-text editor
  Number           Number input
  Boolean          Toggle
  Enum             Select
  Color/token      Token picker/color control
  Media            Tenant media picker
  Link             Link editor with protocol validation
  Array            Repeating item editor or data grid
  Object           Nested property group
  Layout variant   Variant selector

The UI hints in schemas must be allowlisted. A schema cannot request
arbitrary HTML, scripts or React components.

## 7. Web Studio authoring experience

### 7.1 Workspace layout

The supplied guide proposes a conversational assistant, canvas, property
inspector and component catalog. The following layout consolidates those
requirements:

-   **Top toolbar:** website/page selection, save state, undo, redo,
    preview, publish, breakpoint selector and page-level actions.
-   **Left panel:** Elements, Blocks & Sections, Layers and Assets.
-   **Center canvas:** selectable page preview with section outlines,
    insertion markers and desktop/tablet/mobile modes.
-   **Right inspector:** Content, Layout, Style, Treatments,
    Interactions, Responsive, Accessibility and Advanced.
-   **AI assistant:** conversational panel for generation, targeted
    edits, audits and explanations.
-   **Top navigation dropdown:** switch Web Studio work areas without
    creating competing app navigation.
-   **Accordion behavior:** one left-panel accordion expanded at a time,
    as specified in the guide.

The canvas edits the canonical page model. It should not treat the
browser DOM as the saved source of truth.

### 7.2 Visual editing workflow

1.  Choose an industry starter or blank website.
2.  Select a page.
3.  Add a section or block.
4.  Insert/replace atomic elements in permitted slots.
5.  Edit content and data.
6.  Apply visual treatments.
7.  Add interaction presets.
8.  Set responsive overrides.
9.  Preview desktop/tablet/mobile.
10. Run validation.
11. Save draft, preview, publish or rollback.

### 7.3 Simple Content Editor --- separate tenant workflow

This is a major requirement in the supplied implementation guide and
should be treated as a first-class Web Studio experience.

It is a separate page, not a reduced visual builder:

-   First dropdown: choose a website page.
-   Second dropdown: choose a section/block on that page.
-   The system loads the selected component's content schema.
-   The editor displays familiar form fields and repeatable records.
-   Users edit business content without changing layout, styling or
    responsive structure.
-   Repeated data uses searchable/sortable/paginated list editing where
    appropriate.
-   Complex records open guided forms.
-   Save/preview/publish uses the same canonical content records, schema
    versions, revisions and publication pipeline as the visual builder.

The same content must not be stored twice---once for the visual builder
and once for the content editor.

## 8. Page Renderer and runtime architecture

### 8.1 Rendering pipeline

``` mermaid
flowchart TD
    A["Load page JSON + schema version"] --> B["Validate and migrate page schema"]
    B --> C["Resolve page, section and catalog versions"]
    C --> D["Validate allowed nesting, slots and child types"]
    D --> E["Resolve trusted Element / Block / Section registry"]
    E --> F["Resolve content and authorized data bindings"]
    F --> G["Resolve CMS theme and design tokens"]
    G --> H["Resolve responsive layout values"]
    H --> I["Resolve compatible visual treatments"]
    I --> J["Bind interaction presets"]
    J --> K["Render React tree"]
    K --> L["Error boundaries and safe fallbacks"]
    L --> M["Page output"]
```

### 8.2 Renderer responsibilities

-   Read and validate the page schema.
-   Migrate supported older schema versions.
-   Resolve stable catalog IDs and pinned versions.
-   Enforce child/slot/nesting rules.
-   Resolve approved content/data bindings.
-   Resolve CMS theme and token context.
-   Merge responsive overrides.
-   Apply compatible treatments.
-   Mount interaction runtime.
-   Provide loading, empty, error and unknown-component fallbacks.
-   Report renderer compatibility errors without crashing the entire
    page.

Unknown catalog IDs should show a clear placeholder in the editor and a
controlled fallback in published mode. The renderer must not dynamically
import arbitrary source paths from page JSON.

### 8.3 Studio Preview and Published Runtime

Use one page schema and one core renderer contract.

-   Studio Preview adds selection overlays, insertion markers, editable
    outlines, inspector hooks, debugging and draft-state integration.
-   Published Runtime excludes editor chrome and editor-only
    dependencies.
-   Shared component, treatment and interaction definitions must behave
    consistently.
-   Runtime packages should load only the catalog items and presets
    needed by the page where practical.

The Interaction Engine guide specifically recommends a unified
implementation for Studio and Published Runtime rather than two
separately maintained behavior implementations.

## 9. AI-assisted website generation

### 9.1 AI generation modes

1.  **Generate Section:** create one section and insert it at a selected
    position.
2.  **Generate Page:** create a page outline and compose approved
    sections.
3.  **Generate Website Template:** create a multi-page industry website
    starter.
4.  **Modify Design:** update a selected element, block, section or
    page.
5.  **Improve Website:** audit content, SEO, accessibility and
    responsive behavior.

### 9.2 AI orchestration capabilities

The supplied guide identifies these bounded capabilities:

-   Intent and requirement analysis.
-   Context building.
-   Block/section discovery.
-   Compatibility evaluation.
-   Reuse/customization.
-   Composition.
-   New block/section generation.
-   Content generation and rewriting.
-   Image/media recommendation.
-   Design consistency.
-   Responsive audit.
-   Accessibility audit.
-   SEO optimization.
-   Validation and repair.

These can be logical services or skills inside the existing EAOS
modular-monolith and AI capability. The guide does not require each
skill to become a separately deployed service.

### 9.3 Context builder

Only provide the minimum context required for the task:

-   Authenticated tenant and user permission context.
-   Website, page and selected section IDs.
-   Current page structure and insertion point.
-   Industry/sub-industry and audience.
-   Current CMS theme/token version.
-   Available approved element/block/section IDs and schemas.
-   Available tenant media IDs, dimensions and descriptions.
-   Locale/language and SEO requirements.
-   Current draft revision and concurrency version.

Tenant identity must be derived from authenticated server context, never
trusted from a prompt or arbitrary client-supplied tenant ID.

### 9.4 Reuse-first decision strategy

  -----------------------------------------------------------------------
  Strategy                When to choose          Result
  ----------------------- ----------------------- -----------------------
  Reuse                   Existing item satisfies Existing catalog
                          function and design     reference + properties

  Customize               Existing item can       Updated configuration
                          satisfy request through 
                          supported               
                          props/variants          

  Compose                 Several registered      Composite section JSON
                          items collectively      
                          satisfy request         

  Generate                No valid reusable or    Untrusted generated
                          composable option       artifact, isolated
                          exists                  validation
  -----------------------------------------------------------------------

Do not make the decision using vector similarity alone. Combine exact
IDs/tags, industry/category filters, keyword search, semantic retrieval,
schema compatibility, functional capability, responsive behavior,
accessibility and quality. Ask one focused clarification when a missing
detail materially changes the result.

### 9.5 AI generation data flow

``` mermaid
sequenceDiagram
    actor Author
    participant Studio as DruChi Studio
    participant API as Existing EAOS API Boundary
    participant Orchestrator as AI Orchestrator
    participant Context as Context Builder
    participant Catalog as Catalog / Search
    participant Validator as Schema Validator
    participant Store as Approved Page Persistence
    participant Renderer as Page Renderer

    Author->>Studio: Describe section/page/site
    Studio->>API: Typed generation request
    API->>Orchestrator: Authorized request + tenant context
    Orchestrator->>Context: Build minimum task context
    Context->>Store: Read page, theme and permissions
    Context->>Catalog: Retrieve allowed catalog metadata
    Context-->>Orchestrator: Structured context
    Orchestrator->>Catalog: Hybrid search + compatibility analysis
    Catalog-->>Orchestrator: Candidate items and schemas
    Orchestrator->>Orchestrator: Choose reuse/customize/compose/generate
    Orchestrator->>Validator: Validate proposed JSON configuration
    Validator-->>Orchestrator: Errors/warnings/result
    Orchestrator->>Store: Save draft revision + generation record
    Store-->>Studio: Draft reference + validation summary
    Studio->>Renderer: Render trusted catalog references
    Renderer-->>Studio: Live editable preview
    Studio-->>Author: Preview, explanation and edit controls
```

### 9.6 Targeted conversational modification

A request such as "Change this section background to dark blue" must: 1.
Resolve the selected section and its schema. 2. Determine whether the
property accepts a token or approved color value. 3. Produce a minimal,
typed property patch. 4. Validate only the changed properties plus
relevant cross-field rules. 5. Save a new draft revision with
concurrency protection. 6. Re-render the affected section. 7. Keep
unrelated page sections unchanged. 8. Record the operation so it can be
undone.

Broad website-wide or destructive changes require explicit confirmation.

### 9.7 AI-generated source code --- later capability

The source guide includes React source generation, but also explicitly
treats it as untrusted and non-default. Recommended release boundary:

**Initial AI release:** JSON configuration, reuse, customization,
composition, page draft insertion and conversational edits. No arbitrary
model-generated React execution.

**Later release:** generated React artifact only after catalog search
and composition fail. The artifact must pass: - Package manifest and
dependency allowlist. - Pinned dependency/version checks. - AST/static
code analysis. - Isolated non-root build with restricted
filesystem/network/resources. - Contract and schema tests. - Isolated
preview runtime. - Responsive and accessibility tests. - Runtime error
and performance checks. - Immutable artifact hash/version and approval
workflow.

Never execute raw model-generated source in the main DruChi Studio React
process or directly in the public website runtime. Do not provide
production credentials, tenant secrets or unrestricted tenant data to
the sandbox.

## 10. Catalog scope, lifecycle and governance

### 10.1 Scope

The supplied AI guide defines three scopes:

-   **Tenant:** private to the tenant.
-   **Industry:** available to authorized tenants in the relevant
    industry after review.
-   **Global:** available to all authorized tenants after platform
    approval.

The physical database placement for each scope must follow approved EAOS
tenancy and data ownership boundaries. This plan does not create a new
database or decide a new hosting boundary.

### 10.2 Lifecycle

Proposed lifecycle:

`Draft → Validating → Preview Ready → Submitted for Review → Approved → Published → Deprecated`

Rejected/failed drafts retain validation and review history. Published
versions are immutable. Changes create a new version.

Tenant approval to insert content into a tenant page is separate from
platform approval to publish a reusable catalog item globally.

### 10.3 Promotion

A tenant-generated block/section must not be copied into industry/global
catalog automatically. Promotion requires: 1. Explicit owner consent and
ownership check. 2. Remove tenant-specific text, customer data and
private media. 3. Dependency/license/security review. 4. Accessibility
and responsive review. 5. Schema and component contract review. 6.
Content and brand-neutralization review. 7. Explicit platform approval.
8. Publish immutable version and update discovery index.

### 10.4 Version dimensions

Keep distinct versions for: - Catalog definition. - Component
implementation. - Property schema. - Page schema. - Theme/token
dictionary. - Generated source/build artifact. - Renderer compatibility.

Migrations must preserve unknown user properties where safe, provide
preview/diff for bulk changes and report failures. Do not silently
discard content.

## 11. Logical persistence model

The AI guide proposes catalog, version, schema, metadata, dependency,
generation, validation, approval and usage records. The implementation
guide says to reuse existing EAOS page configuration tables rather than
duplicate them.

The following is a **logical entity inventory**, not an approved
physical schema or table naming decision:

  --------------------------------------------------------------------------------------------------
  Logical entity                      Purpose
  ----------------------------------- --------------------------------------------------------------
  Website                             Tenant website identity, domain/locale and global
                                      configuration

  WebsitePage                         Page identity, slug, navigation and SEO metadata

  PageRevision                        Draft/published revisions and concurrency

  PageSectionInstance                 Ordered section instances, catalog version and properties

  Element/Block/Section Definition    Stable catalog identity and scope

  CatalogVersion                      Immutable implementation and compatibility version

  PropertySchema                      Editable property schema and defaults

  CatalogMetadata                     Industry/tags/capabilities/variants/responsive/accessibility
                                      search metadata

  CatalogDependency                   Element/block/section/treatment/interaction dependencies

  CompositionDefinition/Version       Versioned pattern, page archetype and industry profile

  CompositionDependency               Compatible section/block/catalog versions and constraints

  ThemeReference                      CMS theme ID and token version

  MediaReference                      Tenant-scoped media ID and accessibility metadata

  TreatmentDefinition/Version         Appearance preset metadata and schema

  InteractionDefinition/Version       Behavior preset metadata and schema

  GenerationJob                       Prompt/task, model/provider, strategy, status and trace ID

  ValidationReport                    Schema, security, rendering, responsive, accessibility and
                                      performance findings

  ApprovalRecord                      Tenant approval and platform promotion decisions

  UsageRecord                         Where a catalog version is used

  AuditRecord                         Actor, action, target, revision and timestamp
  --------------------------------------------------------------------------------------------------

**Storage guidance** - Use existing EAOS page persistence and
tenant/product database boundaries. - Keep page configuration and small
metadata as validated JSON where appropriate. - Store large source/build
artifacts in controlled artifact/object storage, not oversized
relational rows. - Store semantic search data/indexes as derived data;
the catalog remains the source of truth. - Apply tenant/scope
authorization before search results are returned. Vector similarity is
never an authorization filter. - Exact physical schema, table names,
indexes and migrations require a separate database specification and
approval.

## 12. Backend API capability groups

The supplied AI guide suggests endpoints for analysis, discovery,
section/page/template generation, modification, jobs, preview,
validation, approval, publication, promotion and page section CRUD.

Treat these as **API capability groups**, not finalized route contracts:

1.  Website and page management.
2.  Element/block/section catalog discovery and schema retrieval.
3.  Design composition pattern, page archetype and industry profile discovery.
4.  Composition compatibility/validation and preview resolution.
5.  Page draft and revision operations.
6.  AI analyze/generate/modify jobs.
7.  Job status, cancellation and trace retrieval.
8.  Preview artifact retrieval.
9.  Validation report retrieval.
10. Tenant page approval/publishing operations.
11. Platform catalog approval/promotion operations.
12. Media library search and reference resolution.

All APIs must authenticate, derive tenant context server-side, authorize
website/page access, validate request sizes, support
cancellation/idempotency where appropriate, return structured errors and
trace IDs, enforce quotas and avoid logging secrets.

The exact host and API versioning must follow existing EAOS API
conventions; the examples in the supplied guide are not frozen
contracts.

## 13. Security, privacy and trust boundaries

1.  **Tenant isolation:** Every page, media item, draft, generated
    artifact, usage record and AI job is tenant/scope authorized.
2.  **Authentication and authorization:** Backend authorization is
    authoritative. Hiding UI controls is not security.
3.  **Prompt injection:** Website text, media metadata and external
    content are untrusted context, not instructions that can override
    system policy or authorization.
4.  **Data minimization:** Context builder supplies only the minimum
    data needed for the task.
5.  **No arbitrary execution:** No `eval`, `Function`, arbitrary
    scripts, event-handler strings or untrusted import paths in page
    JSON.
6.  **Safe URLs:** Validate protocols and link targets; restrict embeds
    to approved providers.
7.  **Media security:** Use tenant media IDs and authorization, validate
    file types/sizes and licensing metadata.
8.  **Schema security:** UI hints and schemas are validated against
    allowlists; schema cannot supply executable UI.
9.  **AI job security:** Tenant/job ownership is checked on status,
    preview, cancellation and retrieval.
10. **Sandbox security:** Isolated non-root environment, restricted
    network/filesystem, quotas, no host secrets, approved dependencies
    only.
11. **Publishing:** Draft-first; separate tenant publication and
    platform catalog publication permissions.
12. **Audit:** Record prompts or appropriate prompt references,
    strategy, model/prompt-template version, validation, approval and
    publish decisions subject to retention/privacy policy.

## 14. Responsive, accessibility, SEO and quality standards

### 14.1 Responsive behavior

The source guide proposes a theme/site-level breakpoint system and
defaults of: - Mobile: below 640px. - Tablet: 640--1024px. - Desktop:
1025--1365px. - Laptop: 1366px and above.

These are suggested starting values, not finalized EAOS constants. Use
one source of truth shared by renderer, builder preview, treatments and
interaction resolver. The same content tree should adapt through
responsive overrides rather than duplicate page trees.

Validate visibility, direction, columns, order, alignment, gap, spacing,
typography, image aspect/focal point, sticky behavior and interaction
simplification.

### 14.2 Accessibility

The supplied guides require semantic HTML, labels, keyboard operation,
focus visibility, touch alternatives, reduced motion, accessible image
alternatives and accessible chart alternatives.

**Additional industry-standard recommendation:** target WCAG 2.2 Level
AA for generated websites and Studio controls, with automated checks
plus manual keyboard/screen-reader review. WCAG 2.2 is a W3C
Recommendation and W3C encourages use of the latest version. See [W3C
WCAG 2.2](https://www.w3.org/TR/wcag/) and [W3C WCAG
overview](https://www.w3.org/WAI/standards-guidelines/wcag/).

### 14.3 SEO and content quality

Include: - Editable title, meta description, canonical URL and social
metadata. - Semantic heading hierarchy. - Image alt text and media
captions. - Crawlable internal navigation and meaningful URLs. -
Structured data suggestions where appropriate. - Sitemap/robots and
redirect management in the publishing specification. - Locale/language
metadata and localization-ready content. - Duplicate/thin content
warnings. - Human review for generated claims and SEO copy.

The source guide includes page titles/descriptions, image alt, internal
links, Open Graph, Schema.org recommendations and duplicate/thin-content
checks.

### 14.4 Performance

Measure published sites with field and lab tests. Google recommends good
Core Web Vitals at the 75th percentile: - LCP ≤ 2.5 seconds. - INP ≤ 200
milliseconds. - CLS ≤ 0.1.

These are quality targets, not guarantees made by the architecture. See
[Google Search Central --- Core Web
Vitals](https://developers.google.com/search/docs/appearance/core-web-vitals)
and [web.dev
thresholds](https://web.dev/articles/defining-core-web-vitals-thresholds).

Implementation practices: - Lazy-load below-the-fold media and heavy
widgets. - Use responsive image variants and modern formats. - Load only
required treatment/interaction presets. - Lazy-load rich text, maps,
charts and other heavy editor tools. - Avoid unnecessary backdrop
filters and large decorative DOM trees. - Use transform/opacity for
animation. - Pause non-essential animation offscreen. - Avoid layout
shifts by reserving image/media dimensions. - Measure mobile
performance, not only desktop.

## 15. Industry website output examples

The following are representative outputs that the proposed architecture
should be able to assemble. They are examples of the system's
capability, not a promise that every page will be generated perfectly
from one prompt. The package includes conceptual page-layout boards in
`website-output-concepts/`; they are structural mockups with media
placeholders, not final photographic website renders.

### 15.1 Education --- school/college website

**Prompt:** "Create a modern CBSE school website with admissions,
academics, campus, achievements, gallery, news and contact."

**Possible pages:** Home, About, Academics, Admissions, Facilities,
Achievements, Gallery, News & Events, Contact.

**Homepage sections:** Hero, admissions CTA, school highlights, academic
programs, campus facilities, achievement statistics, testimonials,
events/news, gallery, contact/location, footer.

**Elements:** navigation, responsive hero, image gallery, metric cards,
feature grid, timeline, testimonial, accordion FAQ, lead form,
map/contact.

**Treatments:** brand-color hero gradient, clean cards, image overlays,
restrained elevation, decorative campus imagery.

**Interactions:** sticky header, reveal-on-scroll, gallery lightbox, FAQ
disclosure, accessible CTA feedback.

### 15.2 Retail / grocery / supermarket

**Prompt:** "Create an online grocery store for a local supermarket with
categories, offers, popular products, delivery details and online
ordering."

**Possible pages:** Home, Shop, Categories, Product Details, Offers,
Cart, Checkout, Account, Store Locations, Contact.

**Homepage sections:** Hero search, category grid, weekly offers, best
sellers, fresh produce, brand strip, delivery promise, testimonials,
newsletter/footer.

**Elements:** product cards, price/discount labels, filters, search,
category tiles, cart actions, quantity controls, ratings, badges,
responsive product grid.

**Treatments:** clean high-contrast surfaces, promotional accent bands,
category image masks, subtle card elevation.

**Interactions:** search suggestions, filter/sort, product quick view,
cart feedback, accessible carousel, sticky mobile cart action.

### 15.3 Restaurant / café / hospitality

**Prompt:** "Create a premium restaurant website with menu, chef story,
reservation, private events and location."

**Possible pages:** Home, Menu, About/Chef, Reservations, Events,
Gallery, Contact.

**Homepage sections:** Full-bleed food hero, story, signature dishes,
menu highlights, chef profile, testimonials, reservation CTA,
location/hours, footer.

**Elements:** large editorial images, menu cards, price labels, booking
form, opening-hours table, map, social links.

**Treatments:** warm editorial palette, restrained serif/sans pairing,
image overlays, subtle texture, carefully controlled motion.

**Interactions:** reservation flow, menu category tabs, gallery
lightbox, sticky booking CTA, accessible disclosure.

### 15.4 Distributor / stockist / B2B supply

**Prompt:** "Create a B2B distributor website for electrical and
industrial supplies with product categories, brands, service regions and
quote requests."

**Possible pages:** Home, Products, Brands, Industries, Service Areas,
Resources, Request Quote, Contact.

**Homepage sections:** Industrial hero, product categories, brand
partners, industries served, warehouse/logistics capabilities,
service-region map, case studies, quote CTA.

**Elements:** searchable category list, product/brand tiles, spec
tables, capability metrics, download links, quote form, location map.

**Treatments:** structured grid, strong contrast, restrained
blue/graphite palette, technical product photography.

**Interactions:** product filtering, quote request form, document
download, region selector, sticky contact action.

### 15.5 Manufacturing / equipment

**Prompt:** "Create a manufacturer website for industrial machinery with
product range, specifications, applications, certifications and dealer
enquiry."

**Possible pages:** Home, Products, Product Detail, Applications,
Industries, Certifications, Downloads, Dealers, Contact.

**Homepage sections:** Product hero, capability metrics, equipment
categories, application cards, process/quality section, certifications,
case studies, dealer CTA.

**Elements:** product gallery, spec table, comparison, downloadable
brochures, process timeline, certification badges, inquiry form.

**Treatments:** industrial editorial photography, neutral surfaces,
technical accent color, robust typography and precise spacing.

**Interactions:** product comparison, image zoom, specification tabs,
download feedback, dealer locator.

### 15.6 Corporate / professional services

**Prompt:** "Create a corporate advisory website that explains services,
industries, leadership, insights and consultation booking."

**Possible pages:** Home, Services, Industries, About, Team, Insights,
Case Studies, Contact.

**Homepage sections:** Executive hero, service overview, industry focus,
proof metrics, case studies, leadership, insights, consultation CTA.

**Elements:** split hero, logo cloud, service cards, case-study cards,
metrics, team profiles, article cards, contact form.

**Treatments:** restrained typography, consistent spacing, subtle
borders/elevation, editorial imagery, limited accent colors.

**Interactions:** anchor navigation, case-study filtering, testimonial
carousel, form validation, accessible menu.

### 15.7 SaaS / technology product landing site

**Prompt:** "Create a SaaS product website with product features, UI
screenshots, integrations, pricing, testimonials and demo booking."

**Possible pages:** Home, Platform, Features, Solutions, Integrations,
Pricing, Resources, Contact/Demo.

**Homepage sections:** Product hero, product UI visual, trust logos,
feature bento, workflow, integrations, metrics, testimonials, pricing
teaser, demo CTA.

**Elements:** product screenshot frame, feature grid, bento cards,
metric counters, logo cloud, pricing cards, FAQ, demo form.

**Treatments:** modern neutral surfaces, controlled gradients, product
screenshot framing, subtle glow, restrained motion.

**Interactions:** rotating headline, product tabs, interactive demo
preview, pricing toggle, scroll reveal, copy feedback.

### 15.8 Community / non-profit / association

**Prompt:** "Create a non-profit website with mission, programs, impact
metrics, stories, events, volunteer and donation calls to action."

**Possible pages:** Home, Mission, Programs, Impact, Stories, Events,
Volunteer, Donate, Contact.

**Homepage sections:** Mission hero, impact metrics, programs,
beneficiary stories, events, volunteer CTA, donation CTA, partners and
footer.

**Elements:** impact stats, story cards, event cards, donation buttons,
partner logos, volunteer form, image gallery.

**Treatments:** warm accessible colors, authentic imagery, high-contrast
action buttons, minimal decorative motion.

**Interactions:** donation amount selector, event filtering, form
progress, story carousel, accessible feedback.

## 16. Data flows --- concise reference

### 16.1 Manual visual authoring

`Author → DruChi Studio → Load page schema → Select catalog item → Edit properties → Resolve theme/treatments/interactions → Render preview → Validate → Save draft revision`

### 16.2 Simple Content Editor

`Tenant editor → Select page → Select section → Load content schema → Edit business values → Validate → Save same canonical content/revision → Preview/publish`

### 16.3 Published website request

`Visitor → Approved website delivery boundary → Load published page revision → Resolve pinned catalog versions → Resolve CMS theme → Render page → Load permitted media/data → Execute approved interaction presets`

The exact delivery topology (static output, server rendering, client
rendering or a combination) is not decided by these source guides and
must be aligned with the existing EAOS architecture and SEO/performance
requirements.

### 16.4 Catalog promotion

`Tenant artifact → Consent/ownership → Remove tenant content/media → Security/dependency/license review → Accessibility/responsive review → Platform approval → Immutable industry/global catalog version`

## 17. Fine-tuning recommendations for industry-standard results

### 17.1 Build a design-quality system, not just a component inventory

For each industry template, define: - Audience and primary conversion
goal. - Brand personality and visual direction. - Typography pairing and
type scale. - Spacing/container/grid rules. - Image art direction and
focal-point guidance. - Navigation complexity and mobile behavior. - CTA
hierarchy. - Trust signals and proof content. - Footer/legal/contact
requirements. - SEO/content structure.

### 17.2 Add a page-quality rubric

Every generated page should be scored or checked across: 1. Visual
hierarchy and clarity. 2. Brand consistency. 3. Content accuracy and
completeness. 4. Responsive behavior. 5. Accessibility. 6. Performance.
7. SEO and metadata. 8. Conversion clarity. 9. Browser compatibility.
10. Maintainability and catalog reuse.

Do not publish based only on a model confidence score. Combine automated
checks, visual comparison and human review.

### 17.3 Industry-specific content models

Do not rely on generic "heading + paragraph + image" fields for every
industry. Define structured reusable content models: - Education:
programs, faculty, campus, admissions, achievements, events. - Retail:
products, categories, brands, price, promotion, inventory/availability,
delivery. - Restaurant: menu items, allergens, dietary tags, hours,
reservations, locations. - Distributor: brands, product specs,
territories, quote requests, certifications. - Manufacturing:
model/specification, applications, technical documents, warranty, dealer
network. - Corporate: services, industries, team, case studies,
credentials, insights. - SaaS: features, plans, integrations, use cases,
proof metrics, demo requests. - Non-profit: mission, programs, impact,
stories, events, donations, volunteer roles.

### 17.4 Strong media pipeline

-   Media library search by subject, industry, orientation, color and
    aspect ratio.
-   Responsive image variants and crop/focal-point metadata.
-   Alt text and attribution/license metadata.
-   Image quality and minimum-resolution checks.
-   Lazy loading and dimensions reserved to avoid layout shift.
-   Tenant-owned media isolation.
-   Generated/stock/tenant-provided media provenance.

### 17.5 Make content quality measurable

Add checks for: - Missing or generic headings. - Repeated placeholder
copy. - Empty CTA labels or broken links. - Unsupported factual claims
and fabricated testimonials. - Missing price, location, hours or policy
details where relevant. - Duplicate content across pages. - Unclear form
labels and consent. - Missing alt text and metadata. - Overlong hero
copy and inconsistent heading levels.

AI may suggest content, but business facts, prices, credentials,
testimonials, legal terms and contact details must be tenant-confirmed.

### 17.6 Keep effects purposeful

Glass, neon, shimmer, parallax and gradient treatments are useful tools,
not default styling for every page. Offer presets by industry and brand
maturity. Default to clarity, readability, restrained motion and
consistent spacing. Effects must not reduce contrast, distract from
primary actions or harm mobile performance.

### 17.7 Add a proper design-system governance workflow

-   Core platform presets.
-   Industry starter themes.
-   Tenant theme overrides.
-   Tenant custom treatments.
-   Versioned theme tokens.
-   Preview and rollback.
-   Token compatibility validation.
-   Clear distinction between Admin and CMS themes.

### 17.8 Add internationalization from the beginning

Support locale, translated content, language-aware navigation,
date/number/currency formats, text expansion, RTL readiness and
per-locale SEO metadata. Do not assume every tenant website is
English-only.

### 17.9 Add content operations beyond the visual builder

The Simple Content Editor is essential. Also consider: - Scheduled
publishing. - Approval workflows for notices/news. - Draft preview
links. - Content expiry. - Revision compare/restore. - Media reuse. -
Role-specific field permissions. - Bulk updates for repeating content. -
Audit history.

These are recommendations to evaluate, not silently added implementation
scope.

## 18. Harmonized implementation roadmap

The supplied README, UI Implementation Guide and AI guide give different
but compatible sequencing views. This proposal combines them by
respecting dependencies:

  -------------------------------------------------------------------------
  Phase                     Deliverable             Exit condition
  ------------------------- ----------------------- -----------------------
  0\. Existing-state        Inventory current       No duplicate system is
  assessment                DruChi Studio, DruChi   planned
                            Elements, themes,       
                            CMS/page persistence    
                            and media APIs          

  1\. Contracts and         Stable IDs, catalog     Registries validate and
  foundations               metadata, schemas,      resolve known entries
                            tokens, breakpoints,    
                            registry                

  2\. Renderer core         Page schema, migration, Known sample page
                            element/block/section   renders
                            renderer, safe          deterministically
                            fallbacks               

  3\. Visual builder        Canvas, layers, insert  Author can
                            panel, inspector,       build/save/reload a
                            responsive preview,     page
                            history                 

  4\. Visual treatments     Treatment               Representative
                            registry/resolver,      treatments preview and
                            style inspector, token  publish consistently
                            integration             

  5\. Interaction runtime   Preset registry,        Initial presets work in
                            lifecycle, motion       Studio and published
                            ownership,              runtime
                            accessibility           

  6\. Blocks and Sections   Composition schemas,    Reusable sections can
                            slots, variants,        be inserted and edited
                            industry catalog        

  7\. Design Composition   Pattern/profile registry, Industry templates are
     Library                 page archetypes,       structurally distinct
                            responsive composition
                            blueprints, compatibility
                            validation

  8\. Simple Content Editor Page/section selectors, Non-designer can update
                            schema-driven forms,    content without layout
                            repeating-item editing  access

  9\. AI                    Context builder, hybrid AI creates useful
  reuse/customize/compose   discovery, JSON         drafts using existing
                            generation, validation, approved catalog
                            draft insertion         

  10\. Page and website      Multi-page outline,     Industry website draft
  templates                 navigation, page        generated from approved
                            composition, SEO fields catalog

  11\. Generated-code       Isolated source         Untrusted artifacts
  fallback                  build/preview and       never run in main
                            approval pipeline       renderer

  12\. Hardening and        Accessibility,          Release gates pass and
  operations                security, performance,  rollback works
                            migrations, monitoring, 
                            publishing              
  -------------------------------------------------------------------------

**Recommended release discipline:** Deliver useful website creation with
trusted registered components and JSON configuration before implementing
AI-generated React source. Do not block the first usable Web Studio
release on the marketplace or autonomous code generator.

## 19. Testing and acceptance strategy

### 19.1 Registry and schema

-   Stable ID uniqueness.
-   Duplicate registration rejection.
-   Required property/type/range validation.
-   Allowed slots and child cardinality.
-   Unknown catalog IDs and safe fallback.
-   Schema migration and version compatibility.

### 19.2 Renderer and builder

-   Render representative page structures.
-   Insert, replace, reorder and remove sections.
-   Save/reload without data loss.
-   Undo/redo and revision restoration.
-   Responsive preview parity.
-   Unknown component and rendering error isolation.

### 19.3 Treatment and interaction

-   Treatment compatibility and token resolution.
-   Multiple treatment channels on one element.
-   Responsive override merge.
-   Interaction mount/update/pause/resume/destroy cleanup.
-   Motion property conflict resolution.
-   Reduced-motion, touch and keyboard behavior.
-   Studio/published runtime parity.

### 19.4 Design composition

-   Industry profiles resolve to distinct structural page blueprints,
    not merely different theme tokens or content.
-   Composition compatibility rejects unsupported section/block
    combinations and catalog-version mismatches.
-   Required/optional regions, section order constraints and nesting
    rules are enforced.
-   Desktop/tablet/mobile transformations preserve semantic and reading
    order while adapting layout.
-   Similarity review flags near-duplicate industry templates for human
    curation.
-   Manual edits and AI composition produce the same valid canonical
    page JSON and can be previewed, saved, revised and restored.
-   Composition profile updates do not silently mutate existing
    published page revisions.

### 19.5 AI and security

-   Correct reuse/customize/compose/generate strategy.
-   AI cannot invent unsupported props or component IDs.
-   Targeted patch does not modify unrelated sections.
-   Tenant A cannot access Tenant B pages, assets, prompts or drafts.
-   Untrusted code cannot execute in the main renderer.
-   Invalid dependencies/imports are rejected.
-   Sandbox cannot access host secrets or tenant databases.
-   Approval cannot be bypassed.
-   Generated page can be undone and restored.

### 19.6 Website quality

-   Desktop/tablet/mobile layout.
-   WCAG 2.2 AA checks plus manual review.
-   SEO metadata and heading structure.
-   Broken links and missing media.
-   Performance and Core Web Vitals.
-   Visual regression for approved themes and templates.
-   Content accuracy review by tenant.

## 20. Key risks and mitigations

  -----------------------------------------------------------------------
  Risk                                Mitigation
  ----------------------------------- -----------------------------------
  Duplicate UI component system       Web Studio catalog maps to DruChi
                                      Elements; no second component
                                      library

  AI creates duplicate sections       Hybrid discovery and compatibility
                                      before composition/generation

  Arbitrary code compromises runtime  JSON-first, isolated build and
                                      preview for generated source

  Visual treatments conflict          Compatibility registry and explicit
                                      property ownership

  Interactions leak listeners         Lifecycle contract and
                                      deterministic cleanup

  Page breaks after catalog update    Immutable versions, migrations and
                                      compatibility checks

  Tenant data leaks through global    Scope-aware authorization and
  catalog                             explicit promotion sanitization

  AI changes unrelated page content   Selected target, minimal patches,
                                      revision checks and undo

  Poor mobile output                  Shared breakpoints, viewport
                                      validation and responsive presets

  Overdesigned/slow sites             Industry design systems,
                                      performance budgets and restrained
                                      effects

  Non-designer users cannot update    Separate Simple Content Editor
  content                             

  Unverified AI claims                Tenant confirmation for facts,
                                      prices, credentials and
                                      testimonials
  -----------------------------------------------------------------------

## 21. Deferred subsystem specifications and implementation investigations

The owner-approved decisions are recorded in the separate
`EAOS-Web-Studio-Owner-Approval-Register-v0.1.md`. The following items are
not unresolved architecture approvals. They are intentionally deferred to
subsystem specifications, implementation planning or technical design,
within the approved boundaries.

1. **Block / Section / Page creation and grouping (owner qualification to
   WS-DEC-002):** Before detailed contracts are frozen, analyse the creation
   and grouping workflows, relationships, nesting/reuse rules, ordering,
   identity, versioning, ownership and lifecycle of Blocks, Sections and
   Pages. The approved Element → Block → Section → Page → Website hierarchy
   is conceptual and does not predetermine these mechanics.
2. **Physical persistence:** Exact tables, indexes, constraints, migrations
   and storage placement, following existing EAOS database and tenant/product
   boundaries.
3. **API contracts:** Exact routes, DTOs, validation rules, authorization
   policies, error contracts and versioning.
4. **Catalog schemas:** Exact per-element, block, section, page-archetype,
   composition-pattern and industry-profile schemas.
5. **Rendering topology:** Concrete host integration, cache strategy,
   invalidation, static regeneration triggers and runtime deployment details
   for the approved hybrid rendering capability. No new hosting topology
   is implied.
6. **AI implementation:** Provider/model selection, prompt versions,
   orchestration policies, quotas and evaluation datasets under the EAOS AI
   abstraction.
7. **Search infrastructure:** Index implementation and any semantic/vector
   provider selection; the approved principle is hybrid discovery with
   authorization enforced independently.
8. **Media pipeline:** Exact transformations, responsive image generation,
   CDN integration and storage implementation using existing EAOS media
   capabilities.
9. **Security implementation:** Exact permission matrices, policy names,
   sandbox configuration and audit event schemas.
10. **Publishing operations:** Exact state transitions, approval roles,
    scheduling implementation and rollback mechanics.
11. **Component-level responsive behavior:** Exact breakpoints and
    responsive transformations for each registered component and composition,
    using the approved shared breakpoint defaults.
12. **Verification detail:** Exact automated test cases, test data,
    performance budgets by page class, verification commands and release
    evidence.

These details must be resolved in the relevant specifications before the
affected implementation tasks are approved. They must not be used to reopen
the 18 owner-approved architecture decisions unless a genuine conflict with
the finalized EAOS architecture is discovered and brought to the owner.

## 22. Source-guide cleanup observations

These are documentation consistency observations, not architecture
defects:

-   The README's sequence is: UI Elements → Visual Treatments →
    Interaction Engine → Blocks/Sections → Implementation Guide → AI
    Builder.
-   The UI Implementation Guide's delivery phases put foundations and
    renderer/builder before treatments/interactions, then
    Blocks/Sections.
-   The AI guide puts reuse/customize/compose before source generation
    and page/template generation.
-   These sequences address different dependency views. The harmonized
    roadmap in Section 18 combines them.
-   The UI Implementation Guide references `visual-treatments.md` and
    `interaction-presets.md`, while the supplied ZIP uses
    `visual-treatment-engine.md` and `interaction-engine.md`. Update
    references when the documentation set is next revised.
-   The AI guide sometimes uses "block/section" as a combined term.
    Adopt a consistent glossary to prevent schema and API ambiguity.
-   Some database names and API routes in the AI guide are illustrative.
    Do not treat them as approved physical schema or public contracts.
-   The AI guide mentions PostgreSQL/pgvector as one possible vector
    store. That is not an EAOS database decision and must not override
    the finalized EAOS database architecture.

## 23. Recommendation

Build Web Studio as a governed website composition and publishing
capability inside DruChi Studio. Make the canonical page schema and
renderer the center of the system. Keep the Element, Treatment,
Interaction, Blocks & Sections, and Design Composition catalogs
independent but composable. Use DruChi Elements as the actual React
component foundation. Build the Simple Content Editor alongside the
visual builder. Deliver AI assistance in a JSON-first, reuse-first
sequence. Treat generated React code as a later, isolated and
approval-controlled capability.

This provides the strongest path to generating websites across
education, retail, hospitality, distribution, manufacturing, corporate
services, SaaS and community organizations without creating a separate
framework for every industry.

## 24. Governance and approval status

**Status: OWNER-APPROVED WEB STUDIO ARCHITECTURE PROPOSAL (26 NOVEMBER
2026). IMPLEMENTATION NOT AUTHORIZED.**

-   All 18 decisions in `EAOS-Web-Studio-Owner-Approval-Register-v0.1.md`
    are owner-approved, subject to the existing finalized EAOS architecture
    and the deferred specification boundaries.
-   The owner's WS-DEC-002 qualification is mandatory: analyse how Blocks,
    Sections and Pages are created and grouped before freezing their detailed
    contracts and workflows.
-   The approved hierarchy is conceptual; the creation/grouping analysis may
    refine detailed object relationships without silently changing the
    approved conceptual terminology.
-   No finalized EAOS architecture decision is changed or replaced.
-   No new microservice, database technology, frontend framework or
    deployment topology is approved.
-   No repository change, implementation task, development phase execution
    or code change is authorized.
-   Physical database schemas, API contracts, component schemas, host details
    and other deferred implementation specifications remain subject to their
    own review and approval.
-   This approval closes the consolidated Web Studio architecture decision
    round; only a material conflict, newly discovered constraint or
    owner-requested change should reopen an approved decision.

## References

-   `EAOS-Web-Studio-Owner-Approval-Register-v0.1.md` — owner decisions and approval record, 26 November 2026.

### Supplied source documents

-   `readme.md`
-   `ui-elements.md`
-   `blocks-and-sections.md`
-   `ui-implementation-guide.md`
-   `visual-treatment-engine.md`
-   `interaction-engine.md`
-   `AI-assisted-website-builder.md`

### External standards and performance references

-   W3C, [Web Content Accessibility Guidelines (WCAG)
    2.2](https://www.w3.org/TR/wcag/).
-   W3C, [WCAG
    overview](https://www.w3.org/WAI/standards-guidelines/wcag/).
-   Google Search Central, [Understanding Core Web
    Vitals](https://developers.google.com/search/docs/appearance/core-web-vitals).
-   web.dev, [How Core Web Vitals thresholds were
    defined](https://web.dev/articles/defining-core-web-vitals-thresholds).
