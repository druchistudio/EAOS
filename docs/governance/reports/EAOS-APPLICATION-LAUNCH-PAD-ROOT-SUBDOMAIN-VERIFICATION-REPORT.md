# EAOS Application Launch Pad — Root Host vs Subdomain Verification

**Date:** 2026-12-09  
**Focused result:** Verified — Ready for Owner Review  
**Original launch-pad status:** Implemented — Pending Owner Review  
**Correction required:** No. The existing host classifier already distinguishes an application root from an instance subdomain. No resolver, route, or page was changed.

This report does not mark the launch-pad implementation owner-accepted and does not claim production readiness. Native-shell, production OTP, and TLS limitations recorded in the earlier verification remain unchanged.

## 1. Executive summary

`ResolveHost` returns `product-root` for `localhost` and `127.0.0.1` on the product port before any control-plane lookup. A single label before `.localhost` is rewritten to that product's apex and must match one verified, ready, application-scoped domain. A missing match throws `unknown-host`. It is never treated as the product root.

The customer page at `/` already follows that result: product root shows the existing registration screen, a resolved instance shows that product's sign-in, and a host error shows “Address not available” without registration or sign-in.

Regression tests were added for the four root hosts, both registered instance shapes, unassigned and malformed hosts, a cross-application mapping, and a suspended instance. Existing tests were not edited.

## 2. Git branch, HEAD, and initial working tree

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `943de9f6672cefe90da2a97ef45fcf8d0e581330` |
| Subject | `dev-003 pahse2` |

The working tree was already dirty with unrelated Studio, metadata, shared UI, and launch-pad work. That work was left unstaged and unmodified except for the two test additions and this report.

## 3. Files inspected

Governance:

- `docs/governance/mandatory/EAOS-application-launch-steps.md`
- `docs/governance/mandatory/EAOS-Application-Launch-Pad-Architecture-Alignment.md`
- `docs/governance/reports/EAOS-APPLICATION-LAUNCH-PAD-UPDATE-REPORT.md`
- `docs/governance/reports/EAOS-APPLICATION-LAUNCH-PAD-VERIFICATION-REPORT.md`

Host classification and routing:

- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.ControlPlane.cs`
- `src/server/EAOS.Host/PlatformFoundation/ProductDomains.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingModels.cs` (`PublicHostView`)
- `src/clients/web/application/src/entry/WebEntry.tsx`
- `src/clients/web/application/src/router/routes.ts`
- `src/clients/web/application/vite.config.ts`

Existing tests:

- `tests/server/EAOS.Host.Tests/ApplicationLaunchTests.cs`
- `src/clients/web/application/src/shell/application-shell.test.tsx`
- `src/clients/web/application/src/entry/entry.test.tsx`

## 4. Existing host-classification implementation

`OnboardingService.ResolveHost` is the only resolver used.

1. An exact product apex such as `commerce.localhost` is a product root.
2. `localhost` or `127.0.0.1` with port `5174` or `5175` is the Commerce or Academic product root. No instance id, tenant id, or database name is attached.
3. `{label}.localhost` with exactly one dot, on a known product port, is rewritten to `{label}.{product-apex}` and looked up in the control-plane domain list.
4. The match must be unique, verified, bound to an instance of the same application, and ready. A suspended tenant or instance returns `suspended-host`. A domain application that disagrees with the instance returns `ambiguous-host`.
5. Zero matches return `unknown-host`. There is no default tenant.

`PublicHostView` exposes kind, application, tenant id, instance id, hostname, and availability. It does not expose `DatabaseName`. The rendered sign-in and error pages do not print the instance id.

A product-root request still calls `GET /api/v1/platform/onboarding/host`. That call classifies the product. It does not select an instance.

## 5. Root-host verification

| Host | Result |
|---|---|
| `localhost:5174` | `product-root` / `commerce` / `registration`. Browser heading: Register DruChi Commerce. URL stayed `/`. |
| `localhost:5175` | `product-root` / `academy` / `registration`. Browser heading: Register DruChi Academic. URL stayed `/`. |
| `127.0.0.1:5174` | `product-root` / `commerce`. Browser heading: Register DruChi Commerce. URL stayed `/`. |
| `127.0.0.1:5175` | `product-root` / `academy`. Browser heading: Register DruChi Academic. URL stayed `/`. |

The registration form (organization name, admin email, Continue) rendered without a sign-in field. No tenant or instance id was returned.

## 6. Valid-subdomain verification

Live control-plane mappings confirmed before use:

| Host | Resolution |
|---|---|
| `commerce-e70f1bdd.localhost:5174` | `instance` / `commerce` / `tenant-11306bd2` / `commerce-e70f1bdd` / hostname `commerce-e70f1bdd.commerce.localhost` / `available` |
| `academy-313d334c.localhost:5175` | `instance` / `academy` / `tenant-11306bd2` / `academy-313d334c` / hostname `academy-313d334c.academy.localhost` / `available` |

Browser, URL remaining `/`:

- Commerce host heading: Welcome to DruChi Commerce. Email or mobile field present. No registration heading. Page text did not contain the instance id or a database name.
- Academic host heading: Welcome to DruChi Academic. Same constraints.

The public JSON includes `instanceId` because the existing client contract uses it after resolution. The customer page does not display it, and the JSON has no database field.

## 7. Invalid-subdomain verification

| Case | Evidence | Result |
|---|---|---|
| `north-retail.localhost:5174` | Live API 404 `unknown-host`; browser heading Address not available; alert “This host is not assigned to an application instance.” URL `/`. | No registration, no sign-in, no fallback. |
| `unknown.localhost:5175` | Live API 404 `unknown-host`; same browser error. URL `/`. | No registration, no sign-in, no fallback. |
| `-bad.localhost:5174` | Live API 400 `invalid-host`, detail “The host name is not valid.” Browser showed that detail under Address not available. URL `/`. | Safe invalid-host error. |
| Suspended instance | Isolated test store only. `SetTenantStatus(..., "suspended")` then resolve returned `suspended-host`. Message contained neither the instance id nor the database name. | Unavailable instance. Live tenant was not changed. |
| Domain mapped to another application | Isolated test store only. Commerce domain `ApplicationCode` set to `academy` returned `ambiguous-host` without the database name. | Rejected. Live mappings were not changed. |
| Commerce instance label on the Academic port | Isolated test: `{commerceId}.localhost:5175` returned `unknown-host`. | No cross-application fallback. |

## 8. Source changes

No production source was changed. The classifier and `WebEntry` routing already matched the required split, and the new tests passed against that code.

## 9. Regression tests added

- `tests/server/EAOS.Host.Tests/ApplicationLaunchTests.cs` — fact `Root_hosts_register_and_instance_subdomains_require_a_verified_mapping`.
- `src/clients/web/application/src/entry/rootSubdomain.test.tsx` — six UI cases: Commerce and Academic registration, both logins, unassigned host, and suspended host. Each asserts URL `/` and that the wrong screen is absent.

Existing tests were not deleted, skipped, weakened, or edited.

## 10. Test commands and results

From `src/clients/web/application`:

```text
npx vitest run src/entry/rootSubdomain.test.tsx
Test Files  1 passed (1)
Tests       6 passed (6)

npm test
Test Files  13 passed (13)
Tests       50 passed (50)

npm run typecheck
tsc --noEmit
exit 0
```

The previous application baseline was 44 tests. The six new UI tests account for the increase to 50.

From the repository root:

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -c Release --filter "FullyQualifiedName~ApplicationLaunchTests|FullyQualifiedName~ControlPlaneIsolationTests|FullyQualifiedName~OnboardingServiceTests|FullyQualifiedName~OnboardingApiTests|FullyQualifiedName~IdentityIntegrationTests|FullyQualifiedName~AuthorizationTests" --nologo
Passed! Failed: 0, Passed: 20, Skipped: 0, Total: 20
```

The previous filtered baseline was 19. The new host fact accounts for the increase to 20. Release was used so the running Debug host was not locked. The pre-existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 remains and was not changed.

## 11. Browser and runtime evidence

Listeners found and left running:

| Process | Port | Evidence |
|---|---:|---|
| EAOS API | 5000 | Host resolutions above returned from this process. |
| DruChi Studio | 5173 | `GET http://127.0.0.1:5173/` returned 200. |
| DruChi Commerce | 5174 | Root, instance, unassigned, and malformed pages rendered. |
| DruChi Academic | 5175 | Root, instance, and unknown pages rendered. |
| SMP | 5178 | `GET http://127.0.0.1:5178/` returned 200. |

No process was restarted. DNS, TLS, certificates, and tenant records were not changed.

## 12. Outstanding limitations

- Suspended and cross-application behavior was proven on an isolated test database, not by suspending or remapping the live Commerce instance.
- Native desktop and mobile shells, a production OTP provider, and HTTPS wildcard certificates remain unverified, as previously recorded.
- The host API continues to return `instanceId` in JSON. The page does not render it.

## 13. Final acceptance recommendation

**Verified — Ready for Owner Review** for this root-host versus subdomain-host distinction.

The original launch-pad implementation remains **Implemented — Pending Owner Review**. It is not owner-accepted and not production-ready.
