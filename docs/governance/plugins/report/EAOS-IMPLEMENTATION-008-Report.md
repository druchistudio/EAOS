# EAOS-IMPLEMENTATION-008 Report

**Task:** SMP Management Console Extension  
**Date:** 8 December 2026  
**Application:** DruChi Studio, backed by EAOS.Host control-plane services  
**Status:** Implemented — pending owner review. Not owner-accepted.  
**COM-003A through COM-003F:** unchanged.  
**EAOS-IMPLEMENTATION-006 and EAOS-IMPLEMENTATION-007:** statuses unchanged. Both remain pending owner review.

## 1. Modules inspected

DruChi Studio at `src/clients/web/druchi-studio` is the SMP shell. Existing routes cover Overview, App Configuration, Theme Designer, Visual Studio, Applications, Plugins, Models, Preview, Components, and Payments.

Plugin Catalogue, Application Catalogue, and Application Composition are the platform authoring workbench at `/plugins` and `/applications`. They use `/api/v1/platform/authoring`.

Operational Commerce and Academic plugins, plans, tenants, instances, payments, and SQL provisioning live in `OnboardingService`, `PlatformCatalogue`, and `control-plane.json`. Payment verification is already at `/payments`.

## 2. Existing modules extended

- `/plugins` and `/applications` now show the registered operational catalogue above the existing authoring workbench.
- Customer plan listing uses the latest active plan revision for display and for a new or repeated unpaid quote.
- Paid checkouts keep the quoted price already stored. Existing seed prices remain the fallback when no quote price is stored.
- Navigation keeps the existing Workspace and Platform groups, including Payments.

## 3. New management modules

Fully implemented as control-plane views and authorized mutations:

- Subscription Plans at `/plans`
- Feature Entitlements at `/entitlements`
- Tenants at `/tenants`
- Application Instances at `/instances`
- Databases at `/databases`
- Provisioning Monitor at `/provisioning`
- Migration History at `/migrations`

## 4. Plugin Catalogue

The registered catalogue is read from `PlatformCatalogue` and the module registry. It shows id, name, description, version, publisher, category, status, applications, dependencies, price, approval, permissions, entitlements, metadata configuration, offline capability, and migration id. No duplicate plugin records were created. Activation remains instance-scoped.

## 5. Application Catalogue

Commerce and Academic are read from the same catalogue. Mandatory and optional plugin ids and plan ids come from that catalogue, not from a second list in the page.

## 6. Application Composition

`POST /api/v1/platform/management/applications/{code}/composition/preview` runs the existing dependency resolver. It returns mandatory plugins, the selection, required dependencies, paid dependencies, and diagnostics. `activated` is always false. Preview does not install, activate, or charge.

The authoring composition designer is unchanged.

## 7. Subscription Plan Management

Administrators can revise a catalogue plan or create an additional plan. A revision stores customer-facing name, description, price, billing period, status, benefits, and feature overrides. The internal numeric level is stored for administrators and is absent from the customer plan payload.

Deactivating a plan hides it from new customers. `RequirePlan` still resolves it for an existing checkout. Feature overrides apply only to instances provisioned with that revision. Existing instances keep revision 0 and the catalogue thresholds.

## 8. Tenant Management

The tenant list and detail are built from `control-plane.json`: identity, status, instances, payments, database names, and a timeline. Search, status filter, sort, and paging are server-side. Activate and suspend change only the tenant status. They do not delete tenants, instances, or databases. Tenants registered before this change have no registration timestamp; the screen leaves that empty rather than inventing one.

## 9. Application Instance Management

Instance list and detail show tenant, application, plan name, status, provisioning state, database name, and plugin rows. Each plugin row separates registered, included in plan, selected, approved, installed, and active. Active is true only when the in-process lifecycle says the plugin is active. Otherwise an installed plugin stays `installed`.

## 10. Database Inventory

Each instance row shows the stored database name, tenant, application, instance, provisioning state, and the configuration reference `TenantDatabases` plus the name prefix. Connection strings and passwords are not returned.

## 11. Provisioning and migration monitoring

The persisted states are shown as stored, including Pending, DatabaseCreating, Migrating, Initializing, Completed, Failed, and RecoveryRequired. A database name does not mark provisioning complete.

Migration history is read from `[platform].[MigrationHistory]` for that instance database. If the database cannot be queried, the row says `unavailable` and includes a sanitized error. Retry is allowed only for Failed, and it calls the existing `Provision` method. Completed provisioning is refused. RecoveryRequired is refused and does not recreate the database. Successful migrations are not asked to run again by this screen.

## 12. Payment Verification

The existing `/payments` screen and `/api/v1/platform/payments` workflow were not replaced. Tenant detail includes the stored payment rows. Approval still uses the existing verification service.

## 13. API endpoints

Under `/api/v1/platform/management`, with `X-EAOS-Platform-Actor` required to be a configured payment administrator and `X-EAOS-Platform-Permission: platform-management`:

- `GET /plugins` and `GET /plugins/{pluginId}`
- `GET /applications` and `GET /applications/{applicationCode}`
- `POST /applications/{applicationCode}/composition/preview`
- `GET /plans`, `POST /plans`, `PUT /plans/{planId}`
- `GET /entitlements`
- `GET /tenants`, `GET /tenants/{tenantId}`, `POST /tenants/{tenantId}/status`
- `GET /instances`, `GET /instances/{instanceId}`, `POST /instances/{instanceId}/provisioning/retry`
- `GET /databases`
- `GET /migrations`

`database` and `connectionString` query keys are rejected. This is not a claim that production OpenID Connect identity is ready. The actor check reuses the existing administrator list.

## 14. Files

Created:

- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Management.cs`
- `src/server/EAOS.Host/PlatformFoundation/ManagementEndpoints.cs`
- `src/clients/web/druchi-studio/src/management/ManagementConsole.tsx`
- `src/clients/web/druchi-studio/src/management/management-console.test.tsx`
- `tests/server/EAOS.Host.Tests/ManagementConsoleTests.cs`
- this report

Extended:

- `OnboardingStore.cs`, `OnboardingService.cs`, `OnboardingService.Payments.cs`, `Program.cs`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/routing/studioRoutes.ts`

## 15. Migrations

No tenant SQL migration was added or executed. `control-plane.json` accepts additive plan revisions, custom plans, management audits, tenant registration time, quoted price, and instance plan revision. Missing values deserialize as empty.

## 16. Automated tests

8 December 2026, serial host run: `Passed! Failed: 0, Passed: 58, Skipped: 0, Total: 58, Duration: 1 m 29 s`.

Studio routing tests: 18 passed. Management console test: 1 passed. Studio route unit tests: 3 passed.

## 17. Frontend typecheck

`pnpm --filter @eaos/druchi-studio typecheck` passed.

## 18. Preservation

No tenant database was reset. Seed plan prices in code were not edited. A revised price is stored as a new revision. A paid checkout without a stored quote price still prices from the seed. The management test quoted Commerce Starter, revised the price to 59.00, and left the original quote at the previous amount until that same checkout was quoted again.

## 19. Browser routes

- `http://127.0.0.1:5173/plugins`
- `http://127.0.0.1:5173/applications`
- `http://127.0.0.1:5173/plans`
- `http://127.0.0.1:5173/entitlements`
- `http://127.0.0.1:5173/tenants`
- `http://127.0.0.1:5173/instances`
- `http://127.0.0.1:5173/databases`
- `http://127.0.0.1:5173/provisioning`
- `http://127.0.0.1:5173/migrations`
- `http://127.0.0.1:5173/payments`

The named instances `commerce-01f9ac84` and `academy-9d37b041` were not assumed to exist. The screens show whatever is in the current control plane.

Browser check on 8 December 2026 used the Studio dev server at `http://127.0.0.1:5173`. `/plans` rendered the subscription form and, because EAOS.Host was not running, showed `Failed to fetch` instead of an empty catalogue. `/plugins` still opened the existing plugin authoring form beneath the registered-catalogue panel. The new navigation groups were present.

## 20. Remaining gaps

- Plan creation cannot change the mandatory plugin baseline. Included plugins still follow the catalogue numeric level.
- Feature overrides affect only instances provisioned with that plan revision.
- Plugin active state is the in-process lifecycle. After a host restart, an installed plugin is shown as installed until that process activates it again.
- Composition preview is an API. The authoring designer was not rebuilt around it.
- Tauri and Android were not involved.
- Production OpenID Connect identity is still awaiting provider configuration. Management uses the existing configured administrator id.
