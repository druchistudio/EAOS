# EAOS Development Changelog

This consolidated changelog records the key accepted milestones and
owner clarifications through 4 December 2026. Detailed evidence remains
in task reports and original governance records.

## 2026-12-12 — EAOS-IMPLEMENTATION-022 Universal Admin Shell closure

- The remaining unscoped Studio shell rules were removed from `styles.css`. `universal-admin-shell.css` is the shell stylesheet. Light and dark, and all four layout templates, were measured in the browser. The shell ancestor chain fills the viewport.
- Classic Sidebar, Compact Sidebar, Horizontal Navigation, and Workspace Layout now change the shared shell as soon as they are selected. Publish still writes `admin.layout.template`. An unpublished draft is not kept across refresh.
- Horizontal Navigation submenus open as overlays. The 48px bar and the workspace keep their position and size while a menu is open. Classic Sidebar, Compact Sidebar, and Workspace Layout keep their existing geometry.
- In Horizontal Navigation the right panel sits beside the workspace. A closed panel leaves the workspace at full width. Below 900px the panel uses the existing overlay.
- Signed-in SMP and live Commerce and Academy menus remain blocked: the development identity variables are unset, and the three development instances are still `isolated-instance-database-not-provisioned`. Not owner-accepted. Nothing was committed.

## 2026-12-11 — EAOS-IMPLEMENTATION-022 Universal Admin Shell

- An EAOS application is not responsible for implementing its Admin Shell. The EAOS platform provides the Admin Shell, and every application consumes it through the mandatory application runtime contract.
- Studio, signed-in SMP, Commerce, and Academy mount the shell through `ApplicationRuntimeHost`. The shell fills the viewport (`100dvh`). Shell region geometry comes from `universal-admin-shell.css`. Studio page styles remain in `admin-layout.css`.
- Evidence: `docs/governance/reports/EAOS-IMPLEMENTATION-022-RESULT.md`. Not owner-accepted. Nothing was committed.

## 2026-12-11 — EAOS-IMPLEMENTATION-021 Shared navigation engine

- Studio, SMP, Commerce, and Academy render menus through `NavigationMenu` in `@eaos/ui/navigation`. Application metadata stays outside the renderer. Tree mode keeps one expanded node, starting collapsed. Accordion mode is unchanged.
- Evidence: `docs/governance/reports/EAOS-IMPLEMENTATION-021-RESULT.md`. Not owner-accepted. Nothing was committed.

## 2026-12-11 — EAOS-IMPLEMENTATION-020 Admin design system completion

- Owner-approved danger action background `#dc2626` with white foreground. Success, primary, warning, and info were not changed.
- Layout template selection publishes through the existing AppConfiguration API as `admin.layout.template`. Browser preferences are not the published record.
- Evidence: `docs/governance/reports/EAOS-IMPLEMENTATION-020-RESULT.md`. Not owner-accepted. Nothing was committed.

## 2026-11-22 — Initial working project package

- Created the initial monorepo layout from the approved repository
  structure.
- Added DruChi Studio React application shell and App Configuration /
  Theme Designer prototype screens.
- Added shared frontend package boundaries and ASP.NET Core host
  skeletons.
- No database, secrets or native shell binaries were provisioned as part
  of the initial package.

## 2026-11-22 — EAOS-DEV-002 accepted

- Owner accepted EAOS-DEV-002 based on independent verification report
  `EAOS-RPT-20261122-002`.
- Completed Platform App Configuration persistence in
  `SaaSManagementDB`, SaaS Management API and DruChi Studio integration.
- Verification recorded 35 backend unit tests, 7 persistence tests, 5
  API tests (`--no-build`), 13 frontend tests, frontend typecheck and
  production build passing.
- Database inspection, live API checks and Studio browser workflows
  passed.
- Non-blocking limitations and test/build file-lock issue are recorded
  in the original report.
- Product and Tenant App Configuration, production sign-in, tenant
  database routing, secret vault, Theme Designer server persistence and
  full-width layout remained outside DEV-002.

## 2026-12-01 — EAOS-DEV-003B accepted

- Owner accepted token contract, resolver, Admin/CMS theme providers and
  two-root Button proof.
- Automated verification and physical keyboard Tab verification passed
  according to the implementation report.
- No commit or push was made.

## 2026-12-01 — EAOS-DEV-003C accepted

- Owner accepted typography, accessibility and compatibility increment
  after visual review of seven checks.
- Automated evidence is retained in the implementation report.
- Font catalogue, H1-H6 defaults, minimum readable size and
  three-consumer compatibility remained deferred.

## 2026-12-01 — EAOS-DEV-003D accepted

- Owner accepted DataTable API and advanced behavior increment D-1
  through D-8.
- Known limitations and verification evidence remain in the D reports.

## 2026-12-01 — EAOS-DEV-003E evidence-based closeout

- DataTable virtualization was not implemented.
- Evidence supported retaining the accepted non-virtualized DataTable
  for the default paged workload.
- This was an evidence-based no-implementation closeout, not owner
  acceptance.

## 2026-12-01 — EAOS-DEV-003F accepted

- Owner accepted forms and validation increment F-1 through F-11.
- Known limitations and verification boundaries remain in the
  compatibility report.

## 2026-12-02 — EAOS-DEV-003A amended-scope acceptance

- Owner accepted the native Button public API boundary against the
  approved narrowed scope amendment.
- Deferred requirements remain outstanding: internal shadcn/Radix
  adapter, adapter-related DTS-177/178 approval, SMP compilation, tenant
  application compilation and three-consumer compatibility.
- Parent DEV-003 remains open and in progress. Parent reconciliation and
  owner acceptance are pending.

## 2026-12-02 — EAOS-PRODUCT-001 planning direction

- Owner selected a working EAOS application shell and Commerce POS
  vertical slice, not architecture-only placeholders.
- Tenant/application/firm/instance context is required.
- One firm is associated with one application instance.
- Each tenant/application instance has an isolated database and
  independent plugin composition/configuration/migration state.
- Cross-application reporting is excluded. Consolidated reporting is
  limited to multiple instances of the same application.
- P001-C, P001-G and P001-H require model/feature review and owner
  approval before implementation.
- P001-G scope expanded to include wholesale/distributor sales, route
  sales, stock adjustment, stock transfers, manufacturing/processing and
  re-processing.
- Meta-driven UI generation and validation are mandatory reusable EAOS
  infrastructure.
- Workflow definitions are optional, not mandatory for all
  plugins/entities.
- Entitlement names/titles may differ by application.

## 2026-12-02 — Metadata and Projection clarification

- Metadata Engine is reusable EAOS infrastructure, not a plugin-specific
  implementation.
- Projections are a core EAOS capability.
- A Projection is a metadata-defined UI customization over an existing
  parent entity.
- It may select parent entity fields and eligible child-table fields,
  and define a separate view name, list/table layout and form layout.
- It reuses parent metadata, validations, calculations, lookups and
  relationship definitions.
- It creates no new table, persistent entity or independent data store.
- It saves through the parent entity, inherits parent permissions and
  cannot elevate authorization.
- Mandatory parent fields must be selected or supplied valid defaults.
- Projection customization is limited to UI metadata.
- An AI-assisted designer may propose a Projection from a parent entity
  and child-table fields; generated metadata must pass normal validation
  and authorization checks.

## 2026-12-02 — Entity permission clarification

- UIC means UI Customization.
- UIC grants access to entity Projection/UI customization functionality.
- UIC does not grant business-data permissions or bypass parent entity
  permissions.
- The permission catalogue and unresolved AD-09 terminology are recorded
  in `EAOS-GOVERNANCE.md`.

## 2026-12-02 — EAOS-PRODUCT-001A implemented, pending owner review

- Added the tenant application shell at `src/clients/web/application`
  on Vite port 5174.
- Added development-only application context on `EAOS.Host`. The
  browser cannot supply an authoritative tenant, instance, firm, or
  database identifier. The endpoint is refused outside Development.
- Production authentication, tenant database provisioning, and Commerce
  business behavior remain unimplemented.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001A-IMPLEMENTATION-REPORT.md`.
- This entry is not owner acceptance. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-01 implemented, submitted for verification

- Added application, application-instance, and plugin identity contracts
  in `EAOS.Contracts`.
- Application and plugin versions use Semantic Versioning. Contract
  compatibility, metadata schema compatibility, composition, instance
  metadata, configuration, metadata definition, and database migration
  versions are separate types.
- Identity values use the existing stable-identifier convention.
  Contracts expose no connection string and do not read browser input.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-01-IMPLEMENTATION-REPORT.md`.
- P001-B remains implementing. B-01 is not owner accepted. B-02 was not
  started. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001A owner acceptance recorded

- The owner accepted EAOS-PRODUCT-001A on 2 December 2026.
- Governance records that still said P001-A was pending owner review
  were corrected to Owner Accepted — 2 December 2026.
- The P001-A implementation report and implementation files were not
  rewritten. This entry is separate from the P001-B-01 review
  correction.

## 2026-12-03 — EAOS-PRODUCT-001B-01 review corrections, resubmitted for owner verification

- Semantic version core components now use arbitrary-precision integers.
  Values above `Int32.MaxValue` are accepted and are not truncated.
- Tilde range behavior is documented as the current contract. P001-B
  v1.0 does not define tilde, so that behavior is flagged for owner
  confirmation.
- Application-instance `Code` and `Status` are now `InstanceCode` and
  `InstanceStatus`. `Id` remains the primary identity property.
  Application and plugin codes use `ApplicationCode` and `PluginCode`.
- Duplicate declaration checks still use semantic precedence and ignore
  build metadata. That policy is flagged for owner confirmation.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-01-IMPLEMENTATION-REPORT.md`.
- P001-B-01 is not owner accepted. P001-B remains implementing. B-02
  was not started. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-01 owner decisions confirmed

- Decision A, owner confirmed: every tilde range uses the next minor as
  its exclusive upper bound. `~1.2.3` is `<1.3.0`, `~0.2.3` is `<0.3.0`,
  and `~0.0.3` is `<0.1.0`. The earlier `~0.0.3` bound of `<0.0.4` is
  withdrawn. Caret semantics are unchanged.
- Decision B, owner confirmed: declarations with equal semantic
  precedence are duplicates, ignoring build metadata. `1.0.0` and
  `1.0.0+build.1` are duplicates. `1.0.0` and `1.0.1` are not. Exact
  version equality still includes build metadata. The implementation
  already matched this decision and was not changed.
- P001-B-01 remains implemented and resubmitted for owner verification.
  It is not owner accepted. P001-B-02 was not started. No commit or
  push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-01 owner acceptance recorded

- The owner accepted P001-B-01 on 2 December 2026.
- Tilde ranges use the next-minor upper bound, including zero versions.
  `~0.0.3` is `<0.1.0`.
- Duplicate declarations use semantic precedence and ignore build
  metadata. Exact version equality still includes build metadata.
- The historical B-01 implementation report was not rewritten.
- P001-B remains implementing. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-02 submitted for owner verification

- Added the plugin manifest contract in `EAOS.Contracts.Plugins`. It
  composes the accepted plugin identity and declares dependency,
  capability, and database-migration references.
- Added explicit first-party registration in `EAOS.PluginPlatform`.
  Registration is in-memory, ordered, and fail-closed. It does not scan
  assemblies or replace an existing registration.
- `EAOS.PluginPlatform` is now in `EAOS.sln` and references
  `EAOS.Contracts` only.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-02-IMPLEMENTATION-REPORT.md`.
- P001-B-02 is Implementing — authorized. It is not owner accepted.
  P001-B remains implementing. P001-B-03 was not started. No commit or
  push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-02 owner acceptance recorded

- The owner accepted P001-B-02 on 3 December 2026.
- The historical B-02 implementation report was not rewritten.
- P001-B remains implementing. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-03 specification prepared

- Prepared the dependency and instance-composition contract
  specification from the approved P001-B specification and the accepted
  B-01 and B-02 types.
- Decisions D1–D7 are recommendations awaiting owner approval.
  Implementation is not authorized and no contract code was added.
- Evidence: `docs/tasks/P001-B-03.md`.
- P001-B remains implementing. P001-B-04 was not started. EAOS-DEV-003
  remains open / in progress. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-03 owner approval and implementation

- The owner approved P001-B-03 and authorized implementation on
  3 December 2026. D1–D7 are approved. D4 selects the greatest semantic
  precedence. Registration order does not select versions or order
  graphs.
- D3 keeps individual incompatibility distinct from an empty
  intersection. An individual range with no registered version is
  incompatible. Multiple ranges with an empty intersection are a
  conflict even when each range is individually satisfiable.
- Added dependency, diagnostic, and instance-composition contracts in
  `EAOS.Contracts.Plugins`. No resolver was added to
  `EAOS.PluginPlatform`.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`.
- P001-B-03 is not owner accepted. P001-B remains implementing.
  P001-B-04 was not started. EAOS-DEV-003 remains open / in progress.
  No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-03 correction round 1

- The owner returned P001-B-03 for corrections on 3 December 2026.
  Scope is C1–C5. B-03 is not owner accepted.
- C1 classifies an individually unsatisfied range as `Incompatible`
  before an empty intersection can be `Conflict`.
- C2 checks an existing membership version against the declared
  dependency range. Plugin-id presence does not satisfy the range.
- C3 checks the selected provider version's manifest for the capability.
- C4 uses exact `SemanticVersion` equality, including build metadata,
  for graph node/edge identity and manifest membership lookup.
  `CompositionVersion` still uses semantic precedence.
- C5 orders diagnostics and explanations by every contract-significant
  field. Node order remains ordinal plugin id.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`.
- P001-B remains implementing. P001-B-04 was not started. EAOS-DEV-003
  remains open / in progress. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-03 final C3 correction

- Owner verification found that a manually constructed graph could
  select a capability provider without, or against, the request's
  explicit provider selection. C1, C2, C4 and C5 were left in place.
- `DependencyResolutionResult.Create` now applies
  `request.CapabilityProviders` to every capability edge. One declaring
  plugin id may be used automatically. Several declaring plugin ids
  require the explicit selection, and the edge must name that provider.
  The selected version's exact manifest must still declare the
  capability. No provider ranking was added.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`.
- P001-B-03 is not owner accepted. P001-B remains implementing.
  P001-B-04 was not started. EAOS-DEV-003 remains open / in progress.
  No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-03 missing-capability precedence

- `CapabilityProviderRules.Resolve` judged an explicit provider before
  checking whether any registered plugin declared the capability. An
  explicit selection with no declaring plugin returned
  `InvalidProviderSelection`.
- Distinct declaring plugin ids are now counted first. Zero declaring
  providers return the existing `Missing` diagnostic. Explicit
  selection is evaluated only when at least one provider exists.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`.
- P001-B-03 is not owner accepted. P001-B remains implementing.
  P001-B-04 was not started. EAOS-DEV-003 remains open / in progress.
  No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-03 owner acceptance

- The owner accepted P001-B-03 on 3 December 2026 after final
  verification of C1–C5, including the final C3 rule that zero
  registered declaring providers return `Missing` before explicit
  provider selection is evaluated.
- The submitted implementation report records 33 C3 correction tests,
  56 focused B-03 tests, 141 contract tests, 9 plugin-platform tests,
  35 AppConfiguration unit tests, and a solution build with zero
  warnings and zero errors. Persistence and API test projects were
  compiled and their tests were not executed. No database or Host
  runtime verification was performed. The graph does not walk edges
  to discover cycles.
- The B-03 implementation report was not modified. P001-B remains
  implementing. EAOS-DEV-003 remains open / in progress.

## 2026-12-03 — EAOS-PRODUCT-001B-04 specification prepared

- Prepared `docs/tasks/P001-B-04.md` for owner review. The task is
  metadata definition and schema-validation contracts.
- Implementation is not authorized. No source, test, project, or
  solution file was changed. P001-B-05 through P001-B-09 were not
  started.

## 2026-12-03 — EAOS-PRODUCT-001B-04 decision register and specification revision

- Reconciled `docs/tasks/P001-B-04.md` with
  `docs/specifications/P001-B-04-revised-for-owner-review.md`.
- Recorded D11–D21 as Owner Approved — 3 December 2026.
- Preserved D6 and D8 as Deferred.
- Recorded D22 and D23 as Owner Decision Required.
- Specification status remains Final Owner Review Pending. The
  specification is not Owner Accepted.
- The implementation plan remains Submitted for Owner Review and is
  Not Approved. Specification acceptance and implementation-plan
  approval are separate gates.
- Implementation was not authorized and was not started. No source,
  test, project, package, or solution file was changed. No tests,
  builds, or runtime verification were run. No commit or push was made.
- P001-B-05 through P001-B-09 were not started. P001-B remains
  implementing. EAOS-DEV-003 remains open / in progress.

## 2026-12-03 — EAOS-PRODUCT-001B-04 specification acceptance and IMP-01

- The owner approved D22 and D23 and accepted the P001-B-04
  specification. D6 and D8 remain Deferred. D22 and D23 do not approve
  D6 or D8.
- Created `docs/tasks/P001-B-04-IMPLEMENTATION-PLAN.md` and implemented
  IMP-01: metadata identifiers, the precision-38 decimal representation,
  decimal declarations, and the EPSG:4326 spatial profile.
- `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo`
  passed 175 tests, with 0 failures. The new tests are included in that
  total.
- `dotnet build EAOS.sln --nologo` succeeded with 0 warnings and 0 errors.
- NetTopologySuite 2.6.0 was added only to `EAOS.Contracts.Tests` for
  engine verification. `EAOS.Contracts` does not reference it.
- B-04 implementation is not owner-accepted. P001-B-05 was not started.
  No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-04-IMPLEMENTATION-REPORT.md`.

## 2026-12-03 — EAOS-PRODUCT-001B-04 numeric precision, scale, and rounding

- The owner approved the numeric policy: Decimal, Float, and Double;
  default precision 38, 7, and 15; default scale 6; default rounding
  `AwayFromZero`; one explicit rounding before an exact SQL conversion.
  D6 and D8 remain Deferred. P001-B-04 implementation is not accepted.
- IMP-01A adds `RoundToScale` and `NumericFieldDeclaration`. Integer and
  spatial contracts were not changed. No migration was added.
- Numeric-policy filter: 25 passed, 0 failed, 0 skipped. Full
  `EAOS.Contracts.Tests`: 200 passed, 0 failed, 0 skipped.
  `dotnet build EAOS.sln --nologo`: 0 warnings, 0 errors.

## 2026-12-03 — EAOS-PRODUCT-001B-04 IMP-01A corrective increment

- The specification now treats omitted numeric precision, scale, and
  rounding policy as approved defaults, not as errors. D22 stays
  approved and now states the one explicit rounding followed by an
  exact SQL conversion. D6 and D8 remain Deferred.
- `NumericFieldDeclaration` is the canonical numeric API.
  `DecimalFieldDeclaration` delegates to it. Float and Double scale 38
  no longer pads a coefficient past the 38-digit Decimal representation.
- Historical IMP-01A evidence remains 25 focused tests, 200 Contracts
  tests, and a solution build with 0 warnings and 0 errors. The
  corrective run passed 41 focused tests and 216 Contracts tests.
  `dotnet build EAOS.sln --nologo` succeeded with 0 warnings and 0 errors.
- IMP-02 was not started. No commit or push was made.

## 2026-12-03 — EAOS-PRODUCT-001B-04 IMP-02 through IMP-06

- Implemented the definition envelope, entity, field, and relationship
  payloads, structural diagnostics, layer records, and the planar
  geometry adapter. D6 and D8 remain Deferred. The implementation is
  not owner-accepted.
- `EAOS.Contracts.Tests`: 235 passed, 0 failed, 0 skipped. Plugin
  platform tests: 9 passed. AppConfiguration unit tests: 35 passed.
  Persistence tests: 7 passed. API tests: 11 passed.
- `dotnet build EAOS.sln --nologo` succeeded with 0 warnings and 0 errors.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-04-IMPLEMENTATION-REPORT.md`.

## 2026-12-03 — EAOS-PRODUCT-001B-04 final audit corrections F-01 through F-04

- Corrected trusted namespace ownership, numeric default normalization,
  descriptor owner and namespace diagnostics, and added the protected
  customization payload regression. D6 and D8 remain Deferred. The
  implementation is not owner-accepted. Earlier section 12 evidence is
  unchanged.
- `MetadataAcceptanceCorrectionTests`: 27 passed, 0 failed, 0 skipped.
  Metadata and spatial filter: 129 passed. `EAOS.Contracts.Tests`:
  262 passed. Plugin platform tests: 9 passed. AppConfiguration unit
  tests: 35 passed. Persistence tests: 7 passed. API tests: 11 passed.
- `dotnet build EAOS.sln --nologo` succeeded with 0 warnings and 0 errors
  in 00:00:33.47.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-04-IMPLEMENTATION-REPORT.md`,
  section 13.

## 2026-12-03 — EAOS-PRODUCT-001B-04 browser-supplied plugin identity

- Every assigned browser-supplied plugin id is now `InvalidOwnership`,
  including an id that matches the definition owner. The namespace is
  still derived only from that owner. D6 and D8 remain Deferred. The
  implementation is not owner-accepted. Section 13 evidence is unchanged.
- `MetadataAcceptanceCorrectionTests`: 31 passed, 0 failed, 0 skipped.
  Metadata and spatial filter: 133 passed. `EAOS.Contracts.Tests`:
  266 passed. Plugin platform tests: 9 passed. AppConfiguration unit
  tests: 35 passed. Persistence tests: 7 passed. API tests: 11 passed.
- `dotnet build EAOS.sln --nologo` succeeded with 0 warnings and 0 errors
  in 00:00:19.16.
- Evidence:
  `docs/governance/reports/EAOS-PRODUCT-001B-04-IMPLEMENTATION-REPORT.md`,
  section 14. The P001-B register row now records IMP-01 through IMP-06.

## 2026-12-03 — EAOS-PLATFORM-001 authoring vertical slice

- Implemented the DruChi Studio workbench navigation and the first
  authoring slice on `EAOS.Host`: create an application definition,
  register one explicit first-party plugin, define a plugin-owned entity
  and fields, persist the draft, reopen it, and show a design-time
  preview. Status is Implementation Complete — Pending Owner Review.
- Reused accepted P001-B-01 through P001-B-04 contracts,
  `FirstPartyPluginRegistry`, and `MetadataSchemaValidator`. No accepted
  B-04 decision was changed. No new metadata contract, registry,
  configuration system, theme system, or UI library was added.
- Persistence is a development JSON file, one draft per application id,
  under the host content root `data/platform-authoring`. It is not a new
  database and not `SaaSManagementDB`.
- `EAOS.Host.Tests`: 9 passed, 0 failed, 0 skipped. `EAOS.Contracts.Tests`:
  266 passed. `EAOS.PluginPlatform.Tests`: 9 passed.
  `EAOS.SaaSManagement.ApiTests`: 11 passed after the host change.
  `dotnet build EAOS.sln --nologo`: 0 warnings, 0 errors.
  Studio lint and production build passed after the final client change.
  The full Studio suite, 178 tests, was run before the one-line host
  network message and was not repeated after it.
- Metadata Engines, calculation execution, production business
  transactions, dynamic plugin loading, a third-party marketplace,
  production tenant provisioning, and P001-B-05 were not implemented.
- No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-PLATFORM-001-IMPLEMENTATION-REPORT.md`.

## 2026-12-03 — EAOS-PLATFORM-001-CORRECTION independent plugin catalogue

- Separated plugin definitions from application drafts. The Plugins page
  creates, reads, updates, and deletes catalogue records without an
  application. Application Plugin Composition references those records.
  One plugin can be composed into more than one application. Removing a
  composition does not delete the catalogue record. Referenced plugins
  cannot be deleted.
- The original PLATFORM-001 report is unchanged historical evidence.
  `POST /api/v1/platform/authoring/applications/{applicationId}/plugins`
  now returns `PLUGIN_DEFINITION_MOVED` and does not store a plugin
  definition. Accepted B-01 through B-04 contracts were not changed.
- Status is Implementation Complete — Pending Owner Review. No commit
  or push was made.
- Evidence:
  `docs/governance/reports/EAOS-PLATFORM-001-CORRECTION-IMPLEMENTATION-REPORT.md`.

## 2026-12-03 — EAOS-ADMIN-LAYOUT-001 admin layout shell

- Implemented the DruChi Studio admin shell as a viewport-locked layout:
  fixed top bar, independently scrolling sidebar, full-width scrolling
  content, a right Info Panel, and a fixed status footer.
- Theme and typography use the existing Admin `ThemeProvider`. Canonical
  tokens are unchanged. Layout preferences persist in this browser only.
- Status is Implementation Complete — Pending Owner Review. No commit or
  push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-LAYOUT-001-IMPLEMENTATION-REPORT.md`.

## 2026-12-04 — EAOS-VISUAL-TREATMENT-001 visual treatment system

- Added one typed treatment schema and renderer, shared by DruChi Studio
  and Admin Theme Designer. Studio can apply, edit, preview, save, and
  reuse a treatment. Admin Theme Designer previews an approved theme on
  a representative dashboard and saves it separately.
- Persistence is browser-local: `eaos.studio.visualTreatment.v1` and
  `eaos.admin.visualTreatment.v1`. The Theme Designer token store and
  the admin layout preference store were not changed. No CSS text entry
  was added. Canonical DEV-003B tokens were not changed.
- Status is Implementation Complete — Pending Owner Review. No commit
  or push was made.
- Evidence:
  `docs/governance/reports/EAOS-VISUAL-TREATMENT-001-IMPLEMENTATION-REPORT.md`.

## 2026-12-04 — EAOS-VISUAL-TREATMENT-001A visual quality and admin shell

- Corrected Glass Neon readability on a light page, styled treated
  DataTable rows from the active treatment, and applied the saved admin
  theme to the DruChi Studio admin shell. The admin dialog now traps
  focus. Studio and Admin stores stay separate. Canonical DEV-003B
  tokens were not changed.
- Persistence remains browser-local. No treatment API or database table
  was added. The tenant application shell is outside this theme.
- Status is Implementation Complete — Pending Owner Review. No commit
  or push was made.
- Evidence:
  `docs/governance/reports/EAOS-VISUAL-TREATMENT-001A-IMPLEMENTATION-REPORT.md`.

## 2026-12-04 — EAOS-VISUAL-TREATMENT-002 application theme runtime

- The Admin Theme Designer now stores one structured admin treatment per
  application through the existing AppConfiguration API. The key is
  `theme.admin`, scope is Feature `commerce` or `academy`, and the owner
  remains the trusted platform owner. Generated CSS is not stored.
- The tenant application shell loads that document at startup, applies it
  at the application root, refreshes it while running, and restores it
  after reload. Studio visual treatments and CMS theme settings stay in
  their existing stores.
- Status is Implementation Complete — Pending Owner Review. No commit
  or push was made.
- Evidence:
  `docs/governance/reports/EAOS-VISUAL-TREATMENT-002-IMPLEMENTATION-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001 Stage 0 inspection

- Inspected Version 1.3 of
  `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md` against the
  repository. No application source, token contract, ThemeProvider,
  Visual Treatment registry, or theme store was changed. Stage 1 was
  not started.
- Status is Stage 0 — Inspection Complete, Pending Owner Review. The
  task is not implemented and not accepted.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-0-INSPECTION-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001 decision reconciliation

- Recorded owner decisions D1–D10 as Owner Approved — 4 December 2026.
  D2 is amended from the Stage 0 recommendation: the eight-value
  typography scale is removed in favor of one `typographyScale` from
  `0.6` to `3.0` in steps of `0.1`.
- Stage 0 inspection remains complete and is not formally accepted.
  Stage 1 is prepared for owner authorization and is not authorized.
  No implementation or tests were run for this reconciliation.
- Evidence:
  `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md` and
  `docs/tasks/EAOS-ADMIN-THEME-001-STAGE-1-AUTHORIZATION.md`.
  The Stage 0 inspection report was not rewritten.

## 2026-12-04 — EAOS-ADMIN-THEME-001 Stage 1 implementation

- The owner authorized Stage 1 only. The Theme Definition schema and
  versioned default profile are implemented. The eight-value typography
  scale is replaced by `typographyScale` (`0.6`–`3.0`, step `0.1`,
  default `1.0`). Legacy `sm` (`0.95`) is not rounded. Dictionary
  literals, primitive radii, the Visual Treatment registry, and saved
  admin theme documents were not replaced.
- Status is Implementation Complete — Pending Owner Review. Stage 1 is
  not accepted. Stage 0 is not accepted. Stage 2 was not started.
  Branch and HEAD were not changed. No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-IMPLEMENTATION-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001 Stage 1 package-boundary correction

- Removed the relative imports from `@eaos/design-tokens` into
  `ui/src/treatment`. The default treatment reference is now built in
  `@eaos/ui`, which already depends on design-tokens. No new package
  and no dependency cycle were introduced.
- Status is Stage 1 Package-Boundary Correction — Implementation
  Complete, Pending Owner Review. Stage 1 is not accepted. Stage 0 is
  not accepted. Stage 2 was not started. No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-PACKAGE-BOUNDARY-REVIEW.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001-GOV-01 package-boundary acceptance

- Owner decision — 4 December 2026: Accepted EAOS-ADMIN-THEME-001
  Stage 1 Package-Boundary Correction only. The acceptance covers the
  factory move into `@eaos/ui`, removal of design-token imports of
  internal treatment modules, preservation of the existing dependency
  direction, and introduction of no additional shared frontend package.
  D1–D10 are unchanged. Cursor-reported verification was Studio
  typecheck, 27 test files, 218 tests, and the Studio build. That
  verification is attributed to the Cursor report and is not
  independently verified here.
- This acceptance does not accept Stage 0 or Stage 1. Stage 2 is not
  started and is not authorized.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-PACKAGE-BOUNDARY-REVIEW.md`
  and
  `docs/governance/reports/EAOS-ADMIN-THEME-001-GOV-01-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001-GOV-02 acceptance and Stage 2 authorization

- Owner decisions, recorded exactly: Stage 0 — Repository Inspection:
  ACCEPT. Stage 1 — Theme Definition and Profile Contract: ACCEPT.
  Stage 1 Package-Boundary Correction: Previously Accepted — No change.
  Stage 2: AUTHORIZE. The decisions are final and are not conditional.
- Stage 2 source implementation has not started. The approved plan’s
  Stage 2 wording does not name its component set and overlaps Stages
  6, 7, and 9. That ambiguity is recorded and blocks source edits
  until the owner closes it. Stage 3 and later stages are not
  authorized. D1–D10 are unchanged. Implementation reports were not
  rewritten.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-GOV-02-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001 Stage 2 scope decisions

- Owner Decision: Final. The seven Stage 2 scope choices are recorded
  exactly. Existing `@eaos/ui` exports are in scope. D5 components,
  navigation, and footer are deferred. Density, radius, elevation,
  motion, typography, accessibility, and component states are limited
  to existing consumption, assessment, or supported states. No
  additional conditions were supplied. D1–D10 are unchanged.
- Stage 2 remains authorized. Source implementation has not started.
  Stage 3 and later stages are not authorized.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-SCOPE-DECISIONS.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001-S2-I1 compliance matrix

- Stage 2 Increment 1 records the public `@eaos/ui` element inventory
  and a source-inspection compliance matrix. It does not change
  component behavior, tokens, typography, theme resolution, treatment,
  or package boundaries. Stage 2 is not accepted. Button
  standardization and later increments were not started.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-1-REPORT.md`
  and `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001-S2-I2 Button integration

- Stage 2 Increment 1 is Owner Accepted. Increment 2 makes Button
  consume the existing semantic color variables and the `button-text`
  role. Size still changes geometry only. The public Button API is
  unchanged. Stage 2 is not accepted. Increment 3 was not started.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-2-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-COMPLETE-001 session Theme Builder

- The assignment records Stage 2 Increment 2 as accepted. The session
  Theme Builder edits the accepted Theme Definition and previews a
  draft without writing `theme.admin` or the visual-treatment stores.
  Publish, archive, server persistence, and tenant isolation are not
  implemented. D1–D10 are unchanged. Stage 2 is not accepted.
- Status is Incomplete — Pending Owner Review. No commit or push was
  made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-COMPLETE-IMPLEMENTATION-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-001 Theme Builder usability correction

- The existing Admin Theme Builder is one labelled editor. Studio shell
  prototype tokens stay in a separate collapsed section and still write
  only `eaos.studio.themeTokens.prototype.v1`. Light and Dark profiles
  stay independent. The session draft seeds a readable Dark profile
  without changing the design-token factory. The preview renders the
  selected profile and does not write `theme.admin` or the
  visual-treatment store. Status remains pending owner review. D1–D10,
  schema version 1, and the approved stores are unchanged. No commit or
  push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-001-THEME-BUILDER-USABILITY-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-002 Admin runtime theme unification

- The Admin Shell resolves one theme definition and one appearance mode
  (Light, Dark, or System) from the Info Panel Settings tab. Configuration
  A/B and the saved Midnight Glow document no longer paint the shell.
  Theme Designer remains the authoring surface and does not change the
  running shell. The Admin Theme page is removed from navigation. Its
  treatment editor remains for the existing treatment tests. Browser
  preferences are not a server save. Status is Implementation Complete —
  Pending Owner Review. This is not acceptance. D1–D10 are unchanged.
  No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-002-RUNTIME-UNIFICATION-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-002A Theme Designer runtime integration

- The Theme Designer page now uses the same Admin runtime theme and
  typography roles as the rest of the shell. Fixed editor ink, hint, and
  white control colors are removed. The draft preview stays inside its
  own provider and does not paint the editor. Editing a Light or Dark
  draft does not change the running shell or the Settings scale. The
  prototype section follows the runtime appearance and still writes only
  its existing prototype store. Status is Implementation Complete —
  Pending Owner Review. This is not acceptance. D1–D10 are unchanged.
  No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-002A-RUNTIME-INTEGRATION-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-002B Theme Designer workbench

- The Theme Designer is a compact 36/64 workbench. Theme actions sit
  under a one-row heading. Five brand families, including Highlight for
  the stored custom palette, and status colors edit the draft. Settings
  Theme Mode chooses the Light or Dark profile for both the editor and
  the isolated preview. The preview does not paint the running shell.
  Status is Implementation Complete — Pending Owner Review. This is not
  acceptance. D1–D10 are unchanged. No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-002B-WORKBENCH-REPORT.md`.

## 2026-12-04 — EAOS-ADMIN-THEME-002B-R1 Theme Designer corrections

- The Theme Designer no longer shows Studio shell prototype token
  controls. The prototype store `eaos.studio.themeTokens.prototype.v1`
  is left in place and is not written by Theme Designer. The EAOS Admin
  default theme now starts with the reference status backgrounds and
  contrast-selected foregrounds. Ten-shade generation stays the existing
  linear sRGB mix and is locked by tests. Session deletion blocks the
  last theme, a tenant owner, and the default fallback, then selects a
  remaining theme. Status is Implementation Complete — Pending Owner
  Review. This is not acceptance. D1–D10 are unchanged. No commit or
  push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-002B-R1-CORRECTION-REPORT.md`.

## 2026-12-05 — EAOS-ADMIN-THEME-002 through 002B-R1 accepted

- The owner accepted EAOS-ADMIN-THEME-002, EAOS-ADMIN-THEME-002A,
  EAOS-ADMIN-THEME-002B, and EAOS-ADMIN-THEME-002B-R1. Their
  implementation reports are unchanged. This record does not reopen
  those tasks.

## 2026-12-05 — EAOS-ADMIN-THEME-003 typography role compliance

- Shared DruChi controls and the Admin shell now consume the existing
  Layout Typography roles. Input, Label, DataTable, forms, navigation,
  and page text use those roles. The one typography scale still changes
  font size only. Shell geometry is unchanged. The 32px search and the
  28px footer clip when the scaled font is taller than the fixed box.
  Status is Implementation Complete — Pending Owner Review. This is not
  acceptance. D1–D10 are unchanged. No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-003-TYPOGRAPHY-COMPLIANCE-REPORT.md`.

## 2026-12-05 — EAOS-ADMIN-THEME-003 accepted

- The owner accepted EAOS-ADMIN-THEME-003. Its implementation report is
  unchanged. This record does not reopen that task.

## 2026-12-05 — EAOS-ADMIN-THEME-004 theme catalogue

- Admin Theme Definitions now have a server catalogue in
  `SaaSManagementDB`, separate from AppConfiguration. Drafts persist,
  published versions are immutable, and Admin Settings selects a
  published theme for the existing ThemeProvider. Tenant-owned themes
  remain blocked because no trusted tenant context exists. Status is
  Implementation Complete — Pending Owner Review. This is not
  acceptance. D1–D10 are unchanged. No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-004-IMPLEMENTATION-REPORT.md`.

## 2026-12-05 — EAOS-ADMIN-THEME-005 theme closure

- Archive now changes theme eligibility only. Reactivate restores
  selection without rewriting the published version. Contrast warnings
  name the profile and pair and do not claim WCAG conformance. Tenant
  themes and production authentication stay deferred. Status is
  Implementation Complete — Pending Owner Review. This is not
  acceptance. No commit or push was made.
- Evidence:
  `docs/governance/reports/EAOS-ADMIN-THEME-005-IMPLEMENTATION-REPORT.md`.

## 2026-12-06 — EAOS-DEV-004 entity workspace

- Added optional entity form presentation metadata to the existing
  metadata contracts and a shared `@eaos/entity-workspace` package.
  Popup mode does not apply workspace sizing. Web, desktop, and mobile
  adapters reuse one workspace container. The tenant application gains
  a workspace route that ignores browser tenant and token query values.
- Tauri, Capacitor, SQLite, and Commerce production entities are not in
  the repository, so those checks are partial. This is not owner
  acceptance. No commit or push was made.
- Evidence:
  `docs/implementation/EAOS-DEV-004/EAOS-RPT-DEV-004-FINAL.md`.

## 2026-12-06 — EAOS-GOV-MODELS-WORKSPACE-001 Models workspace policy

- Registered the Models Create and Edit presentation policy on the
  existing DEV-004 contract. Create and Edit resolve to Workspace,
  maximized, and Large. Create hides the information bar. Edit uses a
  compact bar and a collapsible mobile bar. No Models entity payload,
  fields, or permissions were added. The tenant workspace loads the
  policy and still denies every operation until a permission catalogue
  exists.
- Tauri, Capacitor, and a live browser tab were not verified. This is
  not owner acceptance. No commit or push was made.
- Evidence:
  `docs/implementation/EAOS-DEV-004/EAOS-RPT-MOD-WSP-001-FINAL.md`.

## 2026-12-06 — EAOS-GOV-MODELS-WORKSPACE-001 Studio Models corrective launch

- The first implementation registered the presentation policy and left the Studio Models New Entity and Edit Entity buttons on `EntityDialog`.
- Both buttons now launch the existing authoring form through the Entity Workspace. The form identity is `studio-entity-authoring`. The legacy entity dialog is no longer used for those two actions. Field, delete, application, and plugin dialogs are unchanged.
- No production Models entity or permission catalogue was added. Web, desktop, and mobile use the existing adapters. Live browser, measured viewport, Tauri, and device checks remain partial. This is not owner acceptance. No commit or push was made.
- Evidence:
  `docs/implementation/EAOS-DEV-004/MOD-WSP-CORRECTIVE-INSPECTION.md`
  and `docs/implementation/EAOS-DEV-004/EAOS-RPT-MOD-WSP-001-FINAL.md`.

## 2026-12-06 — EAOS-DEV-004 workspace UX correction

- The shared Entity Workspace no longer renders the workspace title, breadcrumb, tab strip, operation caption, or information-bar identity string in the form body. Metadata contracts remain. A switcher keeps multiple forms independent.
- The form region scrolls and Save, Save and Close, Save and New, and Cancel stay in a shared footer. Save and New replaces the completed create form with a fresh create in the same workspace.
- DruChi Elements Button gains `success` and `danger` variants from `color.success` and `color.danger`. Save-related actions use success. Cancel uses danger.
- Not owner-accepted. No commit or push was made.
- Evidence: `docs/implementation/EAOS-DEV-004/EAOS-RPT-DEV-004-WORKSPACE-UX-CORRECTION.md`.

## 2026-12-07 — EAOS-IMPLEMENTATION-005 metadata-driven core engines

- Shared Menu, List View, and Form View engines now render Commerce and Academy from the active application-instance plugin metadata. Product Catalogue Create, Edit, and View use the existing Entity Workspace and the existing catalogue services. Inventory uses the same engines and does not write catalogue tables. Purchase, Sales, and Accounts are registered as foundations only.
- Purchase owns supplier records until a shared party plugin exists. Sales and Accounts do not own customer or supplier masters. Accounts stays one optional plugin id. No payment gateway was added. No tenant database was recreated.
- Not owner-accepted. No commit or push was made.
- Evidence: host runtime metadata tests and `@eaos/application` engine tests.

## 2026-12-08 — EAOS-IMPLEMENTATION-006 authorization and entitlements

- Runtime operations now require an authenticated membership, an active plugin, an enabled feature, a satisfied subscription threshold, and the named permission. Explicit user denial overrides role and user grants. Development bootstraps one operator role with the catalogue ids. A non-development host returns 401 until an identity provider is connected.
- Entitlement snapshots are signed with ECDSA P-256. The private key stays in the host foundation directory. The application verifies the snapshot before offline use. Expiry follows the application policy and does not delete tenant data. Plan prices and existing databases were not changed.
- Not owner-accepted. No commit or push was made.
- Evidence: host authorization tests, shared conformance vectors, and `@eaos/application` engine tests. Host tests: 53 passed. Application tests: 26 passed.

## 2026-12-08 — EAOS-IMPLEMENTATION-007 identity and offline user authorization

- The host validates OpenID Connect bearer tokens with the platform JWT handler. Authority, audience, and client id are configuration. No client secret is stored. The development subject header is rejected outside Development. An empty development header does not authenticate.
- Membership, roles, grants, and denials are stored in the control-plane access file and apply to one application instance. Schema 2 entitlement snapshots bind that user and membership. Queued commands are reauthorized on the server before execution. Rejected payloads are kept. Commerce and Academic offline windows were not changed.
- Web offline writes stay disabled because browser storage is unprotected. Tauri and Android secure storage are not installed. The authorization-code token exchange is not implemented because no identity provider is configured. Not owner-accepted. No commit or push was made.
- Evidence: `docs/governance/plugins/report/EAOS-IMPLEMENTATION-007-Report.md`. Host tests: 57 passed. Application tests: 28 passed. Typecheck passed.

## 2026-12-08 — EAOS-IMPLEMENTATION-008 SMP management console

- DruChi Studio now shows the registered plugin and application catalogues beside the existing authoring workbench. Subscription plan revisions, tenants, application instances, database names, provisioning state, and migration history are read from the existing control plane and provisioning services.
- A plan revision does not rewrite an existing unpaid invoice until that checkout is quoted again, and it does not change a paid invoice. Completed databases are not created again. RecoveryRequired is inspected and not repaired by deleting the database. No payment gateway was added.
- Not owner-accepted. IMPLEMENTATION-006 and IMPLEMENTATION-007 remain pending owner review. No commit or push was made.
- Evidence: `docs/governance/plugins/report/EAOS-IMPLEMENTATION-008-Report.md`. Host tests: 58 passed. Studio typecheck passed.

## 2026-12-08 — EAOS-IMPLEMENTATION-009 SQL control plane and instance isolation

- Critical onboarding records now persist in `SaaSManagementDB` schema `control` when the SaaS Management connection is configured. `control-plane.json` is imported once and is no longer the authority. Memberships remain in `access-control.json`.
- One tenant can hold Commerce and Academic instances. Each instance has its own subdomain, subscription, plugin set, and SQL Server database. Hostnames are lookup keys. The browser does not choose the database.
- `PreCreatedDatabase` does not create a database. `AutomaticDatabase` uses the existing provisioning pipeline. A completed instance whose database is missing becomes `RecoveryRequired` and is not recreated.
- DruChi Studio (`VITE_EAOS_ENTRY=studio`, port 5173) and SMP (`pnpm dev:smp`, port 5178) use separate navigation. The customer application stays on port 5174.
- The 11 disposable development databases named in the specification were dropped by exact name after a fresh Commerce and Academic provision. `SaaSManagementDB` was kept.
- Not owner-accepted. IMPLEMENTATION-006, 007, and 008 remain pending owner review. No commit or push was made.
- Evidence: `docs/governance/plugins/report/EAOS-IMPLEMENTATION-009-Report.md`. Host tests: 63 passed. Application instance-database tests: 2 passed. Studio routing, layout, management, and shell tests run for this change: 39 passed.

## 2026-12-08 — EAOS-IMPLEMENTATION-010 universal list view

- Runtime entity lists now share one List View Engine. Wider screens use the existing DruChi Elements DataTable. Screens at or below 800px use compact cards from the same metadata, records, and actions.
- List metadata can declare available columns, default columns, mobile card fields, grouping, clone, and delete. Product delete archives the product and requires `product.archive`. Other entities do not gain a delete implementation.
- User table preferences are stored in `list-preferences.json` beside the access file. They are keyed by the server-resolved user, instance, and entity. They do not change entity metadata.
- The Studio Models page still uses its authoring table. Detail grids inside forms were left in place. Not owner-accepted. IMPLEMENTATION-006, 007, 008, and 009 remain pending owner review. No commit or push was made. No tenant database was reset.
- The same List View Engine now renders the SMP management lists: registered applications, plugins, payments, subscription plans, feature entitlements, tenants, application instances, databases, provisioning, and migration history. There is no separate page named SaaS Management List. Plugin authoring, payment verification, plan revision, and the existing server rules for tenant status, provisioning retry, and migration history remain. List preferences for these pages are stored for the platform actor under instance id `platform`.
- Evidence: `docs/governance/plugins/report/EAOS-IMPLEMENTATION-010-Report.md`. Host tests: 67 passed. `@eaos/application` tests: 39 passed. `@eaos/druchi-studio` tests: 356 passed. Typechecks and both frontend builds passed. No commit or push was made. No tenant database was reset.

## 2026-12-09 — EAOS-IMPLEMENTATION-012-A Commerce application and runtime plugin validation

- DruChi Commerce now opens on a dashboard fed by the instance catalogue, inventory valuation, and purchase and sales records. Sidebar entities open the existing List View Engine. Create, edit, and view stay on Entity Workspace.
- Goods receipts, purchase returns, sales invoices, and sales returns post stock through the inventory service when a product, location, and quantity are supplied. Other purchase and sales documents remain foundations.
- Warehouse Management can be activated on a compatible instance. Its warehouse and location records then appear through the generic runtime route. Deactivation hides them and keeps the schema. Reactivation does not duplicate migration history.
- POS was not built. A POS Transaction Engine proposal is in the report and awaits owner approval. Promotion rules, a customer master, and GST settings forms were not added.
- Not owner-accepted. IMPLEMENTATION-006, 007, 008, 009, and 010 remain pending owner review. No commit or push was made. The hosts on ports 5000 and 5055 were not replaced.
- Evidence: `docs/governance/plugins/report/EAOS-IMPLEMENTATION-009-Report-012-A.md`. Serial host tests: 69 passed. `@eaos/application` tests: 40 passed. `@eaos/druchi-studio` tests: 356 passed.

## Record maintenance

Future changes must be appended with date, task/decision identifier,
concise change description, evidence reference and owner decision. Do
not rewrite historical acceptance evidence.
