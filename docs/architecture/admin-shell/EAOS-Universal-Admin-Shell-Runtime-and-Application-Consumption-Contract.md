# EAOS Universal Admin Shell Runtime and Application Consumption Contract

**Document type:** EAOS Architecture and Runtime Contract  
**Status:** Proposed governing implementation contract — pending owner approval  
**Version:** 1.0  
**Date:** 11 December 2026  
**Recommended repository path:** `docs/architecture/admin-shell/EAOS-Universal-Admin-Shell-Runtime-and-Application-Consumption-Contract.md`

---

## 1. Purpose

This document defines the platform-level contract for the EAOS Universal Admin Shell.

The Admin Shell is an EAOS-owned platform capability. Every current and future EAOS application must consume the shared Admin Shell through the standard EAOS application runtime. An application must not independently implement its own Admin Shell.

The purpose of this contract is to ensure that application navigation, workspace content, layout templates, themes and application identity are composed consistently by one platform-owned runtime.

This is a platform architecture requirement, not an application-specific styling requirement.

## 2. Governing architectural principle

**An EAOS application is not responsible for implementing its Admin Shell. The EAOS platform provides the Admin Shell, and every application consumes it through the mandatory application runtime contract.**

The platform owns the shell and its rendering behavior. Applications provide business-specific metadata and workspace content.

The same shared shell must serve:

- DruChi Commerce
- DruChi Academy
- SaaS Management Platform (SMP)
- DruChi Studio
- DruChi Trading
- Any future EAOS application

Different applications may provide different branding, navigation entries, routes and business content. They must not provide competing implementations of the shell.

## 3. Ownership boundaries

### 3.1 EAOS platform responsibilities

EAOS owns and maintains:

- Universal Admin Shell.
- Standard application runtime integration.
- Admin layout-template registry and runtime.
- Topbar and application context region.
- Sidebar container and navigation placement.
- Shared NavigationMenu integration.
- Main workspace container.
- Optional right information panel.
- Footer.
- Theme and typography integration.
- Responsive layout behavior.
- Shell-level scrolling and viewport management.
- Shared UI rendering and accessibility contract.
- Application runtime conformance tests.

### 3.2 Application responsibilities

Each application provides:

- Application identity and branding configuration.
- Application-specific navigation metadata.
- Route definitions.
- Permission and entitlement metadata.
- Business entities and workflows.
- Application-specific workspace content.
- Permitted layout and theme configuration.
- Optional right-panel content, where supported by the platform contract.

Applications must not implement or own:

- A separate Admin Shell.
- A separate topbar framework.
- A separate sidebar layout.
- A separate navigation renderer.
- A separate main workspace framework.
- A separate shell footer.
- Independent shell-level scrolling or responsive layout behavior.

### 3.3 DruChi Studio responsibilities

DruChi Studio owns visual authoring capabilities for permitted templates, themes, typography and branding. It does not own a second Admin Shell runtime.

Studio-authored configurations must be consumed by the EAOS shared runtime through the approved configuration and publishing mechanisms.

## 4. Universal application runtime contract

Every application launched through the EAOS application runtime must be composed inside the shared Admin Shell.

The runtime must accept the following application inputs:

| Input | Responsibility |
|---|---|
| Application identity | Stable application code, display name and permitted branding |
| Application configuration | Resolved configuration for the active application instance |
| Navigation metadata | Application-specific menu groups and items |
| Route definitions | Application route registration |
| Permission context | Authenticated user and applicable authorization context |
| Entitlements | Applicable subscription or feature access metadata |
| Layout template | Published, permitted template selection |
| Theme configuration | Published theme and typography configuration |
| Workspace content | Application routes, pages and business workflows |
| Optional panel content | Application-provided content for supported shared panel slots |

The runtime composes these inputs with the shared Admin Shell. Applications must not manually assemble shell regions.

### 4.1 Default behavior

The shared runtime must remain structurally valid when optional application inputs are absent.

- Missing or invalid layout template: use **Classic Sidebar**.
- Missing theme configuration: use the platform-approved default theme.
- Missing optional branding: use registered application identity defaults.
- Missing navigation metadata: render a defined empty-navigation state inside the shared sidebar; do not bypass the shell.
- Missing optional right-panel content: omit the panel and allow the main workspace to use the available width.
- Missing optional application configuration: use documented platform defaults and safe configuration resolution behavior.

A missing optional input must not cause an application-specific shell fallback.

### 4.2 Runtime enforcement

The standard application runtime must be the supported entry point for Admin applications.

The architecture should make shared-shell consumption the default and prevent application entry points from silently bypassing it. Where practical, enforce this through shared runtime APIs, typed registration contracts, package boundaries, lint rules or automated conformance checks.

Do not rely solely on developer documentation to preserve this requirement.

## 5. Shared Admin Shell composition

The Universal Admin Shell consists of the following regions.

### 5.1 Topbar

| Property | Requirement |
|---|---|
| Height | Exactly 48px |
| Ownership | EAOS |
| Visibility | Remains visible while workspace regions scroll |

The topbar supports platform-defined application identity, branding, workspace context and existing user/account controls. Applications supply data through the runtime contract; they do not implement the topbar layout.

### 5.2 Sidebar

| Property | Requirement |
|---|---|
| Expanded width | Exactly 264px |
| Collapsed width | Exactly 76px |
| Ownership | EAOS |
| Navigation renderer | Shared `NavigationMenu` |
| Scrolling | Independent vertical scrolling |

The sidebar container and placement belong to the shell. The shared NavigationMenu interprets and renders application navigation metadata.

The sidebar must support the approved navigation presentation modes and responsive drawer behavior.

### 5.3 Main workspace

The main workspace:

- Occupies all remaining available horizontal space after the sidebar and any enabled right panel.
- Uses `min-width: 0` where required by grid/flex layout to prevent intrinsic content from forcing overflow.
- Has independent scrolling.
- Hosts application-provided workspace content.
- Uses the 12px content-padding reference from the Admin Design System specification.
- Must not impose arbitrary fixed widths or restrictive `max-width` values on application content.
- Must remain usable at supported viewport sizes.

A page or entity content container must not constrain the entire application workspace to a narrow fixed width on a large desktop viewport.

### 5.4 Optional right information panel

The right information panel:

- Is an EAOS shell region.
- Is optional.
- Uses shared layout and theme behavior.
- Scrolls independently.
- Must not unnecessarily constrain the main workspace.
- Uses the existing 320px reference width where applicable, subject to the governing Admin Design System specification.

Applications may provide supported panel content but must not implement a competing shell panel framework.

### 5.5 Footer

| Property | Requirement |
|---|---|
| Height | Exactly 28px |
| Ownership | EAOS |
| Visibility | Remains visible while workspace regions scroll |

The footer is rendered by the shared shell. Applications must not create their own shell footer.

## 6. Layout and scrolling contract

The shell must use the available viewport efficiently.

- Topbar remains visible.
- Footer remains visible.
- Sidebar scrolls independently.
- Main workspace scrolls independently.
- Right information panel scrolls independently when present.
- Table body scrolling remains independent from the table header and pagination/footer.
- No unintended document-level scrolling is introduced by the Admin workspace.
- Responsive drawers must not cause the underlying workspace to become unusable.
- Content must not be clipped by fixed dimensions or overflow rules.

The shell must not waste available screen space through unnecessary fixed-width containers, excessive padding or accidental intrinsic sizing.

## 7. Layout-template runtime

The existing four approved layout templates remain:

1. **Classic Sidebar**
2. **Compact Sidebar**
3. **Horizontal Navigation**
4. **Workspace Layout**

All four templates must be rendered by the same Universal Admin Shell.

Templates may alter navigation placement and workspace composition. They must not introduce independent shell implementations or separate navigation engines.

### 7.1 Template resolution

- Resolve the published template for the active application instance through the existing AppConfiguration architecture.
- Default to Classic Sidebar when no valid published value exists.
- Reject or safely fall back from unknown or unsupported template identifiers.
- Draft and Deprecated configurations must not become active runtime configuration.
- Preserve application-instance isolation.
- A configuration change for one application instance must not unintentionally change another instance.

The existing configuration key is:

`admin.layout.template`

Use the existing AppConfiguration API and storage architecture. Do not introduce a competing configuration database or duplicate AppConfiguration table.

## 8. Navigation integration contract

The shared shell must use the existing EAOS shared NavigationMenu:

`src/shared/frontend/ui/src/navigation.tsx`

The shared navigation renderer is exported as:

`@eaos/ui/navigation`

Do not create another navigation renderer.

### 8.1 Responsibilities

**Admin Shell owns:**

- Sidebar placement.
- Navigation region dimensions.
- Navigation region scrolling.
- Responsive drawer container.
- Template-dependent navigation placement.

**NavigationMenu owns:**

- Navigation metadata interpretation.
- Menu rendering.
- Group and hierarchy rendering.
- Active and selected route behavior.
- Expand/collapse interaction.
- Keyboard navigation.
- Accessible menu semantics.
- Shared menu visual states.

**Applications own:**

- Application-specific navigation metadata.
- Route definitions.
- Permission and entitlement metadata supplied through the approved contract.

### 8.2 Supported presentation modes

The existing shared renderer supports:

- Accordion mode, used by Studio and SMP.
- Tree mode, used by Commerce and Academy.

Tree mode requirements:

- All expandable nodes start collapsed.
- Only one node is expanded at a time.
- Expansion uses a stable node ID.
- Expanding another node collapses the previous node.
- Clicking the expanded node collapses it.
- Filled right/down directional indicators are used for collapsed/expanded states.
- Leaf nodes do not display an expansion indicator.

Accordion mode retains its existing single-open-group behavior.

Different menu metadata is expected across applications. Independent application-specific renderers are not permitted.

### 8.3 Authorization boundary

Navigation visibility is not an authorization boundary.

- Backend authorization remains authoritative.
- Hiding a menu item does not secure a route or API.
- Client-provided permission values must not be trusted as the sole authorization decision.
- Existing identity and application-instance isolation must be preserved.

## 9. Future application onboarding contract

A newly registered EAOS application must inherit the Universal Admin Shell without implementing or integrating a separate shell.

The onboarding/runtime flow is:

1. Register the application identity.
2. Register or provide its navigation metadata.
3. Register route definitions and workspace content.
4. Supply permission and entitlement metadata through the approved runtime contract.
5. Resolve its application-instance configuration.
6. Resolve its published layout template and theme.
7. Launch through the standard application runtime.
8. Render the application workspace inside the Universal Admin Shell.

The application must not need to implement:

- Topbar.
- Sidebar container.
- Navigation renderer.
- Main workspace framework.
- Right information panel framework.
- Footer.
- Shell-level responsive behavior.
- Shell-level scrolling.

If an application requires a different visual composition, it must use an approved shared layout template or a newly registered platform-level template. It must not introduce a new application-specific shell.

## 10. Migration requirements for existing applications

Existing applications must be brought onto the universal runtime contract.

The migration must inspect and address:

- Independent application shell implementations.
- Application-specific topbars.
- Application-specific sidebars.
- Duplicate navigation containers or renderers.
- Application-specific workspace width constraints.
- Duplicate right-panel frameworks.
- Application-specific shell footers.
- Conflicting shell-level scroll and responsive CSS.
- Entry points that bypass the shared runtime.

Preserve application business workflows, routes, navigation definitions, permissions and workspace content.

Replace shell duplication with shared runtime composition. Do not rewrite business modules merely to migrate the shell.

The migration must include:

- DruChi Commerce.
- DruChi Academy.
- SMP.
- DruChi Studio.

The target is one shared shell implementation, not four separately maintained implementations that happen to look similar.

## 11. Full-viewport workspace compliance

The shared runtime and shell must use the available viewport.

Verify that:

- The shell occupies the available viewport width and height.
- The main workspace expands after accounting for the sidebar and optional right panel.
- No unintended fixed width or `max-width` constrains the application workspace.
- Grid/flex children use appropriate `min-width: 0` and `min-height: 0` behavior.
- DataTable uses the available workspace width.
- Sidebar, main workspace and right panel have their own scroll regions.
- Topbar and footer remain visible.
- No unintended horizontal overflow is introduced.

Do not solve a shell-width defect by widening only one application page or entity card.

## 12. Testing strategy: platform contract, not repeated application-specific shell work

The Admin Shell must be tested as a platform capability.

### 12.1 Shared shell contract tests

Create and maintain reusable tests for:

- Topbar rendering and 48px geometry.
- Sidebar rendering and 264px/76px geometry.
- Main workspace rendering and flexible width.
- Optional right-panel rendering.
- Footer rendering and 28px geometry.
- Independent scrolling.
- Responsive behavior.
- Theme and typography integration.
- Navigation integration.
- All four layout templates.
- Full-viewport workspace utilization.
- Safe defaults for missing or invalid optional configuration.

### 12.2 Application runtime contract tests

Test the standard application runtime with representative application registrations and fixture metadata.

Verify that it:

- Automatically mounts the shared Admin Shell.
- Accepts application identity and configuration.
- Accepts navigation metadata.
- Accepts routes and workspace content.
- Resolves the active application-instance configuration.
- Applies the selected layout template.
- Uses safe defaults when optional metadata is absent.
- Does not require an application-specific shell implementation.

### 12.3 Reusable application conformance test

Provide a reusable automated conformance test that can be run against any application runtime registration.

It must verify:

- Shared Admin Shell consumption.
- Shared NavigationMenu integration.
- No competing shell implementation is registered.
- Application-specific navigation metadata remains separate from the shared renderer.
- Workspace content is hosted inside the shared shell.

Run the conformance test against existing application registrations during migration.

New application registrations must inherit the same contract automatically.

Do not maintain separate hand-authored copies of the same shell test suite for every application.

### 12.4 Visual and responsive verification

Use the repository's existing browser testing infrastructure.

Cover:

- Desktop: 1919×910 and 1372×906.
- Tablet: 768×1024.
- Mobile: 390×844.
- All four layout templates.
- Light and dark themes.
- Expanded and collapsed sidebar.
- Optional right panel enabled and disabled.

Use rendered DOM and computed-style assertions if pixel-diff tooling is unavailable. Record that limitation accurately.

## 13. Accessibility and interaction

The shared shell and navigation must preserve:

- Keyboard-accessible navigation.
- Visible focus states.
- Accessible labels for icon-only controls.
- Correct active-route semantics.
- Accessible expanded/collapsed state.
- Responsive drawer open/close behavior.
- No clipped or inaccessible navigation items.
- Sufficient text and control contrast according to the governing Admin Design System specification.

## 14. Design-system alignment

The Universal Admin Shell must consume the existing shared design tokens and components.

Preserve the approved design-system values, including:

| Property | Approved value |
|---|---:|
| Topbar | 48px |
| Expanded sidebar | 264px |
| Collapsed sidebar | 76px |
| Footer | 28px |
| Content padding reference | 12px |
| Right information panel reference | 320px |
| Danger action background | `#dc2626` |
| Danger action foreground | `#ffffff` |

Do not introduce local hardcoded theme or typography systems.

Do not duplicate shared forms, lists, tables, buttons, inputs, dialogs, pagination or navigation components.

## 15. Implementation safeguards

- Inspect the current Git branch, HEAD and working-tree status before making changes.
- Preserve all existing uncommitted changes.
- Do not reset, clean, stash or discard existing work.
- Do not commit or push.
- Do not change branches.
- Do not modify database schemas unless an existing approved requirement makes it necessary.
- Do not introduce a competing shell, navigation engine or shared component library.
- Do not rewrite unrelated application business functionality.
- Do not weaken authentication, authorization or application-instance isolation.
- Do not ask for routine owner approval for decisions already established by approved architecture and design-system requirements.
- If a genuine conflict with an approved decision is discovered, document it and continue with independent work.

## 16. Definition of Done

This contract is implemented when:

1. One EAOS-owned Universal Admin Shell implementation exists.
2. The standard application runtime automatically mounts it.
3. All existing applications consume the same shell contract.
4. New applications inherit the shell through standard runtime registration.
5. No application-specific duplicate Admin Shell remains active.
6. All four layout templates use the same shell.
7. Navigation uses the shared NavigationMenu.
8. The main workspace expands to use the available viewport.
9. Topbar, sidebar and footer dimensions meet the approved geometry.
10. Sidebar, main workspace and optional right panel scroll independently.
11. Application-specific business workflows remain intact.
12. Platform-level shell conformance tests pass.
13. Application runtime contract tests pass.
14. Responsive and accessibility checks pass or documented limitations are recorded.
15. Existing uncommitted work remains intact.
16. No commit or push is performed unless separately authorized.

## 17. Required implementation report

The implementation report must contain:

1. Confirmed task ID and title.
2. Initial and final Git branch, HEAD and working-tree status.
3. Existing shell architecture and verified root cause of defects.
4. Final Universal Admin Shell architecture.
5. Standard application runtime consumption contract.
6. Future application onboarding behavior.
7. Application-specific shell implementations removed or replaced.
8. Shared shell files created and modified.
9. Platform conformance tests and exact results.
10. Application runtime contract test results.
11. Viewport, responsive and visual verification.
12. Remaining limitations and deferred work.
13. Confirmation that existing uncommitted changes were preserved.
14. Confirmation that no commit or push was performed.

**Implementation status must be reported as `Implemented — Pending Owner Review` only when the implementation and verification are supported by actual evidence.**

---

## 18. Relationship to existing EAOS specifications

This contract supplements and must be read consistently with:

- EAOS Admin Design System & Layout Template Specification v1.0.1.
- Existing EAOS application runtime and application-instance architecture.
- Existing shared NavigationMenu implementation.
- Existing AppConfiguration architecture.
- Existing identity, authorization and tenant/application-instance isolation requirements.

If a conflict is found, do not silently change an approved requirement. Record the conflict and identify the affected implementation decision for owner review.
