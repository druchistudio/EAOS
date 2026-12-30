# EAOS — Enterprise Application Operating System

EAOS is a plugin-first, metadata-driven platform for composing and operating multiple enterprise application products. The repository is a monorepo with a modular-monolith .NET backend and a pnpm-managed React/TypeScript frontend workspace.

## Current development baseline

- Backend: ASP.NET Core / .NET 10.
- Frontend: React + TypeScript.
- Frontend workspace: pnpm.
- Database: SQL Server.
- Desktop direction: Tauri 2.
- Mobile direction: Tauri 2 + Capacitor.
- Styling: Tailwind CSS v4 with the required `tw:` utility prefix.
- Shared UI: EAOS-owned DruChi Elements API and shared UI packages.
- Main product/application surfaces: DruChi Studio, employee-operated SaaS Management Platform (SMP), and tenant-facing application client.
- Architecture: one monorepo and modular monolith; service extraction requires a separate architecture decision.

The v1.2 architecture baseline and its reconciliation records are maintained under `docs/architecture/`. The generic architecture workstream status and remaining work are maintained in `docs/governance/eaos-generic-architecture-workstream-status-and-roadmap.md`.

## Repository layout

- `src/server/` — .NET hosts, contracts, platform capabilities, infrastructure, plugin lifecycle and Studio server projects.
- `src/EAOS.Plugins/` — first-party plugin implementations.
- `src/clients/web/application/` — tenant-facing application client.
- `src/clients/web/druchi-studio/` — DruChi Studio and current SMP management experience.
- `src/clients/web/saas-management/` — reserved standalone SMP client boundary; current UI remains in the Studio workspace until a separately governed extraction.
- `src/shared/frontend/` — shared UI, design tokens, API/auth clients and entity workspace.
- `src/clients/desktop/` and `src/clients/mobile/` — reserved native client boundaries.
- `tests/` — server, contract and integration test projects; client E2E tests currently live under their owning frontend workspace.
- `docs/architecture/` — architecture baselines, decisions and subsystem designs.
- `docs/governance/` — workstream status, implementation evidence, verification and acceptance records.

Some approved logical boundaries (including EAOS.Core, EAOS.Runtime, SDK, CLI and native client shells) are reserved for their bounded implementation tasks. A directory or project boundary is not evidence that its full target capability is implemented.

## Prerequisites

Install:
- .NET 10 SDK.
- Node.js 22.
- pnpm 10.12.1 (the current GEN-008 validation workflow uses this version).

## Frontend development

From the repository root:

```bash
pnpm install
pnpm dev
```

Run the tenant application:

```bash
pnpm dev:application
```

The workspace also contains the separate DruChi Studio and shared frontend packages. Check each package's `package.json` for its available development and test scripts.

## Backend development

Restore and build the solution:

```bash
dotnet restore EAOS.sln
dotnet build EAOS.sln
```

Run the main application host:

```bash
dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj
```

Run the SMP API host:

```bash
dotnet run --project src/server/EAOS.SaaSManagement.Host/EAOS.SaaSManagement.Host.csproj
```

Database-backed capabilities require the relevant SQL Server connection configuration. The SMP host uses the `ConnectionStrings:SaaSManagementDB` connection string. Do not point automated tests at a developer or production database; use an isolated test database and the repository's ownership safeguards.

## Validation commands

```bash
pnpm architecture:check
pnpm typography:check
pnpm tailwind:check

pnpm --filter @eaos/entity-workspace typecheck
pnpm --filter @eaos/entity-workspace test

pnpm --filter @eaos/application typecheck
pnpm --filter @eaos/application test
pnpm --filter @eaos/application build

pnpm --filter @eaos/druchi-studio typecheck
pnpm --filter @eaos/druchi-studio test
pnpm --filter @eaos/druchi-studio build

dotnet test EAOS.sln
```

The branch-targeted GitHub Actions workflow `.github/workflows/gen-008-baseline-validation.yml` runs the defined .NET and frontend baseline gates. A committed workflow is not proof of a successful run; inspect its actual run and test results.

## Architecture and security status

EAOS is under active development. The existence of a host, API, project, contract, test or UI does not by itself establish production readiness.

Current important boundaries:
- SMP employee identity and platform persistence are separate from tenant identity and tenant product databases.
- Product/Tenant AppConfiguration ownership remains disabled until trusted tenant context and tenant database routing are implemented.
- Plugins own their entities, services, APIs and database mappings. A plugin must not access another plugin's private tables.
- Plugin packages are not trusted executable assemblies; runtime resolution is bound to host-registered trusted providers and immutable version records.
- Shared UI and Admin Shell remain application-neutral.
- DruChi Studio content authoring must use the platform's first-class Content Editor Forms and governed schemas/contracts; JSON Schema is not the primary authoring interface.
- Production deployment identity, security isolation and operational readiness require separate evidence and acceptance.

## Governance

Start with:
- `docs/architecture/EAOS-ARCHITECTURE-BASELINE-FULL.md`
- `docs/architecture/EAOS-v1-architecture-v1.2.md`
- `docs/architecture/EAOS-ARCHITECTURE-RECONCILIATION-2026-11-22.md`
- `docs/architecture/EAOS-GENERIC-ARCHITECTURE-AUDIT-AND-TARGET.md`
- `docs/governance/eaos-generic-architecture-workstream-status-and-roadmap.md`

The 8 December 2026 `docs/governance/EAOS-CURRENT-STATE.md` file is a historical snapshot and must not be used as the current branch status. Use the dated workstream governance records and current branch evidence instead.
