# EAOS Greenfield Rebaseline Package

**Package status:** DEC-001–DEC-018, REPO-001–REPO-024, and TECH-001–TECH-022 owner-approved; detailed designs, exact version pinning, and workspace initialization pending  
**Architecture source baseline:** EAOS v1.1 + EAOS v1.2  
**Repository status:** New repository; not initialized  
**Implementation status:** No application implementation authorized by this package

## Purpose

This package establishes the first controlled rebaseline for the EAOS greenfield repository. It consolidates the approved logical architecture, records governing invariants, separates approved decisions from unresolved specifications, and defines development governance.

## Package contents

- `architecture/EAOS-ARCHITECTURE-BASELINE.md` — consolidated logical architecture baseline.
- `architecture/EAOS-ARCHITECTURE-DECISION-REGISTER.md` — approved decisions, pending decisions, and implementation gates.
- `governance/EAOS-ENGINEERING-GOVERNANCE.md` — task, Cursor, change-control, verification, and handoff rules.
- `governance/EAOS-REPOSITORY-STRUCTURE-PROPOSAL.md` — owner-approved physical repository structure and directory ownership; final technical design/toolchain gates remain.
- `governance/EAOS-INITIAL-TASK-REGISTER.md` — sequenced architecture and workspace tasks.
- `governance/EAOS-OWNER-APPROVAL-DECISION-GUIDE.md` — owner approval topics, descriptions, and recommendations.
- `specifications/clients/DRUCHI-ELEMENTS-TECHNICAL-DESIGN.md` — DruChi Elements architecture, boundaries, contracts, and implementation requirements.

## Source precedence

1. `EAOS-v1-architecture-v1.2.md` is the v1.2 addendum and takes precedence where it explicitly clarifies or corrects v1.1.
2. `EAOS-v1-architecture-v1.1.md` remains normative for all unaffected architecture decisions.
3. Owner decisions DEC-001 through DEC-018, REPO-001 through REPO-024, and TECH-001 through TECH-022 were explicitly approved on 21 November 2026 (UTC). Their approved status is recorded in the decision register. Exact compatible toolchain versions and detailed subsystem designs remain pending.

## Important boundary

The documents define logical architecture and governance. The proposed physical repository structure is not yet approved. No code, project files, database migrations, or deployment resources are created by this package. The approved decisions authorize architecture and technical-direction rebaseline only; they do not authorize repository scaffolding or feature implementation.


## Terminology update

The former Control Panel product surface is renamed **EAOS SaaS Management Platform (SMP)** and is operated by DruChi Technology employees. Employee identity and tenant identity remain isolated. The owner explicitly approved `SaaSManagementDB` as the SMP database name (DEC-003).


## Physical repository structure approval

The owner explicitly approved all 24 physical repository structure decisions on 21 November 2026 at 19:51:12 UTC. The approved structure is a single EAOS monorepo with authoritative `docs/`, `src/`, `tests/`, `deploy/`, and `tools/` roots. See `governance/EAOS-REPOSITORY-STRUCTURE-PROPOSAL.md` and the architecture decision register.

The owner also approved the naming change from **EAOS Studio** to **DruChi Studio**. EAOS remains the platform name.

**Repository state remains uninitialized.** Approval does not authorize scaffolding, dependency installation, database creation, CI setup, or feature implementation. Exact toolchain versions, project dependency diagrams, client-shell integration design, and the first bounded scaffold task remain separate approval gates.


## Technical direction approval

The owner approved TECH-001 through TECH-021 at 20:01:06 UTC and TECH-022 at 20:04:27 UTC on 21 November 2026. TECH-022 establishes **DruChi Elements** as the EAOS-owned, library-independent UI component system. shadcn/ui is the initial implementation foundation behind DruChi Elements; application code consumes DruChi Elements APIs rather than importing foundation components directly. See the architecture baseline, decision register, repository proposal, engineering governance, and DruChi Elements technical design.


## Latest owner approvals — 21 November 2026

- DTS-001 through DTS-108: all ten detailed technical specification groups approved for detailed specification preparation and review.
- DTS-109: TanStack Table approved as the initial headless advanced table engine inside DruChi Elements; shadcn/ui remains the initial presentation foundation.
- DruChi Elements owns the application-facing DataTable API. Consumer applications must not couple directly to TanStack Table or shadcn/ui.
- The next review sequence is recorded in `governance/EAOS-NEXT-DTS-REVIEW-PLAN.md`; the first batch is backend foundations (DTS-001–009).

**Repository remains uninitialized. Implementation has not started and is not authorized.** These approvals authorize specification work only.


### DTS-109 owner clarification

The owner explicitly confirmed that developers must use DruChi Elements' own exported `DataTable` API. TanStack Table is an internal initial engine, not the consumer-facing API. The detailed API shape and contract requirements are captured in the DruChi Elements technical design and will be finalized during Review Batch E. This remains specification work only.
