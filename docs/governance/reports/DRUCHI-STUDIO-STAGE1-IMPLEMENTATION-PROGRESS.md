# DruChi Studio Stage 1 — Implementation Progress

**Branch:** `EAOS-DruChi-Studio-Stage-1`  
**Date:** 2026-12-22  
**Status:** Tenant-scoped website/page/section and revision persistence, controlled tenant schema initialization, granular Studio permissions, authenticated Host APIs, and the first frontend website/page-management workflow are source-implemented. Runtime build/test execution and tenant-isolation verification remain outstanding.

## Completed in this increment

### Dedicated backend boundary
- Added `src/server/EAOS.DruChi.Studio/EAOS.DruChi.Studio.csproj` targeting .NET 10.
- Added a project reference from `EAOS.Host` so the modular-monolith Host composes the Studio-owned module.
- Added the module and its dedicated test project to `EAOS.sln`.
- No EAOS Core, shared Form engine, Navigation List View engine, or shared frontend package was modified.

### Website domain foundation
Added validated domain types for:
- Website identity, tenant ownership, application-instance ownership and primary hostname.
- Page identity, parent-page relationship, normalized path slug, ordering and status.
- Section identity, section type, content-schema identity/version and JSON-object content.
- Independent versioned Visual Treatment and Interaction Preset references.
- Content revision identity, immutable snapshot payload and explicit draft/review/approval/publication lifecycle transitions.
- Published snapshot pointer that can only be created from an approved revision.

### Automated tests authored
Added `EAOS.DruChi.Studio.Tests` with tests for:
- Website tenant/application-instance ownership and hostname validation.
- Slug normalization and rejection of unsafe/ambiguous paths.
- Page self-parent rejection.
- Section JSON-object validation.
- Approval requirement before publication.
- Revision lifecycle transition rules.

## Not yet completed

This increment is a domain foundation, not a complete backend feature. The following work remains:

1. Runtime build/test execution and tenant-isolation integration verification.
2. Section composition, revision review/publication UI, and server-side Visual Treatment / Interaction Preset catalog resolution.

## Security and tenancy notes

- Tenant ID, application code, instance ID and database name must be resolved by trusted server-side EAOS context. They must never be accepted as authoritative client-supplied database selectors.
- Website content must be persisted in the tenant/application database, never in the SMP/control-plane database.
- The current domain types carry tenant and application-instance ownership; persistence and API layers still need to enforce those values on every operation.
- Cross-tenant and cross-application-instance access must be denied before repository operations.
- Visual Treatment and Interaction Preset references are separate typed references and do not carry executable CSS or JavaScript.

## Verification status

- Repository writes were confirmed on `EAOS-DruChi-Studio-Stage-1`.
- Source files and solution references were fetched again after commit and verified to exist.
- A local .NET build and test run has **not** been performed in this environment. The authored tests must not be described as passing until they are executed.
- Studio tenant schema DDL, tenant connection adapter and initial repository persistence operations are implemented in source, but no tenant database has been migrated and no live API behavior is claimed.

## Next implementation target

Connect the existing Studio frontend to the authenticated website-management APIs, then execute the .NET build and tests and add/run tenant-isolation API integration tests. Continue on this branch; do not create sub-phase branches.


## Revision persistence increment

- Added atomic revision creation. The Host adapter verifies the website and page against the resolved tenant/application instance before the repository allocates the next revision number and inserts the immutable JSON snapshot in one serializable transaction.
- Added page-scoped revision retrieval and listing, always constrained by website and page identifiers.
- Added guarded state transitions with expected-state concurrency checks. Persisted states are restored without replaying invalid intermediate domain transitions.
- Publication remains a separate transaction: the adapter loads an approved revision, creates the publication pointer, and the repository changes the revision to Published while replacing the current page publication pointer in the same transaction.
- Direct transition to Published is rejected by the ordinary transition operation so a revision cannot become Published without its publication pointer.
- Host adapter methods resolve tenant database connections through the existing authorized onboarding boundary. Client payloads do not select tenant IDs or database names.

## Verification boundary after this increment

- Source changes were committed to the approved Stage 1 branch.
- No local .NET build, unit test execution, SQL Server migration, or live tenant API test has been performed in this environment.
- Schema creation is still exposed as an authorized adapter operation but is not yet wired into the controlled tenant provisioning lifecycle.
- Revision persistence is source-implemented; it is not yet exposed as authenticated HTTP endpoints.


## Controlled tenant schema initialization increment

- Wired `StudioTenantSchema` into the existing `PrepareDatabase` provisioning/migration lifecycle after platform and selected-plugin migrations. Studio tables are created in the resolved tenant application database, not the SMP database.
- Added a schema-version readiness check. Normal requests that pass through the existing completed-instance preparation path perform a lightweight version check; they do not execute Studio DDL once the current schema version is installed.
- Schema creation runs in a serializable transaction and takes a SQL Server application lock, preventing concurrent initializers from racing to create the same Studio objects. Lock acquisition failure aborts initialization rather than proceeding unsafely.
- Added a Host integration test using an isolated, run-owned SQL Server test database. It checks initial not-current state, concurrent initialization, idempotent repeat initialization, required Studio tables and schema-version row, and absence of a Studio Website table under the SMP/control schema.
- The test uses the repository's integration-test database ownership and cleanup safeguards.

## Verification boundary after schema lifecycle integration

- The provisioning hook and integration test are committed as source.
- The integration test has **not** been executed in this environment. No .NET build or SQL Server test result is claimed.
- The schema initialization lifecycle is now source-wired; runtime proof still requires running the Host test suite against the configured SQL Server Express test environment.


## Authenticated Studio API and permission contribution increment

- Added the Studio-owned `StudioPermissions` contribution through the existing `IPluginPermissionContribution` contract. The Host explicitly registers the contribution alongside existing first-party registrations; no shared EAOS authorization source or permission catalogue was modified.
- Added granular permission identifiers for website read/create, page read/create/update, section read/create, revision read/create/review and revision publish.
- Updated the Host-owned tenant database adapter to call the existing `OnboardingService.Authorize` boundary with the operation-specific Studio permission before opening tenant persistence. Existing tenant and application-instance resolution remains server-controlled.
- Added authenticated routes under `/api/v1/studio` for website creation/retrieval; page listing/creation/update; section listing/upsert; revision creation/retrieval/listing; guarded revision state transitions; and approved revision publication.
- Studio API routes use the existing `RequestIdentity.Resolve` bearer/development identity boundary and the Studio CORS policy. Request payloads do not accept tenant IDs, database names or connection strings as authority.
- Added a focused unit test for the Studio permission contribution and its distinct operation permissions.

## Verification boundary after authenticated API increment

- The permission contribution, Host registration, adapter permission checks, HTTP route mappings, and test source are committed on this branch.
- No local .NET build or test execution has been performed. Compilation, route startup, authorization behavior, SQL persistence behavior and cross-tenant denial are therefore not yet runtime-verified.
- The section API currently provides a section upsert operation; catalog reference existence/version resolution remains a follow-on validation requirement before public publishing.
- Website/page/revision API payload validation is domain-backed, but comprehensive HTTP-level tests and tenant-isolation integration tests remain outstanding.


## Frontend website-management increment

The Studio frontend now has a **Websites** workspace route at `/websites`, with a dedicated API client for the authenticated `/api/v1/studio` tenant endpoints. The screen supports:
- Supplying an application instance ID and application code as the trusted server-side tenant scope.
- Creating a tenant website and loading an existing website by its GUID.
- Listing pages and creating top-level pages for the selected website.
- Surfacing host authorization, validation, and network errors.

The browser does not submit a tenant database name or connection string. The API client sends the SMP bearer token and the Host resolves the tenant database from the application instance. The website collection endpoint is now implemented. Website discovery is scoped to the tenant and application instance resolved by EAOS.Host, and the UI can refresh the collection and open a selected website.

This is a foundational website-management screen only. It is not the Visual Website Builder, Simple Content Editor, section editor, or publication UI. Those remain separate follow-on work.

A frontend API-client test file has been authored for bearer-token handling, request scope and host error propagation. Tests and typecheck/build have **not** been executed in this environment. Live authenticated API behavior and tenant isolation remain unverified.


## Website collection discovery increment

- Added an authenticated `GET /api/v1/studio/instances/{instanceId}/websites` endpoint.
- The Host adapter authorizes `druchi-studio.website.read` and resolves tenant ID and application-instance ID from trusted onboarding state.
- Tenant persistence queries only rows matching both resolved ownership values and orders the result by creation time and name. No browser-provided tenant selector is used.
- Added a frontend API method and updated the Websites screen with refresh/list/select behavior while retaining direct GUID loading as a fallback.
- Added a frontend API-client test for the collection request and application-instance scope.
- Source changes are committed; no frontend tests, TypeScript build, .NET build, SQL integration tests or live tenant API tests have been executed. Runtime behavior and isolation remain unverified.


## Website collection discovery increment

- Added authenticated `GET /api/v1/studio/instances/{instanceId}/websites`.
- The Host adapter checks `druchi-studio.website.read` and derives tenant and application-instance ownership from trusted onboarding state.
- Tenant persistence filters by both resolved ownership values and orders the collection by creation time and name.
- Added the frontend API method and a website collection area with refresh and select actions. Selecting a website loads its pages; direct GUID loading remains available.
- Added a frontend API-client test for collection retrieval and the request's instance/application scope.
- No frontend tests, TypeScript build, .NET build, SQL integration tests or live tenant API tests have been executed. Runtime behavior and tenant isolation remain unverified.


## Page management workflow increment

- Extended the authenticated tenant-scoped page workflow with a dedicated archive operation and the permission `druchi-studio.page.archive`. Archiving updates the page status to `Archived`; it does not physically delete the page, sections, or revision records.
- Added `POST /api/v1/studio/instances/{instanceId}/websites/{websiteId}/pages/{pageId}/archive`. The Host adapter resolves the tenant/application database through the existing authorization boundary, verifies website ownership and page membership, and performs the status update through the tenant store.
- Extended the Studio API client with page update and archive operations.
- Updated the Websites screen to create child pages, change a page's parent, edit title and slug, set sibling sort order, and archive pages. Archived pages remain visible in the page collection but cannot be edited or archived again through the UI.
- Parent selection excludes the page being edited and archived pages. Existing backend ancestry-cycle and same-website parent checks remain authoritative.
- The page update operation preserves the existing lifecycle status; the browser cannot silently reset a published or archived page to Draft through the editable properties form.
- Added an assertion for the dedicated archive permission.

## Verification boundary after page management increment

- Source changes are committed to `EAOS-DruChi-Studio-Stage-1`.
- No .NET build, unit tests, frontend tests, TypeScript check, SQL integration test, or live API test has been run. This increment is source-implemented, not runtime-verified.
- The current archive behavior is intentionally non-destructive and leaf-only: a page with any non-archived child is rejected by a serializable tenant-store transaction. This avoids leaving active descendants under an archived parent. A separate restore workflow has not been added. Section editing, content revision workflow UI, and catalog-reference resolution remain separate follow-on work.


### Page archive safety refinement

- Archival now runs inside a serializable tenant-store transaction and refuses to archive a page that has active child pages. This avoids creating an active page whose parent is archived.
- The store returns a domain-level result for this policy check; the Host adapter surfaces a structured Studio validation error rather than leaking a SQL exception as the expected business outcome.
- This guard and the page management UI are source-implemented; runtime SQL behavior remains unverified until the test suite is run.


## Versioned tenant migration and Host startup execution

- Replaced the inline Studio schema DDL initializer with a versioned SQL migration resource:
  `src/server/EAOS.DruChi.Studio/Persistence/Migrations/202612220001_InitialStudioTenantSchema.sql`.
- Added `StudioTenantMigrationRunner` in the Studio-owned backend module. It applies migrations in a serializable transaction, obtains a tenant-database application lock, records migration ID and SHA-256 checksum in `studio.SchemaMigration`, and refuses to continue if an already-applied migration's checksum differs.
- The migration creates the Studio-owned `studio` schema and its website, page, section, revision and publication tables. It retains the existing `studio.SchemaVersion` row for compatibility with the initial schema version. This migration runs in each tenant application database, not the SMP/control-plane database.
- Host startup now enumerates ready, completed application instances from the trusted platform store and applies pending Studio migrations to each existing registered tenant database before the Host begins accepting requests. Missing registered databases are skipped and logged as warnings; existing recovery behavior remains responsible for those instances.
- Tenant provisioning and the existing database preparation path also checks the migration history and applies the migration if required, so databases provisioned after Host startup receive the schema. Once current, the steady-state path performs only the migration readiness check.
- Updated the SQL integration test to verify concurrent migration execution applies the initial migration exactly once, that repeat execution is a no-op, and that Studio tables/history exist in the tenant DB rather than the control schema.

## Migration verification boundary

- Migration SQL, embedded-resource registration, runner, startup invocation, provisioning hook, and integration-test source are committed.
- The migration has **not** been executed against SQL Server in this environment. No .NET build or test execution is claimed. Runtime migration correctness, checksum behavior, startup enumeration and tenant isolation still require execution in the configured EAOS test environment.
