# AppConfiguration API v1

The platform-owned configuration API is hosted by `EAOS.SaaSManagement.Host`. It is not hosted by `EAOS.Host`.

| Item | Value |
|---|---|
| Base path | `/api/v1/app-configurations` |
| Persistence | `SaaSManagementDB`, schema `saas` |
| Identity | Development-only platform execution context |
| Response JSON | camelCase. Null properties are omitted. |

This is not production authentication. The development identity exists only so local API tests have a trusted platform owner. Production OIDC or SAML is not implemented.

## Routes

| Method | Route | Success |
|---|---|---|
| GET | `/api/v1/app-configurations` | 200 list |
| GET | `/api/v1/app-configurations/{id}` | 200 configuration |
| POST | `/api/v1/app-configurations` | 201 configuration, `Location`, `ETag` |
| PUT | `/api/v1/app-configurations/{id}` | 200 configuration and new `ETag` |
| POST | `/api/v1/app-configurations/{id}/deprecate` | 200 deprecated configuration and new `ETag` |

`DELETE` is not implemented and returns 405. Deprecation is the supported removal.

## Development identity

The host resolves one platform owner from server configuration. It does not accept `ownerId`, `ownerType`, `tenantId`, or any other caller-supplied owner as authority. Query, route, header, and body values with those names are ignored.

| Setting | Meaning |
|---|---|
| `DevelopmentIdentity:Enabled` | Turns the local identity on. Default in `appsettings.json` is `false`. |
| `DevelopmentIdentity:ActorId` | Stable actor id, 3–64 characters, lowercase letters, digits, and hyphens. No leading hyphen. |
| `DevelopmentIdentity:PlatformOwnerId` | Stable platform owner id stored on each row. |

`appsettings.Development.json` sets `Enabled` to `true`, `ActorId` to `dev-platform-administrator`, and `PlatformOwnerId` to `platform`. That file is the explicit local Development switch. Environment variables `DevelopmentIdentity__Enabled`, `DevelopmentIdentity__ActorId`, and `DevelopmentIdentity__PlatformOwnerId` override it.

Rules:

- The identity is created only when the host environment is Development and `Enabled` is true.
- If `Enabled` is true in any other environment, the host refuses to start.
- If the identity is disabled, configuration routes return 401 `AUTHENTICATION_REQUIRED`. The host does not invent an owner.
- Records owned by a different platform owner return 404. The response does not reveal whether the id exists.
- There is no second authenticated role in this increment, so 403 is not returned. A future production principal that is authenticated but not allowed to administer platform configuration should receive 403 without changing the store contracts.

## Request body

Create and update use the same JSON object. The server assigns the owner.

```json
{
  "scopeType": "Application",
  "key": "studio.theme.mode",
  "valueType": "String",
  "value": "dark",
  "schemaVersion": 1,
  "label": "Theme mode",
  "description": "Studio color mode",
  "category": "appearance"
}
```

Update and deprecate require `If-Match`. Update also requires the original `scopeType`, `scopeId`, and `key`. Those identity fields cannot be changed.

### Scope

| scopeType | scopeId |
|---|---|
| `Application` | Must be omitted or empty |
| `Module`, `Feature`, `Plugin` | Required lowercase scope id |

`ownerType` other than `Platform` on the list query returns 501 for `Product` and `Tenant`. Any other owner type returns 400.

`environmentKey` is rejected. Environment-specific configuration is not stored by this API.

### Typed values

| valueType | JSON `value` |
|---|---|
| `String` | JSON string, at most 4000 characters, no null byte |
| `Boolean` | JSON `true` or `false` |
| `Integer` | JSON string containing an invariant signed integer, without separators or leading zeros |
| `Decimal` | JSON string containing invariant digits and an optional fraction, without exponents |
| `DateTime` | ISO-8601 JSON string with an offset or `Z`. Stored as UTC `yyyy-MM-ddTHH:mm:ss.fffffffZ` |
| `Json` | JSON object or array only, at most 16 KiB and depth 16. `$type` and duplicate properties are rejected |
| `SecretReference` | No `value`. `secretReference` is an opaque `secretref:` token |

`schemaVersion` is a positive integer up to 1000000 on every write, including non-JSON values.

Keys use lower-camel segments separated by dots. Whitespace and `_`, `/`, `\`, and `:` are rejected. Keys are matched with a case-sensitive collation.

## Response

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "ownerType": "Platform",
  "scopeType": "Application",
  "key": "studio.theme.mode",
  "valueType": "String",
  "value": "dark",
  "secretReferenceConfigured": false,
  "schemaVersion": 1,
  "status": "Active",
  "eTag": "\"AAAAAAAAAAA=\"",
  "label": "Theme mode",
  "updatedAtUtc": "2026-11-22T00:00:00+00:00"
}
```

The list response contains `items`, `ownerScopes`, `page`, `pageSize`, and `totalCount`. `ownerScopes` reports `Platform` as enabled and `Product` and `Tenant` as unavailable.

Successful reads and writes send `Cache-Control: no-store`. Create, get, update, and deprecate also send `ETag`.

Secret responses set `secretReferenceConfigured` to `true` and omit `value`. The token is not a response field. History stores only the boolean, not the token.

## Pagination and filtering

| Query | Rule |
|---|---|
| `search` | Matches key, label, description, or category. Maximum 100 characters. Values and secret references are not searched. |
| `scopeType` | `Application`, `Module`, `Feature`, or `Plugin` |
| `status` | `Active`, `Deprecated`, or `All` |
| `page` | Defaults to 1 and must be at least 1 |
| `pageSize` | Defaults to 50. Maximum 100 |

Results are ordered by configuration key, then id. The query is filtered by the trusted platform owner before paging.

## ETag and If-Match

The ETag is the SQL Server `rowversion`, encoded as quoted base64 of the 8-byte value. Weak ETags and comma-separated lists are rejected. Client version numbers are not accepted.

| Condition | Status |
|---|---|
| Update or deprecate without `If-Match` | 428 `PRECONDITION_REQUIRED` |
| `If-Match` is not a quoted 8-byte rowversion | 400 `INVALID_PRECONDITION` |
| `If-Match` does not match the current rowversion | 412 `STALE_ROW_VERSION` |

A successful update or deprecation and its history row commit in one transaction. A stale write does not append history.

## Status codes

| Status | Code | When |
|---|---|---|
| 200 | | Read, update, or deprecation succeeded |
| 201 | | Create succeeded |
| 400 | `REQUEST_VALIDATION_FAILED` or `INVALID_JSON` or `INVALID_PRECONDITION` | Malformed JSON, invalid fields, or a malformed ETag |
| 401 | `AUTHENTICATION_REQUIRED` | Development identity is not enabled |
| 404 | `CONFIGURATION_NOT_FOUND` | Missing id or an id outside the trusted platform owner |
| 405 | | Method is not mapped. Configuration is not physically deleted |
| 409 | `CONFIGURATION_KEY_CONFLICT` or `ALREADY_DEPRECATED` | Duplicate identity, or the row is already deprecated |
| 412 | `STALE_ROW_VERSION` | Stale `If-Match` |
| 428 | `PRECONDITION_REQUIRED` | `If-Match` is required and absent |
| 500 | `UNEXPECTED_FAILURE` | Unexpected failure. The body does not include SQL text, a stack trace, or a connection string |
| 501 | `FEATURE_NOT_ENABLED` | Tenant or product configuration was requested |

Validation `errors` contain `field`, `code`, and `message`. Messages do not echo secret material.

## Problem Details

Errors use `application/problem+json`:

```json
{
  "type": "urn:eaos:problem:CONFIGURATION_NOT_FOUND",
  "title": "Configuration not found",
  "status": 404,
  "detail": "The configuration does not exist in the trusted platform owner boundary.",
  "instance": "/api/v1/app-configurations/00000000-0000-0000-0000-000000000000",
  "code": "CONFIGURATION_NOT_FOUND",
  "traceId": "00-trace-id",
  "correlationId": "corr-api-update"
}
```

Send `X-Correlation-Id` as 1–64 characters from `A-Z`, `a-z`, `0-9`, `.`, `_`, and `-`. The response repeats a valid id and generates one when the header is missing or invalid.

## Tenant and product boundary

`EAOS.Host` accepts every method under `/api/v1/app-configurations` and returns 501 `FEATURE_NOT_ENABLED`. Trusted tenant context and tenant database routing are not implemented. A browser-supplied tenant id is not authority, and the route does not write to `SaaSManagementDB`.

On the SaaS Management list route, `ownerType=Product` and `ownerType=Tenant` also return that 501 after a development identity is present.

## Local Development examples

Run `dotnet run --project src/server/EAOS.SaaSManagement.Host` from the repository. The commands below use `http://localhost:5088`, which is the port in `Properties/launchSettings.json`. Replace it if that port is already in use. Port 5080 is not used because another local process may already bind it. The Development configuration enables the local identity and Windows authentication to `localhost\SQLEXPRESS2019`.

```bash
curl -sS -D - http://localhost:5088/api/v1/app-configurations \
  -H "X-Correlation-Id: corr-local-list"

curl -sS -D - http://localhost:5088/api/v1/app-configurations \
  -H "Content-Type: application/json" \
  -d "{\"scopeType\":\"Application\",\"key\":\"studio.theme.mode\",\"valueType\":\"String\",\"value\":\"dark\",\"schemaVersion\":1,\"label\":\"Theme mode\"}"

curl -sS -D - http://localhost:5088/api/v1/app-configurations/{id} \
  -X PUT \
  -H "Content-Type: application/json" \
  -H "If-Match: \"AAAAAAAAAAA=\"" \
  -d "{\"scopeType\":\"Application\",\"key\":\"studio.theme.mode\",\"valueType\":\"String\",\"value\":\"light\",\"schemaVersion\":2,\"label\":\"Theme mode\"}"

curl -sS -D - http://localhost:5088/api/v1/app-configurations/{id}/deprecate \
  -X POST \
  -H "If-Match: \"AAAAAAAAAAA=\""
```

Use the `ETag` returned by create or get. The zero rowversion above is only a shape example. Do not put a real secret token or connection string in a request sample. A secret reference request sends `secretReference` and no `value`.
