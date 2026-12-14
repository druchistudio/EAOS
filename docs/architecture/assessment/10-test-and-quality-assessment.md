# 10 — Test and Quality Assessment

## Execution statement

**No test suite was executed in this audit.**

Reason: `EAOS.Host.Tests`, `EAOS.SaaSManagement.ApiTests`, and `EAOS.AppConfiguration.PersistenceTests` construct SQL Server databases or call `TenantSqlDatabase.CreateIfMissing` when they run. `SqlExpressFixture` creates `SaaSManagementDB_DEV002_PersistenceTests`. `ApiSqlFixture` creates `SaaSManagementDB_DEV002_ApiTests`. Running them can create catalogs, insert rows, and drop test databases. That violates the audit rule against database modification.

In-memory projects (`EAOS.Contracts.Tests`, `EAOS.ModulePlatform.Tests`, `EAOS.PluginPlatform.Tests`, `EAOS.AppConfiguration.UnitTests`) and Vitest files were also left unexecuted so this report does not mix a partial pass with an unrun host suite. Pass, fail, and skip counts below are **not executed** for every suite. Last verifiable evidence is source text on 11 December 2026.

Counts:

- `[Fact]` and `[Theory]` are attribute occurrences. A `[Theory]` is one attribute, not one row per case.
- Frontend counts are occurrences of `it(` or `test(` in `*.test.ts` and `*.test.tsx`.

## Totals

| Kind | Count | Passed | Failed | Skipped | Not executed |
|---|---|---|---|---|---|
| xUnit `[Fact]` | 372 | Unknown | Unknown | Unknown | 372 |
| xUnit `[Theory]` | 20 | Unknown | Unknown | Unknown | 20 |
| Frontend `it` / `test` | 438 | Unknown | Unknown | Unknown | 438 |

There is no Playwright or Cypress project. Browser-like coverage in source is Vitest with Testing Library (`jsdom`). That is not end-to-end evidence.

## Backend projects

| Project | Facts | Theories | Classification | SQL if run |
|---|---|---|---|---|
| `tests/server/EAOS.Host.Tests` | 102 | 0 | API, identity, tenant, metadata, commerce | Yes for files that open SQL or the host factory |
| `tests/contracts/EAOS.Contracts.Tests` | 183 | 17 | Unit: metadata, plugins, applications, spatial | No SQL fixture found |
| `tests/server/EAOS.ModulePlatform.Tests` | 40 | 0 | Unit: registry, lifecycle, dependencies | No SQL fixture found |
| `tests/server/EAOS.PluginPlatform.Tests` | 9 | 0 | Unit: `FirstPartyPluginRegistry` | No SQL fixture found |
| `tests/server/EAOS.AppConfiguration.UnitTests` | 20 | 3 | Unit: configuration and themes | No SQL fixture found |
| `tests/integration/EAOS.SaaSManagement.ApiTests` | 11 | 0 | API integration | Yes (`ApiSqlFixture` on the app-configuration class). `DevelopmentApplicationContextApiTests` (6 facts) uses `WebApplicationFactory` and does not take that fixture. |
| `tests/integration/EAOS.AppConfiguration.PersistenceTests` | 7 | 0 | Database integration | Yes |

### Host test files (fact counts)

| File | Facts | Area |
|---|---|---|
| `PlatformAuthoringServiceTests.cs` | 11 | Authoring |
| `PlatformAuthoringApiTests.cs` | 9 | API |
| `CommerceCatalogueInventoryTests.cs` | 7 | Commerce, SQL |
| `IntegrationTestDatabaseLifecycleTests.cs` | 5 | Database lifecycle |
| `RuntimeMetadataTests.cs` | 5 | Metadata |
| `ControlPlaneIsolationTests.cs` | 5 | Tenant isolation |
| `IdentityAuthenticationTests.cs` | 5 | Identity |
| `PluginCatalogueTests.cs` | 5 | Plugins |
| `TenantSqlDatabaseTests.cs` | 4 | Database |
| `IdentityIntegrationTests.cs` | 4 | Token validation in process |
| `IdentityProductionConfigurationTests.cs` | 4 | Configuration |
| `AuthorizationTests.cs` | 4 | Authorization |
| `ListViewEngineTests.cs` | 4 | List engine |
| `CatalogueModelStoreTests.cs` | 4 | Metadata |
| `TenantProvisioningTests.cs` | 3 | Provisioning |
| `DevelopmentIdentityProvisionerTests.cs` | 3 | Identity |
| `ApplicationLaunchTests.cs` | 3 | Tenant launch |
| `SmpIdentityInitializationTests.cs` | 2 | SMP identity |
| `PaymentVerificationTests.cs` | 2 | Payments |
| `OnboardingServiceTests.cs` | 2 | Onboarding |
| `OnboardingApiTests.cs` | 2 | API |
| `IdentityBoundaryTests.cs` | 2 | Isolation |
| `IdentityApplicationServiceTests.cs` | 2 | Identity |
| `CommerceRuntimeTests.cs` | 2 | Commerce runtime |
| `SmpAuthorizationTests.cs` | 1 | SMP auth |
| `CatalogueRuntimeSourceTests.cs` | 1 | Catalogue source |
| `ManagementConsoleTests.cs` | 1 | SMP |

`IdentityIntegrationTests` does not itself open SQL. It lives in the host test project.

Module platform files: `ModuleDependencyResolverTests` 13, `ModuleRegistryTests` 10, `ModuleLifecycleTests` 9, `ApplicationInstanceModuleTests` 7, `CommerceCapabilityValidationTests` 1.

## Frontend concentrations

Largest source files by `it` / `test` occurrences:

| File | Calls | Area |
|---|---|---|
| `druchi-studio/.../platform-workbench.test.tsx` | 41 | Studio authoring |
| `druchi-studio/.../form-state.test.ts` | 29 | Form state |
| `druchi-studio/.../data-table.test.tsx` | 19 | DataTable |
| `druchi-studio/.../form-presentation.test.tsx` | 19 | Forms |
| `druchi-studio/.../treatment-engine.test.tsx` | 18 | Theme treatment |
| `druchi-studio/.../admin-layout.test.tsx` | 15 | Layout |
| `druchi-studio/.../form-composition.test.tsx` | 15 | Forms |
| `druchi-studio/.../form-controls.test.tsx` | 14 | Forms |
| `entity-workspace/workspace.test.ts` | 11 | Workspace |
| `druchi-studio/.../date-time-controls.test.tsx` | 11 | Controls |
| `application/.../list-view.test.tsx` | 9 | List engine |

Application runtime, login, and onboarding tests exist and are smaller (`login-kit.test.tsx` 2, `onboarding.test.tsx` 2, `authenticationReconciliation.test.ts` 4, `authorization.test.ts` 4, `instanceDatabase.test.ts` 4).

## Classification against the audit list

| Class | Present in source | Executed |
|---|---|---|
| Unit | Contracts, module platform, plugin registry, app-configuration unit, some host tests that do not open SQL | No |
| Integration | Persistence project, API SQL collection, host tests that create tenant databases | No |
| API | Host `WebApplicationFactory` tests, SaaS API tests | No |
| Frontend | Vitest files listed above | No |
| Database | Tenant SQL tests, persistence tests, migration lifecycle tests | No |
| Multi-tenant isolation | `ControlPlaneIsolationTests`, `TenantProvisioningTests`, `ApplicationLaunchTests` | No |
| Identity isolation | `IdentityBoundaryTests`, `SmpAuthorizationTests`, `IdentityAuthenticationTests` | No |
| Plugin lifecycle | `ModuleLifecycleTests`, `PluginCatalogueTests`, registry tests | No |
| Metadata | Contract metadata tests, `RuntimeMetadataTests`, `ListViewEngineTests` | No |
| Subscription | No dedicated project. Payment and commerce runtime tests are the nearest | No |
| End-to-end | None | No |

## Coverage limitations

- No coverage number exists for this audit because the suites were not run and no coverage file was read as a current result.
- Host business rules are tested mostly through the host assembly (`InternalsVisibleTo`), which couples tests to internal types.
- Plugin isolation is tested as schema-name checks and in-memory lifecycle, not as separate plugin assemblies.
- Offline sync is not covered by a device test.
- Payment header authorization may be covered by `PaymentVerificationTests`. The file was not opened line by line for every assertion. Presence of 2 facts is not a pass.
- Frontend tests run in jsdom. They do not prove the 800px card layout in a browser. The breakpoint constant and the branch are in source (`listPresentation.ts`, `MenuList.tsx`).
- Governance reports under `docs/governance/reports` claim prior results. Those documents are documentation-only and are not repeated here as current pass counts.

## Untested critical paths (no test, or test not run)

The following paths have no executed evidence. Some have source tests that were not run. Where no test file was found, that is stated.

| Path | Test file found | Risk if the source is wrong |
|---|---|---|
| Payment header gate | `PaymentVerificationTests.cs` exists, not run | Critical |
| SQL login versus runtime JSON principal | Identity tests and authorization tests exist separately. A test that a SQL access token calls commerce was not identified. | Critical |
| Unauthenticated provision | `OnboardingApiTests.cs` exists, not run | Critical |
| `CREATE DATABASE` failure halfway | Lifecycle tests exist, not run | High |
| Plan date expiry | No test found, and no implementation found | High (missing feature) |
| Academy fee to ledger balance | Record append exists. No balance test identified. | Medium |
| Tailwind prefix | No test can pass the approved prefix because the prefix is absent | Process gap |
| Tauri and Capacitor shells | No test project | The shells do not exist |
| Browser SQLite | `instanceDatabase.test.ts` covers the in-memory map | Offline isolation unproven on a device |

## Quality observations from source, not from a run

- `TreatWarningsAsErrors` is false (`Directory.Build.props`).
- Studio `package.json` uses `"latest"` for React, Vite, TypeScript, and Tailwind. The application package pins versions. Reproducible Studio builds are **NEEDS_VERIFICATION**.
- `tsconfig.tsbuildinfo` files are modified in the working tree. They are build artifacts, not product evidence.
