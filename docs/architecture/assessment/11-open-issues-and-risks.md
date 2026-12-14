# 11 — Open Issues and Risks

Severity is the impact if the system is exposed beyond a trusted developer machine. Likelihood is based on the source path, not on a penetration test. Nothing here is owner-approved.

## Defects

| ID | Severity | Finding | Evidence | Confidence |
|---|---|---|---|---|
| ISS-001 | Critical | Payment verify, reject, resubmit, and method update authorize the caller from request headers. | `PaymentEndpoints.Actor`, lines 40–46. Permission constant `payment-verification`. Default actor includes `eaos-admin`. | HIGH |
| ISS-002 | Critical | Onboarding tenant create, quote, pay, and provision have no authenticated actor. | `OnboardingEndpoints` mapped from `Program.cs` 206. Provision requires `Paid`, which ISS-001 can set. | MEDIUM |
| ISS-003 | High | Platform authoring mutations have no actor check. | `PlatformAuthoringEndpoints` | MEDIUM |
| ISS-004 | High | SQL identity login and runtime/commerce authorization use different principals. A successful login does not establish the JSON membership session. | `IdentityAuthenticationService` opaque tokens; `ValidateBearer` OIDC-only | MEDIUM |
| ISS-005 | High | Committed configuration omits token lifetimes. Sign-in fails closed with `token-configuration-required`. Production startup refuses missing lifetimes. | `IdentityProductionConfiguration`, `IdentityAuthenticationService` | MEDIUM |
| ISS-006 | Medium | Discovery OTP is stored and not sent. Account discovery cannot complete for a real inbox or phone. | `OnboardingService.Discovery` | MEDIUM |
| ISS-007 | Medium | Password recovery delivery is `UnconfiguredPasswordRecovery`, which does not send. | `Program.cs` line 50 | HIGH |
| ISS-008 | Medium | Lockout is off unless both lockout keys are configured. They are absent from committed appsettings. | `IdentityLockoutOptions`, `IdentityProductionConfiguration` | MEDIUM |
| ISS-009 | Medium | `EmailConfirmed` and `TwoFactorEnabled` are written as 0 and ignored at sign-in. | `TenantSqlDatabase.IdentityUsers` | MEDIUM |
| ISS-010 | Medium | Host has no logger. `UseExceptionHandler()` has no custom writer. | `Program.cs` lines 116–127 | HIGH |
| ISS-011 | Low | In-memory `ModuleLifecycle` does not survive restart, while `PluginIds` do. Launch and record checks can disagree until activation runs again. | `OnboardingService` field versus control-plane plugin ids | MEDIUM |
| ISS-012 | Low | JSON control-plane fallback cannot serve traffic if catalogue load throws during host construction. | `OnboardingService` constructor calls `CatalogueDatabase.EnsureLoaded` | MEDIUM |

## Architectural gaps

| ID | Severity | Finding | Status |
|---|---|---|---|
| GAP-A | High | `EAOS.Core`, `EAOS.Metadata`, and `EAOS.Runtime` contain no implementation. The host absorbs those responsibilities. | PLACEHOLDER projects |
| GAP-B | High | `src/plugins` has no plugin code. Plugins do not own services, APIs, or migrations. | ARCHITECTURAL_VIOLATION of the approved plugin model |
| GAP-C | High | Inventory calls catalogue storage directly. Fee demands write accounts records. | ARCHITECTURAL_VIOLATION of private-table isolation |
| GAP-D | Medium | Contract decimal default is precision 38 scale 6. Runtime money columns are `decimal(18, 2)`. | PARTIALLY_IMPLEMENTED |
| GAP-E | Medium | Tailwind `tw-` prefix is absent. | ARCHITECTURAL_VIOLATION of the approved styling baseline |
| GAP-F | Medium | Desktop and mobile are README shells. | PLACEHOLDER |
| GAP-G | Medium | Two list breakpoints: 800px application, 900px Studio admin. | Inconsistent shared chrome |
| GAP-H | Medium | Authoring entity JSON is not the runtime catalogue. | Two metadata stacks |
| GAP-I | Medium | Connection profiles are not used to open SQL. Every instance uses one server connection. | PARTIALLY_IMPLEMENTED |
| GAP-J | Low | `@eaos/auth-client` and `@eaos/utilities` are stubs. | PLACEHOLDER |
| GAP-K | Low | `EAOS.Geometry` is not referenced by the host. Spatial metadata cannot execute on the request path. | PARTIALLY_IMPLEMENTED |

## Security risks

| Risk | Severity | Notes |
|---|---|---|
| Forged payment administrator | Critical | ISS-001. Studio CORS allows the headers (`Program.cs` line 100). |
| Unauthenticated provisioning | Critical | Combined with ISS-001, a caller can mark a checkout paid and create a database when `AutomaticDatabase` is on. Database creation was not executed. |
| Split-brain identity | High | Users, roles, and sessions exist twice. Authorization bugs will hide in the gap. |
| Shared SQL login for all tenant catalogs | High | Compromise of the provisioning connection reads every instance database. |
| No rate limit on identity login in the committed configuration | Medium | Lockout keys absent. Discovery OTP has a rate limit. Login lockout does not. |
| Entitlement catalogue GET without auth | Low | Plugin and plan metadata is readable. Not tenant business data by itself. |
| Secrets in git | Info | `developemnt-credentials.txt` is gitignored (`.gitignore` line 11). It was not read. |

## Data isolation risks

| Risk | Severity | Evidence |
|---|---|---|
| Client-supplied catalog | Mitigated in source | `RequestIdentity` rejects tenant, instance, database, and connection-string inputs. Not executed. |
| Cross-boundary SQL identity | Mitigated in source | Separate schema and database. `RequireTenant` / `RequireSmp`. Not executed. |
| Same user id string in two databases | Accepted by design | Independent inserts. Sessions do not cross. |
| Missing foreign keys on catalogue and inventory | Medium | Orphan product references are possible. `TenantMigrationScripts`. |
| Missing FK from security tables to `AspNetUsers` | Medium | `AuthenticationSession.UserId`, `RecoveryToken.UserId`, `SecurityAudit.UserId`. |
| Generic `Record.LinkedRecordId` | Medium | No FK. Cross-plugin links are convention. |
| SQLite not on the web path | Medium | Device isolation is unimplemented for the browser client. |
| In-process cross-plugin reads | Medium | Schema isolation does not apply inside `InventoryStore`. |

## Scalability

| Issue | Evidence |
|---|---|
| List filter, sort, and page load the full row set first | `RuntimeListEngine.Apply` |
| Provisioning and migration run on the HTTP request | `PrepareDatabase` |
| Runtime metadata is a process-static list | `RuntimeMetadataCatalogue` |
| One host process serves every tenant and SMP management | `Program.cs` |
| No background worker for payment verification or provisioning retry | Search under `src` |

These are design limits visible in source. They were not load-tested.

## Offline gaps

- Manifests declare offline capability false.
- Web “database” is a `Map`.
- Tauri and Android stores throw.
- Replay endpoint exists without a device writer on the product path.
- Offline entitlement snapshot is the only offline control that is fully specified in source.

## Testing gaps

All suites are unexecuted in this audit. The highest-risk unproven paths are ISS-001, ISS-004, provisioning failure recovery, and tenant catalog isolation. See [10-test-and-quality-assessment.md](10-test-and-quality-assessment.md).

## Technical debt

- Host `PlatformFoundation` is a single coupling center.
- Three plugin selection models.
- Duplicated list query and duplicated presentation resolver.
- `AspNet` table names without the Identity stack.
- Studio dependency versions set to `latest`.
- Warnings are not errors.
- Governance reports can disagree with the working tree. Source wins.

## Working-tree risk

The branch HEAD is `943de9f` (`dev-003 pahse2`, 6 December 2026). The working tree at audit time was already dirty: modified host, Studio, application, contracts, and many untracked files under `PlatformFoundation`, identity UI, and tests. This assessment describes that dirty tree. A checkout of HEAD alone would not contain every finding. That is a delivery risk, not a product defect.
