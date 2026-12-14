# EAOS Authentication Governance

**Document:** `EAOS-Authentication-Governance.md`\
**Status:** Governance baseline --- owner requirements consolidated;
implementation approval and repository verification remain separate\
**Date:** 9 December 2026\
**Scope:** EAOS platform, DruChi Commerce, DruChi Academic, DruChi
Studio where applicable, SaaS Management Platform (SMP), and future EAOS
applications

------------------------------------------------------------------------

## 1. Purpose

This document defines the mandatory authentication, identity isolation,
shared login UI, password lifecycle, and authorization governance
requirements for EAOS.

It establishes a consistent security model across EAOS applications
while preserving strict identity separation between applications,
application instances, and SMP.

This is an architectural and governance baseline. It does not claim that
all described capabilities have already been implemented. Implementation
must be assessed against the current repository, approved database
design, and explicit owner authorization.

## 2. Governing principles

The following principles are mandatory:

1.  **Identity isolation:** Every application instance has an
    independent identity and authentication boundary. SMP has its own
    independent boundary.
2.  **No cross-boundary access:** Cross-application and
    cross-application-instance authentication or access is prohibited.
3.  **One shared login UI:** EAOS Core owns a centrally maintained Login
    Component Kit. Applications consume it and must not create their own
    login UI.
4.  **Backend-enforced security:** Authentication state, password-change
    requirements, membership, roles, claims, permissions, and resource
    access are enforced by trusted backend services. Frontend
    restrictions are supplementary.
5.  **Trusted application context:** Application and instance context is
    resolved from trusted host or installed-client configuration and
    verified server-side. User-supplied identifiers are not authority.
6.  **Least privilege:** Users receive only the roles, claims, and
    permissions required within their own security boundary.
7.  **Secure provisioning:** Initial accounts and password-reset flows
    must not expose plaintext passwords or grant access before required
    security steps are completed.
8.  **Reusable platform capabilities:** Shared authentication UI and
    reusable security infrastructure are owned centrally. Applications
    configure and consume these capabilities rather than duplicating
    them.

## 3. Identity security boundaries

### 3.1 Required scope

The effective tenant application identity scope is:

**Application + Application Instance**

SMP is a separate application and security boundary with its own
identity population and authentication configuration.

Each application instance must independently own or securely isolate
its:

-   User records and credentials
-   Password hashes and password lifecycle state
-   Roles and role assignments
-   Claims and permission grants
-   Authentication sessions and refresh credentials
-   Account lockout and security-stamp state
-   Password-reset and confirmation state
-   Audit events associated with identity and access

The implementation may use ASP.NET Core Identity as the identity
framework, but the framework must be configured so that the effective
user store and all security state are isolated to the relevant boundary.

### 3.2 Examples

  -----------------------------------------------------------------------
  Security boundary                   Identity store and access
  ----------------------------------- -----------------------------------
  DruChi Commerce --- North Retail    Independent Commerce users and
  instance                            credentials

  DruChi Commerce --- South Retail    Independent Commerce users and
  instance                            credentials

  DruChi Academic --- North           Independent Academic users and
  Institution instance                credentials

  SMP                                 Independent SMP employees and
                                      administrators
  -----------------------------------------------------------------------

A person may be separately provisioned in more than one boundary. That
does not create a shared identity, shared credential, or inherited
authorization.

### 3.3 Prohibited behaviour

The following are prohibited:

-   A Commerce account automatically authenticating into Academic.
-   An account in one Commerce instance automatically authenticating
    into another Commerce instance.
-   An SMP employee identity automatically becoming a tenant application
    identity.
-   Sharing user records, password hashes, roles, claims, sessions,
    refresh tokens, or authorization grants across boundaries.
-   Treating a matching email address, mobile number, username, tenant
    ID, or user ID as proof of identity or authorization in another
    boundary.
-   Implicit account linking, identity federation, single sign-on, or
    access inheritance between these boundaries.
-   Falling back to another application or instance identity store when
    the requested boundary cannot be resolved.

If the same individual needs access to another boundary, a separate
account must be provisioned and authorized in that boundary. Any future
exception would require an explicit change to this governance document
and owner approval; it must not be introduced as an implementation
convenience.

### 3.4 Tenant and instance identifiers

Existing EAOS tenant and application-instance identifiers are strings
(for example, values in the form `tenant-...`). Identity implementation
must preserve the established identifier contracts and must not convert
tenant or instance identifiers to GUIDs merely to satisfy a historical
identity implementation.

Keep these concepts distinct:

-   Tenant ID
-   Application ID
-   Application-instance ID
-   Identity user ID
-   Role ID
-   Permission ID

The identity user ID type must be selected consistently with the
approved identity-store design. It must not be confused with or
substituted for tenant or application-instance identifiers.

Where each application instance has its own database, the database
boundary contributes to isolation. The application-instance context must
still be explicit and validated in authentication, tokens, runtime
services, and audit records.

## 4. Authentication framework and identity ownership

### 4.1 ASP.NET Core Identity

EAOS SaaS applications are role-based authorization applications.
ASP.NET Core Identity is the required framework direction for managing:

-   User accounts
-   Password hashing and verification
-   Password policy and password changes
-   Roles and role assignments
-   Claims
-   Authentication tokens and security tokens
-   Account lockout and related security state
-   Email confirmation and password recovery where enabled
-   Identity profile data supported by the approved user model

Using a common framework does not mean using a common global user store.
Each application instance and SMP must retain its own identity boundary.

### 4.2 Identity store ownership

The identity store must be scoped to exactly one security boundary. The
approved implementation design must identify:

-   Which database owns the identity records
-   How the application and instance scope is resolved
-   How migrations are executed through the existing tenant-database
    provisioning/migration mechanism
-   How identity data is backed up, restored, and recovered with its
    owning instance
-   How identity queries are prevented from crossing the boundary

The repository assessment on 9 December 2026 found no implemented shared
ASP.NET Core Identity host, no `EAOS.Identity`, `DruChi.Identity`, or
`DruChiIdentityDbContext` project/context, and no password-based
authentication flow. Existing sign-in was email/mobile OTP backed by an
access-control JSON store. A historical reference-tree implementation is
not an accepted implementation baseline and must not be copied without
reconciling its database provider, identifier types, schema, and
security behaviour.

Accordingly, this document defines the target requirements; it does not
assert that password authentication or the identity schema is already
present.

### 4.3 No global tenant-user directory for authentication

A platform-level directory may be considered only for non-authenticating
operational metadata if separately approved. It must not become a global
credential store or a mechanism for sharing tenant identities. No
cross-boundary user lookup may grant or imply authentication.

## 5. Shared Login Component Kit

### 5.1 Ownership

EAOS Core must provide and maintain one reusable **Login Component Kit**
for all EAOS applications and SMP.

The shared kit is the only approved login UI implementation. Each
application must consume the shared component and must not independently
create, duplicate, fork, or replace its login UI.

### 5.2 Shared component responsibilities

The shared kit owns the common login experience and presentation,
including as applicable:

-   Login page structure and layout
-   Username and password input controls
-   Password visibility control
-   Remember-me presentation where supported by the authentication
    contract
-   Form-level validation presentation
-   Authentication progress/loading states
-   Generic authentication failure presentation
-   Forgot-password and password-reset screens
-   Change-password screen
-   Forced-password-change messaging and flow
-   Session-expiry and re-authentication presentation
-   Responsive presentation for supported Web, Desktop, and Mobile
    clients
-   Accessibility and keyboard interaction
-   Integration with EAOS shared design tokens, typography, and theme
    contexts

The shared kit is a UI capability. It does not own a shared global
identity store and must not weaken identity isolation.

### 5.3 Application responsibilities

Applications provide configuration and consume the shared component.
They may supply approved configuration such as:

-   Application display name
-   Application logo and approved brand assets
-   Supported theme/design-token configuration
-   Login title and explanatory text
-   Authentication methods supported by the application-instance
    authentication service
-   Help/support links
-   Legal and privacy links

Applications must not use configuration as a way to replace the shared
login implementation or introduce an independent login form.

Application-specific authentication rules must be implemented behind
approved shared contracts and server-side services, not by duplicating
UI.

### 5.4 SMP

SMP must also consume the EAOS Core Login Component Kit. SMP
authenticates only against its own independent identity boundary.
Sharing the login component does not share SMP users or tenant
application users.

### 5.5 Shared UI governance

If the required Login Component Kit capability or a required shared
element does not exist in the repository, an application must not
silently create a local substitute. The missing shared capability must
be documented with its proposed contract, ownership, API, reuse scope,
and tests, and submitted for owner approval before implementation.

## 6. Web, Desktop, and Mobile authentication context

### 6.1 Web

For web applications, the requested application instance is resolved
from the trusted host mapping. The host is a lookup input, not an
authorization credential.

-   An application apex/root host without an instance subdomain opens
    the relevant product's public registration/landing experience.
-   A valid registered instance host opens the shared Login Component
    for that instance.
-   An invalid, unassigned, malformed, suspended, inactive, or
    cross-application host must not fall back to registration or another
    instance.
-   The server must resolve the host to the exact registered application
    instance and validate its lifecycle state before authentication
    proceeds.
-   The user must not select or submit an arbitrary tenant,
    application-instance, or database identifier to choose the
    authentication boundary.

The intended web sign-in experience is conventional username/password
login. The existing OTP account-discovery flow is not a substitute for
the required web username/password login. Desktop/Mobile OTP discovery
remains a distinct flow as described below.

### 6.2 Desktop and Mobile

Desktop and Mobile may use an application-specific email/mobile
discovery and OTP flow to identify and select an instance the user is
independently authorized to access.

-   The installed client establishes the application identity through
    trusted client configuration.
-   Contact discovery is not authorization.
-   OTP verification must complete before authorized instance membership
    is disclosed or selected.
-   The client must show only instances for which the user has a
    separately provisioned identity/membership in that installed
    application's security boundary.
-   The selected instance must be revalidated by the server.
-   A session or local database from one instance must not be reused for
    another instance.

This native flow must not create cross-application or cross-instance
identity sharing.

### 6.3 Host and client context validation

For every authentication or session-establishment request, the backend
must establish and validate:

-   Application identity
-   Application-instance identity, where applicable
-   Instance lifecycle/availability
-   Identity-store boundary
-   User identity within that boundary
-   Applicable authentication and authorization state

Hostname, request parameters, local storage, client-supplied tenant IDs,
and client-supplied database names must never independently determine
authorization.

## 7. Session and token isolation

Every authenticated session or token must be bound to the exact security
boundary in which it was issued.

The authentication design must define and validate the necessary
application and instance context in the server-side session/token
contract. At minimum:

-   A token issued for one application must be rejected by another
    application.
-   A token issued for one application instance must be rejected by
    another instance of the same application.
-   SMP tokens must be rejected by tenant applications, and tenant
    application tokens must be rejected by SMP.
-   Audience, issuer, signing keys, token validation configuration, and
    session lookup must not permit cross-boundary acceptance.
-   Refresh credentials and session identifiers must be isolated and
    revocable within their owning boundary.
-   The backend must revalidate instance lifecycle and relevant
    account/security state.
-   Logout and credential/security changes must invalidate or rotate
    relevant sessions according to the approved session design.

A token's possession is not sufficient if its application/instance
context does not match the current trusted request context.

## 8. User provisioning and initial accounts

### 8.1 Separate provisioning

Users must be provisioned independently inside the target
application-instance identity boundary. Creating a user in one instance
must not create the user in another instance or SMP.

### 8.2 Initial administrative users and roles

Each applicable application-instance boundary must be provisioned with
the two initial administrative user accounts required by the owner:

-   **Super Admin** --- an initial administrator user account.
-   **Admin** --- an initial administrator user account.

The mandatory role names are:

-   `Admin`
-   `User`

The term **Super Admin** identifies the required initial user account.
It does not, by itself, approve creation of a separate `SuperAdmin`
role. Whether a distinct `SuperAdmin` role is required, and what
additional authority it would have, remains an explicit owner decision.

Initial users must be seeded independently in each applicable security
boundary. Their accounts must not be global or shared.

Provisioning must not silently reset an existing administrator's
password on a retry. Initial credential delivery and recovery must
follow the approved secure account-provisioning policy.

### 8.3 Application-specific roles

Applications may define application-specific roles within their own
security boundary.

The following are role candidates supplied during governance discussion,
not a claim that all have been approved, seeded, or implemented.

**Commerce role candidates:** - Manager - Salesman - Sales Executive -
Billing Operator - Auditor - Accountant - Stock Controller - Purchase
Officer - Warehouse Manager - Inventory Clerk - Cashier - Delivery
Executive - Branch Manager - Customer Service Executive

**Academic role candidates:** - Chairman - Director - Principal - Dean -
Co-Ordinator - Receptionist - Teacher - Librarian - Physical Trainer -
Lab Assistant - Counselor - Accountant - Vice Principal - Registrar -
Admission Officer - Exam Controller - Fees Officer - Student Affairs
Officer - Hostel Warden - Transport Coordinator - HR/Payroll Officer -
IT Administrator

Each application must approve and maintain its own role catalogue and
map roles to its actual permission catalogue. Role names must not imply
permissions that are absent from the approved permission model.

### 8.4 Permission identifiers

Authorization must use the permission identifiers defined in the current
approved permission catalogue. Implementations must inspect and reuse
those identifiers rather than inventing a new naming convention or
assuming that illustrative names are registered permissions.

## 9. Authorization governance

### 9.1 Role-based authorization

EAOS applications use role-based authorization. Roles group permissions;
they are not a substitute for checking the required permission at the
protected operation.

The backend is authoritative for authorization. Frontend navigation and
controls may hide unavailable capabilities for usability, but must not
be relied upon to secure data or operations.

### 9.2 Boundary-scoped roles and claims

Roles, claims, permission grants, and policy assignments belong to the
user's current application-instance boundary. They must never be loaded
from, inherited from, or resolved against another boundary.

A role assignment in Commerce/North Retail has no effect in
Commerce/South Retail, Academic, or SMP.

### 9.3 Authorization checks

Protected operations must validate, as applicable:

1.  The trusted application and instance context.
2.  The authenticated user belongs to that exact boundary.
3.  The account is active and not locked or otherwise blocked.
4.  Required password-change or other security steps are complete.
5.  The requested permission is granted within that boundary.
6.  The target resource belongs to the same permitted
    application-instance scope.
7.  The application instance and relevant module/feature are available
    and entitled.

### 9.4 Subscription and feature entitlements

Identity authentication does not grant subscription entitlement. Feature
access must also respect EAOS subscription and plugin/feature
entitlement rules.

Feature-level subscription restrictions must be enforced independently
by the backend and reflected in the frontend. Offline clients must use
securely provisioned, appropriately bounded entitlement data and must
not treat UI visibility as authorization.

## 10. Forced password change

### 10.1 User-level property

The user model must support the following boolean property:

  ------------------------------------------------------------------------------------
  Property                       Type              Default           Meaning
  ------------------------------ ----------------- ----------------- -----------------
  `ChangePasswordAtFirstLogin`   Boolean           `false`           When enabled, the
                                                                     user must change
                                                                     their password
                                                                     before accessing
                                                                     the application.

  ------------------------------------------------------------------------------------

This is a user-level security property scoped to the user's own
application-instance identity boundary. It is not a global application
setting.

An administrator or another specifically authorized user may enable or
disable the property, subject to the application's authorization policy.

### 10.2 Use cases

The feature is intended for accounts provisioned by an administrator or
organization, including:

-   Salesmen
-   Parents
-   Students
-   Teachers and other employees
-   Other users receiving initial or administrator-issued credentials

It may be enabled when an account is created with an initial password.
It may also be enabled later, including as part of an
administrator-initiated password reset.

### 10.3 Required flow

1.  The user submits credentials through the shared Login Component.
2.  The backend authenticates the credentials within the exact
    application-instance identity boundary.
3.  The backend checks `ChangePasswordAtFirstLogin`.
4.  If the property is `false`, normal authentication continues, subject
    to all other security and authorization checks.
5.  If the property is `true`, the backend establishes only a restricted
    password-change-required state.
6.  The shared Login Component presents the shared Change Password
    screen.
7.  The user must submit a valid new password that satisfies the
    configured password policy.
8.  The backend securely updates the password, clears
    `ChangePasswordAtFirstLogin`, and invalidates or rotates the
    restricted session/credentials.
9.  The user may then establish or receive a normal authenticated
    session, subject to the usual account, instance, permission, and
    entitlement checks.

### 10.4 Restricted session

A password-change-required session is not a normal application session.

Until the password change succeeds, it must not access:

-   Dashboards
-   Entity lists or records
-   Business operations or transactions
-   Reports
-   Protected application APIs
-   Background or synchronization operations on behalf of the user
-   Any other protected application functionality

It may access only the minimum endpoints required to change the
password, obtain relevant security feedback, and sign out.

### 10.5 Enforcement

The restriction must be enforced by backend authorization
middleware/policies or an equivalent central enforcement mechanism. It
must cover direct API requests, not merely frontend routes or
navigation.

The shared UI must clearly explain that the administrator requires a
password change before continuing. Applications must not implement their
own forced-password-change screens.

### 10.6 Security and audit

-   Passwords must be processed using the approved ASP.NET Core Identity
    password hashing and verification mechanisms.
-   Plaintext passwords must never be stored, logged, or placed in URLs.
-   New passwords must satisfy the configured password policy.
-   The restricted session must be invalidated or rotated after
    successful password change.
-   The system must record the requirement being set and the successful
    completion, without recording password values.
-   Failed password changes must not clear the property.
-   A failed or abandoned password-change flow must not grant normal
    application access.
-   Enabling this property in one instance must not affect the same
    person's separately provisioned account in another instance.

### 10.7 Meaning of "first login"

The property is a workflow flag indicating that a password change is
required before application access. It can be enabled at account
creation or later by an authorized administrator. Therefore, it is not
limited to the user's chronological first-ever login; it also supports
later forced changes after administrative resets or security events.

## 11. Password and account lifecycle

The implementation must define and consistently enforce:

-   Password creation and hashing
-   Password verification
-   Password complexity/length policy
-   Password change
-   Administrator-initiated password reset
-   User-initiated password recovery
-   Account lockout and failed-attempt handling
-   Security-stamp/session invalidation
-   Account activation/deactivation
-   Email confirmation where used
-   Audit events for security-sensitive changes

The exact password policy values, recovery channels, lockout thresholds,
token lifetimes, and operational delivery providers require explicit
configuration/approval. They must not be guessed or silently hardcoded
as governance decisions.

## 12. Offline and native-client requirements

EAOS supports offline-first application operation. Authentication and
identity isolation must remain consistent across Web, Desktop, and
Mobile.

-   Each application instance must have its own local database and
    identity/session context on the device.
-   Local credentials and tokens must be protected using
    platform-appropriate secure storage.
-   A local session must remain bound to its originating application and
    instance.
-   Switching instances must not reuse another instance's identity state
    or local database handle.
-   Pending synchronization work must remain bound to the instance that
    created it.
-   The client must not allow protected offline access when the local
    security state indicates that a mandatory password change is
    pending.
-   The backend remains authoritative for authentication and
    authorization when connectivity is available.
-   Offline authorization and entitlement data must be bounded,
    integrity-protected, and scoped to the originating instance.

The precise offline forced-password-change behaviour must be designed so
that a user cannot bypass a server-required password change by entering
offline mode. Where the client cannot safely establish that the required
password change is complete, protected access must remain blocked until
the security state is reconciled.

## 13. Auditing and security monitoring

Identity-related audit events must be recorded within the owning
security boundary or an approved audit system that preserves strict
boundary isolation.

Events should include, as applicable:

-   User creation, activation, deactivation, and deletion
-   Role and permission assignment changes
-   Successful and failed authentication
-   Account lockout and unlock
-   Password reset and password change
-   `ChangePasswordAtFirstLogin` being enabled or disabled
-   Completion or failure of the forced password-change workflow
-   Session creation, revocation, and security-state changes
-   Rejected cross-application or cross-instance access attempts

Audit records must identify the relevant application and instance
context. They must not contain plaintext passwords, password hashes, OTP
values, recovery secrets, or bearer tokens.

## 14. API and service design requirements

The implementation must expose authentication operations through
approved backend contracts. Exact routes and DTO names are
implementation decisions and must be documented before coding.

The contracts must ensure:

-   The application/instance context is resolved from trusted
    server-side context.
-   Credentials are verified only against the identity store belonging
    to that context.
-   Login responses distinguish a normal authenticated session from a
    restricted password-change-required state without leaking sensitive
    information.
-   Password-change operations accept only the restricted session/state
    intended for that flow.
-   Normal protected APIs reject restricted sessions.
-   Session/token issuance is bound to the correct application and
    instance.
-   Error responses do not disclose whether an account exists in another
    boundary.
-   Authentication and recovery endpoints are rate-limited and protected
    against brute-force and enumeration.
-   Administrative user and role management operations require explicit,
    boundary-scoped permissions.

The earlier repository assessment recorded a proposed username/password
web-login route, but that proposal is not an approved API contract. Do
not treat a route mentioned in an assessment report as implemented or
final without owner approval and repository verification.

## 15. Data and migration governance

Identity schema changes must be additive and must use the existing EAOS
tenant database provisioning and migration mechanisms.

Before implementation, the design must specify:

-   Identity tables and ownership
-   User and role key types
-   String tenant and application-instance identifier handling
-   Required indexes and uniqueness constraints scoped to the correct
    boundary
-   Password and security-state fields
-   Migration ordering and rollback/recovery approach
-   Provisioning and seeding behaviour
-   Upgrade behaviour for existing tenants
-   Backup and restore implications

Do not copy a historical PostgreSQL/GUID-based identity implementation
into the current SQL Server/string-ID architecture without a deliberate,
reviewed migration design.

Do not perform destructive schema changes, convert existing tenant
identifiers, reset existing user passwords, or migrate existing
authentication data without explicit owner approval.

## 16. Shared component and package governance

The Login Component Kit must be delivered as an EAOS Core shared
capability and consumed by all applications.

The implementation proposal must identify:

-   Package/project ownership
-   Public component and configuration contracts
-   Authentication service integration contract
-   Shared form and validation behaviour
-   Theme/design-token integration
-   Accessibility requirements
-   Web/Desktop/Mobile support boundaries
-   Automated component and integration tests
-   Versioning and compatibility policy

Application code may compose the shared component through approved
configuration, but may not fork or copy its implementation.

## 17. Mandatory security acceptance tests

Implementation is not complete until automated tests prove the
following.

### 17.1 Identity isolation

-   A Commerce user cannot authenticate to Academic using the Commerce
    identity.
-   A user in Commerce instance A cannot authenticate to Commerce
    instance B using the instance A identity.
-   An Academic user cannot authenticate to Commerce.
-   An SMP user cannot authenticate to a tenant application.
-   A tenant application user cannot authenticate to SMP.
-   Matching email/mobile/username values across boundaries do not
    create access.
-   Matching or guessed user IDs do not create access.
-   A token issued for one boundary is rejected in every other boundary.
-   Roles, claims, permissions, sessions, and refresh credentials do not
    cross boundaries.
-   Invalid, inactive, suspended, malformed, or cross-application hosts
    cannot fall back to another identity boundary.

### 17.2 Shared login UI

-   All applications and SMP use the EAOS Core Login Component Kit.
-   No application has a locally duplicated or forked login
    implementation.
-   Branding and approved options can be configured without replacing
    the shared component.
-   The shared login and password-change experiences work across the
    supported client surfaces.

### 17.3 Forced password change

-   `ChangePasswordAtFirstLogin` defaults to `false`.
-   An authorized administrator can enable it for a user in the current
    boundary.
-   An unauthorized user cannot enable or disable it.
-   When enabled, valid credentials do not grant normal application
    access.
-   The user is restricted to the password-change and sign-out flow.
-   Direct API calls to protected resources are rejected while the
    change is pending.
-   A failed password change leaves the restriction enabled.
-   A successful password change clears the property and permits a
    normal session only after required checks.
-   The restricted session cannot be reused as a normal session.
-   Enabling the flag in one instance does not affect another instance's
    separately provisioned account.
-   The forced-change workflow works after account creation and after an
    administrator-initiated reset.

### 17.4 Authorization and lifecycle

-   Backend permission checks reject unauthorized operations even if the
    frontend exposes a route or control.
-   A role in one instance grants no permissions in another instance.
-   Inactive/locked users and unavailable instances are rejected.
-   Subscription and feature entitlements are independently enforced.
-   Audit records capture security events without sensitive credential
    material.

## 18. Implementation governance and stop conditions

The repository assessment performed on 9 December 2026 found that the
current codebase did not yet contain the proposed ASP.NET Core Identity
host, password verifier, password login endpoint, or shared login
component. Existing sign-in was email/mobile OTP using an access-control
JSON store. The historical identity implementation was in a reference
tree and did not match the current SQL Server and string tenant-ID
architecture.

Therefore:

1.  Treat this document as the target governance baseline, not proof of
    implementation.
2.  First prepare a repository-aligned technical design and inventory of
    existing authentication, authorization, provisioning, database, and
    shared UI capabilities.
3.  Use current permission identifiers and existing tenant database
    migration infrastructure.
4.  Preserve string tenant and instance identifiers.
5.  Design identity storage per application-instance boundary and
    separately for SMP.
6.  Define the shared Login Component Kit contract before any
    application-specific login work.
7.  Define the forced-password-change restricted-session contract and
    backend enforcement before implementing the UI.
8.  Stop and request owner approval if implementation requires a
    destructive migration, changes existing identifier contracts,
    changes the security boundary, introduces identity federation,
    creates a local login UI, or requires a new shared component/engine
    not already approved.
9.  Do not silently invent roles, permissions, API contracts, password
    policy values, or external OTP/email/SMS providers.
10. Do not commit or push implementation changes unless separately
    authorized.

## 19. Decisions and items requiring explicit approval

The following items are not settled merely by this document and must be
resolved during detailed design or by owner decision:

-   Whether `Super Admin` is only an initial user account or whether a
    distinct `SuperAdmin` role is required.
-   The exact identity schema and user key type.
-   The exact identity database ownership and migration implementation
    for each instance and SMP.
-   The final username format and uniqueness rules within a boundary.
-   Password policy values and lockout thresholds.
-   Password recovery and email/mobile delivery providers.
-   Session/token lifetimes, signing-key ownership, and refresh-token
    policy.
-   The exact authentication API routes and request/response contracts.
-   The approved role catalogues and their permission mappings for each
    application.
-   The exact offline re-authentication and forced-password-change
    reconciliation behaviour.

These decisions must be documented and approved without weakening the
mandatory isolation and shared-UI rules.

## 20. Final governance statement

EAOS must provide a single, centrally maintained authentication UI
experience through the EAOS Core Login Component Kit while maintaining
completely independent identity and authentication boundaries for every
application instance and for SMP.

No user, credential, role, claim, permission grant, session, or token
may be shared or inherited across application or instance boundaries. A
user who needs access to another boundary must be separately provisioned
there.

Where `ChangePasswordAtFirstLogin` is enabled for a user, the backend
must prevent all protected application access until the user
successfully changes the password through the shared EAOS
password-change experience.

These requirements are mandatory platform governance constraints. All
identity architecture, implementation, provisioning, client integration,
and security verification must comply with them.
