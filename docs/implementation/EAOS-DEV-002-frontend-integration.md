# EAOS-DEV-002 frontend integration

| Field | Value |
|---|---|
| Increment | DruChi Studio AppConfiguration client |
| Date | 22 November 2026 |
| Status | Frontend increment complete. Persistence, API, and frontend increments are ready for EAOS-DEV-002 acceptance review. |

This increment replaces the DruChi Studio App Configuration prototype with the SaaS Management HTTP API. It does not add production authentication, tenant configuration, tenant database routing, or a secret vault.

## 1. Scope

The App Configuration screen now loads, creates, displays, updates, and deprecates platform configuration through `/api/v1/app-configurations`. The previous hard-coded sample records and the `eaos.studio.appConfiguration.prototype.v1` browser cache are gone. Theme Designer, its localStorage key, Overview, and the existing navigation remain.

## 2. Architecture used

DruChi Studio stays a React 19 and TypeScript Vite application. No second state library and no second HTTP stack were added. The shared `@eaos/api-client` package owns transport, cancellation, correlation ids, and RFC 9457 parsing. `src/clients/web/druchi-studio/src/services/appConfigurationApi.ts` owns the AppConfiguration routes and payload shape. The screen owns rendering, validation feedback, and refresh after mutations. The older exported `AppConfigurationEntry` stub remains in the shared client so existing imports still compile; the screen does not use it.

## 3. API base URL

`VITE_SAAS_MANAGEMENT_API_URL` is the only frontend setting. Local development sets it to `http://localhost:5088` in `.env.development` and `.env.example`. That port is the SaaS Management host `applicationUrl` in `Properties/launchSettings.json`. Port 5080 is occupied by a different local API and is not used.

The value is separate from the EAOS tenant application host. A missing value shows a configuration message and does not invent a host. The file must not contain an owner id, tenant id, credential, or secret. There is no production `.env` and no browser identity setting.

The Development host allows only `http://localhost:5173` and `http://127.0.0.1:5173`, methods `GET`, `POST`, `PUT`, and `OPTIONS`, and headers `Accept`, `Content-Type`, `If-Match`, and `X-Correlation-Id`. `ETag` and `X-Correlation-Id` are exposed. The policy has no credentials and no wildcard origin. It is registered only when the host environment is Development and `Cors:AllowedOrigins` is non-empty.

## 4. API client

`ApiClient.send` sets `Accept: application/json`, `X-Correlation-Id`, `Content-Type` only when a body is present, and `If-Match` only when the caller supplies a tag. The default `fetch` is bound to `globalThis` so Chrome does not reject it as an illegal invocation. Problem Details become `ApiClientError` with status, code, title, detail, correlation id, trace id, and field errors. Network failures and aborts are distinct. AppConfiguration business rules are not in this package.

## 5. Contract usage

The service calls the five SaaS Management routes. List requests send `search`, `scopeType`, `status`, `page`, and `pageSize` and do not download the table for client-side filtering. The screen uses page size 25. Search is debounced and resets to page 1. Write bodies contain `scopeType`, `key`, `valueType`, `schemaVersion`, `label`, and the optional `scopeId`, `value`, `description`, and `category` fields. They omit `ownerId`, `ownerType`, `tenantId`, and `environmentKey`. Application scope omits `scopeId`. The response ETag header is preferred over the body `eTag`.

## 6. ETag and concurrency

Update and deprecate send the current quoted ETag in `If-Match`. Create does not. HTTP 412 keeps the unsaved form, tells the user the record changed elsewhere, and disables save until Reload latest replaces the tag from a new GET. The client does not retry with a new tag by itself. HTTP 428 is treated as a client fault: the UI shows a generic precondition message and logs only status, code, and correlation id.

## 7. Workflows

Create validates in the browser with the same key, scope, scalar, date, and JSON rules the API enforces, then POSTs. Success closes the dialog, refreshes the list, and selects the returned record. HTTP 409 keeps the typed form and does not retry. Update keeps the key, scope, and scope id read-only. Deprecate asks for confirmation by label and key, posts to `/deprecate` with `If-Match`, and leaves the row available. There is no Delete action.

## 8. States

The screen has initial and refresh loading, detail loading, save loading, and deprecation loading. An empty platform list offers Add configuration. A failed refresh keeps the previous list and says it may be stale. HTTP 401 says the development identity is unavailable. HTTP 403 says access is denied. HTTP 501 says the feature is not enabled. HTTP 5xx shows a generic failure and the correlation id when the problem document includes one. Raw exception text is not rendered.

## 9. Secret handling

Secret rows render as "Secret reference configured". The response token is not shown. The create and edit forms reject `SecretReference` because this increment has no vault and must not collect or invent a `secretref:` token. An existing secret row can be inspected and deprecated. Request and response bodies are not logged.

## 10. Tenant and product boundary

The list renders `ownerScopes` from the API. Product and tenant stay disabled with the server's unavailable reason. The client has no route or form that writes tenant or product configuration.

## 11. Files

Created:

- `src/clients/web/druchi-studio/src/services/appConfigurationApi.ts`
- `src/clients/web/druchi-studio/src/services/appConfigurationApi.test.ts`
- `src/clients/web/druchi-studio/src/app-configuration/validation.ts`
- `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx`
- `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.test.tsx`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/test/setup.ts`
- `src/clients/web/druchi-studio/src/vite-env.d.ts`
- `src/clients/web/druchi-studio/.env.development`
- `src/clients/web/druchi-studio/.env.example`
- `docs/implementation/EAOS-DEV-002-frontend-integration.md`

Modified:

- `src/shared/frontend/api-client/src/index.ts`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/package.json`
- `src/clients/web/druchi-studio/vite.config.ts`
- `src/server/EAOS.SaaSManagement.Host/Program.cs`
- `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`
- `src/server/EAOS.SaaSManagement.Host/Properties/launchSettings.json`
- `pnpm-workspace.yaml`
- `pnpm-lock.yaml`
- `docs/api/app-configuration-v1.md`
- `docs/implementation/EAOS-DEV-002-implementation-log.md`

The EF model, migration, and persistence behavior were not changed. Theme Designer markup and its save path were not changed.

## 12. Tests

```text
pnpm --filter @eaos/druchi-studio test
Test Files  3 passed (3)
Tests  13 passed (13)
```

The 13 tests cover list, detail, create, update, and deprecate routes and payloads; `If-Match` on update and deprecate and its absence on create; Problem Details; network failure; 401, 409, 412, 428, and 501; the platform `fetch` receiver; loading, empty, filter, pagination, create conflict, stale ETag, deprecation, secret display, and tenant/product copy; Overview and Theme Designer rendering; the unchanged theme localStorage key; and the absence of the AppConfiguration localStorage key, sample records, and a Delete action.

After the Development CORS change, the existing API suite was rerun:

```text
dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo
Passed!  - Failed: 0, Passed: 5, Skipped: 0, Total: 5
```

## 13. Build

```text
pnpm --filter @eaos/druchi-studio typecheck
tsc --noEmit
exit 0
```

```text
pnpm --filter @eaos/druchi-studio build
tsc -b && vite build
dist/index.html                   0.45 kB
dist/assets/index-CzaUiIgv.css   21.72 kB
dist/assets/index-Dt2ZuG5x.js   264.06 kB
built in 364ms
exit 0
```

## 14. Browser verification

The SaaS Management host was running from this repository at `http://localhost:5088` with the Development identity. DruChi Studio was the existing Vite server at `http://localhost:5173`.

Verified in the browser:

- Overview loaded one platform record from the API and showed "Studio color mode".
- App Configuration listed that record as Deprecated, showed the product and tenant unavailable reasons, and had no Delete control and no `secretref:` text.
- The same session created `studio.theme.mode` with value `dark`, updated it to `light`, and deprecated it through the confirmation dialog. A direct API read returned that deprecated record with value `light`.
- Theme Designer rendered, including the "DruChi Commerce" preview and the existing token inputs.
- `eaos.studio.appConfiguration.prototype.v1` was absent after load. `eaos.studio.themeTokens.prototype.v1` was still present.

The created row remains in `SaaSManagementDB` with status Deprecated. It was not physically deleted.

## 15. Outstanding issues

- Production authentication and authorization are not implemented. The Development identity is a local host switch.
- Tenant context, tenant database routing, and tenant or product writes are not implemented.
- No secret vault exists, so the UI cannot create or edit a secret reference.
- Theme Designer is still a browser prototype.
- SQL Server 2025 Express is not installed. Persistence and API verification remain on SQL Server 2019 Express 15.0.2000.5.
- React StrictMode aborts the first list request. The host logs that cancellation. The client ignores the aborted call and uses the following request.
- One deprecated verification record, key `studio.theme.mode`, remains in the local `SaaSManagementDB`.

## 16. Completion

The persistence, API, and DruChi Studio increments for EAOS-DEV-002 are implemented and verified within the limits above. This is not production authentication, tenant configuration, tenant routing, or secret-vault functionality.
