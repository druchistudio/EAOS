# EAOS Architecture and Capability Gap Assessment

Assessment version: 1.0  
Date: 11 December 2026  
Scope: working tree of the DruChi-EAOS monorepo  
Method: read-only source, configuration, and test-inventory inspection  
Status: not owner-approved

This assessment describes the code that is on disk. It is not a restatement of the approved architecture baseline, and it does not mark any item as owner-approved.

## Repository baseline

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `943de9f6672cefe90da2a97ef45fcf8d0e581330` |
| HEAD subject | `dev-003 pahse2` |
| HEAD date | 6 December 2026 |
| Working tree at inspection start | Dirty. Many tracked files are modified. Many paths are untracked. |
| What was inspected | The working tree, including uncommitted source. Findings can exist only in uncommitted files. |
| What was not done | No source edits, no package changes, no migrations, no database connections, no test execution, no branch changes. |

A gitignored file named `developemnt-credentials.txt` is present at the repository root. It was not opened.

## Assessment scope

In scope:

- Backend projects under `src/server`
- Frontend workspace under `src/clients/web` and `src/shared/frontend`
- Desktop and mobile shells
- Plugin and module contracts
- SQL schema defined in source
- Test source inventory
- Comparison with the approved baseline supplied in the audit brief

Out of scope:

- Runtime verification against a live SQL Server instance
- Pass or fail results for any test suite
- Production configuration that exists only outside this repository
- Implementation of any finding

## How to read the reports

| Document | Contents |
|---|---|
| [01-repository-inventory.md](01-repository-inventory.md) | Projects, packages, placeholders, coupling |
| [02-current-architecture.md](02-current-architecture.md) | Host, tenancy, provisioning, request flows |
| [03-metadata-engine-assessment.md](03-metadata-engine-assessment.md) | Metadata capabilities and numeric defaults |
| [04-shared-engines-inventory.md](04-shared-engines-inventory.md) | Engines that execute, and engines that do not |
| [05-plugin-platform-assessment.md](05-plugin-platform-assessment.md) | Catalogue plugins, module lifecycle, isolation |
| [06-database-and-provisioning-assessment.md](06-database-and-provisioning-assessment.md) | Control plane, tenant databases, SQLite, migrations |
| [07-identity-security-assessment.md](07-identity-security-assessment.md) | Authentication, authorization, isolation, risks |
| [08-subscription-entitlement-assessment.md](08-subscription-entitlement-assessment.md) | Plans, ala-carte pricing, enforcement |
| [09-application-capability-matrix.md](09-application-capability-matrix.md) | Commerce, Academy, Studio, SMP, Host |
| [10-test-and-quality-assessment.md](10-test-and-quality-assessment.md) | Test inventory. No suites were executed. |
| [11-open-issues-and-risks.md](11-open-issues-and-risks.md) | Defects, violations, severity |
| [12-proposed-features-and-enhancements.md](12-proposed-features-and-enhancements.md) | Proposals only. Nothing implemented here. |
| [13-prioritized-development-roadmap.md](13-prioritized-development-roadmap.md) | Temporary GAP ids, pending owner approval |
| [14-architecture-flowcharts.md](14-architecture-flowcharts.md) | Flows as implemented in source |
| [EAOS-PLUGIN-DEVELOPMENT-PHASE2-CORE-RESET-AND-CATEGORY-VALIDATION-REPORT.md](EAOS-PLUGIN-DEVELOPMENT-PHASE2-CORE-RESET-AND-CATEGORY-VALIDATION-REPORT.md) | Phase 2 Core reset, clean SMP, Commerce tenant, Category metadata validation, and stop conditions |
| [EAOS-PLUGIN-DEVELOPMENT-PHASE3-PRODUCT-CATALOGUE-PLUGIN-VALIDATION-REPORT.md](EAOS-PLUGIN-DEVELOPMENT-PHASE3-PRODUCT-CATALOGUE-PLUGIN-VALIDATION-REPORT.md) | Phase 3 Commerce-only baseline, Plugin Setup mandatory composition, Product Catalogue plugin, Category migration/CRUD validation |
| [EAOS-PLUGIN-DEVELOPMENT-PHASE3-1-HOST-OWNERSHIP-AND-DATABASE-CLEANUP-REPORT.md](EAOS-PLUGIN-DEVELOPMENT-PHASE3-1-HOST-OWNERSHIP-AND-DATABASE-CLEANUP-REPORT.md) | Phase 3.1 Host plugin ownership cleanup, contribution-owned catalogue/features/migrations, development database baseline |
| [EAOS-PLUGIN-DEVELOPMENT-PHASE3-2A-GENERIC-MANDATORY-VALIDATION-AND-DATABASE-ACCUMULATION-FIX-REPORT.md](EAOS-PLUGIN-DEVELOPMENT-PHASE3-2A-GENERIC-MANDATORY-VALIDATION-AND-DATABASE-ACCUMULATION-FIX-REPORT.md) | Phase 3.2A generic mandatory composition, removal of live Plugin Setup mutation, and development database accumulation fix |
| [EAOS-CORE-LEGACY-TEST-CLEANUP-REPORT.md](EAOS-CORE-LEGACY-TEST-CLEANUP-REPORT.md) | Core cleanup that removed legacy and architecture-incompatible tests and plugin-specific test projects |
| [EAOS-PLUGIN-DIRECTORY-CLEANUP-REPORT.md](EAOS-PLUGIN-DIRECTORY-CLEANUP-REPORT.md) | Plugin directory reset that retained only the GST plugin under `src/EAOS.Plugins/` |
| [EAOS-CORE-STABILIZATION-PHASE4-REPORT.md](EAOS-CORE-STABILIZATION-PHASE4-REPORT.md) | Core baseline stabilization: InitialEaosCore triggers, persistence-test alignment, and application-context test isolation |
| [EAOS-CORE-STABILIZATION-PHASE4A-COMPLETION-REPORT.md](EAOS-CORE-STABILIZATION-PHASE4A-COMPLETION-REPORT.md) | Phase 4 completion: lock status, isolated build verification, residual Core dependency assessment, and remaining owner decisions |
| [EAOS-PLUGIN-CATALOGUE-SOURCE-OF-TRUTH-CORRECTION-REPORT.md](EAOS-PLUGIN-CATALOGUE-SOURCE-OF-TRUTH-CORRECTION-REPORT.md) | Plugin catalogue source-of-truth correction: registered contributions, stale authoring JSON cleanup, and application composition lookup |
| [EAOS-APPLICATION-PLUGIN-COMPOSITION-API-ROUTING-FIX-REPORT.md](EAOS-APPLICATION-PLUGIN-COMPOSITION-API-ROUTING-FIX-REPORT.md) | Application Plugin Composition 404 investigation: stale EAOS.Host binaries, Studio base URL, and available-plugins route verification |

Evidence types used throughout:

- **Source-code evidence.** A type, method, or route exists and was read.
- **Database/migration evidence.** A `CREATE TABLE` or EF migration exists in source. The live catalog was not queried.
- **Test evidence.** A test method exists in source. Execution was not performed, so pass or fail is unknown.
- **Configuration evidence.** A committed `appsettings` or package manifest.
- **Documentation-only evidence.** A README or governance note. It does not prove runtime behavior.

Confidence:

- **HIGH.** Direct source was read for the finding, or a count was produced by search in this audit.
- **MEDIUM.** Source was traced by inspection, and runtime behavior was not executed.
- **LOW.** Documentation or an indirect reference only.

## Executive summary

### 1. Overall architecture health

EAOS is a working modular-monolith **host**, not a set of independently implemented platform projects. `EAOS.Host` owns onboarding, provisioning, identity, commerce, runtime metadata, and management APIs. `EAOS.Core`, `EAOS.Metadata`, and `EAOS.Runtime` are reserved projects with a README and no C# implementation. They are not in `EAOS.sln`.

The control-plane and per-instance SQL design is present in source: string tenant and instance identifiers, one SQL Server database name per application instance, and a separate `SaaSManagementDB` for the control plane and SMP identity. That design was not executed against a server in this audit.

Confidence: **MEDIUM** for behavior, **HIGH** for project placement.

### 2. Actual completed capabilities

These paths are implemented in source and have dedicated tests in the tree. Tests were not run.

- Hostname resolution of a product root or an instance domain to a string tenant and instance (`OnboardingService.ResolveHost`).
- Default provisioning mode that issues `CREATE DATABASE` and applies platform, identity, and plugin schemas (`TenantSqlDatabase`, `OnboardingService.PrepareDatabase`).
- SQL identity with `PasswordHasher<IdentityUser>`, the approved password rule, `ChangePasswordAtFirstLogin`, opaque access and refresh secrets, and separate `identity` versus `smp_identity` schemas.
- Commerce product catalogue and inventory persistence in plugin schemas, with HTTP routes.
- Runtime menu, list, and form projection from plugin metadata JSON, including list cards at `max-width: 800px`.
- Plan levels, included plugins, ala-carte quote lines, payment verification state, and feature-level checks in `AuthorizationEvaluator`.
- Shared frontend packages `@eaos/ui`, `@eaos/design-tokens`, `@eaos/identity-ui-kit`, and `@eaos/entity-workspace`, consumed by the application and Studio apps.
- SaaS app-configuration and theme catalogue in `EAOS.SaaSManagement` with EF migrations for schema `saas`.

### 3. Implemented but pending review

- Custom identity tables named `AspNet*` without `AddIdentity`, `UseAuthentication`, or `UseAuthorization`.
- Two membership models: SQL identity sessions, and `access-control.json` used by runtime and commerce authorization.
- Module lifecycle recorded in memory on `OnboardingService`, while durable plugin membership is `InstancePlugin` / `PluginIds`.
- Metadata contract defaults (decimal precision 38, scale 6) versus runtime money fields stored as precision 18, scale 2.
- Connection profiles stored as secret references and not used when opening a tenant connection.

Confidence: **MEDIUM**.

### 4. Partially implemented capabilities

- Purchase and sales documents stored as generic plugin `Record` rows. Goods receipt, purchase return, sales invoice, and sales return can post stock when product, location, and quantity are present.
- Academy application shell and one class entity. Admission, attendance, examination, fees, and timetable are record-kind checks. Only the class entity has a runtime menu contribution.
- Accounts as foundation screens. A fee demand can append a ledger-entry record. Balances are not posted.
- Offline entitlement as a signed snapshot and a client guard. Module manifests declare `operatesOffline: false`. The browser instance store is an in-memory `Map`.
- Metadata relationships, lookups, validation, workflow, reports, permissions, and layer overrides exist mainly as contracts or references. The runtime catalogue is a separate model.

### 5. Missing capabilities

- POS, GST settings workflow, promotions engine, loyalty, route sales, notification engine, localization, attachment engine, workflow engine, report designer, background jobs.
- Plugin assemblies under `src/plugins` (the folder contains only `.gitkeep`).
- Tauri desktop application and Capacitor mobile application (README shells only).
- Tailwind `tw-` class prefix.
- ASP.NET Core authorization middleware and policies.
- Email confirmation, delivered OTP, delivered password recovery, and two-factor login.
- Calendar expiry of a subscription plan. Membership expiry exists. Plan `BillingPeriod` is stored and not enforced by date.
- `EAOS.Host` app-configuration routes, which return HTTP 501.

### 6. Critical open issues

1. Payment verification authorizes the caller from `X-EAOS-Platform-Permission` and `X-EAOS-Platform-Actor` (`PaymentEndpoints.Actor`, lines 40–46). A client that can reach the API can present the permission header.
2. Tenant registration, quote, pay, and provision routes do not require a bearer token.
3. Platform authoring routes do not require an actor.
4. Runtime and commerce authorization consult `access-control.json` and an optional OIDC bearer. SQL identity tokens are opaque secrets and are not accepted by that validator.
5. Committed host settings omit `IdentityTokens:AccessMinutes` and `IdentityTokens:RefreshMinutes`. Sign-in throws `token-configuration-required` until those values are supplied. Production startup refuses to run without them.

Confidence: **HIGH** for the payment header and the missing authentication middleware (source read). **MEDIUM** for the exact failure of sign-in until configuration is supplied.

### 7. Architectural violations

| Violation | Evidence |
|---|---|
| Approved styling prefix `tw-` is absent. Shared controls use unprefixed Tailwind utilities. | `src/shared/frontend/ui/src/button.tsx`; no `prefix: "tw-"` in the workspace. |
| Plugins do not own services, APIs, or migrations as deployable units. The host owns all of them. | `src/plugins/first-party/.gitkeep`; `TenantMigrationScripts.cs`; `CommerceEndpoints.cs`. |
| Inventory reaches catalogue storage directly. | `InventoryStore` depends on `CatalogueStore`. |
| Approved boundary projects `EAOS.Core`, `EAOS.Metadata`, and `EAOS.Runtime` contain no implementation. Behavior lives in `EAOS.Host`. | Project READMEs; projects absent from `EAOS.sln`. |
| Desktop and mobile are not Tauri or Capacitor applications. | `src/clients/desktop/tauri-shell/README.md`; `src/clients/mobile/tauri-capacitor-shell/README.md`. |

### 8. Metadata Engine maturity

**Partial.** Contract validation in `EAOS.Contracts.Metadata` is real and tested in source. The project named `EAOS.Metadata` does not participate. Runtime menus, lists, and forms are a second model (`RuntimeEntity`, `RuntimeMenu`, `RuntimeList`) stored as JSON in `control.PluginMetadata` and served by `/api/v1/platform/runtime`. Formula, workflow, localization, attachments, and metadata-driven migrations are not executed.

Confidence: **HIGH** that `EAOS.Metadata` has no C# sources. **MEDIUM** for runtime behavior.

### 9. Shared Engine maturity

**Partial and uneven.** Menu, list, form, entitlement checks, and entity-workspace chrome execute. Dashboard is one commerce counter endpoint. Search is list substring matching. Validation is three separate checkers. Workflow, notification, import/export of entities, attachment, POS, and localization engines are absent. List filtering and paging run in memory after the row set is loaded.

### 10. Security and tenant isolation risks

SQL identity is isolated by database and schema: tenant rows carry `TenantId` and `InstanceId`; SMP identity uses `smp_identity` with no tenant columns. That isolation does not protect runtime APIs, because those APIs use a different membership file. Payment verification and unauthenticated onboarding are the highest-severity gaps. Discovery OTP is stored and not delivered. See [07-identity-security-assessment.md](07-identity-security-assessment.md).

### 11. Recommended development priorities

1. GAP-001. Replace header-based payment authorization with the SMP identity session.
2. GAP-002. Require an authenticated actor on onboarding mutations and platform authoring.
3. GAP-003. Make runtime and commerce authorization use the same identity boundary as login.
4. GAP-004. Put token lifetimes, lockout, and recovery delivery in an explicit configuration contract before any production claim.
5. GAP-005. Decide whether plugins remain host-owned modules or become assemblies that own schema and APIs.

Temporary ids only. They are not assigned EAOS task numbers.

### 12. Features requiring owner decisions

- Whether custom SQL identity plus `PasswordHasher` satisfies “ASP.NET Core Identity,” or the host must adopt `AddIdentity`.
- Whether decimal scale 6 is mandatory for commerce money fields that are currently `decimal(18, 2)`.
- Whether the Tailwind `tw-` prefix is still mandatory for Tailwind v4 in this workspace.
- Whether Purchase, Sales, and Academy remain foundation documents or become owned schemas.
- Whether plan level 4 (Platinum / Premium, price null) is sellable.
- Whether one host process should keep serving tenant applications and SMP management.

## Files created by this assessment

Only the Markdown files in `docs/architecture/assessment/`. No application source was changed.

## Later implementation

EAOS-IMPLEMENTATION-022, 11 December 2026, added the Universal Admin Shell after this assessment was written. This assessment was not rewritten. The implementation record is `docs/governance/reports/EAOS-IMPLEMENTATION-022-RESULT.md`.
