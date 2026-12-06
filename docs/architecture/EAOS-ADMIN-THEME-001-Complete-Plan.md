# EAOS-ADMIN-THEME-001 --- Complete Admin Theme Designer

**Document ID:** EAOS-ADMIN-THEME-001\
**Version:** 1.3\
**Date:** 4 December 2026\
**Status:** Final implementation baseline --- Version 1.3; Stage 0 ready to begin\
**Project:** EAOS --- Enterprise Application Operating System\
**Primary UI:** DruChi Studio / Admin Theme Designer\
**Related foundation:** EAOS-DEV-003B design tokens and ThemeProvider;
DruChi Elements

------------------------------------------------------------------------

## 1. Purpose

Define the complete functional, visual, technical and governance plan
for the EAOS Admin Theme Designer.

The Theme Designer must allow authorized designers to create, customize,
preview, save, clone, publish, import and export themes. Themes provide
consistent colors, typography, navigation styling, component styling,
layout density, elevation, motion and accessibility behavior.

The Theme Designer establishes the standard theme contract consumed by
DruChi Elements and Admin applications. It must solve inconsistent
component styling where elements do not reliably follow the selected
theme's colors and typography.

This is a reference plan for subsequent specification and
implementation. It is not authorization to modify accepted contracts or
begin every implementation phase automatically.

## 2. Objectives

1.  Establish one versioned Theme Definition contract.
2.  Separate primitive design tokens from semantic tokens and component
    consumption.
3.  Provide five editable brand palettes with ten shades each.
4.  Provide configurable semantic colors, navigation, component,
    typography and layout settings.
5.  Support independently designed Light and Dark appearances.
6.  Support global EAOS themes and tenant-owned themes with strict
    authorization boundaries.
7.  Support tenant themes for Admin applications and tenant public
    websites/CMS where authorized.
8.  Provide live preview using real DruChi Elements and representative
    Admin pages.
9.  Ensure every DruChi Element consumes the shared theme and typography
    contracts.
10. Provide validation, accessibility checks, versioning, publishing and
    import/export.
11. Preserve the existing EAOS design-token and ThemeProvider
    architecture.

## 3. Governing architecture and locked decisions

### 3.1 Platform constraints

-   Backend: ASP.NET Core / .NET 10.
-   Frontend: React + TypeScript.
-   Desktop shell: Tauri 2.
-   Mobile shell: Tauri 2 with Capacitor.
-   Frontend workspace: pnpm.
-   Repository: one EAOS monorepo.
-   UI component system: DruChi Elements.
-   Theme authoring environment: DruChi Studio.

### 3.2 Existing approved design-token baseline

The following DEV-003B decisions remain the canonical starting values:

  Token        Approved baseline
  ------------ -------------------
  Primary      `#2563eb`
  Accent       `#14b8a6`
  Surface      `#ffffff`
  Background   `#f5f7fb`
  Radii        6px, 12px, 16px

The existing approved Admin and CMS theme contexts remain distinct.
Preserve the ThemeProvider resolver and explicit context behavior.

Theme definitions may configure semantic values, but must not silently
rewrite or replace the approved base design-token contract.

### 3.3 Three-layer architecture

1.  **Primitive design tokens:** Raw palette shades, spacing, typography
    primitives, radius, shadow and motion values.
2.  **Semantic tokens:** Roles such as primary, surface, background,
    navigation, card, status, focus and border.
3.  **Component consumption:** DruChi Elements consume semantic tokens
    and named typography roles.

Components must not hardcode theme colors, typography, radii, elevations
or motion values where shared tokens exist.

## 4. Theme Builder information architecture

Organize the Theme Designer into:

1.  Theme Management
2.  Brand Colors
3.  Semantic Colors
4.  Navigation
5.  Components
6.  Typography
7.  Layout & Density
8.  Visual Treatment
9.  Accessibility & Motion
10. Live Preview

  -----------------------------------------------------------------------
  Section                             Responsibility
  ----------------------------------- -----------------------------------
  Theme Management                    Saved themes, lifecycle, clone,
                                      delete, publish, import/export

  Brand Colors                        Five palettes, shade editor,
                                      white/black utility colors,
                                      regeneration

  Semantic Colors                     Base semantic roles and status
                                      colors

  Navigation                          Sidebar, top bar, right panel,
                                      selected menu, footer

  Components                          Cards, dialogs, controls, tables,
                                      borders, focus and elevation

  Typography                          Base typography scale and named
                                      typography roles

  Layout & Density                    Spacing, dimensions, density and
                                      layout measurements

  Visual Treatment                    Select and configure the existing
                                      reusable visual-treatment presets

  Accessibility & Motion              Contrast checks, focus indicators,
                                      reduced motion and durations

  Live Preview                        Real components and representative
                                      Admin layouts
  -----------------------------------------------------------------------

Use existing Studio design conventions and responsive behavior.

## 5. Theme Management and actions

### 5.1 Required actions

  -----------------------------------------------------------------------
  Action                              Required behavior
  ----------------------------------- -----------------------------------
  Save                                Save current changes as a draft

  Clone                               Duplicate a theme with a new
                                      identity and name

  Delete                              Delete an eligible theme after
                                      confirmation and reference checks

  Publish                             Validate and publish a new
                                      immutable version

  Export                              Export a complete theme definition

  Import                              Validate and import a theme
                                      definition

  Regenerate Brand Colors             Generate palette shades from
                                      selected base colors
  -----------------------------------------------------------------------

### 5.2 Recommended additional actions

-   **Preview:** Live preview using actual DruChi Elements.
-   **Reset:** Restore the current section or draft to its saved/default
    values.
-   **Archive:** Retire a published theme from new selection while
    retaining history.

Do not physically delete a theme version still referenced by an
application or publication assignment. Use archive/deprecation or
controlled reference migration.

### 5.3 Lifecycle

Recommended lifecycle:

`Draft → Validated → Published → Archived`

Rules:

-   Drafts are editable.
-   Validation produces deterministic diagnostics.
-   Blocking validation errors prevent publishing.
-   Published versions are immutable.
-   Editing a published theme creates a new draft/version.
-   Publishing a new version does not silently rewrite existing tenant
    customizations or pinned application selections.
-   Archive prevents new selection but preserves historical references
    and audit history.
-   Deletion is limited to eligible drafts or unreferenced records,
    subject to authorization and retention rules.

### 5.4 Clone behavior

-   A clone receives a new Theme ID.
-   Source Theme ID and source version may be retained as provenance.
-   Cloning a global theme into tenant scope creates a tenant-owned
    copy.
-   The tenant copy is independent; future changes to the global source
    do not silently alter it.
-   Clone all theme sections and versioned configuration, not just
    visible colors.

## 6. Brand Colors

### 6.1 Five palettes

Provide five independently managed palettes:

  Palette     Intended purpose
  ----------- --------------------------------------------
  Primary     Main brand identity and primary actions
  Secondary   Supporting brand identity
  Accent      Highlights and emphasis
  Neutral     Text, borders and neutral surfaces
  Custom      Additional brand color, designer-renamable

Each palette contains:

`50, 100, 200, 300, 400, 500, 600, 700, 800, 900`

Palette names may be configurable, but the five-palette structure and
shade keys should remain stable.

### 6.2 Shade editing

Every shade must support:

-   Color picker.
-   HEX input.
-   RGB input.
-   HSL input.
-   Copy value.
-   Reset shade.
-   Manual override indicator.
-   Contrast preview against white and black.
-   Generated versus manually edited indication.

Manual shade edits must be preserved during regeneration unless the
designer explicitly chooses to overwrite them.

### 6.3 Regeneration

Support:

1.  Regenerate all five palettes.
2.  Regenerate one selected palette.
3.  Regenerate selected shades.
4.  Preview generated values before applying.
5.  Preserve manual overrides by default.
6.  Offer explicit overwrite with confirmation.

Generated colors
are not automatically accessible; contrast validation remains
required.

**Mandatory regeneration impact analysis**

Regeneration is a theme-wide operation, not merely a palette preview.
Before generated shades can be applied, the Theme Designer must build a
complete impact report using the proposed palette values and every
semantic/component token that references them. It must evaluate both
Light and Dark appearances and all applicable DruChi Elements.

The analysis must:

1. Resolve every semantic token reference affected by the changed shades.
2. Evaluate all foreground/background pairs and relevant state pairs:
   default, hover, active/pressed, focus, selected, disabled, loading,
   read-only, error, success and warning where applicable.
3. Evaluate buttons and every variant; inputs and validation states;
   cards; dialogs/popups; tabs; dropdowns; badges; alerts; tables and
   selected/alternate/hover rows; sidebar; top bar; right panel and its
   tab states; footer; tooltips; overlays and focus indicators.
4. Include treatment overlays, translucency, gradients and other effects
   when the shared Visual Treatment renderer can materially alter the
   rendered foreground/background contrast. Use rendered/composited
   colors where computable; otherwise report the pair as requiring visual
   verification rather than claiming it passed.
5. Check normal text (4.5:1), large text (3:1), and meaningful UI
   boundaries/indicators (3:1 where applicable), using WCAG 2.2 AA.
6. Identify affected components, token paths, measured ratios, target
   ratios, pass/fail status and recommended corrective mappings.
7. Compare the proposed values with the currently applied theme and
   report newly introduced failures as well as existing failures.

Show the impact report before applying regenerated shades. The user may
return to editing, adjust mappings/shades and re-run analysis. Applying
shades must retain the report with the draft validation state. Re-run the
same analysis after application and on every subsequent relevant color,
semantic mapping, component-state or Visual Treatment change, and again
before publishing. A palette-generation action must never silently
change semantic/component colors to force a pass. The user explicitly
chooses any suggested correction. Blocking versus warning behavior
follows the validation policy in Section 18; contrast failures remain
visible and auditable even when a policy permits publishing with a
warning.

### 6.4 White and black utility colors

White (`#ffffff`) and black (`#000000`) are global utility colors
outside the five palettes. They may be selected for semantic
foreground/background roles and component configuration. They are not
additional palettes and are not included in the ten-shade structure.

## 7. Semantic Colors

Semantic roles reference primitive palette shades or explicit utility
colors.

### 7.1 Base semantic roles

  Role         Tokens
  ------------ ---------------------------------
  Primary      Primary, Primary Foreground
  Secondary    Secondary, Secondary Foreground
  Accent       Accent, Accent Foreground
  Surface      Surface, Surface Foreground
  Background   Background, Foreground

The designer selects the palette shade or explicit color used by each
semantic token.

Example mappings only:

-   Primary → Primary palette 600.
-   Primary Foreground → White.
-   Secondary → Secondary palette 500.
-   Accent → Accent palette 500.
-   Background → Neutral palette 50.
-   Foreground → Neutral palette 900.

### 7.2 Semantic status colors

Provide Success, Warning, Error/Danger and Info. Each group includes:

-   Background
-   Foreground
-   Border

An icon color may be exposed where there is a genuine need; otherwise it
inherits foreground.

Status tokens must be used consistently by alerts, badges, validation
messages, notifications and status indicators.

### 7.3 Additional shared semantic tokens

Provide or reserve:

-   Muted Background
-   Muted Foreground
-   Border
-   Subtle Border
-   Ring / Focus Ring
-   Disabled Foreground
-   Placeholder Foreground
-   Overlay / Scrim
-   Selection Background
-   Selection Foreground

Avoid redundant aliases with identical meanings. Maintain one
authoritative token per semantic role.

## 8. Navigation customization

Provide independent configuration for:

1.  Left Sidebar
2.  Top Bar
3.  Right Info Panel
4.  Footer Bar
5.  Navigation items and selected menu

### 8.1 Sidebar

Configurable properties:

-   Background Color
-   Foreground Color
-   Border Color
-   Divider Color
-   Icon Color
-   Muted Text Color
-   Hover Background and Foreground
-   Selected Background and Foreground
-   Selected Border Color
-   Selected Border Position
-   Selected Border Thickness
-   Selected Border Radius
-   Navigation Typography Role
-   Navigation Group Typography Role

Selected border position: None, All, Left, Top, Right, Bottom.

### 8.2 Top Bar

Configurable properties:

-   Background Color
-   Foreground Color
-   Border Color
-   Icon Color
-   Muted Text Color
-   Hover Background and Foreground
-   Selected Background and Foreground
-   Selected Border Color
-   Selected Border Position
-   Selected Border Thickness
-   Selected Border Radius
-   Application Name Typography Role
-   Top Bar Control Typography Role

### 8.3 Right Info Panel

The right panel must have three independently configurable groups.

**A. Panel container** - Background Color - Foreground Color - Border
Color - Muted Text Color - Icon Color - Panel Title Typography Role

**B. Tab bar** - Background Color - Foreground Color - Border Color -
Unselected Tab Foreground - Hover Background - Hover Foreground - Tab
Typography Role

**C. Selected tab** - Background Color - Foreground Color - Border
Color - Indicator Color - Indicator Position: None, Bottom, Top, Left,
Right - Border Radius - Focus Ring

The selected tab must not be forced to share the overall panel
background/foreground.

### 8.4 Footer bar

Configurable properties:

-   Background Color
-   Foreground Color
-   Muted Text Color
-   Icon Color
-   Border Color
-   Footer Status Typography Role

### 8.5 Navigation state system

All navigation surfaces support Default, Hover, Active/Pressed, Focus,
Selected and Disabled states.

## 9. Component customization

### 9.1 Card

-   Card Background
-   Card Foreground
-   Card Border
-   Card Radius
-   Card Title Typography
-   Card Description Typography
-   Card Elevation

### 9.2 Dialog, popup and confirmation title bar

-   Title Bar Background
-   Title Bar Foreground
-   Title Bar Border
-   Title Bar Typography
-   Dialog Surface
-   Dialog Foreground
-   Dialog Border
-   Dialog Elevation

### 9.3 Muted and shared surfaces

-   Muted Background
-   Muted Foreground
-   Border Color
-   Subtle Border Color
-   Ring Color
-   Focus Ring Width
-   Focus Ring Offset

### 9.4 Controls

-   Control Radius
-   Input Background
-   Input Foreground
-   Input Border
-   Input Focus Border
-   Placeholder Foreground
-   Disabled Background
-   Disabled Foreground
-   Validation Error Border
-   Validation Success Border

### 9.5 Tables and data grids

-   Header Background
-   Header Foreground
-   Row Background
-   Alternate Row Background
-   Hover Row Background
-   Selected Row Background
-   Grid Border
-   Table Header Typography
-   Table Cell Typography
-   Table Density

### 9.6 Buttons

Support Primary, Secondary, Outline, Ghost and Destructive variants.

Each variant consumes semantic tokens and supports Default, Hover,
Active, Focus, Disabled and Loading states. Avoid independent arbitrary
color settings for every button instance.

### 9.7 Density

Provide Compact, Comfortable and Spacious. Density maps to centralized
spacing and component-size tokens and consistently affects controls,
cards, tables, navigation and common layout gaps.

### 9.8 Elevation

Provide Flat, Soft, Raised and Floating. Each preset maps to actual
shadow/elevation tokens.

### 9.9 Radius scale

Provide None, XS, SM, MD, LG, XL and Full. Preserve the approved
baseline radii and map the scale to concrete values.

### 9.10 Visual Treatment presets

The Admin template already has a Visual Treatment capability implemented
in the preceding Admin-template task. EAOS-ADMIN-THEME-001 must include
and integrate that capability; it must not replace it with a new,
incompatible treatment system.

The existing implementation provides:

-   Twelve selectable visual-treatment presets. The implemented preset
    catalogue/registry is the authoritative source for their exact IDs,
    names, descriptions and supported configuration. Do not recreate,
    rename or infer preset identities in the Theme Designer.
-   A shared treatment schema and renderer used by the Studio and Admin
    experiences. Preserve that shared contract and rendering behavior.
-   Presets that can be applied, edited and reused. Applying a preset
    establishes its treatment configuration; subsequent supported edits
    are retained as the active treatment configuration.
-   Separate Studio and Admin browser persistence. Shared schema and
    renderer do not mean shared browser storage or shared active
    selections.

The recorded Admin configuration examples are:

| Configuration | Treatment | Appearance |
|---|---|---|
| Admin Configuration A | `Enterprise Minimal` | Not specified in the recorded configuration |
| Admin Configuration B | `Midnight Glow` | Dark |

Admin Configuration B (`Midnight Glow`, Dark) was saved as the active
Admin treatment. Its recorded persistence key is
`eaos.admin.visualTreatment.v1`. Do not modify the separate Studio store,
Theme Designer token store or Admin layout store when integrating this
feature. Preserve the existing storage boundaries and migration
behavior.

**Relationship to the Theme Definition**

Visual Treatment is a distinct presentation layer from primitive brand
palettes, semantic color tokens, typography roles, density, elevation
and motion settings. A treatment preset may compose supported surface
appearance properties such as translucency, blur, gradients, borders,
highlights, overlays, texture, shadows or glow where those properties
are part of the existing treatment schema. It must not become an
independent source of truth for semantic meaning, accessibility state,
content typography or business behavior.

The Theme Definition must reference the treatment by its stable preset
identity and preserve the validated treatment configuration supported
by the shared schema. Conceptually:

```text
VisualTreatment
  PresetId
  PresetVersion (when supported by the existing schema)
  Configuration (validated shared treatment-schema payload)
```

Do not invent a parallel treatment schema or duplicate the renderer.
During Stage 0, inspect the implemented preset registry, schema,
renderer, Admin persistence key and Studio/Admin storage adapters. Record
the exact twelve preset IDs/names and their supported properties in the
implementation inventory from source code. Stage 1 must then define how
the existing treatment contract is referenced by a versioned Theme
Definition without breaking existing saved Admin or Studio settings.

**Resolution and precedence**

-   The selected theme supplies the Visual Treatment reference and
    configuration for the relevant Admin context.
-   The existing treatment renderer remains responsible for rendering
    the selected treatment.
-   Semantic tokens remain authoritative for meaning (for example,
    success, warning, error, focus and disabled states). A treatment
    must not make these states ambiguous or inaccessible.
-   Explicit component semantic-token and accessibility requirements
    take precedence over decorative treatment effects.
-   The treatment must degrade safely when an effect is unsupported or
    reduced by user/device capability; content and interaction remain
    usable.
-   Switching themes or presets must not mutate the source preset
    definition or another browser store.
-   Existing saved Admin selection must be migrated or adopted without
    losing the active `Midnight Glow` / Dark configuration.

**Theme Designer experience**

Provide a Visual Treatment section that:

1. Lists the twelve existing presets from the implemented registry.
2. Shows a preview using the actual shared renderer.
3. Applies a selected preset to the current theme draft.
4. Exposes only the editable properties declared by that preset's
   existing schema.
5. Supports reset-to-preset-default without changing the preset
   catalogue itself.
6. Saves the treatment reference/configuration with the theme draft
   and includes it in versioned publish, import and export operations.
7. Shows the active preset and appearance in preview.
8. Preserves separate Admin and Studio persistence boundaries.

The Theme Designer must not assume all twelve presets expose identical
controls. Render controls from the existing schema and reject unknown
or unsupported properties.

**Live preset catalogue synchronization**

The preset registry is dynamic and authoritative. The twelve presets
listed above describe the current implemented catalogue, not a permanent
hard-coded limit. If an authorized user or EAOS platform administrator
adds, updates, deprecates or removes a Visual Treatment preset through
the supported preset-management mechanism, the Admin Theme Designer
must reflect the registry change without requiring a Theme Designer
code release or a manually maintained duplicate list.

Requirements:

- Load preset entries and their stable IDs, display names, descriptions,
  versions, availability/status and schema descriptors from the
  authoritative registry/catalogue at runtime.
- Refresh or invalidate the catalogue using the registry's supported
  change/version mechanism. The UI must not rely on a compile-time list
  of twelve names or IDs.
- Newly published/available compatible presets appear in the Admin
  Theme Designer and are selectable according to authorization and
  applicability. Draft, unauthorized or incompatible presets must not
  appear as selectable runtime choices.
- Updated preset definitions must be version-aware. Existing theme
  drafts and published themes retain the exact preset version and
  validated configuration they reference unless the owner explicitly
  migrates them.
- Deprecation/removal prevents new selection where appropriate but does
  not break existing themes. Preserve the referenced version or provide
  a deterministic compatibility/migration path; show an actionable
  diagnostic if the referenced preset can no longer be resolved.
- A newly added preset's editable controls are generated from its
  registered schema. Do not add preset-specific controls or duplicate
  preset definitions in the Theme Designer.
- Registry refresh must not overwrite the user's current draft
  configuration or active Admin/Studio selections.
- Audit catalogue changes and validate publisher permissions. Tenant
  users may select only presets made available to their authorized
  scope; only authorized EAOS platform users may publish platform-wide
  presets.
- Keep the existing shared renderer and separate Admin/Studio storage
  boundaries. Registry synchronization does not merge their stores.

## 10. Typography

Typography Scale and Layout Typography are separate systems.

### 10.1 Typography Scale

Provide a continuous slider instead of predefined device-size or named
scale presets.

| Setting | Value |
|---|---:|
| Minimum | `0.6` |
| Maximum | `3.0` |
| Increment | `0.1` |
| Default / Reset | `1.0` |
| Number of selectable values | 25 |

The selected value is a global typography multiplier for the Admin
layout. Display the current numeric value beside the slider (for example,
`1.0x`) and allow keyboard operation and accessible value announcements.

**Font-size calculation**

`Effective font size = Layout Typography base font size × Typography Scale`

Every named Layout Typography role retains its own configured base font
size. The global multiplier is applied to that role when resolved for
rendering. A scale of `1.0` preserves the role's configured base size.

**Typography-only scope**

The multiplier must affect typography, not general layout geometry. It
must not unintentionally scale spacing, widths, heights, padding,
margin, borders, radii, icons, control dimensions or other non-text
measurements. Do not implement this by changing the document root font
size if that would also scale `rem`-based layout dimensions. Do not use
browser zoom, CSS `zoom` or transforms.

Use dedicated resolved typography tokens/CSS custom properties (or an
equivalent typed token-resolution mechanism) so the multiplier is
applied only to font-size values. Unitless line-height should preserve
its ratio to the effective font size; if line-height is stored as a
length, resolve it consistently with the scaled font size. Font weight,
font family, letter spacing and text transform remain independently
configured; letter spacing must not be multiplied unless a separately
specified typography rule requires it.

At low values, show a readability warning where configured roles fall
below the supported minimum. At high values, validate wrapping,
clipping, overflow and responsive layout. Warnings must not silently
change the selected multiplier or the designer's configured role sizes.

### 10.2 Layout Typography

Each role supports:

-   Font Family
-   Font Size: `xs`, `sm`, `md`, `lg`, `xl`, `xxl`
-   Font Weight
-   Line Height
-   Letter Spacing
-   Text Transform: None, Uppercase, Lowercase, Capitalize
-   Optional Italic

Use approved font-family stacks with fallbacks.

### 10.3 Required typography roles

  Role                       Purpose
  -------------------------- ----------------------------------------
  Application Name Text      Application/workspace name in top bar
  Page Header Text           Page title
  Page Description Text      Description below page title
  Section Header Text        Group/section title
  Section Description Text   Supporting section description
  Panel Title Text           Dialog, popup and panel title
  Primary Content Text       Main content and general controls
  Secondary Content Text     IDs and supporting content
  Card Title Text            Card heading
  Card Description Text      Card supporting description
  Navigation Text            Sidebar navigation labels
  Navigation Group Text      Sidebar group headings
  Breadcrumb Text            Breadcrumb labels
  Tab Text                   Tab labels
  Button Text                Button captions
  Form Label Text            Form field labels
  Input Text                 Input values
  Placeholder Text           Input placeholders
  Helper Text                Form hints and validation descriptions
  Table Header Text          Table column headings
  Table Cell Text            Table data
  Badge Text                 Status badge labels
  Caption Text               Small supporting information
  Footer Status Text         Footer labels
  Tooltip Text               Tooltip content

### 10.4 Application page mapping example

  UI element                                    Typography role
  --------------------------------------------- --------------------------
  Applications                                  Page Header Text
  Create an application product definition...   Page Description Text
  Saved drafts                                  Section Header Text
  Open a draft from EAOS.Host                   Section Description Text
  DruChi Academy                                Primary Content Text
  druchi-academy                                Secondary Content Text
  New application definition                    Section Header Text
  Product definition, not a tenant instance     Section Description Text
  Fields                                        Primary Content Text
  Button captions                               Button Text
  Form field labels                             Form Label Text
  Form field values                             Input Text

### 10.5 Typography inheritance

-   Button Text may default to Primary Content Text but remains a
    dedicated role.
-   Navigation Text is explicit.
-   Form labels and input values use different roles.
-   Table headers and cells use different roles.
-   Missing roles use a deterministic fallback hierarchy, not arbitrary
    browser defaults.

## 11. Layout & Density

### 11.1 Spacing scale

Provide a centralized spacing scale, for example:

`0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 16`

Map values to the project's spacing unit. Do not create per-component
arbitrary spacing scales.

### 11.2 Layout dimensions

Consider configurable values for:

-   Top Bar Height
-   Sidebar Width
-   Collapsed Sidebar Width
-   Right Panel Width
-   Footer Height
-   Standard Control Height
-   Button Height
-   Input Height
-   Common Content Padding

Dimensions require sensible bounds and responsive behavior.

### 11.3 Responsive behavior

-   Use layout breakpoints consistent with the existing application.
-   Sidebar may collapse or become a drawer on smaller screens.
-   Right panel may become an overlay/drawer on smaller screens.
-   Content must not overflow horizontally.
-   Fixed regions must not overlap content.
-   Theme settings must not assume a desktop-only viewport.

## 12. Motion and duration

### 12.1 Motion presets

Provide Reduced, Snappy, Smooth and Dramatic. Each preset maps to
concrete transition behavior, easing and duration defaults.

### 12.2 Duration controls

Expose numeric duration settings for Sidebar, Right Panel and Dropdown.
Set sensible minimum and maximum values and store durations in a defined
unit, preferably milliseconds.

### 12.3 Reduced motion

-   Respect operating-system `prefers-reduced-motion`.
-   Reduced mode minimizes nonessential transitions.
-   Motion must not block access to controls.
-   Keyboard behavior must not depend on animation.

## 13. Light and Dark theme design

### 13.1 Design mode

Provide a Theme Appearance Mode selector in the Theme Builder: Light or
Dark. It determines which appearance definition is being edited.

### 13.2 Independent semantic mappings

Light and Dark appearances have independent semantic mappings. Do not
mechanically invert Light to generate Dark.

Both appearances may reuse brand palette primitives, but semantic
assignments may differ.

### 13.3 Theme selection filtering

-   Runtime Light mode displays only Light themes.
-   Runtime Dark mode displays only Dark themes.
-   Do not offer incompatible appearances in the selection list.

### 13.4 Design mode versus runtime preference

Keep separate:

-   **Theme Design Mode:** Light or Dark; determines which appearance
    the designer edits.
-   **Runtime Appearance Preference:** Light, Dark or System; determines
    which appearance is applied.

System follows the operating-system preference and resolves to Light or
Dark.

### 13.5 Theme family

Recommended optional feature: a Theme Family groups Light and Dark
definitions under one brand identity. Each appearance remains
independently editable and versioned. If family support is deferred,
separate Light and Dark theme definitions must still work correctly.

## 14. Ownership, publishing scope and applicability

Ownership, publication scope and applicable UI context are separate
properties.

### 14.1 Ownership types

-   EAOS
-   Tenant

### 14.2 Publishing scopes

-   Global
-   Tenant

**EAOS global themes** - Created and managed by authenticated EAOS
platform users with the required permission. - Published global themes
are available to all tenants as selectable themes. - Tenant users cannot
edit the original global theme. - Tenants may clone a global theme into
their own tenant scope. - A tenant clone is independent of future
changes to its source.

**Tenant themes** - Created and managed by authenticated users belonging
to that tenant with the required permission. - Published tenant themes
are available only within that tenant. - They are not visible to or
editable by other tenants. - They may be assigned to that tenant's Admin
application and/or public CMS website according to applicability and
authorization. - Tenant users cannot publish global themes.

### 14.3 Applicability contexts

At minimum:

-   Admin
-   CMS / Public Site

Applicability does not change ownership or publishing scope.

A tenant's published CMS theme can be publicly rendered by that tenant's
website, but management and ownership remain tenant-scoped.

Public delivery exposes only the published presentation configuration
required for rendering, never drafts or administrative management data.

### 14.4 Authorization matrix

  -----------------------------------------------------------------------
  Operation               EAOS platform user      Tenant user
  ----------------------- ----------------------- -----------------------
  Create global theme     With platform           Not allowed
                          permission              

  Publish global theme    With platform           Not allowed
                          permission              

  Edit global source      With platform           Not allowed
                          permission              

  Select global theme     Platform configuration  Allowed

  Clone global theme      Allowed                 Allowed

  Create tenant theme     Where authorized        Own tenant, with
                                                  permission

  Publish tenant theme    Where authorized        Own tenant, with
                                                  permission

  Edit another tenant     Restricted              Not allowed
  theme                                           

  Publish tenant CMS      Where authorized        Own tenant, with
  theme                                           permission
  -----------------------------------------------------------------------

### 14.5 Security requirements

-   Validate ownership server-side.
-   Derive tenant context from trusted authenticated server context.
-   Do not trust browser-supplied tenant or owner IDs.
-   Enforce tenant isolation for every read/write operation.
-   Prevent cross-tenant modification and enumeration.
-   Published versions are immutable.
-   Audit publish, archive and ownership-sensitive actions.
-   Public CMS delivery returns published, applicable configuration
    only.
-   Never expose drafts through public endpoints.

## 15. Theme Definition --- conceptual structure

The following is conceptual, not a requirement to create these exact
classes or tables without implementation design review.

``` text
ThemeDefinition
│
├── Identity
│   ├── ThemeId
│   ├── ThemeName
│   ├── ThemeVersion
│   └── ThemeFamilyId (optional)
│
├── Ownership
│   ├── OwnerType: EAOS | Tenant
│   └── OwnerId
│
├── Publishing
│   ├── Scope: Global | Tenant
│   ├── Status: Draft | Validated | Published | Archived
│   ├── PublishedVersion
│   └── PublicationAudit
│
├── Applicability
│   └── Admin | CMS/PublicSite
│
├── Appearance
│   └── Light | Dark
│
├── BrandPalettes
│   ├── Primary
│   ├── Secondary
│   ├── Accent
│   ├── Neutral
│   └── Custom
│
├── SemanticColors
│   ├── BaseRoles
│   ├── StatusRoles
│   └── SharedRoles
│
├── Navigation
│   ├── Sidebar
│   ├── TopBar
│   ├── RightPanel
│   │   ├── Container
│   │   ├── TabBar
│   │   └── SelectedTab
│   └── Footer
│
├── Components
├── VisualTreatment
│   ├── PresetId
│   ├── PresetVersion (if supported)
│   └── Configuration (existing shared schema)
├── Typography
│   ├── BaseScale
│   └── RoleDefinitions
│
├── Layout
│   ├── Spacing
│   ├── Dimensions
│   └── Density
│
├── Elevation
├── Motion
└── Accessibility
```

Implementation must define stable identity, schema versioning,
compatibility rules, defaults, validation and serialization. Reconcile
the conceptual structure with existing EAOS contracts before
implementation.

### 15.1 Complete default-value policy and initial Admin profile

Every editable property in the Theme Designer must have a deterministic
initial value. A newly created theme must be fully populated from the
versioned **EAOS Admin Default Theme Profile**; no editable field may
start as an unexplained blank, `null`, `undefined` or browser-dependent
value. The user may change any permitted value to suit their
requirements.

Defaults are real saved draft values, not merely placeholders in form
controls. Reset restores the applicable profile default. If a property
supports inheritance, its default must identify the exact inherited
semantic token/role; inheritance must not be ambiguous. The profile is
versioned so a future platform-default change does not silently rewrite
existing drafts or published themes. New themes use the current profile;
existing themes retain their saved values unless explicitly migrated.

The following is the required initial default profile. Values are
implementation defaults and may be revised only through an approved
profile/specification change. Existing accepted DEV-003B canonical
values remain unchanged.

**A. Brand palette defaults**

Use these ten-shade initial palettes (keys are exact and ordered):

| Shade | Primary | Secondary | Accent | Neutral | Custom |
|---|---|---|---|---|---|
| 50 | `#eff6ff` | `#f5f3ff` | `#f0fdfa` | `#f8fafc` | `#fff7ed` |
| 100 | `#dbeafe` | `#ede9fe` | `#ccfbf1` | `#f1f5f9` | `#ffedd5` |
| 200 | `#bfdbfe` | `#ddd6fe` | `#99f6e4` | `#e2e8f0` | `#fed7aa` |
| 300 | `#93c5fd` | `#c4b5fd` | `#5eead4` | `#cbd5e1` | `#fdba74` |
| 400 | `#60a5fa` | `#a78bfa` | `#2dd4bf` | `#94a3b8` | `#fb923c` |
| 500 | `#3b82f6` | `#8b5cf6` | `#14b8a6` | `#64748b` | `#f97316` |
| 600 | `#2563eb` | `#7c3aed` | `#0d9488` | `#475569` | `#ea580c` |
| 700 | `#1d4ed8` | `#6d28d9` | `#0f766e` | `#334155` | `#c2410c` |
| 800 | `#1e40af` | `#5b21b6` | `#115e59` | `#1e293b` | `#9a3412` |
| 900 | `#1e3a8a` | `#4c1d95` | `#134e4a` | `#0f172a` | `#7c2d12` |

The Primary 600 (`#2563eb`), Accent 500 (`#14b8a6`), Surface
(`#ffffff`) and Background (`#f5f7fb`) preserve the accepted DEV-003B
baseline. White and Black utility colors default to `#ffffff` and
`#000000`. Custom palette display name defaults to `Custom`.

**B. Semantic color defaults**

| Semantic token | Default mapping/value |
|---|---|
| Primary | Primary 600 (`#2563eb`) |
| Primary Foreground | White (`#ffffff`) |
| Secondary | Secondary 600 (`#7c3aed`) |
| Secondary Foreground | White (`#ffffff`) |
| Accent | Accent 500 (`#14b8a6`) |
| Accent Foreground | Neutral 900 (`#0f172a`) |
| Surface | White (`#ffffff`) |
| Surface Foreground | Neutral 900 (`#0f172a`) |
| Background | `#f5f7fb` (approved baseline) |
| Foreground | Neutral 900 (`#0f172a`) |
| Success Background / Foreground / Border | `#dcfce7` / `#166534` / `#86efac` |
| Warning Background / Foreground / Border | `#fef3c7` / `#92400e` / `#fcd34d` |
| Error/Danger Background / Foreground / Border | `#fee2e2` / `#991b1b` / `#fca5a5` |
| Info Background / Foreground / Border | `#dbeafe` / `#1e40af` / `#93c5fd` |
| Muted Background / Foreground | Neutral 100 / Neutral 600 |
| Border / Subtle Border | Neutral 200 / Neutral 100 |
| Ring / Focus Ring | Primary 600 |
| Disabled Foreground | Neutral 500 |
| Placeholder Foreground | Neutral 500 |
| Overlay / Scrim | `#000000` at 50% opacity |
| Selection Background / Foreground | Primary 100 / Primary 900 |

All mappings are subject to the full contrast validation in Section 18.
A default mapping is not deemed accessible merely because it is a
platform default.

**C. Navigation defaults**

| Editable property | Sidebar | Top Bar | Right Panel | Footer |
|---|---|---|---|---|
| Background | Neutral 900 | White | White | Neutral 100 |
| Foreground | White | Neutral 900 | Neutral 900 | Neutral 700 |
| Border | Neutral 800 | Neutral 200 | Neutral 200 | Neutral 200 |
| Divider | Neutral 800 | Neutral 200 | Neutral 200 | Neutral 200 |
| Icon | Neutral 200 | Neutral 700 | Neutral 700 | Neutral 600 |
| Muted text | Neutral 400 | Neutral 500 | Neutral 500 | Neutral 500 |
| Hover background | Neutral 800 | Neutral 100 | Neutral 100 | Inherit |
| Hover foreground | White | Neutral 900 | Neutral 900 | Inherit |
| Selected background | Primary 700 | Primary 50 | Primary 50 | Inherit |
| Selected foreground | White | Primary 700 | Primary 700 | Inherit |
| Selected border color | Primary 400 | Primary 600 | Primary 600 | Inherit |

Sidebar selected border position defaults to `Left`, thickness `3px`,
radius `0px`. Top Bar selected border position defaults to `Bottom`,
thickness `2px`, radius `0px`. Right Panel selected-tab indicator
position defaults to `Bottom`, thickness `2px`, radius `0px`. Footer has
no selected-menu border. Navigation state defaults are Default as above,
Hover as above, Active/Pressed using the selected background darkened
one palette step, Focus using Ring, Selected as above, and Disabled
using Disabled Foreground with no opacity-only meaning. Application
Name uses Application Name Text; navigation labels use Navigation Text;
group labels use Navigation Group Text; footer uses Footer Status Text.

**D. Component defaults**

| Property | Default |
|---|---|
| Card background / foreground / border | Surface / Surface Foreground / Border |
| Card radius | `12px` |
| Card elevation | Soft |
| Dialog title bar background / foreground / border | Neutral 100 / Neutral 900 / Border |
| Dialog surface / foreground / border | Surface / Surface Foreground / Border |
| Dialog elevation | Raised |
| Muted background / foreground | Muted Background / Muted Foreground |
| Border / subtle border / ring | Border / Subtle Border / Ring |
| Focus ring width / offset | `2px` / `2px` |
| Control radius | `6px` |
| Input background / foreground / border | Surface / Surface Foreground / Border |
| Input focus border | Primary 600 |
| Placeholder foreground | Placeholder Foreground |
| Disabled background / foreground | Neutral 100 / Disabled Foreground |
| Validation error / success border | Error/Danger Border / Success Border |
| Table header background / foreground | Neutral 100 / Neutral 900 |
| Table row / alternate row / hover row | Surface / Neutral 50 / Neutral 100 |
| Table selected row | Primary 50 |
| Table grid border | Border |
| Button variants | Primary, Secondary, Outline, Ghost and Destructive use their matching semantic tokens |
| Density | Comfortable |
| Elevation preset | Soft |
| Radius scale mapping | None `0px`; XS `2px`; SM `4px`; MD `6px`; LG `12px`; XL `16px`; Full `9999px` |

Table density inherits the global Comfortable density unless explicitly
overridden. Button states inherit the shared state-token rules; no
per-button arbitrary colors are seeded.

**E. Typography defaults**

Typography Scale defaults to `1.0`. All roles use the system UI font
stack (`Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont,
"Segoe UI", sans-serif`) unless the approved font registry provides a
specific installed/available family. Default weight is 400, line height
is 1.5 (unitless), letter spacing `0em`, transform `None`, italic
`false`. Role-specific defaults:

| Role group | Base size | Weight | Line height |
|---|---:|---:|---:|
| Application Name, Page Header | `xl` | 600 | 1.25 |
| Page Description, Section Description, Card Description | `sm` | 400 | 1.5 |
| Section Header, Panel Title, Card Title | `lg` | 600 | 1.3 |
| Primary Content, Navigation, Tab, Input, Table Cell | `md` | 400 | 1.5 |
| Secondary Content, Breadcrumb, Helper, Caption, Footer Status, Tooltip, Placeholder | `sm` | 400 | 1.5 |
| Button, Form Label, Table Header, Badge, Navigation Group | `sm` | 500 | 1.4 |

Every role in Section 10.3 must be explicitly seeded. If a role is not
listed separately in the table, it inherits the matching role group
above and records that inherited default. Font-size keys resolve through
a versioned size dictionary (`xs=0.75rem`, `sm=0.875rem`, `md=1rem`,
`lg=1.125rem`, `xl=1.25rem`, `xxl=1.5rem`) before applying Typography
Scale. These defaults do not override the user's saved role values.

**F. Layout, density, elevation and motion defaults**

| Property | Default |
|---|---|
| Spacing scale | `0, 1, 2, 3, 4, 5, 6, 8, 10, 12, 16` using the existing 4px spacing unit |
| Top Bar Height | `56px` |
| Sidebar Width / Collapsed Width | `256px` / `64px` |
| Right Panel Width | `320px` |
| Footer Height | `28px` |
| Standard Control / Button / Input Height | `36px` / `36px` / `36px` |
| Common Content Padding | `24px` |
| Density | Comfortable |
| Elevation | Soft |
| Motion | Smooth |
| Sidebar / Right Panel / Dropdown duration | `200ms` / `200ms` / `150ms` |
| Motion easing | `ease-in-out` |
| Reduced-motion behavior | `0ms` for nonessential transitions; preserve essential state feedback |
| Light/Dark design mode for new Admin theme | Light |
| Runtime appearance preference | System |
| Applicability | Admin |
| New theme status | Draft |

Responsive breakpoints and minimum/maximum bounds must use the existing
application breakpoint contract. Defaults must not override that
contract.

**G. Visual Treatment defaults**

A new Admin theme defaults to the registry's designated `Enterprise
Minimal` preset and its current published/default configuration, if that
preset is available and compatible. The Theme Designer must obtain the
preset's actual default payload from the registry; do not hard-code or
reconstruct it. If unavailable, use the registry-designated neutral
fallback and emit a diagnostic. Existing saved Admin selection
(`Midnight Glow` / Dark) remains unchanged by creating this default
profile. Newly added presets become available through the dynamic
registry synchronization rules in Section 9.10.

**H. Universal default and reset rules**

- Every editable field has a typed, deterministic default or explicit
  semantic inheritance reference.
- The Theme Designer displays the resolved value and identifies whether
  it is explicit or inherited.
- Section Reset restores that section's current profile defaults;
  Draft Reset restores the full profile; neither operation changes the
  profile version or the preset catalogue.
- Defaults are applied when creating a new theme, not retroactively to
  existing themes.
- When a new editable property is introduced in a later schema version,
  its migration/default resolver must populate it deterministically and
  record the default-profile/schema version used.
- No silent fallback to arbitrary browser styles. Missing or invalid
  defaults are schema validation errors.

## 16. DruChi Elements theme-consumption standard

Every DruChi Element must consume shared semantic tokens and named
typography roles. Theme customization is incomplete if only the Theme
Builder preview or Admin shell changes.

### 16.1 Component mapping

  -----------------------------------------------------------------------
  Component                           Required theme consumption
  ----------------------------------- -----------------------------------
  Button                              Semantic colors, Button Text,
                                      Control Radius, Density, state
                                      tokens

  Input                               Surface, Foreground, Border, Input
                                      Text, Focus Ring, validation states

  Card                                Card Background, Card Foreground,
                                      Card Title, Card Radius, Elevation

  DataTable                           Table colors, Table Header Text,
                                      Table Cell Text, Density

  Dialog                              Surface, Foreground, Title Bar,
                                      Panel Title Text, Border, Elevation

  Tabs                                Tab Text, selected/hover/focus
                                      states

  Badge                               Semantic status colors, Badge Text

  Dropdown                            Surface, Foreground, Border,
                                      Elevation, Motion

  Tooltip                             Surface, Foreground, Tooltip Text

  Navigation                          Navigation colors, Navigation Text,
                                      selected/hover/focus states

  Form controls                       Form Label Text, Input Text,
                                      Placeholder Text, Helper Text

  Footer                              Footer colors and Footer Status
                                      Text
  -----------------------------------------------------------------------

### 16.2 State standard

All reusable interactive components support:

-   Default
-   Hover
-   Active/Pressed
-   Focus
-   Selected
-   Disabled
-   Loading
-   Read-only
-   Error
-   Success

A component must not invent unrelated state colors when semantic state
tokens exist.

### 16.3 Theme compliance audit

Create a component theme-compliance matrix. For every DruChi Element,
record:

-   Semantic tokens consumed.
-   Typography roles consumed.
-   Radius/elevation/density/motion tokens consumed.
-   Interactive states implemented.
-   Accessibility status.
-   Test evidence.

A component that still uses hardcoded theme colors or typography is
non-compliant until corrected or explicitly justified.

## 17. Live Preview

Preview must use real DruChi Elements and representative Admin pages.

Provide coverage for:

-   Buttons and variants.
-   Inputs and validation.
-   Cards.
-   Dialogs and confirmation windows.
-   Tabs and dropdowns.
-   Badges and alerts.
-   DataTable.
-   Sidebar and navigation.
-   Top bar.
-   Right Info Panel with separately styled panel, tab bar and selected
    tab.
-   Footer/status bar.
-   Typography hierarchy.
-   Light and Dark appearance.

Preview reflects the currently edited draft without requiring
publication. It must not be a static screenshot or a separate
implementation that differs from production components.

Provide desktop and smaller-screen preview sizes.

## 18. Accessibility and validation

Use WCAG 2.2 AA as the default contrast validation target.

### 18.1 Contrast checks

Validate:

-   Normal text against backgrounds: 4.5:1.
-   Large text against backgrounds: 3:1.
-   Meaningful UI component boundaries and visual indicators: 3:1 where
    applicable.

Check text/background pairs, buttons, selected navigation, status
badges, inputs, placeholders, focus indicators and tabs.

Display warnings during editing and publishing. Do not silently rewrite
user-selected colors.

### 18.1.1 Full-theme contrast impact analysis

The contrast engine must operate over the resolved theme, not only the
Brand Colors editor. It must enumerate the DruChi Elements compliance
matrix and all registered component variants/states, resolve each
foreground/background/border/focus pair, and report coverage. It must
run when:

-   A palette shade is edited or regenerated.
-   A semantic token mapping changes.
-   A navigation, component or state color changes.
-   A Visual Treatment preset/configuration changes or a preset version
    is upgraded.
-   Light/Dark mappings change.
-   A component is added to the supported component registry or its
    token-consumption contract changes.
-   A theme is validated or published.

The report includes component, state, token references, effective
composited colors where determinable, contrast ratio, threshold, result,
coverage gaps and source of each value. A pair that cannot be evaluated
reliably (for example, dynamic imagery or unsupported compositing) is
`NotEvaluated`, never `Pass`. Recalculate affected results after every
relevant change and invalidate stale results. The user can inspect all
failures and adjust the palette or mappings. Do not automatically
substitute colors or alter user values.

### 18.2 Other accessibility rules

-   Visible keyboard focus.
-   Correct semantic control roles.
-   Keyboard-operable tabs and menus.
-   Accessible labels.
-   Do not communicate status by color alone.
-   Respect reduced-motion preference.
-   Avoid text clipping at supported typography scales.
-   Verify contrast in both Light and Dark appearances.

### 18.3 Validation levels

**Blocking errors** - Invalid schema. - Missing required semantic
token. - Invalid or unresolved token reference. - Invalid typography
role definition. - Invalid ownership/scope combination. - Unsupported
context. - Invalid version or identity.

**Warnings** - Contrast below target. - Very small typography. - Extreme
spacing/dimension values. - Missing optional state styling. - Excessive
motion. - Component coverage gaps.

Publishing is blocked by blocking errors. Warning policy must be
explicit and auditable.

## 19. Import and Export

### 19.1 Export contents

Export a complete, versioned theme definition containing:

-   Theme identity and version.
-   Theme schema version.
-   Theme family reference, if applicable.
-   Appearance mode.
-   Palette definitions and all shade values.
-   Semantic token mappings.
-   Navigation configuration.
-   Component configuration.
-   Typography scale and role definitions.
-   Layout and spacing.
-   Density.
-   Radius.
-   Elevation.
-   Motion and duration.
-   Accessibility settings.
-   Applicability metadata where safe and appropriate.

Do not export secrets, tenant credentials or private user data.

### 19.2 Import validation

Before saving an imported theme:

-   Validate file format and schema version.
-   Validate identity and version.
-   Validate palette shade keys and color formats.
-   Validate semantic references.
-   Validate typography role definitions.
-   Validate supported component properties.
-   Validate applicability.
-   Reject unsupported or unsafe fields.
-   Resolve ownership from the authenticated import operation, not
    untrusted file ownership claims.

An imported file cannot claim EAOS global ownership or tenant ownership
by embedding an owner ID. Import creates a draft, not an automatically
published theme.

## 20. Persistence, API and runtime resolution

### 20.1 Persistence principles

-   Theme definitions are versioned records.
-   Drafts are mutable.
-   Published versions are immutable.
-   Global and tenant ownership are explicit.
-   Tenant isolation is enforced at persistence and API boundaries.
-   Published historical versions remain addressable for existing
    references.
-   Deletion and archival respect active references.

Exact storage technology and schema must be decided during
implementation specification based on existing EAOS architecture. Do not
assume browser localStorage is the authoritative multi-tenant theme
store.

Browser-local preferences may be used for user-specific runtime choices
where appropriate, but must not become the source of truth for published
theme definitions.

### 20.2 API capability groups

Define API contracts for:

1.  Theme catalogue and details.
2.  Create/update draft.
3.  Clone theme.
4.  Delete eligible draft.
5.  Validate theme.
6.  Publish new version.
7.  Archive theme.
8.  Import/export.
9.  List available themes for authenticated context.
10. Resolve published theme for Admin or CMS.
11. Assign/select available theme for authorized application/context.

Exact route names, request/response contracts and persistence
implementation require a separate implementation specification. This
plan does not freeze route names.

### 20.3 Runtime resolution

The resolver considers:

-   Trusted owner/tenant context.
-   Requested UI context: Admin or CMS.
-   Runtime appearance preference: Light, Dark or System.
-   Selected theme identity and pinned version, where applicable.
-   Theme availability and publication state.
-   Authorization and tenant boundaries.

The resolver never returns a draft to an ordinary runtime consumer or
exposes one tenant's theme to another tenant.

Retain the accepted ThemeProvider resolver behavior and explicit
Admin/CMS context separation.

## 21. Testing strategy

### 21.1 Theme schema and token tests

-   Five palettes exist.
-   Each palette has exactly ten required shade keys.
-   Shade values validate.
-   Manual overrides survive regeneration by default.
-   Semantic token references resolve.
-   White and black utility colors are supported.
-   Invalid references are rejected.
-   Schema version compatibility is enforced.

### 21.1.1 Default profile tests

-   A newly created theme receives a complete versioned default profile.
-   Every editable property has a deterministic value or explicit typed
    inheritance reference; no editable property is uninitialized.
-   Default values match the profile tables in Section 15.1.
-   Reset at section and draft level restores the correct profile values.
-   Existing drafts/published themes are not silently overwritten when
    the platform default profile changes.
-   A newly introduced schema property receives a deterministic
    migration default and records the profile/schema version.

### 21.1.2 Palette regeneration and contrast-impact tests

-   Regeneration computes impact across every affected semantic token,
    component, variant, state and both appearances.
-   Contrast report is shown before generated shades are applied.
-   Report identifies changed and pre-existing failures, ratios,
    thresholds and affected component/token paths.
-   Composited Visual Treatment effects are included where computable;
    unknown results are NotEvaluated, not Pass.
-   Relevant edits invalidate and recalculate stale contrast results.
-   No color is silently rewritten to force contrast compliance.
-   The report is retained with draft validation and re-run before
    publication.

### 21.1.3 Dynamic Visual Treatment catalogue tests

-   Admin Theme Designer loads presets from the authoritative registry,
    not a hard-coded twelve-item array.
-   A newly added authorized/published compatible preset appears after
    the supported catalogue refresh without a Theme Designer code
    change.
-   Updated/deprecated/removed presets preserve existing versioned
    references and do not corrupt drafts or published themes.
-   Preset-specific controls derive from the registered schema.
-   Unauthorized or incompatible presets cannot be selected.
-   Registry refresh never overwrites the active draft or separate
    Admin/Studio storage.

### 21.2 Typography tests

-   Typography Scale accepts values from `0.6` through `3.0` in `0.1` increments, with default/reset `1.0`.
-   The slider value is displayed numerically and is keyboard accessible.
-   Scale changes effective font sizes for all named roles without changing non-typographic layout dimensions.
-   Scale `1.0` preserves configured role base sizes.
-   Layout Typography roles remain independently configurable.
-   Role fallback behavior is deterministic.
-   All required roles are available.
-   Buttons use Button Text.
-   Form labels and inputs use separate roles.
-   Tables use separate header and cell roles.
-   No component silently falls back to inconsistent browser defaults.

### 21.3 Navigation, component and visual-treatment tests

-   Sidebar, top bar, right panel and footer styles are independent.
-   Right panel container, tab bar and selected tab are independently
    styled.
-   Selected border positions work.
-   Hover/focus/selected/disabled states are consistent.
-   Density affects supported components consistently.
-   Elevation maps to real shadows.
-   Motion presets map to actual behavior.
-   All twelve Visual Treatment presets are loaded from the existing
    registry and rendered by the existing shared renderer.
-   Preset-specific controls are generated from the existing treatment
    schema; unsupported properties are rejected.
-   Applying, editing, resetting and reusing a treatment works without
    mutating the preset catalogue.
-   Admin and Studio persistence remain separate.
-   Existing Admin Configuration B remains `Midnight Glow` in Dark mode
    after integration/migration.
-   Semantic status, focus, disabled and validation states remain
    understandable and accessible under every treatment.

### 21.4 Light/Dark tests

-   Light and Dark design modes are independently editable.
-   Light semantic mappings do not overwrite Dark mappings.
-   Runtime Light selection lists only Light themes.
-   Runtime Dark selection lists only Dark themes.
-   System mode resolves correctly.
-   Theme family pairing works if implemented.
-   Admin and CMS contexts remain separate.

### 21.5 Ownership and security tests

-   EAOS user with permission can create and publish global theme.
-   Global published theme is available to all tenants.
-   Tenant cannot modify global source.
-   Tenant can clone global theme into tenant scope.
-   Tenant can create and publish its own theme with permission.
-   Tenant theme is not visible to another tenant.
-   Tenant can assign its applicable CMS theme to its public site.
-   Public endpoint cannot expose drafts.
-   Browser-supplied owner/tenant identity cannot override trusted
    server context.
-   Published versions are immutable.
-   Unauthorized archive/delete/publish operations are rejected.

### 21.6 DruChi Elements compliance tests

For each component, verify semantic colors, typography role,
density/radius/elevation/motion, interactive states and accessibility
requirements.

### 21.7 Regression tests

Run relevant existing:

-   DruChi Elements tests.
-   ThemeProvider tests.
-   Theme Designer tests.
-   DruChi Studio tests.
-   TypeScript typecheck.
-   Lint.
-   Production build.
-   Relevant Host/API tests.
-   Relevant Contracts tests.

Report exact counts and distinguish executed tests from
compiled-but-not-executed projects.

## 22. Implementation sequence

Each stage requires review and authorization under EAOS governance. This
reference plan does not automatically authorize all stages.

### Stage 0 --- Baseline inspection and reconciliation

-   Inspect existing design tokens and ThemeProvider.
-   Inspect current Theme Designer and storage.
-   Inventory DruChi Elements.
-   Inventory hardcoded colors, typography and dimensions.
-   Identify Admin/CMS context boundaries.
-   Produce a gap report and implementation map.

**Exit:** Owner accepts baseline and implementation boundaries.

### Stage 1 --- Theme Definition and token-consumption contract

-   Define stable Theme Definition schema.
-   Define primitive token dictionary.
-   Define semantic token dictionary.
-   Define typography role dictionary.
-   Define state token contract.
-   Define defaults and fallback rules.
-   Define schema versioning and compatibility.
-   Define ownership and publication metadata.

**Exit:** Owner approves Theme Definition and token contract.

### Stage 2 --- DruChi Elements standardization

-   Update components to consume semantic tokens.
-   Standardize typography role consumption.
-   Standardize component states.
-   Standardize density, radius, elevation and motion.
-   Build theme-compliance matrix.
-   Add automated compliance tests.

**Exit:** Core components pass agreed compliance checks.

### Stage 3 --- Theme storage and authorization foundation

-   Implement draft/published version storage.
-   Implement EAOS global and tenant ownership boundaries.
-   Implement tenant isolation.
-   Implement publication audit.
-   Implement trusted context resolution.
-   Implement import/export safety boundaries.

**Exit:** Storage/API authorization tests pass.

### Stage 4 --- Theme Management and Brand Colors

-   Theme catalogue.
-   Create/save/clone/delete.
-   Five palettes and ten shades.
-   Manual shade editing.
-   Palette regeneration.
-   White/black utility colors.
-   Import/export drafts.

**Exit:** Brand palette editing and persistence work.

### Stage 5 --- Semantic Colors and Navigation

-   Base semantic roles.
-   Status colors.
-   Shared semantic roles.
-   Sidebar and top bar.
-   Right panel container/tab bar/selected tab.
-   Footer.
-   Navigation states and selected border controls.

**Exit:** Navigation and semantic settings preview correctly.

### Stage 6 --- Components, Layout and Visual Treatment

-   Card/dialog/control/table/button settings.
-   Density.
-   Radius.
-   Elevation.
-   Integrate the existing twelve Visual Treatment presets through the
    existing shared schema and renderer.
-   Preserve preset-specific editing and reuse behavior.
-   Preserve separate Studio and Admin persistence.
-   Include the selected treatment in theme draft, preview, import/export
    and published version contracts.
-   Spacing and layout dimensions.
-   Responsive constraints.

**Exit:** Representative components respond to shared settings and all
existing visual treatments render, persist and remain accessible.

### Stage 7 --- Typography

-   Continuous Typography Scale slider (`0.6`–`3.0`, step `0.1`, default `1.0`).
-   Typography-only multiplier resolution; do not scale layout geometry.
-   All required Layout Typography roles.
-   Font family and typography properties.
-   Role mappings to real Admin pages.
-   Typography compliance tests.

**Exit:** Representative Admin pages and components render consistently.

### Stage 8 --- Light/Dark and theme selection

-   Independent Light/Dark design editing.
-   Independent semantic mappings.
-   Runtime Light/Dark/System preference.
-   Mode-filtered theme selection.
-   Optional theme family pairing.

**Exit:** Light/Dark authoring and runtime selection tests pass.

### Stage 9 --- Accessibility, motion and preview

-   Contrast validation.
-   Accessibility diagnostics.
-   Motion presets and durations.
-   Real component preview.
-   Responsive preview.
-   Validation reports.

**Exit:** Theme validation and preview are reliable.

### Stage 10 --- Publishing and runtime resolution

-   Global EAOS publishing.
-   Tenant publishing.
-   Admin/CMS applicability.
-   Immutable published versions.
-   Tenant theme assignment.
-   Public CMS published-theme resolution.
-   Audit and security verification.

**Exit:** Global and tenant publication behavior is verified.

### Stage 11 --- End-to-end acceptance

-   Complete theme authoring workflow.
-   Global theme workflow.
-   Tenant theme workflow.
-   CMS public theme workflow.
-   Light/Dark workflow.
-   DruChi Elements compliance audit.
-   Browser verification.
-   Owner review and acceptance.

**Exit:** Owner explicitly accepts EAOS-ADMIN-THEME-001.

## 23. Acceptance criteria

### Theme authoring

-   [ ] Create, save, clone and delete eligible themes.
-   [ ] Validate and publish themes.
-   [ ] Export and import theme definitions.
-   [ ] Regenerate brand colors safely.
-   [ ] Preserve manual palette overrides by default.

### Colors

-   [ ] Five palettes with ten shades each.
-   [ ] Every shade individually editable.
-   [ ] White and black utility colors.
-   [ ] Semantic base colors.
-   [ ] Semantic status colors.
-   [ ] Shared muted, border, ring and state tokens.

### Navigation, components and visual treatment

-   [ ] Sidebar, top bar, right panel and footer customization.
-   [ ] Right panel container, tab bar and selected tab separately
    styled.
-   [ ] Selected menu border positions and dimensions.
-   [ ] Component customization.
-   [ ] Density, elevation, radius and motion behavior.
-   [ ] All twelve existing Visual Treatment presets are available.
-   [ ] Preset preview, apply, edit, reset and reuse work through the
    existing shared schema and renderer.
-   [ ] Admin and Studio persistence remain separate.
-   [ ] Existing Admin `Midnight Glow` / Dark selection is preserved.
-   [ ] Decorative treatments do not override semantic state or
    accessibility requirements.

### Typography

-   [ ] Typography Scale independent of Layout Typography.
-   [ ] All required typography roles.
-   [ ] Navigation, button, form, table, tab and footer roles.
-   [ ] Actual components consume the roles.

### Appearance and publication

-   [ ] Independent Light and Dark editing.
-   [ ] Light/Dark/System runtime preference.
-   [ ] Theme selection filtered by active appearance mode.
-   [ ] EAOS global themes available to all tenants.
-   [ ] Tenant themes isolated to their tenant.
-   [ ] Tenant CMS themes can be assigned to their public site.
-   [ ] Published versions immutable and audited.

### Compliance and quality

-   [ ] DruChi Elements consume semantic tokens.
-   [ ] No unjustified hardcoded theme colors or typography.
-   [ ] Accessibility diagnostics available.
-   [ ] Live preview uses real components.
-   [ ] Automated tests pass.
-   [ ] Browser verification completed.
-   [ ] Governance and implementation reports updated.
-   [ ] Owner explicitly accepts the task.

## 24. Out of scope unless separately authorized

Do not silently expand this task into:

-   A complete CMS Theme Designer redesign.
-   A new CSS framework.
-   A new component library.
-   Arbitrary per-instance styling that bypasses DruChi Elements.
-   Dynamic plugin loading or marketplace implementation.
-   Production tenant provisioning changes.
-   Cross-tenant theme sharing outside the global publication model.
-   Runtime editing of published immutable versions.
-   A full visual page builder.
-   Theme-driven business logic.
-   Browser-supplied tenant or owner identity.
-   Automatic migration of all existing user customizations without a
    migration plan.

CMS applicability is included in the theme ownership/publication model,
but a separate CMS-specific authoring experience may require its own
specification.

## 25. Governance and deliverables

Recommended task lifecycle:

`Proposed → Specified → Owner Approved → Authorized → Implementing → Verification → Owner Review → Accepted/Closed`

Required deliverables:

1.  `EAOS-ADMIN-THEME-001-SPECIFICATION.md` --- this final plan,
    version-controlled.
2.  Theme Definition schema and token dictionary.
3.  Typography role dictionary.
4.  DruChi Elements theme-consumption matrix.
5.  API and persistence specification.
6.  Authorization and publication-scope specification.
7.  Implementation report.
8.  Test and browser verification evidence.
9.  Updated `EAOS-CURRENT-STATE.md`.
10. Updated `EAOS-IMPLEMENTATION-REGISTER.md`.
11. Updated `EAOS-CHANGELOG.md`.

Do not mark the task accepted based solely on implementation completion.
Owner review and explicit acceptance are required.

## 26. Final architectural recommendation

The most important implementation order is:

1.  Establish the Theme Definition and semantic-token contract.
2.  Standardize DruChi Elements against that contract.
3.  Build the Theme Designer UI and persistence on top of the contract.
4.  Add global/tenant publishing and runtime resolution.
5.  Verify every component and representative Admin page.

Do not build the Theme Designer first and attempt to retrofit component
compliance later. That approach risks creating a designer that changes
only selected regions while other elements continue using hardcoded
styles.

The Theme Definition contract must also include the versioned default
profile, complete contrast-impact analysis contract and dynamic Visual
Treatment registry reference. The Designer must not ship with a static
preset catalogue or partially initialized editable properties.

The Theme Designer is successful only when a published theme produces
consistent, predictable rendering across the complete Admin UI and all
consuming DruChi Elements.

## 27. Implementation entry point

The implementation must begin with Stage 0 baseline inspection and
reconciliation. Stage 0 is the first bounded implementation activity;
it does not authorize broad refactoring or immediate execution of later
stages.

Stage 0 must produce:

1. Repository branch and HEAD confirmation, plus a working-tree status
   report. Preserve all existing uncommitted work.
2. Inventory of the existing Theme Designer, ThemeProvider, design
   tokens, Admin/CMS contexts and DruChi Elements.
3. Evidence-based component inventory and theme-compliance gap matrix.
4. Current persistence, API and runtime-resolution assessment.
5. Proposed file-level implementation map and dependency sequence.
6. Risks, compatibility concerns and any decisions that require owner
   approval before Stage 1.
7. A concise Stage 0 report with commands run, test results and any
   unverified items clearly distinguished.

Do not begin Stage 1 until the Stage 0 findings and implementation
boundaries have been reviewed and authorized. Do not modify accepted
DEV-003B contracts or silently replace existing ThemeProvider behavior.

**Current document status: Final implementation baseline, Version 1.3 --- Stage 0 ready to begin.**
