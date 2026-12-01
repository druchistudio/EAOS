# EAOS Initial Task Register

**Status:** DEC-001–DEC-018, REPO-001–REPO-024, and TECH-001–TECH-022 owner-approved; implementation and detailed technical design tasks remain pending  
**Repository:** New, not initialized  
**Implementation:** Not started

## 1. Workstreams

| Workstream | Scope |
|---|---|
| ARCH | Architecture consolidation and ADRs |
| GOV | Engineering governance and records |
| WS | Repository/workspace baseline |
| TOOL | Toolchain and build conventions |
| FOUNDATION | Minimal executable foundation |
| SECURITY | Identity, authorization, tenant isolation |
| DATA | Provider abstractions and migrations |
| RUNTIME | Metadata/plugin/runtime foundation |
| CLIENT | React and Tauri client foundation |

## 2. Sequenced tasks

| Task ID | Title | Deliverable | Depends on | Status |
|---|---|---|---|---|
| EAOS-ARCH-001 | v1.1/v1.2 architecture rebaseline | Owner-approved consolidated baseline and decision register | Source documents | DEC-001–DEC-018 recorded; baseline package updated |
| EAOS-GOV-001 | Engineering governance baseline | Approved governance, task and evidence registers | ARCH-001 | Proposed |
| EAOS-WS-001 | Repository structure approval | Approved repository layout and dependency map | ARCH-001, GOV-001 | REPO-001–REPO-024 approved |
| EAOS-TOOL-001 | Toolchain ADR | Exact compatible SDK/runtime/package-manager/build/test versions | WS-001 | Technical direction TECH-001–TECH-009 approved; exact versions and validation pending |
| EAOS-WS-002 | Initialize repository skeleton | Minimal root files and approved directory skeleton | WS-001, TOOL-001 | Blocked |
| EAOS-FOUNDATION-001 | Backend host skeleton | Minimal ASP.NET Core host, configuration, DI, health endpoint | WS-002 | Blocked |
| EAOS-FOUNDATION-002 | Frontend workspace skeleton | Minimal React/TypeScript apps and DruChi Elements foundation | WS-002, TOOL-001, EAOS-CLIENT-001 | Blocked pending scaffold authorization |
| EAOS-FOUNDATION-003 | Automated quality gates | Build, lint, unit-test and architecture checks | FOUNDATION-001/002 | Blocked |
| EAOS-CLIENT-001 | DruChi Elements technical specification | Public component contracts, package exports, tokens/themes, foundation adapter, accessibility and compatibility tests | TECH-022, TOOL-001 | Approved direction; detailed specification pending |
| EAOS-SEC-001 | Security-domain specification | SaaS Management Platform vs tenant identity and authorization contracts | ARCH-001 | Proposed |
| EAOS-DATA-001 | Tenant database architecture specification | Provider, routing, migration, tenant-isolation contracts | ARCH-001 | Proposed |
| EAOS-CORE-001 | Core platform contracts | Approved identity/tenant/authorization abstractions | SEC-001, DATA-001 | Blocked |
| EAOS-FOUNDATION-004 | First vertical slice specification | One end-to-end use case and acceptance tests | CORE-001 | Blocked |

## 3. First task acceptance criteria — EAOS-ARCH-001

- Consolidates v1.1 and v1.2 without weakening v1.1 invariants.
- Explicitly applies v1.2 precedence where it corrects v1.1 interpretation.
- Separates approved decisions, target capabilities, proposals, and pending specifications.
- Does not claim implementation exists.
- Includes product/database/security/local-first/synchronization/subscription/SaaS Management Platform/plugin/Studio/AI/reporting/SDK/CLI/Marketplace/infrastructure domains.
- Captures v1.2 SDI, AppConfiguration, themes, typography, save freshness, and concurrency requirements.
- Records every unresolved implementation gate.
- Has an owner approval status and version.

## 4. Task sequencing rules

- Do not start EAOS-WS-002 before EAOS-WS-001 and EAOS-TOOL-001 are approved.
- Do not start feature implementation before the foundation build and quality gates are verified.
- Do not implement identity or tenant persistence before security and data contracts are approved.
- Only one Cursor implementation task is active at a time.
- Each task has an exact file manifest and verification evidence.


## 5. Detailed technical specification approval update — 21 November 2026

The owner approved DTS-001–DTS-108 across all ten review groups. The owner also approved the TanStack Table direction as DTS-109, complementing TECH-022 DruChi Elements.

These approvals authorize detailed specification preparation and review only. They do not authorize repository initialization, scaffolding, dependency installation, database creation, CI/CD setup or implementation.

See:
- `EAOS-DTS-APPROVAL-RECORD.md`
- `EAOS-NEXT-DTS-REVIEW-PLAN.md`
- `../specifications/clients/DRUCHI-ELEMENTS-TECHNICAL-DESIGN.md`

**Next planned task:** Prepare Review Batch A — Backend foundations (DTS-001–009), including the backend project responsibility matrix, dependency graph, module composition contracts and API conventions. Obtain owner review before proceeding to implementation-oriented work.
