# EAOS-IMPLEMENTATION-010 Report

**Task:** Universal metadata-driven responsive List View Engine
**Date:** 8 December 2026
**Branch:** `feature/EAOS-PRODUCT-001`
**HEAD:** `943de9f` (`dev-003 pahse2`)
**Status:** Implemented — pending owner review. Not owner-accepted.
**COM-003A through COM-003F:** unchanged. COM-003G was not reintroduced.
**EAOS-IMPLEMENTATION-006, 007, 008, and 009:** statuses unchanged. All remain pending owner review.

## 1. Executive summary

Runtime entity lists now go through one List View Engine. Above the existing 800px shell breakpoint the engine renders the DruChi Elements DataTable that already lived in `@eaos/ui`. At or below that breakpoint it renders compact cards. Both presentations use the same records, list metadata, permissions, and actions.

Plugins declare columns, filters, grouping, mobile card fields, and whether clone or delete is allowed. Shared rendering code does not hardcode a product or class layout. The Studio Models authoring table was not replaced. Form detail grids were not replaced.

The same engine now also renders the ten SaaS Management Platform lists. Those pages supply their own metadata, records, and action handlers. The engine does not contain payment, tenant, provisioning, or migration rules.

No tenant database was reset and no entity data was deleted by this work. The change is not committed.

## 2. Repository audit findings

- The Models page in `src/clients/web/druchi-studio/src/platform/EntityAuthoring.tsx` uses a native `<table className="entity-table">`. It does not use DataTable. That file was not edited.
- The reusable table is `DataTable` in `src/shared/frontend/ui/src/data-table.tsx`, exported from `@eaos/ui`. It already had client and server mode, single-column sort, a global search box, pagination, row selection, and empty, loading, and error states. Multi-sort was off. Column filters, visibility, order, resize, and grouping were not in the public props.
- Every runtime entity list was already hosted by `ListViewEngine` in `src/clients/web/application/src/engines/MenuList.tsx`, opened from `RuntimeScreen`. Migration replaced that engine's HTML table. It did not add a screen per entity.
- Form child grids (`FormView` sheet tables) and lookup pickers stay as they were. The picker still calls `ListViewEngine` with Choose.
- Server list metadata is `RuntimeList` in `RuntimeUiModel.cs`, filled by `RuntimePluginMetadata.cs`, and queried through `RuntimeEndpoints.cs`.
- The application shell already uses `@media (max-width: 800px)`. No new breakpoint was added.
- There was no user list-preference store. Browser `localStorage` was not used as the store.

## 3. Existing DataTable reused

Component path: `src/shared/frontend/ui/src/data-table.tsx`.

Public component: `DataTable` from `@eaos/ui`.

Existing behavior stays the default. New props are opt-in. `DATA_TABLE_COMPATIBILITY.defaults` was not changed. The Models page was not pointed at this component.

## 4. Architecture and metadata contract changes

`RuntimeList` schema version remains 1. New optional members, all with defaults so existing initializers compile:

- `PrimaryField`, `AvailableColumns`, `MobileSecondary`, `MobileStatus`, `MobileValue`
- `Groupable`
- `AllowClone`, `AllowDelete`, `CloneOmit`, `DeletePermission`

The client mirror is in `src/clients/web/application/src/engines/types.ts`. `resolveListPresentation` rejects a schema other than 1, unknown fields, unsupported field components, and grouping fields that are not sortable. When `groupable` is empty, every sortable available field may be grouped. When mobile fields are omitted, the card uses the primary field, the first two non-status default columns, and a `status` column when one is visible by default.

`Project` still removes fields the caller cannot read. `AllowClone` is true only when the raw flag, create permission, and a service or save command are all present. `AllowDelete` is true only when the raw flag is set and the caller has `DeletePermission`, or the update permission when no delete permission is declared.

Record query compatibility: `sort`, `direction`, `page`, and `pageSize` still work. Added query values are `sorts` (`field:asc,field:desc`) and `group`.

## 5. Implemented DataTable capabilities

Opt-in on `DataTable`:

| Capability | Behavior |
|---|---|
| Sorting | Single-column cycle remains the default. `enableMultiSort` adds or cycles a column without clearing the others. |
| Filtering | A filter row. Text is contains. Number is equality. Select, boolean, and date are exact. |
| Combined filters | Every non-empty column filter is applied together. |
| Search | The existing "Search rows" box. The list engine shows it when entity search is enabled. |
| Column visibility | Columns dialog. Only columns passed by the engine, which come from list metadata, are offered. |
| Column order | Move earlier / later in that dialog. |
| Column resize | Keyboard arrows and pointer drag. The control is a grip with `aria-label="Resize column {id}"`. Widths are clamped to 48–800 in the preference store. |
| Grouping | One group field. Client mode sorts the current rows. Server mode emits the field and does not load the full set in the browser. |
| Pagination | Existing pager, plus page-size buttons when more than one size is configured. List sizes are 10, 25, 50, and 100. |
| Selection | Existing row selection. Hidden while choosing a lookup value. |
| Row actions | Optional actions column. |
| Reset | Restores the default visibility, order, widths, filters, sort, and grouping passed by the caller. |

Grouping collapse hides every row of that group on the current page. It does not fetch the rest of a group from the server.

## 6. Responsive mobile card implementation

`LIST_COMPACT_QUERY` is `(max-width: 800px)`, the same query as the application shell. `ListViewEngine` is the only place that chooses table or cards.

A card shows the primary field as the title, up to two secondary values without repeating their labels, one value line, status badges, and the same action menu as the table. Product metadata asks for name, SKU, category, MRP, and status. Description is not on the card.

The catalogue opened in the browser had no product rows, so the live card body was the empty state. The automated test renders a product card with "Red saree", "SKU-1", and "active", and it does not render the description.

## 7. Standard row actions

Labels are Edit, View, Clone, and Delete. The tests reject "Edit Product".

Clone is rendered only when `allowClone` is true and the screen passed a clone handler. Delete is rendered only when `allowDelete` is true. Lookup picking hides both and shows Choose. Custom metadata actions whose placement is `row` keep their own labels. Product archive remains the bulk action "Archive", not a row label.

Delete opens a confirmation that includes the record display name. Confirming calls the host. The list reloads after success.

## 8. Form Engine integration

Edit and View navigate with the existing `runtimePath` to the existing Entity Workspace. The workspace title helper and the view-mode rule that hides Save were not changed. View is the `view` operation, which the shell already treats as read-only.

Clone stages permitted values in memory and opens create. The history adapter drops query strings, so the prefill is not a URL. `cloneValues` omits `id`, `version`, `cloneOmit`, read-only fields, and fields whose create mode is hidden. Product clone omits SKU and also omits status because status is hidden on create.

Popup presentation remains for detail lines and lookup pickers. Runtime plugin entities still do not carry a form-presentation mode switch, so list Edit and View stay on the workspace route.

## 9. Entity lists migrated

All of these menus already opened `ListViewEngine`. They now use the DataTable or the card view from that engine. Route prefix: `/applications/{code}/instances/{instanceId}/app/{routeKey}`.

| Area | Menu | Route key | Entity |
|---|---|---|---|
| Catalogue | Products, Categories, Brands, Units, Attributes | `products`, `categories`, `brands`, `units`, `attributes` | `product-catalogue.product`, `.category`, `.brand`, `.unit`, `.attribute` |
| Inventory | Stock, Locations, Movements, Valuation, Stock reports, Low stock, Advanced valuation | `inventory`, `locations`, `movements`, `valuation`, `reports`, `low-stock`, `valuation-analysis` | `inventory.stock-lot`, `.location`, `.movement`, `.valuation`, `.report`, `.low-stock`, `.valuation-analysis` |
| Purchase | Suppliers, Purchase orders, Goods receipts, Purchase invoices, Purchase returns | `suppliers`, `purchase-orders`, `goods-receipts`, `purchase-invoices`, `purchase-returns` | `purchase.supplier`, `.order`, `.goods-receipt`, `.invoice`, `.return` |
| Sales | Quotations, Sales orders, Sales invoices, Sales returns, Credit notes, Profit analysis | `quotations`, `sales-orders`, `sales-invoices`, `sales-returns`, `credit-notes`, `profit-analysis` | `sales.quotation`, `.order`, `.invoice`, `.return`, `.credit-note`, `.profit-analysis` |
| Accounts | Ledgers, Account groups, Vouchers, Receipts, Payments, Accounting periods | `ledgers`, `account-groups`, `vouchers`, `receipts`, `payments`, `periods` | `accounts.ledger`, `.group`, `.voucher`, `.receipt`, `.payment`, `.period` |
| Academic | Classes | `classes` | `academic-structure.class` |

Not list screens, and not claimed as migrated lists:

- Receipts and issues, Stock adjustments, and Stock transfers open create for `inventory.stock-post`.
- Barcodes, variants, and attribute values stay on the product form as detail grids. They have route keys and no menu.
- Studio Models remains `EntityAuthoring`.
- Advanced valuation and profit analysis stay entitlement-gated. When the menu is enabled, the same engine renders them.

Browser check on Commerce instance `commerce-e70f1bdd` showed Products, the inventory lists, purchase lists, and sales lists in one menu, with Advanced valuation and Profit analysis disabled. Accounts is not active on that instance. Academic Classes was not opened in the browser. Its metadata and clone/delete flags are covered by `ListViewEngineTests`.

## 10. Backend and API changes

`GET /api/v1/platform/runtime/instances/{instanceId}/entities/{routeKey}/records` accepts `sorts` and `group` in addition to the existing query.

`GET` and `PUT .../list-preferences` read and write one user's preference. The instance id is taken from the server instance, not from a client-supplied tenant or database name.

`DELETE .../records/{recordId}` calls `RuntimeDelete`. For `product-catalogue.product` it archives the product and returns the record. A second archive returns `already-archived`. Every other entity returns `delete-not-supported` even if a caller sets the flag.

Text and multiline filters are case-insensitive contains. Number and decimal filters compare parsed numbers. Numeric sort places blanks last in both directions. A group field is the first sort, then the requested sorts, then the page is taken. Grouping does not return the unpaged set.

The client now sends the metadata default direction. Movement lists use `createdAtUtc` descending because that is their metadata. Previously the server used that direction only when the client sent it.

## 11. Permission and subscription enforcement

`RequireEntity` for `delete` demands `DeletePermission`, then update permission, then the read permission. Product delete demands `product.archive`. A reader with only `product.read`, and an editor with `product.read` and `product.update`, both receive `PermissionDenied`. The development operator can archive. `costPrice` stays hidden without `product.cost.read`.

Clone on the projected document is false without create permission. Academic class clone is true with `class.create` and delete is false. Sales bulk discount remains entitlement-gated by the existing command path. Hiding a button is not the authorization check.

## 12. User preference persistence

`ListPreferenceStore` writes `list-preferences.json` in the platform-foundation directory, next to `access-control.json`. It is not a tenant SQL database.

The key is server user id, application instance id, and entity id. A second user on the same instance does not see the first user's page size. An unknown column, an unsortable sort, a non-groupable field, a page size outside 1–100, or a width outside 48–800 is rejected. A failed load on the client falls back to metadata defaults and does not overwrite the stored preference until a successful save.

There is no offline preference sync. Column width changes do not refetch the page.

## 13. Automated test results

Host, built to `.runtime/impl010-test` because `EAOS.Host` already had `bin` locked:

`Passed! Failed: 0, Passed: 66, Skipped: 0, Total: 66`

That is the previous 63 plus `ListViewEngineTests` (3). `AuthorizationTests` gained product delete denial, archive, already-archived, class `delete-not-supported`, and per-user preference checks inside the existing SQL test. No host test failed.

`@eaos/application`: 10 files, 38 tests passed, including `list-view.test.tsx` (8) and the existing engine tests.

`@eaos/druchi-studio`: 48 files, 351 tests passed. After that run, the resize grip text was removed. `data-table.test.tsx` and `data-table-capabilities.test.tsx` were run again: 23 passed. The full Studio suite was not repeated after that grip change.

No pre-existing failure was observed in these runs.

## 14. Build and type-check results

- `pnpm --filter @eaos/application typecheck` passed.
- `pnpm --filter @eaos/application build` passed (`tsc -b` and Vite).
- `pnpm --filter @eaos/druchi-studio typecheck` passed.
- The host test build compiled `EAOS.Host` and `EAOS.Host.Tests` into `.runtime/impl010-test`.

`NU1903` for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 is the existing package warning. It was not introduced here.

## 15. Browser verification

Application: `http://127.0.0.1:5174/applications/commerce/instances/commerce-e70f1bdd/app/products`

The Vite client has this implementation. The host answering that client is the already-running process on `http://127.0.0.1:5055`. That process was not rebuilt, so the product columns on screen were the previous server metadata: SKU, Name, Type, Status, MRP. Category, brand, and the hidden description column were not in that response. The catalogue for that instance returned zero products.

What was observed on that page:

- `data-presentation="table"` and a DataTable at window width 830, with Columns, Group by, page sizes 10/25/50/100, and "No records yet."
- At an emulated width of 390, `matchMedia("(max-width: 800px)")` was true, `data-presentation` became `cards`, the table was gone, and the card chrome showed Search, Sort, filters, and "No records yet."
- Clearing the emulation returned the table.
- The development fixture instance `dev-commerce-north` is not provisioned on that host. The screen reports "This application instance has not been provisioned."

Academic Classes, a populated product card, column customization saved through the new preference API, and the Models page were not exercised in the browser. Device emulation was cleared before the browser was unlocked.

## 16. Known limitations

- Grouping is one level. The server orders by the group field and then pages. Expand and collapse apply to the current page only.
- Product has no created-date or internal-id field. The hidden available columns are description and type.
- Runtime Edit and View always use the existing workspace route. There is no per-entity popup-versus-workspace switch on runtime plugin metadata.
- Delete is implemented for product archive only.
- Preferences are a JSON file in the foundation directory, not tenant SQL, and they are not synced offline.
- Movement `createdAtUtc` is a text field. Descending order follows text order. ISO-8601 values sort chronologically.
- The resize grip, column dialog, and filter row are new DataTable chrome. They are off unless the caller opts in, so the Models page is unaffected because it does not use DataTable.
- The live host on port 5055 does not yet serve this server build.

## SMP Management List View Integration

There is no page named “SaaS Management List.” The registered application catalogue at `/applications` is that list. It was not given a new route or a new entity. Plugin authoring stays on the workbench below the catalogue.

Each page below renders `ListViewEngine` from `src/clients/web/application/src/engines/MenuList.tsx`. The marker is `data-list-implementation="eaos-list-view-engine"`. Above 800px the presentation is `table` and the table is the existing DruChi Elements DataTable. At 390px the migration list switched to `cards` (`data-list-implementation="eaos-list-cards"`) and the table was gone. Device emulation was cleared afterwards. Metadata lives in `src/clients/web/druchi-studio/src/management/managementLists.ts`. `ManagementListView` supplies the records, the query, and the action handlers. Column preferences use `GET` and `PUT /api/v1/platform/management/lists/{listId}/preferences`, stored by the existing `ListPreferenceStore` under the platform actor, instance id `platform`, and the list id. The server allow-list is `ManagementListCatalogue`. A failed preference load keeps the defaults and does not overwrite them.

The SMP client on `http://127.0.0.1:5178` was checked against the already-running host on `http://127.0.0.1:5055`. That host process was not rebuilt, so it does not serve the new preference routes or the added instance error and updated-time fields. The lists still loaded from the existing management APIs. No retry, suspension, payment decision, or migration was executed in the browser.

| Page | Route | Component | API | Default columns | Mobile card | Actions |
|---|---|---|---|---|---|---|
| Registered applications | `/applications` | `RegisteredCatalogue` in `ManagementConsole.tsx` | `GET /api/v1/platform/management/applications` | Application, code, version, status | Code and version; status badge | View. Authoring stays in `PlatformWorkbench`. |
| Plugins | `/plugins` | `RegisteredCatalogue` | `GET /api/v1/platform/management/plugins` | Name, id, version, publisher, category, status, pricing, dependencies | Id and version; status badge; price | View. No delete. The plugin form, including Save plugin, remains. |
| Payments | `/payments` | `PaymentVerificationScreen.tsx` | `GET /api/v1/platform/payments` | Reference, tenant, application, invoice, amount, currency, payment status, date, verification status | Tenant and invoice; verification badge; amount | View opens the existing verification panel. No delete. Status, application, date, and server search filters remain. Verify, reject, resubmission, proof, and instructions were not replaced and were not invoked. |
| Subscription plans | `/plans` | `ManagementConsole` | `GET /api/v1/platform/management/plans` | Plan name, application, plan code, price, billing period, status, revision | Plan code and billing period; status badge; price | View and Edit. Edit fills the existing plan revision form. Internal level is available but not a default column, and it is still only sent when creating a plan. |
| Feature entitlements | `/entitlements` | `ManagementConsole` | Same plans API, flattened to feature rows | Feature, application, plugin, plan, minimum subscription level, status, revision | Plan and plugin; status badge | View. The numeric threshold is the admin configuration column. |
| Tenants | `/tenants` | `ManagementConsole` | `GET /api/v1/platform/management/tenants` | Name, id, status, application count, instance count, created | Id and created; status badge | View, Suspend when active, Activate when suspended. Both ask for confirmation. The server still accepts only `active` or `suspended`. |
| Application instances | `/instances` | `ManagementConsole` | `GET /api/v1/platform/management/instances` | Instance, tenant, application, subdomain, subscription plan, provisioning status, instance status | Tenant and subdomain; status badge | View. No connection string column. |
| Databases | `/databases` | `ManagementConsole` | `GET /api/v1/platform/management/databases` | Database name, tenant, application, instance, database mode, verification status, provisioning state | Tenant and instance; provisioning badge | View. No delete. The row mapper does not copy connection strings, passwords, configuration references, name prefixes, or connection profile ids. Opening this list still uses the existing endpoint, which can mark a missing completed database `RecoveryRequired` and does not recreate it. |
| Provisioning monitor | `/provisioning` | `ManagementConsole` | `GET /api/v1/platform/management/instances` | Tenant, application, instance, database, provisioning state, updated, error summary | Tenant and application; provisioning badge | View, and Retry only when the state is `Failed` or `Pending`. Retry asks for confirmation. `RecoveryRequired` and `Completed` do not show Retry. The browser showed Retry on pending instance `commerce-e6da282b` and only View on recovery-required instance `commerce-b02a9969`. Retry was not submitted. |
| Migration history | `/migrations` | `ManagementConsole` | `GET /api/v1/platform/management/migrations` | Plugin, version, instance, migration status, started, completed, error summary | Version and instance; status badge | None. The loaded cards had no action button. Rendering the list does not run a migration. |

### Tests and verification

- `@eaos/druchi-studio`: 49 files, 356 tests passed. After the payment server-search box was kept, `management-list-view.test.tsx`, `management-console.test.tsx`, and `studio-routing.test.tsx` were run again: 24 passed. The new list test covers all ten metadata contracts, table and card rendering, hidden plan internal level, database secret stripping, tenant suspend confirmation, retry only for a failed or pending row, and migration history with no actions.
- `@eaos/application`: 10 files, 39 tests passed, including the list-view check that a row action with an unmatched `visibleWhen` stays hidden. An earlier run in parallel with the Studio and host suites timed out four unrelated onboarding, shell, and theme tests. Those four passed when the application suite was run on its own.
- Host: 67 tests passed, 0 failed, into `.runtime/impl010-smp`. That is the previous 66 plus `Management_list_preferences_stay_on_the_platform_actor_and_reject_secret_columns`. `NU1903` for `SQLitePCLRaw.lib.e_sqlite3` 2.1.11 remains the existing package warning.
- `pnpm --filter @eaos/application typecheck` and `pnpm --filter @eaos/druchi-studio typecheck` passed.
- `pnpm --filter @eaos/application build` and `pnpm --filter @eaos/druchi-studio build` passed.
- Studio Models tests remain in the 356. `EntityAuthoring.tsx` was not edited.
- The live host on port 5055 was not rebuilt and was not stopped. No tenant database was reset. No commit or push was made.

## 17. Files created, modified, and removed

Created:

- `src/clients/web/application/src/engines/listPresentation.ts`
- `src/clients/web/application/src/engines/list-view.test.tsx`
- `src/clients/web/druchi-studio/src/elements/data-table-capabilities.test.tsx`
- `src/server/EAOS.Host/PlatformFoundation/ListPreferenceStore.cs`
- `tests/server/EAOS.Host.Tests/ListViewEngineTests.cs`
- `docs/governance/plugins/report/EAOS-IMPLEMENTATION-010-Report.md`
- `src/clients/web/druchi-studio/src/management/managementLists.ts`
- `src/clients/web/druchi-studio/src/management/ManagementListView.tsx`
- `src/clients/web/druchi-studio/src/management/management-list-view.test.tsx`
- `src/server/EAOS.Host/PlatformFoundation/ManagementListCatalogue.cs`

Modified:

- `src/shared/frontend/ui/src/data-table.tsx`
- `src/shared/frontend/ui/src/data-table-types.ts`
- `src/shared/frontend/ui/src/data-table-compatibility.ts`
- `src/shared/frontend/ui/src/index.ts`
- `src/clients/web/application/src/engines/MenuList.tsx`
- `src/clients/web/application/src/engines/engine.ts`
- `src/clients/web/application/src/engines/types.ts`
- `src/clients/web/application/src/engines/api.ts`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/src/styles.css`
- `src/server/EAOS.Host/PlatformFoundation/RuntimeUiModel.cs`
- `src/server/EAOS.Host/PlatformFoundation/RuntimePluginMetadata.cs`
- `src/server/EAOS.Host/PlatformFoundation/RuntimeEndpoints.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Runtime.cs`
- `tests/server/EAOS.Host.Tests/AuthorizationTests.cs`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `docs/architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `src/clients/web/druchi-studio/src/management/ManagementConsole.tsx`
- `src/clients/web/druchi-studio/src/management/management-console.test.tsx`
- `src/clients/web/druchi-studio/src/payments/PaymentVerificationScreen.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Management.cs`
- `src/server/EAOS.Host/PlatformFoundation/ManagementEndpoints.cs`

Removed: none.

`EntityAuthoring.tsx` was not modified by this implementation.

## 18. Database safety

No database was created, dropped, or reset. Product delete in the authorization test archives one product that the same test created in a temporary instance database. `list-preferences.json` for that test was written under a temporary directory and that directory was deleted. The running foundation directory was not given a preference file by the test run.

## 19. Git status

Branch `feature/EAOS-PRODUCT-001`. HEAD remains `943de9f`. No commit and no push were made. The worktree already contained earlier uncommitted implementation work. This report does not treat that earlier work as part of IMPLEMENTATION-010.
