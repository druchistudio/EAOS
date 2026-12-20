# EAOS Identity Token Configuration Fix Report

**Task:** Permanent Identity Token Lifetime Configuration Fix  
**Date:** 2026-12-19  
**Branch:** `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2`  
**HEAD:** `b0272175bb145a6b0335c51060d0ce84570f8fae`  
**Git:** No commit, push, or merge was performed. Unrelated working-tree changes were preserved.

---

## 1. Original error and reproduction conditions

Runtime error:

```text
Access and refresh token lifetimes are not configured.
```

HTTP form observed on the running Host:

- Route: `POST /api/v1/platform/identity/smp/login`
- Status: `503`
- Code: `token-configuration-required`
- Detail: `Access and refresh token lifetimes are not configured.`

Reproduction on this machine before the correction:

1. EAOS.Host was started by `start-druchi-studio.ps1 -Headless`.
2. Process, user, and machine environment variables `IdentityTokens__AccessMinutes` and `IdentityTokens__RefreshMinutes` were unset.
3. `.runtime/druchi-studio/identity-token-lifetimes.json` was absent.
4. `GET /health` returned 200.
5. A dummy SMP login returned 503 `token-configuration-required`.

The same 503 reappeared after Host restart because the replacement process also started without those values.

---

## 2. Root cause with exact source files and relevant code locations

The authoritative configuration keys, confirmed in source, are:

| Purpose | Configuration key | Environment override |
|---|---|---|
| Access lifetime | `IdentityTokens:AccessMinutes` | `IdentityTokens__AccessMinutes` |
| Refresh lifetime | `IdentityTokens:RefreshMinutes` | `IdentityTokens__RefreshMinutes` |
| Recovery lifetime | `IdentityTokens:RecoveryMinutes` | `IdentityTokens__RecoveryMinutes` |

`IdentityTokenOptions.From` in `src/server/EAOS.Host/PlatformFoundation/IdentityAuthenticationService.cs` binds those keys as positive whole minutes. Non-positive or missing values become `null`.

Sign-in calls `RequireSession()` before credential lookup (`IdentityAuthenticationService.SignIn`, currently line 114). When access or refresh lifetime is missing, that method throws the 503 above.

Before this correction:

- `src/server/EAOS.Host/appsettings.json` contained no `IdentityTokens` section.
- `src/server/EAOS.Host/appsettings.Development.json` contained no `IdentityTokens` section.
- `src/server/EAOS.Host/Properties/launchSettings.json` set only `ASPNETCORE_ENVIRONMENT=Development`.
- EAOS.Host has no User Secrets ID and no custom configuration provider.
- `IdentityProductionConfiguration.Require` returned immediately in Development and validated lifetimes only for Production.
- Development Host therefore started even when lifetimes were missing. Sign-in then failed closed.

`start-druchi-studio.ps1` previously tried to compensate by reading gitignored `.runtime/druchi-studio/identity-token-lifetimes.json` and copying values into the current process environment. That file was not present. The script warned that SMP sign-in would stay unavailable and started the Host anyway.

The values were not being cleared by the Host. They were never part of durable Development configuration. A restart created a new process with no inherited lifetime variables.

---

## 3. Configuration loading flow before correction

Host startup used the standard ASP.NET Core configuration order:

1. `appsettings.json`
2. `appsettings.{Environment}.json`
3. Environment variables
4. Command-line arguments

Then `Program.cs` registered:

```csharp
builder.Services.AddSingleton(IdentityTokenOptions.From(builder.Configuration));
```

Development skipped lifetime validation. Production required positive access and refresh minutes and refused to start without them.

Supported development startup paths:

| Path | Working directory | Launch profile | Environment |
|---|---|---|---|
| `start-druchi-studio.ps1` | Repository root | `EAOS.Host` | Development |
| `dotnet run --project src/server/EAOS.Host` | Repository root | Default launch settings, `EAOS.Host` | Development |

Runtime logs confirmed content root `D:\GitHub\EAOS\DruChi-EAOS\src\server\EAOS.Host`, so the Host loads the Host project appsettings files rather than a repository-root settings file.

Child Host processes inherit the starter process environment. The startup script did not overwrite valid existing environment values. The failure occurred when those values were absent and the local runtime JSON file was also absent.

EAOS.SaaSManagement.Host does not issue these identity tokens and has no `IdentityTokens` configuration.

---

## 4. Why values were unavailable or appeared to be cleared

The earlier operational workaround kept development lifetimes outside committed configuration:

- Manual process environment commands, or
- A gitignored `.runtime` JSON file applied only by `start-druchi-studio.ps1`

Neither source survived a normal restart on this machine:

- The environment variables were not set in the process, user, or machine scope.
- The runtime JSON file did not exist.
- Restarting EAOS.Host, or launching through `start-druchi-studio.ps1`, therefore produced a Host with unbound lifetimes.
- Development allowed that Host to start.
- The first login then threw `token-configuration-required`.

This was a missing durable Development configuration source, combined with Development startup that did not validate lifetimes.

---

## 5. Files changed and purpose of each change

| File | Purpose |
|---|---|
| `src/server/EAOS.Host/appsettings.Development.json` | Supplies Development access lifetime 15 minutes and refresh lifetime 480 minutes. |
| `src/server/EAOS.Host/PlatformFoundation/IdentityAuthenticationService.cs` | Names the authoritative keys and adds `RequireConfigured` validation for missing, non-positive, non-integer, and refresh-shorter-than-access values. Token issuance still uses the bound `IdentityTokenOptions`. |
| `src/server/EAOS.Host/PlatformFoundation/IdentityProductionConfiguration.cs` | Validates lifetimes in every environment before the existing Production-only checks. |
| `src/server/EAOS.Host/Program.cs` | Continues to bind `IdentityTokenOptions` from Host configuration and still calls `IdentityProductionConfiguration.Require` at startup. Unrelated plugin-registration edits already present in the working tree were preserved. |
| `start-druchi-studio.ps1` | Keeps optional process-environment and local runtime JSON overrides. Removes the fail-closed warning that implied developers must set the environment variables manually. |
| `tests/server/EAOS.Host.Tests/IdentityProductionConfigurationTests.cs` | Updates Development startup coverage: valid lifetimes still skip Production-only checks; missing lifetimes now fail. |
| `tests/server/EAOS.Host.Tests/IdentityTokenConfigurationTests.cs` | Adds regression coverage for binding, Development defaults, environment override, validation, Production isolation, Host startup, and startup-script behavior. |
| `docs/architecture/identity/EAOS-Identity-Token-Configuration-Fix-Report.md` | This report. |

`src/server/EAOS.Host/appsettings.json` was inspected and left without `IdentityTokens`, so Production does not inherit Development defaults.

No database schema, migration, tenant database, SaaS Management database, GST plugin, JWT validation, or authorization policy was changed.

---

## 6. Final authoritative configuration keys

The running application binds:

- `IdentityTokens:AccessMinutes` — positive whole number of minutes
- `IdentityTokens:RefreshMinutes` — positive whole number of minutes, and not shorter than the access lifetime
- `IdentityTokens:RecoveryMinutes` — optional; unchanged recovery behavior

Environment overrides remain:

- `IdentityTokens__AccessMinutes`
- `IdentityTokens__RefreshMinutes`
- `IdentityTokens__RecoveryMinutes`

`IdentityTokenOptions` is the single strongly typed lifetime mechanism. No second options class or configuration section was added.

---

## 7. Development and production configuration behavior

### Development

- `appsettings.Development.json` supplies `AccessMinutes: 15` and `RefreshMinutes: 480`.
- These are Development configuration values, not Production defaults.
- Standard .NET precedence still applies. Environment variables override the Development file.
- Optional local runtime JSON in `.runtime/druchi-studio/identity-token-lifetimes.json` can still populate missing process environment values when the startup script runs. That file is not required.
- Missing or invalid lifetimes now stop Host startup with a message that names the configuration key.
- Sign-in still calls `RequireSession()` as a runtime safety net.

### Production

- `appsettings.json` has no `IdentityTokens` section.
- Production does not load `appsettings.Development.json`.
- Production still requires explicit positive access and refresh lifetimes.
- Existing Production checks for recovery minutes, lockout pairs, unused signing keys, and unimplemented providers remain in place.
- No lifetime is hard-coded in token-generation logic.

Validation errors identify the key, for example:

```text
IdentityTokens:AccessMinutes is missing. Set a positive whole number of minutes.
IdentityTokens:AccessMinutes must be a positive whole number of minutes.
IdentityTokens:RefreshMinutes must not be shorter than IdentityTokens:AccessMinutes.
```

---

## 8. Startup script changes

`Import-LocalIdentityTokenLifetimes` still:

- Leaves existing process environment values unchanged
- Applies positive whole numbers from the optional gitignored runtime JSON only when a process value is missing

It no longer treats missing environment variables as a sign-in outage, because Development Host configuration now supplies the lifetimes.

The normal development path no longer requires:

```powershell
$env:IdentityTokens__AccessMinutes = "15"
$env:IdentityTokens__RefreshMinutes = "480"
```

No machine-wide environment variables were written.

---

## 9. Tests executed and actual results

These are automated test results. They are separate from the runtime checks in section 10.

Build:

- Isolated `EAOS.Host` and `EAOS.Host.Tests` build to `artifacts/identity-token-config-verify` succeeded.
- Default `dotnet build src/server/EAOS.Host/EAOS.Host.csproj` succeeded after the previous Host process was stopped.

Identity configuration tests:

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --filter "FullyQualifiedName~IdentityTokenConfigurationTests|FullyQualifiedName~IdentityProductionConfigurationTests" -o artifacts/identity-token-config-verify
Passed! Failed: 0, Passed: 22, Skipped: 0, Total: 22
```

Covered cases:

1. Access and refresh lifetimes bind from configuration.
2. Development `appsettings.Development.json` supplies 15 and 480.
3. Environment variables override Development configuration.
4. Missing access lifetime names `IdentityTokens:AccessMinutes`.
5. Missing refresh lifetime names `IdentityTokens:RefreshMinutes`.
6. Invalid or non-positive values are rejected.
7. Refresh shorter than access is rejected.
8. Production configuration does not inherit Development defaults.
9. Development Host `WebApplicationFactory` startup binds 15 and 480 with no lifetime environment variables.
10. Production Host startup fails without explicit lifetimes.
11. The startup script function preserves existing overrides and does not require manual environment commands.

Host suite:

```text
dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj -o artifacts/identity-token-config-verify --no-build
Passed! Failed: 0, Passed: 82, Skipped: 0, Total: 82
```

That suite includes existing identity authentication tests that issue access and refresh sessions against isolated test databases. Those tests use explicit `IdentityTokenOptions` in process; they verify token issuance semantics, not Host configuration loading.

No migration was applied. Tests did not use owner databases.

---

## 10. Runtime verification after restart

These checks were performed against real processes after the correction.

### Before correction, current Host

- Host PID 18060, started by `start-druchi-studio.ps1`
- `GET /health`: 200
- Dummy `POST /api/v1/platform/identity/smp/login`: 503 `token-configuration-required`
- Lifetime environment variables unset
- Runtime JSON absent

### After correction, `start-druchi-studio.ps1 -Headless`

The previous script-managed stack was identified from `.runtime/druchi-studio/eaos-host.json` and stopped with `start-druchi-studio.ps1 -Stop`. The stack was then started again.

Observed:

- Script output no longer warned that lifetimes were missing.
- Host log: `Hosting environment: Development`
- Host log: `Content root path: D:\GitHub\EAOS\DruChi-EAOS\src\server\EAOS.Host`
- Copied output file `src/server/EAOS.Host/bin/Debug/net10.0/appsettings.Development.json` contains `AccessMinutes: 15` and `RefreshMinutes: 480`
- Process/user/machine lifetime environment variables remained unset
- Runtime JSON remained absent
- `GET /health`: 200
- Dummy SMP login: 401 `invalid-credentials`

A 401 after dummy credentials means `RequireSession()` accepted the configured lifetimes and credential verification ran. The previous 503 is gone.

### Restart

The script-managed stack was stopped and started again. After that restart:

- Host PID 34596
- Development environment and Host content root unchanged
- Dummy SMP login again returned 401 `invalid-credentials`
- Lifetime environment variables remained unset

### Alternative supported path

`dotnet run --project src/server/EAOS.Host` from the repository root, with lifetime environment variables unset:

- Launch settings applied
- Development environment
- Content root `src/server/EAOS.Host`
- `GET /health`: 200
- Dummy SMP login: 401 `invalid-credentials`

### Runtime validation

With Development configuration present, process overrides `IdentityTokens__AccessMinutes=0` and `IdentityTokens__RefreshMinutes=480` caused Host startup to fail with:

```text
IdentityTokens:AccessMinutes must be a positive whole number of minutes.
```

The override variables were then removed.

### Login and token issuance

Runtime login against the live Host reached credential verification. Dummy credentials and the locally stored SMP development credentials both returned 401 `invalid-credentials`. No password was reset, and no credential or token value is recorded here.

Live administrator token issuance was therefore not completed on the owner Host. Token issuance itself was verified by the Host identity authentication tests, which signed in, issued access and refresh credentials, refreshed a session, and rejected unconfigured lifetimes.

The development stack was restored with `start-druchi-studio.ps1 -Headless`. After restore, health was 200 and dummy SMP login remained 401 `invalid-credentials`.

---

## 11. Security impact assessment

- Authentication, authorization, session hashing, and token validation semantics are unchanged.
- Sessions remain opaque secrets stored as SHA-256 hashes. No JWT signing key was introduced.
- Development now fails startup when lifetimes are missing or invalid, instead of starting and failing later at sign-in.
- Production still requires explicit lifetime configuration and still rejects unimplemented providers and unused signing-key settings.
- Development defaults exist only in `appsettings.Development.json`.
- Environment overrides remain available and keep standard precedence.
- Validation messages name configuration keys and do not include secrets.
- No credentials, signing keys, or connection strings were added to source or to this report.

The additional rule that refresh lifetime must not be shorter than access lifetime is a startup configuration constraint. Existing documented architecture did not permit a shorter refresh lifetime.

---

## 12. Remaining limitations or unresolved issues

- Live owner-Host token issuance was not completed because the stored SMP development credentials were rejected with 401. That result is independent of lifetime configuration. The password was not changed.
- Recovery lifetime remains optional. Password recovery still stays unsent until a delivery implementation is registered.
- The optional gitignored runtime JSON override remains supported by the startup script. It is no longer required for Development.
- Historical governance notes that lifetimes must stay outside `appsettings` describe the previous workaround. This correction places non-secret Development lifetimes in `appsettings.Development.json`.
- Existing SQLitePCLRaw package vulnerability warnings remain unrelated to this change.
- No commit was created.
