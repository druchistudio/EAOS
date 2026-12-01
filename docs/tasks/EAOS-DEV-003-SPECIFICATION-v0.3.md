# EAOS-DEV-003 — DruChi Elements Foundation and Extended Component Capabilities

**Version:** 0.3  
**Prepared:** 1 December 2026  
**Status:** Parent scope and six child-increment scopes owner-approved; implementation remains gated per increment  
**Parent workstream:** Phase 2 — Repository and Project Foundation / DruChi Elements foundation  
**Baseline:** `EAOS-BASELINE-2026-12-01-POST-DEV002`  
**Working branch:** `feature/EAOS-DEV-003`

## 1. Objective

Establish and extend the EAOS-owned DruChi Elements React component foundation. SMP, DruChi Studio and tenant applications consume stable public DruChi Elements APIs and remain independent of shadcn/ui, Radix and TanStack implementation details.

The work is divided into six separately gated child increments. The parent task is a tracking and governance container; it is not blanket authorization to modify source code. Each child increment requires repository inspection, an exact file manifest, verification commands, and explicit implementation authorization before code changes.

## 2. Governing authority and sources

1. Owner-approved EAOS v1.1 architecture baseline.
2. EAOS v1.2 addendum, only where it explicitly clarifies or corrects v1.1.
3. Owner-approved TECH/REPO/ADR decisions and explicit owner clarifications.
4. DTS-109: TanStack Table is the initial headless advanced table engine direction; DruChi Elements owns the public `DataTable` API; TanStack-specific types remain internal; TanStack Virtual is optional and must be justified by measured performance.
5. Owner-approved EAOS Web Studio Architecture Plan v0.2 and Owner Approval Register v0.1 (26 November 2026), within their stated downstream-consumer boundaries.
6. DTS-177–181 and DTS-186 carried forward as draft specification documents from the existing DEV-003 package. They require the applicable owner/specification approval gate before implementation.
7. DTS-182–185 are identified in the EAOS Master Plan Batch I, but complete detailed DTS source documents were not present in the inspected DEV-003 v0.1/v0.2 package or the inspected project files. Their detailed technical content is therefore not fabricated in this revision. See `DTS-182-185-SPECIFICATION-STATUS.md`.

If a conflict exists, the EAOS architecture baseline and owner-approved decisions govern. Web Studio documents add downstream consumer compatibility requirements; they do not amend EAOS architecture or authorize Web Studio implementation.

## 3. Scope

### 3.1 Included across the parent workstream

- DruChi Elements public package boundary and explicit exports.
- Small initial component slice selected after repository inventory.
- Stable EAOS-owned TypeScript props, variants, sizes, state and callback contracts.
- Internal shadcn/ui/Radix adapter boundary.
- Versioned primitive, semantic and component token contract.
- Explicit and isolated Admin/CMS theme contexts.
- Eight typography options: `xxs`, `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, `xxxl`; multiplier mapping retained from the owner-confirmed specification: `0.8`, `0.9`, `0.95`, `1.0`, `1.1`, `1.2`, `1.4`, `1.6` respectively.
- Accessibility, keyboard, focus, responsive and compatibility baseline.
- Public component identity and descriptive, non-executable metadata for future Web Studio consumers.
- DruChi Elements-owned public DataTable API, advanced table behaviors and measured virtualization capability, subject to detailed DTS approval.
- DruChi Elements-owned reusable form controls and validation integration, subject to detailed DTS approval.
- Consumer import-boundary enforcement and tests.

### 3.2 Explicit exclusions

- Web Studio Element Registry, Blocks & Sections Registry, Design Composition Library, Visual Treatment Registry, Interaction Preset Registry or Page Renderer/runtime.
- Visual Layout Builder, catalog UI, industry variants and Batch J implementation.
- Block, Section and Page persistence, authoring workflows, grouping/ordering engine or schema implementation.
- Simple Content Editor, AI orchestration, page/website templates and generated React source/build pipeline.
- Theme Designer persistence/API changes or changes to existing Theme Designer storage.
- Full-width workspace layout.
- Application business components, tenant-specific business rules, authorization logic or data-fetching policy.
- Server, database, tenant AppConfiguration, provisioning or SaaS Management Platform changes.
- Tauri/Capacitor shell work.
- Arbitrary HTML, executable metadata, arbitrary CSS injection, dynamic source evaluation or consumer access to foundation internals.
- Foundation replacement, broad refactoring or unapproved dependency additions.
- DataTable or form contracts beyond the approved detailed DTS scope.

### 3.3 Web Studio boundary

Web Studio’s conceptual hierarchy remains Element → Block → Section → Page → Website. DEV-003 provides only DruChi Elements atomic component APIs and the specific component capabilities approved in its DTS documents. It does not implement Web Studio composition objects, registries, page persistence, renderer or authoring workflows.

The WS-DEC-002 Block/Section/Page creation and grouping investigation remains a Web Studio specification/implementation-planning responsibility. It is not a blanket prerequisite for independent DruChi Elements work. Any concrete dependency discovered during repository inspection must be documented and escalated; do not invent composition contracts in DEV-003.

## 4. Six owner-approved child increments

The owner instructed on 1 December 2026 to approve DEV-003A through DEV-003F. The increment scopes and their ordering/dependency plan are recorded as approved in `EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`.

| Child | Approved scope | DTS basis | Dependency / gate |
|---|---|---|---|
| DEV-003A — Public API and adapter boundary | Public package boundary, explicit exports, EAOS-owned public types, small repository-selected base component slice, internal shadcn/Radix adapter boundary and import-boundary tests | DTS-177, DTS-178 | First. Requires read-only repository inventory, component selection, exact manifest and approved verification commands. |
| DEV-003B — Tokens and Admin/CMS theme contexts | Versioned token contract, token resolution/validation and independent Admin/CMS theme context integration for the approved component slice | DTS-179, DTS-180 | Depends on A's approved public boundary and repository theme/token inventory. No Theme Designer persistence/API changes. |
| DEV-003C — Typography, accessibility and compatibility | Eight-option typography scale, accessibility/keyboard/focus/responsive baseline and downstream component compatibility metadata | DTS-181, DTS-186 and Web Studio compatibility matrix | Depends on the stable public API and token/theme contracts from A/B. |
| DEV-003D — DataTable API and advanced behavior | DruChi Elements-owned public DataTable API and specified advanced table behaviors; TanStack Table remains internal | DTS-182, DTS-183; DTS-109 direction | Requires complete DTS-182 and DTS-183 authoring/review/approval. Depends on A/B/C public component, theme and accessibility contracts. |
| DEV-003E — DataTable virtualization | Optional virtualization capability only where measured performance justifies it; keep TanStack Virtual behind DruChi Elements | DTS-184; DTS-109 direction | Depends on D and approved benchmark/test criteria. No virtualization dependency is to be added without evidence and approval. |
| DEV-003F — Forms and validation | Reusable DruChi Elements form controls and validation integration within the approved shared UI boundary | DTS-185 | Requires complete DTS-185 authoring/review/approval. Depends on A/B/C contracts; may be scheduled independently of D/E after these prerequisites are met and owner approves the revised sequence. |

### 4.1 Dependency policy

Default controlled sequence: A → B → C → D → E → F.

Hard dependencies:
- B depends on A.
- C depends on A and B.
- D depends on A, B and C, plus approved DTS-182/183.
- E depends on D, approved DTS-184, and measured evidence supporting virtualization.
- F depends on A, B and C, plus approved DTS-185. F does not inherently depend on DataTable increments D/E.

Any reordering or split must be supported by repository evidence and recorded in the implementation register with owner approval. A failed increment does not authorize the next increment.

## 5. Child-increment governance and implementation authorization

The owner's 1 December approval covers the six increment scopes and the parent roadmap. It does not waive the following per-increment gates:

1. The detailed DTS documents relevant to that increment are owner-approved. A/B/C DTS are carried forward as draft documents and must be explicitly approved before their implementation. DTS-182–185 must first be authored as complete detailed specifications and approved before D/E/F implementation.
2. The actual repository checkout is inspected. Paths, packages, exports, tests and toolchain are never inferred from this document.
3. Existing implementations and consumers are inventoried. Retain compliant existing code; do not replace working components merely for uniformity.
4. The exact initial component/API slice is identified.
5. An exact manifest is recorded: files to create, modify, and not touch.
6. Each Cursor implementation task normally changes 3–5 files. Any exception requires explicit owner approval and a rationale.
7. Existing package scripts and test commands are identified; do not add dependencies or frameworks without approval.
8. The child task has explicit acceptance criteria and verification commands.
9. The owner explicitly authorizes implementation of that child task after reviewing the manifest and readiness record.

**No exact source-code manifest is approved in v0.3.** This is intentional because the active local repository has not been inspected by this authoring process. Do not invent source paths.

## 6. Candidate components

The following are candidates, not automatic selection: Button, Input, Label, Checkbox, RadioGroup, Select, Switch, Textarea, Badge, Separator, Card, Dialog, Popover, Tooltip, Tabs, DropdownMenu, Alert and Skeleton.

The actual first slice must be selected after repository inventory. Do not implement the entire candidate list. Existing components that already satisfy the public contract should be retained and tested rather than replaced.

## 7. Public component contract

For each published component, the relevant DTS must define:
- Stable DruChi Elements component ID and export identifier.
- EAOS-owned public TypeScript props and exported types.
- Semantic variants, sizes, safe defaults and controlled/uncontrolled behavior.
- Callback/event names and payload contracts.
- Supported theme contexts and required token keys.
- Responsive behavior descriptor.
- Accessibility semantics, keyboard/focus behavior and limitations.
- Component/API version and compatibility/deprecation status.
- Typed, bounded, descriptive, non-executable metadata where required.

Consumers import from DruChi Elements public exports only. shadcn/ui, Radix and TanStack implementation types must not leak through the consumer-facing API.

## 8. Design-token and theme contract

- Primitive, semantic and component token layers.
- Typed and versioned canonical token dictionary.
- Explicit Admin/CMS context selection supplied by the host.
- Required/optional token validation and documented fallback behavior.
- No cross-context token leakage or global style side effects.
- Preview and runtime use the same resolver where the existing approved architecture provides those capabilities.
- No Theme Designer persistence/API changes in DEV-003.

The canonical token key set and exact runtime integration are subject to the approved DTS and repository inspection; illustrative names are not a frozen dictionary.

## 9. Typography contract

Eight user-facing options and their confirmed multipliers:

| Option | Multiplier |
|---|---:|
| `xxs` | 0.8 |
| `xs` | 0.9 |
| `sm` | 0.95 |
| `md` | 1.0 |
| `lg` | 1.1 |
| `xl` | 1.2 |
| `xxl` | 1.4 |
| `xxxl` | 1.6 |

Admin and CMS settings remain independent. Typography scaling must not scale root rem or layout geometry. Test forms, tables, dialogs, menus and other supported components at all eight settings.

## 10. DataTable and forms boundaries

### 10.1 DataTable

DTS-109 direction is authoritative: DruChi Elements owns the public `DataTable` API and public types; TanStack Table is the initial headless engine; TanStack-specific types stay internal; TanStack Virtual is optional and requires measured performance justification. Server-side filtering, sorting, pagination, selection, authorization and bounded data loading require explicit detailed contracts.

DTS-182 and DTS-183 must define the public API and advanced behavior. DTS-184 must define virtualization criteria and behavior. This v0.3 parent document does not substitute for those detailed DTS documents.

### 10.2 Forms and validation

DTS-185 must define the reusable form/control surface, validation integration, typed field contracts, accessibility behavior, error presentation and the boundary between shared presentation controls and application-owned business validation. No application business rules, authorization decisions or server persistence behavior are moved into DruChi Elements.

## 11. Security and isolation

- DruChi Elements is presentation infrastructure, not an authorization boundary.
- Components do not decide whether a user or tenant may perform a business action.
- No secret values or sensitive configuration are exposed through component metadata.
- No server implementation dependency is introduced into frontend UI packages.
- SMP employee identity and tenant identity remain separate.
- Consumer applications cannot bypass public APIs to import foundation internals.
- Table and form components do not replace application/API authorization or server-side validation.

## 12. Acceptance criteria across DEV-003

- Consumers use DruChi Elements public exports.
- Foundation-specific imports are confined to the approved internal boundary and enforced by tests.
- Public types and metadata are stable, bounded and non-executable.
- Admin and CMS theme contexts are explicit and isolated.
- Typography options and exact multipliers are implemented and tested.
- Keyboard, focus, responsive and accessibility behaviors are verified.
- DataTable API and advanced behaviors meet approved DTS-182/183 contracts.
- Virtualization is introduced only if DTS-184 benchmarks justify it.
- Form controls and validation meet approved DTS-185 contracts.
- SMP, DruChi Studio and the applicable tenant consumer compile against the public API.
- No unapproved dependency, scope expansion, persistence change or architecture deviation is introduced.
- Actual verification commands and outputs are recorded; no result is claimed without execution.

## 13. Verification and evidence

Exact commands must be taken from the repository's existing scripts after inspection. Expected categories include:
1. Shared UI TypeScript typecheck.
2. Shared UI unit/interaction tests.
3. Public consumer fixture compile.
4. Foundation import-boundary architecture test.
5. Token/theme isolation tests.
6. Typography, keyboard, focus and accessibility checks.
7. DataTable behavior tests and measured performance benchmarks for E.
8. Form and validation tests for F.
9. Builds/typechecks for affected consumers.
10. Reviewable UI output/screenshots at owner-agreed checkpoints.

Do not add a new test framework, benchmark dependency or accessibility dependency without approval.

## 14. First actionable step

Run the read-only repository inventory defined in `docs/implementation/DEV-003A-REPOSITORY-INVENTORY-PROMPT.md`. It must not modify files, install dependencies, generate scaffolding, or implement components.

After reviewing that inventory:
- select the DEV-003A component slice;
- finalize the exact 3–5-file manifest and verification commands;
- issue a DEV-003A readiness/implementation authorization record;
- implement only DEV-003A;
- show the actual working UI output and verification evidence for owner review before any subsequent increment.
