# EAOS Generic Architecture — GEN-001/002 Audit and Target Architecture

**Status:** Repository-backed initial audit and target architecture baseline  
**Branch:** `EAOS-DruChi-Studio-Generic`  
**Scope:** EAOS platform, applications, plugins, metadata, persistence, runtime composition, SMP, shared UI and DruChi Studio  
**Evidence date:** 27 December 2026

## 1. Executive conclusion

EAOS already contains reusable platform capabilities and plugin/application boundaries, but genericity is not yet demonstrated end-to-end. The current host composition root directly wires a substantial set of plugin lifecycle, metadata, authoring, identity, onboarding and Studio services. Some explicit registrations are appropriate at the composition root; the risk is that application-specific behavior, plugin discovery, lifecycle policy or feature assumptions may be embedded in host code instead of being supplied through governed contracts and registrations.

This audit establishes the target architecture and a staged implementation backlog. It does **not** claim that the entire repository has been exhaustively inspected or that generic architecture refactoring has already been implemented. Source-level changes must follow the evidence-led work packages below.

## 2. Non-negotiable architecture invariants

1. One monorepo, pnpm frontend workspace and modular-monolith .NET 10 backend.
2. EAOS Core/platform owns cross-application capabilities; applications compose them; plugins own their entities, services, APIs and database mappings.
3. No plugin may access another plugin's private tables. Provisioning owns schema installation and migration execution.
4. Applications and plugins are discovered and composed through persisted registrations/manifests/contracts, not product-name conditionals or mandatory-plugin lists.
5. Tenant and application-instance boundaries are explicit. Authorization is enforced server-side and is never inferred from navigation visibility or browser-supplied identifiers.
6. Metadata schemas, validation, configuration, policies, entitlements and extension contracts are the source of runtime variation. Do not introduce a parallel metadata, form, workflow, UI or plugin framework where an EAOS capability already exists.
7. Preserve immutable version references, dependency validation, publication reservations, render manifests and deterministic rendering in DruChi Studio.
8. Preserve the platform's First-class only Content Editor Forms option. Studio Library, Blocks, Sections, Page Templates, Website Templates and industry variants must use the existing first-class form capability and governed schemas/contracts.
9. Shared UI and Admin Shell remain application-neutral. Preserve approved shell geometry, visual baselines, semantic typography governance and Tailwind v4 `tw:` prefix.
10. Development-phase reset policy: there are no production users or production databases in the current development environment. Destructive resets of development databases, persisted development records, seed data and migration histories are explicitly authorized when required to eliminate stale hard-coded architecture. Regenerate clean migrations and seed data from the approved generic model; do not retain obsolete development records merely for backward compatibility. Production safeguards remain mandatory if/when a production environment is introduced.

## 3. Repository evidence reviewed

### 3.1 Current host composition root

File: `src/server/EAOS.Host/Program.cs`

Observed registrations and wiring include:
- Platform authoring draft store and plugin catalogue store.
- SQL plugin metadata repository and platform authoring service.
- Plugin registry, installation, version management, active schema watermark, active version binding and release artifact stores/services.
- Runtime resolver, onboarding-to-plugin-installation bridge and application-composition/activation-gate interfaces.
- Tenant schema state source/reader and compatibility resolver.
- Plugin version preflight, orchestration, upgrade and rollback execution adapters/services.
- Identity provider, tenant database options, authentication and boundary resolution.
- `HostPluginRegistration.RegisterContributions()`.
- Studio catalogue version source, Studio composition resolver and Studio tenant database access.
- Route-family-specific CORS path classification.
- Startup execution of SaaS Management and Studio tenant migrations.

Assessment:
- The host is currently a large composition root with platform, plugin, identity, onboarding and Studio responsibilities visible in one startup file.
- The presence of explicit DI registrations is not itself a genericity defect. The key test is whether each implementation is selected through stable contracts and registration metadata, and whether the host remains free of product-specific business behavior.
- `HostPluginRegistration.RegisterContributions()` requires inspection: determine whether it is a first-party extension registration boundary or a static product/plugin list.
- Route-family CORS path classification is host policy. It should be centralized and policy-driven where route ownership/permissions are registered, not duplicated as unrelated route string lists.
- `OnboardingPluginInstallationBridge` is a coupling seam that requires a contract-level review to ensure onboarding does not own plugin lifecycle rules.

### 3.2 Existing development-state record

File: `docs/governance/EAOS-CURRENT-STATE.md`

The record describes the approved architecture baseline as modular monolith, first-party plugin architecture, metadata-driven UI generation and validation as reusable EAOS infrastructure, optional workflow definitions, application-specific entitlement naming, and projections as a core EAOS capability. It also records earlier incomplete states for application/plugin composition and older product milestones.

Caution: this file contains historical dated snapshots and must not be treated as a complete statement of the current branch state. Reconcile historical status statements against current source and newer implementation reports before using them as implementation facts.

### 3.3 Database startup runner

File: `src/server/EAOS.Infrastructure/Database/SaaSManagementStartupMigrationRunner.cs`

The runner is shared by EAOS.Host and SaaSManagement.Host, serializes startup migration work, verifies embedded SQL checksums, applies EF migrations and embedded SQL migrations. Recent user-run integration tests for `SaaSManagementStartupMigrationRunnerTests` passed 2/2. This is a platform infrastructure capability, not proof that application/plugin database ownership is generic end-to-end.

## 4. Generic architecture target

### 4.1 Platform control plane

EAOS Core and SMP own:
- Application and application-version catalogue.
- Plugin catalogue, manifests, compatibility and dependency graph.
- Tenant and application-instance registration.
- Plugin installation/activation/version bindings.
- Entitlement and policy evaluation.
- Configuration and metadata schema registries.
- Provisioning plans, migration orchestration and lifecycle audit.
- Extension registration, health and capability discovery.

The control plane stores declarations and lifecycle state. It must not absorb application/plugin business entities.

### 4.2 Application composition

An application is a registered composition of:
- Application identity and version.
- Required and optional capabilities.
- Plugin references pinned to exact compatible versions.
- Navigation and route contributions.
- Metadata model/schema contributions.
- Permission and entitlement declarations.
- UI/renderer contributions through approved shared contracts.
- Provisioning and migration requirements.

Composition validation must reject missing dependencies, incompatible versions, cycles, unauthorized contributions and invalid capability bindings before activation.

### 4.3 Plugin boundary

A plugin owns its domain model, services, APIs, persistence mappings, migrations, permissions, metadata contributions and version compatibility declarations. EAOS provides lifecycle orchestration and shared capabilities. A plugin cannot read or mutate another plugin's private persistence directly.

### 4.4 Metadata and policy runtime

Use the existing EAOS metadata, schema, validation, configuration, projection, entitlement and authorization capabilities. Runtime behavior is resolved from validated, versioned metadata and policies. Avoid stringly-typed product conditionals and duplicated metadata registries.

### 4.5 Shared client/UI architecture

Applications provide registration metadata, navigation contributions and workspace content. The shared runtime owns shell, navigation rendering, semantic typography, design tokens, form/list/entity presentation engines and accessibility behavior. Product-specific visual or business behavior belongs in registered extension points, not shared UI branches.

### 4.6 DruChi Studio

Studio remains an application built on EAOS capabilities. Its content model and catalogue are governed and versioned. Blocks/sections/templates use immutable references, dependency validation and deterministic rendering. Content editor forms must resolve through the platform's first-class form capability. Preview and published rendering share the governed renderer. Studio-specific authoring must not leak into EAOS Core.

## 5. Gap register and implementation disposition

| ID | Area | Audit disposition | Required action |
|---|---|---|---|
| G-01 | Host composition root | Confirmed concentration of platform/plugin/identity/Studio registrations | Extract cohesive registration modules by platform capability; retain one composition root and existing DI contracts |
| G-02 | First-party plugin contributions | Static registration call observed; implementation not yet inspected | Prove it is extension discovery/registration, not a hard-coded product/plugin catalogue; replace static lists with governed registrations if needed |
| G-03 | Onboarding/plugin lifecycle coupling | Bridge and interfaces observed | Separate onboarding orchestration from plugin lifecycle policy; preserve transaction and activation invariants |
| G-04 | Route/CORS policy | Explicit route-family path classification observed | Centralize route ownership and CORS policy declarations; do not weaken origin, method or authorization restrictions |
| G-05 | Metadata/schema ownership | SQL plugin metadata repository observed | Verify schema versioning, ownership, validation and tenant/application scope; reuse current metadata infrastructure |
| G-06 | Application composition | Composition reader interface observed | Verify persisted composition, exact version pins, dependency graph validation and activation atomicity |
| G-07 | Plugin persistence boundary | Plugin registry/install/version stores observed | Verify plugin-owned migrations and enforce no cross-plugin private-table access |
| G-08 | SMP governance | Existing management APIs/stores require full inventory | Verify all lifecycle changes are policy-checked, audited and concurrency-safe |
| G-09 | Shared UI/runtime | Existing shared shell/navigation/engines are established in project baseline | Search for product-name conditionals and keep presentation metadata-driven |
| G-10 | Studio content governance | Owner-approved constraints exist | Verify first-class content forms, immutable revisions, publication reservation and renderer parity |
| G-11 | Tenant isolation | Tenant database and identity boundary services observed | Verify every data path binds trusted tenant + application instance context and server-side authorization |
| G-12 | Build/test enforcement | Recent migration tests passed 2/2 per user-provided run | Add architecture tests for dependency direction, forbidden references, registration uniqueness and tenant/plugin boundaries |

## 6. Implementation plan — one coordinated programme

### GEN-003 — Composition root and extension registration
- Split host registrations into cohesive modules: ControlPlane, PluginLifecycle, Metadata, Identity, TenantProvisioning, Studio.
- Keep implementation selection behind existing interfaces.
- Replace static plugin/application contribution lists only where inspection proves they are hard-coded.
- Centralize route policy declarations and generate CORS/route ownership from the same trusted declarations where feasible.
- Add DI validation and registration uniqueness tests.

### GEN-004 — Application and plugin composition
- Persist application/plugin manifests and exact version references using existing control-plane stores.
- Validate dependency graphs, compatibility, cycles, capabilities and permissions before activation.
- Enforce plugin-private persistence boundaries and migration ownership.
- Make install/upgrade/rollback idempotent, auditable and concurrency-safe.

### GEN-005 — Metadata, schema and policy governance
- Reuse EAOS.Metadata and existing configuration/schema contracts.
- Add versioned schema lifecycle, compatibility validation and deterministic resolution.
- Ensure policy/entitlement/authorization evaluation is server-side and tenant/application scoped.
- Do not create parallel form, workflow or metadata engines.

### GEN-006 — SMP lifecycle governance
- Ensure application, plugin, tenant, instance, entitlement and migration operations are registry-driven.
- Expose lifecycle status, compatibility, audit and safe recovery.
- Keep SMP as control plane; do not place plugin business data in SMP.

### GEN-007 — Shared runtime and UI
- Remove product-specific branches from shared engines where verified.
- Use application-provided metadata and registered extensions.
- Preserve existing Admin Shell, semantic typography, design tokens, accessibility and `tw:` Tailwind v4 conventions.

### GEN-008 — Studio conformance
- Verify catalogue, blocks, sections and templates are versioned and reusable across industries.
- Enforce first-class-only Content Editor Forms through existing platform forms and schema contracts.
- Preserve publication reservations, immutable revisions, dependency-tree validation and deterministic render manifests.
- Do not introduce a parallel CMS form or rendering engine.

### GEN-009 — Architecture verification and closure
- Add automated architecture tests for dependency direction, product-specific references in shared layers, plugin data ownership, registration uniqueness, tenant isolation and immutable version references.
- Run full backend/frontend builds and tests, SQL integration tests and CI.
- Publish a final evidence report with remaining accepted limitations.

## 7. Acceptance criteria

The generic architecture programme is complete only when:
1. A new application can be registered and composed without editing EAOS Core/shared engine source for ordinary application-specific behavior.
2. A new plugin can be registered, validated, installed, upgraded and retired through governed manifests and lifecycle contracts without adding product-specific host branches.
3. Plugin dependencies and exact version references are validated before activation.
4. Plugin-owned data and migrations remain isolated and cannot be accessed through another plugin's private tables.
5. Tenant/application-instance context and authorization are enforced server-side on all application data paths.
6. Metadata, forms, lists, navigation and policies resolve through existing governed EAOS capabilities.
7. SMP manages lifecycle state without owning application/plugin business entities.
8. Studio uses first-class content forms and preserves immutable revision/publication/rendering invariants.
9. Shared UI and engines contain no product-specific behavior except explicit registered extension points.
10. Architecture tests, full builds, relevant test suites and CI pass with recorded evidence.

## 8. Execution rules

- Continue on `EAOS-DruChi-Studio-Generic`; do not create another branch.
- Do not access or modify the user's local SQL Server databases directly. Provide deterministic reset/recreate scripts and startup code for the user to execute. Integration tests must use isolated temporary databases with ownership-checked cleanup.
- Destructive development reset is authorized: remove obsolete EF Core migrations, embedded SQL migration history/scripts and stale development records when they encode superseded hard-coded contracts; create a clean migration baseline and seed clean data from the generic architecture. Do not preserve stale values such as `Template` where the canonical asset type is now `Admin Template`.
- Do not carry compatibility shims solely to preserve development-only records or obsolete development contracts. Preserve compatibility only where required by a live external contract or an explicitly identified dependency.
- Production data, production databases and production lifecycle behavior remain protected; no destructive production operation is authorized by this development reset policy.
- Implement in small reviewable commits on the same branch. Do not report a work package complete without code diff and test evidence.
- Where source inspection reveals an owner decision is genuinely required, isolate that decision and continue all independent work.

## 9. Immediate implementation order

Start with GEN-003, but first inspect the implementations behind `HostPluginRegistration.RegisterContributions`, `OnboardingPluginInstallationBridge`, `PluginInstanceRuntimeResolver`, `StudioCompositionResolver`, and the metadata/application composition contracts. These are the highest-leverage seams visible in the current host composition root. No broad refactor should precede that dependency and behavior inspection.
