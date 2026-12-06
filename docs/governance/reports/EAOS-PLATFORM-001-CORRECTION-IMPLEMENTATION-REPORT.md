# EAOS-PLATFORM-001-CORRECTION Implementation Report

**Task:** EAOS-PLATFORM-001-CORRECTION — Independent Plugin Catalogue and Application Composition  
**Date:** 3 December 2026  
**Status:** Implementation Complete — Pending Owner Review  
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`  
**Branch before and after:** `feature/EAOS-PRODUCT-001`  
**HEAD before and after:** `608cd1d21f935731c1464775a8e578d8105db046` (`608cd1d`, `dev-003 pahse1`)

No commit, push, reset, clean, stash, restore, or branch switch was made. The original `EAOS-PLATFORM-001-IMPLEMENTATION-REPORT.md` is unchanged historical evidence. This correction is not owner acceptance. P001-B-05 and Metadata Engines were not started.

## 1. Correction objective

The first PLATFORM-001 slice stored a plugin definition inside an application draft. A plugin is an independent platform resource. This correction separates:

1. The plugin catalogue, which owns plugin definitions.
2. Trusted in-memory registration through `FirstPartyPluginRegistry`.
3. Application composition, which references catalogue plugin ids.

## 2. Architectural ownership

| Concept | Owner | Behavior |
|---|---|---|
| Plugin catalogue | `PluginCatalogueStore`, one JSON file per plugin id under `{authoring directory}/plugins` | Create, read, update, and delete without an application, draft, composition, tenant, or instance. |
| Trusted registration | `FirstPartyPluginRegistry` | Used for one operation when a manifest must be accepted. It is not persisted, does not scan assemblies, and does not load executables. |
| Application composition | `plugins` on the application draft, schema 2 | Plugin id, requirement (`Mandatory` or `Optional`), and version range only. |
| Application draft | Existing `AuthoringDraftStore` | Application identity, composition references, and authored entities. |

`PluginIdentity.Create` still requires at least one supported-application declaration. That is accepted B-01 behavior and was not changed. The declaration is identity data: an application id plus a version range. It does not require an application draft to exist. A plugin with no supported-application declaration is rejected by that contract.

The catalogue stores one current version per plugin id. The registry contract can hold more than one version of an id; this authoring store does not. A version change updates the one catalogue record only when every existing composition still accepts it.

## 3. Plugin catalogue CRUD

The Plugins page is a top-level destination. It loads when no application exists, when none is selected, and when several exist.

- Create persists a manifest-shaped record: stable plugin id, code, name, publisher, description, semantic version, supported-application declarations, contract compatibility, schema compatibility, dependencies, declared capabilities, required capabilities, and database migration requirements.
- Read opens details without an application id.
- Update can change the display name, description, version, supported applications, compatibility ranges, dependencies, capabilities, and migrations. Plugin id, plugin code, and publisher id are rejected with `IMMUTABLE_IDENTITY` when a request tries to change them.
- A version or supported-application change that would make an existing composition invalid returns `COMPOSITION_IMPACT` and does not change the catalogue record or the composition.
- Delete of an unused plugin removes only that catalogue file.
- Delete is rejected with `PLUGIN_IN_USE` when any application composes the plugin, and `PLUGIN_REQUIRED` when another catalogue plugin declares a dependency on it. Nothing is deleted or rewritten.
- Duplicate plugin ids return `DUPLICATE_PLUGIN`. Invalid identity or version text returns `InvalidIdentifier`. Failed commands leave the previous file bytes in place.
- Catalogue status is the document value `Active`. It is not a B-02 plugin lifecycle. Category is not part of the accepted manifest and is not stored.

Dependencies must name a plugin already in the catalogue. The manifest contract itself does not resolve dependencies.

## 4. Application composition

The Application page has a Plugin Composition section. It lists catalogue plugins, saves a requirement and version range, and can remove a reference.

- The plugin must exist in the catalogue.
- The catalogue version must satisfy the composition range.
- The plugin must declare support for that application id and version.
- The same plugin id cannot appear twice.
- The same catalogue record can be composed into more than one application.
- Removing it from one application leaves the catalogue record and the other application's composition unchanged.
- A failed composition update does not write the application file.
- Removing a composition does not delete saved entity drafts. Defining a new entity still requires the owner to be composed.

`POST /api/v1/platform/authoring/applications/{applicationId}/plugins` returns 400 `PLUGIN_DEFINITION_MOVED` and writes nothing. It is not a second source of truth.

Schema-1 drafts that embedded a plugin definition are imported once into the catalogue when the draft is read, then rewritten as composition references. An existing catalogue record with the same id is not overwritten. The pre-existing `druchi-commerce` draft was imported this way during browser verification.

## 5. API and storage

Base path remains `/api/v1/platform/authoring`.

| Method and path | Result |
|---|---|
| `GET /plugins` | 200 `{ items }` |
| `POST /plugins` | 201 catalogue document |
| `GET /plugins/{pluginId}` | 200, or 404 `PLUGIN_NOT_FOUND` |
| `PUT /plugins/{pluginId}` | 200 updated document, or 400 |
| `DELETE /plugins/{pluginId}` | 204, or 400 `PLUGIN_IN_USE` / `PLUGIN_REQUIRED` |
| `GET /applications/{applicationId}/composition` | 200 `{ applicationId, items }` |
| `PUT /applications/{applicationId}/composition` | 200 updated application draft |
| `POST /applications/{applicationId}/plugins` | 400 `PLUGIN_DEFINITION_MOVED` |

Problem bodies keep `urn:eaos:problem:{code}`, `errors` as `{ field, code, message }`, and ordered `diagnostics`. Catalogue files use document kind `eaos.platform.plugin.catalogue`, schema 1. Writes use a temporary file and `File.Move`. Plugin ids cannot contain path separators. Studio Development CORS allows `GET`, `POST`, `PUT`, `DELETE`, and `OPTIONS` on the authoring path.

## 6. Files

Added:

- `src/server/EAOS.Host/PlatformAuthoring/PluginCatalogueStore.cs`
- `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringCatalogue.cs`
- `tests/server/EAOS.Host.Tests/PluginCatalogueTests.cs`
- `docs/governance/reports/EAOS-PLATFORM-001-CORRECTION-IMPLEMENTATION-REPORT.md`

Edited:

- `src/server/EAOS.Host/PlatformAuthoring/AuthoringModels.cs`
- `src/server/EAOS.Host/PlatformAuthoring/AuthoringDraftStore.cs`
- `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringService.cs`
- `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringEndpoints.cs`
- `src/server/EAOS.Host/Program.cs`
- `src/shared/frontend/api-client/src/index.ts` — `DELETE` added to the existing method union
- `src/clients/web/druchi-studio/src/platform/platformAuthoringApi.ts`
- `src/clients/web/druchi-studio/src/platform/PlatformWorkbench.tsx`
- `src/clients/web/druchi-studio/src/platform/platform-workbench.test.tsx`
- `tests/server/EAOS.Host.Tests/PlatformAuthoringServiceTests.cs`
- `tests/server/EAOS.Host.Tests/PlatformAuthoringApiTests.cs`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

Accepted contract projects were not edited. The earlier uncommitted working tree was preserved.

## 7. Tests executed

| Command | Result |
|---|---|
| `dotnet test tests/server/EAOS.Host.Tests/EAOS.Host.Tests.csproj --nologo --verbosity minimal` | Exit 0. Passed 14, failed 0, skipped 0, duration 1 s. Includes the earlier 9 authoring tests plus 5 catalogue and composition tests. |
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo --verbosity minimal` | Exit 0. Passed 266, failed 0, skipped 0, duration 288 ms. |
| `dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo --verbosity minimal` | Exit 0. Passed 9, failed 0, skipped 0, duration 112 ms. |
| `dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj --nologo --verbosity minimal` | Exit 0. Passed 11, failed 0, skipped 0, duration 4 s. |
| `dotnet build EAOS.sln --nologo` | Exit 0. 0 warnings, 0 errors, 00:00:17.95. |
| `pnpm --filter @eaos/druchi-studio test` | Exit 0. 24 files, 179 tests, duration 41.72 s. |
| `pnpm --filter @eaos/druchi-studio typecheck` | Exit 0. Script is `tsc --noEmit`. |
| `pnpm --filter @eaos/druchi-studio lint` | Exit 0. Script is `tsc --noEmit`. |
| `pnpm --filter @eaos/druchi-studio build` | Exit 0. Vite built in 1.75 s. Asset `dist/assets/index-D8PfhZZM.js`. |

Catalogue tests cover create, list, read, update, and delete without an application; persistence through a second service on the same directory; duplicate id; invalid version; immutable publisher; composition and dependency blocking deletion; the same plugin in two applications; removal from one application; unknown and duplicate composition; and a version change that reports composition impact without writing.

## 8. Tests not executed

`EAOS.AppConfiguration.UnitTests` and `EAOS.AppConfiguration.PersistenceTests` were compiled by `dotnet build EAOS.sln`. They were not executed.

## 9. Browser verification

Studio at `http://localhost:5173/` and `EAOS.Host` at `http://localhost:5000` were used.

- Plugins was available from Overview with no application selected.
- The page stated that creation does not require an application. The empty state was visible before the migrated record loaded.
- After reload, the catalogue showed one `product-catalogue` record imported from the existing Commerce draft, with publisher, version, status, last modified, and the note that category is not part of the manifest.
- Edit kept plugin id, code, and publisher disabled. Adding supported application `druchi-academy` saved revision 2.
- DruChi Academy was created. Plugin Composition listed the same catalogue plugin and saved it into Academy. Commerce already had the composed reference. The catalogue still showed one record.
- Confirming delete while both applications referenced it returned `PLUGIN_IN_USE` for `druchi-academy` and `druchi-commerce`. The catalogue record remained.

A fresh plugin was not typed from an empty catalogue in the browser because the existing Commerce draft had already been imported. Create, update, and delete-without-references are covered by the host tests. Restart of the host during this correction was done for the build; the imported and edited catalogue file was still present when Studio reloaded.

## 10. Known limitations

- One catalogue version per plugin id.
- Supported-application declarations are required by `PluginIdentity` even though no application draft is required.
- Catalogue status is document metadata, not a plugin lifecycle. There is no category field.
- Dependencies must already exist in the catalogue. Dependency resolution, installation, entitlements, and activation are not implemented.
- Removing a composition does not delete entity drafts already saved on that application.
- Schema-1 drafts are rewritten to composition references on read when import succeeds.
- The shared API client network sentence still names the SaaS Management API. The workbench remaps it.
- Preview remains design-time. Metadata Engines, calculation execution, production transactions, dynamic loading, marketplace, production tenant provisioning, and P001-B-05 remain unimplemented.

## 11. Remaining risks

A schema-1 draft whose embedded plugin cannot form a valid `PluginIdentity` is left unchanged. A later entity save of that draft would persist only the composition fields because those extra fields are no longer part of the document model. The known Commerce draft imported successfully.

The tenant CORS policy can still log a Studio-origin mismatch on the actual authoring request. The Studio middleware supplies the allow-origin header, including `PUT` and `DELETE`.

## 12. Owner verification

From the repository root:

```powershell
dotnet run --project src/server/EAOS.Host/EAOS.Host.csproj --launch-profile EAOS.Host
$env:VITE_EAOS_HOST_URL="http://localhost:5000"
pnpm --filter @eaos/druchi-studio dev
```

Open `http://localhost:5173/`.

1. Open Plugins before selecting an application. Confirm the create form is available.
2. If `product-catalogue` is already present from the earlier draft, use it. Otherwise create plugin id `product-catalogue`, code `catalogue`, name `Product Catalogue`, publisher `druchi`, version `1.0.0`, and supported applications `druchi-commerce` and `druchi-academy`, both `^1.0.0`.
3. Stop and start EAOS.Host. Reopen Plugins and confirm the same catalogue record.
4. Open or create DruChi Commerce (`druchi-commerce`, code `commerce`, version `1.0.0`, namespace `druchi-commerce`).
5. In Plugin Composition, add `product-catalogue` as Mandatory with range `^1.0.0`.
6. Create or open DruChi Academy and add the same plugin.
7. Return to Plugins. Edit the description or supported applications. Confirm the catalogue still has one `product-catalogue` record.
8. Remove the plugin from Commerce. Confirm Academy still lists it and the catalogue record remains.
9. Attempt delete. Confirm `PLUGIN_IN_USE` names the remaining application and the record remains.
10. Remove the remaining composition, then delete. Confirm the unused catalogue record is removed.

Do not treat browser storage as the record. The files are under `src/server/EAOS.Host/data/platform-authoring`.

## 13. Working tree and contracts

The preflight branch and HEAD matched the reported state. The existing dirty working tree was preserved. No accepted B-01, B-02, B-03, or B-04 contract implementation was changed.

Stop here. The next platform phase is not started.
