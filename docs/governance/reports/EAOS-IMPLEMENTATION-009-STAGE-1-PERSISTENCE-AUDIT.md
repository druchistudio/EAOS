# EAOS-IMPLEMENTATION-009 Stage 1 — Persistence audit

**Date:** 8 December 2026  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f` (`dev-003 pahse2`)  
**Working tree:** large uncommitted product, studio, and platform-foundation work. This audit did not modify or delete databases.

## 1. Executive assessment

Critical control-plane records were stored in `control-plane.json`. Tenant business data was already in one SQL Server database per application instance. `SaaSManagementDB` already held AppConfiguration and theme catalogue rows, not tenants, subscriptions, instances, payments, or database assignments.

## 2. Verified persistence architecture

| Concern | Authority before this implementation | Owner |
|---|---|---|
| Tenants, checkouts, instances, invoices, payments, plan revisions, management audits | `control-plane.json` | `OnboardingStore.Load` / `Save` |
| Payment proof bytes | `payment-proofs/` files | `OnboardingStore.SaveProof` |
| Memberships, roles, offline policy, queued commands | `access-control.json` | `OnboardingService.LoadAccess` |
| Entitlement signing keys | protected files under the foundation directory | `EntitlementSigner` |
| Plugin authoring drafts | JSON under platform authoring | `AuthoringDraftStore`, `PluginCatalogueStore` |
| Operational plugin/plan catalogue | in-code `PlatformCatalogue` | `PlatformCatalogue` |
| AppConfiguration and themes | `SaaSManagementDB` schema `saas` | `SaaSManagementDbContext` |
| Instance business data | one SQL Server database per instance | `TenantSqlDatabase` |

`OnboardingStore` resolved the JSON file as `{PlatformFoundation:Directory}/control-plane.json`, defaulting to `src/server/EAOS.Host/data/platform-foundation`. Writes used a temp file and `File.Move`. A `control-plane.lock` file serialized writers in one process. Two host processes could still lose updates. Restart depended on that file and the process working directory.

## 3. SaaSManagementDB

`SaaSManagementDbContext` uses schema `saas` and migration history `__SaaSManagementMigrations`. Tables present in the model: AppConfiguration, AppConfiguration history, theme definition, theme version, theme assignment, theme audit. Connection resolution is `SaaSManagementConnection` (`ConnectionStrings__SaaSManagementDB`, otherwise the SaaS Management development settings). No control-plane tenant tables existed. Host startup did not call `Database.Migrate`.

## 4. Provisioning

`TenantDatabaseNames.Create` builds `{prefix}_{application}_{tenant}_{instance}` from server-issued ids. `PrepareDatabase` always called `TenantSqlDatabase.CreateIfMissing`. There was no `PreCreatedDatabase` mode. A completed instance whose database was missing already moved to `RecoveryRequired` and was not recreated. Plugin migrations run in dependency order and record `[platform].[MigrationHistory]` in the instance database. Leases use `ProvisioningOwner` and `LeaseSeconds`.

## 5. Tenants, applications, and the 11 databases

One global tenant could already quote Commerce and Academy without a second tenant id. A second checkout already created another instance. Instances did not have an application-scoped code, subdomain, or persisted provisioning mode. The 11 names in specification section 2.2 were not dropped during this audit.

## 6. Domains and ports

No host-to-instance resolver existed. The browser selected an instance by route id. The server then used the stored database name. `databaseName` posted by a client was not used to choose a database. Ports in the checkout: DruChi Studio Vite `5173`, tenant application Vite `5174`, EAOS.Host `5000`. SMP screens lived in the Studio shell. No separate SMP port was configured.

## 7. Local storage

No per-instance SQLite database existed. Desktop and mobile shells do not yet bind a window to an isolated SQLite file. Web offline writes stay disabled from IMPLEMENTATION-007.

## 8. What stayed legitimate JSON

Plugin manifests, authoring drafts, metadata packages, payment-proof files, entitlement signing material, and offline snapshot fixtures are not the control-plane catalogue of tenants and instances.

## 9. Gaps this implementation had to close

1. Move `FoundationState` to relational tables in `SaaSManagementDB`.
2. Keep one tenant across applications and many instances per application.
3. Resolve a normalized host to one instance database, and reject unknown, unverified, suspended, and spoofed hosts.
4. Separate Studio (`5173`) and SMP (`5178`) entry points without a second copy of the screens.
5. Add `PreCreatedDatabase` and `AutomaticDatabase` on top of the existing migration pipeline.
6. Add one local SQLite database per instance and window-scoped desktop context.
7. Leave `access-control.json` in place until membership writes move with the same authorization tests. That file is still authoritative for memberships.

No database in the authorized cleanup list was deleted during the audit.
