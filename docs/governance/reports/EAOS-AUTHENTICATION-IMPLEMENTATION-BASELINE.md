# EAOS Authentication Implementation Baseline

**Date:** 2026-12-09  
**Task:** EAOS Authentication Governance, Phase 0  
**Status:** Baseline recorded. No source was modified in this phase.  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f6672cefe90da2a97ef45fcf8d0e581330`

The working tree was already dirty with unrelated Studio, metadata, shared UI, and launch-pad work. That work was not inspected as authentication scope and was not changed.

Authority for this baseline is `docs/governance/EAOS-Authentication-Governance.md`. The local ADR register uses ADR-0006 for the Tauri shell and ADR-0015 for local SQLite. Those rows are not the identity decisions in the historical reference tree. The reference-tree identity host was inspected only to confirm it is not an accepted baseline.

## 1. Existing authentication architecture

Interactive sign-in is email or mobile discovery plus a one-time code.

| Piece | Current behaviour |
|---|---|
| Web instance host | `WebEntry` renders `AccountDiscovery` after a resolved instance host. |
| Product root | `localhost` or `127.0.0.1` on port 5174 or 5175 opens that product's registration page. |
| Invalid host | `ResolveHost` returns `unknown-host`, `invalid-host`, `suspended-host`, or `ambiguous-host`. The page shows “Address not available”. |
| Desktop/Mobile entry | `InstalledEntry` uses the same discovery component with an installed-client id. |
| Identity file | `access-control.json` beside the host data directory. Schema version 2. |
| User | String id, display name, issuer, subject, normalized email, normalized mobile. No username. No password hash. No `ChangePasswordAtFirstLogin`. |
| OTP | 6 digits, SHA-256 of `challengeId:code`, 5-minute expiry, 5 attempts. Unknown contacts receive the same acknowledgement and no challenge. |
| Session | Raw bearer returned once in JSON. SHA-256 stored. 12-hour expiry. Not placed in a query string. |
| Web open | `POST /api/v1/platform/onboarding/web/session` requires that bearer, re-resolves the host, and checks membership. |
| External identity | `IdentityIntegration` can validate an OIDC JWT. Authority and audience are empty. |

`OpenWeb` does not accept a client-supplied instance id. It uses the trusted host. A Commerce instance label opened on the Academic port does not resolve to the Commerce database.

## 2. Existing identity and authorization capabilities

`AuthorizationEvaluator` denies unauthenticated callers and callers who lack the requested permission. Membership is stored per tenant, application, and instance. Grants and denials are lists of permission ids.

`PermissionCatalogue` is the approved identifier list. Examples that exist include `sales.read`, `sales.order.create`, `inventory.read`, `inventory.adjust`, `purchase.order.create`, `accounts.read`, `class.read`, `class.create`, `class.update`, and `access.membership.manage`. Illustrative names such as `commerce.sales.read` and `academic.admissions.manage` are not registered.

Workspace open checks membership, application equality, lifecycle, and paid checkout. It does not evaluate every plugin permission. Entitlement snapshots are a separate check.

SMP employee identity is required by DEC-003 to live in `SaaSManagementDB`. No SMP username/password store or SMP login screen was found. Studio is an authoring client and is not a customer identity boundary.

The only live access user observed in earlier inspection is `dev-operator`, with null email and mobile. No password exists. This baseline did not read or change that file.

## 3. Existing database and migration architecture

`TenantSqlDatabase` creates one SQL Server database per application instance and migrates it with idempotent T-SQL. The `platform` schema owns `MigrationHistory`, `SchemaOwner`, and `AppConfiguration`. There is no identity schema and no EF Core identity migration.

Tenant ids and instance ids are strings (`tenant-…`, `commerce-…`, `academy-…`). Database names are assigned by the control plane. The client cannot supply a connection string.

PostgreSQL and the reference `DruChiIdentityDbContext` are not part of this solution. That context uses `Guid` tenant ids and Npgsql. It must not be copied.

## 4. Existing shared UI capabilities

`@eaos/ui` provides `Button`, `Input`, `Label`, `ErrorMessage`, and `Form`. `Input` accepts `type="password"` and has no visibility toggle.

`@eaos/identity-ui-kit` exports only the package name `IDENTITY_UI_KIT`. It has no login, password-change, reset, or MFA component.

Commerce and Academic are one web application. The host and port select the product. Neither application has its own login form. SMP has no shared-kit consumer because the kit does not exist.

Mandatory shared-UI governance says a missing shared component must be proposed and approved before it is created. An application-local login form is prohibited.

## 5. Application entry points

| Application | Entry | Authentication today |
|---|---|---|
| DruChi Commerce web | Port 5174, `/` | Root: registration. Instance host: email/mobile discovery. |
| DruChi Academic web | Port 5175, `/` | Same split. |
| Desktop/Mobile | `InstalledEntry`, client ids `druchi-commerce-*` and `druchi-academic-*` | Email/mobile OTP, then instance selection. Native shells are README stubs. |
| SMP | Separate employee application, port 5178 | No tenant login and no password login were found. |
| DruChi Studio | Port 5173 | Authoring. Not a customer identity boundary. |

## 6. Existing test coverage

Host tests cover OTP discovery, membership denial, host classification, suspended and cross-application hosts, and the absence of a database name on the public host view. Frontend tests cover registration on a product root, discovery on an instance host, the address-unavailable error, and installed-client OTP selection.

No test covers username/password login, lockout, password reset, `ChangePasswordAtFirstLogin`, or a shared login component. Those capabilities are absent, so the tests correctly do not pretend they exist.

## 7. Missing capabilities

- ASP.NET Core Identity user, role, claim, token, and lockout stores.
- A password hash and `ChangePasswordAtFirstLogin`.
- Username/password web login.
- An independent SMP identity store.
- Boundary-scoped refresh credentials.
- The EAOS Core Login Component Kit, including password visibility, reset, and forced password change.
- Initial `Super Admin` and `Admin` accounts created without a password.
- Approved Commerce and Academic business-role catalogues.

OTP discovery, host resolution, the permission catalogue, and per-instance SQL Server databases already exist and must stay.

## 8. Conflicts with governance

| Governance rule | Current state |
|---|---|
| Web instance host shows shared username/password login | The instance host shows email/mobile discovery. |
| Identity store per application instance and a separate SMP store | Users live in one host JSON file. Membership rows are instance-scoped, but the credential record is not in the instance database. |
| Backend forced password change | The property does not exist. |
| One shared Login Component Kit | The kit does not exist. |
| Do not invent password policy, routes, or roles | Section 19 of the governance document leaves those items unapproved. |
| Do not copy the historical identity host | Its provider, key type, and password-reset seeder conflict with this repository. |

The JSON membership model already refuses cross-instance workspace open. That is not the same as an isolated credential store.

## 9. Proposed implementation sequence

1. Owner approves the design decisions in `EAOS-AUTHENTICATION-IMPLEMENTATION-DESIGN.md`.
2. Add an additive SQL Server `identity` schema through `TenantSqlDatabase`, one database per instance, plus a separate schema in the SMP database.
3. Host ASP.NET Core Identity on that schema, with string tenant and instance ids.
4. After owner approval of the missing shared component, add the Login Component Kit to `@eaos/identity-ui-kit` using `@eaos/ui`.
5. Switch the web instance host from discovery to that kit. Leave Desktop/Mobile OTP in place.
6. Seed only the approved `Admin` and `User` roles, and invitation accounts when trusted contacts exist.
7. Enforce `ChangePasswordAtFirstLogin` on the server before any protected API.

No slice below step 1 can start without the owner decisions. Creating the kit before approval would violate section 5.5 of the governance document and the shared-UI rule.

## 10. Files and projects expected to change after approval

Not changed in this phase. Expected later, only after the named decisions are approved:

- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.cs` — additive identity tables.
- A new shared identity service under the existing host, not a second application host and not a copied reference project.
- `src/server/EAOS.Host/PlatformFoundation/OnboardingEndpoints.cs` — only if the approved contract adds routes here. Route ownership is itself unapproved.
- `src/shared/frontend/identity-ui-kit` — Login Component Kit after approval.
- `src/clients/web/application/src/entry/WebEntry.tsx` — consume the kit for an instance host.
- SMP shell — consume the same kit against the SMP store.
- New host and UI tests. Existing OTP and host tests stay.

## 11. Unresolved decisions

These are listed as unsettled in section 19 of `EAOS-Authentication-Governance.md`. This baseline does not choose values for them:

- Whether `Super Admin` is only a user label or also a `SuperAdmin` role.
- Identity table shape and the identity user key type.
- Username format and uniqueness inside one boundary.
- Password policy and lockout thresholds.
- Recovery channels and delivery providers.
- Token lifetimes, signing-key ownership, and refresh-token rules.
- Authentication route and DTO contracts.
- Approved business-role catalogues and their permission maps.
- Offline forced-password-change reconciliation.
- Approval to create the missing Login Component Kit.
