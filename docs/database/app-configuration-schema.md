# AppConfiguration schema — SaaS Management

| Field | Value |
|---|---|
| Database boundary | `SaaSManagementDB` |
| Schema | `saas` |
| Migration | `20261122054806_InitialAppConfiguration` |
| Migration location | `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/` |
| Provider | EF Core SQL Server 10.0.15 |
| Verified engine | SQL Server Express 15.0.2000.5 (`SUJAN\SQLEXPRESS2019`) |
| Status | Persistence increment applied. The SaaS Management HTTP API reads and writes this schema. Tenant configuration is not stored here. |

Platform-owned configuration is stored in `SaaSManagementDB`. Product and tenant business configuration are not stored here. A check constraint rejects any row whose `OwnerType` is not `Platform`.

## Decisions used

- EF Core is the relational ORM. The SQL Server provider targets the local Express instance.
- Scope is a closed taxonomy: `Application`, `Module`, `Feature`, `Plugin`. Owner type on this database is `Platform` only.
- Uniqueness is owner type + owner id + scope type + scope id + environment key + configuration key.
- Nullable scope and environment columns are stored as non-null sentinels so SQL Server uniqueness does not treat multiple nulls as distinct. `ScopeIdKey` is empty for `Application` and equals `ScopeId` otherwise. `EnvironmentKey` is empty for ordinary configuration. This API/store does not persist deployment environment settings.
- Configuration keys use a case-sensitive `Latin1_General_100_BIN2` collation.
- Values are canonical text. JSON objects and arrays also store a positive `SchemaVersion`. Secret rows store an opaque `secretref:` token and a null value. History stores a flag that a secret reference existed and does not copy the token or any secret material.
- Current rows use a SQL Server `rowversion` concurrency token.
- History is append-only. `SaaSManagementDbContext.SaveChanges` rejects updates and deletes of history entities, and trigger `TR_AppConfigurationHistory_AppendOnly` rejects `UPDATE` and `DELETE` in the database.
- No shared audit facility existed, so history is the table `saas.AppConfigurationHistory`.

## `saas.AppConfiguration`

| Column | Type | Null | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | no | Primary key, application-generated |
| `OwnerType` | `nvarchar(16)` | no | Must be `Platform` |
| `OwnerId` | `nvarchar(64)` | no | Case-sensitive platform owner id from trusted server context |
| `ScopeType` | `nvarchar(16)` | no | `Application`, `Module`, `Feature`, `Plugin` |
| `ScopeId` | `nvarchar(64)` | yes | Null only for `Application` |
| `ScopeIdKey` | `nvarchar(64)` | no | Uniqueness sentinel; empty or equal to `ScopeId` |
| `EnvironmentKey` | `nvarchar(64)` | no | Empty sentinel for ordinary configuration |
| `ConfigurationKey` | `nvarchar(200)` | no | Case-sensitive lower-camel dot key |
| `ValueType` | `nvarchar(32)` | no | `String`, `Boolean`, `Integer`, `Decimal`, `DateTime`, `Json`, `SecretReference` |
| `ConfigurationValue` | `nvarchar(max)` | yes | Canonical value. Null for secret references |
| `SecretReference` | `nvarchar(128)` | yes | Opaque reference. Null except for secret references |
| `SchemaVersion` | `int` | no | Positive. Structured JSON uses this as its schema version |
| `Status` | `nvarchar(16)` | no | `Active` or `Deprecated` |
| `RowVersion` | `rowversion` | no | SQL type reported as `timestamp` |
| `CreatedAtUtc` | `datetimeoffset(7)` | no | |
| `CreatedBy` | `nvarchar(64)` | no | |
| `UpdatedAtUtc` | `datetimeoffset(7)` | no | |
| `UpdatedBy` | `nvarchar(64)` | no | |
| `Label` | `nvarchar(200)` | no | Studio display label |
| `Description` | `nvarchar(1000)` | yes | |
| `Category` | `nvarchar(100)` | yes | |

### Constraints and indexes

- `PK_AppConfiguration`
- `UX_AppConfiguration_Identity` unique on (`OwnerType`, `OwnerId`, `ScopeType`, `ScopeIdKey`, `EnvironmentKey`, `ConfigurationKey`)
- `IX_AppConfiguration_OwnerLookup` on (`OwnerId`, `Status`, `ScopeType`)
- `CK_AppConfiguration_PlatformOwner`
- `CK_AppConfiguration_Scope`
- `CK_AppConfiguration_SecretShape`
- `CK_AppConfiguration_Taxonomy` including `SchemaVersion >= 1`

## `saas.AppConfigurationHistory`

| Column | Type | Null | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | no | History identity |
| `ConfigurationId` | `uniqueidentifier` | no | Foreign key to `saas.AppConfiguration`, delete restricted |
| `Operation` | `nvarchar(16)` | no | `Created`, `Updated`, `Deprecated` |
| `PreviousValue` / `NewValue` | `nvarchar(max)` | yes | Canonical values. Null when the corresponding version is a secret reference |
| `PreviousSecretReferenceConfigured` / `NewSecretReferenceConfigured` | `bit` | no | Presence only |
| `PreviousSchemaVersion` | `int` | yes | Null on create |
| `NewSchemaVersion` | `int` | no | |
| `PreviousValueType` / `NewValueType` | `nvarchar(32)` | previous yes | |
| `PreviousStatus` / `NewStatus` | `nvarchar(16)` | previous yes | |
| `PreviousRowVersion` | `varbinary(8)` | yes | |
| `NewRowVersion` | `varbinary(8)` | no | |
| `ActorId` | `nvarchar(64)` | no | |
| `OccurredAtUtc` | `datetimeoffset(7)` | no | |
| `CorrelationId` | `nvarchar(64)` | no | |
| `TraceId` | `nvarchar(64)` | no | |

### Constraints and indexes

- `PK_AppConfigurationHistory`
- `FK_AppConfigurationHistory_AppConfiguration` on delete restrict
- `IX_AppConfigurationHistory_Configuration` on (`ConfigurationId`, `OccurredAtUtc`)
- `CK_AppConfigurationHistory_Operation`
- Trigger `saas.TR_AppConfigurationHistory_AppendOnly` throws `50001` on `UPDATE` or `DELETE`

## Verification

Applied to a new `SaaSManagementDB` on `SUJAN\SQLEXPRESS2019` after `DB_ID(N'SaaSManagementDB')` returned absent. Catalog queries confirmed the tables, the six-column unique index, `RowVersion` type `timestamp`, the trigger, the foreign key, and migration id `20261122054806_InitialAppConfiguration`.

SQL Server 2019 Express is in extended support. SQL Server 2025 Express is the current mainstream release and is not installed on this machine. Provider behavior was verified on the installed Express 2019 instance.
