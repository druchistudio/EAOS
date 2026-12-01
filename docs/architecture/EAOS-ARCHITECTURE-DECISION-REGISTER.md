# EAOS Architecture Decision Register

**Status:** DEC-001–DEC-018, REPO-001–REPO-024, and TECH-001–TECH-022 owner-approved; detailed technical specifications and validation gates remain  
**Decision source:** v1.1 baseline and v1.2 approved updates  
**Owner approval record:** DEC-001 through DEC-018 explicitly approved on 21 November 2026 at 19:34:34 UTC.
**Rule:** A decision is approved only where the source explicitly records it as selected/confirmed. Proposed values remain proposed.

## 0. Owner-approved decisions DEC-001 through DEC-018

| Owner decision | Approved position | Status |
|---|---|---|
| DEC-001 | Rename Control Panel to EAOS SaaS Management Platform (SMP) | Approved |
| DEC-002 | SMP is owned and operated by DruChi Technology employees | Approved |
| DEC-003 | Separate SMP employee identity/security domain; use `SaaSManagementDB` | Approved |
| DEC-004 | Distinct SMP web application and API/security surface; modular-monolith deployment initially is permitted | Approved |
| DEC-005 | Public, application-specific invitation, platform-wide invitation, partner-assisted, and employee-assisted registration | Approved |
| DEC-006 | Validated provisioning sequence with payment/approved entitlement gate, tenant database setup, migrations, seed data, and initial administrator | Approved |
| DEC-007 | Defined tenant lifecycle states and controlled transitions | Approved |
| DEC-008 | Initial tenant administrator receives verified invitation and sets personal credentials | Approved |
| DEC-009 | Shared, Dedicated, and Client Custom Server tenant database modes | Approved |
| DEC-010 | Server-backed web application startup | Approved |
| DEC-011 | Tauri 2 desktop startup with eligible optional local-first SQLite | Approved |
| DEC-012 | Tauri 2 + Capacitor mobile startup with eligible optional local-first SQLite | Approved |
| DEC-013 | Explicit tenant/product switching with isolated local data and sync state | Approved |
| DEC-014 | Product-specific first-login onboarding checklist | Approved |
| DEC-015 | Versioned product/plugin releases and controlled migrations | Approved |
| DEC-016 | Server-authoritative suspension, expiry, and reactivation; offline expiry is read-only | Approved |
| DEC-017 | Deny-by-default, audited, time-limited employee support access | Approved |
| DEC-018 | Paid plans require payment before provisioning; trial/free/complimentary exceptions are controlled and audited | Approved |

Approval is limited to the positions above and the descriptions/recommendations in the owner decision guide. It does not approve the physical repository structure, exact toolchain versions, or implementation details still listed as pending.

## 1. Approved architecture decisions

| ID | Decision | Approved position |
|---|---|---|
| ADR-0001 | Product architecture | Plugin-first, metadata-driven platform |
| ADR-0002 | Initial deployment | Modular monolith; logical boundaries are not separate services |
| ADR-0003 | Backend | ASP.NET Core / .NET 10 |
| ADR-0004 | Frontend | React + TypeScript |
| ADR-0005 | UI component system | EAOS-owned DruChi Elements; shadcn/ui initial implementation foundation behind its public API; Tailwind CSS |
| ADR-0006 | Desktop shell | Tauri 2 |
| ADR-0007 | Mobile direction | Tauri 2 with Capacitor |
| ADR-0008 | Desktop interaction | SDI; independent top-level work-surface windows |
| ADR-0009 | Server DB providers | SQL Server and PostgreSQL |
| ADR-0010 | Local operational DB | SQLite for supported desktop/mobile local-first operation |
| ADR-0011 | Product database boundary | Each product has its own transactional DB boundary |
| ADR-0012 | Tenant DB modes | Shared, Dedicated, Client Custom Server |
| ADR-0013 | SaaS Management Platform security domain | Separate SaaS Management Platform identity domain in SaaSManagementDB |
| ADR-0014 | Web and SaaS Management Platform persistence | Server DB only; SQLite is not operational store |
| ADR-0015 | Local-first persistence | Tenant/product-specific SQLite is primary operational store after successful provisioning |
| ADR-0016 | Device tenant/product isolation | Separate local DB and sync state per tenant/product |
| ADR-0017 | Active user session | One active tenant user per app session |
| ADR-0018 | Logout behavior | Clear active session secrets; retain local data, sync state, and provisioned local auth profiles |
| ADR-0019 | Offline authentication | Protected local password verifier; never store plaintext passwords |
| ADR-0020 | Synchronization identity | Device/tenant/product-scoped identity independent of active user |
| ADR-0021 | Sync dataset | All tenant business data for the relevant product/tenant; user access remains authorization-controlled |
| ADR-0022 | Sync pattern | Transactional outbox, batching, idempotency, incremental pull, checkpoints, optimistic concurrency |
| ADR-0023 | Closed-app background sync | Not guaranteed/required for v1 |
| ADR-0024 | Stale sync updates | Reject stale version; preserve local change for review/re-edit |
| ADR-0025 | Offline subscription expiry | Existing local data read-only; writes blocked |
| ADR-0026 | Partner commission | 30% pool; referral incentives 10% + 5%; partner retains 15% if both qualify |
| ADR-0027 | Media storage direction | Backblaze via EAOS API, tenant/plugin organization and subscription quotas |
| ADR-0028 | AppConfiguration cardinality | Exactly one logical AppConfiguration table per tenant database |
| ADR-0029 | AppConfiguration scope | Application and Plugin scopes in same table; PluginId null/required respectively |
| ADR-0030 | Configuration UX | Hierarchical Tools → Options-style settings |
| ADR-0031 | Theme designers | Separate Admin and CMS designers, shared token engine, separate token sets |
| ADR-0032 | Typography | Independent Admin/CMS typography; six base size choices; rem-based scale independent of layout geometry |
| ADR-0033 | Save and Continue Editing | Reload committed record from current operational store |
| ADR-0034 | Concurrency | Explicit optimistic concurrency; no silent overwrite or loss of unsynchronized edits |

## 2. Owner-approved technical decisions TECH-001 through TECH-022

The owner explicitly approved TECH-001 through TECH-021 on 21 November 2026 at 20:01:06 UTC and approved TECH-022 on 21 November 2026 at 20:04:27 UTC. Approval records the selected technical direction and governance policy; it does not claim that compatibility proofs, exact patch-version pinning, or implementation have been completed.

| ID | Approved technical direction | Status |
|---|---|---|
| TECH-001 | .NET 10 LTS for ASP.NET Core/backend | Approved |
| TECH-002 | Pin exact .NET SDK in root `global.json`; centralize NuGet versions in `Directory.Packages.props` | Approved |
| TECH-003 | Use current supported Node.js LTS with exact version pinned | Approved |
| TECH-004 | pnpm with exact version pinned through root `package.json` `packageManager` | Approved |
| TECH-005 | React + TypeScript + Vite with compatible versions centrally controlled | Approved |
| TECH-006 | Tailwind CSS and shadcn/ui as initial UI implementation foundation, behind DruChi Elements | Approved |
| TECH-007 | Tauri 2 desktop; pin Rust toolchain versions | Approved |
| TECH-008 | Tauri 2 + Capacitor mobile direction, subject to integration/compatibility validation | Approved |
| TECH-009 | Central NuGet versions and controlled pnpm lockfile; no floating production dependencies | Approved |
| TECH-010 | One root `EAOS.sln` with approved modular project groupings; no automatic project-per-feature split | Approved |
| TECH-011 | Enforce approved backend dependency direction through architecture tests | Approved |
| TECH-012 | Three separate React applications: SMP, DruChi Studio, and tenant application | Approved |
| TECH-013 | Shared frontend packages for UI, design tokens, API client, auth client, and utilities, with explicit exports and boundaries | Approved |
| TECH-014 | Each frontend app has its own build/test/deployment boundary; shared packages validated through the monorepo | Approved |
| TECH-015 | Tauri 2 desktop with React UI, Rust native adapters, SQLite where local-first is eligible, and independent SDI windows | Approved |
| TECH-016 | Tauri 2 + Capacitor mobile direction with React UI, controlled platform adapters, and isolated local-first state | Approved |
| TECH-017 | Complete Tauri 2 + Capacitor technical proof/design before shell implementation | Approved |
| TECH-018 | Modular-monolith initial deployment with separate SMP and tenant security boundaries | Approved |
| TECH-019 | Reproducible local development; only justified infrastructure dependencies, no assumed mandatory Redis/RabbitMQ | Approved |
| TECH-020 | Bounded, staged scaffold tasks; desktop/mobile shells only after integration design | Approved |
| TECH-021 | Cursor task governance: one task at a time, exact scope/file manifest, contracts, acceptance criteria, verification evidence, and records | Approved |
| TECH-022 | Create DruChi Elements as EAOS-owned, library-independent UI system; shadcn/ui is the initial implementation foundation behind its stable APIs | Approved |

### TECH-022 — DruChi Elements constraints

- All three React applications consume DruChi Elements rather than importing shadcn/ui directly.
- DruChi Elements owns component contracts, design-token/theme integration, accessibility and interaction expectations, variants, and compatibility policy.
- Foundation-specific implementation and dependencies are isolated behind DruChi Elements.
- Foundation replacement requires migration planning and compatibility, visual, behavioral, and accessibility verification; it is not assumed to be zero-effort.
- DruChi Studio may consume approved component metadata/contracts for its future component catalog and visual builder.
- Package placement remains within approved `src/shared/frontend/ui/` and `src/shared/frontend/design-tokens/` boundaries.

## 3. Pending decisions and detailed specifications

| ID | Area | Required decision/specification | Blocks |
|---|---|---|---|
| P-001 | Repository | Approve physical repository structure and project boundaries | Scaffolding |
| P-002 | Toolchain | Pin SDK/runtime/package-manager versions | Scaffolding and CI |
| P-003 | Deployables | Define initial executable/API hosts inside modular monolith | Host setup |
| P-004 | Plugin platform | Manifest, dependency graph, compatibility, lifecycle, signing, isolation | Plugin implementation |
| P-005 | Metadata | Schemas, versioning, validation, migration and rollback | Runtime |
| P-006 | Tenant routing | Shared DB isolation enforcement, connection resolution and test strategy | Data access |
| P-007 | Identity | Auth protocols, token/session lifecycle, MFA, recovery, key management | Authentication |
| P-008 | Authorization | Exact role/user merge and deny semantics | Authorization |
| P-009 | Local auth | Password verifier algorithm/parameters, secure storage, device lifecycle | Offline login |
| P-010 | Sync protocol | Request/response DTOs, cursor, ordering, tombstones, idempotency, retries | Sync |
| P-011 | Sync conflict | Conflict payload, state machine, resolution workflow | Sync UI/API |
| P-012 | Subscription | Signed entitlement, clock tampering, grace, renewal and revocation | Offline licensing |
| P-013 | AppConfiguration | Physical schema, indexes, uniqueness, serialization, secret encryption | Configuration persistence |
| P-014 | Config resolver | Protected defaults and exact precedence/merge semantics | Runtime config |
| P-015 | Theme | Canonical token dictionary, persistence, versioning, preview and publish | Theme Studio |
| P-016 | Typography | Exact six size multipliers, heading defaults and visual test matrix | Theme implementation |
| P-017 | Tauri SDI | Window lifecycle, naming, restoration, deep links, secure IPC | Desktop shell |
| P-018 | Concurrency API | Provider-specific token and conflict response contract | Forms/API |
| P-019 | Storage | Backblaze bucket/key strategy, access, quotas, lifecycle | Media service |
| P-020 | Reporting | Semantic contracts, safe compiler, query limits, multi-plugin authorization | Reporting |
| P-021 | AI | Provider policy, model registry, context boundaries, tool approvals, evaluation | AI runtime |
| P-022 | Marketplace | Publisher verification, review, package trust, settlement | Marketplace |
| P-023 | Operations | Environments, CI/CD, secrets, backup/restore, DR, SLOs | Production readiness |

## 4. Proposed—not approved—decisions

These are candidates for review, not current architecture facts:

- Repository name `EAOS` (subject to availability and owner confirmation).
- Proposed folder layout in `EAOS-REPOSITORY-STRUCTURE-PROPOSAL.md`.
- Initial CI provider and branching strategy.
- Exact modular-monolith project split.
- Exact package manager and lockfile policy.
- Exact API versioning convention.
- Exact logging/telemetry stack.
- Exact migration tool and ORM/data-access strategy.
- Exact unit/integration testing frameworks.

## 5. Decision lifecycle

`Proposed → Under Review → Approved / Rejected → Superseded`

Each ADR must contain: context, decision, status, alternatives considered, consequences, security/data impact, migration/compatibility impact, owner approval, and links to affected specifications/tasks.

Approved invariants cannot be changed by implementation prompts. Any change requires a new ADR and explicit approval.


## 6. Owner-approved physical repository structure decisions (21 November 2026)

All 24 decisions were explicitly approved by the owner at 19:51:12 UTC. The approved structure and directory ownership are recorded in `governance/EAOS-REPOSITORY-STRUCTURE-PROPOSAL.md`.

| ID | Approved decision | Status |
|---|---|---|
| REPO-001 | Single EAOS monorepo | Approved |
| REPO-002 | Root organization: `docs/`, `src/`, `tests/`, `deploy/`, `tools/` | Approved |
| REPO-003 | Canonical documentation ownership under `docs/` | Approved |
| REPO-004 | One root .NET solution with modular project groupings | Approved |
| REPO-005 | pnpm frontend workspace | Approved |
| REPO-006 | Modular-monolith backend | Approved |
| REPO-007 | Separate SMP host/security boundary; modular-monolith deployment initially permitted | Approved |
| REPO-008 | Explicit backend project boundaries | Approved |
| REPO-009 | Versioned API contracts | Approved |
| REPO-010 | Product plugins separate from platform kernel/runtime | Approved |
| REPO-011 | React + TypeScript frontend | Approved |
| REPO-012 | Separate SMP web client | Approved |
| REPO-013 | Separate DruChi Studio web application | Approved |
| REPO-014 | Separate tenant application web client | Approved |
| REPO-015 | Shared frontend packages | Approved |
| REPO-016 | Shared React UI with separate Tauri desktop/mobile shells | Approved |
| REPO-017 | Tauri 2 + Capacitor technical design required before implementation | Approved |
| REPO-018 | Reserve separate SDK and CLI boundaries | Approved |
| REPO-019 | Compiled first-party plugin modules initially | Approved |
| REPO-020 | Explicit third-party plugin SDK/contract boundaries | Approved |
| REPO-021 | Separate test organization by test responsibility | Approved |
| REPO-022 | Separate deployment organization for local, CI, and environments | Approved |
| REPO-023 | Explicit dependency direction and architecture enforcement | Approved |
| REPO-024 | Repository hygiene: no secrets, generated output, local DBs, or environment credentials | Approved |

### Naming amendment

The owner explicitly requested that **EAOS Studio** be renamed **DruChi Studio**. This applies to the product name and its repository-facing application/package labels. EAOS remains the platform name. The approved web client directory is `src/clients/web/druchi-studio/`.

### Remaining gates

Approval of the physical structure does not pin toolchain versions or authorize scaffolding. The following remain pending:
- Exact .NET SDK, Node.js, pnpm, React, TypeScript, Tauri, and Capacitor versions.
- Exact server assembly/project references and solution filters.
- Frontend package dependency/build graph.
- Tauri 2 + Capacitor integration design.
- Initial deployable composition and local development topology.
- An approved, bounded scaffold task with exact file manifest and verification evidence.


## 7. Detailed technical specification direction approvals — 21 November 2026

The owner approved all detailed technical specification groups for preparation and review:

| Approval | Specification range | Status |
|---|---|---|
| DTS-001–009 | Backend architecture and application foundation | Approved |
| DTS-010–019 | Tenant, identity and SaaS Management Platform | Approved |
| DTS-020–029 | Database and data architecture | Approved |
| DTS-030–039 | Synchronization and offline-first | Approved |
| DTS-040–052 | DruChi Elements and frontend | Approved |
| DTS-053–067 | DruChi Studio and metadata | Approved |
| DTS-068–076 | Plugin platform and extensibility | Approved |
| DTS-077–085 | Desktop and mobile | Approved |
| DTS-086–095 | Reporting, AI and integrations | Approved |
| DTS-096–108 | Marketplace, security, operations and deployment | Approved |

### DTS-109 — Advanced Data Table Architecture

**Status:** Owner-approved direction; detailed specification pending.

TanStack Table is approved as the initial headless table engine within DruChi Elements for advanced data-table capabilities. shadcn/ui remains the initial presentation foundation. DruChi Elements owns and exports the developer-facing `DataTable` API and its public types. SMP, DruChi Studio, tenant applications and first-party plugins consume this API rather than constructing application tables directly from TanStack Table or shadcn/ui. TanStack-specific types remain behind the DruChi Elements implementation boundary. TanStack Virtual may be evaluated for virtualization based on measured performance needs. Server-side query, pagination, filtering, sorting, selection, accessibility and authorization contracts require detailed specification.

These approvals authorize detailed specification work only. They do not authorize repository initialization, scaffolding, package installation, database creation, CI/CD setup or implementation.
