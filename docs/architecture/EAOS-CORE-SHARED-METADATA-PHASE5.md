# EAOS Core & Shared Metadata Architecture — Phase 5

Status: Phase 5 implementation ready for owner verification. Build and database-independent CI tests pass.

## Architectural objective

A plugin publishes metadata through the EAOS contracts. Plugin authors do not add plugin-specific branches to EAOS Core, shared UI components, or the Form/List view engines. The host validates and persists canonical definitions, then projects those definitions into the existing runtime UI model.

## Ownership and boundaries

- `EAOS.Contracts.Metadata`: metadata identities, references, payload contracts, normalization, and structural validation.
- `EAOS.PluginPlatform`: explicit plugin contribution contracts and deterministic registration. Runtime entities may set `MetadataEntityId` to bind a runtime entity id to its canonical metadata `EntityId`; absent values retain legacy exact-id matching.
- `EAOS.Metadata`: `IPluginMetadataRepository` contract and file-backed migration/test implementation.
- `EAOS.Host`: SQL Server repository adapter, authoring endpoints, trusted plugin lookup, canonical runtime projection, and orchestration.
- `@eaos/ui`: remains the consumer of host runtime metadata through the existing shared engines. No plugin-specific shared UI implementation is introduced.

## Canonical persistence

Production Host registration uses `SqlPluginMetadataRepository` and the SaaS Management control database. The repository stores one versioned plugin-owned document per plugin in:

- `control.PluginMetadataDefinition`
- Primary key / plugin identity: `PluginId`
- Envelope: document kind, document schema, canonical metadata JSON, UTC update timestamp
- Foreign key: `control.Plugin(Id)`

The table is created idempotently by control-catalogue schema initialization. The repository also ensures the table exists before use.

Existing files under `PlatformAuthoring:Directory/metadata-definitions` are imported on first access when no SQL document exists. The source file is retained as a recovery copy. Once migrated, SQL is authoritative. Existing legacy plugin entity JSON is separately imported into the canonical document without deleting its source.

## Authoring routes

All route identities are trusted by the server; browser-supplied owner/namespace claims are not accepted as authority.

- `PUT /api/v1/platform/authoring/plugins/{pluginId}/entities`
- `GET /api/v1/platform/authoring/plugins/{pluginId}/relationships`
- `PUT /api/v1/platform/authoring/plugins/{pluginId}/relationships`
- `GET /api/v1/platform/authoring/plugins/{pluginId}/forms`
- `PUT /api/v1/platform/authoring/plugins/{pluginId}/forms`
- `GET /api/v1/platform/authoring/plugins/{pluginId}/lists`
- `PUT /api/v1/platform/authoring/plugins/{pluginId}/lists`
- `GET /api/v1/platform/authoring/plugins/{pluginId}/entities`
- `DELETE /api/v1/platform/authoring/plugins/{pluginId}/entities/{entityId}`

Form/List requests refer to entity and field identifiers. The server resolves them against the canonical entity definition and creates `MetadataReference` values using the trusted plugin owner and derived namespace. The whole plugin definition set is validated before it is persisted. An unresolved or cross-entity field reference rejects the write.

## Supported canonical payloads

The canonical payload and validator path currently supports:

- Entity
- Field (embedded in the entity definition)
- Relationship
- Form
- ListTable

The remaining metadata categories are still closed category declarations without category-specific payload contracts. Their semantics must be designed before they are accepted as executable runtime metadata; they must not be guessed or silently mapped.

## Runtime projection

- Canonical Entity/Field metadata overlays matching runtime entity and field declarations.
- A runtime-only field is preserved when it is not present in canonical metadata.
- Form section declarations project to runtime sections.
- ListTable declarations project to runtime columns, sort, search/filter, paging, mobile fields, actions, and permissions.
- Runtime entities with distinct ids use the explicit `MetadataEntityId` binding. Stored runtime contributions are refreshed when this binding changes.
- Unsupported canonical field types fail rather than being mapped to an arbitrary control.

## Verification

The branch workflow runs:

1. `dotnet restore EAOS.sln`
2. `dotnet build EAOS.sln --no-restore --configuration Release`
3. Contracts tests: 291 passed
4. AppConfiguration unit tests: 178 passed
5. Targeted Host tests: 20 passed, covering Entity/Relationship/Form/List authoring, canonical metadata projection, repository reference validation, and contribution registration.

The SQL-backed Host and SaaS Management integration suites require the configured SQL Server Express 2019 instance (`SQLEXPRESS2019`). They are not run by the Linux GitHub workflow; run them from the configured Windows development environment before merging. The workflow's Host test bootstrap skip is enabled only for the explicitly filtered database-independent test classes; the default Host test behavior remains unchanged.

## Explicitly deferred beyond Phase 5

- Third-party package download/loading and plugin installation, activation, upgrade, and uninstall orchestration remain separate plugin-lifecycle work.
- Lookup, Validation, Calculation, Action, Permission, Entitlement, Report, CustomFunction, Workflow, Projection, and Detail remain closed metadata categories without executable category-specific payloads. Their contracts must be designed and validated before runtime execution; Phase 5 does not guess their semantics.
- GST remains preserved and registered as the first-party plugin.


## Canonical metadata-driven runtime registration — follow-on implementation

Canonical plugin-base Entity definitions can now register runtime entities independently of
declarative entries in `control.PluginMetadata`. Registration is deliberately limited to
entities whose plugin has an explicitly registered `IPluginEntityHandler` keyed by the canonical
EntityId; EAOS does not invent persistence or CRUD behavior from a schema alone.

- Canonical entities are scoped to active plugin IDs and the trusted plugin owner. Entity IDs and route keys must be globally unique in the composed runtime document.
- Plugin permission contributions must declare read/create/update actions against the plugin resource or canonical entity resource. Entities without read permission are not exposed; create/update capabilities are only enabled when their corresponding permissions exist.
- Runtime routes and entity identities derive from the canonical EntityId.
- Read/create/update permissions are resolved from the plugin's registered permission
  contribution. Entities without a read permission or executable handler fail closed.
- Canonical Field, Form and ListTable payloads build the runtime field, section and list models.
- Canonical Relationship definitions (both entity-embedded and standalone declarations) are
  projected onto the source runtime entity, retaining canonical endpoint entity IDs, endpoint
  fields, cardinality, ownership, referential actions and eligibility flags. These are exposed
  declarations; they do not execute cascades or infer runtime entity IDs.
- A navigation entry is generated for each newly registered canonical entity.
- Existing declarative runtime entities, including GST, remain supported and receive canonical
  metadata overlays as before.
- Runtime entity authorization now resolves the composed runtime document, so canonical-only
  entities use the same authorization path as contributed entities.

The runtime model exposes relationships as declarations only; this does not execute cascade
operations or automatically create nested detail persistence. Plugin handlers remain responsible
for data operations and business rules.
