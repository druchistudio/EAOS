# DruChi Elements — Stage 2.10 Platform Persistence, API and Authorization Boundary Verification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-10  
**Version:** 1.0  
**Status:** Discovery completed; implementation boundary recommendation ready for Owner review  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `1c84c523437f56ff6c02a3158ab6fc05516e5cee`  
**Parent:** Stage 2.9 — Full Runtime Catalogue Architecture and A-01 Discovery  
**Decision basis:** Owner selected Option 2 — Full Runtime Catalogue

## 1. Purpose

Verify the actual platform database context, persistence implementation patterns, API host, trusted identity and authorization model, Host service registration conventions, test boundaries and website composition/runtime integration points required by a persistent DruChi Elements catalogue.

This is a source-discovery document. It does not implement schema, API, permissions, runtime resolution or UI changes.

## 2. Executive findings

1. **Canonical platform persistence is the existing SaaS Management database**, represented by `SaaSManagementDbContext` in `EAOS.Infrastructure.AppConfiguration`, using SQL Server and the `saas` schema.
2. The strongest existing catalogue pattern is the **Admin Experience catalogue** in `EAOS.SaaSManagement`, `EAOS.Infrastructure` and `EAOS.SaaSManagement.Host`. It already persists platform-owned templates, themes and Visual Treatments, immutable versions, validation, publication lifecycle, ETags/rowversion and audit records.
3. The Admin Experience API is hosted by **EAOS.SaaSManagement.Host**, not EAOS.Host. It authenticates operators using the existing EAOS.Host SMP session verification endpoint and maps trusted SMP roles to narrowly defined Admin Experience permissions.
4. The existing Admin Experience asset model is a strong infrastructure/lifecycle pattern but is not yet an element catalogue. Its current asset type check constraint allows only Template, Theme and VisualTreatment. Elements need explicit metadata, validation, export binding and compatibility rules. Do not simply store an element as a generic document without an element-specific contract.
5. Existing Admin Experience authoring roles provide a better least-privilege model than adding generic Studio permissions to tenant application authorization. Production role mapping is configurable; current defaults map SMP ADMIN to AdminExperienceAdministrator and USER to Consumer. Owner must approve the specific author/reviewer/publisher role assignment for Elements.
6. Tenant website composition remains in the Studio tenant DB via `studio.WebsiteSection` and revision snapshots. The canonical catalogue should remain in SaaSManagementDB. Tenant records need pinned stable element/version references and validated configuration; published website runtime resolution remains to be verified in a dedicated follow-up.
7. EAOS.Host's `ControlPlaneDatabase` is a separate direct-SQL control-plane implementation against SaaSManagementDB. It is not a separate database. Do not add element tables there; the existing EF context and Admin Experience persistence path is the better fit.

## 3. Platform persistence verification

### 3.1 Verified context and connection

Files inspected:

- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementDbContext.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementConnection.cs`
- `src/server/EAOS.SaaSManagement.Host/Program.cs`
- `src/server/EAOS.Host/PlatformFoundation/ControlPlaneDatabase.cs`

Verified facts:

- `SaaSManagementDbContext` is the existing EF Core context for the SaaS management database.
- It configures SQL Server through `UseSqlServer` and uses migrations history table `saas.__SaaSManagementMigrations`.
- Existing DbSets include AppConfiguration, Theme definitions/versions/assignments/audits and Admin Experience assets/versions/policies/audits.
- The model applies explicit entity configurations from the Infrastructure project.
- `SaaSManagementConnection.Resolve()` resolves the `ConnectionStrings__SaaSManagementDB` environment setting (with a development settings fallback) and validates a named database.
- `EAOS.SaaSManagement.Host` registers `SaaSManagementDbContext` when the connection is configured and registers EF-backed theme and Admin Experience stores as scoped services.
- When the connection is not configured, the SaaS Management Host registers unconfigured stores rather than silently switching to a different database.
- EAOS.Host's `ControlPlaneDatabase` also targets SaaSManagementDB for control-plane tables in the `control` schema. It is an existing direct-SQL boundary and should not be mistaken for the canonical EF catalogue store.

### 3.2 Persistence owner recommendation

**Recommended:** Add element catalogue persistence to the existing SaaS Management EF persistence boundary, using `SaaSManagementDbContext` and the `saas` schema, after an explicit data model review.

Do not:
- Create a new database or database context.
- Put global element definitions in each tenant database.
- Add element records to `control.Plugin`, `control.PluginMetadata` or `control.PluginMetadataDefinition`.
- Add element records to `studio.WebsiteSection` as canonical definitions.
- Add tables through the EAOS.Host direct-SQL `ControlPlaneDatabase` path when the existing EF catalogue infrastructure is appropriate.

## 4. Existing catalogue infrastructure and reuse boundary

### 4.1 Admin Experience catalogue

Files inspected:

- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceModels.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceAuthorization.cs`
- `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs`
- `src/server/EAOS.Infrastructure/AdminExperience/EfAdminExperienceStore.cs`
- `src/server/EAOS.Infrastructure/AdminExperience/AdminExperienceEntityConfiguration.cs`
- `src/server/EAOS.SaaSManagement.Host/AdminExperience/AdminExperienceApi.cs`
- `src/server/EAOS.SaaSManagement.Host/AdminExperience/AdminExperienceIdentity.cs`
- `src/server/EAOS.SaaSManagement.Host/AdminExperience/AdminExperienceStartup.cs`

Verified capabilities:

- Asset identity and asset type.
- Immutable, versioned documents with schema version and semantic version fields.
- Draft, submitted, validation-failed, validated, published, deprecated and retired lifecycle statuses.
- Validation and publication workflows.
- RowVersion-based concurrency and ETag preconditions.
- Append-only audit records.
- Application/restricted/platform scopes.
- Trusted actor identity and server-side permission checks.
- A single API route group with endpoint identity filter and service-level permission checks.
- EF persistence in the SaaS management database, with transaction-based changes and immutable-version enforcement.

### 4.2 Reuse decision

Reuse the **proven catalogue infrastructure patterns and platform boundary**, but do not conflate Element with the existing Template/Theme/VisualTreatment document contracts.

Recommended approach:

- Extend the existing Admin Experience catalogue capability with an explicit **Element** asset type only if the Owner approves the shared lifecycle/store/API ownership.
- Introduce an element-specific typed document schema and validator.
- Maintain the exact public export binding and property schema as first-class element contract fields.
- Keep the current Template, Theme and VisualTreatment validators, documents and runtime semantics unchanged.
- If the code structure or ownership makes the Admin Experience service too coupled to its current asset types, extract a neutral platform catalogue abstraction only after documenting the concrete refactor; do not create a parallel ad hoc store.

The existing `CK_AdminExperienceAsset_Type` constraint currently allows only `Template`, `Theme` and `VisualTreatment`. Adding `Element` requires an explicit EF model/migration update and tests. It is not a metadata-only change.

### 4.3 Theme catalogue distinction

The older theme catalogue uses `ThemeCatalogueService`, `IThemeCatalogueStore`, `EfThemeCatalogueStore` and the same SaaSManagementDbContext. It demonstrates ETag and immutable version patterns. Admin Experience is the more comprehensive pattern because it already handles multiple asset kinds, scope, review, role permissions and publication.

Do not store element definitions as theme payloads or add element behavior to the theme-specific API.

## 5. API host verification

### 5.1 Host separation

- `EAOS.Host` hosts platform identity, onboarding, plugin registry/installation and tenant Studio website endpoints.
- `EAOS.SaaSManagement.Host` hosts AppConfiguration, Theme Catalogue and Admin Experience catalogue APIs.
- Admin Experience routes are mapped from `EAOS.SaaSManagement.Host/Program.cs` through `MapAdminExperienceApi()`.
- The Admin Experience route group is `/api/v1/admin-experience`.
- Its identity filter resolves a trusted actor before handlers run. The service checks the required permission per operation.

### 5.2 Recommended API owner

**Recommended API host:** `EAOS.SaaSManagement.Host`, extending the existing Admin Experience API/capability boundary if the Owner approves the reuse in Section 4.

Rationale:
- It already owns platform-level catalogue API patterns.
- It has the SaaSManagementDbContext in its DI scope.
- It already authenticates the SMP operator session through EAOS.Host.
- It already implements catalogue versioning, review, publication and audit.
- It avoids creating a second Studio catalogue API with a different persistence and identity model.

EAOS.Host should continue to own tenant website operations and tenant composition access. Do not move tenant website APIs to SaaSManagement.Host as part of the element catalogue.

## 6. Authentication and authorization verification

### 6.1 Trusted identity

The Admin Experience identity implementation:

- Reads the bearer token from the HTTP Authorization header.
- Calls EAOS.Host `GET /api/v1/platform/identity/smp/session` to verify the session.
- Obtains user ID and SMP roles from the trusted response.
- Maps known role claims to Admin Experience permissions.
- Does not trust actor IDs, roles or permission lists from request bodies.
- Fails closed when identity is unconfigured or unavailable.
- Uses a short configurable verification cache.

Development uses the existing platform execution context and configured actor map. Production uses the SMP session verification flow.

### 6.2 Existing permission model

Admin Experience permissions include:
- `admin-experience.catalogue.read`
- `admin-experience.draft.write`
- `admin-experience.draft.read-all`
- `admin-experience.submit`
- `admin-experience.validate`
- `admin-experience.publish`
- `admin-experience.deprecate`
- `admin-experience.retire`
- `admin-experience.audit.read`

Roles separate consumer, author, reviewer, publisher, administrator and auditor capabilities. The service checks each permission on the server. Separation of duties prevents the same submitter from publishing their own version when configured/enforced.

### 6.3 Owner decision needed

The current default operator role map maps:
- SMP `ADMIN` → AdminExperienceAdministrator.
- SMP `USER` → AdminExperienceConsumer.

The configured role map can map specific SMP roles to the granular author/reviewer/publisher roles. Before implementation, Owner must confirm which actual SMP roles should receive:
- Element catalogue read.
- Element draft authoring.
- Element validation/review.
- Element publication.
- Deprecation/retirement.
- Audit access.

Do not assume every SMP Admin should be able to publish production element contracts unless the Owner explicitly confirms that policy. Do not create an alternate unauthenticated development path.

### 6.4 Studio tenant permissions are separate

`EAOS.DruChi.Studio/StudioPermissions.cs` contributes tenant website permissions such as website/page/section/revision read, create, update and publish. These are tenant content permissions, not global canonical catalogue authoring permissions.

Do not add global element catalogue write privileges to the tenant Studio permission contribution. Tenant employees should consume published catalogue elements according to website/product availability, not author the canonical EAOS element definition.

## 7. Tenant composition and published runtime boundary

### 7.1 Existing persistence

- `studio.WebsiteSection` stores `SectionType`, `SchemaId`, `SchemaVersion`, `ContentJson` and `CompositionJson`.
- `StudioTenantStore` persists these records.
- Content revisions snapshot website content JSON.
- Published website snapshots refer to immutable content revisions.
- `StudioEndpoints` expose instance-scoped tenant website/page/section/revision operations.

### 7.2 Required element reference contract

The tenant composition should persist stable references such as:
- Catalogue element ID.
- Pinned element version (and schema version).
- Validated instance property values.
- Optional explicit Visual Treatment/interaction preset references with their own version identities.

The canonical document should not be copied as an editable tenant definition. A published website snapshot must preserve enough pinned reference/configuration information to render deterministically.

### 7.3 Unresolved runtime gate

This inspection did not verify the final published website runtime resolver/renderer or its cache/invalidation implementation. Existing section/revision persistence alone is not proof of runtime rendering.

Before A-08/website integration implementation, inspect the public website request host, published snapshot read path, section composition renderer and deployment/cache strategy. Do not claim that published websites already resolve catalogue elements.

## 8. Test and verification boundaries

Existing relevant test projects/files identified:

- `tests/server/EAOS.AppConfiguration.UnitTests/ThemeCatalogueServiceTests.cs`
- `tests/server/EAOS.Host.Tests/AuthorizationTests.cs`
- `tests/server/EAOS.Host.Tests/SmpAuthorizationTests.cs`
- `tests/server/EAOS.Host.Tests/ControlPlaneIsolationTests.cs`
- `tests/server/EAOS.DruChi.Studio.Tests/StudioPermissionTests.cs`
- Admin Experience and SaaS Management tests are present in the repository tree and must be mapped to exact project files before test implementation.

Required future test groups:
- Element document/schema validation and export allowlist rejection.
- Catalogue lifecycle, immutable versions and ETag/concurrency.
- Role mapping and every permission denial/allow case.
- Unconfigured/unavailable identity fail-closed behavior.
- SaaSManagementDB persistence and migration.
- Cross-owner isolation.
- Tenant DB isolation and website ownership checks.
- Pinned version and published-only resolution.
- Existing Admin Experience Template/Theme/VisualTreatment regression.
- Existing Studio website content/revision/publication regression.

No tests were run in Stage 2.10.

## 9. Recommended target boundary

| Concern | Owning component |
|---|---|
| Canonical element metadata and versions | SaaS Management platform catalogue persistence |
| Element lifecycle and validation | SaaS Management application service |
| Catalogue API and operator identity | EAOS.SaaSManagement.Host |
| SMP session verification | EAOS.Host existing platform identity endpoint |
| Element authoring permissions | Admin Experience-style platform role/permission model |
| Public React component implementation | `@eaos/ui` |
| Static public export allowlist | Shared UI/Studio runtime contract (location to be selected after source-level resolver discovery) |
| Website element references/configuration | Existing Studio tenant content persistence |
| Tenant website API and access checks | EAOS.Host Studio tenant endpoints |
| Published website resolution | Website runtime boundary — still to be verified |

## 10. Stage 2.10 conclusions and next gate

**Verified:**
- Existing SaaSManagementDB and SaaSManagementDbContext are the platform persistence owner.
- Admin Experience is the strongest existing catalogue lifecycle and authorization pattern.
- SaaSManagement.Host is the platform catalogue API host.
- EAOS.Host is the trusted SMP session verifier and tenant website API host.
- Existing platform role/permission infrastructure supports granular author/reviewer/publisher responsibilities.
- Tenant Studio website permissions are separate from canonical platform catalogue permissions.

**Still to verify before implementation:**
1. Exact existing Admin Experience migration and test project ownership for adding an Element asset kind.
2. Exact SMP role claims and production operator role mapping to be used for element authoring.
3. Public website runtime resolver and published snapshot rendering/cache boundary.
4. Whether the existing Admin Experience API/service can safely own Element operations without destabilizing existing template/theme/treatment behavior, or whether a neutral service extraction is necessary.
5. Exact static component resolver integration point in Studio preview and published runtime.

**Recommended next task:** Stage 2.11 — Element Catalogue Contract and Integration Design. Define the element-specific document schema, property schema, export identifier, compatibility model, API operation contract and tenant pinned-reference contract using the verified SaaS Management/Admin Experience boundary. Keep the runtime renderer and authorization gaps as explicit design gates.

No source, test, dependency, migration, configuration or runtime changes were made in Stage 2.10.
