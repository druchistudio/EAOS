# EAOS Physical Repository Structure — Approved Owner Baseline

**Status:** REPO-001 through REPO-024 and TECH-001 through TECH-022 owner-approved; detailed technical designs and exact version pins remain pending  
**Repository:** `EAOS` — new greenfield monorepo  
**Workspace state:** Not initialized; no scaffold or implementation authorized  
**Owner approval:** All 24 REPO decisions explicitly approved on 21 November 2026 at 19:51:12 UTC  
**Naming amendment:** Replace the product name `EAOS Studio` with **`DruChi Studio`** throughout repository documentation, project names, package names, UI labels, and product references.

## 1. Approval outcome

The owner approved all 24 physical repository structure decisions:

- One monorepo and one authoritative root layout.
- `docs/` as the canonical home for architecture, specifications, governance, and runbooks.
- One root .NET solution with modular project groupings.
- pnpm workspace for React/TypeScript frontend packages.
- Modular-monolith backend with explicit project boundaries.
- A separate SaaS Management Platform host/security surface, while retaining the option to deploy within the modular-monolith topology initially.
- Versioned API contracts and separate product plugin boundaries.
- React + TypeScript; separate SMP, DruChi Studio, and tenant application web clients.
- Shared frontend packages and shared React UI across clients.
- Separate Tauri 2 desktop and Tauri 2 + Capacitor mobile shells, with integration details specified before implementation.
- Reserved SDK and CLI boundaries.
- Compiled first-party plugin modules initially; third-party extension boundaries governed by documented contracts.
- Dedicated test, deployment, and tools organization.
- Explicit dependency direction and repository hygiene.

Approval of REPO-017 approves the requirement to design and validate the Tauri 2 + Capacitor integration. It does not approve an unverified implementation arrangement or authorize shell scaffolding.

## 2. Authoritative proposed physical tree

The following is the approved structural target for final review. It defines ownership and placement, not a command to create every project in one scaffold task.

```text
EAOS/
├── README.md
├── LICENSE
├── .editorconfig
├── .gitignore
├── global.json                         # created after SDK version pinning
├── Directory.Build.props               # shared .NET build conventions
├── Directory.Packages.props            # central NuGet versions
├── EAOS.sln
├── package.json                        # root workspace scripts/tooling
├── pnpm-workspace.yaml
│
├── docs/
│   ├── architecture/
│   │   ├── EAOS-ARCHITECTURE-BASELINE.md
│   │   ├── EAOS-ARCHITECTURE-DECISION-REGISTER.md
│   │   ├── adr/
│   │   └── diagrams/
│   ├── governance/
│   │   ├── EAOS-ENGINEERING-GOVERNANCE.md
│   │   ├── EAOS-INITIAL-TASK-REGISTER.md
│   │   ├── EAOS-IMPLEMENTATION-REGISTER.md
│   │   ├── EAOS-CHANGELOG.md
│   │   ├── EAOS-VERIFICATION-REGISTER.md
│   │   └── EAOS-CURRENT-STATE.md
│   ├── specifications/
│   │   ├── api/
│   │   ├── database/
│   │   ├── plugins/
│   │   ├── runtime/
│   │   ├── clients/
│   │   └── integrations/
│   └── runbooks/
│
├── src/
│   ├── server/
│   │   ├── EAOS.Host/
│   │   ├── EAOS.SaaSManagement.Host/
│   │   ├── EAOS.SaaSManagement/
│   │   ├── EAOS.Core/
│   │   ├── EAOS.Runtime/
│   │   ├── EAOS.PluginPlatform/
│   │   ├── EAOS.Metadata/
│   │   ├── EAOS.Infrastructure/
│   │   └── EAOS.Contracts/
│   │
│   ├── clients/
│   │   ├── web/
│   │   │   ├── saas-management/
│   │   │   ├── druchi-studio/
│   │   │   └── application/
│   │   ├── desktop/
│   │   │   └── tauri-shell/
│   │   └── mobile/
│   │       └── tauri-capacitor-shell/
│   │
│   ├── shared/
│   │   ├── frontend/
│   │   │   ├── ui/
│   │   │   ├── design-tokens/
│   │   │   ├── api-client/
│   │   │   ├── auth-client/
│   │   │   └── utilities/
│   │   └── contracts/
│   │
│   ├── sdk/
│   ├── cli/
│   └── plugins/
│       └── first-party/
│
├── tests/
│   ├── server/
│   ├── clients/
│   ├── contracts/
│   ├── integration/
│   ├── architecture/
│   └── end-to-end/
│
├── deploy/
│   ├── local/
│   ├── ci/
│   └── environments/
│
└── tools/
```

### 2.1 Directory ownership

| Location | Responsibility | Boundary |
|---|---|---|
| `docs/architecture/` | Baseline, ADRs, architecture diagrams | Single architecture authority |
| `docs/governance/` | Task, implementation, change, verification, current-state records | Single engineering governance authority |
| `docs/specifications/` | Detailed subsystem and API/database/client contracts | Specifications are subordinate to approved ADRs |
| `src/server/` | ASP.NET Core hosts and modular-monolith projects | Server-side execution only |
| `src/clients/web/saas-management/` | Employee-operated SMP web client | Separate employee identity/security surface |
| `src/clients/web/druchi-studio/` | DruChi Studio React application | Studio product surface |
| `src/clients/web/application/` | Tenant-facing web application client | Tenant identity and tenant API surface |
| `src/clients/desktop/` | Tauri 2 desktop shell and platform adapters | Desktop lifecycle and native integration |
| `src/clients/mobile/` | Tauri 2 + Capacitor mobile shell and platform adapters | Mobile lifecycle and native integration |
| `src/shared/frontend/` | Reusable React/UI/design/API/auth packages, including DruChi Elements | No server implementation dependencies; application clients consume published package APIs |
| `src/shared/contracts/` | Cross-client contract package definitions where appropriate | Must not duplicate server-owned API contracts |
| `src/sdk/` | Public extension SDK | Supported extension surface only |
| `src/cli/` | Developer and packaging CLI | Uses documented SDK/contracts |
| `src/plugins/first-party/` | First-party product and platform plugins | Must follow plugin contracts and dependency policy |
| `tests/` | Unit, contract, integration, architecture, and E2E tests | Test ownership mirrors system boundaries |
| `deploy/` | Local, CI, and environment deployment definitions | No committed secrets |
| `tools/` | Repository maintenance and development utilities | No competing application source root |

## 3. Backend project responsibility and dependency direction

| Project | Responsibility | Must not become |
|---|---|---|
| `EAOS.Host` | Main tenant/product API host and composition root | A container for business rules |
| `EAOS.SaaSManagement.Host` | SMP API host and employee authentication boundary | A tenant-facing API |
| `EAOS.SaaSManagement` | SMP application use cases and policies | A duplicate platform core |
| `EAOS.Core` | Stable domain primitives, abstractions, and shared platform contracts | A dependency on infrastructure |
| `EAOS.Runtime` | Product/plugin composition and runtime orchestration | A place for product-specific business rules |
| `EAOS.PluginPlatform` | Plugin manifests, validation, dependency/lifecycle contracts | An unrestricted dynamic code loader |
| `EAOS.Metadata` | Metadata models, validation, versioning contracts | A substitute for domain validation |
| `EAOS.Infrastructure` | Database, storage, messaging, external provider implementations | A domain/application policy owner |
| `EAOS.Contracts` | Versioned API and integration contracts | A container for persistence implementation |

**Dependency rule:** Hosts compose application modules. Runtime coordinates approved platform capabilities. Core abstractions do not depend on infrastructure. Infrastructure implements approved interfaces. Clients consume published contracts and never reference server implementation projects. Plugins depend only on documented SDK/contracts and declared extension points.

The exact assembly references, namespaces, solution filters, and deployable composition must be specified in the dependency design before project creation.

## 4. Frontend workspace rules

- pnpm is the approved workspace manager direction; exact Node.js and pnpm versions remain a separate toolchain decision.
- React + TypeScript is the approved frontend baseline.
- DruChi Elements is the EAOS-owned, library-independent shared UI system.
- shadcn/ui is the initial implementation foundation behind DruChi Elements; Tailwind CSS is the styling foundation.
- Applications and plugins must not import shadcn/ui directly; they consume approved DruChi Elements exports.
- DruChi Elements owns component contracts, design-token/theme integration, accessibility expectations, variants, and compatibility policy.
- Foundation-specific implementation details remain isolated within `src/shared/frontend/ui/`.
- Design tokens remain under `src/shared/frontend/design-tokens/`; token and theme contracts are EAOS-owned.
- DruChi Studio may use component metadata and schemas exposed by DruChi Elements for its future visual component catalog.
- Any component-foundation replacement requires a documented migration and compatibility, visual, behavioral, and accessibility verification.
- `saas-management`, `druchi-studio`, and `application` are separate frontend applications.
- Shared packages are imported through explicit package exports; no cross-application source-relative imports.
- Do not reintroduce Vue.
- Desktop/mobile may reuse approved React application packages, but shell-specific capabilities must be accessed through platform adapters.
- The exact package boundaries and build scripts must be approved in the frontend workspace technical design.

## 5. Host and deployment boundary

`EAOS.Host` and `EAOS.SaaSManagement.Host` are distinct host projects and security surfaces. This does not by itself require separate microservices or separate infrastructure at launch. Initial deployment may remain a modular-monolith deployment topology, provided employee identity, API authorization, database credentials, and tenant access remain isolated.

## 6. Plugin model

- First-party plugins are initially compiled modules integrated through explicit extension contracts.
- The repository reserves a distinct `src/plugins/first-party/` ownership boundary.
- Third-party plugin contracts are designed as public SDK/API boundaries.
- Do not assume dynamic assembly loading, arbitrary plugin code execution, sandboxing, signing infrastructure, or marketplace publication behavior until their security and lifecycle specifications are approved.

## 7. Tests and deployment

- Unit tests belong close to their owning server/client boundary under `tests/`.
- Contract tests validate published API and extension contracts.
- Architecture tests enforce dependency direction and forbidden references.
- Integration tests validate database, identity, provisioning, and synchronization boundaries.
- E2E tests validate complete web, desktop, mobile, and SMP workflows.
- `deploy/local/` contains reproducible local development dependencies/configuration.
- `deploy/ci/` contains pipeline definitions.
- `deploy/environments/` contains non-secret environment templates and deployment descriptors.
- Secrets must come from approved secret-management mechanisms and never be committed.

## 8. Toolchain items intentionally not pinned here

The following require a separate toolchain ADR before scaffolding:

- .NET SDK exact version/patch and `global.json` policy.
- Node.js exact version and pnpm exact version.
- React, TypeScript, Vite, Tailwind, shadcn/ui foundation, and DruChi Elements implementation package versions.
- Tauri 2 and Capacitor exact versions and supported integration arrangement.
- NuGet central package management details.
- Database provider packages and migration/data-access strategy.
- CI provider and deployment target specifics.

## 9. Final review gates — still required

The owner has approved the 24 structural decisions. Before repository initialization, the following design artifacts still require review/approval:

1. Exact .NET project/assembly reference diagram and solution organization.
2. Frontend package dependency graph and application build boundaries, including DruChi Elements public exports and foundation isolation.
3. Tauri 2 desktop and Tauri 2 + Capacitor mobile integration design, including native plugin and offline storage boundaries.
4. Initial deployable composition and local development topology.
5. Toolchain ADR with pinned versions.
6. DruChi Elements detailed component contracts, package exports, token/theme integration, accessibility standards, and compatibility test strategy.
7. Initial scaffold task with exact file manifest, acceptance criteria, and verification commands.

## 10. Explicit non-authorization

This approval does not initialize the repository, create directories, generate solution/project files, install dependencies, create databases, configure CI, or implement features. Those actions require the next separately approved task.
