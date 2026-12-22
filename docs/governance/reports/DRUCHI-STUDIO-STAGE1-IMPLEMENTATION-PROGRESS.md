# DruChi Studio Stage 1 — Implementation Progress

**Branch:** `EAOS-DruChi-Studio-Stage-1`  
**Date:** 2026-12-22  
**Status:** Tenant-scoped website/page/section and revision persistence operations committed behind the Host tenant authorization adapter; schema lifecycle integration, authenticated APIs and runtime verification remain outstanding.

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

1. Authenticated Studio API endpoints and permission definitions.
2. Frontend website-management route consuming the authenticated APIs.
3. Runtime build/test execution and tenant-isolation integration verification.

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

Implement the tenant-scoped persistence boundary. The Host must resolve the authenticated request to an existing application instance and tenant database using the established onboarding/identity boundary. The Studio module will own its SQL schema and repository behavior; Host integration will supply only the trusted tenant database connection/context.

After persistence is proven, add Studio website APIs and connect the existing Studio frontend. Continue on this branch; do not create sub-phase branches.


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
