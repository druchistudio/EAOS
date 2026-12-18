# EAOS — Canonical DruChi Lookup Governance

## 1. Document control

| Field | Value |
|---|---|
| Document title | EAOS Canonical DruChi Lookup Governance |
| Version | 1.0 |
| Status | Owner-approved governance baseline |
| Effective date | 2026-12-18 |
| Scope | Entire EAOS platform |
| Authority | EAOS architecture and shared-component governance |
| Implementation evidence | `docs/architecture/governance/EAOS-Canonical-DruChi-Lookup-Implementation-Report.md` |

---

## 2. Purpose

EAOS requires a single canonical DruChi Lookup component so that every application, plugin and metadata-driven form presents the same selection experience, shares one data-integration path, and inherits the same security, validation and accessibility behavior.

A single implementation provides:

- Consistent user experience across Studio, Commerce, Academy, SMP and plugins.
- Centralized interaction and presentation behavior.
- Reusable lookup data-provider integration.
- Consistent authentication, authorization and tenant isolation.
- Consistent value-binding and validation contracts.
- Centralized maintenance and regression coverage.
- Prevention of duplicate or divergent Lookup implementations.

---

## 3. Mandatory single-component rule

**EAOS SHALL HAVE EXACTLY ONE CANONICAL DRUCHI LOOKUP COMPONENT.**

All applications, plugins, modules and metadata-driven forms must consume the same canonical implementation exported from `@eaos/ui` as `Lookup`.

No parallel, duplicate, alternative or application-specific Lookup components are permitted.

This rule applies to all future development.

Forbidden examples include:

- A second searchable dropdown marketed as “Lookup v2”.
- An application-local `LookupField` that reimplements Combobox behavior.
- A plugin-owned Lookup control.
- A separate “remote Lookup” package that competes with the canonical control.
- Copying Lookup source into a consuming application.

---

## 4. Ownership and responsibilities

| Party | Responsibility |
|---|---|
| EAOS | Owns the canonical Lookup contract, metadata field component `"lookup"`, and platform integration rules. |
| DruChi Elements (`@eaos/ui`) | Owns the public `Lookup` component and approved shared UI primitives. |
| shadcn/ui / Radix / cmdk | Provide **internal** implementation primitives only (Popover, Command family). |
| Lookup data providers | Supply records through existing runtime lookup/query contracts. |
| Plugins | Own business entities and business rules; consume Lookup; do not own Lookup UI. |
| Applications | Consume the canonical Lookup through Form View / metadata rendering. |
| Entity Workspace | Retains workspace hosting responsibilities; does not own Lookup presentation. |
| List View Engine | Retains Choose / list selection responsibilities. |

---

## 5. Approved internal implementation

The canonical DruChi Lookup uses the established shadcn/ui Combobox composition **internally**:

- Popover
- PopoverTrigger
- PopoverContent
- Command
- CommandInput
- CommandList
- CommandEmpty
- CommandGroup
- CommandItem

These primitives live under `src/shared/frontend/ui/src/foundation/` and are **not** public application APIs.

They must not be re-exported as independent Lookup implementations.

The only public Lookup export is:

- Package: `@eaos/ui`
- Symbol: `Lookup`
- Source: `src/shared/frontend/ui/src/lookup.tsx`

---

## 6. Internal search requirement

The search field must be integrated inside the open Combobox dropdown as `CommandInput`.

A separate search input box outside the dropdown is **not** permitted for Lookup.

### Local search

- Case-insensitive matching.
- Trim leading and trailing spaces.
- Match configured option label and id.
- Preserve the selected entity id when the current filter hides that option from the open list.

### Remote search

- Use the existing lookup data-provider / API contract.
- Pass search terms through the existing query mechanism when wired by the consumer.
- Do not download the entire database solely to filter in the browser when a remote contract exists.
- Prevent stale asynchronous responses from replacing newer results.
- Preserve loading and empty-result states.
- Preserve tenant and application-instance context.

Do not introduce a separate global search engine or lookup cache owned by Lookup UI.

---

## 7. Architecture boundary

**Replace the internal composition of the existing DruChi Lookup component, not the EAOS Lookup architecture.**

Preserved without redesign:

- Form View Engine responsibilities.
- Entity Workspace responsibilities.
- Lookup metadata contracts (`component: "lookup"`, `lookupEntityId`).
- Lookup data-provider contracts (`loadLookups`, runtime lookup endpoints).
- Authentication and authorization integration.
- Tenant and application-instance isolation.
- Existing Choose / List View workflow.
- Existing public value-binding contracts (`value` / `onValueChange` / optional `binding`).

DataTable search remains a separate concern and continues to use DruChi Elements `Input`. Lookup search uses CommandInput inside the Combobox and must not replace DataTable search.

---

## 8. Consumer rules

All EAOS consumers must import Lookup from `@eaos/ui`.

Prohibit:

- Application-specific Lookup components.
- Plugin-specific Lookup components.
- Duplicate searchable dropdowns for metadata lookup fields.
- Separate alternative Lookup engines.
- Independent Lookup state/data implementations that bypass the canonical component.
- Copying Lookup source code into consumer applications.
- Direct consumer imports of `@radix-ui/*`, `cmdk`, or foundation Popover/Command modules for Lookup purposes.

---

## 9. Extension rules

Future Lookup requirements must extend the canonical component.

Examples:

- Remote search.
- Local search.
- Single selection (current baseline).
- Additional selection modes only if explicitly approved.
- Clear selection.
- Loading and empty states.
- Create-new workflows, if supported by platform policy.
- Choose from List View (existing companion action).
- Accessibility improvements.
- Performance improvements.

Do not introduce another component for a new Lookup feature.

---

## 10. Theming and design-system requirements

Lookup must reuse EAOS theme tokens, typography roles, spacing and accessibility conventions already used by form controls:

- Trigger styling aligned with `textControlClass` / `controlSurfaceStyle` / `inputTextStyle`.
- Semantic colors via CSS variables (`--color-surface`, `--color-foreground`, `--color-focus`, `--color-danger`, `--color-primary`, …).
- Light and dark theme compatibility through existing ThemeProvider / treatment roots.
- Disabled, read-only, invalid and pending presentations.
- No separate Lookup-only visual theme.

---

## 11. Data and security requirements

- Store and emit the entity identifier required by the existing contract; do not replace id with label-only storage.
- Preserve tenant isolation and application-instance context on remote queries.
- Use the authenticated API client already required by runtime services.
- Enforce existing permission checks outside Lookup UI.
- Protect against stale remote responses.
- Prevent cross-tenant data leakage.

---

## 12. Testing requirements

Every Lookup change must verify:

- Canonical component usage (`@eaos/ui` `Lookup`).
- No duplicate Lookup implementations.
- Integrated CommandInput search interaction.
- Selection behavior (id + label).
- Remote query hooks where applicable.
- Choose workflow preservation.
- Authentication context for Choose / queries.
- Tenant isolation for remote lookups.
- Theme compatibility.
- Accessibility baselines (combobox, focus, disabled/readonly/invalid).
- Regression coverage in Studio and application suites.

---

## 13. Architecture review and enforcement

Any new Lookup implementation found in an application, plugin or shared package is an architecture violation.

Code review must verify that new requirements extend the canonical component.

A new Lookup component or a change to Lookup architecture requires explicit owner authorization. Normal feature enhancements to the canonical component do not require a new approval cycle when this governance document remains satisfied.

Automated enforcement includes `src/clients/web/druchi-studio/src/elements/lookup-architecture.test.ts`.

---

## 14. Migration and compliance

Consumers must migrate to `@eaos/ui` `Lookup`.

### Completed in the 2026-12-18 implementation

| Former implementation | Disposition |
|---|---|
| Application-local `LookupField` in `FormView.tsx` (Input + Select search composition) | Removed. Form View now renders canonical `Lookup`. |
| Separate external search box for lookup fields | Removed. Search is CommandInput inside the open Combobox. |
| Competing public Combobox / SearchInput exports | Not introduced. |

Legitimate non-Lookup controls (static `Select`, DataTable search `Input`, Studio configuration selects) remain.

---

## 15. Final governance statement

**One EAOS platform. One canonical DruChi Lookup. No parallel implementations.**
