# EAOS Application Launch Pad — Verification Report

**Task:** Focused verification  
**Date:** 2026-12-09  
**Implementation status:** Implemented — Pending Owner Review  
**Verification recommendation:** Ready for Owner Review  

This verification did not accept the implementation. It did not change source code. Native runtime, production OTP delivery, and TLS remain unverified and block production use.

## 1. Executive summary

The customer web entry matches the architecture that can be exercised in the current environment.

- `http://127.0.0.1:5174/` opens Commerce registration at `/`.
- `http://127.0.0.1:5175/` opens Academic registration at `/`.
- The registered Commerce and Academic hosts open only that product’s sign-in at `/`.
- `http://north-retail.localhost:5174/` stays on `/` and reports that the host is not assigned.
- Public host JSON and the customer pages do not show a database name or an internal instance-id route.
- Unknown contacts receive the same discovery message. Membership and instance open require a verified session.
- Automated frontend tests (44), typecheck, and the 19 previously cited Release host tests passed again.

Tauri and Capacitor shells are still README stubs, so native discovery, multi-window, and device SQLite are **Blocked — Native Shell Not Implemented**. No email or SMS provider is configured. `https://north-retail.localhost:5174` does not terminate TLS. Production DNS and TLS were not verified.

`OpenWorkspace` checks authenticated membership, installed-application scope, instance lifecycle, and a paid checkout. It does not evaluate plugin or feature entitlements, or permissions beyond an active membership. That is an existing limitation, not a change made by this verification. No correction was implemented.

## 2. Git branch, HEAD, and working-tree baseline

Recorded before tests and before this report was added.

| Item | Value |
| --- | --- |
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `943de9f6672cefe90da2a97ef45fcf8d0e581330` |
| HEAD subject | `dev-003 pahse2` |

The working tree was already dirty. It contains the launch-pad implementation and a large amount of unrelated uncommitted work (Studio, metadata, shared UI, and other reports). This verification did not stage, commit, discard, or edit those files.

Reference documents found:

- `docs/governance/reports/EAOS-APPLICATION-LAUNCH-PAD-UPDATE-REPORT.md`
- `docs/governance/mandatory/EAOS-Application-Launch-Pad-Architecture-Alignment.md`
- `docs/governance/mandatory/EAOS-application-launch-steps.md`
- `docs/implementation/EAOS-IMPLEMENTATION-009-v1.md`

No referenced document was missing.

## 3. Environment and running-process observations

Listeners were inspected and left running. None were restarted or stopped.

| Port | Process | Command identity |
| ---: | --- | --- |
| 5000 | `EAOS.Host.exe` pid 14524 | `src/server/EAOS.Host/bin/Debug/net10.0/EAOS.Host.exe` |
| 5055 | `dotnet.exe` pid 32588 | `.runtime/impl009-build/EAOS.Host.dll` |
| 5173 | `node.exe` pid 12512 | DruChi Studio Vite, `--host 0.0.0.0` |
| 5174 | `node.exe` pid 26780 | Application Vite, `--host 127.0.0.1` |
| 5175 | `node.exe` pid 36692 | Application Vite, `--host 127.0.0.1 --port 5175 --strictPort` |
| 5178 | `node.exe` pid 22600 | Studio Vite, `--mode smp --port 5178` |

Ports 5176 and 5177 were not listening. Resort and CRM have domain roots in code and no discovery clients. That matches the implementation report.

`.env.development` still has an empty `VITE_EAOS_HOST_URL`, so the browser uses the Vite origin and the dev proxy.

## 4. Verification scope

Verified: web product roots, the two previously reported instance hosts, unknown and malformed hosts, forwarded-host handling from loopback, non-enumerating discovery on the running API, unauthenticated workspace rejection, and the existing automated suites.

Not changed: routes, host mappings, tenant records, database assignments, identity services, shared engines, ports, or native shells.

Not verified as production behavior: OTP delivery, OTP storage outside process memory, Tauri, Capacitor, local wildcard HTTPS, and production DNS/TLS.

Control-plane read for this host store, without printing database names:

| Hostname | Application | Domain | Verification | Instance status | Provisioning |
| --- | --- | --- | --- | --- | --- |
| `commerce-e70f1bdd.commerce.localhost` | commerce | subdomain | verified | ready | Completed |
| `academy-313d334c.academy.localhost` | academy | subdomain | verified | ready | Completed |

No hostname in `control.InstanceDomain` had more than one row. Unverified custom domains: 0. The live store was not given a suspended, duplicate, or unverified mapping. Those cases are covered by `ApplicationLaunchTests` and `ControlPlaneIsolationTests` on isolated fixtures.

## 5. Test commands and exact results

From `src/clients/web/application`:

```text
npm test
```

Result: 12 files, 44 tests passed. Duration 29.02s. Exit code 0.

Relevant names:

- `tenant application shell > opens the product site for the resolved root and does not offer other products`
- `tenant application shell > does not render database connection material from a host payload`
- `application entry > verifies a contact, shows only the installed application's workspaces, and keeps window notes independent`
- `application entry > switches a mobile workspace without dropping the other instance queue`
- `per-instance local databases > keeps pending work attached to the instance that queued it`
- `per-instance local databases > does not let one desktop window change another window`
- `per-instance local databases > switches the mobile window without merging instance databases`

```text
npm run typecheck
```

Result: `tsc --noEmit` passed. Exit code 0.

From the repository root:

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~ApplicationLaunchTests|FullyQualifiedName~ControlPlaneIsolationTests|FullyQualifiedName~OnboardingServiceTests|FullyQualifiedName~OnboardingApiTests|FullyQualifiedName~IdentityIntegrationTests|FullyQualifiedName~AuthorizationTests" --nologo
```

Result: 19 passed, 0 failed, 0 skipped. Duration 19s. Exit code 0.

Named host facts in that run:

- `ApplicationLaunchTests.Discovery_authenticates_then_returns_only_authorized_instances_for_the_installed_application`
- `ApplicationLaunchTests.Port_qualified_localhost_resolves_one_instance_and_hides_the_database`
- `ControlPlaneIsolationTests.Sql_control_plane_keeps_one_tenant_many_instances_and_resolves_hosts`
- `ControlPlaneIsolationTests.Local_sqlite_and_desktop_windows_stay_bound_to_one_instance`

The run reported the existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11. The package was not changed.

No test was edited, skipped, or weakened. Release was used so the test build did not copy into the Debug binaries held by the running host.

## 6. Web entry and host-resolution results

Browser checks on the already running Vite processes. Every customer URL stayed on `/`.

| URL | Observed page | Result |
| --- | --- | --- |
| `http://127.0.0.1:5174/` | Heading “Register DruChi Commerce”. No Studio, Academic, or database text. | Passed |
| `http://127.0.0.1:5175/` | Heading “Register DruChi Academic”. No Commerce or Studio text. | Passed |
| `http://commerce-e70f1bdd.localhost:5174/` | “Welcome to DruChi Commerce”. No database text. Path `/`. | Passed |
| `http://academy-313d334c.localhost:5175/` | “Welcome to DruChi Academic”. No Commerce text. Path `/`. | Passed |
| `http://north-retail.localhost:5174/` | “Address not available. This host is not assigned to an application instance.” No registration fallback. Path `/`. | Passed |

API host view through the Vite proxy, same processes:

- `127.0.0.1:5174` → `product-root`, `commerce`, `availability=registration`, `instanceId=null`. No database field.
- `127.0.0.1:5175` → `product-root`, `academy`.
- `commerce-e70f1bdd.localhost:5174` → instance `commerce-e70f1bdd`, commerce, available.
- `academy-313d334c.localhost:5175` → instance `academy-313d334c`, academy, available.
- `north-retail.localhost:5174` → HTTP 404 `unknown-host`.

The two instance hosts belong to the same tenant and resolve to different application instances. The hostname is matched to a verified control-plane domain row. The public response does not include the server database name. `ResolveHost` uses the stored instance record after that lookup. It does not build a database name from the hostname text.

Additional host checks against the running API:

| Input | Result |
| --- | --- |
| Host `-bad.localhost:5174` | HTTP 400 `invalid-host` |
| Host `bad..localhost` | HTTP 400 `invalid-host` |
| Host containing a space | HTTP 400 from the server before application JSON |
| `X-Forwarded-Host: north-retail.localhost:5174` from loopback, with `Host: localhost:5000` | HTTP 404 `unknown-host`, not a product-root or other tenant |
| Duplicate hostname rows | None in `control.InstanceDomain` |
| Unverified custom domain on this store | None present |
| Suspended or inactive live instance | Not created. Isolated tests cover suspended, recovery-required, and unpaid states |

A request from this machine is loopback, so it is inside the development trusted-proxy list. Rejection of a forwarded host from a non-trusted address was not reproduced live. `ApplicationLaunchTests.Port_qualified_localhost_resolves_one_instance_and_hides_the_database` covers that case on an isolated service.

## 7. Identity discovery and OTP results

Running API, synthetic contacts only. These calls wrote discovery rate rows for those contacts. They did not change tenant or instance records.

| Probe | Result |
| --- | --- |
| Unknown email `verify-unknown-a@example.com` with `druchi-commerce-desktop` | HTTP 200. Message: “If this contact is registered, a verification code has been sent.” |
| Unknown email `verify-unknown-b@example.com` | HTTP 200. Body identical to the first email. Body did not contain `tenant`, `instanceId`, or `sessionToken`. |
| Unknown mobile `+910000000000` with `druchi-commerce-mobile` | HTTP 200. Same message as the unknown emails. |
| Contact `not-an-email` | HTTP 400 `invalid-contact`. Treated as a mobile number without a country code. |
| Client id `commerce` | HTTP 400 `unknown-client`. A raw application code is not a registered client. |
| Verify `000000` for the first unknown email | HTTP 401 `invalid-code`. Detail: “The verification code is not valid or has expired.” No session token. |

`GET /workspaces` and `POST /workspaces/open` without a bearer token returned HTTP 401 `Unauthenticated` and did not return memberships. The session token path in `discoveryApi.ts` stores the JSON field `sessionToken` in `sessionStorage`. The verify URL has no query string.

Isolated service evidence in `Discovery_authenticates_then_returns_only_authorized_instances_for_the_installed_application`:

- Unknown and known contacts receive the same start message.
- An unknown contact does not leave a development OTP.
- A code older than five minutes is `invalid-code`.
- Five wrong codes are `invalid-code`; the next is `attempt-limit`.
- A session is returned only after a matching code.
- Workspaces are empty for an application the user is not a member of.

Inspected lifecycle, not re-executed by waiting on the live process:

- OTP lifetime is 5 minutes. Attempt cap is 5. Start and failure windows are 5 events per 15 minutes.
- Sessions last 12 hours and are stored as a SHA-256 hash. `ValidateDiscoverySession` rejects a missing, ended, or expired hash.
- Development plaintext OTP exists only in process memory when development identity is enabled. There is no HTTP read of that value.

No email or SMS provider is configured. In-memory development OTP is not production-ready. This task did not add a provider.

## 8. Membership and authorization results

`DiscoverWorkspaces` and `OpenWorkspace` call `RequireVerified` before reading memberships. An unauthenticated actor is rejected with `Unauthenticated`.

The isolated discovery test then shows:

- A Commerce client returns only Commerce instances for that user’s active memberships, including two organizations.
- An Academic client for the same user returns no organizations.
- Opening another application’s instance returns `application-mismatch`.
- An unknown instance id returns `MembershipDenied` for an authenticated user.
- Recovery-required, unpaid, and suspended instances cannot be opened.
- The other organization’s eligible instance remains openable after one tenant is suspended.

The running API refused to open `commerce-e70f1bdd` without a session. A client-supplied instance id was not treated as authorization.

`OpenWorkspace` then checks active membership, application equality, tenant and instance lifecycle, and `checkout.Paid`. It does not check plugin or feature entitlements, and it does not check permissions beyond membership status. That gap is recorded in section 15. It was not changed.

## 9. Desktop multi-window and SQLite results

Automated evidence passed:

- `does not let one desktop window change another window` — distinct workers, `require` rejects the other instance, closing one window leaves the other worker and the first instance’s pending command.
- `Local_sqlite_and_desktop_windows_stay_bound_to_one_instance` — server registry and SQLite files stay bound to one instance.
- `keeps window notes independent` — the React desktop entry keeps a note on the opened window.

No process-global selected instance was found in `DesktopWindows`. The window map is keyed by window id. `require` throws when the window’s instance does not match the requested instance.

Actual Tauri runtime verification was not performed. See section 11.

## 10. Mobile instance-switching and SQLite results

Automated evidence passed:

- `switches the mobile window without merging instance databases` — closing window id `mobile` and opening another instance leaves the first instance’s pending command in its own database.
- `switches a mobile workspace without dropping the other instance queue` — the React mobile entry replaces the visible workspace and does not show the previous instance card.

`InstanceDatabaseSet.open` rejects a binding whose tenant, application, or instance id differs from the stored record. Schema version is the constant `1`. This was not executed on a device database.

Synchronization resume with a stale session was not run. There is no native sync worker to resume. Server authorization is still required for `OpenWorkspace` and workspace discovery.

## 11. Native runtime verification status

**Blocked — Native Shell Not Implemented**

| Check | Repository state |
| --- | --- |
| Tauri desktop executable | Absent. `src/clients/desktop/tauri-shell/README.md` only. |
| Capacitor mobile executable | Absent. `src/clients/mobile/tauri-capacitor-shell/README.md` only. |
| Native UI wired to discovery | No |
| Native instance selection | No |
| Native SQLite lifecycle | No |

Unit and component tests are not reported as native runtime passes. The shells were not implemented in this task.

## 12. HTTPS and domain verification status

| Check | Result |
| --- | --- |
| Certificate files (`pem`, `crt`, `pfx`) in the repository | None |
| `https://north-retail.localhost:5174/` | TLS failed: `SEC_E_INVALID_TOKEN`. **Not Verified / Blocked** |
| Local HTTP convention `{instance-code}.localhost:5174` and `:5175` | Passed for the two registered instance codes |
| Nested domain such as `{code}.commerce.localhost` as the browser URL | Not used. The port alias rewrites that shape only inside the resolver. |
| Instance code taken from a tenant display name | Not observed. `north-retail` did not resolve. |
| Production `druchi-commerce.com` / `druchi-academic.com` DNS and TLS | **Not Verified**. No infrastructure was queried or changed. |
| Verified custom domain | None on this store. Isolated tests cover unverified rejection and confirmation. |

No certificate, DNS record, or proxy configuration was created.

## 13. Regression review

| Check | Result | Evidence |
| --- | --- | --- |
| Generic customer launcher not reintroduced | Pass | Live Commerce and Academic roots show one product. Shell source has no Studio or “All applications” entry. |
| Product root routes unchanged by this task | Pass | `/` still serves registration or sign-in. No source edit in this task. |
| Instance host mappings unchanged | Pass | The two reported hosts are still verified, ready, and completed. |
| Tenant and database assignments unchanged | Pass | Read-only SQL. No provisioning or cleanup command was run. |
| Identity and membership ownership unchanged | Pass | Discovery still uses the existing access store and `RequestIdentity`. No second auth service was added. |
| No duplicate launch services added | Pass | No new project or service was created. |
| Subscription and plugin behavior unchanged by this task | Pass | No entitlement code was edited. Paid-checkout gating remains as implemented. |
| DruChi Studio and SMP | Pass for availability | `http://127.0.0.1:5173/` and `http://127.0.0.1:5178/` returned HTTP 200 HTML. Their processes were not restarted. Their full UI flows were not retested. |
| Ports unchanged | Pass | 5000, 5055, 5173, 5174, 5175, and 5178 still belong to the processes recorded at the start. |
| No application-local replacement of shared engines | Pass | This task did not edit `@eaos/ui` or shared engines. |

## 14. Acceptance criteria

| ID | Acceptance criterion | Result | Evidence |
| --- | --- | --- | --- |
| AC-01 | Commerce root opens Commerce registration | Passed | Browser `http://127.0.0.1:5174/` heading “Register DruChi Commerce”, path `/`. |
| AC-02 | Academic root opens Academic registration | Passed | Browser `http://127.0.0.1:5175/` heading “Register DruChi Academic”, path `/`. |
| AC-03 | No generic cross-product customer launcher | Passed | Those pages contain neither Studio nor the other product. |
| AC-04 | Registered Commerce host opens Commerce sign-in at `/` | Passed | Browser and API for `commerce-e70f1bdd.localhost:5174`. |
| AC-05 | Registered Academic host opens Academic sign-in at `/` | Passed | Browser and API for `academy-313d334c.localhost:5175`. |
| AC-06 | Unknown host is rejected without tenant fallback | Passed | `north-retail.localhost:5174` is HTTP 404 `unknown-host` and the page does not open registration. |
| AC-07 | Customer UI does not expose DB names or internal instance routes | Passed | Page text and public host JSON. Path remains `/`. |
| AC-08 | Hostname is only a trusted routing lookup input | Passed | Exact domain lookup, public view omits the database name, malformed hosts return `invalid-host`. Untrusted-proxy spoofing is automated-test evidence, not a live non-loopback probe. |
| AC-09 | Email/mobile discovery is non-enumerating | Passed | Two unknown emails and one unknown mobile returned the same body. No membership fields. |
| AC-10 | Membership and instance details require successful verification | Passed | Live unauthenticated workspace and open calls return `Unauthenticated`. Wrong OTP returns `invalid-code` and no token. |
| AC-11 | Server independently validates instance authorization | Passed for membership, application scope, lifecycle, and paid checkout | `ApplicationLaunchTests` discovery fact and live unauthenticated open. Plugin entitlements and finer permissions are not checked. See section 15. |
| AC-12 | Native discovery is application-scoped | Blocked | Native shells are README stubs. Web `clientId` registry is tested, and that is not a native runtime. |
| AC-13 | Desktop windows have independent instance contexts | Automated test Passed; native runtime Blocked | `instanceDatabase.test.ts` and `ControlPlaneIsolationTests.Local_sqlite_and_desktop_windows_stay_bound_to_one_instance`. |
| AC-14 | Per-instance SQLite isolation is verified | Automated test Passed; native runtime Blocked | Same tests. No device database was opened. |
| AC-15 | Mobile instance switching preserves local-data isolation | Automated test Passed; native runtime Blocked | Mobile window test and React entry test. No Capacitor run. |
| AC-16 | OTP production delivery and secure lifecycle are ready | Not Verified | No provider. Development code remains in process memory. Expiry and attempt limits passed only in the isolated service test. |
| AC-17 | Local wildcard HTTPS is verified | Not Verified / Blocked | TLS handshake failed. No certificate in the repository. |
| AC-18 | Production wildcard DNS/TLS is verified | Not Verified | No production infrastructure evidence. |
| AC-19 | Existing tests and typecheck pass | Passed | 44 frontend tests, typecheck, 19 Release host tests. |
| AC-20 | No regressions to unrelated EAOS applications/services | Passed | No source edit. Studio and SMP still return HTTP 200. Full Studio and SMP flows were not re-executed. |

## 15. Outstanding defects and blockers

No reproducible failure of the previously passing tests was found. No source correction was made.

Blockers, unchanged from the implementation report:

- Native desktop and mobile shells are not implemented.
- OTP is not delivered and is not stored outside development process memory.
- Local wildcard HTTPS is absent.
- Production product DNS and TLS were not verified.

Limitation, not introduced by this verification:

- `OpenWorkspace` does not evaluate plugin or feature entitlements, or user permissions beyond an active membership. Subscription gating is `checkout.Paid`.

Live cases intentionally not created, because they would change shared development tenant records:

- A suspended or inactive instance on the running store.
- A duplicate hostname.
- An unverified custom domain.

Those negative cases passed on isolated fixtures inside the host tests named above.

## 16. Recommended minimal corrections

None are recommended for implementation under this verification task.

The native shells, delivery provider, TLS certificates, and any deeper entitlement check need a separate owner-approved change. They are not speculative fixes for a failing test.

## 17. Final governance recommendation

**Ready for Owner Review**

Every criterion that can be verified against the running web application and the existing automated tests passed. Native runtime, production OTP delivery, and required TLS are explicitly not verified. Those items block production use. They do not by themselves show that the current web implementation is broken.

The launch-pad implementation remains:

**Implemented — Pending Owner Review**

This report does not mark it owner-accepted, committed, or production-ready.

## Git confirmation

The only file this verification added is this report. No source file was modified.
