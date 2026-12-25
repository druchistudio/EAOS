# WP-2.9 — Library Areas and Navigation Completion

**Status:** Scope specification prepared; implementation not started  
**Baseline approval:** Owner approved the current Elements Library presentation on 2026-12-25  
**Branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Baseline HEAD:** `e07b9e4e82492d4264d09393697daa1644d7014a`  
**Scope type:** Frontend-only DruChi Studio Elements Library

## 1. Objective

Complete the currently visible but incomplete library navigation destinations so that Foundations, Patterns, Guidelines and API Reference each open a meaningful, dedicated library view.

The current component catalogue and inspector remain the approved baseline. This work package extends the dedicated Elements Library workspace; it does not replace or redesign the existing Admin Shell.

## 2. Current-state findings

The current presentation review records these gaps:

- Foundations currently returns to the component catalogue rather than opening a foundations view.
- Patterns currently filters the component catalogue to Layout & surfaces rather than opening a composed-pattern catalogue.
- Usage Guidelines is presented as Coming soon.
- API Reference is presented as an affordance but has no complete destination.
- Variant matrices are not verified for every component and must not be presented as complete.

These findings define the target areas for this work package.

## 3. In-scope work

### 3.1 Foundations

Create a dedicated Foundations view with source-grounded sections for:

- Design tokens and semantic color roles.
- Typography scale and text roles.
- Spacing and layout foundations, only where documented tokens or existing implementation evidence exists.
- Iconography conventions used by the library.
- Theme and light/dark usage guidance.
- Accessibility foundations and documented component usage requirements.

Requirements:
- Read existing EAOS/DruChi token and typography sources before presenting values.
- Do not invent token names, values, scales, contrast guarantees or supported modes.
- Clearly distinguish implemented tokens from explanatory guidance.
- Preserve Tailwind CSS v4 prefix syntax `tw:` in any new component source/configuration that uses Tailwind utilities.

### 3.2 Patterns

Create a dedicated Patterns view distinct from the component catalogue.

Requirements:
- A pattern is a composed UI example, not a new primitive export.
- Each pattern must identify its purpose, constituent public components, interaction behavior and responsive considerations.
- Use actual `@eaos/ui` exports where available.
- Mark illustrative or incomplete patterns accurately.
- Do not claim a pattern is a production-ready reusable component unless a corresponding supported contract exists.
- Do not introduce an arbitrary component runtime or executable user-authored code.

### 3.3 Guidelines

Replace the Coming soon placeholder with a structured guidelines view covering only verified guidance:

- Component selection and composition.
- Form labeling, descriptions and validation.
- Interaction and keyboard behavior.
- Theme usage.
- Responsive composition.
- Content and accessibility practices.

Guidance must be practical and traceable to existing component APIs or documented standards. Avoid blanket accessibility claims.

### 3.4 API Reference

Create a dedicated API Reference view based on the actual public `@eaos/ui` root exports.

Requirements:
- Show exact public export names and relevant family exports.
- Link each entry to its catalogue record and preview where possible.
- Include verified TypeScript prop/type information only where source inspection supports it.
- Distinguish component exports from hooks, types, providers, constants and subpath-only APIs.
- Clearly label incomplete or unavailable documentation.
- Do not fabricate props, variants, sizes, events, defaults or import paths.

## 4. Navigation and interaction requirements

- Foundations, Patterns, Guidelines and API Reference must each open a distinct view.
- The selected navigation item must have a clear active state.
- Browser back/forward behavior must remain coherent if route changes are introduced; otherwise use a consistent in-workspace navigation model.
- Component catalogue browsing and the existing inspector must remain available.
- Preserve the current light/dark appearance inheritance.
- Preserve responsive behavior and keyboard accessibility.
- Empty, incomplete and planned content must be explicitly labeled.
- Do not show dead buttons or controls that imply unavailable functionality.

## 5. Technical boundaries

Allowed:
- Dedicated DruChi Elements Library React/TypeScript presentation code.
- Dedicated Elements Library styles.
- Static, typed, source-grounded library metadata and content.
- Focused tests and browser QA for the new views.

Not allowed in WP-2.9:
- EAOS architecture or shared engine changes.
- Admin Shell or shared layout changes.
- Visual Treatment infrastructure changes.
- Backend APIs, database schema or persistence.
- Element Adapter Registry or runtime registry changes.
- Tenant code, tenant APIs or published website runtime.
- Content Editor schema registration or tenant editing authorization.
- Changes to component behavior in `@eaos/ui` unless separately approved.
- New branches.

## 6. Acceptance criteria

1. Each of the four navigation destinations opens a distinct, useful view.
2. Foundations values and guidance are traceable to existing sources.
3. Patterns are distinct from primitive components and identify their composition.
4. Guidelines replace the Coming soon placeholder with verified content.
5. API Reference names and types match the actual public package surface.
6. No invented component exports, APIs, variants or capabilities are presented.
7. Existing 37-entry catalogue and current preview behavior remain functional.
8. Light/dark appearance inheritance remains intact.
9. Keyboard and responsive checks cover all four new views.
10. Unit tests, TypeScript, production build and Chromium/axe CI pass.
11. Changes remain within the allowed frontend-only scope.

## 7. Delivery sequence

1. Inspect token, typography, icon and public API source files.
2. Build a source-to-content inventory for the four destinations.
3. Implement Foundations and Guidelines content views.
4. Implement Patterns catalogue with only verified compositions.
5. Implement API Reference from verified public exports and types.
6. Integrate navigation and active states.
7. Add focused unit and browser assertions.
8. Run TypeScript, unit tests, production build, Chromium and axe checks.
9. Document exact source coverage, limitations and final CI evidence.

## 8. Approval boundary

Owner approval of the current Elements Library presentation establishes the baseline. It does not, by itself, authorize backend, engine, registry, Visual Treatment, tenant runtime or Content Editor infrastructure work.

This WP-2.9 specification is limited to the four frontend library destinations described above. Implementation should begin only after the owner accepts this work-package scope.
