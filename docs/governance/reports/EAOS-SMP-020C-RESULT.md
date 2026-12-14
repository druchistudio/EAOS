# EAOS-SMP-020C — Result

Completed 2026-12-10. The SMP Models page now reads and writes plugin models in `SaaSManagementDB`. The page layout is unchanged. Nothing was committed or pushed. The live catalogue was not rebuilt, reseeded, or edited. The four tenant databases were not opened.

## Root cause

The Models page was not reading `control.PluginModel`.

Execution path before the correction:

1. `/models` renders `PlatformWorkbench` section `Models` (`src/clients/web/druchi-studio/src/platform/studioRoutes.ts`).
2. `ModelsWorkspace` asks the workbench for plugins, models, save, and delete.
3. The plugin dropdown called `GET /api/v1/platform/authoring/plugins`.
4. The model table called `GET /api/v1/platform/authoring/plugins/{pluginId}/entities`.
5. `PlatformAuthoringService` reads `PluginEntityStore`, one JSON file per plugin under the authoring directory (`data/platform-authoring/plugin-entities/{pluginId}.json`).
6. That directory in this repository contained no JSON files.

The seeded models were already in SQL. `CatalogueDatabase.Load` reads `control.PluginMetadata.Document` into the runtime catalogue at host startup, and the seed also writes `control.PluginModel` and `control.PluginField`. The Models page never called that path. The JSON the page was built to show is the authoring file document, not a database metadata document.

The Plugins page still uses the authoring file catalogue. That store was left in place so design-time plugin drafts and the existing authoring tests keep their current contract.

## Live catalogue checked before any change

Read-only counts from `SaaSManagementDB`, taken before the code change:

| Plugin | Scope | Applications | Models | Fields | Metadata document |
| --- | --- | --- | --- | --- | --- |
| academic-structure | academy | academy | 1 | 3 | yes |
| accounts | both | academy, commerce | 6 | 18 | yes |
| attendance | academy | academy | 0 | 0 | no |
| credit-collections | commerce | commerce | 0 | 0 | no |
| examination | academy | academy | 0 | 0 | no |
| fees | academy | academy | 0 | 0 | no |
| inventory | commerce | commerce | 8 | 47 | yes |
| jobwork | commerce | commerce | 0 | 0 | no |
| online-ordering | commerce | commerce | 0 | 0 | no |
| product-catalogue | commerce | commerce | 8 | 39 | yes |
| purchase | commerce | commerce | 5 | 29 | yes |
| sales | commerce | commerce | 6 | 33 | yes |
| student-admission | academy | academy | 0 | 0 | no |
| timetable | academy | academy | 0 | 0 | no |
| warehouse-management | both | academy, commerce | 2 | 11 | yes |

Totals: 15 plugins, 36 models, 180 fields, 7 metadata documents. Every model id belongs to its plugin (`pluginId.suffix`) and no model id is stored under two plugins. Commerce models are on commerce plugins. Academy models are on academy plugins. `accounts` and `warehouse-management` stay shared. No correction to the seed was required. Plugins with no runtime contribution correctly have no model rows. No sample models were inserted for them.

After the host restart the same totals were still 36 models, 180 fields, 7 metadata documents, and 0 ownership problems.

## Database tables and repository

`CatalogueModelStore` in `src/server/EAOS.Host/PlatformFoundation/CatalogueModelStore.cs` uses the existing tables:

- `control.Plugin` for the plugin record.
- `control.PluginApplication` for commerce and academy association.
- `control.PluginModel` for model id, name, record kind, persistence, and completeness.
- `control.PluginField` for field id, position, label, component, and required.
- `control.PluginMetadata` for the ownership note and the existing runtime contribution document.

Description, precision, scale, read-only, lookup, and select configuration stay in `PluginMetadata.Document`. That JSON is the database-stored runtime document. It is not a substitute for the model and field rows. A save updates the one model inside the existing document and the matching `PluginModel` and `PluginField` rows. Menus and the other models in the document are kept. If the document cannot be deserialized, the save is rejected and the document is left as stored.

No schema change was made.

## API

All of these require the same SMP administrator session as platform management (`IdentityAuthenticationService.RequireSmpAdministrator`). A missing or non-access token returns 401 `invalid-session`. A caller who is not in the Admin role, or who still must change the first-login password, is rejected before any catalogue read or write.

| Method | Path | Behaviour |
| --- | --- | --- |
| GET | `/api/v1/platform/catalogue/plugins` | Plugins, application codes, and the ownership note. |
| GET | `/api/v1/platform/catalogue/plugins/{pluginId}/models` | Models, fields, descriptions, and field configuration for one plugin. |
| GET | `/api/v1/platform/catalogue/plugins/{pluginId}/models/{entityId}` | One model. |
| PUT | `/api/v1/platform/catalogue/plugins/{pluginId}/models` | Creates or updates one model, then reloads the process catalogue from SQL. |
| DELETE | `/api/v1/platform/catalogue/plugins/{pluginId}/models/{entityId}` | Removes one model when the remaining contribution is still valid, then reloads the process catalogue. |

A model id must be `{pluginId}.{route-key}`. A foreign id is rejected and no row is written. A new model is stored only when the whole plugin contribution still passes the existing runtime metadata rules. Deleting a model that a menu, lookup, or detail still references is rejected and the row remains. An empty plugin returns an empty list. A failed request does not fall back to the authoring JSON files.

The SMP origin `http://127.0.0.1:5178` is allowed to call this path with `Authorization`, using the existing studio CORS policy.

## Frontend

`ModelsWorkspace` is unchanged in structure: plugin select, entity table, New Entity, Edit, and Delete. The Models section no longer calls the authoring entity API.

- Plugins come from `GET /api/v1/platform/catalogue/plugins`.
- The table comes from `GET /api/v1/platform/catalogue/plugins/{pluginId}/models`.
- Save and delete call the PUT and DELETE routes above.
- The selected plugin line now also shows its application codes and, when present, the stored ownership note.
- The request sends the SMP access token from the existing session key when one is present.
- A failed load clears the table and shows “The entities for this plugin could not be loaded.” It does not keep or invent a model list.

The edit workspace at `/models/workspace` uses the same catalogue API, so an opened model is the database record.

## Persistence

On an isolated database, not `SaaSManagementDB`:

- Updating `product-catalogue.product` changed the name and the SKU label.
- A later read returned the new name and label, with the same field count and the other product-catalogue models still present.
- `CatalogueDatabase.Read` opened a new connection, deserialized `PluginMetadata.Document`, and returned the same name and label. That is the load the host performs at startup.
- The product menu was still in the document.
- Creating `product-catalogue.shelf-note` inserted a model and a field. Deleting it removed only that model.
- Saving entity id `product` under `product-catalogue` was rejected and the model count did not change.
- Deleting `product-catalogue.product` was rejected because the catalogue menu still references it, and the model was still readable afterwards.

The live database was not used for these writes.

## Tests

Isolated SQL Server databases named `EAOSIT…` only. `ControlPlaneTestIsolation` also points the host test process at its own `EAOSIT…Control` database. `SaaSManagementDB` was not the test target.

- `CatalogueModelStoreTests`: plugin ownership, application association, fields, metadata note, save and subsequent read, fresh database read, rejected foreign id, create and delete, protected delete, and anonymous HTTP 401. Passed.
- `CatalogueRuntimeSourceTests` and `PlatformAuthoringServiceTests`: passed in the same run (16 tests, 0 failed). The authoring file store and the plan-composition catalogue behaviour were not retargeted.
- `Smp_identity_preflight_allows_the_studio_origin_and_bearer_requests`: the catalogue preflight from `http://127.0.0.1:5178` allows GET and `Authorization`. Passed.
- `platform-workbench.test.tsx`: the Models section requests `/api/v1/platform/catalogue/plugins/.../models`, shows the returned model and `Applications: commerce`, and a 500 response shows the load error with no stand-in entity. The existing authoring interaction tests passed against the catalogue URL. 3 focused tests passed, and the earlier full file run had only those two assertions failing before the assertion and timeout fixes.
- `studio-authoring-workspace.test.tsx`: 9 passed.
- `entityAuthoring.test.tsx`: 2 passed.
- `tsc --noEmit` for `druchi-studio`: passed.

## Manual verification

The host was restarted after the change and is healthy at `http://localhost:5000/health` (process 12404). SMP is still `http://127.0.0.1:5178/`.

1. Open `http://127.0.0.1:5178/models`.
2. Sign in with the existing SMP administrator. The account still requires the first-login password change, so this session was not created and the password was not changed. Until that change is completed, the page cannot show models in the browser. An anonymous call is not treated as data.
3. After sign-in, the plugin dropdown is `GET /api/v1/platform/catalogue/plugins`. Product Catalogue is commerce. Academic Structure is academy. Accounts and Warehouse Management list both applications.
4. Select Product Catalogue. The table is `GET .../plugins/product-catalogue/models` and lists the eight stored models, including `product-catalogue.product`.
5. Edit a model to see its fields. Labels and components come from `control.PluginField`. Description, precision, scale, and the ownership note come from `control.PluginMetadata`.
6. Change a model name or field label and save. The PUT writes `PluginModel`, `PluginField`, and the existing metadata document.
7. Refresh `/models`. The same name and label are loaded from SQL.
8. Restart EAOS.Host. The startup catalogue load reads the same document and rows.

Checked without a session: `GET /api/v1/platform/catalogue/plugins` returned 401 `invalid-session` and the body did not contain a model. The preflight from `http://127.0.0.1:5178` returned 204 with that origin and `Authorization` allowed.

## Remaining gaps

- The runtime tables do not have a separate definition id, schema version, or definition version. The API returns the model id as the definition id and `1` for those versions. They are not stored as their own columns, and no column was added.
- Saving an existing field updates its label, required flag, read-only flag, and decimal precision and scale. Lookup, select, and multiline components stay as stored, because the current field form cannot carry lookup targets or select options. A new field stores Text, Integer, Decimal, Boolean, Date, or Identifier.
- A new model id has to be owned by the plugin (`product-catalogue.shelf-note`). The existing entity-code box does not add that prefix. A bare code such as `product` is rejected.
- A model that is still referenced by a menu or another model cannot be deleted. The existing Delete button reports that failure and leaves the row.
- Eight catalogue plugins have no model rows and no metadata document. Their Models list is empty. That matches the database. No sample models were added.
- The browser path is blocked until the existing administrator completes the first-login password change. That change was not submitted.
