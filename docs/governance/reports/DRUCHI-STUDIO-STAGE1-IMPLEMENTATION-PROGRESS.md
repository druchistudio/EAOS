# DruChi Studio Stage 1 — Implementation Progress

**Branch:** `EAOS-DruChi-Studio-Stage-1`  
**Date:** 2026-12-22  
**Status:** Tenant-scoped persistence adapter and repository read/update operations committed; authenticated API integration and runtime verification remain outstanding.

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

1. Tenant database connection resolution through the existing trusted EAOS tenant-instance boundary.
2. Studio-owned SQL Server persistence and tenant schema migration.
3. Repository operations and transactional enforcement for website/page ownership, per-website slug uniqueness, page hierarchy and revision numbering.
4. Authenticated Studio API endpoints and permission definitions.
5. Frontend website-management route consuming the authenticated APIs.
6. Runtime build/test execution and integration verification.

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
