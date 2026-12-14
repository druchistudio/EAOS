# EAOS-IMPLEMENTATION-009 --- SQL-Backed Control Plane Persistence

**Priority:** Critical --- prerequisite to further SMP feature
development\
**Status:** Owner-authorized; implementation not yet started\
**Baseline:** 8 December 2026\
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`

## 1. Purpose

Make `SaaSManagementDB` the authoritative SQL Server persistence layer
for EAOS platform and SaaS management data. Critical control-plane
records must no longer depend on `control-plane.json` or another JSON
file as their authoritative store.

Each tenant/application instance continues to have its own SQL Server
database for application and plugin-owned business data. The control
plane owns platform catalogues, tenants, subscriptions, application
instances, database assignments, payments, provisioning and governance.

Complete this correction before developing further SMP features.

## 2. Owner-authorized decisions

### 2.1 Persistence

1.  `SaaSManagementDB` is the authoritative store for critical EAOS
    platform/control-plane records.
2.  Each tenant/application instance retains a separate SQL Server
    database for application and plugin business data.
3.  JSON remains permitted for configuration, plugin manifest
    distribution, metadata packages, import/export, offline entitlement
    snapshots and test fixtures.
4.  JSON must not remain authoritative for tenants, application
    instances, plans, payments, provisioning state, database assignments
    or other critical control-plane records.
5.  Reuse existing tables and domain implementations where suitable; do
    not create duplicates.

### 2.2 Authorized disposable development databases

The owner authorizes deletion of these 11 development/test tenant
databases **only after the new SQL-backed control plane and provisioning
workflow are implemented and verified**:

1.  `EAOS_academy_tenant869359a8_academy9d37b041`
2.  `EAOS_academy_tenante88f2865_academyaa1e554c`
3.  `EAOS_commerce_tenant577feefb_commerce01f9ac84`
4.  `EAOS_commerce_tenantb7834f88_commerceb02a9969`
5.  `EAOSIT26262e9a_commerce_tenant6ac916a5_commerce1bc4a4e7`
6.  `EAOSIT660ce5f3_academy_tenant7fc1de77_academya7b57296`
7.  `EAOSIT660ce5f3_commerce_tenant767d6f42_commerce17728516`
8.  `EAOSIT91a7e7db_commerce_tenantca031c22_commerced9895beb`
9.  `EAOSIT9cd9eed8_commerce_tenantown00001_commerceown00001`
10. `EAOSIT9db55820_commerce_tenant0a6da9f8_commerced08229a6`
11. `EAOSRTba859edf_commerce_tenantc5a69106_commercea59a539c`

These databases are disposable test data; their business records need
not be migrated. Do not delete them during audit or before replacement
verification. Verify the exact SQL Server instance and development
environment. Match exact names only; no wildcard/prefix deletion. Never
delete a database outside this list. Do not drop `SaaSManagementDB` as
part of tenant cleanup. Production databases are never covered by this
authorization.

The owner also permits controlled recreation of the **development
SaaSManagementDB schema** while it is being fine-tuned. Do not put
destructive reset logic in normal application startup. Use explicit
development-only commands, migrations, environment checks and
recoverable backups. Never apply reset logic to production.

### 2.3 Configurable database provisioning mode

Database provisioning mode is configurable at the EAOS
platform/hosting-environment level.

Supported values:

-   `PreCreatedDatabase` --- shared hosting; database is created
    externally by an authorized EAOS administrator.
-   `AutomaticDatabase` --- VPS/dedicated/cloud hosting; EAOS creates
    the database using an authorized provisioning credential.

The platform default applies to new application instances. Persist the
selected mode on each instance. Existing instances retain their mode
when the platform default changes. An authorized administrator may
override an individual instance. Changing a mode must not silently
create, delete, move or recreate a database.

### 2.4 Shared-hosting registration

For `PreCreatedDatabase`:

1.  EAOS assigns and reserves a database name during
    tenant/application-instance registration.
2.  An authorized EAOS administrator creates the database using SSMS or
    the hosting control panel.
3.  The administrator configures a secure database connection profile.
4.  EAOS verifies the database and permissions.
5.  EAOS runs migrations and initialization.
6.  EAOS must never execute `CREATE DATABASE` in this mode.

The customer must not be asked to provide SQL Server credentials.

### 2.5 Hosting migration

Moving from shared hosting to VPS must not require redesigning
provisioning or changing tenant IDs, application-instance IDs or logical
database ownership. Physical database relocation is a separate
controlled operation.

## 3. Scope

### In scope

-   Repository and persistence audit.
-   SQL-backed control-plane relational model.
-   SQL Server migrations, repositories, services and transaction
    boundaries.
-   Retirement of JSON-backed authoritative records.
-   Platform database provisioning configuration.
-   Secure connection profiles and credential handling.
-   Pre-created and automatic database acquisition.
-   Integration with existing SMP APIs and screens.
-   Authorized development database reset.
-   Fresh Commerce and Academic onboarding/provisioning.
-   Automated and operational verification.

### Out of scope

-   New SMP features unrelated to persistence.
-   Rebuilding Plugin Catalogue, Application Catalogue, Application
    Composition or Payment Verification.
-   Replacing accepted plugin architecture or lifecycle.
-   Rewriting metadata-driven Core UI Engines.
-   Production data reset/deletion.
-   A second provisioning engine.

## 4. Preserve existing EAOS work

Preserve and integrate:

-   COM-003A through COM-003F.
-   IMPLEMENTATION-005 --- metadata-driven runtime and Core UI Engines.
-   IMPLEMENTATION-006 --- authorization and feature entitlements;
    remains pending owner review unless separately accepted.
-   IMPLEMENTATION-007 --- identity integration; remains pending owner
    review unless separately accepted.
-   IMPLEMENTATION-008 --- SMP Management Console Extension; remains
    pending owner review unless separately accepted.

Do not resurrect COM-003G. Do not create duplicate catalogue,
composition or payment screens. Extend existing services, APIs and
routes. Preserve metadata-driven forms; do not introduce hardcoded
entity forms.

## 5. Existing implementation facts to verify

The IMPLEMENTATION-008 report states:

-   DruChi Studio is the SMP shell.
-   Plugin Catalogue and Application Catalogue use the existing
    authoring workbench.
-   Operational plugin catalogue data is read from `PlatformCatalogue`
    and the module registry.
-   Tenant, plan revision, instance, payment and provisioning records
    are managed through `OnboardingService`, `PlatformCatalogue` and
    `control-plane.json`.
-   Tenant and instance management screens read from
    `control-plane.json`.
-   Database inventory shows stored database names and configuration
    references.
-   Migration history is read from `[platform].[MigrationHistory]` in
    each tenant database.
-   No tenant SQL migration was added for IMPLEMENTATION-008.
-   The report does not state the exact `control-plane.json` filesystem
    path.
-   Browser verification was partial; `/plans` returned
    `Failed to fetch` because EAOS.Host was not running.

Verify all of these against the current checkout and configured SQL
Server. Do not assume the report completely describes current runtime
behavior.

## 6. Stage 1 --- Repository and persistence audit

**No code changes, SQL schema changes, migrations or database deletion
during Stage 1.**

### 6.1 Inspect

Inspect:

-   `src/server/EAOS.Host`
-   `PlatformFoundation`
-   `OnboardingService` and partial service files
-   `OnboardingStore`
-   `PlatformCatalogue`
-   Module Registry and Module Platform
-   Tenant provisioning and SQL database services
-   Subscription/payment services
-   Management endpoints
-   Existing DbContexts, entities, repositories and migrations
-   DruChi Studio SMP routes and API clients
-   Configuration and relevant tests

### 6.2 Inventory file-backed persistence

Search for `control-plane.json`, `File.ReadAllText`,
`File.WriteAllText`, `FileStream`, JSON serialization/deserialization,
JSON stores and file-backed tenant, application, plugin, subscription,
payment, provisioning, entitlement and audit records.

For each record identify:

1.  Entity/aggregate and owning domain.
2.  Exact resolved path and path-resolution logic.
3.  Read/write methods and owning classes.
4.  API/service consumers.
5.  Serialization/schema versioning.
6.  Concurrency, locking and atomic-write behavior.
7.  Restart and multi-process behavior.
8.  Duplicate copies elsewhere.
9.  Whether it is authoritative persistence or legitimate
    configuration/package/export/fixture.

Do not classify every JSON file as a defect.

### 6.3 Inspect SaaSManagementDB

Inspect the actual configured development database:

-   Schemas and tables.
-   DbContexts and connection configuration.
-   Migration assemblies/history.
-   Indexes, constraints and foreign keys.
-   Existing platform records and seed data.
-   Repository and transaction patterns.
-   Any mismatch between configured database and inspected database.

Do not assume the database is empty. Never print credentials or full
connection strings.

### 6.4 Trace provisioning

Trace database naming, ID allocation, connection resolution,
leases/retries, provisioning-state persistence, database creation,
migration discovery/order, plugin initialization, AppConfiguration
initialization, RecoveryRequired and failure handling.

### 6.5 Tenant inventory

Verify the presence of the 11 exact databases in Section 2.2 and,
read-only, inspect schemas and migration history where possible. Do not
modify or delete them.

### 6.6 Stage 1 deliverable

Create:

`docs/governance/reports/EAOS-IMPLEMENTATION-009-STAGE-1-PERSISTENCE-AUDIT.md`

Include:

1.  Executive assessment.
2.  Verified current persistence architecture.
3.  Complete JSON/file persistence inventory.
4.  Exact `control-plane.json` path and resolution behavior, if present.
5.  SaaSManagementDB schema inventory.
6.  Existing SQL implementation reusable.
7.  Tenant DB inventory and mapping status.
8.  Service-to-storage mapping.
9.  Architectural deviations and risks.
10. Proposed SQL domain model and relationships.
11. Migration/reset strategy.
12. Configurable provisioning-mode design.
13. Exact files expected to change.
14. Risks, dependencies and unresolved questions.
15. Recommended implementation sequence.

Distinguish verified facts, inferences and unknowns. Cite actual paths,
classes, methods, database objects and tests. Update
current-state/register only to record the audit deliverable. Do not mark
IMPLEMENTATION-009 complete.

## 7. Stage 2 --- SQL control-plane model

Use Stage 1 evidence to finalize the relational design. The following
are required logical domains; actual table names should follow
repository conventions and reuse existing implementations.

### 7.1 Applications

Application identity/code, display information, version/compatibility,
status, supported plugins, mandatory baseline and plan associations.

### 7.2 Plugins

Stable plugin identity, versions, publisher, category, compatibility,
application associations, dependencies/version constraints, schema
ownership, migration identity, permissions, entitlements, configuration
declarations, offline capability, pricing/approval and publication
status.

An in-process registry may remain a runtime structure/cache; durable
catalogue/manifests must have an authoritative persisted source.

### 7.3 Models and metadata

Persist model identity, application/plugin ownership, version, entity
mapping, fields, data types, validation, relationships, lookups,
list/form metadata, actions, permissions and entitlement references as
appropriate.

Respect plugin ownership. Distinguish platform-authored metadata,
plugin-packaged metadata, tenant overrides and instance configuration.
Persist each in its correct owner/domain. Do not create a central model
table that violates plugin boundaries.

### 7.4 Subscription and entitlements

Application-scoped plans, customer-facing name/description,
price/currency/billing period, internal numeric level, plan revisions,
included plugins, add-on prices/approvals, feature entitlements,
optional minimum subscription levels, benefits and feature overrides.

Numeric levels are internal only and scoped per application. Higher
levels retain approved cumulative entitlement semantics. Preserve quoted
prices on existing checkouts as required by existing behavior.

### 7.5 Tenants and memberships

Stable tenant identity, name/status/timestamps, memberships and platform
authorization relationships, suspension/activation history and
tenant-to-instance relationships. Do not duplicate an external identity
provider's user directory unnecessarily.

### 7.6 Application instances

Stable instance ID, tenant/application, plan/revision,
subscription/lifecycle status, plugin
selection/approval/installation/activation state, provisioning mode,
database assignment, configuration references and audit timestamps.

Plugin activation remains application-instance scoped. Preserve
branch/store inheritance rules.

### 7.7 Payments

Checkout/invoice references, tenant/instance association, plan/plugin
line items, quoted amount/currency/revision, payment status,
verification actor/time, idempotency and audit. Preserve current
verification behavior; do not invent gateway integration.

### 7.8 Provisioning and database registry

Provisioning jobs/attempts, state, lease, retries, errors, database
assignment/unique ownership, provisioning mode, connection-profile
references, database availability/verification, history and plugin
migration outcomes.

Tenant-local `[platform].[MigrationHistory]` may remain if it is the
established authority for actual tenant migrations. The control plane
must inventory and monitor it without contradictory duplicate histories.
Define ownership and reconciliation.

### 7.9 Management audit

Persist actor, target, operation, timestamp and sanitized change/result
details. Never store credentials or secrets in audit payloads.

### 7.10 Relational integrity

Define PK/FK, stable IDs, unique business keys,
tenant/application/instance scoping, unique database assignment,
delete/update behavior, indexes, concurrency/row-version strategy, UTC
timestamps and transaction boundaries.

Do not replace relational modeling with a generic untyped JSON blob.
JSON columns may be used for genuinely flexible, versioned metadata with
documented validation, not as a shortcut for core relationships.

## 8. Stage 3 --- SQL implementation and JSON retirement

-   Implement versioned EF Core migrations using repository conventions.
-   Maintain control-plane migration history.
-   Separate schema migrations from seed initialization.
-   Provide deterministic development seed data.
-   Never silently create or reset production databases.
-   Implement SQL-backed repositories/services for required aggregates.
-   Put business rules in services/domain layer.
-   Use transactions for multi-record operations.
-   Add concurrency handling and idempotency for retried operations.
-   Use parameterized SQL/EF Core.
-   Replace authoritative JSON reads/writes with SQL repositories across
    APIs and workers.
-   Do not maintain two writable sources of truth.
-   Any compatibility import must be explicit, one-time, idempotent and
    auditable.
-   Retain old JSON as a backup until SQL verification; it must not
    remain live authority.
-   Keep legitimate configuration, manifest, export, fixture and
    offline-snapshot JSON.
-   Ensure multiple Host processes can safely share control-plane data.
-   Persistent control-plane state must not depend on working directory
    or install directory.

## 9. Stage 4 --- Configurable database provisioning

### 9.1 Platform configuration

Persist the platform setting in the SQL-backed control plane:

`DatabaseProvisioning:DefaultMode`

Values: `PreCreatedDatabase`, `AutomaticDatabase`.

Also support secure references/configuration for provisioning connection
profile, runtime connection policy, database prefix/naming, supported
SQL Server version, verification policy and timeouts/retries.
Environment secret injection is allowed, but secrets must not be
plaintext in ordinary platform records or returned by APIs.

### 9.2 Default and override

-   Current platform default applies to new instances.
-   Persist selected mode per instance.
-   Existing instances retain their mode when default changes.
-   Authorized administrator may override an instance.
-   Changing mode alone never creates, drops, moves or recreates a
    database.
-   Physical database relocation is separate.

### 9.3 Name assignment

-   Reuse existing server-side naming policy unless audit identifies a
    defect.
-   Assign and reserve a unique name during tenant/application-instance
    registration.
-   Validate SQL Server identifier length/characters.
-   Enforce uniqueness in control plane.
-   Bind one database to one instance unless a future explicit sharing
    capability is designed.
-   Do not accept untrusted customer overrides for server, database or
    connection string.
-   Customer does not supply SQL credentials.

### 9.4 Database availability states

Keep availability separate from provisioning lifecycle:

-   `NameAssigned`
-   `AwaitingCreation`
-   `Available`
-   `Verifying`
-   `Verified`
-   `VerificationFailed`
-   `Unavailable`

### 9.5 Provisioning states

Preserve/extend:

-   `Pending`
-   `DatabaseCreating` --- AutomaticDatabase only
-   `Migrating`
-   `Initializing`
-   `Completed`
-   `Failed`
-   `RecoveryRequired`

A database name or successful connection does not mean provisioning is
complete.

### 9.6 PreCreatedDatabase workflow

1.  Register tenant and instance.
2.  Allocate/reserve database name.
3.  Persist instance and database assignment in SaaSManagementDB.
4.  Set availability `AwaitingCreation`.
5.  Display name to authorized EAOS administrator.
6.  Administrator creates database through SSMS/hosting panel.
7.  Administrator configures/selects secure connection profile.
8.  EAOS connects to the exact assigned database.
9.  Verify existence, server/database identity and permissions.
10. Set availability `Verified`.
11. Start shared provisioning pipeline.
12. Never execute `CREATE DATABASE`.

### 9.7 AutomaticDatabase workflow

1.  Register tenant and instance.
2.  Allocate/reserve database name.
3.  Persist assignment.
4.  Verify authorized provisioning credential has creation rights.
5.  Create assigned database.
6.  Verify database identity and permissions.
7.  Set availability `Verified`.
8.  Start the same shared provisioning pipeline.

### 9.8 Connection profiles and secrets

-   Encrypt credentials at rest or use a secure secret store/deployment
    secret reference.
-   Store only connection-profile references in tenant/instance records.
-   Never return passwords or raw connection strings through SMP APIs.
-   Support credential rotation.
-   Separate database-creation and tenant-runtime credentials where
    hosting permits.
-   Use least privilege; runtime account must not have server-level
    creation rights.
-   Verify profile resolves to assigned database.
-   Sanitize SQL/connection errors.

### 9.9 Verification

Verify database exists on expected server, connection succeeds, selected
DB is exact assignment, SQL compatibility/capabilities, schema/migration
permissions, unique instance ownership and empty/compatible EAOS schema.
Failed verification must not partially initialize the database.

### 9.10 Shared pipeline

Both modes use one pipeline after database acquisition:

1.  Verify assignment and connectivity.
2.  Acquire provisioning lease.
3.  Inspect provisioning/migration history.
4.  Resolve plugin dependency/install order.
5.  Apply pending plugin migrations in dependency order.
6.  Initialize plugin data.
7.  Initialize per-application `AppConfiguration`.
8.  Record migration/provisioning results.
9.  Mark `Completed`.
10. Enable tenant application access only after success.

Plugins may alter only their own schema. Preserve plugin ownership
boundaries.

### 9.11 Retry/recovery

Retries are idempotent. Do not rerun successful migrations
unnecessarily. Report plugin/version/sanitized error on migration
failure. `RecoveryRequired` must not trigger recreation. Completed
provisioning must not recreate a database. A previously completed but
now missing DB is a recovery incident. Preserve lease semantics and
prevent duplicate concurrent provisioning.

## 10. SMP integration

Extend existing surfaces; do not duplicate them:

-   `/plugins`
-   `/applications`
-   Existing composition designer and preview API
-   `/payments`
-   `/plans`
-   `/entitlements`
-   `/tenants`
-   `/instances`
-   `/databases`
-   `/provisioning`
-   `/migrations`

Preserve existing navigation and authoring workflows.

Provide authorized platform settings for default provisioning mode,
secure connection profile selection, runtime profile policy and
naming/verification configuration. Never expose secret values.

Instance/database screens show tenant, application, instance ID, mode,
assigned database, availability, non-secret profile reference,
verification result/time, provisioning status, migration progress and
sanitized errors.

Authorized actions include verify database, retry verification, start
provisioning after verification, retry eligible failed provisioning,
rotate/change profile and view migration history. Ordinary tenant users
cannot change database assignment/server/credentials.

During registration, assign and reserve the name. In pre-created mode an
administrator creates/configures the database before provisioning. In
automatic mode EAOS creates it. Existing payment and paid-dependency
approval rules remain intact.

## 11. Stage 5 --- Development reset and fresh tenants

Start only after SQL-backed SaaSManagementDB migrations/repositories are
verified, management APIs use SQL, JSON is no longer authoritative, both
provisioning modes pass automated tests and fresh test provisioning has
been verified in a controlled environment.

### 11.1 Development SaaSManagementDB schema

The owner permits controlled development schema recreation while
fine-tuning. Use explicit development-only commands, environment
confirmation and recoverable backups. Do not drop/recreate automatically
at Host startup. Use versioned migrations and deterministic seeds. Never
apply this to production.

### 11.2 Exact tenant database cleanup

After replacement is verified:

1.  Confirm SQL Server instance and development environment.
2.  Enumerate existing databases.
3.  Match exact names against the 11-name list in Section 2.2.
4.  Refuse any name outside that list.
5.  Confirm no production connection/profile is active.
6.  Drop only matching existing databases.
7.  Record each result; report absent databases as already absent.
8.  Never use wildcard/prefix deletion.
9.  Do not drop unrelated databases or SaaSManagementDB.

### 11.3 Fresh test tenants

Create new Commerce and Academic tenants through normal onboarding,
payment/approval and provisioning. Do not manually insert instances or
bypass platform services.

Verify Commerce mandatory baseline: Product Catalogue, Inventory,
Purchase and Sales. Verify Academic mandatory composition from current
catalogue. Test optional plugin selection, paid dependency approval,
database assignment, both provisioning modes, AppConfiguration,
migration history, schema ownership and tenant isolation.

## 12. Testing and acceptance

### 12.1 Control plane

-   Tenant, plan, instance, plugin selection, payment and provisioning
    records persist in SaaSManagementDB.
-   Data survives Host restart.
-   Multiple Host processes share state consistently.
-   No critical control-plane operation depends on `control-plane.json`.
-   Transactions preserve multi-record consistency.
-   Concurrency/idempotency tests pass.
-   Clean migrations and migration-failure recovery are tested.

### 12.2 Catalogue and metadata

-   Existing Plugin/Application Catalogue and authoring workflows remain
    operational.
-   Composition preview uses existing dependency resolver and does not
    activate or charge.
-   Catalogue/manifests load after restart.
-   Metadata definitions load from their designated authoritative
    source.
-   Plugin ownership boundaries remain enforced.

### 12.3 Subscription/payment

-   Application-scoped plans and revisions persist.
-   Numeric levels remain internal.
-   Included plugins/add-on pricing remain correct.
-   Existing quoted amounts are not silently rewritten.
-   Paid dependencies require explicit approval.
-   Payment verification and audit persist.

### 12.4 Provisioning

-   PreCreatedDatabase succeeds with an account lacking
    `CREATE DATABASE`.
-   Pre-created mode never attempts `CREATE DATABASE`.
-   AutomaticDatabase creates using authorized provisioning credentials.
-   Runtime credentials lack database creation rights.
-   Both modes use identical migration/initialization logic.
-   Default applies to new instances; existing modes remain unchanged.
-   Instance override works.
-   Invalid profiles fail safely.
-   Wrong/duplicate assignments are rejected.
-   Missing DB, insufficient permissions and incompatible schema are
    reported.
-   Partial migration failure/retry/recovery work.
-   Lease prevents concurrent duplicate provisioning.
-   Host restart preserves mode and status.

### 12.5 Runtime and UI

-   Fresh Commerce and Academic instances launch.
-   Tenant DB is resolved server-side from trusted instance identity.
-   Client cannot select another tenant's database.
-   Each tenant DB has its application `AppConfiguration`.
-   Plugin migrations affect only plugin-owned schema.
-   Existing offline entitlement/authorization behavior is not
    regressed.
-   SMP screens show SQL-backed data and meaningful API failure states.
-   Credentials are never returned to browser.
-   Browser verification is claimed only when performed against a
    running Host and configured SQL Server.

Run server tests, integration tests, frontend typechecks and
route/component tests. Record exact commands, counts and failures.

## 13. Security and operations

-   Never commit/log SQL credentials, signing keys, tokens or raw
    connection strings.
-   Use least-privilege SQL accounts.
-   Separate control-plane and tenant database access.
-   Validate tenant/application/instance/database associations
    server-side.
-   Protect management operations with existing authorization.
-   Use parameterized SQL/EF Core and safely handle dynamic identifiers.
-   Do not expose server topology to ordinary tenants.
-   Use secure secret storage/deployment injection.
-   Provide backup/restore guidance for SaaSManagementDB and tenant DBs.
-   Make upgrades explicit, observable and recoverable.
-   No destructive schema operation during normal application startup.

## 14. Reports and governance

Create/update:

1.  `docs/governance/reports/EAOS-IMPLEMENTATION-009-STAGE-1-PERSISTENCE-AUDIT.md`
2.  `docs/governance/reports/EAOS-IMPLEMENTATION-009-SQL-CONTROL-PLANE-IMPLEMENTATION-REPORT.md`
3.  Implementation register.
4.  `EAOS-CURRENT-STATE.md`.
5.  `EAOS-CHANGELOG.md`.
6.  Migration and operations documentation.

Reports must identify actual changed files, SQL
tables/migrations/repositories, retired JSON stores, provisioning modes,
exact reset actions/results, test commands/results, runtime
verification, known gaps and deferred work.

Do not mark IMPLEMENTATION-009 complete while any critical control-plane
domain remains JSON-authoritative, either provisioning mode is
incomplete, or required acceptance tests fail. Do not change
owner-review status of IMPLEMENTATION-006/007/008 without explicit owner
acceptance.

## 15. Prohibited patterns

-   JSON as authoritative tenant, plan, payment, instance or
    provisioning store.
-   Two writable sources of truth.
-   Duplicate catalogue or management systems.
-   Separate migration engines for pre-created and automatic modes.
-   Customer-supplied SQL credentials.
-   Exposing connection strings/passwords through SMP APIs.
-   Server-admin credentials for tenant runtime.
-   `CREATE DATABASE` in PreCreatedDatabase mode.
-   Automatic database deletion/recreation on retry.
-   Wildcard deletion of development databases.
-   Deleting databases outside the exact owner-authorized list.
-   Resetting production data/schema.
-   Regenerating tenant/instance IDs without authorization.
-   Replacing metadata-driven engines with hardcoded forms.
-   Resurrecting COM-003G.
-   Claiming operational verification based only on unit tests.

## 16. Execution sequence

  -----------------------------------------------------------------------
  Stage                   Work                    Exit condition
  ----------------------- ----------------------- -----------------------
  1                       Repository, SQL and     Evidence-based audit
                          persistence audit       complete

  2                       Finalize relational     Domains, ownership and
                          control-plane model     migrations designed

  3                       Implement SQL           Critical control-plane
                          repositories and retire records SQL-backed
                          JSON stores             

  4                       Implement configurable  Both modes pass tests
                          database provisioning   

  5                       Integrate existing SMP  Existing screens use
                          surfaces                SQL-backed APIs

  6                       Controlled development  Exact 11 test DBs
                          reset                   removed after checks

  7                       Fresh tenant onboarding Commerce and Academic
                          and verification        flows pass
  -----------------------------------------------------------------------

Stages may be split into smaller tasks, but acceptance gates must not be
skipped.

## 17. Definition of Done

IMPLEMENTATION-009 is complete only when:

1.  SaaSManagementDB is the authoritative SQL Server control-plane
    store.
2.  All critical platform records have durable SQL persistence.
3.  No critical control-plane domain uses JSON as authoritative storage.
4.  Existing catalogue, composition, payment and SMP workflows are
    preserved.
5.  Configurable PreCreatedDatabase and AutomaticDatabase modes work.
6.  Pre-created provisioning is proven without database-creation
    permission.
7.  Both modes use the same migration and initialization pipeline.
8.  Database assignment is unique, secure and instance-bound.
9.  The exact 11 authorized development tenant databases are removed
    only after replacement verification.
10. Fresh Commerce and Academic tenants provision successfully.
11. Host restart and multi-process persistence tests pass.
12. Required security, integration, frontend and operational tests pass.
13. Governance and current-state documentation accurately reflect
    implementation.
14. No production database or data is reset or deleted.

**Final architectural rule:** SaaSManagementDB owns EAOS platform and
tenant lifecycle data. Each tenant/application database owns its
application and plugin business data. Database acquisition is
configurable by hosting environment; provisioning, migrations and
initialization use one shared pipeline.
