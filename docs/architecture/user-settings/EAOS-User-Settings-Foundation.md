# EAOS User Settings Foundation

**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-18

## Purpose

Universal, per-user UX preference storage for EAOS. Preferences persist across refresh, restart, logout/login, and navigation. Storage is scoped by authenticated user inside the database that owns the application boundary.

## Database ownership

| Boundary | Database | Table |
|---|---|---|
| Application instance (Commerce, Academy, …) | Instance SQL database | `[platform].[UserSetting]` |
| SMP | SMP identity database (`SaaSManagementDB` or configured `SmpIdentityDatabase`) | `[platform].[UserSetting]` |

One table per database. No cross-database foreign keys. No tenant or application ID columns — the database is the boundary.

### Schema

| Column | Type | Notes |
|---|---|---|
| Id | bigint IDENTITY | PK |
| UserId | nvarchar(450) | Existing authenticated user id (string, not GUID) |
| Category | nvarchar(100) | e.g. `appearance`, `list`, `form`, `favourites`, `import` |
| SettingKey | nvarchar(200) | Stable key within category |
| SettingValue | nvarchar(max) | JSON |
| SchemaVersion | int | Payload version (current: 1) |
| CreatedAt | datetime2 | UTC |
| UpdatedAt | datetime2 | UTC |
| RowVersion | rowversion | Optimistic concurrency |

Unique `(UserId, Category, SettingKey)`. Index `(UserId, Category)`.

Migration id: `20261218120000_UserSetting` in `[platform].[MigrationHistory]`.

Provisioning calls `EnsureUserSetting` after identity for every application-instance database. `EnsureSmpIdentity` also ensures the SMP table.

## Categories and keys

### `appearance`

| Key | Value |
|---|---|
| `admin.layout` | Layout template id (`classic-sidebar`, …) |
| `theme.mode` | `light` \| `dark` \| `system` |
| `theme` | Published theme reference |
| `typography` | Scale 0.6–3.0 step 0.1 |
| `interface.zoom` | Integer 50–200 step 5 (default 100) |

Interface zoom is applied by `UniversalAdminShell` via CSS `zoom` / `--eaos-interface-zoom`. It does not change browser zoom or `devicePixelRatio`. Typography remains independent.

### `list`

Entity keys such as `list.product-catalogue.product`. Payload follows `ListViewPreference` (visible columns, order, widths, sorts, grouping, page size, optional density).

### `form`

Reserved for genuine personal form overrides only. Metadata-driven Entity Workspace layouts remain authoritative and are not migrated into UserSetting.

### `favourites`

`{ "items": [ { "type": "task"|"report"|"navigation"|"shortcut", "reference": "..." } ] }`  
Duplicates rejected. Authorization still gates access at use time.

### `import`

Reserved for future import column mapping profiles. Storage and validation shape exist; the import engine is deferred.

## API

Authenticated identity only. Client-supplied UserId is never trusted.

### Application instance

| Method | Path |
|---|---|
| GET | `/api/v1/platform/runtime/instances/{instanceId}/user-settings?applicationCode=` |
| GET | `/api/v1/platform/runtime/instances/{instanceId}/user-settings/{category}?applicationCode=` |
| GET | `/api/v1/platform/runtime/instances/{instanceId}/user-settings/{category}/{key}?applicationCode=` |
| PUT | `/api/v1/platform/runtime/instances/{instanceId}/user-settings/{category}/{key}?applicationCode=` |
| DELETE | `/api/v1/platform/runtime/instances/{instanceId}/user-settings/{category}/{key}?applicationCode=` |
| DELETE | `/api/v1/platform/runtime/instances/{instanceId}/user-settings/{category}?applicationCode=` |

### SMP

Same verbs under `/api/v1/platform/management/user-settings`.

PUT body:

```json
{
  "settingValue": 125,
  "schemaVersion": 1,
  "expectedRowVersion": "base64-rowversion"
}
```

## Frontend

Package export: `@eaos/ui/user-settings` (also re-exported from `@eaos/ui/runtime`).

- `UserSettingsProvider` — bulk load, in-memory + scoped `localStorage` cache, logout clearing
- `useUserSettings()` — `getSetting`, `getCategory`, `getAll`, `setSetting`, `deleteSetting`, `resetSetting`, `refresh`
- Right Panel → Settings: Admin Layout, Theme Mode, Theme, Typography, **Interface Zoom** (immediately after Typography)
- Legacy `eaos.application.favourites.v1` remains as offline/local compatibility cache and is migrated into UserSetting when the server category is empty
- List preferences dual-write: SQL UserSetting is authoritative; `list-preferences.json` kept during transition

## Admin layout precedence

1. Platform-enforced policy  
2. Explicitly pinned tenant Admin Experience layout (when required)  
3. User-selected layout where permitted (`appearance.admin.layout`)  
4. Application default  
5. Safe fallback (`classic-sidebar`)

Tenant-pinned Admin Experience is not silently overridden by the user preference.

## How to add a future setting

1. Choose a category (existing or new string matching `^[a-z][a-z0-9._-]{0,98}$`).
2. Choose a stable key.
3. Optionally add validation in `UserSettingValidator` for known keys.
4. Consume via `UserSettingsProvider` — no schema migration required.
5. Never store secrets, tokens, passwords, or business transactions in UserSetting.

## Non-goals / deferred

- Import mapping engine and UI
- Replacing metadata-driven form layouts
- Deleting `list-preferences.json` before all readers migrate
- Production database migration application (local/dev only in this delivery)
