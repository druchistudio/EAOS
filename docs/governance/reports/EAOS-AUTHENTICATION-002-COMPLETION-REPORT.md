# EAOS-AUTHENTICATION-002 Completion Report

**Status:** Implemented — Pending Owner Review. Not accepted. Not production-ready.

**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f6672cefe90da2a97ef45fcf8d0e581330` (`dev-003 pahse2`)  
**Commit / push:** not performed.

## 1. Initial repository state

Inspection started on `feature/EAOS-PRODUCT-001` at the HEAD above. The working tree was already dirty with Studio, metadata, launch-pad, and identity work. Those files were left in place. The authentication foundation (schema, password policy, opaque hashed sessions, Login Component Kit, and tenant/SMP store separation) was not rewritten.

The prior report `docs/governance/reports/EAOS-AUTHENTICATION-IMPLEMENTATION-REPORT.md` matched the source on these points: SMP management routes trusted `X-EAOS-Platform-Actor` and `X-EAOS-Platform-Permission`, the web runtime did not reconcile local authentication after an API rejection, native shells are README boundaries only, identity users are not plugin entities, and `start-druchi-studio.ps1` started only EAOS.Host plus DruChi Studio.

## 2. Work completed

| Workstream | Result |
|---|---|
| A. SMP management authentication | Management routes require a live SMP access session before the existing platform-administrator check. Tenant tokens are not accepted. |
| B. Offline reconciliation | Server rejection, expiry, deactivation, lockout, and forced password change update only the addressed instance. Network failure does not grant access. |
| C. Native clients | No Tauri or Capacitor project exists to build or run. No native login screen was added. |
| D. Identity-user administration | The shared metadata catalogue cannot register identity users without inventing a plugin entity. No local grid or form was added. |
| E. Production configuration | Contracts fail closed. No lifetimes, signing keys, providers, or lockout thresholds were invented. |
| F. Regression | Host, application, and Studio automated tests were run. Counts are in section 10. |
| G. Development launcher | `start-druchi-studio.ps1` starts the discovered APIs and frontends, with `-Stop` and `-Status`. |

## 3. Files created and modified

Created:

- `src/server/EAOS.Host/PlatformFoundation/IdentityProductionConfiguration.cs`
- `src/clients/web/application/src/runtime/authenticationReconciliation.ts`
- `src/clients/web/application/src/runtime/authenticationReconciliation.test.ts`
- `tests/server/EAOS.Host.Tests/IdentityProductionConfigurationTests.cs`
- `docs/governance/reports/EAOS-AUTHENTICATION-002-COMPLETION-REPORT.md`

Modified:

- `src/server/EAOS.Host/PlatformFoundation/IdentityAuthenticationService.cs`
- `src/server/EAOS.Host/PlatformFoundation/ManagementEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.IdentitySecurity.cs`
- `src/server/EAOS.Host/Program.cs`
- `src/clients/web/application/package.json`
- `src/clients/web/application/src/engines/api.ts`
- `src/clients/web/application/src/entry/InstalledEntry.tsx`
- `src/clients/web/application/src/entry/WebEntry.tsx`
- `src/clients/web/druchi-studio/src/management/ManagementConsole.tsx`
- `tests/server/EAOS.Host.Tests/IdentityAuthenticationTests.cs`
- `start-druchi-studio.ps1`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`

Pre-existing dirty files were not reverted.

## 4. SMP authentication integration

`/api/v1/platform/management/*` now calls `IdentityAuthenticationService.RequireSmpManagement` before the existing `platform-management` permission and administrator-list check. The session is opened with `OpenSmp()`. The client cannot supply a tenant id, instance id, or database name to choose that store. Query keys `database` and `connectionString` are still rejected.

A tenant access token is not a row in the SMP session table, so it fails as `invalid-session`. An SMP access token fails the same way on a tenant boundary. Logout, an expired row, and a revoked row fail closed. After an SMP logout, the tenant session used in the same test still validates.

The Studio management client attaches `Authorization: Bearer` when `eaos.smp.identity.access` is present. The existing actor and permission headers remain, and the server still checks them after the session check. There is no SSO and no shared credential store.

Host startup does not call `EnsureSmpIdentity` and does not migrate `SaaSManagementDB`. Automated identity tests use `EAOSIT…_SmpIdentity` databases and drop those databases on dispose.

Until an SMP identity schema and a real SMP session exist, management calls fail closed. That is expected. This work does not create a live SMP user or write the live management database.

## 5. Offline reconciliation

`reconcileAuthentication` maps:

- `password-change-required` to `restricted`
- `invalid-session`, `session-expired`, `account-inactive`, and `account-locked` to `rejected` (stored as `anonymous`)
- `network` and any other code to no change

`rejected` and `restricted` both fail `enqueue`. `grantVerifiedAccess` sets `access` only on the instance whose server session succeeded. Web runtime requests that include `/instances/{id}` call the bound database for that id only. A network error thrown by `fetch` is not turned into access.

While the server is unreachable, a previously verified `access` state is left as it was so already-authorized offline work can remain queued. An anonymous or restricted instance is not promoted. Reconnect grants access only after `openIdentitySession` succeeds for that instance.

## 6. Native client verification

`src/clients/desktop/tauri-shell` and `src/clients/mobile/tauri-capacitor-shell` contain README files only. There is no `Cargo.toml`, `package.json`, Capacitor config, or SDK project. No emulator, signing identity, or native build command is available.

No native test or build was run. Web tests are not native execution. Desktop and mobile OTP still go through `AccountDiscovery`, which renders the shared Login Component Kit. No native-only login screen was added.

## 7. User administration metadata

`RuntimeMetadataCatalogue` accepts entities only from a catalogue plugin, and the entity id must be owned by that plugin. Identity users live in `identity` or `smp_identity`, not in a plugin table. Registering them as a plugin entity would mix account secrets into the business metadata model or require a fake plugin. That was not done.

No local user grid, list engine, or form was added. `ListTenantUsers` remains an in-process administration method. It requires `access.membership.manage` and does not return password hashes, session tokens, security stamps, or recovery secrets. Roles remain `Admin` and `User`. There is no `SuperAdmin` role.

The missing shared capability is an identity-owned metadata source that the List View Engine and Entity Workspace can render without treating security columns as ordinary entity fields. Until that exists, user administration stays on the authorized service methods.

## 8. Production configuration

These settings are read and validated. None are given a source-controlled value.

| Setting | Accepted shape | When it is absent | When it is invalid or named without an implementation |
|---|---|---|---|
| `IdentityTokens:AccessMinutes` | Positive whole number of minutes | Development starts. Production host startup fails. Sign-in fails closed with `token-configuration-required`. | Production startup fails. A non-positive value does not become a lifetime. |
| `IdentityTokens:RefreshMinutes` | Positive whole number of minutes | Same as access. | Same as access. |
| `IdentityTokens:RecoveryMinutes` | Positive whole number of minutes | Recovery does not store a token. The HTTP response stays non-enumerating. | A present but non-positive value fails production startup. |
| `IdentityTokens:SigningKey` | Not used. Sessions are opaque values stored as SHA-256 hashes. | No signing key is required. | Production startup fails if the key is set, so an unused key cannot look active. |
| `IdentityLockout:FailedAttemptLimit` and `IdentityLockout:DurationMinutes` | Both positive whole numbers, or both omitted | Lockout stays off. No threshold is invented. | Any partial or non-positive pair throws at startup in every environment. |
| `IdentityDelivery:EmailProvider`, `SmsProvider`, `RecoveryProvider` | Not registered. | No message is sent. Recovery still returns the neutral accepted response. | Production startup fails if a provider name is present. |
| `IdentityOtp:Provider` | Not registered. The existing hashed OTP store is unchanged. | Discovery behavior is unchanged. | Production startup fails if a provider name is present. |

The password rule is unchanged: at least 6 characters with an uppercase letter, a lowercase letter, a number, and a special character. Development and test lifetimes stay inside the test process. No secret was written to source, frontend configuration, or logs.

Owner decisions still required: production access, refresh, and recovery lifetimes; whether lockout is enabled and at which owner-selected threshold; the email, SMS, recovery, and OTP providers; and that opaque hashed sessions remain the token design rather than a signed token.

## 9. Security test evidence

`IdentityAuthenticationTests` covers boundary isolation, forced password change, refresh reuse, reset, deactivation, recovery, and sign-out. New coverage:

- Commerce and SMP sessions with the same style of user stay on their own stores.
- A tenant token is rejected by `RequireSmpManagement`.
- An SMP token is rejected by tenant `RequireAccess`.
- SMP logout does not revoke the tenant session.
- A row dated in the past is `invalid-session`.
- A revoked SMP access token is `invalid-session`.
- With an explicit test-only limit of 2 failures and 15 minutes, the next sign-in is `account-locked` and the stored password is unchanged.
- Production startup without lifetimes throws. A named signing key or email provider throws. Development startup with an empty configuration does not.
- A partial lockout pair throws.
- Plugin metadata contains no identity-user entity and no password-hash, security-stamp, or recovery field.

Application reconciliation tests cover revocation of one instance, restricted and expired enqueue denial, network non-promotion, and restore of only the verified instance.

## 10. Regression commands and results

```text
dotnet test tests\server\EAOS.Host.Tests\EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~Identity|FullyQualifiedName~ApplicationLaunch|FullyQualifiedName~ControlPlaneIsolation|FullyQualifiedName~TenantSql|FullyQualifiedName~TenantProvisioning"
Passed: 35, Failed: 0, Skipped: 0
```

The filter includes identity, tenant SQL, provisioning, control-plane isolation, and application-launch tests. NU1903 for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 is the pre-existing advisory and was not changed.

```text
pnpm --filter @eaos/application test
Test Files 15 passed, Tests 57 passed

pnpm --filter @eaos/application exec tsc --noEmit
exit 0

pnpm --filter @eaos/druchi-studio test
Test Files 49 passed, Tests 356 passed

pnpm --filter @eaos/druchi-studio exec tsc --noEmit
exit 0
```

Native test and build commands were not run because no native project exists. SMP management host tests were not re-run as a separate suite; the SMP identity checks above run against an isolated database through EAOS.Host. The separate SaaS Management host project does not reference the identity services, and this integration is on the EAOS.Host management routes that Studio calls.

## 11. Launcher architecture and usage

`start-druchi-studio.ps1` resolves the repository from its own path. It reads:

- EAOS.Host launch profile `EAOS.Host` → `http://localhost:5000`, health `GET /health` body `EAOS.Host`
- `EAOS.SaaSManagement.Host` launch profile → `http://localhost:5088`, health body `EAOS.SaaSManagement.Host`
- Studio Vite port and `pnpm --filter @eaos/druchi-studio dev`
- Studio `dev:smp` port and `pnpm --filter @eaos/druchi-studio dev:smp`
- Application Vite port and `pnpm --filter @eaos/application dev` for Commerce
- Application `dev:academic` port, checked against `ProductDomains`, and `pnpm --filter @eaos/application dev:academic`

Resort and CRM have development ports in `ProductDomains` and no package script, so they are reported as unavailable and are not launched. The SaaS Management host is a separate process because it has its own project. It is not a second copy of EAOS.Host.

APIs start before frontends. Readiness is an HTTP response, and API readiness also requires the service name in the body. An open port alone is not treated as ready. Each service has its own process record and log files under `.runtime\druchi-studio`. A second start skips processes this script already owns. An unmanaged listener blocks the new start and is not killed.

```text
powershell.exe -NoProfile -File <repo>\start-druchi-studio.ps1
powershell.exe -NoProfile -File <repo>\start-druchi-studio.ps1 -Headless
powershell.exe -NoProfile -File <repo>\start-druchi-studio.ps1 -Status
powershell.exe -NoProfile -File <repo>\start-druchi-studio.ps1 -Stop
```

`-Stop` stops only process trees recorded by this script. Exit `0` means start or stop succeeded. Exit `1` means a required start failed and that attempt was stopped. Exit `2` means everything discovered was already running. Exit `3` means a port is held by a process this script does not own. Exit `4` means an owned process could not be stopped.

The main Studio entry point is `http://127.0.0.1:5173/`. SMP sign-in is `http://127.0.0.1:5178/`. Commerce is `http://127.0.0.1:5174/`. Academic is `http://127.0.0.1:5175/`.

## 12. Services launched and verified

Verification used `powershell.exe -File` from `D:\GitHub\EAOS`, not from the repository root, so the script had to find itself.

| Check | Result |
|---|---|
| Status before start | Host, SMP API, SMP UI, Commerce, and Academic not running. Studio was already running from an older launcher record, process 20604, and its page returned HTTP 200. |
| Port conflict | A listener on `127.0.0.1:5174` made the launcher exit `3`. It did not start EAOS.Host. Port 5000 stayed closed. The listener was not killed by the script. |
| First headless start | Exit `0`. Studio was not started again. |
| Re-run | Exit `2`. Same process ids: host 9256, SMP API 5984, SMP UI 2728, Studio 20604, Commerce 37544, Academic 796. |
| Stop | Exit `0`. Status then reported every discovered service not running. |
| Clean restart | Exit `0`. New process ids: host 6576, SMP API 14632, SMP UI 10400, Studio 29732, Commerce 17724, Academic 28432. |

A forced multi-minute health timeout was not injected. The success path required the health body, which is a stronger check than an open port. The closed-port case is covered by the exit `3` test.

Logs were written under `.runtime\druchi-studio\logs`. After the host had served `/health`, `eaos-host.log` contained the listening line. `saas-management.log` and `smp.log` contained their startup lines. Resort and CRM were printed as unavailable.

These processes were left running after the clean restart. Stop them with `-Stop` when they are no longer needed. `-Stop` during the verification also stopped the older Studio process 20604 because that process was recorded by this launcher. The clean restart replaced it with process 29732.

## 13. Service URLs and health

| Service | URL | Health |
|---|---|---|
| EAOS Host API | `http://localhost:5000` | `GET /health` 200 `{"status":"ok","service":"EAOS.Host"}` |
| SMP API | `http://localhost:5088` | `GET /health` 200 `{"status":"ok","service":"EAOS.SaaSManagement.Host"}` |
| DruChi Studio | `http://127.0.0.1:5173/` | HTTP 200, title DruChi Studio. This is the main Studio entry point. |
| SMP frontend | `http://127.0.0.1:5178/` | HTTP 200 |
| DruChi Commerce | `http://127.0.0.1:5174/` | HTTP 200, title EAOS Applications |
| DruChi Academic | `http://127.0.0.1:5175/` | HTTP 200, title EAOS Applications |

## 14. Stop, status, and logs

```text
powershell.exe -NoProfile -File <repo>\start-druchi-studio.ps1 -Stop
powershell.exe -NoProfile -File <repo>\start-druchi-studio.ps1 -Status
```

Log directory: `<repo>\.runtime\druchi-studio\logs`  
Process records: `<repo>\.runtime\druchi-studio\<service-id>.json`

`-Status` prints a service as running only when the recorded process is still the launched command and the HTTP readiness check succeeds.

## 15. Known gaps and owner decisions

- Production token lifetimes, lockout thresholds, and delivery providers are not selected. The host will not invent them.
- SMP management is fail-closed until an SMP identity database and session exist. Live `SaaSManagementDB` was not migrated.
- Identity-user administration cannot yet be rendered by the List View Engine and Entity Workspace. No substitute screen was built.
- Native shells cannot be executed in this repository.
- Resort and CRM have no frontend package script, so the launcher does not start them.
- The separate SaaS Management host is still its own API. Identity enforcement for Studio management traffic is on EAOS.Host, which is the API those screens call.
- Older access tokens remain valid until expiry, logout, password change, reset, or deactivation. Refresh-token reuse is rejected. That is the existing session design.

## 16. Final Git working-tree status

Branch `feature/EAOS-PRODUCT-001`. HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. No commit, stage, or push was made. The tree remains dirty with the pre-existing modifications plus the files in section 3. No database was dropped except the `EAOSIT` databases created by the automated tests.
