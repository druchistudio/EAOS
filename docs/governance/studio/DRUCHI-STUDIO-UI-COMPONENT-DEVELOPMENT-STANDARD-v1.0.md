# DruChi Studio UI Component Development Standard v1.0

**Status:** Adopted implementation baseline  
**Owner:** EAOS Platform / DruChi Studio  
**Applies to:** `@eaos/ui`, DruChi Studio Elements, Blocks, Sections, Page Templates, Website Templates and EAOS applications consuming the shared UI package  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Date:** 2026-12-24

---

## 1. Purpose and governing decision

DruChi Studio will maintain an EAOS-owned UI component library in `src/shared/frontend/ui` and publish it internally as `@eaos/ui`.

The project will **adopt and customize shadcn/ui source patterns and Radix UI primitives where they provide a clear benefit**. It will not require every component to be written from scratch, and it will not consume an unmodified external component library as its application-facing design system.

The final implementation, public API, design tokens, treatments, accessibility behavior, tests, versioning and Studio adapter contracts remain owned by EAOS.

shadcn/ui is an implementation/source reference, not a runtime dependency or a second design system. Radix packages may be direct dependencies for selected interaction primitives. Applications must consume `@eaos/ui`, not import shadcn source or Radix primitives directly.

## 2. Architecture and ownership

| Layer | Responsibility | Owner |
|---|---|---|
| Design tokens | Color, typography, spacing, radius, elevation, motion and semantic roles | EAOS Design System |
| Theme engine | Theme resolution, application/tenant theme context and token application | EAOS UI |
| Visual Treatment engine | Approved surface, border, shadow, gradient and interaction treatments | DruChi Studio |
| Primitive integration | Selected Radix primitives and adopted source implementations | EAOS UI engineering |
| Component layer | Stable React components and EAOS-specific APIs | `@eaos/ui` |
| Element adapter layer | Maps safe, supported Element definitions to components | DruChi Studio runtime |
| Element Catalogue | Governed, immutable, versioned Element definitions | Platform catalogue |
| Composition layer | Blocks, Sections, Page Templates and Website Templates | DruChi Studio |

No application should bypass `@eaos/ui` to use a private implementation or third-party primitive directly.

## 3. Source adoption policy

### 3.1 shadcn/ui

- Use shadcn/ui as a source implementation and design-pattern reference.
- Copy/adapt only the required component source into the EAOS-owned UI package.
- Replace generic styling with EAOS token-backed styles.
- Remove assumptions about shadcn configuration, aliases, global CSS or utility classes that conflict with EAOS conventions.
- Retain attribution and upstream source/version/license metadata where source is adopted.
- Review the current upstream licence and any transitive dependency licences before adoption; record the source URL, retrieval date, version/commit, licence and modifications.
- Do not add a blanket runtime dependency on a shadcn/ui package. shadcn/ui components are owned source, not an imported component runtime.

### 3.2 Radix UI

- Use Radix primitives selectively for complex interactions where accessible keyboard behavior, focus management, dismissal, portal handling or ARIA semantics justify the dependency.
- Prefer native HTML for simple controls where native behavior is sufficient.
- Radix primitives must be wrapped by EAOS components; applications and feature packages must not import Radix packages directly.
- Pin dependencies through the repository's package manager and review upgrades deliberately.
- Do not use Radix solely to replace a simple native element.

### 3.3 Native and specialist implementations

Use native HTML for controls such as basic Button, Input, Textarea, Checkbox and Link when native semantics are sufficient. Use specialist libraries only for domains where they add substantial capability, such as TanStack Table for data grids, date utilities for calendar logic, a rich-text editor engine, or charting. All such libraries must be wrapped and styled through `@eaos/ui`.

## 4. Component selection matrix

| Component family | Preferred foundation | Notes |
|---|---|---|
| Button, Link, Badge, Separator | Native/custom EAOS | Keep semantic action variants and EAOS tokens |
| Input, Textarea, Checkbox, Radio | Native/custom EAOS | Preserve form-state bindings and validation contracts |
| Select, Popover, Dropdown | Radix where interaction complexity warrants | Native Select remains preferred for simple option lists |
| Dialog, Alert Dialog, Tooltip, Context Menu | Radix | EAOS wrapper owns overlay, focus and visual treatment |
| Tabs, Accordion, Navigation Menu | Radix or native semantics | Choose based on required keyboard/interaction model |
| Calendar, Date Picker, Date Range Picker | Existing EAOS control + date utility | Calendar UI must be tokenized and timezone/date semantics explicit |
| Data Table | TanStack Table + EAOS rendering | Existing EAOS DataTable remains the public API |
| Forms | EAOS form engine + native/Radix controls | Do not replace EAOS validation and form-state engine |
| Image, Video, Media | EAOS implementation | Integrate tenant media workflow and responsive delivery |
| Rich Text | Specialist editor wrapped by EAOS | Sanitize output; never execute embedded content |
| Charts | Specialist chart engine wrapped by EAOS | Theme through tokens and provide accessible data alternatives |

The matrix is a default, not a mandate. A deviation must be recorded in the component's design note.

## 5. Component implementation contract

Every production component must:

1. Live in the EAOS-owned `@eaos/ui` package.
2. Export a typed, documented public API from the package entry point or an approved subpath.
3. Use semantic design tokens; avoid hard-coded brand colors, typography or spacing values.
4. Support theme context and relevant Visual Treatment integration without allowing treatments to override semantic/accessibility constraints.
5. Use semantic HTML and correct ARIA only where native semantics are insufficient.
6. Support keyboard interaction, visible focus, disabled and loading states where applicable.
7. Define responsive behavior and sensible content overflow handling.
8. Expose controlled/uncontrolled behavior consistently and document value types.
9. Integrate with the EAOS form-state/validation model when it is a form control.
10. Avoid arbitrary HTML, CSS, script, dynamic imports or user-provided executable behavior.
11. Include unit/component tests and a usage example.
12. Declare compatibility expectations when its public API is consumed by Elements or application code.

### 5.1 API conventions

- React + TypeScript; exported prop types are mandatory.
- Use clear controlled value callbacks (for example `value` + `onValueChange`) consistently with existing EAOS controls.
- Native HTML attributes should be forwarded when safe and meaningful.
- EAOS-specific props must have documented semantics and defaults.
- Use semantic variants rather than arbitrary class strings for catalogue-configurable styling.
- Keep component API changes backward compatible where possible; breaking changes require a version/compatibility decision.
- Do not expose internal Radix primitive types as the stable EAOS public API unless explicitly approved.

### 5.2 Styling conventions

- Tailwind CSS follows the repository's configured `tw-` prefix policy wherever Tailwind utilities are used.
- Token values are the source of truth. Components must consume semantic variables/roles rather than duplicate raw colors.
- Component geometry may define structural defaults, but theme-controlled visual values must come from tokens.
- Visual Treatments are additive, constrained appearance capabilities; they must not bypass contrast, focus, disabled, error or other semantic states.
- Do not introduce a second global reset, typography system or theme provider.

## 6. Design tokens and Visual Treatments

The existing EAOS design-token and DruChi Studio treatment systems remain authoritative.

- Component default styling must render correctly without a custom treatment.
- Theme changes must update components without requiring component-specific rewrites.
- Treatments must use the approved treatment schema and validation.
- Treatments may not inject arbitrary CSS, HTML, URLs, scripts or fonts.
- Interaction states (focus, error, disabled, selected, loading) must remain perceivable under every supported treatment.
- Contrast and focus visibility take precedence over decorative treatment choices.
- Components must not persist tenant-specific design values inside shared component source.

## 7. Element Catalogue integration

A React component and a Studio Element are different artefacts.

A component is eligible for the Element Catalogue only after all of the following exist:

1. A stable export in `@eaos/ui`.
2. A source-controlled adapter with an exact, case-sensitive `exportId`.
3. An explicit property schema with types, bounds, enums, defaults and required fields.
4. Matching server-side validation.
5. Public renderer implementation for the adapter.
6. Safe content/slot behavior and deterministic rendering.
7. Adapter contract tests and compatibility policy.
8. A governed catalogue definition and immutable version lifecycle.

The catalogue must fail closed for unknown identifiers. Never broaden the server allowlist merely because a package export exists.

The adapter must map only the declared safe properties. It must not resolve arbitrary component names, module paths or tenant-selected imports.

### 7.1 Element versus component

One component may back multiple Element definitions with different display metadata, defaults and restricted property exposure. Do not duplicate React components solely to create different catalogue entries.

Elements are runtime contracts, not source-code authoring surfaces. Regular platform catalogue administrators inspect, preview and govern approved definitions; they do not write React code or adapter implementations.

## 8. Testing and quality gates

Each component must include, as applicable:

- Rendering and default-prop tests.
- Controlled value and callback tests.
- Variant/size/state tests.
- Keyboard and focus behavior tests.
- Accessibility checks for names, roles, states and relationships.
- Theme and token integration tests.
- Visual Treatment compatibility tests.
- Responsive and overflow tests.
- Form binding/validation tests for controls.
- Adapter property mapping and invalid-property rejection tests for Elements.
- Public renderer integration tests for Elements.

A component must not be registered as a supported Studio Element until the corresponding server validation and public renderer tests pass.

## 9. Versioning and upstream maintenance

- `@eaos/ui` is versioned as an internal package with deliberate compatibility policy.
- Published Element versions are immutable and pin exact adapter/component contract versions.
- Component changes that preserve the public contract may be released compatibly.
- Breaking prop, default, semantic, rendering or accessibility changes require explicit compatibility review and migration planning.
- Upstream shadcn/Radix updates are reviewed as source/dependency changes; they are never blindly copied over EAOS customizations.
- Record upstream source, version/commit, licence, local modifications and reason for adoption.
- Security fixes may be prioritized, but must still pass EAOS regression and compatibility checks.

## 10. Prohibited patterns

- Direct shadcn or Radix imports from application/product packages.
- A second competing design-token or theme system.
- Hard-coded brand styling that bypasses tokens.
- Tenant-provided component code, dynamic imports or arbitrary renderer paths.
- Unvalidated HTML/CSS/script embedded in Element definitions.
- Registering a component before its public renderer adapter exists.
- Changing published Element behavior in place.
- Treating package exports as proof of Studio runtime support.
- Copying upstream source without licence and provenance review.

## 11. Repository implementation boundaries

Primary package: `src/shared/frontend/ui` (`@eaos/ui`).

Existing implementation foundations to preserve:

- `src/shared/frontend/ui/src/index.ts` — public component exports.
- `src/shared/frontend/ui/src/theme-context.tsx` — theme context.
- `src/shared/frontend/ui/src/treatment/` — Visual Treatment and applied theme integration.
- `src/shared/frontend/ui/src/form-state.ts` and form controls — form-state integration.
- `src/shared/frontend/ui/src/element-adapters.tsx` — initial source-controlled Element adapter registry.
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` — server-side Element validation.

New components should extend these existing foundations rather than introduce parallel systems.

## 12. Adoption workflow and definition of done

For each proposed component:

1. Confirm the user-facing requirement and component scope.
2. Audit existing `@eaos/ui` exports to avoid duplicates.
3. Select native, adopted shadcn source, Radix primitive or specialist foundation and record the rationale.
4. Record source provenance and licence when adopting third-party source.
5. Implement the EAOS public API and token/treatment integration.
6. Add tests, accessibility checks and examples.
7. Review package exports and application consumption boundaries.
8. If Studio composition is required, implement the Element adapter, schema, server validation and public renderer support as one governed increment.
9. Verify build, tests and runtime before declaring the component supported.

**Definition of done:** component is implemented in `@eaos/ui`, documented, tested, accessible, theme/treatment compatible and consumed only through approved package exports. If it is exposed to Studio composition, its full adapter/server/renderer contract must also be complete and verified.

## 13. Initial implementation priorities

Prioritize completing and validating existing controls before adding duplicate equivalents:

1. Audit existing Button, Input, Textarea, Select, Checkbox, RadioGroup, Switch, DatePicker, DateRangePicker, FileUpload and DataTable against this standard.
2. Identify accessibility, token and treatment gaps.
3. Add missing high-value primitives (Dialog, AlertDialog, Tooltip, DropdownMenu, Tabs, Accordion) using Radix where justified.
4. Add text and media elements required by website composition.
5. Add Element adapters only after the server and public renderer contract is implemented.

No broad shadcn/Radix migration is authorized by this standard. Adopt incrementally, component by component, preserving existing working EAOS APIs.

---

## Decision summary

**Adopt shadcn/ui source patterns and Radix primitives selectively. Own and maintain all final components in `@eaos/ui`. Preserve EAOS design tokens, DruChi Studio Visual Treatments, application behavior, form engine, Element adapter governance and public rendering contracts.**
