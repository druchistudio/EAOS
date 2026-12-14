# 01 — Repository Inventory

Evidence date: 11 December 2026. Inspection target: working tree on `feature/EAOS-PRODUCT-001` at HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`, plus uncommitted files. Status labels describe source presence, not a passed test run.

## Top-level layout

| Path | Responsibility | Status |
|---|---|---|
| `EAOS.sln` | Visual Studio solution. Hosts, contracts, infrastructure, plugin platform, module platform, geometry, and test projects. | Implemented |
| `Directory.Build.props` | `TargetFramework` `net10.0`, nullable enabled. | Implemented |
| `package.json` | Root package `eaos` 0.1.0. Scripts delegate to pnpm filters. | Implemented |
| `pnpm-workspace.yaml` | `src/clients/web/*`, `src/shared/frontend/*`. | Implemented |
| `src/server` | .NET projects. | Mixed |
| `src/clients/web` | React applications. | Partial |
| `src/clients/desktop` | Tauri shell README only. | Placeholder |
| `src/clients/mobile` | Tauri + Capacitor shell README only. | Placeholder |
| `src/shared/frontend` | DruChi Elements and small client kits. | Partial |
| `src/shared/authorization` | Authorization vectors JSON and related contract material. | Partial |
| `src/plugins/first-party` | `.gitkeep` only. No plugin projects. | Placeholder |
| `src/cli` | `.gitkeep` only. | Placeholder |
| `src/sdk` | `.gitkeep` only. | Placeholder |
| `tests` | xUnit projects. | Implemented as source |
| `docs` | Governance, specifications, and this assessment. | Documentation |
| `deploy`, `tools`, `data` | Present on disk. Not treated as application runtime proof. | Unknown without a runtime trace |

`EAOS.Core`, `EAOS.Metadata`, and `EAOS.Runtime` exist as directories and are **not** members of `EAOS.sln` (solution search for those names returned no project entries; `EAOS.Geometry` is the only similarly named project that is included).

## Backend projects

| Project | Location | Technology | Responsibility | Dependencies | Status | Evidence |
|---|---|---|---|---|---|---|
| EAOS.Host | `src/server/EAOS.Host` | ASP.NET Core, net10.0, Web SDK | Composition root: minimal APIs for onboarding, identity, commerce, runtime, access, payments, management, authoring | Contracts, Infrastructure, ModulePlatform, PluginPlatform. Packages: Sqlite 10.0.0, OpenIdConnect 8.14.0, Jwt 8.14.0, ProtectedData 10.0.0 | Implemented | `EAOS.Host.csproj`; `Program.cs` |
| EAOS.Contracts | `src/server/EAOS.Contracts` | net10.0 class library | Metadata, plugin, module, identity, and app-configuration contracts | None | Implemented | `EAOS.Contracts.csproj`; `Metadata/`, `Plugins/`, `Modules/`, `Identity/` |
| EAOS.Infrastructure | `src/server/EAOS.Infrastructure` | net10.0, EF Core SqlServer 10.0.15 | SaaS app-configuration persistence, theme persistence, connection resolver | Contracts, SaaSManagement | Implemented | `AppConfiguration/`, `Themes/` |
| EAOS.SaaSManagement | `src/server/EAOS.SaaSManagement` | net10.0 | App-configuration and theme catalogue services | Contracts | Implemented | `AppConfiguration/`, `Themes/` |
| EAOS.SaaSManagement.Host | `src/server/EAOS.SaaSManagement.Host` | ASP.NET Core Web | Second host for SaaS configuration and themes | Contracts, SaaSManagement, Infrastructure | Partial | `Program.cs`. Empty connection string registers throwing stores. |
| EAOS.ModulePlatform | `src/server/EAOS.ModulePlatform` | net10.0 | In-memory module registry, dependency resolver, lifecycle | Contracts | Partial | `Registration/`, `Resolution/`, `Lifecycle/`, `Instances/` |
| EAOS.PluginPlatform | `src/server/EAOS.PluginPlatform` | net10.0 | In-memory `FirstPartyPluginRegistry` | Contracts | Partial | `Registration/FirstPartyPluginRegistry.cs`; README lines 5–9 list excluded behaviors |
| EAOS.Geometry | `src/server/EAOS.Geometry` | net10.0, NetTopologySuite 2.6.0 | Planar spatial validity adapter | Contracts | Partial | `NtsPlanarValidityAdapter.cs`. Not called from `EAOS.Host`. |
| EAOS.Core | `src/server/EAOS.Core` | net10.0 | Reserved boundary | None | Placeholder | `README.md`: “Implementation will be added in its bounded task.” No `.cs` files. |
| EAOS.Metadata | `src/server/EAOS.Metadata` | net10.0 | Reserved name. README points at `EAOS.Contracts.Metadata`. | None | Placeholder | `README.md`. No `.cs` files. |
| EAOS.Runtime | `src/server/EAOS.Runtime` | net10.0 | Reserved boundary | None | Placeholder | `README.md`. No `.cs` files. |

The approved names EAOS.ControlPanel, DruChi Commerce, DruChi Academy, and DruChi Studio do not exist as separate .NET projects. Commerce and Academy are catalogue application codes inside `EAOS.Host`. Studio is the React app `src/clients/web/druchi-studio` plus authoring endpoints on the same host. SMP is `EAOS.SaaSManagement` plus the Studio management console.

## Frontend packages

| Package | Location | Technology | Responsibility | Dependencies | Status | Evidence |
|---|---|---|---|---|---|---|
| `eaos` | repository root | pnpm | Workspace scripts | Workspace packages | Implemented | `package.json` |
| `@eaos/application` | `src/clients/web/application` | React 19, Vite, TypeScript, Tailwind 4 | Tenant application shell: entry, onboarding, runtime engines | `@eaos/ui`, `@eaos/entity-workspace`, `@eaos/identity-ui-kit` | Partial | `package.json`, `src/engines`, `src/entry` |
| `@eaos/druchi-studio` | `src/clients/web/druchi-studio` | React, Vite, TypeScript, Tailwind 4 | Studio authoring, theme builder, SMP sign-in, management console, payment verification UI | `@eaos/ui`, `@eaos/design-tokens`, `@eaos/entity-workspace`, `@eaos/identity-ui-kit` | Partial | `src/platform`, `src/management`, `src/auth` |
| `@eaos/ui` | `src/shared/frontend/ui` | React, TanStack Table | Button, DataTable, form controls, theme context | design tokens consumed via CSS variables | Implemented | `src/button.tsx`, `src/data-table.tsx`, `src/index.ts` |
| `@eaos/design-tokens` | `src/shared/frontend/design-tokens` | TypeScript | Token dictionary and typography roles | None | Implemented | `src/contract.ts`, `src/theme-definition.ts` |
| `@eaos/identity-ui-kit` | `src/shared/frontend/identity-ui-kit` | React | `LoginKit`, password policy text and checks | UI package | Implemented | `src/LoginKit.tsx`, `src/passwordPolicy.ts` |
| `@eaos/entity-workspace` | `src/shared/frontend/entity-workspace` | TypeScript / React | Workspace chrome, presentation resolver, in-memory ports | UI | Partial | `src/index.ts`, `src/ui/shell.tsx` |
| `@eaos/api-client` | `src/shared/frontend/api-client` | TypeScript | HTTP client helper | None | Partial | Package present. Application engines also call APIs directly. |
| `@eaos/auth-client` | `src/shared/frontend/auth-client` | TypeScript | `IdentityAudience`, `IdentitySessionDescriptor` only | None | Placeholder | `src/index.ts` |
| `@eaos/utilities` | `src/shared/frontend/utilities` | TypeScript | `isNonEmpty` | None | Placeholder | `src/index.ts` |

There is no `src/clients/web/saas-management` package. SMP UI is inside DruChi Studio.

Desktop: `src/clients/desktop/tauri-shell/README.md` only. No `Cargo.toml`, `src-tauri`, or `package.json`.

Mobile: `src/clients/mobile/tauri-capacitor-shell/README.md` only. No Capacitor config.

## Test projects

All test projects target `net10.0` and use xUnit. Counts are `[Fact]` / `[Theory]` attributes in source. Theories are not expanded into cases. No suite was executed. See [10-test-and-quality-assessment.md](10-test-and-quality-assessment.md).

| Project | Location | Attributes | Touches SQL if run |
|---|---|---|---|
| EAOS.Host.Tests | `tests/server/EAOS.Host.Tests` | 102 Fact | Yes for the majority of files that construct `TenantSqlDatabase` or `WebApplicationFactory<Program>` |
| EAOS.Contracts.Tests | `tests/contracts/EAOS.Contracts.Tests` | 183 Fact, 17 Theory | No fixture found |
| EAOS.ModulePlatform.Tests | `tests/server/EAOS.ModulePlatform.Tests` | 40 Fact | No fixture found |
| EAOS.PluginPlatform.Tests | `tests/server/EAOS.PluginPlatform.Tests` | 9 Fact | No fixture found |
| EAOS.AppConfiguration.UnitTests | `tests/server/EAOS.AppConfiguration.UnitTests` | 20 Fact, 3 Theory | No fixture found |
| EAOS.SaaSManagement.ApiTests | `tests/integration/EAOS.SaaSManagement.ApiTests` | 11 Fact | Yes. `ApiSqlFixture` creates `SaaSManagementDB_DEV002_ApiTests` |
| EAOS.AppConfiguration.PersistenceTests | `tests/integration/EAOS.AppConfiguration.PersistenceTests` | 7 Fact | Yes. `SqlExpressFixture` creates `SaaSManagementDB_DEV002_PersistenceTests` |

Frontend: 438 occurrences of `it(` or `test(` under `*.test.ts` and `*.test.tsx`. Not executed.

## Dependency direction

Observed project references:

```
EAOS.Host
  → EAOS.Contracts
  → EAOS.Infrastructure → EAOS.Contracts, EAOS.SaaSManagement → EAOS.Contracts
  → EAOS.ModulePlatform → EAOS.Contracts
  → EAOS.PluginPlatform → EAOS.Contracts

EAOS.SaaSManagement.Host
  → EAOS.Contracts, EAOS.SaaSManagement, EAOS.Infrastructure

EAOS.Geometry → EAOS.Contracts
```

No project-reference cycle was found among these csproj files.

`EAOS.Host` does not reference `EAOS.Core`, `EAOS.Metadata`, `EAOS.Runtime`, or `EAOS.Geometry`. Spatial validation therefore cannot run on the host request path unless duplicated elsewhere. Search found the adapter only in `EAOS.Geometry`.

## Duplicate, legacy, and overlapping responsibilities

| Overlap | What exists | Assessment |
|---|---|---|
| Plugin platform vs module platform | `PluginManifest` + `FirstPartyPluginRegistry` (authoring validation). `ModuleManifest` + `ModuleRegistry` + `ModuleLifecycle` (onboarding). `ApplicationInstanceModules` (tests only). | Three selection models for the same plugin ids. The host request path uses the module types built from `PlatformCatalogue`. |
| Metadata contract vs runtime catalogue | `EntityPayload` in contracts. `RuntimeEntity` in the host. | Authoring writes the contract shape to JSON files. The application reads `RuntimeContribution`. They are not the same execution path. |
| Two hosts | `EAOS.Host` and `EAOS.SaaSManagement.Host` | App configuration that returns 501 on `EAOS.Host` is implemented on the SaaS host. |
| Two `AppConfiguration` tables | `saas.AppConfiguration` (EF) and `platform.AppConfiguration` (tenant SQL) | Different shapes. Same name. |
| Identity vs access control | SQL `AspNetUsers` and `access-control.json` | See identity report. |
| List query | `RuntimeListEngine` (C#) and `applyListQuery` (TypeScript) | Both implement filter, sort, and page. The screen uses the server page. |
| Form chrome | `EntityPresentationResolver.cs` and `presentation/resolve.ts` | Duplicated resolution. |
| Local HTML tables | Studio workbench, entity authoring, theme builder, app configuration, and runtime form sheets | Shared `DataTable` exists and is used by the list engine. These screens still render `<table>`. |

## Abandoned or empty boundaries

| Path | Evidence | Classification |
|---|---|---|
| `src/server/EAOS.Core` | README only | Reserved, not abandoned code |
| `src/server/EAOS.Metadata` | README only | Reserved |
| `src/server/EAOS.Runtime` | README only | Reserved |
| `src/plugins/first-party/.gitkeep` | No source | Empty slot for first-party plugins |
| `src/cli/.gitkeep`, `src/sdk/.gitkeep` | No source | Empty slots |
| Desktop and mobile READMEs | No application manifest | Scaffolding text |

No second copy of a completed commerce or academy codebase was found. There is no legacy solution file besides `EAOS.sln`.

## Coupling

`EAOS.Host/PlatformFoundation` is the coupling center. It contains control-plane SQL, tenant SQL, identity SQL, catalogue SQL, commerce stores, runtime metadata, onboarding, payments, and management. A change to catalogue storage is a change to the host assembly. Plugin code cannot be loaded or versioned independently because there is no plugin assembly.

`InternalsVisibleTo` exposes host internals to `EAOS.Host.Tests` (`EAOS.Host.csproj`). That is a test seam, not a product boundary.

## Configuration files inspected

| File | Finding |
|---|---|
| `src/server/EAOS.Host/appsettings.json` | No `ConnectionStrings` section. `TenantDatabases:ConnectionString` absent. Identity authority and audience empty in the committed file. |
| `src/server/EAOS.Host/appsettings.Development.json` | Development CORS and trusted proxies. `DevelopmentIdentity:Enabled` is false in the committed development file (not overridden there). |
| `src/server/EAOS.SaaSManagement.Host/appsettings.json` | `ConnectionStrings:SaaSManagementDB` is an empty string. |
| `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json` | Connection string present. Windows integrated security. Database name `SaaSManagementDB`. No password in the file. The value is not copied here. |

`SaaSManagementConnection.Resolve` (`src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementConnection.cs`) reads `ConnectionStrings__SaaSManagementDB`, then walks to the SaaS host Development appsettings. Tenant provisioning uses `TenantDatabases:ConnectionString` when set, otherwise that same connection with the catalog replaced (`TenantDatabaseOptions`).

## Documentation-only inventory

`docs/governance` and `docs/governance/reports` contain many completion reports. They were not used as proof that a feature runs. Where a report and the source disagree, this assessment follows the source.

`docs/database/SaaSManagementDB-Structure.md` describes a past catalog read on 10 December 2026. It is documentation-only evidence. This audit did not reconnect to that database.
