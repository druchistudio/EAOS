# EAOS-IMPLEMENTATION-009 Report

**Task:** SQL-backed control plane, multi-application SaaS, and instance isolation
**Date:** 8 December 2026
**Branch:** `feature/EAOS-PRODUCT-001`
**HEAD:** `943de9f` (`dev-003 pahse2`)
**Status:** Implemented — pending owner review. Not owner-accepted.
**COM-003A through COM-003F:** unchanged. COM-003G was not reintroduced.
**EAOS-IMPLEMENTATION-006, 007, and 008:** statuses unchanged. All remain pending owner review.

Stage 1 audit: `docs/governance/reports/EAOS-IMPLEMENTATION-009-STAGE-1-PERSISTENCE-AUDIT.md`.

## 1. Implemented capabilities

- `SaaSManagementDB` schema `control` stores tenants, tenant applications, checkouts, instances, instance plugins, domains, invoices, payments, plan revisions, connection profiles, and management audit for the foundation directory in use.
- The same admin email reuses one tenant when the organization name matches. A different organization name for that email is rejected.
- Commerce and Academic instances under one tenant keep separate subscriptions, plugin selections, subdomains, and SQL Server databases.
- Request host resolution uses the registered domain. Product root domains do not select a tenant database. Unknown, unverified, suspended, and ambiguous hosts are rejected. `X-Forwarded-Host` is ignored unless the remote address is in `PlatformFoundation:TrustedProxies`.
- Custom domains start unverified. Confirmation requires the observed TXT value to equal the issued token. No DNS or certificate check is claimed.
- `AutomaticDatabase` creates the instance database and runs the existing migration and initialization pipeline. `PreCreatedDatabase` never calls `CREATE DATABASE`. Changing an instance mode does not create, drop, or move a database.
- A completed instance whose assigned database is missing is stored as `RecoveryRequired` and is not recreated. Opening the management database list performs that check.
- Each device instance can open `{instanceId}.sqlite`, bound to that tenant, application, and instance. A copied file with a different binding is rejected. Desktop window ids are bound to one instance in `DesktopWindowRegistry`.
- Studio and SMP navigation are selected with `VITE_EAOS_ENTRY`. Unset remains the combined shell so existing tests keep every section.

## 2. Persistence

Schema ensure is `ControlPlaneDatabase.EnsureSchema`. The recorded migration id is `20261208193000_ControlPlane` when the SaaS Management history table exists. Writes take the transaction lock `eaos-control-write`.

`OnboardingStore` uses SQL when `SaaSManagementConnection.Resolve()` succeeds. It falls back to JSON only when that resolution throws `InvalidOperationException`. An existing `control-plane.json` is imported once and renamed `control-plane.json.imported`.

`OnboardingStore.ResetDevelopmentStore` requires the phrase `RESET-DEVELOPMENT-CONTROL-PLANE`, catalog `SaaSManagementDB`, and `ASPNETCORE_ENVIRONMENT=Development`. It is not called at startup and has no HTTP route.

Memberships, roles, sessions, and queued commands remain in `access-control.json`. Operational Commerce and Academic catalogues remain `PlatformCatalogue`. Plugin authoring drafts remain JSON. AppConfiguration and themes remain schema `saas`.

## 3. What was verified

Live host: `http://127.0.0.1:5055`, content root `src/server/EAOS.Host`, rebuilt from `.runtime/impl009-build`. Port 5000 is still the earlier host process and was not replaced.

- Tenant `tenant-11306bd2` (Live North, `live-north@example.com`) has Commerce instance `commerce-e70f1bdd` and Academic instance `academy-313d334c`.
- Databases: `EAOS_commerce_tenant11306bd2_commercee70f1bdd` and `EAOS_academy_tenant11306bd2_academy313d334c`. Both `AutomaticDatabase`, `Verified`, `Completed`.
- Host `commerce-e70f1bdd.commerce.localhost` resolves that Commerce database. `commerce.localhost` resolves as `product-root` with no database. `missing.commerce.localhost` returns 404.
- After a host restart, the same Commerce instance and database resolved. `src/server/EAOS.Host/data/platform-foundation/control-plane.json` is absent.
- Launch of `commerce-01f9ac84` returned `recovery-required` and did not recreate `EAOS_commerce_tenant577feefb_commerce01f9ac84`.
- The database list then stored `RecoveryRequired` / `Unavailable` for the other dropped completed databases that were still marked `Completed`. The two Live North databases stayed `Completed` / `Verified`.
- SMP at `http://127.0.0.1:5178/tenants` listed Live North with application count 2 and instance count 2, plus the imported tenants. `/databases` listed the assigned database names. Studio at `http://127.0.0.1:5173/tenants` reports that no Studio page is registered there.
- Customer registration at `http://127.0.0.1:5174/onboarding` loaded Commerce and Academic, the Starter, Growth, and Commerce Plus prices, and the paid-plugin prices from the host. Review created invoice `inv-d7c206db` for USD 49.00. The browser was not used to submit payment proof.
- Management CORS preflight for `/api/v1/platform/management` now allows the Studio origin and the platform actor headers. Before this change the preflight used the tenant policy and the browser reported `Failed to fetch`.

The 11 databases named in specification section 2.2 were dropped with exact `QUOTENAME` names on `localhost\SQLEXPRESS2019` after the Live North provision. `SaaSManagementDB` was not dropped. No wildcard delete was used.

## 4. Commands and URLs

The process holding port 5000 must be stopped before a normal `dotnet run` of EAOS.Host can copy into `src/server/EAOS.Host/bin`. Until then, the rebuilt host is:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://127.0.0.1:5055"
$env:ASPNETCORE_CONTENTROOT = "d:\GitHub\EAOS\DruChi-EAOS\src\server\EAOS.Host"
dotnet exec d:\GitHub\EAOS\DruChi-EAOS\.runtime\impl009-build\EAOS.Host.dll
```

Point the clients at that host while port 5000 is the previous process:

```powershell
$env:VITE_EAOS_HOST_URL = "http://127.0.0.1:5055"
pnpm --filter @eaos/druchi-studio dev
pnpm --filter @eaos/druchi-studio dev:smp
pnpm --filter @eaos/application dev
```

| Surface | URL |
|---|---|
| Rebuilt host | `http://127.0.0.1:5055` |
| DruChi Studio | `http://127.0.0.1:5173` |
| SMP | `http://127.0.0.1:5178` |
| Customer registration | `http://127.0.0.1:5174/onboarding` |
| Host resolution | `GET /api/v1/platform/onboarding/host` with header `Host` |

## 5. Tests

After the CORS and recovery-list changes:

- `EAOS.Host.Tests`: 63 passed, 0 failed, 0 skipped.
- `@eaos/application` `src/runtime/instanceDatabase.test.ts`: 2 passed.
- `@eaos/druchi-studio`: `entryPoints.test.ts` 1, `admin-layout.test.tsx` 15, `studio-routes.test.ts` 3, `studio-routing.test.tsx` 18, `management-console.test.tsx` 1, `App.test.tsx` 1. All passed.
- Restore warns NU1903 for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11.

The full Studio and application suites were not rerun in this pass.

## 6. Not verified, and external configuration

- DNS, a certificate authority, a payment gateway, and an OpenID Connect provider are not configured.
- Tauri and Capacitor are not installed. Desktop window isolation and mobile instance switching are covered by `LocalInstanceDatabase`, `DesktopWindowRegistry`, and `src/clients/web/application/src/runtime/instanceDatabase.ts` tests only.
- Resort and CRM have product-root domain rows. `PlatformCatalogue.IsApplication` still accepts only Commerce and Academic, so they cannot be onboarded.
- `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 reports NU1903 during restore.
- Browser storage used by the web shell is not secure storage. SQL Server connection strings and signing keys are not written to the local SQLite file.
