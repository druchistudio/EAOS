# EAOS — Owner Approval and Architecture Decision Guide

**Revision:** 1.0  
**Date:** 22 November 2026  
**Purpose:** Present architecture decisions for explicit owner approval before repository initialization or implementation.  
**Status:** Recommendations are proposals until the owner approves them.

## How to approve

For each topic, select **Approve recommendation**, **Reject**, or **Revise**. If revising, state the required change. Approval of this guide does not authorize implementation until the relevant detailed specifications and task manifests are accepted.

## Part A — Product and governance boundaries

### DEC-001 — Rename Control Panel to SaaS Management Platform

**Question:** Should the internal EAOS SaaS administration product be named `EAOS SaaS Management Platform (SMP)`?

**Description:** This is the internal operating platform through which DruChi Technology manages EAOS products, plugins, tenants, subscriptions, partners, licensing, billing administration, marketplace operations, quotas and support operations.

**Recommendation: APPROVE.**
- Use `EAOS SaaS Management Platform (SMP)` in product architecture, user interfaces, documentation and terminology.
- Remove `Control Panel` as the product name.
- Keep the tenant-facing product administration experience distinct from SMP.
- Use “SMP employee” or “DruChi employee” for internal operators.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-002 — SMP ownership and operating authority

**Question:** Who operates and administers SMP?

**Description:** SMP is operated by DruChi Technology employees. It is not a tenant-controlled application and is not a generic tenant administration portal.

**Recommendation: APPROVE.**
- DruChi Technology is the platform operator and owns the SMP operating organization.
- SMP users are employee identities with platform-specific roles.
- Suggested roles: Platform Super Administrator, Product/Catalog Administrator, Tenant Operations, Subscription/Billing Operations, Partner Manager, Finance, Support, Security/Audit.
- Apply least privilege and separation of duties. Avoid giving every employee super-administrator access.
- Record privileged operations in an immutable or tamper-evident audit trail.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-003 — SMP identity and database isolation

**Question:** Should SMP employee identities remain completely separate from tenant identities?

**Description:** Existing v1.1 architecture requires this separation. The rename must not weaken it.

**Recommendation: APPROVE.**
- SMP employee identities authenticate only to SMP.
- Tenant identities authenticate only to their tenant/product application.
- SMP employee credentials cannot be used as tenant application credentials.
- Keep a dedicated SMP database boundary, separate from every tenant/product database.
- SMP uses server-side persistence only; no tenant operational SQLite.
- SMP provisioning uses narrowly scoped service credentials and explicit tenant/product identifiers.
- Employee support access to tenant business data is not automatic. If required, define a separate audited, time-limited, tenant-scoped break-glass workflow.

**Database naming recommendation:** Rename `ControlPanelDB` to `SaaSManagementDB` now, before implementation, because this is a greenfield repository. Treat this as a new decision requiring approval; do not silently rename a database after deployment.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-004 — SMP application boundary and deployment

**Question:** Is SMP a separate application, a separate API, or both?

**Description:** A separate security boundary does not automatically require a separate microservice or deployment.

**Recommendation: APPROVE.**
- Build SMP as a distinct web application and distinct API/security surface.
- Keep it logically isolated from tenant application APIs, identity schemes, authorization policies and database access.
- Initially it may be deployed within the EAOS modular-monolith deployment topology if host boundaries and security controls are explicit.
- Do not create a separate microservice solely because SMP is a separate product surface.
- SMP is web/server-only; no desktop/mobile operational client is required for v1 unless separately approved.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

## Part B — Tenant registration and provisioning

### DEC-005 — Tenant registration channels

**Question:** How may a new tenant be created?

**Description:** v1.1 already supports public registration and partner-attributed registration/invitations.

**Recommendation: APPROVE.**
Support these entry paths:
1. Public self-registration through an EAOS registration URL.
2. Application-specific referral/invitation link.
3. Platform-wide referral/invitation link, followed by product selection.
4. Assisted registration initiated by an authorized DruChi employee in SMP.
5. Channel Partner-assisted registration under the approved referral attribution rules.

Every path must converge on the same validated registration and provisioning workflow. Employee-created tenants must retain an audit trail and an explicit source/attribution value.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-006 — Product subscription and tenant provisioning sequence

**Question:** At what point should tenant provisioning begin?

**Description:** The source architecture states that after successful payment, provisioning creates the tenant, database, migrations, seed data and initial tenant administrator. Provisioning must be idempotent and retry-safe.

**Recommendation: APPROVE.**
1. Select product.
2. Select base plan and optional add-ons.
3. Resolve plugin dependencies and entitlements.
4. Select database mode/provider.
5. Calculate quotation, discounts, taxes and billing period.
6. Obtain customer confirmation and payment, unless an approved trial/free/credit workflow applies.
7. Create tenant and product subscription in a pending-provisioning state.
8. Provision the product database and apply migrations.
9. Seed platform/product/plugin metadata and initial configuration.
10. Create/invite the first tenant administrator.
11. Validate database, tenant/product binding, schema version, entitlements and required initialization.
12. Activate tenant/product access only after all mandatory checks pass.
13. Send the tenant its web access URL and desktop/mobile onboarding instructions.

Do not mark a tenant active merely because a database row or database file was created.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-007 — Tenant activation states

**Question:** Which lifecycle states should be visible and enforceable?

**Recommendation: APPROVE these proposed states:**
- `RegistrationPending`
- `PaymentPending`
- `Provisioning`
- `ProvisioningFailed`
- `AwaitingTenantAdmin`
- `Active`
- `Suspended`
- `Expired`
- `Cancelled`
- `DeletionPending`
- `Archived`

Define allowed transitions and the authority allowed to perform each transition. Provisioning retries must resume safely without duplicating tenants, administrators, migrations or entitlements. Exact state machine and retention policy require a detailed specification.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-008 — Initial tenant administrator

**Question:** How should the first tenant administrator receive access?

**Recommendation: APPROVE.**
- Registration captures the designated administrator's email/mobile and required verification.
- Provisioning creates an invitation or pending administrator identity, not a shared/default password.
- The user verifies the invitation and establishes their own credential/MFA according to the approved identity policy.
- The first administrator receives tenant-scoped administrator permissions for that product only.
- SMP employees do not become tenant administrators automatically.
- Additional users, roles and permissions are created by authorized tenant administrators.

Exact verification, MFA and recovery policy remain part of the identity specification.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-009 — Tenant and product database provisioning mode

**Question:** Retain Shared, Dedicated and Client Custom Server modes?

**Recommendation: APPROVE existing v1.1 model.**
- Shared: multiple tenants of the same product share that product database with strict `TenantId` enforcement.
- Dedicated: separate product database per tenant.
- Client Custom Server: customer-provided SQL Server or PostgreSQL; one primary provider per tenant.
- Different products never share a transactional database.
- SMP employee/operational data remains outside tenant product databases.
- Database mode must not change the desktop/mobile local SQLite isolation rule.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

## Part C — How tenant applications start on each channel

### DEC-010 — Web application access model

**Question:** How does a tenant user open a product in a browser?

**Recommendation: APPROVE.**
- Provide a stable web entry point for each product.
- Resolve tenant/product context using a validated tenant-specific URL, domain mapping or explicit tenant selection.
- Authenticate against the tenant identity domain.
- Server validates tenant status, user, subscription and entitlements.
- Runtime resolves product composition, plugin compatibility and published metadata.
- Business operations use the product tenant server database through APIs.
- Web/PWA browser storage may cache appropriate client assets and non-authoritative state but is not the operational business database.

**URL strategy still needs a choice:** tenant subdomain, product subdomain plus tenant slug, custom domain, or a combination. Recommendation: support a canonical EAOS-managed tenant URL first, with custom domains as a later configurable capability. The exact URL format should be approved in a URL/domain ADR.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-011 — Desktop application distribution and first launch

**Question:** How should customers install and start desktop applications?

**Recommendation: APPROVE.**
- Use Tauri 2 as the desktop shell.
- Distribute a signed installer/package for each supported product or an explicitly approved multi-product shell.
- On first launch, user selects/activates the tenant/product context or opens a verified activation link.
- First authentication and provisioning require online access.
- If local-first is enabled and user/role is eligible, provision a separate SQLite database for that tenant/product, apply local migrations, seed required metadata, establish protected local authentication, perform initial all-tenant synchronization, and validate integrity before opening the workspace.
- If local-first is disabled, use server APIs and do not use SQLite for operational business transactions.
- Subsequent local-first startup validates the existing database and authenticates locally.
- Missing/corrupt/incompatible local data must enter explicit recovery; never silently create an empty replacement.

**Distribution choice:** Recommendation is product-specific branded desktop packages for a clearer customer experience, while reusing common EAOS shell/runtime packages internally. A universal launcher is possible but should be approved explicitly if preferred.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-012 — Mobile application distribution and first launch

**Question:** How should customers install and start mobile applications?

**Recommendation: APPROVE.**
- Use the selected Tauri 2 with Capacitor mobile direction.
- Publish signed product applications through the appropriate mobile distribution channels, subject to platform feasibility and store policies.
- On first launch, tenant activation and authentication occur online.
- If local-first is enabled and user/role is eligible, provision tenant/product-specific SQLite, local schema, protected local authentication and initial synchronization before enabling the workspace.
- If local-first is disabled, use server APIs; no SQLite operational business store.
- Keep each tenant/product local database, sync identity, outbox and checkpoints isolated.
- One tenant user is active per application session; users may log in sequentially on the same installation.
- Do not promise guaranteed closed-app background synchronization in v1.

**Distribution choice:** Recommendation is product-specific branded mobile apps. A universal EAOS app with multiple product modules is an alternative and must be deliberately selected; it changes onboarding, product entitlements, app-store presentation and release management.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-013 — Multi-tenant and multi-product user experience

**Question:** How does a customer with multiple businesses/products switch context?

**Recommendation: APPROVE.**
- Provide a tenant/product selection surface after sign-in when the user has more than one authorized tenant/product context.
- A single-tenant/single-product user proceeds directly to that workspace after authentication.
- Every selected tenant/product context is explicit and validated by the host/API.
- Desktop/mobile must open the matching local database for that exact tenant/product.
- Switching tenant or product closes or invalidates work surfaces that belong to the previous context and prevents cross-context database reuse.
- Each product/tenant context maintains its own synchronization state.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-014 — First-login experience and onboarding

**Question:** What should a tenant administrator see after activation?

**Recommendation: APPROVE.**
- Show a product-specific onboarding checklist after first successful login.
- Confirm company/organization profile, regional settings, tax/locale settings where applicable, users/roles, branches/locations, opening data and essential configuration.
- Display product modules/features according to entitlements.
- Offer sample/demo data only as an explicit opt-in, never silently mixed with production records.
- Allow the tenant administrator to resume onboarding later.
- Do not block ordinary application use on optional onboarding steps; identify mandatory compliance/configuration prerequisites separately per product.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

## Part D — Operations, updates and support

### DEC-015 — Product and plugin release/update management

**Question:** How should an active tenant receive product/plugin updates?

**Recommendation: APPROVE.**
- SMP publishes versioned product/plugin releases and compatibility requirements.
- Tenant deployment records pin the active product composition and versions.
- Server/web runtime activates only compatible approved releases.
- Desktop/mobile checks update availability and compatibility during startup/online maintenance.
- Local database migrations are ordered, validated, recoverable and tenant/product scoped.
- Do not silently replace plugin versions or metadata in a way that changes an active tenant composition.
- Define staged rollout, maintenance windows, rollback and minimum supported client version.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-016 — Tenant suspension, expiry and reactivation

**Question:** What should happen when a subscription expires or a tenant is suspended?

**Recommendation: APPROVE existing v1.1 expiry rule and specify the remaining lifecycle.**
- Server is authoritative for subscription state.
- Warn 15 days before expiry as defined in v1.1.
- Expired offline local-first applications become read-only; all write operations are blocked.
- Suspended tenants cannot authenticate for normal business use, subject to an explicitly defined read/export/recovery policy.
- Renewal/reactivation restores access only after server entitlement validation and required client synchronization checks.
- Do not delete tenant data automatically on expiry or suspension.
- Define retention, export, deletion request and legal-hold policies separately.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-017 — DruChi employee support access to tenant environments

**Question:** Can DruChi employees enter a tenant's application to troubleshoot?

**Recommendation: APPROVE a deny-by-default support model.**
- SMP employee login does not grant tenant access.
- Support access requires a separate, auditable, time-limited, tenant-scoped authorization workflow.
- Prefer tenant-admin consent for interactive support access.
- Record employee, tenant, product, reason, approval, time window and actions.
- Support sessions must be visibly indicated to the tenant.
- Sensitive data access and exports require stronger approval.
- Emergency access is a break-glass process with post-event review.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

### DEC-018 — Subscription, payment and trial policy

**Question:** Must payment always precede provisioning?

**Description:** Existing architecture says provisioning follows successful payment. Trial, complimentary, credit and employee-created tenants need explicit policy.

**Recommendation: APPROVE payment-before-provisioning for paid subscriptions, with controlled exceptions.**
- Paid plan: payment confirmation before provisioning.
- Trial/free plan: provision only after an explicit trial/free entitlement is created with start/end and limits.
- Complimentary/internal tenant: SMP-authorized role, reason, approval and audit record required.
- Failed payment must not create an active tenant.
- Payment callback processing must be idempotent and reconciled with provider status.
- Tax, invoice, refund, cancellation, proration and renewal policies require a billing specification.

**Approval:** [ ] Approve  [ ] Reject  [ ] Revise  
**Owner notes:** _______________________________________________

## Part E — Required specifications before implementation

These are implementation gates, not optional coding details:

1. Identity protocols, MFA, session/token lifetime, recovery, credential storage and employee lifecycle.
2. Tenant URL/domain resolution and tenant discovery.
3. Tenant provisioning state machine and idempotency keys.
4. Database provider routing, migration orchestration, shared-mode tenant isolation tests.
5. Desktop/mobile activation, local database provisioning, secure storage and recovery.
6. Synchronization API contracts, cursor semantics, tombstones, retries and conflict workflow.
7. Product packaging, signing, update channels and minimum client compatibility.
8. Entitlement enforcement and offline subscription expiry policy.
9. Support/break-glass access and audit.
10. Backup, restore, data retention, export and deletion.
11. CI/CD, environment separation, secrets management, monitoring and incident response.

## Approval summary

| Decision | Topic | Recommendation | Owner decision |
|---|---|---|---|
| DEC-001 | Rename to SaaS Management Platform | Approve | Pending |
| DEC-002 | DruChi employee-operated platform | Approve | Pending |
| DEC-003 | Separate employee identity/database | Approve | Pending |
| DEC-004 | Separate SMP application/security surface | Approve | Pending |
| DEC-005 | Registration channels | Approve | Pending |
| DEC-006 | Payment and provisioning sequence | Approve | Pending |
| DEC-007 | Tenant lifecycle states | Approve | Pending |
| DEC-008 | Initial tenant administrator | Approve | Pending |
| DEC-009 | Database modes | Approve existing model | Pending |
| DEC-010 | Web startup | Approve | Pending |
| DEC-011 | Desktop startup | Approve | Pending |
| DEC-012 | Mobile startup | Approve | Pending |
| DEC-013 | Multi-tenant/product switching | Approve | Pending |
| DEC-014 | First-login onboarding | Approve | Pending |
| DEC-015 | Product/plugin release management | Approve | Pending |
| DEC-016 | Suspension/expiry/reactivation | Approve with specification | Pending |
| DEC-017 | Employee support access | Approve deny-by-default | Pending |
| DEC-018 | Payment/trial exceptions | Approve controlled exceptions | Pending |

## Suggested approval response

You can reply with a compact decision list, for example:

```text
DEC-001: Approve
DEC-002: Approve
DEC-003: Approve, rename database to SaaSManagementDB
DEC-004: Revise — ...
DEC-005: Approve
...
```

Any item marked Revise should include the desired change. Unanswered items remain Pending; silence is not approval.
