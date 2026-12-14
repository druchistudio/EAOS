# EAOS Application Launch Steps

**Document type:** EAOS Governance Specification\
**Status:** Proposed for Owner Review\
**Scope:** Web, Desktop and Mobile application discovery,
authentication, tenant/application-instance resolution and launch\
**Applies to:** DruChi Studio, DruChi Commerce, DruChi Academy, DruChi
Resort, DruChi CRM and future EAOS applications\
**Related baseline:** `EAOS-IMPLEMENTATION-009-v1.md`, especially
Sections 2.6--2.9, 7, 8, 9, 10, 11, 12 and 18

------------------------------------------------------------------------

## 1. Purpose

Define the standard process by which an EAOS application is opened for
the correct tenant and application instance across Web, Desktop and
Mobile.

The process must support:

-   Independent customer-facing applications with their own product
    domains and runtime entry points.
-   Multiple applications registered by one global tenant.
-   Multiple instances of the same application owned by one tenant.
-   Web resolution through an instance-specific subdomain or verified
    custom domain.
-   Desktop and Mobile tenant discovery through the user's registered
    email address or mobile number, followed by identity verification.
-   Authorization of users against the exact application instances they
    are permitted to access.
-   Independent server-side SQL databases and per-instance local SQLite
    databases.
-   Multiple simultaneous Desktop windows, each bound to a different
    application instance.
-   Existing EAOS plugin, subscription, entitlement, metadata and
    runtime-engine architecture.

This document does **not** define a generic customer application
launchpad. Each EAOS product is an independent application experience.
Customers enter the product they use through that product's own domain
or installed application.

## 2. Governing architectural principles

1.  **Application identity is independent:** DruChi Commerce, DruChi
    Academy and other products have distinct application identities,
    customer-facing entry points and deployment configuration.
2.  **Tenant identity is global:** One organization has one global EAOS
    tenant identity even when it subscribes to multiple applications.
3.  **Application instance is the runtime isolation unit:** Every
    instance has an immutable instance ID, application-scoped instance
    code, lifecycle/subscription state, plugin composition,
    configuration, domain mapping and exactly one authoritative server
    database assignment.
4.  **Web uses host-based instance discovery:** A known subdomain or
    verified custom domain maps to one exact application instance.
5.  **Desktop/Mobile use account-based discovery:** The installed
    product is already known. The user supplies a registered email
    address or mobile number; EAOS verifies identity and discovers the
    user's authorized tenant and application-instance memberships.
6.  **Authentication is not authorization:** A verified email/mobile
    authenticates or helps identify a user. It does not, by itself,
    grant access to a tenant, instance or database.
7.  **Server-side resolution is authoritative:** The client must never
    choose a tenant database, connection string or authoritative
    instance context.
8.  **No customer-facing internal IDs:** Web URLs must not expose
    internal application-instance IDs. Internal IDs may be used in
    authenticated API contracts and diagnostics where appropriate.
9.  **Per-instance data isolation:** Each instance has its own server
    database and, on each device installation that uses it, its own
    local SQLite database.
10. **No generic customer launchpad:** SMP is employee-facing.
    Customer-facing product entry points remain independent.

## 3. Application identity and domain conventions

### 3.1 Production application domains

Each product has its own root domain. Each application instance receives
a unique subdomain under that product's root domain.

  --------------------------------------------------------------------------------------------
  Product                 Application root domain Example instance URL
  ----------------------- ----------------------- --------------------------------------------
  DruChi Commerce         `druchi-commerce.com`   `https://north-retail.druchi-commerce.com`

  DruChi Academy          `druchi-academic.com`   `https://north-retail.druchi-academic.com`
  --------------------------------------------------------------------------------------------

The examples are the required domain convention. Actual DNS records,
domain ownership and certificate deployment must be configured and
verified in the target environment.

### 3.2 Local development domains

  Product             Development port Example instance URL
  ----------------- ------------------ ---------------------------------------
  DruChi Commerce                 5174 `https://north-retail.localhost:5174`
  DruChi Academy                  5175 `https://north-retail.localhost:5175`

Local development must use the same host-based resolution model as
production. The application is selected by trusted
application/deployment configuration for the relevant listener/port; the
tenant instance is selected by the registered host mapping.

The repository's actual Vite, Host, proxy and certificate configuration
must be inspected before changing ports or scripts. The examples above
are the required target convention, not permission to overwrite working
configuration blindly.

### 3.3 Application root domain behavior

A request to an application's root/apex domain without an instance
subdomain opens that product's own public website, landing page or
registration experience.

Examples:

-   `https://druchi-commerce.com` opens the DruChi Commerce product
    entry experience.
-   `https://druchi-academic.com` opens the DruChi Academic product
    entry experience.

A root-domain request must never silently select a tenant database.

### 3.4 Instance subdomain behavior

Every application instance must have a unique subdomain within its
application's domain, including multiple instances owned by the same
tenant and application.

Example: one tenant may own:

-   `https://main-store.druchi-commerce.com`
-   `https://wholesale.druchi-commerce.com`
-   `https://branch-01.druchi-commerce.com`

These subdomains identify different application instances. The subdomain
is an application-instance routing key, not necessarily the global
tenant code or tenant identity.

The web application opens directly at `/` after resolution. It must not
redirect customers to an internal route such as
`/applications/{application}/instances/{instanceId}/app`.

### 3.5 Custom domains

A tenant may register an optional customer-owned custom domain for an
application instance. A verified custom domain maps to exactly one
active application instance at a time.

Custom-domain ownership verification, HTTPS certificate
issuance/renewal, activation, suspension and reassignment are controlled
domain-lifecycle operations. An unverified custom domain must not serve
a tenant application.

## 4. Control-plane records and ownership

Reuse the existing SQL-backed control-plane model and equivalent
existing entities. Do not create duplicate registries or duplicate
tables merely to match conceptual names.

  -----------------------------------------------------------------------
  Logical record/domain               Responsibility
  ----------------------------------- -----------------------------------
  `Applications`                      Product identity, application code,
                                      display data and configured root
                                      domain

  `Tenants`                           One global organization identity

  `TenantApplications`                Registration and subscription
                                      relationship between a tenant and
                                      an application

  `ApplicationInstances`              One or more runtime instances for a
                                      tenant/application registration

  `ApplicationInstanceDomains`        Unique subdomain and verified
                                      custom-domain mappings to exact
                                      instances

  `TenantDatabases`                   Authoritative server database
                                      assignment for each application
                                      instance

  `TenantMemberships`                 User-to-tenant membership

  `ApplicationInstanceMemberships`    Effective user access to individual
                                      application instances

  Identity/contact records            User identity, verified
                                      email/mobile and authentication
                                      status

  Application registration contacts   Organization's application-specific
                                      administrative/business contact
                                      details, where required
  -----------------------------------------------------------------------

### 4.1 Registered Tenants concept

Each application must have an application-scoped registration
relationship. The registration and instance records must support the
unique application instance code, optional custom domain mapping and
database assignment.

The conceptual `Registered Tenants` view for an application must be
derived from the application's tenant registrations, instances, domains
and database assignments. It must not create a duplicate global tenant
identity for every product.

The unique instance code is used as the tenant-facing subdomain label
for that particular application instance. It must be unique within the
relevant application root domain and map to exactly one instance.

### 4.2 Email and mobile storage

Store user email addresses and mobile numbers in the identity/user
domain, including verification status and normalized lookup values.
Store the organization's registered administrative/business contact
details against the appropriate tenant/application registration where
needed.

Do not treat an organization's contact number or email as the user's
identity record. Multiple employees may belong to the same tenant, and
one user may belong to multiple tenants or application instances.

Email/mobile discovery must resolve a user identity and then retrieve
that user's authorized memberships. It must not grant access solely
because the person knows an organization's contact detail.

## 5. Web application launch process

Web uses the requested hostname to discover the exact application
instance before the user is authenticated. Authentication and
authorization then determine whether the user may enter that instance.

### Step 1 --- Customer opens a product URL

Examples:

-   `https://north-retail.druchi-commerce.com`
-   `https://north-retail.druchi-academic.com`
-   A verified custom domain mapped to an application instance.

### Step 2 --- Request reaches the correct application host

DNS and the hosting/reverse-proxy configuration route the request to the
correct product runtime/EAOS Host. Wildcard DNS and TLS must support
tenant subdomains. Trusted proxy and forwarded-host settings must be
configured.

### Step 3 --- Identify the application

Determine the product from configured application root-domain
registration and trusted deployment/host configuration.

Do not identify the product using arbitrary client-supplied headers or
an untrusted query parameter.

### Step 4 --- Normalize and validate the hostname

Canonicalize the host and validate its format. Apply trusted-proxy
rules. Reject spoofed or conflicting host information.

### Step 5 --- Resolve the exact instance-domain mapping

Look up the complete normalized hostname in the persisted, authoritative
application-instance domain registry.

-   A known tenant subdomain resolves to its exact instance.
-   A verified custom domain resolves to its exact mapped instance.
-   An application root domain resolves to the product's
    public/registration experience, not a tenant database.
-   An unknown subdomain is rejected or shown a safe product not-found
    experience.
-   An unverified custom domain is rejected.

### Step 6 --- Validate the mapped instance

Confirm that the mapping, tenant, application and instance are
internally consistent and that the instance/domain is active and
eligible for runtime access.

Reject suspended, unverified, ambiguous, conflicting or inactive
mappings.

### Step 7 --- Resolve the database

Retrieve the server database assignment from the trusted control plane
using the resolved immutable application-instance identity.

Never construct a database name, connection string, tenant ID or
permission from hostname text.

### Step 8 --- Authenticate the user

If the user does not have a valid session, present the product's
approved authentication experience. Authentication may be shared across
EAOS products, but the application must still establish the correct
application-instance context.

### Step 9 --- Authorize the user

Validate:

-   User identity and active session.
-   Tenant membership.
-   Application-instance membership/access.
-   Application and instance lifecycle.
-   Subscription status.
-   Plugin and feature entitlements.
-   Required permissions.

A valid host mapping does not itself authorize a user.

### Step 10 --- Establish trusted runtime context

Create a server-trusted context containing the resolved tenant,
application, immutable instance ID, authorized user/membership, database
assignment and applicable entitlement/permission context.

The browser must not be able to replace this context by submitting a
different tenant, instance or database value.

### Step 11 --- Load the application

Load the correct instance's application configuration, metadata, active
plugin composition, navigation and runtime experience. Open the
application at `/`.

### Web resolution summary

  ------------------------------------------------------------------------
  Request                              Expected behavior
  ------------------------------------ -----------------------------------
  `druchi-commerce.com`                DruChi Commerce public/registration
                                       experience

  `north-retail.druchi-commerce.com`   Resolve the exact registered
                                       Commerce instance

  `wholesale.druchi-commerce.com`      Resolve a different Commerce
                                       instance

  `north-retail.druchi-academic.com`   Resolve the exact Academic instance

  Verified custom domain               Resolve its exact mapped instance

  Unknown subdomain                    Reject or safe not-found/product
                                       landing

  Suspended instance                   Block runtime access

  Unverified custom domain             Reject tenant runtime
  ------------------------------------------------------------------------

## 6. Desktop and Mobile application launch process

Desktop and Mobile do not receive a tenant-specific subdomain when first
launched. They already know which EAOS product they represent, but they
do not yet know the user's tenant or selected application instance.

Therefore, these clients use registered email/mobile account discovery
followed by identity verification.

### Step 1 --- Launch the installed product

Examples:

-   DruChi Commerce Desktop.
-   DruChi Commerce Mobile.
-   DruChi Academic Desktop.
-   DruChi Academic Mobile.

The installed product obtains its application identity and EAOS API
endpoint from trusted application build/deployment configuration. The
client must not let the user arbitrarily change the application
identity.

### Step 2 --- Ask for registered email or mobile

On first use, show the product-branded sign-in/discovery screen:

**"Enter your registered email address or mobile number to find your
organization."**

The user may enter either:

-   Registered email address; or
-   Registered mobile number, normalized with country calling code.

The client sends the discovery request to the configured EAOS identity
endpoint together with its trusted product/client context.

### Step 3 --- Perform account discovery without disclosure

EAOS checks the normalized contact through the identity service.

The response must not disclose whether an email, mobile number, tenant
or organization exists. Use a consistent response and rate limiting to
prevent account enumeration.

If the contact is eligible, EAOS sends an OTP through the
registered/verified channel.

### Step 4 --- Verify identity

The user enters the OTP. EAOS validates:

-   OTP validity and expiry.
-   Attempt limits and rate limits.
-   Contact verification status.
-   Challenge purpose and client/session binding.

Only after successful verification does EAOS establish the authenticated
user identity.

Email/mobile alone is not sufficient authentication or authorization.

### Step 5 --- Discover tenant memberships

EAOS resolves the authenticated user's global tenant memberships.

A user may belong to more than one tenant. The discovery result must
support all relevant memberships without assuming that one email/mobile
identifies exactly one organization.

If organization selection is necessary, show only organizations to which
the authenticated user actually belongs.

### Step 6 --- Discover instances for the installed application

Using the trusted installed application identity, EAOS retrieves only
the application instances for which the authenticated user has effective
access.

The result must respect:

-   Tenant membership.
-   Application-instance membership.
-   Instance lifecycle.
-   Subscription state.
-   Application compatibility.
-   Plugin/feature entitlements.
-   User permissions.

Do not show instances from unrelated applications in a generic
cross-product launcher.

### Step 7 --- Select an instance

-   If exactly one eligible instance exists, the application may proceed
    directly after authorization.
-   If multiple eligible instances exist, display an instance selector.
-   If no eligible instance exists, show a safe product-specific message
    explaining that no accessible instance is available and direct the
    user to the product's approved registration/support process.

The selector should display useful organization and instance names, not
internal database names or raw connection information.

### Step 8 --- Request authorization for the selected instance

The client submits the selected instance reference to the server. The
server independently verifies that the authenticated user may access it
and that the instance is active and eligible.

A client-supplied instance ID is only a selection reference; it is not
proof of authorization.

### Step 9 --- Establish the instance session/context

The server issues or establishes a secure authenticated session scoped
to the appropriate application and instance context.

The context includes the user, tenant, application, immutable instance
identity, effective authorization and entitlement information.

Do not put access tokens, refresh tokens, passwords or connection
strings in URL query parameters.

### Step 10 --- Provision or open the local SQLite database

The client selects the local database using the validated immutable
instance ID and the device-installation context.

Before use:

1.  Create or open only the database assigned to that instance.
2.  Verify its stored tenant/application/instance binding.
3.  Apply required local schema migrations.
4.  Initialize per-instance metadata and entitlement snapshots.
5.  Restore that instance's own synchronization cursors and pending
    commands.
6.  Refuse to reuse a database whose binding does not match.

Do not use raw host names, display names or tenant ID alone as the local
database identity.

### Step 11 --- Load the application

Load the selected instance's configuration, metadata, plugins and
authorized application experience.

### Desktop and Mobile discovery summary

  -----------------------------------------------------------------------
  Stage                   Desktop                 Mobile
  ----------------------- ----------------------- -----------------------
  Product identity        Known from installed    Known from installed
                          product                 product

  Tenant discovery        Registered email/mobile Registered email/mobile

  Identity verification   OTP                     OTP

  Instance list           Authorized instances    Authorized instances
                          for installed product   for installed product

  Instance selection      Select instance and     Select instance and
                          open workspace          switch workspace

  Local data              Separate SQLite per     Separate SQLite per
                          instance/device         instance/device

  Concurrent instances    Multiple simultaneous   Switching between
                          windows                 instances; multi-window
                                                  not required initially
  -----------------------------------------------------------------------

## 7. Email/mobile and tenant registration requirements

1.  Email and mobile must be normalized consistently and have
    uniqueness/verification rules defined by the identity domain.
2.  The system must support a user belonging to multiple tenants.
3.  A tenant's application registration contact must not automatically
    become an authorized application user.
4.  Organization administrators invite or authorize individual users
    through the existing membership/authorization process.
5.  User access is granted at the required tenant and
    application-instance scopes.
6.  Removing a membership must revoke future access and trigger the
    defined session/local-data lifecycle policy.
7.  Changing a user's email/mobile must follow a verified
    identity-change process and preserve audit history.
8.  Do not return organization names, tenant IDs or instance lists
    before identity verification.
9.  Do not use a shared business phone/email as a substitute for
    individual employee accounts.
10. The same identity and membership services must be reused by Web,
    Desktop and Mobile.

## 8. Multiple application instances

A tenant may own several instances of one application and may subscribe
to multiple different applications.

Example:

  ------------------------------------------------------------------------------------------
  Global tenant     Application       Instance code     Domain
  ----------------- ----------------- ----------------- ------------------------------------
  North Retail      Commerce          `main-store`      `main-store.druchi-commerce.com`

  North Retail      Commerce          `wholesale`       `wholesale.druchi-commerce.com`

  North Retail      Academic          `north-retail`    `north-retail.druchi-academic.com`
  ------------------------------------------------------------------------------------------

Each instance has its own:

-   Immutable instance ID.
-   Application-scoped instance code.
-   Domain mapping.
-   Subscription and lifecycle state.
-   Plugin composition.
-   Application configuration.
-   Server SQL Server database.
-   Local SQLite database per device installation that uses it.

The global tenant identity is shared; application registrations and
instances are independent.

## 9. Desktop multi-window requirements

Desktop must support simultaneous work in multiple instances, including
two instances of the same application.

Each window is an independent workspace bound to exactly one instance
for its lifetime unless the user explicitly closes/reopens it through a
controlled instance-switch operation.

Each window must own an independent immutable runtime context:

-   Tenant.
-   Application.
-   Application instance.
-   User and membership.
-   Authorization and entitlement snapshot.
-   SQLite database handle.
-   Synchronization worker/channel.
-   UI state.

No process-global "currently selected instance" may determine the
database or authorization context of all windows.

Opening a second instance must not redirect, mutate, disconnect or
change the first window's context. Window identity and IPC messages must
be validated against the window's bound instance.

Each instance must have independent database handles and sync workers.
Closing a window/session must safely release its resources without
deleting unsynchronized data.

## 10. Mobile instance switching requirements

1.  Display only instances authorized for the authenticated user and
    installed application.
2.  Selecting an instance opens its corresponding independent local
    SQLite database.
3.  Switching instances must not merge or relabel databases.
4.  Pending synchronization work remains associated with its originating
    instance.
5.  A local migration or sync failure for one instance must not corrupt
    or block another.
6.  Multi-window mobile behavior is not required for the initial
    implementation unless the platform later supports it.

## 11. Shared EAOS services and responsibilities

The entry-point discovery mechanisms differ, but all clients must
converge on common platform services.

  -----------------------------------------------------------------------
  Shared capability                   Responsibility
  ----------------------------------- -----------------------------------
  Application Catalogue               Trusted product identity and
                                      application configuration

  Identity/Authentication             User identity, email/mobile
                                      verification, OTP and sessions

  Tenant Membership                   User-to-tenant membership

  Application Instance Discovery      Find instances belonging to the
                                      installed application that the user
                                      may access

  Application Instance Authorization  Verify access to the selected
                                      instance

  Domain Registry/Host Resolver       Resolve Web hostnames to exact
                                      application instances

  Subscription/Entitlement            Validate application, plugin and
                                      feature access

  Provisioning/Database Registry      Resolve the exact instance database
                                      assignment

  Runtime Context                     Establish trusted
                                      tenant/application/instance context

  Local Database/Sync                 Isolated per-instance SQLite and
                                      synchronization lifecycle
  -----------------------------------------------------------------------

Do not create separate tenant registries or independent authorization
implementations for Web, Desktop and Mobile.

## 12. Security requirements

-   Hostnames are lookup inputs only.
-   Never derive SQL database names, connection strings, tenant IDs or
    permissions from arbitrary host text.
-   Validate trusted proxy and forwarded-host configuration; prevent
    Host-header spoofing.
-   Never trust client-supplied tenant, application, instance, database,
    plan or permission headers.
-   Never expose SQL credentials or raw connection strings to clients.
-   Never treat email/mobile knowledge as authorization.
-   OTP challenges must expire and have attempt/rate limits.
-   Do not disclose whether an account or tenant exists before
    successful verification.
-   Validate tenant and instance membership on the server for every
    protected operation.
-   Validate subscription, lifecycle and entitlements on the server;
    frontend checks are not sufficient.
-   Keep refresh credentials and secrets in platform secure storage
    where supported, not in SQLite.
-   Use secure transport for all authentication, discovery and
    application traffic.
-   Audit domain registration/reassignment, membership changes, instance
    access and administrative actions.
-   Unknown, suspended, unverified, ambiguous or conflicting domain
    mappings must fail safely.

## 13. Offline and local-data lifecycle

Each application instance used by a device installation must have its
own local SQLite database. The immutable application-instance ID is the
logical key for local database ownership and selection.

Each local database has independent:

-   Schema/migration version.
-   Instance binding.
-   Metadata/configuration snapshot.
-   Entitlement snapshot.
-   Sync cursor.
-   Queued commands.
-   Conflict/retry state.
-   Recovery and backup policy.

On opening a local database, verify the stored
tenant/application/instance binding against the authenticated and
server-resolved instance context. Never silently relabel a database to
another instance.

Define explicit behavior for logout, membership removal, instance
suspension, application uninstall and device reset. Never silently
destroy unsynchronized data without a documented recovery/confirmation
policy.

Offline entitlement snapshots must be validated according to the
existing offline authorization policy. Backend authorization remains
independently enforced whenever the client communicates with the server.

## 14. Application root, unknown host and failure behavior

  -----------------------------------------------------------------------
  Condition                           Required behavior
  ----------------------------------- -----------------------------------
  Known active instance subdomain     Resolve exact instance and continue
                                      authentication

  Known verified custom domain        Resolve exact mapped instance

  Product root domain                 Show that product's
                                      public/registration experience

  Unknown subdomain                   Safe not-found/product landing;
                                      never choose a tenant database

  Unknown custom domain               Reject

  Unverified custom domain            Reject tenant runtime

  Suspended tenant/instance           Block according to lifecycle policy

  Ambiguous/conflicting mapping       Reject and record operational event

  User not a tenant member            Deny access

  User lacks instance membership      Deny access

  Inactive/expired subscription       Enforce subscription policy

  Provisioning incomplete             Do not launch runtime

  RecoveryRequired                    Block normal launch and expose
                                      recovery process to authorized
                                      operators

  No authorized Desktop/Mobile        Show safe product-specific
  instance                            no-access/registration guidance

  Local database binding mismatch     Refuse to open/reuse that database

  Local database migration failure    Isolate failure to that instance
                                      and provide recovery behavior
  -----------------------------------------------------------------------

## 15. Logical API responsibilities

The following are logical API responsibilities, not assertions that
these exact routes already exist. Stage 1 must inspect and reuse current
API contracts before introducing endpoints.

  -----------------------------------------------------------------------
  Logical operation                   Responsibility
  ----------------------------------- -----------------------------------
  Account discovery                   Accept normalized email/mobile and
                                      trusted product client context;
                                      avoid account enumeration

  OTP challenge                       Send and validate OTP

  Authenticated identity              Establish the verified user session

  Tenant memberships                  Return the authenticated user's
                                      authorized organizations

  Application instances               Return authorized instances for the
                                      installed application

  Instance authorization              Validate the selected instance and
                                      issue/establish scoped context

  Host resolution                     Resolve a trusted Web hostname to
                                      its exact application instance

  Runtime context                     Provide authorized
                                      tenant/application/instance context

  Local sync                          Synchronize only with the
                                      server-resolved instance context
  -----------------------------------------------------------------------

API design must follow existing authentication, authorization,
versioning, error and repository conventions.

## 16. Governance and implementation boundaries

-   Reuse existing SQL-backed control-plane records and services.
-   Reuse existing identity and authorization work where present; audit
    gaps before creating replacements.
-   Preserve COM-003A through COM-003F. Do not resurrect COM-003G.
-   Preserve the accepted plugin architecture and shared metadata-driven
    runtime engines.
-   Do not replace metadata-driven lists/forms with application-specific
    hardcoded implementations.
-   Do not create a generic customer application launchpad.
-   Keep SMP as the employee-facing management application.
-   Keep DruChi Studio as an independent customer-facing product.
-   Keep Commerce, Academy and future products independently addressable
    and deployable.
-   Do not create new shared Elements, Components or Engines without
    explicit owner approval.
-   Do not blindly change development ports; inspect active
    configuration and process usage first.
-   Do not reset or delete databases as part of launch implementation.
-   Do not claim production DNS, TLS, OTP, SSO or mobile/desktop
    operational verification until actually configured and tested.

## 17. Implementation and verification sequence

### Stage 1 --- Repository and current-state audit

Inspect:

-   Application Catalogue and application identity.
-   SQL-backed tenant/application/instance/domain records.
-   Existing `ApplicationInstanceDomains` equivalent.
-   Host resolution and trusted proxy configuration.
-   Product root-domain and local development host configuration.
-   Current identity, OTP, email/mobile verification and session
    services.
-   Tenant and application-instance membership/authorization.
-   Subscription and entitlement checks.
-   Provisioning/database assignment.
-   Desktop and Mobile application identity/API endpoint configuration.
-   Desktop window management and IPC.
-   Local SQLite database registry, binding and sync ownership.
-   SMP, Studio and product entry-point separation.

No code, schema, port, domain or database changes during the audit.

Deliver an evidence-based gap report with actual files, classes,
methods, database objects, tests and verified behavior.

### Stage 2 --- Finalize shared identity and discovery contracts

Map existing identity/contact records and services. Define email/mobile
normalization, verification, OTP, account discovery, membership
discovery and application-scoped instance discovery.

Ensure application registration contact information is distinct from
individual user identity and membership.

### Stage 3 --- Complete Web domain resolution

Verify product-root routing, instance-specific subdomain resolution,
custom-domain verification, exact instance/database mapping, trusted
proxy behavior and safe rejection paths.

Verify the required production and local-development hostname
conventions.

### Stage 4 --- Complete Desktop/Mobile discovery

Implement or integrate registered email/mobile discovery, OTP
verification, tenant membership discovery and application-specific
authorized instance listing.

Do not implement a separate identity or authorization database.

### Stage 5 --- Complete instance authorization and local context

Implement selected-instance authorization, secure session/context
establishment, per-instance SQLite binding and synchronization
ownership.

### Stage 6 --- Desktop multi-window and Mobile switching

Verify independent simultaneous Desktop windows and independent Mobile
instance switching without shared mutable instance state or
cross-instance local data.

### Stage 7 --- End-to-end verification

Run the acceptance scenarios below with actual configured services.
Record exact commands, environment, test results and remaining
limitations.

## 18. Mandatory acceptance criteria

### 18.1 Application/domain model

-   One global tenant can subscribe to Commerce and Academy without
    duplicate tenant identities.
-   One tenant/application registration can own multiple application
    instances.
-   Every instance has a unique application-scoped code and unique
    domain mapping.
-   Each instance maps to exactly one authoritative server database.
-   Optional custom domains map to one verified active instance.

### 18.2 Web

-   Product root domain opens the correct product's public/registration
    experience.
-   Known instance subdomain opens the exact mapped instance at `/`.
-   Verified custom domain opens the exact mapped instance.
-   Unknown, suspended, unverified, ambiguous and spoofed hosts fail
    safely.
-   Database selection is obtained only from the trusted control plane.
-   Customer-facing URLs do not contain internal instance IDs or
    internal routing paths.

### 18.3 Desktop/Mobile identity discovery

-   Commerce Desktop/Mobile identifies itself as Commerce from trusted
    product configuration.
-   Academic Desktop/Mobile identifies itself as Academic from trusted
    product configuration.
-   First launch accepts registered email or mobile.
-   OTP verification establishes the authenticated user identity.
-   Discovery does not disclose account/tenant existence before
    verification.
-   A user belonging to multiple tenants can discover the relevant
    memberships.
-   The client receives only authorized instances belonging to its
    installed application.
-   A shared organization contact does not automatically authorize an
    employee.
-   No instance or no-access conditions are handled safely.

### 18.4 Authorization and isolation

-   A user cannot access an instance without the required membership and
    permissions.
-   A client cannot select another tenant's database.
-   Subscription and entitlement restrictions are enforced server-side.
-   Each instance has a separate server database and separate local
    SQLite database per device installation.
-   Local database binding mismatch is rejected.
-   One instance's local failure does not corrupt another instance's
    local data or sync queue.

### 18.5 Desktop and Mobile behavior

-   Desktop can open two instances of the same application
    simultaneously in separate windows.
-   Each window has an independent immutable runtime context, SQLite
    handle and sync worker.
-   Activity in one window does not change the other window's instance
    context.
-   Mobile displays only authorized instances for the installed
    application.
-   Mobile switching preserves each instance's local database and
    pending sync work.
-   No generic cross-product customer launchpad is introduced.

### 18.6 Product separation

-   DruChi Studio, Commerce, Academy and future products retain
    independent customer-facing entry points.
-   SMP remains a separate employee-facing management application.
-   Customer product access does not depend on a generic launchpad.
-   Shared platform services and libraries may be reused without merging
    application identities or experiences.

## 19. Known dependencies and items requiring verification

The source IMPLEMENTATION-009 specification establishes the target
architecture but does not, by itself, prove that every operational
dependency is configured.

The implementation audit must verify:

-   Production root-domain DNS and wildcard DNS.
-   TLS certificate provisioning and renewal for tenant subdomains.
-   Local HTTPS hostname and certificate support for `*.localhost`
    development URLs.
-   Custom-domain ownership verification and certificate lifecycle.
-   Production identity provider and SSO configuration, if used.
-   OTP delivery provider and verified email/mobile channels.
-   Existing identity/contact schema and normalization policy.
-   Existing membership and instance authorization persistence.
-   Desktop and Mobile API endpoint/client registration.
-   Actual frontend ports, Host ports, proxies and launch scripts.
-   Desktop multi-window and Mobile instance-switching behavior.
-   Per-instance SQLite binding and synchronization isolation.

Do not claim any dependency is operational merely because an interface,
unit test or configuration placeholder exists.

## 20. Final governing rule

**Web identifies the application instance from its registered subdomain
or verified custom domain. Desktop and Mobile identify the user through
registered email/mobile and OTP, then discover the user's authorized
instances for the installed application. All three client types use the
same EAOS tenant membership, application-instance authorization,
subscription, entitlement, provisioning and database-resolution
services.**

Every application instance remains independently isolated. Each product
retains its own customer-facing application experience. The application
instance---not the global tenant alone---is the unit used for runtime
resolution, server database ownership and local offline-data isolation.

No generic customer launchpad, customer-supplied database selection or
internal instance-ID URL is part of this architecture.
