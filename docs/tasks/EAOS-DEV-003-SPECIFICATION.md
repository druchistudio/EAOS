# EAOS-DEV-003 — DruChi Elements Public Components and Theme-Token Integration

**Task ID:** EAOS-DEV-003  
**Version:** 0.1  
**Status:** Specified candidate — owner review required; not approved for implementation  
**Parent workstream:** Phase 2 — Repository and Project Foundation / DruChi Elements foundation  
**Prepared:** 22 November 2026

## 1. Objective

Establish the first governed DruChi Elements public component foundation and connect it to the EAOS-owned design-token/theme contracts. SMP, DruChi Studio and tenant applications must consume the public DruChi Elements API and remain independent of shadcn/ui/Radix implementation details.

## 2. Scope

### Included
- Public package boundary and explicit exports.
- Initial bounded component slice, reconciled with existing code.
- Stable public TypeScript prop and variant contracts.
- Internal shadcn/ui/Radix adapter boundary.
- Primitive/semantic/component token contract and runtime consumption.
- Explicit Admin/CMS theme context isolation.
- Eight typography options, with `xxxl = 1.6`.
- Accessibility, keyboard, responsive and compatibility requirements.
- Consumer import-boundary enforcement and tests.

### Excluded
- Full component catalogue.
- DataTable API/advanced behavior/virtualization (DTS-182–184).
- Forms and validation system (DTS-185).
- Visual Layout Builder, component catalog implementation and industry variants (Batch J).
- Theme Designer persistence/API changes.
- Full-width workspace layout.
- Application business components, tenant-specific business rules or authorization logic.
- Server, database, tenant AppConfiguration or provisioning changes.
- Tauri/Capacitor shell work.
- Foundation replacement or broad refactoring.

## 3. Governing sources

- EAOS v1.1 approved architecture baseline.
- EAOS v1.2 approved architecture updates, especially theme and typography sections.
- Owner clarification dated 22 November 2026: eight typography choices; `xxxl = 1.6`.
- TECH-022: EAOS-owned, library-independent DruChi Elements; shadcn/ui initial foundation behind stable APIs.
- REPO-015 and approved repository structure: shared frontend packages; `src/shared/frontend/ui/` and `src/shared/frontend/design-tokens/`.
- EAOS Engineering Governance, especially sections 1–10.
- Master Plan v1.5, Batch I, DTS-177–186.
- DTS-109: consumer-facing DataTable belongs to DruChi Elements; TanStack Table is internal.

## 4. Dependencies and preconditions

Required before implementation:
1. Owner review/approval of the relevant DTS specifications in this package.
2. Existing checkout inspection to identify current package names, files, exports, tests and component inventory.
3. Confirmation of exact initial component slice and avoidance of duplicate/replacement work.
4. Confirmation of theme provider/context currently present and whether it is prototype-only.
5. Confirmation of existing toolchain and test commands; no new dependencies assumed.
6. Final exact implementation file manifest, with no more than 3–5 files per atomic Cursor task unless an owner-approved exception is recorded.
7. Any public API or architecture deviation must be raised as a separate decision, not silently included.

## 5. Proposed atomic implementation increments

The following is a task decomposition proposal, not additional approved tasks:

| Increment | Objective | Specification basis | Gate |
|---|---|---|---|
| DEV-003A | Public package exports and stable base component contracts | DTS-177, DTS-178 | Exact current package/file manifest |
| DEV-003B | Token contract and Admin/CMS theme context integration | DTS-179, DTS-180 | Token dictionary/context contract approved |
| DEV-003C | Typography scale and accessibility/compatibility baseline | DTS-181, DTS-186 | Eight-option scale and test matrix approved |

Each increment must be separately approved with an exact 3–5-file manifest and verification commands. The owner may choose to retain EAOS-DEV-003 as a parent tracking item with atomic child tasks, but the register must not treat the parent as blanket implementation authorization.

## 6. Proposed initial component slice

Candidate primitives only; final selection depends on repository inspection:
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

Do not implement all candidates automatically. Existing components may already satisfy requirements and should be assessed rather than replaced. The final first slice should be deliberately small and validated across all three applications.

## 7. Contracts

### 7.1 Public component contract
- EAOS-owned names and props.
- Explicit exports.
- Exported TypeScript types.
- Semantic variants/sizes.
- Defined controlled/uncontrolled behavior.
- Documented events and callback payloads.
- Accessible semantics and keyboard behavior.
- Responsive behavior.
- Theme token requirements.
- Component metadata where appropriate.
- Compatibility/deprecation policy.

### 7.2 Theme/token contract
- Primitive, semantic and component token layers.
- Typed/versioned canonical token dictionary.
- Explicit Admin/CMS theme context.
- Required/optional token validation and documented fallback.
- No cross-context token leakage.
- Theme preview and runtime use the same resolver.
- No global style side effects.

### 7.3 Typography contract
- Eight user-facing options: `xxs`, `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, `xxxl`.
- `xxxl = 1.6`.
- Owner-confirmed working multiplier mapping: `0.8`, `0.9`, `0.95`, `1.0`, `1.1`, `1.2`, `1.4`, `1.6` for `xxs` through `xxxl`.
- Admin/CMS independent scales.
- rem-based typography tokens; root rem and layout geometry remain independent.

## 8. Security and isolation

- DruChi Elements is presentation infrastructure, not an authorization boundary.
- Components do not decide whether a tenant/user may perform a business action.
- Do not expose secret values or configuration data through generic component metadata.
- No server implementation dependencies in frontend UI packages.
- SMP employee identity and tenant identity remain separate.
- Plugin components must use declared extension points and scoped tokens.
- Consumer applications cannot bypass public APIs to import foundation internals.

## 9. Exact file manifest — status

**Not finalized; implementation approval is blocked pending checkout inspection.**

The approved structural ownership boundaries are:
- `src/shared/frontend/ui/`
- `src/shared/frontend/design-tokens/`
- `tests/` under the approved client/package test ownership.

The source documents do not identify the current exact files, package manifests, public export files, component implementation files or existing tests in the active checkout. This conversation does not provide a mounted repository tree. Therefore no exact source-code paths are invented here.

Before owner approval, the task preparation step must inspect only the relevant approved package directories and list:
- Exact files to create.
- Exact files to modify.
- Exact files not to touch.
- Existing tests to extend and new test files.
- Package manifests only if already within the approved scope.
- Exact verification commands.

Each atomic increment must stay within 3–5 changed files, or document the technical dependency and obtain explicit owner approval for an exception.

## 10. Acceptance criteria

### API and package boundary
- All three applications consume components through DruChi Elements exports.
- Direct shadcn/ui/Radix imports outside the internal foundation boundary are prohibited and tested.
- Public types do not leak foundation-specific required types.
- No application-specific business rules are embedded in shared components.

### Theme and tokens
- Token layers and types are documented.
- Admin and CMS contexts are explicit and isolated.
- Components consume active-context semantic/component tokens.
- Missing required tokens are validated; optional fallback is documented.
- No global CSS leakage occurs.

### Typography/accessibility
- Eight choices are exposed; `xxxl` is exactly 1.6.
- Admin/CMS settings remain independent.
- Layout geometry is not scaled by the typography preference.
- Keyboard, focus, labels, contrast, responsive and enlarged-text behaviors are tested.

### Consumers and quality
- SMP, DruChi Studio and tenant application compile against the public API.
- Relevant unit/interaction/accessibility/visual tests pass.
- No unapproved dependency or public contract is introduced.
- Actual commands and outputs are recorded.

## 11. Verification plan

Exact commands must be copied from the existing root/package scripts after checkout inspection. Expected verification categories:
1. TypeScript typecheck for the shared UI package.
2. Shared UI unit/interaction tests.
3. Design-token/theme contract tests.
4. Architecture test preventing forbidden foundation imports.
5. Build/typecheck for SMP, DruChi Studio and tenant application.
6. Accessibility and visual regression checks available in the approved toolchain.

Do not claim verification until commands are run and observed. Do not add a new test framework or accessibility dependency without approval.

## 12. Risks and deferred work

- Existing prototype components may have incomplete or duplicated contracts.
- The current repository may not yet have a finalized package graph or pinned frontend toolchain.
- Admin/CMS theme context may be prototype-only; integration must not silently change Theme Designer persistence.
- Typography's remaining seven numeric multipliers require explicit confirmation before canonical freeze.
- DataTable and form contracts remain separate DTS specifications.
- Visual builder metadata requirements belong to Batch J and must not be prematurely expanded here.

## 13. Definition of Ready

DEV-003 is ready for implementation approval only when:
- DTS-177, 178, 179, 180, 181 and 186 are owner-approved or explicitly accepted as the governing subset.
- The remaining typography multipliers are confirmed or explicitly retained as non-frozen defaults.
- The initial component slice is approved.
- The current checkout has been inspected.
- Each atomic increment has an exact 3–5-file manifest.
- Existing verification commands are identified.
- No blocking architecture decision remains.

## 14. Current decision request

Owner review is requested for:
1. The scope boundary and proposed DEV-003A/B/C decomposition.
2. The DTS drafts in this package.
3. The proposed initial component slice after existing-code review.
4. Whether the heading-size defaults and font-family catalog should use proposed defaults or receive a separate owner-defined scale.

No implementation authorization is requested or implied by this draft.
