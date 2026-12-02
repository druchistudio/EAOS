# EAOS-PRODUCT-001 — Repository readiness inspection

Read-only. No files were changed, and nothing was built, tested, migrated, or started. Findings below come from the working tree and source. Prior DEV-002 and DEV-003 reports are cited only as historical evidence and were not re-run.

## 1. Repository and working-tree baseline

| Item | Value |
|---|---|
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` (`dev-003 start`) |
| Tracking | Ahead of `origin/feature/EAOS-DEV-003` by 1 commit |
| Parent | `509ba28`, tag `EAOS-BASELINE-2026-12-01-POST-DEV002` |

**Working tree (executed: `git status`, `git diff --stat`):** 17 modified tracked files (+813 / −16) and 74 untracked paths. Uncommitted DEV-003 source and governance are intact.

Tracked modifications include governance registers, DruChi Elements specs, `pnpm-lock.yaml`, Studio `App.tsx` / `App.test.tsx` / `styles.css` / `tsconfig.tsbuildinfo`, and the design-token and `@eaos/ui` package exports. Untracked work is the DEV-003B–F reports and approvals, plus the token contract (`contract.ts`, `resolve.ts`, `validate.ts`), the Elements components under `src/shared/frontend/ui/src/`, and Studio previews/tests under `src/clients/web/druchi-studio/src/elements/`.

**Implemented but not verified this session:** that uncommitted tree is the current Elements implementation. Prior closeout reports say Studio tests, typecheck, and build passed. This inspection did not re-run them.

## 2. Existing application structure

There is one runnable web app. It is DruChi Studio, not a tenant application shell.

| Surface | Classification | What exists |
|---|---|---|
| DruChi Studio | **Implemented, previously verified (DEV-002 / DEV-003 reports); not re-verified now** | `src/clients/web/druchi-studio`. Entry: `index.html` → `src/main.tsx` → `App.tsx`. Vite port **5173**, `strictPort: true`. |
| Routing | **Partially implemented** | No React Router. `App.tsx` switches four sections in state: Overview, App Configuration, Theme Designer, Components. |
| Navigation | **Partially implemented** | Sidebar, top bar, and search are visual. “Data Models”, “Access Control”, Help, notifications, and the workspace switcher do not open other applications. |
| Dashboards | **Partially implemented** | Overview loads up to four platform App Configuration rows when `VITE_SAAS_MANAGEMENT_API_URL` is set. Other cards are static. |
| Application launcher | **Not implemented** | No registry, entitlement check, or launch action for Commerce, Academy, or Studio. |
| Authentication / tenant context | **Not implemented** in the browser | `@eaos/auth-client` exports two types. `@eaos/identity-ui-kit` exports a package name. No login, session, or tenant UI. |
| Tenant web client | **Not implemented** | `src/clients/web/application/README.md` only. |
| SMP web client | **Not implemented** | `src/clients/web/saas-management/README.md` only. |
| Desktop Tauri 2 | **Not implemented** | `src/clients/desktop/tauri-shell/README.md` only. No `src-tauri`. |
| Mobile Tauri 2 + Capacitor | **Not implemented** | `src/clients/mobile/tauri-capacitor-shell/README.md` only. |
| CLI / SDK / first-party plugins | **Not implemented** | `.gitkeep` only. |

**How products can be represented with the current architecture:** approved layout in `docs/architecture/EAOS-REPOSITORY-STRUCTURE.md` already separates them.

- **DruChi Studio** stays `src/clients/web/druchi-studio` (platform design workspace). It is the wrong host for POS.
- **DruChi Commerce and DruChi Academy** belong in the tenant client `src/clients/web/application`, calling **`EAOS.Host`**.
- Architecture v1.2 treats them as separate product database boundaries, composed from plugins (Catalog, Commerce, Academy). Those plugins are not in the repository.
- `EAOS.Runtime`, `EAOS.PluginPlatform`, `EAOS.Core`, and `EAOS.Metadata` are empty `net10.0` projects and are **not in `EAOS.sln`**. DTS-110 (draft, not implementation authority) requires explicit module registration. Nothing registers a product module today.
- “DruChi Commerce” in the Theme Designer is a static preview in `App.tsx`. Studio tests assert that the string “DruChi Commerce” does not appear as configuration data.

**Commands present (not executed):** root `pnpm dev | build | typecheck | lint`. Studio also has `vitest run`. There is no root `test` script. No `global.json`.

## 3. Existing backend and database capabilities

**Solution `EAOS.sln` (inspected):** `EAOS.Host`, `EAOS.SaaSManagement.Host`, `EAOS.SaaSManagement`, `EAOS.Contracts`, `EAOS.Infrastructure`, plus three App Configuration test projects. All target **`net10.0`**. EF Core SQL Server package is **10.0.15**.

| Capability | Classification |
|---|---|
| SaaS Management App Configuration API | **Implemented, previously verified; not re-verified now** |
| `EAOS.Host` tenant/product API | **Partially implemented** — health and platform info only |
| Production authentication and authorization | **Not implemented** |
| Development platform identity | **Implemented in source; runtime not checked** |
| Tenant resolution and tenant DB routing | **Not implemented** |
| Domain modules (catalog, inventory, sales, payments) | **Not implemented** |
| Repositories beyond App Configuration | **Not implemented** |
| Product / inventory / stock ledger / sales / payment / invoice schemas | **Not implemented** |

**`EAOS.SaaSManagement.Host`** (`http://localhost:5088` in `launchSettings.json`) maps:

- `GET /health`
- `GET/POST /api/v1/app-configurations`
- `GET/PUT /api/v1/app-configurations/{id}`
- `POST /api/v1/app-configurations/{id}/deprecate`

Platform owner only. Product and Tenant owner types return **501**. SQL check constraint `CK_AppConfiguration_PlatformOwner` allows only `OwnerType = 'Platform'`.

Development identity is server configuration in `appsettings.Development.json` (`DevelopmentIdentity:Enabled`, fixed actor and platform owner). It is refused outside Development. The browser does not send an owner or tenant id. Committed `appsettings.json` leaves the connection string empty and identity disabled.

**`EAOS.Host`** has no `launchSettings.json`, so its URL is not pinned. It exposes `GET /health`, `GET /api/v1/platform/info` (`configurationPersistence: tenant-scope-not-enabled`), and returns **501** for every `/api/v1/app-configurations` route. It does not reference Infrastructure or open a database.

**Database:** one EF context, `SaaSManagementDbContext`, schema `saas`, database name `SaaSManagementDB`. Tables from migration `20261122054806_InitialAppConfiguration`: `AppConfiguration` and append-only `AppConfigurationHistory`. Startup does not call `Migrate()`. Connection strategy: `ConnectionStrings__SaaSManagementDB`, otherwise the Development settings file. That file uses `localhost\SQLEXPRESS2019` with Windows authentication. **Unknown / requires runtime verification** whether that instance and database are still present. No tenant provisioning, no database-per-product selection, and no commerce schema anywhere in source or `docs/database/` (only `app-configuration-schema.md`).

Tests that exist and were **not executed:** `AppConfigurationServiceTests`, `AppConfigurationValueRulesTests`, `AppConfigurationPersistenceTests`, `AppConfigurationApiTests`. Persistence and API tests target SQL Server Express and will change a test database if run.

## 4. Existing DruChi Elements integration

**Partially implemented** in the working tree, and **previously reported verified** for Studio previews. The shell itself does not use the canonical theme engine.

| Package | Role |
|---|---|
| `@eaos/design-tokens` | Token contract, validation, `resolveTheme`, default colors. Uncommitted contract files. |
| `@eaos/ui` | Public Elements API: `Button`, `DataTable`, form controls, `Form` / `FieldArray` / `FormWizard`, `ThemeProvider`, `useTheme`. Peer React `^19`. `@tanstack/react-table` pinned at `9.3.1`. |
| Studio shell | Hand-built markup and `styles.css`. Theme Designer writes six values to `localStorage` key `eaos.studio.themeTokens.prototype.v1`. That store is separate from `ThemeProvider`. |
| Components section | `ButtonPreview`, `DataTablePreview`, and `FormsPreview` wrap previews in `ThemeProvider` with `admin` and `cms` contexts. |

`ThemeProvider` rejects a missing provider and does not infer context from the URL. A tenant theme context is not a supported value. App Configuration is API-backed and is not a theme store.

## 5. POS workflow gap analysis

Nothing in this workflow exists as application behavior or persistent commerce data. Elements can draw the screens. They do not perform the transactions.

| Step | Classification | Reuse | Required |
|---|---|---|---|
| 1. Open DruChi Commerce from the EAOS shell | **Not implemented** | Studio shell pattern only | Tenant application launcher and a real Commerce route |
| 2. View and search products | **Not implemented** | `DataTable`, `ApiClient` | Product query API and table |
| 3. Create a product | **Not implemented** | `Form`, inputs, validation helpers | Product command API |
| 4. Receive stock | **Not implemented** | Form + API error pattern | Receipt document and stock increase |
| 5. Open POS | **Not implemented** | Shell layout | POS route |
| 6. Add products to the cart | **Not implemented** | None | Cart state tied to real products |
| 7. Tax, discount, payable | **Not implemented** | None | Server-side calculation stored with the sale |
| 8. Cash payment | **Not implemented** | None | Payment persisted with the sale |
| 9. Sales invoice | **Not implemented** | DataTable/detail layout | Invoice written and readable after payment |
| 10. Inventory deduction | **Not implemented** | None | Ledger entry in the same transaction as the sale |
| 11. Sales/daybook report | **Not implemented** | `DataTable` | Query over persisted sales |

Do not put these rows in `SaaSManagementDB`. Architecture keeps Commerce in its own product database, separate from Academy and from SMP.

## 6. Reusable components and services

Safe to build on:

- Studio visual shell as a **pattern**, not as the POS host: `App.tsx`, `styles.css`.
- `@eaos/ui` DataTable, Form family, Button, ThemeProvider.
- `@eaos/design-tokens` resolver.
- `@eaos/api-client` (`GET` / `POST` / `PUT`, ETag, correlation id, problem details).
- App Configuration vertical slice as the persistence pattern: contracts, service, EF store, SQL Server migration, Problem Details, development-only server identity.
- Host split: SMP stays on `EAOS.SaaSManagement.Host`; product APIs belong on `EAOS.Host`.

Not reusable as commerce functionality: Theme Designer preview, Overview stats, auth-client types, empty Core/Runtime/PluginPlatform/Metadata projects, desktop and mobile READMEs.

## 7. Exact files that matter

**Shell and integration**

- `src/clients/web/druchi-studio/src/main.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx`
- `src/clients/web/druchi-studio/src/services/appConfigurationApi.ts`
- `src/clients/web/druchi-studio/vite.config.ts`
- `src/clients/web/druchi-studio/.env.development`
- `package.json`, `pnpm-workspace.yaml`

**Elements**

- `src/shared/frontend/ui/src/index.ts` and the component files beside it
- `src/shared/frontend/design-tokens/src/index.ts`, `contract.ts`, `resolve.ts`, `validate.ts`
- `src/shared/frontend/ui/src/theme-context.tsx`

**Backend and database**

- `EAOS.sln`
- `src/server/EAOS.Host/Program.cs`
- `src/server/EAOS.SaaSManagement.Host/Program.cs`
- `src/server/EAOS.SaaSManagement.Host/AppConfiguration/AppConfigurationApi.cs`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationService.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementDbContext.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/SaaSManagementConnection.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/20261122054806_InitialAppConfiguration.cs`
- `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`
- `src/server/EAOS.SaaSManagement.Host/Properties/launchSettings.json`

**Boundaries that are documentation only**

- `src/clients/web/application/README.md`
- `src/clients/desktop/tauri-shell/README.md`
- `src/clients/mobile/tauri-capacitor-shell/README.md`
- `src/server/EAOS.Core/README.md`, `EAOS.Runtime/README.md`, `EAOS.PluginPlatform/README.md`, `EAOS.Metadata/README.md`
- `docs/architecture/EAOS-REPOSITORY-STRUCTURE.md`
- `docs/architecture/EAOS-v1-architecture-v1.2.md` (Commerce and Academy product boundaries)
- `docs/specifications/backend-api/DTS-110-backend-composition-and-module-registration.md` (draft)

## 8. Recommended minimal implementation sequence

Preserve the uncommitted DEV-003 tree. Do not reset, stash, or rewrite Studio Elements files.

1. Add the tenant web app at `src/clients/web/application` with an explicit launcher. Entries: DruChi Commerce (enabled), DruChi Academy (visible, unavailable), DruChi Studio (link to the existing Studio origin, not embedded POS).
2. Compose one first-party Commerce module into `EAOS.Host` by direct project reference. Leave dynamic plugin loading alone. `EAOS.Runtime` and `EAOS.PluginPlatform` can stay empty until a later increment.
3. Add a Commerce SQL Server database, separate from `SaaSManagementDB`, with product, stock receipt, stock ledger, sale, sale line, cash payment, and invoice. One transaction must commit the sale, cash payment, invoice, and stock deduction together.
4. Expose those operations on `EAOS.Host`. Calculate tax, discount, and payable on the server and store the results.
5. Build Commerce screens with `@eaos/ui` and `ThemeProvider`: product list/search, product form, stock receipt, POS cart, invoice, stock balance, daybook.
6. For local demonstration, use a server-configured development tenant context on `EAOS.Host`, same idea as `DevelopmentIdentity`. Do not accept a tenant id from the browser.
7. Prove the eleven steps against that database in the browser. Desktop and mobile shells stay out of this slice.

## 9. Risks, blockers, and infrastructure

- **Blocker:** no tenant identity, no tenant database router, and no commerce schema. A local development tenant context has to be an explicit implementation decision.
- **Blocker:** Commerce, Academy, and Studio cannot be launched. The launcher and Commerce module are new work.
- **Risk:** 17 modified and 74 untracked paths. A broad format, lockfile refresh, or solution rewrite can destroy DEV-003.
- **Risk:** `EAOS.Host` has no pinned URL and no database. SaaS Management will not serve configuration if `localhost\SQLEXPRESS2019` or `SaaSManagementDB` is unavailable. **Unknown until runtime.**
- **Risk:** historical verification used SQL Server 2019 Express 15.0.2000.5, not SQL Server 2025. This inspection did not connect.
- **Risk:** no `global.json`. The machine must already have the .NET 10 SDK, pnpm, and Node. Versions were not checked.
- **Risk:** Theme Designer local tokens and Elements `ThemeProvider` are two different theme systems. POS should use `ThemeProvider` only.
- **Risk:** DTS-110 is still a draft. Explicit host composition matches it. Inventing a plugin loader would not.
- **Infrastructure for the slice:** SQL Server Express, a new Commerce database, `EAOS.Host`, and the tenant web app on a second Vite port. Tauri, Capacitor, production login, and SMP UI are not required to demonstrate POS on the web.

## 10. Commands to launch what exists locally

Inspected from scripts and launch settings. Not executed in this inspection.

```powershell
pnpm dev
```

Starts DruChi Studio at `http://localhost:5173` (`@eaos/druchi-studio`, Vite). App Configuration calls `http://localhost:5088` when `.env.development` is present.

```powershell
dotnet run --project src/server/EAOS.SaaSManagement.Host
```

SaaS Management API at `http://localhost:5088`. Needs the Development connection string and an existing `SaaSManagementDB`. This process does not apply migrations.

```powershell
dotnet run --project src/server/EAOS.Host
```

Tenant host. Repository does not define its URL. It does not serve Commerce.

Studio tests, if needed later: `pnpm --filter @eaos/druchi-studio test`. That command was not run. .NET tests were not run because the SQL-backed ones can create or change databases.

The inspection itself did not start implementation or change application source. This file is the saved copy of that report.
