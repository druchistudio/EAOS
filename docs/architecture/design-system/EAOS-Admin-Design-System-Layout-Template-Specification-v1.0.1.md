# EAOS Admin Design System & Layout Template Specification

**Document ID:** `EAOS-ADMIN-DESIGN-SYSTEM-001`\
**Version:** `1.0.1`\
**Status:** Governing implementation baseline\
**Owner:** EAOS Product Owner\
**Applies to:** EAOS Admin, DruChi Studio, DruChi Commerce, DruChi
Academy and future EAOS applications\
**Last updated:** 11 December 2026

------------------------------------------------------------------------

## 1. Purpose

This document establishes the governing design-system and
layout-template contract for all EAOS Admin applications.

The objectives are to:

-   Provide a consistent, professional enterprise UI across all EAOS
    applications.
-   Allow each application to select a distinct Admin Layout Template
    and application branding.
-   Reuse existing EAOS shared UI components and rendering engines.
-   Eliminate inconsistent page-level styling, typography, spacing and
    control appearance.
-   Maximize usable screen space and avoid unnecessary full-page
    scrolling.
-   Ensure controls are immediately recognizable and accessible.
-   Make the shared rendering contract the default, rather than relying
    on individual developers to style every page correctly.

This is an implementation-governing specification. Work must proceed
against it without waiting for repeated confirmation at each
implementation phase. Genuine owner decisions or exceptions must be
raised explicitly when they arise.

## 2. Mandatory principles

1.  One shared EAOS Admin Shell.
2.  Multiple registered Admin Layout Templates.
3.  Each application can select its own permitted template.
4.  One centrally governed theme-token system.
5.  One centrally governed typography system.
6.  Existing shared forms, lists, tables and other shared UI components
    must be reused.
7.  Do not create duplicate or replacement implementations of existing
    shared UI components.
8.  Improve existing shared components and engines when required.
9.  Templates control shell composition; they do not create independent
    component systems.
10. Applications own business workflows and application-specific
    navigation configuration, not replacement Admin shells.
11. High text and control contrast is mandatory.
12. Maximize usable workspace and minimize unnecessary padding and
    whitespace.
13. Topbar and footer remain visible; shell regions scroll
    independently.
14. Tables use their own scrollable body with persistent header and
    footer/pagination.
15. Typography scaling must not unexpectedly change shell geometry.
16. Responsive behavior and accessibility are mandatory.

## 3. Architecture and ownership

### 3.1 Logical architecture

**EAOS platform** - Admin Shell - Admin Layout Engine - Layout Template
Registry - Theme Engine and token resolver - Typography Engine -
Navigation framework - Responsive layout behavior - Shared component
runtime and existing UI engines

**DruChi Studio** - Layout Template Designer - Theme Designer -
Typography configuration - Design-token authoring - Preview and
validation - Versioning and publishing

**Application configuration** - Selected layout template - Selected
theme profile - Selected typography profile - Application branding -
Application navigation configuration

**Application runtime** - Application-specific navigation entries -
Metadata-driven pages - Existing shared forms, lists and tables -
Business workflows

### 3.2 Ownership boundaries

  Area                                        Owner
  ------------------------------------------- ---------------------------
  Admin Shell and layout runtime              EAOS
  Layout Template Engine and registry         EAOS
  Theme and typography engines                EAOS
  Design-token contract                       EAOS
  Existing shared UI components and engines   EAOS / DruChi Elements
  Template, theme and typography authoring    DruChi Studio
  Application template selection              Application configuration
  Application navigation configuration        Application
  Business pages and workflows                Application

### 3.3 No-duplication rule

The following already exist and must be reused:

-   Shared forms and metadata-driven form rendering.
-   Shared lists and List View Engine.
-   Shared DataTable.
-   Existing buttons, inputs, dialogs, popup and other DruChi Elements.
-   Existing navigation and workspace components where available.

Do not create another form engine, list engine, DataTable, button
library, input library or parallel page-specific rendering framework. If
an existing shared component lacks a required capability, enhance it in
place and add tests.

## 4. Admin Shell composition and dimensions

### 4.1 Standard shell regions

  ------------------------------------------------------------------------
  Region                          Baseline dimension Required behavior
  --------------------- ---------------------------- ---------------------
  Topbar                                 48px height Always visible

  Expanded sidebar                   **264px width** Independently
                                                     scrollable

  Collapsed sidebar                       76px width Independently
                                                     scrollable

  Main workspace           Remaining available width Independently
                                                     scrollable

  Right panel                           Content- and Independently
                        typography-responsive width; scrollable
                                     320px reference 

  Footer                                 28px height Always visible
  ------------------------------------------------------------------------

The expanded sidebar width of **264px** supersedes the earlier 248px
value.

### 4.2 Adaptive panel widths

-   Sidebar and right-panel widths must accommodate the selected
    typography scale and actual content.
-   264px is the expanded sidebar baseline, not permission to clip
    navigation labels.
-   Support defined minimum and maximum widths and responsive
    constraints.
-   Width changes must not cause overlapping content or unintended
    horizontal page scrolling.
-   Right-panel width may vary by template, viewport and content needs.
-   Collapsed sidebar remains 76px unless a separately approved change
    is made.
-   Layout must recalculate when typography scale or template changes.

### 4.3 Persistent shell regions

-   Topbar must remain visible at all times.
-   Footer must remain visible at all times.
-   Neither topbar nor footer scrolls with the main workspace.
-   The shell occupies the available viewport height.
-   Sidebar, main workspace and right panel have their own vertical
    scroll containers.
-   The application document/body must not become an unnecessary second
    scrolling surface.
-   Menus, popovers and dialogs must layer correctly above shell
    regions.

### 4.4 Space utilization

The Admin must use the maximum available horizontal and vertical space.

Mandatory rules:

-   Avoid unnecessary page-level padding.
-   Minimize group and section padding while retaining clear visual
    separation.
-   Avoid excessive vertical gaps between form fields and components.
-   Avoid wrapping every section in an unnecessary card.
-   Avoid arbitrary fixed-width content containers.
-   Let forms, lists and tables use the available workspace.
-   Use compact, consistent spacing tokens.
-   Keep controls readable and comfortably operable; compact must not
    mean cramped.
-   Dialogs and popup forms should use available screen space
    appropriately.
-   Use internal scrolling for content that exceeds its assigned region.
-   Avoid nested scroll containers unless each has a clear, necessary
    purpose.

## 5. Layout Template System

### 5.1 Template purpose

A Layout Template defines the composition and arrangement of the shared
Admin Shell. It may customize:

-   Navigation placement and arrangement.
-   Sidebar geometry and position.
-   Header composition.
-   Main workspace arrangement.
-   Optional right panel.
-   Footer visibility and composition.
-   Responsive behavior.
-   Approved token-based visual treatments.

A template must not independently redefine typography semantics, global
token meanings, shared forms, lists, tables or other shared component
behavior.

### 5.2 Initial template catalogue

Initial reference templates:

  -----------------------------------------------------------------------
  Template                            Description
  ----------------------------------- -----------------------------------
  Classic Sidebar                     Left sidebar, topbar and main
                                      workspace

  Compact Sidebar                     Compact navigation and expanded
                                      workspace

  Horizontal Navigation               Top navigation with horizontal
                                      application sections

  Workspace Layout                    Minimal navigation and maximum
                                      content workspace
  -----------------------------------------------------------------------

These are configurations of the shared shell, not four separate shell
implementations.

### 5.3 Application-specific selection

Each application can select a registered and compatible template. For
example, Commerce may use Classic Sidebar while Academy uses Horizontal
Navigation. These are illustrative assignments, not hardcoded product
restrictions.

### 5.4 Template configuration and governance

Templates must have: - Stable identity and version. - Region composition
and visibility settings. - Navigation mode and placement. - Sidebar and
right-panel sizing constraints. - Workspace behavior. - Responsive
rules. - Supported theme and typography profiles. - Component
compatibility metadata.

Templates must not contain business logic, own application database
entities, bypass token resolution or duplicate shared components.

## 6. Theme and design-token system

### 6.1 Token hierarchy

Use a centrally governed hierarchy:

1.  Primitive tokens.
2.  Semantic tokens.
3.  Component tokens.
4.  Theme profiles.
5.  Application branding tokens.

Shared components should consume semantic and component tokens. Avoid
direct hardcoded colors in individual pages and components.

### 6.2 Recorded light-theme values

  Purpose                  Value
  ------------------------ -----------
  Application background   `#f5f7fb`
  Primary                  `#2563eb`
  Accent                   `#14b8a6`
  Foreground               `#111111`
  Muted text               `#334155`
  Placeholder              `#475569`
  Surface                  `#ffffff`

### 6.3 Recorded dark-theme values

  Purpose           Value
  ----------------- -----------
  Base background   `#0f172a`
  Surface           `#1e293b`
  Foreground        `#ffffff`
  Muted text        `#cbd5e1`
  Placeholder       `#94a3b8`

### 6.4 Semantic action and status colors

  Purpose          Background   Foreground
  ---------------- ------------ ------------
  Success          `#117335`    `#ffffff`
  Warning          `#fbbf24`    `#000000`
  Danger / Error   `#dc2626`    `#ffffff`
  Info             `#4d53cc`    `#ffffff`
  Primary          `#2563eb`    `#ffffff`

The danger foreground is explicitly white for danger action buttons and
popup close controls. The owner approved `#dc2626` on 11 December 2026,
replacing the previous danger action background `#fb0404`, so normal-size
button text meets WCAG AA 4.5:1. Success, warning, info, and primary are
unchanged. Any semantic status treatment must still be contrast-validated.

### 6.5 Additional recorded tokens

  Purpose                          Value
  -------------------------------- -----------
  Dictionary background            `#e8eef6`
  Dictionary foreground            `#243044`
  Accent foreground                `#ffffff`
  Small radius                     `6px`
  Medium radius                    `12px`
  Large radius                     `16px`
  Recorded small spacing profile   `4px`

Inspect the existing `@eaos/design-tokens` package and token definitions
before changing or renaming token identifiers. Preserve approved token
decisions.

### 6.6 Application branding

Applications may configure approved branding tokens, including logo,
primary brand color, accent color and application identity. Application
branding must not change semantic meanings such as success, warning,
danger and error.

### 6.7 Theme modes

Support Light and Dark modes, application defaults and user-selected
mode where enabled. The selected profile must be resolved consistently
across the shell and every shared component.

## 7. Typography system

### 7.1 Semantic typography roles

All pages and shared components must use centrally defined semantic
roles, including:

-   Display
-   Page Heading
-   Section Heading
-   Subsection Heading
-   Body
-   Navigation
-   Label
-   Input
-   Placeholder
-   Table Header
-   Table Cell
-   Caption
-   Helper Text
-   Button
-   Badge

Pages must not invent independent typography scales or hardcode
arbitrary font sizes and weights.

### 7.2 Typography scale

Previously approved scale configuration:

  Property      Value
  ----------- -------
  Minimum         0.6
  Maximum         3.0
  Increment       0.1
  Default         1.0

Rendered size is derived from the semantic role's base size and the
selected scale.

The scale changes typography only. It must not scale shell dimensions,
spacing, control geometry or other layout measurements unintentionally.

### 7.3 Previously observed measurements

Measurements recorded at scale 1.5:

  Element                    Observed rendered size
  ------------------------ ------------------------
  Heading                                      30px
  Navigation                                   24px
  Labels / Table Headers                   21.008px
  Inputs / Table Cells                         24px

These are observed implementation measurements, not a complete approved
base typography catalogue. During the baseline audit, inventory and
standardize exact base font family, role sizes, weights, line heights
and letter spacing. Do not invent missing baseline values or silently
change approved ones.

### 7.4 Enforcement

-   Forms use shared label, input, helper and validation roles.
-   Tables use shared header and cell roles.
-   Navigation uses the Navigation role.
-   Buttons use the Button role.
-   Headings follow semantic hierarchy.
-   Remove or justify direct font declarations and inline typography
    overrides.
-   Verify every page at supported typography scales.

## 8. Contrast, readability and accessibility

### 8.1 High-contrast requirement

Never use light-colored text on a light background or dark-colored text
on a dark background when readability is reduced. Text and interactive
controls must be clearly identifiable before focus.

Minimum contrast targets: - Normal text: WCAG 2.2 AA, 4.5:1. - Large
text: 3:1. - Meaningful control boundaries and graphical indicators: 3:1
where WCAG requires.

Validate foreground/background pairs in both Light and Dark themes.

Do not make disabled or secondary text unreadable through excessive
opacity. Placeholder text must remain legible and must not replace a
field label.

### 8.2 Accessibility

-   Keyboard-operable controls.
-   Clearly visible focus indicators.
-   Accessible names for icon-only actions.
-   Tooltips for icon-only controls where appropriate.
-   Semantic heading structure.
-   Proper labels and validation associations.
-   Accessible contrast and focus behavior.
-   No clipped text or overlapping controls at supported scales.

## 9. Shared control appearance and interaction states

### 9.1 Buttons

Buttons must visibly look like interactive controls, not plain labels.

Use existing shared Button components and enhance their variants.

Required states: - Default. - Hover. - Focus. - Pressed/active. -
Disabled. - Loading.

Maintain consistent height, padding, radius, icon alignment, label
alignment and spacing. Icon-only buttons require accessible names and
suitable tooltips.

### 9.2 Action color rules

  Action                     Background   Foreground
  -------------------------- ------------ ---------------------
  Save                       Success      White
  Save and Close             Success      White
  Save and New               Success      White
  Close                      Danger       White
  Cancel                     Danger       White
  Popup close icon           Danger       White
  Delete                     Danger       White
  Add New                    Primary      White
  Edit                       Primary      White
  General secondary action   Secondary    Accessible contrast

Use appropriate semantic colors for actions consistently across pages,
forms, dialogs and toolbars. Do not render primary actions as unstyled
text labels.

### 9.3 Inputs

Inputs must be identifiable before focus.

Required behavior: - Visible default border. - Appropriate surface
background. - Clearly visible label. - Consistent height and spacing. -
Distinct read-only and disabled states. - Clear focus border/ring. -
Visible validation error and success states. - Required-field
indicator. - Legible placeholder. - Interactive appearance for selects,
date pickers, checkboxes and radio controls.

Placeholder text must never substitute for a label. Reuse and improve
existing shared input components.

### 9.4 Spacing and separation

Use centralized spacing tokens. Provide consistent visual separation
between: - Page header and content. - Group/section headers and
bodies. - Form labels and controls. - Form fields. - Components and
action groups. - Table toolbar, table header, body and footer. - Dialog
title, content and footer.

Avoid both excessive whitespace and cramped layouts. Do not use
arbitrary per-page padding to compensate for a shared component defect.

## 10. Forms and metadata-driven sections

Reuse the existing metadata-driven form engine and existing shared form
components.

Requirements: - Consistent labels, inputs, validation, spacing and
typography. - Use available workspace width intelligently. - Groups and
sections support expand/collapse. - Group/section title bars use
suitable theme-token backgrounds and readable foregrounds. -
Expand/collapse affordances must be visible. - Initial
expanded/collapsed state may be metadata-configured. - Validation must
identify collapsed sections containing invalid fields. - Preserve
required-field indicators and error visibility. - Do not create a new
form engine or duplicate field renderer.

## 11. Dialogs and popup windows

Reuse the existing shared dialog/popup implementation.

Requirements: - Standard title bar using the default theme
surface/background. - Title resolved from metadata or configured dialog
title. - Close icon aligned to the right. - Close icon uses Danger
background and white foreground. - Content uses available dialog
dimensions. - Footer actions have consistent alignment. - Large dialogs
use internal scrolling rather than causing full-page scrolling. - Warn
before discarding unsaved changes. - Escape-key behavior must respect
unsaved-change protection. - Dialog stacking and focus management must
be consistent.

## 12. Lists and tables

### 12.1 Reuse existing shared components

All lists must use the existing List View Engine. All tables must use
the existing shared DataTable. Do not create replacement list or table
components.

Preserve the existing responsive behavior: - DataTable above 800px. -
Metadata-driven compact cards at or below 800px.

Any change to this breakpoint requires explicit review.

### 12.2 Table workspace and scrolling

Tables should use the maximum available width and height within their
assigned workspace.

-   Table toolbar remains outside the scrolling row region.
-   Table header remains visible while rows scroll.
-   Table footer and pagination remain visible while rows scroll.
-   Only the table body scrolls vertically.
-   Horizontal scrolling is contained within the table when necessary.
-   Table container fills available workspace height where the page
    layout permits.
-   Column widths are allocated intelligently.
-   Empty, loading and error states preserve consistent container
    geometry.
-   Avoid a second page-level scrollbar caused by the table.

### 12.3 Table row actions

Use concise standard action labels only.

  Incorrect         Correct
  ----------------- ---------
  Edit Computer     Edit
  Delete Computer   Delete
  View Product      View
  Edit Customer     Edit
  Delete Customer   Delete

The row already identifies the entity. Do not repeat its name in action
labels. Use concise labels such as `View`, `Edit` and `Delete`.
Icon-only actions require accessible names and tooltips. Destructive
actions use Danger styling.

### 12.4 Pagination

Pagination is part of the existing shared DataTable and must be enhanced
there.

Required controls: - Rows-per-page dropdown. - Total row count. -
Currently visible row range. - Total page count. - Current page. -
Direct page-number input. - First page icon button (`chevrons-left`). -
Previous page icon button (`chevron-left`). - Next page icon button
(`chevron-right`). - Last page icon button (`chevrons-right`). - Dynamic
numbered page buttons with ellipses for skipped ranges.

Example: `Showing 26–50 of 1,275 rows | Page 2 of 51`

Example page sequence: `1 2 3 … 25 26 27 … 50 51 52`

Page numbers must be calculated dynamically from total rows, page size
and current page. The current page must be visibly highlighted.
First/Previous must be disabled on the first page; Next/Last must be
disabled on the last page. The page input must validate the entered page
number.

On large screens, pagination information and controls must appear in one
horizontal row to conserve vertical workspace. On tablet and mobile, use
a compact responsive arrangement or wrap controls when necessary; do not
sacrifice readability to force one row.

Pagination controls must be actual shared Button components with
accessible labels/tooltips and proper disabled states. Text labels that
merely look like labels are not acceptable as pagination controls.

## 13. Additional required UI appearance capabilities

The shared rendering system must provide consistent behavior for:

  -----------------------------------------------------------------------
  Feature                             Requirement
  ----------------------------------- -----------------------------------
  Hover states                        Visible feedback for interactive
                                      elements

  Focus states                        Clear keyboard focus

  Disabled states                     Clearly distinguish unavailable
                                      actions while remaining readable

  Loading states                      Feedback for buttons, forms and
                                      tables

  Skeleton loading                    Avoid unexplained blank content
                                      during loading

  Empty states                        Meaningful message and appropriate
                                      next action

  Error states                        Clear message and recovery action
                                      where possible

  Confirmation dialogs                Standard confirmation for
                                      destructive actions

  Unsaved-change warning              Prevent accidental loss of edits

  Tooltips                            Explain icon-only actions

  Breadcrumbs                         Show navigation hierarchy where
                                      useful

  Status badges                       Consistent semantic colors

  Form validation                     Inline errors and summary where
                                      appropriate

  Row selection                       Consistent checkbox and
                                      selected-row treatment

  Row actions                         Standard action menu and concise
                                      labels

  Column visibility                   Configurable where supported

  Column resizing                     Support appropriate sizing where
                                      supported

  Sticky table header/footer          Keep table controls visible

  Responsive overflow                 Prevent unintended horizontal page
                                      scrolling

  Z-index management                  Consistent stacking for dialogs,
                                      menus and tooltips

  Density profiles                    Standard, Compact and Comfortable
                                      spacing profiles
  -----------------------------------------------------------------------

These capabilities should be implemented in existing shared components
or engines wherever they already exist.

## 14. DruChi Studio integration

DruChi Studio must provide authoring and preview for: - Layout
templates. - Theme profiles and approved design tokens. - Typography
roles and scale. - Application branding. - Responsive behavior.

Preview must cover representative: - Admin shell and navigation. - Page
header and workspace. - Existing shared forms. - Existing shared lists
and tables. - Dialogs and popups. - Light and Dark themes. - Typography
scales. - Desktop, tablet and mobile dimensions.

Authoring changes must be versioned and published through a controlled
process. Production applications must not be changed silently by
unpublised Studio edits.

## 15. Configuration and persistence

Each application instance must be able to resolve: - Selected layout
template and version. - Selected theme profile and version. - Selected
typography profile and version. - Application branding configuration. -
Application navigation configuration.

Use the existing EAOS application-instance and AppConfiguration
architecture. Preserve the established requirement of one
AppConfiguration table per Application Product in each tenant database.
Do not introduce a competing configuration store without architectural
justification.

## 16. Technical baseline and constraints

Preserve established EAOS decisions: - Backend: ASP.NET Core / .NET
10. - Frontend: React + TypeScript. - Styling: Tailwind CSS with `tw-`
prefix. - Shared tokens: `@eaos/design-tokens`. - Shared UI: existing
DruChi Elements and shared engines. - Monorepo and existing pnpm
workspace. - Existing tenant and application-instance isolation
boundaries.

Do not use this specification as justification to rewrite working
engines or redesign unrelated EAOS architecture.

## 17. Implementation sequence

Proceed incrementally, preserving existing functionality.

### Phase 1 --- Admin Shell and workspace

-   Correct shell viewport geometry.
-   Set expanded sidebar to 264px and preserve 76px collapsed width.
-   Implement persistent topbar and footer.
-   Implement independent scrolling for sidebar, main workspace and
    right panel.
-   Implement adaptive sidebar and right-panel sizing.
-   Minimize unnecessary page and section spacing.

### Phase 2 --- Existing shared component visual corrections

-   Correct shared Button variants and action colors.
-   Correct shared Input default/focus/error/disabled appearance.
-   Standardize spacing and component separation.
-   Correct dialog title bars and action footers.
-   Add collapsible metadata-driven groups and sections.

### Phase 3 --- Existing DataTable improvements

-   Maximize table workspace.
-   Implement independent row scrolling.
-   Keep header and footer/pagination visible.
-   Implement icon-button pagination.
-   Add page-number input and dynamic numbered pages with ellipses.
-   Add rows-per-page dropdown and required row/page information.
-   Correct concise row action labels.

### Phase 4 --- Theme, typography and contrast enforcement

-   Audit token definitions and all consumers.
-   Audit typography roles and direct overrides.
-   Enforce high-contrast foreground/background combinations.
-   Validate Light and Dark themes.
-   Validate typography scaling.

### Phase 5 --- Layout Template Engine

-   Define template schema and registry.
-   Compose templates using the shared Admin Shell.
-   Implement initial four templates.
-   Support application-specific selection and configuration.

### Phase 6 --- DruChi Studio integration

-   Integrate template, theme and typography authoring.
-   Add preview, validation, versioning and publishing.
-   Integrate application configuration.

### Phase 7 --- Existing page standardization and regression

-   Audit all existing Admin pages.
-   Correct remaining token and shared-component consumption gaps.
-   Run automated, responsive and visual regression tests.
-   Verify existing Commerce, Academy, SMP and Studio workflows.

## 18. Testing and acceptance criteria

### Shell and space utilization

-   [ ] Expanded sidebar is exactly 264px at its baseline.
-   [ ] Collapsed sidebar is 76px.
-   [ ] Sidebar and right-panel sizing adapts to typography/content
    within constraints.
-   [ ] Topbar and footer remain visible.
-   [ ] Sidebar, main workspace and right panel scroll independently.
-   [ ] No unnecessary full-application page scrollbar.
-   [ ] Page, group and section spacing is compact and consistent.
-   [ ] Workspace uses available width and height.

### Shared components

-   [ ] Existing shared forms, lists, tables and DruChi Elements are
    reused.
-   [ ] No duplicate or replacement shared UI components are introduced.
-   [ ] Buttons are visibly recognizable as buttons.
-   [ ] Inputs are visibly recognizable before focus.
-   [ ] Action colors and foregrounds follow this specification.
-   [ ] Focus, hover, disabled and loading states work.
-   [ ] Dialog title bars, close icons and action footers are
    consistent.
-   [ ] Metadata-driven form groups and sections expand/collapse.
-   [ ] Validation can identify errors in collapsed sections.

### Tables

-   [ ] Existing DataTable fills available workspace where possible.
-   [ ] Table body scrolls independently.
-   [ ] Header remains visible during row scrolling.
-   [ ] Footer and pagination remain visible.
-   [ ] Row actions use concise labels.
-   [ ] Pagination uses actual icon buttons.
-   [ ] Page-number input works and validates.
-   [ ] Dynamic numbered pages and ellipses work.
-   [ ] Rows-per-page dropdown works.
-   [ ] Total rows, visible range, current page and total pages are
    shown.
-   [ ] Large-screen pagination is presented in one row.
-   [ ] Responsive pagination remains readable.

### Design system and templates

-   [ ] Typography roles are centrally resolved.
-   [ ] Typography scale is consistent and does not distort shell
    geometry.
-   [ ] Light and Dark theme contrast is verified.
-   [ ] No unreadable light-on-light or dark-on-dark text remains.
-   [ ] Existing shared components consume theme tokens.
-   [ ] Multiple layout templates are supported by one shared shell.
-   [ ] Each application can select its own compatible template.
-   [ ] DruChi Studio can author, preview and publish supported
    configuration.

### Quality and regression

-   [ ] Visual regression coverage exists for representative forms,
    tables, dialogs and navigation.
-   [ ] Tests cover Light and Dark themes.
-   [ ] Tests cover typography scales.
-   [ ] Tests cover each initial layout template.
-   [ ] Desktop, tablet and mobile layouts are verified.
-   [ ] Existing application workflows continue to work.
-   [ ] No unrelated working EAOS architecture is rewritten.

## 19. Governance and exceptions

This document is the governing baseline for EAOS Admin design-system
implementation.

The following require explicit owner review before changing: - Admin
Shell structural contract. - Sidebar baseline width. - Typography roles
and scale rules. - Semantic token meanings. - Shared component rendering
contracts. - Template engine contract. - Application configuration
ownership and persistence.

Routine implementation of the requirements in this document does not
require repeated confirmation. If a genuine conflict with existing code,
an established owner decision or a technical limitation is discovered,
document the exact conflict, impact, options and recommended resolution.
Do not silently change the governing requirement.

------------------------------------------------------------------------

**Document:** EAOS Admin Design System & Layout Template Specification\
**Version:** 1.0.1\
**Status:** Governing implementation baseline\
**Date:** 11 December 2026
