# EAOS Complete Specification Master Plan

**Document ID:** EAOS-MP-001  
**Version:** 1.5  
**Status:** Owner-approved plan structure; master document prepared  
**Prepared:** 22 November 2026  
**Architecture baseline:** EAOS v1.2 (v1.2 addendum to v1.1)  
**Scope:** Preparation, organization, review, approval and baseline
control of DTS-110 through DTS-239  
**Implementation authorization:** Not granted

------------------------------------------------------------------------

## 1. Purpose

This document establishes the controlled plan for preparing the complete
EAOS detailed specification set. It defines the specification inventory,
document organization, preparation sequence, dependencies, traceability,
review and approval workflow, change control, and
implementation-readiness criteria.

The Master Plan is a governance and planning artifact. It does not
replace the EAOS architecture baseline, does not itself define every
technical design, and does not authorize repository initialization,
source-code creation, scaffolding, package installation, database
creation, CI/CD configuration, or implementation.

## 2. Authority and source hierarchy

The following hierarchy governs specification preparation:

1. **EAOS architecture v1.2** --- v1.2 is an addendum to v1.1. Explicit

   v1.2 clarifications or corrections take precedence; unaffected v1.1
     decisions remain normative.
2. **Approved architecture decisions DEC-001--DEC-018.**
3. **Approved repository decisions REPO-001--REPO-024.**
4. **Approved technology and engineering directions TECH-001 onward**,

   subject to the exact status recorded in the decision register. Exact
     toolchain patch versions must not be invented.
5. **Approved detailed-specification batch scope DTS-110--DTS-236**,

   covering 15 batches A--O.
6. **Approved additional decisions ADD-001 and ADD-002.**
7. **Detailed specifications**, once individually reviewed and

   owner-approved, elaborate the above without silently contradicting
     them.
8. **Implementation task specifications** are created only after

   relevant detailed specifications are approved and implementation is
     separately authorized.

If a conflict is found, the author must record it as an open issue or
proposed change. The author must not silently resolve it by inventing a
new architecture decision.

## 3. Current authorization boundary

### Authorized

- Prepare this Master Plan.
- Prepare the 130 detailed specification documents in the approved
  scope, in the agreed sequence.
- Conduct consistency, dependency, security, completeness and contract
  reviews.
- Present unresolved choices and proposed decisions to the owner.
- Maintain specification and decision registers.

### Not authorized

- Initialize or modify the EAOS source repository.
- Create source-code projects, application shells or scaffolding.
- Install dependencies or pin unapproved exact versions.
- Create databases or run migrations.
- Configure CI/CD, deployment infrastructure or cloud resources.
- Begin Cursor implementation tasks or make implementation changes.
- Treat a proposed technical detail as approved without explicit owner
  approval.

A separate explicit owner authorization is required before repository
initialization and again as appropriate before implementation.

## 4. Approved baseline decisions relevant to this plan

### 4.1 Architecture and repository baseline

- EAOS is a plugin-first, metadata-driven enterprise application
  platform.
- Initial backend deployment is a modular monolith; logical modules do
  not imply microservices.
- Backend direction: ASP.NET Core / .NET 10.
- Frontend direction: React + TypeScript, with shadcn/ui and Tailwind.
- Desktop shell: Tauri 2.
- Mobile direction: Tauri 2 with Capacitor, subject to technical
  feasibility validation.
- Initial server database provider/edition: SQL Server Express (owner-approved
  on 22 November 2026); exact supported release and edition-specific
  certification remain implementation-planning gates.
- No additional server database engine is in the initial Supported tier.
  Future providers/editions require explicit support-matrix approval and tests.
- SQLite is used for eligible local-first desktop/mobile clients.
- Tenant/product transactional data boundaries remain isolated.
  Commerce and Academy do not share a transactional database.
- Web and SMP clients use server-backed data; they do not use SQLite
  as an operational business database.
- Desktop/mobile local-first storage is isolated per
  tenant/product/device.
- SMP identity and data are isolated from tenant identity and data.

The approved repository direction is one monorepo with canonical
documentation under `docs/`, one root .NET solution, a pnpm frontend
workspace, separate web applications for SMP, DruChi Studio and tenant
application, shared frontend packages, separate Tauri desktop/mobile
shells, tests, deployment assets and tools. The detailed specifications
must use the approved repository proposal as their source and must not
introduce competing directory structures.

### 4.2 Approved identity boundary

SMP and tenant authentication are separate security domains:

| Concern                 | SaaS Management Platform               | Tenant application                     |
| :---------------------- | :------------------------------------- | :------------------------------------- |
| **Users**               | DruChi Technology employees            | Tenant users                           |
| **Identity store**      | `SaaSManagementDB`                     | Relevant tenant/product identity store |
| **Authentication API**  | SMP-specific                           | Tenant-specific                        |
| **Sessions and tokens** | SMP security domain                    | Tenant security domain                 |
| **Authorization**       | Employee permissions and Employee RBAC | Tenant RBAC and entity permissions     |
| **Authentication UI**   | Shared `identity-ui-kit`               | Shared `identity-ui-kit`               |

A shared UI package does not merge identity providers, authentication
services, sessions, tokens, user records or authorization policies. SMP
employees do not thereby become tenant users, and tenant users do not
thereby gain SMP access.

### 4.3 Approved additional decisions

**ADD-001 --- Offline credential rotation**

- Default: offline credential rotation is disabled.
- A tenant may explicitly enable credential rotation.
- When enabled, the approved credential-rotation policy applies.
- Detailed behavior remains to be specified, including triggers,
  frequency, credential versioning, offline behavior, recovery and
  audit. These details are not pre-approved by ADD-001.

**ADD-002 --- Shared identity UI kit**

- Use one shared frontend package named `identity-ui-kit` for SMP and
  tenant authentication UI.
- Share visual components, layouts, form controls and interaction
  patterns where appropriate.
- Keep identity stores, authentication APIs, identity domains,
  sessions, tokens and authorization isolated.
- Record the package's exact path, exports and dependency constraints
  in the relevant detailed specifications before implementation.

## 5. Scope and document inventory

The approved detailed specification scope contains the original 127 documents (DTS-110 through DTS-236) plus three Projections specifications (DTS-237 through DTS-239), for **130 documents across 16 batches**, A through P. Batch P is the dedicated specification group for the new Entity Projections capability.

Each DTS document is an individually traceable specification with its
own status, review history, dependencies, open issues and owner
approval. A batch overview coordinates the related specifications; it
does not replace them.

### 5.1 Batch register

  | Batch | DTS range | Subject | Count | Status |
| :--- | :--- | :--- | :--- | :--- |
| **A** | DTS-110–115 | Backend, API and module contracts | 6 | Owner-approved; open decisions tracked |
| **B** | DTS-116–123 | Identity, authentication and authorization | 8 | Owner-approved; open decisions tracked |
| **C** | DTS-124–133 | Database, ORM and migration architecture | 10 | Draft v0.1 prepared; review pending |
| **D** | DTS-134–140 | Local-first database, credentials and recovery | 7 | Owner-approved; all 39 recommended decisions approved; security/platform validation pending |
| **E** | DTS-141–152 | Synchronization and offline authorization | 12 | Approved for drafting |
| **F** | DTS-153–160 | SMP, subscriptions, provisioning and partners | 8 | Approved for drafting |
| **G** | DTS-161–169 | Plugin platform, trust and lifecycle | 9 | Approved for drafting |
| **H** | DTS-170–176 | Product composition, metadata and runtime | 7 | Approved for drafting |
| **I** | DTS-177–186 | DruChi Elements and design system | 10 | Approved for drafting |
| **J** | DTS-187–195 | DruChi Studio, Web Studio and CMS | 9 | Approved for drafting |
| **K** | DTS-196–202 | Desktop, mobile and native capabilities | 7 | Approved for drafting |
| **L** | DTS-203–211 | Reporting and semantic models | 9 | Approved for drafting |
| **M** | DTS-212–218 | AI platform and governance | 7 | Approved for drafting |
| **N** | DTS-219–226 | Media, integrations and marketplace | 8 | Approved for drafting |
| **O** | DTS-227–236 | Security, operations, testing and deployment | 10 | Approved for drafting |
| **P** | DTS-237–239 | Entity Projections and metadata-driven UI views | 3 | Added to specification scope; detailed design pending |
| **Total** | **DTS-110--239** |  | **130** |  |


### 5.2 Complete specification manifest

Filenames below are canonical proposed filenames for the documentation
plan. They should remain stable unless a controlled change is approved.

#### Batch A --- Backend, API and module contracts


| ID | Specification | Proposed filename |
| :--- | :--- | :--- |
| **DTS-110** | Backend composition and module registration | `DTS-110-backend-composition-and-module-registration.md` |
| **DTS-111** | API contract and versioning | `DTS-111-api-contract-and-versioning.md` |
| **DTS-112** | API response and error model | `DTS-112-api-response-and-error-model.md` |
| **DTS-113** | Request pipeline and validation | `DTS-113-request-pipeline-and-validation.md` |
| **DTS-114** | Integration and webhook contracts | `DTS-114-integration-and-webhook-contracts.md` |
| **DTS-115** | Background jobs and scheduling | `DTS-115-background-jobs-and-scheduling.md` |



#### Batch B --- Identity, authentication and authorization

  -------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- -------------------------------------------------------

  DTS-116                 Identity and            `DTS-116-identity-and-authentication-architecture.md`
                          authentication
                          architecture

  DTS-117                 Tenant and product      `DTS-117-tenant-and-product-context-resolution.md`
                          context resolution

  DTS-118                 RBAC and permission     `DTS-118-rbac-and-permission-evaluation.md`
                          evaluation

  DTS-119                 Entity and record-level `DTS-119-entity-and-record-level-authorization.md`
                          authorization

  DTS-120                 Global Access and menu  `DTS-120-global-access-and-menu-visibility.md`
                          visibility

  DTS-121                 Employee support-access `DTS-121-employee-support-access-security.md`
                          security

  DTS-122                 Identity sessions,      `DTS-122-identity-sessions-tokens-and-revocation.md`
                          tokens and revocation

## DTS-123                 Authorization audit     `DTS-123-authorization-audit.md`

#### Batch C --- Database, ORM and migration architecture

  -------------------------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- -------------------------------------------------------------------------

  DTS-124                 ORM and data access     `DTS-124-orm-and-data-access-strategy.md`
                          strategy

  DTS-125                 Database provider       `DTS-125-database-provider-support-matrix.md`
                          support matrix

  DTS-126                 Tenant database routing `DTS-126-tenant-database-routing.md`

  DTS-127                 Shared database tenant  `DTS-127-shared-database-tenant-isolation.md`
                          isolation

  DTS-128                 Custom server           `DTS-128-custom-server-connection-validation.md`
                          connection validation

  DTS-129                 Schema migration        `DTS-129-schema-migration-framework.md`
                          framework

  DTS-130                 Provisioning and        `DTS-130-provisioning-and-seed-data-lifecycle.md`
                          seed-data lifecycle

  DTS-131                 `AppConfiguration`      `DTS-131-appconfiguration-physical-schema.md`
                          physical schema

  DTS-132                 Configuration           `DTS-132-configuration-serialization-and-effective-value-resolution.md`
                          serialization and
                          effective-value
                          resolution

DTS-133                 Database backup and     `DTS-133-database-backup-and-restore.md`
                      restore

  -------------------------------------------------------------------------------------------------------------------------

#### Batch D --- Local-first database, credentials and recovery

  ------------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- ------------------------------------------------------------

  DTS-134                 Local database identity `DTS-134-local-database-identity-and-file-layout.md`
                          and file layout

  DTS-135                 SQLite encryption and   `DTS-135-sqlite-encryption-and-key-management.md`
                          key management

  DTS-136                 Offline password        `DTS-136-offline-password-verification.md`
                          verification

  DTS-137                 Local user profile and  `DTS-137-local-user-profile-and-logout-lifecycle.md`
                          logout lifecycle

  DTS-138                 SQLite migrations and   `DTS-138-sqlite-migrations-and-integrity.md`
                          integrity

  DTS-139                 Local backup and        `DTS-139-local-backup-and-recovery.md`
                          recovery

DTS-140                 Multi-tenant/product    `DTS-140-multi-tenant-product-device-storage-isolation.md`
                          device storage
                      isolation

  ------------------------------------------------------------------------------------------------------------

#### Batch E --- Synchronization protocol and offline authorization

  -------------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- -------------------------------------------------------------

  DTS-141                 Device/tenant           `DTS-141-device-tenant-synchronization-identity.md`
                          synchronization
                          identity

  DTS-142                 Sync credential         `DTS-142-sync-credential-issuance-and-revocation.md`
                          issuance and revocation

  DTS-143                 Sync API contracts      `DTS-143-sync-api-contracts.md`

  DTS-144                 Sync cursor and         `DTS-144-sync-cursor-and-incremental-pull.md`
                          incremental pull

  DTS-145                 Transactional outbox    `DTS-145-transactional-outbox-and-idempotency.md`
                          and idempotency

  DTS-146                 Dead-letter and retry   `DTS-146-dead-letter-and-retry-handling.md`
                          handling

  DTS-147                 All-tenant sync dataset `DTS-147-all-tenant-sync-dataset-policy.md`
                          policy

  DTS-148                 Optimistic concurrency  `DTS-148-optimistic-concurrency-and-conflict-workflow.md`
                          and conflict workflow

  DTS-149                 Offline authorization   `DTS-149-offline-authorization-freshness-and-revocation.md`
                          freshness and
                          revocation

  DTS-150                 Subscription expiry and `DTS-150-subscription-expiry-and-clock-tampering.md`
                          clock-tampering

  DTS-151                 Plugin/metadata         `DTS-151-plugin-metadata-compatibility-during-sync.md`
                          compatibility during
                          sync

DTS-152                 Sync triggers and       `DTS-152-sync-triggers-and-scheduling.md`
                      scheduling

  -------------------------------------------------------------------------------------------------------------

#### Batch F --- SMP, subscriptions, provisioning and channel partners

  ---------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- ---------------------------------------------------------

  DTS-153                 Tenant registration and `DTS-153-tenant-registration-and-onboarding.md`
                          onboarding

  DTS-154                 Provisioning state      `DTS-154-provisioning-state-machine.md`
                          machine

  DTS-155                 Subscription plans and  `DTS-155-subscription-plans-and-entitlements.md`
                          entitlements

  DTS-156                 Payment, renewal and    `DTS-156-payment-renewal-and-cancellation.md`
                          cancellation

  DTS-157                 Trial, free and         `DTS-157-trial-free-and-complimentary-subscriptions.md`
                          complimentary
                          subscriptions

  DTS-158                 Channel partner         `DTS-158-channel-partner-hierarchy.md`
                          hierarchy

  DTS-159                 Commission and referral `DTS-159-commission-and-referral-settlement.md`
                          settlement

## DTS-160                 Subscription quotas     `DTS-160-subscription-quotas.md`

#### Batch G --- Plugin platform, trust and lifecycle

  -------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- -------------------------------------------------------

  DTS-161                 Plugin manifest and     `DTS-161-plugin-manifest-and-package-format.md`
                          package format

  DTS-162                 Plugin version and      `DTS-162-plugin-version-and-dependency-resolution.md`
                          dependency resolution

  DTS-163                 Plugin execution        `DTS-163-plugin-execution-isolation.md`
                          isolation

  DTS-164                 Third-party plugin      `DTS-164-third-party-plugin-sandbox.md`
                          sandbox

  DTS-165                 Plugin signing and      `DTS-165-plugin-signing-and-trust-policy.md`
                          trust policy

  DTS-166                 Plugin lifecycle        `DTS-166-plugin-lifecycle.md`

  DTS-167                 Plugin migrations and   `DTS-167-plugin-migrations-and-rollback.md`
                          rollback

  DTS-168                 Plugin permission and   `DTS-168-plugin-permission-and-capability-model.md`
                          capability model

DTS-169                 Plugin compatibility    `DTS-169-plugin-compatibility-and-security-review.md`
                      and security review

  -------------------------------------------------------------------------------------------------------

#### Batch H --- Product composition, metadata and runtime

  ------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- ------------------------------------------------------

  DTS-170                 Product composition     `DTS-170-product-composition-schema.md`
                          schema

  DTS-171                 Product publishing and  `DTS-171-product-publishing-and-versioning.md`
                          versioning

  DTS-172                 Runtime composition and `DTS-172-runtime-composition-and-activation.md`
                          activation

  DTS-173                 Metadata storage and    `DTS-173-metadata-storage-and-caching.md`
                          caching

  DTS-174                 Metadata lifecycle and  `DTS-174-metadata-lifecycle-and-schema-migration.md`
                          schema migration

  DTS-175                 Cross-plugin entity     `DTS-175-cross-plugin-entity-relationships.md`
                          relationships

DTS-176                 Product/plugin          `DTS-176-product-plugin-compatibility.md`
                      compatibility

  ------------------------------------------------------------------------------------------------------

#### Batch I --- DruChi Elements and design system

  --------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- --------------------------------------------------------

  DTS-177                 DruChi Elements public  `DTS-177-druchi-elements-public-component-api.md`
                          component API

  DTS-178                 shadcn/ui and Radix     `DTS-178-shadcn-radix-adapter-strategy.md`
                          adapter strategy

  DTS-179                 Design tokens and theme `DTS-179-design-tokens-and-theme-engine.md`
                          engine

  DTS-180                 Admin and CMS theme     `DTS-180-admin-and-cms-theme-isolation.md`
                          isolation

  DTS-181                 Typography and          `DTS-181-typography-and-accessibility-scale.md`
                          accessibility scale

  DTS-182                 DruChi Elements         `DTS-182-druchi-elements-datatable-api.md`
                          `DataTable` API

  DTS-183                 Advanced DataTable      `DTS-183-advanced-datatable-behavior.md`
                          behavior

  DTS-184                 DataTable               `DTS-184-datatable-virtualization.md`
                          virtualization

  DTS-185                 Forms and validation    `DTS-185-forms-and-validation-components.md`
                          components

DTS-186                 Component accessibility `DTS-186-component-accessibility-and-compatibility.md`
                      and compatibility

  --------------------------------------------------------------------------------------------------------

#### Batch J --- DruChi Studio, Web Studio and CMS

  ------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- ------------------------------------------------------

  DTS-187                 Studio application      `DTS-187-studio-application-architecture.md`
                          architecture

  DTS-188                 Visual layout builder   `DTS-188-visual-layout-builder.md`

  DTS-189                 Component catalog and   `DTS-189-component-catalog-and-industry-variants.md`
                          industry variants

  DTS-190                 Theme designer workflow `DTS-190-theme-designer-workflow.md`

  DTS-191                 Form and data designers `DTS-191-form-and-data-designers.md`

  DTS-192                 Workflow and business   `DTS-192-workflow-and-business-rules-designers.md`
                          rules designers

  DTS-193                 CMS content and page    `DTS-193-cms-content-and-page-composition.md`
                          composition

  DTS-194                 SEO and structured      `DTS-194-seo-and-structured-metadata.md`
                          metadata

DTS-195                 CMS rendering and       `DTS-195-cms-rendering-and-delivery.md`
                      delivery

  ------------------------------------------------------------------------------------------------------

#### Batch K --- Desktop, mobile and native capabilities

  ---------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- ---------------------------------------------------------

  DTS-196                 Tauri 2 desktop         `DTS-196-tauri-2-desktop-architecture.md`
                          architecture

  DTS-197                 SDI window lifecycle    `DTS-197-sdi-window-lifecycle.md`

  DTS-198                 Secure inter-window     `DTS-198-secure-inter-window-communication.md`
                          communication

  DTS-199                 Tauri 2 + Capacitor     `DTS-199-tauri-2-capacitor-feasibility.md`
                          feasibility

  DTS-200                 Native capability and   `DTS-200-native-capability-and-permission-model.md`
                          permission model

  DTS-201                 Desktop/mobile          `DTS-201-desktop-mobile-application-updates.md`
                          application updates

DTS-202                 Native printing and     `DTS-202-native-printing-and-peripheral-integration.md`
                      peripheral integration  

  ---------------------------------------------------------------------------------------------------------

#### Batch L --- Reporting, semantic models and report execution

  ---------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- ---------------------------------------------------

  DTS-203                 Semantic model registry `DTS-203-semantic-model-registry.md`

  DTS-204                 Cross-plugin reporting  `DTS-204-cross-plugin-reporting-relationships.md`
                          relationships

  DTS-205                 Structured report       `DTS-205-structured-report-specification.md`
                          specification

  DTS-206                 Safe query compiler     `DTS-206-safe-query-compiler.md`

  DTS-207                 Report execution and    `DTS-207-report-execution-and-authorization.md`
                          authorization

  DTS-208                 Report rendering engine `DTS-208-report-rendering-engine.md`

  DTS-209                 Reporting history and   `DTS-209-reporting-history-and-caching.md`
                          caching

  DTS-210                 Analytical storage      `DTS-210-analytical-storage-strategy.md`
                          strategy

## DTS-211                 Offline reporting       `DTS-211-offline-reporting.md`

#### Batch M --- AI platform and governance

  --------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- --------------------------------------------------

  DTS-212                 AI provider and model   `DTS-212-ai-provider-and-model-registry.md`
                          registry

  DTS-213                 AI gateway and usage    `DTS-213-ai-gateway-and-usage-metering.md`
                          metering

  DTS-214                 AI context and tenant   `DTS-214-ai-context-and-tenant-data-privacy.md`
                          data privacy

  DTS-215                 Prompt and agent        `DTS-215-prompt-and-agent-orchestration.md`
                          orchestration

  DTS-216                 AI tool authorization   `DTS-216-ai-tool-authorization-and-approvals.md`
                          and approvals

  DTS-217                 AI audit, evaluation    `DTS-217-ai-audit-evaluation-and-safety.md`
                          and safety

DTS-218                 AI-assisted development `DTS-218-ai-assisted-development-workflow.md`
                      workflow

  --------------------------------------------------------------------------------------------------

#### Batch N --- Media, integrations and marketplace

  -----------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- -----------------------------------------------------------

  DTS-219                 Media service           `DTS-219-media-service-architecture.md`
                          architecture

  DTS-220                 Media tenant/plugin     `DTS-220-media-tenant-plugin-organization.md`
                          organization

  DTS-221                 Media quotas and usage  `DTS-221-media-quotas-and-usage-accounting.md`
                          accounting

  DTS-222                 Multipart upload and    `DTS-222-multipart-upload-and-deletion-reconciliation.md`
                          deletion reconciliation

  DTS-223                 Marketplace publishing  `DTS-223-marketplace-publishing-and-approval.md`
                          and approval

  DTS-224                 Marketplace licensing   `DTS-224-marketplace-licensing-and-distribution.md`
                          and distribution

  DTS-225                 Marketplace revenue     `DTS-225-marketplace-revenue-settlement.md`
                          settlement

DTS-226                 External integration    `DTS-226-external-integration-framework.md`
                      framework

  -----------------------------------------------------------------------------------------------------------

#### Batch O --- Security, operations, testing and deployment

  -------------------------------------------------------------------------------------------------------

  ID                      Specification           Proposed filename

  ----------------------- ----------------------- -------------------------------------------------------

  DTS-227                 Security threat model   `DTS-227-security-threat-model.md`

  DTS-228                 Secrets and key         `DTS-228-secrets-and-key-management.md`
                          management

  DTS-229                 Observability           `DTS-229-observability-architecture.md`
                          architecture

  DTS-230                 Testing architecture    `DTS-230-testing-architecture.md`

  DTS-231                 Performance and         `DTS-231-performance-and-scalability-targets.md`
                          scalability targets

  DTS-232                 Deployment topology     `DTS-232-deployment-topology.md`

  DTS-233                 Local development       `DTS-233-local-development-environment.md`
                          environment

  DTS-234                 CI/CD and release       `DTS-234-ci-cd-and-release-governance.md`
                          governance

  DTS-235                 Backup, disaster        `DTS-235-backup-disaster-recovery-and-continuity.md`
                          recovery and continuity

DTS-236                 Version compatibility   `DTS-236-version-compatibility-and-release-policy.md`
                      and release policy

  -------------------------------------------------------------------------------------------------------


#### Batch P — Entity Projections and metadata-driven UI views

This batch specifies a core EAOS capability: create alternative, metadata-driven user-interface views over an existing parent entity without creating a new business entity, database table, or independent persistent data store.

| ID | Specification | Proposed filename |
|---|---|---|
| **DTS-237** | Entity Projection model and metadata contract | `DTS-237-entity-projection-model-and-metadata-contract.md` |
| **DTS-238** | Projection runtime, data binding and authorization | `DTS-238-projection-runtime-data-binding-and-authorization.md` |
| **DTS-239** | Projection designer and AI-assisted creation | `DTS-239-projection-designer-and-ai-assisted-creation.md` |

**Core behavior established by the owner requirement:**

- A projection is a named UI view over an existing parent entity, not a new entity or data model.
- The parent entity's metadata remains the source of truth for fields, data types, validations, calculations, lookup sources, relationships and master-detail definitions.
- Every mandatory parent-entity field must be included in the projection, or, when the field is intentionally not exposed in that projection, it must have an applicable default value that satisfies the parent entity's validation and business rules. A projection must not make a mandatory field effectively optional or bypass parent-entity validation.
- A tenant or authorized developer can select a subset of parent fields and configure a separate List/Table and Form presentation, including a distinct projection/view name.
- A projection may select eligible fields from related child tables for master-detail presentation.
- The projection may customize UI presentation through metadata only. It must not redefine or fork the parent entity's business rules or data semantics.
- Reads and writes resolve to the existing parent entity and its existing child relationships. Saves update the parent entity's records through the normal parent data path; no projection-specific table or persistent business store is created.
- Entity-level access inherits from the parent entity. Projection configuration must not grant permissions beyond the parent entity's authorization. Related child data must also respect its applicable relationship and access rules.
- An AI-assisted workflow can create a proposed projection from an existing parent entity, including eligible child-table fields. The generated definition must be validated against the authoritative metadata and authorization rules before it can be saved or published.

The detailed specifications must define the precise projection metadata schema, supported UI-only overrides, field and relationship selection rules, mandatory-field coverage and default-value resolution, validation/calculation execution, save semantics, concurrency, lifecycle, versioning, compatibility, auditing and AI approval workflow. Those implementation details are not silently pre-approved by this Master Plan.


## 6. Documentation organization

The following is the documentation organization plan. It is not
authorization to create repository directories now. The canonical
repository location remains `docs/` as approved by REPO-002 and
REPO-003.

```text
docs/
├── architecture/
│   ├── EAOS-ARCHITECTURE-BASELINE.md
│   ├── EAOS-ARCHITECTURE-DECISION-REGISTER.md
│   ├── EAOS-ARCHITECTURE-INVARIANTS.md
│   └── diagrams/
│
├── specifications/
│   ├── 00-specification-index.md
│   ├── 01-cross-cutting-standards/
│   ├── 02-backend-api/
│   ├── 03-identity-security/
│   ├── 04-database-migrations/
│   ├── 05-local-first/
│   ├── 06-synchronization/
│   ├── 07-smp-subscriptions/
│   ├── 08-plugin-platform/
│   ├── 09-product-runtime-metadata/
│   ├── 10-druchi-elements/
│   ├── 11-druchi-studio-cms/
│   ├── 12-desktop-mobile/
│   ├── 13-reporting/
│   ├── 14-ai-platform/
│   ├── 15-media-marketplace/
│   └── 16-security-operations/
│
└── governance/
    ├── EAOS-SPECIFICATION-REGISTER.md
    ├── EAOS-SPECIFICATION-DEPENDENCY-MAP.md
    ├── EAOS-SPECIFICATION-REVIEW-REGISTER.md
    ├── EAOS-CHANGELOG.md
    └── EAOS-CURRENT-STATE.md
```

### 6.1 Supporting governance artifacts

  -----------------------------------------------------------------------------

  Artifact                                  Responsibility

  ----------------------------------------- -----------------------------------

  `00-specification-index.md`               Human-readable entry point to the
                                            specification set

  `EAOS-SPECIFICATION-REGISTER.md`          Master list of all DTS IDs,
                                            filenames, owners, statuses and
                                            versions

  `EAOS-SPECIFICATION-DEPENDENCY-MAP.md`    Predecessor/dependent relationships
                                            and sequencing

  `EAOS-SPECIFICATION-REVIEW-REGISTER.md`   Review comments, dispositions,
                                            approvals and dates

  `EAOS-CHANGELOG.md`                       Controlled changes to
                                            specifications and baselines

  `EAOS-CURRENT-STATE.md`                   Current approved baseline, active
                                            batch, open issues and
                                            authorization state

  Batch overview documents                  Explain batch intent, scope, shared
                                            concerns and cross-document
                                            decisions

Cross-cutting standards                   Define common rules reused across
                                        multiple DTS documents

  -----------------------------------------------------------------------------

## 7. Standard detailed-specification template

Each DTS document should use the following structure, adapting sections
where genuinely not applicable. Mark a section "Not applicable" with a
reason rather than inventing content.

1. **Document control** --- ID, title, version, status, author,

   reviewers and approval history.
2. **Purpose** --- The problem and outcome this specification

   addresses.
3. **Scope and exclusions** --- Included capabilities and explicit

   non-goals.
4. **Authority and references** --- Relevant v1.1/v1.2 sections, DEC,

   REPO, TECH, ADD and related DTS documents.
5. **Terminology** --- Domain terms and definitions.
6. **Requirements** --- Functional requirements with stable IDs;

   non-functional requirements where relevant.
7. **Architecture and boundaries** --- Components, responsibilities,

   ownership and prohibited dependencies.
8. **Contracts** --- API, event, data, metadata, plugin, UI or

   integration contracts as applicable.
9. **Data design** --- Logical entities, relationships, constraints,

   lifecycle and migration requirements where applicable.
10. **Workflows** --- Sequence diagrams, state machines, normal paths

    and failure paths.
11. **Security and privacy** --- Authentication, authorization, tenant

    isolation, secrets, data exposure and audit.
12. **Validation and error handling** --- Validation rules, error

    taxonomy, retries, recovery and conflict behavior.
13. **Compatibility and versioning** --- Product, plugin, API, database,

    client and schema compatibility as applicable.
14. **Observability and operations** --- Logs, metrics, traces, alerts

    and operational controls where relevant.
15. **Testing and verification** --- Unit, integration, contract,

    security, performance and acceptance coverage.
16. **Acceptance criteria** --- Verifiable outcomes for specification

    completeness and eventual implementation.
17. **Dependencies** --- Required predecessor documents and external

    decisions.
18. **Open questions and decision requests** --- Unresolved matters,

    options, recommendation and owner decision required.
19. **Implementation boundaries** --- What implementation may do and

    what remains prohibited or deferred.
20. **Owner approval** --- Explicit approval record and approved

    version.

### 7.1 Requirement identifiers

Each specification should assign stable requirement identifiers, for
example `DTS-143-FR-001` and `DTS-143-NFR-001`. IDs must not be reused
after deletion; withdrawn requirements retain a disposition record.
Acceptance criteria should map back to requirement IDs.

### 7.2 Diagrams and examples

Use diagrams where they clarify boundaries or behavior:
context/container diagrams, component diagrams, sequence diagrams, state
machines, ER/logical data models and deployment views. Diagrams must
have a source format suitable for version control where possible.
Examples must be labeled illustrative unless they are normative
contracts.

## 8. Cross-reference and traceability policy

Every DTS document must identify: - Its governing architecture baseline
sections. - Applicable DEC, REPO, TECH and ADD decisions. - Related DTS
documents. - Requirements and acceptance criteria. - Open decisions or
deviations. - Downstream implementation tasks, only when implementation
is authorized.

### 8.1 Mandatory cross-references for additional decisions

  -----------------------------------------------------------------------

  Decision                            Required specification coverage

  ----------------------------------- -----------------------------------

  ADD-001 --- Offline credential      DTS-116, DTS-122, DTS-136, DTS-137,
  rotation default false; tenant may  DTS-142, DTS-149; additionally
  enable                              DTS-228 where key/secret lifecycle
                                      applies

ADD-002 --- Shared                  DTS-116, DTS-177, and relevant
  `identity-ui-kit`                   frontend application/package
                                      contracts; preserve SMP/tenant
                                  identity isolation

  -----------------------------------------------------------------------

The detailed identity and frontend specifications must define the shared
package boundary, component responsibilities, configuration/theming,
accessibility, package dependency rules and test strategy. They must
explicitly state that the shared UI kit is not a shared identity
backend.


### 8.2 Entity Projections traceability

The Projections capability is specified by DTS-237 through DTS-239 and must remain consistent with:

- DTS-116 through DTS-120 for identity, tenant context and authorization.
- DTS-124 through DTS-132 for data access, provider support, metadata and configuration.
- DTS-170 through DTS-176 for product composition, metadata and runtime.
- DTS-177 through DTS-186 for shared UI components, tables and forms.
- DTS-187 through DTS-192 for Studio and data/form designer workflows.
- DTS-203 through DTS-207 for semantic/query safety and authorized data access, where applicable.
- DTS-214 and DTS-216 for AI context privacy, tool authorization and approval controls.

A projection is a UI composition over a parent entity. It is not a new entity, a database view requirement, a new physical table, an independent persistence boundary, or a mechanism for bypassing parent/child authorization.

### 8.3 Decision traceability

A detailed specification may elaborate an approved decision but may not
reverse it. A proposed change must: 1. Identify the affected decision
and DTS documents. 2. Explain the reason and impact. 3. Identify
security, data, compatibility, cost and migration implications. 4.
Present options and a recommendation. 5. Obtain explicit owner approval.
6. Update the decision register, affected specifications and changelog.

## 9. Dependency model and preparation order

Dependencies are classified as:

- **Hard prerequisite:** A downstream specification cannot be
  finalized without the predecessor's relevant contract or decision.
- **Coordination dependency:** Documents can be drafted in parallel,
  but their contracts must be reconciled before approval.
- **Cross-cutting review:** A later or specialist review must validate
  multiple specifications.

The dependency map is a planning model, not a claim that every document
in one batch must be completed before any work in the next batch.
Parallel drafting is permitted when interfaces are clearly marked
provisional and reconciled before approval.

### 9.1 Recommended preparation waves

  ---------------------------------------------------------------------------------

  Wave                    Batches                 Main objective

  ----------------------- ----------------------- ---------------------------------

  1                       A, B, C                 Backend/API foundations,
                                                  identity/security and server
                                                  database architecture

  2                       D, E                    Local-first storage, offline
                                                  credentials, synchronization and
                                                  offline authorization

  3                       F, G, H                 SMP/provisioning, plugin
                                                  trust/lifecycle, product
                                                  composition and runtime

  4                       I, J                    DruChi Elements, DruChi Studio,
                                                  Web Studio and CMS

  5                       K, L                    Desktop/mobile native
                                                  architecture and reporting

6                       M, N, O                 AI governance,
                                                  media/marketplace/integrations,
                                                  security and production
                                              operations

  ---------------------------------------------------------------------------------

### 9.2 Key dependency relationships

  --------------------------------------------------------------------------

  Upstream                Downstream              Dependency rationale
  specification(s)        specification(s)

  ----------------------- ----------------------- --------------------------

  DTS-110--115            API consumers and       Host composition, API
                          integration             conventions, validation
                          specifications          and job contracts
                                                  establish backend
                                                  interfaces

  DTS-116--123            DTS-117--121, DTS-136,  Identity, tenant context
                          DTS-142, DTS-149,       and authorization underpin
                          DTS-207, DTS-216        access decisions

  DTS-124--129            DTS-130--133,           Provider, routing,
                          DTS-134--140,           migration and data-access
                          DTS-143--148            decisions shape
                                                  server/local persistence
                                                  and sync

  DTS-126--128            DTS-153--154            Tenant database modes and
                                                  connection validation
                                                  inform provisioning

  DTS-129--130            DTS-154, DTS-167,       Migration and seed
                          DTS-174                 lifecycle contracts must
                                                  be consistent

  DTS-134--140            DTS-141--152            Local DB identity,
                                                  encryption, authentication
                                                  and recovery precede
                                                  reliable synchronization

  DTS-141--146            DTS-147--152            Device identity,
                                                  credentials, API, cursor
                                                  and outbox form the sync
                                                  protocol foundation

  DTS-155--160            DTS-149--150,           Entitlements,
                          DTS-153--154            payment/trial and quotas
                                                  inform provisioning and
                                                  offline entitlement
                                                  enforcement

  DTS-161--169            DTS-170--176,           Plugin trust, lifecycle
                          DTS-223--224            and permissions precede
                                                  product composition and
                                                  distribution

  DTS-170--176            DTS-172--175,           Product composition and
                          DTS-187--195, DTS-151   metadata contracts inform
                                                  runtime, Studio and sync
                                                  compatibility

  DTS-177--186            DTS-187--195 and        Shared component contracts
                          frontend applications   precede Studio/CMS UI
                                                  composition

  DTS-179--181            DTS-190, DTS-193--195   Tokens, theme isolation
                                                  and accessibility guide
                                                  designers and rendering

  DTS-196--200            DTS-201--202            Shell, windows, native
                                                  capability and permission
                                                  model precede
                                                  update/peripheral
                                                  implementation details

  DTS-199                 Mobile shell            Tauri 2 + Capacitor must
                          implementation          pass feasibility
                          readiness               validation before mobile
                                                  shell scaffolding

  DTS-203--206            DTS-207--211,           Semantic models and safe
                          DTS-214--216            query compilation underpin
                                                  report execution and
                                                  AI-assisted analytics

  DTS-212--217            DTS-218                 Provider, privacy, tools,
                                                  approvals and audit govern
                                                  AI-assisted development
                                                  workflows

  DTS-219--222            DTS-223--226            Media
                                                  storage/quotas/lifecycle
                                                  inform marketplace and
                                                  integration distribution

  DTS-227--228            All security-sensitive  Threat model and key
                          specifications          management provide
                                                  cross-cutting security
                                                  review

DTS-229--236            Production readiness    Operations, tests,
                          and release approval    performance, deployment,
                                                  DR and compatibility
                                              govern release readiness

  --------------------------------------------------------------------------


**Entity Projections dependency relationships**

| Upstream specification(s) | Projection specification(s) | Dependency rationale |
|---|---|---|
| DTS-116–120 | DTS-238, DTS-239 | Projection execution and AI-assisted authoring must use established tenant context and authorization rules |
| DTS-124–132 | DTS-237–239 | Projection definitions consume authoritative entity metadata, data access contracts and configuration rules |
| DTS-170–176 | DTS-237–239 | Product metadata and runtime determine how projection definitions are resolved and activated |
| DTS-177–186 | DTS-238–239 | Existing table, form and component contracts provide the UI building blocks |
| DTS-187–192 | DTS-239 | Studio authoring workflows host the projection designer and AI-assisted creation experience |
| DTS-203–207 | DTS-238 | Any query/read execution used by projections must use safe, authorized data access rather than arbitrary query execution |
| DTS-214, DTS-216 | DTS-239 | AI generation must respect tenant data privacy, tool permissions and approval requirements |

### 9.3 Cross-cutting review gates

The following reviews must be applied across relevant batches:

- Tenant isolation and identity-domain separation.
- Authentication, authorization, support access and audit.
- Secrets, encryption, key custody and credential rotation.
- Data lifecycle, migrations, backup, restore and deletion.
- Plugin trust, permissions, execution isolation and supply-chain
  security.
- Offline access, revocation, synchronization and conflict recovery.
- API, schema, metadata, plugin and client version compatibility.
- Projection definitions remain UI-only and resolve all fields and rules from the parent entity metadata.
- Every mandatory parent field is either included in the projection or supplied by an applicable valid default when intentionally omitted from the UI; parent validation remains authoritative.
- Projection saves use the parent entity's existing persistence path and cannot create a separate business-data store.
- Projection authorization cannot exceed parent entity permissions; related child data remains protected by its applicable access rules.
- AI-generated projections are validated and explicitly approved before activation.
- Accessibility, localization and theme isolation.
- Observability, operational recovery and disaster continuity.
- AI data privacy, tool authorization and human approval.

## 10. Preparation and review workflow

Each specification follows this lifecycle:

1. **Queued** --- In the approved manifest, not yet drafted.
2. **Drafting** --- Author prepares content using the template and

   references.
3. **Internal consistency review** --- Check architecture alignment,

   scope, terminology, contracts, dependencies and traceability.
4. **Technical review** --- Relevant domain/security/platform review;

   identify gaps and conflicting assumptions.
5. **Owner review** --- Present the document and explicit decisions

   required.
6. **Changes requested** --- Record feedback and revise; do not treat

   as approval.
7. **Approved** --- Owner explicitly approves a specific version.
8. **Baselined** --- Approved version is frozen as the current

   normative specification.
9. **Superseded** --- A later approved version replaces it, retaining

   history.

A batch overview can be approved only when its constituent documents and
shared decisions are sufficiently resolved. Individual DTS approval
remains separately recorded.

### 10.1 Approval record

Each approved specification must record:

- Specification ID and title.
- Version approved.
- Owner decision and date/time.
- Review comments and disposition.
- Remaining accepted risks or deferred items.
- Related decision-register updates.
- Whether it is ready to inform implementation task planning.

Silence, document delivery, a discussion, or approval of the Master Plan
is not approval of an individual DTS specification.

## 11. Review checklist

Reviewers should assess the following before recommending owner
approval:

### Architecture alignment

- Consistent with v1.1/v1.2 and approved decisions.
- No unapproved framework, service, library, database, deployment
  topology or directory structure introduced as settled fact.
- Responsibilities and dependency directions are explicit.
- Modular monolith is not accidentally decomposed into microservices.

### Completeness and precision

- Scope and exclusions are explicit.
- Requirements are uniquely identified and testable.
- Contracts include types, constraints, errors, versioning and
  ownership where applicable.
- Normal, failure, retry, recovery and concurrency paths are
  addressed.
- Open questions are visible rather than hidden in assumptions.

### Security and isolation

- SMP and tenant identity domains remain separate.
- Tenant/product/device data isolation is explicit.
- Authentication is not confused with authorization.
- Privileged access is least-privilege, time-bound and audited where
  applicable.
- Offline behavior accounts for revocation, expiry, device compromise
  and recovery.

### Data and compatibility

- Logical schema and lifecycle are described where applicable.
- Migration, rollback/recovery and backup implications are addressed.
- Provider differences are not concealed by a false portability
  assumption.
- Compatibility across clients, APIs, plugins, metadata and databases
  is considered.

### Verification

- Acceptance criteria are measurable.
- Test levels and evidence are specified.
- Security, performance and operational verification are included
  where relevant.
- Implementation boundaries are clear.

## 12. Open decisions and controlled technical discovery

A detailed specification must distinguish: - **Approved fact:**
Explicitly established by the architecture or owner decision. -
**Proposed design:** A recommendation awaiting owner approval. -
**Technical finding:** A result supported by a proof-of-concept,
compatibility test or authoritative technical source. - **Open
question:** A decision that cannot yet be made. - **Deferred scope:**
Intentionally excluded from the current baseline.

Where a decision depends on current vendor/toolchain compatibility, the
specification must record the tested versions, date, environment,
evidence and limitations. Do not invent exact patch versions or claim
compatibility without validation.

In particular, DTS-199 must validate the proposed Tauri 2 + Capacitor
mobile direction before mobile shell implementation. A direction
approved for investigation is not proof that the integration is
technically feasible.

## 13. Change control

Changes to an approved specification require a controlled change record.

Each change record includes: - Change ID and requesting party. -
Affected DTS documents and architecture decisions. - Current approved
behavior. - Proposed behavior and rationale. - Impact assessment:
security, data, API, compatibility, migration, operations, schedule and
cost. - Alternatives considered. - Owner decision. - Updated document
versions and changelog entries. - Required downstream re-review.

No approved document should be silently overwritten. Superseded versions
and their approval history must remain traceable.

## 14. Implementation-readiness gate

Completion of the specification set does not automatically authorize
implementation. Before implementation readiness can be declared:

1. All in-scope DTS documents have an explicit owner-approved version

   or an explicitly accepted deferral.
2. Cross-document contracts and dependencies are reconciled.
3. Architecture and decision registers reflect the approved state.
4. Security and tenant-isolation reviews are complete.
5. Database, API, plugin, metadata, local-first and sync contracts are

   sufficiently precise for implementation planning.
6. Critical technical feasibility questions have evidence-backed

   outcomes or explicit owner-approved deferrals.
7. Open issues are classified by severity and disposition.
8. Test and verification criteria are defined.
9. The initial implementation task register is prepared with bounded

   tasks and exact file manifests.
10. The owner separately authorizes repository initialization and

    implementation.

The first implementation task must follow the approved repository
structure and engineering governance. Cursor work must be bounded, one
approved task at a time, with exact files, contracts, acceptance
criteria, verification commands and evidence.

## 15. Governance artifacts and maintenance responsibilities

  -----------------------------------------------------------------------

  Artifact                            Update trigger

  ----------------------------------- -----------------------------------

  Architecture decision register      New, changed or superseded
                                      architecture decision

  Specification register              Draft starts, status changes,
                                      version changes or approval

  Dependency map                      Dependency discovered, changed or
                                      satisfied

  Review register                     Review begins, feedback received,
                                      disposition or approval

  Changelog                           Any approved baseline/specification
                                      change

  Current-state record                End of each meaningful
                                      planning/review milestone

Batch overview                      Batch scope, shared design or
                                  status changes

  -----------------------------------------------------------------------

The current-state record must always make the authorization boundary
explicit: specification preparation only unless a separate owner
authorization changes it.

## 16. Initial status and approval ledger

  ---------------------------------------------------------------------------

  Item                                    Status

  --------------------------------------- -----------------------------------

  EAOS architecture baseline v1.2         Approved baseline

  DEC-001--DEC-018                        Approved

  REPO-001--REPO-024                      Approved

  Technology/engineering directions       Previously approved as recorded;
                                          exact versions remain subject to
                                          validation

  DTS-110--DTS-239 scope and 16 batches   Approved for specification drafting

  ADD-001 offline credential rotation     Approved; detailed policy
  policy                                  parameters pending specification

  ADD-002 shared `identity-ui-kit`        Approved; package contract pending
                                          specification

  Master Plan structure and process       Owner-approved on 2026-11-21
                                          20:50:29Z

  This Master Plan document               Owner-approved plan; updated to v1.4

  Individual DTS specifications           Not yet drafted/approved by this
                                          document

  Repository initialization               Not authorized

## Implementation/scaffolding/dependency   Not authorized
  installation

## 17. Immediate next steps

1. Publish this Master Plan as the governing planning document.
2. Prepare the supporting specification index, register, dependency map

   and review register.
3. Batches A, B and C (DTS-110–DTS-133) are owner-approved specification
   baselines. The recommended decisions were approved on 2026-11-22 at
   03:42:37 UTC, with SQL Server Express replacing SQL Server as the initial
   supported database edition. Express-specific certification remains required.
4. Prepare Batch P after its metadata, authorization and UI dependencies

   have been sufficiently specified; coordinate its design with Batches H, I and J.
5. Draft each DTS document with traceability to the approved baseline

   and relevant decisions.
6. Present each batch for review and explicit owner approval.
7. Continue through Waves 2--6, updating registers and current state

   after each meaningful milestone.
8. Conduct a final cross-batch consistency and implementation-readiness

   review.
9. Wait for separate owner authorization before repository

   initialization or implementation.

------------------------------------------------------------------------

## Appendix A --- Batch-level completion criteria

A batch is ready for owner approval when:

- Every DTS document in the batch has a complete draft.
- Each document has traceable references and requirement IDs.
- Internal contradictions and unresolved interface questions are
  identified.
- Cross-batch dependencies are listed and reconciled where needed.
- Security, data, failure and compatibility concerns have been
  reviewed.
- All open decisions are clearly presented with options and
  recommendations.
- The batch overview accurately summarizes shared decisions and
  remaining risks.
- Review comments have dispositions.
- The owner can approve, request changes or defer specific documents
  explicitly.

## Appendix B --- Status vocabulary

Use only these controlled statuses in registers:

- `Not Started`
- `Drafting`
- `Internal Review`
- `Technical Review`
- `Owner Review`
- `Changes Requested`
- `Approved`
- `Baselined`
- `Deferred`
- `Superseded`

"Approved for drafting" is a scope authorization, not the status of a
completed technical specification.

## Appendix C --- Non-goals of this Master Plan

This document does not: - Define every API route, database table, ORM
mapping or migration. - Finalize the complete projection metadata schema,
projection lifecycle or AI generation contract; those belong in DTS-237
through DTS-239. - Select exact patch versions for all frameworks
and tools. - Prove Tauri 2 + Capacitor compatibility. - Approve plugin
sandboxing or arbitrary third-party code execution. - Merge SMP and
tenant authentication. - Authorize source-code or infrastructure
creation. - Authorize repository initialization or implementation.

Those matters belong in the relevant detailed specifications and require
evidence and owner approval as appropriate.

------------------------------------------------------------------------

**End of document**

**Owner authorization state:** Master Plan approved; specification
drafting is within scope. Repository initialization and implementation
remain explicitly unauthorized.


## Appendix D — Master Plan change record

| Version | Date | Change |
|---|---|---|
| 1.0 | 22 November 2026 | Initial owner-approved Master Plan structure and 127-specification inventory |
| 1.1 | 22 November 2026 | Adopted the owner's updated source document with corrected Batch A table alignment; added the Entity Projections core capability as Batch P with DTS-237–DTS-239; updated scope, dependencies, review gates and documentation organization |
| 1.2 | 22 November 2026 | Added mandatory-field coverage and valid default-value requirements for projection views; reinforced parent-entity validation as authoritative |
| 1.3 | 22 November 2026 | Recorded owner approval of Batch A and Batch B with unresolved decisions retained; recorded Batch C DTS-124–DTS-133 draft v0.1 as prepared and pending review; clarified current authorization boundary |
| 1.4 | 22 November 2026 | Recorded owner approval of all recommended decisions in Batches A, B and C; changed initial supported database edition to SQL Server Express; documented Express-specific certification and capacity gates; retained repository/implementation authorization boundary |

**Projection feature status:** The capability requirement is owner-requested and included in the specification plan. DTS-237 through DTS-239 still require detailed drafting, technical review and explicit owner approval. This update does not authorize repository initialization or implementation.


## Appendix E — Current execution state (22 November 2026)

| Area | Current state |
|---|---|
| Architecture baseline | EAOS v1.2 — approved |
| Master Plan | v1.5 |
| Batch A (DTS-110–115) | Owner-approved; recommended open decisions approved 2026-11-22 03:42:37 UTC |
| Batch B (DTS-116–123) | Owner-approved; recommended open decisions approved 2026-11-22 03:42:37 UTC |
| Batch C (DTS-124–133) | Owner-approved 2026-11-22 03:42:37 UTC; SQL Server Express selected as initial supported edition; certification pending |
| Batch D (DTS-134–140) | Owner-approved 2026-11-22 03:57:50 UTC; all 39 recommended decisions approved without amendment; security/platform validation pending |
| Repository initialization | Not authorized; not started |
| Implementation | Not authorized; not started |

The owner approved the recommended decisions in Batches A, B and C on 2026-11-22 at 03:42:37 UTC, with one change: SQL Server Express is the initial supported database edition. EF Core is the default ORM. Exact SQL Server Express release selection, edition capacity constraints, topology certification, operational limits and upgrade path remain engineering validation gates. This approval does not authorize repository initialization or implementation.


## Appendix F — Owner approval of Batches A, B and C (22 November 2026)

The owner approved all recommended options in `EAOS-Open-Decisions-Recommended-Options-A-B-C.md` for DTS-110 through DTS-133, with one explicit change: initial supported database edition is SQL Server Express.

SQL Server Express is an edition of Microsoft SQL Server; the provider remains the SQL Server provider. The exact supported release must be chosen against the then-current vendor support lifecycle. Express database-size/resource limits, topology suitability, migrations, concurrency, backup/restore, monitoring and capacity/upgrade policy must be certified on Express itself. EAOS scheduling remains in the application/worker-host layer and must not depend on SQL Server Agent.

No other database engine is added to the initial Supported tier by this approval. Shared, Dedicated and Client Custom Server modes must each pass their own certification before being represented as supported.

**Owner approval closes the specification decisions, not the engineering verification gates. Repository initialization, source implementation, database creation, migration execution, dependency installation and infrastructure provisioning remain unauthorized.**


## Appendix G — Owner approval of Batch D (22 November 2026)

The owner approved all 39 recommended options for Batch D (DTS-134–DTS-140) without amendment on 2026-11-22 at 03:57:50 UTC. The approved scope is recorded in `EAOS-Batch-D-Open-Decisions-Recommended-Options.md` and `EAOS-Batch-D-Owner-Approval-Record.md`.

The approval establishes the Batch D specification and decision baseline. It does not represent completed cryptographic review, encrypted SQLite provider certification, platform secure-storage validation, password-verifier calibration, offline freshness/revocation testing, backup/restore validation or native-shell feasibility certification. These remain mandatory technical/security gates before implementation and must be reconciled with dependent Batches E, K and O.

**Repository initialization and implementation remain unauthorized.**

## Version history

| Version | Date | Change |
|---|---|---|
| 1.5 | 22 November 2026 | Recorded Batch D owner approval of all 39 recommended decisions; updated batch register and execution state; retained security/platform validation and separate implementation authorization gates. |
| 1.4 | 22 November 2026 | Prior owner-approved baseline. |
