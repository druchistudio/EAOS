# 03 — Metadata Engine Assessment

## Where metadata actually lives

Two stacks exist. They do not share an execution path.

| Stack | Location | What it does | Used by |
|---|---|---|---|
| Contract metadata | `src/server/EAOS.Contracts/Metadata` | Validates definition shape, numeric policy, relationships, presentation chrome | Platform authoring and contract tests |
| Runtime metadata | `src/server/EAOS.Host/PlatformFoundation/RuntimeUiModel.cs`, `RuntimePluginMetadata.cs` | Menus, fields, sections, lists, actions served to the application | `/api/v1/platform/runtime` |
| Reserved project | `src/server/EAOS.Metadata` | README only. No `.cs` files. Not in the solution. | Nothing |

`EAOS.Metadata/README.md` states that form presentation validation lives in `EAOS.Contracts.Metadata` and that this project is not a second metadata engine. That statement matches the source.

No `NotImplementedException` was found in the metadata folders. Deferred behavior is expressed as validators that reject payloads, methods that return false, or comments that a reference is not executed.

## Numeric defaults

Approved baseline: default numeric precision is the maximum the data type supports; default decimal scale is 6.

| Constant | Value | Evidence |
|---|---|---|
| `NumericFieldDeclaration.DefaultScale` | 6 | `src/server/EAOS.Contracts/Metadata/NumericFieldPolicy.cs` line 12 |
| `NumericFieldDeclaration.DecimalDefaultPrecision` | 38 | same file, line 13 |
| Float / double default precision | 7 / 15 | lines 14–15 |
| `MaximumScale` | 38 | line 16 |
| Rounding | `AwayFromZero` | line 17 |
| `MetadataDecimal.MaxPrecision` | 38 | `MetadataDecimal.cs` |

`NumericFieldDeclaration.Create` fills omitted precision, scale, and rounding (`NumericFieldPolicy.cs` around lines 48–50) through `MetadataDeclarationNormalizer.PopulateNumeric`.

The runtime catalogue does not use those defaults. `RuntimePluginMetadata.Decimal` sets precision 18 and scale 2. Catalogue model create uses 18 and 2 (`CatalogueModelStore`). SQL scripts create `decimal(18, 2)` or `decimal(18, 4)` (`TenantMigrationScripts.cs`). Runtime validation rejects a scale above 6 (`RuntimeUiModel.cs`), which is stricter than the contract maximum of 38 and different from the contract default of 6.

Status of the approved default: **PARTIALLY_IMPLEMENTED**. The contract implements it. Commerce money fields do not use it.

Confidence: **HIGH** for the constants (file read). **MEDIUM** for every runtime field.

## Entity metadata

Status: **PARTIALLY_IMPLEMENTED**.

Contract `EntityPayload` (`EntityMetadataContract.cs`) carries id, name, description, owning plugin, schema and definition versions, fields, relationships, lookup, validation, calculation, and permission references, presentation strings, form chrome, and a workflow reference. `MetadataSchemaValidator` rejects incomplete entities.

Runtime `RuntimeEntity` (`RuntimeUiModel.cs`) is what the application renders: route key, permissions, fields, list, sections, details, actions. `RuntimePluginMetadata.Create` seeds contributions. `CatalogueDatabase` stores them as JSON in `control.PluginMetadata`. `RuntimeMetadataCatalogue.Bind` loads that JSON into a process-static list.

Authoring saves a narrower `EntityPayload` with empty relationships, lookups, validations, calculations, permissions, and presentation into a per-plugin JSON file (`PluginEntityStore`). That file is not the runtime catalogue. Preview text states that calculations and transactions are not executed (`AuthoringModels.cs`).

| Concern | Status | Evidence |
|---|---|---|
| Entity identifiers | PARTIALLY_IMPLEMENTED | Contract id and runtime route key. They are different types. |
| Physical table mappings | PARTIALLY_IMPLEMENTED | Catalogue and inventory map to named tables in `TenantMigrationScripts`. Other entities use generic `p_{plugin}.Record`. The mapping is code, not entity metadata. |
| Plugin ownership | PARTIALLY_IMPLEMENTED | `OwningPlugin` on the contract. Runtime contributions are keyed by plugin id. |
| Application ownership | PARTIALLY_IMPLEMENTED | Plugin seed has an applications list. Entity metadata has no separate application owner. |
| Tenant ownership | NOT_IMPLEMENTED | Metadata rows live in the control-plane catalogue, not per tenant. Records live in the instance database. |
| Relationships | PARTIALLY_IMPLEMENTED | Contract only. Authoring saves an empty list. Runtime uses `RuntimeDetail` child grids. |
| Lifecycle enable/disable | NOT_IMPLEMENTED | No entity enable flag. Plugin membership hides contributions. |

## Field metadata

Status: **PARTIALLY_IMPLEMENTED**.

| Concern | Status | Evidence |
|---|---|---|
| Name and label | COMPLETED | Contract `FieldPayload`. Runtime `RuntimeField`. |
| Data type | PARTIALLY_IMPLEMENTED | Contract types: Text, Integer, Decimal, Float, Double, Boolean, Date, Time, DateTime, Identifier, Longitude, Latitude, Spatial (`MetadataDecimal.cs`). Runtime components: `text`, `multiline`, `number`, `decimal`, `boolean`, `select`, `lookup`, `barcode`, `date`. |
| Maximum length | COMPLETED | Enforced in client `validateRecord` and server `RuntimeValues`. |
| Precision and scale | PARTIALLY_IMPLEMENTED | Contract default 38/6. Runtime fields 18/2. |
| Required | COMPLETED | `FieldPayload.Required`, `RuntimeField.Required`. |
| Nullable | PARTIALLY_IMPLEMENTED | Contract flag. No runtime flag. |
| Default values | PARTIALLY_IMPLEMENTED | Contract retains a default and does not apply it (validator comment). |
| Primary key | NOT_IMPLEMENTED | Record `Id` is implicit. No field flag. |
| Foreign key | PARTIALLY_IMPLEMENTED | Lookup entity id. No foreign-key metadata. SQL scripts omit FKs on catalogue and inventory columns. |
| Unique | NOT_IMPLEMENTED | Not a field flag. Commerce uniqueness is store code. Serial uniqueness is a filtered SQL index. |
| Index | NOT_IMPLEMENTED | Indexes are SQL scripts, not metadata. |
| Computed | NOT_IMPLEMENTED | `FieldPayload.Calculated` exists. No formula runner. Runtime fields have no calculated flag. |
| Read-only | COMPLETED | `RuntimeField.ReadOnly` and create/edit/view modes. |
| System vs custom | NOT_IMPLEMENTED | No flags. Catalogue save can add simple fields and refuses `select` and `lookup` (`CatalogueModelStore`). |
| Dynamic options | PARTIALLY_IMPLEMENTED | Static `select` options. Lookup loads records. |
| Serial / IMEI | PARTIALLY_IMPLEMENTED | Text field label “Serial or IMEI”, max length 80. Barcode is a text component. Not a field type. |
| MRP | PARTIALLY_IMPLEMENTED | Decimal field at precision 18 scale 2, column `decimal(18, 2)`. |

Spatial validation exists as `NtsPlanarValidityAdapter` in `EAOS.Geometry` and is not called from the host.

## Form metadata

Status: **PARTIALLY_IMPLEMENTED**.

`FormViewEngine` (`src/clients/web/application/src/engines/FormView.tsx`) renders `RuntimeSection` and `RuntimeField`. It is mounted from `RuntimeScreen.tsx`.

| Concern | Status | Evidence |
|---|---|---|
| Sections and groups | COMPLETED | `RuntimeSection`. Product sections in `RuntimePluginMetadata`. |
| Field ordering | COMPLETED | `FieldIds` array order. |
| Layout | PARTIALLY_IMPLEMENTED | One CSS grid `form-grid`. No column span or width metadata. |
| Responsive | PLACEHOLDER | `RuntimeField.Responsive` defaults to `"always"`. No reader of that property was found under `src`. |
| Visibility | PARTIALLY_IMPLEMENTED | Modes `editable`, `readonly`, `hidden`. `visibleWhen` grammar `field=value` / `field!=value` is parsed and applied. No seeded field sets `visibleWhen`. |
| Conditional rendering | PARTIALLY_IMPLEMENTED | Same grammar for `enabledWhen` and action `visibleWhen`. Unused in the seed. |
| Validation | PARTIALLY_IMPLEMENTED | Required, length, min/max, scale, select membership. No rule metadata. |
| Create / edit / view | COMPLETED | `CreateMode`, `EditMode`, `ViewMode`. |
| Dynamic controls | PARTIALLY_IMPLEMENTED | Component name selects the control. No control catalogue beyond the closed runtime list. |

`EntityFormPresentationMetadata` is window chrome (popup versus workspace, sidebar, size), not field layout. `EntityPresentationResolver` is duplicated in TypeScript. `EntityOperationAuthorization` states that presentation does not grant permissions. The host does not call `EntityOperationAuthorizer`. `ModelsFormPresentationPolicy` is a hardcoded studio policy.

Contract category `Form` cannot carry a payload (`MetadataDefinitionContract`, `MetadataSchemaValidationContract`).

## List metadata

Status: **COMPLETED** for the runtime list, with in-memory query execution.

`RuntimeList`, `RuntimeListEngine.Apply`, client `ListViewEngine` (`MenuList.tsx`), API `GET .../entities/{routeKey}/records`.

| Concern | Status | Evidence |
|---|---|---|
| Columns | COMPLETED | Default, available, and a user preference file (`ListPreferenceStore`). |
| Sorting | COMPLETED | Default sort, multi-sort, sortable flag. Page size clamped 1–100. |
| Filtering | COMPLETED | `f.{field}` query. Non-filterable fields rejected. |
| Pagination | COMPLETED | Skip/take after the full row set is loaded. |
| Search | COMPLETED | Substring over searchable fields. |
| Row actions | PARTIALLY_IMPLEMENTED | Product sets `view` and `edit`. UI renders those plus actions whose placement is `row`. |
| Bulk actions | PARTIALLY_IMPLEMENTED | Product sets `archive`. `runBulk` calls the command per selected row. The archive action placement in metadata is `form`, not `bulk`. |
| Responsive | COMPLETED | `LIST_COMPACT_QUERY = "(max-width: 800px)"` in `listPresentation.ts` lines 3–4. `DataTable` above that width. Card list at or below it. |
| Metadata-driven rendering | COMPLETED | Columns come from `RuntimeList`, not from a per-screen column array in the application. |

SMP management lists use `ManagementListCatalogue`, a hardcoded allow-list, then the same `ListViewEngine`.

Client `applyListQuery` duplicates the server engine. The screen uses the server page.

## Menu metadata

Status: **COMPLETED** for the runtime catalogue.

`RuntimeMenu`: id, parent, order, icon, route, entity, open mode `list` or `create`, permission, entitlement. `RuntimeMetadataResolver` drops menus whose entity or route is hidden, then drops empty parents. `MenuEngine` renders the tree. There is no contract menu category. Menus are runtime-only. Plugin registration of a menu is a C# seed in `RuntimePluginMetadata`, not a plugin assembly callback.

## Additional capabilities

| Capability | Status | Evidence |
|---|---|---|
| Relationship metadata | PARTIALLY_IMPLEMENTED | `RelationshipPayload` cardinality and delete/update actions. Comment: actions are not executed. Authoring saves `[]`. |
| Lookup metadata | PARTIALLY_IMPLEMENTED | Contract category is a reference with no payload. Runtime `lookup` component and `GET .../lookups/{fieldId}`. Cross-plugin lookup requires a plugin dependency. |
| Validation rule metadata | NOT_IMPLEMENTED | Category `Validation` has no payload. Checks are hard-coded. |
| Formula / computed | NOT_IMPLEMENTED | Category `Calculation` is a reference. `CalculationReferences` is not evaluated. |
| Workflow metadata | NOT_IMPLEMENTED | `EntityPayload.Workflow` is a reference. `ValidateWorkflow` is an allow-list of record kinds. Seed notice says document workflow is not complete. |
| Dashboard metadata | PARTIALLY_IMPLEMENTED | `RuntimeDashboard` is commerce counters from `OnboardingService.Runtime`. No metadata category. Academy has no dashboard. |
| Report metadata | PARTIALLY_IMPLEMENTED | Inventory report, low-stock, and valuation are read-only runtime entities rendered by the list engine. Category `Report` has no payload. |
| Permission metadata | PARTIALLY_IMPLEMENTED | Runtime permission strings filter entities, fields, actions, and menus. `PermissionCatalogue` is code. Category `Permission` has no payload. |
| Localization | NOT_IMPLEMENTED | English literals. No catalogue. |
| Translation | NOT_IMPLEMENTED | No translation store. |
| Event / action metadata | PARTIALLY_IMPLEMENTED | `RuntimeAction` and a fixed command list. Unknown commands fail registration. Category `Action` has no payload. |
| Import / export metadata | NOT_IMPLEMENTED | `ImportFilesystem` copies plugin JSON into SQL when the table is empty. Theme import/export is studio-only. |
| Attachment metadata | NOT_IMPLEMENTED | `imageRef` is a text field. File upload exists in studio form previews. |
| Metadata versioning | PARTIALLY_IMPLEMENTED | Record `Version` and HTTP 409 `version-conflict`. Definition-version compatibility methods return false. |
| Metadata migration | NOT_IMPLEMENTED | `MigrationEstablishesDefinitionCompatibility` returns false. Schema migrations are hand-written SQL. |
| Metadata caching | PARTIALLY_IMPLEMENTED | Process-static bind. Catalogue model save reloads it. No invalidation policy. |
| Dependency resolution | PARTIALLY_IMPLEMENTED | Plugin dependency walk for lookups. Module dependency contracts are separate. |
| Audit history | PARTIALLY_IMPLEMENTED | Authorization audit lines. Not field-level history. |
| Configuration inheritance | NOT_IMPLEMENTED | No entity inheritance. |
| Override / extension | PARTIALLY_IMPLEMENTED | `MetadataLayerContract` has four layers. Non-base layers may override five presentation property names. Same-layer conflicts return `Deferred: true` and `Winner: null`. |
| Subscription enforcement | COMPLETED | Plan numeric level versus feature `MinimumLevel`. Entitlement hides entities and menus. Client snapshot APIs exist. The metadata category `Entitlement` cannot carry a payload. |

## Frontend integration

The application runtime screen loads one instance document and renders `MenuEngine`, `ListViewEngine`, and `FormViewEngine`. Studio catalogue editing calls catalogue-model endpoints that mutate runtime JSON and rebind the static catalogue. Studio entity authoring writes contract JSON that the runtime screen does not read.

## Tests present, not executed

- `tests/contracts/EAOS.Contracts.Tests/Metadata*.cs` — schema, numeric policy, decimals, relationships.
- `tests/contracts/EAOS.Contracts.Tests/EntityFormPresentationTests.cs`, `ModelsFormPresentationTests.cs`.
- `tests/server/EAOS.Host.Tests/RuntimeMetadataTests.cs` (5 facts), `ListViewEngineTests.cs` (4 facts), `CatalogueModelStoreTests.cs` (4 facts).
- Frontend `list-view.test.tsx` (9 calls), entity-workspace tests (24 calls).

Pass or fail is unknown. See [10-test-and-quality-assessment.md](10-test-and-quality-assessment.md).

## Maturity statement

The Metadata Engine, as a platform project, is a placeholder. Metadata behavior that users can reach is a host runtime catalogue plus a contract validator. Extending formula, workflow, or localization means adding a third concept unless those capabilities are attached to the runtime model that `RuntimeScreen` already renders.
