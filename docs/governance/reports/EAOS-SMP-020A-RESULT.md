# EAOS-SMP-020A — Result

Completed 2026-12-10. SMP at `http://127.0.0.1:5178` now reaches EAOS.Host at `http://localhost:5000`. The existing SMP administrator was authenticated and left unchanged. Nothing was committed or pushed, and no database was rebuilt.

## Root cause

The SMP page calls the centralized host address from `studioHostConfig()`. In this development setup that address is `http://localhost:5000`, taken from `EAOS.Host` `applicationUrl` when `VITE_EAOS_HOST_URL` is unset. The page itself is `http://127.0.0.1:5178`, so the browser treats the call as cross-origin.

Identity routes were attached to the tenant onboarding CORS policy. That policy allows only `http://localhost:5174` and `http://127.0.0.1:5174`. The development preflight handler did not recognize `/api/v1/platform/identity`, so an identity preflight fell through to the read-only tenant policy. A preflight from the SMP origin therefore returned HTTP 204 with no `Access-Control-Allow-Origin`. The browser rejected the response before the page could read it. `SmpSignIn` reported that failure as “The application could not reach EAOS.” and the sign-in kit titled the screen “Network unavailable.”

A direct call to the same login route, outside the browser, returned HTTP 503 `token-configuration-required`. The host started by `start-druchi-studio.ps1` did not have `IdentityTokens__AccessMinutes` or `IdentityTokens__RefreshMinutes`. CORS hid that response. Both defects had to be corrected before the existing administrator could sign in.

The SaaS Management host on port 5088 is healthy and is not the SMP identity API. SMP login, session, and logout stay on EAOS.Host. No second identity API was added.

## Failed request

| Item | Value |
| --- | --- |
| Page | `http://127.0.0.1:5178/` |
| Request | `POST http://localhost:5000/api/v1/platform/identity/smp/login` |
| Browser preflight | `OPTIONS` with `Origin: http://127.0.0.1:5178`, method `POST`, headers `content-type` and `authorization` |
| Preflight result before the fix | HTTP 204, no `Access-Control-Allow-Origin` |
| Browser result | Network failure. The page could not read the HTTP status. |
| Direct POST before the fix | HTTP 503 `token-configuration-required` |

The same missing allow-origin applied to `/api/v1/platform/identity/smp/session` and `/api/v1/platform/identity/smp/logout`. Management preflight from port 5178 allowed the origin, but its allowed headers did not include `Authorization`, so an authenticated Tenants or Plugins request would have failed in the browser as well.

## Configuration

The API address stays in one place. `studioHostConfig()` uses `VITE_EAOS_HOST_URL` when it is set, and otherwise the `EAOS.Host` launch profile. Components were not given their own host URL. SMP development does not proxy `/api`; the browser calls the host address directly, and the host now allows that origin.

Development CORS:

- `PlatformIdentityDevelopment` allows the union of `Cors:AllowedOrigins` and `Cors:StudioOrigins`.
- Identity routes, including their preflight, use that policy. Allowed methods are `GET`, `POST`, and `OPTIONS`. Allowed headers include `Accept`, `Content-Type`, `Authorization`, and `X-Correlation-Id`.
- The studio policy used by platform management now allows `Authorization` as well as the existing platform headers.
- Commerce origin `http://127.0.0.1:5174` remains allowed for identity, and its preflight now allows `POST`.
- An unknown origin still receives no allow-origin header.

Token lifetimes stay outside source control. `start-druchi-studio.ps1` keeps values already present in the process environment. When either lifetime is missing, it reads `.runtime/druchi-studio/identity-token-lifetimes.json` and sets only positive whole numbers on the process. That file is under the gitignored `.runtime` directory and contains the two lifetime values already chosen for this development machine. It does not contain a username, password, or connection string. If both values are still missing, the script leaves sign-in fail-closed and says so. The host still reads `IdentityTokens__AccessMinutes` and `IdentityTokens__RefreshMinutes`. No lifetime was written into `launchSettings.json` or `appsettings`.

A network failure in the SMP sign-in client now includes the host address it tried to reach. An HTTP error still shows the server problem detail, including `token-configuration-required` and `invalid-credentials`.

## Changed files

- `src/server/EAOS.Host/Program.cs`
- `src/clients/web/druchi-studio/src/auth/SmpSignIn.tsx`
- `tests/server/EAOS.Host.Tests/PlatformAuthoringApiTests.cs`
- `start-druchi-studio.ps1`
- `.runtime/druchi-studio/identity-token-lifetimes.json` (local, gitignored)

No identity schema, password hash, username, session store, tenant identity, catalogue, or plan composition was edited.

## Tests

- `dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj` filtered to SMP, identity, and CORS: 39 passed, 0 failed.
- `pnpm --filter druchi-studio test`: 49 files, 356 passed, 0 failed.
- The new host test `Smp_identity_preflight_allows_the_studio_origin_and_bearer_requests` covers the SMP origin, the commerce identity origin, management bearer preflight, and a denied origin.

The existing NU1903 warning for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 remains.

## Startup

The previous EAOS host process was stopped so the new build could replace its binaries. It was started again with the development launch profile and the local token lifetimes:

```powershell
.\start-druchi-studio.ps1 -Headless
```

That command is the normal startup. For this verification the host was restarted directly, after the tests, with the same project, launch profile, and lifetimes the script now applies:

```powershell
dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj --launch-profile EAOS.Host --no-build
```

The running host record is `.runtime/druchi-studio/eaos-host.json`. SaaS Management on port 5088 and the SMP frontend on port 5178 were already running and were left running.

## Verified URLs

| Check | Result |
| --- | --- |
| `http://127.0.0.1:5178/` | Login screen “Sign in to EAOS SMP”. It did not show “Network unavailable.” |
| Browser `POST http://localhost:5000/api/v1/platform/identity/smp/login` | HTTP 401. The page showed “The username or password is not valid.” The probe username was not the administrator. |
| `OPTIONS` login, session, and logout from `http://127.0.0.1:5178` | HTTP 204 with `Access-Control-Allow-Origin: http://127.0.0.1:5178` and `POST` allowed |
| Administrator `POST /api/v1/platform/identity/smp/login` | HTTP 200 `password-change-required`, restricted credential present, access credential absent, allow-origin present |
| `GET /api/v1/platform/identity/smp/session` with that restricted credential | HTTP 403 `password-change-required` |
| `GET /api/v1/platform/management/tenants` with that restricted credential | HTTP 403 `password-change-required`, allow-origin present |
| `POST /api/v1/platform/identity/smp/logout` | HTTP 204 |
| `http://localhost:5000/health` | HTTP 200 |
| `http://localhost:5088/health` | HTTP 200 |

The administrator username is still `Admin`. One SMP user remains. `ChangePasswordAtFirstLogin` is still true. The password fingerprint was the same before and after this sign-in. The first-login password change was not submitted, because submitting it would replace the stored password hash. Tenants and Plugins therefore remain behind that required change. Their management routes answer the browser origin instead of failing as a network error.

The restricted sign-in session created for this check was revoked by the logout call.
