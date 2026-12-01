# EAOS-DEV-002 — AppConfiguration Backend and Database Integration

| Field | Value |
|---|---|
| Task ID | EAOS-DEV-002 |
| Status | Ready for Cursor implementation |
| Baseline | EAOS architecture v1.2; Master Plan v1.5; owner-approved Batch A–C decisions |
| Depends on | EAOS-DEV-001 initial working project |
| Scope | AppConfiguration persistence/API and DruChi Studio integration only |
| Database | SQL Server Express; EF Core |
| API | ASP.NET Core .NET 10; versioned `/api/v1` routes |
| Frontend | Existing DruChi Studio React + TypeScript application |

## 1. Objective

Replace the AppConfiguration browser-local prototype persistence with server-backed persistence. Retain the existing App Configuration workflow and visual design. Do not redesign the Studio shell or implement unrelated modules.

This task must produce a working local development vertical slice:
1. SQL Server Express database connection.
2. EF Core model and migration for AppConfiguration and immutable change history.
3. Versioned API for authorized configuration listing, creation, update and deprecation.
4. React API integration, loading/error/empty states and optimistic concurrency handling.
5. Automated tests for validation, uniqueness, concurrency and scope isolation.

## 2. Authority and required decisions

Use the owner-approved A–C decision register and approval record. In particular:

- EF Core is the default relational ORM.
- SQL Server Express is the initial supported database edition. Select and document an exact supported SQL Server Express release only after checking Microsoft's current lifecycle; do not silently assume a version.
- AppConfiguration is typed and explicitly scoped.
- Scope taxonomy: Platform, Product, Tenant, Environment (deployment-owned in general), and Module/Feature namespace. Do not accept arbitrary scope strings.
- Key uniqueness is based on owner + scope + key + applicable environment.
- Current values belong in the hot configuration table. Immutable changes belong in the established audit/change-event facility; for this first vertical slice, implement a dedicated append-only configuration history table only if no shared audit facility exists in the starter repository. Record that choice and its migration implications.
- Supported types: string, boolean, integer, decimal, date/time, JSON object/array and secret reference.
- Structured values use canonical UTF-8 JSON with explicit schema version. Primitive values use declared type and invariant representation. Reject unsafe polymorphic deserialization.
- Default non-security precedence: platform default → product default → tenant override. Security, identity and tenant-isolation settings are platform-enforced and cannot be weakened by tenant overrides.
- Deployment secrets and deployment-only environment settings remain outside ordinary tenant configuration storage.
- Invalid writes are rejected. Runtime last-known-good/default fallback is allowed only for non-security settings; security-critical invalid configuration fails closed.
- Ordinary configuration cache maximum fallback TTL is 60 seconds. Security-sensitive settings require immediate version validation or fail closed. Do not implement a distributed cache/event bus in this task unless already present; do not pretend local in-memory cache invalidation is cross-node.
- Tenant and product context must be resolved from trusted authenticated server context. Never trust tenant, product, owner or authorization identifiers supplied by the browser as authority.

## 3. Critical host/database boundary

EAOS has separate SaaS Management and tenant host/database boundaries.

- Platform-owned configuration belongs to the SaaS Management boundary and its `SaaSManagementDB`.
- Product/tenant business configuration belongs to the appropriate tenant database boundary.
- Do not place SaaS Management records in a tenant database.
- Do not place tenant business configuration in `SaaSManagementDB`.
- Do not create one table that mixes these boundaries merely to simplify this task.
- If the current starter does not yet contain trusted identity/context resolution or a tenant database routing implementation, do not invent a client-controlled `X-Tenant-Id` / `X-Product-Id` shortcut.
- Implement the platform-owned vertical slice only where a trusted platform-administrator development identity can be established safely. For tenant-scoped API routes, return a documented `501 Not Implemented`/feature-not-enabled Problem Details response until the trusted tenant context and tenant DB routing services are available. Do not expose a tenant CRUD route that accepts caller-supplied owner IDs.
- If the local development environment needs a development identity, isolate it behind Development environment checks, make it impossible to activate in Production, document the identity source, and test that Production refuses to start with the development identity provider enabled.
- Do not claim authentication/authorization is production-ready. Batch B implementation is a separate workstream.

## 4. Required schema

Implement the current-record table with fields equivalent to:

- `Id` (GUID primary key)
- `OwnerType` (closed enum: Platform, Product, Tenant)
- `OwnerId` (stable owner identifier; validated by trusted server context)
- `ScopeType` (closed enum; include Module/Feature namespace as a namespace dimension, not as an arbitrary owner)
- `ScopeId` (nullable only where the scope rules allow it)
- `EnvironmentKey` (nullable; only for explicitly supported tenant/product environment-specific configuration; never store environment secrets)
- `Key` (normalized, case-sensitive policy explicitly documented; recommended canonical lower camel/dot notation)
- `ValueType` (closed enum: String, Boolean, Integer, Decimal, DateTime, Json, SecretReference)
- `Value` (ordinary serialized value; null for secret reference)
- `SecretReference` (opaque reference only; never secret material)
- `SchemaVersion` (positive integer)
- `Status` (Active, Deprecated)
- `RowVersion` (SQL Server rowversion)
- `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`

Add a unique index over the normalized owner/scope/key/environment identity. Because nullable columns can behave differently in SQL Server unique indexes, define the index strategy explicitly (filtered indexes or normalized non-null sentinel columns) and test it. Do not leave uniqueness to application-only checks.

Add append-only history with:
- history ID
- configuration ID
- operation (Created, Updated, Deprecated)
- previous and new value metadata (redact secret references as required; never store secret values)
- actor ID
- UTC timestamp
- correlation/trace ID
- concurrency/version metadata

History rows must not be updated/deleted by ordinary application code. Add tests proving writes append history and normal CRUD cannot mutate history.

Do not add environment secrets, secret vault implementation, key management, or secret-resolution APIs to this task. SecretReference is an opaque pointer only and must never be returned as a resolved secret.

## 5. API contract

Use URI versioning and RFC 9457 Problem Details. Success responses return the resource body directly.

Suggested endpoints (final names must align with the repository's API conventions):

- `GET /api/v1/app-configurations?scopeType=&search=&status=Active`
- `GET /api/v1/app-configurations/{id}`
- `POST /api/v1/app-configurations`
- `PUT /api/v1/app-configurations/{id}`
- `POST /api/v1/app-configurations/{id}/deprecate`

Requirements:
- Owner and scope are derived/validated server-side from the authenticated principal and route boundary.
- Do not accept an arbitrary OwnerId or tenant ID from request JSON.
- Validate key syntax, supported type, canonical representation, schema version, payload size and JSON depth.
- Use `ETag`/`If-Match` or the repository's approved row-version concurrency contract for updates.
- Missing precondition on a concurrency-protected update returns the approved precondition error.
- Stale version returns `412 Precondition Failed` with Problem Details.
- Duplicate owner/scope/key returns `409 Conflict`.
- Invalid typed value returns `400 Bad Request` with field-level validation errors.
- Not found is scoped to the caller's authorized owner boundary; do not reveal cross-owner existence.
- Secret references are write/read opaque identifiers only, and never resolved by this API.
- All changes append immutable history and include correlation/trace metadata.
- Do not log configuration values. Redact secret references where appropriate.

## 6. Type and serialization validation

- String: UTF-8, bounded length; reject null bytes.
- Boolean: exactly `true` or `false`.
- Integer: invariant signed integer syntax and range.
- Decimal: invariant culture; no thousands separators; preserve decimal semantics (do not round through floating-point).
- DateTime: ISO 8601 with explicit offset or UTC marker; normalize to UTC.
- JSON: object or array only; canonical UTF-8 JSON; bounded payload and maximum depth; no CLR type-name activation.
- SecretReference: opaque reference format validated by the secret-reference contract; no plaintext fallback.
- Key: bounded length, normalized once, reject whitespace/control characters and ambiguous separators.
- SchemaVersion: positive integer.

Do not silently coerce one type to another.

## 7. Frontend requirements

Replace the current `localStorage` AppConfiguration data path with a typed API client.

- Keep Theme Designer token persistence unchanged in this task; it remains a separate prototype.
- Remove the five hard-coded configuration sample records as the source of truth. If development seed data is needed, seed it through a controlled server-side development seeder, never through frontend fallback data.
- Show API loading, empty, validation, conflict, unavailable and generic error states.
- Add an explicit retry action for load failures.
- Disable save while a request is in flight.
- On create/update, refresh or reconcile the list from the API response.
- On delete UI action, use deprecation semantics rather than physical deletion. Confirm before deprecating.
- Display supported value types without lossy conversion.
- Do not show secret reference values in the ordinary configuration table; display a masked “Secret reference configured” indicator.
- Scope filters must reflect only scopes the current server identity is authorized to manage. Disabled/unsupported scopes must be visibly unavailable, not silently editable.
- Do not put owner IDs or tenant IDs in client-controlled API payloads.
- Configure API base URL through the existing environment configuration pattern; do not hardcode a production host.

## 8. Exact bounded file manifest

First inspect the current repository and preserve its approved directory structure. Add or modify only the following areas unless a justified dependency requires an additional file:

### Server
- `src/server/EAOS.Host/Program.cs`
- `src/server/EAOS.Host/EAOS.Host.csproj`
- `src/server/EAOS.SaaSManagement.Host/Program.cs` (only if implementing platform-owned configuration here)
- `src/server/EAOS.SaaSManagement.Host/EAOS.SaaSManagement.Host.csproj`
- `src/server/EAOS.SaaSManagement/EAOS.SaaSManagement.csproj`
- `src/server/EAOS.SaaSManagement/**/AppConfiguration/*`
- `src/server/EAOS.Infrastructure/**/AppConfiguration/*` (only shared infrastructure abstractions/EF configuration)
- `src/server/EAOS.Contracts/**/AppConfiguration/*`
- migration files in the owning host/database migration location

### Frontend
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/**/app-configuration/*` (create a focused feature folder if appropriate)
- `src/shared/frontend/api-client/src/*` (only required API client additions)
- frontend environment/config files only where needed

### Documentation and tests
- `docs/implementation/EAOS-DEV-002-implementation-log.md`
- `docs/api/app-configuration-v1.md`
- `docs/database/app-configuration-schema.md`
- focused unit/integration tests under the existing test project structure

Do not create a second solution, a second workspace, alternate source roots, or a competing architecture document.

## 9. Test requirements

At minimum:
1. Valid create/read/update/deprecate lifecycle.
2. Duplicate key rejected at database constraint level.
3. Duplicate key uniqueness across distinct owners/scopes is allowed where intended.
4. Invalid boolean/integer/decimal/date-time/JSON rejected.
5. JSON scalar rejected when object/array required.
6. Unsafe polymorphic JSON payload rejected.
7. Oversized value and excessive JSON depth rejected.
8. Secret material never stored or returned; only opaque reference is retained.
9. Every mutation appends immutable history.
10. Stale row version returns 412.
11. Missing `If-Match`/precondition returns the approved error.
12. Cross-owner reads/writes do not reveal record existence.
13. Browser-supplied tenant/owner identifiers cannot change effective owner context.
14. Production cannot run with development identity enabled.
15. Frontend load/create/update/deprecate/error/conflict flows.
16. Build and test against SQL Server Express itself; SQLite/InMemory substitutes do not satisfy provider-specific acceptance.

## 10. Acceptance criteria

Task is complete only when:
- `dotnet build EAOS.sln` succeeds.
- All focused backend tests pass.
- EF migration applies to a clean local SQL Server Express database.
- Database unique constraints and rowversion behavior are verified against SQL Server Express.
- DruChi Studio loads AppConfiguration from the API, not browser localStorage.
- CRUD lifecycle works for the enabled trusted owner scope.
- Tenant scope is safely disabled until trusted context/routing is implemented.
- Theme Designer still behaves as before.
- No secret values appear in API responses, logs, test snapshots or frontend rendering.
- Documentation records requirements, decisions, file changes, contracts, tests, actual verification output, known gaps and handoff status.

Do not mark a criterion passed without execution evidence.

## 11. Out of scope

- Full OIDC/MFA/RBAC implementation.
- Tenant database routing/provisioning implementation.
- SMP-to-tenant effective configuration inheritance runtime.
- Distributed cache/event transport.
- Secret vault/key management.
- Environment/deployment secret management.
- Theme Designer server persistence.
- General-purpose settings framework or unrelated UI redesign.
- Production deployment or cloud resources.

## 12. Cursor execution protocol

Work in small vertical slices:
1. Inspect repo, solution, project references and approved docs. Report exact existing structure before editing.
2. Propose the minimum file plan and identify any spec ambiguity that blocks safe implementation.
3. Implement server persistence and migration.
4. Implement API and focused SQL Server Express integration tests.
5. Integrate React API client and AppConfiguration screen.
6. Run builds/tests and record real outputs.
7. Update the implementation log and provide a handoff summary.

Do not ask the owner to repeat approved decisions. If a decision truly remains unresolved, record it as a blocker and continue with independent work. Do not fabricate test results or claim production readiness.
