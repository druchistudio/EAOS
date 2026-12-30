# EAOS Generic Architecture Workstream
## Governance Status Report and Remaining Roadmap

**Status date:** 2026-12-30  
**Repository:** `druchistudio/EAOS`  
**Working branch:** `EAOS-DruChi-Studio-Generic`  
**Workstream:** EAOS Generic Architecture and Platform Generalisation  
**Document status:** Governance baseline; living document

---

## 1. Purpose

This workstream generalises EAOS as an Enterprise Application Operating System capable of hosting and managing multiple application products and plugins without embedding assumptions specific to DruChi Studio or another individual application.

The intended separation is:

- EAOS provides common platform, hosting, management, engine, and shared UI capabilities.
- Applications compose platform capabilities and own application-specific behaviour.
- Plugins own their entities, services, APIs, and database mappings and contribute through governed platform contracts.
- Platform and application boundaries are explicit, testable, and maintained through compatibility and governance rules.

This report records the work completed to date, the evidence supplied for validation, and the remaining high-level work packages. It is not an approval to expand implementation scope or change production behaviour.

## 2. Governing architecture constraints

The following constraints apply throughout the workstream:

1. Preserve the established EAOS architecture and product/plugin boundaries.
2. Do not introduce product-specific assumptions into generic EAOS platform layers.
3. Plugins own their entities, services, APIs, and database mappings. Applications compose plugins.
4. A plugin must not access another plugin's private tables.
5. Keep platform contracts generic and governed; avoid parallel metadata, forms, workflow, or plugin frameworks.
6. Preserve backward compatibility where an additive contract change is required, unless a separate approved migration explicitly changes that position.
7. Do not change production behaviour without explicit approval.
8. Do not directly access, reset, or modify the owner's local SQL Server database. Database test automation must use isolated, ownership-checked temporary databases.
9. Do not create a new Git branch without explicit instruction. Continue on `EAOS-DruChi-Studio-Generic`.
10. Keep changes small and reviewable. Record commits and validate with build and relevant test evidence.

### Existing technical and product constraints

- Backend: ASP.NET Core / .NET 10.
- Frontend: React + TypeScript.
- Desktop shell: Tauri 2.
- Database platform: SQL Server.
- Tailwind CSS v4 utility prefix: `tw:`.
- SaaS Management Platform is referred to as SMP.
- Each tenant database has one AppConfiguration table per application product.
- Platform and plugin boundaries must not be bypassed by shared engines or UI.
- DruChi Studio's first-class-only Content Editor Forms requirement remains in force. JSON Schema is the underlying governed data contract, not the primary authoring interface.

## 3. Work completed

### 3.1 GEN-001 and GEN-002 — Initial generic architecture baseline

**Recorded status:** Completed in the existing workstream history.

The available governance record identifies these work packages as the initial architecture direction and delivery baseline. Their detailed task-level scope and individual validation evidence are not reproduced in this report and should be recovered from their original work records before a detailed audit is required.

### 3.2 GEN-003 — Host composition decomposition

**Status: Completed and validated.**

| Task | Scope | Recorded outcome |
|---|---|---|
| GEN-003.1 | Host composition root decomposition | Validated |
| GEN-003.2 | Plugin installation bridge responsibility separation | Validated |
| GEN-003.3 | Host endpoint and infrastructure boundary review | Validated |
| GEN-003.4 | Additional host composition extractions | Validated |

Key outcomes recorded:

- Host service registration was extracted from `Program.cs` into focused registration components.
- Plugin installation composition reading and runtime activation gating were separated into distinct adapters.
- Host endpoint, CORS, startup migration, development-command, and request-correlation responsibilities were extracted from the composition root.
- Tests were added for the extracted boundaries and behaviour.
- No broad additional refactoring was considered justified during GEN-004.3's boundary review.

Recorded validation evidence includes successful host builds and test runs. The GEN-003.4 test run reported 159 passed, 0 failed, and 0 skipped.

### 3.3 GEN-004 — Host startup and composition hardening

**Status: Completed and validated.**

| Task | Scope | Recorded outcome |
|---|---|---|
| GEN-004.1 | Admin Experience startup configuration extraction | Validated |
| GEN-004.2 | CORS composition tests | Validated |
| GEN-004.3 | Host composition boundary review | Completed |

Key outcomes recorded:

- Admin Experience startup configuration is performed during startup rather than as an endpoint-mapping side effect.
- CORS Development and Production policy behaviour is covered by tests.
- The host composition boundary review concluded that further broad extraction was not justified at that stage.

GEN-004.2 validation reported 161 passed, 0 failed, and 0 skipped.

### 3.4 GEN-005 — Platform identity and capability contract hardening

**Status: GEN-005.1 and GEN-005.3 through GEN-005.6 completed and validated. GEN-005.2 is not independently described in the available workstream record.**

| Task | Scope | Recorded outcome |
|---|---|---|
| GEN-005.1 | xUnit analyzer warning cleanup | Validated |
| GEN-005.2 | Detailed task scope not available in this record | Not independently confirmed |
| GEN-005.3 | Platform identity and capability contract design | Validated |
| GEN-005.4 | Platform identity and capability endpoint integration tests | Validated |
| GEN-005.5 | Identity configuration validation and failure-path tests | Validated |
| GEN-005.6 | Verify validation cases and establish production-readiness criteria | Validated |

#### Implemented contract

The shared contracts include:

- `PlatformHostIdentityContract`
- `PlatformCapabilityContract`
- `PlatformInfoContract`

The host identity options are configurable through the `PlatformHost` configuration section, with defaults retained for the current host. The platform info endpoint adds structured `identity` and `capabilities` fields while retaining the existing legacy response fields:

- `platform`
- `product`
- `apiVersion`
- `configurationPersistence`

The current capability declaration identifies tenant-configuration persistence as disabled because trusted tenant context and tenant database routing are not implemented. Capability declarations must remain truthful and must not imply that an unimplemented feature is available.

#### Configuration validation

Validation covers:

- Platform and product identifiers: non-empty lowercase ASCII identifiers using letters, digits, and single hyphens; no leading, trailing, or repeated hyphens.
- Platform and product display names: non-empty and without leading or trailing whitespace.
- Invalid values fail during host service registration, with an error identifying the relevant configuration key.

Unit, endpoint, and service-registration failure-path tests cover the four identity configuration properties.

#### GEN-005.6 production-readiness criteria

The separate document `docs/platform/host-identity-contract-production-readiness.md` records seven readiness gates:

1. Explicit deployment identity.
2. Fail-fast validation.
3. Contract compatibility.
4. Capability truthfulness.
5. Tenant/security boundary.
6. Operational verification.
7. Governance.

GEN-005.6 verifies the validation coverage and documents these criteria. It does **not** establish that every production-readiness gate has already been satisfied. Deployment-specific identity, security, operational, and governance evidence remains necessary before production readiness can be declared.

#### Latest validation evidence

The owner supplied the following execution results on 2026-12-28:

| Validation | Result |
|---|---:|
| Host project build | Succeeded |
| Build duration | 48.0 seconds |
| Host test suite | 196 passed |
| Failed tests | 0 |
| Skipped tests | 0 |
| Test execution duration | 126.9 seconds |
| Overall test build duration | 134.0 seconds |

The test count increased from the previously recorded 192 to 196, consistent with the four service-registration validation cases added for the four identity configuration properties.

The supplied output reports no compiler or analyzer warnings. The results are owner-supplied execution evidence; this report does not claim that the tests were independently executed by the report author.

## 4. Work-package status summary

| Work package | Focus | Status |
|---|---|---|
| GEN-001 | Initial generic architecture baseline | Completed in workstream history; detailed evidence not reproduced here |
| GEN-002 | Initial generic architecture baseline | Completed in workstream history; detailed evidence not reproduced here |
| GEN-003 | Host composition decomposition | Completed and validated |
| GEN-004 | Host startup and composition hardening | Completed and validated |
| GEN-005 | Platform identity and capability contract hardening | Completed and validated, with GEN-005.2 detail to be reconciled |
| GEN-006 | SMP generic management | Pending |
| GEN-007 | Shared engines and UI generalisation | Implementation and defined-scope validation complete; governance closeout recorded 2026-12-30 |
| GEN-008 | Integration, regression, and architecture verification | In progress — GEN-008.1 initial inventory, dependency guard and branch CI workflow committed 2026-12-30; owner validation and final audit remain pending |

This summary is a workstream-level view. It does not imply that every possible platform-generalisation concern has been resolved by completion of GEN-001 through GEN-005.

## 5. Remaining roadmap

The following work packages are the recorded high-level continuation. Their task-level breakdowns, acceptance criteria, and implementation scope must be defined and reviewed before execution.

### 5.1 GEN-006 — SMP Generic Management

**Objective:** Ensure the SaaS Management Platform manages applications, plugins, platform assets, and capabilities through generic, governed contracts rather than product-specific assumptions.

**Current task status:** GEN-006.1 — Current-state inventory and genericity boundary assessment — completed. The source-backed findings and proposed task sequence are recorded in [GEN-006 SMP Generic Management Assessment](GEN-006-SMP-GENERIC-MANAGEMENT-ASSESSMENT.md).

The assessment identified Admin Shell-specific assumptions in the Admin Theme catalogue, Admin Theme AppConfiguration validation, and Admin Shell runtime/layout contract. It also identified follow-up work to inventory API security/ownership and AppConfiguration ownership before proposing implementation changes. No production code or API contract was changed in GEN-006.1.

Proposed task sequence:
- GEN-006.1 — Current-state inventory and genericity boundary assessment (**completed**).
- GEN-006.2 — SMP API security and ownership-scope inventory (**completed**). Source-level findings and endpoint matrix: [GEN-006.2 SMP API Security and Ownership Inventory](GEN-006.2-SMP-API-SECURITY-OWNERSHIP-INVENTORY.md). The review identified differing authorization models across Admin Experience, AppConfiguration and Admin Themes, plus an unresolved production platform execution-context integration for AppConfiguration/Admin Themes. No runtime behaviour was changed.
- GEN-006.3 — AppConfiguration ownership and schema-rule inventory (**completed**). Source-level findings and decisions: [GEN-006.3 AppConfiguration Ownership and Schema-Rule Inventory](GEN-006.3-APPCONFIGURATION-OWNERSHIP-SCHEMA-INVENTORY.md). The current implementation is platform-owner-only; Product/Tenant ownership remains disabled, `theme.admin` has a hard-coded Admin-specific validator, and `schemaVersion` is not bound to an authoritative schema registry. No runtime behaviour was changed.
- GEN-006.4 — Asset catalogue and runtime-contract boundary design (**design proposal completed; owner decisions pending**). See [GEN-006.4 Asset Catalogue and Runtime-Contract Boundary Design](GEN-006.4-ASSET-CATALOGUE-RUNTIME-CONTRACT-BOUNDARY-DESIGN.md). Defines separation of generic catalogue lifecycle from application/plugin-owned schemas, validators, publication semantics and runtime resolution. No implementation or production contract changes authorized.
- GEN-006.5 — Theme catalogue ownership and extension-boundary design (**design proposal completed; owner decisions pending**). See [GEN-006.5 Theme Catalogue Ownership and Extension-Boundary Design](GEN-006.5-THEME-CATALOGUE-OWNERSHIP-EXTENSION-BOUNDARY-DESIGN.md). Distinguishes the dedicated Admin Theme catalogue, Admin Experience Theme assets, Visual Treatments and DruChi Studio website themes. No implementation or production contract changes authorized.
- GEN-006.6 — SMP host composition boundary design (**design proposal completed; owner decisions pending**). See [GEN-006.6 SMP Host Composition Boundary Design](GEN-006.6-SMP-HOST-COMPOSITION-BOUNDARY-DESIGN.md). Separates host infrastructure from explicit capability composition and preserves capability-owned identity, authorization, persistence adapters and lifecycle. No implementation or production behaviour changes authorized.
- GEN-006.7 — Owner decision and compatibility review (**review package completed; explicit owner approvals pending**). See [GEN-006.7 Owner Decision and Compatibility Review](GEN-006.7-OWNER-DECISION-COMPATIBILITY-REVIEW.md). Consolidates GEN-006.1–GEN-006.6, records recommended decisions, compatibility impacts, evidence gaps and phased GEN-006.8 gates. No owner approval or implementation authorization is inferred.
- GEN-006.8 — Approved implementation and regression verification (**in progress; Phase A source-level contract selection complete; Phase B.1 capability registration extraction committed; Phase B.2 registration parity and boundary tests committed, validation pending**). Phase A report: [GEN-006.8 Phase A Evidence Closure and Contract Selection](GEN-006.8-PHASE-A-EVIDENCE-CLOSURE-AND-CONTRACT-SELECTION.md). Phase B.1 report: [GEN-006.8 Phase B.1 SMP Capability Registration Extraction](GEN-006.8-PHASE-B1-SMP-CAPABILITY-REGISTRATION-EXTRACTION.md). The first code slice moves AppConfiguration, Admin Theme and Admin Experience DI registrations into explicit capability-owned registration methods while preserving host-owned database infrastructure, migrations, middleware and endpoint order. Phase B.2 adds configured/unconfigured store selection, service lifetime/count, Admin Experience lifecycle registration and route-boundary tests in the existing host test suite. See [GEN-006.8 Phase B.2 Registration Parity and Boundary Tests](GEN-006.8-PHASE-B2-REGISTRATION-PARITY-BOUNDARY-TESTS.md). Build/tests remain pending; further schema, identity and ownership changes remain gated by evidence and compatibility.


Expected review areas:

- Identify and document product-specific assumptions in SMP contracts, services, persistence, endpoints, and management screens.
- Generalise application and product management contracts.
- Ensure plugin and application management use generic metadata and governed extension contracts.
- Review asset and catalogue management boundaries for genericity.
- Ensure platform identity and capability information is consumed consistently.
- Remove inappropriate product-specific coupling without introducing unapproved breaking changes.
- Add focused tests for generic contract behaviour and application/plugin isolation.

**Exit evidence to define:** approved scope and acceptance criteria, reviewed contract changes, relevant tests, and build evidence.

### 5.2 GEN-007 — Shared Engines and UI Generalisation

**Objective:** Ensure shared engines, shared UI kits, and reusable platform components are application-neutral and expose governed extension points.

**Current task status: Implementation and defined-scope validation complete; final governance record updated 2026-12-30.**

| Task | Scope | Current status |
|---|---|---|
| GEN-007.1 | Shared engine and UI inventory | Initial source-backed inventory recorded; findings and closeout evidence updated |
| GEN-007.2 | Shared engine dependency audit | Complete for defined scope; runtime API identity/session dependency direction reviewed; no additional extraction justified |
| GEN-007.3 | Shared UI and design-system audit | Complete; identified ownership and product-coupling findings addressed |
| GEN-007.4 | Application registration and theme neutralisation | Implemented and post-remediation validation passed |
| GEN-007.5 | Conformance tests and validation | Passed based on owner-supplied 2026-12-30 execution evidence |

**Implemented outcomes:**
- Removed first-party application registration data from shared UI and moved the defaults to application composition; retained a neutral deprecated fallback.
- Made shared application-theme validation product-neutral while retaining product-owned Admin Theme choices in application UI.
- Moved Models and Studio authoring presentation policies out of `@eaos/entity-workspace` to their owning application compositions, preserving the existing metadata injection contract.
- Neutralised shared UI package identity and theme-context wording, retaining the deprecated compatibility alias.
- Preserved the Universal Admin Shell, existing engines, Admin Experience and Visual Treatment boundaries, semantic typography governance, backend APIs, database schema, tenant code and runtime integration.
- Added focused genericity and presentation-policy tests.
- Added and corrected the Tailwind v4 prefix guard; final guard passed across 299 tracked source/style files.

**Owner-supplied validation evidence:**
- Entity Workspace: typecheck passed; 23 tests passed.
- Application: typecheck passed; 145 tests passed; production build passed.
- DruChi Studio: typecheck passed; 101 tests passed; production build passed.
- Semantic typography guard passed; frontend/server registries match across 55 roles.
- Tailwind v4 prefix guard passed across 299 tracked source/style files.
- Combined: 48 test files and 269 passing tests, with zero reported failures.
- Both production builds succeeded with non-blocking >500 kB JavaScript chunk warnings.

The `@eaos/ui` package has no standalone `typecheck` script or package-root TypeScript configuration. The attempted package-filter command returned `ERR_PNPM_RECURSIVE_RUN_NO_SCRIPT`; this is a missing script, not a compiler failure. Dependent-package typechecks and builds passed. Dynamic class construction remains subject to code review because the Tailwind guard checks static source declarations.

Detailed evidence:
- [GEN-007.1 Shared Engines and UI Inventory](GEN-007.1-SHARED-ENGINES-AND-UI-INVENTORY.md)
- [GEN-007.2 Shared Engine Dependency Audit](GEN-007.2-SHARED-ENGINE-DEPENDENCY-AUDIT.md)
- [GEN-007.3 Shared UI and Design-System Audit](GEN-007.3-SHARED-UI-AND-DESIGN-SYSTEM-AUDIT.md)
- [GEN-007.4 Application Registration and Theme Neutralisation](GEN-007.4-APPLICATION-REGISTRATION-AND-THEME-NEUTRALISATION.md)
- [GEN-007.5 Conformance Tests and Validation](GEN-007.5-CONFORMANCE-TESTS-AND-VALIDATION.md)

### 5.3 GEN-008 — Integration, Regression, and Architecture Verification

**Objective:** Verify that the generalised host, SMP, engines, applications, and plugins work together while preserving ownership and compatibility boundaries.

Expected review areas:

- End-to-end integration verification across host, SMP, engines, applications, and plugins.
- Regression testing of existing application and plugin behaviour.
- Architecture-boundary and dependency verification.
- Genericity and product-isolation checks.
- Verification of capability declarations against actual implementation.
- Final build and relevant test-suite execution.
- Documentation of outstanding risks, accepted limitations, and closure evidence.

**Exit evidence to define:** integration and regression results, architecture verification evidence, resolved or explicitly accepted defects, and final governance sign-off.

## 6. Cross-cutting production-readiness follow-up

The GEN-005 identity contract readiness document remains authoritative for its specific gates. Before the host identity contract is declared production-ready, the responsible owners must provide evidence for deployment identity, security and tenant boundaries, compatibility, operational verification, and governance.

This follow-up should not be interpreted as permission to implement tenant routing, tenant configuration persistence, product discovery, multi-product host selection, or runtime capability negotiation. Those are explicitly outside the current identity-contract scope unless separately approved.

## 7. Delivery and change-control rules

For all remaining work:

1. Continue on `EAOS-DruChi-Studio-Generic`; no new branch without owner instruction.
2. Agree the scope and acceptance criteria for each task before implementation.
3. Keep changes narrowly scoped and reviewable.
4. Record each implementation commit and its purpose.
5. Run the relevant build and tests; report actual results rather than inferred success.
6. Do not change production behaviour without explicit approval.
7. Do not directly modify the owner's local SQL Server database.
8. Preserve existing EAOS architecture, engines, Admin Shell, shared UI kits, tenant boundaries, and application/plugin ownership unless a change is separately approved.
9. Document deviations, risks, compatibility implications, and unresolved decisions.
10. Do not mark a work package complete solely because code has been committed; completion requires its agreed acceptance evidence.

## 8. Governance decisions still required

Before starting the next phase:

- Define and approve the detailed GEN-006 task breakdown and acceptance criteria.
- Reconcile the missing GEN-005.2 task description against the original workstream record.
- Confirm whether GEN-001 and GEN-002 need their detailed evidence linked or reproduced in the governance index.
- Maintain the GEN-005 production-readiness gates as open until deployment-specific evidence is supplied.

## 9. Current conclusion

GEN-003, GEN-004, and GEN-005 are recorded as completed, with the latest owner-supplied host validation showing 196 passing tests and no failures. GEN-001 and GEN-002 are recorded as completed in the workstream history, but their detailed task evidence is not reproduced in this report.

The remaining high-level work is:

1. **GEN-006 — SMP Generic Management**
2. **GEN-008 — Integration, Regression, and Architecture Verification**

**GEN-007 — Shared Engines and UI Generalisation is complete for its defined scope.** Its implementation, dependent-package validation, typography/Tailwind conformance results and governance closeout are recorded in GEN-007.1–GEN-007.5.

The owner-supplied local validation passed. GitHub Actions reported zero workflow runs for `EAOS-DruChi-Studio-Generic` at the time of the 2026-12-30 closeout, so no green CI run is claimed.

---

**Governance note:** This document records the current workstream understanding and owner-supplied validation evidence, including the GEN-007 closeout update dated 2026-12-30. Update it when task scope, status, acceptance evidence, or owner decisions change.

## 10. GEN-007 execution and closure update — 2026-12-30

GEN-007.2 and GEN-007.3 audit findings are recorded in dedicated governance documents. GEN-007.4 has received additional owner-safe remediation: application registration/theme neutralisation, moving product-specific entity presentation policies out of the shared workspace package, and neutralising the shared UI package identity while retaining a deprecated compatibility alias.

A Tailwind v4 prefix guard and root command (`pnpm tailwind:check`) have been added. The guard covers common static utility declarations and `@apply`; dynamic class construction remains subject to code review.

GEN-007.5 post-remediation validation was supplied by the owner on 2026-12-30 and is recorded in its dedicated governance document. The entity-workspace, application and Studio typechecks/tests passed; both application production builds passed; semantic typography and Tailwind v4 guards passed. GEN-007 is therefore **implementation and defined-scope validation complete**. The standalone @eaos/ui typecheck script is not present and is documented as a package-script limitation; dependent-package checks passed. Build-size warnings and the static guard's dynamic-class limitation remain documented observations, not failing acceptance criteria.

## 11. GEN-008.1 initial execution update — 2026-12-30

GEN-008.1 initial repository and architecture inventory is recorded in [GEN-008.1 Repository and Architecture Baseline Verification](GEN-008.1-REPOSITORY-AND-ARCHITECTURE-BASELINE-VERIFICATION.md).

Committed supporting controls:
- `scripts/architecture-boundary-guard.mjs`, exposed as `pnpm architecture:check`, checks selected .NET project-reference ownership rules and prohibits client/shared-to-server and plugin-to-host/infrastructure/sibling-plugin project references.
- `.github/workflows/gen-008-baseline-validation.yml` targets this working branch and defines .NET 10 solution restore/build/tests plus frontend architecture, semantic typography, Tailwind v4, typecheck, test and production-build gates.

The first inventory also identified a current dependency inversion review item (`EAOS.Infrastructure` references `EAOS.SaaSManagement`), stale root onboarding documentation, tracked generated artifacts, unimplemented reserved project boundaries and no repository-level architecture/E2E test suites. These are findings for governed follow-up, not automatic authorization to restructure projects or delete repository content.

The workflow and guard have not yet been executed in GitHub Actions or the owner's local environment. GEN-008.1 remains in progress pending actual validation, source-level security/ownership trace, final evidence classification and owner acceptance.
