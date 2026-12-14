# EAOS Application Launch Pad Update

Status: **Implemented — Pending Owner Review**

This report records the alignment of the existing application entry flow with `docs/governance/mandatory/EAOS-application-launch-steps.md` and `docs/implementation/EAOS-IMPLEMENTATION-009-v1.md`. It is not an owner acceptance.

## 1. Existing launch-pad implementation assessment

The customer web client at `src/clients/web/application` had one generic launcher at `/`. That screen offered DruChi Commerce, DruChi Academic, DruChi Studio, and registration from the same page. It was a cross-product selector, not an application-specific workspace selector.

`LaunchScreen` was an instance loading screen and displayed the internal database key. `OnboardingScreen` was the product registration wizard and could list more than one product. Host resolution, tenant registration, SQL control-plane assignment, membership, and per-instance SQLite/window tracking already existed. Desktop and mobile shells were README stubs. There was no email/mobile account discovery or OTP on the shared identity path.

The launcher was replaced in the existing shell. No second launch pad was added.

## 2. Architecture gaps identified

- Customer `/` opened a cross-product selector and could navigate through internal instance-id routes.
- Web product identity was not taken from the request host and listener port.
- Public host responses could expose the server database name.
- Users had no normalized email or mobile contact, and there was no OTP challenge, expiry, attempt limit, or resend protection.
- Desktop and mobile had no installed-product discovery flow and no instance selector scoped to one application.
- A mobile window id could not move to another instance without throwing, which blocked instance switching.
- The development browser called the API origin directly, so the server saw port 5000 or 5055 instead of the page host.

## 3. Files inspected

Governance and baseline:

- `docs/governance/mandatory/EAOS-application-launch-steps.md`
- `docs/implementation/EAOS-IMPLEMENTATION-009-v1.md`
- `docs/governance/mandatory/Mandatory EAOS-Governance-Shared-UI Components and Engines.md`

Web client:

- `src/clients/web/application/src/shell/Shell.tsx`
- `src/clients/web/application/src/onboarding/LaunchScreen.tsx`
- `src/clients/web/application/src/onboarding/OnboardingScreen.tsx`
- `src/clients/web/application/src/router/routes.ts`
- `src/clients/web/application/src/App.tsx`
- `src/clients/web/application/src/runtime/instanceDatabase.ts`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/vite.config.ts`
- `src/clients/web/application/.env.development`
- `src/clients/web/application/.env.example`

Server:

- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.ControlPlane.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Authorization.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Identity.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingModels.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingStore.cs`
- `src/server/EAOS.Host/PlatformFoundation/ProductDomains.cs`
- `src/server/EAOS.Host/PlatformFoundation/LocalInstanceDatabase.cs`
- `src/server/EAOS.Host/PlatformFoundation/IdentityIntegration.cs`
- `src/server/EAOS.Host/PlatformFoundation/PlatformCatalogue.cs`
- `src/server/EAOS.Host/Program.cs`
- `src/server/EAOS.Host/appsettings.json`
- `src/server/EAOS.Host/appsettings.Development.json`

Clients that are not yet applications:

- `src/clients/desktop/tauri-shell/README.md`
- `src/clients/mobile/tauri-capacitor-shell/README.md`

Shared UI used, not replaced: `@eaos/ui` `Button`, `Input`, `Label`, and `ErrorMessage`.

## 4. Files created, modified, and deleted

Created:

- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Discovery.cs`
- `tests/server/EAOS.Host.Tests/ApplicationLaunchTests.cs`
- `src/clients/web/application/src/entry/AccountDiscovery.tsx`
- `src/clients/web/application/src/entry/InstanceSelector.tsx`
- `src/clients/web/application/src/entry/InstalledEntry.tsx`
- `src/clients/web/application/src/entry/WebEntry.tsx`
- `src/clients/web/application/src/entry/customerEntry.tsx`
- `src/clients/web/application/src/entry/discoveryApi.ts`
- `src/clients/web/application/src/entry/productIdentity.ts`
- `src/clients/web/application/src/entry/entry.test.tsx`
- `docs/governance/reports/launch-pad-screenshots/commerce-instance-sign-in.png`
- `docs/governance/reports/launch-pad-screenshots/academic-instance-sign-in.png`
- `docs/governance/reports/launch-pad-screenshots/unknown-host.png`

Modified for this alignment:

- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.ControlPlane.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Authorization.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingModels.cs`
- `src/server/EAOS.Host/PlatformFoundation/ProductDomains.cs`
- `src/server/EAOS.Host/PlatformFoundation/IdentityIntegration.cs`
- `src/server/EAOS.Host/PlatformFoundation/LocalInstanceDatabase.cs`
- `src/server/EAOS.Host/appsettings.Development.json`
- `tests/server/EAOS.Host.Tests/ControlPlaneIsolationTests.cs`
- `src/clients/web/application/src/App.tsx`
- `src/clients/web/application/src/shell/Shell.tsx`
- `src/clients/web/application/src/onboarding/OnboardingScreen.tsx`
- `src/clients/web/application/src/onboarding/LaunchScreen.tsx`
- `src/clients/web/application/src/onboarding/onboarding.test.tsx`
- `src/clients/web/application/src/router/routes.ts`
- `src/clients/web/application/src/router/routes.test.ts`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/src/runtime/instanceDatabase.ts`
- `src/clients/web/application/src/runtime/instanceDatabase.test.ts`
- `src/clients/web/application/src/application-context/derive-active-context.ts`
- `src/clients/web/application/src/shell/application-shell.test.tsx`
- `src/clients/web/application/src/shell/application-theme-runtime.test.tsx`
- `src/clients/web/application/src/styles.css`
- `src/clients/web/application/src/vite-env.d.ts`
- `src/clients/web/application/vite.config.ts`
- `src/clients/web/application/.env.example`
- `src/clients/web/application/.env.development`

Deleted: none. Existing components were kept. Internal `/applications/...` routes remain so current runtime, theme, and workspace tests still have a target. They are not linked from the customer entry.

## 5. Existing services reused

- `OnboardingService` host resolution, tenant registration, quotes, payment verification, and provisioning
- SQL control plane in `SaaSManagementDB` (`control.InstanceDomain`, `control.Instance`, `control.Tenant`)
- Access-file users, memberships, and sessions
- `RequestIdentity` bearer validation
- `ProductDomains` and `PlatformCatalogue`
- `LocalInstanceDatabase` and `DesktopWindowRegistry`
- Frontend `InstanceDatabaseSet` and `DesktopWindows`
- `@eaos/ui` Button, Input, Label, and ErrorMessage

No second tenant registry, application catalogue, authentication service, subscription engine, or database provisioning engine was added. COM-003G was not resurrected. SMP and DruChi Studio were not moved into the customer entry.

## 6. New APIs and services

The existing onboarding group now exposes the missing discovery operations. They were added because the shared identity store had users and memberships but no contact discovery or OTP.

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/v1/platform/onboarding/host` | Public host view. Database name is omitted. |
| POST | `/api/v1/platform/onboarding/discovery` | Start email or mobile discovery. |
| POST | `/api/v1/platform/onboarding/discovery/verify` | Verify OTP and issue a session token in the JSON body. |
| GET | `/api/v1/platform/onboarding/workspaces?clientId=` | Memberships for the registered installed client. |
| POST | `/api/v1/platform/onboarding/workspaces/open` | Server-side authorization of one instance. |
| POST | `/api/v1/platform/onboarding/web/session` | Authorize the instance already selected by the request host. |

`clientId` must be a registered installation id (`druchi-commerce-web`, `druchi-commerce-desktop`, `druchi-commerce-mobile`, `druchi-academic-web`, `druchi-academic-desktop`, `druchi-academic-mobile`). A raw application code is rejected. The client does not choose a database.

## 7. Email and mobile discovery

Implemented on the existing access file. Email is trimmed and lower-cased. Mobile numbers keep a leading `+`, convert a leading `00` to `+`, and require 8–15 digits that do not start with 0. A number without a country calling code is rejected.

The start response is always: "If this contact is registered, a verification code has been sent." An unknown contact does not create a challenge and does not change that message. Organization admin email on the tenant record is not a user identity.

Verified against the running host: `nobody@example.com` returned HTTP 200 with that message. `not-an-email` returned HTTP 400 `invalid-contact` because it is treated as a mobile number without a country code.

## 8. OTP integration

OTP is part of the existing session issuer `eaos-identity`. The code is 6 digits, expires after 5 minutes, and allows 5 attempts. Five starts and five failures per contact are limited to a 15-minute window. Resend is the same start operation and is covered by that limit. The raw session token is returned once in JSON and stored by the browser in `sessionStorage` under `eaos.session.access-token`. It is not placed in the URL.

Development builds keep the plaintext code in memory for tests (`ReadDevelopmentOtp`). There is no HTTP endpoint that reveals it. No email or SMS provider is configured, so a production send is not implemented.

## 9. Tenant membership and instance discovery

After a valid session, discovery returns only active memberships whose application matches the installed client. Organizations are grouped by tenant id. One eligible instance opens directly. Several eligible instances show the selector. Suspended, provisioning, recovery-required, and unpaid instances stay visible with Open disabled.

Unknown instance ids return `MembershipDenied` for an authenticated user. An unauthenticated caller receives `Unauthenticated` before any membership lookup. An instance of another application returns `application-mismatch`. Opening a workspace re-checks membership, lifecycle, and paid checkout on the server.

## 10. Web host-resolution verification

Product identity for local listeners:

| Port | Product |
| --- | --- |
| 5174 | DruChi Commerce |
| 5175 | DruChi Academic |
| 5176 | DruChi Resort |
| 5177 | DruChi CRM |

`localhost:5174` and `127.0.0.1:5175` are product roots. `{label}.localhost:5174` is rewritten to `{label}.commerce.localhost` only after the exact product-root check, so `commerce.localhost` is never rewritten. A label with no port stays unknown. `X-Forwarded-Host` is used only when the remote address is in `PlatformFoundation:TrustedProxies`. Development trusts loopback. Production remains an empty list.

The development store for this host has two verified instance hosts, both ready:

- `commerce-e70f1bdd.commerce.localhost`
- `academy-313d334c.academy.localhost`

There is no registered `north-retail` hostname. `north-retail.localhost:5174` correctly returns `unknown-host`.

Running-host checks on 9 December 2026:

- `Host: localhost:5174` → product-root, commerce, no database field
- `Host: 127.0.0.1:5175` → product-root, academy
- `Host: commerce.localhost` and `Host: academy.localhost` → the matching product root
- `Host: commerce-e70f1bdd.localhost:5174` through Vite → instance `commerce-e70f1bdd`, commerce, available, no database field
- `Host: academy-313d334c.localhost:5175` → instance `academy-313d334c`, academy
- `Host: north-retail.localhost:5174` → HTTP 404 `unknown-host`
- Direct `https://north-retail.localhost:5174/` failed TLS (`SEC_E_INVALID_TOKEN`). No wildcard certificate is configured. HTTP was used. This was not replaced with an internal instance URL.

Host-header spoofing from a non-trusted address is covered by `ApplicationLaunchTests` and `ControlPlaneIsolationTests`. A request from this machine is loopback, so it is a trusted development proxy and is not a spoof test.

## 11. Desktop multi-window verification

Desktop behavior is implemented in `InstalledEntry` and `DesktopWindows`, and on the server in `DesktopWindowRegistry`. Each window id is bound to one instance id. A second window uses another id, another SQLite handle, and another sync worker name (`sync:{windowId}` on the client, `sync-{windowId}` on the server). Closing one window removes that worker only.

This was verified by unit tests. It was not verified in a Tauri process. `src/clients/desktop/tauri-shell` is still a README.

## 12. Mobile instance-switching verification

Mobile uses one window id, `mobile`. Switching closes that window binding and opens the selected instance. The previous instance's SQLite record, including its pending commands, stays in `InstanceDatabaseSet`. Databases are not merged.

The React path was exercised in `entry.test.tsx` with `platform="mobile"`. The SQLite binding was exercised in `instanceDatabase.test.ts`. No Capacitor device or emulator was run. `src/clients/mobile/tauri-capacitor-shell` is still a README.

## 13. SQLite instance-isolation verification

Local state is keyed by the immutable instance id. `open` rejects a binding whose tenant, application, or instance id does not match the stored record. Schema version is 1. The client does not derive a database name from a hostname or display name.

`ControlPlaneIsolationTests` covers the server SQLite files and window workers, including survival of the other instance's pending work after one window closes. Those tests passed. This is not a check of a physical device database.

## 14. UI/UX improvements

Customer `/` no longer shows Commerce, Academic, and Studio together.

- A product root shows that product's registration screen only. Verified headings: "Register DruChi Commerce" on port 5174 and "Register DruChi Academic" on port 5175.
- A resolved instance at `/` shows "Welcome to DruChi Commerce" or "Welcome to DruChi Academic", with the product name supplied by the resolved application. The form uses the shared Input, Label, and Button.
- An unknown host stays on `/` and says the address is not available. It does not offer another product.
- The workspace selector is a compact list: organization, display name, code, application name, and availability. Open is disabled unless the instance is available. Database names and connection strings are not rendered.

Screenshots from the running HTTP app:

![Commerce instance sign-in](launch-pad-screenshots/commerce-instance-sign-in.png)

![Academic instance sign-in](launch-pad-screenshots/academic-instance-sign-in.png)

![Unknown host](launch-pad-screenshots/unknown-host.png)

## 15. Exact test commands and results

Frontend, from `src/clients/web/application`:

```text
npm test
```

Result: 12 files, 44 tests passed. The long onboarding test needed a 20-second test timeout; the suite default is now 15 seconds because that flow exceeds 5 seconds under a full run.

```text
npm run typecheck
```

Result: `tsc --noEmit` passed.

Backend, from the repository root. Release was used because the Debug host binaries were locked by the process that was running during the first attempt:

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~ApplicationLaunchTests|FullyQualifiedName~ControlPlaneIsolationTests" --nologo
```

Result: 7 passed. This includes discovery, OTP expiry and attempt limits, membership scope, port-qualified hosts, custom-domain verification, and SQLite/window isolation.

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~OnboardingServiceTests|FullyQualifiedName~OnboardingApiTests|FullyQualifiedName~IdentityIntegrationTests|FullyQualifiedName~AuthorizationTests" --nologo
```

Result: 12 passed.

Both server runs reported the existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. That package was not upgraded.

Desktop and mobile operational verification is not claimed from these tests.

## 16. Browser and runtime verification

Processes after this verification:

- EAOS.Host restarted on `http://localhost:5000` so it loaded this source. The previous host process was locking the Debug build.
- Application Vite restarted on `http://127.0.0.1:5174` and `http://127.0.0.1:5175`.
- DruChi Studio on 5173 and SMP on 5178 were left running.
- A separate build at `.runtime/impl009-build/EAOS.Host.dll` is still listening on 5055. The updated web app does not call it.

`.env.development` had `VITE_EAOS_HOST_URL=http://localhost:5000`. The running Vite process was still calling port 5055. Both bypass the page host. The variable is now empty, and the restarted Vite proxy sets `X-Forwarded-Host` from the page host.

Browser results, all remaining at `/`:

- `http://127.0.0.1:5174/` opened Commerce registration and did not offer Academic or Studio.
- `http://127.0.0.1:5175/` opened Academic registration.
- `http://commerce-e70f1bdd.localhost:5174/` opened the Commerce sign-in. The page text did not contain a database name.
- `http://academy-313d334c.localhost:5175/` opened the Academic sign-in.
- `http://north-retail.localhost:5174/` stayed on `/` and reported that the host is not assigned.

`https://north-retail.localhost:5174` does not terminate TLS. That configuration is missing.

## 17. Known limitations and external dependencies

- No email or SMS provider. Development OTP exists only in server memory.
- Installed client ids are a server registry, not a hardware-attested installation.
- Resort and CRM have root domains, but the catalogue currently publishes Commerce and Academic only, so they have no discovery clients.
- The example hostname `north-retail` is not registered in this development store. Registered hosts use the provisioned instance code.
- HTTPS wildcard certificates for `*.localhost` are not configured.
- Native desktop and mobile shells are not built.
- Production `TrustedProxies` is empty. A deployment must list its reverse proxies before forwarded hosts are honored.
- Internal `/applications/{application}/instances/{instanceId}/...` routes still exist for current tests.

## 18. Deferred work

- Deliver OTP through the approved email and SMS providers.
- Attest installed desktop and mobile clients.
- Build the Tauri and Capacitor shells on top of `InstalledEntry` without a second discovery API.
- Issue a local wildcard certificate if HTTPS development hosts are required.
- Register friendly instance codes such as `north-retail` when those tenants are provisioned.
- Add Resort and CRM discovery clients when those applications are in the catalogue.
- Remove or hide internal instance-id routes after the remaining runtime tests no longer depend on them.

## 19. Screenshots

The three images in section 14 were captured from the running HTTP application on 9 December 2026. Commerce and Academic registration were also checked in the browser and showed only the product named by that port.
