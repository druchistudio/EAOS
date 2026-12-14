# DTS-177 — DruChi Elements Public Component API

**Version:** 0.1  
**Status:** Draft for owner review  
**Batch:** I — DruChi Elements and design system  
**Parent workstream:** EAOS-DEV-003  
**Authority:** TECH-022; REPO-015; EAOS v1.1/v1.2; EAOS Engineering Governance

## 1. Purpose

Define the stable, EAOS-owned React component API consumed by the three React applications: SaaS Management Platform (SMP), DruChi Studio and the tenant application. Consumers use DruChi Elements exports and must not import shadcn/ui, Radix primitives, or foundation-specific implementation paths directly.

DruChi Elements is a public product/platform contract, not merely a directory of copied components.

## 2. Scope

In scope:
- Public package boundary and explicit exports.
- Component API ownership, prop naming and variant conventions.
- Shared component types and metadata.
- Theme/token context consumption.
- Component states, controlled/uncontrolled behavior where applicable.
- Accessibility and keyboard interaction contract.
- Compatibility and deprecation policy.
- Component metadata needed by future DruChi Studio catalog integration.

Out of scope for DEV-003 unless separately approved:
- DataTable API and advanced table engine behavior (DTS-182–184).
- Form/validation component family (DTS-185).
- Visual Layout Builder and component catalog implementation (Batch J).
- Application-specific business components and business rules.
- Authentication, authorization policy implementation and API calls.

## 3. Consumers and dependency rules

- SMP, DruChi Studio and tenant application consume DruChi Elements through explicit package exports.
- No consumer imports foundation-specific package paths.
- DruChi Elements must not import server implementation projects.
- DruChi Elements must not embed tenant/product business rules, permissions, or data-fetching policies.
- Components may accept callbacks and state supplied by the consumer; they do not infer authorization.
- Shared frontend packages remain under the approved `src/shared/frontend/` ownership boundary.
- Design-token implementation remains under `src/shared/frontend/design-tokens/`.
- The actual package names, exports map and dependency graph must match the approved frontend workspace design and existing checkout; this specification does not invent package names.

## 4. Public API principles

1. **Stable names:** Public component and prop names are EAOS-owned and independent of shadcn/Radix naming.
2. **Explicit exports:** Consumers import from the package root or documented subpath exports only.
3. **Typed contracts:** Public props, event callbacks, variant values and metadata are exported TypeScript types.
4. **No leaking foundation types:** Do not expose Radix-specific types or shadcn implementation types as required public contract types.
5. **Composition:** Support children/slots and composition patterns where semantically appropriate.
6. **Predictable state:** Define controlled/uncontrolled behavior, default values and callback semantics.
7. **Accessible defaults:** Components provide correct semantics, labels, focus behavior and keyboard operation.
8. **Theme-aware:** Components consume semantic/component tokens from the active theme context.
9. **No global leakage:** Component styles must be scoped and must not reset or override unrelated application/plugin surfaces.
10. **Backward compatibility:** Public API changes require versioning, migration notes and consumer impact review.

## 5. Component contract template

Every published component must document:

| Contract field | Requirement |
|---|---|
| Name and purpose | Stable public name and concise responsibility |
| Import path | Explicit package export |
| Props | Name, type, required/optional, default and description |
| Variants | Supported visual/behavioral variants and defaults |
| Sizes | Supported size scale and defaults |
| State | Controlled/uncontrolled behavior and state transitions |
| Events | Callback names, payload types and invocation conditions |
| Composition | Child/slot/compound-component behavior |
| Accessibility | Role, accessible name, keyboard and focus contract |
| Theme | Required semantic/component tokens and fallbacks |
| Responsive | Behavior at supported breakpoints and narrow widths |
| Metadata | Stable component ID, category, description and catalog-safe schema where applicable |
| Compatibility | Introduced/deprecated version and breaking-change policy |
| Tests | Unit, interaction, accessibility and visual regression coverage |

## 6. Initial component foundation

DEV-003 should establish a minimal, useful foundation, not attempt to implement the entire planned component catalogue. The initial list must be finalized against existing code and the atomic task file manifest. Candidate primitives include:
- Button
- Input
- Label
- Checkbox
- RadioGroup
- Select
- Switch
- Textarea
- Badge
- Separator
- Card
- Dialog
- Popover
- Tooltip
- Tabs
- DropdownMenu
- Alert
- Skeleton

This candidate list is a proposed first slice, not an owner-approved exhaustive component inventory. Avoid duplicating existing working components without first assessing their contracts.

## 6.1 Button action colours

`Button` in `@eaos/ui` keeps `default`, `secondary`, `outline`, and `ghost`. Two additional semantic variants are part of the shared contract:

- `success` — background `var(--color-success)`, foreground `var(--color-success-foreground)`. Use it for Save, Save and Close, Save and New, and other persistence-confirmation actions.
- `danger` — background `var(--color-danger)`, foreground `var(--color-danger-foreground)`. Use it for Cancel.

Hover and active states mix the same semantic fill toward black. Disabled state stays the shared Button disabled contract. Do not put hex colours on individual forms. Admin and CMS both resolve these tokens through `ThemeProvider`.

## 7. Component metadata

A component may expose catalog metadata through a stable, typed metadata contract. At minimum:
- Stable component ID.
- Public component name.
- Description.
- Category.
- Public export identifier.
- Supported variants and sizes.
- Required theme tokens.
- Responsive behavior descriptor.
- Accessibility notes.
- Property schema suitable for future Studio catalog inspection.

Metadata is descriptive and must not become an executable authorization mechanism. The future Studio component catalog must consume the governed metadata rather than define a competing schema.

## 8. Error and state behavior

- Invalid prop combinations should be prevented by TypeScript where possible and validated at runtime only where required.
- Disabled, loading, error, empty and selected states must be defined where applicable.
- Components must not swallow consumer callback errors or fabricate success.
- Async state orchestration remains the consumer's responsibility unless the component's explicit contract defines otherwise.
- Focus must be restored predictably after dialogs/popovers close.
- Components must not mutate caller-owned objects or arrays.

## 9. Testing requirements

- Type-level tests or compile-time consumer fixtures for public exports.
- Component rendering and interaction tests.
- Keyboard-only interaction tests for interactive components.
- Accessible-name and role assertions.
- Theme token consumption tests.
- Cross-application import-boundary test preventing direct foundation imports outside DruChi Elements.
- Compatibility smoke tests for all three React application consumers.
- Visual regression baseline for representative light/dark themes and Admin/CMS contexts where supported.

Exact test framework and command are inherited from the approved toolchain/current repository; do not add a new test dependency without approval.

## 10. Acceptance criteria

- All three applications can import approved components only through DruChi Elements exports.
- Direct shadcn/ui/Radix imports from consumer applications are prevented by architecture/lint/test enforcement.
- Public exports and TypeScript contracts are documented.
- Components do not leak foundation-specific types as required consumer types.
- Components consume active theme tokens and do not inject global styles.
- Accessibility and interaction expectations are documented and tested.
- No tenant/product business logic is embedded in shared components.
- Component metadata is typed and suitable for later Studio consumption.
- Existing consumer build/test boundaries remain intact.

## 11. Dependencies and open items

- Frontend workspace package graph and exact package names.
- Exact existing component inventory and implementation status.
- Tailwind configuration and token CSS ownership.
- Exact initial component slice and file manifest.
- Visual regression tooling availability.
- Theme context/provider contract from DTS-179/180.

These are review items. They must be resolved before implementation approval.

## 12. DEV-003A scope amendment — 2 December 2026

The text above remains draft v0.1. It is not approved by this note.

On 2 December 2026 the owner narrowed the DEV-003A acceptance boundary to the native Button public API. Record: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`. Adapter requirements in this draft, including a shadcn/Radix foundation and three-consumer compilation, are deferred for that A boundary. They are not deleted. This note does not approve DTS-177 and does not accept DEV-003A.
