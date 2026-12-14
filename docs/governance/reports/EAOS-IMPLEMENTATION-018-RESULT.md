# EAOS-IMPLEMENTATION-018 — Result

Completed 2026-12-10. Identity provisioning is implemented on the existing identity boundaries. The rebuilt `SaaSManagementDB`, the four tenants, their application databases, plans, and plugin composition were not rebuilt and were not modified. Nothing was committed or pushed.

The live identity tables are still empty. No password was invented or written into source, the database, this report, or a log. The owner supplies the initial passwords through process environment variables and runs the development command below.

## Identity schemas and migrations

No new identity migration was added. Provisioning uses the approved schemas that already exist in code:

| Boundary | Database | Schema | Created by |
| --- | --- | --- | --- |
| SMP | `SaaSManagementDB` | `smp_identity` | `EnsureSmpIdentity`, only when the development command runs |
| Each Commerce or Academy instance | That instance's database | `identity` | `EnsureTenantIdentity` during tenant provisioning, then again by the development command |

Tenant identity migrations already recorded as succeeded on the four databases remain `20261209185000_IdentityStore`, `20261209211000_IdentityAccountState`, and `20261209223000_IdentitySessions`. `SaaSManagementDB` does not yet contain `smp_identity`. The development command creates that schema. It refuses to put tenant `identity` tables in the SMP database, and it refuses to put `smp_identity` in a tenant database.

User ids stay strings (`user-` plus 16 hex characters). Tenant and instance ids stay strings. Passwords are stored only as ASP.NET Core Identity `PasswordHasher` hashes.

## Identity boundary mapping

| Boundary | Username used for the initial administrator | Store |
| --- | --- | --- |
| SMP | Value of `EAOS_DEV_SMP_USERNAME` | `SaaSManagementDB.smp_identity` |
| Dev Commerce Silver | `dev.commerce.silver@example.com` | `EAOS_commerce_tenant1de32389_commerce186bd46b.identity` |
| Dev Commerce Gold | `dev.commerce.gold@example.com` | `EAOS_commerce_tenantdadac49d_commerce91a04eb2.identity` |
| Dev Academy Basic | `dev.academy.basic@example.com` | `EAOS_academy_tenant81c77fcd_academyf7b20fe0.identity` |
| Dev Academy Intermediate | `dev.academy.intermediate@example.com` | `EAOS_academy_tenant7714ec69_academyebdfaafd.identity` |

An email in one boundary does not create or authenticate a user in another boundary. Web login resolves the instance from the trusted host and opens only that instance's store. SMP login opens only `smp_identity`. A tenant administrator is not an SMP administrator.

## Administrator provisioning

`DevelopmentIdentityProvisioner` runs only when the host is started with `--provision-development-identities` and `ASPNETCORE_ENVIRONMENT` is `Development`. Any other environment throws before a database is opened.

The command reads three process environment variables:

- `EAOS_DEV_SMP_USERNAME`
- `EAOS_DEV_SMP_PASSWORD`
- `EAOS_DEV_TENANT_PASSWORD`

The tenant password is applied only when an administrator is first created. It is checked against the password policy and then hashed. It is not written to configuration, source, or the console. The console reports the username and whether the account was created or already present.

For every completed Commerce or Academy instance, the username is the administrator email stored at registration. The mobile number collected at registration is stored as the identity phone number. The new user receives the existing `User` and `Admin` roles. `ChangePasswordAtFirstLogin` is set. Repeating the command does not insert a second user and does not replace the password hash or the first-login flag.

`DevelopmentIdentity:Enabled` remains false. That setting is the separate development-operator access path. It is not used as a password.

The live databases were checked after the tests: 4 tenants, 4 completed instances, `smp_identity` absent, and 0 users in each of the four identity schemas.

## Login Component Kit

Applications already use the shared kit at `src/shared/frontend/identity-ui-kit`. No application-specific login form was added.

| Client | Integration |
| --- | --- |
| Commerce and Academy web | `WebEntry` renders `LoginKit` for an instance host, including the forced password-change screen |
| SMP | `SmpSignIn` renders the same `LoginKit` against the SMP identity endpoints |
| Studio | Uses `SmpSignIn` and `LoginKit` when SMP authentication is shown |
| Desktop and mobile discovery | The existing email or mobile discovery screen keeps OTP separate from web username and password |

Branding is the application name passed into `LoginKit`. The kit already supports login, password change, first-login password change, password-rule feedback, authentication failure feedback, sign-out, and the restricted password-change screen. The password message matches the server: "Use at least 6 characters with an uppercase letter, a lowercase letter, a number, and a special character."

## Authentication and authorization API

Existing endpoints, unchanged in shape:

| Action | Tenant instance | SMP |
| --- | --- | --- |
| Login | `POST /api/v1/platform/identity/login` | `POST /api/v1/platform/identity/smp/login` |
| Change password | `POST /api/v1/platform/identity/change-password` | `POST /api/v1/platform/identity/smp/change-password` |
| Logout | `POST /api/v1/platform/identity/logout` | `POST /api/v1/platform/identity/smp/logout` |
| Session | `GET /api/v1/platform/identity/session` | `GET /api/v1/platform/identity/smp/session` |

The tenant routes require a resolved instance host. They do not accept a tenant id or database name from the client. Sessions are opaque values stored as SHA-256 hashes in the issuing boundary. A token is accepted only when its hash, user, security stamp, and boundary match. A restricted first-login token is not an access session. `RequireAccess` rejects it. Refresh is rejected while the first-login flag is set.

The identity `Admin` role is the approved role row. Permission checks continue to use the existing permission ids through `AuthorizationEvaluator`. This change does not grant the access-document permission set automatically from the identity role, and it does not add permission ids.

## Password policy

`IdentityPasswordPolicy` remains authoritative for initial creation, password change, administrator reset, and first-login change. The rule is minimum length 6, one uppercase letter, one lowercase letter, one digit, and one special character. A failed change leaves the previous password and the first-login flag in place.

## First-login flow

A new development administrator is created with `ChangePasswordAtFirstLogin`. Sign-in then returns `password-change-required` and a restricted token. It does not return an access token or a refresh token. Protected session calls return `password-change-required`. The web client stays on the forced password-change screen and does not open the workspace. A wrong current password or a password that fails the policy does not clear the flag. A successful change updates the hash, clears the flag, rotates the security stamp, revokes the restricted session, and issues a new access and refresh pair in one transaction.

## Security boundary tests

Covered by the existing identity tests plus `DevelopmentIdentityProvisionerTests`:

- The same username and the same user id can exist in two Commerce boundaries, an Academy boundary, and SMP.
- Password verification succeeds only in the boundary that stored that hash.
- An access token from one boundary is rejected by the others, including SMP against a tenant and a tenant against SMP.
- Repeat provisioning does not add a user and does not replace an existing hash.
- The created administrator has `Admin` and `User`.
- Production, and a development process without the three environment variables, does not create the SMP database.

## Catalogue and metadata

`CatalogueRuntimeSourceTests` loaded a private control database, not `SaaSManagementDB`. Removing `credit-collections` from `commerce-gold` in `control.PlatformPlanPlugin` made the next load omit that plugin. The level rule would still have included it, so the load did not fall back to `IncludedByLevel` for that catalogue plan. Replacing the product-catalogue ownership note in `control.PluginMetadata` made the next load return the database text. The process catalogue bound at test startup was unchanged, so the check did not rewrite the shared test catalogue or the live catalogue.

`RuntimePluginMetadata.Create()` and `CatalogueSeed` run only while `control.Plugin` is empty. `RuntimeMetadataCatalogue.Contributions` throws until the database snapshot is bound. `PlatformCatalogue.IsIncluded` uses `control.PlatformPlanPlugin` for a catalogue plan. `IncludedByLevel` remains only for a custom plan whose level matches no loaded catalogue plan. No seeded plan or plugin row in `SaaSManagementDB` was changed.

## Test results

| Project | Result |
| --- | --- |
| EAOS.Host.Tests | 89 passed, 0 failed, 0 skipped |

The four new tests are the three development-provisioning tests and the catalogue source test. The previous host suite remains included in the 89. Test databases used the `EAOSIT` prefix and were dropped with the test process. They did not use `SaaSManagementDB` or the four tenant databases.

Other test projects were not run again. This change is confined to the host identity command, the host catalogue loader, and the host tests. The login kit was not modified.

## Manual testing

Start the API from `src/server/EAOS.Host`:

`dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj`

| Surface | URL |
| --- | --- |
| Commerce registration | http://commerce.localhost:5174 |
| Academy registration | http://academy.localhost:5175 |
| SMP | http://127.0.0.1:5178 |
| Commerce Silver login | http://commerce-186bd46b.commerce.localhost:5174 |
| Commerce Gold login | http://commerce-91a04eb2.commerce.localhost:5174 |
| Academy Basic login | http://academy-f7b20fe0.academy.localhost:5175 |
| Academy Intermediate login | http://academy-ebdfaafd.academy.localhost:5175 |

Start Commerce with `npm run dev` in `src/clients/web/application`. Start Academy with `npm run dev:academic` in that project. Start SMP with `npm run dev:smp` in `src/clients/web/druchi-studio`.

### Set the initial passwords

In the same PowerShell process that will run the command, set the three variables. Choose values that meet the password policy. Do not put them in `appsettings.json`, source, or this report.

```powershell
$env:EAOS_DEV_SMP_USERNAME = "the SMP username you choose"
$env:EAOS_DEV_SMP_PASSWORD = "the SMP initial password you choose"
$env:EAOS_DEV_TENANT_PASSWORD = "the tenant initial password you choose"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj -- --provision-development-identities
```

The SMP username is the value you set. It is not created until this command succeeds. The four tenant usernames are the registration emails in the boundary table. Run the command again after a password change and confirm the console says each administrator is already present.

Sign-in also needs access and refresh lifetimes. Those values are still an owner decision and are not stored in the repository. For the same process, set positive whole minutes of your choosing:

```powershell
$env:IdentityTokens__AccessMinutes = "the access lifetime you choose"
$env:IdentityTokens__RefreshMinutes = "the refresh lifetime you choose"
```

Until those two values are present, sign-in fails closed with `token-configuration-required`. Leave `IdentityTokens__SigningKey` unset. A signing key is not used.

### First login

1. Open one tenant login URL and sign in with that tenant email and `EAOS_DEV_TENANT_PASSWORD`.
2. The shared login kit stays on the password-change screen. The workspace does not open.
3. Enter the current password and a new password that meets the policy.
4. After the change, the restricted session is gone and the normal workspace opens.
5. Sign out from the application, then sign in with the new password.
6. Repeat for SMP at http://127.0.0.1:5178 with `EAOS_DEV_SMP_USERNAME` and its initial password.

### Isolation

Sign in to Commerce Silver. Copy nothing into Gold or Academy: the same password is not valid there, and the Silver session is not accepted by another host. The SMP user cannot sign in on a tenant host. A tenant email cannot sign in on SMP.

## Remaining owner decisions

1. The SMP username and both initial passwords are not chosen by this implementation. Set the three environment variables and run the command before manual login.
2. Access and refresh lifetimes are not chosen. Sign-in stays unavailable until you set `IdentityTokens__AccessMinutes` and `IdentityTokens__RefreshMinutes`.
3. Recovery email and SMS, recovery lifetime, lockout threshold, and a production OTP provider remain unconfigured. Forgot-password does not send a message.
4. The identity `Admin` role is stored in the identity boundary. It does not automatically receive the access-document permissions such as `access.membership.manage`. No new permission id was added.
5. Platinum, Premium, Studio plugins, and production public hostnames remain the open decisions from the clean rebuild.
