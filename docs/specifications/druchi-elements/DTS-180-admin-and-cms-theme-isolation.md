# DTS-180 — Admin and CMS Theme Isolation

**Version:** 0.1  
**Status:** Draft for owner review  
**Parent workstream:** EAOS-DEV-003  
**Authority:** EAOS v1.2 Section 4; ADR-0031; TECH-022

## 1. Decision

EAOS provides two independent theme contexts:
- **Admin Theme:** authenticated application interfaces.
- **CMS Theme:** public-facing websites, storefronts, landing pages and CMS-rendered experiences.

They may share token-engine code and low-level primitives, but their theme configurations, semantic token sets and typography settings remain independent.

## 2. Surface ownership

Admin Theme applies to:
- Navigation, menus and toolbars.
- Forms and data-entry controls.
- Tables, grids and lists.
- Dialogs, drawers, popovers and notifications.
- Dashboards, cards, charts and reports.
- Authenticated application work surfaces.

CMS Theme applies to:
- Public website layouts and page sections.
- Public navigation, headers and footers.
- Public forms and calls to action.
- Product/catalog pages and storefronts.
- Landing pages and CMS content blocks.

## 3. Theme context contract

Every theme-aware component must resolve one explicit active context:
- `Admin`
- `CMS`

A component must not infer CMS/Admin from a global singleton or current route alone. The host/application composition supplies the theme context. A component may declare supported contexts and required tokens.

Shared low-level primitives may be reused only if they:
- Accept/resolve the active theme context.
- Consume semantic/component tokens from that context.
- Avoid hardcoded theme colors/typography.
- Avoid global style side effects.

## 4. Isolation rules

- Admin theme changes do not mutate CMS theme values.
- CMS theme changes do not mutate Admin theme values.
- Admin components do not resolve CMS semantic tokens.
- Public CMS components do not inherit Admin theme tokens.
- Preview, draft, validation and publish state are separated per theme context.
- Shared primitive token values may be reused only where the token contract explicitly marks them as shared.
- Plugin and marketplace components declare context compatibility and token requirements.

## 5. Theme lifecycle

Each context supports:
1. Load current theme definition.
2. Edit draft values.
3. Validate token completeness and compatibility.
4. Preview in the matching context.
5. Publish/apply through its authorized workflow.
6. Retain version/history according to the theme persistence specification.

Persistence technology, API endpoints and Studio workflow are not defined here; these belong to the relevant Theme/Studio specifications and must not be invented in DEV-003.

## 6. Failure behavior

- Missing required theme context is a configuration error; do not silently use the wrong theme.
- Missing optional tokens may use the documented token fallback.
- Incompatible plugin components must be rejected, isolated or rendered using a documented safe fallback; they must not corrupt the host theme.
- A CMS theme load failure must not cause Admin theme data to be modified, and vice versa.

## 7. Acceptance criteria

- Admin and CMS contexts are distinct and explicit.
- Token resolution is context-aware.
- Theme values, drafts, previews and publish state are independent.
- Shared primitives do not leak styles across contexts.
- Plugin component compatibility is declared and validated.
- Tests demonstrate Admin/CMS isolation under concurrent rendering and theme changes.
