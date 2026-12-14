# 02 — Current Architecture

This document describes the architecture that the source implements. Diagrams of the same flows are in [14-architecture-flowcharts.md](14-architecture-flowcharts.md).

Confidence is **MEDIUM** unless a line was executed. The host was not started. No database was contacted.

## Component boundaries that exist

```
Browser (application or Studio)
        │  HTTP /api/v1/...
        ▼
EAOS.Host  (single ASP.NET Core process)
        │
        ├── PlatformFoundation
        │     ├── OnboardingService          control plane + provisioning + access JSON
        │     ├── IdentityAuthenticationService / IdentityApplicationService
        │     ├── CatalogueStore / InventoryStore
        │     ├── Runtime metadata catalogue
        │     └── Payment and management endpoints
        ├── PlatformAuthoring                JSON drafts under data/platform-authoring
        └── ApplicationContext               development catalogue endpoint
                │
                ├── SQL catalog SaaSManagementDB
                │     schema control     tenants, instances, catalogue, plugin metadata
                │     schema smp_identity
                │     schema saas        EF app configuration and themes
                │
                └── SQL catalog EAOS_{app}_{tenant}_{instance}
                      schema platform
                      schema identity
                      schema p_{pluginId}

EAOS.SaaSManagement.Host   (second process)
        └── app configuration and theme APIs
              backed by schema saas when the connection string is non-empty
```

`EAOS.Core`, `EAOS.Metadata`, and `EAOS.Runtime` are not on this path.

## A. Host and application hosting

`src/server/EAOS.Host/Program.cs` builds one `WebApplication` and maps minimal APIs. There is no `AddAuthentication`, `UseAuthentication`, `AddAuthorization`, `UseAuthorization`, or `AddDbContext` in this file.

Startup sequence that is in source:

1. Reject development identity when the environment is not Development (`Program.cs` lines 12–13).
2. Load a development application-context document when enabled (lines 15–22).
3. Register authoring stores under `data/platform-authoring` (lines 29–36).
4. Register `AddProblemDetails` (line 37).
5. Register OIDC options, tenant database options, token options, lockout options, an unconfigured password-recovery delivery, scoped identity services, and a singleton `OnboardingService` (lines 41–65).
6. In Development, register three CORS policies when origins are configured (lines 70–113).
7. `UseExceptionHandler()` with no custom handler and no logger (line 116).
8. Correlation-id middleware (lines 117–127).
9. Development CORS preflight middleware (lines 128–182).
10. Map endpoints (lines 185–213).

Mapped groups:

| Route prefix | Mapper | Role |
|---|---|---|
| `GET /health` | inline | Liveness |
| `GET /api/v1/platform/info` | inline | Returns `configurationPersistence = "tenant-scope-not-enabled"` |
| `/api/v1/app-configurations` | `TenantConfigurationDisabled` | HTTP 501 |
| development application context | `MapDevelopmentApplicationContext` | Config catalogue, Development only |
| `/api/v1/platform/authoring` | `MapPlatformAuthoring` | JSON authoring |
| `/api/v1/platform/catalogue` | `MapCatalogueModels` | Runtime model edits |
| `/api/v1/platform/onboarding` | `MapPlatformOnboarding` | Tenants, quotes, provision, discovery |
| `/api/v1/platform/identity` | `MapPlatformIdentity` | SQL identity |
| `/api/v1/platform/commerce` | `MapPlatformCommerce` | Catalogue and inventory |
| `/api/v1/platform/runtime` | `MapPlatformRuntime` | Menus, lists, forms, commands |
| `/api/v1/platform/access` | `MapPlatformAccess` | JSON membership |
| `/api/v1/platform/entitlements` | `MapEntitlementCatalogue` | Catalogue and verification key |
| `/api/v1/platform/payments` | `MapPlatformPayments` | Payment verification |
| `/api/v1/platform/management` | `MapPlatformManagement` | SMP console data |

CLI flags `--seed-development-tenants` and `--provision-development-identities` run and then return before `app.Run()` (`Program.cs` lines 214–228).

`EAOS.SaaSManagement.Host` is a separate process. With a non-empty `SaaSManagementDB` connection it registers EF Core `UseSqlServer`. With an empty string it registers stores that throw because the database is not configured. Its development identity is a configured actor id, not a password login.

## B. Tenant resolution and domain resolution

Tenant identifiers are strings. `NextId` allocates `prefix-` plus 8 hex characters (`OnboardingService.cs`, id allocation near the end of the file). SQL columns are `nvarchar(64)`.

The request is not trusted to name the tenant. `RequestIdentity` rejects `X-EAOS-Tenant`, `X-EAOS-Tenant-Id`, `X-EAOS-Instance`, and query keys such as `tenantId`, `database`, and `connectionString` (`IdentityIntegration.cs`).

`OnboardingService.ResolveHost` (`OnboardingService.ControlPlane.cs`):

- Product apex hosts (`commerce.localhost`, `academy.localhost`, `studio.localhost`, `resort.localhost`, `crm.localhost`) resolve to a product root with no tenant (`ProductDomains.cs`).
- Localhost ports 5174–5177 map to commerce, academy, resort, and crm.
- Any other host must match a control-plane domain row for one instance whose status is ready, provisioning state is `Completed`, and `DatabaseName` is set.
- `X-Forwarded-Host` is used only when `RemoteIpAddress` is listed in `PlatformFoundation:TrustedProxies`.

Custom domains start unverified. The management verification call compares a caller-supplied token with the stored token. The source does not query DNS.

`GET /api/v1/development/application-context` is a separate config document. Its comments state that it is not production tenant resolution. Development ids such as `dev-tenant` are not the control-plane tenants created by onboarding.

## C. Application instance resolution

An instance is selected only by the verified domain row. The resolution object carries `ApplicationCode`, `TenantId`, `InstanceId`, and `DatabaseName`.

The database name is built once:

`{prefix}_{application}_{tenant}_{instance}` with hyphens removed (`TenantDatabaseNames.Create`). The default prefix is `EAOS`. Later opens use the stored name. `ConnectionProfileId` is saved on the instance and is not read when opening SQL (`TenantSqlDatabase` master/catalog switch).

`IdentityBoundaryResolver.OpenTenant` opens that database only when `identity.AspNetUsers` exists. Application codes other than `commerce` and `academy` are rejected for tenant identity (`IdentityApplicationService`).

## D. Tenant registration and onboarding

`POST /api/v1/platform/onboarding/tenants` inserts a string tenant into the control plane. The route has no bearer check.

Subsequent source steps:

1. `POST .../quotes` stores plan, plugins, and an invoice.
2. `POST .../checkouts/{id}/pay` stores a payment proof file under `payment-proofs` and moves the payment to `UnderVerification`. `PayRequest.PaymentSucceeded` is ignored.
3. An administrator verification sets `Paid`.
4. `POST .../checkouts/{id}/provision` runs only when `Paid` is true.

Discovery (`OnboardingService.Discovery.cs`) hashes a 6-digit code into `access-control.json` when the contact already exists, returns a generic message, and does not send the code. Completion issues a 12-hour opaque session.

## E. Tenant provisioning

`PrepareDatabase` (`OnboardingService.cs`):

| Mode | Behavior in source |
|---|---|
| `AutomaticDatabase` (committed default) | `TenantSqlDatabase.CreateIfMissing` runs `CREATE DATABASE`, then platform schema, identity schema, plugin migrations, and configuration rows. |
| `PreCreatedDatabase` | Does not create the catalog. Returns `database-awaiting-creation`. |
| Missing database after `Completed` | State becomes `RecoveryRequired`. The database is not recreated. |

A lease (`LeaseSeconds`, default 120) rejects a second provision while state is `DatabaseCreating`, `Migrating`, or `Initializing`. The lease is a timestamp check on the request thread. There is no queue.

Plugin tables are created in schema `p_{pluginId}` inside the instance database. Academy provisioning inserts a hardcoded `grade-1` class row.

`ProvisionFailuresRemaining` is a test hook that throws after payment. It is not a product recovery workflow.

## F. Control-plane architecture

| Store | Location in source | Contents |
|---|---|---|
| Control plane | Catalog from `SaaSManagementConnection`, schema `control` | Tenants, checkouts, instances, domains, invoices, payments, connection profiles |
| Catalogue | Same catalog, `control.Plugin` and related tables | Seeded when empty (`CatalogueSeed`, `CatalogueDatabase`) |
| SMP identity | Schema `smp_identity` when the catalog name is `SaaSManagementDB` | Platform users |
| Authoring | `data/platform-authoring` JSON | Studio drafts |
| Membership | `{PlatformFoundation:Directory}/access-control.json` | Runtime users, roles, sessions, OTP challenges |
| Payment proofs | Files under the foundation directory | Not SQL |

`OnboardingStore` can fall back to `control-plane.json` if `SaaSManagementConnection.Resolve()` throws `InvalidOperationException`. The service constructor then calls `CatalogueDatabase.EnsureLoaded()`, which uses the same resolver and does not catch that exception. A missing connection therefore fails host construction before the JSON fallback can serve HTTP. This path was not executed.

## G. Application lifecycle

Customer applications in the seed are Commerce (`CustomerOnboarding = true`) and Academy (`CustomerOnboarding = true`). Studio is a catalogue application with `CustomerOnboarding = false`. Resort and CRM exist as domain roots only (`ProductDomains.cs`).

Instance lifecycle states used in source include provisioning states (`DatabaseCreating`, `Migrating`, `Initializing`, `Completed`, `RecoveryRequired`) and status values that include `ready` and `suspended`. Opening a workspace requires `checkout.Paid == true`; otherwise availability is `subscription-restricted`.

Plugin activation goes through `ModuleLifecycle` held in memory on the singleton `OnboardingService`, and through `PluginIds` stored for the instance. After a process restart the in-memory lifecycle is new. Record and commerce checks use the stored plugin ids. Launch reports a plugin active only when the in-memory installation is operational. Those two answers can diverge until activation runs again. This was traced in source and not restarted in a process.

## H. Configuration management

Three configuration mechanisms exist:

1. `EAOS.Host` `/api/v1/app-configurations` returns 501 with the explicit code path `TenantConfigurationDisabled`.
2. Each tenant database has `platform.AppConfiguration`, including an `application.profile` JSON row inserted at provision time.
3. `EAOS.SaaSManagement` persists `saas.AppConfiguration` and theme tables through EF Core, served by `EAOS.SaaSManagement.Host`.

The SaaS configuration service does not feed entity field metadata.

## I. Identity and authorization boundaries

Summary, with detail in [07-identity-security-assessment.md](07-identity-security-assessment.md):

- SQL identity is per instance database (`identity`) or SMP (`smp_identity`).
- Runtime authorization is a JSON file plus `AuthorizationEvaluator`.
- A SQL access token is an opaque secret. `OidcIdentityTokenValidator` does not accept it.
- No ASP.NET authorization policy is attached to routes.

## J. Database connection resolution

Request host → control-plane domain row → stored `DatabaseName` → provisioning connection with `InitialCatalog` replaced.

The client cannot supply the catalog. Rejected headers and query keys are listed in section B.

SQLite `LocalInstanceDatabase` creates `{directory}/{instanceId}.sqlite` with sync tables. Construction from the host request path was not found. Tests construct it (`ControlPlaneIsolationTests.cs`). The browser `InstanceDatabaseSet` is an in-memory `Map` (`src/clients/web/application/src/runtime/instanceDatabase.ts`).

## K. API routing and middleware

The pipeline is exception handler, correlation id, optional CORS, then endpoint metadata. There is no authentication middleware. Each endpoint group decides whether to read a bearer, a header, or nothing.

Known failures are `OnboardingException`, mapped to `application/problem+json` inside each group’s `Execute` helper. `UseExceptionHandler()` has no body writer in `EAOS.Host`. `EAOS.SaaSManagement.Host` logs unhandled exceptions and writes a problem document.

## L. Logging, diagnostics, and exception handling

`EAOS.Host` source has no `ILogger` usage. Correlation id is a response header. Authorization audit appends to `authorization-audit.log` when `PlatformFoundation:AuditEnabled` is true. Committed appsettings set that flag to false. SQL identity writes rows to an identity audit table on sign-in and refresh.

## M. Background processing

No `BackgroundService`, `IHostedService`, Hangfire, or Quartz type was found under `src`. Provisioning, migration, and payment verification run on the request thread.

## Request traces

### Instance login

1. `POST /api/v1/platform/identity/login`.
2. No authentication middleware.
3. Endpoint reads the host and calls `IdentityAuthenticationService.SignIn`.
4. `IdentityBoundaryResolver` resolves the host to an instance and opens that database if `identity.AspNetUsers` exists.
5. `PasswordHasher.VerifyHashedPassword` against `identity.AspNetUsers`.
6. On success, a random 32-byte access secret and refresh secret are stored as SHA-256 in `identity.AuthenticationSession`.
7. If `ChangePasswordAtFirstLogin` is set, the response is `password-change-required` with a restricted token.
8. If `IdentityTokens:AccessMinutes` or `RefreshMinutes` is missing, sign-in throws 503 `token-configuration-required`. Those keys are absent from committed host appsettings.

### Commerce product read

1. `GET /api/v1/platform/commerce/...`.
2. `RequestIdentity.Resolve` then `DemandInstance`.
3. Membership is loaded from `access-control.json`, not from `AspNetRoles`.
4. `AuthorizationEvaluator` checks plugin id, feature level, and permission id.
5. `CatalogueStore` reads `p_productcatalogue` tables in the instance database.
6. The handler returns the row or an `OnboardingException` problem document.

### Runtime list

1. `GET /api/v1/platform/runtime/instances/{instanceId}/entities/{routeKey}/records`.
2. Same JSON membership gate as commerce.
3. `RuntimeMetadataResolver` projects the entity for the caller’s permissions and entitlements.
4. Records are loaded, then `RuntimeListEngine.Apply` filters, sorts, and pages in memory.
5. The JSON page is returned. Preferences are a separate JSON file (`ListPreferenceStore`), not a tenant table.

## Architecture characteristics

- One process hosts every tenant application and the SMP management API.
- Tenant isolation in SQL is by catalog, then by `TenantId`/`InstanceId` columns inside identity.
- Plugin isolation in SQL is by schema name. Enforcement is `TenantDatabaseNames.ValidateMigration`, which refuses a plugin migration that targets another plugin’s schema. Host services still call across stores in process.
- Scalability of list and form queries is in-memory after load. That is a source fact. It was not load-tested.
