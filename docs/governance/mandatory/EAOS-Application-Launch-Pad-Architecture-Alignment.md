# EAOS Application Launch Pad — Architecture Alignment

**Document type:** Governance / Architecture Alignment Record  
**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-09  
**Related implementation report:** `docs/governance/reports/EAOS-APPLICATION-LAUNCH-PAD-UPDATE-REPORT.md`  
**Related architecture document:** `EAOS-application-launch-steps.md`

---

## 1. Purpose

This document records how the application launch-pad update aligns with the EAOS application-launch architecture. It captures the customer entry model, application and instance resolution rules, native-client identity discovery, isolation requirements, reported implementation evidence, and outstanding verification items.

This is an alignment and governance record. It does not replace the detailed implementation report or authorize changes to approved EAOS architecture.

## 2. Governance Status

**Current status: Implemented — Pending Owner Review**

The implementation report records that the changes were made and the relevant automated checks passed. The work has not been accepted by the owner and must not be represented as owner-approved.

No commit was created for this task.

The reported development processes were restarted to load the updated source:
- EAOS API on port `5000`
- Commerce Vite application on port `5174`
- Academic Vite application on port `5175`

Studio on `5173`, SMP on `5178`, and the older host build on `5055` were left running.

## 3. Architecture Alignment Decisions

### 3.1 Product-specific customer entry

Each customer-facing application owns its own entry point. Customers enter the product directly rather than selecting a product from a generic cross-product launcher.

| Application | Local development root |
|---|---|
| DruChi Commerce | `http://127.0.0.1:5174/` |
| DruChi Academic | `http://127.0.0.1:5175/` |

The root page of an application without a tenant/instance host presents that product's registration experience:
- Commerce: **Register DruChi Commerce**
- Academic: **Register DruChi Academic**

The generic Commerce / Academic / Studio launcher is no longer the customer entry point.

### 3.2 Root URL behavior

The customer-facing URL remains `/`.

- An application root host without an assigned instance opens the product's public registration experience.
- A registered instance host opens that product's sign-in experience at `/`.
- Customer navigation must not expose internal instance-ID routes.
- Customer pages must not display database names or internal provisioning details.

The root domain is product-specific. It must not be used to select an arbitrary tenant database.

### 3.3 Application-instance host resolution

The reported live development instance hosts are:

- Commerce: `http://commerce-e70f1bdd.localhost:5174/`
- Academic: `http://academy-313d334c.localhost:5175/`

The host identifies the registered application instance through the trusted control-plane mapping. The application must then use the resolved control-plane assignment to obtain the correct instance context and database assignment.

A hostname is a routing lookup input only. It is not authority to derive or select tenant identity, database name or connection string, user permissions, subscription state, or entitlements.

Unknown, unassigned, ambiguous, inactive, or otherwise invalid hosts must fail safely. They must not fall back to another tenant or instance.

The following negative test was reported:

`http://north-retail.localhost:5174/`

This host remains on `/` and reports that the host is not assigned. The development store does not have a `north-retail` hostname. This is the expected safe behavior; a business name must not be assumed to be an assigned instance code or hostname.

### 3.4 Production and local domain conventions

| Application | Production pattern | Local development pattern |
|---|---|---|
| DruChi Commerce | `https://{instance-code}.druchi-commerce.com` | `https://{instance-code}.localhost:5174` |
| DruChi Academic | `https://{instance-code}.druchi-academic.com` | `https://{instance-code}.localhost:5175` |

The instance code is application-scoped and identifies an application instance. It is not necessarily the tenant's business name or global tenant code.

A verified custom domain may map to one application instance through the trusted domain mapping. The application must not infer an instance from an unverified custom hostname.

**TLS qualification:** The reported local HTTPS URL `https://north-retail.localhost:5174` does not terminate TLS because no wildcard certificate is configured. Verification therefore used HTTP. Local wildcard HTTPS and production DNS/TLS remain outstanding configuration and verification work.

## 4. Desktop and Mobile Application Launch

Native desktop and mobile clients cannot depend on a tenant subdomain being present at initial launch. Their discovery flow is therefore application-scoped and identity-based.

### 4.1 Installed-application scope

The installed product establishes the application context for discovery:
- DruChi Commerce client discovers Commerce instances.
- DruChi Academic client discovers Academic instances.

A native client must not present a generic cross-product chooser.

The application identity must come from trusted application configuration/client registration and must not be accepted as an unrestricted authorization claim merely because the client submits it.

### 4.2 Contact discovery and OTP

The reported implementation adds email or mobile discovery through the existing identity store.

The expected security behavior is:
1. The user enters a registered email address or mobile number.
2. The server starts the verification flow without revealing whether the contact exists.
3. A one-time code is delivered to the verified contact through the configured delivery mechanism.
4. The user submits the code for verification.
5. Only after successful verification does the server return the user's eligible memberships and application instances.
6. The user selects an authorized instance when more than one eligible instance exists.

Email/mobile discovery is an identity-discovery mechanism. It is not, by itself, authorization to access an organization or application instance.

The reported start response does not reveal whether the supplied contact exists. The session token is returned in response JSON and is not placed in a URL.

### 4.3 Development OTP limitation

The implementation report states that no email or SMS provider is configured. Development OTP values therefore remain in server memory.

This is a development-only limitation. It is not production-ready OTP delivery. Production readiness requires a delivery provider and secure OTP lifecycle controls, including expiry, attempt limits, resend throttling and appropriate protection of stored verification data.

## 5. Application-Instance Isolation

The launch architecture must preserve the immutable application-instance boundary throughout the authenticated session.

### 5.1 Instance selection and authorization

An instance identifier supplied or selected by a client is a reference for selection, not proof of authorization.

The server must independently validate:
- Identity authentication
- Tenant membership
- Application-instance membership
- Application identity and instance association
- Instance lifecycle state
- Subscription and plugin/feature entitlements
- User permissions

Only eligible instances for the installed application may be returned to the native client.

### 5.2 Per-instance local data

Each application instance must use its own local SQLite database on the device. The local database association must be based on the immutable instance identity and validated against the authenticated server context.

Local data, metadata, entitlement snapshots, sync state and pending operations must remain bound to their originating instance. Switching instances must not redirect pending work or data to another instance.

### 5.3 Desktop multi-window behavior

The architecture requires independent instance context per desktop window. Multiple windows may operate against different instances of the same application.

Each window must retain its own:
- Immutable instance context
- SQLite database handle
- Authentication/session scope
- Synchronization worker and pending work
- UI/runtime state

There must be no process-global mutable selected-instance value that can cause one window to act on another window's instance.

### 5.4 Mobile instance switching

Mobile may present an application-specific selector after authentication when the user has access to multiple instances. Switching instances must select the corresponding isolated local database and runtime context. Pending synchronization work must remain attached to its original instance.

**Verification qualification:** The implementation report states that desktop/mobile selection, separate window bindings and per-instance SQLite are covered by tests. These behaviors were not run inside Tauri or Capacitor. The native shells remain README stubs; native runtime verification is outstanding.

## 6. Reported Implementation Evidence

The implementation report records the following checks:

| Check | Reported result |
|---|---:|
| `npm test` | 44 passed |
| `npm run typecheck` | Passed |
| Release host tests covering launch, control-plane isolation, onboarding, identity and authorization | 19 passed |

The report also records that:
- The API and Commerce/Academic application Vite processes were restarted to load the updated source.
- The customer-facing generic product launcher was removed as the customer entry.
- Host-based web launch and unknown-host rejection were exercised.
- Email/mobile discovery and OTP behavior were added to the existing identity store.
- Desktop/mobile selection, window bindings and per-instance SQLite have automated test coverage.

These are implementation-report statements. They do not establish that native desktop/mobile runtime behavior or production infrastructure has been verified.

## 7. Outstanding Items Before Owner Acceptance

### 7.1 Native runtime verification

- Build and run the actual Tauri desktop application.
- Build and run the actual Capacitor mobile application.
- Verify first-launch identity discovery and OTP verification.
- Verify authorized instance discovery and selection.
- Verify session persistence and expiry behavior.
- Verify per-instance SQLite creation, reopening, migration and isolation.
- Verify mobile instance switching with pending synchronization work.
- Verify two desktop windows simultaneously bound to different instances.
- Verify that IPC, synchronization and database operations cannot cross instance boundaries.

### 7.2 Production OTP delivery and security

- Integrate the approved email and/or SMS delivery provider.
- Store and validate OTP material securely; do not rely on process memory.
- Enforce OTP expiry, attempt limits, resend throttling and rate limits.
- Preserve non-enumerating responses and consistent error behavior.
- Ensure session tokens are not exposed in URLs, logs or client diagnostics.

### 7.3 Hostname and TLS infrastructure

- Configure and verify local wildcard HTTPS for the required development hostnames.
- Configure production wildcard DNS and TLS for each product domain.
- Verify custom-domain ownership and mapping before activation.
- Verify trusted proxy and forwarded-host handling.
- Test malformed, unknown, unassigned, conflicting, suspended and unverified hostnames.
- Confirm that host resolution never derives database credentials or authorization from hostname text.

### 7.4 Instance registration and assignment

- Verify the end-to-end process that assigns an application-scoped instance code/hostname to an application instance.
- Verify that the assigned host is persisted in the trusted control-plane domain mapping.
- Verify that a tenant's display/business name is not automatically treated as an instance hostname unless explicitly assigned and validated.
- Verify multiple instances belonging to the same tenant and application resolve independently.

## 8. Acceptance Criteria

The task may be considered for owner acceptance only after the following criteria are demonstrated:

1. Each product's root URL opens its own registration/public entry experience without a generic cross-product launcher.
2. A registered instance host opens the correct product's sign-in at `/`.
3. An unassigned or invalid host fails safely and never resolves to another tenant or instance.
4. Customer-facing URLs and pages do not expose internal database names or internal instance-ID routes.
5. Native discovery is scoped to the installed application.
6. Email/mobile discovery does not reveal account existence.
7. OTP verification is required before membership and instance information is disclosed.
8. Instance selection is followed by server-side membership, lifecycle, entitlement and permission validation.
9. Every native runtime session and local database remains bound to one immutable application instance.
10. Desktop multi-window operation is independently isolated and verified in the actual Tauri runtime.
11. Mobile instance switching is isolated and verified in the actual Capacitor runtime.
12. Production OTP delivery and required security controls are configured and tested before production use.
13. Local and production hostname/TLS behavior is verified for the intended domain patterns.
14. Existing EAOS reusable architecture and plugin ownership boundaries remain intact.
15. Automated tests, typecheck and relevant Release host tests pass after the final changes.

## 9. Change-Control Constraints

Until owner acceptance:
- Keep the task status **Implemented — Pending Owner Review**.
- Do not mark the task accepted or committed.
- Do not redesign the launch architecture or reintroduce a generic cross-product customer launcher.
- Do not change tenant database naming, provisioning, plugin lifecycle or subscription architecture as part of unrelated launch-pad work.
- Do not create duplicate identity, membership, instance-resolution or authorization services where shared EAOS services already exist.
- Do not replace shared UI elements or engines with application-local implementations.
- Any missing shared capability must be documented with its purpose, proposed ownership and API, and submitted for owner approval before implementation.

## 10. Final Alignment Statement

The reported launch-pad update aligns the customer entry model with the EAOS application-launch architecture: web entry is product-specific and host-resolved, while desktop/mobile discovery is scoped to the installed application and uses verified identity before exposing authorized application instances.

The report provides automated test evidence for the implemented API and host behavior. It also explicitly identifies unverified native-shell execution, development-only in-memory OTP delivery and missing wildcard TLS configuration.

Accordingly, the correct governance status remains:

**Implemented — Pending Owner Review**

Owner acceptance should follow focused verification of the outstanding native runtime, identity/OTP production readiness, instance isolation and hostname/TLS requirements.
