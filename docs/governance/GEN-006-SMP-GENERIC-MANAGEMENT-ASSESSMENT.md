# GEN-006.1 — SMP Generic Management Baseline Assessment

**Status date:** 2026-12-28  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Generic`  
**Work package:** GEN-006 — SMP Generic Management  
**Task:** GEN-006.1 — Current-state inventory and genericity boundary assessment  
**Status:** Assessment completed; implementation not started

---

## 1. Objective

Establish an evidence-based baseline of the current SaaS Management Platform (SMP) server implementation before changing contracts or code. Identify which responsibilities are platform-generic, which are Admin Shell-specific platform capabilities, and which contain fixed assumptions that should be reviewed for multi-product operation.

This task is an assessment and governance deliverable. It does not authorise code changes, endpoint changes, schema changes, migration resets, or production behaviour changes.

## 2. Scope inspected

The following repository areas were inspected on `EAOS-DruChi-Studio-Generic`:

- `src/server/EAOS.SaaSManagement`
- `src/server/EAOS.SaaSManagement.Host`
- The SaaS Management project and host project references.
- Existing Admin Experience, AppConfiguration, and Theme catalogue model/API surfaces.

The project currently contains these domain areas:

| Area | Current location | Observed responsibility |
|---|---|---|
| Admin Experience | `EAOS.SaaSManagement/AdminExperience` | Admin asset catalogue, lifecycle, validation, policy and application/tenant scope |
| App Configuration | `EAOS.SaaSManagement/AppConfiguration` | Application configuration models and value rules |
| Themes | `EAOS.SaaSManagement/Themes` | Admin theme catalogue, versions, assignment and audit |
| Admin Experience HTTP | `EAOS.SaaSManagement.Host/AdminExperience` | Admin Experience HTTP API and identity integration |
| App Configuration HTTP | `EAOS.SaaSManagement.Host/AppConfiguration` | App configuration HTTP API |
| Theme HTTP | `EAOS.SaaSManagement.Host/Themes` | Admin theme HTTP API |
| Host composition | `EAOS.SaaSManagement.Host/Program.cs` | DI, persistence selection, identity, seeding, middleware, CORS, startup migration and endpoint composition |

The `EAOS.SaaSManagement` project references `EAOS.Contracts`; the host references the SaaSManagement and Infrastructure projects. The SaaSManagement project README describes the project as a reserved boundary whose implementation is being added in bounded tasks. The current source tree nevertheless contains the domain implementations listed above.

## 3. Findings

### Finding SMP-GEN-001 — Admin Experience catalogue combines multiple asset domains with Admin Shell runtime policy

**Evidence:**

- `AdminExperienceModels.cs` defines asset types for Template, Theme, VisualTreatment, Element, Block, Section, PageTemplate and WebsiteTemplate.
- The same file defines `AdminRuntimeContract`, including shell runtime version, asset schema version, platform fallback template/theme keys, Admin Shell layout contracts, an approved font stack, and typography scale bounds.
- `AdminExperienceCatalogueService.cs` handles asset lifecycle, versioning, policy, validation, publishing and application/tenant scope.

**Assessment:**

The asset catalogue is broader than an Admin Shell catalogue because it includes website composition asset types. The runtime compatibility contract, layout list, fallback keys, and typography rules are explicitly Admin Shell concerns. They may be valid platform-owned contracts, but their ownership and extension model must be distinguished from the generic asset catalogue.

**Risk to resolve:**

A single catalogue service and model file can cause Admin Shell runtime assumptions to become implicit requirements for non-admin assets. Conversely, treating all assets as arbitrary generic JSON would weaken the existing governed validation and compatibility guarantees.

**Direction for review:**

Keep asset lifecycle and reference/publishing governance generic where justified. Keep Admin Shell runtime compatibility and layout contracts explicitly owned by the Admin Shell/platform contract. Determine whether asset-type-specific validation and compatibility are registered through governed contracts rather than expanding a hard-coded switch or introducing a second metadata system.

### Finding SMP-GEN-002 — Theme catalogue has fixed Admin/global ownership semantics

**Evidence:**

- `ThemeCatalogueRules` declares `OwnerType = "EAOS"`, `PublishingScope = "Global"`, `Kind = "admin-theme-catalogue"`, and a fixed default theme key.
- `ThemeRow` defaults `Applicability = "admin"`.
- The HTTP API is mounted at `/api/v1/admin-themes`.
- The API rejects tenant query/header context because trusted tenant context is not available.
- The separate AppConfiguration rule `AdminThemeConfigurationRules` validates `theme.admin`, requires admin context, and contains a fixed list of approved presets.

**Assessment:**

The current theme implementation is specifically an Admin Theme catalogue, not a general application theme service. Its global owner, admin applicability, route naming, configuration key, and preset validation are explicit assumptions.

**Risk to resolve:**

If this catalogue is treated as the platform's universal theme management capability, application products may inherit Admin Shell-specific schema and lifecycle assumptions. If it remains Admin Shell-specific, its ownership and relationship to generic application asset management need to be explicit.

**Direction for review:**

Do not silently generalise the current Admin Theme schema or route. Define whether the current capability remains a platform-owned Admin Theme service and identify the separate governed extension point, if any, for application-owned themes. Do not add tenant theme support until trusted tenant context, authorization, and routing exist.

### Finding SMP-GEN-003 — App Configuration value rules need ownership classification

**Evidence:**

- The AppConfiguration domain includes `AdminThemeConfigurationRules` with a fixed `theme.admin` key, Admin context, schema version and approved preset list.
- AppConfiguration is a platform management concern, while individual configuration definitions and value semantics may be application-owned or platform-owned depending on the contract.

**Assessment:**

The inspected Admin Theme rule is platform/Admin Shell-specific. The current evidence is insufficient to classify every AppConfiguration key and rule in the complete domain.

**Direction for review:**

Inventory all configuration keys, their owners, schemas, validators, storage scope, and consumers. Distinguish platform-owned configuration from application-product-owned configuration. Preserve the established rule of one AppConfiguration table per application product in each tenant database. Do not move application-owned data into SMP's platform database or introduce a parallel schema registry.

### Finding SMP-GEN-004 — Host composition currently binds several Admin Experience-specific concerns directly

**Evidence:**

- `Program.cs` directly registers Admin Experience host options, separation-of-duties policy, seeding options, authorizer, identity composition, hosted seeder, and API mapping.
- The same host directly registers AppConfiguration and Theme catalogue stores/services and maps their APIs.
- Persistence is selected based on the presence of the SaaS Management connection string; unconfigured stores are registered otherwise.
- Startup migration is executed when the connection string is configured.

**Assessment:**

The host composition root is responsible for multiple platform management capabilities, but Admin Experience-specific identity and seeding are directly composed in the same root. This is not by itself a defect: a composition root may compose multiple capabilities. The review question is whether capability registration and lifecycle boundaries are explicit, testable, and independently governed.

**Direction for review:**

Assess focused registration modules for the existing bounded capabilities. Do not create a plugin discovery mechanism, assembly scanning, or runtime package loading as part of this task. Preserve explicit trusted contribution registration and current security behaviour.

### Finding SMP-GEN-005 — Admin Experience identity is separate from general SMP authorization

**Evidence:**

- Admin Experience routes resolve a trusted caller through `IAdminExperienceIdentity`.
- The resolved actor is stored in request context and service methods check explicit permissions.
- Host composition chooses development identity, SMP session identity, or an unconfigured identity based on environment/configuration.

**Assessment:**

This is a distinct identity boundary for Admin Experience. The inspected Theme API does not show the same identity filter in its route mapping. The available evidence does not establish the complete authentication/authorization posture for every SMP API.

**Risk to resolve:**

A multi-capability SMP must have a consistent and explicit security model. Different capability surfaces may legitimately have different policies, but unauthenticated or inconsistently protected management routes must not result from accidental composition gaps.

**Direction for review:**

Perform an endpoint-by-endpoint authentication, authorization, actor/owner scope, and tenant-context inventory. Do not assume the Admin Experience identity filter automatically protects other route groups.

### Finding SMP-GEN-006 — No complete cross-capability ownership registry was established by this assessment

**Evidence:**

The inspected source exposes asset types, theme ownership defaults, application codes, tenant identifiers, owner IDs, and configuration keys in their respective models. This assessment did not establish a single authoritative, governed ownership registry covering every capability, asset type, configuration key, or application product.

**Assessment:**

The current model may have ownership represented in individual contracts and stores. A central registry should not be introduced merely to make the architecture appear generic.

**Direction for review:**

First inventory the existing authoritative contracts and persisted ownership fields. Reuse existing platform registries and contracts where available. Introduce or extend a shared contract only if a demonstrated cross-capability requirement cannot be met through the existing model.

## 4. Genericity classification

| Concern | Classification | Governance direction |
|---|---|---|
| Asset lifecycle, immutable versions, validation/publishing workflow | Potentially generic platform capability | Retain governed lifecycle semantics; inspect asset-type-specific rules |
| Admin Shell layout/runtime compatibility | Admin Shell/platform-owned | Keep explicit and separate from general asset lifecycle |
| Website composition asset types | Application/Studio-facing asset domains | Keep product composition schemas and validators owned by the appropriate application capability |
| Admin theme catalogue | Admin Shell-specific platform capability | Do not treat current schema as universal application theme contract |
| AppConfiguration storage and access boundary | Generic platform capability | Preserve per-application tenant configuration ownership and governed contracts |
| Individual configuration keys and validators | Platform-owned or application-owned by contract | Inventory ownership; avoid global hard-coded product assumptions |
| Admin Experience identity and permissions | Admin Experience security boundary | Verify route coverage and actor/owner scope |
| SMP host composition | Platform composition responsibility | Keep explicit, bounded and testable |
| Tenant context and tenant routing | Not enabled in the inspected Theme API | Do not infer tenant identity from request-supplied identifiers |

## 5. Recommended GEN-006 task sequence

The following task breakdown is proposed as the execution sequence for owner review. It is not an approval to implement all tasks automatically.

| Task | Proposed scope | Deliverable / acceptance evidence |
|---|---|---|
| GEN-006.1 | Current-state inventory and genericity boundary assessment | This assessment; source-backed findings and classification |
| GEN-006.2 | SMP API security and ownership-scope inventory | Endpoint matrix covering authentication, authorization, actor, owner, application and tenant scope |
| GEN-006.3 | AppConfiguration ownership and schema-rule inventory | Configuration key/owner/scope/validator/consumer register |
| GEN-006.4 | Asset catalogue and runtime-contract boundary design | Approved separation of generic lifecycle from Admin Shell and application asset contracts |
| GEN-006.5 | Theme catalogue ownership and extension-boundary design | Explicit Admin Theme scope and approved application-theme extension direction |
| GEN-006.6 | SMP host composition boundary design | Capability registration map and testable composition boundaries |
| GEN-006.7 | Owner decision and compatibility review | Decisions, compatibility impact, migration impact and explicit implementation scope |
| GEN-006.8 | Approved implementation and regression verification | Small implementation commits, focused tests, full relevant build/test evidence |

Implementation tasks must not begin solely on the basis of this assessment. GEN-006.2 through GEN-006.7 are discovery/design/governance tasks; GEN-006.8 is conditional on explicit owner approval of the resulting scope and decisions.

## 6. Acceptance criteria for GEN-006.1

GEN-006.1 is complete when:

- The SMP domain and host project boundaries are recorded.
- The main domain capabilities and HTTP surfaces are inventoried.
- Product-/Admin Shell-specific assumptions are distinguished from generic platform responsibilities.
- Findings are tied to inspected source files and observed behaviour.
- Risks and follow-up questions are recorded without prematurely prescribing a new framework.
- No production code, database schema, API contract, or runtime behaviour is changed.

**Assessment result:** All criteria above are met for the inspected source areas. The AppConfiguration ownership inventory and complete endpoint security inventory are explicitly deferred to GEN-006.2 and GEN-006.3.

## 7. Explicit non-goals and safeguards

This assessment does not:

- Implement tenant context resolution, tenant database routing, or tenant-owned theme management.
- Change existing endpoint paths or payloads.
- Rename or replace existing asset types.
- Introduce a universal theme engine, generic schema registry, metadata framework, workflow engine, or plugin discovery framework.
- Move application-owned configuration into the platform database.
- Change Admin Shell, Visual Treatment infrastructure, tenant code, or runtime integration.
- Change database migrations or reset any database.
- Authorise production behaviour changes.

## 8. Conclusion

The SMP codebase already contains reusable platform management concerns, but several current surfaces are explicitly Admin Shell-specific: the Admin Theme catalogue, Admin Theme AppConfiguration rule, and Admin Shell runtime/layout contract. The Admin Experience catalogue also spans both Admin Shell assets and website composition asset types, so the ownership and validation boundary needs to be made explicit.

The next task should be **GEN-006.2 — SMP API security and ownership-scope inventory**. It should establish endpoint-by-endpoint evidence before any security or API refactoring is proposed.
