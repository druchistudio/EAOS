# EAOS-DEV-003B — Tokens and Theme Context

**Version:** 0.1 | **Status:** Draft for owner approval  
**Parent:** EAOS-DEV-003 — DruChi Elements  
**Specification basis:** DTS-179 and DTS-180  
**Dependency:** DEV-003A accepted  
**Implementation authorization:** Not granted

## 1. Objective
Establish the EAOS-owned, typed and versioned design-token contract and runtime token resolution consumed by DruChi Elements. Establish explicit, independent Admin and CMS theme contexts so shared React primitives can be reused without theme leakage.

Extend the actual existing shared frontend packages and preserve working code. Do not create a parallel design system or infer repository paths before inspection.

## 2. Governing authority
1. Owner-approved EAOS v1.1 architecture baseline.
2. EAOS v1.2 addendum where it explicitly clarifies/corrects v1.1.
3. Owner-approved technical/repository decisions, including TECH-022 and REPO-015.
4. Owner-approved EAOS-DEV-003 v0.3 and DEV-003 increment plan.
5. This approved specification and DTS-179/DTS-180.
6. Repository evidence and approved task manifest.

## 3. Scope

### Included
- Inventory and governed extension of the existing design-token package.
- Primitive, semantic and component token layers.
- Canonical typed token dictionary with explicit contract version.
- Token value/type validation.
- Token resolution for the active theme context.
- Required/optional token classification and documented same-context fallback.
- Independent Admin and CMS theme contexts and token namespaces.
- Explicit context selection/binding for shared DruChi Elements components.
- Context isolation tests, including multiple contexts where supported.
- Runtime consumption by the accepted Button as first integration target, subject to inventory.
- Component token requirement metadata for future compatibility checks.
- Preview-versus-applied theme distinction at runtime-contract level only.
- Tests and documentation using existing toolchain.

### Excluded
- Theme Designer UI redesign/workflow implementation.
- Theme Designer persistence, API, storage, publishing or version-history changes.
- AppConfiguration or tenant database changes.
- Server, SMP, provisioning, identity or authorization changes.
- Web Studio registries, renderer, visual builder, Block/Section/Page schemas or composition engine.
- Full typography implementation (DEV-003C / DTS-181).
- DataTable, advanced DataTable, virtualization and Forms/validation (DTS-182–185).
- Full component catalogue or new component families.
- Arbitrary CSS injection, runtime code generation or executable token metadata.
- Global styles affecting unrelated applications/plugins.
- New package, framework, dependency or architectural boundary without explicit approval.
- Broad refactoring or replacement of working token/theme code.

## 4. Architecture requirements

### 4.1 Three token layers
1. **Primitive:** raw palette, spacing, typography primitives, radius and elevation.
2. **Semantic:** intent-based values such as background, foreground, primary, muted, border, destructive and focus.
3. **Component:** component-specific values such as button height/radius, input border, table row height and card shadow.

Theme-aware components consume semantic/component tokens. They must not hardcode theme-specific values or depend directly on primitive palette choices unless their contract requires it.

### 4.2 Canonical token dictionary
The dictionary is EAOS-owned, typed, machine-validatable, versioned and documented. Each token definition records stable key, layer, value type/accepted format, description, required/optional status, supported contexts, default/fallback policy and compatibility/deprecation status.

The exact canonical token names and physical TypeScript/CSS representation must be reconciled with the repository during inspection. Architecture examples are not an exhaustive final dictionary.

### 4.3 Value validation
Support typed values appropriate to token categories: color, length/size, numeric scale, font family/weight, line-height, letter-spacing, shadow/elevation and radius. Reject malformed values, unsupported units, invalid references, cycles and unsupported types. No expression evaluation or arbitrary code in token data.

Detailed accepted value grammar must be proposed from the existing stack. Any dependency or public-contract change requires owner approval.

### 4.4 Versioning and compatibility
- Token contract version is independent of component API version.
- Components declare minimum compatible token version and required token keys.
- Breaking changes require explicit version/deprecation policy.
- Unknown token keys do not become executable CSS.
- Missing required tokens are validation errors.
- Optional fallback is documented and deterministic.

### 4.5 Resolver
The resolver must:
- Resolve only within the explicitly active theme context.
- Resolve primitive → semantic → component relationships deterministically.
- Detect missing references, cycles, invalid types and unsupported values.
- Distinguish required and optional tokens.
- Apply only documented same-context fallbacks for optional tokens.
- Never borrow values from the other theme context.
- Prevent plugin/component token declarations from injecting global CSS or overriding protected platform constraints.
- Produce identical preview/runtime results for identical input and resolver version.

Exact precedence among platform defaults, product defaults, theme values and component-level values is an owner decision in the approval register. Do not invent or implement precedence before approval.

## 5. Admin and CMS contexts

### 5.1 Separate contexts
- **Admin Theme:** authenticated navigation, forms, tables, dialogs, dashboards, reports and workspaces.
- **CMS Theme:** public websites, storefronts, landing pages, public forms, catalog pages and CMS content blocks.

Each has its own theme configuration, token namespace and effective resolution. Admin must not implicitly become CMS or vice versa.

### 5.2 Shared components
A component declares supported context(s) and token requirements. A shared primitive may be reused only when it consumes the active context's semantic tokens. Do not infer context from URL, hostname or product name. Do not create competing provider systems.

The precise React provider/hook/adapter API is finalized after inspecting the existing package and consumers.

### 5.3 Isolation
Tests prove:
- Admin resolves Admin tokens only.
- CMS resolves CMS tokens only.
- Neither context mutates/leaks into the other.
- Independent values coexist where the React tree permits.
- Missing required tokens do not cross-fallback.
- Optional fallback remains within the active context.
- No global CSS selector or mutable singleton causes leakage.

### 5.4 Preview and apply
The runtime contract distinguishes candidate/preview theme from currently applied theme. Preview must not silently persist or publish. Use identical validation/resolution rules for preview and runtime. No Theme Designer persistence/API/save/publish/history workflow is included.

## 6. Button integration
Button is the first integration target because DEV-003A established its public export and Studio preview. Inspect current Button token dependencies, temporary Studio `@theme`, existing design-token overlap, non-breaking context consumption, and how Button receives explicit Admin/CMS context.

Prefer the smallest vertical slice: canonical tokens → context-specific resolution → Button consumption → isolation tests. Do not expand the component slice automatically.

The temporary DEV-003A-2 Studio theme must not be treated as the final token system. Inspect and recommend whether to retain, adapt or remove it later; any change must be in the approved manifest.

## 7. Consumer compatibility
Consumers import through the DruChi Elements public package. Identify actual consumers; do not claim SMP or tenant apps are ready if absent. Do not add theoretical consumers just to satisfy a list.

## 8. Required tests
Propose tests for dictionary/version, value validation, resolution, required/optional behavior, unknown tokens, cycles, Admin/CMS isolation, no cross-context fallback, multiple contexts, preview/runtime parity, Button under both contexts and public import boundaries. Use existing framework; no unapproved test dependencies.

## 9. Deliverables
Approved DTS-179/DTS-180; exact implementation manifest; versioned token contract; resolver/validation; explicit Admin/CMS context contract; Button integration; tests; evidence-based verification report; governance updates using repository conventions.

## 10. Definition of Ready
Owner approval of specification/DTS and approval-register decisions; read-only repository inspection; current package/theme inventory; exact 3–5-file manifest; confirmed commands; dependencies/exclusions; no unresolved architecture issue; separate implementation authorization.

## 11. Acceptance
Typed/versioned canonical contract; correct three-layer resolution; deterministic required/optional behavior; independent Admin/CMS namespaces; no context/global style leakage; preview/runtime parity; Button uses active context without unnecessary public API change; A-1/A-2 behavior preserved; no persistence/server/database changes; no unapproved dependencies; complete evidence.

## 12. Stop conditions
Stop for owner direction if package structure conflicts, duplicate systems would be created, isolation requires new package/dependency/global CSS/persistence/API change, precedence is unresolved, Button requires breaking change, or more than five files are needed for an atomic task. Propose split tasks and exact manifest; do not proceed without approval.

**No source implementation is authorized by this specification.**
