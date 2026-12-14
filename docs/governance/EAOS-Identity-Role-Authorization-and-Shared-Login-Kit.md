# EAOS Identity, Role-Based Authorization and Shared Login Kit

**Document type:** Governance Architecture Specification  
**Status:** Owner-Directed — Authorized for Implementation; Pending Verification  
**Date:** 2026-12-09  
**Scope:** EAOS SaaS applications, DruChi Commerce, DruChi Academic, SAP Platform and future catalogue applications  
**Related accepted decisions:** ADR-0006 — Application-Owned Identity; ADR-0015 — Platform-Hosted Application Identity; DEC-008 — Initial Tenant Administrator Invitation

---

## 1. Purpose

Define one consistent identity and role-based authorization foundation for all EAOS SaaS applications, including ASP.NET Core Identity, application-instance-scoped identity persistence, baseline roles and administrator provisioning, application-specific business roles, and one reusable EAOS Login Component Kit shared by all applications.

This specification consolidates the existing application-owned identity decisions and records the additional requirements issued on 9 December 2026.

## 2. Existing Architecture Decisions to Preserve

### 2.1 Application-owned identity boundary

ADR-0006 establishes that the control plane owns platform identity while each application owns its own application identity, roles, permissions and security policies. Global identity grants must never implicitly confer application Super Admin privileges.

ADR-0015 establishes one platform-hosted application identity implementation:

- Shared identity host: `DruChi.Platform/DruChi.Identity`.
- Shared identity primitives: `EAOS.Identity`.
- Application identity database context: `DruChiIdentityDbContext`.
- One shared API registration and route mapping; business applications must not create duplicate identity hosts.
- The physical application database is selected using trusted application/tenant placement.
- Control-plane users remain in the separate control-plane identity/security domain.
- Application users must not authenticate against the control-plane user store.

These boundaries remain in force.

### 2.2 Identity database scope

Every provisioned application instance has its own application database under the current EAOS tenant/application-instance provisioning architecture. The application identity schema is provisioned into that instance's application database through the shared identity host and its migrations.

The authenticated request must be bound to the resolved application and instance. Hostname text, browser-supplied tenant identifiers, instance identifiers, or database names must never be treated as authorization.

If a future supported placement mode shares one physical database between tenants, identity rows and every identity query must enforce the documented tenant/application scope. Physical database sharing must not create cross-tenant identity visibility.

### 2.3 Existing identity implementation must be inspected

Historical EAOS documentation records an `EAOS.Identity` kit with password hashing, JWT access/refresh tokens, MFA, login, password reset, forced password change, user/role administration, and an `EaosIdentitySeeder`. It also records the `DruChi.Platform/DruChi.Identity` host.

The latest web-login investigation reported that the currently active identity path exposes email/mobile OTP discovery and bearer sessions, but no username/password login endpoint or password credential store was available to the web client.

Implementation must inspect the current repository and reconcile actual code with these historical documents. Do not claim a capability exists merely because it appears in an older document.

## 3. ASP.NET Core Identity Standard

All EAOS SaaS applications must use **ASP.NET Core Identity** through the shared EAOS identity host and common identity contracts.

The shared implementation must use ASP.NET Core Identity abstractions and stores for:
- User account lifecycle.
- Username and password credentials.
- Secure password hashing and password policy.
- Profile data.
- Roles and role membership.
- Claims.
- Authentication tokens and supported token providers.
- Email confirmation.
- Password reset and recovery.
- Lockout and failed-login handling.
- MFA and related authentication challenges.
- Security stamp and credential lifecycle.

Do not create a separate custom password table, password hashing service, or application-specific password verifier alongside ASP.NET Core Identity.

Where existing custom EAOS JWT/session behavior is required, integrate it through the shared identity host and supported ASP.NET Core authentication/token infrastructure. Do not create competing identity stores or token schemes.

### 3.1 Shared host, isolated application data

ASP.NET Core Identity is a shared platform capability, not a global shared application-user database.

- All catalogue applications reuse the same identity implementation and schema contract.
- Each application instance authenticates against its assigned application identity store.
- Application user credentials, role assignments and claims remain isolated within the correct application-instance scope.
- Control-plane/SMP employee identity remains separate.
- A control-plane administrator is not automatically an application Super Admin.
- An application Super Admin is not automatically a platform/SMP operator.

### 3.2 User profile

The shared user model must support common profile attributes such as user name, email and confirmation state, phone/mobile and confirmation state, display name, given/family name where required, enabled/disabled state, timestamps and security audit metadata.

Application-specific profile extensions must use approved extension points, not a duplicate identity store.

## 4. Baseline Roles and Initial Administrator Provisioning

### 4.1 Mandatory roles

Every application instance must have these baseline roles:
- `Admin`
- `User`

Preserve the existing `SuperAdmin` role as the elevated application-administration role established by the accepted identity architecture and existing seeding behavior. The baseline platform role set is therefore `SuperAdmin`, `Admin`, and `User`.

`SuperAdmin` is application-scoped. It must never be inferred from a platform/SMP role or a global account grant.

### 4.2 Initial administrator accounts

During initial application-instance provisioning, prepare two initial administrator identities:

| Display name | Initial role | Purpose |
|---|---|---|
| Super Admin | `SuperAdmin` | Initial highest-privilege application administrator |
| Admin | `Admin` | Initial application administrator |

The actual username and verified contact address must come from trusted onboarding/provisioning input. Do not invent email addresses or reuse a universal username across unrelated application instances.

### 4.3 Credential bootstrap security

Do not seed hard-coded default passwords, shared passwords, or known development credentials.

Initial accounts must be created in a pending/invitation state and receive a verified invitation or secure one-time setup flow to establish their own password. Email confirmation must be required according to the application's configured identity policy.

The seed operation must be idempotent, safe to retry, scoped to exactly one application instance, audited, unable to reset an existing user's password or silently elevate an existing account, and able to detect missing/conflicting bootstrap configuration with a clear provisioning diagnostic.

A normal newly created user receives the `User` role by default unless an authorized administrator assigns another role.

## 5. Application-Specific Business Roles

Business roles are application-owned data seeded by the relevant application module after the shared identity schema is migrated. They must not be added to the global platform baseline for every application.

Role seeds must be idempotent and versioned. They must not overwrite tenant-customized role names, descriptions, or permission assignments during upgrades.

### 5.1 DruChi Commerce

Baseline roles `SuperAdmin`, `Admin`, and `User` are available in every Commerce instance.

| Role | Intended responsibility |
|---|---|
| `Manager` | Operational oversight within assigned branches/business scope |
| `Salesman` | Field sales, route sales and customer orders |
| `Sales Executive` | Sales operations, customer accounts and sales follow-up |
| `Billing Operator` | POS/billing transactions and invoice processing |
| `Auditor` | Read-only audit, transaction review and compliance checks |
| `Accountant` | Accounts, ledgers, receivables, payables and financial reporting |
| `Stock Controller` | Stock movements, adjustments and reconciliation |
| `Purchase Officer` | Purchase orders, supplier transactions and goods receipt |
| `Warehouse Manager` | Warehouse operations, transfers and stock custody |
| `Inventory Clerk` | Inventory entries, counts and assigned stock operations |
| `Cashier` | Cash collection, cash drawer and settlement operations |
| `Delivery Executive` | Delivery assignments, proof of delivery and returns collection |
| `Branch Manager` | Branch-scoped operations and staff oversight |
| `Customer Service Executive` | Customer support, returns and complaint handling |

Avoid creating roles that differ only by title when their permission sets are identical and no organizational distinction is required.

### 5.2 DruChi Academic

Baseline roles `SuperAdmin`, `Admin`, and `User` are available in every Academic instance.

| Role | Intended responsibility |
|---|---|
| `Chairman` | Institution-level governance and oversight |
| `Director` | Institution or group-level administration |
| `Principal` | School/college academic and operational leadership |
| `Dean` | Faculty/school-level academic leadership |
| `Co-Ordinator` | Academic programme, department or activity coordination |
| `Receptionist` | Front-office and visitor/student enquiry handling |
| `Teacher` | Teaching, class records, attendance and assessments |
| `Librarian` | Library catalogue, circulation and resource management |
| `Physical Trainer` | Physical education, sports and fitness activities |
| `Lab Assistant` | Laboratory preparation, inventory and practical-session support |
| `Counselor` | Student counselling and authorized support records |
| `Accountant` | Fees, accounts, receipts and financial reporting |
| `Vice Principal` | Delegated academic and operational leadership |
| `Registrar` | Student records, enrolment and institutional registers |
| `Admission Officer` | Enquiries, applications and admission processing |
| `Exam Controller` | Examination scheduling, results and examination governance |
| `Fees Officer` | Fee collection, concessions and outstanding-fee follow-up |
| `Student Affairs Officer` | Student services, activities and welfare administration |
| `Hostel Warden` | Hostel occupancy, attendance and hostel operations |
| `Transport Coordinator` | Student transport routes, vehicles and assignments |
| `HR / Payroll Officer` | Staff records, attendance and payroll administration |
| `IT Administrator` | Institution technical configuration and support, without implicit platform Super Admin privileges |

These are recommended seed roles, not a requirement to grant every role broad access. Tenant administrators may enable, disable or customize business roles within the supported governance model.

## 6. Role-Based and Permission-Based Authorization

EAOS applications are role-based authorization applications. Roles must be backed by explicit permissions and policies.

### 6.1 Authorization model

The authorization decision must consider:
1. Authenticated user identity.
2. Application and application-instance scope.
3. Tenant membership.
4. Assigned roles.
5. Role claims/permissions.
6. Explicit user-level grants or restrictions where supported.
7. Resource, branch, department, warehouse, class or other data scope.
8. Subscription/plugin/feature entitlements.
9. Instance lifecycle and access state.

Authorization must be deny-by-default and enforced on the backend. Hiding a menu item or disabling a button in the frontend is not security enforcement.

### 6.2 Permission naming

Use stable, application-owned permission identifiers, preferably namespaced by capability.

Commerce examples:
- `commerce.sales.read`
- `commerce.sales.create`
- `commerce.sales.cancel`
- `commerce.inventory.read`
- `commerce.inventory.adjust`
- `commerce.purchase.manage`
- `commerce.accounts.read`
- `commerce.reports.audit`

Academic examples:
- `academic.students.read`
- `academic.admissions.manage`
- `academic.attendance.manage`
- `academic.examinations.manage`
- `academic.fees.collect`
- `academic.library.manage`
- `academic.staff.manage`

These are illustrative examples. Reuse existing permission contracts and identifiers where available.

### 6.3 Role seeding and permission mapping

- Shared platform seeder creates only baseline roles and initial administrators.
- Commerce module seeder creates Commerce business roles and default permission mappings.
- Academic module seeder creates Academic business roles and default permission mappings.
- Other applications supply their own role/permission seed contributions.
- All seed operations are idempotent and scoped to the correct application instance.
- Role names are not hard-coded into authorization checks; use policies/permission identifiers.
- Tenant customizations must survive application upgrades.

### 6.4 Subscription and plugin entitlements

Identity roles do not replace subscription entitlements. A user must pass both authorization and entitlement checks. A role cannot grant access to a plugin or feature that the application instance has not purchased or enabled. Backend enforcement is mandatory; frontend visibility is a usability layer.

## 7. Shared EAOS Login Component Kit

EAOS Core must provide one shared, reusable Login Component Kit consumed by all EAOS applications, including DruChi Commerce, DruChi Academic, SAP Platform and future EAOS catalogue applications.

The kit must provide a consistent login experience while allowing product branding and configuration.

### 7.1 Shared UI capabilities

The shared kit should provide reusable components/flows for:
- Username and password login.
- Password visibility control.
- Remember-me/session persistence only where security policy supports it.
- Forgot password.
- Reset password.
- Email confirmation status and confirmation flow.
- MFA challenge and MFA setup where enabled.
- Loading, validation, authentication error and locked-account states.
- Logout/session-expired handling.
- Accessible labels, keyboard navigation and responsive layout.
- Product logo/name, theme tokens and configurable support links.

The shared kit must not own application-specific business authorization or duplicate backend identity logic.

### 7.2 Shared component contract

The component should receive configuration and callbacks through a stable public API rather than embedding application-specific API URLs or tenant database logic.

Conceptual inputs:
- Product branding and logo.
- Login endpoint/client adapter.
- Authentication capabilities (MFA, forgot password, email confirmation).
- Success callback/session provider.
- Theme/design-token context.
- Localized labels and validation messages.

Integrate with existing EAOS shared design tokens, DruChi Elements, shared form controls and accessibility conventions.

### 7.3 Package and reuse rules

Inspect the current repository before choosing a package location. Historical documentation references an identity UI export from `@druchi/eaos-ui/identity`, while current shared EAOS packages may have evolved.

- Reuse an existing shared Login component if it exists and meets the contract.
- If no reusable Login component exists, create it once in the approved EAOS shared UI/identity package after confirming the package boundary.
- Do not create separate Commerce Login, Academic Login or SAP Login implementations.
- Product applications may provide branding/configuration/adapters, not duplicate the component.
- If a new shared Element or Component is required beyond the approved shared package boundary, document the requirement and obtain owner approval before creating a new shared package.

## 8. Web, Desktop and Mobile Authentication Flows

### 8.1 Web

For a valid application-instance subdomain:
1. Resolve the instance using the trusted hostname-to-instance mapping.
2. Reject invalid, unassigned, cross-application or unavailable hosts.
3. Display the shared Login Component Kit configured for that product.
4. User submits username and password.
5. Authenticate against the ASP.NET Core Identity store selected for the resolved instance.
6. Enforce membership, lifecycle, role/permission and entitlement checks.
7. Establish an instance-scoped authenticated session.
8. Open the application.

A valid web instance subdomain must not display the Desktop/Mobile email/mobile organization-discovery screen.

Application root hosts without an instance subdomain retain the existing product registration/public entry behavior.

### 8.2 Desktop and Mobile

Preserve the application-specific email/mobile discovery and OTP flow for native first launch where no instance is known.

After verification, discover only authorized instances belonging to the installed application, allow selection when multiple are available, establish the instance-scoped session, and bind local SQLite, window/runtime context and synchronization to the immutable instance identity.

The native OTP flow and web username/password flow are distinct entry experiences but converge on the same application identity, membership, authorization and entitlement rules.

## 9. API Contract and Endpoint Governance

Reuse the existing platform identity host and route conventions wherever possible.

Existing documented route family:

`/api/v1/apps/{applicationId}/tenants/{tenantId}/auth/*`

Existing documented capabilities include login, MFA login, refresh, logout, current user, change password, forgot password, reset password, MFA operations, user administration and role administration.

The recent web-login correction report proposed:

`POST /api/v1/platform/onboarding/web/login`

That proposal is not automatically approved by this document. During implementation, inspect current API route ownership and determine whether the existing application identity login endpoint can be used with a trusted resolved instance context. Prefer the established identity route/host. Add a new endpoint only if a documented routing/security need requires it and the owner-approved contract is updated.

Never accept application ID, tenant ID, instance ID or database connection details from the browser as authoritative when they can be resolved from trusted server context.

## 10. Provisioning and Seeding Lifecycle

Integrate identity and role setup into the existing application-instance provisioning lifecycle:

1. Resolve and validate the application instance.
2. Provision or select its application database.
3. Apply shared platform identity migrations.
4. Seed mandatory baseline roles (`SuperAdmin`, `Admin`, `User`).
5. Seed the two initial administrator identities in pending invitation/setup state using trusted onboarding contact details.
6. Seed application-specific business roles and default permission mappings.
7. Create invitation/password setup tokens through ASP.NET Core Identity token providers.
8. Record provisioning/seed completion and audit events.
9. Allow retry/recovery without duplicate users, duplicate roles or privilege escalation.

Do not seed credentials before the database and application-instance scope are verified. Do not mark provisioning complete if required identity/role seeding fails.

## 11. Security Requirements

- ASP.NET Core Identity password hashing and configured password policy.
- No plaintext passwords or hard-coded default passwords.
- Secure, expiring, single-use invitation and password-reset tokens.
- Email confirmation before relying on email as a verified recovery destination.
- Rate limiting and lockout controls for login and recovery.
- Generic login errors that do not reveal whether a username exists.
- MFA support through the shared identity host.
- Security stamp/session revocation behavior.
- Audit events for account creation, role assignment, password reset, lockout, login failures and administrative security changes.
- Least privilege and deny-by-default policies.
- Strict application-instance and tenant isolation.
- Separate platform/SMP operator identity and application user identity.
- No global Super Admin privilege leakage.
- Backend enforcement of permissions and subscription/plugin entitlements.

## 12. Implementation Boundaries

Preserve ADR-0006 application-owned identity, ADR-0015 shared platform-hosted identity implementation, control-plane/application identity separation, tenant/application-instance database provisioning, plugin ownership/migration boundaries, shared design-token and DruChi Elements contracts, native OTP discovery, and existing root-host registration/host-resolution behavior.

Do not introduce:
- A separate identity project per application.
- Duplicate `AspNetUsers` stores or custom password tables.
- Separate JWT schemes per business application without an approved security decision.
- Application-local Login components.
- Default passwords or shared seed credentials.
- Authorization based only on frontend role visibility.
- Role names as substitutes for explicit permission policies.

## 13. Acceptance Criteria

### Identity foundation
1. Shared platform identity host uses ASP.NET Core Identity.
2. Every catalogue application instance receives the shared identity schema through provisioning/migrations.
3. Application users and credentials remain isolated from control-plane/SMP operators.
4. Username/password login, password reset, email confirmation, lockout and supported MFA work through the shared host.
5. Identity APIs validate trusted application-instance context.

### Baseline roles and administrators
6. Every application instance has `Admin` and `User` roles.
7. Existing `SuperAdmin` role is preserved as the elevated application role.
8. Two initial administrator identities are provisioned as `Super Admin` and `Admin`.
9. Their credentials are established through secure invitation/setup, never hard-coded defaults.
10. Seeding is idempotent, audited and safe to retry.

### Business roles
11. Commerce role seeds include the listed Commerce business roles.
12. Academic role seeds include the listed Academic business roles.
13. Application-specific role seeds do not leak into unrelated applications.
14. Default role-to-permission mappings are explicit, testable and upgrade-safe.

### Authorization
15. Backend role/claim/permission authorization is deny-by-default.
16. Tenant, application-instance and resource scope are enforced.
17. Subscription and plugin entitlements are independently enforced.
18. A platform/SMP role cannot implicitly grant application Super Admin privileges.

### Shared Login Component Kit
19. One shared Login Component Kit is available from the EAOS shared UI package.
20. Commerce, Academic and SAP Platform consume the same component.
21. Product branding is configurable without forking the component.
22. Login, forgot/reset password, email confirmation and MFA states are supported according to backend capabilities.
23. No application-local duplicate Login implementation is introduced.

### Entry flows
24. Valid web instance subdomains display the shared username/password login.
25. Invalid/unassigned instance subdomains retain the `Address not available` behavior.
26. Application root hosts retain their existing registration/public entry behavior.
27. Desktop/Mobile email/mobile OTP discovery remains functional and separate from web login.

### Quality and governance
28. Automated tests cover identity provisioning, role seeding, login, lockout, password recovery, email confirmation, authorization, tenant isolation and component reuse.
29. Typecheck/build and relevant backend tests pass.
30. No unrelated application or existing launch behavior regresses.
31. Implementation and verification reports record exact evidence and outstanding limitations.

## 14. Implementation Status and Change Control

This specification authorizes implementation of the identity foundation and shared login capability requested on 9 December 2026. It does not imply that any implementation has already been completed or accepted.

Implementation must be performed in controlled increments with reports and tests. Preserve existing uncommitted work. Do not commit or push unless separately instructed.

The implementation must report any conflict between the current repository, historical identity documents and this specification before making an incompatible schema or security change.

## 15. Final Architecture Statement

EAOS provides one shared ASP.NET Core Identity implementation and one shared Login Component Kit. Every application instance has its own application identity scope, roles, credentials and authorization policies. Baseline roles and initial administrator identities are provisioned safely. Business applications contribute their own business roles and permission mappings. Web uses username/password login after trusted instance-host resolution; Desktop/Mobile retain application-scoped email/mobile OTP discovery. All authentication paths converge on server-enforced application-instance authorization.
