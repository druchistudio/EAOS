# DruChi Elements — Stage 2.18 Implementation Execution and Verification Log

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-18  
**Version:** 1.0  
**Status:** Implementation in progress — WP-1 started; not release-ready  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Implementation authorization:** Owner instruction dated 2026-12-24  
**Governing decisions:** OR-13.1A/B, OR-13.2, OR-13.3 and OR-13.4 — approved  
**Governing specifications:** Stage 2.13, 2.15, 2.16 and 2.17

---

## 1. Authorization and working rules

The Owner authorized implementation on 2026-12-24 and directed that implementation output be produced for review before approval.

Implementation must:
- Continue on the existing `EAOS-DruChi-Studio-Stage-2` branch. Do not create a new branch.
- Preserve the approved platform/tenant database boundary.
- Reuse the existing Admin Experience catalogue in SaaSManagementDB.
- Keep canonical Element/Block definitions platform-owned and tenant placements tenant-owned.
- Preserve immutable published version and ContentRevision semantics.
- Keep multi-level nested Blocks, typed slots, exact version pins, cycle prevention and bounded expansion.
- Enforce the mandatory per-VersionId reservation/retirement serialization protocol.
- Keep tenant outbox writes atomic with tenant publication pointer changes.
- Fail closed for unresolved reservations, stale/incomplete inventory and unavailable tenant evidence.
- Avoid distributed transactions, cross-database foreign keys, arbitrary code execution, browser-supplied tenant database routing and unrelated shared EAOS UI/engine changes.

This log is the source of truth for code changes, tests, verification and outstanding work. A design document or a committed source file is not considered an implemented feature until its integration and tests are verified.

## 2. Verified repository baseline

The following source paths were inspected on the Stage 2 branch before the first implementation commits:

| Concern | Source path |
|---|---|
| Platform catalogue asset types and persistence models | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceModels.cs` |
| Catalogue validation | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` |
| Catalogue lifecycle and reference validation | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs` |
| EF catalogue store | `src/server/EAOS.Infrastructure/AdminExperience/EfAdminExperienceStore.cs` |
| SaaSManagementDB model and DbSets | `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementDbContext.cs` |
| Admin Experience EF constraints | `src/server/EAOS.Infrastructure/AdminExperience/AdminExperienceEntityConfiguration.cs` |
| SaaS Management API composition | `src/server/EAOS.SaaSManagement.Host/Program.cs` |
| Shared SaaS Management migration runner | `src/server/EAOS.Infrastructure/Database/SaaSManagementStartupMigrationRunner.cs` |
| Shared embedded migration resources | `src/server/EAOS.Infrastructure/EAOS.Infrastructure.csproj` |
| Tenant Studio revision domain | `src/server/EAOS.DruChi.Studio/Domain/ContentRevision.cs` |
| Tenant Studio publication pointer | `src/server/EAOS.DruChi.Studio/Domain/PublishedWebsiteSnapshot.cs` |
| Tenant Studio persistence | `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs` |
| Tenant Studio schema migration runner | `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantMigrationRunner.cs` |
| Tenant Studio trusted database access/publication | `src/server/EAOS.Host/PlatformFoundation/StudioTenantDatabaseAccess.cs` |
| Tenant Studio initial schema | `src/server/EAOS.DruChi.Studio/Persistence/Migrations/202612220001_InitialStudioTenantSchema.sql` |
| Public UI root exports | `src/shared/frontend/ui/src/index.ts` |
| Public Button contract | `src/shared/frontend/ui/src/button.tsx` and `button-compatibility.ts` |
| Studio application entry | `src/clients/web/druchi-studio/src/App.tsx` |
| Existing test support | `tests/server/EAOS.AppConfiguration.UnitTests/AdminExperienceTestSupport.cs` |

### 2.1 Important existing behavior

- Platform Admin Experience versions are immutable after publication and use SQL rowversion concurrency.
- The catalogue lifecycle currently persists retirement through `AdminExperienceCatalogueService.RetireOrDeprecateAsync`; it did not previously have a reference registry safety gate.
- Tenant publication currently uses a Serializable tenant transaction to update revision state and `PublishedWebsiteSnapshot`. It did not previously insert an outbox event or acquire a platform reservation.
- The tenant migration runner applies checksum-verified embedded SQL migrations with a transaction-owned SQL Server application lock. The SaaS Management database now uses a shared infrastructure migration runner, also checksum-verified and protected by a transaction-owned SQL Server application lock, invoked by both API hosts.
- The public `@eaos/ui` root export currently exposes Button, Input, DatePicker, DataTable and other controls. The presence of a root export alone does not authorize it for Studio content; every Studio export needs a typed adapter and schema allowlist.
- The Host startup migration runner applies additive migrations to SaaSManagementDB. The separate SaaSManagement Host and tenant Host deployment paths must both be considered when finalizing migration ownership and startup safety.

## 3. Work package status

| Work package | Scope | Status |
|---|---|---|
| WP-0 | Repository and contract preflight | <badge color="warning">Partially complete</badge> |
| WP-1 | Platform Element/Block catalogue and graph validation | <badge color="warning">Implementation expanded; tests added, execution pending</badge> |
| WP-2 | Tenant composition and immutable manifest | <badge color="secondary">Not started</badge> |
| WP-3 | Platform reservation and retirement serialization | <badge color="secondary">Not started</badge> |
| WP-4 | Tenant transactional outbox and event ingestion | <badge color="secondary">Not started</badge> |
| WP-5 | Authoritative reconciliation and restore safety | <badge color="secondary">Not started</badge> |
| WP-6 | Operations, security and end-to-end acceptance | <badge color="secondary">Not started</badge> |

## 4. Implemented source changes

### 4.1 Platform catalogue asset types

Updated `AdminExperienceModels.cs`:
- Added `Element` and `Block` asset type constants.
- Added `elements` and `blocks` route segment mappings.
- Updated the type list used by catalogue validation.
- Made unknown `ToSegment` values fail explicitly rather than silently mapping to Visual Treatments.

Updated `AdminExperienceEntityConfiguration.cs`:
- Extended the existing `saas.AdminExperienceAsset` type check constraint to include Element and Block.
- Preserved the existing Admin Experience tables, version immutability trigger, rowversion concurrency and ownership model.

Added additive migration `database/installation/StudioElementsCatalogueTypes.sql`:
- Requires the existing Admin Experience catalogue table.
- Replaces only `CK_AdminExperienceAsset_Type`.
- Preserves existing catalogue rows and all other constraints.

Registered the migration in:
- `src/server/EAOS.Host/EAOS.Host.csproj`
- `src/server/EAOS.Host/PlatformFoundation/SaaSManagementStartupMigrationRunner.cs`

### 4.2 Element definition validation

Updated `AdminExperienceDocumentValidator.cs`:
- Added Element schema version 1 validation.
- Requires explicit `@eaos/ui` compatibility metadata.
- Requires a restricted JSON Schema subset.
- Rejects unsupported schema keywords and open object schemas.
- Rejects unregistered export IDs.
- Initially allowlists only `eaos.ui.Button`, because its public root export and TypeScript contract were verified.
- Binds the Button property schema to a strict adapter contract: `content`, `variant`, `size`, `disabled` and `type`.
- Rejects nested slots for Button because the current adapter does not expose them.
- Retains the common executable/remote-content scan.

This is intentionally a narrow first adapter. No other public `@eaos/ui` export is implicitly approved.

### 4.3 Block definition and typed slots

Updated `AdminExperienceDocumentValidator.cs`:
- Added Block schema version 1 validation.
- Requires display metadata and structured layout tokens.
- Requires declared typed slots with allowed child types and min/max cardinality.
- Supports Element and Block child types.
- Requires each child to reference exactly one pinned `assetId` and `versionId`.
- Requires each child to reference a declared slot and obey that slot's child-type rule.
- Limits direct children to 64 and declared slots to 32.
- Rejects arbitrary properties and executable/remote content.

Updated `AdminExperienceCatalogueService.RetireOrDeprecateAsync`:
- Added a fail-closed guard that rejects retirement of Element and Block versions until the reference registry, mandatory reservations and authoritative reconciliation are active.
- Existing published Block/Element versions cannot be retired through the current unprotected lifecycle path.
- This is a temporary safety gate; WP-3/WP-5 must replace it with the approved reference-aware retirement protocol.

### 4.4 Nested Block dependency graph

Added `AdminExperienceBlockGraphValidator.cs` and integrated it into catalogue validation:
- Resolves every pinned child version under the same catalogue owner.
- Verifies exact AssetId, asset type and Published status.
- Traverses nested Block versions recursively.
- Detects direct and indirect cycles using the active traversal path.
- Allows the same Block version to appear in separate branches because it is removed from the active path after each traversal.
- Enforces default maximum depth 8, hard ceiling 16 and maximum expanded child placements 512.
- Uses generic resolution errors that do not disclose another owner's catalogue details.

The configured default is an initial implementation value and must be profiled before production. The hard ceiling and fail-closed behavior are mandatory.

### 4.5 Static Studio Button adapter

Added `src/clients/web/druchi-studio/src/elements/StudioElementRenderer.tsx`:
- Resolves only the literal `eaos.ui.Button` export.
- Maps validated data-only properties to the public Button component.
- Does not accept module paths, component names as import targets, callbacks, event handlers, HTML or executable expressions.
- Renders an explicit unsupported-export fallback.

The adapter is not yet connected to a complete public website rendering route; WP-2 must integrate it into the server-generated immutable manifest renderer.

### 4.6 Tests added

Added `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` with cases for:
- Valid Button Element contract.
- Unknown export and open property schema rejection.
- Valid typed Block slot.
- Block child type mismatch.
- Indirect Block dependency cycle rejection.
- Repeated use of one nested Block version in separate branches.
- Block retirement remains blocked until the reference-safety protocol is active.

**Execution status:** These tests have been added but have not yet been run. No build or test pass is claimed.

## 4.7 Commit and verification snapshot

Implementation commits on this branch include:
- `fb42c2ed9ec997a8fd993517cb39eac5f1e025af` — Element/Block asset type registration.
- `bc0272a918221b2d215f25ddc5bf55f593a34f11` — Element and Block document validation.
- `b6c8bedda2fb334c896c524e6aeb2686bf03d478` — typed Block slot/cardinality validation.
- `a5b8f296f6fca4d898c16149c7050d98fdcfd53f` — nested dependency graph validator.
- `a4a80352ff3baa56fbe63088091c8e7f9b92a72c` — catalogue lifecycle integration for graph validation.
- `916855836322d8abe98a4a401fbbc6f72c4b8995` — additive catalogue-type SQL migration.
- `25864923ae9ce85a5bd2b2fb2d729340d64f6a8b` — static Studio Button adapter.
- `988e327b02e11c5b97c4d749fb7301eb0cb7ef2f` — typed-slot mismatch test fixture correction.
- `4f7aa909ca0aa3993d6956a7f2e3363f1e5b10cf` — fail-closed Element/Block retirement guard.
- `b127fb9e39153b8d02c47a4d8601f06d870fa6ca` — retirement safety unit test.
- `7bfef7f6a7c2cf3a45ac57366082f5b6900c605b` — non-backtracking regex validation for Element property schemas.
- `0744e2a5b9d62445cac90ae2533130007c6bec29` — validate Block child default values against the exact pinned Element property schema.
- `f5ddd0824123ddf3f3bb8e3b0266fe07e4de30ec` — integrate pinned Element default validation into dependency graph traversal.
- `51d6bc3591c190966fe678df43e6145f9363bb2b` — add initial pinned Element default and slot cardinality tests.
- `b5167dedf8436865eae9a5c10ff0ef7070b8a95b` — expand dependency tests for valid/invalid defaults, missing/cross-owner pins, depth and slot minimum cardinality.
- `130facbc2b803571ea2332c2e8aa7e55d6000907` — add slot maximum cardinality test.

Migration/startup correction commits:
- `12e59c142a085d0199eadab5a04d67d3eec29f62` — shared migration runner moved into Infrastructure.
- `0d507734e4e6b48f050d8e522235ae13004d6846` — migration SQL resources embedded in Infrastructure.
- `289d49ebe435cbf2745faebe90ce4b55e8ef0e07` — malformed Host project resource declarations removed.
- `d6ba8b4dac170537dd43f2a3948255457d2003e8` — EAOS.Host switched to shared runner.
- `b409a1b8a4bf714a90f64002e505685c603a7e2c` — SaaSManagement.Host startup wired to shared runner.
- `d4665f2cebd2a0b360c29ae07aad446e46da7404` — duplicate Host-local runner removed.
- `97d1cdedf3e67a57606d0020b1c4c2587fd0de44` — SQL batch separator corrected.
- `3f9d44ab5405cb0824e4625b66fb77f219fffa0c` and `8f49165c67f96fba41a80fc3c9cd1a3054132535` — MSBuild project paths normalized.
- `0ed62f40d331513ee5f5a94bdfccf718ba5879af` — this execution log updated with the migration correction.

Repository comparison from baseline `b583a5561fd2eb57c60209cbf8e1e922670c9558` reports 36 commits ahead, 0 behind, with 15 files changed. This comparison includes governance documentation as well as source and test files; it is not a test result.

Verification performed:
- Re-fetched and checked the edited source files and migration resource registration.
- Confirmed the Stage 2 branch is the only branch being updated.
- Confirmed no GitHub Actions push workflow run was returned for the implementation test commit.
- Confirmed the current container does not have `dotnet`; build and test execution could not be performed here.
- Confirmed GitHub Actions returned no push workflow run and no commit status checks for WP-1 test commit `b5167dedf8436865eae9a5c10ff0ef7070b8a95b`.
- Owner reported on 2026-12-24 that the SaaS Management migrations are now applied. This is recorded as owner-reported runtime confirmation; second-startup idempotency has not been independently evidenced in the available logs.
- Source changes and test fixtures were committed and re-fetched from `EAOS-DruChi-Studio-Stage-2`.

## 5. Known limitations and corrective work

The current WP-1 implementation is not release-ready:

1. The static Button adapter exists but is not wired to a complete public renderer.
2. The Element validator currently supports only Button; other exports remain intentionally rejected.
3. Block child defaults are now validated against the exact pinned Element schema during dependency graph traversal. The schema evaluator and new cases still require an actual .NET build/test run; nested Block children reject non-empty defaults until a Block-level property contract exists.
4. Block slot validation is implemented, but the final published manifest expansion and distinct placement paths are not yet persisted.
5. The nested graph validator is integrated into the Admin Experience catalogue service, but its performance and SQL query behavior require tests and batching before production.
6. The shared startup migration runner is now invoked by both `EAOS.Host` and `EAOS.SaaSManagement.Host`. The Owner reports that migrations have now applied. Checksum-history evidence and idempotent second-startup verification remain outstanding.
7. The existing `RetireOrDeprecateAsync` lifecycle still has no reference reservation/retirement gate. Do not retire Element/Block versions as a production workflow until WP-3 is complete.
8. Tenant publication still has no server-generated normalized manifest, platform reservation, source sequence or transactional outbox. Do not claim race-safe Block publication until WP-2 through WP-5 are complete.
9. No authoritative tenant inventory, restore generation or reconciliation worker is implemented.
10. No tests/builds have been executed in the current tool environment. Run the solution/test projects in the repository environment before merging or asking for approval.

## 6. Next implementation sequence

1. Complete WP-1 with an executable build/test run, review any compiler/test failures, add remaining graph boundary tests, and verify second-startup migration idempotency from fresh host logs.
2. Complete WP-0 remaining source mapping for tenant restore/clone/decommission, service identity, migration deployment and worker hosting.
3. Implement WP-2 server-side composition resolution and immutable ContentRevision manifest persistence. Preserve legacy revisions and ensure client-supplied manifests are never trusted.
4. Implement WP-3 platform reference registry, reservation and retirement serialization using the same per-VersionId SQL Server transaction-scoped lock.
5. Integrate WP-4 tenant transactional outbox with the existing tenant pointer transaction and platform idempotent event ingestion.
6. Implement WP-5 authoritative full-state reconciliation and restore-generation invalidation.
7. Complete WP-6 security, operations, failure injection and end-to-end tests.
8. Update this log after each package with commit SHA, exact file list, tests run and test results.

## 7. Acceptance criteria before Owner approval

The Owner review package must include:
- Complete source changes, not only design documents.
- Exact migration scripts and startup/deployment ordering.
- Immutable manifest and renderer integration evidence.
- Reservation/retirement race tests proving exactly one operation wins per VersionId.
- Multi-version reservation atomicity tests.
- Tenant pointer/outbox atomicity tests.
- Idempotent duplicate and out-of-order event tests.
- Reconciliation, tenant outage, restore and clone tests.
- Fail-closed retirement tests for stale, missing, incomplete and conflicting inventory.
- Cross-tenant isolation and service authentication tests.
- Actual build/test output from the supported repository environment.
- A clear list of files changed and any remaining limitations.

No production rollout is authorized by this execution log. Owner approval follows review of the implementation output and verification evidence.

---

**Stage 2.18 current outcome:** WP-1 implementation includes platform Element/Block asset types, schema validation, typed Block slots, nested dependency graph validation, pinned Element child-default validation, a static Button adapter and expanded unit tests. WP-1 remains open pending executable .NET verification and second-startup migration evidence; WP-2 through WP-6 remain outstanding.




## 4.8 EF Core pending-model-changes correction (2026-12-24)

The uploaded `eaos-host-error.log` showed that `SaaSManagementDbContext.Database.MigrateAsync()` stopped with `PendingModelChangesWarning`. Source inspection identified the exact model/snapshot drift:

- `src/server/EAOS.Infrastructure/AdminExperience/AdminExperienceEntityConfiguration.cs` already defines `CK_AdminExperienceAsset_Type` with `Template`, `Theme`, `VisualTreatment`, `Element` and `Block`.
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/SaaSManagementDbContextModelSnapshot.cs` still described the constraint with only `Template`, `Theme` and `VisualTreatment`.

Correction applied: updated the model snapshot constraint to include `Element` and `Block`, matching the current EF model. The historical `InitialEaosCore` migration and its designer were deliberately left unchanged. The additive checksum-verified SQL migration `202612240001_StudioElementsCatalogueTypes` remains the database schema change that replaces the existing SQL check constraint after the EF-owned base schema is applied. This avoids rewriting historical migrations or asking EF to apply the same database constraint change twice.

**Verification status:** Source-level comparison confirms the identified constraint now matches between the current EF configuration and the model snapshot. Build, `HasPendingModelChanges()` execution, SQL Server migration execution and second-startup idempotency have not yet been run in this environment. Do not treat this correction as runtime-verified until the host is restarted and fresh logs confirm both EF and custom SQL migration completion.

## 4.9 WP-1 completion slice — pinned Element defaults and slot/graph tests (2026-12-24)

**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Implementation commits:**

| Commit | Files | Change |
|---|---|---|
| `0744e2a5b9d62445cac90ae2533130007c6bec29` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` | Added restricted schema-based validation for Element child defaults. |
| `f5ddd0824123ddf3f3bb8e3b0266fe07e4de30ec` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs` | Validate defaults after resolving the exact published Element pin; reject non-empty defaults on nested Blocks. |
| `51d6bc3591c190966fe678df43e6145f9363bb2b` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Added default-value type/unknown-property and slot-minimum cases. |
| `b5167dedf8436865eae9a5c10ff0ef7070b8a95b` | Same test file | Added valid defaults, missing/cross-owner pins and configured depth tests; made the minimum-cardinality fixture deterministic. |
| `130facbc2b803571ea2332c2e8aa7e55d6000907` | Same test file | Added maximum slot cardinality coverage. |
| `a7206e40173b4f02e6fd58dff832b1616647fb39` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs` | Cache owner-scoped asset lists per child type during graph traversal, avoiding repeated full asset-list queries for each pinned version. |
| `425a14c6c8933c1553da1b68bb39e467635b7a7f` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Add a lookup-count test proving one owner-scoped asset-list query per child type for multiple distinct pinned Element versions. |
| `1c5239d6325b7741fd8b5b97d62f11cd83b54c01` | Same test file | Add coverage rejecting a dependency whose exact pinned version is not Published. |

**Tests added, not yet executed:**
- Valid and invalid Element child defaults against the exact pinned schema.
- Unknown property default rejected.
- Missing, cross-owner and non-published pinned dependencies rejected.
- Configured nesting-depth limit enforced.
- Slot minimum and maximum cardinality rejected.
- Owner-scoped asset list is cached per child type during graph traversal; a test asserts bounded list queries across distinct pinned Element versions.
- Existing cycle, repeated-branch, typed-child and retirement-guard cases retained.

**Actual test/build results:** Not run. `dotnet` is not installed in the available execution container. GitHub Actions returned no workflow run and no commit status checks for the latest test commit. Therefore the test count is not represented as passed, and no build success is claimed.

**Migration runtime note:** The Owner reported that migrations have now applied. The log distinguishes that confirmation from independent verification of checksum-history contents and second-startup idempotency.

**Current WP-1 state:** Implementation is more complete, but WP-1 remains open pending a supported .NET build/test run, any resulting corrections, and second-startup migration evidence.

## 4.10 WP-1 verification review and validator gap closure (2026-12-24)

A second source review compared the implemented validators and graph traversal with the Stage 2.14 Element/Block contract. It identified several omissions that were not covered by the earlier test set. The following corrective changes were committed on `EAOS-DruChi-Studio-Stage-2`:

| Commit | File(s) | Change |
|---|---|---|
| `e8d078d6937a4fcc6a6222c7b24c871a47d10b34` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` | Added recursive duplicate JSON-property detection; required-property null override rejection; unique enum and required-name validation; required-name declaration checks; inverted string/array/numeric bound rejection; lowercase slot IDs; unique child order and the defined 0–100000 order range. |
| `8c54b18925a614babf6b01bd63ad6d16da2735e1` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Added regression tests for duplicate JSON keys, duplicate/out-of-range child order, uppercase slot IDs, required null defaults, duplicate enums and inverted bounds. |
| `1127a0d894857a498ac474723241ae9a45bb6e74` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs` | Added pinned dependency checksum verification, asset schema/runtime compatibility checks, and duplicate-property checks for immutable dependency documents. |
| `6cbd224446424322f0b8e091a01d08f4a3a18622` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs` | Added root immutable document checksum verification during catalogue validation. |
| `8a0f556b8f36c1fb56ffe206feb0861d5382fc82` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Added dependency checksum mismatch, runtime incompatibility and duplicate-key dependency tests; fake published versions receive canonical checksums unless a test explicitly supplies a mismatch. |
| `1d6865d23b0ca6246fd0946ef4d7d80b92de6f1a` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` | Added validation of schema-declared default values, duplicate required names and required names that do not exist in the declared property set. |
| `f1d0355b3487cd21446e9aef74110f7194b5dc2d` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Added regression tests for invalid schema defaults and undeclared required properties. |
| `e395510a4190ff5566b36fbaf20246c2469723b0` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs` | Made the 512-placement expansion ceiling global and strict; traversal stops at the first over-limit placement. |
| `7d699a37ffa6152477a9dd08c8e55fd4b879a760` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Added a nested/repeated-branch graph test proving the expansion ceiling emits one error and stops traversal. |
| `a4bfc81920207f5a841b7f11db58199d6c55b611` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs` | Reject duplicate JSON object keys before JsonNode normalization and enforce the 262,144-byte limit using UTF-8 byte count. |
| `860bd0a8fdf449a376f45abec227338330648cb9` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` | Short-circuit semantic validation when duplicate object keys are detected. |
| `e9c8929c5125c679298c2b9e7a139c5eba514290` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs` | Reject duplicate-key immutable dependency documents before defaults validation or nested traversal. |
| `91de6533117209902ec1afe53756f5d2f790d4de` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs` | Enforce the documented maximum JSON parser depth of 48 during normalization. |
| `f66965b53c6b953891cf69bd7ef95f6c9bb8ef08` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceDocumentValidator.cs` | Added a deterministic helper that sorts Block children by their explicit order while preserving stable input order for malformed ties. |
| `d54a2d871ea316ca39cb98799f8f8f980fb83235` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceCatalogueService.cs` | Normalize Block child arrays by order before canonical JSON serialization and checksum generation. |
| `43e44c7115a7befdb6ede31a3fa6dc23f8f4f5d8` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Added deterministic child-order normalization coverage. |
| `35002755c29189944c1712ebf17fb90f01e8e362` | Same test file | Corrected the 64-child nested expansion fixture to use unique ascending child orders and explicit JsonValue construction. |

**Static verification performed:**
- Re-fetched the changed source and test files from the target branch after the commits.
- Confirmed the graph validator resolves child versions through the requested owner scope and rejects missing, wrong-type, non-Published, checksum-mismatched and runtime/schema-incompatible pins.
- Confirmed Block traversal retains active-path cycle detection, allows repeated Block versions in separate branches, applies the configured nesting limit and now stops globally at the 512-placement expansion ceiling.
- Confirmed slot cardinality is enforced by the structural validator; child order is unique, bounded, and sorted before canonical serialization/checksum generation.
- Confirmed the catalogue service rejects duplicate JSON keys before normalization, short-circuits ambiguous documents before semantic validation, enforces the UTF-8 byte-size and JSON-depth limits, and validates root/child dependency checksums.

**Execution status:** No .NET build or test run is claimed. The current execution container has no `dotnet` executable. GitHub Actions returned no push workflow run and no commit status checks for the latest WP-1 commits; the available startup-migration workflow is branch-filtered and does not run for this Stage 2 branch. The focused `StudioElementBlockValidatorTests` class now contains 30 test methods, including the new regression cases; they are added but unexecuted. The Owner's earlier report that the preceding commit was working is retained as user-reported runtime evidence and is not treated as verification of these later commits.

**Migration status:** The Owner previously reported that the migrations applied. No new startup logs were supplied during this review, so second-startup idempotency and checksum-history verification remain outstanding.

**Current WP-1 state:** The source-level gaps found in this review have been corrected and regression tests have been added. WP-1 remains open pending an actual .NET 10 restore/build/test run, correction of any failures, and evidence from a second host startup showing migration idempotency. Do not start WP-2 until those WP-1 execution gates are closed.


## 4.11 First executable WP-1 test run and immediate corrections (2026-12-24)

**Execution environment:** Owner's Windows repository checkout; Release configuration; no-build/no-restore test run against the solution build output.

Command:
`dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --no-build --no-restore --configuration Release`

**Observed result:** 208 total, 197 passed, 11 failed, 0 skipped. The failures were confined to `StudioElementBlockValidatorTests`. The test output showed that Element child dependencies were not being traversed: dependency issue collections were empty, and the owner-scoped asset-list lookup count was zero. The nested expansion-limit test also failed because its nested Element placements were skipped. One structural validator test's fixture did not actually change `additionalProperties`, because its string replacement omitted the whitespace present in the JSON fixture.

**Root cause confirmed by source inspection:** In `AdminExperienceBlockGraphValidator.VisitBlockAsync`, the second `TryGetProperty("block", out reference)` overwrote the `reference` out variable with a default JsonElement when the child was an Element. Consequently, Element pins were silently skipped before resolution, checksum, compatibility, defaults or owner-scoped asset-list validation. Block pins were not affected by that overwrite. This was an implementation defect, not merely an outdated expectation.

**Corrections committed:**

| Commit | File | Change |
|---|---|---|
| `6ac26d46bd033f4e9a44a72d217ab4fe1aeeaac1` | `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs` | Preserve separate Element and Block JsonElement references; enforce the exactly-one-reference check; pass the matching reference to the shared pin-resolution path. This restores traversal and validation of Element children. |
| `f721bca5433eb681b423e355089ad96dfad32c21` | `tests/server/EAOS.AppConfiguration.UnitTests/StudioElementBlockValidatorTests.cs` | Correct the open-object-schema fixture replacement to match the actual whitespace in the JSON source, so the test changes `additionalProperties: false` to `true` and exercises the intended rejection. |

**Verification status after correction:** Both commits were accepted by GitHub on `EAOS-DruChi-Studio-Stage-2`. The test suite has not yet been rerun against these commits. Do not treat the corrections as passing until the Owner runs the focused test command again and supplies its output. The Host and Studio test projects also remain unverified in this execution cycle.

**Current WP-1 state:** Open. Release solution build succeeded in the Owner's environment (62.4 seconds, 10 warnings, 0 errors). The first focused test execution failed as recorded above. The graph traversal defect and fixture defect have been corrected in source; regression verification remains outstanding. Second-host-startup migration idempotency evidence also remains outstanding.


## 4.12 Release build compiler correction (2026-12-24)

The Owner ran `dotnet build EAOS.sln --no-restore --configuration Release` after the Element traversal correction. The build exposed three compiler errors in `AdminExperienceBlockGraphValidator.cs`:
- Two remaining references to the removed local name `isBlock`.
- A definite-assignment error for `blockDefaults` in the compound `else if` expression.

Correction committed:
- `b7a24395c1f5d3a245a776bbe9b55530356edc2b` — `src/server/EAOS.SaaSManagement/AdminExperience/AdminExperienceBlockGraphValidator.cs`.
- The nested Block-default check now uses `hasBlock` and a separate guarded block; Block traversal also checks `hasBlock`. This removes stale identifiers and makes the out-variable assignment explicit.

The supplied build output also confirms that `EAOS.DruChi.Studio` and `EAOS.DruChi.Studio.Tests` compiled successfully in that run; the overall solution build failed because `EAOS.SaaSManagement` did not compile. Two unrelated xUnit analyzer warnings were reported in PluginInstallation tests.

**Verification status:** The compiler correction is committed but has not yet been rebuilt. No test pass is claimed. Next gate is a fresh Release solution build, followed by the focused AppConfiguration test run and then Host/Studio tests.


## 4.13 SaaS Management startup migration checksum integration coverage (2026-12-24)

The actual repository test layout was inspected on `EAOS-DruChi-Studio-Stage-2`. There is no `tests/server/EAOS.Infrastructure.Tests` project. The existing SQL-backed host integration tests and isolated database lifecycle helpers are in `tests/server/EAOS.Host.Tests`; the Stage 2 Element/Block validator unit tests are in `tests/server/EAOS.AppConfiguration.UnitTests`.

Added:
- Commit `4da3d7cbc35b25a0bbba56109ab74912f1f2d265` — `tests/server/EAOS.Host.Tests/SaaSManagementStartupMigrationRunnerTests.cs`.
- The SQL integration test provisions an owned isolated test database using the existing `IntegrationTestDatabases` / `TenantSqlDatabase` pattern.
- It runs the startup migration runner, checks that the Studio Elements migration has a persisted 64-character lowercase hexadecimal SHA-256 checksum, runs the runner a second time to exercise the already-applied path, corrupts the stored checksum, and asserts that the next startup fails with the migration-specific checksum mismatch exception.
- The test uses the existing `EAOS_SKIP_SQL_INTEGRATION_TEST_BOOTSTRAP` opt-out and drops its isolated database in a `finally` block.

**Verification status:** The new test source was committed and its commit diff was inspected. No .NET build or test execution is claimed. The GitHub Actions workflow runs queried for this commit returned no push runs; the existing startup-migration workflow is branch-filtered and does not automatically run on `EAOS-DruChi-Studio-Stage-2`. The new integration test therefore remains unexecuted and must be run in an environment with the repository's configured SQL Server test prerequisites.

**Checksum-ordering note:** The current runner applies pending EF Core migrations before it enters the custom SQL migration lock and checksum loop. The checksum mismatch still fails startup, but a pending EF migration could already have been applied before that mismatch is detected. This ordering concern is not changed in this step; it requires a separately designed preflight that preserves fresh-database behavior and migration concurrency safety.


## 4.14 Checksum preflight moved ahead of EF Core migrations (2026-12-24)

Implemented the startup ordering correction.

Commits:
- `3dcc4842704b71dfc4c28605aca60114350f1106` — `src/server/EAOS.Infrastructure/Database/SaaSManagementStartupMigrationRunner.cs`.
- `24f271e8b7170ccc1b0167403cd59679670a2a4a` — `tests/server/EAOS.Host.Tests/SaaSManagementStartupMigrationRunnerTests.cs`.

The runner now:
1. Opens one SQL connection and acquires the existing schema-migration application lock with session ownership.
2. Ensures the custom migration history table exists.
3. Verifies every already-recorded custom migration checksum against the embedded SQL resource before invoking EF Core.
4. Runs EF Core migrations while retaining the same session-owned lock, preventing another host from changing custom migration history between preflight and application.
5. Applies pending embedded SQL migrations in a transaction and releases the application lock in a `finally` block. Closing the connection remains the fallback lock-release mechanism.

The integration test now also simulates a pending EF migration by removing the `InitialEaosCore` row from `dbo.__EFMigrationsHistory`, corrupts the applied custom migration checksum, and asserts that startup fails while the EF migration history row remains absent. This specifically proves that checksum rejection occurs before EF migration execution, rather than merely proving a mismatch exception after EF has already run.

**Verification status:** Source commits and diffs are recorded. No .NET build or SQL integration test execution is claimed in this environment. Run the Release solution build and the Host test project with SQL integration prerequisites to verify compile-time and runtime behavior. WP-1 remains open until these checks pass.

### Follow-up correction — SaaS EF migration-history table in integration test

- Owner execution output confirmed the Release solution build succeeded (10 warnings, 0 errors), while the new startup migration-runner integration test failed because its test SQL referenced `dbo.__EFMigrationsHistory`.
- Root cause: `SaaSManagementDbContext` explicitly configures EF Core history as `saas.__SaaSManagementMigrations` via `MigrationsHistoryTable` and `Schema`. The test had incorrectly assumed EF Core's default table and schema.
- Corrected both the simulated pending-migration DELETE and the post-failure verification query to target `[saas].[__SaaSManagementMigrations]`.
- Commit: `35ea741f093a8ce136f29fe1003231386cbc995a`.
- The corrected SQL integration test has not yet been rerun; runtime verification remains pending.
- The Commerce-named abandoned database cleanup line in the Host test output is from the shared `EAOS.Host.Tests` integration-test database cleanup infrastructure. The new migration-runner test itself provisions a separate database named with a `Control` suffix and exercises the SaaS Management startup runner; it does not provision a Commerce database.

### Final verification — startup migration checksum integration test (2026-12-24)

The Owner reran the Host test project **without** `--no-build`, ensuring the corrected test source was compiled into the executed assembly:

```powershell
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --no-restore --configuration Release
```

Result supplied by the Owner:
- Build succeeded in 247.0 seconds.
- 124 tests passed; 0 failed; 0 skipped.
- The startup migration runner checksum integration test passed with the corrected SaaS EF history table reference.
- The earlier failure using `dbo.__EFMigrationsHistory` came from executing the stale test binary with `--no-build`; it was not evidence that the source correction was ineffective.

**WP-1 verification gate:** The Owner-supplied Release solution build and Host test results now establish successful compilation and Host integration-test execution for this verification cycle. The previously recorded AppConfiguration (208), Host (123), and Studio (22) results also remain available from the earlier supplied test run. No claim is made here that every test project in the full solution was rerun in this latest 124-test command.

## 4.15 WP-2.1 — Tenant composition contract and immutable snapshot foundation (2026-12-24)

Implementation started on the existing `EAOS-DruChi-Studio-Stage-2` branch. No new branch was created.

### Changes committed

| Commit | File | Change |
|---|---|---|
| `b7907dd858c36f8ba69bd1d904b299174fd827d7` | `src/server/EAOS.DruChi.Studio/Domain/StudioCompositionDocument.cs` | Added the v1 Section composition parser and tenant Block placement contract. It distinguishes legacy payloads (no marker) from v1 composition, rejects unsupported schema versions, unknown/duplicate JSON properties, invalid/empty GUID pins, negative order, duplicate instance IDs/order, invalid visibility, excessive payload size, excessive placement count and JSON depth. Canonical placement ordering is sortOrder then instanceId. The contract stores only Block placement pins and permitted slot override JSON; it does not duplicate canonical child definitions. |
| `652a5933d9207198f6f9a17bfc83f4a4ed452292` | `src/server/EAOS.DruChi.Studio/Domain/StudioManifestCanonicalizer.cs` | Added deterministic JSON canonicalization (ordinal object-key order, preserved normalized array order) and SHA-256 manifest checksum calculation excluding non-semantic generatedAtUtc and the checksum field. |
| `5d873aff4ec600cde859d94ad1104cf2d47c1dfe` | `tests/server/EAOS.DruChi.Studio.Tests/StudioCompositionAndManifestTests.cs` | Added initial tests for legacy payload routing, v1 ordering, unsupported schema, unknown fields, duplicate IDs, duplicate JSON keys, canonicalization and timestamp-independent checksum. |
| `777179dd23a3a65329ea8448628ddd18e69b10ce` | `src/server/EAOS.DruChi.Studio/Domain/WebsiteContent.cs` | Section domain creation now validates marked composition while preserving legacy Section JSON on the legacy path. |
| `4de7395d327f661cf3fe2c0e716936dac9501c7e` | `src/server/EAOS.DruChi.Studio/Domain/StudioRevisionSnapshot.cs` | Added an immutable revision snapshot envelope embedding tenant content, the render manifest and its computed checksum. |
| `222313cc1f19ac0c40cf4ef4633b837f1dca0b16` | `src/server/EAOS.DruChi.Studio/Domain/ContentRevision.cs` | Added `ContentRevision.CreatePrepared` to construct a revision from content plus a trusted server-generated manifest. Existing legacy revision creation/restore remains available. |
| `b1d68ef82d28c01985abcaa02c83ba6ac62b02d6` | `tests/server/EAOS.DruChi.Studio.Tests/StudioCompositionAndManifestTests.cs` | Added Section-domain compatibility and prepared revision envelope/checksum tests. |

### Scope and remaining WP-2 work

This is the first WP-2 implementation slice, not completion of WP-2. The following are still required before WP-2 exit:
- Implement the server-side catalogue version reader and recursive composition resolver against the existing Admin Experience catalogue, including exact AssetId/VersionId/type/status/checksum/scope/runtime validation.
- Validate tenant slot overrides against exact pinned Element property schemas and reject any attempt to rewire canonical pins.
- Generate the complete recursive data-only render tree and deduplicated transitive dependency closure, with deterministic instance paths, cycle detection and bounded expansion.
- Integrate revision preparation into the trusted Host tenant database access path. Remove trust in the current client-supplied `SnapshotJson` as an authoritative publication snapshot; the client must not supply the manifest.
- Persist the prepared snapshot and prove immutable revision behavior; preserve existing published snapshots and legacy rendering.
- Add resolver, persistence, tenant-isolation and public-renderer snapshot-only tests.

No platform reference reservations or tenant outbox are implemented in WP-2; those remain WP-3/WP-4 and are mandatory before activating a new publication that changes canonical dependencies.

**Verification:** Source commits were accepted on the target branch. No .NET build or tests have yet been run for these WP-2 commits. Do not treat this slice as compiled or runtime-verified until the Owner runs the Release build and Studio test project. The current branch head after the above source/test commits is `b1d68ef82d28c01985abcaa02c83ba6ac62b02d6` before this log update.

### WP-2.1 follow-on — prepared revision persistence and strict manifest JSON (2026-12-24)

Additional commits:

| Commit | File | Change |
|---|---|---|
| `1b961afa637151f2b7d104c2d986cadb1aefef83` | `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs` | Added `CreatePreparedRevision`, which creates the revision and embeds the server-generated manifest snapshot within the existing Serializable tenant transaction and existing ContentRevision table. |
| `fde5b7593ee779316e8c89fad382ada16ff7f3ef` | `src/server/EAOS.DruChi.Studio/Domain/StudioManifestCanonicalizer.cs` | Added 2 MB manifest bound, parser depth bound 48 and recursive duplicate-object-key rejection before canonicalization. |
| `9a7dc8e1d0e29da65853d458963c3d507592f6bd` | `src/server/EAOS.DruChi.Studio/Domain/StudioRevisionSnapshot.cs` | Routes both content and manifest through strict canonical JSON validation before embedding; rejects ambiguous duplicate-key input. |
| `c868a31d253374df20e9cdd1b0b55dc6dcff566e` | `src/server/EAOS.DruChi.Studio/Domain/StudioManifestCanonicalizer.cs` | Ensures the public checksum function also applies strict canonical JSON validation. |
| `e6c596ee153065f253dc8c7112dd8fac634fcac3` | `tests/server/EAOS.DruChi.Studio.Tests/StudioCompositionAndManifestTests.cs` | Added duplicate manifest key rejection coverage. |

The tenant prepared-revision persistence path is now available as a store primitive, but the trusted Host orchestration has not yet been switched to it. The current revision-create HTTP request still accepts a snapshot JSON field; this remains an explicit security/integration gap and must be removed from the authoritative path before WP-2 can exit. The server-side catalogue resolver, recursive manifest builder, property override validation, full dependency closure and public snapshot-only rendering path also remain outstanding.

**Verification status:** No build/test execution has been performed for WP-2 commits. Owner must run the Release solution build and `EAOS.DruChi.Studio.Tests` after the current source batch. The latest source/test commit before this log update is `e6c596ee153065f253dc8c7112dd8fac634fcac3`.

### WP-2.1 verification evidence supplied by Owner (2026-12-24)

Owner reports that the Release solution build succeeded and the following command completed successfully:

```powershell
dotnet test tests/server/EAOS.DruChi.Studio.Tests/EAOS.DruChi.Studio.Tests.csproj --no-restore --configuration Release
```

Reported result: **33 passed, 0 failed, 0 skipped**; Studio test assembly and its referenced projects built successfully. This is Owner-provided local execution evidence; it has not been independently reproduced in this environment. WP-2.1 foundation test gate is therefore marked passed based on the supplied output. WP-2 overall remains in progress.

## 4.16 WP-2.2 — Recursive catalogue resolution and server-generated revision content (2026-12-24)

### Implemented source changes

| Commit | File | Change |
|---|---|---|
| `74fb68bf1de8dffe057f09cab322823369ad5f46` | `src/server/EAOS.DruChi.Studio/Domain/StudioCompositionResolver.cs` | Added the server-side recursive resolver contract and deterministic render manifest builder. It resolves exact AssetId/VersionId/type pins through a trusted catalogue source, enforces Published state/runtime compatibility, typed slots and cardinality, validates Element override property allowlists/types/enums/constants, detects ancestor cycles, preserves repeated independent branches, applies depth and 512-node expansion bounds, and emits a deduplicated sorted dependency closure. Legacy sections are preserved as legacy content in the manifest. |
| `45610fcdabd6cc5c8f3f3a2f1d56a48e8cd41ea3` | `src/server/EAOS.Host/PlatformFoundation/SqlStudioCatalogueVersionSource.cs` | Added a read-only Host adapter to SaaSManagementDB. It derives owner as platform (not request-controlled), checks exact asset/version/type, Published state, application/tenant publication scope, recomputes catalogue document checksum, and invokes the existing Admin Experience Block dependency graph validator before returning a pin. |
| `26822dd044c0d3cd49b724deec1d9f5c2aeccd37` | `src/server/EAOS.DruChi.Studio/Domain/StudioCompositionResolver.cs` | Added deterministic nested placement paths and direct/indirect ancestor cycle rejection while preserving repeated pins in separate branches. |
| `d95d68a82e1631ccdd25b4ee20490a657a368aa1` | `src/server/EAOS.Host/Program.cs` | Registered the catalogue source and composition resolver in Host DI. |
| `f88d11cc865e136394db45ecf26c562c78216af7` | `src/server/EAOS.Host/PlatformFoundation/StudioTenantDatabaseAccess.cs` | Added prepared revision orchestration. It reads the page and sections from the authorized tenant database, resolves the manifest from those persisted sections, constructs the content snapshot server-side, and persists the immutable combined snapshot. |
| `0fa79701f3dbce6c4a624d6682b2a5b88cfaf382` | `src/server/EAOS.Host/PlatformFoundation/StudioEndpoints.cs` | Revision-create endpoint no longer accepts a client-authored `SnapshotJson`; it invokes the server-generated prepared revision path. |
| `e7efeb9aeaa1a5b47d6fa799365027d979aef08b` | `src/server/EAOS.Host/PlatformFoundation/SqlStudioCatalogueVersionSource.cs` | Corrected the SaaS connection namespace import. |
| `f402a3ff4c80d0c5d86d5f8254750219b058de56` | `tests/server/EAOS.DruChi.Studio.Tests/StudioCompositionResolverTests.cs` | Added tests for exact pins, recursive Element expansion, deterministic repeated placements, missing/non-published pins, cycle rejection, unknown override property rejection, slot cardinality and legacy section preservation. |
| `23a3bbd114ccaa1c7127c9682b12483ef59e8fd3` | `tests/server/EAOS.DruChi.Studio.Tests/StudioCompositionResolverTests.cs` | Corrected the slot minimum-cardinality regression fixture. |
| `7fd250d17227afcdb37f1720e7611302010c2116` | `src/server/EAOS.Host/Program.cs` | Added the Studio domain resolver namespace import. |
| `283b9d3b0094b189b743a44877f64207711f1b92` | `src/server/EAOS.Host/PlatformFoundation/SqlStudioCatalogueVersionSource.cs` | Enforced the existing platform Block graph validator at the catalogue read boundary. |

### Security and compatibility behavior

- The tenant revision API no longer accepts an authoritative snapshot from the client. Content and manifest are generated from current tenant page/section rows after Host authorization resolves the tenant DB.
- Canonical Block and Element definitions remain in SaaSManagementDB. Tenant storage retains placements and permitted overrides only.
- Exact immutable dependency pins are checked against the platform owner, version, type, Published state, publication scope, runtime range and stored document checksum.
- A new revision includes a normalized manifest and complete transitive dependency closure. Existing legacy Section JSON remains readable and is represented without rewriting its content.
- This does not activate the new revision for public rendering or publish it. Publication reservation/outbox remains WP-3/WP-4, and the public renderer snapshot-only integration still requires its own tests/review.

### Verification status

Owner-provided Release build and 33/33 Studio tests passed for WP-2.1 before this WP-2.2 batch. The WP-2.2 commits have **not yet been built or tested**. The latest source/test commit before this log update is `283b9d3b0094b189b743a44877f64207711f1b92`. WP-2 remains in progress.

WP-2.2 test-fixture correction: commit `c8450c3bd350f0c338436df5d06eb969de904b16` corrects the JSON whitespace match in the unknown Element property regression test so the fixture actually supplies an undeclared property. This batch remains unverified until Owner runs the Release build and Studio tests.

**Current Stage 2 branch head after WP-2.2 log updates:** `bdfba0a09927cafff9106bc14e3b3b4ef3783ae9`.


## 4.17 WP-2.3 — Immutable published render document verification (2026-12-24)

### Implemented source changes

| Commit | File | Change |
|---|---|---|
| `99c8524a37d273efa23d58539de56b8e1ba2f60d` | `src/server/EAOS.DruChi.Studio/Domain/StudioPublishedRenderDocument.cs` | Added a strict parser for immutable published revision envelopes. It validates snapshot and manifest schema versions, requires content and render-manifest objects, checks the manifest checksum format and verifies the checksum using fixed-time comparison, and requires the normalized sections/dependencies arrays. It performs no catalogue lookup, so a consumer can render solely from the exact dependency closure pinned in the published revision. |
| `84cd5011f1ab6c522fcffd07544cf7282cf0b3d3` | `src/server/EAOS.DruChi.Studio/Domain/StudioPublishedRenderDocument.cs` | Added the cryptography namespace required for fixed-time checksum comparison. |
| `5360dd7959a984b4feb8817ff0a88d35563a0428` | `tests/server/EAOS.DruChi.Studio.Tests/StudioCompositionAndManifestTests.cs` | Added tests for valid immutable render documents, tampered manifest rejection, unsupported snapshot schema and missing manifest arrays. |

### Scope and limitations

- This is the immutable render-document verification boundary, not a complete public HTTP renderer.
- Public host/domain resolution, published-pointer lookup, and tenant-safe public route integration remain outstanding. No public endpoint has been added in this work package.
- The parser verifies the snapshot envelope and manifest checksum; it does not execute templates, HTML, scripts, or other code from catalogue content.
- WP-3/WP-4 publication reference reservations and outbox/reconciliation remain prerequisites before activating newly referenced dependencies for production publication.

### Verification status

Owner supplied a successful Release build and Studio test output immediately before this WP-2.3 change: **40 passed, 0 failed, 0 skipped**. That output verifies the preceding WP-2.2 source state, not the new WP-2.3 parser/tests. The WP-2.3 changes are committed but still require a fresh Release build and Studio test run.

**Current Stage 2 branch head after WP-2.3 source/test changes:** `5360dd7959a984b4feb8817ff0a88d35563a0428`.


### WP-2.3 published-pointer persistence read

| Commit | File | Change |
|---|---|---|
| `5e9ffa2359489ba6746333fb355d43a11262b26e` | `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs` | Added `GetPublishedRenderDocument`. It joins the page's current `PublishedWebsiteSnapshot` pointer to the exact revision ID, website, page and revision number, requires the revision state to be Published, then parses and verifies the immutable snapshot. It does not select latest Draft/Approved revisions and does not query the live catalogue. |

This is a tenant-store read primitive only. Public hostname-to-instance resolution and Host endpoint orchestration remain outside this commit and are not claimed as implemented.

**Current Stage 2 branch head after WP-2.3 persistence read:** `5e9ffa2359489ba6746333fb355d43a11262b26e`.


## 4.18 Owner verification evidence — WP-2.3 and startup migration preflight (2026-12-24)

Owner supplied local Release execution output for the latest Stage 2 source state:

| Command | Result |
|---|---|
| `dotnet build EAOS.sln --no-restore --configuration Release` | Succeeded (Owner reports build success). |
| `dotnet test tests/server/EAOS.DruChi.Studio.Tests/EAOS.DruChi.Studio.Tests.csproj --no-restore --configuration Release` | **44 passed, 0 failed, 0 skipped**. |
| `dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --no-restore --configuration Release --filter "FullyQualifiedName~SaaSManagementStartupMigrationRunnerTests"` | **1 passed, 0 failed, 0 skipped**. |

The Host test exercised isolated SQL test databases and passed the startup migration runner checksum/preflight integration test. The Host test build reported four warnings: one unused local in `PluginInstallationEndpoints.cs` and three xUnit2031 analyzer warnings in `PluginMetadataRepositoryTests.cs`. No errors were reported. These warnings are outside the WP-2.3 files and do not invalidate the passing tests.

**Verification status:** WP-2.3 parser and published-pointer persistence changes are now covered by Owner-provided successful Release build and Studio tests. The startup migration checksum-preflight integration test is also verified by the supplied Host test run. This evidence does not establish public HTTP renderer or public hostname resolution completion.

## Public tenant website rendering — Owner verification (2026-12-24)

Public rendering implementation committed on the Stage 2 branch:
- `6f6c941c5f9e451ae1e9438c769609862f1edace` — public tenant host resolution through the existing EAOS host resolver.
- `19804cc2a1ea58931e34681e00ee85756b62e20` — trusted public tenant database scope.
- `b987a587f5e95ce0aa7bd5bcc0075e6a5f2c6680` — published page lookup by verified host and slug, following the publication pointer and validating the immutable render document.
- `4b747e93b10168ec9046fbdf92d31a093548f93c` — public read boundary in Studio tenant database access.
- `243b92d742b83819048a9209c2d80824fec18332` — anonymous public endpoint at `/api/v1/public/studio/pages/{**slug}`.

Owner-provided local verification after these changes:
- `dotnet build EAOS.sln --no-restore --configuration Release`: succeeded.
- `EAOS.DruChi.Studio.Tests`: 44 passed, 0 failed, 0 skipped.
- `EAOS.Host.Tests`: 124 passed, 0 failed, 0 skipped.
- Host build completed with 4 warnings; no build errors were reported.
- Reported durations: Studio tests 1.3s; Host tests 130.0s; Host build 143.1s.

Verification scope: these results establish solution build and the two supplied test-suite runs. They do not yet establish live HTTP behavior against verified tenant subdomains/custom domains. Dedicated public-render endpoint integration tests and root-page slug behavior remain follow-up verification items.


## Public-render hardening follow-up (2026-12-24)

The first public-render slice exposed two request-boundary issues that were corrected:

| Commit | File | Change |
|---|---|---|
| `b69b81eb40dcbceab956af02732f5a6b2857c5a7` | `src/server/EAOS.Host/PlatformFoundation/StudioTenantDatabaseAccess.cs` | Public page paths now pass through the domain's canonical `WebsitePage.NormalizeSlug` validator. Invalid paths are translated to a controlled HTTP 400 `invalid-page-slug` response rather than being accepted by a looser 300-character path check or surfacing a domain exception as an unhandled server error. This also aligns the public route with the persisted slug contract (maximum 180 characters, normalized lowercase path segments). |
| `224730bc2677e7abcf20bd0e77b86e4308ff7444` | `src/server/EAOS.Host/PlatformFoundation/StudioEndpoints.cs` | Public published-page responses now use `Cache-Control: public, no-cache, max-age=0, must-revalidate`. A publication-pointer change therefore requires revalidation rather than allowing the prior fixed 60-second browser / 300-second shared-cache freshness window to serve a stale page. |

**Not yet resolved:** the root URL `/` has no established homepage selection contract in the current `WebsitePage` domain model; an empty slug is intentionally invalid. No implicit `home` or `index` convention has been introduced. Also, verified custom-domain alias behavior versus `Website.PrimaryHost` still needs confirmation from the domain-registration lifecycle before changing the public lookup predicate.

**Verification:** these two source commits have not yet been built or tested. Public HTTP integration coverage remains outstanding, including verified platform subdomain, verified custom domain, unverified host rejection, draft isolation, publication-pointer selection, and checksum-tamper rejection.


### Verified custom-domain alias resolution (2026-12-24)

| Commit | File | Change |
|---|---|---|
| `d5bdd36dde9067ca513ae7ce9965f80d701afb39` | `src/server/EAOS.DruChi.Studio/Persistence/StudioTenantStore.cs` | Public lookup still prefers an exact `Website.PrimaryHost` match. It now also permits a different host already verified by EAOS host resolution to select the instance's website when exactly one website exists for that tenant/application instance. Where multiple websites exist, a non-primary alias does not select one arbitrarily; the query returns no match. The trusted EAOS resolver remains the authority for whether the request host belongs to the Studio instance. |

This closes the single-website custom-domain alias mismatch without accepting a client-supplied host-to-website mapping or weakening tenant/instance scoping. Multi-website instances still require an explicit verified host-to-website association before aliases can route deterministically.

**Verification:** source committed; no build or tests have yet been run for commits `b69b81e`, `224730b`, or `d5bdd36`. SQL integration coverage for exact primary host, single-website alias, and ambiguous multi-website alias remains required.


## Visible product increment — Element Catalogue entry point (2026-12-24)

**Status: Implemented in source; build, tests and runtime UI verification pending.**

The first product-facing catalogue slice is now connected to the existing platform-owned Admin Experience catalogue rather than introducing a second persistence or lifecycle subsystem.

| Commit | Area | Change |
|---|---|---|
| `022e0fdf04ac459e5753d045d89f0ecde55a8303` | Shared catalogue types | Added Element and Block asset types and URL segments to the shared Admin Experience contract. |
| `591353513ed6a772e2e5dbb886d8a48a2f21d25a` | Shared catalogue API | Allowed Element/Block types in the existing create-asset client contract; existing ETag and lifecycle operations are reused. |
| `8797addc7e310ebc47f7f4d0cef9be94b2a48cb2` | Studio routing | Added the Element Catalogue route at `/admin/elements`. |
| `0705076741149989feb735aab9e1ddea44e417ff` | Entry-point visibility | Made Element Catalogue visible in Studio and SMP entry points. |
| `26b5dea6fc4a26b779d87b09b54e5a5aeed8d681` | Studio navigation | Added the Element Catalogue navigation item and route dispatch. |
| `f91067d9c8a61236559ac7b6febcb8eb8e23d39a` | Catalogue screen | Added Element to the existing governed catalogue screen, with list/create draft/version history, existing submit/validate/publish lifecycle controls, and a preview using the registered public Button export. |
| `7a5afce2ad02f6801f46b3188fad5528f85e5e46` | Catalogue diagnostics | Updated stale server asset-type diagnostics to include Element and Block. |
| `0435e8d05a9662d785ba8b6e07cef4a5905bc560` | Catalogue diagnostics | Updated both remaining create/list validation messages to include Element and Block. |
| `d7c005cb633c9994e9635f51edf1c23e3e1768e0` | Element starter contract | Aligned the initial Button Element property schema with the current server allowlist: required `content`, optional variant/size/disabled/type, and no unsupported `label` property. |
| `288438f42a316f81a7ba2771eb7522f498d1d129` | Element preview | Added a safe preview panel that identifies the export and declared properties and renders the registered `@eaos/ui` Button adapter when the definition targets `eaos.ui.Button`. |

The initial Element definition targets only the currently registered `eaos.ui.Button` adapter. This is deliberately narrower than implying that every `@eaos/ui` export is ready for website rendering. Canonical definitions remain in SaaSManagementDB; the screen uses the existing platform catalogue API and permissions. Element/Block retirement remains fail-closed until the approved cross-database reference registry and reconciliation protocol are implemented.

**Not claimed:** no frontend build, typecheck, server build, automated test run, or live browser screenshot was performed for this increment. The implementation is source-committed, not yet runtime-verified. The current authoring document editor remains JSON-based; a guided property-schema editor and property-value-driven preview are follow-on work within the Element Catalogue experience.



## Element authoring usability increment — guided property schema (2026-12-24)

**Status: Implemented in source; automated and runtime verification pending.**

- `93fc3b8dcffcdd2d0b88a3f6b4a293c259654d3d` — the Element draft form now uses guided fields for display name, category and description, plus switches for the supported Button variant, size, disabled and HTML button type properties. The editor serializes those controls into the strict Element JSON contract, always preserves the required `content` property, and keeps runtime/export compatibility fixed to the registered `@eaos/ui` Button adapter.
- The existing preview panel remains connected to the live draft document and reports the registered export and declared property names.
- Other catalogue asset types retain their existing JSON authoring workflow; this increment is scoped to Elements.

**Verification:** no TypeScript build, frontend test, backend test, or browser session was executed for this commit. The feature remains unverified at runtime. Follow-up verification must include editing each property switch, confirming serialized schema, saving a draft, server validation, and publishing through the existing governed lifecycle.


## Element Catalogue authoring UX correction (2026-12-24)

**Status: Implemented in source; build, automated tests and browser verification pending.**

The catalogue list is now kept separate from authoring. New asset creation opens a large responsive modal workspace instead of rendering a form underneath the list. Existing draft editing also uses the same modal treatment, so neither create nor edit forms are appended below the catalogue/version table.

The authoring workspace now has:
- A distinct modal header with catalogue context, title and explanatory copy.
- A scrollable editor body and persistent footer actions.
- Grouped catalogue identity fields with consistent spacing and field descriptions.
- A guided Element definition section with separated display metadata and configurable property controls.
- A visually distinct runtime adapter note and preview panel.
- Responsive single-column behavior on narrow screens and backdrop dismissal when not saving.

| Commit | File | Change |
|---|---|---|
| `23d1862f54b63633065b9fae749a524bec0f8dbf` | `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.tsx` | Replaced inline create form with modal authoring workspace and reorganized Element definition controls. |
| `8db33424a7922255f89604a4d232ab84df3dcde3` | `src/clients/web/druchi-studio/src/styles.css` | Added responsive modal, form-grid, property-card and runtime-note styling. |
| `3674ed400d6981db87fb9ff2655de4c78c43ba05` | `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.tsx` | Moved existing draft editing into the same modal workspace. |

**Verification:** no TypeScript typecheck/build, automated tests or browser session has been run for these commits. The modal behavior, responsive layout, focus/keyboard accessibility, save flow and server validation remain pending runtime verification.

## Governed Element adapter registry foundation (2026-12-24)

**Status: Initial Button-only registry implemented in source; build, tests and runtime verification pending.**

Repository inspection confirmed that `@eaos/ui` already exports a broad reusable control library, but the SaaS Management Element validator currently accepts only `eaos.ui.Button`. Package exports alone do not make components available to Studio's public renderer.

| Commit | File | Change |
|---|---|---|
| `56b503959cf316efdb99b4c45e37023f6e30e371` | `src/shared/frontend/ui/src/element-adapters.tsx` | Added a source-controlled, exact-ID adapter registry with a safe Button preview adapter. Unknown IDs return null. |
| `8f7000d9b7af5a2ec3eaed0c1a0d4c3e69645783` | `src/shared/frontend/ui/src/index.ts` | Exported adapter registry, lookup and adapter contract type from `@eaos/ui`. |
| `18702e2a90614991a8d3666230efaf718e42ba00` | `src/clients/web/druchi-studio/src/admin-experience/AdminExperienceScreens.tsx` | Element Catalogue preview now resolves through the adapter registry rather than a hard-coded Button export check. Unknown adapters show an explicit unavailable state. |
| `9e9fdfb3ff9dd7ca9d1dd85444ae0bd3835b4e79` | `docs/governance/studio/DRUCHI-STUDIO-ELEMENT-ADAPTER-REGISTRY.md` | Recorded ownership, current support boundary, candidate standard library and cross-layer implementation sequence. |

**Current supported registry:** `eaos.ui.Button` only. The `@eaos/ui` package exports other controls (including Input, Select, Checkbox, RadioGroup, Switch, DatePicker, FileUpload and DataTable), but they are not declared Studio Elements until matching server validation and public rendering adapters are implemented.

**Architecture boundary:** this increment establishes the shared frontend registry and connects the catalogue preview to it. It does not yet replace the independent server allowlist or prove public website renderer parity. Do not expand server acceptance until the matching renderer adapter and contract tests are in place.

**Verification:** no TypeScript build/typecheck, unit tests, server build/tests or browser verification has been run for these commits.

## DruChi Studio UI Component Development Standard v1.0 (2026-12-24)

**Status: Governance standard committed. Component-by-component adoption work not yet started.**

Created `docs/governance/studio/DRUCHI-STUDIO-UI-COMPONENT-DEVELOPMENT-STANDARD-v1.0.md`.

The standard formally establishes:
- shadcn/ui as an adoptable source/reference, not an application runtime dependency or second design system.
- Selective Radix primitive use behind EAOS-owned wrappers.
- Native HTML as the preferred foundation for simple controls.
- `@eaos/ui` as the only supported application-facing component package.
- EAOS design tokens, theme engine, DruChi Studio Visual Treatments, form-state engine and public APIs as authoritative.
- A strict distinction between React UI components and versioned Studio Elements.
- Required Element adapter, property schema, server validation and public renderer parity before catalogue support.
- Accessibility, testing, provenance/licence review, compatibility and upstream maintenance gates.
- Incremental adoption without a broad migration or replacement of existing controls.

| Commit | File | Change |
|---|---|---|
| `5b3b3e546db6508a1fadcc7eae97ed8eef443137` | `docs/governance/studio/DRUCHI-STUDIO-UI-COMPONENT-DEVELOPMENT-STANDARD-v1.0.md` | Added the UI component development standard v1.0. |

**Scope boundary:** this increment implements the governance/architecture standard only. It does not yet import/adopt new shadcn source, add Radix dependencies, migrate existing controls, or add new production components. The next implementation increment should audit existing controls against the standard and identify the first high-value missing primitives (Dialog, AlertDialog, Tooltip, DropdownMenu, Tabs and Accordion) before implementation.

**Verification:** documentation-only change; no application build or tests were run.

## EAOS UI primitive foundation (2026-12-24)

**Status: Source implemented; automated verification and runtime accessibility review pending.**

The `@eaos/ui` audit found no existing exports for Dialog, AlertDialog, Tooltip, DropdownMenu, Tabs or Accordion. The package already owns its controls and Visual Treatment integration, and its inspected dependency set contained Radix Popover but not the corresponding six Radix packages. This increment therefore uses native platform semantics rather than introducing unreviewed dependencies.

Added `src/shared/frontend/ui/src/primitives.tsx` and `primitives.css`:
- Dialog: controlled native modal dialog with cancel/close state synchronization.
- AlertDialog: alert-dialog semantics and explicit confirm/cancel actions.
- Tooltip: descriptive content exposed through `role="tooltip"` and focus/hover visibility.
- DropdownMenu: native disclosure-based trigger, menu surface and reusable menu item.
- Tabs: controlled selection, tab/tabpanel relationships and arrow/Home/End keyboard navigation.
- Accordion: single/multiple controlled or uncontrolled value model, using native disclosure elements.

Exported the component and prop types from `@eaos/ui`. Styles use EAOS semantic CSS variables with fallbacks; no Tailwind reset, new theme provider or additional package dependency was introduced.

| Commit | File | Change |
|---|---|---|
| `da63ad263c1fd7cd76b1fb7783fd401db2ec720f` | `src/shared/frontend/ui/src/primitives.tsx` | Added the six EAOS-owned primitive component APIs. |
| `ed54cba14c4694243b0ea8ef314777fa9c57722b` | `src/shared/frontend/ui/src/index.ts` | Exported primitives and public prop types. |
| `67817ccb9f76222adb0969747b8d0c80395d3d9d` | `src/shared/frontend/ui/src/primitives.css` | Added token-driven component styling. |
| `44542e77af50b9f0b1b001b7e42718102d853afb` | `src/shared/frontend/ui/src/primitives.tsx` | Loaded styles and labelled the dropdown menu surface. |

**Known limitations / verification gates:** no TypeScript typecheck, build, automated tests, browser test or assistive-technology review was executed through the available GitHub workflow. Native `details/summary` dropdown and accordion behavior is intentionally lighter than the full Radix interaction model; dropdown arrow-key navigation, outside-click dismissal, Escape handling and menu focus management need a dedicated follow-up. Tabs currently derive panel IDs from tab values, so consumers must use unique values within a page until instance-scoped IDs are added. Do not treat this as production-verified or register these controls as Studio Elements yet.


## UI primitive accessibility and interaction hardening (2026-12-24)

**Status: Source and test cases committed; execution of typecheck, build and tests pending.**

Follow-up hardening for the initial primitive foundation:
- Dialog close notifications are guarded against duplicate notifications when Escape/cancel is followed by the native close event.
- AlertDialog cancellation is centralized through the controlled open-state callback.
- Tooltip descriptions are now associated directly with valid trigger elements; non-element content receives a focusable wrapper.
- Dropdown menu now supports initial focus, ArrowUp/ArrowDown, Home/End, Escape with focus restoration, outside-pointer dismissal and menu-item close behavior.
- Tabs now use a generated instance ID plus encoded tab values, preventing collisions between multiple tab groups.
- Accordion now uses explicit button and region semantics with generated instance-scoped IDs, rather than relying on native details state synchronization.
- Closed dropdown content has an explicit hidden display rule so its layout declaration cannot override the hidden state.

Added `src/clients/web/application/src/test/primitives.test.tsx` covering dialog open/cancel, AlertDialog role and confirmation, tooltip description, dropdown keyboard/focus behavior, tabs instance isolation/navigation, and controlled accordion expansion. Added jsdom-only native dialog method shims to the existing application test setup.

| Commit | File | Change |
|---|---|---|
| `2f14d0cd2b523d8b0688e242b7f2b97d9ee2eb27` | `src/shared/frontend/ui/src/primitives.tsx` | Added dropdown keyboard/outside-dismiss behavior, instance-scoped Tabs IDs, explicit Accordion button/region semantics and dialog close-state handling. |
| `521970defc6524329a7e42434c40f120ffe474a7` | `src/clients/web/application/src/test/primitives.test.tsx` | Added interaction tests for the six primitives. |
| `efafd1bf3a6d88259e73e35a450f346aa4cf3f37` | `src/clients/web/application/src/test/setup.ts` | Added jsdom polyfills for native dialog methods. |
| `9df6f5138bcc1042a9f32de0eeb68aa2aec71242` | `src/clients/web/application/src/test/primitives.test.tsx` | Used native active-element assertions without adding a jest-dom matcher dependency. |
| `8f703ffc1137695e1bf1f00c2d639888ab8baf53` | `src/shared/frontend/ui/src/primitives.tsx` | Prevented duplicate dialog close notifications and corrected the summary focus ref. |
| `8080d04695c5b14e2777a1c8179eb85ca8357008` | `src/shared/frontend/ui/src/primitives.tsx` | Bound tooltip description IDs to focusable trigger elements. |
| `82f3ec694423c7aa5b6a4c9f3f94a806b82cf2f6` | `src/shared/frontend/ui/src/primitives.css` | Ensured closed dropdown content is removed from layout. |

**Verification boundary:** the application package has a Vitest script and jsdom setup, but the available GitHub connection did not expose a workflow-dispatch or remote command execution capability for running `pnpm --filter @eaos/application test`, `typecheck` or `build`. No workflow run was associated with the latest commit. The test cases are committed but have not been executed. Browser-level focus trapping, real native dialog behavior and screen-reader behavior still require runtime verification.
